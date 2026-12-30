using System;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Interop;

namespace QuotaDesk {
internal sealed partial class Desk {
    static readonly int[] Minutes={0,1,5,10,20,30,60};
    readonly DispatcherTimer autoTimer=new DispatcherTimer(DispatcherPriority.Background);
    int interval;
    bool confirming;
    string refreshFile;
    static string IntervalText(int minutes){
        return minutes==0?"关闭":minutes==60?"1 小时":minutes+" 分钟";
    }
    internal static int ReadMinutes(string path){
        if(String.IsNullOrEmpty(path))return 0;
        try{
            var f=new FileInfo(path);int value;
            if(f.Exists&&(f.Attributes&FileAttributes.ReparsePoint)==0&&f.Length<=8&&
                Int32.TryParse(File.ReadAllText(path).Trim(),NumberStyles.None,CultureInfo.InvariantCulture,out value)&&
                Minutes.Contains(value))return value;
        }catch{}
        return 0;
    }
    internal static void WritePreference(string path,string value){
        if(String.IsNullOrEmpty(path))return;
        string dir=Path.GetDirectoryName(path);
        Directory.CreateDirectory(dir);
        if((File.GetAttributes(dir)&FileAttributes.ReparsePoint)!=0)throw new IOException();
        var tmp=Path.Combine(dir,"pref-"+Guid.NewGuid().ToString("N")+".tmp");
        try{
            using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var output=new StreamWriter(stream))output.Write(value);
            if(File.Exists(path)){
                if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException();
                File.Replace(tmp,path,null);
            }else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    void InitAuto(){
#if !QA
        refreshFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"QuotaDesk","refresh-minutes.txt");
#endif
        var picker=Get<ComboBox>("AutoRefresh");
        foreach(int m in Minutes)picker.Items.Add(IntervalText(m));
        interval=ReadMinutes(refreshFile);
        picker.SelectedIndex=Array.IndexOf(Minutes,interval);
        picker.PreviewMouseWheel+=(s,e)=>{if(!picker.IsDropDownOpen)e.Handled=true;};
        picker.SelectionChanged+=delegate{
            if(picker.SelectedIndex<0)return;
            int selected=Minutes[picker.SelectedIndex];
            if(interval==selected)return;
            interval=selected;
            ArmTimer();
            try{
                WritePreference(refreshFile,interval.ToString(CultureInfo.InvariantCulture));
                Notify(interval==0?"已关闭定时刷新":"已设置每 "+IntervalText(interval)+" 联网刷新全部账号");
            }catch{Notify("已应用本次设置，无法保存到本机",true);}
        };
        autoTimer.Tick+=delegate{OnRefreshTick();};
        Win.Closed+=delegate{autoTimer.Stop();};
        ArmTimer();
    }
    void ArmTimer(){
        autoTimer.Stop();
        var menu=Get<ComboBox>("AutoRefresh");
        menu.ToolTip=interval==0?"定时联网刷新已关闭。添加或切换成功后仍会查询该账号一次。":
           "程序运行时，每 "+IntervalText(interval)+" 联网刷新全部账号。查询、切换或查看详情时跳过当轮。";
        if(interval==0||closing)return;
        autoTimer.Interval=TimeSpan.FromMinutes(interval);
        autoTimer.Start();
    }
    void OnRefreshTick(){
        if(interval==0||closing||busy||uninstalling||confirming||detailAccount!=null||tasksOpen||tokensOpen||real.Count==0||
           ComponentDispatcher.IsThreadModal||Get<ComboBox>("AutoRefresh").IsDropDownOpen||
           Get<ComboBox>("Filter").IsDropDownOpen)return;
        Run(real.ToList(),false,"定时刷新");
    }
#if QA
    internal Func<string,string,MessageBoxResult> TestConfirm;
#endif
    MessageBoxResult Confirm(string message,string title,MessageBoxButton buttons,MessageBoxImage image,MessageBoxResult initial=MessageBoxResult.None){
#if QA
        if(TestConfirm!=null)return TestConfirm(title,message);
#endif
        confirming=true;
        try{return MessageBox.Show(Win,message,title,buttons,image,initial);}
        finally{confirming=false;}
    }
    void AfterSwitch(Entry target,bool restarted,string notice){
        if(!restarted||closing||busy||target==null||!real.Contains(target))return;
        Run(new List<Entry>{target},false,"切换后刷新",notice);
    }
#if QA
    internal void TickForTest(){OnRefreshTick();}
    internal void AfterSwitchForTest(Entry row,bool success){AfterSwitch(row,success,"");}
    internal double ArmedMinutes {get{return autoTimer.IsEnabled?autoTimer.Interval.TotalMinutes:0;}}
    internal bool LocalDefault {get{return localEnabled;}}
    internal void TestPreferences(string path){refreshFile=path;}
#endif
}
}
