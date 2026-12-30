using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using QuotaDesk;

internal static partial class UiTests {
    internal static int UninstallFixture(){
        // Only QA children running from a unique test directory remove their own disposable copy.
        var exe=Assembly.GetExecutingAssembly().Location;
        var dir=Path.GetDirectoryName(exe);
        if(Path.GetFileName(exe)!="QuotaDesk [QA] & 额度 ' 100%.exe"||
           !Path.GetFileName(dir).StartsWith("qd-uninstall-")||!File.Exists(Path.Combine(dir,"test-only")))return 71;
        // Go through the same hidden window, confirmation, dispatcher and close path as a tray uninstall.
        var app=new Application();
        var desk=new Desk();
        desk.SimulateTray();
        desk.Win.ShowActivated=false;
        desk.Win.ShowInTaskbar=false;
        desk.Win.WindowStartupLocation=WindowStartupLocation.Manual;
        desk.Win.Left=-12000;desk.Win.Top=-12000;
        bool closed=false,confirmed=false;
        desk.Win.Closed+=delegate{closed=true;};
        desk.TestConfirm=(title,message)=>{
            confirmed=title=="仅卸载此 EXE"&&message.Contains(exe)&&message.Contains("保留所有账号");
            return confirmed?MessageBoxResult.Yes:MessageBoxResult.No;
        };
        var limit=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(15)};
        limit.Tick+=delegate{limit.Stop();app.Shutdown(72);};
        limit.Start();
        desk.Win.ContentRendered+=delegate{
            if(confirmed)return;
            desk.Win.Hide();
            desk.TestRemoveProgram();
        };
        int result=app.Run(desk.Win);
        return result==0&&closed&&confirmed&&!desk.TrayReady?0:73;
    }
    static void CheckUninstall(){
        string dir=Directory.CreateDirectory(Path.GetFullPath("qd-uninstall-"+Guid.NewGuid().ToString("N").Substring(0,8))).FullName;
        string exe=Path.Combine(dir,"QuotaDesk [QA] & 额度 ' 100%.exe");
        string src=Assembly.GetExecutingAssembly().Location;
        File.Copy(src,exe);
        bool blocked=false;
        try{Uninstall.Validate(src,exe);}catch(IOException){blocked=true;}
        Assert(blocked,"uninstall rejects a different executable path");
        string[] protectedNames={"test-only","other.exe","QuotaDesk-old.exe","Profiles/account.dat","sessions/keep.jsonl",
            "archived_sessions/keep.jsonl.zst","state_5.sqlite",".codex-global-state.json","README.txt","auth.json","project/code.cs"};
        var files=protectedNames.Select(x=>Path.Combine(dir,x)).ToArray();
        foreach(string f in files){
            Directory.CreateDirectory(Path.GetDirectoryName(f));
            File.WriteAllText(f,"keep "+Path.GetFileName(f));
        }
        var stamps=files.Select(File.GetLastWriteTimeUtc).ToArray();
        var before=Directory.GetFileSystemEntries(dir,"*",SearchOption.AllDirectories).Where(x=>x!=exe).OrderBy(x=>x).ToArray();
        var si=new ProcessStartInfo(exe,"--qa-uninstall"){
            UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,
            WorkingDirectory=dir,RedirectStandardOutput=true};
        using(var child=Process.Start(si)){
            if(!child.WaitForExit(18000))throw new Exception("self-removal preparation timed out");
            if(child.ExitCode!=0)throw new Exception("test copy refused to uninstall: "+child.StandardOutput.ReadToEnd());
        }
        var timer=Stopwatch.StartNew();
        while(File.Exists(exe)&&timer.ElapsedMilliseconds<9000)Thread.Sleep(100);
        Assert(!File.Exists(exe),"one-click uninstall removes a disposable EXE with spaces, punctuation and Unicode");
        Assert(before.SequenceEqual(Directory.GetFileSystemEntries(dir,"*",SearchOption.AllDirectories).OrderBy(x=>x))&&
            Enumerable.Range(0,files.Length).All(i=>File.GetLastWriteTimeUtc(files[i])==stamps[i]&&
                File.ReadAllText(files[i])=="keep "+Path.GetFileName(files[i])),
            "no helper leftovers, all other executables, credentials, profiles, projects and sessions unchanged");
    }
    internal static void Tray(){
        CheckUninstall();
        var desk=new Desk();
        desk.SimulateTray();
        desk.Win.ShowActivated=false;
        desk.Win.ShowInTaskbar=false;
        desk.Win.WindowStartupLocation=WindowStartupLocation.Manual;
        desk.Win.Left=-12000;desk.Win.Top=-12000;
        desk.Win.Show();Pump(140);
        bool closed=false;
        desk.Win.Closed+=delegate{closed=true;};
        try{
            Assert(desk.TrayReady&&desk.Win.IsVisible,"WPF window registers an actual notification area icon");
            Assert(desk.Win.FindName("AppMenu") is Button,"logo has a second entry point if Explorer hides the icon");
            int prompts=0;
            desk.TestConfirm=(title,message)=>{
                if(title=="仅卸载此 EXE"&&message.Contains(Assembly.GetExecutingAssembly().Location)&&message.Contains("保留所有账号"))prompts++;
                return MessageBoxResult.No;
            };
            desk.TestRemoveProgram();
            Assert(prompts==1&&!closed&&desk.Win.IsEnabled,"uninstall prompt names only the current executable and honors cancellation");
            desk.Win.Close();Pump(100);
            Assert(!closed&&!desk.Win.IsVisible&&desk.TrayReady,"X hides to tray without exiting");
            desk.TestRestore();Pump(100);
            Assert(desk.Win.IsVisible&&desk.Win.WindowState!=WindowState.Minimized,"tray activation restores the manager");
            desk.Draw();desk.SimulateWindow(null);desk.Win.Close();Pump(100);
            Assert(!desk.Win.IsVisible&&desk.TrayReady,"redrawing after a desktop restart keeps the same tray icon usable");
        }finally{desk.TestExit();Pump(100);}
        Assert(closed&&!desk.TrayReady,"explicit exit closes the hidden window and releases its icon");
    }
}
