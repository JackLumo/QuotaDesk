using System;
using System.Diagnostics;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace QuotaDesk {
// Ctrl+Q 走客户端自己的退出流程。关闭窗口可能仅驻留托盘，强杀会留下旧图标。
// 只在切换按钮所在窗口或目标窗口仍在前台时尝试一次，其余情况等待用户退出。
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
    const string Changed="客户端身份或进程已改变。已中止切换，未启动第二个窗口。";
    internal const string WaitHint="请在 ChatGPT 按 Ctrl+Q 或右键托盘退出，随后会自动继续切换。";
    // 仅等待最初核验过的进程。超时、取消、进程变化都不会触发强杀或第二次派发。
    internal static void Stop(Process target,Func<bool> stillVerified,Action<string> report,
        Func<Process,Func<bool>,bool> request,CancellationToken stop,int timeoutMs=60000){
        if(target==null||stillVerified==null||request==null||timeoutMs<=0)throw new Problem(Changed);
        using(var self=Process.GetCurrentProcess())if(target.Id==self.Id)throw new Problem(Changed);
        try{
            stop.ThrowIfCancellationRequested();
            if(target.HasExited)return;
            var handle=target.Handle;
            Func<bool> verify=()=>!stop.IsCancellationRequested&&!target.HasExited&&target.Handle==handle&&stillVerified();
            if(handle==IntPtr.Zero||!verify()){
                if(target.HasExited)return;
                stop.ThrowIfCancellationRequested();
                throw new Problem(Changed);
            }
            if(target.HasExited)return;
            bool sent=request(target,verify);
            var clock=Stopwatch.StartNew();
            bool prompted=false;
            while(!target.WaitForExit(100)){
                stop.ThrowIfCancellationRequested();
                if(!prompted&&(!sent||clock.ElapsedMilliseconds>=2000)){
                    if(!verify()){
                        if(target.HasExited)return;
                        stop.ThrowIfCancellationRequested();
                        throw new Problem(Changed);
                    }
                    report(WaitHint);
                    prompted=true;
                }
                if(clock.ElapsedMilliseconds>=timeoutMs)
                    throw new Problem("ChatGPT 尚未退出，切换已停止。请按 Ctrl+Q 或从托盘退出后重试。");
            }
        }catch(Win32Exception){
            if(target.HasExited)return;
            throw new Problem("Windows 拒绝关闭此客户端。请手动退出 ChatGPT 后再试。");
        }catch(InvalidOperationException){
            if(target.HasExited)return;
            throw new Problem(Changed);
        }
    }
}
}
