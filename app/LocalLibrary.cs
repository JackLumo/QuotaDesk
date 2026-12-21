using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Text;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace QuotaDesk {
internal sealed class LocalLibrary {
    internal readonly List<LocalTask> Tasks;
    internal readonly Dictionary<string,string> Projects=new Dictionary<string,string>();
    internal int UnreadableProfiles,Conflicts;
    internal LocalLibrary(List<LocalTask> tasks){Tasks=tasks;}
    internal List<LocalTask> Filter(string query,bool archives){
        query=(query??"").Trim();
        return Tasks.Where(t=>(archives||!t.Archived)&&(query.Length==0||
            ((t.Name??"")+"\n"+(t.ProjectName??"")).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0)).ToList();
    }
    internal string Diagnostic {
        get{return " | 本机用户会话 "+Tasks.Count+" | 归档 "+Tasks.Count(t=>t.Archived)+
            " | 账号限定 "+Tasks.Count(t=>t.Scoped)+" | 文件待核对 "+Tasks.Count(t=>!t.FileVerified)+
            " | 目录项目 "+Projects.Count+" | 归属冲突 "+Conflicts+" | 未读配置 "+UnreadableProfiles;}
    }
}
internal static partial class SessionIndex {
    static bool MatchesOwner(Map meta,Entry account){
        if(account==null||!account.Authorized||String.IsNullOrEmpty(account.UserId))return false;
        var user=Json.Str(meta,"creator_user_id");
        var workspace=Json.Str(meta,"creator_account_id");
        return user==account.UserId&&(workspace==""||String.Equals(workspace,account.AccountId,StringComparison.OrdinalIgnoreCase));
    }
    static bool Interactive(Map meta){
        string source=Json.Str(meta,"source"),kind=Json.Str(meta,"thread_source");
        return !object.Equals(Json.Val(meta,"attached_thread"),true)&&
            (source==""||source=="vscode"||source=="cli")&&(kind==""||kind=="user");
    }
    static void CheckHeader(string original,string home,LocalTask task,Entry account){
        Map meta=null;
        var logical=VerifiedFile(original,home,task.Id,task.Path,false,h=>meta=h,task.Archived);
        task.CheckedFile=true;
        if(logical==null||meta==null||!Interactive(meta))return;
        task.FileVerified=true;
        task.Scoped=object.Equals(Json.Val(meta,"account_scoped"),true)&&
            (Json.Str(meta,"creator_user_id")!=""||Json.Str(meta,"creator_account_id")!="");
        task.Own=MatchesOwner(meta,account);
    }
    // 将旧界面的明确归属合并到本机视图，绝不凭工作目录或同名项目认领会话。
    static void CollectMemberships(string original,IEnumerable<string> homes,string active,LocalLibrary library,CancellationToken stop){
        List<ProjectEntry> projects;
        try{projects=ReadProjects(original,new ProjectCheck(),true);}
        catch{
            library.UnreadableProfiles++;
            foreach(var task in library.Tasks)if(!String.IsNullOrEmpty(task.Project))task.UnsafeProject=true;
            return;
        }
        var members=new Dictionary<string,string>();
        var conflict=new HashSet<string>();
        var standalone=new HashSet<string>();
        var invalid=new HashSet<string>();
        var blocked=new HashSet<string>();
        var known=projects.Where(p=>!p.Blocked).ToDictionary(p=>p.Id);
        var labels=new Dictionary<string,string>();
        foreach(var h in homes.Where(h=>!String.IsNullOrEmpty(h)).Distinct(StringComparer.OrdinalIgnoreCase)){
            stop.ThrowIfCancellationRequested();
            try{
                if(!Directory.Exists(h)||Profiles.Retired(h))continue;
                ProjectStore(h,store=>{
                    var check=new ProjectCheck();
                    ReadDesktopAssignments(store,projects,check);
                    var names=store.Object(ProjectList);
                    var ids=store.Aliases();
                    var links=store.Object(Memberships);
                    var hosts=store.Object(MemberHosts);
                    foreach(var id in store.Excluded)standalone.Add(id);
                    foreach(var link in links)if(!check.LegacyMembers.ContainsKey(link.Key))invalid.Add(link.Key);
                    foreach(var host in hosts)if((host.Value as string)!="local")invalid.Add(host.Key);
                    foreach(var member in check.LegacyMembers){
                        string before;
                        if(members.TryGetValue(member.Key,out before)&&before!=member.Value)conflict.Add(member.Key);
                        else members[member.Key]=member.Value;
                    }
                    if(!String.Equals(h,active,StringComparison.OrdinalIgnoreCase))return;
                    foreach(var p in known.Values){
                        if(store.Excluded.Contains(p.Id)||p.Legacy!=null&&store.Excluded.Contains(p.Legacy))blocked.Add(p.Id);
                    }
                    foreach(var pair in names){
                        var item=pair.Value as Map;
                        var id=Json.Str(ids,pair.Key);
                        if(id=="")id=pair.Key;
                        ProjectEntry p;
                        if(!known.TryGetValue(id,out p))continue;
                        if(store.Excluded.Contains(pair.Key)||ExternalProject(item)||Json.Str(item,"id")!=pair.Key||CachedRoots(item)!=p.RootKey){
                            blocked.Add(id);continue;
                        }
                        string name=Json.Str(item,"name").Replace('\r',' ').Replace('\n',' ').Trim();
                        if(name.Length>0&&name.Length<=512)labels[id]=name;
                    }
                });
            }catch{library.UnreadableProfiles++;}
        }
        foreach(var p in known.Values)if(!blocked.Contains(p.Id))
            library.Projects.Add(p.Id,labels.ContainsKey(p.Id)?labels[p.Id]:p.Name);
        foreach(var task in library.Tasks){
            string project;
            bool hasLink=members.TryGetValue(task.Id,out project);
            bool native=!String.IsNullOrEmpty(task.Project);
            bool conflicting=conflict.Contains(task.Id)||invalid.Contains(task.Id)||
                (hasLink||native)&&standalone.Contains(task.Id)||hasLink&&native&&task.Project!=project;
            if(conflicting){
                library.Conflicts++;task.UnsafeProject=true;continue;
            }
            if(!hasLink&&!native)continue;
            if(native)project=task.Project;
            string label;
            if(!library.Projects.TryGetValue(project,out label)){
                task.UnsafeProject=true;continue;
            }
            task.Project=project;task.ProjectName=label;
        }
    }
    internal static LocalLibrary Library(string original,Entry active,IEnumerable<string> homes,CancellationToken stop){
        stop.ThrowIfCancellationRequested();
        string home=active==null?null:active.Home;
        if(!File.Exists(Path.Combine(original,"state_5.sqlite"))){
            if(!Directory.Exists(original)||EmptyHistory(original)&&SharedHistory.EmptyOrMissing(Path.Combine(original,"sessions"))&&
                SharedHistory.EmptyOrMissing(Path.Combine(original,"archived_sessions")))return new LocalLibrary(new List<LocalTask>());
            throw new IOException();
        }
        var library=new LocalLibrary(Recent(original,true,-1,false,false,true));
        foreach(var task in library.Tasks){
            stop.ThrowIfCancellationRequested();
            CheckHeader(original,home,task,active);
        }
        CollectMemberships(original,new[]{original,home}.Concat(homes??new string[0]),home,library,stop);
        return library;
    }
    static string ReadMessage(Map obj){
        if(Json.Str(obj,"type")=="agentMessage")return Json.Val(obj,"text") as string;
        if(Json.Str(obj,"type")!="userMessage")return null;
        var parts=Json.Val(obj,"content") as IList;
        if(parts==null)return null;
        return String.Join("\n",parts.Cast<object>().OfType<Map>().Where(x=>Json.Str(x,"type")=="text")
            .Select(x=>Json.Val(x,"text") as string).Where(x=>!String.IsNullOrWhiteSpace(x)));
    }
    // 仅在用户点击查看后加载文本，不运行命令、不渲染 HTML、不跟随附件链接。
    internal static string CachedText(string original,LocalTask task){
        Guid id;
        if(task==null||!Guid.TryParseExact(task.Id,"D",out id))throw new InvalidDataException();
        bool found=false;
        WithIndex(original,db=>{
            var cols=Columns(db);
            Sql(db,"SELECT rollout_path FROM threads WHERE id=?1 AND "+UserRows(cols,true),
                s=>found=String.Equals(LogicalPath(Text(s,0)),LogicalPath(task.Path),StringComparison.OrdinalIgnoreCase),task.Id);
        });
        if(!found)throw new InvalidDataException();
        var text=new StringBuilder();int count=0;bool partial=false;
        WithDatabase(original,"thread_history_1.sqlite",false,db=>{
            Sql(db,"SELECT item_type,CASE WHEN length(item_json)<=524288 THEN item_json END FROM thread_items "+
                "WHERE thread_id=?1 AND item_type IN ('userMessage','agentMessage') ORDER BY rollout_ordinal LIMIT 1001",s=>{
                    if(++count>1000||text.Length>=1000000){partial=true;return;}
                    try{
                        var obj=Json.Parse(Text(s,1));
                        if(Json.Str(obj,"type")!=Text(s,0)){partial=true;return;}
                        string message=ReadMessage(obj);
                        if(String.IsNullOrWhiteSpace(message)){partial=true;return;}
                        text.AppendLine(Text(s,0)=="userMessage"?"你":"助手");
                        text.AppendLine(message.Trim()).AppendLine();
                    }catch(ArgumentException){partial=true;}catch(InvalidOperationException){partial=true;}
                },task.Id);
        });
        if(text.Length==0)return "这条会话没有可显示的本机文字缓存。";
        if(partial)text.AppendLine("部分内容过长、缺失或格式不受支持，已略过。");
        return text.ToString().TrimEnd();
    }
}
}
