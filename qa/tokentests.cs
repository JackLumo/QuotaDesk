using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Web.Script.Serialization;
using System.Text;
using System.Threading;
using System.Globalization;
using QuotaDesk;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace QuotaDesk {
internal static partial class SessionIndex {
    const string ArchivedZ="0fe4be88-2c9b-4fe5-af63-fe23cd23d66c";
    const string ArchivedData="KLUv/WATAUUJALbSOCFQh1YHoyD1CmUTejxT9ELuAaerEvVCWeB3GR7QmFlErwEwAC0ALwBIorRkWKWQEgFOpcNhE4VV9Otv+cH6a8w0mnP01tswyIuUK7++TqOPdJ1pcHmRfxBOHh0hCxpOdq4lGMFY5G4b3dHjysle27joo+9jJxlfXxcny6O7JHmIeg5Rq6RJj5QoVV93mtZym0UhG9ZwGavOsEwKIEntKL7O7OOmDbYhOwbj7IPwPDtjr791OITneXrykSp7u3DNHalB9XTg0rIxR48qsi5X0eRkTGtuVuAC5xJwD6gu1XWogFIBGgBrZAAYA6gCcJMzPXsChbYU8nF2/TOFioIkPvDCAmFtBr5ZcUvDDrQrCTIDMkFfUWOqTQJ9jr1jU+K7ZNpKczGj";
    static string SampleRecord(object data){return new JavaScriptSerializer().Serialize(data)+"\n";}
    static string TokenHeader(string id,long ordinal=0,object prior=null,string user="Alice",bool agent=false){
        return SampleRecord(new{type="session_meta",ordinal,payload=new{id,source="vscode",thread_source=agent?"subagent":"user",
            creator_user_id=user,creator_account_id="wsA",account_scoped=true,history_base=prior}});
    }
    static string TokenModel(string model){return SampleRecord(new{type="turn_context",payload=new{model}});}
    static string TokenEvent(long total,int input,int read,int output,long resets){
        var last=new{input_tokens=input,cached_input_tokens=read,output_tokens=output,
            reasoning_output_tokens=output/2,cache_write_input_tokens=0,total_tokens=input+output};
        return SampleRecord(new{timestamp="2026-10-23T12:01:00Z",type="event_msg",payload=new{type="token_count",
            info=new{total_token_usage=new{total_tokens=total},last_token_usage=last},
            rate_limits=new{limit_id="codex",plan_type="plus",primary=new{used_percent=30,window_minutes=300,resets_at=resets}}}});
    }
    internal static void CheckTokenUsage(string root,Action<bool,string> check){
        var regular=ApiRate.Quote("gpt-6.3-astra",272000,270000,0,500);
        check(regular.Total==272500&&regular.Input==2000&&regular.Low==.144m&&regular.LongRequests==0,
            "standard price at exactly 272k includes cache reads once");
        var longer=ApiRate.Quote("gpt-6.3-astra",272001,270000,0,500);
        check(longer.LongRequests==1&&longer.Low==.278016m&&longer.Low==longer.High,"long input includes cached tokens and increases full request rates");
        var write=ApiRate.Quote("gpt-6.2-sol",100,50,20,10);
        check(write.Input==30&&write.Total==110&&write.Low==.000215m&&write.High==.000265m,"cache writes are split from input with bounded 30m and 12h costs");
        check(ApiRate.Quote("gpt-5.3-codex",300000,200000,0,100).Low==.2114m&&
            ApiRate.Quote("gpt-5.5",100,0,20,10).Unpriced==110,"model-specific context and unsupported write prices");
        check(ApiRate.Quote("unpriced",100,80,0,10).Price=="未计价"&&ApiRate.Quote("gpt-6.2-sol",100,80,0,10,false).Unpriced==110&&
            ApiRate.Quote("gpt-6.2-sol",10,0,0,1).Price=="< $0.01","unpriced and sub-cent requests are never labeled free");
        var origin=TestDir(root,"新用户 乙 测试用量");
        string day=TestDir(origin,@"sessions\2026\10\23"),arch=TestDir(origin,"archived_sessions");
        var A=new Entry{Index=1,UserId="Alice",AccountId="wsA",Email="a@example.test",Plan="PLUS",Authorized=true,Checked=DateTime.Now};
        var B=new Entry{Index=2,UserId="Bob",AccountId="wsB",Email="b@example.test",Plan="PLUS",Authorized=true,Checked=DateTime.Now};
        long t=(long)(new DateTime(2026,10,23,13,0,0,DateTimeKind.Utc)-new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc)).TotalSeconds;
        var epoch=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc);
        A.Short=new Meter{Minutes=300,Left=70,Reset=epoch.AddSeconds(t).ToLocalTime()};
        B.Short=new Meter{Minutes=300,Left=28,Reset=epoch.AddSeconds(t+3600).ToLocalTime()};
        var entries=new[]{A,B};
        var duplicate=B.UsageCopy();duplicate.Index=3;
        var accounts=new TokenAccounts(new[]{A,B,duplicate});
        check(accounts.Rows.Count==2&&accounts.Creator("Alice","wsA")==1&&accounts.Creator("Alice","wsB")==0,
            "only identical user and workspace IDs collapse duplicate account rows");
        duplicate.AccountId="wsC";
        var conflict=new TokenAccounts(new[]{A,B,duplicate});
        var sample=UsageEvent.Parse(TokenEvent(101,100,10,1,t+3599));
        check(conflict.Creator("Bob","")==0&&conflict.Estimate(sample)==0&&accounts.Estimate(sample)==2,
            "ambiguous account cycles remain unmatched while unique cycles tolerate a one-second drift");
        var next=A.UsageCopy();next.Short=new Meter{Minutes=300,Left=57,Reset=epoch.AddSeconds(t+30000).ToLocalTime()};
        next.Windows=UsageWindow.Remember(A,next);next.Home=TestDir(root,"加密统计");
        check(next.Windows.Length==2&&Snapshot.Save(next)&&Snapshot.Load(next.Home,1).Windows.Length==2,
            "encrypted quota snapshots retain old usage windows across restarts");
        check(UsageWindow.Remember(A,B).Length==1&&UsageWindow.Remember(A,duplicate).Length==1,
            "replacing a login never transfers the old account reset history");
        string id=Guid.NewGuid().ToString(),agent=Guid.NewGuid().ToString(),partial=Guid.NewGuid().ToString();
        Func<string,string> file=x=>Path.Combine(day,"rollout-2026-10-23T13-01-05-"+x+".jsonl");
        var old=file(id);var live=file(id+"_"+Guid.NewGuid());
        string begin=TokenHeader(id)+TokenModel("gpt-6.3-astra")+TokenEvent(100,90,50,10,t);
        var pointer=new{thread_id=id,end_ordinal_exclusive=3,end_byte_offset=Encoding.UTF8.GetByteCount(begin)};
        File.WriteAllText(old,begin+TokenEvent(350,200,0,50,t));
        string change=TokenModel("gpt-6.2-sol")+TokenEvent(300,150,100,50,t+3600);
        string active=TokenHeader(id,3,pointer)+change+change+TokenModel("no-public-price")+TokenEvent(400,90,0,10,t+9500);
        File.WriteAllText(live,active);
        string agentPath=file(agent);
        File.WriteAllText(agentPath,TokenHeader(agent,0,null,"Alice",true)+TokenModel("gpt-6.2-sol")+TokenEvent(120,110,80,10,t));
        string archived=Path.Combine(arch,"rollout-2026-10-22T00-10-01-"+ArchivedZ+".jsonl");
        File.WriteAllBytes(archived+".zst",Convert.FromBase64String(ArchivedData));
        string state=Path.Combine(origin,"state_5.sqlite");
        IntPtr db;
        if(sqlite3_open_v2(Utf(state),out db,6,IntPtr.Zero)!=0)throw new IOException();
        try{
            Sql(db,"CREATE TABLE threads(id TEXT PRIMARY KEY, rollout_path TEXT, archived INTEGER, thread_source TEXT,"+
                "creator_user_id TEXT, creator_account_id TEXT, tokens_used INTEGER, model_provider TEXT)",null);
            Sql(db,"INSERT INTO threads VALUES(?1,?2,0,'user','Alice','wsA',400,'openai')",null,id,live);
            Sql(db,"INSERT INTO threads VALUES(?1,?2,1,'user','Bob','wsB',300,'openai')",null,ArchivedZ,archived);
            Sql(db,"INSERT INTO threads VALUES(?1,?2,0,'subagent','Alice','wsA',120,'openai')",null,agent,agentPath);
            Sql(db,"INSERT INTO threads VALUES(?1,?2,0,'guardian_review','Alice','wsA',900,'openai')",null,Guid.NewGuid().ToString(),agentPath);
        }finally{sqlite3_close(db);}
        var unchanged=File.ReadAllBytes(state);
        var report=Usage(origin,entries,CancellationToken.None);
        var groups=report.ByAccount(false,DateTime.MinValue,true);
        check(report.Skipped==0&&report.Partial==0&&report.Gap==0&&report.Prior==1&&report.Chats==2&&report.Agents==1,
            "compressed archive and verified prefix count once, excluding internal reviews and later superseded lines");
        check(groups[1].Total==220&&groups[2].Total==200&&groups[0].Total==400&&groups[0].Unpriced==100,
            "same conversation can change account and model without double-counting repeated cumulative reports");
        check(groups.Values.Sum(x=>x.Low)==.002138m&&groups.Values.Sum(x=>x.Requests)==5&&groups.Values.Sum(x=>x.Total)==820,
            "per-request pricing excludes unknown models and does not add reasoning tokens again");
        var owner=report.ByAccount(true,DateTime.MinValue,false);
        check(owner[1].Total==400&&owner[2].Total==300&&owner[0].Total==0&&
            report.ByAccount(false,DateTime.MinValue,false)[1].Total==100,"creator grouping and subagent toggle use the same underlying requests");
        check(report.ByModel(false,DateTime.MinValue,true,new HashSet<int>{1,2}).Values.Sum(x=>x.Total)==420&&
            report.ByAccount(false,new DateTime(2026,11,1),true).Values.All(x=>x.Total==0),"account selection by model and local date filters");
        check(unchanged.SequenceEqual(File.ReadAllBytes(state))&&File.ReadAllText(live)==active&&
              !File.Exists(archived)&&File.ReadAllBytes(archived+".zst").SequenceEqual(Convert.FromBase64String(ArchivedData)),
            "usage scan leaves the database, shared rollout and archive byte-identical without extracting files");
        bool cancelled=false;
        try{Usage(origin,entries,new CancellationToken(true));}catch(OperationCanceledException){cancelled=true;}
        check(cancelled,"closing cancels statistics before reading account data");
        File.WriteAllText(old,begin.Replace("Alice","Other"));
        var rejected=Usage(origin,entries,CancellationToken.None);
        check(rejected.Prior==0&&rejected.Partial==1&&rejected.Gap==100&&rejected.ByAccount(false,DateTime.MinValue,false)[1].Total==0,
            "reject a mismatched previous file instead of adding inherited usage");
        File.WriteAllText(old,begin);
        File.WriteAllText(file(partial),TokenHeader(partial)+TokenModel("gpt-6.2-sol")+
            "{\"type\":\"event_msg\",\"payload\":{\"type\":\"agent_message\",\"text\":\""+new string('z',2400000)+"\"}}\n"+
            TokenEvent(100,80,40,20,t)+TokenEvent(50,45,10,5,t)+TokenEvent(120,10,30,10,t)+
            "{\"type\":\"event_msg\",\"payload\":{\"type\":\"token_count\",\"info\":");
        WithDatabase(origin,"state_5.sqlite",true,conn=>{
            Sql(conn,"INSERT INTO threads VALUES(?1,?2,0,'user','Alice','wsA',120,'openai')",null,partial,file(partial));
            Sql(conn,"INSERT INTO threads VALUES(?1,?2,0,'user','Bob','wsB',20,'openai')",null,Guid.NewGuid().ToString(),agentPath);
        });
        var corrupted=Usage(origin,entries,CancellationToken.None);
        check(corrupted.Skipped==1&&corrupted.Partial==1&&corrupted.ByAccount(false,DateTime.MinValue,true)[1].Total==320,
            "ignore wrong IDs, oversized tools, decreasing totals, impossible cache hits and unfinished trailing lines");
    }
}
}
internal static partial class UiTests {
    static void TestTokenPanel(Desk d){
        var accounts=Enumerable.Range(0,5).Select(i=>Fake(i)).ToArray();
        d.LoadRows(accounts);d.SimulateWindow(accounts[1]);
        var report=new TokenReport(new TokenAccounts(accounts)){Chats=34,Agents=3};
        var today=DateTime.Today;
        Action<int,int,int,string,bool,int,int,int,int> add=(user,owner,days,model,agent,input,read,output,n)=>{
            var row=ApiRate.Quote(model,input,read,0,output);
            var sum=new TokenTotals();
            for(int i=0;i<n;i++)sum.Add(row);
            report.Add(user,owner,today.AddDays(-days),model,agent,sum);
        };
        add(1,1,0,"gpt-6.3-astra",false,240000,230000,1000,1000);
        add(2,1,6,"gpt-6.2-sol",false,100000,80000,500,100);
        add(3,2,0,"gpt-6.2-sol",true,24000,20000,100,10);
        add(0,4,30,"gpt-5.4",false,25000,10000,1000,150);
        add(4,3,7,"unpriced",false,9000,100,1000,10);
        d.TokenFixture=report;
        var list=(StackPanel)d.Win.FindName("TokenRows");
        var panel=(Grid)d.Win.FindName("TokensPanel");
        Func<string,string> label=name=>((TextBlock)d.Win.FindName(name)).Text;
        Action<string> click=name=>Click((Button)d.Win.FindName(name));
        Func<int,CheckBox> box=i=>((Grid)((Border)list.Children[i]).Child).Children[0] as CheckBox;
        Action<CheckBox,bool> mark=(item,on)=>{item.IsChecked=on;item.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));};
        ((CheckBox)d.Win.FindName("Mask")).IsChecked=true;
        click("ShowTokens");Pump(60);
        Test.Snap(d,"tokens-all",980,626);
        Assert(panel.Visibility==Visibility.Visible&&list.Children.Count==6&&!((Grid)d.Win.FindName("MainPanel")).IsEnabled&&
            label("TokenTotal")=="255,291,000"&&label("TokenPrice").EndsWith("*")&&label("TokenWarning").Contains("100,000"),
            "token modal opens locally with unassigned usage and an explicit unpriced count");
        Assert(!HasText(list,accounts[0].Email)&&HasText(list,accounts[0].Title(true))&&box(0).IsChecked==true,
            "account labels follow the email mask, including in the usage table");
        mark(box(1),false);
        Assert(box(0).IsChecked==false&&label("TokenTotal")=="10,391,000","leaving the whole-machine view automatically drops the unmatched bucket");
        click("TokenLinked");
        Assert(label("TokenTotal")=="251,391,000"&&box(0).IsChecked==false,"selecting all known accounts excludes the unmatched group");
        click("TokenNone");
        Assert(label("TokenTotal")=="0"&&label("TokenPrice")=="—","clear resets the aggregate, with no implied charge");
        mark(box(1),true);mark(box(2),true);
        Assert(label("TokenTotal")=="251,050,000"&&label("TokenPrice")=="$217.30","two selected accounts show the joint token count and cached input estimate");
        Test.Snap(d,"tokens-selected",1160,830);
        click("TokenModels");
        Assert(list.Children.Count==2&&HasText(list,"gpt-6.3-astra")&&HasText(list,"gpt-6.2-sol")&&!HasText(list,"unpriced"),
            "model breakdown respects the checked account set");
        click("TokenModels");click("ReloadTokens");
        Assert(box(1).IsChecked==true&&box(2).IsChecked==true&&box(0).IsChecked==false,"refresh retains the selected accounts");
        click("TokenAll");
        ((ComboBox)d.Win.FindName("TokenRange")).SelectedIndex=2;
        Assert(label("TokenTotal")=="251,291,000","seven-day period includes today and six preceding local calendar days");
        mark((CheckBox)d.Win.FindName("TokenAgents"),false);
        Assert(label("TokenTotal")=="251,050,000","toggle excludes only subagent usage");
        ((ComboBox)d.Win.FindName("TokenMode")).SelectedIndex=1;
        Assert(HasText(list,"251,050,000")&&label("TokenScope").Contains("创建者"),"creator view never claims the creator paid for every continuation");
        click("CloseTokens");
        Assert(panel.Visibility==Visibility.Collapsed&&list.Children.Count==0&&label("TokenPrice")=="—"&&
            ((Grid)d.Win.FindName("MainPanel")).IsEnabled,"closing usage clears rendered data and restores switch controls");
        d.TokenFixture=null;
    }
}
