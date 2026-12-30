using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace QuotaDesk {
internal static partial class SessionIndex {
    sealed class ProjectEntry {
        internal string Id,Name,Legacy;
        internal long Created,Updated;
        internal bool Blocked;
        internal readonly List<string> Roots=new List<string>();
        internal string RootKey {get{return PathsKey(Roots);}}
    }
    static bool ExternalProject(Map data){
        if(data==null)return true;
        return data.Any(item=>item.Value!=null&&!(item.Key=="hostId"&&item.Value as string=="local")&&
            Regex.IsMatch(item.Key,"chatgpt|backing|remote|cloud|ssh|account|owner|workspaceId|hostId|organization|teamId",
                RegexOptions.IgnoreCase|RegexOptions.CultureInvariant));
    }
    static string PathsKey(IEnumerable<string> paths){
        return String.Join("\n",paths.Select(p=>LocalPath(p).TrimEnd('\\').ToUpperInvariant()).OrderBy(p=>p,StringComparer.Ordinal));
    }
    static string CachedRoots(Map entry){
        var paths=Json.Val(entry,"rootPaths") as IList;
        if(paths==null||paths.Count==0||paths.Cast<object>().Any(x=>!(x is string)))return "";
        return PathsKey(paths.Cast<string>());
    }
    static bool ValidKey(string key){
        return !String.IsNullOrEmpty(key)&&Regex.IsMatch(key,@"\A[a-zA-Z0-9._-]{1,160}\z")&&
            key!="__type"&&key!="__proto__"&&key!="constructor"&&key!="prototype";
    }
    static void ReadLegacyKeys(IntPtr db,Dictionary<string,ProjectEntry> lookup){
        bool found=false;
        Sql(db,"SELECT 1 FROM sqlite_master WHERE type='table' AND name='project_idempotency_keys'",s=>found=true);
        if(!found)return;
        var seen=new HashSet<string>();
        Sql(db,"SELECT project_id,MIN(key),COUNT(*) FROM project_idempotency_keys WHERE project_id IN (SELECT id FROM projects) GROUP BY project_id",s=>{
            ProjectEntry p;
            if(!lookup.TryGetValue(Text(s,0),out p))return;
            var key=Text(s,1);
            if(Text(s,2)!="1"||!ValidKey(key))return;
            if(!seen.Add(key)||key!=p.Id&&lookup.ContainsKey(key))throw new InvalidDataException();
            p.Legacy=key;
        });
    }
    static bool LocalFolder(string path){
        try{
            if(path.Length<4||!Regex.IsMatch(path,@"^[a-zA-Z]:\\")||path.IndexOf(':',2)>=0||
                path.Split('\\').Any(x=>x==".."||x=="."||x.Equals(".chatgpt-projects",StringComparison.OrdinalIgnoreCase)))return false;
            if(new DriveInfo(path.Substring(0,1)).DriveType!=DriveType.Fixed||!Directory.Exists(path))return false;
            var folder=new DirectoryInfo(path);
            if(folder.Parent==null||!String.Equals(folder.FullName.TrimEnd('\\'),path.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase))return false;
            for(var f=folder;f!=null;f=f.Parent)if(!Plain(f.FullName))return false;
            return true;
        }catch{return false;}
    }
    static List<ProjectEntry> ReadProjects(string original){
        var list=new List<ProjectEntry>();
        var lookup=new Dictionary<string,ProjectEntry>();
        WithIndex(original,db=>{
            Sql(db,"BEGIN",null);
            try{
                Sql(db,"SELECT id,name,metadata,created_at_ms,updated_at_ms FROM projects ORDER BY position,id LIMIT 2049",s=>{
                    if(list.Count>=2048)throw new InvalidDataException();
                    var p=new ProjectEntry{Id=Text(s,0),Name=Text(s,1)};
                    Guid id;
                    p.Blocked=!Guid.TryParseExact(p.Id,"D",out id)||String.IsNullOrWhiteSpace(p.Name)||p.Name.Length>512||
                        !Int64.TryParse(Text(s,3),out p.Created)||!Int64.TryParse(Text(s,4),out p.Updated);
                    try{p.Blocked|=ExternalProject(Json.Parse(Text(s,2)));}catch{p.Blocked=true;}
                    list.Add(p);lookup.Add(p.Id,p);
                });
                if(list.Count==0)return;
                ReadLegacyKeys(db,lookup);
                Sql(db,"SELECT project_id,path FROM project_roots ORDER BY project_id,position",s=>{
                    ProjectEntry p;
                    if(lookup.TryGetValue(Text(s,0),out p)){
                        if(p.Roots.Count>=64)throw new InvalidDataException();
                        p.Roots.Add(LocalPath(Text(s,1)));
                    }
                });
            }finally{Sql(db,"ROLLBACK",null);}
        });
        foreach(var p in list)
            if(!p.Blocked)p.Blocked=p.Roots.Count==0||!p.Roots.All(LocalFolder);
        return list;
    }
    static Dictionary<string,string> ReadDesktopAssignments(ProjectSettings store,List<ProjectEntry> all){
        var members=new Dictionary<string,string>();
        var projects=store.Object(ProjectList);
        var aliases=store.Aliases();
        var hosts=store.Object(MemberHosts);
        var local=all.Where(p=>!p.Blocked).ToDictionary(p=>p.Id);
        var known=local.Values.Where(p=>p.Legacy!=null).ToDictionary(p=>p.Legacy,p=>p.Id);
        var verified=new Dictionary<string,string>();
        foreach(var pair in projects){
            string key=pair.Key;
            string id=aliases.ContainsKey(key)?Json.Str(aliases,key):known.ContainsKey(key)?known[key]:key;
            var record=pair.Value as Map;
            ProjectEntry p;
            if(local.TryGetValue(id,out p)&&!store.Excluded.Contains(key)&&!store.Excluded.Contains(id)&&!ExternalProject(record)&&
                Json.Str(record,"id")==key&&CachedRoots(record)==p.RootKey)verified[key]=id;
        }
        foreach(var pair in store.Object(Memberships)){
            var link=pair.Value as Map;
            string id;
            if(store.Excluded.Contains(pair.Key)||Json.Str(hosts,pair.Key)!="local"||Json.Str(link,"projectKind")!="local"||
                Json.Str(link,"projectOrigin")!=""||
                !verified.TryGetValue(Json.Str(link,"projectId"),out id))continue;
            if(members.Count>=20000)throw new InvalidDataException();
            members[pair.Key]=id;
        }
        return members;
    }
}
}
