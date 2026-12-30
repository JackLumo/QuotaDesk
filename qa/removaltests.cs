using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Diagnostics;
using System.Reflection;
using QuotaDesk;

internal static partial class UiTests {
    static void RemoveClick(Desk d,string label){
        var rows=(StackPanel)d.Win.FindName("Rows");
        var menu=Find<Button>((FrameworkElement)rows.Children[0],"RowMenu").ContextMenu;
        var item=menu.Items.OfType<MenuItem>().Single(x=>x.Header as string==label);
        item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        var clock=Stopwatch.StartNew();
        while(((ProgressBar)d.Win.FindName("Progress")).Visibility==Visibility.Visible&&clock.ElapsedMilliseconds<6000)Pump(30);
        if(clock.ElapsedMilliseconds>=6000)throw new Exception("remove action timeout");
    }
    internal static void Removal(){
        var d=new Desk();
        var exe=Assembly.GetExecutingAssembly().Location;
        var original=LocalProfiles.Default;
        var sessions=Directory.CreateDirectory(Path.Combine(original,"sessions")).FullName;
        var archive=Directory.CreateDirectory(Path.Combine(original,"archived_sessions")).FullName;
        var a=Profiles.Add(1);
        var b=Profiles.Add(2);
        var c=Profiles.Add(3);
        string transcript=Path.Combine(sessions,"keep.jsonl"),past=Path.Combine(archive,"keep.jsonl.zst");
        string project=Path.Combine(a.Home,".codex-global-state.json");
        string auth=Path.Combine(a.Home,"auth.json");
        File.WriteAllText(transcript,"t");File.WriteAllText(past,"a");File.WriteAllText(project,"p");
        File.WriteAllText(auth,"placeholder");
        a.NeedsLogin=true;a.AccountClosed=true;a.Email="closed@example.invalid";
        Assert(Snapshot.Save(a),"cache an expired, unqueryable account before removal");
        File.WriteAllText(Path.Combine(a.Home,"quota-view.dat"),"old cache");
        File.WriteAllText(LocalProfiles.Marker(a.Home),new string('0',120));
        SharedHistory.Ensure(a.Home,original);
        try{
            d.LoadRows(new[]{a,b,c});d.SimulateWindow(a);
            d.TestConfirm=(title,message)=>MessageBoxResult.No;
            RemoveClick(d,"仅从列表移除…");
            Assert(Profiles.Load().Count==3&&d.Showing().Count()==3,"canceling removal retains the active account");
            d.TestConfirm=(title,message)=>MessageBoxResult.Yes;
            RemoveClick(d,"仅从列表移除…");
            Assert(!d.Showing().Contains(a)&&Profiles.Load().Count==2&&Profiles.Retired(a.Home)&&
                !File.Exists(Path.Combine(a.Home,"config.toml"))&&!File.Exists(Path.Combine(a.Home,"logout-seen.txt")),
                "active, stale or expired row can be removed offline without CLI or logout and stays gone on restart");
            Assert(!File.Exists(Path.Combine(a.Home,"quota-view.dat"))&&!File.Exists(Path.Combine(a.Home,"quota-view-v13.dat"))&&
                !Snapshot.Save(a),"both quota snapshots are cleared and a late write cannot recreate the removed row");
            Assert(File.ReadAllText(auth)=="placeholder"&&File.ReadAllText(project)=="p"&&
                File.ReadAllText(Path.Combine(a.Home,"sessions","keep.jsonl"))=="t"&&
                File.ReadAllText(Path.Combine(a.Home,"archived_sessions","keep.jsonl.zst"))=="a"&&
                SharedHistory.HasLinks(a.Home),"removal preserves login state, projects, real transcripts, archives and both links");
        }finally{SharedHistory.Detach(a.Home,original);}

        b.Email="wrong@example.invalid";b.UserId="wrong";
        bool refused=false;
        try{Profiles.Remove(b,exe,CancellationToken.None);}catch(Problem){refused=true;}
        Assert(refused&&!Profiles.Retired(b.Home)&&!File.Exists(Path.Combine(b.Home,"logout-seen.txt")),
            "identity mismatch never logs out an unrelated account or silently discards the row");
        var index=Path.Combine(b.Home,"state_5.sqlite");
        File.WriteAllText(index,"preserved");
        var independent=Path.Combine(Directory.CreateDirectory(Path.Combine(b.Home,"sessions")).FullName,"test.jsonl");
        File.WriteAllText(independent,"untouched");
        b=Entry.Query(b,exe,false,u=>{},CancellationToken.None);
        d.LoadRows(new[]{b,c});
        RemoveClick(d,"退出并移除…");
        Assert(File.Exists(Path.Combine(b.Home,"logout-seen.txt"))&&Profiles.Load().Single().Home==c.Home&&
            File.ReadAllText(index)=="preserved"&&File.ReadAllText(independent)=="untouched",
            "verified logout retires only its selected row, with an unreadable index and private sessions left intact");
        c=Entry.Query(c,exe,false,u=>{},CancellationToken.None);
        File.WriteAllText(Path.Combine(c.Home,"reject-logout"),"test");
        d.LoadRows(new[]{c});
        int prompts=0;
        d.TestConfirm=(title,message)=>++prompts==1?MessageBoxResult.Yes:MessageBoxResult.No;
        RemoveClick(d,"退出并移除…");
        Assert(prompts==2&&!Profiles.Retired(c.Home)&&d.Showing().Count()==1,
            "failed logout offers local removal separately and honors rejection");
        d.TestConfirm=(title,message)=>MessageBoxResult.Yes;
        RemoveClick(d,"退出并移除…");
        Assert(Profiles.Load().Count==0&&d.Showing().Count()==0&&
            ((TextBlock)d.Win.FindName("Status")).Text.Contains("未确认退出"),
            "local fallback after rejected logout removes the final row and does not claim revocation");
        var outside=Directory.CreateDirectory(Path.Combine(original,Guid.NewGuid().ToString("N"))).FullName;
        refused=false;
        try{Profiles.Forget(new Entry{Home=outside});}catch(Problem){refused=true;}
        Assert(refused&&!Profiles.Retired(outside),"offline deletion rejects an unrelated GUID directory");
        d.Win.Close();
    }
}
