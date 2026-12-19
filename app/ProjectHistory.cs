using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace QuotaDesk {
internal sealed class ProjectCheck {
    internal int Total,Added,Linked,Skipped,Kept;
    internal bool Enabled,Warning,Checked;
    internal string Phase;
    internal readonly Dictionary<string,string> Aliases=new Dictionary<string,string>();
    internal readonly Dictionary<string,string> Members=new Dictionary<string,string>();
    internal readonly HashSet<string> Visible=new HashSet<string>();
    internal readonly Dictionary<string,string> LegacyMembers=new Dictionary<string,string>();
    internal string Summary {
        get{
            if(!Enabled)return "";
            if(Warning)return "本机项目未完全核实（"+Phase+"）。";
            if(Total==0)return "";
            string text=Checked?"已核对 "+Kept+" 个本机项目。":"";
            if(Added>0)text+="补齐 "+Added+" 个项目。";
            if(Linked>0)text+="补齐 "+Linked+" 条聊天归属。";
            if(Skipped>0)text+="保留原状 "+Skipped+" 个。";
            return text;
        }
    }
    internal string Diagnostic {
        get{return " | 本机项目 "+(!Enabled?"关闭":Warning?"待核实":Checked?"已核对":"未核对")+
            (Warning?" | 阶段 "+Phase:"")+" | 登记 "+Total+" | 匹配 "+Kept+" | 补齐 "+Added+" | 补归属 "+Linked+" | 跳过 "+Skipped;}
    }
}

internal static partial class SessionIndex {
    sealed class ProjectEntry {
        internal string Id,Name,Legacy;
        internal long Created,Updated;
        internal bool Blocked;
        internal readonly List<string> Roots=new List<string>();
        internal readonly HashSet<string> Threads=new HashSet<string>();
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
    static string Unscoped(HashSet<string> cols){
        return "1"
            +(cols.Contains("creator_user_id")?" AND COALESCE(creator_user_id,'')=''":"")
            +(cols.Contains("creator_account_id")?" AND COALESCE(creator_account_id,'')=''":"")
            +(cols.Contains("account_scoped")?" AND COALESCE(account_scoped,0)=0":"");
    }
    static void CheckProjectScope(Bridge client,string original,HistoryCheck report){
        var check=report.Projects;
        var ids=new List<string>();
        WithIndex(original,false,db=>{
            var cols=Columns(db);
            if(!cols.Contains("project_id")||Unscoped(cols)=="1")return;
            Sql(db,"SELECT id FROM threads WHERE project_id IS NOT NULL AND "+UserRows(cols)+
                " AND NOT ("+Unscoped(cols)+") LIMIT 20001",s=>{
                    var id=Text(s,0);
                    if(!check.Visible.Contains(id)&&!report.Filtered.Contains(id))ids.Add(id);
                });
        });
        if(ids.Count>20000)return;
        var watch=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<ids.Count&&watch.ElapsedMilliseconds<1000;i+=100){
            var batch=ids.Skip(i).Take(100).ToArray();
            check.Visible.UnionWith(Indexed(client,batch,true));
        }
    }
    static List<ProjectEntry> ReadProjects(string original,ProjectCheck check){
        var list=new List<ProjectEntry>();
        var lookup=new Dictionary<string,ProjectEntry>();
        WithIndex(original,false,db=>{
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
                int n=0;
                var cols=Columns(db);
                Sql(db,"SELECT id,project_id,("+Unscoped(cols)+") FROM threads WHERE project_id IS NOT NULL AND "+UserRows(cols)+" LIMIT 20001",s=>{
                    if(++n>20000)throw new InvalidDataException();
                    if(Text(s,2)!="1"&&!check.Visible.Contains(Text(s,0)))return;
                    ProjectEntry p;Guid id;
                    if(lookup.TryGetValue(Text(s,1),out p)&&Guid.TryParseExact(Text(s,0),"D",out id))p.Threads.Add(Text(s,0));
                });
            }finally{Sql(db,"ROLLBACK",null);}
        });
        foreach(var p in list)
            if(!p.Blocked)p.Blocked=p.Roots.Count==0||!p.Roots.All(LocalFolder);
        return list;
    }
    static void MarkExcluded(ProjectSettings store,List<ProjectEntry> all,bool source=false){
        var saved=store.Object(ProjectList);
        var aliases=store.Aliases();
        var known=all.Where(p=>p.Legacy!=null).ToDictionary(p=>p.Legacy,p=>p.Id);
        Func<string,string> resolve=key=>aliases.ContainsKey(key)?Json.Str(aliases,key):known.ContainsKey(key)?known[key]:key;
        var excluded=new HashSet<string>(store.Excluded);
        foreach(var kv in saved)if(ExternalProject(kv.Value as Map))excluded.Add(kv.Key);
        foreach(var kv in aliases)if(excluded.Contains(kv.Key)&&kv.Value is string)excluded.Add((string)kv.Value);
        var assignments=store.Object(Memberships);
        var hosts=store.Object(MemberHosts);
        foreach(var p in all){
            if(excluded.Contains(p.Id)||p.Legacy!=null&&excluded.Contains(p.Legacy))p.Blocked=true;
            if(p.Blocked)continue;
            p.Threads.RemoveWhere(t=>{
                if(excluded.Contains(t)||store.OtherAssignments.Contains(t)&&!assignments.ContainsKey(t)||
                    hosts.ContainsKey(t)&&Json.Str(hosts,t)!="local")return true;
                if(!assignments.ContainsKey(t))return false;
                var current=Json.Obj(assignments,t);
                string key=Json.Str(current,"projectId");
                return Json.Str(current,"projectKind")!="local"||excluded.Contains(key)||resolve(key)!=p.Id;
            });
        }
        if(source){
            var rank=new Dictionary<string,int>();
            foreach(var key in store.Order()){
                var id=resolve(key);
                if(!rank.ContainsKey(id))rank.Add(id,rank.Count);
            }
            var names=saved.Where(kv=>!excluded.Contains(kv.Key)).ToLookup(kv=>resolve(kv.Key),kv=>kv);
            foreach(var p in all.Where(p=>!p.Blocked)){
                var records=names[p.Id].Take(2).ToList();
                if(records.Count!=1)continue;
                var entry=records[0].Value as Map;
                string name=Json.Val(entry,"name") as string;
                if(Json.Str(entry,"id")==records[0].Key&&CachedRoots(entry)==p.RootKey&&
                    !String.IsNullOrWhiteSpace(name)&&name.Length<=512)p.Name=name;
            }
            var sorted=all.OrderBy(p=>rank.ContainsKey(p.Id)?rank[p.Id]:Int32.MaxValue).ToArray();
            all.Clear();all.AddRange(sorted);
        }
    }
    static void ReadDesktopAssignments(ProjectSettings store,List<ProjectEntry> all,ProjectCheck check){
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
            if(local.TryGetValue(id,out p)&&!store.Excluded.Contains(key)&&!ExternalProject(record)&&
                Json.Str(record,"id")==key&&CachedRoots(record)==p.RootKey)verified[key]=id;
        }
        foreach(var pair in store.Object(Memberships)){
            var link=pair.Value as Map;
            string id;
            if(store.Excluded.Contains(pair.Key)||Json.Str(hosts,pair.Key)!="local"||Json.Str(link,"projectKind")!="local"||
                !verified.TryGetValue(Json.Str(link,"projectId"),out id))continue;
            if(check.LegacyMembers.Count>=20000)throw new InvalidDataException();
            if(!local[id].Threads.Contains(pair.Key))check.LegacyMembers[pair.Key]=id;
        }
    }
    static void IncludeDesktopAssignments(string original,List<ProjectEntry> all,ProjectCheck check){
        if(check.LegacyMembers.Count==0)return;
        var eligible=all.Where(p=>!p.Blocked).ToDictionary(p=>p.Id);
        WithIndex(original,false,db=>{
            var cols=Columns(db);
            Sql(db,"SELECT id,("+Unscoped(cols)+") FROM threads WHERE project_id IS NULL AND "+UserRows(cols)+" LIMIT 20000",s=>{
                var thread=Text(s,0);
                string id;
                ProjectEntry p;
                Guid value;
                if(check.LegacyMembers.TryGetValue(thread,out id)&&eligible.TryGetValue(id,out p)&&
                    (Text(s,1)=="1"||check.Visible.Contains(thread))&&Guid.TryParseExact(thread,"D",out value))p.Threads.Add(thread);
            });
        });
    }
    static string LocalKey(ProjectEntry p,Map saved,Map ids,ILookup<string,string> roots,ILookup<string,string> aliases,HashSet<string> native){
        var linked=aliases[p.Id].ToArray();
        if(linked.Length>1)return null;
        string key=linked.Length==1?linked[0]:saved.ContainsKey(p.Id)?p.Id:p.Legacy??p.Id;
        if(!ValidKey(key))return null;
        if(p.Legacy!=null&&p.Legacy!=key&&saved.ContainsKey(p.Legacy))return null;
        if(key!=p.Id&&saved.ContainsKey(p.Id))return null;
        if(ids.ContainsKey(key)&&Json.Str(ids,key)!=p.Id)return null;
        if(saved.ContainsKey(key)){
            var value=Json.Obj(saved,key);
            if(ExternalProject(value)||Json.Str(value,"id")!=key||CachedRoots(value)!=p.RootKey)return null;
        }else foreach(var existing in roots[p.RootKey]){
            string id=ids.ContainsKey(existing)?Json.Str(ids,existing):existing;
            if(!native.Contains(id)||id==p.Id||ExternalProject(Json.Obj(saved,existing)))return null;
        }
        return key;
    }
    static void MergeProjects(ProjectSettings target,List<ProjectEntry> all,ProjectCheck check){
        MarkExcluded(target,all);
        var saved=target.Object(ProjectList);
        var ids=target.Aliases();
        var order=target.Order();
        var assignments=target.Object(Memberships);
        var hosts=target.Object(MemberHosts);
        var roots=saved.ToLookup(kv=>CachedRoots(kv.Value as Map),kv=>kv.Key);
        var aliases=ids.Where(kv=>kv.Value is string).ToLookup(kv=>(string)kv.Value,kv=>kv.Key);
        var native=new HashSet<string>(all.Where(p=>!p.Blocked).Select(p=>p.Id));
        native.UnionWith(all.Where(p=>!p.Blocked&&p.Legacy!=null).Select(p=>p.Legacy));
        var ordered=new HashSet<string>(order);
        foreach(var p in all){
            string key=p.Blocked?null:LocalKey(p,saved,ids,roots,aliases,native);
            if(key==null||target.Excluded.Contains(key)){check.Skipped++;continue;}
            if(!saved.ContainsKey(key)){
                saved[key]=new Map{{"id",key},{"name",p.Name},{"rootPaths",p.Roots},{"createdAt",p.Created},{"updatedAt",p.Updated}};
                check.Added++;
            }
            if(!ids.ContainsKey(key))ids[key]=p.Id;
            if(ordered.Add(key))order.Add(key);
            check.Aliases.Add(p.Id,key);
            foreach(string thread in p.Threads){
                if(assignments.ContainsKey(thread)){
                    var existing=Json.Obj(assignments,thread);
                    if(Json.Str(existing,"projectKind")!="local"||Json.Str(existing,"projectId")!=key)continue;
                }else{
                    assignments[thread]=new Map{{"projectKind","local"},{"projectId",key}};
                    check.Linked++;
                }
                if(!hosts.ContainsKey(thread))hosts[thread]="local";
                check.Members.Add(thread,p.Id);
            }
        }
        target.SetOrder(order);
        check.Kept=check.Aliases.Count;
    }
    // 只补已登记的项目。缺少原生归属时要求旧侧栏的项目、目录和本机标记同时匹配。
    internal static void PrepareProjects(string original,string previous,HistoryCheck report,Func<bool> running){
        var check=report.Projects;
        check.Enabled=true;
        try{
            check.Phase="共享索引";
            if(String.Equals(original,report.Home,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
            SharedHistory.Check(report.Home,original);
            var all=ReadProjects(original,check);
            check.Total=all.Count;
            if(all.Count==0){check.Checked=true;return;}
            check.Phase="关闭状态";
            if(running())throw new IOException();
            check.Phase="原项目归属";
            if(!String.IsNullOrEmpty(previous)&&!String.Equals(previous,report.Home,StringComparison.OrdinalIgnoreCase)){
                ProjectStore(previous,store=>{
                    MarkExcluded(store,all,true);
                    ReadDesktopAssignments(store,all,check);
                });
                IncludeDesktopAssignments(original,all,check);
            }
            check.Phase="目标配置";
            ProjectStore(report.Home,store=>MergeProjects(store,all,check),()=>!running());
        }catch{
            check.Warning=true;check.Added=0;check.Linked=0;check.Kept=0;
            check.Aliases.Clear();check.Members.Clear();
        }
    }
    static bool ProjectMatches(string original,HistoryCheck report){
        var check=report.Projects;
        var current=ReadProjects(original,check);
        IncludeDesktopAssignments(original,current,check);
        var list=current.ToDictionary(p=>p.Id);
        bool ok=true;
        ProjectStore(report.Home,store=>{
            var saved=store.Object(ProjectList);var ids=store.Aliases();
            var order=new HashSet<string>(store.Order());
            var assignments=store.Object(Memberships);var hosts=store.Object(MemberHosts);
            foreach(var pair in check.Aliases){
                ProjectEntry p;
                var existing=Json.Obj(saved,pair.Value);
                if(!list.TryGetValue(pair.Key,out p)||p.Blocked||ExternalProject(existing)||Json.Str(existing,"id")!=pair.Value||
                   store.Excluded.Contains(pair.Key)||store.Excluded.Contains(pair.Value)||
                   Json.Str(ids,pair.Value)!=p.Id||CachedRoots(existing)!=p.RootKey||!order.Contains(pair.Value)){ok=false;break;}
            }
            foreach(var pair in check.Members){
                var link=Json.Obj(assignments,pair.Key);
                ProjectEntry p;
                if(!list.TryGetValue(pair.Value,out p)||!p.Threads.Contains(pair.Key)||store.Excluded.Contains(pair.Key)||
                    Json.Str(link,"projectKind")!="local"||Json.Str(link,"projectId")!=check.Aliases[pair.Value]||
                    Json.Str(hosts,pair.Key)!="local"){ok=false;break;}
            }
        });
        return ok;
    }
    internal static void CheckProjectsAfterStart(string original,HistoryCheck report){
        var check=report.Projects;
        if(!check.Enabled||check.Warning||check.Checked){check.Visible.Clear();check.LegacyMembers.Clear();return;}
        check.Phase="启动后复查";
        for(int pass=0;pass<3;pass++){
            try{
                if(ProjectMatches(original,report)){check.Checked=true;break;}
            }catch{}
            if(pass<2)System.Threading.Thread.Sleep(180);
        }
        check.Warning=!check.Checked;
        check.Aliases.Clear();check.Members.Clear();check.Visible.Clear();check.LegacyMembers.Clear();
    }
}
}
