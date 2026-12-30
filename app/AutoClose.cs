using System;
using System.Diagnostics;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace QuotaDesk {
// 首选客户端自己的退出命令。只有目标窗口和键盘状态都合适时才发按键。
internal static class DesktopQuit {
    [StructLayout(LayoutKind.Sequential)] struct Key {
        internal ushort vk,scan;
        internal uint flags,time;
        internal UIntPtr extra;
    }
    [StructLayout(LayoutKind.Sequential)] struct Mouse {
        internal int x,y;
        internal uint data,flags,time;
        internal UIntPtr extra;
    }
    [StructLayout(LayoutKind.Explicit)] struct Payload {
        [FieldOffset(0)] internal Key key;
        [FieldOffset(0)] internal Mouse mouse;
    }
    [StructLayout(LayoutKind.Sequential)] struct Input {
        internal uint type;
        internal Payload data;
    }
    [StructLayout(LayoutKind.Sequential)] struct Gui {
        internal uint size,flags;
        internal IntPtr active,focus,capture,menu,move,caret;
        internal int left,top,right,bottom;
    }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out int pid);
    [DllImport("user32.dll")] static extern bool IsWindowEnabled(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint id,ref Gui info);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr window,StringBuilder text,int count);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern uint SendInput(uint count,Input[] inputs,int size);

    delegate bool WindowVisitor(IntPtr hwnd,IntPtr state);
    [DllImport("user32.dll")] static extern bool EnumWindows(WindowVisitor visit,IntPtr state);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr hwnd,int mode);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd,uint command);
    [DllImport("user32.dll")] static extern int GetWindowTextLengthW(IntPtr hwnd);
    internal static bool Reveal(Process target){
        var window=target.MainWindowHandle;
        if(window==IntPtr.Zero){
            // 托盘隐藏的 Electron 窗口不在 MainWindowHandle 中。只允许唯一、带标题的顶层窗口。
            int count=0;
            EnumWindows((w,state)=>{
                int pid;var name=new StringBuilder(64);
                if(GetWindowThreadProcessId(w,out pid)!=0&&pid==target.Id&&GetWindow(w,4)==IntPtr.Zero&&
                    IsWindowEnabled(w)&&GetWindowTextLengthW(w)>0&&GetClassName(w,name,name.Capacity)>0&&
                    name.ToString()=="Chrome_WidgetWin_1"){count++;window=w;}
                return true;
            },IntPtr.Zero);
            if(count!=1)return false;
        }
        int owner;
        if(target.HasExited||GetWindowThreadProcessId(window,out owner)==0||owner!=target.Id)return false;
        if(IsIconic(window)||!IsWindowVisible(window))ShowWindowAsync(window,IsIconic(window)?9:5);
        SetForegroundWindow(window);
        for(int i=0;i<15&&!target.HasExited;i++){
            if(IsWindowVisible(window)&&!IsIconic(window))return true;
            Thread.Sleep(40);
        }
        return false;
    }
    static Input Keyboard(ushort vk,bool up){
        return new Input{type=1,data=new Payload{key=new Key{vk=vk,flags=up?2U:0U}}};
    }
    static bool Idle(){
        foreach(int key in new[]{1,2,4,16,17,18,81,91,92})if(GetAsyncKeyState(key)<0)return false;
        return true;
    }
    static bool Ready(IntPtr window,int pid){
        int owner;
        var thread=GetWindowThreadProcessId(window,out owner);
        if(thread==0||owner!=pid||!IsWindowVisible(window)||!IsWindowEnabled(window)||IsIconic(window))return false;
        var name=new StringBuilder(64);
        if(GetClassName(window,name,name.Capacity)==0||name.ToString()!="Chrome_WidgetWin_1")return false;
        var info=new Gui{size=(uint)Marshal.SizeOf(typeof(Gui))};
        return GetGUIThreadInfo(thread,ref info)&&(info.flags&0x1e)==0&&info.active==window&&
               info.capture==IntPtr.Zero&&info.menu==IntPtr.Zero&&info.focus!=IntPtr.Zero&&
               GetWindowThreadProcessId(info.focus,out owner)!=0&&owner==pid&&Idle()&&GetForegroundWindow()==window;
    }
    internal static bool Request(Process target,Func<bool> verified){
        if(TryShortcut(target,verified))return true;
        // 焦点在其他程序时只向已核验窗口请求关闭，不向前台应用发键。
        if(target.HasExited||target.MainWindowHandle==IntPtr.Zero||!verified())return false;
        return target.CloseMainWindow();
    }
    static bool TryShortcut(Process target,Func<bool> verified){
        var window=target.MainWindowHandle;
        if(window==IntPtr.Zero||!Idle()||IsIconic(window)||!IsWindowEnabled(window))return false;
        int foreground;
        var active=GetForegroundWindow();
        if(GetWindowThreadProcessId(active,out foreground)==0)return false;
        if(active!=window){
            using(var self=Process.GetCurrentProcess())if(foreground!=self.Id)return false;
            int owner;
            if(GetWindowThreadProcessId(window,out owner)==0||owner!=target.Id||!SetForegroundWindow(window))return false;
            for(int i=0;i<10&&GetForegroundWindow()!=window;i++)Thread.Sleep(30);
        }
        if(!Ready(window,target.Id)||!verified()||target.HasExited)return false;
        // SendInput 是前台输入。进程核验可能耗时，必须在发送前再次检查焦点和修饰键。
        var chord=new[]{Keyboard(17,false),Keyboard(81,false),Keyboard(81,true),Keyboard(17,true)};
        int size=Marshal.SizeOf(typeof(Input));
        if(!Ready(window,target.Id))return false;
        uint n=SendInput(4,chord,size);
        if(n>0&&n<4){
            // 部分提交时仅释放本次已经按下的键，绝不重发退出命令。
            var release=n==2?new[]{chord[2],chord[3]}:new[]{chord[3]};
            SendInput((uint)release.Length,release,size);
        }
        return n==4;
    }
}

internal static class AutoClose {
    const string Changed="客户端身份或进程已改变。已停止切换，未启动第二个窗口。";
    internal const string WaitHint="Codex 尚未退出，稍后将强制关闭。若有未保存的工作，请立即点「取消」。";
    internal const string ForceHint="正在结束已核验的 Codex 主进程…";
    const string Denied="Windows 拒绝结束此 Codex 进程。请检查权限，未启动第二个窗口。";

    // 始终保存同一个内核句柄。等待结束后重新核对签名路径、应用包、用户、主进程及启动时间。
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool TerminateProcess(IntPtr process,uint exitCode);

    internal static void Stop(Process target,Func<bool> stillVerified,Action<string> report,
        Func<Process,Func<bool>,bool> request,CancellationToken stop,int timeoutMs=6000){
        if(target==null||stillVerified==null||request==null||timeoutMs<=0)throw new Problem(Changed);
        using(var self=Process.GetCurrentProcess())if(target.Id==self.Id)throw new Problem(Changed);
        try{
            stop.ThrowIfCancellationRequested();
            if(target.HasExited)return;
            var handle=target.Handle;
            Func<bool> verify=()=>!stop.IsCancellationRequested&&!target.HasExited&&handle!=IntPtr.Zero&&
                target.Handle==handle&&stillVerified()&&!stop.IsCancellationRequested&&!target.HasExited;
            if(!verify()){
                stop.ThrowIfCancellationRequested();
                if(target.HasExited)return;
                throw new Problem(Changed);
            }
            bool sent=request(target,verify);
            var clock=Stopwatch.StartNew();
            bool prompted=false;
            while(!target.WaitForExit(100)){
                stop.ThrowIfCancellationRequested();
                if(!prompted&&(!sent||clock.ElapsedMilliseconds>=700||clock.ElapsedMilliseconds>=timeoutMs)){
                    report(WaitHint);
                    prompted=true;
                    stop.ThrowIfCancellationRequested();
                }
                if(clock.ElapsedMilliseconds<timeoutMs)continue;
                // UI 同步收起取消入口，处理此前排队的取消，再做最后一次身份检查。
                report(ForceHint);
                if(!verify()){
                    stop.ThrowIfCancellationRequested();
                    if(target.HasExited)return;
                    throw new Problem(Changed);
                }
                stop.ThrowIfCancellationRequested();
                if(!TerminateProcess(handle,1)&&!target.HasExited)throw new Problem(Denied);
                if(!target.WaitForExit(7000))throw new Problem("未确认旧 Codex 已退出，已停止切换。");
                return;
            }
        }catch(Win32Exception){
            if(target.HasExited)return;
            throw new Problem(Denied);
        }catch(InvalidOperationException){
            if(target.HasExited)return;
            throw new Problem(Changed);
        }
    }
}
}
