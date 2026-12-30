using System;
using System.IO;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
    sealed class ProjectSettings {
        readonly JavaScriptSerializer json=ProjectJson();
        readonly Map entries=new Map();
        internal readonly string Home,Host;
        internal readonly HashSet<string> Excluded=new HashSet<string>();
        internal ProjectSettings(string home,Func<string,string> read){
            Home=home;
            var raw=read(OwnerKey);
            var owner=raw==null?null:json.Deserialize<string>(raw);
            if(raw!=null&&(String.IsNullOrEmpty(owner)||owner=="signed-out"||
                !Regex.IsMatch(owner,@"\A[a-zA-Z0-9_-]{1,128}\z")))throw new InvalidDataException();
            // 项目表和会话归属按本机配置存放。待删除项和独立聊天的输出目录还要核对当前账号。
            foreach(string k in ProjectKeys){
                string value=read(k);
                if(value!=null)entries[k]=json.DeserializeObject(value);
                if(owner!=null&&(k==Standalone||k==OutputFolders||k==PendingDeletes)){
                    var scoped=read("electron-owner-value:"+k+":"+owner);
                    if(scoped!=null)Exclude(k,json.DeserializeObject(scoped));
                }
            }
            foreach(string k in new[]{Standalone,OutputFolders,PendingDeletes})
                if(entries.ContainsKey(k))Exclude(k,entries[k]);
            Host=LocalHost(Object(ProjectIds),Home);
        }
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
    static void ProjectStore(string home,Action<ProjectSettings> action){
        for(var d=new DirectoryInfo(home);d!=null;d=d.Parent)if(!Plain(d.FullName))throw new IOException();
        string dbPath=Path.Combine(home,DesktopState);
        if(File.Exists(dbPath)){
            WithDatabase(home,DesktopState,db=>{
                CheckSettingsTable(db);
                Sql(db,"BEGIN",null);
                try{action(new ProjectSettings(home,k=>ReadSetting(db,k)));}
                finally{Sql(db,"ROLLBACK",null);}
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
    }
}
}
