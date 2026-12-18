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
            Assert(SessionIndex.Prepare(managed,home,new[]{managed},System.Reflection.Assembly.GetExecutingAssembly().Location)
                 &&File.ReadAllText(Path.Combine(managed,"list-seen.txt"))==home,"switch warmup scans files with shared database before launch");
            Assert(Linked(s)&&Linked(a)&&File.ReadAllText(Path.Combine(a,"old.txt"))=="synthetic archive","empty managed directories linked, including archive");
            File.WriteAllText(cfg,"sqlite_home = 'override'\n");
        }finally{SharedHistory.Detach(managed,home);}
        SharedHistory.Detach(managed,home);
        Assert(!Linked(s)&&!Linked(a)&&File.Exists(marker)&&File.Exists(archMarker)&&File.ReadAllText(cfg).Contains("override"),"repeated detachment leaves original and user config untouched");
    }
}
namespace QuotaDesk {
internal static partial class SessionIndex {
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
        }finally{sqlite3_close(db);}
    }

    }
}
