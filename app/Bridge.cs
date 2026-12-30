using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Map = System.Collections.Generic.Dictionary<string,object>;

namespace QuotaDesk {
internal static class Official {
    [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)]
    struct FileInfoW { public uint size; public string path; public IntPtr handle, known; }
    [StructLayout(LayoutKind.Sequential)]
    struct TrustData {
        public uint size; public IntPtr policy,client; public uint ui,revoke,choice; public IntPtr file;
        public uint action; public IntPtr state,url; public uint flags,context; public IntPtr signature;
    }
    [DllImport("wintrust.dll",ExactSpelling=true)]
    static extern int WinVerifyTrust(IntPtr hwnd,ref Guid action,ref TrustData data);
    internal static bool Verify(string path) {
        var f=new FileInfoW{size=(uint)Marshal.SizeOf(typeof(FileInfoW)),path=path};
        var d=new TrustData{size=(uint)Marshal.SizeOf(typeof(TrustData)),ui=2,choice=1,flags=0x1000};
        Guid id=new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
        d.file=Marshal.AllocHGlobal((int)f.size);
        Marshal.StructureToPtr(f,d.file,false);
        try {
            if(WinVerifyTrust(new IntPtr(-1),ref id,ref d)!=0) return false;
            using(var cert=new X509Certificate2(X509Certificate.CreateFromSignedFile(path)))
                return cert.GetNameInfo(X509NameType.SimpleName,false)=="OpenAI OpCo, LLC";
        } finally { Marshal.DestroyStructure(d.file,typeof(FileInfoW)); Marshal.FreeHGlobal(d.file); }
    }
    public static string Find() {
        var candidates=new List<string>();
        string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OpenAI","Codex","bin");
        if(Directory.Exists(root)) candidates.AddRange(Directory.GetDirectories(root)
          .Select(p=>Path.Combine(p,"codex.exe")).Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc));
        foreach(string folder in (Environment.GetEnvironmentVariable("PATH")??"").Split(';')) {
            string p=folder.Trim().Trim('"');
            if(p.Length>=3 && p[1]==':' && p[2]=='\\') candidates.Add(Path.Combine(p,"codex.exe"));
        }
        foreach(var path in candidates.Distinct()) {
            try { if(File.Exists(path)&&Verify(path)) return path; } catch(Exception) { }
        }
        throw new Problem("找不到签名有效的 OpenAI Codex CLI，请更新官方客户端并重新打开。");
    }
}
internal class Problem:Exception { public Problem(string text):base(text){} }
internal static class Json {
    internal static object Val(Map m,string key) {object val; return m!=null&&m.TryGetValue(key,out val)?val:null;}
    internal static Map Obj(Map m,string key) {return Val(m,key) as Map;}
    internal static string Str(Map m,string key) {return Convert.ToString(Val(m,key),CultureInfo.InvariantCulture)??"";}
    internal static Map Parse(string text){return new JavaScriptSerializer().Deserialize<Map>(text);}
}
internal enum HomeMode { Quota, Existing, History }
internal sealed class Bridge:IDisposable {
    readonly Process proc=new Process();
    readonly CancellationToken stop;
    bool timedOut;
#if QA
    internal static int TestTimeoutMs;
#endif
    readonly JavaScriptSerializer serializer=new JavaScriptSerializer();
    int serial;
    volatile Diagnosis refreshHint;
    // 只传递错误类别，不记录原始诊断信息。
    void InspectRefresh(object sender,DataReceivedEventArgs args) {
        var hint=Diagnosis.RefreshHint(args.Data,true);
        if(hint!=null)refreshHint=hint;
    }
    internal Map ReadIdentity(int seconds){
        var response=Call("account/read",new{refreshToken=false},seconds);
        Diagnosis.Identity(response,refreshHint);
        return response;
    }
    const string Config="cli_auth_credentials_store = \"keyring\"\ncheck_for_update_on_startup = false\n[analytics]\nenabled = false\n[feedback]\nenabled = false\n";
    internal static ProcessStartInfo LaunchInfo(string exe,string home,HomeMode mode=HomeMode.Quota){
        if((File.GetAttributes(home)&FileAttributes.ReparsePoint)!=0) throw new Problem("账号目录不可用。");
        string config=Path.Combine(home,"config.toml");
        if(File.Exists(config) && (File.GetAttributes(config)&FileAttributes.ReparsePoint)!=0)
            throw new Problem("独立配置路径异常，已停止读取。");
        if(!File.Exists(config)){
            if(mode!=HomeMode.Quota)throw new Problem("未找到原登录配置。");
            File.WriteAllText(config,Config,new UTF8Encoding(false));
        }
        if(File.Exists(Path.Combine(home,"auth.json"))) throw new Problem("发现明文登录文件，已停止读取。");
        string store=mode!=HomeMode.Quota?"":"-c cli_auth_credentials_store=keyring ";
        string opts=store+"-c analytics.enabled=false -c feedback.enabled=false -c check_for_update_on_startup=false";
        var si=new ProcessStartInfo(exe,"app-server --listen stdio:// "+opts){
            UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=home,
            RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
            StandardOutputEncoding=new UTF8Encoding(false),StandardErrorEncoding=new UTF8Encoding(false)};
        foreach(string key in si.EnvironmentVariables.Keys.Cast<string>().ToArray())
            if(new[]{"CODEX_","OPENAI_","CHATGPT_","QD_","ELECTRON_","NODE_OPTIONS","OTEL_","RUST_LOG","SENTRY_","MCP_"}.Any(x=>key.StartsWith(x,StringComparison.OrdinalIgnoreCase)))
                si.EnvironmentVariables.Remove(key);
        si.EnvironmentVariables["CODEX_HOME"]=home;
        if(mode!=HomeMode.History){
            // app-server 即使只查身份，也可能初始化自己的数据库。绝不让后台检查打开桌面索引。
            var cache=Path.Combine(home,"quotadesk-cli");
            Directory.CreateDirectory(cache);
            if((File.GetAttributes(cache)&FileAttributes.ReparsePoint)!=0)
                throw new Problem("额度查询的临时目录不可用。");
            si.EnvironmentVariables["CODEX_SQLITE_HOME"]=cache;
        }
        return si;
    }
    public Bridge(string exe,string home,CancellationToken token,HomeMode mode=HomeMode.Quota,string indexRoot=null,bool experimental=false){
        stop=token; stop.ThrowIfCancellationRequested();
        proc.StartInfo=LaunchInfo(exe,home,mode);
        if(mode==HomeMode.History){
            if(String.IsNullOrEmpty(indexRoot))throw new Problem("未找到共享索引。");
            proc.StartInfo.EnvironmentVariables["CODEX_SQLITE_HOME"]=indexRoot;
        }
        try {
            proc.ErrorDataReceived+=InspectRefresh;
            proc.Start(); proc.BeginErrorReadLine();
            var clientInfo=new{name="quota_desk",version=typeof(Bridge).Assembly.GetName().Version.ToString(3),title="Quota Desk"};
            object init=experimental?(object)new{clientInfo,capabilities=new{experimentalApi=true}}:new{clientInfo};
            Map info=Call("initialize",init,18);
            string actual=Json.Str(info,"codexHome");
            if(actual.StartsWith(@"\\?\")) actual=actual.Substring(4);
            if(!String.Equals(home,actual,StringComparison.OrdinalIgnoreCase))
                throw new Problem("CLI 未确认账号隔离目录，请更新 Codex。");
            Send(new{method="initialized"});
        }catch{ Dispose(); throw; }
    }
    void Send(object message) {
        var data=Encoding.UTF8.GetBytes(serializer.Serialize(message)+"\n");
        proc.StandardInput.BaseStream.Write(data,0,data.Length);proc.StandardInput.BaseStream.Flush();
    }
    Map Next(Stopwatch clock,int milliseconds,string stage) {
        stop.ThrowIfCancellationRequested();
#if QA
        if(TestTimeoutMs>0)milliseconds=TestTimeoutMs;
#endif
        if(clock.ElapsedMilliseconds>=milliseconds){timedOut=true;throw Diagnosis.Timeout(stage);}
        var line=proc.StandardOutput.ReadLineAsync();
        while(!line.Wait(100,stop))if(clock.ElapsedMilliseconds>=milliseconds){
            timedOut=true;throw Diagnosis.Timeout(stage);
        }
        if(line.Result==null) throw new Problem("Codex CLI 提前退出，请检查版本和本机登录。");
        return Json.Parse(line.Result);
    }
    public Map Call(string name,object args,int seconds) {
        stop.ThrowIfCancellationRequested();
        int n=++serial; Send(new{method=name,id=n,@params=args});
        var clock=Stopwatch.StartNew();
        for(;;) {
            var msg=Next(clock,seconds*1000,name);
            if(msg.ContainsKey("method")||Json.Str(msg,"id")!=n.ToString())continue;
            var error=Json.Obj(msg,"error");
            if(error!=null) {
                if(name=="account/rateLimits/read"||name=="account/read"){
                    var result=Diagnosis.Analyze(error,refreshHint);
                    if(result.TimedOut)throw Diagnosis.Timeout(name,result.Evidence);
                    throw result;
                }
                if(name=="account/login/start")throw new Problem("登录未启动，请先关闭其他登录窗口。");
                throw new Problem("Codex 操作失败，请检查授权和密钥环。");
            }
            return Json.Obj(msg,"result")??new Map();
        }
    }
    public void Login(Action<Uri> open) {
        var response=Call("account/login/start",new{type="chatgpt"},30);
        var id=Json.Str(response,"loginId"); Uri url;
        if(id=="" || !Uri.TryCreate(Json.Str(response,"authUrl"),UriKind.Absolute,out url)
            ||url.Scheme!="https"||url.Host!="auth.openai.com"||!url.IsDefaultPort||url.UserInfo!="")
            throw new Problem("授权地址未通过 OpenAI 域名检查。");
        try {
            open(url);
            var clock=Stopwatch.StartNew();
            for(;;){
                var msg=Next(clock,300000,"account/login/completed"); var arg=Json.Obj(msg,"params");
                if(Json.Str(msg,"method")!="account/login/completed" || Json.Str(arg,"loginId")!=id) continue;
                if(!object.Equals(Json.Val(arg,"success"),true)){
                    throw new Problem("本次网页授权未完成。请查看官网提示，无法据此判断原账号状态。");
                }
                return;
            }
        } catch {
            try { Send(new{method="account/login/cancel",id=++serial,@params=new{loginId=id}}); }catch{}
            throw;
        }
    }
    public void Dispose() {
        // 只回收这次查询自己创建的子进程，取消和超时不等待远端响应。
        try{ proc.StandardInput.Close(); if(!proc.WaitForExit(timedOut||stop.IsCancellationRequested?120:1100)) proc.Kill(); }catch{try{proc.Kill();}catch{}}
        proc.Dispose();
    }
}
}
