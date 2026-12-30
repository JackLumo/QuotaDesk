using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using QuotaDesk;
using Map=System.Collections.Generic.Dictionary<string,object>;

internal static partial class UiTests {
    const string Mode="fixture-mode.txt",TraceFile="fixture-trace.txt";
    internal static bool SimulateTimeout(string dir,string name,Map request,Action<object> ok,Action<object> fail){
        if(String.IsNullOrEmpty(dir)||!File.Exists(Path.Combine(dir,Mode)))return false;
        string mode=File.ReadAllText(Path.Combine(dir,Mode));
        string trace=Path.Combine(dir,TraceFile);
        string mark=name=="initialize"?"I":name=="account/read"?"A":name=="account/rateLimits/read"?
            (object.Equals(Json.Val(Json.Obj(request,"params"),"excludeResetCreditDetails"),true)?"B":"D"):"";
        if(mark=="")return false;
        File.AppendAllText(trace,mark);
        if(mode==mark||mode=="usage"&&(mark=="B"||mark=="D")||mode=="first"&&mark=="D"){
            Thread.Sleep(15000);return true;
        }
        if(name=="account/rateLimits/read"){
            if(mode=="gateway"&&mark=="D"){
                fail(new{code=-32603,data=new{httpStatusCode=504},message="private text"});return true;
            }
            if(mode=="unauthorized"){
                fail(new{code=-32603,data=new{httpStatusCode=401},message="private text"});return true;
            }
            ok(new{rateLimits=new{primary=new{windowDurationMins=300,usedPercent=38}},
                   rateLimitResetCredits=new{availableCount=1}});
            return true;
        }
        return false;
    }
    static string TraceOf(Entry row){
        string path=Path.Combine(row.Home,TraceFile);
        return File.Exists(path)?File.ReadAllText(path):"";
    }
    static void SetMode(Entry e,string mode){
        File.WriteAllText(Path.Combine(e.Home,Mode),mode);
        File.WriteAllText(Path.Combine(e.Home,TraceFile),"");
    }
    static Entry RefreshMock(Entry e,bool basic=false){
        return Entry.Query(e,Assembly.GetExecutingAssembly().Location,false,
            u=>{throw new Exception("unexpected authorization");},CancellationToken.None,null,null,basic);
    }
    sealed class MockOfflineClient:IProfileHost {
        public bool Started,Closed;
        public int Opens;
        public bool Running(){return !Closed||Started;}
        public void Close(){Closed=true;}
        public void Start(){throw new Exception("unexpected default launch");}
        public void StartProfile(string home){if(!Closed)throw new Exception("overlapping launch");Started=true;Opens++;}
        public bool OwnsWindow(string home){return Started;}
    }
    static void WaitWhile(Func<bool> test,int ms){
        var clock=Stopwatch.StartNew();
        while(test()&&clock.ElapsedMilliseconds<ms)Pump(10);
    }
    static void InterruptRefresh(bool cards){
        var desk=new Desk();
        var row=Profiles.Add(1);
        row.Email="old@example.invalid";row.Finding="请求超时";row.Error="旧版超时";
        SetMode(row,"usage");
        var neighbor=Profiles.Add(2);
        neighbor.Email="another@example.invalid";neighbor.Authorized=true;neighbor.UserId="neighbor";
        SetMode(neighbor,"usage");
        var host=new MockOfflineClient();
        desk.TestSwitch=(target,stop,progress,commit)=>new ProfileSwitch(host,h=>{
            if(h!=row.Home||!File.Exists(Path.Combine(h,"config.toml")))throw new Exception("wrong local target");
        },h=>{}).Run(target,stop,progress,commit);
        desk.LoadRows(new[]{row,neighbor});
        if(cards)Click((Button)desk.Win.FindName("GridMode"));
        var refresh=(Button)desk.Win.FindName("Refresh");
        Click(refresh);
        WaitWhile(()=>!TraceOf(row).Contains("B")||!TraceOf(neighbor).Contains("B"),6000);
        Assert(TraceOf(row)=="IAB"&&TraceOf(neighbor)=="IAB"&&!refresh.IsEnabled,
            "batch uses summary reads and is blocked on two simulated quota requests");
        var panel=(Panel)desk.Win.FindName(cards?"Tiles":"Rows");
        var swap=Find<Button>((FrameworkElement)panel.Children[0],"RowSwitch");
        Assert(swap!=null&&swap.IsEnabled,"switch stays enabled during stalled "+(cards?"card":"list")+" refresh");
        var clock=Stopwatch.StartNew();Click(swap);
        WaitWhile(()=>!refresh.IsEnabled,1800);
        Assert(host.Closed&&host.Started&&host.Opens==1&&refresh.IsEnabled&&clock.ElapsedMilliseconds<1800,
            "switch interrupts requests and restarts without waiting for response ("+clock.ElapsedMilliseconds+" ms)");
        string status=((TextBlock)desk.Win.FindName("Status")).Text;
        Pump(750);
        Assert(status.Contains("重启")&&((TextBlock)desk.Win.FindName("Status")).Text==status&&
            TraceOf(row)=="IAB"&&TraceOf(neighbor)=="IAB"&&desk.Showing().All(r=>!r.Busy)&&
            !File.Exists(Path.Combine(row.Home,"quota-view-v13.dat")),
            "late refresh callbacks cannot change the selected profile, cache or success message");
        desk.Win.Close();
    }
    internal static void Offline(){
        var source=Profiles.Add(1);SetMode(source,"ok");
        var good=RefreshMock(source);
        Assert(good.Checked.HasValue&&good.Short.Left==62&&TraceOf(source)=="IAD"&&good.CanSwitchLocally,
            "ordinary single-account check requests detailed expiry information");
        try{
            Bridge.TestTimeoutMs=1200;
            foreach(string mode in new[]{"I","A","usage"}){
                SetMode(good,mode);
                var stale=RefreshMock(good);
                string expected=mode=="I"?"II":mode=="A"?"IAIA":"IADIAB";
                string finding=mode=="I"?"启动超时":mode=="A"?"登录读取超时":"额度超时";
                Assert(TraceOf(good)==expected&&stale.Stale&&stale.Health==finding&&stale.Error==""&&
                    !stale.Explanation.Contains("请检查连接")&&stale.Checked==good.Checked&&stale.Short.Left==62&&
                    stale.UserId==good.UserId&&stale.CanSwitchLocally&&stale.Attempted>good.Attempted,
                    "one retry, specific cause and last successful quota preserved for "+mode);
                Assert(Snapshot.Save(stale),"save cached timeout indication");
                var back=Snapshot.Load(stale.Home,stale.Index);
                Assert(back.Stale&&back.Health==finding&&back.CanSwitchLocally&&back.Short.Left==62&&back.Checked.HasValue,
                    "cached result and offline switch survive reload after "+mode);
                SetMode(good,"ok");var fresh=RefreshMock(back);
                Assert(fresh.Checked.HasValue&&!fresh.Stale&&fresh.Finding==""&&TraceOf(good)=="IAD",
                    "a successful refresh clears the timeout warning");
            }
            SetMode(good,"usage");
            int prompts=0;
            var login=Entry.Query(good,Assembly.GetExecutingAssembly().Location,true,u=>{prompts++;},CancellationToken.None);
            Assert(prompts==1&&TraceOf(good)=="IAD"&&!login.Stale&&login.Authorized&&login.CanSwitchLocally&&login.Short==null,
                "login completes once and is never replayed when subsequent usage times out");
            SetMode(good,"A");
            var legacy=good.UsageCopy();legacy.Authorized=false;legacy.UserId="";legacy.Checked=null;
            var old=RefreshMock(legacy);
            Assert(!old.Stale&&old.CanSwitchLocally&&!old.Authorized&&old.Email==legacy.Email&&old.Short==null,
                "older row with only an email can still restart without claiming login success");
            foreach(var mode in new[]{"first","gateway"}){
                SetMode(good,mode);
                var retried=RefreshMock(good);
                Assert(!retried.Stale&&retried.Error==""&&retried.Short!=null&&retried.Short.Left==62&&
                    retried.Cards.Count==1&&retried.Cards.SummaryOnly&&TraceOf(good)=="IADIAB",
                    "retry uses a new process without the optional detail call for "+mode);
            }
            SetMode(good,"unauthorized");
            var rejected=RefreshMock(good);
            Assert(!rejected.Stale&&rejected.Health=="认证未通过"&&TraceOf(good)=="IAD",
                "authorization rejection is not retried as a timeout");
            SetMode(good,"usage");
            var different=good.UsageCopy();different.UserId="previous-user";
            var mismatch=RefreshMock(different);
            Assert(!mismatch.Stale&&mismatch.Short==null&&!mismatch.Checked.HasValue&&mismatch.Error!=""&&
                mismatch.UserId!=different.UserId,"old usage is never attributed to a different account");
        }finally{Bridge.TestTimeoutMs=0;}
        InterruptRefresh(false);InterruptRefresh(true);
    }
}
