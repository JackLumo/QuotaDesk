using System;
using System.ComponentModel;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using Icon=System.Drawing.Icon;

namespace QuotaDesk {
// 额度管家持有自己的通知区图标。它不依赖任何 Codex 窗口或账号。
internal sealed class AppTray:IDisposable {
    const int Callback=0x8000+76;
    const uint Add=0,Modify=1,Delete=2,SetVersion=4;
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct IconData {
        internal int Size;
        internal IntPtr Window;
        internal uint Id,Flags,Message;
        internal IntPtr Icon;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)] internal string Tip;
        internal uint State,Mask;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)] internal string Info;
        internal uint Version;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)] internal string Title;
        internal uint InfoFlags;
        internal Guid Guid;
        internal IntPtr Balloon;
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern bool Shell_NotifyIconW(uint command,ref IconData icon);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int RegisterWindowMessage(string message);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int metric);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern IntPtr CreatePopupMenu();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool AppendMenu(IntPtr menu,uint flags,UIntPtr id,string title);
    [DllImport("user32.dll")] static extern bool DestroyMenu(IntPtr menu);
    [DllImport("user32.dll")] static extern uint TrackPopupMenuEx(IntPtr menu,uint flags,int x,int y,IntPtr window,IntPtr extra);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd,int msg,IntPtr wParam,IntPtr lParam);

    readonly HwndSource source;
    readonly Stream stream;
    readonly Icon icon;
    readonly Action show,menu;
    readonly DispatcherTimer repair=new DispatcherTimer(DispatcherPriority.Background);
    readonly int taskbarCreated;
    bool disposed,modern;
    IconData data;

    internal AppTray(Window window,Action restore,Action context){
        show=restore;menu=context;
        source=HwndSource.FromHwnd(new WindowInteropHelper(window).Handle);
        taskbarCreated=RegisterWindowMessage("TaskbarCreated");
        stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Desk.ico");
        int size=Math.Max(16,GetSystemMetrics(49));
        icon=new Icon(stream,size,size);
        data=new IconData{Size=Marshal.SizeOf(typeof(IconData)),Window=source.Handle,Id=1,Flags=1|2|4|128,
            Message=Callback,Icon=icon.Handle,Tip="QuotaDesk（额度管家） · 单击打开，右键查看菜单"};
        source.AddHook(Handle);
        repair.Tick+=delegate{Ensure();};
        Ensure();
    }
    internal bool Ensure(){
        if(disposed)return false;
        bool ok=Shell_NotifyIconW(Modify,ref data);
        if(!ok&&Shell_NotifyIconW(Add,ref data)){
            data.Version=4;
            modern=Shell_NotifyIconW(SetVersion,ref data);
            ok=true;
        }
        if(ok)repair.Stop();
        else if(!repair.IsEnabled){
            repair.Interval=TimeSpan.FromSeconds(3);
            repair.Start();
        }
        return ok;
    }
    IntPtr Handle(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled){
        if(disposed)return IntPtr.Zero;
        if(msg==taskbarCreated&&msg!=0){
            // Explorer 重新创建任务栏时，第一次注册可能仍然失败。
            source.Dispatcher.BeginInvoke(new Action(()=>Ensure()));
        }else if(msg==Callback){
            int code=(int)(lp.ToInt64()&0xffff);
            if(modern?(code==0x400||code==0x401):code==0x202)source.Dispatcher.BeginInvoke(show);
            else if(modern?code==0x7b:code==0x205)source.Dispatcher.BeginInvoke(menu);
            handled=true;
        }
        return IntPtr.Zero;
    }
    internal static uint Choose(Window window,bool allowRemoval,bool fromLogo){
        var hwnd=new WindowInteropHelper(window).Handle;
        var popup=CreatePopupMenu();
        if(popup==IntPtr.Zero)return 0;
        try{
            AppendMenu(popup,0,(UIntPtr)1,fromLogo?"收起到托盘":"打开额度管家");
            AppendMenu(popup,0,(UIntPtr)2,"显示 Codex 窗口");
            AppendMenu(popup,0x800,UIntPtr.Zero,null);
            AppendMenu(popup,allowRemoval?0U:1U,(UIntPtr)3,"仅卸载此 EXE…");
            AppendMenu(popup,0,(UIntPtr)4,"退出额度管家");
            var pt=System.Windows.Forms.Cursor.Position;
            SetForegroundWindow(hwnd);
            uint command=TrackPopupMenuEx(popup,0x100|2,pt.X,pt.Y,hwnd,IntPtr.Zero);
            PostMessage(hwnd,0,IntPtr.Zero,IntPtr.Zero);
            return command;
        }finally{DestroyMenu(popup);}
    }
    public void Dispose(){
        if(disposed)return;
        disposed=true;
        repair.Stop();
        if(!source.IsDisposed)source.RemoveHook(Handle);
        Shell_NotifyIconW(Delete,ref data);
        icon.Dispose();stream.Dispose();
    }
}

internal sealed partial class Desk {
    AppTray tray;
    bool runInTray,uninstalling,systemEnding;
    const string WakeEvent=@"Local\QuotaDesk-ShowWindow-1";
    internal static bool WakeExisting(){
        try{using(var signal=EventWaitHandle.OpenExisting(WakeEvent))return signal.Set();}
        catch{return false;}
    }
    void InitTray(){
        Btn("AppMenu").Click+=delegate{ShowMenu(true);};
        Win.SourceInitialized+=delegate{
            if(!runInTray)return;
            try{tray=new AppTray(Win,RestoreWindow,()=>ShowMenu(false));}
            catch{Say("托盘暂不可用。可点左上角图标退出额度管家。");}
        };
        Win.Closing+=OnWindowClosing;
        Win.Closed+=delegate{
            if(tray!=null){tray.Dispose();tray=null;}
        };
    }
    void HideWindow(){
        if(closing||systemEnding||uninstalling)return;
        if(tray!=null&&tray.Ensure())Win.Hide();
        else Win.WindowState=WindowState.Minimized;
    }
    void RestoreWindow(){
        if(closing||systemEnding)return;
        if(!Win.IsVisible)Win.Show();
        if(Win.WindowState==WindowState.Minimized)Win.WindowState=WindowState.Normal;
        Win.Activate();
    }
    void OnWindowClosing(object sender,CancelEventArgs args){
        if(systemEnding)return;
        if(!closing&&runInTray){
            args.Cancel=true;
            Win.Dispatcher.BeginInvoke(new Action(HideWindow));
            return;
        }
        closing=true;
        if(!busy)return;
        args.Cancel=true;
        if(!committing)active.Cancel();
        Say(committing?"切换完成后将退出额度管家。":"正在退出额度管家…");
    }
    void ExitDesk(){
        if(closing)return;
        closing=true;
        Win.Close();
    }
    bool CanUninstall {get{return !busy&&!confirming&&!openingTask&&!uninstalling&&!closing;}}
    void ShowMenu(bool fromLogo){
        if(closing||confirming||uninstalling)return;
        uint choice=AppTray.Choose(Win,CanUninstall,fromLogo);
        switch(choice){
            case 1:if(fromLogo)HideWindow();else RestoreWindow();break;
            case 2:RevealDesktop();break;
            case 3:RemoveProgram();break;
            case 4:ExitDesk();break;
        }
    }
    async void RevealDesktop(){
        bool shown=false;
        try{shown=await Task.Run(()=>WindowsHost.Reveal());}catch{}
        if(!shown&&!closing){
            RestoreWindow();
            Notify("未找到可显示的 Codex 主窗口。没有启动新进程。",true);
        }
    }
    async void RemoveProgram(){
        if(!CanUninstall)return;
        RestoreWindow();
        var exe=Assembly.GetExecutingAssembly().Location;
        if(Confirm("退出额度管家并仅删除以下文件？\n\n"+exe+
            "\n\n保留所有账号、授权、设置、项目和会话。不会关闭 Codex，也不会删除其他版本或同目录的文件。"+
            "\n\n保留的数据位置\n%LOCALAPPDATA%\\QuotaDesk\n%USERPROFILE%\\.codex\n请勿清空这些目录，旧版可能在里面建立了会话联接。",
            "仅卸载此 EXE",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
        if(!CanUninstall)return;
        uninstalling=true;
        Win.IsEnabled=false;
        Say("正在准备卸载当前程序…");
        try{
            await Task.Run(()=>Uninstall.Prepare());
            ExitDesk();
        }catch{
            uninstalling=false;Win.IsEnabled=true;
            Say("无法准备卸载。请检查文件权限或系统策略。");
            Notify("未删除程序。可以退出额度管家后只删除此 EXE。",true);
        }
    }
    void RunWindow(Application app){
        runInTray=true;
        app.SessionEnding+=delegate{systemEnding=true;};
        using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,WakeEvent)){
            var listener=ThreadPool.RegisterWaitForSingleObject(signal,delegate{
                if(!Win.Dispatcher.HasShutdownStarted)Win.Dispatcher.BeginInvoke(new Action(RestoreWindow));
            },null,Timeout.Infinite,false);
            try{app.Run(Win);}
            finally{
                listener.Unregister(null);
                if(tray!=null)tray.Dispose();
            }
        }
    }
#if QA
    internal void SimulateTray(){runInTray=true;}
    internal bool TrayReady {get{return tray!=null&&tray.Ensure();}}
    internal void TestRestore(){RestoreWindow();}
    internal void TestExit(){ExitDesk();}
    internal void TestRemoveProgram(){RemoveProgram();}
#endif
}
}
