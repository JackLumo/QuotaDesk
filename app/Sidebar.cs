using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;

namespace QuotaDesk {
internal static partial class SessionIndex {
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
                        if(VerifiedFile(original,home,id,path)==null&&
                           (String.IsNullOrEmpty(source)||VerifiedFile(original,source,id,path)==null))report.UnconfirmedFiles++;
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
