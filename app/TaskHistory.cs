using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace QuotaDesk {
internal sealed class LocalTask {
    internal string Id,Path,Name,Project,ProjectName;
    internal long Modified;
    internal bool Empty,Archived,FileVerified,CheckedFile,Scoped,Own,UnsafeProject;
    internal string DateLabel {
        get{
            if(Modified<=0||Modified>253402300799999L)return "时间未知";
            return new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddMilliseconds(Modified).ToLocalTime().ToString("yyyy-MM-dd HH:mm");
        }
    }
}
internal static partial class SessionIndex {
    static HashSet<string> Columns(IntPtr db){
        var cols=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Sql(db,"PRAGMA table_info(threads)",s=>cols.Add(Text(s,1)));
        if(!cols.IsSupersetOf(new[]{"id","archived","rollout_path"}))throw new IOException();
        return cols;
    }
    static string UserRows(HashSet<string> cols,bool includeArchived=false){
        return (includeArchived?"archived IN (0,1)":"archived=0")
            +(cols.Contains("attached_thread_parent_id")?" AND attached_thread_parent_id IS NULL":"")
            +(cols.Contains("thread_source")?" AND COALESCE(thread_source,'') IN ('user','')":"")
            +(cols.Contains("source")?" AND source IN ('cli','vscode')":"");
    }
    internal static List<LocalTask> Recent(string original,bool names,int count,bool desktopOnly=false,bool independent=false,bool includeArchived=false){
        var tasks=new List<LocalTask>();
        WithIndex(original,db=>{
            var c=Columns(db);
            var stamp=c.Contains("updated_at_ms")?"updated_at_ms":c.Contains("updated_at")?"updated_at*1000":"NULL";
            if(c.Contains("recency_at_ms"))stamp="COALESCE(recency_at_ms,"+stamp+")";
            var label=names&&c.Contains("name")?"NULLIF(trim(name),'')":"NULL";
            if(names&&c.Contains("title"))label="COALESCE("+label+",title)";
            label="substr("+label+",1,120)";
            var empty=c.Contains("preview")?"COALESCE(preview,'')=''":"0";
            var desktop=desktopOnly&&c.Contains("source")?" AND source='vscode'":"";
            var project=c.Contains("project_id")?"project_id":"NULL";
            var projectName="NULL";
            if(names&&c.Contains("project_id")){
                var cols=new HashSet<string>();
                Sql(db,"PRAGMA table_info(projects)",s=>cols.Add(Text(s,1)));
                if(cols.Contains("id")&&cols.Contains("name"))
                    projectName="(SELECT substr(p.name,1,96) FROM projects p WHERE p.id=threads.project_id)";
            }
            if(independent)desktop+=" AND COALESCE("+project+",'')=''";
            if(desktopOnly&&c.Contains("preview")&&c.Contains("first_user_message"))
                desktop+=" AND (length(trim(COALESCE(preview,'')))>0 OR length(trim(COALESCE(first_user_message,'')))>0)";
            Sql(db,"SELECT id,rollout_path,"+stamp+" AS last_used,"+label+","+empty+","+project+","+projectName+",archived"+
                " FROM threads WHERE "+UserRows(c,includeArchived)+desktop+
                " ORDER BY last_used DESC,id DESC LIMIT ?1",s=>{
                    var id=Text(s,0);Guid guid;long milliseconds;
                    if(!Guid.TryParseExact(id,"D",out guid))return;
                    long.TryParse(Text(s,2),out milliseconds);
                    tasks.Add(new LocalTask{Id=id,Path=Text(s,1),Modified=milliseconds,Project=Text(s,5),Archived=Text(s,7)=="1",
                        ProjectName=Text(s,6).Replace('\n',' ').Replace('\r',' ').Trim(),
                        Name=Text(s,3).Replace('\n',' ').Replace('\r',' ').Trim(),Empty=Text(s,4)=="1"});
                },count.ToString(System.Globalization.CultureInfo.InvariantCulture));
        });
        return tasks;
    }
    static string VerifiedFile(string original,string home,string id,string path,bool sharedOnly=false,Action<Map> inspect=null,bool archived=false,string profiles=null){
        if(String.IsNullOrEmpty(path))return null;
        try{
            if(profiles==null)profiles=LocalProfiles.Folder;
            var file=Resolve(original,original,id,path,sharedOnly,inspect,archived);
            if(file!=null)return file;
            var local=LocalPath(path);
            if(home==null||!local.StartsWith(home+"\\",StringComparison.OrdinalIgnoreCase)){
                if(!local.StartsWith(profiles+"\\",StringComparison.OrdinalIgnoreCase))return null;
                var key=local.Substring(profiles.Length+1).Split('\\')[0];
                if(!Desktop.Valid(key))return null;
                home=Path.Combine(profiles,key);
            }
            var link=Path.Combine(home,archived?"archived_sessions":"sessions");
            if(!Directory.Exists(link)||Plain(link)){
                // 旧版可能已解绑空归档目录。仅只读核对共享原件，不修写路径或打开归档。
                if(!archived||sharedOnly||!Directory.Exists(home)||!Plain(home)||
                    !String.Equals(Path.GetDirectoryName(home),profiles,StringComparison.OrdinalIgnoreCase)||
                    !Desktop.Valid(Path.GetFileName(home))||!Plain(profiles)||
                    !SharedHistory.EmptyOrMissing(link))return null;
                return Resolve(home,original,id,path,false,inspect,true);
            }
            try{SharedHistory.Check(home,original);}catch(Problem){return null;}
            return Resolve(home,original,id,path,sharedOnly,inspect,archived);
        }catch(Problem){return null;}catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}
    }
    static bool SamePath(string original,string home,string expected,string other){
        var path=LogicalPath(other);
        if(home!=null&&path.StartsWith(home+"\\",StringComparison.OrdinalIgnoreCase))
            path=original+path.Substring(home.Length);
        else if(path.StartsWith(LocalProfiles.Folder+"\\",StringComparison.OrdinalIgnoreCase)){
            var key=path.Substring(LocalProfiles.Folder.Length+1).Split('\\')[0];
            if(!Desktop.Valid(key))return false;
            path=original+path.Substring(LocalProfiles.Folder.Length+1+key.Length);
        }
        return String.Equals(expected,path,StringComparison.OrdinalIgnoreCase);
    }
}
}
