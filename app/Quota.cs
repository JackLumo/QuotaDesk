using System;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Text;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using Map = System.Collections.Generic.Dictionary<string,object>;

namespace QuotaDesk {
internal sealed class Meter {
    public int Minutes;
    public double Left;
    public DateTime? Reset;
    public string Period {
        get {return Minutes==0?"周期未注明":Minutes%1440==0?Minutes/1440+" 天":Minutes%60==0?Minutes/60+" 小时":Minutes+" 分钟";}
    }
    public static Meter Parse(Map data) {
        double used; int minutes; long end;
        if(!double.TryParse(Json.Str(data,"usedPercent"),NumberStyles.Float,CultureInfo.InvariantCulture,out used)
          ||double.IsNaN(used)||double.IsInfinity(used)||used<0) return null;
        int.TryParse(Json.Str(data,"windowDurationMins"),out minutes);
        var m=new Meter{Left=Math.Max(0,100-used),Minutes=Math.Max(0,minutes)};
        if(long.TryParse(Json.Str(data,"resetsAt"),out end)&&end>0&&end<253402210000)
            m.Reset=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(end).ToLocalTime();
        return m;
    }
}
internal sealed class Entry {
    public string Home,Email="",Plan="",Workspace="",Credits="—",Error="";
    public int Index;
    public bool Restricted,Busy,NeedsLogin,Authorized,Cached,Unqueried,LegacyCache,BillingPending;
    public string UserId="",AccountId="",Finding="",Evidence="",RefreshWarning="";
    internal bool Stale {get{return !String.IsNullOrEmpty(RefreshWarning);}}
    public bool RoutingBound;
    public UsageWindow[] Windows;
    public bool AccountClosed;
    public ResetInfo Cards;
    public Subscription Billing;
    public bool HasCards {get{return Cards!=null&&Cards.Count>0;}}
    public void Apply(Diagnosis d){
        Error=d.Message;Finding=d.Label;Evidence=d.Evidence;
        NeedsLogin=d.RequiresLogin;AccountClosed=d.AccountClosed;Restricted=d.Label=="用量受限";
        if(NeedsLogin||AccountClosed)Authorized=false;
        Unqueried=Cached=false;
        Short=Long=null;Cards=null;Billing=null;Credits="—";UsageAllowed=null;Checked=null;
        Attempted=DateTime.Now;
    }
    public bool? UsageAllowed;
    public DateTime? Attempted;
    internal DateTime LiveUtc;
    internal Entry UsageCopy(){return (Entry)MemberwiseClone();}
    public DateTime? LocalUsageTime {
        get{return LiveUtc==DateTime.MinValue?(DateTime?)null:LiveUtc;}
        set{LiveUtc=value.HasValue?value.Value.ToUniversalTime():DateTime.MinValue;}
    }
    public string Health {
        get {
            if(Busy)return "正在检查";
            if(Finding!="")return Finding;
            if(NeedsLogin)return "需登录";
            if(Unqueried)return "待刷新";
            if(Error!=""||!Authorized||!Checked.HasValue)return "暂未确认";
            if(Restricted)return "用量受限";
            if(UsageAllowed==true)return "普通用量可用";
            return Short!=null||Long!=null?"额度可查":"未返回额度";
        }
    }
    public bool CanOpen {get{return (Authorized||Unqueried)&&!NeedsLogin&&!AccountClosed&&!Busy;}}
    // 旧版刷新超时时可能只剩邮箱。允许选择已知本机配置，但不把缓存标记成登录成功。
    internal bool CanSwitchLocally {
        get{return !NeedsLogin&&!AccountClosed&&!String.IsNullOrWhiteSpace(Home)&&
            (!String.IsNullOrWhiteSpace(Email)||!String.IsNullOrWhiteSpace(UserId));}
    }
    public bool SameIdentity(Map response) {
        var a=Diagnosis.Identity(response);
        if(UserId!=""&&Json.Str(response,"userId")!=UserId)return false;
        string account=WorkspaceId(response);
        if(!String.IsNullOrEmpty(AccountId)&&(RoutingBound||account!="")&&
           !String.Equals(account,AccountId,StringComparison.OrdinalIgnoreCase))return false;
        return (UserId!=""||Email!="")&&Json.Str(a,"email")==Email&&Json.Str(a,"workspaceName")==Workspace;
    }
    internal static string WorkspaceId(Map response){
        return Json.Str(Json.Obj(response,"workspaceRouting"),"chatgptAccountId");
    }
    public Meter Short,Long;
    public DateTime? Checked;
    public int State {
        get {
            if(Stale||Error!=""||Restricted||(Short==null&&Long==null))return 3;
            if((Short!=null&&Short.Left<=20)||(Long!=null&&Long.Left<=20))return 2;
            return 1;
        }
    }
    public string Title(bool mask) {
        if(Email=="")return "账号 "+Index.ToString("00");
        int at=Email.LastIndexOf('@');
        return mask?"#"+Index.ToString("00")+"   "+Email.Substring(0,1)+"•••"+(at>0?Email.Substring(at):""):Email;
    }
    public Entry Fresh(){ return new Entry{Index=Index,Home=Home,Email=Email,Plan=Plan,Workspace=Workspace}; }
    public string Explanation {
        get {
            if(Busy)return "正在查询。";
            if(Stale)return RefreshWarning;
            if(Error!="")return Error;
            if(Unqueried)return "尚未查询额度，请手动刷新。";
            if(Restricted)return "服务端报告用量限制，请核对额度、重置时间和工作区设置。";
            if(UsageAllowed==true)return "查询时服务端明确允许使用普通额度。单个功能仍可能有限制。";
            if(Short==null&&Long==null)return "未收到可用的额度窗口，无法据此判断账号状态。";
            return "成功读取额度。平台未明确说明能否发起新任务。";
        }
    }
    public string Basis {
        get {
            if(Evidence!="")return Evidence;
            if(Unqueried)return "尚未请求额度";
            if(UsageAllowed.HasValue)return "ordinaryUsageAllowed = "+(UsageAllowed.Value?"true":"false");
            if(Checked.HasValue)return "account/rateLimits/read";
            return "没有详细原因码";
        }
    }
    public void Read(Map data){
        var main=Json.Obj(data,"rateLimits");
        if(main==null)throw new Diagnosis("未返回额度","缺少 rateLimits","未收到额度数据，请稍后手动刷新。");
        string account=Json.Str(data,"accountId");
        if(account!=""){
            if(!String.IsNullOrEmpty(AccountId)&&!String.Equals(account,AccountId,StringComparison.OrdinalIgnoreCase)){
                Authorized=false;
                throw new Problem("额度与登录工作区不一致，请重新核对账号。");
            }
            AccountId=account;
        }
        Cards=ResetInfo.Read(Json.Obj(data,"rateLimitResetCredits"));
        UsageAllowed=Json.Val(data,"ordinaryUsageAllowed") as bool?;
        bool spend=object.Equals(Json.Val(main,"spendControlReached"),true);
        Restricted=UsageAllowed==false||Json.Val(main,"rateLimitReachedType")!=null||spend;
        if(spend)Evidence="spendControlReached = true";
        else if(Json.Val(main,"rateLimitReachedType")!=null)Evidence="rateLimitReachedType 已返回限制";
        var credit=Json.Obj(main,"credits");
        if(object.Equals(Json.Val(credit,"unlimited"),true)) Credits="不限";
        else if(Json.Str(credit,"balance")!="") Credits=Json.Str(credit,"balance");
        var livePlan=Json.Str(main,"planType").ToUpperInvariant();
        if(livePlan!=""&&livePlan!="UNKNOWN")Plan=livePlan;
        Short=Meter.Parse(Json.Obj(main,"primary"));Long=Meter.Parse(Json.Obj(main,"secondary"));
        if(Short!=null&&Long!=null&&Short.Minutes>Long.Minutes&&Long.Minutes>0){
            var x=Short;Short=Long;Long=x;
        }
        if(Long==null&&Short!=null&&Short.Minutes>=10080){Long=Short;Short=null;}
        if(Short==null&&Long!=null&&Long.Minutes>0&&Long.Minutes<=300){Short=Long;Long=null;}
        Checked=DateTime.Now;
    }
#if QA
    internal static Func<Bridge,Map,CancellationToken,Task<Subscription>> Lookup=Subscription.ReadAsync;
#else
    static readonly Func<Bridge,Map,CancellationToken,Task<Subscription>> Lookup=Subscription.ReadAsync;
#endif
    static Entry OnTimeout(Entry original,Entry attempt,Diagnosis failure,bool login,bool same){
        // 只沿用同一配置最后一次确认的数据，授权中的账号及已变更身份绝不继承旧值。
        if(!login&&same&&original.Authorized&&!original.NeedsLogin&&!original.AccountClosed&&
           original.Error==""&&original.Checked.HasValue&&(original.Short!=null||original.Long!=null)){
            var last=original.UsageCopy();
            last.Busy=false;last.BillingPending=false;last.Cached=true;last.Attempted=DateTime.Now;
            last.Finding=failure.Label;last.Evidence=failure.Evidence;
            last.RefreshWarning=failure.Message+" 显示上次记录，非最新联网结果。";
            return last;
        }
        attempt.Apply(failure);
        if(!login&&same&&String.IsNullOrEmpty(attempt.UserId)&&!attempt.Authorized){
            attempt.UserId=original.UserId;attempt.AccountId=original.AccountId;attempt.RoutingBound=original.RoutingBound;
            attempt.Authorized=original.Authorized;
            attempt.NeedsLogin=original.NeedsLogin;attempt.AccountClosed=original.AccountClosed;
        }
        return attempt;
    }
    public static Entry Query(Entry original,string exe,bool login,Action<Uri> open,CancellationToken token,Action<Entry> publish=null,Action<Task<Subscription>> defer=null,bool basic=false) {
        bool same=true;
        for(int n=0;;n++){
            Entry result=same?original.Fresh():new Entry{Home=original.Home,Index=original.Index};
            try{
                return ReadOnce(original,result,exe,login,open,token,publish,defer,basic||n>0,ref same);
            }catch(Diagnosis p){
                // 一次新的只读查询，绝不重放登录、退出或被明确拒绝的请求。
                if(p.TimedOut&&n==0&&!login&&!token.IsCancellationRequested){
                    if(!token.WaitHandle.WaitOne(250))continue;
                }
                if(token.IsCancellationRequested){result.Error="已取消，可重新刷新。";return result;}
                if(p.TimedOut)return OnTimeout(original,result,p,login,same);
                result.Apply(p);return result;
            }
        }
    }
    static Entry ReadOnce(Entry original,Entry e,string exe,bool login,Action<Uri> open,CancellationToken token,
        Action<Entry> publish,Action<Task<Subscription>> defer,bool basic,ref bool same) {
        Task<Subscription> billing=null;
        try {
            using(var c=new Bridge(exe,e.Home,token)){
                if(login)c.Login(open);
                var response=c.ReadIdentity(25);
                var a=Json.Obj(response,"account");
                e.UserId=Json.Str(response,"userId");
                e.AccountId=WorkspaceId(response);e.RoutingBound=e.AccountId!="";
                e.Email=Json.Str(a,"email");e.Plan=Json.Str(a,"planType").ToUpperInvariant();e.Workspace=Json.Str(a,"workspaceName");
                e.Authorized=e.Email!=""||e.UserId!="";
                same=same&&e.UserId!=""&&e.UserId==original.UserId&&e.Email==original.Email&&e.Workspace==original.Workspace&&
                    (!original.RoutingBound||String.Equals(original.AccountId,e.AccountId,StringComparison.OrdinalIgnoreCase))&&
                    (e.AccountId==""||original.AccountId==""||String.Equals(original.AccountId,e.AccountId,StringComparison.OrdinalIgnoreCase));
                if(!e.Authorized)throw new Problem("无法核对账号身份，请检查 Codex 版本。");
                token.ThrowIfCancellationRequested();
                var usage=c.Call("account/rateLimits/read",new{excludeResetCreditDetails=basic},basic?24:18);
                e.Read(usage);
                if(e.Cards!=null&&e.Cards.Count>0&&basic)e.Cards.SummaryOnly=true;
                e.Windows=UsageWindow.Remember(original,e);
                e.Attempted=e.Checked;
                if(publish!=null&&!token.IsCancellationRequested){
                    var early=(Entry)e.MemberwiseClone();
                    early.BillingPending=e.Plan=="PLUS";
                    if(early.BillingPending&&original.UserId!=""&&original.UserId==e.UserId&&original.Email==e.Email&&original.Workspace==e.Workspace&&original.AccountId==e.AccountId)
                        early.Billing=original.Billing;
                    publish(early);
                }
                if(e.Plan=="PLUS"&&!token.IsCancellationRequested)billing=Lookup(c,usage,token);
            }
            if(billing!=null){
                if(defer!=null)defer(billing);
                else e.Billing=billing.GetAwaiter().GetResult();
            }
        }catch(OperationCanceledException){e.Error="已取消，可重新刷新。";}
        catch(Diagnosis){throw;}
        catch(Problem p){e.Error=p.Message;}
        catch(Exception){e.Error="读取失败，请核对 Codex 版本和配置。已有账号可直接切换。";}
        if(!e.Attempted.HasValue)e.Attempted=DateTime.Now;
        return e;
    }
}
internal static class Snapshot {
    static readonly object Gate=new object();
    static string FileName(string dir){return Path.Combine(dir,"quota-view-v13.dat");}
    static byte[] Salt(string dir){return Encoding.UTF8.GetBytes("QuotaDesk/1/"+Path.GetFileName(dir));}
    internal static bool Save(Entry row,CancellationToken stop=default(CancellationToken)){
        lock(Gate)return !stop.IsCancellationRequested&&Write(row);
    }
    internal static bool SaveUsage(Entry row){
        if(row==null||!row.Checked.HasValue||!row.Authorized||row.Error!=""||row.LiveUtc==DateTime.MinValue)return false;
        lock(Gate){
            var saved=Load(row.Home,row.Index);
            if(!saved.Authorized||!saved.Checked.HasValue||saved.Error!=""||saved.UserId!=row.UserId||
               saved.Email!=row.Email||saved.Workspace!=row.Workspace||saved.AccountId!=row.AccountId||saved.Plan!=row.Plan||
               Math.Abs((saved.Checked.Value.ToUniversalTime()-row.Checked.Value.ToUniversalTime()).TotalMilliseconds)>=1||
               saved.LiveUtc>=row.LiveUtc)return false;
            saved.Windows=UsageWindow.Remember(row,saved);
            saved.Short=row.Short;saved.Long=row.Long;saved.LiveUtc=row.LiveUtc;
            return Write(saved);
        }
    }
    static bool Write(Entry row){
        string temp=null;
        try {
            if(Profiles.Retired(row.Home))return false;
            string path=FileName(row.Home);
            if((File.GetAttributes(row.Home)&FileAttributes.ReparsePoint)!=0)return false;
            if(File.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return false;
            var view=new{Format=13,row.Email,row.Workspace,row.Plan,row.UserId,row.AccountId,row.RoutingBound,row.Credits,row.Short,row.Long,row.Windows,row.LocalUsageTime,
                row.Restricted,row.UsageAllowed,row.Checked,row.Attempted,row.NeedsLogin,row.Unqueried,row.Authorized,row.Error,row.AccountClosed,row.Finding,row.Evidence,row.RefreshWarning,row.Cards,row.Billing};
            var bytes=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(view));
            byte[] encrypted=ProtectedData.Protect(bytes,Salt(row.Home),DataProtectionScope.CurrentUser);
            string candidate=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            using(var stream=new FileStream(candidate,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                temp=candidate;
                stream.Write(encrypted,0,encrypted.Length);
                stream.Flush(true);
            }
            if(File.Exists(path))File.Replace(candidate,path,null);else File.Move(candidate,path);
            return true;
        }catch{return false;}
        finally{if(temp!=null)try{File.Delete(temp);}catch{}}
    }
    internal static bool Clear(string home){
        lock(Gate){
            bool clean=true;
            foreach(string path in new[]{FileName(home),Path.Combine(home,"quota-view.dat")}){
                try{
                    if(!File.Exists(path))continue;
                    if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0){clean=false;continue;}
                    File.Delete(path);
                }catch{clean=false;}
            }
            return clean;
        }
    }
    internal static Entry Load(string dir,int index){
        var empty=new Entry{Home=dir,Index=index,Unqueried=true};
        try{
            var file=new FileInfo(FileName(dir));
            var old=new FileInfo(Path.Combine(dir,"quota-view.dat"));
            if(old.Exists && (!file.Exists || old.LastWriteTimeUtc>file.LastWriteTimeUtc))file=old;
            if(!file.Exists||file.Length>65536||(file.Attributes&FileAttributes.ReparsePoint)!=0)return empty;
            byte[] bytes=ProtectedData.Unprotect(File.ReadAllBytes(file.FullName),Salt(dir),DataProtectionScope.CurrentUser);
            var json=Encoding.UTF8.GetString(bytes);
            var row=new JavaScriptSerializer().Deserialize<Entry>(json);
            row.LegacyCache=file==old&&!Json.Parse(json).ContainsKey("Cards");
            row.Home=dir;row.Index=index;row.Cached=row.Attempted.HasValue||row.Checked.HasValue;
            if(row.LegacyCache&&row.Finding==""&&(row.NeedsLogin||row.Error!="")){
                row.NeedsLogin=false;row.AccountClosed=false;row.Cached=true;
                row.Error="旧记录没有可核实的错误码，请手动刷新获取新的判断。";
                row.Finding="待复查";row.Evidence="上次查询未记录具体原因";
            }
            if(row.Attempted.HasValue)row.Attempted=row.Attempted.Value.ToLocalTime();
            if(row.Checked.HasValue)row.Checked=row.Checked.Value.ToLocalTime();
            if(!row.Checked.HasValue||row.LiveUtc<=row.Checked.Value.ToUniversalTime()||row.LiveUtc>DateTime.UtcNow.AddSeconds(5))
                row.LiveUtc=DateTime.MinValue;
            foreach(var m in new[]{row.Short,row.Long})if(m!=null&&m.Reset.HasValue)m.Reset=m.Reset.Value.ToLocalTime();
            return row;
        }catch{return empty;}
    }
}
internal static class Profiles {
    static string Root {get{return LocalProfiles.Folder;}}
    const string RetiredFlag="quotadesk-removed.flag";
    internal static bool Retired(string home){return File.Exists(Path.Combine(home,RetiredFlag));}
    // 保留目录、原始路径和所有联接。即使 CLI 离线，移除标记也能独立持久化。
    internal static void Retire(string home){
        var path=Path.Combine(home,RetiredFlag);
        if(File.Exists(path)){
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new Problem("移除标记路径异常。");
            return;
        }
        using(var flag=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))flag.Flush(true);
    }
    static void CheckOwner(Entry e){
        if(e==null||String.IsNullOrEmpty(e.Home)||!Desktop.Valid(Path.GetFileName(e.Home))||
           !String.Equals(e.Home,Path.Combine(Root,Path.GetFileName(e.Home)),StringComparison.OrdinalIgnoreCase))
            throw new Problem("无法确认此配置属于额度管家。");
        for(var d=new DirectoryInfo(e.Home);d!=null;d=d.Parent)
            if(!d.Exists||(d.Attributes&FileAttributes.ReparsePoint)!=0)
                throw new Problem("账号目录不存在或已重定向，未执行移除。");
    }
    internal static bool Forget(Entry e){
        CheckOwner(e);
        Retire(e.Home);
        return Snapshot.Clear(e.Home);
    }
    public static List<Entry> Load(){
        var rows=new List<Entry>();
        if(!Directory.Exists(Root)) return rows;
        foreach(var dir in Directory.GetDirectories(Root).OrderBy(Directory.GetCreationTimeUtc)) {
            Guid guid;
            if(!Guid.TryParseExact(Path.GetFileName(dir),"N",out guid)||(File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0||Retired(dir))continue;
            rows.Add(Snapshot.Load(dir,rows.Count+1));
        }
        return rows;
    }
    public static Entry Add(int index) {
        var d=Path.Combine(Root,Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(d);
        return new Entry{Home=d,Index=index};
    }
    public static bool Remove(Entry e,string cli,CancellationToken stop){
        stop.ThrowIfCancellationRequested();
        CheckOwner(e);
        if(Retired(e.Home))throw new Problem("此账号已经移除。");
        if(Desktop.Running(e.Home)||LocalProfiles.Active(e.Home))throw new Problem("当前窗口仍在使用此登录。可先切换账号，或选择「仅从列表移除」。");
        using(var c=new Bridge(cli,e.Home,stop)){
            var response=c.Call("account/read",new{refreshToken=false},20);
            var a=Json.Obj(response,"account");
            if(response==null||!response.ContainsKey("account")||(Json.Val(response,"account")!=null&&(a==null||!e.SameIdentity(response))))
                throw new Problem("当前登录与选中行不一致，请先刷新并核对账号。");
            stop.ThrowIfCancellationRequested();
            if(Desktop.Running(e.Home)||LocalProfiles.Active(e.Home))throw new Problem("该账号已重新启动，请先退出桌面客户端。");
            if(a!=null)c.Call("account/logout",new{},25);
        }
        return Forget(e);
    }
}
}
