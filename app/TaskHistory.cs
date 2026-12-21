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
internal sealed class HistoryCheck {
    internal string Before,Home;
    internal readonly ProjectCheck Projects=new ProjectCheck();
    internal int Expected,UnconfirmedFiles,Empty,Scoped;
    internal bool Verified;
    internal readonly HashSet<string> Missing=new HashSet<string>();
    internal string Diagnostic {
        get{return "QuotaDesk "+typeof(HistoryCheck).Assembly.GetName().Version.ToString(3)+
            " | 只读核对 "+(Verified?"通过":"未完成")+" | 近期任务 "+Expected+" | 索引缺少 "+Missing.Count+
            " | 空预览 "+Empty+" | 文件未核实 "+UnconfirmedFiles+" | 账号限定 "+Scoped+Projects.Diagnostic;}
    }
    internal string Summary {
        get{
            string message=Projects.Summary;
            if(Scoped>0)message+="近期有 "+Scoped+" 条会话受账号筛选，可在「本机任务」查看。";
            if(!Verified)return message+"近期任务未完全核实，原记录已保留。";
            if(message!="")return message;
            return "已只读核对本机任务。";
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
    internal static string BeforeSwitch(string original){
        try{return Recent(original,false,1,true).Select(t=>t.Id).FirstOrDefault();}catch{return null;}
    }
    // 刚创建的任务可能尚无索引行。只取近期交互任务的编号，文件选择交给官方客户端。
    static IEnumerable<string> FreshIds(string root,DateTime today){
        string sessions=Path.Combine(root,"sessions");
        if(!Plain(root)||!Directory.Exists(sessions)||!Plain(sessions))yield break;
        var files=new List<FileInfo>();
        int budget=2048;
        for(int offset=0;offset>=-2;offset--){
            string day=Path.Combine(sessions,today.AddDays(offset).ToString(@"yyyy\\MM\\dd",System.Globalization.CultureInfo.InvariantCulture));
            bool valid=true;
            for(string d=day;d!=sessions;d=Path.GetDirectoryName(d)){
                if(!Directory.Exists(d)||!Plain(d)){valid=false;break;}
            }
            if(!valid)continue;
            foreach(var f in new DirectoryInfo(day).EnumerateFiles("rollout-*.jsonl*")){
                if(--budget<0)break;
                if(!f.Name.EndsWith(".jsonl",StringComparison.OrdinalIgnoreCase)&&
                   (!f.Name.EndsWith(".jsonl.zst",StringComparison.OrdinalIgnoreCase)||File.Exists(LogicalPath(f.FullName))))continue;
                if((f.Attributes&FileAttributes.ReparsePoint)==0)files.Add(f);
            }
        }
        foreach(var f in files.OrderByDescending(x=>x.LastWriteTimeUtc).Take(12)){
            var match=Relative.Match(LogicalPath(f.FullName).Substring(root.Length+1));
            Guid guid;
            if(!match.Success||!Guid.TryParseExact(match.Groups[1].Value,"D",out guid))continue;
            var id=guid.ToString("D");
            Map meta;
            try{meta=Header(f.FullName,id);}catch(IOException){continue;}catch(UnauthorizedAccessException){continue;}
            if(meta==null||object.Equals(Json.Val(meta,"attached_thread"),true))continue;
            var source=Json.Val(meta,"source") as string;
            var kind=Json.Str(meta,"thread_source");
            if((source=="vscode"||source=="cli")&&(kind==""||kind=="user"))yield return id;
        }
    }
    static HashSet<string> Absent(string root,IEnumerable<string> ids){
        var missing=new HashSet<string>(ids);
        if(missing.Count>0&&File.Exists(Path.Combine(root,"state_5.sqlite")))
            WithIndex(root,db=>{
                foreach(var id in missing.ToArray())
                    Sql(db,"SELECT id FROM threads WHERE id=?1",s=>missing.Remove(Text(s,0)),id);
            });
        return missing;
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
