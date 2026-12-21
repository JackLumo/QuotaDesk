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
    internal DateTime? WindowOpened;
    internal Meter Short,Long;
    internal string Plan;
    static Meter Window(Map m){
        if(m==null)return null;
        var x=Meter.Parse(new Map{{"usedPercent",Json.Val(m,"used_percent")},{"windowDurationMins",Json.Val(m,"window_minutes")},{"resetsAt",Json.Val(m,"resets_at")}});
        return x!=null&&x.Reset.HasValue&&(x.Minutes==300||x.Minutes==10080)?x:null;
    }
    internal static UsageEvent Parse(string line){
        if(line==null||line.Length>16384)return null;
        try{return ParseEnvelope(Json.Parse(line));}catch{return null;}
    }
    internal static UsageEvent ParseEnvelope(Map envelope){
        try{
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
    // 未使用的周期可能先返回“查询时间 + 周期”，首次使用时才确定实际重置点。
    bool StartsWindow(Entry e,Meter before,Meter next,bool paired=false){
        if(before==null||next==null||!before.Reset.HasValue||!next.Reset.HasValue||
           !e.Checked.HasValue||before.Minutes!=next.Minutes||before.Left!=100||(!paired&&next.Left>=100))return false;
        DateTime check=e.Checked.Value.ToUniversalTime(),start=next.Reset.Value.ToUniversalTime().AddMinutes(-next.Minutes);
        return Math.Abs((before.Reset.Value.ToUniversalTime().AddMinutes(-before.Minutes)-check).TotalSeconds)<=90
            && start>=check.AddSeconds(-5)&&start<=Utc.AddSeconds(5);
    }
    internal bool Matches(Entry e){
        if(Plan==""||!String.Equals(e.Plan,Plan,StringComparison.OrdinalIgnoreCase))return false;
        int a=Match(e.Short,Short),b=Match(e.Long,Long);
        if(a<0&&b>0&&StartsWindow(e,e.Short,Short))a=0;
        if(b<0&&a>0&&StartsWindow(e,e.Long,Long))b=0;
        return a>=0&&b>=0&&(a+b)>0;
    }
    bool BothStarted(Entry e){
        if(!WindowOpened.HasValue||!String.Equals(e.Plan,Plan,StringComparison.OrdinalIgnoreCase)||
           !StartsWindow(e,e.Short,Short,true)||!StartsWindow(e,e.Long,Long,true)||
           (Short.Left>=100&&Long.Left>=100))return false;
        var opened=WindowOpened.Value;
        var five=Short.Reset.Value.ToUniversalTime().AddMinutes(-Short.Minutes);
        var week=Long.Reset.Value.ToUniversalTime().AddMinutes(-Long.Minutes);
        return e.Checked.Value.ToUniversalTime()>=opened.AddSeconds(-20)
            && five>=opened.AddSeconds(-2)&&week>=opened.AddSeconds(-2)
            && Math.Abs((five-week).TotalSeconds)<=2;
    }
    internal enum Decision { Apply, Ignore, NoBaseline, DifferentPlan, DifferentWindow, Ambiguous }
    internal Decision Evaluate(Entry current,IEnumerable<Entry> all,DateTime now){
        if(current==null||current.Busy||Utc<=current.LiveUtc||Utc>now.AddSeconds(5)||
           (WindowOpened.HasValue&&Utc<WindowOpened.Value)||
           Utc<now.AddSeconds(WindowOpened.HasValue?-21600:-90)||
           (Short!=null&&Short.Reset.Value.ToUniversalTime()<=now)||
           (Long!=null&&Long.Reset.Value.ToUniversalTime()<=now)||
           (current.Checked.HasValue&&Utc<=current.Checked.Value.ToUniversalTime()))return Decision.Ignore;
        if(!current.Authorized||current.NeedsLogin||current.AccountClosed||current.Error!=""||!current.Checked.HasValue)
            return Decision.NoBaseline;
        if(Plan==""||!String.Equals(current.Plan,Plan,StringComparison.OrdinalIgnoreCase))return Decision.DifferentPlan;
        bool anchored=Matches(current);
        if(!anchored&&!BothStarted(current)){
            if(Short!=null&&Long!=null&&Short.Left==100&&Long.Left==100&&
               StartsWindow(current,current.Short,Short,true)&&StartsWindow(current,current.Long,Long,true))
                return Decision.Ignore;
            return Decision.DifferentWindow;
        }
        return all.Any(e=>e!=current&&(Matches(e)||(!anchored&&BothStarted(e))))?Decision.Ambiguous:Decision.Apply;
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
    bool scanning;
    DateTime nextFull;
    const int MaxTail=1048576;
    static readonly Regex Rollout=new Regex(@"^\d{4}\\\d\d\\\d\d\\rollout-\d{4}-\d\d-\d\dT\d\d-\d\d-\d\d-[a-f0-9-]{36}(?:_[a-f0-9-]{36})?\.jsonl$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static readonly byte[] Marker=Encoding.ASCII.GetBytes("\"token_count\"");
    internal QuotaWatch(string sessions,Action<UsageEvent> onUpdate,Action onFault,DateTime? since=null){
        root=Path.GetFullPath(sessions).TrimEnd('\\');
        if(!Directory.Exists(root)||IsLink(root)||IsLink(Path.GetDirectoryName(root)))throw new IOException();
        deliver=onUpdate;fault=onFault;
        timer=new Timer(Drain,null,Timeout.Infinite,Timeout.Infinite);
        watcher=new FileSystemWatcher(root,"rollout-*.jsonl"){IncludeSubdirectories=true,
            NotifyFilter=NotifyFilters.Size|NotifyFilters.LastWrite|NotifyFilters.FileName};
        watcher.Changed+=Changed;watcher.Created+=Changed;watcher.Renamed+=Changed;
        watcher.Error+=(s,e)=>fault();
        if(since.HasValue&&since.Value<started)
            started=since.Value>started.AddHours(-6)?since.Value:started.AddHours(-6);
        try{
            watcher.EnableRaisingEvents=true;
            if(since.HasValue)Rescan();
        }catch{Dispose();throw;}
    }
    static bool IsLink(string path){return (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0;}
#if QA
    internal void TestMissedChange(){watcher.EnableRaisingEvents=false;}
#endif
    internal void Rescan(){
        lock(sync){
            if(disposed||scanning)return;
            scanning=true;
            ThreadPool.QueueUserWorkItem(Recover);
        }
    }
    void Recover(object state){
        try{
            if(IsLink(root)||IsLink(Path.GetDirectoryName(root)))return;
            var now=DateTime.UtcNow;
            var today=DateTime.Now.ToString(@"yyyy\\MM\\dd",CultureInfo.InvariantCulture);
            var yesterday=DateTime.Now.AddDays(-1).ToString(@"yyyy\\MM\\dd",CultureInfo.InvariantCulture);
            bool full=now>=nextFull;
            if(full)nextFull=now.AddMinutes(1);
            if(!full){
                string[] known;
                lock(sync)known=positions.Keys.ToArray();
                foreach(string name in known){
                    if(name.StartsWith(today,StringComparison.Ordinal)||name.StartsWith(yesterday,StringComparison.Ordinal))continue;
                    Queue(name);
                }
            }
            var files=new List<FileInfo>();
            var dirs=new Stack<string>();dirs.Push(root);
            int budget=6000;
            while(dirs.Count>0&&budget>0){
                var dir=dirs.Pop();
                lock(sync){if(disposed)return;}
                if(IsLink(dir))continue;
                var suffix=dir.Substring(root.Length);
                if(suffix.Length<11){
                    foreach(var child in Directory.EnumerateDirectories(dir).Take(budget).OrderBy(x=>x,StringComparer.Ordinal)){
                        if(--budget<=0)break;
                        var key=Path.GetFileName(child);
                        if(key.Length!=(dir==root?4:2)||!key.All(Char.IsDigit))continue;
                        var part=child.Substring(root.Length+1);
                        if(!full&&!today.StartsWith(part,StringComparison.Ordinal)&&!yesterday.StartsWith(part,StringComparison.Ordinal))continue;
                        if(!IsLink(child))dirs.Push(child);
                    }
                }else foreach(var file in new DirectoryInfo(dir).EnumerateFiles("rollout-*.jsonl")){
                    if(--budget<=0)break;
                    if(file.LastWriteTimeUtc<started||(file.Attributes&FileAttributes.ReparsePoint)!=0)continue;
                    string name=file.FullName.Substring(root.Length+1);
                    long read;
                    lock(sync)if(positions.TryGetValue(name,out read)&&read==file.Length)continue;
                    files.Add(file);
                }
            }
            foreach(var file in files.OrderByDescending(f=>f.LastWriteTimeUtc).Take(64))
                Queue(file.FullName.Substring(root.Length+1));
        }catch(IOException){}catch(UnauthorizedAccessException){}
        finally{lock(sync)scanning=false;}
    }
    void Changed(object sender,FileSystemEventArgs args){Queue(args.Name);}
    void Queue(string name){
        if(String.IsNullOrEmpty(name)||name.Length>160||!Rollout.IsMatch(name))return;
        lock(sync){
            if(disposed||pending.Count>=64)return;
            pending.Add(name);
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
            var found=new List<UsageEvent>();
            foreach(var name in batch){
                lock(sync)if(disposed)return;
                try{
                    var u=ReadNew(name);
                    if(u!=null&&u.Utc>=started)found.Add(u);
                }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
            }
            foreach(var u in found.OrderByDescending(x=>x.Utc)){
                lock(sync)if(disposed)return;
                deliver(u);
            }
        }catch{fault();}
        finally{
            lock(sync){
                if(!disposed&&pending.Count>0)timer.Change(220,Timeout.Infinite);
                else scheduled=false;
            }
        }
    }
    static bool IsUsage(byte[] bytes,int from,int end){
        if(end-from<80||end-from>16384)return false;
        int stop=Math.Min(from+1024,end-Marker.Length);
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
            lock(sync)if(!positions.TryGetValue(name,out offset)||offset>size)offset=0;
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
                    var u=UsageEvent.Parse(Encoding.UTF8.GetString(bytes,first,i-first).TrimStart('\uFEFF',' ','\t'));
                    if(u!=null&&(latest==null||u.Utc>latest.Utc))latest=u;
                }
                first=i+1;cut=false;
            }
            lock(sync){
                if(positions.Count>=256&&!positions.ContainsKey(name))positions.Remove(positions.Keys.First());
                positions[name]=offset+first;
            }
            return latest;
        }
    }
    public void Dispose(){
        lock(sync){if(disposed)return;disposed=true;pending.Clear();}
        timer.Dispose();watcher.Dispose();
    }
}
}
