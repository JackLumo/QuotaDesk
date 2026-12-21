using System;
using System.IO;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace QuotaDesk {
internal sealed class Subscription {
    public string Date="",Kind="",Note="";
    public static Subscription Unknown(string note){return new Subscription{Note=note};}
    public string Display(){return Date!=""?Date:"未取得日期";}
    public string Advice(){return Date==""?Note:Kind+" "+Date+"。自动续费可能延长权益，实际扣款和取消状态以官方账单为准。";}
    static string LocalDate(string raw) {
        DateTime date;
        if(DateTime.TryParseExact(raw,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out date))
            return date.ToString("yyyy-MM-dd");
        DateTimeOffset value;
        long t;
        if(long.TryParse(raw,out t)&&t>=946684800&&t<4102444800000L) {
            if(t>=946684800000L)t/=1000;
            if(t>=4102444800L)return "";
            date=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(t).ToLocalTime();
        } else if(raw.Length>=16&&raw.Length<64&&raw.Contains("T")&&DateTimeOffset.TryParse(raw,CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal,out value))
            date=value.LocalDateTime;
        else return "";
        if(date.Year<2000||date.Year>2100)return "";
        return date.ToString("yyyy-MM-dd HH:mm",CultureInfo.InvariantCulture);
    }
    internal static Subscription Parse(Map record,string workspace){
        string id=Json.Str(record,"account_id");
        if(id!=""&&!String.Equals(id,workspace,StringComparison.OrdinalIgnoreCase))
            return Unknown("订阅信息与当前工作区不匹配。");
        foreach(var key in new[]{"active_until","expires_at","next_billing_date","renewal_date"}){
            var date=LocalDate(Json.Str(record,key));
            if(date=="")continue;
            return new Subscription{Date=date,Kind=key=="next_billing_date"?"下次账单":key=="renewal_date"?"续费日":key=="active_until"?"本期有效至":"本期到期"};
        }
        return Unknown("订阅没有返回可核实的日期。请在 ChatGPT 设置的账单页查看。");
    }
    // 连接池共享，授权头仅限当前请求。
    static readonly Lazy<HttpClient> Pool=new Lazy<HttpClient>(delegate {
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        var handler=new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseDefaultCredentials=false,
                AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate};
        ServicePointManager.FindServicePoint(new Uri("https://chatgpt.com")).ConnectionLimit=8;
        return new HttpClient(handler){Timeout=TimeSpan.FromSeconds(8),MaxResponseContentBufferSize=262144};
    });
    internal static Subscription Read(Bridge client,Map usage,CancellationToken stop){
        return ReadAsync(client,usage,stop).GetAwaiter().GetResult();
    }
    internal static async Task<Subscription> ReadAsync(Bridge client,Map usage,CancellationToken stop){
        var id=Json.Str(usage,"accountId");Guid workspace;
        if(!Guid.TryParseExact(id,"D",out workspace)||!(Json.Val(usage,"ordinaryUsageAllowed") is bool))
            return Unknown("无法核对工作区，已跳过账单查询。");
        try {
            stop.ThrowIfCancellationRequested();
            using(var req=new HttpRequestMessage(HttpMethod.Get,new Uri("https://chatgpt.com/backend-api/subscriptions?account_id="+workspace.ToString("D")))){
                req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                req.Headers.UserAgent.ParseAdd("QuotaDesk/"+typeof(Subscription).Assembly.GetName().Version.ToString(3));
                var session=client.Call("getAuthStatus",new{includeToken=true,refreshToken=false},10);
                if(Json.Str(session,"authMethod")!="chatgpt"||String.IsNullOrEmpty(Json.Str(session,"authToken")))
                    return Unknown("当前会话未提供查看订阅的权限。");
                req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",Json.Str(session,"authToken"));
                session.Clear();
                using(var res=await Pool.Value.SendAsync(req,stop).ConfigureAwait(false)){
                    req.Headers.Authorization=null;
                    if(res.StatusCode!=HttpStatusCode.OK)
                        return Unknown("订阅查询未成功（HTTP "+(int)res.StatusCode+"）。不影响独立的额度判断。");
                    if(res.Content.Headers.ContentType==null||res.Content.Headers.ContentType.MediaType!="application/json")
                        return Unknown("未收到订阅数据。请在官网核对。");
                    var content=await res.Content.ReadAsStringAsync().ConfigureAwait(false);
                    return Parse(Json.Parse(content),id);
                }
            }
        } catch(OperationCanceledException){return Unknown("订阅请求取消或超时。");}
        catch(HttpRequestException){return Unknown("无法连接到官方订阅服务，请在账单页核对。");}
        catch(Problem){return Unknown("CLI 未能提供订阅查询授权，额度结果仍保留。");}
        catch(Exception) {return Unknown("未取得订阅日期，请在官网核对。");}
    }
}
}
