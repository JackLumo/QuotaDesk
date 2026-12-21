using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace QuotaDesk {
// 保留最近一段时间内已经开始的额度周期。随现有账号快照由 DPAPI 保护，不记录会话或提示词。
internal sealed class UsageWindow {
    public long End;
    public int Minutes;
    public string Plan;
    internal static IEnumerable<UsageWindow> Known(Entry row){
        if(row.Windows!=null)foreach(var w in row.Windows)
            if(w!=null&&w.End>0&&(w.Minutes==300||w.Minutes==10080)&&!String.IsNullOrEmpty(w.Plan))yield return w;
        if(!row.Checked.HasValue||!row.Authorized||row.Error!=""||String.IsNullOrEmpty(row.Plan))yield break;
        foreach(var m in new[]{row.Short,row.Long}){
            if(m==null||!m.Reset.HasValue||m.Left>=100||m.Left<0||(m.Minutes!=300&&m.Minutes!=10080))continue;
            yield return new UsageWindow{End=m.Reset.Value.ToUniversalTime().Ticks/TimeSpan.TicksPerSecond,
                Minutes=m.Minutes,Plan=row.Plan.ToUpperInvariant()};
        }
    }
    internal static UsageWindow[] Remember(Entry before,Entry now){
        var values=Known(now);
        if(before!=null&&!String.IsNullOrEmpty(now.UserId)&&before.UserId==now.UserId&&
           String.Equals(now.AccountId,before.AccountId,StringComparison.OrdinalIgnoreCase)&&
           before.Workspace==now.Workspace&&before.Email==now.Email)values=values.Concat(Known(before));
        return values.GroupBy(x=>new{x.Plan,x.Minutes,x.End}).Select(g=>g.First())
            .Where(w=>w.Plan.Length<=32).OrderByDescending(w=>w.End).Take(160).ToArray();
    }
}

internal sealed class TokenAccounts {
    internal readonly List<Entry> Rows=new List<Entry>();
    readonly Dictionary<Tuple<string,int,long>,HashSet<int>> periods=new Dictionary<Tuple<string,int,long>,HashSet<int>>();
    internal TokenAccounts(IEnumerable<Entry> entries){
        foreach(var e in entries){
            if(e==null||e.Index<=0)continue;
            var same=Rows.FirstOrDefault(r=>!String.IsNullOrEmpty(e.UserId)&&r.UserId==e.UserId&&
                !String.IsNullOrEmpty(e.AccountId)&&String.Equals(e.AccountId,r.AccountId,StringComparison.OrdinalIgnoreCase));
            if(same==null){same=e;Rows.Add(e);}
            if(String.IsNullOrEmpty(e.UserId))continue;
            foreach(var w in UsageWindow.Known(e)){
                var key=Tuple.Create(w.Plan,w.Minutes,w.End);
                HashSet<int> set;
                if(!periods.TryGetValue(key,out set))periods.Add(key,set=new HashSet<int>());
                set.Add(same.Index);
            }
        }
    }
    internal int Creator(string user,string account){
        if(String.IsNullOrEmpty(user))return 0;
        var owners=Rows.Where(r=>r.UserId==user).ToArray();
        if(!String.IsNullOrEmpty(account)){
            var exact=owners.Where(r=>String.Equals(r.AccountId,account,StringComparison.OrdinalIgnoreCase)).ToArray();
            if(exact.Length==1)return exact[0].Index;
            if(owners.Any(r=>!String.IsNullOrEmpty(r.AccountId)))return 0;
        }
        return owners.Length==1?owners[0].Index:0;
    }
    // 同一会话可以跨账号继续。没有唯一的额度周期证据时，不把消耗划给创建者或当前窗口。
    internal int Estimate(UsageEvent evt){
        if(evt==null||String.IsNullOrEmpty(evt.Plan))return 0;
        HashSet<int> result=null;
        foreach(var m in new[]{evt.Short,evt.Long}){
            if(m==null||!m.Reset.HasValue||m.Left>=100)continue;
            long end=m.Reset.Value.ToUniversalTime().Ticks/TimeSpan.TicksPerSecond;
            var found=new HashSet<int>();
            for(int delta=-2;delta<=2;delta++){
                HashSet<int> set;
                if(periods.TryGetValue(Tuple.Create(evt.Plan,m.Minutes,end+delta),out set))found.UnionWith(set);
            }
            if(found.Count==0)continue;
            if(result==null)result=found;else result.IntersectWith(found);
        }
        return result!=null&&result.Count==1?result.First():0;
    }
}

internal sealed class TokenTotals {
    internal long Input,Read,Write,Output,Unpriced,Requests,LongRequests;
    internal decimal Low,High;
    internal long Total {get{return checked(Input+Read+Write+Output);}}
    internal void Add(TokenTotals value){
        checked{
            Input+=value.Input;Read+=value.Read;Write+=value.Write;Output+=value.Output;
            Unpriced+=value.Unpriced;Requests+=value.Requests;LongRequests+=value.LongRequests;
            Low+=value.Low;High+=value.High;
        }
    }
    internal static string Numeric(long x){return x.ToString("N0",CultureInfo.InvariantCulture);}
    static string Dollars(decimal n){return n>0&&n<0.005m?"< $0.01":"$"+n.ToString("N2",CultureInfo.InvariantCulture);}
    internal string Price {
        get{
            if(Total==0)return "—";
            if(Unpriced==Total)return "未计价";
            string first=Dollars(Low),last=Dollars(High);
            return (first==last?first:first+" – "+last)+(Unpriced==0?"":" *");
        }
    }
}

internal sealed class ApiRate {
    // USD / 1M text tokens, Standard, https://developers.openai.com/api/docs/pricing
    internal const string AsOf="2026-12-21";
    readonly decimal input,read,output;
    readonly bool extended,write;
    ApiRate(decimal a,decimal b,decimal c,bool longContext=true,bool cacheWrites=true){
        input=a;read=b;output=c;extended=longContext;write=cacheWrites;
    }
    static readonly Dictionary<string,ApiRate> Rates=new Dictionary<string,ApiRate>(StringComparer.Ordinal){
        {"gpt-6.3-astra",new ApiRate(8,.4m,40)}, {"gpt-6.2-astra",new ApiRate(8,.4m,40)},
        {"gpt-6.2-sol",new ApiRate(2,.1m,10)}, {"gpt-6.1-sol",new ApiRate(2,.1m,10)},
        {"gpt-6.1-terra",new ApiRate(1,.05m,5)}, {"gpt-6-luna",new ApiRate(.1m,.01m,.5m)},
        {"gpt-6-astra",new ApiRate(10,1,50)}, {"gpt-6-sol",new ApiRate(2,.2m,10)},
        {"gpt-5.6-sol",new ApiRate(5,.5m,30)}, {"gpt-5.6-terra",new ApiRate(2,.2m,12)},
        {"gpt-5.6-luna",new ApiRate(.2m,.02m,1.2m)},
        {"gpt-5.5",new ApiRate(5,.5m,30,true,false)}, {"gpt-5.4",new ApiRate(2.5m,.25m,15,true,false)},
        {"gpt-5.4-mini",new ApiRate(.75m,.075m,4.5m,false,false)},
        {"gpt-5.3-codex",new ApiRate(1.75m,.175m,14,false,false)},
        {"gpt-5.2-codex",new ApiRate(1.75m,.175m,14,false,false)},
        {"gpt-5.1-codex-max",new ApiRate(1.25m,.125m,10,false,false)},
        {"gpt-5.1-codex-mini",new ApiRate(.25m,.025m,2,false,false)},
        {"gpt-5-codex",new ApiRate(1.25m,.125m,10,false,false)}
    };
    internal static TokenTotals Quote(string model,long input,long read,long write,long output,bool details=true){
        if(input<0||output<0||read<0||write<0||read>input||write>input-read)
            throw new ArgumentOutOfRangeException();
        var row=new TokenTotals{Input=input-read-write,Read=read,Write=write,Output=output,Requests=1};
        ApiRate rate;
        if(!details||!Rates.TryGetValue(model??"",out rate)||write>0&&!rate.write){
            row.Unpriced=row.Total;return row;
        }
        bool longer=rate.extended&&input>272000;
        if(longer)row.LongRequests=1;
        decimal a=longer?2m:1m,b=longer?1.5m:1m;
        decimal standard=(row.Input*rate.input+read*rate.read)*a+output*rate.output*b;
        // 记录一般没有写缓存的保留时长。给出 30 分钟到 12 小时的价格区间。
        row.Low=(standard+write*rate.input*1.25m*a)/1000000m;
        row.High=(standard+write*rate.input*2.5m*a)/1000000m;
        return row;
    }
}

internal sealed class TokenReport {
    internal readonly TokenAccounts Accounts;
    internal int Chats,Agents,Skipped,Partial,Prior;
    internal long Gap;
    internal DateTime Captured=DateTime.Now;
    // 键为额度周期匹配账号、会话创建账号、本地自然日、模型和是否为子任务。
    internal readonly Dictionary<Tuple<int,int,DateTime,string,bool>,TokenTotals> Items=
        new Dictionary<Tuple<int,int,DateTime,string,bool>,TokenTotals>();
    internal TokenReport(TokenAccounts accounts){Accounts=accounts;}
    internal void Add(int actor,int creator,DateTime day,string model,bool agent,TokenTotals use){
        var key=Tuple.Create(actor,creator,day.Date,model,agent);
        TokenTotals totals;
        if(!Items.TryGetValue(key,out totals))Items.Add(key,totals=new TokenTotals());
        totals.Add(use);
    }
    internal void Merge(TokenReport other){
        foreach(var item in other.Items){
            var k=item.Key;Add(k.Item1,k.Item2,k.Item3,k.Item4,k.Item5,item.Value);
        }
    }
    internal Dictionary<int,TokenTotals> ByAccount(bool creator,DateTime from,bool agents){
        var rows=Accounts.Rows.ToDictionary(r=>r.Index,r=>new TokenTotals());
        rows.Add(0,new TokenTotals());
        foreach(var item in Items){
            var key=item.Key;
            if(key.Item3<from||!agents&&key.Item5)continue;
            rows[creator?key.Item2:key.Item1].Add(item.Value);
        }
        return rows;
    }
    internal Dictionary<string,TokenTotals> ByModel(bool creator,DateTime from,bool agents,HashSet<int> selected){
        var result=new Dictionary<string,TokenTotals>();
        foreach(var item in Items){
            var key=item.Key;
            if(key.Item3<from||!agents&&key.Item5||!selected.Contains(creator?key.Item2:key.Item1))continue;
            TokenTotals totals;
            if(!result.TryGetValue(key.Item4,out totals))result.Add(key.Item4,totals=new TokenTotals());
            totals.Add(item.Value);
        }
        return result;
    }
}
}
