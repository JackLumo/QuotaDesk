using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace QuotaDesk {
internal static partial class SessionIndex {
    static void ProjectDb(string file,Action<IntPtr> setup){
        IntPtr db;
        int rc=sqlite3_open_v2(Utf(file),out db,6,IntPtr.Zero);
        try{
            if(rc!=0)throw new IOException();
            setup(db);
        }finally{if(db!=IntPtr.Zero)sqlite3_close(db);}
    }
    static string TestDir(string root,string name){return Directory.CreateDirectory(Path.Combine(root,name)).FullName;}
    internal static void CheckOtherHomes(string root,Action<bool,string> verify){
        string area=TestDir(root,"Z 乙"),original=TestDir(area,".codex"),profiles=TestDir(area,"Profiles");
        var a=TestDir(profiles,Guid.NewGuid().ToString("N"));
        var b=TestDir(profiles,Guid.NewGuid().ToString("N"));
        verify(LocalProfiles.TryDetachHistory(a,Path.Combine(area,"notcreated")),
            "an unused account can be removed before the desktop creates its first home");
        string index=Path.Combine(original,"state_5.sqlite");
        ProjectDb(index,db=>{
            Sql(db,"CREATE TABLE threads(id TEXT PRIMARY KEY,rollout_path TEXT,archived INTEGER,thread_source TEXT,name TEXT,title TEXT,project_id TEXT)",null);
            Sql(db,"CREATE TABLE projects(id TEXT PRIMARY KEY,name TEXT,metadata TEXT,position INTEGER,created_at_ms INTEGER,updated_at_ms INTEGER)",null);
            Sql(db,"CREATE TABLE project_roots(project_id TEXT,position INTEGER,path TEXT)",null);
        });
        var archive=TestDir(original,"archived_sessions");
        var old=TestDir(a,"archived_sessions");
        verify(SharedHistory.FirstUse(b,original),"a real empty index plus an empty archive is safe for first use");
        string title="My Project",project=Guid.NewGuid().ToString(),second=Guid.NewGuid().ToString(),id=Guid.NewGuid().ToString();
        string folder=TestDir(area,"工作"),name="rollout-2026-10-22T00-10-01-"+ArchivedZ+".jsonl";
        string stored=Path.Combine(old,name),canonical=Path.Combine(archive,name);
        File.WriteAllBytes(canonical+".zst",Convert.FromBase64String(ArchivedData));
        verify(VerifiedFile(original,null,ArchivedZ,stored,false,null,true,profiles)==canonical&&
            VerifiedFile(original,null,ArchivedZ,stored,true,null,true,profiles)==null&&
            VerifiedFile(original,null,ArchivedZ,stored,false,null,false,profiles)==null,
            "only read-only archived data resolves a detached profile with an exact matching compressed original");
        string other=TestDir(profiles,Guid.NewGuid().ToString("N"));
        File.WriteAllText(Path.Combine(TestDir(other,"archived_sessions"),"independent.txt"),"keep");
        verify(VerifiedFile(original,null,ArchivedZ,Path.Combine(other,"archived_sessions",name),false,null,true,profiles)==null,
            "a nonempty account archive is never redirected to shared storage");
        var sessions=TestDir(original,@"sessions\2026\10\23");
        string file=Path.Combine(sessions,"rollout-2026-10-23T13-10-03-"+id+".jsonl");
        File.WriteAllText(file,TokenHeader(id));
        WithDatabase(original,"state_5.sqlite",true,db=>{
            foreach(string p in new[]{project,second}){
                Sql(db,"INSERT INTO projects VALUES(?1,?2,'{}',0,100,200)",null,p,title);
                Sql(db,"INSERT INTO project_roots VALUES(?1,0,?2)",null,p,folder);
            }
            Sql(db,"INSERT INTO threads VALUES(?1,?2,0,'user','','fallback title',NULL)",null,id,file);
            Sql(db,"INSERT INTO threads VALUES(?1,?2,1,'user','archive','old',NULL)",null,ArchivedZ,canonical);
        });
        verify(!EmptyHistory(original),"an existing indexed conversation is never treated as a blank installation");
        Func<string,Map> member=p=>new Map{
           {ProjectList,new Map{{p,new{id=p,name=title,rootPaths=new[]{folder}}}}},
           {Memberships,new Map{{id,new{projectId=p,projectKind="local"}}}},{MemberHosts,new Map{{id,"local"}}}
        };
        DesktopFixture(a,member(project));
        var active=new Entry{Home=b,UserId="Bob",AccountId="wsB",Authorized=true};
        var library=Library(original,active,new[]{a,b},CancellationToken.None);
        var item=library.Tasks.Single(x=>x.Id==id);
        verify(library.Tasks.Count==2&&library.Projects.Count==2&&item.Project==project&&item.Name=="fallback title"&&
            item.Scoped&&!item.Own&&library.Tasks.Single(x=>x.Archived).Own&&library.Tasks.All(x=>x.FileVerified),
            "read-only library preserves explicit memberships from other profiles, title fallback and creator scope");
        verify(library.Filter("fallback",false).Count==1&&library.Filter("archive",false).Count==0&&
            library.Filter("archive",true).Count==1&&!CanOpen(original,b,library.Tasks.Single(x=>x.Archived)),
            "archived items remain inspectable but cannot be resumed from the task list");
        DesktopFixture(b,member(second));
        var conflict=Library(original,active,new[]{b,a},CancellationToken.None);
        verify(conflict.Conflicts==1&&conflict.Tasks.Single(x=>x.Id==id).UnsafeProject,
            "conflicting same-name same-directory memberships are not guessed across profiles");
        ProjectDb(Path.Combine(original,"thread_history_1.sqlite"),db=>{
            Sql(db,"CREATE TABLE thread_items(thread_id TEXT,rollout_ordinal INTEGER,item_type TEXT,item_json TEXT)",null);
            Sql(db,"INSERT INTO thread_items VALUES(?1,1,'userMessage',?2)",null,id,
                SampleRecord(new{type="userMessage",content=new[]{new{type="text",text="visible user"},new{type="image",text="hidden image"}}}));
            Sql(db,"INSERT INTO thread_items VALUES(?1,2,'commandExecution',?2)",null,id,SampleRecord(new{type="commandExecution",text="hidden tool"}));
            Sql(db,"INSERT INTO thread_items VALUES(?1,3,'agentMessage',?2)",null,id,SampleRecord(new{type="agentMessage",text="visible reply"}));
            Sql(db,"INSERT INTO thread_items VALUES(?1,4,'agentMessage',?2)",null,ArchivedZ,SampleRecord(new{type="agentMessage",text="other conversation"}));
        });
        var cache=CachedText(original,item);
        verify(cache.Contains("visible user")&&cache.Contains("visible reply")&&!cache.Contains("hidden")&&!cache.Contains("other conversation"),
            "local text reader only includes the selected user's and assistant's text, with no tools or images");
        var changed=new LocalTask{Id=id,Path=canonical};
        bool rejected=false;
        try{CachedText(original,changed);}catch(InvalidDataException){rejected=true;}
        verify(rejected,"changing the indexed path invalidates a pending read-only view");
        verify(!File.Exists(Path.Combine(a,"quotadesk-projects.bak"))&&!File.Exists(Path.Combine(b,"quotadesk-projects.bak")),
            "search and local viewing never write project metadata");
    }
    static void DesktopFixture(string home,Map values){
        ProjectDb(Path.Combine(home,DesktopState),db=>{
            Sql(db,"PRAGMA user_version=1",null);
            Sql(db,"CREATE TABLE settings(scope TEXT,key TEXT,value TEXT,PRIMARY KEY(scope,key)) WITHOUT ROWID",null);
            foreach(var pair in values)
                Sql(db,"INSERT INTO settings VALUES('global',?1,?2)",null,pair.Key,ProjectJson().Serialize(pair.Value));
        });
    }
    // Run the actual switching coordinator, replacing only the signed desktop and identity service.
    sealed class ReadOnlyDesktop:IProfileHost,IProfileReader {
        internal string Active;
        public bool Running(){return Active!=null;}
        public void Close(){Active=null;}
        public void Start(){throw new Exception("unexpected fallback");}
        public bool OwnsWindow(string home){return home==Active;}
        public void StartProfile(string home){if(Active!=null)throw new InvalidOperationException(); Active=home;}
        public Map Read(string home,CancellationToken token){
            return new Map{{"userId","sample"},{"account",new Map{{"type","chatgpt"},{"email","qa@example.invalid"}}}};
        }
        internal void Switch(string home,string original,string expected){
            var row=new Entry{Home=home,Email="qa@example.invalid",UserId="sample",Authorized=true};
            new ProfileSwitch(this,this,h=>{
                if(SharedHistory.IndexRoot(h,original)!=expected)throw new Exception("changed layout");
            },h=>{}).Run(row,CancellationToken.None,s=>{},()=>true);
        }
    }
    internal static void CheckProjectFixtures(string root,Action<bool,string> verify){
        string original=TestDir(root,"D"),a=TestDir(root,"A"),b=TestDir(root,"B"),empty=TestDir(root,"C");
        var host=new ReadOnlyDesktop();
        var pref=Path.Combine(root,"keep-projects.txt");
        File.WriteAllText(pref,"on");
        var db=Path.Combine(original,"state_5.sqlite");
        ProjectDb(db,p=>{
            Sql(p,"CREATE TABLE projects(id TEXT PRIMARY KEY, name TEXT)",null);
            Sql(p,"INSERT INTO projects VALUES('one','original')",null);
            Sql(p,"CREATE TABLE threads(id TEXT PRIMARY KEY, project_id TEXT, is_pinned INTEGER, rollout_path TEXT)",null);
            Sql(p,"INSERT INTO threads VALUES('t','one',1,'unchanged')",null);
        });
        string path=Path.Combine(TestDir(original,"sessions"),"keep.jsonl");
        string arch=Path.Combine(TestDir(original,"archived_sessions"),"old.jsonl.zst");
        string independent=Path.Combine(TestDir(b,"sessions"),"independent.jsonl");
        File.WriteAllText(path,"private");File.WriteAllText(arch,"archived");File.WriteAllText(independent,"unrelated");
        var json=Path.Combine(b,DesktopJson);
        File.WriteAllText(json,"{ \"project-order\": [\"b\", \"other\"], \"pins\": [\"t\"] }");
        var localDb=Path.Combine(a,DesktopState);
        DesktopFixture(a,new Map{
            {ProjectList,new Map{{"a",new{id="a",name="Custom",rootPaths=new[]{original}}}}},
            {ProjectOrder,new[]{"a"}},{ProjectIds,new Map{{"local:"+a,new Map{{"a","native"}}}}},
            {Memberships,new Map{{"t",new{projectId="a",projectKind="local"}}}},{MemberHosts,new Map{{"t","local"}}},
            {Standalone,new[]{"solo"}},{PendingDeletes,new Map()},{"pinned",new[]{"t"}}
        });
        string[] protectedFiles={path,arch,independent,db,json,localDb,pref};
        var bytes=protectedFiles.Select(File.ReadAllBytes).ToArray();
        var stamps=protectedFiles.Select(File.GetLastWriteTimeUtc).ToArray();
        SharedHistory.Ensure(a,original);
        try{
            using(var held=new FileStream(db,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
            using(var locked=new FileStream(localDb,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
                host.Switch(a,original,original);host.Switch(b,original,b);
                host.Switch(empty,original,empty);host.Switch(a,original,original);
            }
            verify(host.Active==a,"A-B-C-A switch works even with the history and sidebar databases exclusively locked");
            verify(Directory.GetFileSystemEntries(empty).Length==0&&!Directory.Exists(Path.Combine(b,"archived_sessions")),
                "switch never prepares missing folders, settings or indexes");
            verify(Enumerable.Range(0,protectedFiles.Length).All(i=>File.ReadAllBytes(protectedFiles[i]).SequenceEqual(bytes[i])&&
                File.GetLastWriteTimeUtc(protectedFiles[i])==stamps[i]),
                "session, archive, index, pin, project, JSON and obsolete preference bytes and timestamps are unchanged");
            verify(SharedHistory.HasLinks(a)&&!SharedHistory.HasLinks(b)&&!SharedHistory.HasLinks(empty)&&
                !File.Exists(Path.Combine(a,"quotadesk-projects.bak"))&&!File.Exists(Path.Combine(b,"quotadesk-projects.bak")),
                "no project backup or automatic mount or detach on switch");
            bool readOnly=false;
            WithDatabase(a,DesktopState,p=>Sql(p,"PRAGMA query_only",r=>readOnly=Text(r,0)=="1"));
            verify(readOnly,"production database reader requires query_only");
            bool refused=false;
            try{WithDatabase(a,DesktopState,p=>Sql(p,"DELETE FROM settings",null));}catch(IOException){refused=true;}
            verify(refused&&bytes[5].SequenceEqual(File.ReadAllBytes(localDb)),"project writer is unavailable in production database reader");
            var settings=new Map{{ProjectList,new Map()},{ProjectOrder,new[]{"one"}},{Memberships,new Map()}};
            File.WriteAllText(json,ProjectJson().Serialize(settings));
            var before=File.ReadAllBytes(json);
            ProjectStore(b,x=>verify(x.Object(ProjectList).Count==0&&x.Object(Memberships).Count==0,"legacy project settings are read without merging"));
            verify(before.SequenceEqual(File.ReadAllBytes(json)),"legacy reader does not reserialize or patch JSON");
            File.WriteAllText(json,"not JSON");
            host.Switch(b,original,b);
            verify(File.ReadAllText(json)=="not JSON","damaged sidebar settings do not block switching or trigger repair");
        }finally{SharedHistory.Detach(a,original);}
    }
    static void CheckOfficialProjects(Action<bool,string> verify,string original,string[] homes,string cli){
        var latest=Recent(original,false,1,true).Single().Id;
        var host=new ReadOnlyDesktop();
        string root=TestDir(original,"local project"),id,other;
        Func<string,Bridge> open=home=>new Bridge(cli,home,CancellationToken.None,HomeMode.History,original,true);
        using(var client=open(homes[0])){
            var result=client.Call("project/import",new{idempotencyKey="fixture-first",name="First",roots=new[]{new{path=root}},threads=new[]{latest}},5);
            id=Json.Str(Json.Obj(result,"project"),"id");
            other=Json.Str(Json.Obj(client.Call("project/import",new{idempotencyKey="fixture-second",name="Second",roots=new[]{new{path=root}},threads=new string[0]},5),"project"),"id");
            verify(id!=""&&other!=""&&id!=other&&PlacementOf(original,latest).Project==id,"signed CLI assigns latest task and distinguishes two projects with the same folder");
        }
        foreach(string home in homes)DesktopFixture(home,new Map{{OwnerKey,"owner_"+Path.GetFileName(home)}});
        string independent=Recent(original,false,1,true,true).Single().Id;
        foreach(int i in new[]{1,0,1}){
            string dest=homes[i],source=homes[1-i];
            string originalState=HistoryDigest(original);
            string from=Path.Combine(source,DesktopState),to=Path.Combine(dest,DesktopState);
            var sourceState=File.ReadAllBytes(from);
            var targetState=File.ReadAllBytes(to);
            host.Switch(dest,original,original);
            verify(targetState.SequenceEqual(File.ReadAllBytes(to))&&sourceState.SequenceEqual(File.ReadAllBytes(from))&&
                HistoryDigest(original)==originalState,"repeat switch preserves both sidebar databases and native index byte for byte");
            verify(PlacementOf(original,latest).Project==id&&PlacementOf(original,latest).Section==""&&
                PlacementOf(original,independent).Project==""&&PlacementOf(original,independent).Section=="",
                "project and standalone tasks retain their own sections without automatic pins");
            using(var client=open(dest)){
                var data=Json.Val(client.Call("project/list",new{limit=100},4),"data") as IList;
                var rows=List(client,new{limit=20,projectId=id,useStateDbOnly=true,modelProviders=new string[0]});
                verify(data!=null&&data.Cast<Map>().Select(m=>Json.Str(m,"id")).OrderBy(x=>x).SequenceEqual(new[]{id,other}.OrderBy(x=>x))&&
                    rows.Any(row=>Json.Str(row,"id")==latest),"fresh native server lists both projects and latest task after profile switch");
                verify(Indexed(client,new[]{independent},false).Contains(independent)&&
                    !Indexed(client,new[]{independent},true).Contains(independent),"account-only visibility remains unchanged");
            }
        }
        WithIndex(original,true,db=>Sql(db,"UPDATE threads SET recency_at_ms=2000000001000 WHERE id=?1",null,independent));
        host.Switch(homes[0],original,original);
        verify(PlacementOf(original,latest).Project==id&&PlacementOf(original,independent).Stamp==null,
            "a new standalone message keeps both existing projects and the earlier project conversation");
        using(var client=open(homes[0])){
            client.Call("thread/section/move",new{threadId=latest,sectionId=PinnedSection},3);
        }
        var manual=PlacementOf(original,latest).Stamp;
        var saved=HistoryDigest(original);
        host.Switch(homes[1],original,original);
        verify(manual!=null&&PlacementOf(original,latest).Stamp==manual&&
            PlacementOf(original,latest).Project==id&&saved==HistoryDigest(original),"manual pins, positions and project IDs remain identical");
    }
}
}
