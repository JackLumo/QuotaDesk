using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace QuotaDesk {
// 本地额度没有账号 ID，不能按文件名推断归属。
internal sealed class UsageEvent {
    internal DateTime Utc;
    internal Meter Short,Long;
    internal string Plan;
    static Meter Window(Map m){
        if(m==null)return null;
        var x=Meter.Parse(new Map{{"usedPercent",Json.Val(m,"used_percent")},{"windowDurationMins",Json.Val(m,"window_minutes")},{"resetsAt",Json.Val(m,"resets_at")}});
        return x!=null&&x.Reset.HasValue&&(x.Minutes==300||x.Minutes==10080)?x:null;
    }
    internal static UsageEvent Parse(string line){
        if(line==null||line.Length>16384)return null;
        try{
            var envelope=Json.Parse(line);
            var payload=Json.Obj(envelope,"payload");
            if(Json.Str(envelope,"type")!="event_msg"||Json.Str(payload,"type")!="token_count")return null;
            var limits=Json.Obj(payload,"rate_limits");
            if(limits==null||Json.Str(limits,"limit_id")!="codex")return null;
            DateTimeOffset time;
            if(!DateTimeOffset.TryParse(Json.Str(envelope,"timestamp"),CultureInfo.InvariantCulture,
                  DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out time))return null;
            var result=new UsageEvent{Utc=time.UtcDateTime,Plan=Json.Str(limits,"plan_type").ToUpperInvariant()};
            foreach(var key in new[]{"primary","secondary"}){
                var m=Window(Json.Obj(limits,key));
                if(m==null)continue;
                var delta=(m.Reset.Value.ToUniversalTime()-result.Utc).TotalMinutes;
                if(delta<0||delta>m.Minutes+5)continue;
                if(m.Minutes==300)result.Short=m;else result.Long=m;
            }
            return result.Short==null&&result.Long==null?null:result;
        }catch{return null;}
    }
    int Match(Meter baseline,Meter next){
        if(baseline==null||next==null||!baseline.Reset.HasValue||baseline.Reset.Value.ToUniversalTime()<=Utc)return 0;
        return baseline.Minutes==next.Minutes&&Math.Abs((baseline.Reset.Value-next.Reset.Value).TotalSeconds)<=2?1:-1;
    }
    internal bool Matches(Entry e){
        if(Plan==""||!String.Equals(e.Plan,Plan,StringComparison.OrdinalIgnoreCase))return false;
        int a=Match(e.Short,Short),b=Match(e.Long,Long);
        return a>=0&&b>=0&&(a+b)>0;
    }
    internal enum Decision { Apply, Ignore, NoBaseline, DifferentPlan, DifferentWindow, Ambiguous }
    internal Decision Evaluate(Entry current,IEnumerable<Entry> all,DateTime now){
        if(current==null||current.Busy||Utc<=current.LiveUtc||Utc<now.AddSeconds(-90)||Utc>now.AddSeconds(5)||
           (current.Checked.HasValue&&Utc<=current.Checked.Value.ToUniversalTime()))return Decision.Ignore;
        if(!current.Authorized||current.NeedsLogin||current.AccountClosed||current.Error!=""||!current.Checked.HasValue)
            return Decision.NoBaseline;
        if(Plan==""||!String.Equals(current.Plan,Plan,StringComparison.OrdinalIgnoreCase))return Decision.DifferentPlan;
        if(!Matches(current))return Decision.DifferentWindow;
        return all.Any(e=>e!=current&&Matches(e))?Decision.Ambiguous:Decision.Apply;
    }
}

internal sealed class QuotaWatch:IDisposable {
    readonly FileSystemWatcher watcher;
    readonly Timer timer;
    readonly object sync=new object();
    readonly HashSet<string> pending=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string,long> positions=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
    readonly Action<UsageEvent> deliver;
    readonly Action fault;
    readonly string root;
    readonly DateTime started=DateTime.UtcNow;
    bool scheduled,disposed;
    const int MaxTail=131072;
    static readonly Regex Rollout=new Regex(@"^\d{4}\\\d\d\\\d\d\\rollout-\d{4}-\d\d-\d\dT\d\d-\d\d-\d\d-[a-f0-9-]{36}(?:_[a-f0-9-]{36})?\.jsonl$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static readonly byte[] Marker=Encoding.ASCII.GetBytes("\"payload\":{\"type\":\"token_count\",");
    internal QuotaWatch(string sessions,Action<UsageEvent> onUpdate,Action onFault){
        root=Path.GetFullPath(sessions).TrimEnd('\\');
        if(!Directory.Exists(root)||IsLink(root)||IsLink(Path.GetDirectoryName(root)))throw new IOException();
        deliver=onUpdate;fault=onFault;
        timer=new Timer(Drain,null,Timeout.Infinite,Timeout.Infinite);
        watcher=new FileSystemWatcher(root,"rollout-*.jsonl"){IncludeSubdirectories=true,
            NotifyFilter=NotifyFilters.Size|NotifyFilters.LastWrite|NotifyFilters.FileName};
        watcher.Changed+=Changed;watcher.Created+=Changed;
        watcher.Error+=(s,e)=>fault();
        try{watcher.EnableRaisingEvents=true;}catch{Dispose();throw;}
    }
    static bool IsLink(string path){return (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0;}
    void Changed(object sender,FileSystemEventArgs args){
        if(String.IsNullOrEmpty(args.Name)||args.Name.Length>160||!Rollout.IsMatch(args.Name))return;
        lock(sync){
            if(disposed||pending.Count>=16)return;
            pending.Add(args.Name);
            if(!scheduled){scheduled=true;timer.Change(220,Timeout.Infinite);}
        }
    }
    void Drain(object state){
        string[] batch;
        lock(sync){
            if(disposed)return;
            batch=pending.ToArray();pending.Clear();
        }
        try{
            UsageEvent latest=null;
            foreach(var name in batch){
                try{
                    var u=ReadNew(name);
                    if(u!=null&&u.Utc>=started&&(latest==null||u.Utc>latest.Utc))latest=u;
                }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
            }
            if(latest!=null)deliver(latest);
        }catch{fault();}
        finally{
            lock(sync){
                if(!disposed&&pending.Count>0)timer.Change(220,Timeout.Infinite);
                else scheduled=false;
            }
        }
    }
    static bool IsUsage(byte[] bytes,int from,int end){
        if(end-from<80||end-from>16384||bytes[from]!='{')return false;
        int stop=Math.Min(from+192,end-Marker.Length);
        for(int i=from;i<=stop;i++){
            if(bytes[i]!=Marker[0])continue;
            int j=1;
            while(j<Marker.Length&&bytes[i+j]==Marker[j])j++;
            if(j==Marker.Length)return true;
        }
        return false;
    }
    UsageEvent ReadNew(string name){
        var file=Path.Combine(root,name);
        for(string p=file;!String.Equals(p,root,StringComparison.OrdinalIgnoreCase);p=Path.GetDirectoryName(p)){
            if(String.IsNullOrEmpty(p)||IsLink(p))return null;
        }
        if(IsLink(root)||IsLink(Path.GetDirectoryName(root)))return null;
        using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
            long size=stream.Length,offset;
            if(!positions.TryGetValue(name,out offset)||offset>size)offset=0;
            if(offset==size)return null;
            // 保留末尾未写完的记录，等下次追加。
            bool cut=size-offset>MaxTail;
            if(cut)offset=size-MaxTail;
            stream.Position=offset;
            var bytes=new byte[(int)(size-offset)];
            int count=0,n;
            while(count<bytes.Length&&(n=stream.Read(bytes,count,bytes.Length-count))>0)count+=n;
            int first=0;
            UsageEvent latest=null;
            for(int i=0;i<count;i++){
                if(bytes[i]!=10)continue;
                if(!cut&&IsUsage(bytes,first,i)){
                    var u=UsageEvent.Parse(Encoding.UTF8.GetString(bytes,first,i-first));
                    if(u!=null&&(latest==null||u.Utc>latest.Utc))latest=u;
                }
                first=i+1;cut=false;
            }
            if(positions.Count>64)positions.Clear();
            positions[name]=offset+first;
            return latest;
        }
    }
    public void Dispose(){
        lock(sync){if(disposed)return;disposed=true;pending.Clear();}
        timer.Dispose();watcher.Dispose();
    }
}
}
