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
        var pref=Path.Combine(root,"sidebar-pin.txt");
        var prefs=new SidebarSettings(pref);
        Assert(prefs.Readable&&prefs.Enabled&&prefs.Saved==null&&!File.Exists(pref),"native pin is opt-out without a startup write");
        prefs.Change(false,null);
        Assert(!new SidebarSettings(pref).Enabled,"pin opt-out survives app restart");
        File.WriteAllText(pref,"on invalid 1234 3");
        Assert(!new SidebarSettings(pref).Readable&&!new SidebarSettings(pref).Enabled,"invalid pin marker never authorizes changes");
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
            Assert(!Directory.Exists(a)&&!Directory.Exists(Path.Combine(home,"archived_sessions")),"missing original archive stays absent");
            Folder(alternate,"sessions");
            Assert(Refused(()=>SharedHistory.Check(managed,alternate))&&Refused(()=>SharedHistory.Detach(managed,alternate))&&Linked(s),"wrong junction rejected without detaching");
            Assert(Refused(()=>SharedHistory.Check(alternate,s)),"junction root rejected");
            SharedHistory.Ensure(managed,home);SharedHistory.Check(managed,home);
            Assert(Linked(s),"ensure is idempotent");
        }finally{SharedHistory.Detach(managed,home);}
        Assert(!Linked(s)&&File.ReadAllText(marker)=="synthetic transcript","detach leaves shared history intact");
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
            var audit=SessionIndex.Prepare(managed,home,new[]{managed},System.Reflection.Assembly.GetExecutingAssembly().Location,null);
            Assert(!audit.Verified&&audit.Missing.Count==2&&File.ReadAllText(Path.Combine(managed,"list-seen.txt"))==home,
                   "empty list cannot pass as a successful reconciliation when two tasks are expected");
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
            var settingsPath=Path.Combine(root,"sidebar-pin.txt");
            var sidebar=new SidebarSettings(settingsPath);
            var result=Prepare(target,original,homes,cli,ids[1],sidebar);
            verify(result.Verified&&result.Repaired==1&&result.Missing.Count==0,"first switch restores latest task in indexed view");
            verify(result.Filtered.SetEquals(new[]{ids[1]}),"current-account filtering is distinct from index loss");
            verify(result.Sidebar==SidebarResult.Pinned&&result.SidebarFiltered&&result.Before==ids[1],"first switch pins the repaired latest desktop task and reports scoped filtering");
            verify(!result.Diagnostic.Contains(ids[1])&&!result.Diagnostic.Contains(root)&&!result.Summary.Contains(ids[1]),"sidebar status contains no title, path or task ID");
            SharedHistory.Detach(source,original);
            using(var after=new Bridge(cli,target,stop,HomeMode.History,original)){
                verify(FirstPinned(after)==ids[1],"a fresh app-server reads the latest task first in the native Pinned section");
                verify(!List(after,new{sectionId=PinnedSection,currentAccountOnly=true,limit=8,useStateDbOnly=true,
                    sortKey="section_position",modelProviders=new string[0]}).Any(),"scoped discovery stays in force after a pin");
                verify(Indexed(after,ids,false).SetEquals(ids),"both tasks survive disconnection of old profile");
                var read=after.Call("thread/read",new{threadId=ids[1],includeTurns=false},4);
                verify(Json.Str(Json.Obj(read,"thread"),"id")==ids[1],"read original task by ID without resuming it");
            }
            string initialStamp=sidebar.Saved;
            var again=Prepare(target,original,homes,cli,ids[1],new SidebarSettings(settingsPath));
            verify(again.Repaired==0&&again.Sidebar==SidebarResult.Pinned&&initialStamp!=null&&
                PlacementOf(original,ids[1]).Stamp==initialStamp,"repeat switch preserves preview, placement and timestamps");
            CheckPinChanges(verify,original,homes,cli,ids,settingsPath);
            CheckOfficialProjects(verify,original,homes,cli,settingsPath);
        }finally{
            foreach(var h in homes)SharedHistory.Detach(h,original);
        }
        verify(Recent(original,false,8).All(t=>File.Exists(t.Path))&&File.ReadAllText(names[1])==contents[1]&&File.ReadAllText(names[0])==contents[0],
            "original data stays readable and unchanged after both junctions are detached");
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
            verify(Normalize(original,new[]{profile})==1,"first switch repairs only matching session metadata");
            string path="",title="",bad="";
            Sql(db,"SELECT rollout_path,title FROM threads WHERE id=?1",s=>{path=Text(s,0);title=Text(s,1);},id);
            Sql(db,"SELECT rollout_path FROM threads WHERE id=?1",s=>bad=Text(s,0),wrong);
            verify(path==src&&title=="keep"&&File.ReadAllText(src)==meta&&bad==Path.Combine(profile,invalid),
                "canonical path survives alias removal without changing title or transcript");
            verify(Normalize(original,new[]{profile})==0,"repeated history reconciliation does not rewrite rows");
            verify(!ReadyToDetach(original,profile),"mismatched metadata keeps the previous directory linked");
            Sql(db,"UPDATE threads SET archived=1 WHERE id=?1",null,wrong);
            verify(ReadyToDetach(original,profile),"archived mismatch does not block verified tasks");
            Sql(db,"UPDATE threads SET archived=0 WHERE id=?1",null,wrong);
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
            var pending=Recent(original,false,8);
            var files=new[]{new System.Collections.Generic.Dictionary<string,object>{
                {"id",id},{"preview","verified preview"},{"path",Path.Combine(profile,name)}}};
            verify(RepairEmpty(original,profile,pending,files)==1,"only verified files can seed a missing preview");
            string sample="",source="";
            Sql(db,"SELECT preview,thread_source,title FROM threads WHERE id=?1",s=>{
                sample=Text(s,0);source=Text(s,1);title=Text(s,2);
            },id);
            verify(sample=="verified preview"&&source=="user"&&title=="keep"&&File.ReadAllText(src)==meta,"repair preserves title, role and original bytes");
            verify(RepairEmpty(original,profile,pending,files)==0,"repeated repair leaves existing preview untouched");
            Sql(db,"UPDATE threads SET preview=NULL WHERE id=?1",null,id);
            files[0]["path"]=invalid;
            verify(RepairEmpty(original,profile,pending,files)==1,"unrelated file cannot supply preview");
            Sql(db,"SELECT preview FROM threads WHERE id=?1",s=>sample=Text(s,0),id);
            verify(sample=="saved","verified indexed first message is the fallback");
            Sql(db,"UPDATE threads SET preview=NULL,archived=1 WHERE id=?1",null,id);
            verify(RepairEmpty(original,profile,pending,files)==0,"concurrent archive wins");
            Sql(db,"UPDATE threads SET archived=0,thread_source='subagent' WHERE id=?1",null,id);
            verify(RepairEmpty(original,profile,pending,files)==0,"non-user rows never become visible by repair");
            Sql(db,"UPDATE threads SET thread_source='user',first_user_message='' WHERE id=?1",null,id);
            verify(RepairEmpty(original,profile,pending,files)==0,"empty draft is not fabricated");
            Sql(db,"UPDATE threads SET preview='current' WHERE id=?1",null,id);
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
