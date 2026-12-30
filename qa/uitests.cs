using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Globalization;
using System.Windows.Threading;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Linq;
using QuotaDesk;
internal static partial class UiTests {
    static void Assert(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("PASS "+name);}
    static T Find<T>(FrameworkElement elem,string name)where T:FrameworkElement{
        if(elem==null)return null;
        if(elem.Name==name&&elem is T)return elem as T;
        foreach(var node in LogicalTreeHelper.GetChildren(elem)){
            var result=Find<T>(node as FrameworkElement,name);if(result!=null)return result;
        }
        return null;
    }
    static void Click(Button b){if(b==null||!b.IsEnabled)throw new Exception("Unavailable test button");b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
    static bool HasText(FrameworkElement root,string text){
        if(root==null)return false;
        var label=root as TextBlock;
        if(label!=null&&label.Text==text)return true;
        foreach(var node in LogicalTreeHelper.GetChildren(root))if(HasText(node as FrameworkElement,text))return true;
        return false;
    }
    static void Pump(int delay){
        var frame=new DispatcherFrame();
        var interval=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(delay)};
        interval.Tick+=delegate{interval.Stop();frame.Continue=false;};interval.Start();Dispatcher.PushFrame(frame);
    }
    static void CheckQuotaLinks(Desk d,FrameworkElement root,string address,string surface){
        var panel=(Grid)d.Win.FindName("DetailsPanel");
        var info=(StackPanel)d.Win.FindName("DetailItems");
        foreach(bool weekly in new[]{false,true}){
            var link=Find<Button>(root,weekly?"WeeklyQuota":"ShortQuota");
            Assert(link!=null&&Find<TextBlock>(link,weekly?"WeeklyReset":"ShortReset")!=null,surface+" time inside quota button");
            Click(link);
            var focus=Find<Border>(info,weekly?"WeeklyDetail":"ShortDetail");
            var other=Find<Border>(info,weekly?"ShortDetail":"WeeklyDetail");
            Assert(panel.Visibility==Visibility.Visible&&HasText(info,address)&&focus.BorderBrush!=System.Windows.Media.Brushes.Transparent&&other.BorderBrush==System.Windows.Media.Brushes.Transparent,surface+" opens correct account and highlights clicked period");
            Assert(Find<Button>(info,"ShortQuota")==null&&Find<Button>(info,"WeeklyQuota")==null,"no nested quota triggers");
            Click((Button)d.Win.FindName("CloseDetails"));
        }
    }
    static void Release(FrameworkElement target){
        if(target==null)throw new Exception("Missing click target");
        target.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left){RoutedEvent=Mouse.MouseUpEvent});
    }
    static void Dates(FrameworkElement view,Entry e,bool detail=false){
        var date=Find<TextBlock>(view,"PlanDate");
        Assert(date!=null&&date.Text.EndsWith(e.Billing.Date.Substring(0,10).Replace("-","/")),"subscription includes year on "+view.Name);
        ResetTimes(view,e,detail);
    }
    static void ResetTimes(FrameworkElement view,Entry e,bool detail=false){
        foreach(bool weekly in new[]{false,true}){
            Meter m=weekly?e.Long:e.Short;
            var label=Find<TextBlock>(view,weekly?"WeeklyReset":"ShortReset");
            string due=m.Reset.Value.ToString(detail?"yyyy/MM/dd HH:mm":"MM/dd HH:mm",CultureInfo.InvariantCulture);
            Assert(label!=null&&label.Text==due+" 重置",m.Period+" reset includes local date and time on "+view.Name);
        }
    }
    static void AssertFits(FrameworkElement root,params string[] names){
        foreach(string name in names){
            var label=Find<TextBlock>(root,name);
            var test=new TextBlock{FontFamily=label.FontFamily,FontSize=label.FontSize,FontWeight=label.FontWeight,Text=label.Text};
            System.Windows.Media.TextOptions.SetTextFormattingMode(test,System.Windows.Media.TextOptions.GetTextFormattingMode(label));
            test.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
            Assert(label.ActualWidth+1>=test.DesiredSize.Width,name+" fits at minimum width");
        }
    }
    static void Centered(Desk d){
        var panel=(Grid)d.Win.FindName("DetailsPanel");
        var dialog=(Border)d.Win.FindName("DetailDialog");
        Point p=dialog.TranslatePoint(new Point(dialog.ActualWidth/2,dialog.ActualHeight/2),panel);
        Assert(dialog.ActualHeight>0&&Math.Abs(p.X-panel.ActualWidth/2)<1.1&&Math.Abs(p.Y-panel.ActualHeight/2)<1.1&&
            dialog.ActualHeight<=panel.ActualHeight-38,"centered popup stays inside the client area");
    }
    static Entry Fake(int i){
        var addresses=new[]{"arbor@sample.test","cedar@example.com","lucid@sample.test","moss@sample.test","blue@sample.test"};
        var e=new Entry{Index=i+1,Home=Path.GetFullPath("fake-"+Guid.NewGuid().ToString("N")),Email=addresses[i],Plan="PLUS",Authorized=true,UserId="sample"+i,UsageAllowed=true,
            Attempted=DateTime.Today.AddHours(9).AddMinutes(36).AddSeconds(10+i),Cached=true,Credits="0",Cards=new ResetInfo{Count=i==1?2:0},
            Short=new Meter{Minutes=300,Left=new[]{84,97,14,63,77}[i],Reset=DateTime.Today.AddHours(12).AddMinutes(i*7+19)},
            Long=new Meter{Minutes=10080,Left=new[]{65,83,38,29,56}[i],Reset=DateTime.Today.AddDays(i+1).AddHours(8+i).AddMinutes(8*i)},
            Billing=new Subscription{Date=DateTime.Today.AddDays(7+i*5).ToString("yyyy-MM-dd")+" 10:18",Kind="本期有效至"}};
        e.Checked=e.Attempted;
        if(i==1)e.Cards.Expiries=new[]{(long)(DateTime.UtcNow.AddDays(4)-new DateTime(1970,1,1)).TotalSeconds,(long)(DateTime.UtcNow.AddDays(8)-new DateTime(1970,1,1)).TotalSeconds};
        return e;
    }
    public static void Run(Desk d){
        var rows=(StackPanel)d.Win.FindName("Rows");
        var filter=(ComboBox)d.Win.FindName("Filter");var mask=(CheckBox)d.Win.FindName("Mask");
        mask.IsChecked=true;
        var items=Enumerable.Range(0,5).Select(Fake).ToArray();
        d.LoadRows(items);
        var address=Find<TextBlock>((FrameworkElement)rows.Children[0],"Address");
        Assert(address.Text.Contains("•••")&&!address.Text.Contains("arbor")&&address.ToolTip.ToString()==address.Text,"mask does not leak full address in hover");
        string copied=null;d.CopySink=x=>copied=x;
        var copy=Find<Button>((FrameworkElement)rows.Children[0],"CopyEmail");Click(copy);
        var toast=(TextBlock)d.Win.FindName("ToastText");
        Assert(copied==items[0].Email&&!toast.Text.Contains(copied)&&copy.Tag as string=="copied","copy full email while masked, private confirmation");
        Assert(!Desk.CanCopy(new Entry())&&!Desk.CanCopy(new Entry{Email="x@domain.test\nmore"}),"block empty or multiline address");
        var m=Find<Button>((FrameworkElement)rows.Children[1],"RowMenu");
        ((MenuItem)m.ContextMenu.Items[1]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert(copied==items[1].Email,"copy from account menu selects correct account");
        var first=(FrameworkElement)rows.Children[0];
        var second=(FrameworkElement)rows.Children[1];
        var panel=(Grid)d.Win.FindName("DetailsPanel");
        var main=(Grid)d.Win.FindName("MainPanel");
        Assert(panel.Visibility==Visibility.Collapsed,"copy actions do not open details");
        Dates(first,items[0]);
        Release(first);Release(Find<StackPanel>(first,"AccountStatus"));
        Release(Find<TextBlock>(first,"PlanDate"));Release(Find<StackPanel>(second,"TicketCount"));
        Assert(panel.Visibility==Visibility.Collapsed,"row background, status, plan and tickets stay passive");
        CheckQuotaLinks(d,first,address.Text,"list");
        var btn=Find<Button>(first,"DetailButton");
        Assert(Find<TextBlock>(btn,"Address")==address,"account link only wraps the address");
        Click(btn);
        Assert(panel.Visibility==Visibility.Visible&&main.IsEnabled&&!main.IsHitTestVisible,"account name opens a modal popup");
        var info=(StackPanel)d.Win.FindName("DetailItems");
        Assert(HasText(info,address.Text)&&Find<Button>(info,"DetailButton")==null,"correct masked account without nested details");
        Dates(info,items[0],true);
        Click((Button)d.Win.FindName("DetailCopy"));
        Assert(copied==items[0].Email&&panel.Visibility==Visibility.Visible,"copy current detail email without changing the modal");
        Click((Button)d.Win.FindName("CloseDetails"));
        Assert(panel.Visibility==Visibility.Collapsed&&main.IsEnabled&&main.IsHitTestVisible&&info.Children.Count==0,"close restores main view and clears details");
        ((MenuItem)m.ContextMenu.Items[0]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert(panel.Visibility==Visibility.Visible&&HasText(info,Find<TextBlock>(second,"Address").Text),"menu opens the correct account");
        ((Border)d.Win.FindName("Shade")).RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left){RoutedEvent=UIElement.MouseLeftButtonDownEvent});
        Assert(panel.Visibility==Visibility.Collapsed&&main.IsEnabled&&main.IsHitTestVisible,"backdrop dismisses popup");
        var avatar=Find<Button>(second,"AvatarButton");
        Click(avatar);
        Assert(HasText(info,Find<TextBlock>(second,"Address").Text)&&Find<Button>(info,"AvatarButton")==null,"avatar opens correct row without nested avatar actions");
        Assert(!panel.HasAnimatedProperties&&panel.Opacity==1&&((Border)d.Win.FindName("DetailDialog")).Effect==null,"modal skips opacity animation and blur");
        Click((Button)d.Win.FindName("CloseDetails"));
        var cycle=Stopwatch.StartNew();
        for(int i=0;i<20;i++){
            Click(i%2==0?avatar:btn);
            if(!HasText(info,i%2==0?Find<TextBlock>(second,"Address").Text:address.Text))throw new Exception("Stale details");
            Click((Button)d.Win.FindName("CloseDetails"));
        }
        Assert(info.Children.Count==0&&main.IsHitTestVisible&&panel.Visibility==Visibility.Collapsed,"rapid open and close never retains old rows");
        Console.WriteLine("DETAIL-CYCLES ms="+cycle.ElapsedMilliseconds);
        var edge=Fake(0);
        edge.Billing=new Subscription{Kind="下次账单",Date="2031-01-01"};
        edge.Short.Reset=new DateTime(2030,12,31,23,47,0);
        edge.Long.Reset=new DateTime(2031,1,4,0,8,0);
        d.LoadRows(new[]{edge});
        Dates(rows,edge);
        Assert(HasText(rows,"下次账单 2031/01/01"),"year-only rollover preserves the billing label");
        edge.Long.Reset=null;edge.Billing=null;d.Draw();
        Assert(HasText(rows,"重置时间未知")&&HasText(rows,"订阅日期未取得"),"missing dates are not guessed");
        d.LoadRows(items);
        var head=(Grid)d.Win.FindName("Head");
        Click((Button)head.Children[2]);Assert(d.Showing().First().Index==3,"ascending short allowance");
        Click((Button)head.Children[2]);Assert(d.Showing().First().Index==2,"descending short allowance");
        Click((Button)head.Children[2]);Assert(d.Showing().First().Index==1,"reset table order");
        Click((Button)d.Win.FindName("LowFilter"));Assert(rows.Children.Count==1&&filter.SelectedIndex==2,"clickable summary filter");
        Click((Button)d.Win.FindName("AllFilter"));Assert(rows.Children.Count==5,"show all metrics");
        var search=(TextBox)d.Win.FindName("Search");
        search.Text="unmatched";Assert(rows.Children.Count==0&&((Button)d.Win.FindName("Reset")).Visibility==Visibility.Visible,"actionable empty search");
        Click((Button)d.Win.FindName("Reset"));Assert(rows.Children.Count==5&&search.Text=="","clear all filters");
        TestBatch(d);
        Click((Button)d.Win.FindName("GridMode"));
        TestBatch(d);
        var refreshed=(Panel)d.Win.FindName("Tiles");
        Assert(refreshed.Children.Count==6&&refreshed.Children.Cast<FrameworkElement>().Take(5).All(r=>HasText(r,"77%")),"card view displays all refreshed quotas");
        Click((Button)d.Win.FindName("ListMode"));
        TestPipeline(d);
        d.LoadRows(items);
        ((Border)d.Win.FindName("Toast")).Visibility=Visibility.Collapsed;
        var st=(TextBlock)d.Win.FindName("Status");
        st.Text="请先保存工作。切换时 Codex 将自动重启，6 秒未退出会强制关闭。";
        d.Win.Width=1440;d.Win.Height=934;
        Assert(!HasText(rows,"当前窗口"),"no current marker when no running window was verified");
        d.SimulateWindow(items[0]);
        var current=Find<Border>((FrameworkElement)rows.Children[0],"CurrentWindow");
        Assert(IsMonitor(current)&&current.Background.ToString()=="#FFDCF5E9","current window uses the mint 1.7 desktop SVG and caption");
        Assert(HasText((StackPanel)d.Win.FindName("Hero"),"ar•••@sample.test"),"current profile header respects masking");
        Assert(HasText((FrameworkElement)d.Win.FindName("Rings"),"84%")&&HasText((FrameworkElement)d.Win.FindName("Rings"),"65%"),"both quota rings show the selected profile");
        var rings=(Panel)d.Win.FindName("Rings");ResetTimes(rings,items[0]);
        Release(current);
        Assert(panel.Visibility==Visibility.Collapsed,"current marker stays passive");
        CheckQuotaLinks(d,rings,"ar•••@sample.test","header");
        Click(Find<Button>((StackPanel)d.Win.FindName("Hero"),"DetailButton"));
        Assert(panel.Visibility==Visibility.Visible&&HasText(info,"ar•••@sample.test"),"current account email opens its own details");
        Click((Button)d.Win.FindName("CloseDetails"));
        d.SimulateWindow(items[1]);
        Assert(!IsMonitor(Find<Border>((FrameworkElement)rows.Children[0],"CurrentWindow"))&&IsMonitor(Find<Border>((FrameworkElement)rows.Children[1],"CurrentWindow")),"monitor follows a changed window");
        Test.Snap(d,"design",1410,890);
        Click((Button)d.Win.FindName("GridMode"));
        var cards=(Panel)d.Win.FindName("Tiles");
        Assert(cards.Children.Count==6&&IsMonitor(Find<Border>((FrameworkElement)cards.Children[1],"CurrentWindow")),"card view has current-window icon and add button");
        var card=(FrameworkElement)cards.Children[1];
        Dates(card,items[1]);Release(card);
        Assert(panel.Visibility==Visibility.Collapsed,"card whitespace stays passive");
        CheckQuotaLinks(d,card,"ce•••@example.com","card");
        Click(Find<Button>(card,"DetailButton"));
        Assert(panel.Visibility==Visibility.Visible&&HasText(info,"ce•••@example.com"),"card email opens corresponding account");
        Click((Button)d.Win.FindName("CloseDetails"));
        Click(Find<Button>(card,"AvatarButton"));
        Assert(panel.Visibility==Visibility.Visible&&HasText(info,"ce•••@example.com"),"card avatar opens a centered popup");
        Click((Button)d.Win.FindName("CloseDetails"));
        Test.Snap(d,"cards",1410,1060);
        Click((Button)d.Win.FindName("LowFilter"));
        Assert(cards.Children.Count==1&&!HasText(cards,"当前窗口")&&HasText((StackPanel)d.Win.FindName("Hero"),"ce•••@example.com"),"filtering does not change the current account");
        Click((Button)d.Win.FindName("AllFilter"));
        Click((Button)d.Win.FindName("ListMode"));
        Assert(rows.Children.Count==5&&IsMonitor(Find<Border>((FrameworkElement)rows.Children[1],"CurrentWindow")),"list view retains current window");
        Click(Find<Button>((FrameworkElement)rows.Children[1],"DetailButton"));Pump(230);
        Test.Snap(d,"detail",1410,890);Centered(d);Click((Button)d.Win.FindName("CloseDetails"));
        Click(Find<Button>((FrameworkElement)rows.Children[1],"WeeklyQuota"));
        Test.Snap(d,"weekly",1410,890);Centered(d);Click((Button)d.Win.FindName("CloseDetails"));
        d.Win.Width=980;d.Win.Height=670;
        d.Draw();Test.Snap(d,"compact",960,630);
        AssertFits(rows,"PlanDate","ShortReset","WeeklyReset");AssertFits(rings,"ShortReset","WeeklyReset");
        Click(Find<Button>((FrameworkElement)rows.Children[1],"DetailButton"));Pump(200);
        Test.Snap(d,"compactdetail",960,580);Centered(d);
        Click((Button)d.Win.FindName("CloseDetails"));
        Click((Button)d.Win.FindName("GridMode"));Test.Snap(d,"narrowcards",960,665);
        AssertFits(cards,"PlanDate","ShortReset","WeeklyReset");
        Click((Button)d.Win.FindName("ListMode"));
        d.SimulateWindow(null);
        Assert(!HasText(rows,"当前窗口"),"current marker clears when its window closes");
        Assert(!rings.Children.OfType<Button>().Any(),"unmatched window has no clickable ring");
        TestLocalEvents(d);
        TestTasks(d);
        TestTokenPanel(d);
        TestRefreshSettings(d);
    }
    static void TestTasks(Desk d){
        var row=Fake(0);
        d.LoadRows(new[]{row});d.SimulateWindow(row);
        var items=Enumerable.Range(0,32).Select(i=>new LocalTask{Id=Guid.NewGuid().ToString(),
            Modified=1797608540000L-i*60000L,Name=i==0?"示例任务 · 项目计划":i==1?"":"本地测试任务 "+i}).ToList();
        items[0].Project=Guid.NewGuid().ToString();
        items[0].ProjectName="产品设计";
        items[3].Project=items[0].Project;
        items[3].ProjectName=items[0].ProjectName;
        items[7].Project=Guid.NewGuid().ToString();
        items[7].ProjectName=items[0].ProjectName;
        d.TaskFixture=items;
        var tasks=(StackPanel)d.Win.FindName("TasksList");
        var panel=(Grid)d.Win.FindName("TasksPanel");
        var button=(Button)d.Win.FindName("RecentTasks");
        Assert(panel.Visibility==Visibility.Collapsed&&tasks.Children.Count==0,"switch status never opens or renders task titles");
        Click(button);Pump(80);
        Test.Snap(d,"local-tasks",980,626);
        var policy=(TextBlock)d.Win.FindName("PreserveHistory");
        Assert(d.Win.FindName("KeepProjects")==null&&d.Win.FindName("PinLatest")==null,
            "project reconciliation and automatic pinning have no switch control");
        var corner=policy.TranslatePoint(new Point(policy.ActualWidth,policy.ActualHeight),panel);
        Assert(policy.Text.Contains("不改写聊天索引")&&policy.Visibility==Visibility.Visible&&policy.ActualHeight>12&&
            corner.X<=panel.ActualWidth&&corner.Y<=panel.ActualHeight,"read-only history policy fits the rendered panel");
        Assert(panel.Visibility==Visibility.Visible&&tasks.Children.Count==3&&HasText(tasks,items[0].Name)&&HasText(tasks,"独立聊天")&&
            HasText(tasks,items[0].ProjectName),"explicit task list separates standalone chats and projects with identical names");
        Assert(HasText(tasks.Children[0] as FrameworkElement,items[3].Name)&&!HasText(tasks.Children[0] as FrameworkElement,items[7].Name)&&
            HasText(tasks.Children[1] as FrameworkElement,items[2].Name),"the newest project task and older project siblings stay together");
        string copied=null;
        d.CopySink=x=>copied=x;
        Click((Button)d.Win.FindName("CopyCheck"));
        Assert(copied!=null&&copied.Contains("QuotaDesk")&&!copied.Contains(items[0].Name)&&!copied.Contains(items[0].Id)&&
            !copied.Contains(row.Email)&&!copied.Contains(row.Home)&&copied.Contains("本机项目")&&!copied.Contains(items[0].Project)&&!copied.Contains(items[0].ProjectName),
            "task diagnostic contains counts but no labels, account, path, task or project ID");
        Assert(!((Grid)d.Win.FindName("MainPanel")).IsEnabled,"task modal disables background controls");
        Assert(((ScrollViewer)d.Win.FindName("TasksScroll")).ScrollableHeight>0,"small window scrolls long task list");
        Click((Button)d.Win.FindName("CloseTasks"));
        Assert(panel.Visibility==Visibility.Collapsed&&tasks.Children.Count==0&&button.IsEnabled,"closing clears task titles and restores controls");
        d.TaskFixture=Enumerable.Range(1,86).Select(i=>new LocalTask{Id=Guid.NewGuid().ToString(),Name="Case "+i,
            Archived=i==86,CheckedFile=true,FileVerified=i!=84}).ToList();
        Click(button);
        Assert(HasText(tasks,"Case 40")&&!HasText(tasks,"Case 41")&&((TextBlock)d.Win.FindName("TaskPage")).Text=="1 / 3",
            "task library includes more than the first 32 records with a bounded visual page");
        Click((Button)d.Win.FindName("NextTasks"));Click((Button)d.Win.FindName("NextTasks"));
        Assert(HasText(tasks,"Case 85")&&!HasText(tasks,"Case 86"),"last page excludes archived records by default");
        var search=(TextBox)d.Win.FindName("TaskSearch");
        search.Text="case 86";var archive=(CheckBox)d.Win.FindName("IncludeArchive");
        Assert(tasks.Children.Count==0,"search uses the whole active library");
        archive.IsChecked=true;archive.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        Assert(HasText(tasks,"Case 86")&&((TextBlock)d.Win.FindName("TaskPage")).Text=="1 / 1","including archives reapplies the search");
        Click((Button)d.Win.FindName("CloseTasks"));
        Assert(search.Text==""&&archive.IsChecked==false,"closing clears private search terms and restores the archive filter");
        var independent=Profiles.Add(1);
        d.LoadRows(new[]{independent});d.SimulateWindow(independent);
        Click(button);
        var source=(ComboBox)d.Win.FindName("TaskSource");
        Assert(source.Visibility==Visibility.Visible&&source.SelectedIndex==1,"independent accounts default to their own read-only task index");
        source.SelectedIndex=0;
        Assert(source.SelectedIndex==0&&tasks.Children.Count>0,"the original history remains selectable without linking or copying it");
        Click((Button)d.Win.FindName("CloseTasks"));
        var stats=(Button)d.Win.FindName("ShowTokens");
        Click(stats);
        var scope=(ComboBox)d.Win.FindName("TokenSource");
        Assert(scope.Visibility==Visibility.Visible&&scope.SelectedIndex==1,"token view follows the independent profile and offers the default index");
        Click((Button)d.Win.FindName("CloseTokens"));
        Profiles.Forget(independent);
        d.LoadRows(new[]{row});d.SimulateWindow(row);
        d.TaskFixture.Clear();
        Click(button);Pump(60);
        Assert(tasks.Children.Count==0&&((TextBlock)d.Win.FindName("TasksHint")).Text.Contains("没有"),"empty task view does not create sample data");
        Click((Button)d.Win.FindName("CloseTasks"));
    }
    static string SampleUsage(DateTime now,long end,long week){
        var item=new{timestamp=now.ToString("o",CultureInfo.InvariantCulture),ordinal=101,type="event_msg",
          payload=new{type="token_count",rate_limits=new{limit_id="codex",plan_type="plus",
             primary=new{used_percent=19.5,window_minutes=300,resets_at=end},
             secondary=new{used_percent=38,window_minutes=10080,resets_at=week}}}};
        return new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(item);
    }
    static bool CanApply(UsageEvent u,Entry e,Entry[] list,DateTime utc){
        return u.Evaluate(e,list,utc)==UsageEvent.Decision.Apply;
    }
    static void TestLocalEvents(Desk d){
        var utc=DateTime.UtcNow;
        var epoch=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc);
        long t=(long)(utc-epoch).TotalSeconds;
        string json=SampleUsage(utc,t+2400,t+70000);
        var u=UsageEvent.Parse(json);
        Assert(u!=null&&u.Short.Left==80.5&&u.Long.Left==62,"local event maps both remaining percentages");
        Assert(UsageEvent.Parse(json.Replace("token_count","agent_message"))==null&&UsageEvent.Parse(json.Replace("\"codex\"","\"other\""))==null,"ignore non-quota events and other rate buckets");
        Assert(UsageEvent.Parse("{bad")==null&&UsageEvent.Parse(json.Replace("rate_limits","empty"))==null,"invalid or missing limits stay unknown");
        Assert(UsageEvent.Parse(SampleUsage(utc,t-1,t-1))==null,"expired windows do not apply");
        var item=Fake(0);item.Short.Reset=epoch.AddSeconds(t+2400).ToLocalTime();item.Long.Reset=epoch.AddSeconds(t+70000).ToLocalTime();
        item.Checked=item.Attempted=utc.AddMinutes(-4).ToLocalTime();
        var other=Fake(1);other.Short.Reset=item.Short.Reset;other.Long.Reset=item.Long.Reset;
        var list=new[]{item,other};
        Assert(!CanApply(u,item,list,utc),"reject ambiguous shared-history matches");
        other.Long.Reset=other.Long.Reset.Value.AddHours(1);
        Assert(CanApply(u,item,list,utc)&&!CanApply(u,other,list,utc),"unique window match only");
        Assert(!CanApply(u,item,list,utc.AddMinutes(3))&&!CanApply(u,item,list,utc.AddMinutes(-1)),"stale and future events ignored");
        item.NeedsLogin=true;Assert(!CanApply(u,item,list,utc),"local telemetry cannot restore a signed-out row");item.NeedsLogin=false;
        item.Checked=DateTime.Now.AddSeconds(3);Assert(!CanApply(u,item,list,utc),"manual result newer than event wins");item.Checked=item.Attempted;
        var billing=item.Billing;var cards=item.Cards;var attempt=item.Attempted;
        d.LoadRows(list);d.SimulateWindow(other);d.SimulateLocal(item,u);
        Assert(item.Short.Left==84,"other current window cannot receive the event");
        d.SimulateWindow(item);
        var control=(Button)d.Win.FindName("Manual");
        var late=UsageEvent.Parse(SampleUsage(utc.AddSeconds(-120),t+2400,t+70000));
        d.SimulateLocal(item,late);
        Assert(HasText(control,"本地同步 · 开")&&item.Short.Left==84,"old event does not produce a warning at startup");
        var conflict=UsageEvent.Parse(SampleUsage(utc,t+3800,t+70000));
        d.SimulateLocal(item,conflict);
        Assert(HasText(control,"本地同步 · 等待")&&control.ToolTip.ToString().Contains("重置时间")&&item.Short.Left==84,"mismatch keeps cached result and gives a reason");
        other.Long.Reset=item.Long.Reset;d.SimulateLocal(item,u);
        Assert(control.ToolTip.ToString().Contains("多个账号")&&item.Short.Left==84,"duplicate window leaves both accounts untouched");
        other.Long.Reset=other.Long.Reset.Value.AddHours(1);
        var replacement=Fake(0);replacement.Home=item.Home;replacement.Checked=item.Checked;
        d.SimulateLocal(replacement,null);
        Assert(HasText(control,"本地同步 · 开")&&!control.ToolTip.ToString().Contains("多个账号"),"same-profile refresh clears previous warning");
        d.SimulateLocal(item,conflict);d.SimulateLocal(item,u);
        Assert(HasText(control,"本地同步 · 开")&&control.ToolTip.ToString().Contains("最近"),"next valid event resumes sync");
        Assert(item.Short.Left==80.5&&item.Long.Left==62&&other.Short.Left==97&&HasText((StackPanel)d.Win.FindName("Rows"),"80.5%")&&
           HasText((Panel)d.Win.FindName("Rings"),"62%"),"event updates active row and header only");
        Assert(item.Attempted==attempt&&item.Billing==billing&&item.Cards==cards&&!CanApply(u,item,list,utc),"manual timestamp, subscription, credits preserved and duplicates skipped");
        Click((Button)d.Win.FindName("GridMode"));
        var next=UsageEvent.Parse(SampleUsage(utc.AddSeconds(1),t+2400,t+70000));next.Short.Left=71;
        Click(Find<Button>((Panel)d.Win.FindName("Tiles"),"DetailButton"));
        d.SimulateLocal(item,next);
        Assert(HasText((Panel)d.Win.FindName("DetailItems"),"71%")&&
               ((Grid)d.Win.FindName("DetailsPanel")).Visibility==Visibility.Visible,"open account dialog stays open and reflects live usage");
        Click((Button)d.Win.FindName("CloseDetails"));
        Assert(HasText((Panel)d.Win.FindName("Tiles"),"71%"),"active card updated in place");
        var baseDir=Path.GetFullPath("live-"+Guid.NewGuid().ToString("N").Substring(0,10));
        var dir=Directory.CreateDirectory(Path.Combine(baseDir,"2031","01","12")).FullName;
        var file=Path.Combine(dir,"rollout-2031-01-12T09-30-10-"+Guid.NewGuid().ToString("D")+"_"+Guid.NewGuid().ToString("D")+".jsonl");
        File.WriteAllText(file,json+"\n");
        int received=0;
        using(var done=new ManualResetEvent(false))
        using(var watch=new QuotaWatch(baseDir,x=>{if(x.Short.Left==80.5){Interlocked.Increment(ref received);done.Set();}},()=>{})){
            var line=SampleUsage(DateTime.UtcNow.AddMilliseconds(10),t+2400,t+70000);
            File.AppendAllText(file,"{\"type\":\"unrelated\"}\n"+line.Substring(0,55));
            Assert(!done.WaitOne(420),"watcher ignores prior lines and incomplete records");
            File.AppendAllText(file,line.Substring(55)+"\n");
            Assert(done.WaitOne(3600)&&received==1,"local file event joins split append without a network query");
        }
        File.AppendAllText(file,json+"\n");
        Assert(received==1,"disposed watcher remains idle");
        var seenAt=DateTime.UtcNow;
        var first=Fake(0);first.Short.Left=100;
        first.Checked=seenAt.AddSeconds(-149).ToLocalTime();
        first.Short.Reset=first.Checked.Value.AddHours(5);
        first.Long.Reset=epoch.AddSeconds(t+70000).ToLocalTime();
        long started=(long)(seenAt-epoch).TotalSeconds-35;
        var firstUse=UsageEvent.Parse(SampleUsage(seenAt,started+18000,t+70000));
        var only=new[]{first};
        Assert(CanApply(firstUse,first,only,seenAt),"first use moves a provisional 5h reset by 114s with a unique 7d anchor");
        first.Short.Left=99;
        Assert(!CanApply(firstUse,first,only,seenAt),"fixed 5h clock cannot be replaced");
        first.Short.Left=100;
        var twin=Fake(1);twin.Long.Reset=first.Long.Reset;twin.Short.Reset=first.Short.Reset;twin.Short.Left=100;twin.Checked=first.Checked;
        Assert(!CanApply(firstUse,first,new[]{first,twin},seenAt),"duplicate provisional clocks rejected");
        first.Long.Reset=first.Long.Reset.Value.AddHours(1);
        Assert(!CanApply(firstUse,first,only,seenAt),"no 7d anchor prevents cross-profile changes");
        var full=Fake(0);full.Short.Left=full.Long.Left=100;
        full.Checked=epoch.AddSeconds(started-51).ToLocalTime();
        full.Short.Reset=full.Checked.Value.AddHours(5);full.Long.Reset=full.Checked.Value.AddDays(7);
        var both=UsageEvent.Parse(SampleUsage(seenAt,started+18000,started+604800));
        var single=new[]{full};
        Assert(!CanApply(both,full,single,seenAt),"two provisional clocks require a verified launch");
        both.WindowOpened=epoch.AddSeconds(started+10);
        Assert(!CanApply(both,full,single,seenAt),"two clocks cannot predate launch");
        both.WindowOpened=epoch.AddSeconds(started-41);
        Assert(CanApply(both,full,single,seenAt),"two full windows start together after a 51 second shift");
        var rounded=UsageEvent.Parse(SampleUsage(seenAt,started+18000,started+604800));
        rounded.WindowOpened=both.WindowOpened;
        rounded.Short.Left=97;rounded.Long.Left=100;
        Assert(CanApply(rounded,full,single,seenAt),"first use updates 5h while the 7d percentage still rounds to 100");
        Assert(CanApply(rounded,full,single,seenAt.AddMinutes(12)),"verified launch permits catch-up after a missed update");
        Assert(!CanApply(rounded,full,single,seenAt.AddHours(5)),"catch-up never revives an expired window");
        rounded.WindowOpened=seenAt.AddSeconds(1);
        Assert(!CanApply(rounded,full,single,seenAt),"event cannot predate the current desktop session");
        rounded.WindowOpened=both.WindowOpened;rounded.Short.Left=100;
        Assert(rounded.Evaluate(full,single,seenAt)==UsageEvent.Decision.Ignore,"provisional unspent clocks do not show an incorrect warning");
        var duplicate=Fake(1);duplicate.Short=full.Short;duplicate.Long=full.Long;duplicate.Checked=full.Checked;
        Assert(!CanApply(both,full,new[]{full,duplicate},seenAt),"ambiguous simultaneous full windows rejected");
        duplicate.Checked=full.Checked.Value.AddMinutes(-1);
        Assert(CanApply(both,full,new[]{full,duplicate},seenAt),"a previous batch estimate predates this launch");
        duplicate.Short=both.Short;duplicate.Long=both.Long;
        Assert(!CanApply(both,full,new[]{full,duplicate},seenAt),"another account already owns both resets");
        both.Long.Reset=both.Long.Reset.Value.AddSeconds(10);
        Assert(!CanApply(both,full,single,seenAt),"unrelated reset starts rejected");
        first.Long.Reset=twin.Long.Reset;
        var prior=Fake(0);prior.Home=first.Home;
        d.LoadRows(new[]{prior});d.SimulateWindow(prior);
        d.TestPending(prior,firstUse,first);
        Assert(first.Short.Left==80.5&&first.LiveUtc==seenAt,"queued usage survives row replacement during billing");
        var olderProfile=UsageEvent.Parse(SampleUsage(utc.AddSeconds(-1),t+2400,t+70000));
        olderProfile.WindowOpened=utc;
        Assert(!CanApply(olderProfile,item,list,utc),"events from before a profile switch cannot replace current usage");
        File.AppendAllText(file,SampleUsage(DateTime.UtcNow,t+2400,t+70000)+"\n");
        using(var caught=new ManualResetEvent(false))
        using(var watch=new QuotaWatch(baseDir,x=>caught.Set(),()=>{},DateTime.UtcNow.AddSeconds(-5))){
            Assert(caught.WaitOne(3500),"replay recent local event after watcher startup without another append");
        }
        using(var caught=new ManualResetEvent(false))
        using(var watch=new QuotaWatch(baseDir,x=>caught.Set(),()=>{})){
            watch.TestMissedChange();
            var line=SampleUsage(DateTime.UtcNow.AddMilliseconds(5),t+2400,t+70000).Replace("\":","\": ");
            File.AppendAllText(file,"  "+line+"\n"+new string('X',300000)+"\n");
            watch.Rescan();watch.Rescan();
            Assert(caught.WaitOne(3500),"local rescan handles missed notification, JSON whitespace and a large trailing record");
            caught.Reset();watch.Rescan();
            Assert(!caught.WaitOne(520),"rescan does not replay an unchanged file");
        }
    }
    static bool IsMonitor(Border marker){
        if(marker==null)return false;
        var content=marker.Child as StackPanel;
        var glyph=content.Children[0] as Viewbox;
        return glyph!=null&&glyph.Tag as string=="screen"&&HasText(content,"当前窗口")&&
          ((System.Windows.Shapes.Path)((Canvas)glyph.Child).Children[0]).Data.Bounds.Width>=18;
    }
    static void TestRefreshSettings(Desk d){
        var root=Directory.CreateDirectory(Path.GetFullPath("ui-batch-timer-"+Guid.NewGuid().ToString("N"))).FullName;
        Click((Button)d.Win.FindName("ListMode"));
        var pref=Path.Combine(root,"interval.txt");d.TestPreferences(pref);
        var menu=(ComboBox)d.Win.FindName("AutoRefresh");
        var button=(Button)d.Win.FindName("Refresh");
        Assert(menu.SelectedIndex==0&&d.ArmedMinutes==0&&d.LocalDefault,"local sync defaults on and network schedule is off");
        Assert(Desk.ReadMinutes(pref)==0,"missing preference is off");
        File.WriteAllText(pref,"13");Assert(Desk.ReadMinutes(pref)==0,"non-menu preference is off");
        var intervals=new[]{0,1,5,10,20,30,60};
        Assert(menu.Items.Count==7&&menu.Items[0].ToString()=="关闭"&&menu.Items[6].ToString()=="1 小时","six network intervals plus off");
        Assert(d.Win.Title=="QuotaDesk（额度管家）"&&((Image)d.Win.FindName("Logo")).Source.Width>0,"requested product title and logo");
        var version=typeof(Desk).Assembly.GetName().Version.ToString(3);
        Assert(((TextBlock)d.Win.FindName("BuildVersion")).Text=="v"+version&&
            ((Image)d.Win.FindName("Logo")).ToolTip.ToString().EndsWith(version),"visible app version and logo tooltip match this binary");
        var rows=Enumerable.Range(0,2).Select(i=>new Entry{Index=i+1,Home=Directory.CreateDirectory(Path.Combine(root,"acct"+i)).FullName}).ToArray();
        d.LoadRows(rows);
        Func<int,string> reads=i=>File.Exists(Path.Combine(rows[i].Home,"reads.txt"))?File.ReadAllText(Path.Combine(rows[i].Home,"reads.txt")):"";
        Action wait=()=>{var t=Stopwatch.StartNew();while(!button.IsEnabled&&t.ElapsedMilliseconds<12000)Pump(25);};
        for(int i=1;i<intervals.Length;i++){
            menu.SelectedIndex=i;
            Assert(d.ArmedMinutes==intervals[i]&&Desk.ReadMinutes(pref)==intervals[i],"timer and saved preference for "+intervals[i]+" min");
        }
        menu.SelectedIndex=0;
        d.TickForTest();d.AfterSwitchForTest(rows[0],false);
        Assert(d.ArmedMinutes==0&&Desk.ReadMinutes(pref)==0&&button.IsEnabled&&reads(0)==""&&reads(1)=="","off, canceled and no-op switches issue no queries");
        d.AfterSwitchForTest(rows[1],true);
        d.AfterSwitchForTest(rows[1],true);wait();
        Assert(button.IsEnabled&&reads(0)==""&&reads(1)=="1"&&d.ArmedMinutes==0,"successful switch reads only target once even when schedule is off");
        d.AfterSwitchForTest(rows[1],true);
        Assert(button.IsEnabled,"stale switch row ignored");
        menu.SelectedIndex=1;
        var search=(TextBox)d.Win.FindName("Search");search.Text="acct1";
        var view=(StackPanel)d.Win.FindName("Rows");
        Click(Find<Button>((FrameworkElement)view.Children[0],"AvatarButton"));
        d.TickForTest();
        Assert(((Grid)d.Win.FindName("DetailsPanel")).Visibility==Visibility.Visible&&reads(0)==""&&reads(1)=="1","no refresh while details are being read");
        Click((Button)d.Win.FindName("CloseDetails"));
        if(Environment.GetEnvironmentVariable("QD_QA_MINUTE")=="1"){
            var elapsed=Stopwatch.StartNew();
            while(button.IsEnabled&&elapsed.ElapsedMilliseconds<68000)Pump(50);
            Assert(!button.IsEnabled&&elapsed.ElapsedMilliseconds>57500,"one-minute timer fires without a manual trigger");
            Console.WriteLine("Timer actual ms="+elapsed.ElapsedMilliseconds);
        }else d.TickForTest();
        d.TickForTest();wait();
        Assert(reads(0)=="1"&&reads(1)=="11"&&button.IsEnabled,"timer queries every account despite filter and skips overlapping ticks");
        menu.SelectedIndex=0;d.TickForTest();search.Clear();
        Assert(button.IsEnabled&&reads(1)=="11"&&d.ArmedMinutes==0,"switching off disarms the timer");
    }
    static void TestBatch(Desk d){
        var root=Directory.CreateDirectory(Path.GetFullPath("ui-batch-"+Guid.NewGuid().ToString("N"))).FullName;
        var rows=Enumerable.Range(0,5).Select(i=>new Entry{Index=i+1,Home=Directory.CreateDirectory(Path.Combine(root,"acct"+i)).FullName}).ToArray();
        d.LoadRows(rows);
        var clock=Stopwatch.StartNew();var refresh=(Button)d.Win.FindName("Refresh");
        Click(refresh);long first=-1,rendered=-1;
        bool pending=false;
        while(!refresh.IsEnabled&&clock.ElapsedMilliseconds<12000){
            Pump(12);
            var count=d.Showing().Count(e=>e.Checked.HasValue);
            if(first<0&&count>0)first=clock.ElapsedMilliseconds;
            if(rendered<0&&count==5)rendered=clock.ElapsedMilliseconds;
            if(d.Showing().All(e=>e.BillingPending&&e.Short!=null))pending=true;
        }
        Console.WriteLine("BENCH first="+first+"ms all_quotas="+rendered+"ms complete="+clock.ElapsedMilliseconds+"ms");
        Assert(refresh.IsEnabled&&d.Showing().All(x=>x.Short!=null&&x.Short.Left==77&&!x.BillingPending&&!x.Busy),"all five results and final state");
        Assert(pending&&rendered>0&&rendered<clock.ElapsedMilliseconds,"all five quotas visible before delayed billing finishes");
        Assert(rows.All(x=>File.ReadAllText(Path.Combine(x.Home,"reads.txt"))=="1"),"one user action queries each profile exactly once");
        Assert(rows.All(x=>Snapshot.Load(x.Home,x.Index).Short.Left==77),"persist final quota results off UI thread");
    }
    static void TestPipeline(Desk d){
        var root=Directory.CreateDirectory(Path.GetFullPath("ui-batch-"+Guid.NewGuid().ToString("N"))).FullName;
        var items=Enumerable.Range(0,12).Select(i=>new Entry{Index=i+1,Home=Directory.CreateDirectory(Path.Combine(root,"acct"+i)).FullName}).ToArray();
        var refresh=(Button)d.Win.FindName("Refresh");
        var panel=(StackPanel)d.Win.FindName("Rows");
        var gate=new TaskCompletionSource<Subscription>();
        var old=Entry.Lookup;
        try{
            Entry.Lookup=(c,u,t)=>gate.Task;
            d.LoadRows(items);
            var elapsed=Stopwatch.StartNew();Click(refresh);
            while(!refresh.IsEnabled&&elapsed.ElapsedMilliseconds<10000&&d.Showing().Any(x=>!x.BillingPending))Pump(15);
            Console.WriteLine("BENCH 12 quotas while subscription is blocked: "+elapsed.ElapsedMilliseconds+"ms");
            Assert(!gate.Task.IsCompleted&&d.Showing().Count(x=>x.BillingPending&&x.Short!=null)==12,"second group of six runs before first subscription completes");
            Assert(panel.Children.Count==12&&panel.Children.Cast<FrameworkElement>().All(x=>HasText(x,"77%")&&HasText(x,"查询订阅中…")),"twelve visible quota rows with pending billing labels");
            gate.SetResult(new Subscription{Kind="续费日",Date="2030-01-10"});
            while(!refresh.IsEnabled&&elapsed.ElapsedMilliseconds<12000)Pump(15);
            Assert(refresh.IsEnabled&&d.Showing().All(x=>x.Billing!=null&&x.Billing.Date=="2030-01-10"&&!x.Busy&&!x.BillingPending),"all dates join their quota rows");
            Assert(items.All(x=>File.ReadAllText(Path.Combine(x.Home,"reads.txt"))=="1"),"12-account refresh issues only one quota request per account");
        }finally{gate.TrySetResult(Subscription.Unknown("test"));Entry.Lookup=old;}
    }
}
