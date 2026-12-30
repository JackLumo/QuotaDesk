using System;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using Map = System.Collections.Generic.Dictionary<string,object>;
namespace QuotaDesk {
internal sealed class ResetInfo {
    public int Count;
    public bool SummaryOnly;
    public int WithoutExpiry;
    public long[] Expiries=new long[0];
    static readonly DateTime Epoch=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc);
    public static ResetInfo Read(Map summary) {
        int n;
        if(!int.TryParse(Json.Str(summary,"availableCount"),NumberStyles.None,CultureInfo.InvariantCulture,out n)||n<0)return null;
        var info=new ResetInfo{Count=n};
        var rows=Json.Val(summary,"credits") as System.Collections.IList;
        if(n==0||rows==null)return info;
        var dates=new List<long>();
        foreach(var obj in rows){
            var row=obj as Map;
            if(row==null||Json.Str(row,"status")!="available"||!row.ContainsKey("expiresAt"))continue;
            if(row["expiresAt"]==null){info.WithoutExpiry++;continue;}
            long t;
            if(long.TryParse(Json.Str(row,"expiresAt"),out t)&&t>0&&t<253402210000)dates.Add(t);
        }
        if(dates.Count+info.WithoutExpiry>n){info.WithoutExpiry=0;return info;}
        info.Expiries=dates.OrderBy(t=>t).ToArray();return info;
    }
    public string ShortText(){
        if(Count==0)return "无可用卡";
        if(SummaryOnly&&Expiries.Length==0)return "单行刷新看有效期";
        if(Expiries.Length==0)return WithoutExpiry==Count?"无到期日":"未返回日期";
        var dt=Epoch.AddSeconds(Expiries[0]).ToLocalTime();
        if(dt<=DateTime.Now)return "请刷新核对";
        return dt.ToString("MM/dd HH:mm")+" 到期";
    }
    public string Details(){
        var text="查询时可用 "+Count+" 张";
        foreach(long t in Expiries)text+="\n到期时间  "+Epoch.AddSeconds(t).ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
        if(WithoutExpiry>0)text+="\n明确无到期日  "+WithoutExpiry+" 张";
        int other=Count-Expiries.Length-WithoutExpiry;
        if(other>0)text+="\n未提供到期日  "+other+" 张";
        if(SummaryOnly)text+="\n单独刷新此账号可查询到期明细。";
        return text;
    }
}
}
