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
    static HistoryCheck StageProjects(string original,string previous,string target,Func<bool> running=null){
        var report=new HistoryCheck{Home=target};
        PrepareProjects(original,previous,report,running??(()=>false));
        return report;
    }
    // 单独读取桌面端使用的字段，避免读写两端共用错误的键名而误报成功。
    static void VerifyDesktopLayout(string home,string nativeId,string key,string thread,Action<bool,string> verify){
        WithDatabase(home,".codex-global-state.sqlite",false,db=>{
            var raw=new Map();
            Sql(db,"SELECT key,value FROM settings WHERE scope='global' AND key IN ('local-projects','project-order',"+
                "'app-server-project-id-by-legacy-project-id-by-host','thread-project-assignments','thread-project-membership-host-ids')",
                s=>raw.Add(Text(s,0),ProjectJson().DeserializeObject(Text(s,1))));
            var project=Json.Obj(Json.Obj(raw,"local-projects"),key);
            var ids=Json.Obj(Json.Obj(raw,"app-server-project-id-by-legacy-project-id-by-host"),"local:"+home);
            var order=Json.Val(raw,"project-order") as IList;
            var assignment=Json.Obj(Json.Obj(raw,"thread-project-assignments"),thread);
            verify(raw.Count==5&&Json.Str(project,"id")==key&&order!=null&&order.Contains(key)&&Json.Str(ids,key)==nativeId&&
                Json.Str(assignment,"projectId")==key&&Json.Str(assignment,"projectKind")=="local"&&
                Json.Str(Json.Obj(raw,"thread-project-membership-host-ids"),thread)=="local",
                "independent desktop lookup reads catalog, order, host mapping and thread membership at the expected keys");
        });
    }
    internal static void CheckProjectFixtures(string root,Action<bool,string> verify){
        var pref=Path.Combine(root,"keep-projects.txt");
        verify(KeepProjects(pref)&&!File.Exists(pref),"project recovery defaults on without writing preferences");
        File.WriteAllText(pref,"off");
        verify(!KeepProjects(pref),"project opt-out survives restart");
        File.WriteAllText(pref,"on");
        verify(KeepProjects(pref),"project opt-in persists");
        string original=TestDir(root,"native"),previous=TestDir(root,"source"),target=TestDir(root,"account");
        TestDir(original,"sessions");
        string one=TestDir(root,"本机 文件夹"),two=TestDir(root,"second");
        var projects=Enumerable.Range(0,8).Select(i=>Guid.NewGuid().ToString()).ToArray();
        var tasks=Enumerable.Range(0,9).Select(i=>Guid.NewGuid().ToString()).ToArray();
        var id=projects[0];
        ProjectDb(Path.Combine(original,"state_5.sqlite"),db=>{
            Sql(db,"CREATE TABLE projects(id TEXT PRIMARY KEY,name TEXT,metadata TEXT,position INTEGER,created_at_ms INTEGER,updated_at_ms INTEGER)",null);
            Sql(db,"CREATE TABLE project_roots(project_id TEXT,position INTEGER,path TEXT)",null);
            Sql(db,"CREATE TABLE threads(id TEXT PRIMARY KEY,rollout_path TEXT,archived INTEGER,source TEXT,thread_source TEXT,project_id TEXT,attached_thread_parent_id TEXT)",null);
            for(int i=0;i<projects.Length;i++){
                string metadata=i==1?"{\"codex.chatGptBacking\":{}}":i==5?"invalid":i==6?"{\"remote\":true}":"{}";
                Sql(db,"INSERT INTO projects VALUES(?1,'Private fixture',?2,?3,100,200)",null,projects[i],metadata,i.ToString());
                string folder=i==2?Path.Combine(one,"absent"):i==4?TestDir(root,".chatgpt-projects"):one;
                Sql(db,"INSERT INTO project_roots VALUES(?1,0,?2)",null,projects[i],folder);
            }
            Sql(db,"INSERT INTO project_roots VALUES(?1,1,?2)",null,id,two);
            for(int i=0;i<tasks.Length;i++)
                Sql(db,"INSERT INTO threads VALUES(?1,'',?2,'vscode',?3,?4,NULL)",null,tasks[i],i==1?"1":"0",i==2?"agent":"user",i==7?projects[1]:id);
            Sql(db,"UPDATE threads SET attached_thread_parent_id='parent' WHERE id=?1",null,tasks[6]);
        });
        const string owner="fixture_01";
        Func<string,string> key=k=>"electron-owner-value:"+k+":"+owner;
        string other="electron-owner-value:"+ProjectList+":other";
        var source=new Map{{PendingDeletes,new Map{{"local:"+previous,new Map{{projects[7],true}}}}}};
        var legacy=ProjectJson().Serialize(source);
        File.WriteAllText(Path.Combine(previous,DesktopJson),legacy);
        DesktopFixture(target,new Map{
            {OwnerKey,owner},{other,new Map{{"other-project","private"}}},{"theme","day"},
            {ProjectOrder,new[]{"existing"}},{ProjectList,new Map{{"existing",new{id="existing",name="Cloud",chatGptBacking="held"}}}},
            {key(ProjectList),new Map{{"obsolete","untouched"}}},{key(ProjectOrder),new[]{"obsolete"}},
            {key(PendingDeletes),new Map{{"local:"+target,new Map{{projects[3],true}}}}},
            {Standalone,new[]{tasks[3]}},{MemberHosts,new Map{{tasks[4],"ssh"}}},
            {Memberships,new Map{{tasks[5],new{projectKind="local",projectId="existing"}}}},
            {key(OutputFolders),new Map{{tasks[8],two}}}
        });
        SharedHistory.Ensure(target,original);
        try{
            var backup=Path.Combine(target,"quotadesk-projects.bak");
            var stale=Path.Combine(target,DesktopJson);
            File.WriteAllText(stale,"outside of sqlite");
            verify(StageProjects(original,previous,target,()=>true).Projects.Warning&&!File.Exists(backup),"running client prevents project writes");
            int tries=0;
            verify(StageProjects(original,previous,target,()=>++tries>1).Projects.Warning&&tries>1&&!File.Exists(backup),
                "concurrent restart before commit cancels the repair");
            var result=StageProjects(original,previous,target);
            var check=result.Projects;
            verify(check.Enabled&&!check.Warning&&check.Kept==1&&check.Added==1&&check.Linked==1&&check.Skipped==7,
                "restore only local projects and eligible tasks while respecting pending deletions");
            VerifyStableProject(verify,original,result);
            verify(!result.Diagnostic.Contains(id)&&!result.Summary.Contains(one)&&!result.Diagnostic.Contains("Private fixture")&&
                !result.Diagnostic.Contains(tasks[0])&&!result.Diagnostic.Contains(owner),"project diagnostics contain counts only");
            ProjectStore(target,store=>{
                var entry=Json.Obj(store.Object(ProjectList),id);
                verify(Json.Str(entry,"name")=="Private fixture"&&CachedRoots(entry)==PathsKey(new[]{one,two})&&
                    store.Order().SequenceEqual(new[]{"existing",id})&&Json.Str(store.Aliases(),id)==id,"all project roots, existing order and native ID remain intact");
                var assignments=store.Object(Memberships);
                verify(assignments.Count==2&&Json.Str(Json.Obj(assignments,tasks[0]),"projectId")==id&&
                    Json.Str(Json.Obj(assignments,tasks[5]),"projectId")=="existing"&&Json.Str(store.Object(MemberHosts),tasks[4])=="ssh",
                    "archived, child, agent, remote, unassigned and previously grouped tasks are untouched");
            });
            WithDatabase(target,DesktopState,false,db=>verify(ReadSetting(db,OwnerKey)=="\""+owner+"\""&&ReadSetting(db,"theme")=="\"day\""&&
                ReadSetting(db,other)=="{\"other-project\":\"private\"}"&&ReadSetting(db,key(ProjectList))=="{\"obsolete\":\"untouched\"}"&&
                ReadSetting(db,key(ProjectOrder))=="[\"obsolete\"]"&&ReadSetting(db,key(ProjectIds))==null&&
                ReadSetting(db,key(Memberships))==null&&ReadSetting(db,key(MemberHosts))==null,
                "desktop catalog writes never modify owner-specific records or obsolete keys"));
            VerifyDesktopLayout(target,id,id,tasks[0],verify);
            verify(File.ReadAllText(stale)=="outside of sqlite"&&File.ReadAllText(Path.Combine(previous,DesktopJson))==legacy,
                "SQLite wins over stale JSON and leaves the source untouched");
            var old=File.ReadAllBytes(backup);
            var raw=ProtectedData.Unprotect(old,null,DataProtectionScope.CurrentUser);
            var map=ProjectJson().Deserialize<Map>(Encoding.UTF8.GetString(raw));
            verify(!Encoding.UTF8.GetString(old).Contains("existing")&&map.ContainsKey(ProjectList)&&map.Count==5&&!map.ContainsKey("theme"),
                "encrypted backup contains only modified values");
            var again=StageProjects(original,previous,target);
            verify(again.Projects.Added==0&&again.Projects.Linked==0&&again.Projects.Kept==1&&old.SequenceEqual(File.ReadAllBytes(backup)),
                "repeating a switch is a no-op for correct project state");
            WithDatabase(target,DesktopState,true,db=>Sql(db,"UPDATE settings SET value='[]' WHERE key=?1",null,ProjectOrder));
            CheckProjectsAfterStart(original,again);
            verify(again.Projects.Warning&&!again.Projects.Checked,"a lost project order after launch cannot be reported as verified");
            WithDatabase(target,DesktopState,true,db=>Sql(db,"PRAGMA user_version=2",null));
            verify(StageProjects(original,previous,target).Projects.Warning&&old.SequenceEqual(File.ReadAllBytes(backup)),"unknown settings versions are left untouched");
            WithDatabase(target,DesktopState,true,db=>{
                Sql(db,"PRAGMA user_version=1",null);
                Sql(db,"UPDATE settings SET value='broken' WHERE key=?1",null,ProjectList);
            });
            verify(StageProjects(original,previous,target).Projects.Warning&&old.SequenceEqual(File.ReadAllBytes(backup)),"invalid project JSON is never replaced");
        }finally{SharedHistory.Detach(target,original);}
        var cold=TestDir(root,"cold-profile");
        var srcState=TestDir(root,"source-ordered");
        DesktopFixture(srcState,new Map{
            {ProjectOrder,new[]{"legacy-project",id}},{ProjectIds,new Map{{"local:"+srcState,new Map{{"legacy-project",projects[3]}}}}},
            {Standalone,new[]{tasks[0]}},{MemberHosts,new Map{{tasks[3],"ssh"}}},
            {PendingDeletes,new Map{{"local:"+srcState,new Map{{projects[7],true}}}}}
        });
        var empty=StageProjects(original,srcState,cold);
        VerifyStableProject(verify,original,empty);
        ProjectStore(cold,settings=>{
            var links=settings.Object(Memberships);
            verify(settings.Order().SequenceEqual(new[]{projects[3],id})&&!links.ContainsKey(tasks[0])&&!links.ContainsKey(tasks[3]),
                "new profile follows source order and excludes explicit standalone and remote tasks");
        });
        var partial=TestDir(root,"partial");
        DesktopFixture(partial,new Map{
            {ProjectList,new Map{{projects[3],new{id=projects[3],name="Custom",rootPaths=new[]{one}}}}},
            {ProjectOrder,new[]{projects[3]}}
        });
        var added=StageProjects(original,null,partial);
        VerifyStableProject(verify,original,added);
        ProjectStore(partial,settings=>verify(settings.Order().Count==3&&settings.Order()[0]==projects[3]&&
            settings.Order().Contains(projects[7])&&Json.Str(Json.Obj(settings.Object(ProjectList),projects[3]),"name")=="Custom",
            "a second registered project in the same directory never merges with the existing project"));
        var oldProfile=TestDir(root,"legacy");
        var oldFile=Path.Combine(oldProfile,DesktopJson);
        File.WriteAllText(oldFile,ProjectJson().Serialize(new Map{
            {ProjectIds,new Map{{"local:"+oldProfile,new Map{{"old-key",id}}}}},
            {ProjectList,new Map{{"old-key",new{id="old-key",name="My name",rootPaths=new[]{two,one}}}}},
            {PendingDeletes,new Map{{"local:"+oldProfile,new Map{{projects[3],true}}}}},{"theme","blue"}
        }));
        var restored=StageProjects(original,previous,oldProfile);
        VerifyStableProject(verify,original,restored);
        var obj=Json.Parse(File.ReadAllText(oldFile));
        verify(Json.Str(obj,"theme")=="blue"&&Json.Str(Json.Obj(Json.Obj(obj,ProjectList),"old-key"),"name")=="My name"&&
            Json.Str(Json.Obj(Json.Obj(obj,Memberships),tasks[0]),"projectId")=="old-key"&&Json.Obj(obj,ProjectList).Count==1,
            "legacy IDs resolve without replacing a custom project name or adding duplicates");
        var archived=TestDir(root,"archived");
        var file=Path.Combine(archived,DesktopJson);
        string fragment="\"nested\" : [ { \"value\" : \"quote \\\" and commas ,{}[]\", \"a\" : 1.2e+05 } ], "+
            "\"electron-account-renderer-state-v1\":{\"owner\":\"A\",\"inactive\":{\"B\":{\"globals\":{},\"atoms\":{}}}}";
        File.WriteAllText(file,"{  \"local-projects\" : {}, "+fragment+", \"project-order\" : [\"other\"] }\r\n",new UTF8Encoding(true));
        var patched=StageProjects(original,previous,archived);
        VerifyStableProject(verify,original,patched);
        verify(File.ReadAllText(file).Contains(fragment)&&File.ReadAllText(file).EndsWith("\r\n")&&File.ReadAllBytes(file)[0]==0xef,
            "legacy JSON preserves archives, escaped values, formatting and BOM outside the changed fields");
        string corrupt="{\"local-projects\":{},\"local-projects\":{}}";
        File.WriteAllText(file,corrupt);
        verify(StageProjects(original,previous,archived).Projects.Warning&&File.ReadAllText(file)==corrupt,
            "ambiguous JSON keys prevent automatic updates");
        string invalid="{\"electron-account-renderer-state-v1\":{\"owner\":null,\"inactive\":{}}}";
        File.WriteAllText(file,invalid);
        verify(StageProjects(original,previous,archived).Projects.Warning&&File.ReadAllText(file)==invalid,
            "an inactive account archive cannot receive project writes");
        var interrupted=TestDir(root,"interrupted");
        DesktopFixture(interrupted,new Map{{"theme","unchanged"}});
        int calls=0;
        var canceled=StageProjects(original,previous,interrupted,()=>++calls==4);
        WithDatabase(interrupted,DesktopState,false,db=>verify(canceled.Projects.Warning&&ReadSetting(db,ProjectList)==null&&
            ReadSetting(db,ProjectOrder)==null&&ReadSetting(db,"theme")=="\"unchanged\"","late restart rolls back all project writes atomically"));
        var locked=TestDir(root,"all-skipped");
        DesktopFixture(locked,new Map{
            {ProjectIds,new Map{{"remote:host",new Map{{"x","y"}}}}},
            {PendingDeletes,new Map{{"local:"+locked,projects.ToDictionary(k=>k,k=>(object)true)}}}
        });
        var skipped=StageProjects(original,previous,locked);
        verify(skipped.Projects.Warning&&skipped.Projects.Kept==0&&skipped.Projects.Skipped==8&&!File.Exists(Path.Combine(locked,"quotadesk-projects.bak")),
            "skip-only runs never rewrite another host or create a backup");
        var mismatch=TestDir(root,"unknown-owner");
        DesktopFixture(mismatch,new Map{{OwnerKey,"signed-out"}});
        verify(StageProjects(original,previous,mismatch).Projects.Warning&&!File.Exists(Path.Combine(mismatch,"quotadesk-projects.bak")),
            "signed-out renderer state is left alone");
        var keySource=TestDir(root,"legacy-order");
        var keyTarget=TestDir(root,"legacy-order-target");
        string originalKey=Guid.NewGuid().ToString();
        WithIndex(original,true,db=>{
            Sql(db,"CREATE TABLE project_idempotency_keys(key TEXT PRIMARY KEY,project_id TEXT)",null);
            Sql(db,"INSERT INTO project_idempotency_keys VALUES(?1,?2)",null,originalKey,id);
            Sql(db,"INSERT INTO project_idempotency_keys VALUES('x',?1),('y',?1)",null,projects[3]);
        });
        DesktopFixture(keySource,new Map{
            {ProjectList,new Map{{originalKey,new{id=originalKey,name="Desktop name",rootPaths=new[]{one,two},hostId="local",chatGptBacking=(object)null}}}},
            {ProjectOrder,new[]{projects[3],originalKey}},
            {Memberships,new Map{{tasks[0],new{projectKind="local",projectId=originalKey}}}}
        });
        DesktopFixture(keyTarget,new Map());
        var usingKeys=StageProjects(original,keySource,keyTarget);
        VerifyStableProject(verify,original,usingKeys);
        ProjectStore(keyTarget,settings=>verify(settings.Order().SequenceEqual(new[]{projects[3],originalKey,projects[7]})&&
            Json.Str(settings.Aliases(),originalKey)==id&&Json.Str(Json.Obj(settings.Object(ProjectList),originalKey),"name")=="Desktop name"&&
            Json.Str(Json.Obj(settings.Object(Memberships),tasks[0]),"projectId")==originalKey&&!settings.Object(ProjectList).ContainsKey(id),
            "a unique original key preserves source order, labels and links without duplicating projects or guessing ambiguous keys"));
        var blocked=TestDir(root,"pending-key");
        DesktopFixture(blocked,new Map{{PendingDeletes,new Map{{"local:"+blocked,new Map{{originalKey,true}}}}}});
        var blockedCheck=StageProjects(original,keySource,blocked);
        verify(!blockedCheck.Projects.Aliases.ContainsKey(id)&&blockedCheck.Projects.Kept==2,
            "a pending deletion by original project ID also protects its server ID");
        string uiOnly=Guid.NewGuid().ToString(),standalone=Guid.NewGuid().ToString(),privateTask=Guid.NewGuid().ToString();
        WithIndex(original,true,db=>{
            Sql(db,"ALTER TABLE threads ADD COLUMN creator_account_id TEXT",null);
            foreach(var thread in new[]{uiOnly,standalone,privateTask})
                Sql(db,"INSERT INTO threads(id,rollout_path,archived,source,thread_source) VALUES(?1,'',0,'vscode','user')",null,thread);
            Sql(db,"UPDATE threads SET creator_account_id='other' WHERE id=?1",null,privateTask);
        });
        var oldLinks=TestDir(root,"desktop-memberships");
        var newLinks=TestDir(root,"desktop-memberships-target");
        string[] candidates={uiOnly,standalone,privateTask};
        DesktopFixture(oldLinks,new Map{
            {ProjectList,new Map{{originalKey,new{id=originalKey,name="Pinned group",rootPaths=new[]{one,two}}}}},
            {MemberHosts,candidates.ToDictionary(t=>t,t=>"local")},
            {Memberships,candidates.ToDictionary(t=>t,t=>new{projectKind="local",projectId=originalKey})}
        });
        DesktopFixture(newLinks,new Map{{Standalone,new[]{standalone}}});
        var merged=StageProjects(original,oldLinks,newLinks);
        VerifyStableProject(verify,original,merged);
        var panel=PanelTasks(original,newLinks);
        verify(panel.Any(t=>t.Id==uiOnly&&t.Project==id&&t.ProjectName=="Pinned group")&&
            panel.Where(t=>t.Id==privateTask||t.Id==standalone).All(t=>t.Project==""),
            "matching desktop assignments recover in the project group without absorbing standalone or account-filtered tasks");
        verify(Recent(original,false,32).Where(t=>candidates.Contains(t.Id)).All(t=>t.Project==""&&t.ProjectName==""),
            "project recovery never rewrites native thread ownership or guesses from a working folder");
        WithDatabase(newLinks,DesktopState,true,db=>Sql(db,"DELETE FROM settings WHERE key=?1",null,Memberships));
        var conflict=StageProjects(original,oldLinks,newLinks);
        WithIndex(original,true,db=>Sql(db,"UPDATE threads SET project_id=?1 WHERE id=?2",null,projects[3],uiOnly));
        CheckProjectsAfterStart(original,conflict);
        verify(conflict.Projects.Warning&&conflict.Projects.Phase=="启动后复查","changed native membership invalidates an old desktop assignment after launch");
    }
    static void VerifyStableProject(Action<bool,string> verify,string original,HistoryCheck report){
        CheckProjectsAfterStart(original,report);
        verify(report.Projects.Checked&&!report.Projects.Warning&&report.Projects.Kept>0,"project catalog and memberships pass the post-launch readback");
    }
    static void CheckOfficialProjects(Action<bool,string> verify,string original,string[] homes,string cli){
        var latest=BeforeSwitch(original);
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
            var disabled=InspectForSwitch(dest,original,latest,source,false,()=>false);
            verify(disabled.Verified&&!disabled.Projects.Enabled&&targetState.SequenceEqual(File.ReadAllBytes(to)),
                "strict switch leaves target settings untouched");
            var report=InspectForSwitch(dest,original,latest,source,true,()=>false);
            verify(report.Verified&&report.Before==latest&&report.Expected==2,"latest task is present on the first read after switching");
            verify(HistoryDigest(original)==originalState&&sourceState.SequenceEqual(File.ReadAllBytes(from)),
                "display-only switch preserves source settings and the native index byte for byte");
            VerifyDesktopLayout(dest,id,"fixture-first",latest,verify);
            verify(PlacementOf(original,latest).Project==id&&PlacementOf(original,latest).Section==""&&
                PlacementOf(original,independent).Project==""&&PlacementOf(original,independent).Section=="",
                "project and standalone tasks retain their own sections without automatic pins");
            using(var client=open(dest)){
                VerifyStableProject(verify,original,report);
                var data=Json.Val(client.Call("project/list",new{limit=100},4),"data") as IList;
                var rows=List(client,new{limit=20,projectId=id,useStateDbOnly=true,modelProviders=new string[0]});
                verify(report.Projects.Kept==2&&data!=null&&data.Cast<Map>().Select(m=>Json.Str(m,"id")).OrderBy(x=>x).SequenceEqual(new[]{id,other}.OrderBy(x=>x))&&
                    rows.Any(row=>Json.Str(row,"id")==latest),"fresh native server lists both projects and latest task after profile switch");
                verify(Indexed(client,new[]{independent},false).Contains(independent)&&
                    !Indexed(client,new[]{independent},true).Contains(independent),"account-only visibility remains unchanged");
            }
        }
        WithIndex(original,true,db=>Sql(db,"UPDATE threads SET recency_at_ms=2000000001000 WHERE id=?1",null,independent));
        var latestIndependent=InspectForSwitch(homes[0],original,independent,homes[1],true,()=>false);
        VerifyStableProject(verify,original,latestIndependent);
        verify(latestIndependent.Verified&&latestIndependent.Before==independent&&PlacementOf(original,latest).Project==id&&
            PlacementOf(original,independent).Stamp==null&&latestIndependent.Projects.Added==0,
            "a new standalone message keeps both existing projects and the earlier project conversation");
        using(var client=open(homes[0])){
            client.Call("thread/section/move",new{threadId=latest,sectionId=PinnedSection},3);
        }
        var manual=PlacementOf(original,latest).Stamp;
        var saved=HistoryDigest(original);
        var again=InspectForSwitch(homes[1],original,independent,homes[0],true,()=>false);
        verify(again.Verified&&manual!=null&&PlacementOf(original,latest).Stamp==manual&&
            PlacementOf(original,latest).Project==id&&saved==HistoryDigest(original),"manual pins, positions and project IDs remain identical");
        var rejected=StageProjects(original,homes[0],homes[0]);
        verify(rejected.Projects.Warning,"source never doubles as writable target");
    }
}
}
