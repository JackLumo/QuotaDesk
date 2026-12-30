using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace QuotaDesk {
internal static partial class SessionIndex {
    // Only synthetic databases created by the test suite may be opened writable.
    static void WithDatabase(string root,string name,bool write,Action<IntPtr> action){
        if(!write){WithDatabase(root,name,action);return;}
        var file=Path.GetFullPath(Path.Combine(root,name));
        if(!file.StartsWith(Directory.GetCurrentDirectory()+"\\",StringComparison.OrdinalIgnoreCase)||!File.Exists(file))
            throw new InvalidDataException("unexpected fixture path");
        ProjectDb(file,action);
    }
    static void WithIndex(string original,bool write,Action<IntPtr> action){
        WithDatabase(original,"state_5.sqlite",write,action);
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
    const string PinnedSection="01984de2-8f74-7c91-a3b2-5c5e937cf318";
    sealed class Placement {
        internal string Id,Section,Entered,Position,Project;
        internal string Stamp {
            get{return Section==PinnedSection&&Entered!=""&&Position!=""?Id+" "+Entered+" "+Position:null;}
        }
    }
    static Placement PlacementOf(string root,string id){
        Placement found=null;
        WithIndex(root,false,db=>{
            var cols=Columns(db);
            string project=cols.Contains("project_id")?"project_id":"NULL";
            Sql(db,"SELECT thread_section_id,section_entered_at_ms,section_position,"+project+" FROM threads WHERE "+
                UserRows(cols)+" AND source='vscode' AND id=?1 AND COALESCE(is_pinned,0)=0",s=>{
                    found=new Placement{Id=id,Section=Text(s,0),Entered=Text(s,1),Position=Text(s,2),Project=Text(s,3)};
                },id);
        });
        return found;
    }
    static string HistoryDigest(string original){
        using(var sha=System.Security.Cryptography.SHA256.Create()){
            var parts=new List<string>();
            foreach(string name in new[]{"state_5.sqlite","state_5.sqlite-wal","thread_history_1.sqlite","thread_history_1.sqlite-wal"}){
                string file=Path.Combine(original,name);
                if(File.Exists(file))using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
                    parts.Add(name+"="+Convert.ToBase64String(sha.ComputeHash(stream)));
            }
            return String.Join("|",parts);
        }
    }
}
}
