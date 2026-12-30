using System;
using System.IO;
using System.Linq;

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
                WithDatabase(root,name,db=>{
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
