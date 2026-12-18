using System;
using System.Diagnostics;
using System.ComponentModel;

namespace QuotaDesk {
// 只允许结束核验过的原进程，不能结束替换进程或进程树。
internal static class AutoClose {
    internal const int GraceMs=3000;
    const string Changed="客户端身份或进程已改变。已中止切换，未启动第二个窗口。";
    internal static bool Stop(Process target,Func<bool> stillVerified,Action<string> report,
                              int graceMs=GraceMs,int forcedMs=8000){
        if(target==null||stillVerified==null||graceMs<0||forcedMs<=0)throw new Problem(Changed);
        using(var self=Process.GetCurrentProcess())
            if(target.Id==self.Id)throw new Problem(Changed);
        try {
            if(target.HasExited)return false;
            var handle=target.Handle;
            if(handle==IntPtr.Zero||!stillVerified()){
                if(target.HasExited)return false;
                throw new Problem(Changed);
            }
            if(target.HasExited)return false;
            target.CloseMainWindow();
            if(target.WaitForExit(graceMs))return false;
            report("客户端仍在后台，正在核实并自动结束原进程…");
            if(target.HasExited)return false;
            if(!stillVerified()||target.Handle!=handle){
                if(target.HasExited)return false;
                throw new Problem(Changed);
            }
            if(target.HasExited)return false;
            target.Kill();
            if(!target.WaitForExit(forcedMs))throw new Problem("未能确认原客户端退出，已阻止重复启动。");
            return true;
        }catch(Win32Exception){
            if(target.HasExited)return false;
            throw new Problem("Windows 拒绝关闭此客户端。请检查额度管家和客户端的运行权限是否一致。");
        }catch(InvalidOperationException){
            if(target.HasExited)return false;
            throw new Problem(Changed);
        }
    }
}
}
