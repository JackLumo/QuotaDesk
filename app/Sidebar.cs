using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;

namespace QuotaDesk {
internal static partial class SessionIndex {
    // 首次运行有时会先创建空数据库。只接受已知且查明确实没有任何会话的表。
    internal static bool EmptyHistory(string root){
        try{
            foreach(string path in Directory.EnumerateFiles(root,"state_*.sqlite").Concat(Directory.EnumerateFiles(root,"thread_history_*.sqlite"))){
                string name=Path.GetFileName(path);
                string[] tables;
                if(name=="state_5.sqlite")tables=new[]{"threads"};
                else if(name=="thread_history_1.sqlite")tables=new[]{"thread_turns","thread_items"};
                else return false;
                WithDatabase(root,name,false,db=>{
                    foreach(string table in tables){
                        bool actual=false;
                        Sql(db,"SELECT 1 FROM sqlite_master WHERE type='table' AND name=?1",s=>actual=true,table);
                        if(!actual)throw new InvalidDataException();
                        Sql(db,"SELECT 1 FROM "+table+" LIMIT 1",s=>{throw new InvalidDataException();});
                    }
                });
            }
            return true;
        }catch{return false;}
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
    internal static HistoryCheck InspectForSwitch(string home,string original,string previous,string source,bool keepProjects,Func<bool> running){
        var report=new HistoryCheck{Home=home,Before=previous};
        try{
            SharedHistory.Check(home,original);
            if(!File.Exists(Path.Combine(original,"state_5.sqlite"))&&
                !Directory.EnumerateFileSystemEntries(Path.Combine(original,"sessions")).Any()&&
                !Directory.EnumerateFiles(original,"state_*.sqlite").Any()&&
                !Directory.EnumerateFiles(original,"thread_history_*.sqlite").Any()){
                report.Verified=true;
                report.Projects.Enabled=keepProjects;
                return report;
            }
            if(!Quiet(original)||running()){
                if(keepProjects){
                    report.Projects.Enabled=report.Projects.Warning=true;
                    report.Projects.Phase="等待索引写入完成";
                }
                return report;
            }
            var recent=Recent(original,false,8);
            var wanted=new HashSet<string>(recent.Select(t=>t.Id));
            if(previous!=null)wanted.Add(previous);
            wanted.UnionWith(Absent(original,FreshIds(original,DateTime.Now)));
            report.Expected=wanted.Count;
            WithIndex(original,db=>{
                var cols=Columns(db);
                var empty=cols.Contains("preview")?"length(trim(COALESCE(preview,'')))=0":"0";
                foreach(var id in wanted){
                    bool found=false;
                    Sql(db,"SELECT rollout_path,"+empty+" FROM threads WHERE id=?1 AND "+UserRows(cols),s=>{
                        found=true;
                        if(Text(s,1)=="1")report.Empty++;
                        var path=Text(s,0);
                        Action<System.Collections.Generic.Dictionary<string,object>> inspect=meta=>{
                            if(object.Equals(Json.Val(meta,"account_scoped"),true))report.Scoped++;
                        };
                        if(VerifiedFile(original,home,id,path,false,inspect)==null&&
                           (String.IsNullOrEmpty(source)||VerifiedFile(original,source,id,path,false,inspect)==null))report.UnconfirmedFiles++;
                    },id);
                    if(!found)report.Missing.Add(id);
                }
            });
            report.Verified=report.UnconfirmedFiles==0&&report.Missing.Count==0&&report.Empty==0;
        }catch{report.Verified=false;}
        if(keepProjects)PrepareProjects(original,source,report,running);
        return report;
    }
    internal static bool ReadyToDetach(string original,string home){
        try{
            bool safe=true;
            WithIndex(original,db=>Sql(db,"SELECT rollout_path FROM threads",s=>{
                if(LocalPath(Text(s,0)).StartsWith(home+"\\",StringComparison.OrdinalIgnoreCase))safe=false;
            }));
            return safe;
        }catch{return false;}
    }
}
}
