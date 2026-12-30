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
#if QA
    internal static List<LocalTask> PanelTasks(string original,string home){
        return Library(original,home==null?null:new Entry{Home=home},null,System.Threading.CancellationToken.None).Tasks;
    }
#endif
    internal static bool CanOpen(string original,string home,LocalTask task){
        if(task==null||task.Archived||String.IsNullOrEmpty(task.Id))return false;
        try{
            var valid=false;
            WithIndex(original,db=>{
                var cols=Columns(db);
                Sql(db,"SELECT rollout_path FROM threads WHERE id=?1 AND "+UserRows(cols),row=>{
                    bool user=false;
                    var file=VerifiedFile(original,home,task.Id,Text(row,0),false,m=>user=Interactive(m));
                    valid=user&&file!=null&&SamePath(original,home,file,task.Path);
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
#if QA
    internal List<LocalTask> TaskFixture;
#endif
    void InitTasks(){
        InitLibrary();
        var button=Btn("RecentTasks");
        button.Content=Label("clock","本机任务",Blue,12,15);
        button.Click+=delegate{ShowTasks();};
        Btn("CloseTasks").Content=Glyph("close",Sub,18);
        Btn("CloseTasks").Click+=delegate{HideTasks();};
        Btn("CopyCheck").Content=Label("copy","复制排查结果",Blue,12,15);
        Btn("CopyCheck").Click+=delegate{
            if(library==null)return;
            string diagnostic="QuotaDesk "+typeof(Desk).Assembly.GetName().Version.ToString(3);
            try{toClipboard(diagnostic+library.Diagnostic);Notify("已复制核对状态和数量，不含任务标题、编号或账号");}
            catch{Notify("无法写入剪贴板，请重试",true);}
        };
        Get<Border>("TasksShade").MouseLeftButtonDown+=(s,a)=>{a.Handled=true;HideTasks();};
    }
    void ShowTasks(){
        if(tasksOpen||tokensOpen||closing||busy||detailAccount!=null)return;
        DismissNotice();tasksOpen=true;
        Get<Grid>("MainPanel").IsEnabled=false;
        Get<Grid>("TasksPanel").Visibility=Visibility.Visible;
        InitSource("TaskSource");
        Btn("CloseTasks").Focus();
        LoadLibrary();
    }
    void HideTasks(){
        if(!tasksOpen||openingTask)return;
        if(Get<Grid>("CachedView").Visibility==Visibility.Visible){CloseText();return;}
        if(reading!=null)reading.Cancel();
        taskGeneration++;tasksOpen=false;
        Get<Grid>("TasksPanel").Visibility=Visibility.Collapsed;
        ClearLibrary();
        Get<Grid>("MainPanel").IsEnabled=true;
        Btn("RecentTasks").Focus();
    }
    void FillTasks(List<LocalTask> rows){
        var list=Get<StackPanel>("TasksList");
        list.Children.Clear();
        int index=0;
        foreach(var group in rows.GroupBy(t=>t.Project??"")){
            var block=new StackPanel{Margin=new Thickness(0,index++==0?0:12,8,0)};
            string name=group.First().ProjectName;
            string label=group.Key==""?"独立聊天":String.IsNullOrWhiteSpace(name)?"未命名项目":name;
            var head=new DockPanel();
            var glyph=Glyph(group.Key==""?"clock":"folder",Blue,16);
            glyph.Margin=new Thickness(0,0,7,0);
            DockPanel.SetDock(glyph,Dock.Left);head.Children.Add(glyph);
            var count=Text(group.Count()+" 条会话",12,Sub);
            count.Margin=new Thickness(10,0,0,0);
            DockPanel.SetDock(count,Dock.Right);head.Children.Add(count);
            head.Children.Add(Text(label,13,"#204E86",true));
            block.Children.Add(new Border{Child=head,Background=Ink("#F1F6FF"),CornerRadius=new CornerRadius(7),Padding=new Thickness(10,6,10,6)});
            foreach(var task in group)block.Children.Add(TaskItem(task));
            list.Children.Add(block);
        }
        Get<ScrollViewer>("TasksScroll").ScrollToTop();
    }
    Border TaskItem(LocalTask task){
        var row=new Grid{Margin=new Thickness(0,1,8,1)};
        row.ColumnDefinitions.Add(new ColumnDefinition());
        row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        var left=Stack();left.Margin=new Thickness(1,10,12,10);
        left.Children.Add(Text(String.IsNullOrWhiteSpace(task.Name)?"未命名任务 · "+task.Id.Substring(0,8):task.Name,14,Navy,true));
        string info=task.DateLabel;
        bool gap=task.Empty;
        if(task.Archived)info+="    已归档";
        if(task.CheckedFile&&!task.FileVerified){info+="    文件待核对";gap=true;}
        else if(gap)info+="    索引待核对";
        else if(task.Scoped)info+=task.Own?"    当前账号":"    账号限定";
        if(task.UnsafeProject)info+="    归属待核对";
        var note=Text(info,12,gap?"#A65C10":Sub);note.Margin=new Thickness(0,4,0,0);
        left.Children.Add(note);Cell(row,left,0);
        var actions=Line();
        var cache=new Button{Content="只读查看",Height=34,Foreground=Ink("#466084"),Margin=new Thickness(0,0,8,0),
            Style=(Style)Win.FindResource("icon"),Padding=new Thickness(9,2,9,2),ToolTip="只读打开本机文字缓存，可能不完整"};
        cache.Click+=delegate{ReadCache(task);};actions.Children.Add(cache);
        var open=new Button{Content=Label("right","在 Codex 打开",Blue,12,14),Height=34,
            Padding=new Thickness(10,2,10,2),VerticalAlignment=VerticalAlignment.Center,
            BorderBrush=Ink("#D4E5FF"),Background=Ink("#F3F8FF")};
        Accessible(open,"在 Codex 打开 "+task.DateLabel+" 的任务");
        bool different=Get<ComboBox>("TaskSource").Visibility==Visibility.Visible&&taskRoot==LocalProfiles.Default;
        open.IsEnabled=!different&&!task.Archived&&(!task.CheckedFile||task.FileVerified);
        if(!open.IsEnabled){
            open.ToolTip=different?"当前窗口使用独立历史，默认历史只可查看。":task.Archived?"归档会话可只读查看，恢复请使用官方客户端。":"原文件未核实，可尝试查看文字缓存。";
            ToolTipService.SetShowOnDisabled(open,true);
        }
        open.Click+=delegate{OpenTask(task);};
        actions.Children.Add(open);Cell(row,actions,1);
        return new Border{Child=row,BorderBrush=Ink("#EAF0F7"),BorderThickness=new Thickness(0,0,0,1)};
    }
    async void OpenTask(LocalTask task){
        if(openingTask||!tasksOpen||closing||busy||task.Archived)return;
        openingTask=true;
        var panel=Get<Grid>("TasksPanel");
        panel.IsEnabled=false;
        bool sent=false;
        var root=taskRoot;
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
                if(SharedHistory.IndexRoot(home,LocalProfiles.Default)!=root)
                    throw new Problem("当前窗口使用另一份历史，未打开。");
                if(!SessionIndex.CanOpen(root,home,task))throw new Problem("任务已变化或找不到匹配的原文件，未打开。");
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
