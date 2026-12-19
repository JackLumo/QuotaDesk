using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace QuotaDesk {
internal sealed class LocalTask {
    internal string Id,Path,Name,Project,ProjectName;
    internal long Modified;
    internal bool Empty;
    internal string DateLabel {
        get{
            if(Modified<=0||Modified>253402300799999L)return "时间未知";
            return new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddMilliseconds(Modified).ToLocalTime().ToString("yyyy-MM-dd HH:mm");
        }
    }
}
internal sealed class HistoryCheck {
    internal string Before,Home,SidebarSection,SidebarThread,LatestProject;
    internal readonly ProjectCheck Projects=new ProjectCheck();
    internal SidebarResult Sidebar;
    internal bool SidebarFiltered;
    internal int Repaired,Expected,Recovered,UnconfirmedFiles;
    internal bool Verified,ScopeChecked;
    internal readonly HashSet<string> Missing=new HashSet<string>();
    internal readonly HashSet<string> Filtered=new HashSet<string>();
    internal string Diagnostic {
        get{return "QuotaDesk "+typeof(HistoryCheck).Assembly.GetName().Version.ToString(3)+
            " | 近期任务 "+Expected+" | 补回预览 "+Repaired+" | 新入索引 "+Recovered+
            " | 索引列表缺少 "+Missing.Count+" | 原文件未核实 "+UnconfirmedFiles+
            " | 账号筛选差异 "+(ScopeChecked?Filtered.Count.ToString():"未核实")+
            " | 核对"+(Verified?"通过":"未完成")+" | 侧栏 "+Sidebar+Projects.Diagnostic;}
    }
    internal string Summary {
        get{
            string message=Projects.Summary;
            if(!String.IsNullOrEmpty(LatestProject)&&Sidebar!=SidebarResult.Unconfirmed)message+="最新任务仍归原项目。";
            if(Sidebar==SidebarResult.Pinned)message+="最近的独立聊天已在本机「置顶」列表核实。";
            if(Sidebar==SidebarResult.Grouped)message+="最近任务已在原侧栏分组核实。";
            if(Sidebar==SidebarResult.Unpinned)message+="已保留你对最近任务的取消置顶操作。";
            if(Sidebar==SidebarResult.Unconfirmed)message+="未能确认最近任务的侧栏位置。";
            if(Sidebar==SidebarResult.Empty)message+="暂无可置顶的桌面任务。";
            if(SidebarFiltered)message+="仅显示当前账号时，该任务可能隐藏。";
            if(Missing.Count!=0)return message+Missing.Count+" 个近期任务未进入索引列表。";
            if(!Verified)return message+"近期任务未完全核实。";
            if(message!="")return message;
            if(Filtered.Count!=0)return "按当前账号筛选会隐藏 "+Filtered.Count+" 个近期任务。";
            if(Repaired>0)return "已修复 "+Repaired+" 个任务预览。";
            return "已核对近期任务索引。";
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
    static string UserRows(HashSet<string> cols){
        return "archived=0"
            +(cols.Contains("attached_thread_parent_id")?" AND attached_thread_parent_id IS NULL":"")
            +(cols.Contains("thread_source")?" AND COALESCE(thread_source,'') IN ('user','')":"")
            +(cols.Contains("source")?" AND source IN ('cli','vscode')":"");
    }
    internal static List<LocalTask> Recent(string original,bool names,int count,bool desktopOnly=false,bool independent=false){
        var tasks=new List<LocalTask>();
        WithIndex(original,false,db=>{
            var c=Columns(db);
            var stamp=c.Contains("updated_at_ms")?"updated_at_ms":c.Contains("updated_at")?"updated_at*1000":"NULL";
            if(c.Contains("recency_at_ms"))stamp="COALESCE(recency_at_ms,"+stamp+")";
            var label=names&&c.Contains("name")?"substr(name,1,120)":"NULL";
            var empty=c.Contains("preview")?"COALESCE(preview,'')=''":"0";
            var desktop=desktopOnly?" AND source='vscode'":"";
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
            Sql(db,"SELECT id,rollout_path,"+stamp+" AS last_used,"+label+","+empty+","+project+","+projectName+
                " FROM threads WHERE "+UserRows(c)+desktop+
                " ORDER BY last_used DESC,id DESC LIMIT ?1",s=>{
                    var id=Text(s,0);Guid guid;long milliseconds;
                    if(!Guid.TryParseExact(id,"D",out guid))return;
                    long.TryParse(Text(s,2),out milliseconds);
                    tasks.Add(new LocalTask{Id=id,Path=Text(s,1),Modified=milliseconds,Project=Text(s,5),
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
            foreach(var f in new DirectoryInfo(day).EnumerateFiles("rollout-*.jsonl")){
                if(--budget<0)break;
                if((f.Attributes&FileAttributes.ReparsePoint)==0)files.Add(f);
            }
        }
        foreach(var f in files.OrderByDescending(x=>x.LastWriteTimeUtc).Take(12)){
            var match=Relative.Match(f.FullName.Substring(root.Length+1));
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
            WithIndex(root,false,db=>{
                foreach(var id in missing.ToArray())
                    Sql(db,"SELECT id FROM threads WHERE id=?1",s=>missing.Remove(Text(s,0)),id);
            });
        return missing;
    }
    static string VerifiedFile(string original,string home,string id,string path){
        if(String.IsNullOrEmpty(path))return null;
        try{
            return Resolve(original,original,id,path)??(home==null?null:Resolve(home,original,id,path));
        }catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}
    }
    static bool SamePath(string original,string home,string expected,string other){
        var path=LocalPath(other);
        if(path.StartsWith(home+"\\",StringComparison.OrdinalIgnoreCase))
            path=original+path.Substring(home.Length);
        return String.Equals(expected,path,StringComparison.OrdinalIgnoreCase);
    }
    static IEnumerable<Map> List(Bridge client,object query){
        var response=client.Call("thread/list",query,4);
        var items=Json.Val(response,"data") as IList;
        if(items==null)throw new IOException();
        foreach(var item in items){
            var t=item as Map;Guid id;
            if(t==null||!Guid.TryParseExact(Json.Str(t,"id"),"D",out id))throw new IOException();
            yield return t;
        }
    }
    static HashSet<string> Indexed(Bridge client,string[] ids,bool scoped){
        var query=new{archived=false,limit=ids.Length,modelProviders=new string[0],useStateDbOnly=true,
                      includedThreadIds=ids,currentAccountOnly=scoped};
        var items=new HashSet<string>(List(client,query).Select(t=>Json.Str(t,"id")));
        if(!items.IsSubsetOf(ids))throw new IOException();
        return items;
    }
    static int Unverified(string root,string home,HashSet<string> visible){
        var todo=new HashSet<string>(visible);
        WithIndex(root,false,db=>{
            foreach(var id in visible)
                Sql(db,"SELECT rollout_path FROM threads WHERE archived=0 AND id=?1",s=>{
                    if(VerifiedFile(root,home,id,Text(s,0))!=null)todo.Remove(id);
                },id);
        });
        return todo.Count;
    }
    static int RepairEmpty(string original,string home,List<LocalTask> tasks,Map[] scan){
        var fixes=new List<string[]>();
        foreach(var row in tasks.Where(t=>t.Empty)){
            var canonical=VerifiedFile(original,home,row.Id,row.Path);
            if(canonical==null)continue;
            var hit=scan.FirstOrDefault(t=>Json.Str(t,"id")==row.Id&&
                SamePath(original,home,canonical,Json.Str(t,"path")));
            string preview=Json.Str(hit,"preview");
            if(String.IsNullOrWhiteSpace(preview)||preview.IndexOf('\0')>=0)preview="";
            if(preview.Length>512)preview=preview.Substring(0,Char.IsHighSurrogate(preview[511])?511:512);
            fixes.Add(new[]{row.Id,row.Path,preview});
        }
        if(fixes.Count==0)return 0;
        int repaired=0;
        WithIndex(original,true,db=>{
            var c=Columns(db);
            string fallback=c.Contains("first_user_message")?"substr(first_user_message,1,512)":"NULL";
            var value="COALESCE(NULLIF(?3,''),"+fallback+")";
            // 只补空预览，保留原文件、归属、项目、标题和活动时间。
            string update="UPDATE threads SET preview="+value+" WHERE id=?1 AND rollout_path=?2 AND "+
                UserRows(c)+" AND COALESCE(preview,'')='' AND length(trim("+value+"))>0";
            Transaction(db,()=>{
                foreach(var change in fixes){
                    Sql(db,update,null,change);
                    Sql(db,"SELECT changes()",s=>{if(Text(s,0)=="1")repaired++;});
                }
            });
        });
        return repaired;
    }
    static bool Quiet(string root){
        var db=Path.Combine(root,"state_5.sqlite");
        var files=new[]{db,db+"-wal",Path.Combine(root,"thread_history_1.sqlite-wal")};
        var last=files.Select(File.GetLastWriteTimeUtc).ToArray();
        int stable=0;
        for(int i=0;i<10;i++){
            Thread.Sleep(125);
            var stamps=files.Select(File.GetLastWriteTimeUtc).ToArray();
            stable=last.SequenceEqual(stamps)?stable+1:0;
            if(stable>=2)return true;
            last=stamps;
        }
        return false;
    }
    internal static HistoryCheck Prepare(string home,string original,string[] homes,string cli,string previous,SidebarSettings sidebar=null,string sourceHome=null,bool keepProjects=false){
        var report=new HistoryCheck{Before=previous,Home=home};
        if(sidebar!=null&&sidebar.Enabled)report.Sidebar=SidebarResult.Unconfirmed;
        try{
            SharedHistory.Check(home,original);
            bool quiet=Quiet(original);
            if(!quiet)return report;
            var notIndexed=Absent(original,FreshIds(original,DateTime.Now));
            Normalize(original,homes,home);
            using(var timeout=new CancellationTokenSource(8000))
            using(var client=new Bridge(cli,home,timeout.Token,HomeMode.History,original)){
                var expected=new HashSet<string>();
                if(previous!=null)expected.Add(previous);
                expected.UnionWith(notIndexed);
                for(int pass=0;pass<2;pass++){
                    if(pass!=0)Thread.Sleep(220);
                    var scan=List(client,new{archived=false,limit=32,sortKey=pass==0?"updated_at":"created_at",
                        sortDirection="desc",modelProviders=new string[0],useStateDbOnly=false}).ToArray();
                    if(pass==0){
                        foreach(var id in Absent(original,notIndexed).Take(3)){
                            try{client.Call("thread/read",new{threadId=id,includeTurns=false},2);}
                            catch(Problem){}
                        }
                    }
                    Normalize(original,homes,home);
                    var recent=Recent(original,false,32);
                    var latest=BeforeSwitch(original);
                    if(latest!=null)expected.Add(latest);
                    foreach(var t in recent.Take(8))expected.Add(t.Id);
                    foreach(var t in scan.Take(8))expected.Add(Json.Str(t,"id"));
                    if(expected.Count==0){
                        report.Verified=scan.Length==0&&recent.Count==0;
                        break;
                    }
                    report.Repaired+=RepairEmpty(original,home,recent,scan);
                    var ids=expected.ToArray();
                    report.Expected=ids.Length;
                    var visible=Indexed(client,ids,false);
                    report.Recovered=notIndexed.Count(id=>visible.Contains(id));
                    report.Missing.Clear();
                    foreach(var id in expected)if(!visible.Contains(id))report.Missing.Add(id);
                    report.UnconfirmedFiles=Unverified(original,home,visible);
                    report.Verified=report.Missing.Count==0&&report.UnconfirmedFiles==0;
                    if(!report.Verified&&pass==0)continue;
                    if(visible.Count!=0){
                        try{
                            var scoped=Indexed(client,ids,true);
                            if(keepProjects)report.Projects.Visible.UnionWith(scoped);
                            report.Filtered.UnionWith(visible.Except(scoped));
                            report.ScopeChecked=true;
                        }catch(Problem){}
                    }
                    break;
                }
                if(sidebar!=null)UpdateSidebar(client,original,report,sidebar,sourceHome);
                if(keepProjects&&report.ScopeChecked)try{CheckProjectScope(client,original,report);}catch{}
            }
        }catch{report.Verified=false;}
        return report;
    }
    internal static bool ReadyToDetach(string original,string home){
        try{
            Normalize(original,new[]{home});
            bool safe=true;
            WithIndex(original,false,db=>{
                Sql(db,"SELECT rollout_path FROM threads WHERE archived=0 AND instr(rollout_path,?1)=0",
                    row=>{
                        var path=LocalPath(Text(row,0));
                        if(path.StartsWith(home+"\\",StringComparison.OrdinalIgnoreCase))safe=false;
                    },original+"\\");
            });
            return safe;
        }catch{return false;}
    }
}
}
