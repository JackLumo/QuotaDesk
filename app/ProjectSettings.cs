using System;
using System.IO;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace QuotaDesk {
internal static partial class SessionIndex {
    const string DesktopState=".codex-global-state.sqlite";
    const string DesktopJson=".codex-global-state.json";
    const string OwnerKey="electron-renderer-content-owner";
    const string ProjectList="local-projects";
    const string ProjectOrder="project-order";
    const string ProjectIds="app-server-project-id-by-legacy-project-id-by-host";
    const string PendingDeletes="app-server-pending-project-deletions-by-host";
    const string Memberships="thread-project-assignments";
    const string MemberHosts="thread-project-membership-host-ids";
    const string Standalone="projectless-thread-ids";
    const string OutputFolders="thread-projectless-output-directories";
    const int MaxStateBytes=8*1024*1024;
    static readonly string[] ProjectKeys={ProjectList,ProjectOrder,ProjectIds,Memberships,MemberHosts,PendingDeletes,Standalone,OutputFolders};
    static JavaScriptSerializer ProjectJson(){
        return new JavaScriptSerializer{MaxJsonLength=MaxStateBytes,RecursionLimit=80};
    }
    internal static bool KeepProjects(string file){
        if(String.IsNullOrEmpty(file)||!File.Exists(file))return true;
        try{return Plain(file)&&new FileInfo(file).Length<=8&&File.ReadAllText(file).Trim()=="on";}
        catch{return false;}
    }
    sealed class ProjectSettings {
        readonly JavaScriptSerializer json=ProjectJson();
        readonly Dictionary<string,string> before=new Dictionary<string,string>();
        readonly Map entries=new Map();
        internal readonly string Home,Prefix,Host;
        internal readonly HashSet<string> Excluded=new HashSet<string>();
        internal readonly HashSet<string> OtherAssignments=new HashSet<string>();
        internal ProjectSettings(string home,Func<string,string> read){
            Home=home;
            var raw=read(OwnerKey);
            var owner=raw==null?null:json.Deserialize<string>(raw);
            if(raw!=null&&(String.IsNullOrEmpty(owner)||owner=="signed-out"||
                !Regex.IsMatch(owner,@"\A[a-zA-Z0-9_-]{1,128}\z")))throw new InvalidDataException();
            Prefix=owner==null?"":"electron-owner-value:";
            foreach(string k in ProjectKeys){
                string key=Key(k,owner);
                string value=read(key);
                before[key]=value;
                if(value!=null)entries[k]=json.DeserializeObject(value);
                if(owner!=null&&(k==Standalone||k==OutputFolders||k==PendingDeletes||k==Memberships||k==MemberHosts)){
                    var legacy=read(k);
                    if(legacy==null)continue;
                    if(k==Memberships||k==MemberHosts){
                        var map=json.Deserialize<Map>(legacy);
                        foreach(var pair in map)
                            if(k==Memberships||Json.Str(map,pair.Key)!="local")OtherAssignments.Add(pair.Key);
                    }else Exclude(k,json.DeserializeObject(legacy));
                }
            }
            Owner=owner;
            foreach(string k in new[]{Standalone,OutputFolders,PendingDeletes})
                if(entries.ContainsKey(k))Exclude(k,entries[k]);
            Host=LocalHost(Object(ProjectIds),Home);
        }
        readonly string Owner;
        string Key(string k,string owner){return owner==null?k:Prefix+k+":"+owner;}
        static string LocalHost(Map map,string home){
            var keys=map.Keys.Where(x=>x.StartsWith("local:",StringComparison.OrdinalIgnoreCase)&&
                String.Equals(LocalPath(x.Substring(6)).TrimEnd('\\'),home.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase)).ToArray();
            if(keys.Length>1)throw new InvalidDataException();
            return keys.Length==1?keys[0]:"local:"+home;
        }
        void Exclude(string k,object value){
            if(k==Standalone){
                var list=value as IList;
                if(list==null)throw new InvalidDataException();
                foreach(var item in list)if(item is string)Excluded.Add((string)item);
                return;
            }
            var items=value as Map;
            if(items==null)throw new InvalidDataException();
            if(k==PendingDeletes)items=Child(items,LocalHost(items,Home));
            foreach(var pair in items){
                Excluded.Add(pair.Key);
                var id=Json.Str(pair.Value as Map,"projectId");
                if(id!="")Excluded.Add(id);
            }
        }
        static Map Child(Map parent,string k){
            if(!parent.ContainsKey(k))parent[k]=new Map();
            var result=parent[k] as Map;
            if(result==null)throw new InvalidDataException();
            return result;
        }
        internal Map Object(string key){return Child(entries,key);}
        internal Map Aliases(){return Child(Object(ProjectIds),Host);}
        internal List<string> Order(){
            if(!entries.ContainsKey(ProjectOrder))return new List<string>();
            var array=entries[ProjectOrder] as IList;
            if(array==null||array.Cast<object>().Any(x=>!(x is string)))throw new InvalidDataException();
            return array.Cast<string>().ToList();
        }
        internal void SetOrder(List<string> order){entries[ProjectOrder]=order;}
        internal IDictionary<string,string> Changes(){
            var updates=new Dictionary<string,string>();
            foreach(var k in new[]{ProjectList,ProjectOrder,ProjectIds,Memberships,MemberHosts}){
                if(!entries.ContainsKey(k))continue;
                var key=Key(k,Owner);
                var old=before[key];
                string next=json.Serialize(entries[k]);
                if(k==ProjectIds&&Aliases().Count==0)continue;
                if(old==null&&(next=="{}"||next=="[]"))continue;
                if(old!=null&&json.Serialize(json.DeserializeObject(old))==next)continue;
                updates[key]=next;
            }
            return updates;
        }
        internal void Backup(IDictionary<string,string> changes){
            var record=changes.Keys.ToDictionary(k=>k,k=>before[k]);
            var payload=ProtectedData.Protect(Encoding.UTF8.GetBytes(json.Serialize(record)),null,DataProtectionScope.CurrentUser);
            WriteProjectFile(Path.Combine(Home,"quotadesk-projects.bak"),payload);
        }
    }
    static void WriteProjectFile(string file,byte[] data){
        string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            using(var s=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                s.Write(data,0,data.Length);s.Flush(true);
            }
            if(File.Exists(file)){
                if(!Plain(file))throw new IOException();
                File.Replace(temp,file,null);
            }else File.Move(temp,file);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    static void CheckSettingsTable(IntPtr db){
        bool supported=false;
        Sql(db,"PRAGMA user_version",s=>supported=Text(s,0)=="1");
        if(!supported)throw new InvalidDataException();
        Sql(db,"SELECT 1 FROM sqlite_master WHERE tbl_name='settings' AND type IN ('trigger','view') LIMIT 1",s=>{throw new InvalidDataException();});
    }
    static string ReadSetting(IntPtr db,string key){
        string value=null;
        Sql(db,"SELECT value FROM settings WHERE scope='global' AND key=?1",s=>{
            if(value!=null)throw new InvalidDataException();
            value=Text(s,0);
            if(value.Length>MaxStateBytes)throw new InvalidDataException();
        },key);
        return value;
    }
    // 旧版 JSON 只改最外层的目标字段，其他设置和账号归档保留原文。
    static string PatchSettings(string text,IDictionary<string,string> changes){
        var json=ProjectJson();
        var output=new StringBuilder(text.Length);
        var seen=new HashSet<string>();
        int copy=0,depth=0,start=-1,at=-1;
        string key=null;
        for(int i=0;i<text.Length;i++){
            char c=text[i];
            if(c=='"'){
                int first=i;
                while(++i<text.Length&&text[i]!='"')if(text[i]=='\\')i++;
                if(i>=text.Length)throw new InvalidDataException();
                if(depth==1&&key==null){
                    key=json.Deserialize<string>(text.Substring(first,i-first+1));
                    if(!seen.Add(key))throw new InvalidDataException();
                }
                continue;
            }
            if(depth==1&&c==':')start=i+1;
            if(depth==1&&(c==','||c=='}')){
                if(key!=null&&changes.ContainsKey(key)){
                    if(start<copy)throw new InvalidDataException();
                    output.Append(text,copy,start-copy).Append(changes[key]);
                    copy=i;
                }
                if(c=='}'){at=i;break;}
                key=null;start=-1;
            }
            if(c=='['||c=='{')depth++;
            if(c==']'||c=='}')depth--;
        }
        if(at<copy)throw new InvalidDataException();
        output.Append(text,copy,at-copy);
        bool comma=seen.Count!=0;
        foreach(var pair in changes)if(!seen.Contains(pair.Key)){
            if(comma)output.Append(',');
            output.Append(json.Serialize(pair.Key)).Append(':').Append(pair.Value);
            comma=true;
        }
        string updated=output.Append(text,at,text.Length-at).ToString();
        var verified=json.Deserialize<Map>(updated);
        foreach(var pair in changes)
            if(json.Serialize(verified[pair.Key])!=pair.Value)throw new InvalidDataException();
        return updated;
    }
    static void CheckArchive(Map source){
        const string archive="electron-account-renderer-state-v1";
        if(source==null)throw new InvalidDataException();
        if(!source.ContainsKey(archive))return;
        var entry=Json.Obj(source,archive);
        var inactive=Json.Obj(entry,"inactive");
        var active=Json.Val(entry,"owner") as string;
        if(inactive==null||String.IsNullOrEmpty(active)||active=="signed-out"||inactive.ContainsKey(active))
            throw new InvalidDataException();
    }
    static void ProjectStore(string home,Action<ProjectSettings> action,Func<bool> stopped=null){
        bool write=stopped!=null;
        if(!Plain(home))throw new IOException();
        string dbPath=Path.Combine(home,DesktopState);
        if(File.Exists(dbPath)){
            WithDatabase(home,DesktopState,write,db=>{
                CheckSettingsTable(db);
                Action visit=()=>{
                    var store=new ProjectSettings(home,k=>ReadSetting(db,k));
                    action(store);
                    if(!write)return;
                    var changes=store.Changes();
                    if(changes.Count==0)return;
                    if(!stopped())throw new IOException();
                    store.Backup(changes);
                    foreach(var item in changes){
                        Sql(db,"INSERT INTO settings(scope,key,value) VALUES ('global',?1,?2) "+
                            "ON CONFLICT(scope,key) DO UPDATE SET value=excluded.value",null,item.Key,item.Value);
                        if(ReadSetting(db,item.Key)!=item.Value)throw new IOException();
                    }
                    if(!stopped())throw new IOException();
                };
                if(write)Transaction(db,visit);else visit();
            });
            return;
        }
        var file=Path.Combine(home,DesktopJson);
        var json=ProjectJson();
        bool exists=File.Exists(file);
        if(exists&&(!Plain(file)||new FileInfo(file).Length>MaxStateBytes))throw new IOException();
        byte[] old=exists?File.ReadAllBytes(file):null;
        var raw=exists?new UTF8Encoding(false,true).GetString(old):"{}";
        var text=raw.TrimStart('\uFEFF');
        var source=json.Deserialize<Map>(text);
        CheckArchive(source);
        var state=new ProjectSettings(home,k=>source.ContainsKey(k)?json.Serialize(source[k]):null);
        action(state);
        if(!write)return;
        var updates=state.Changes();
        if(updates.Count==0)return;
        var data=Encoding.UTF8.GetBytes(raw.Substring(0,raw.Length-text.Length)+PatchSettings(text,updates));
        if(data.Length>MaxStateBytes||!stopped()||File.Exists(dbPath)||File.Exists(file)!=exists||
            (exists&&(!Plain(file)||!old.SequenceEqual(File.ReadAllBytes(file)))))throw new IOException();
        state.Backup(updates);
        if(!stopped()||File.Exists(dbPath)||File.Exists(file)!=exists||
            (exists&&(!Plain(file)||!old.SequenceEqual(File.ReadAllBytes(file)))))throw new IOException();
        WriteProjectFile(file,data);
    }
}
}
