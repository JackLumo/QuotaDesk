using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Text;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace QuotaDesk {
internal interface IDesktopHost {
    bool Running();
    void Close();
    void Start();
}
internal interface IProfileHost:IDesktopHost {
    void StartProfile(string home);
    bool OwnsWindow(string home);
}
internal interface IProfileReader {
    Map Read(string home,CancellationToken stop);
}
internal sealed class ProfileReader:IProfileReader {
    readonly string cli;
    internal ProfileReader(string verifiedCli){cli=verifiedCli;}
    public Map Read(string home,CancellationToken stop){
        using(var client=new Bridge(cli,home,stop,HomeMode.Existing)){
            var cfg=Json.Obj(client.Call("config/read",new{includeLayers=false},12),"config");
            if(Json.Str(cfg,"cli_auth_credentials_store")!="keyring")
                throw new Problem("该配置未使用原密钥环，已停止切换。");
            return client.ReadIdentity(18);
        }
    }
}
internal static class LocalProfiles {
#if QA
    static readonly string TestRoot=Path.Combine(Directory.GetCurrentDirectory(),"r-"+Guid.NewGuid().ToString("N").Substring(0,8));
    internal static string Default {get{return Path.Combine(TestRoot,"original");}}
    internal static string Folder {get{return Path.Combine(TestRoot,"Profiles");}}
#else
    internal static string Default {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");}}
    internal static string Folder {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"QuotaDesk","Profiles");}}
#endif
    internal static string Resolve(string id){
        if(!Desktop.Valid(id))throw new Problem("账号标识无效。");
        string dir=Path.Combine(Folder,id);
        Validate(dir);return dir;
    }
    internal static void Validate(string home) {
        var id=Path.GetFileName(home);
        if(!Desktop.Valid(id)||!String.Equals(Path.Combine(Folder,id),home,StringComparison.OrdinalIgnoreCase)||
           !Directory.Exists(home)||Profiles.Retired(home)||!File.Exists(Path.Combine(home,"config.toml")))throw new Problem("无法找到原账号配置，请先核对账号列表。");
        for(var d=new DirectoryInfo(home);d!=null;d=d.Parent)
            if((d.Attributes&FileAttributes.ReparsePoint)!=0)throw new Problem("账号目录不应是重定向路径。");
        var path=Path.Combine(home,"config.toml");
        if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0||new FileInfo(path).Length>1048576||
            File.Exists(Path.Combine(home,"auth.json")))throw new Problem("账号配置或存储方式已变更，请先核对。");
        var content=File.ReadAllText(path);
        if(!Regex.IsMatch(content,@"(?m)^[ \t]*cli_auth_credentials_store[ \t]*=[ \t]*[""']keyring[""'][ \t]*(?:\#[^\n]*)?\r?$"))
            throw new Problem("未确认账号原有的密钥环设置。已停止切换。");
        var sqlite=Environment.GetEnvironmentVariable("CODEX_SQLITE_HOME");
        if(!String.IsNullOrEmpty(sqlite)&&!String.Equals(sqlite.TrimEnd('\\','/'),Default,StringComparison.OrdinalIgnoreCase))
            throw new Problem("默认会话索引使用了自定义位置，已停止切换。");
    }
    internal static string Marker(string home){return Path.Combine(home,"desktop-session.pid");}
    internal static bool Active(string home){
        try{
            string stamp=Marker(home);
            if(!File.Exists(stamp))return false;
            if((File.GetAttributes(stamp)&FileAttributes.ReparsePoint)!=0||new FileInfo(stamp).Length>100)return true;
            using(var app=Desktop.Existing(Path.GetFileName(home),File.ReadAllText(stamp)))return app!=null;
        }catch{return true;}
    }
    internal static void DetachInactive(string home) {
        Validate(home);
        if(Active(home)||Desktop.Running(home))throw new Problem("此账号正在用于桌面版，请先切回原登录再操作。");
        if(!TryDetachHistory(home,Default))throw new Problem("仍有任务引用此目录，或索引暂时不可读。已保留联接，请勿直接删除配置目录。");
    }
    internal static bool TryDetachHistory(string home,string original){
        if(!SharedHistory.HasLinks(home)){
            return SharedHistory.EmptyOrMissing(Path.Combine(home,"sessions"))&&
                SharedHistory.EmptyOrMissing(Path.Combine(home,"archived_sessions"))&&
                (!Directory.Exists(original)||SessionIndex.EmptyHistory(original)||SessionIndex.ReadyToDetach(original,home));
        }
        if(!SessionIndex.ReadyToDetach(original,home)){
            SharedHistory.Check(home,original);
            return false;
        }
        SharedHistory.Detach(home,original);
        return true;
    }
}
internal sealed class ProfileSwitch {
    readonly IProfileHost client;
    readonly IProfileReader identity;
    readonly Action<string> check,closeLegacy;
    internal ProfileSwitch(IProfileHost app,IProfileReader reader,Action<string> precheck,Action<string> closeOld){
        client=app;identity=reader;check=precheck;closeLegacy=closeOld;
    }
    static void CheckAccount(Entry row,Map current){
        if(!row.SameIdentity(current))throw new Problem("已授权的邮箱、用户或工作区与这行记录不一致。请刷新核对。");
    }
    internal string Run(Entry row,CancellationToken stop,Action<string> report,Func<bool> commit){
        stop.ThrowIfCancellationRequested();
        if(row==null||!row.Authorized||row.NeedsLogin||row.AccountClosed||String.IsNullOrEmpty(row.Email)||String.IsNullOrEmpty(row.UserId))
            throw new Problem("没有可确认的登录，请核对该账号的状态。");
        report("正在核对本机授权，不查询额度…");
        check(row.Home);
        try{CheckAccount(row,identity.Read(row.Home,stop));}
        catch(Diagnosis d){
            if(d.RequiresLogin)throw new Problem("该配置的登录不可用。未关闭 Codex，也未打开网页登录。请从该行「•••」重新授权。");
            throw;
        }
        stop.ThrowIfCancellationRequested();
        if(client.OwnsWindow(row.Home))return "此账号已在运行，窗口可能在托盘中。请核对头像。";
        bool wasRunning=client.Running();
        stop.ThrowIfCancellationRequested();
        if(!commit())throw new OperationCanceledException();
        closeLegacy(row.Home);
        stop.ThrowIfCancellationRequested();
        if(wasRunning){
            report("正在请求 Codex 正常退出…");
            client.Close();
        }
        stop.ThrowIfCancellationRequested();
        if(client.Running())throw new Problem("检测到 Codex 仍在运行或已由其他程序启动，已阻止重复启动。");
        stop.ThrowIfCancellationRequested();
        report("正在用已有授权启动原客户端…");
        client.StartProfile(row.Home);
        if(!client.OwnsWindow(row.Home))throw new Problem("未确认新进程属于所选配置。请核对任务栏和头像。");
        return "已使用所选配置重启。请在桌面头像处核对实际邮箱。";
    }
    internal static string Restore(IProfileHost client,CancellationToken stop,Action<string> report,Func<bool> commit){
        bool running=client.Running();stop.ThrowIfCancellationRequested();
        if(!commit())throw new OperationCanceledException();
        report(running?"正在请求 Codex 正常退出…":"正在返回原来的默认配置…");
        if(running)client.Close();
        stop.ThrowIfCancellationRequested();
        if(client.Running())throw new Problem("检测到另一个客户端主进程，已阻止重复启动。");
        report("正在从 Windows 默认入口重新打开 Codex…");
        client.Start();return "已按 Windows 默认入口重新启动，请核对头像。";
    }
}
// 启动参数仅接受配置 ID 和一次性关联 ID。
internal static class PackagedLaunch {
    internal const string Family="OpenAI.Codex_2p2nqsd0c76g0";
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)] static extern int GetCurrentPackageFamilyName(ref int n,StringBuilder name);
    static string EventName(string nonce){return @"Local\QuotaDesk-Launch-"+nonce;}
    internal static ProcessStartInfo Info(string exe,string home,string original){
        var si=new ProcessStartInfo(exe){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe)};
        foreach(var name in si.EnvironmentVariables.Keys.Cast<string>().ToArray())
            if(new[]{"CODEX_","OPENAI_","CHATGPT_","QD_","ELECTRON_","NODE_OPTIONS","OTEL_","RUST_LOG","SENTRY_","MCP_"}.Any(x=>name.StartsWith(x,StringComparison.OrdinalIgnoreCase)))
                si.EnvironmentVariables.Remove(name);
        si.EnvironmentVariables["CODEX_HOME"]=home;
        if(!String.Equals(home,original,StringComparison.OrdinalIgnoreCase))
            si.EnvironmentVariables["CODEX_SQLITE_HOME"]=original;
        return si;
    }
    internal static int Inside(string[] args){
        if(args.Length!=3||args[0]!="--launch-profile"||!Desktop.Valid(args[1])||!Desktop.Valid(args[2]))return 2;
        try{
            var family=new StringBuilder(512);int n=family.Capacity;
            if(GetCurrentPackageFamilyName(ref n,family)!=0||family.ToString()!=Family)return 3;
            using(var ready=EventWaitHandle.OpenExisting(EventName(args[2]))){
                var home=LocalProfiles.Resolve(args[1]);
                var exe=WindowsHost.RegisteredExe();
                if(new WindowsHost().Running())return 4;
                var index=SharedHistory.IndexRoot(home,LocalProfiles.Default);
                string marker=LocalProfiles.Marker(home);
                if(File.Exists(marker)){
                    if((File.GetAttributes(marker)&FileAttributes.ReparsePoint)!=0)return 5;
                    File.Delete(marker);
                }
                using(var f=new FileStream(marker,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var app=Process.Start(Info(exe,home,index))){
                    var b=Encoding.ASCII.GetBytes(app.Id+" "+app.StartTime.ToUniversalTime().Ticks);
                    f.Write(b,0,b.Length);f.Flush(true);
                }
                ready.Set();
                return 0;
            }
        }catch{return 6;}
    }
    internal static void Start(string home){
        LocalProfiles.Validate(home);
        var nonce=Guid.NewGuid().ToString("N");
        var id=Path.GetFileName(home);
        var ps=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe");
        const string command="$ErrorActionPreference='Stop'; Import-Module Appx; Invoke-CommandInDesktopPackage -PackageFamilyName '"+Family+"' -AppId 'App' -PreventBreakaway -Command $env:QD_EXE -Args $env:QD_ARGS";
        var si=new ProcessStartInfo(ps,"-NoLogo -NoProfile -NonInteractive -WindowStyle Hidden -Command \""+command+"\""){
            UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Environment.SystemDirectory};
        si.EnvironmentVariables["QD_EXE"]=Assembly.GetExecutingAssembly().Location;
        si.EnvironmentVariables["QD_ARGS"]="--launch-profile "+id+" "+nonce;
        using(var launched=new EventWaitHandle(false,EventResetMode.AutoReset,EventName(nonce)))
        using(var p=Process.Start(si)){
            if(!launched.WaitOne(18000))throw new Problem("未收到 Windows 应用启动确认。请核对任务栏。如需恢复默认配置，请完全退出 Codex 后从 Windows 开始菜单打开。");
        }
        var stamp=File.ReadAllText(LocalProfiles.Marker(home));
        var clock=Stopwatch.StartNew();bool triedShow=false;
        while(clock.ElapsedMilliseconds<20000){
            Thread.Sleep(360);
            using(var target=Desktop.Existing(id,stamp)){
                if(target==null)break;
                if(target.MainWindowHandle!=IntPtr.Zero&&!target.WaitForExit(700))return;
                if(!triedShow&&clock.ElapsedMilliseconds>=4000&&!target.HasExited){
                    triedShow=true;
                    if(new WindowsHost().OwnsWindow(home)&&DesktopQuit.Reveal(target)&&!target.WaitForExit(700))return;
                }
            }
        }
        throw new Problem("客户端已收到启动请求，但未确认窗口就绪。请先检查任务栏，未再次启动。");
    }
}
}
