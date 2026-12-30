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
                try{AutoClose.Stop(self,()=>true,s=>{},NoQuit,CancellationToken.None,80);}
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
    static bool NoQuit(Process p,Func<bool> verified){return false;}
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
        internal bool Ready,Released,SimulateStall;
        internal int QuitRequests;
        internal int LaunchCount;
        public TestHost(){Client=CloseTests.Start("hold");}
        public bool Running(){return Client!=null&&!Client.HasExited;}
        public bool OwnsWindow(string home){return Ready&&Running();}
        public void Close(){
            int old=Client.Id;
            AutoClose.Stop(Client,()=>Client.Id==old,s=>{},(p,verify)=>{
                QuitRequests++;
                if(SimulateStall||!verify())return false;
                p.StandardInput.Close();return true;
            },CancellationToken.None,500);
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
            AutoClose.Stop(brief,()=>true,s=>{},NoQuit,CancellationToken.None,1200);
            Assert(brief.HasExited&&brief.ExitCode==0,"windowless child exits during grace without force");
            AutoClose.Stop(brief,()=>{throw new Exception("unnecessary check");},s=>{},NoQuit,CancellationToken.None,90);
            Assert(brief.HasExited,"already exited child is a no-op");
            guard=Start("self");
            Assert(guard.WaitForExit(1200)&&guard.ExitCode==0,"self stop rejected inside isolated test child");

            untouched=Start("hold");
            target=Start("hold");
            int checks=0;
            Assert(Blocked(()=>AutoClose.Stop(target,()=>{checks++;return false;},s=>{},NoQuit,CancellationToken.None,90))&&
                checks>0&&!target.HasExited,"mismatched identity rejected before shutdown");
            checks=0;
            Assert(Blocked(()=>AutoClose.Stop(target,()=>++checks==1,s=>{},NoQuit,CancellationToken.None,130))&&
                checks>=2&&!target.HasExited,"changed process identity aborts the wait and leaves the sleeper alive");
            checks=0;
            var timer=Stopwatch.StartNew();
            int notices=0;
            Assert(Blocked(()=>AutoClose.Stop(target,()=>++checks==1,s=>{
                if(s==AutoClose.WaitHint)notices++;
            },NoQuit,CancellationToken.None,180))&&!target.HasExited&&checks>=2&&notices==1,
                "single warning and fresh verification before force, changed identity stays alive");
            Assert(timer.ElapsedMilliseconds>=150,"no-window sleeper still receives grace period");
            using(var cts=new CancellationTokenSource()){
                bool canceled=false;
                try{AutoClose.Stop(target,()=>true,s=>cts.Cancel(),NoQuit,cts.Token,1200);}
                catch(OperationCanceledException){canceled=true;}
                Assert(canceled&&!target.HasExited,"user can cancel the exit wait without terminating the client");
            }
            using(var cts=new CancellationTokenSource()){
                bool canceled=false;checks=0;
                try{AutoClose.Stop(target,()=>{if(++checks==2)cts.Cancel();return true;},s=>{},NoQuit,cts.Token,120);}
                catch(OperationCanceledException){canceled=true;}
                Assert(canceled&&!target.HasExited,"last-moment cancellation wins before forced exit");
            }
            notices=0;checks=0;
            AutoClose.Stop(target,()=>{checks++;return true;},s=>{if(s==AutoClose.ForceHint)notices++;},NoQuit,CancellationToken.None,180);
            Assert(target.HasExited&&target.ExitCode==1&&checks>=2&&notices==1,"a verified hidden sleeper exits automatically after grace");
            Assert(!untouched.HasExited,"other QA process with the same executable remains alive");
        }finally{
            Release(target);Release(untouched);Release(brief);Release(guard);
        }
        using(var host=new TestHost()){
            var row=new Entry{Home="fixture",UserId="fixture-id",Email="fixture@example.invalid",Authorized=true};
            host.SimulateStall=true;
            new ProfileSwitch(host,host,x=>{},x=>{}).Run(row,CancellationToken.None,x=>{},()=>true);
            Assert(host.Released&&host.LaunchCount==1&&host.OwnsWindow("fixture")&&host.QuitRequests==1,
                "a tray timeout automatically closes only the old process before one verified launch");
        }
        using(var host=new TestHost()){
            var row=new Entry{Home="fixture",UserId="fixture-id",Email="fixture@example.invalid",Authorized=true};
            host.SimulateStall=false;
            new ProfileSwitch(host,host,x=>{},x=>{}).Run(row,CancellationToken.None,x=>{},()=>true);
            Assert(host.Released&&host.LaunchCount==1&&host.OwnsWindow("fixture")&&host.QuitRequests==1,
                "a cooperative exit allows exactly one verified replacement");
        }
    }
}
