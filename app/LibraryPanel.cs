using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace QuotaDesk {
internal sealed partial class Desk {
    const int TasksPerPage=40;
    int pageIndex;
    bool populating;
    CancellationTokenSource reading;
    LocalLibrary library;
    IEnumerable<LocalTask> filtered=new LocalTask[0];
    Entry ActiveRow(){return activeProfiles.Count==1?real.FirstOrDefault(IsCurrent):null;}
    string taskRoot;
    bool changingSource;
    // 只在用户打开面板时选择数据来源。独立配置不能将另一份索引的任务交给当前窗口。
    void InitSource(string name){
        var box=Get<ComboBox>(name);
        var account=ActiveRow();
        bool separate=false;
        try{
            separate=account!=null&&SharedHistory.IndexRoot(account.Home,LocalProfiles.Default)==account.Home;
        }catch{}
        changingSource=true;
        try{
            box.Visibility=separate?Visibility.Visible:Visibility.Collapsed;
            box.SelectedIndex=separate?1:0;
        }finally{changingSource=false;}
    }
    string ChosenRoot(string name,Entry account){
        if(Get<ComboBox>(name).SelectedIndex!=1)return LocalProfiles.Default;
        if(account==null||SharedHistory.IndexRoot(account.Home,LocalProfiles.Default)!=account.Home)
            throw new Problem("当前配置已变化，请重新打开面板。");
        return account.Home;
    }
    void InitLibrary(){
        Get<ComboBox>("TaskSource").SelectionChanged+=delegate{
            if(!changingSource&&tasksOpen)LoadLibrary();
        };
        Btn("ReloadTasks").Content=Label("refresh","重读",Blue,12,15);
        Btn("ReloadTasks").Click+=delegate{LoadLibrary();};
        Btn("PrevTasks").Click+=delegate{pageIndex--;UpdatePage();};
        Btn("NextTasks").Click+=delegate{pageIndex++;UpdatePage();};
        Btn("BackToTasks").Click+=delegate{CloseText();};
        Get<TextBox>("TaskSearch").TextChanged+=delegate{FilterLibrary();};
        Get<ComboBox>("TaskProject").SelectionChanged+=delegate{FilterLibrary();};
        Get<CheckBox>("IncludeArchive").Click+=delegate{FilterLibrary();};
        Win.Closed+=delegate{if(reading!=null)reading.Cancel();};
    }
    void ClearLibrary(){
        library=null;filtered=new LocalTask[0];
        populating=true;
        Get<TextBox>("TaskSearch").Clear();
        Get<ComboBox>("TaskProject").Items.Clear();
        Get<CheckBox>("IncludeArchive").IsChecked=false;
        populating=false;
        CloseText();
        Get<StackPanel>("TasksList").Children.Clear();
        Get<DockPanel>("TaskPages").Visibility=Visibility.Collapsed;
        Btn("CopyCheck").Visibility=Visibility.Collapsed;
    }
    async void LoadLibrary(){
        if(!tasksOpen||openingTask||closing)return;
        if(reading!=null)reading.Cancel();
        var source=reading=new CancellationTokenSource();
        int n=++taskGeneration;
        ClearLibrary();
        Txt("TasksHint").Text="正在核对本机用户会话和项目…";
        Get<Grid>("TaskFilters").IsEnabled=false;
        Btn("ReloadTasks").IsEnabled=false;
        try{
            var account=ActiveRow();
            var root=ChosenRoot("TaskSource",account);
#if QA
            var loaded=await Task.FromResult(new LocalLibrary(TaskFixture??new List<LocalTask>()));
#else
            var homes=root==LocalProfiles.Default?real.Select(e=>e.Home).ToArray():new string[0];
            var loaded=await Task.Run(()=>SessionIndex.Library(root,account,homes,source.Token));
#endif
            if(closing||!tasksOpen||taskGeneration!=n||source.IsCancellationRequested)return;
            taskRoot=root;library=loaded;
            populating=true;
            var picker=Get<ComboBox>("TaskProject");
            picker.Items.Add(new ComboBoxItem{Content="全部项目和独立聊天",Tag="*"});
            picker.Items.Add(new ComboBoxItem{Content="独立聊天",Tag=""});
            var groups=library.Tasks.Where(t=>!String.IsNullOrEmpty(t.Project)).GroupBy(t=>t.Project).ToDictionary(g=>g.Key,g=>g.First().ProjectName);
            foreach(var p in library.Projects)groups[p.Key]=p.Value;
            foreach(var p in groups.OrderBy(pair=>pair.Value)){
                string title=String.IsNullOrWhiteSpace(p.Value)?"未命名项目":p.Value;
                picker.Items.Add(new ComboBoxItem{Content=Text(title,13,Navy),Tag=p.Key,ToolTip=title,MaxWidth=235});
            }
            picker.SelectedIndex=0;populating=false;
            Btn("CopyCheck").Visibility=Visibility.Visible;
            FilterLibrary();
        }catch(OperationCanceledException){}
        catch{
            if(!closing&&tasksOpen&&taskGeneration==n)
                Txt("TasksHint").Text="无法读取本机索引，可能仍在初始化或版本不兼容。请稍后点「重读」。";
        }finally{
            if(reading==source){
                reading=null;populating=false;Btn("ReloadTasks").IsEnabled=true;
                Get<Grid>("TaskFilters").IsEnabled=library!=null;
            }
            source.Dispose();
        }
    }
    void FilterLibrary(){
        if(populating||!tasksOpen||library==null)return;
        var search=Get<TextBox>("TaskSearch");
        Txt("TaskPlaceholder").Visibility=search.Text==""?Visibility.Visible:Visibility.Collapsed;
        var chosen=Get<ComboBox>("TaskProject").SelectedItem as ComboBoxItem;
        string project=chosen==null?"*":(string)chosen.Tag;
        filtered=library.Filter(search.Text,Get<CheckBox>("IncludeArchive").IsChecked==true)
            .Where(t=>project=="*"||(t.Project??"")==project).ToList();
        pageIndex=0;UpdatePage();
    }
    void UpdatePage(){
        if(library==null)return;
        int count=filtered.Count();
        int pages=Math.Max(1,(count+TasksPerPage-1)/TasksPerPage);
        pageIndex=Math.Max(0,Math.Min(pageIndex,pages-1));
        Btn("PrevTasks").IsEnabled=pageIndex>0;
        Btn("NextTasks").IsEnabled=pageIndex+1<pages;
        Txt("TaskPage").Text=(pageIndex+1)+" / "+pages;
        Get<DockPanel>("TaskPages").Visibility=pages>1?Visibility.Visible:Visibility.Collapsed;
        Get<StackPanel>("PageNav").Visibility=pages>1?Visibility.Visible:Visibility.Collapsed;

        var visible=filtered.Skip(pageIndex*TasksPerPage).Take(TasksPerPage).ToList();
        FillTasks(visible);
        int archived=library.Tasks.Count(t=>t.Archived),pending=library.Tasks.Count(t=>!t.FileVerified&&t.CheckedFile);
        string line=count==0?(library.Tasks.Count==0?"本机索引里还没有用户会话。":"没有符合筛选条件的会话。"):
            "显示 "+count+" 条  ·  未归档 "+(library.Tasks.Count-archived)+"  ·  归档 "+archived+"  ·  本机项目 "+library.Projects.Count;
        if(pending>0)line+="  ·  文件待核对 "+pending;
        if(library.Conflicts>0)line+="  ·  归属冲突 "+library.Conflicts;
        if(library.UnreadableProfiles>0)line+="  ·  部分项目未核实";
        Txt("TasksHint").Text=line;
    }
    async void ReadCache(LocalTask task){
        if(openingTask||!tasksOpen)return;
        int n=++taskGeneration;
        Txt("CachedTitle").Text=String.IsNullOrWhiteSpace(task.Name)?task.DateLabel:task.Name;
        var view=Get<TextBox>("CachedText");
        view.Text="正在读取本机文字缓存…";
        Get<ComboBox>("TaskSource").IsEnabled=false;
        Get<Grid>("CachedView").Visibility=Visibility.Visible;
        Btn("ReloadTasks").IsEnabled=false;
        Btn("BackToTasks").Focus();
        string result;
        var root=taskRoot;
        try{result=await Task.Run(()=>SessionIndex.CachedText(root,task));}
        catch{result="无法核实本机文字缓存。原文件和索引未更改。";}
        if(!closing&&tasksOpen&&taskGeneration==n){view.Text=result;view.ScrollToHome();}
    }
    void CloseText(){
        if(Get<Grid>("CachedView").Visibility!=Visibility.Visible)return;
        taskGeneration++;
        Get<Grid>("CachedView").Visibility=Visibility.Collapsed;
        Get<ComboBox>("TaskSource").IsEnabled=true;
        Get<TextBox>("CachedText").Clear();Txt("CachedTitle").Text="";
        Btn("ReloadTasks").IsEnabled=true;
        Btn("CloseTasks").Focus();
    }
}
}
