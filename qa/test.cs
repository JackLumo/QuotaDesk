using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Threading;
using System.Linq;
using System.Diagnostics;
using System.Reflection;
using System.Web.Script.Serialization;
using QuotaDesk;
using Map=System.Collections.Generic.Dictionary<string,object>;
class Test {
    static void Assert(bool b,string label){if(!b)throw new Exception(label); Console.WriteLine("PASS "+label);}
    static void LegacySave(string directory,object data){
        var salt=System.Text.Encoding.UTF8.GetBytes("QuotaDesk/1/"+Path.GetFileName(directory));
        var bytes=System.Text.Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(data));
        File.WriteAllBytes(Path.Combine(directory,"quota-view.dat"),System.Security.Cryptography.ProtectedData.Protect(bytes,salt,System.Security.Cryptography.DataProtectionScope.CurrentUser));
    }
    internal static void Snap(Desk desk,string name,int w,int h){
        var view=(FrameworkElement)desk.Win.Content;view.Measure(new Size(w,h));view.Arrange(new Rect(0,0,w,h));view.UpdateLayout();
        var img=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);img.Render(view);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(img));
        using(var f=File.Create(name+".png"))png.Save(f);
    }
    static void Write(object obj){Console.WriteLine(new JavaScriptSerializer().Serialize(obj));Console.Out.Flush();}
    static Diagnosis ErrCode(string code,int status=403){
        return Diagnosis.Analyze(new Map{{"code",-32603},{"data",new Map{{"statusCode",status},{"error",new Map{{"code",code}}}}}});
    }
    static void TestFindings() {
        foreach(string code in new[]{"account_suspended","account_deactivated","account_deleted"}){
            var finding=ErrCode(code);
            Assert(finding.AccountClosed&&!finding.RequiresLogin&&finding.Evidence.Contains(code),code);
        }
        foreach(string code in new[]{"app_session_terminated","account_session_expired","refresh_token_expired","refresh_token_invalidated","token_revoked","token_invalidated","invalid_grant"}){
            var finding=ErrCode(code,401);
            Assert(!finding.AccountClosed&&finding.RequiresLogin&&finding.Evidence.Contains(code),code);
        }
        Assert(ErrCode("refresh_token_reused",401).Label=="续期冲突","rotation conflict distinct from suspension");
        Assert(ErrCode("account_deactivated",503).Label=="服务异常","unreliable gateway failure");
        Assert(!ErrCode("workspace_deactivated").AccountClosed&&ErrCode("workspace_deactivated").Label=="工作区停用","workspace only");
        Assert(!ErrCode("",402).AccountClosed&&!ErrCode("",404).AccountClosed,"no account decision by 402/404");
        var hint=Diagnosis.RefreshHint("error Failed to refresh token: Your access token could not be refreshed because your refresh token was revoked. Please log out and sign in again.",true);
        Assert(hint!=null&&hint.RequiresLogin&&hint.Evidence.Contains("撤销"),"fixed CLI revocation message");
        bool loggedOut=false;
        try{Diagnosis.Identity(new Map{{"account",null}},hint);}catch(Diagnosis d){loggedOut=d.RequiresLogin&&d.Evidence.Contains("撤销");}
        Assert(loggedOut,"null identity with known failure");
        bool bad=false;
        try{Diagnosis.Identity(new Map());}catch(Diagnosis d){bad=!d.RequiresLogin&&!d.AccountClosed;}
        Assert(bad,"absent field is not logout");
        foreach(var s in new[]{"Not account_deactivated; do not reactivate","<html>account has been deactivated</html>","GET https://example.com/ failed: 403 Forbidden; content-type=application/json; body={\"code\":\"account_deleted\"}","quota exceeded for someone else, account_suspended"}){
            var d=Diagnosis.Analyze(new Map{{"message",s}});
            Assert(!d.AccountClosed&&!d.RequiresLogin,"do not infer from arbitrary text or non-official URL");
        }
        Assert(Diagnosis.Analyze(new Map{{"message","You do not have an account because it has been deleted or deactivated."}}).Label=="删除或停用","ambiguous official message");
        Assert(Diagnosis.Analyze(new Map{{"message","ChatGPT authentication required to read rate limits"}}).RequiresLogin,"explicit sign-in prompt");
        Assert(ErrCode("ETIMEDOUT",0).TimedOut&&Diagnosis.Analyze(new Map{{"message","request timed out"}}).TimedOut,
            "explicit client timeouts trigger the read-only retry path");
        Assert(!ErrCode("request_timeout",401).TimedOut&&!Diagnosis.Analyze(new Map{{"message","private text timed out"}}).TimedOut,
            "authentication errors and arbitrary text never trigger a timeout retry");
        var conflict=Diagnosis.Analyze(new Map{{"code","account_deleted"},{"data",new Map{{"error",new Map{{"code","token_invalidated"}}}}}});
        Assert(!conflict.AccountClosed&&!conflict.RequiresLogin,"conflicting structured signals");
    }
    static void TestDates(){
        Assert(ResetInfo.Read(null)==null&&ResetInfo.Read(new Map())==null,"no reset result is unknown");
        Assert(ResetInfo.Read(Json.Parse("{\"availableCount\":0}")).Count==0,"explicit zero");
        var summary=ResetInfo.Read(Json.Parse("{\"availableCount\":3,\"credits\":null}"));
        Assert(summary.Count==3&&summary.ShortText()=="未返回日期","available count without details");
        var list=ResetInfo.Read(Json.Parse(@"{""availableCount"":4,""credits"":[{""status"":""available"",""expiresAt"":2089930000},{""status"":""redeemed"",""expiresAt"":1899930000},{""status"":""available"",""expiresAt"":null},{""status"":""available"",""expiresAt"":2049930000}]}"));
        Assert(list.Count==4&&list.Expiries.Length==2&&list.Expiries[0]==2049930000&&list.WithoutExpiry==1&&list.Details().Contains("未提供到期日  1"),"reset details can be partial and sorted");
        Assert(Subscription.Parse(new Map{{"active_until","2027-01-01"}},"abc").Kind=="本期有效至","period end");
        Assert(Subscription.Parse(new Map{{"renewal_date","2027-01-01"}},"abc").Kind=="续费日","renewal distinct from end");
        Assert(Subscription.Parse(new Map{{"next_billing_date","2027-01-01"}},"abc").Kind=="下次账单","billing distinct from expiration");
        Assert(Subscription.Parse(new Map{{"account_id","xyz"},{"active_until","2027-01-01"}},"abc").Date=="","reject another workspace");
        Assert(Subscription.Parse(new Map{{"active_until","not a date"}},"abc").Date=="","reject malformed dates");
        Assert(Subscription.Parse(new Map{{"expires_at",1925008888000L}},"abc").Date==Subscription.Parse(new Map{{"expires_at",1925008888L}},"abc").Date,"milliseconds vs seconds");
        Assert(Subscription.Read(null,new Map{{"accountId",Guid.NewGuid().ToString()}},CancellationToken.None).Note.Contains("无法核对"),"no subscription request without verified account");
    }
    static void Mock(){
        // 真实 CLI 的 JSON-RPC 管道是 UTF-8，测试进程不能依赖 Windows 控制台的默认代码页。
        Console.SetIn(new StreamReader(Console.OpenStandardInput(),new System.Text.UTF8Encoding(false)));
        Console.SetOut(new StreamWriter(Console.OpenStandardOutput(),new System.Text.UTF8Encoding(false)){AutoFlush=true});
        string dir=Environment.GetEnvironmentVariable("CODEX_HOME");string line;
        while((line=Console.ReadLine())!=null){
            var req=Json.Parse(line);var id=Json.Val(req,"id");var name=Json.Str(req,"method");
            if(UiTests.SimulateTimeout(dir,name,req,result=>Write(new{id,result}),error=>Write(new{id,error})))continue;
            if(name=="initialize")Write(new{id,result=new{codexHome=dir}});
            if(name=="account/login/start"){
                Write(new{id,result=new{loginId="123",authUrl="https://auth.openai.com/mock"}});
                Write(new{method="account/login/completed",@params=new{loginId="123",success=true}});
            }
            if(name=="thread/list"){
                var prm=Json.Obj(req,"params");var root=Environment.GetEnvironmentVariable("CODEX_SQLITE_HOME");
                if(root!=null&&object.Equals(Json.Val(prm,"useStateDbOnly"),false)){
                    File.WriteAllText(Path.Combine(dir,"list-seen.txt"),root);
                    Write(new{id,result=new{data=new object[0]}});
                }else if(root!=null&&object.Equals(Json.Val(prm,"useStateDbOnly"),true)&&Json.Val(prm,"includedThreadIds")!=null){
                    Write(new{id,result=new{data=new object[0]}});
                }else Write(new{id,error=new{code=-1}});
            }
            if(name=="account/read"){
                if(dir.EndsWith("-empty"))Write(new{id,result=new{account=(object)null}});
                else Write(new{id,result=new{account=new{type="chatgpt",email=Path.GetFileName(dir)+"@example.com",planType="plus"},userId="demo-user"}});
            }
            if(name=="account/logout"){
                File.WriteAllText(Path.Combine(dir,"logout-seen.txt"),"yes");
                if(File.Exists(Path.Combine(dir,"reject-logout")))Write(new{id,error=new{code=-1}});
                else Write(new{id,result=new{}});
            }
            if(dir.Contains("ui-batch-")&&name=="getAuthStatus"){
                Thread.Sleep(450);Write(new{id,result=new{authMethod="none"}});continue;
            }
            if(name=="account/rateLimits/read"){
                if(dir.Contains("ui-batch-")){
                    File.AppendAllText(Path.Combine(dir,"reads.txt"),"1");Thread.Sleep(240);
                    Write(new{id,result=new{accountId="b53124f7-42bf-49d6-aa50-26f875cce161",ordinaryUsageAllowed=true,
                       rateLimits=new{primary=new{windowDurationMins=300,usedPercent=23},secondary=new{windowDurationMins=10080,usedPercent=15}},
                       rateLimitResetCredits=new{availableCount=0}}});continue;
                }
                if(!object.Equals(Json.Val(Json.Obj(req,"params"),"excludeResetCreditDetails"),false))throw new Exception("reset detail not requested");
                if(dir.Contains("mock-")&&!dir.Contains("bench-case-"))File.AppendAllText(Path.Combine(dir,"requests.txt"),"1");
                if(dir.EndsWith("-deactivated")){
                    Write(new{id,error=new{code=-32603,message="failed to fetch codex rate limits: GET https://chatgpt.com/backend-api/wham/usage failed: 403 Forbidden; content-type=application/json; body={\"error\":{\"code\":\"account_deactivated\",\"message\":\"private server diagnostic\"}}"}});continue;
                }
                if(dir.Contains("bench-case-"))Thread.Sleep(240);
                if(dir.EndsWith("-401")||dir.EndsWith("-429")||dir.EndsWith("-403")||dir.EndsWith("-500"))
                    Write(new{id,error=new{code=-32603,data=new{statusCode=int.Parse(dir.Substring(dir.Length-3))},message="private server diagnostic"}});
                else Write(new{id,result=new{rateLimits=new{primary=new{windowDurationMins=300,usedPercent=84,resetsAt=1940000000},secondary=new{windowDurationMins=10080,usedPercent=29},credits=new{balance="6"}}}});
            }
        }
    }
    static long Bench(string root,string exe,int concurrency){
        var rows=Enumerable.Range(0,12).Select(i=>new Entry{Home=Directory.CreateDirectory(Path.Combine(root,"bench-case-"+i)).FullName}).ToArray();
        var clock=Stopwatch.StartNew();
        System.Threading.Tasks.Parallel.ForEach(rows,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=concurrency},row=>{
            var item=Entry.Query(row,exe,false,u=>{},CancellationToken.None);
            if(!item.Checked.HasValue)throw new Exception("benchmark failed");
        });
        return clock.ElapsedMilliseconds;
    }
    [STAThread] static int Main(string[] args){
        try{
            if(args.Length==1&&args[0]=="--qa-uninstall")return UiTests.UninstallFixture();
            if(args.Length==1&&args[0]=="--qa-shell"){UiTests.Tray();return 0;}
            if(args.Length>0&&args[0]=="--qa-sleeper")return CloseTests.Fixture(args);
            if(args.Length!=0){Mock();return 0;}
            TestFindings();TestDates();SwitchTests.Run();HistoryTests.Run();CloseTests.Run();
            SynchronizationContext.SetSynchronizationContext(new System.Windows.Threading.DispatcherSynchronizationContext());
            var d=new Desk(); Snap(d,"empty",1060,660);
            var fixtures=new System.Collections.Generic.List<Entry>();
            for(int i=0;i<6;i++){
                var entry=new Entry{Index=i+1,Email=new[]{"atlas","river","nova","fern","cloud","ocean"}[i]+"@example.com",Plan="PLUS",UserId="test-user-"+i,Authorized=true};
                var result=new Map{{"rateLimits",new Map{{"primary",new Map{{"usedPercent",i==1?90:20},{"windowDurationMins",300},{"resetsAt",1925008888L}}},
                    {"secondary",new Map{{"usedPercent",45},{"windowDurationMins",10080},{"resetsAt",1925058888L}}},{"credits",new Map{{"balance","12.50"}}}}},
                    {"rateLimitResetCredits",new Map{{"availableCount",i==0?2:0},{"credits",new object[]{new Map{{"status","available"},{"expiresAt",1925008888L}}}}}},
                    {"ordinaryUsageAllowed",i!=5}};
                entry.Read(result);entry.Attempted=DateTime.Now;
                entry.Billing=Subscription.Parse(new Map{{"active_until","2030-12-12T12:30:00Z"}},"abc");
                if(i==2)entry.Apply(Diagnosis.Analyze(new Map{{"code","refresh_token_invalidated"},{"statusCode",401}}));
                if(i==3)entry.Apply(Diagnosis.Analyze(new Map{{"code","account_suspended"},{"statusCode",403}}));
                if(i==4)entry.Apply(Diagnosis.Analyze(new Map{{"statusCode",403}}));
                fixtures.Add(entry);
            }
            d.LoadRows(fixtures);Snap(d,"sample",1310,800);
            var container=(StackPanel)d.Win.FindName("Rows");
            var row=(Grid)((Border)container.Children[1]).Child;
            var button=(Button)((StackPanel)row.Children[6]).Children[0];
            Assert(((Button)((StackPanel)row.Children[6]).Children[1]).Name=="RowSwitch"&&d.Win.FindName("Saved")==null,"direct restart and no restore control");
            Assert(button.Name=="RowRefresh"&&d.Win.FindName("Demo")==null,"manual refresh and no demo");
            ((CheckBox)d.Win.FindName("Mask")).IsChecked=false;d.Draw();Snap(d,"small",1030,560);
            Assert(((StackPanel)d.Win.FindName("Rows")).Children.Count==6,"fixture row count");
            ((TextBox)d.Win.FindName("Search")).Text="nova";
            Assert(container.Children.Count==1,"filter by account");
            ((TextBox)d.Win.FindName("Search")).Clear();
            Assert(d.Win.FindName("Interval")==null&&d.Win.Icon!=null,"manual refresh and app icon");
            ((ComboBox)d.Win.FindName("Filter")).SelectedIndex=2;Assert(((StackPanel)d.Win.FindName("Rows")).Children.Count==1,"filter");
            ((ComboBox)d.Win.FindName("Filter")).SelectedIndex=4;Assert(container.Children.Count==1,"login filter");
            ((ComboBox)d.Win.FindName("Filter")).SelectedIndex=5;Assert(container.Children.Count==1,"restriction filter");
            ((ComboBox)d.Win.FindName("Filter")).SelectedIndex=6;Assert(container.Children.Count==1,"unconfirmed filter");
            ((ComboBox)d.Win.FindName("Filter")).SelectedIndex=7;Assert(container.Children.Count==1,"account status filter");
            ((Button)d.Win.FindName("CardsFilter")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Assert(container.Children.Count==1,"card filter");
            ((Button)d.Win.FindName("CardsFilter")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Assert(container.Children.Count==6,"clear card filter");
            var item=new Entry();item.Read(Json.Parse(@"{""rateLimits"":{""primary"":{""windowDurationMins"":10080,""usedPercent"":0}}}"));
            Assert(item.Short==null&&item.Long.Left==100&&item.Credits=="—","weekly only");
            var p=new Entry();p.Read(Json.Parse(@"{""rateLimits"":{""primary"":{""usedPercent"":105}}}"));Assert(p.Short.Left==0&&p.State==2,"over limit");
            p=new Entry();p.Read(Json.Parse(@"{""rateLimits"":{""primary"":{""usedPercent"":null}}}"));Assert(p.State==3&&p.Short==null,"missing data");
            p=new Entry();p.Read(Json.Parse(@"{""ordinaryUsageAllowed"":false,""rateLimits"":{""primary"":{""usedPercent"":10}}}"));Assert(p.State==3,"server restriction");
            var home=Path.GetFullPath("mock-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(home);
            string exe=Assembly.GetExecutingAssembly().Location;
            bool opened=false;
            var e=Entry.Query(new Entry{Home=home},exe,true,u=>opened=true,CancellationToken.None);
            Assert(opened&&!e.Unqueried&&e.Checked.HasValue&&File.ReadAllText(Path.Combine(home,"requests.txt"))=="1","one usage read after login");
            Assert(opened&&e.Email==Path.GetFileName(home)+"@example.com"&&e.State==2&&e.Short.Left==16&&e.Long.Left==71&&e.Credits=="6","OAuth/rateLimits");
            Assert(e.Health=="额度可查"&&e.CanOpen,"no inference from available percentages");
            Assert(Snapshot.Save(e),"encrypted snapshot save");
            var cached=Snapshot.Load(home,3);
            Assert(cached.Email==e.Email&&cached.Cached&&cached.Health=="额度可查"&&cached.Short.Left==16&&cached.Long.Left==71&&cached.CanOpen,"cached quota view");
            var sample=cached.UsageCopy();
            sample.LiveUtc=DateTime.UtcNow.AddSeconds(1);
            sample.Short=new Meter{Minutes=300,Left=12,Reset=cached.Short.Reset};
            Assert(Snapshot.SaveUsage(sample),"verified live measurements update the protected snapshot");
            var reopenedUsage=Snapshot.Load(home,3);
            Assert(reopenedUsage.LiveUtc!=DateTime.MinValue&&reopenedUsage.Short.Left==12&&reopenedUsage.Long.Left==71&&
                reopenedUsage.Checked==cached.Checked&&reopenedUsage.Attempted==cached.Attempted,"restart restores local measurements without changing the network timestamp");
            var stale=sample.UsageCopy();stale.LiveUtc=stale.LiveUtc.AddSeconds(-1);
            Assert(!Snapshot.SaveUsage(stale),"late background save cannot replace newer live data");
            stale=sample.UsageCopy();stale.UserId="other";stale.LiveUtc=stale.LiveUtc.AddSeconds(1);
            Assert(!Snapshot.SaveUsage(stale),"reject a different account's queued data");
            reopenedUsage.Checked=reopenedUsage.Checked.Value.AddMinutes(1);reopenedUsage.LiveUtc=DateTime.MinValue;
            Assert(Snapshot.Save(reopenedUsage)&&!Snapshot.SaveUsage(sample)&&Snapshot.Load(home,3).LiveUtc==DateTime.MinValue,
                "a newer manual result wins over a pending local save");
            Assert(Snapshot.Save(e),"restore offline fixture");
            Assert(!System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(Path.Combine(home,"quota-view-v13.dat"))).Contains("@example.com"),"no plaintext email in snapshot");
            Assert(Snapshot.Load(Directory.CreateDirectory(home+"-fresh").FullName,1).Health=="待刷新","no startup lookup required");
            var archive=Directory.CreateDirectory(home+"-cache").FullName;
            fixtures[0].Home=archive;Assert(Snapshot.Save(fixtures[0]),"save card and subscription metadata");
            var saved=Snapshot.Load(archive,1);
            Assert(saved.Cached&&saved.Cards.Count==2&&saved.Cards.Expiries.Length==1&&saved.Billing.Date.StartsWith("2030-12-12"),"reopen card and subscription details");
            fixtures[3].Home=archive;Snapshot.Save(fixtures[3]);
            var bad=Snapshot.Load(archive,1);
            Assert(bad.AccountClosed&&bad.Cached&&bad.Health=="账号已暂停"&&bad.Evidence.Contains("account_suspended"),"reopen account failure reason");
            var older=Directory.CreateDirectory(home+"-older").FullName;
            LegacySave(older,new{NeedsLogin=true,Error="legacy 401"});
            var old=Snapshot.Load(older,1);Assert(old.LegacyCache&&old.Health=="待复查"&&!old.NeedsLogin,"do not inherit unsupported v1.2 login conclusion");
            LegacySave(older,new{Authorized=true,UsageAllowed=false,Restricted=true,Checked=DateTime.Now,Attempted=DateTime.Now,Plan="PLUS"});
            var oldLimit=Snapshot.Load(older,1);Assert(oldLimit.LegacyCache&&oldLimit.Cached&&oldLimit.Health=="用量受限","keep last usage limit visible");
            File.SetLastWriteTimeUtc(Path.Combine(older,"quota-view.dat"),DateTime.UtcNow.AddMinutes(-1));
            fixtures[0].Home=older;Snapshot.Save(fixtures[0]);var freshLimit=Snapshot.Load(older,1);
            Assert(!freshLimit.LegacyCache&&freshLimit.Health=="普通用量可用"&&freshLimit.Cards.Count==2&&File.Exists(Path.Combine(older,"quota-view.dat")),"separate 1.3 cache keeps card details and older file");
            File.SetLastWriteTimeUtc(Path.Combine(older,"quota-view.dat"),DateTime.UtcNow.AddMinutes(1));
            Assert(Snapshot.Load(older,1).LegacyCache&&File.Exists(Path.Combine(older,"quota-view-v13.dat")),"prefer latest authorized profile result");
            Snapshot.Save(new Entry{Home=archive,Attempted=DateTime.Now,Error="未能访问本地配置"});
            Assert(Snapshot.Load(archive,1).Error=="未能访问本地配置","preserve current version local diagnostics");
            Assert(!Desktop.Valid("..")&&!Desktop.Valid("C:\\")&&Desktop.Valid(Guid.NewGuid().ToString("N")),"desktop accepts only IDs");
            Assert(typeof(Desktop).GetMethod("LaunchInsidePackage",BindingFlags.NonPublic|BindingFlags.Static)==null,"no legacy isolated launcher");
            var known=new System.Collections.Generic.Dictionary<string,object>{{"account",new System.Collections.Generic.Dictionary<string,object>{{"type","chatgpt"},{"email",e.Email}}},{"userId","demo-user"}};
            Assert(e.SameIdentity(known),"same account");
            known["userId"]="another-user";
            Assert(!e.SameIdentity(known),"refuse changed account");
            var labels=new System.Collections.Generic.Dictionary<string,string>{{"empty","需登录"},{"401","认证未通过"},{"403","访问被拒"},{"429","请求受限"},{"500","服务异常"},{"deactivated","账号已停用"}};
            foreach(string suffix in labels.Keys){
                var other=Directory.CreateDirectory(home+"-"+suffix).FullName;
                var check=Entry.Query(new Entry{Home=other},exe,false,u=>{throw new Exception();},CancellationToken.None);
                bool expired=suffix=="empty";
                Assert(check.Health==labels[suffix]&&check.NeedsLogin==expired&&check.AccountClosed==(suffix=="deactivated")&&
                    !check.Error.Contains("private")&&!check.Evidence.Contains("private")&&check.Attempted.HasValue&&(!expired||!check.CanOpen),"health "+suffix);
            }
            var restored=Entry.Query(e,exe,false,u=>{throw new Exception();},CancellationToken.None);
            Assert(restored.CanOpen&&restored.Email==e.Email&&restored.Error=="","reuse authorization without browser");
            var home2=Directory.CreateDirectory(home+"-2").FullName;
            var f=Entry.Query(new Entry{Home=home2},exe,false,u=>{},CancellationToken.None);
            Assert(e.Email!=f.Email&&f.Short.Left==16,"second account");
            var p1=Bridge.LaunchInfo(exe,home);var p2=Bridge.LaunchInfo(exe,home2);
            var checkSi=Bridge.LaunchInfo(exe,home,HomeMode.Existing);
            Assert(!checkSi.Arguments.Contains("cli_auth_credentials_store")&&checkSi.EnvironmentVariables["CODEX_HOME"]==home&&
                 checkSi.CreateNoWindow,"identity check respects original login settings");
            Assert(checkSi.EnvironmentVariables["CODEX_SQLITE_HOME"]==Path.Combine(home,"quotadesk-cli")&&
                p1.EnvironmentVariables["CODEX_SQLITE_HOME"]==Path.Combine(home,"quotadesk-cli"),
                "quota queries and login verification use an isolated SQLite path");
            var blank=Directory.CreateDirectory(home+"-never-signed-in").FullName;
            bool blockedCreate=false;
            try{Bridge.LaunchInfo(exe,blank,HomeMode.Existing);}catch(Problem){blockedCreate=true;}
            Assert(blockedCreate&&!File.Exists(Path.Combine(blank,"config.toml")),"switch cannot create a new login profile");
            Assert(p1.EnvironmentVariables["CODEX_HOME"]==home&&p2.EnvironmentVariables["CODEX_HOME"]==home2&&p1.WorkingDirectory==home&&
            p1.EnvironmentVariables["OPENAI_API_KEY"]==null&&p1.EnvironmentVariables["CODEX_SESSION_ID"]==null&&
            p1.RedirectStandardInput&&p1.CreateNoWindow&&p1.Arguments.Contains("keyring")&&p1.Arguments.StartsWith("app-server --listen stdio:// "),"hidden query only, no desktop or terminal");
            using(var bridge=new Bridge(exe,home2,CancellationToken.None))bridge.Call("account/logout",new{},3);
            Assert(Entry.Query(e,exe,false,u=>{},CancellationToken.None).Email==e.Email,"independent logout request");
            var t=new CancellationTokenSource();t.Cancel();Assert(Entry.Query(e,exe,false,u=>{},t.Token).Error!="","cancel");
            if(Environment.GetEnvironmentVariable("QD_BENCH")=="1"){
                Console.WriteLine("12 simulated accounts, 240ms service delay per account: 2 slots {0} ms, {1} slots {2} ms",Bench(home,exe,2),Desk.ParallelChecks,Bench(home,exe,Desk.ParallelChecks));
            }
            UiTests.Run(d);
            UiTests.Removal();
            UiTests.Offline();
            UiTests.Tray();
            d.Win.Close();return 0;
        }catch(Exception ex){Console.WriteLine(ex);return 1;}
    }
}

