using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using QuotaDesk;
using Map = System.Collections.Generic.Dictionary<string,object>;

internal static class SwitchTests {
    const string Home=@"C:\Test Profile\0123456789abcdef0123456789abcdef";
    const string DefaultHome=@"C:\Test Profile\.codex";
    const string Address="second@example.invalid";
    const string User="synthetic-2";
    const string Group="demo group";

    static void Assert(bool ok,string message){
        if(!ok)throw new Exception("Switch test failed: "+message);
        Console.WriteLine("PASS "+message);
    }
    static string Fails(Action action){
        try{action();}catch(Problem e){return e.Message;}
        throw new Exception("Expected switch failure.");
    }
    static void Cancelled(Action action){
        try{action();}catch(OperationCanceledException){return;}
        throw new Exception("Expected switch cancellation.");
    }
    static Map Identity(){
        return new Map{{"userId",User},{"account",new Map{{"type","chatgpt"},{"email",Address},{"workspaceName",Group}}}};
    }
    sealed class Fixture:IProfileHost,IProfileReader {
        public Entry Row=new Entry{Home=Home,Email=Address,UserId=User,Workspace=Group,Authorized=true,Cached=true};
        public Map Current=Identity();
        internal readonly List<string> Calls=new List<string>();
        internal readonly List<string> Notes=new List<string>();
        internal bool Live=true,Owner,RejectCommit,BadProfile,MountFailure,NoExit,CloseError,Ambiguous,OwnerMismatch;
        internal bool CancelOnRead,CancelOnClose,CheckFailure,ReportFailure,DefaultFailure;
        internal readonly CancellationTokenSource Stop=new CancellationTokenSource();
        public Map Read(string home,CancellationToken token){
            if(home!=Home||token!=Stop.Token)throw new Exception("Unexpected profile lookup.");
            Calls.Add("identity");
            if(CancelOnRead)Stop.Cancel();
            return Current;
        }
        public bool Running(){
            Calls.Add("running");
            if(CheckFailure)throw new Problem("cannot check desktop");
            return Live;
        }
        public bool OwnsWindow(string home){
            if(home!=Home)throw new Exception("Unexpected owner lookup.");
            Calls.Add("owner");return Live&&Owner;
        }
        public void Close(){
            Calls.Add("close");
            if(CancelOnClose)Stop.Cancel();
            if(!Live)throw new Exception("Tried to close a stopped client.");
            if(CloseError)throw new Problem("blocked close");
            if(!NoExit){Live=false;Owner=false;}
        }
        public void StartProfile(string home){
            if(Live||home!=Home)throw new Exception("Duplicate or unexpected profile launch.");
            Calls.Add("launch");Live=true;Owner=!OwnerMismatch;
            if(Ambiguous)throw new Problem("unconfirmed launch");
        }
        public void Start(){
            if(Live)throw new Exception("Duplicate default launch.");
            Calls.Add("default");Live=true;Owner=false;
            if(DefaultFailure)throw new Problem("unconfirmed default launch");
        }
        void Check(string home){
            if(home!=Home)throw new Exception("Unexpected profile validation.");
            Calls.Add("validate");
            if(BadProfile)throw new Problem("invalid profile");
        }
        void Prepare(string home){
            if(home!=Home)throw new Exception("Unexpected history destination.");
            Calls.Add("prepare");
            if(MountFailure)throw new Problem("cannot connect to shared history");
        }
        void Report(string message){
            if(ReportFailure)throw new Problem("progress blocked");
            Notes.Add(message);
        }
        bool Commit(){Calls.Add("commit");return !RejectCommit;}
        internal string Switch(){
            return new ProfileSwitch(this,this,Check,Prepare).Run(Row,Stop.Token,Report,Commit);
        }
        internal string Restore(){return ProfileSwitch.Restore(this,Stop.Token,Report,Commit);}
        internal string Trace {get{return String.Join(",",Calls);}}
        internal bool Untouched {get{return Live&&!Calls.Any(x=>x=="prepare"||x=="close"||x=="launch"||x=="default");}}
    }
    static void Arguments(){
        const string exe=@"C:\Test Client\ChatGPT.exe";
        const string quoted="\""+exe+"\"";
        Assert(WindowsHost.IsDefault(quoted)&&WindowsHost.IsDefault(quoted+" --url=codex://thread?value=--type=renderer"),"recognize default app and ignore embedded flag text");
        Assert(!WindowsHost.IsDefault(quoted+" --type=renderer")&&!WindowsHost.IsDefault(quoted+" \"--TYPE=gpu-process\""),"ignore renderer and GPU processes");
        Assert(!WindowsHost.IsDefault(quoted+" --user-data-dir=\"other profile\"")&&!WindowsHost.IsDefault(quoted+" --user-data-dir \"other profile\""),"ignore legacy independent windows");
        const string legacy=@"C:\Test Profile\QuotaDesk\Desktop\0123456789abcdef0123456789abcdef";
        string one=quoted+" --user-data-dir=\""+legacy+"\"";
        Assert(WindowsHost.Matches(one,legacy)&&WindowsHost.Matches(quoted+" --user-data-dir \""+legacy+"\"",legacy),
            "legacy closure requires the complete selected user data directory");
        Assert(!WindowsHost.Matches(one,legacy+"a")&&!WindowsHost.Matches(quoted,legacy)&&
            !WindowsHost.Matches(one+" --type=renderer",legacy)&&!WindowsHost.Matches(one+" --user-data-dir=x",legacy),
            "other profiles, main client, helper processes and ambiguous paths never match legacy target");
        Fails(()=>WindowsHost.IsDefault(null));Fails(()=>WindowsHost.IsDefault("  "));
        Assert(true,"missing process arguments fail closed");
        string beforeHome=Environment.GetEnvironmentVariable("CODEX_HOME");
        string beforeDb=Environment.GetEnvironmentVariable("CODEX_SQLITE_HOME");
        var info=PackagedLaunch.Info(exe,Home,DefaultHome);
        Assert(!info.UseShellExecute&&info.FileName==exe&&info.WorkingDirectory==@"C:\Test Client"&&String.IsNullOrEmpty(info.Arguments),
            "no CLI arguments, shell forwarding or independent --user-data-dir");
        var env=info.EnvironmentVariables;
        Assert(env["CODEX_HOME"]==Home&&env["CODEX_SQLITE_HOME"]==DefaultHome&&env["CODEX_ELECTRON_USER_DATA_PATH"]==null,
            "reuse profile authorization with the original SQLite location and default desktop data");
        var scoped=env.Keys.Cast<string>().Where(k=>k.StartsWith("CODEX_",StringComparison.OrdinalIgnoreCase)).OrderBy(k=>k).ToArray();
        Assert(scoped.SequenceEqual(new[]{"CODEX_HOME","CODEX_SQLITE_HOME"})&&
            !env.Keys.Cast<string>().Any(k=>new[]{"CHATGPT_","OPENAI_","QD_","ELECTRON_","NODE_OPTIONS","OTEL_","RUST_LOG","SENTRY_","MCP_"}
            .Any(prefix=>k.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))),"only two application overrides and no helper settings");
        Assert(Environment.GetEnvironmentVariable("CODEX_HOME")==beforeHome&&Environment.GetEnvironmentVariable("CODEX_SQLITE_HOME")==beforeDb,
            "launcher changes only the new process environment");
        Assert(PackagedLaunch.Inside(new[]{"--launch-profile","..","bad"})==2&&
            PackagedLaunch.Inside(new[]{"--launch-profile",new string('a',32),"not-a-guid"})==2&&
            PackagedLaunch.Inside(new[]{"--launch-profile",new string('a',32),new string('b',32),"extra"})==2,
            "reject malformed helper inputs without dispatch");
    }
    public static void Run(){
        Arguments();
        var f=new Fixture();
        f.Switch();
        Assert(f.Trace=="validate,identity,owner,running,commit,prepare,close,running,launch,owner"&&f.Live&&f.Owner,
            "cached authorization checked once, no browser redirect, single graceful restart");
        Assert(typeof(IProfileReader).GetMethods().Length==1&&typeof(IProfileReader).GetMethods()[0].Name=="Read"&&
            typeof(IProfileReader).GetMethods()[0].GetParameters().Select(p=>p.ParameterType).SequenceEqual(new[]{typeof(string),typeof(CancellationToken)}),
            "profile reader accepts no login flag, URL or credentials");
        Assert(f.Notes.Count>0&&f.Notes.All(s=>!s.Contains(Address)&&!s.Contains(Home)&&!s.Contains(User)),"progress messages keep synthetic identity private");
        var sync=new Fixture();
        new ProfileSwitch(sync,sync,h=>{},h=>{},null,h=>{
            Assert(!sync.Live&&!sync.Calls.Contains("launch"),"repair shared history after exit before first launch");
            sync.Calls.Add("sync");
        }).Run(sync.Row,sync.Stop.Token,s=>{},()=>true);
        Assert(sync.Trace.EndsWith("close,running,sync,running,launch,owner"),"one launch only after session reconciliation");
        f.Calls.Clear();f.Switch();
        Assert(f.Trace=="validate,identity,owner"&&f.Untouched,"same selected process does not restart");
        f=new Fixture{Live=false};f.Switch();
        Assert(f.Live&&f.Owner&&!f.Calls.Contains("close")&&f.Calls.Count(x=>x=="launch")==1,"already stopped client starts once");
        foreach(var field in new[]{"email","userId","workspaceName","type"}){
            f=new Fixture();
            if(field=="userId")f.Current[field]="different";
            else Json.Obj(f.Current,"account")[field]="different";
            Fails(()=>f.Switch());
            Assert(f.Trace=="validate,identity"&&f.Untouched,"wrong "+field+" stops before closing");
        }
        f=new Fixture{Current=new Map{{"account",null}}};
        var missing=Fails(()=>f.Switch());
        Assert(f.Trace=="validate,identity"&&f.Untouched&&missing.Contains("重新授权"),"missing login requests manual action without interactive retry");
        f=new Fixture{Current=new Map()};
        Fails(()=>f.Switch());
        Assert(f.Untouched&&!f.Calls.Contains("commit"),"malformed identity response leaves client running");
        f=new Fixture();
        f.Row.AccountId="account-A";f.Row.RoutingBound=true;
        f.Current["workspaceRouting"]=new Map{{"chatgptAccountId","account-B"}};
        Fails(()=>f.Switch());
        Assert(f.Untouched,"same display name and user ID cannot authorize switching to a different stable workspace ID");
        f.Current.Remove("workspaceRouting");Fails(()=>f.Switch());
        Assert(f.Untouched,"a previously verified workspace ID cannot silently disappear");
        f.Current["workspaceRouting"]=new Map{{"chatgptAccountId","account-A"}};
        f.Switch();Assert(f.Owner,"same stable workspace ID allows a switch");
        foreach(var mode in new[]{"no-row","unauthorized","needs-login","closed","email","user"}){
            f=new Fixture();
            if(mode=="no-row")f.Row=null;
            if(mode=="unauthorized")f.Row.Authorized=false;
            if(mode=="needs-login")f.Row.NeedsLogin=true;
            if(mode=="closed")f.Row.AccountClosed=true;
            if(mode=="email")f.Row.Email="";
            if(mode=="user")f.Row.UserId="";
            Fails(()=>f.Switch());
            Assert(f.Calls.Count==0&&f.Untouched,"blocked account before lookup: "+mode);
        }
        f=new Fixture{BadProfile=true};Fails(()=>f.Switch());
        Assert(f.Trace=="validate"&&f.Untouched,"failed profile check blocks lookup");
        f=new Fixture{CheckFailure=true};Fails(()=>f.Switch());
        Assert(f.Untouched&&!f.Calls.Contains("commit"),"desktop status failure blocks commit");
        f=new Fixture{ReportFailure=true};Fails(()=>f.Switch());
        Assert(f.Untouched,"blocked progress does not close client");
        f=new Fixture();f.Stop.Cancel();Cancelled(()=>f.Switch());
        Assert(f.Calls.Count==0&&f.Untouched,"pre-cancelled operation performs no lookup");
        f=new Fixture{CancelOnRead=true};Cancelled(()=>f.Switch());
        Assert(f.Trace=="validate,identity"&&f.Untouched,"cancellation after identity check blocks commit");
        f=new Fixture{CancelOnClose=true};Cancelled(()=>f.Switch());
        Assert(!f.Calls.Contains("launch"),"cancelling while waiting at the tray prevents a launch");
        f=new Fixture{CancelOnClose=true};Cancelled(()=>f.Restore());
        Assert(!f.Calls.Contains("default"),"a cancelled exit never launches the default client");
        f=new Fixture{RejectCommit=true};Cancelled(()=>f.Switch());
        Assert(f.Trace.EndsWith("commit")&&f.Untouched,"cancelled commit leaves original process untouched");
        f=new Fixture{MountFailure=true};Fails(()=>f.Switch());
        Assert(f.Live&&f.Trace.EndsWith("prepare")&&!f.Calls.Contains("close"),"history preparation failure before shutdown");
        f=new Fixture{CloseError=true};Fails(()=>f.Switch());
        Assert(f.Live&&f.Trace.EndsWith("close")&&!f.Calls.Contains("launch"),"refused close preserves client");
        int disconnected=0;
        var guarded=new ProfileSwitch(f,f,h=>{},h=>{},h=>{if(h==Home)disconnected++;});
        Fails(()=>guarded.Run(f.Row,f.Stop.Token,s=>{},()=>true));
        Assert(disconnected==1&&f.Live&&!f.Calls.Contains("launch"),"disconnect history on failed shutdown");
        f=new Fixture{NoExit=true};Fails(()=>f.Switch());
        Assert(f.Live&&f.Trace.EndsWith("close,running")&&!f.Calls.Contains("launch"),"tray process blocks second window");
        f=new Fixture{Ambiguous=true};Fails(()=>f.Switch());
        Assert(f.Calls.Count(x=>x=="launch")==1&&!f.Calls.Contains("default"),"ambiguous launch never triggers a second dispatch");
        f=new Fixture{OwnerMismatch=true};Fails(()=>f.Switch());
        Assert(f.Trace.EndsWith("launch,owner")&&f.Live&&!f.Owner&&!f.Calls.Contains("default"),"wrong process owner after launch is not reported as success");
        f=new Fixture{Owner=true};f.Restore();
        Assert(f.Trace=="running,commit,close,running,default"&&f.Live&&!f.Owner,"restore default app without reading login or modifying profile");
        f=new Fixture{Live=false};f.Restore();
        Assert(f.Live&&!f.Calls.Contains("close")&&f.Calls.Count(x=>x=="default")==1,"restore default when client already stopped");
        f=new Fixture{RejectCommit=true};Cancelled(()=>f.Restore());
        Assert(f.Untouched,"cancelled default restore keeps process");
        f=new Fixture();f.Stop.Cancel();Cancelled(()=>f.Restore());
        Assert(f.Untouched&&!f.Calls.Contains("commit"),"pre-cancelled restore blocks commit");
        f=new Fixture{NoExit=true};Fails(()=>f.Restore());
        Assert(f.Live&&!f.Calls.Contains("default"),"tray process blocks default restore");
        f=new Fixture{DefaultFailure=true};Fails(()=>f.Restore());
        Assert(f.Calls.Count(x=>x=="default")==1&&!f.Calls.Contains("launch"),"ambiguous default dispatch not retried");
    }
}
