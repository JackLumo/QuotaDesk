using System;
using System.IO;
using System.Linq;
using QuotaDesk;

internal static class HistoryTests {
    static void Assert(bool ok,string name){
        if(!ok)throw new Exception("History test failed "+name);
        Console.WriteLine("PASS "+name);
    }
    static bool Refused(Action act){try{act();return false;}catch(Problem){return true;}}
    static bool Linked(string path){return Directory.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0;}
    static string Folder(string p,string child){return Directory.CreateDirectory(Path.Combine(p,child)).FullName;}
    public static void Run(){
        string root=Folder(Directory.GetCurrentDirectory(),"ht-"+Guid.NewGuid().ToString("N").Substring(0,12));
        SessionIndex.CheckProjectFixtures(root,Assert);
        SessionIndex.CheckCompression(root,Assert);
        SessionIndex.CheckTokenUsage(root,Assert);
        SessionIndex.CheckOtherHomes(root,Assert);
        string fresh=Path.Combine(root,"初次运行","空目录",".codex"),otherUser=Folder(root,"新账户 B");
        Directory.CreateDirectory(Path.GetDirectoryName(fresh));
        Assert(SharedHistory.FirstUse(otherUser,fresh)&&!Directory.Exists(fresh),"preflight for a new user without .codex has no side effects");
        try{
            int created=SharedHistory.Mount(otherUser,fresh);
            Assert(created==3&&Linked(Path.Combine(otherUser,"sessions"))&&Linked(Path.Combine(otherUser,"archived_sessions")),
                "first switch initializes both shared folders on a new computer");
            var empty=SessionIndex.InspectForSwitch(otherUser,fresh,null,null,true,()=>false);
            Assert(empty.Verified&&empty.Expected==0&&empty.Projects.Total==0&&
                !File.Exists(Path.Combine(otherUser,".codex-global-state.json")),"new account without a history index gets no invented projects");
        }finally{SharedHistory.Detach(otherUser,fresh);}
        string damaged=Folder(root,"有历史无文件夹");
        File.WriteAllText(Path.Combine(damaged,"state_5.sqlite"),"fixture");
        Assert(Refused(()=>SharedHistory.Mount(otherUser,damaged))&&!Directory.Exists(Path.Combine(damaged,"sessions")),
            "existing history with a lost session folder is never treated as a fresh installation");
        string home=Folder(root,"original fixture"),managed=Folder(root,"资料 01"),alternate=Folder(root,"other");
        string s=Path.Combine(managed,"sessions"),a=Path.Combine(managed,"archived_sessions");
        Assert(Refused(()=>SharedHistory.Ensure(managed,home))&&!Directory.EnumerateFileSystemEntries(home).Any(),"missing default sessions safely rejected");
        string marker=Path.Combine(Folder(home,"sessions"),"history-test.txt");
        File.WriteAllText(marker,"synthetic transcript");
        SharedHistory.Check(managed,home);
        Assert(!Directory.Exists(s)&&!Directory.Exists(a),"preflight does not create links");
        Assert(Refused(()=>SharedHistory.Ensure(home,home))&&Refused(()=>SharedHistory.Ensure(Path.Combine(home,"sessions"),home)),"reject overlapping roots");
        SharedHistory.Ensure(managed,home);
        try{
            Assert(Linked(s)&&File.ReadAllText(Path.Combine(s,"history-test.txt"))=="synthetic transcript","junction exposes existing synthetic chat history");
            Assert(Linked(a)&&Directory.Exists(Path.Combine(home,"archived_sessions")),"link a new shared archive before the first archive operation");
            SharedHistory.RequireLinks(managed,home);
            File.WriteAllText(Path.Combine(a,"first.txt"),"synthetic archive");
            Assert(File.Exists(Path.Combine(home,"archived_sessions","first.txt")),"first archive goes to the shared folder");
            Folder(alternate,"sessions");
            Assert(Refused(()=>SharedHistory.Check(managed,alternate))&&Refused(()=>SharedHistory.Detach(managed,alternate))&&Linked(s),"wrong junction rejected without detaching");
            Assert(Refused(()=>SharedHistory.Check(alternate,s)),"junction root rejected");
            SharedHistory.Ensure(managed,home);SharedHistory.Check(managed,home);
            Assert(Linked(s),"ensure is idempotent");
        }finally{SharedHistory.Detach(managed,home);}
        Assert(!Linked(s)&&File.ReadAllText(marker)=="synthetic transcript","detach leaves shared history intact");
        Assert(Refused(()=>SharedHistory.RequireLinks(managed,home)),"launch rejects detached, empty directories even if preflight allows them");
        string archMarker=Path.Combine(Folder(home,"archived_sessions"),"old.txt");
        File.WriteAllText(archMarker,"synthetic archive");
        string independent=Path.Combine(Folder(managed,"archived_sessions"),"private.txt");
        File.WriteAllText(independent,"synthetic private");
        Assert(Refused(()=>SharedHistory.Ensure(managed,home))&&!Linked(s)&&File.ReadAllText(independent)=="synthetic private","nonempty local archive prevents partial linking");
        SharedHistory.Detach(managed,home);
        Assert(File.ReadAllText(independent)=="synthetic private","detach never removes ordinary archive");
        string local=Path.Combine(Folder(managed,"sessions"),"private.txt");
        File.WriteAllText(local,"local");
        Assert(Refused(()=>SharedHistory.Check(managed,home))&&File.ReadAllText(local)=="local","nonempty local sessions preserved");
        managed=Folder(root,"managed 02");s=Folder(managed,"sessions");a=Folder(managed,"archived_sessions");
        string cfg=Path.Combine(managed,"config.toml");
        File.WriteAllText(cfg,"  \"sqlite_home\" = 'explicit'\n");
        Assert(Refused(()=>SharedHistory.Check(managed,home))&&!Linked(s),"custom sqlite_home rejected");
        File.WriteAllText(cfg,"# sqlite_home = 'commented'\ncli_auth_credentials_store = \"keyring\"\n");
        SharedHistory.Ensure(managed,home);
        try{
            SessionIndex.CheckFixture(managed,home,Assert);
            var audit=SessionIndex.InspectForSwitch(managed,home,null,null,false,()=>false);
            Assert(!audit.Verified&&audit.Empty==2&&audit.UnconfirmedFiles==1&&!audit.Projects.Enabled,
                   "read-only audit flags empty previews and mismatched task files without starting a server");
            Assert(Linked(s)&&Linked(a)&&File.ReadAllText(Path.Combine(a,"old.txt"))=="synthetic archive","empty managed directories linked, including archive");
            File.WriteAllText(cfg,"sqlite_home = 'override'\n");
        }finally{SharedHistory.Detach(managed,home);}
        SharedHistory.Detach(managed,home);
        Assert(!Linked(s)&&!Linked(a)&&File.Exists(marker)&&File.Exists(archMarker)&&File.ReadAllText(cfg).Contains("override"),"repeated detachment leaves original and user config untouched");
        if(Environment.GetEnvironmentVariable("QD_QA_OFFICIAL")=="1")SessionIndex.CheckOfficial(Assert);
    }
}
namespace QuotaDesk {
internal static partial class SessionIndex {
    internal const string ZId="aaf3e6fa-baa0-47fd-8f87-e5daf0df7c38";
    internal const string ZData="KLUv/aDDSgIAtAQAkokdHHAlbgMwsNLqvERIn1vk2tH/P2NtjOqMS9WHq4jN2oKm+RHTo1cptn3K8Ecb6/RUZZFVJ20R7+dMuak8ZUf/XHORB5C15Z8bBBYrh3VJUFQYy0C5igEa7gDQrYIS6+7piZxJz9uA5ZSfX6uAShZhVn66KkufCQoAJv8omW26KBoBCA+EgjvDasdyi1R4eGopKcBmRQAACGUBAL/KDoQ=";
    internal static void CheckCompression(string root,Action<bool,string> verify){
        var folder=TestDir(root,"全新用户 帐号 A");
        var day=TestDir(folder,@"sessions\2026\01\03");
        string path=Path.Combine(day,"rollout-2026-01-03T08-02-01-"+ZId+".jsonl");
        var bytes=Convert.FromBase64String(ZData);
        File.WriteAllBytes(path+".zst",bytes);
        verify(Resolve(folder,folder,ZId,path)==path&&Resolve(folder,folder,ZId,path+".zst")==path&&
            !File.Exists(path),"read a compressed rollout from a logical or physical path without extracting it");
        verify(Resolve(folder,folder,ZId,path,true)==null&&FreshIds(folder,new DateTime(2026,1,4)).Single()==ZId,
            "compressed rollouts keep account scope and participate in fresh-file detection");
        var branch=path.Replace(".jsonl","_"+Guid.NewGuid()+".jsonl");
        verify(Resolve(folder,folder,ZId,branch)==null,"a sibling ID never selects another compressed rollout");
        File.WriteAllText(path,"partial");
        verify(Resolve(folder,folder,ZId,path)==null,"plain file takes priority, even if the compressed twin is valid");
        File.WriteAllBytes(branch+".zst",bytes.Take(11).ToArray());
        verify(Resolve(folder,folder,ZId,branch)==null,"truncated compressed headers cannot pass");
        var other=Guid.NewGuid().ToString();
        var wrong=path.Replace(ZId,other);
        File.WriteAllBytes(wrong+".zst",bytes);
        verify(Resolve(folder,folder,other,wrong)==null,"compressed metadata ID must match the stored filename");
        verify(File.ReadAllBytes(path+".zst").SequenceEqual(bytes),"compressed file bytes stay identical");
    }
    internal static void CheckOfficial(Action<bool,string> verify){
        var cli=Official.Find();
        var root=Path.GetFullPath("hq-"+Guid.NewGuid().ToString("N").Substring(0,8));
        var source=Path.Combine(root,"A");var target=Path.Combine(root,"B");
        var original=Path.Combine(root,"shared");var homes=new[]{source,target};
        var stamp=DateTime.UtcNow.AddSeconds(-30);
        var day=Path.Combine(original,"sessions",stamp.ToString(@"yyyy\\MM\\dd",System.Globalization.CultureInfo.InvariantCulture));
        Directory.CreateDirectory(day);
        var serializer=new System.Web.Script.Serialization.JavaScriptSerializer();
        var ids=new[]{Guid.NewGuid().ToString(),Guid.NewGuid().ToString()};
        var names=new string[2];var contents=new string[2];
        for(int i=0;i<2;i++){
            var timestamp=stamp.AddSeconds(i).ToString("o");
            var meta=new{timestamp,type="session_meta",payload=new{id=ids[i],session_id=ids[i],timestamp,cwd=root,
                originator="Codex Desktop",source="vscode",thread_source="user",model_provider="openai",
                history_mode="paginated",cli_version="0.178.0",account_scoped=i==1,creator_user_id="test-owner",creator_account_id="test-workspace"}};
            var message=new{timestamp,type="event_msg",payload=new{type="user_message",message="test "+i,images=new string[0],local_images=new string[0],text_elements=new string[0]}};
            names[i]=Path.Combine(day,"rollout-"+stamp.AddSeconds(i).ToString("yyyy-MM-ddTHH-mm-ss",System.Globalization.CultureInfo.InvariantCulture)+"-"+ids[i]+".jsonl");
            contents[i]=serializer.Serialize(meta)+"\n"+serializer.Serialize(message)+"\n";
            File.WriteAllText(names[i],contents[i]);
            File.SetLastWriteTimeUtc(names[i],stamp.AddSeconds(i));
        }
        foreach(var h in homes){
            Directory.CreateDirectory(h);
            File.WriteAllText(Path.Combine(h,"config.toml"),"cli_auth_credentials_store = \"file\"\n");
            File.WriteAllText(LocalProfiles.Marker(h),"0 0");
        }
        try{
            foreach(var h in homes)SharedHistory.Ensure(h,original);
            var stop=System.Threading.CancellationToken.None;
            using(var initial=new Bridge(cli,source,stop,HomeMode.History,original)){
                var list=List(initial,new{limit=32,modelProviders=new string[0],useStateDbOnly=false}).ToArray();
                verify(list.Length==2,"signed CLI seeds two synthetic tasks");
                WithIndex(original,true,db=>Sql(db,"UPDATE threads SET preview='',rollout_path=?1 WHERE id=?2",null,
                    source+names[1].Substring(original.Length),ids[1]));
                verify(List(initial,new{limit=32,modelProviders=new string[0],useStateDbOnly=false}).Count()==2&&
                    Indexed(initial,ids,false).SetEquals(new[]{ids[0]}),"scan sees both tasks while the indexed view drops the new one");
            }
            var before=HistoryDigest(original);
            var result=InspectForSwitch(target,original,ids[1],source,false,()=>false);
            verify(!result.Verified&&result.Empty==1&&result.Missing.Count==0&&result.UnconfirmedFiles==0,
                "an empty preview is reported without guessing or rewriting it");
            verify(!result.Diagnostic.Contains(ids[1])&&!result.Diagnostic.Contains(root)&&!result.Summary.Contains(ids[1]),
                "diagnostics contain no title, path or task ID");
            verify(HistoryDigest(original)==before&&!ReadyToDetach(original,source),"switch leaves the original index and linked paths intact");
            verify(!File.Exists(Path.Combine(target,DesktopJson))&&!File.Exists(Path.Combine(target,DesktopState)),
                "strict switch does not create sidebar files");
            WithIndex(original,true,db=>Sql(db,"UPDATE threads SET preview='synthetic preview',rollout_path=?1 WHERE id=?2",null,names[1],ids[1]));
            using(var after=new Bridge(cli,target,stop,HomeMode.History,original)){
                verify(Indexed(after,ids,false).SetEquals(ids),"native server retains both indexed tasks");
                verify(Indexed(after,ids,true).SetEquals(new[]{ids[0]}),"native account-only filters remain in force");
                var entry=after.Call("thread/read",new{threadId=ids[1],includeTurns=false},4);
                verify(Json.Str(Json.Obj(entry,"thread"),"id")==ids[1],"read original task by ID without resuming it");
            }
            WithIndex(original,true,db=>Sql(db,"UPDATE threads SET recency_at_ms=2000000000000 WHERE id=?1",null,ids[0]));
            CheckOfficialProjects(verify,original,homes,cli);
            foreach(var h in homes){
                bool ready=ReadyToDetach(original,h);
                bool detached=LocalProfiles.TryDetachHistory(h,original);
                verify(detached==ready&&Recent(original,false,8).All(t=>File.Exists(t.Path)),
                    "only unreferenced junctions can be detached after returning to earlier profiles");
            }
        }finally{
            foreach(var h in homes)SharedHistory.Detach(h,original);
        }
        verify(File.ReadAllText(names[1])==contents[1]&&File.ReadAllText(names[0])==contents[0],
            "original session files remain byte-identical after fixture cleanup");
    }
    internal static void CheckFixture(string profile,string original,Action<bool,string> verify){
        string dbFile=Path.Combine(original,"state_5.sqlite");
        string id=Guid.NewGuid().ToString(),wrong=Guid.NewGuid().ToString();
        string folder=@"sessions\2031\01\12\";
        string name=folder+"rollout-2031-01-12T10-00-00-"+id+"_"+Guid.NewGuid()+".jsonl";
        string invalid=folder+"rollout-2031-01-12T14-00-00-"+wrong+".jsonl";
        Directory.CreateDirectory(Path.Combine(original,folder));
        string src=Path.Combine(original,name);
        string meta="{\"type\":\"session_meta\",\"payload\":{\"id\":\""+id+"\"}}\n";
        File.WriteAllText(src,meta);File.WriteAllText(Path.Combine(original,invalid),meta);
        File.WriteAllText(LocalProfiles.Marker(profile),"0 0");
        IntPtr db;
        if(sqlite3_open_v2(Utf(dbFile),out db,6,IntPtr.Zero)!=0)throw new IOException();
        try{
            Sql(db,"CREATE TABLE threads(id TEXT PRIMARY KEY,rollout_path TEXT,archived INTEGER,title TEXT)",null);
            Sql(db,"INSERT INTO threads VALUES(?1,?2,0,'keep')",null,id,@"\\?\"+Path.Combine(profile,name));
            Sql(db,"INSERT INTO threads VALUES(?1,?2,0,'skip')",null,wrong,Path.Combine(profile,invalid));
            var before=HistoryDigest(original);
            var audit=InspectForSwitch(profile,original,id,null,false,()=>false);
            verify(!audit.Verified&&audit.UnconfirmedFiles==1&&audit.Missing.Count==0,"invalid file metadata never passes the task check");
            string path="",title="",bad="";
            Sql(db,"SELECT rollout_path,title FROM threads WHERE id=?1",s=>{path=Text(s,0);title=Text(s,1);},id);
            Sql(db,"SELECT rollout_path FROM threads WHERE id=?1",s=>bad=Text(s,0),wrong);
            verify(path==@"\\?\"+Path.Combine(profile,name)&&title=="keep"&&File.ReadAllText(src)==meta&&bad==Path.Combine(profile,invalid),
                "paths, titles and transcript bytes stay identical");
            verify(HistoryDigest(original)==before,"task index bytes stay unchanged");
            verify(!ReadyToDetach(original,profile),"active references keep the previous directory linked");
            Sql(db,"UPDATE threads SET archived=1",null);
            verify(!ReadyToDetach(original,profile)&&!LocalProfiles.TryDetachHistory(profile,original)&&
                File.Exists(Path.Combine(profile,name)),"archived references also protect the junction");
            Profiles.Retire(profile,false);
            verify(Profiles.Retired(profile)&&File.Exists(Path.Combine(profile,name)),
                "a removed account can leave the original session path usable without renaming its parent");
            Sql(db,"UPDATE threads SET archived=0",null);
            var entry=new LocalTask{Id=id,Path=src};
            verify(CanOpen(original,profile,entry),"task link requires the selected physical file and matching ID");
            entry.Path=invalid;
            verify(!CanOpen(original,profile,entry),"changed physical file cannot be opened");
            verify(TaskUri(id).AbsoluteUri=="codex://threads/"+id,"task link contains only an ID");
            bool rejected=false;
            try{TaskUri(id+"?value=bad");}catch(Problem){rejected=true;}
            verify(rejected,"task link rejects query injection");
            Sql(db,"ALTER TABLE threads ADD COLUMN preview TEXT DEFAULT ''",null);
            Sql(db,"ALTER TABLE threads ADD COLUMN first_user_message TEXT DEFAULT 'saved'",null);
            Sql(db,"ALTER TABLE threads ADD COLUMN thread_source TEXT DEFAULT 'user'",null);
            Sql(db,"ALTER TABLE threads ADD COLUMN updated_at INTEGER DEFAULT 1",null);
            var stamp=HistoryDigest(original);
            var pending=InspectForSwitch(profile,original,id,null,false,()=>false);
            verify(pending.Empty==2&&HistoryDigest(original)==stamp,"even an available first message is never copied into a preview");
            string extra=Guid.NewGuid().ToString();
            string extraFile=Path.Combine(original,folder+"rollout-2031-01-12T15-00-00-"+extra+".jsonl");
            var today=new DateTime(2031,1,12);
            string head="{\"type\":\"session_meta\",\"payload\":{\"id\":\""+extra+"\",\"source\":\"vscode\",\"thread_source\":\"user\",\"title\":\""+new string('A',320000)+"\"}}\n";
            File.WriteAllText(extraFile,head);
            verify(Absent(original,FreshIds(original,today)).SetEquals(new[]{extra}),"large fresh metadata identifies a missing row outside both lists");
            File.WriteAllText(extraFile,head.Replace("\"user\"","\"subagent\""));
            verify(!FreshIds(original,today).Contains(extra),"fresh scan excludes subagents");
            File.WriteAllText(extraFile,head.Substring(0,2048));
            verify(!FreshIds(original,today).Contains(extra),"partial header does not supply a task ID");
        }finally{sqlite3_close(db);}
    }

    }
}
