using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace QuotaDesk {
internal sealed partial class Desk {
    QuotaWatch localWatch;
    readonly System.Collections.Generic.List<UsageEvent> held=new System.Collections.Generic.List<UsageEvent>();
    string watchedHome;
    Entry watchedRow;
    bool localReady,localEnabled=true;
    string watchLabel="";
    readonly DispatcherTimer localCheck=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromSeconds(12)};
    static string OffFile {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"QuotaDesk","local-usage.off");}}
    void InitLocal(){
        localEnabled=!File.Exists(OffFile);
        localReady=true;
        Btn("Manual").Click+=delegate{
            try{
                if(localEnabled){
                    Directory.CreateDirectory(Path.GetDirectoryName(OffFile));
                    if(!File.Exists(OffFile))using(File.Open(OffFile,FileMode.CreateNew,FileAccess.Write,FileShare.None)){}
                }else if(File.Exists(OffFile)){
                    if((File.GetAttributes(OffFile)&FileAttributes.ReparsePoint)!=0)throw new IOException();
                    File.Delete(OffFile);
                }
                localEnabled=!localEnabled;
            }catch{Notify("无法保存本地同步设置",true);return;}
            SyncLocal();
        };
        localCheck.Tick+=delegate{
            if(closing||busy)return;
            RecheckWindow();
            if(localEnabled&&localWatch!=null)localWatch.Rescan();
        };
        localCheck.Start();
        Win.Closed+=delegate{localCheck.Stop();StopLocal();};
        SyncLocal();
    }
    void LocalLabel(string title,bool live,string note){
        var button=Btn("Manual");
        if(title!=watchLabel){
            button.Content=Label(live?"activity":"hand",title,live?Green:Sub,12,15);
            Accessible(button,title);watchLabel=title;
        }
        button.ToolTip=note+(localEnabled?"\n点击停用本地同步。":"\n点击启用本地同步。");
    }
    void StopLocal(){
        var old=localWatch;localWatch=null;watchedHome=null;watchedRow=null;held.Clear();
        if(old!=null)old.Dispose();
    }
    void TrackRow(Entry current){
        if(watchedRow==current)return;
        if(watchedRow!=null&&watchedRow.Home!=current.Home)held.Clear();
        watchedRow=current;
        if(!current.Checked.HasValue||!current.Authorized||current.Error!="")
            LocalLabel("本地同步 · 等待",false,"当前账号缺少可核对的额度记录，请先刷新该行。");
        else LocalLabel("本地同步 · 开",true,"正在监听当前窗口，未收到新额度时保留上次记录。本地同步本身不联网。"+
            (current.LiveUtc==DateTime.MinValue?"":"\n上次本地更新  "+current.LiveUtc.ToLocalTime().ToString("MM/dd HH:mm:ss")));
    }
    void SyncLocal(){
        if(!localReady||closing)return;
        var current=activeProfiles.Count==1?real.FirstOrDefault(IsCurrent):null;
        if(!localEnabled||current==null){
            StopLocal();
            LocalLabel(localEnabled?"本地同步 · 等待":"本地同步 · 关",false,localEnabled?"已开启本地同步，等待识别唯一的当前窗口。":"本地同步已关闭。");
            return;
        }
        if(localWatch!=null&&watchedHome==current.Home){TrackRow(current);FlushLocal();return;}
        StopLocal();
        string home=current.Home;
        QuotaWatch owner=null;
        Action<Action> post=action=>{
            if(!Win.Dispatcher.HasShutdownStarted)Win.Dispatcher.BeginInvoke(DispatcherPriority.Background,action);
        };
        Action unavailable=()=>post(()=>{
            if(closing||localWatch!=owner)return;
            StopLocal();LocalLabel("本地同步 · 重试",false,"文件通知暂时不可用，将自动重新连接。");
        });
        try{
            DateTime since=DateTime.UtcNow;
            using(var proc=Desktop.Existing(Path.GetFileName(home),File.ReadAllText(LocalProfiles.Marker(home)))){
                if(proc==null)throw new IOException();
                since=proc.StartTime.ToUniversalTime();
            }
            owner=new QuotaWatch(Path.Combine(SharedHistory.IndexRoot(home,LocalProfiles.Default),"sessions"),evt=>{
                bool valid=VerifiedWindow(home,false);
                if(valid)evt.WindowOpened=since;
                post(()=>{
                    if(closing||owner!=localWatch||watchedHome!=home)return;
                    if(!valid){StopLocal();RecheckWindow();return;}
                    ReceiveLocal(evt);
                });
            },unavailable,since);
            localWatch=owner;watchedHome=home;
            TrackRow(current);
        }catch{StopLocal();LocalLabel("本地同步 · 重试",false,"本地事件暂时不可用，将自动重新连接。");}
    }
    void ReceiveLocal(UsageEvent evt){
        if(busy){
            if(held.Count>=32)held.RemoveAt(0);
            held.Add(evt);
            return;
        }
        ApplyLocal(evt);
    }
    void FlushLocal(){
        if(held.Count==0||closing||busy)return;
        var pending=held.OrderByDescending(x=>x.Utc).ToArray();held.Clear();
        foreach(var evt in pending)ApplyLocal(evt);
    }
#if QA
    internal void TestPending(Entry row,UsageEvent evt,Entry replacement){
        watchedHome=row.Home;TrackRow(row);
        active=new System.Threading.CancellationTokenSource();
        try{ReceiveLocal(evt);real[real.IndexOf(row)]=replacement;TrackRow(replacement);}
        finally{active.Dispose();active=null;}
        FlushLocal();
    }
    internal void SimulateLocal(Entry e,UsageEvent evt){
        watchedHome=e.Home;TrackRow(e);if(evt!=null)ApplyLocal(evt);
    }
#endif
    void ApplyLocal(UsageEvent evt){
        if(evt==null||busy||closing||activeProfiles.Count!=1)return;
        var row=real.FirstOrDefault(IsCurrent);
        if(row==null||row.Home!=watchedHome)return;
        string reason=null;
        switch(evt.Evaluate(row,real,DateTime.UtcNow)){
            case UsageEvent.Decision.Ignore:return;
            case UsageEvent.Decision.NoBaseline:reason="当前账号缺少可核对的额度记录。";break;
            case UsageEvent.Decision.DifferentPlan:reason="本地记录的套餐未提供或与当前账号不一致。";break;
            case UsageEvent.Decision.DifferentWindow:reason="本地记录与当前账号的重置时间未能匹配。";break;
            case UsageEvent.Decision.Ambiguous:reason="多个账号的重置时间相同，暂时无法确定归属。";break;
        }
        if(reason!=null){
            LocalLabel("本地同步 · 等待",false,reason+"已保留原值，等待下一条记录。可手动刷新当前账号。");
            return;
        }
        bool changed=Different(row.Short,evt.Short)||Different(row.Long,evt.Long);
        bool first=row.LiveUtc==DateTime.MinValue;
        if(changed)row.Windows=UsageWindow.Remember(null,row);
        row.LiveUtc=evt.Utc;
        if(evt.Short!=null)row.Short=evt.Short;
        if(evt.Long!=null)row.Long=evt.Long;
        RefreshDetailUsage(row,first||changed);
#if !QA
        if(first||changed){
            var update=row.UsageCopy();
            System.Threading.Tasks.Task.Run(()=>Snapshot.SaveUsage(update));
        }
#endif
        string stamp=evt.Utc.ToLocalTime().ToString("HH:mm:ss");
        LocalLabel("本地同步 · 开",true,"最近的本地额度事件  "+stamp+"\n仅更新当前窗口的额度，其他信息和账号由联网刷新更新。");
        if(!first&&!changed){
            Border item;
            if(rendered.TryGetValue(row,out item)&&item.Tag is TextBlock){
                var time=(TextBlock)item.Tag;
                time.Text="本地 "+stamp;time.ToolTip="本地额度更新  "+stamp;
            }
            return;
        }
        if(Get<ComboBox>("Filter").SelectedIndex!=0||sorting==2||sorting==3){Draw();return;}
        UpdateOne(row,row);Summary();
    }
    static bool Different(Meter before,Meter after){
        return after!=null&&(before==null||before.Reset!=after.Reset||before.Minutes!=after.Minutes||before.Left!=after.Left);
    }
}
}
