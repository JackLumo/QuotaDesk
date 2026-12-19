using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Windows.Foundation;
using Windows.System;

namespace QuotaDesk {
internal static partial class SessionIndex {
    internal static bool CanOpen(string original,string home,LocalTask task){
        if(task==null||String.IsNullOrEmpty(task.Id))return false;
        try{
            var valid=false;
            WithIndex(original,false,db=>{
                var cols=Columns(db);
                Sql(db,"SELECT rollout_path FROM threads WHERE id=?1 AND "+UserRows(cols),row=>{
                    var file=VerifiedFile(original,home,task.Id,Text(row,0));
                    valid=file!=null&&SamePath(original,home,file,task.Path);
                },task.Id);
            });
            return valid;
        }catch{return false;}
    }
    internal static Uri TaskUri(string id){
        Guid guid;
        if(!Guid.TryParseExact(id,"D",out guid))throw new Problem("无法识别任务编号。");
        return new Uri("codex://threads/"+guid.ToString("D"));
    }
}

internal sealed partial class Desk {
    bool tasksOpen,openingTask;
    int taskGeneration;
    HistoryCheck lastHistory;
    SidebarSettings sidebarSettings;
#if QA
    internal List<LocalTask> TaskFixture;
    internal void SimulateHistory(HistoryCheck report){ShowHistoryStatus(report);}
#endif
    void InitTasks(){
        string preference=null;
#if !QA
        preference=Path.Combine(Path.GetDirectoryName(LocalProfiles.Folder),"sidebar-pin.txt");
#endif
        sidebarSettings=new SidebarSettings(preference);
        var pin=Get<CheckBox>("PinLatest");
        pin.IsChecked=sidebarSettings.Enabled;
        pin.IsEnabled=sidebarSettings.Readable;
        if(!pin.IsEnabled)pin.ToolTip="无法安全读取侧栏设置，已暂停自动置顶。";
        pin.Click+=delegate{
            try{
                sidebarSettings.Change(pin.IsChecked==true,sidebarSettings.Saved);
                Notify(sidebarSettings.Enabled?"下次切换将自动置顶最近任务":"下次切换将清理自动置顶，保留手动置顶");
            }catch{pin.IsChecked=sidebarSettings.Enabled;Notify("未能保存置顶设置，已保留原值",true);}
        };
        var button=Btn("RecentTasks");
        button.Content=Label("clock","本机任务",Blue,12,15);
        button.Click+=delegate{ShowTasks();};
        Btn("CloseTasks").Content=Glyph("close",Sub,18);
        Btn("CloseTasks").Click+=delegate{HideTasks();};
        Btn("CopyCheck").Content=Label("copy","复制排查结果",Blue,12,15);
        Btn("CopyCheck").Click+=delegate{
            if(lastHistory==null||!activeProfiles.Contains(lastHistory.Home))return;
            try{toClipboard(lastHistory.Diagnostic);Notify("已复制核对状态和数量，不含任务标题、编号或账号");}
            catch{Notify("无法写入剪贴板，请重试",true);}
        };
        Get<Border>("TasksShade").MouseLeftButtonDown+=(s,a)=>{a.Handled=true;HideTasks();};
    }
    void ShowHistoryStatus(HistoryCheck report){
        lastHistory=report;
        var warn=!report.Verified||report.Missing.Count>0||report.Sidebar==SidebarResult.Unconfirmed;
        var hint=warn?"warn":"clock";
        Btn("RecentTasks").Content=Label(hint,"本机任务",warn?"#A65C10":Blue,12,15);
        Btn("RecentTasks").ToolTip=report.Summary+"\n可查看本机共享目录中其他账号的任务标题。";
    }
    async void ShowTasks(){
        if(tasksOpen||closing||busy||detailAccount!=null)return;
        var n=++taskGeneration;
        tasksOpen=true;
        var main=Get<Grid>("MainPanel");
        main.IsEnabled=false;
        Txt("TasksHint").Text="正在核对本机任务…";
        Btn("CopyCheck").Visibility=lastHistory!=null&&activeProfiles.Contains(lastHistory.Home)?Visibility.Visible:Visibility.Collapsed;
        Get<Grid>("TasksPanel").Visibility=Visibility.Visible;
        Btn("CloseTasks").Focus();
        try{
#if QA
            var list=await Task.FromResult(TaskFixture??new List<LocalTask>());
#else
            var list=await Task.Run(()=>SessionIndex.Recent(LocalProfiles.Default,true,32));
#endif
            if(closing||!tasksOpen||taskGeneration!=n)return;
            FillTasks(list);
        }catch{
            if(!closing&&tasksOpen&&taskGeneration==n)
                Txt("TasksHint").Text="暂时无法读取共享索引。请确认 Codex 已创建本机任务，稍后重试。";
        }
    }
    void HideTasks(){
        if(!tasksOpen||openingTask)return;
        taskGeneration++;tasksOpen=false;
        Get<Grid>("TasksPanel").Visibility=Visibility.Collapsed;
        Get<StackPanel>("TasksList").Children.Clear();
        Get<Grid>("MainPanel").IsEnabled=true;
        Btn("RecentTasks").Focus();
    }
    void FillTasks(List<LocalTask> rows){
        var list=Get<StackPanel>("TasksList");
        list.Children.Clear();
        var report=lastHistory!=null&&activeProfiles.Contains(lastHistory.Home)?lastHistory:null;
        string hint=report!=null&&report.Filtered.Count>0?"「账号筛选」表示按账号查找时不显示。":"按最近活动时间排列。";
        Txt("TasksHint").Text=rows.Count==0?"共享索引里还没有本机任务。":
            "最近 "+rows.Count+" 个未归档任务，可能包含其他账号的记录。"+hint;
        foreach(var task in rows){
            var row=new Grid{Margin=new Thickness(0,1,8,1)};
            row.ColumnDefinitions.Add(new ColumnDefinition());
            row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            var left=Stack();left.Margin=new Thickness(1,10,12,10);
            left.Children.Add(Text(String.IsNullOrWhiteSpace(task.Name)?"未命名任务 · "+task.Id.Substring(0,8):task.Name,14,Navy,true));
            string info=task.DateLabel;
            bool gap=task.Empty;
            if(report!=null){
                if(task.Id==report.Before)info+="    切换前最近";
                if(report.Filtered.Contains(task.Id))info+="    账号筛选";
                gap=gap||report.Missing.Contains(task.Id);
            }
            if(gap)info+="    索引待核对";
            var note=Text(info,12,gap?"#A65C10":Sub);note.Margin=new Thickness(0,4,0,0);
            left.Children.Add(note);Cell(row,left,0);
            var open=new Button{Content=Label("right","在 Codex 打开",Blue,12,14),Height=34,
                Padding=new Thickness(10,2,10,2),VerticalAlignment=VerticalAlignment.Center,
                BorderBrush=Ink("#D4E5FF"),Background=Ink("#F3F8FF")};
            Accessible(open,"在 Codex 打开 "+task.DateLabel+" 的任务");
            open.Click+=delegate{OpenTask(task);};
            Cell(row,open,1);
            list.Children.Add(new Border{Child=row,BorderBrush=Ink("#EAF0F7"),BorderThickness=new Thickness(0,0,0,1)});
        }
        Get<ScrollViewer>("TasksScroll").ScrollToTop();
    }
    async void OpenTask(LocalTask task){
        if(openingTask||!tasksOpen||closing||busy)return;
        openingTask=true;
        var panel=Get<Grid>("TasksPanel");
        panel.IsEnabled=false;
        bool sent=false;
        try{
            var home=activeProfiles.Count==1?activeProfiles.First():null;
            if(home==null||!VerifiedWindow(home))throw new Problem("请先通过额度管家启动要使用的 Codex 账号。");
            var uri=SessionIndex.TaskUri(task.Id);
            var opts=new LauncherOptions{TargetApplicationPackageFamilyName=PackagedLaunch.Family};
            var support=Launcher.QueryUriSupportAsync(uri,LaunchQuerySupportType.Uri,opts.TargetApplicationPackageFamilyName);
            for(int i=0;i<60&&support.Status==AsyncStatus.Started;i++)await Task.Delay(50);
            if(support.Status!=AsyncStatus.Completed||support.GetResults()!=LaunchQuerySupportStatus.Available)
                throw new Problem("当前 Codex 未注册任务链接，请更新 Microsoft Store 版客户端。");
            await Task.Run(()=>{
                SharedHistory.Check(home,LocalProfiles.Default);
                if(!SessionIndex.CanOpen(LocalProfiles.Default,home,task))throw new Problem("任务已变化或找不到匹配的原文件，未打开。");
                if(!new WindowsHost().OwnsWindow(home))throw new Problem("窗口已变化，请重新核对当前账号。");
            });
            if(closing||!tasksOpen||!VerifiedWindow(home))return;
            var launch=Launcher.LaunchUriAsync(uri,opts);
            for(int i=0;i<100&&launch.Status==AsyncStatus.Started;i++)await Task.Delay(50);
            if(launch.Status!=AsyncStatus.Completed||!launch.GetResults())
                throw new Problem("无法确认 Codex 已接收链接，请查看当前窗口。");
            sent=true;
        }catch(Problem p){Notify(p.Message,true);}
        catch{Notify("无法打开任务，请检查 Codex 版本和当前窗口。",true);}
        finally{openingTask=false;panel.IsEnabled=true;}
        if(sent&&!closing){HideTasks();Say("已将任务链接交给 Codex，请在客户端确认。");}
    }
}
}
