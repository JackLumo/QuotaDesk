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
        string root=Folder(Directory.GetCurrentDirectory(),"history-tests-"+Guid.NewGuid().ToString("N"));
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
            Assert(Linked(s)&&Linked(a)&&File.ReadAllText(Path.Combine(a,"old.txt"))=="synthetic archive","empty managed directories linked, including archive");
            File.WriteAllText(cfg,"sqlite_home = 'override'\n");
        }finally{SharedHistory.Detach(managed,home);}
        SharedHistory.Detach(managed,home);
        Assert(!Linked(s)&&!Linked(a)&&File.Exists(marker)&&File.Exists(archMarker)&&File.ReadAllText(cfg).Contains("override"),"repeated detachment leaves original and user config untouched");
    }
}
