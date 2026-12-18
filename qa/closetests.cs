using System;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.IO;
using Map=System.Collections.Generic.Dictionary<string,object>;
using QuotaDesk;

internal static class CloseTests {
    const string Ready="sleeper-ready";
    const string Safe="self-stop-blocked";

    public static int Fixture(string[] args){
        if(args.Length!=2||args[0]!="--qa-sleeper")return 70;
        if(args[1]=="self"){
            // 在子进程中测试，避免误关测试进程。
            using(var self=Process.GetCurrentProcess()){
                try{AutoClose.Stop(self,()=>true,s=>{},80,500);}
                catch(Problem){Console.WriteLine(Safe);return 0;}
            }
            return 71;
        }
        if(args[1]!="brief"&&args[1]!="hold")return 72;
        Console.WriteLine(Ready);
        Console.Out.Flush();
        if(args[1]=="brief"){Thread.Sleep(260);return 0;}
        var done=new ManualResetEvent(false);
        ThreadPool.QueueUserWorkItem(delegate {
            try{Console.ReadLine();}catch(System.IO.IOException){}
            done.Set();
        });
        return done.WaitOne(10000)?0:73;
    }

    static void Assert(bool ok,string name){
        if(!ok)throw new Exception("AutoClose: "+name);
        Console.WriteLine("PASS "+name);
    }
    static bool Blocked(Action test){
        try{test();return false;}catch(Problem){return true;}
    }
    static Process Start(string mode){
        var info=new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--qa-sleeper "+mode){
            UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,
            RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true
        };
        var child=Process.Start(info);
        if(child==null)throw new Exception("QA sleeper failed to start.");
        try{
            var line=child.StandardOutput.ReadLineAsync();
            if(!line.Wait(2500)||line.Result!=(mode=="self"?Safe:Ready))
                throw new Exception("QA sleeper handshake failed: "+mode);
            return child;
        }catch{Release(child);throw;}
    }
    static void Release(Process p){
        if(p==null)return;
        try{
            try{p.StandardInput.Close();}catch(System.IO.IOException){}
            p.WaitForExit(800);
        }finally{p.Dispose();}
    }
    sealed class TestHost:IProfileHost,IProfileReader,IDisposable {
        internal Process Client;
        internal bool Forced,Ready,Released;
        internal int LaunchCount;
        public TestHost(){Client=CloseTests.Start("hold");}
        public bool Running(){return Client!=null&&!Client.HasExited;}
        public bool OwnsWindow(string home){return Ready&&Running();}
        public void Close(){
            int old=Client.Id;
            Forced=AutoClose.Stop(Client,()=>Client.Id==old,s=>{});
            Released=Client.HasExited;Ready=false;
        }
        public void StartProfile(string home){
            if(Running()||!Released||home!="fixture")throw new Exception("invalid dispatch");
            LaunchCount++;Release(Client);Client=CloseTests.Start("hold");Ready=true;
        }
        public void Start(){throw new Exception("unexpected fallback");}
        public Map Read(string home,CancellationToken token){
            return new Map{{"userId","fixture-id"},{"account",new Map{{"type","chatgpt"},{"email","fixture@example.invalid"}}}};
        }
        public void Dispose(){Release(Client);}
    }
    public static void Run(){
        Process brief=null,untouched=null,target=null,guard=null;
        try{
            brief=Start("brief");
            Assert(!brief.HasExited&&!AutoClose.Stop(brief,()=>true,s=>{},1200,900)&&
                brief.HasExited&&brief.ExitCode==0,"windowless child exits during grace without force");
            Assert(!AutoClose.Stop(brief,()=>true,s=>{},90,900),"already exited child is a no-op");
            guard=Start("self");
            Assert(guard.WaitForExit(1200)&&guard.ExitCode==0,"self stop rejected inside isolated test child");

            untouched=Start("hold");
            target=Start("hold");
            int checks=0;
            Assert(Blocked(()=>AutoClose.Stop(target,()=>{checks++;return false;},s=>{},90,900))&&
                checks>0&&!target.HasExited,"mismatched identity rejected before shutdown");
            checks=0;
            Assert(Blocked(()=>AutoClose.Stop(target,()=>++checks==1,s=>{},130,900))&&
                checks>=2&&!target.HasExited,"identity changed before force, sleeper still running");
            checks=0;
            var timer=Stopwatch.StartNew();
            bool forced=AutoClose.Stop(target,()=>{checks++;return true;},s=>{},180,1200);
            Assert(forced&&target.HasExited&&checks>=2,"verified stalled QA child is force-closed after recheck");
            Assert(timer.ElapsedMilliseconds>=150,"no-window sleeper still receives grace period");
            Assert(!untouched.HasExited,"other QA process with the same executable remains alive");
        }finally{
            Release(target);Release(untouched);Release(brief);Release(guard);
        }
        using(var host=new TestHost()){
            var row=new Entry{Home="fixture",UserId="fixture-id",Email="fixture@example.invalid",Authorized=true};
            var clock=Stopwatch.StartNew();
            new ProfileSwitch(host,host,x=>{},x=>{}).Run(row,CancellationToken.None,x=>{},()=>true);
            Assert(host.Forced&&host.Released&&host.LaunchCount==1&&host.OwnsWindow("fixture"),
                "stalled fixture exits before the selected replacement launches exactly once");
            Assert(clock.ElapsedMilliseconds>=2950,"full three second grace period in integrated switch");
        }
    }
}
