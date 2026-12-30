using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Map = System.Collections.Generic.Dictionary<string,object>;

namespace QuotaDesk {
internal sealed class Diagnosis : Problem {
    internal readonly string Label, Evidence;
    internal readonly bool RequiresLogin, AccountClosed;
    internal Diagnosis(string label, string evidence, string advice, bool login=false, bool closed=false)
        :base(advice) {
        Label=label; Evidence=evidence; RequiresLogin=login; AccountClosed=closed;
    }
    internal static Diagnosis Missing(){
        return new Diagnosis("需登录","account = null","这个配置没有可用的登录会话。请登录，客户端未说明具体原因。",true);
    }
    internal static Diagnosis BadResponse(){
        return new Diagnosis("返回异常","未收到完整账号信息","无法核实登录状态，请检查 Codex 版本并重试。");
    }
    internal bool TimedOut {get;private set;}
    internal static Diagnosis Timeout(string stage,string detail=""){
        string label="请求超时",note="本次请求未及时返回。";
        switch(stage){
            case "initialize":label="启动超时";note="本机 Codex CLI 启动超时。请检查客户端版本和系统负载。";break;
            case "config/read":
            case "account/read":label="登录读取超时";note="读取本机登录超时。未确认登录失效。";break;
            case "account/rateLimits/read":label="额度超时";note="额度服务未及时返回。";break;
            case "account/login/start":
            case "account/login/completed":label="授权超时";note="未在时限内收到网页登录确认。请核对授权结果。";break;
            case "account/logout":label="退出超时";note="未在时限内收到退出确认。";break;
        }
        if(stage=="initialize"||stage=="account/read"||stage=="account/rateLimits/read")
            note+=" 已有账号仍可直接切换。";
        return new Diagnosis(label,stage+(detail==""?"":" · "+detail),note){TimedOut=true};
    }
    internal static Diagnosis Unsupported(){
        return new Diagnosis("登录类型不符","非 ChatGPT 登录","该配置没有使用 ChatGPT 授权，请在官网选择正确的登录方式。",true);
    }
    // 仅明确的 null 表示缺少账号。
    internal static Map Identity(Map response,Diagnosis refreshHint=null) {
        if(response==null||!response.ContainsKey("account"))throw BadResponse();
        if(response["account"]==null) {
            if(refreshHint!=null)throw new Diagnosis("需登录",refreshHint.Evidence+"  ·  account = null",refreshHint.Message,true);
            if(object.Equals(Json.Val(response,"requiresOpenaiAuth"),false))throw Unsupported();
            throw Missing();
        }
        var account=response["account"] as Map;
        if(account==null||Json.Str(account,"type")=="")throw BadResponse();
        if(Json.Str(account,"type")!="chatgpt")throw Unsupported();
        return account;
    }
    static Diagnosis ByCode(string code,int http){
        code=(code??"").Trim().ToLowerInvariant();
        string why=http==0?code:"HTTP "+http+"  ·  "+code;
        switch(code){
            case "account_deactivated":
                return new Diagnosis("账号已停用",why,"服务端明确报告账号停用。请查看 OpenAI 通知，确认原因及申诉方式。",false,true);
            case "account_suspended":
                return new Diagnosis("账号已暂停",why,"服务端明确报告账号暂停。恢复条件和时长以 OpenAI 通知为准。",false,true);
            case "account_deleted":
                return new Diagnosis("账号已删除",why,"服务端明确报告账号已删除。若与你的操作不符，请联系官方支持。",false,true);
            case "workspace_deactivated": case "deactivated_workspace":
            case "organization_deactivated": case "org_deactivated":
                return new Diagnosis("工作区停用",why,"当前工作区或组织已停用。请联系管理员，个人账号状态需另行确认。");
            case "refresh_token_expired":
                return new Diagnosis("需登录",why,"登录续期凭据已过期。请在 OpenAI 网页重新授权。",true);
            case "refresh_token_invalidated": case "refresh_token_revoked":
                return new Diagnosis("需登录",why,"服务端已撤销登录续期凭据。请在官网重新授权。",true);
            case "refresh_token_reused":
                return new Diagnosis("续期冲突",why,"这份续期凭据已使用过。先刷新核对，仍失败再重新授权。");
            case "app_session_terminated": case "account_session_expired": case "session_expired":
                return new Diagnosis("需登录",why,"登录会话已结束。请在官网重新授权。",true);
            case "token_invalidated": case "token_revoked": case "account_auth_invalidated":
                return new Diagnosis("需登录",why,"当前授权已失效。请重新登录，这个错误不代表账号被停用。",true);
            case "invalid_grant": case "invalid_refresh_token":
                return new Diagnosis("需登录",why,"平台未接受当前授权。请在官网重新登录。",true);
            case "token_expired": case "access_token_expired":
                return new Diagnosis("访问已过期",why,"访问凭据已过期。请先刷新，仍失败再重新授权。");
            case "usage_limit_reached": case "quota_exceeded": case "insufficient_quota":
                return new Diagnosis("用量受限",why,"已达到用量限制，请核对额度及重置时间。");
            case "request_timeout":case "gateway_timeout":case "etimedout":
                if(http!=0)return null;
                return new Diagnosis("请求超时",why,"服务未在时限内响应。"){TimedOut=true};
            case "rate_limit_exceeded": case "rate_limit_error":
                return new Diagnosis("请求受限",why,"平台限制了请求频率，请稍后再刷新。");
            case "unsupported_country_region_territory":
                return new Diagnosis("地区受限",why,"服务端报告地区限制，无法据此判断账号是否被停用。");
            case "unauthorized": case "invalid_token": case "invalid_authentication":
                return new Diagnosis("认证未通过",why,"请求未通过认证。请先刷新核对，仍失败再重新授权。");
            default: return null;
        }
    }
    internal static Diagnosis RefreshHint(string line,bool stderr){
        if(String.IsNullOrWhiteSpace(line)||line.Length>2048)return null;
        string s=line.Trim().ToLowerInvariant();
        if(stderr) {
            const string marker="failed to refresh token: ";
            int i=s.IndexOf(marker,StringComparison.Ordinal);
            if(i<0)return null;
            s=s.Substring(i+marker.Length).Trim();
        }
        const string prefix="your access token could not be refreshed";
        if(!s.StartsWith(prefix,StringComparison.Ordinal))return null;
        if(s.StartsWith(prefix+" because your refresh token has expired.",StringComparison.Ordinal))
            return new Diagnosis("需登录","Codex 明确提示续期过期","续期凭据已过期，请在官网重新授权。",true);
        if(s.StartsWith(prefix+" because your refresh token was revoked.",StringComparison.Ordinal))
            return new Diagnosis("需登录","Codex 明确提示续期被撤销","续期凭据被撤销，请在官网重新授权。",true);
        if(s.StartsWith(prefix+" because your refresh token was already used.",StringComparison.Ordinal))
            return new Diagnosis("续期冲突","Codex 提示续期凭据已被使用","续期凭据已经使用过。请核实当前登录，必要时重新授权。");
        if(s.StartsWith(prefix+" because you have since logged out or signed in to another account.",StringComparison.Ordinal))
            return new Diagnosis("需登录","Codex 提示登录身份已改变","这个配置已退出或更换账号，请核实并重新登录。",true);
        if(s==prefix+". please log out and sign in again.")
            return new Diagnosis("需登录","Codex 明确要求重新登录","Codex 未能续期，未说明具体原因。请重新登录。",true);
        return null;
    }
    static int Status(Map obj){
        foreach(string key in new[]{"statusCode","httpStatusCode","http_status_code","status_code","status","code"}){
            int http;
            if(Int32.TryParse(Json.Str(obj,key),out http)&&http>=400&&http<=599)return http;
        }
        return 0;
    }
    static string Field(Map node,string key) {
        return Json.Val(node,key) as string??"";
    }
    static Map Document(string body){
        if(String.IsNullOrWhiteSpace(body)||body.Length>32768||!body.TrimStart().StartsWith("{"))return null;
        try{return new JavaScriptSerializer{RecursionLimit=10,MaxJsonLength=32768}.Deserialize<Map>(body);}
        catch(Exception){return null;}
    }
    static Diagnosis ExplicitMessage(string text,int status){
        string s=text.Trim().TrimEnd('.').ToLowerInvariant();
        string label=status>0?"HTTP "+status+"  ·  ":"";
        switch(s) {
            case "your openai account has been deactivated": case "your account has been deactivated":
            case "account has been deactivated": case "this account has been deactivated":
                return new Diagnosis("账号已停用",label+"服务端明确说明账号已停用","请查看 OpenAI 通知，确认停用原因及申诉方式。",false,true);
            case "your openai account has been suspended": case "your account has been suspended":
                return new Diagnosis("账号已暂停",label+"服务端明确说明账号已暂停","请核对官方邮件中的期限和恢复条件。",false,true);
            case "you do not have an account because it has been deleted or deactivated":
                return new Diagnosis("删除或停用",label+"平台未区分删除与停用","请查看官方邮件确认具体原因。此提示无法单独证明封禁。",false,true);
            case "codex account authentication required to read rate limits":
            case "chatgpt authentication required to read rate limits":
                return new Diagnosis("需登录","Codex 要求登录后再查询","请登录 ChatGPT 后再刷新额度。",true);
            default:return RefreshHint(text,false);
        }
    }
    static Diagnosis FromHttp(int http) {
        string why="HTTP "+http;
        switch(http){
            case 401:return new Diagnosis("认证未通过",why,"本次请求没有通过认证。请先刷新，仍失败再重新授权。");
            case 403:return new Diagnosis("访问被拒",why,"没有明确的账号停用信息。请核对工作区权限和官网通知。");
            case 402:return new Diagnosis("付款相关",why,"请前往官网核对订阅或账单，无法据此判断账号停用。");
            case 404:return new Diagnosis("资源未找到",why,"查询目标未找到，请核对工作区和 Codex 版本。");
            case 408:case 504:return new Diagnosis("请求超时",why,"服务未在时限内响应。"){TimedOut=true};
            case 429:return new Diagnosis("请求受限",why,"请求受到限制，稍后再刷新。仅凭此状态码无法确定额度是否耗尽。");
            default:if(http>=500)return new Diagnosis("服务异常",why,"服务或网关暂时异常，请稍后重试。");
                if(http!=0)return new Diagnosis("请求失败",why,"查询未成功，未收到足以确定账号状态的信息。");
                return new Diagnosis("原因未明","没有可核实的原因码","请稍后刷新或查看官网通知。不据此判定停用或失去授权。");
        }
    }
    // 仅使用已知错误结构判断停用状态。
    static readonly Regex Envelope=new Regex(
        @"\A(?:failed to fetch codex rate limits: )?GET (?<url>https://\S+) failed: (?<status>[45]\d\d)(?: [^;\r\n]{1,90})?; content-type=[^\r\n]{0,180}?; body=",
        RegexOptions.CultureInvariant|RegexOptions.IgnoreCase,TimeSpan.FromMilliseconds(80));
    static bool OfficialService(string text) {
        Uri u;
        if(!Uri.TryCreate(text,UriKind.Absolute,out u)||u.Scheme!="https"||u.UserInfo!=""||!u.IsDefaultPort)return false;
        return u.Host=="chatgpt.com"||u.Host=="api.openai.com"||u.Host=="chat.openai.com"||u.Host=="auth.openai.com";
    }
    internal static Diagnosis Analyze(Map error,Diagnosis hint=null) {
        string message=Field(error,"message");
        var data=Json.Obj(error,"data");var inner=Json.Obj(data,"error");
        int http=Status(data);if(http==0)http=Status(inner);if(http==0)http=Status(error);
        Map body=null;
        if(message.Length<=36000){
            var m=Envelope.Match(message);
            if(m.Success){
                http=Int32.Parse(m.Groups["status"].Value);
                if(!OfficialService(m.Groups["url"].Value))return FromHttp(http);
                body=Document(message.Substring(m.Length));
            }else body=Document(message);
        }
        if(http>=500||http==408)return FromHttp(http);
        if(body==null)body=Json.Obj(data,"body")??Document(Field(data,"body"));
        var nodes=new List<Map>();
        foreach(var x in new[]{body,data,error}){
            if(x==null)continue;
            nodes.Add(Json.Obj(x,"error"));nodes.Add(Json.Obj(x,"detail"));nodes.Add(x);
        }
        Diagnosis reason=null;
        foreach(var x in nodes){
            if(x==null)continue;
            foreach(string key in new[]{"code","error_code","errorCode","error","type","codexErrorInfo"}){
                var found=ByCode(Field(x,key),http);
                if(found==null)continue;
                if(reason==null)reason=found;
                else if(reason.AccountClosed!=found.AccountClosed||reason.AccountClosed&&reason.Label!=found.Label){
                    if(found.Label=="认证未通过")continue;
                    if(reason.Label=="认证未通过"){reason=found;continue;}
                    return new Diagnosis("信号不一致","服务端给出了不同的账号状态","请在官网核对账号及工作区，暂不判断账号停用。");
                }
            }
        }
        if(reason!=null&&reason.Label!="认证未通过")return reason;
        foreach(var x in nodes){
            if(x==null)continue;
            foreach(string key in new[]{"message","detail"}){
                var found=ExplicitMessage(Field(x,key),http);
                if(found!=null)return found;
            }
        }
        if(hint!=null&&(http==401||reason!=null))return hint;
        if(reason==null&&http==0&&message.Length<2048){
            string text=message.Trim().ToLowerInvariant();
            if(text=="request timed out"||text=="operation timed out"||
                (text.StartsWith("failed to fetch codex rate limits: ",StringComparison.Ordinal)&&
                 (text.EndsWith("timed out",StringComparison.Ordinal)||text.EndsWith("deadline has elapsed",StringComparison.Ordinal))))
                return new Diagnosis("请求超时","CLI 返回超时","服务未在时限内响应。"){TimedOut=true};
        }
        return reason??FromHttp(http);
    }
}
}

