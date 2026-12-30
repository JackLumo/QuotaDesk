using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Reflection;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Globalization;

[assembly:AssemblyTitle("QuotaDesk（额度管家）")]
[assembly:AssemblyProduct("QuotaDesk（额度管家）")]
[assembly:AssemblyVersion("1.11.0.0")]
[assembly:AssemblyFileVersion("1.11.0.0")]

namespace QuotaDesk {
internal sealed partial class Desk {
    internal Window Win;
    readonly List<Entry> real=new List<Entry>();
    CancellationTokenSource active;
    bool closing,chain,committing;
    bool busy {get{return active!=null;}}
    readonly Dictionary<Entry,Border> rendered=new Dictionary<Entry,Border>();
    internal const int ParallelChecks=6;
    T Get<T>(string id) where T:class {return Win.FindName(id) as T;}
    Button Btn(string name){return Get<Button>(name);}
    TextBlock Txt(string name){return Get<TextBlock>(name);}
    void Say(string text){
        Txt("Status").Text=text;Txt("Status").ToolTip=text;
        bool waiting=text==AutoClose.WaitHint;
        Get<Border>("SwitchHint").Visibility=waiting?Visibility.Visible:Visibility.Collapsed;
        if(waiting){DismissNotice();Txt("SwitchMessage").Text=text;}
    }
    static readonly Dictionary<string,Brush> brushes=new Dictionary<string,Brush>();
    static Brush Ink(string s){
        Brush b;
        if(!brushes.TryGetValue(s,out b)){b=(Brush)new BrushConverter().ConvertFromString(s);b.Freeze();brushes.Add(s,b);}
        return b;
    }
    static TextBlock Text(string s,double size,string color,bool bold=false){
        return new TextBlock{Text=s,FontSize=size,Foreground=Ink(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
             VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,ToolTip=s};
    }
    static void Cell(Grid g,UIElement element,int col){Grid.SetColumn(element,col);g.Children.Add(element);}
    static StackPanel Stack(){return new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,15,0)};}
    bool Visible(Entry x){
        int filter=Get<ComboBox>("Filter").SelectedIndex;
        string q=Get<TextBox>("Search").Text.Trim();
        string fields=x.Index.ToString("00")+" "+x.Email+" "+x.Plan+" "+x.Workspace;
        return fields.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0&&
          (filter==0||x.State==filter||(filter==4&&x.NeedsLogin)||(filter==5&&x.Restricted)||
           (filter==6&&x.State==3&&!x.Restricted&&!x.NeedsLogin&&!x.AccountClosed)||(filter==7&&x.AccountClosed)||(filter==8&&x.HasCards)||(filter==9&&x.Plan=="PLUS"));
    }
    void UpdateOne(Entry before,Entry after){
        Border old;
        if(rendered.TryGetValue(before,out old)){
            var box=ItemsPanel();
            int index=box.Children.IndexOf(old);
            var next=ItemView(after);
            rendered.Remove(before);rendered[after]=next;
            box.Children.RemoveAt(index);box.Children.Insert(index,next);
        }
        if(before!=after)Summary();
    }
    internal void Draw(){
        Btn("Chain").IsEnabled=!busy;
        Btn("RecentTasks").IsEnabled=!busy;
        Btn("ShowTokens").IsEnabled=!busy;
        ApplyLayout();Headers();
        var progress=Get<ProgressBar>("Progress");
        progress.Visibility=busy?Visibility.Visible:Visibility.Collapsed;
        progress.IsIndeterminate=busy;progress.Value=0;
        Get<CheckBox>("Mask").IsEnabled=!busy;
        Btn("Refresh").IsEnabled=!busy&&real.Count>0;
        Btn("Add").IsEnabled=Btn("First").IsEnabled=!busy;
        Btn("Cancel").Visibility=busy&&!committing?Visibility.Visible:Visibility.Collapsed;
        Txt("Placeholder").Visibility=Get<TextBox>("Search").Text.Length==0?Visibility.Visible:Visibility.Collapsed;
        Btn("Clear").Visibility=Txt("Placeholder").Visibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible;
        Btn("Clear").IsEnabled=Btn("Reset").IsEnabled=!busy;
        Txt("SearchKey").Visibility=Txt("Placeholder").Visibility;
        Get<ComboBox>("Filter").IsEnabled=Get<TextBox>("Search").IsEnabled=!busy;
        var box=ItemsPanel();box.Children.Clear();rendered.Clear();
        foreach(var e in Showing()){
            var row=ItemView(e);box.Children.Add(row);rendered[e]=row;
        }
        Btn("VisibleOnly").Visibility=box.Children.Count>0&&box.Children.Count<real.Count&&!busy?Visibility.Visible:Visibility.Collapsed;
        Btn("VisibleOnly").IsEnabled=!busy;
        Get<StackPanel>("Empty").Visibility=box.Children.Count>0?Visibility.Collapsed:Visibility.Visible;
        Txt("EmptyTitle").Text=real.Count==0?"在这里查看多个账号的剩余额度":"没有符合条件的账号";
        Txt("Hint").Text=real.Count==0?"添加成功后会自动查询该账号一次。":"清空搜索框，或选择全部状态。";
        if(real.Count>0&&Get<ComboBox>("Filter").SelectedIndex==8&&Get<TextBox>("Search").Text.Trim()==""){
            var unknown=real.Count(x=>x.Cards==null);
            Txt("EmptyTitle").Text=unknown>0?"已查结果中没有可用重置卡":"上次查询时所有账号均为 0 张";
            Txt("Hint").Text=unknown>0?unknown+" 个账号未返回数量，可点右上方刷新全部。":"再次点击「有重置卡」可返回完整列表。";
        }
        Btn("First").Visibility=real.Count==0?Visibility.Visible:Visibility.Collapsed;
        Btn("Reset").Visibility=real.Count==0?Visibility.Collapsed:Visibility.Visible;
        Txt("Count").Text=box.Children.Count==real.Count?real.Count+" 个账号":box.Children.Count+" / "+real.Count+" 个账号";
        if(cardMode&&real.Count>0&&box.Children.Count==real.Count&&!busy)box.Children.Add(AddCard());
        Summary();
    }
    internal void LoadRows(IEnumerable<Entry> rows){real.Clear();real.AddRange(rows);ReadLocalMarkers();Draw();}
    void SwitchRow(Entry row){
        if(busy||closing||!real.Contains(row))return;
        SwitchTo(row);
    }
    static void Precheck(string home) {
        LocalProfiles.Validate(home);
        SharedHistory.IndexRoot(home,LocalProfiles.Default);
    }
    void ReleaseHistory(Entry row){
        if(busy||closing||!real.Contains(row))return;
        if(Confirm("仅当你确实要停止使用原来的共享历史时才需要此操作。断开后，该配置将使用独立历史，原侧栏内容可能不可见。\n\n确定断开？此操作不会删除聊天。","断开本机历史目录联接",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        try{
            LocalProfiles.DetachInactive(row.Home);
            Say("已断开本机历史目录联接，原聊天记录仍在。");
        }catch(Problem err){Say(err.Message);}catch{Say("操作未完成，请核对目录权限。");}
    }
    async void SwitchTo(Entry target){
        if(busy||closing)return;
        if(target==null||!real.Contains(target))return;
        bool switched=false;string notice="";
        string label=target.Title(Get<CheckBox>("Mask").IsChecked==true);
        active=new CancellationTokenSource();var token=active.Token;Draw();Say("正在检查桌面版…");
        try{
            Action<string> progress=msg=>Win.Dispatcher.Invoke(new Action(()=>{
                Say(msg);
                if(committing)Btn("Cancel").Visibility=msg==AutoClose.WaitHint?Visibility.Visible:Visibility.Collapsed;
            }));
            Func<bool> commit=()=>Win.Dispatcher.Invoke(new Func<bool>(()=>{
                if(closing||token.IsCancellationRequested)return false;
                committing=true;Btn("Cancel").Visibility=Visibility.Collapsed;return true;
            }));
            var report=await Task.Run(()=>{
                var host=new WindowsHost(progress,token);
                var reader=new ProfileReader(Official.Find());
                return new ProfileSwitch(host,reader,Precheck,host.CloseLegacy).Run(target,token,progress,commit);
            });
            // 当前窗口无需切换，只有实际重启成功才追加刷新。
            switched=committing&&!token.IsCancellationRequested;
            notice=label+"   ·   "+report;
            if(switched){
                try{
                    if(SharedHistory.IndexRoot(target.Home,LocalProfiles.Default)==target.Home)
                        notice="该账号使用独立历史。可在「本机任务」选择默认历史。 "+notice;
                }catch{}
            }
            Say(notice);
        }catch(OperationCanceledException){Say("已取消切换，未启动新账号。");}
        catch(Exception err){
            string msg=err is Problem?err.Message:"未能确认切换结果，请检查任务栏及客户端头像。";
            Say(msg);Notify(msg,true);
        }finally{committing=false;ReadLocalMarkers();Finish();}
        AfterSwitch(target,switched,notice);
    }
    void Login(Entry existing,bool multiple=false,bool again=false) {
        if(busy)return;
        if(existing!=null&&(Desktop.Running(existing.Home)||LocalProfiles.Active(existing.Home))){Say("请先退出使用该配置的桌面客户端。");return;}
        string prompt=existing==null?"将打开 OpenAI 官方登录页。":"本次授权将替换选中行的登录状态。";
        if(multiple)prompt="连续授权会逐个打开官方登录页，每次请核对不同的账号。";
        if(!again&&Confirm(prompt+"\n\n请在浏览器中核对账号。成功后会查一次额度、重置卡及 Plus 本期日期，订阅信息仅向 chatgpt.com 查询。添加下一个账号时，请在官网选择其他账号。\n\n请勿把 2FA 密钥或恢复码交给本工具。","授权一个账号",MessageBoxButton.OKCancel,MessageBoxImage.Information)!=MessageBoxResult.OK)return;
        try {
            var e=existing??Profiles.Add(real.Count==0?1:real.Max(r=>r.Index)+1);
            if(existing==null)real.Add(e);chain=multiple;Get<TextBox>("Search").Clear();
            Get<ComboBox>("Filter").SelectedIndex=0;
            Run(new List<Entry>{e},true);
        }catch(Problem issue){Say(issue.Message);}catch{Say("无法准备本机账号目录。");}
    }
    static string AccountCli(){
#if QA
        return Assembly.GetExecutingAssembly().Location;
#else
        return Official.Find();
#endif
    }
    async void Remove(Entry e,bool logout) {
        if(busy||closing||!real.Contains(e))return;
        string who=e.Title(Get<CheckBox>("Mask").IsChecked==true);
        string title=logout?"退出并移除账号":"仅从列表移除";
        string text=logout?"退出 "+who+" 在额度管家中的登录，并移除这条记录？":
            "从额度管家移除 "+who+"？\n不会退出 Codex，密钥环中的授权将保留。如需退出授权，请选「退出并移除」。";
        if(Confirm(text+"\n\n仅清除该行的额度缓存，保留项目、会话和目录联接。",title,
                MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        active=new CancellationTokenSource();var token=active.Token;Draw();
        Say(logout?"正在退出该账号…":"正在从列表移除…");
        try{
            bool clean=false,confirmed=false;
            if(logout){
                string reason=null;
                try{
                    clean=await Task.Run(()=>Profiles.Remove(e,AccountCli(),token));
                    confirmed=true;
                }catch(OperationCanceledException){throw;}
                catch(Exception err){reason=err is Problem?err.Message:"无法通过官方 CLI 确认退出。";}
                if(!confirmed){
                    token.ThrowIfCancellationRequested();
                    if(closing||Confirm(reason+"\n\n无法确认退出。是否仅从列表移除 "+who+"？\n登录授权可能仍在。不会关闭 Codex 或删除项目、会话。",
                       "仅从列表移除",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes){
                        Say(reason);return;
                    }
                }
            }
            if(!confirmed){
                token.ThrowIfCancellationRequested();
                Btn("Cancel").Visibility=Visibility.Collapsed;
                clean=await Task.Run(()=>Profiles.Forget(e));
            }
            real.Remove(e);ReadLocalMarkers();
            string result=confirmed?"已退出并移除账号。":logout?"已从列表移除，未确认退出授权。":"已从列表移除，登录授权仍保留。";
            if(!clean)result+=" 部分额度缓存未清除，请检查文件权限。";
            Say(result);Notify(result,!clean);
        }catch(OperationCanceledException){Say("已取消移除，请刷新核对登录状态。");}
        catch(Exception err){
            var reason=err is Problem?err.Message:"无法保存移除标记，请检查配置目录权限。";
            Say(reason);Notify(reason,true);
        }finally{Finish();}
    }
    void Finish(){
        active.Dispose();active=null;
        foreach(var e in real){e.Busy=false;e.BillingPending=false;}
        if(closing){Win.Close();return;}
        Draw();SyncLocal();
    }
    async Task<Tuple<Entry,Entry>> CheckOne(Entry item,string cli,bool login,CancellationToken token,
        SemaphoreSlim slots,Action<Entry,Entry> stage,Action cacheFailed){
        Task<Subscription> billing=null;
        Entry read;
        await slots.WaitAsync().ConfigureAwait(false);
        try{
            // 订阅查询仍在进行时先释放 CLI 并发名额。
            read=await Task.Factory.StartNew(()=>Entry.Query(item,cli,login,
                u=>{token.ThrowIfCancellationRequested();Process.Start(new ProcessStartInfo(u.AbsoluteUri){UseShellExecute=true});},token,
                partial=>Win.Dispatcher.BeginInvoke(DispatcherPriority.Normal,new Action(()=>stage(item,partial))),
                task=>billing=task),CancellationToken.None,TaskCreationOptions.LongRunning,TaskScheduler.Default).ConfigureAwait(false);
        }finally{slots.Release();}
        if(billing!=null)read.Billing=await billing.ConfigureAwait(false);
        if((!token.IsCancellationRequested||read.Error=="")&&!Snapshot.Save(read))cacheFailed();
        return Tuple.Create(item,read);
    }
    async void Run(List<Entry> list,bool login,string reason="",string switchReport="") {
        if(busy||list.Count==0||closing||uninstalling)return;
        if(reason=="切换后刷新"||(!login&&list.Count==real.Count&&reason==""))ArmTimer();
        string prefix=reason==""?"":reason+" · ";
        active=new CancellationTokenSource();var token=active.Token;
        bool more=false;var elapsed=Stopwatch.StartNew();int cacheErrors=0;
        Draw();
        Say(login?"请在浏览器中完成 OpenAI 授权，随后会检查一次额度和订阅。":prefix+"正在查询额度、重置卡和 Plus 订阅…");
        try{
            string cli=await Task.Run(()=>AccountCli());
            int done=0,failed=0,ready=0;
            var bar=Get<ProgressBar>("Progress");bar.IsIndeterminate=false;bar.Maximum=list.Count;bar.Value=0;
            var live=new Dictionary<Entry,Entry>();
            Action<Entry,Entry> stage=(source,partial)=>{
                Entry shown;
                if(closing||token.IsCancellationRequested||!live.TryGetValue(source,out shown)||shown!=source)return;
                int position=real.IndexOf(source);if(position<0)return;
                live[source]=partial;real[position]=partial;UpdateOne(source,partial);
                bar.Value=++ready;
                Say(prefix+"已返回 "+ready+" / "+list.Count+" 个额度结果"+(ready==list.Count?"，正在完成订阅日期核对…":"…"));
            };
            var queue=new Queue<Entry>(list.OrderByDescending(x=>rendered.ContainsKey(x)));
            var pending=new List<Task<Tuple<Entry,Entry>>>();
            var slots=new SemaphoreSlim(ParallelChecks,ParallelChecks);
            while(pending.Count!=0||queue.Count!=0){
                while(queue.Count>0&&pending.Count<ParallelChecks*2&&!token.IsCancellationRequested){
                    var item=queue.Dequeue();item.Busy=true;UpdateOne(item,item);
                    live[item]=item;
                    pending.Add(CheckOne(item,cli,login,token,slots,stage,()=>Interlocked.Increment(ref cacheErrors)));
                }
                if(pending.Count==0)break;
                var task=await Task.WhenAny(pending); pending.Remove(task);
                var pair=await task; var current=pair.Item2;
                var previous=live[pair.Item1];live.Remove(pair.Item1);
                int slot=real.IndexOf(previous);
                if(token.IsCancellationRequested&&current.Error!=""){
                    pair.Item1.Busy=false;if(slot>=0)real[slot]=pair.Item1;continue;
                }
                if(previous==pair.Item1)bar.Value=++ready;
                if(slot>=0)real[slot]=current;
                done++;if(current.Error!="")failed++;
                Say(prefix+"已返回 "+ready+" / "+list.Count+" 个结果，完成 "+done+" 个账号");UpdateOne(previous,current);
            }
            slots.Dispose();
            if(switchReport!=""){
                string result=token.IsCancellationRequested?"已取消额度刷新":failed>0?"额度刷新失败，请手动重试":"已刷新当前账号";
                Say(result+" · "+switchReport+(cacheErrors>0?" 本地缓存未能写入。":""));
            }
            else if(token.IsCancellationRequested)Say(login?"已取消。若刚刚完成授权，请刷新确认登录状态。":prefix+"已取消查询。");
            else if(login&&real.Any(x=>x.Home==list[0].Home&&x.Authorized)){more=chain;Say(failed==0?"授权成功，已完成首次检查。":"已登录，首次查询未成功。请查看该行原因。");}
            else Say(prefix+"已处理 "+done+" 个账号，耗时 "+elapsed.Elapsed.TotalSeconds.ToString("0.0")+" 秒，"+failed+" 个未成功。"+(cacheErrors==0?"":"部分本地缓存未能写入。"));
        }catch(Problem p){Say(prefix+p.Message+(switchReport==""?"":" "+switchReport));}
        catch{Say(prefix+"查询未完成，请检查 Codex 客户端及系统设置。"+switchReport);}
        finally {chain=false;Finish();}
        if(more&&!closing&&Confirm("已完成授权。是否继续在官网添加下一个账号？","连续授权",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes)
            Login(null,true,true);
    }
    internal Desk(){
        int worker,io;ThreadPool.GetMinThreads(out worker,out io);
        ThreadPool.SetMinThreads(Math.Max(worker,12),io);
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Desk.xaml"))
            Win=(Window)XamlReader.Load(stream);
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Desk.ico")){
            var icon=new System.Windows.Media.Imaging.IconBitmapDecoder(stream,System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
            Win.Icon=icon.Frames.Last();Get<Image>("Logo").Source=icon.Frames.Last();
        }
        string version=typeof(Desk).Assembly.GetName().Version.ToString(3);
        Get<Image>("Logo").ToolTip=Btn("AppMenu").ToolTip="程序菜单 · 收起到托盘、仅卸载 EXE 或退出\n"+Win.Title+" "+version;
        Txt("BuildVersion").Text="v"+version;
        Win.Width=Math.Min(Win.Width,Math.Max(Win.MinWidth,SystemParameters.WorkArea.Width-24));
        Win.Height=Math.Min(Win.Height,Math.Max(Win.MinHeight,SystemParameters.WorkArea.Height-24));
        InitSky();InitControls();InitAuto();InitTasks();InitTokens();
        Btn("Chain").Click+=delegate{Login(null,true);};

        Btn("VisibleOnly").Click+=delegate{Run(real.Where(Visible).ToList(),false);};
        Get<TextBox>("Search").TextChanged+=delegate{Draw();Top();};

        Btn("Add").Click+=delegate{Login(null);};Btn("First").Click+=delegate{Login(null);};
        Btn("Refresh").Click+=delegate{Run(real.ToList(),false);};
        Btn("Cancel").Click+=delegate{if(active!=null)active.Cancel();};

        Get<ComboBox>("Filter").SelectionChanged+=delegate{Draw();Top();};
        Get<CheckBox>("Mask").Click+=delegate{Draw();};
        Win.SizeChanged+=(s,a)=>{
            if(a.PreviousSize.Width>0&&(SizeGroup()!=sizeGroup||ShortWindow()!=shortWindow)){
                if(!busy)Draw();else ResizePanels();
            }
        };
        Win.Activated+=delegate{if(!busy&&!closing)RecheckWindow();};
        InitTray();
        Draw();Say("添加账号或切换成功后，会自动查询该账号一次。");
    }
    internal void Start(){
        LoadRows(Profiles.Load());InitLocal();
        if(real.Count>0)Say(real.Any(x=>x.LegacyCache)?"已载入旧版记录。请点「刷新全部」查看重置卡和 Plus 日期。":"请先保存工作。切换时 Codex 将自动重启，6 秒未退出会强制关闭。");
        RunWindow(new Application());
    }
}
internal class Program {
    [STAThread] public static void Main(string[] args){
        if(args.Length>0){Environment.ExitCode=PackagedLaunch.Inside(args);return;}
        bool first;
        using(var mutex=new Mutex(true,@"Local\QuotaDesk-Local-1",out first)){
            if(!first){if(!Desk.WakeExisting())MessageBox.Show("额度管家已在运行。如需升级，请先退出旧版额度管家，无需退出 Codex。");return;}
            try{new Desk().Start();}catch{MessageBox.Show("无法打开额度管家，请检查本机应用目录权限和 .NET Framework。");}
        }
    }
}
}
