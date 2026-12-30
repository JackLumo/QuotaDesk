using System;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Xml;
using System.Security.Principal;

namespace QuotaDesk {
internal sealed class WindowsHost : IProfileHost {
    const string Family="OpenAI.Codex_2p2nqsd0c76g0";
    const string AppId="App";
    const string NoPackage="无法核实当前用户的官方 Codex 桌面版，请检查 Microsoft Store 安装。";
    const string Unknown="无法确认当前 Codex 主进程，请检查客户端状态后重试。";
    const string Changed="检测到客户端进程发生变化，已停止切换，未结束新进程。";
    const string Unconfirmed="已请求启动默认 Codex，尚未确认启动结果。请检查任务栏，避免重复启动。";
    readonly Action<string> notice;
    string selected;
    readonly CancellationToken stop;
    public WindowsHost(Action<string> report=null,CancellationToken token=default(CancellationToken)) {
        notice=report??delegate{};stop=token;
    }

    [DllImport("kernel32.dll",ExactSpelling=true,CharSet=CharSet.Unicode)]
    static extern int GetPackagesByPackageFamily(string family,ref int count,IntPtr names,ref int size,IntPtr text);
    [DllImport("kernel32.dll",ExactSpelling=true,CharSet=CharSet.Unicode)]
    static extern int GetPackagePathByFullName(string fullName,ref int size,StringBuilder path);
    [DllImport("kernel32.dll",ExactSpelling=true,CharSet=CharSet.Unicode)]
    static extern int GetPackageFamilyName(IntPtr handle,ref int size,StringBuilder name);
    [DllImport("shell32.dll",ExactSpelling=true,CharSet=CharSet.Unicode)]
    static extern IntPtr CommandLineToArgvW(string commandLine,out int count);
    [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr ptr);

    internal static string RegisteredExe() {
        int count=0,size=0;
        if(GetPackagesByPackageFamily(Family,ref count,IntPtr.Zero,ref size,IntPtr.Zero)!=122 ||
            count<1 || count>256 || size<1 || size>65536)throw new Problem(NoPackage);
        IntPtr names=Marshal.AllocHGlobal(count*IntPtr.Size),text=IntPtr.Zero;
        string verified=null;
        try {
            text=Marshal.AllocHGlobal(size*2);
            if(GetPackagesByPackageFamily(Family,ref count,names,ref size,text)!=0)throw new Problem(NoPackage);
            for(int i=0;i<count;i++){
                string fullName=Marshal.PtrToStringUni(Marshal.ReadIntPtr(names,i*IntPtr.Size));
                int n=32768;var sb=new StringBuilder(n);
                if(GetPackagePathByFullName(fullName,ref n,sb)!=0)continue;
                string root=sb.ToString(),exe=Path.Combine(root,"app","ChatGPT.exe");
                if(!File.Exists(exe))continue;
                var xml=new XmlDocument{XmlResolver=null};
                using(var reader=XmlReader.Create(Path.Combine(root,"AppxManifest.xml"),
                    new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null}))xml.Load(reader);
                foreach(XmlElement item in xml.SelectNodes("/*[local-name()='Package']/*[local-name()='Applications']/*[local-name()='Application']")){
                    if(item.GetAttribute("Id")!=AppId)continue;
                    string relative=item.GetAttribute("Executable").Replace('/','\\');
                    if(!String.Equals(relative,@"app\ChatGPT.exe",StringComparison.OrdinalIgnoreCase) ||
                        verified!=null || !Official.Verify(exe))throw new Problem(NoPackage);
                    verified=exe;
                }
            }
        } finally {
            if(text!=IntPtr.Zero)Marshal.FreeHGlobal(text);
            Marshal.FreeHGlobal(names);
        }
        if(verified==null)throw new Problem(NoPackage);
        return verified;
    }

    // 避免把 URL 中的 --type= 误判为进程参数。
    internal static bool IsDefault(string commandLine){return Matches(commandLine,null);}
    internal static bool Matches(string commandLine,string expectedDirectory){
        if(String.IsNullOrWhiteSpace(commandLine))throw new Problem(Unknown);
        int count;
        IntPtr args=CommandLineToArgvW(commandLine,out count);
        if(args==IntPtr.Zero)throw new Problem(Unknown);
        try{
            if(count<1)throw new Problem(Unknown);
            bool directorySeen=false;
            for(int i=1;i<count;i++){
                var arg=Marshal.PtrToStringUni(Marshal.ReadIntPtr(args,i*IntPtr.Size));
                string key=arg.Split('=')[0];
                if(String.Equals(key,"--type",StringComparison.OrdinalIgnoreCase))return false;
                if(!String.Equals(key,"--user-data-dir",StringComparison.OrdinalIgnoreCase))continue;
                if(expectedDirectory==null||directorySeen)return false;
                string path;
                if(arg.Length>key.Length)path=arg.Substring(key.Length+1);
                else {
                    if(++i>=count)return false;
                    path=Marshal.PtrToStringUni(Marshal.ReadIntPtr(args,i*IntPtr.Size));
                }
                if(!SamePath(path,expectedDirectory))return false;
                directorySeen=true;
            }
            return directorySeen==(expectedDirectory!=null);
        } finally {LocalFree(args);}
    }
    static bool SamePath(string path,string expected){
        if(path==null)return false;
        if(path.StartsWith(@"\\?\",StringComparison.Ordinal))path=path.Substring(4);
        return String.Equals(path,expected,StringComparison.OrdinalIgnoreCase);
    }
    static Process FindMain(string exe,string expectedDirectory=null) {
        int sid;
        using(var self=Process.GetCurrentProcess())sid=self.SessionId;
        Process found=null;
        try {
            using(var query=new ManagementObjectSearcher("SELECT ProcessId,ExecutablePath,CommandLine FROM Win32_Process WHERE Name='ChatGPT.exe' AND SessionId="+sid)){
                query.Options.Timeout=TimeSpan.FromSeconds(4);
                using(var rows=query.Get())foreach(ManagementObject item in rows)using(item){
                    if(!Matches(item["CommandLine"] as string,expectedDirectory))continue;
                    if(!SamePath(item["ExecutablePath"] as string,exe))throw new Problem(Unknown);
                    Process p;
                    try{p=Process.GetProcessById(Convert.ToInt32(item["ProcessId"]));}catch(ArgumentException){continue;}
                    try{
                        if(p.HasExited)continue;
                        int n=256;var name=new StringBuilder(n);
                        if(p.SessionId!=sid || !SamePath(p.MainModule.FileName,exe) ||
                            GetPackageFamilyName(p.Handle,ref n,name)!=0 || name.ToString()!=Family)
                            throw new Problem(Unknown);
                        using(var id=WindowsIdentity.GetCurrent())
                        using(var instance=new ManagementObject("Win32_Process.Handle='"+p.Id+"'"))
                        using(var owner=instance.InvokeMethod("GetOwnerSid",null,new InvokeMethodOptions{Timeout=TimeSpan.FromSeconds(3)})){
                            if(owner==null||Convert.ToInt32(owner["ReturnValue"])!=0||
                                 !String.Equals(owner["Sid"] as string,id.User.Value,StringComparison.OrdinalIgnoreCase))
                                throw new Problem(Unknown);
                        }
                        if(found!=null)throw new Problem("发现多个默认 Codex 进程。请先退出多余的客户端再重试。");
                        found=p;p=null;
                    } finally {if(p!=null)p.Dispose();}
                }
            }
            Process active=found;found=null;return active;
        } finally {if(found!=null)found.Dispose();}
    }
    static string Stamp(Process p){return p.Id+" "+p.StartTime.ToUniversalTime().Ticks;}
    public bool Running(){
        try {
            using(var main=FindMain(RegisteredExe())){
                selected=main!=null&&!main.HasExited?Stamp(main):null;
                return selected!=null;
            }
        }
        catch(Problem){throw;} catch{throw new Problem(Unknown);}
    }
    public bool OwnsWindow(string home){
        if(!LocalProfiles.Active(home))return false;
        var stamp=File.ReadAllText(LocalProfiles.Marker(home));
        using(var current=FindMain(RegisteredExe()))
        using(var owner=Desktop.Existing(Path.GetFileName(home),stamp))
            return owner!=null&&current!=null&&current.Id==owner.Id&&!owner.HasExited;
    }
    internal static bool Reveal(){
        using(var main=FindMain(RegisteredExe()))
            return main!=null&&!main.HasExited&&DesktopQuit.Reveal(main);
    }
    public void StartProfile(string home){
        if(Running())throw new Problem("Codex 仍在运行，停止重复启动。");
        PackagedLaunch.Start(home);
    }
    void StopMatching(string expected,string directory){
        try {
            string exe=RegisteredExe();
            using(var main=FindMain(exe,directory)){
                if(main==null)return;
                if(Stamp(main)!=expected)throw new Problem(Changed);
                AutoClose.Stop(main,delegate{
                    if(!SamePath(RegisteredExe(),exe))return false;
                    using(var current=FindMain(exe,directory))
                        return current!=null&&!current.HasExited&&Stamp(current)==expected;
                },notice,DesktopQuit.Request,stop);
            }
            Thread.Sleep(450);
            using(var again=FindMain(exe,directory))if(again!=null)throw new Problem(Changed);
        } catch(OperationCanceledException){throw;}catch(Problem){throw;}catch{throw new Problem(Unknown);}
    }
    public void Close(){StopMatching(selected,null);}
    internal void CloseLegacy(string home){
        var id=Path.GetFileName(home);
        if(!Desktop.Valid(id)||!String.Equals(Path.Combine(LocalProfiles.Folder,id),home,StringComparison.OrdinalIgnoreCase))
            throw new Problem(Unknown);
        var dir=Desktop.Data(id);
        var file=Path.Combine(dir,"quota-window.pid");
        string expected;
        using(var old=FindMain(RegisteredExe(),dir)){
            if(old==null)return;
            expected=Stamp(old);
            if(!File.Exists(file)||new FileInfo(file).Length>100||
               (File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0||
               (File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0||
               File.ReadAllText(file).Trim()!=expected)throw new Problem("无法核实该账号的旧版独立窗口，已停止切换。");
        }
        notice("正在关闭所选账号占用的旧版独立窗口…");
        StopMatching(expected,dir);
    }
    public void Start(){
        bool sent=false;
        try{
            string exe=RegisteredExe();
            using(var main=FindMain(exe))if(main!=null)throw new Problem("默认 Codex 已在运行，已取消重复启动。");
            string explorer=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");
            var info=new ProcessStartInfo(explorer,@"shell:AppsFolder\"+Family+"!"+AppId){
                UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Environment.SystemDirectory};
            // 无法确定启动结果时，不重复启动。
            using(var shell=Process.Start(info)){sent=true;}
            var clock=Stopwatch.StartNew();
            while(clock.ElapsedMilliseconds<18000){
                Thread.Sleep(400);
                using(var main=FindMain(exe)){
                    if(main==null || main.HasExited || main.MainWindowHandle==IntPtr.Zero)continue;
                    if(!main.WaitForExit(650))return;
                }
            }
            throw new Problem(Unconfirmed);
        }catch(Problem){if(sent)throw new Problem(Unconfirmed);throw;}
        catch{throw new Problem(sent?Unconfirmed:"无法启动默认 Codex，请从 Windows 开始菜单手动打开。");}
    }
}
}
