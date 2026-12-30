using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Automation;
using System.Xml;

namespace QuotaDesk {
internal sealed partial class Desk {
    const string Blue="#2369ED", Sub="#647995", Navy="#142B49", Green="#06745C", Mint="#DCF5E9";
    bool cardMode, shortWindow;
    int sizeGroup;
    readonly int[] tabs={0,1,2,3,8};
    readonly string[] names={"AllFilter","GoodFilter","LowFilter","OtherFilter","CardsFilter"};
    readonly string[] titles={"全部账号","额度充足","低额度","需关注","有重置卡"};
    readonly string[] tabIcons={"people","ok","low","warn","tickets"};
    readonly string[] tabColors={Blue,"#008966","#C46D11","#D23E54","#6654DA"};
    readonly HashSet<string> activeProfiles=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    bool IsCurrent(Entry e){return e.Home!=null&&activeProfiles.Contains(e.Home);}
    int markerGeneration;
    static bool VerifiedWindow(string home){return VerifiedWindow(home,true);}
    static bool VerifiedWindow(string home,bool visible){
        try{
            if(string.IsNullOrEmpty(home))return false;
            var stamp=new FileInfo(LocalProfiles.Marker(home));
            if(!stamp.Exists||stamp.Length>100||(stamp.Attributes&FileAttributes.ReparsePoint)!=0)return false;
            using(var proc=Desktop.Existing(Path.GetFileName(home),File.ReadAllText(stamp.FullName)))
                return proc!=null&&!proc.HasExited&&(!visible||proc.MainWindowHandle!=IntPtr.Zero);
        }catch{return false;}
    }
    void ReadLocalMarkers(){
        markerGeneration++;
        activeProfiles.Clear();
        foreach(var row in real)if(VerifiedWindow(row.Home,false))activeProfiles.Add(row.Home);
    }
    async void RecheckWindow(){
        int generation=++markerGeneration;
        var homes=real.Select(x=>x.Home).ToArray();
        var found=await Task.Run(()=>homes.Where(home=>VerifiedWindow(home,false)).ToArray());
        if(generation!=markerGeneration||busy||closing)return;
        if(!activeProfiles.SetEquals(found)){activeProfiles.Clear();activeProfiles.UnionWith(found);Draw();}
        SyncLocal();
    }
#if QA
    internal void SimulateWindow(Entry row){
        activeProfiles.Clear();if(row!=null)activeProfiles.Add(row.Home);Draw();
    }
#endif
    static BitmapSource Bitmap(string resource){
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(resource)){
            var bmp=new BitmapImage();bmp.BeginInit();bmp.CacheOption=BitmapCacheOption.OnLoad;
            bmp.StreamSource=stream;bmp.EndInit();bmp.Freeze();return bmp;
        }
    }
    static Dictionary<string,Geometry> LoadIcons(){
        var paths=new Dictionary<string,Geometry>();
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Icons.svg"))
        using(var xml=XmlReader.Create(s,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null})){
            string id=null;
            while(xml.Read()){
                if(xml.NodeType!=XmlNodeType.Element)continue;
                if(xml.LocalName=="symbol")id=xml.GetAttribute("id");
                else if(xml.LocalName=="path"&&id!=null){
                    var path=Geometry.Parse(xml.GetAttribute("d"));path.Freeze();paths.Add(id,path);id=null;
                }
            }
        }
        return paths;
    }
    static readonly Dictionary<string,Geometry> icons=LoadIcons();
    static LinearGradientBrush Gradient(string a,string b,double angle=0){
        return new LinearGradientBrush(((SolidColorBrush)Ink(a)).Color,((SolidColorBrush)Ink(b)).Color,angle);
    }
    static StackPanel Line(){return new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};}
    static Border Chip(string s,string fg,string bg){
        return new Border{CornerRadius=new CornerRadius(5),Background=Ink(bg),Padding=new Thickness(6,1,6,2),
            Child=Text(s,11.5,fg,true),VerticalAlignment=VerticalAlignment.Center};
    }
    static Border Signal(double size,string color){
        return new Border{Height=size,Width=size,Background=Ink(color),CornerRadius=new CornerRadius(size),VerticalAlignment=VerticalAlignment.Center};
    }
    int SizeGroup(){double w=Win.ActualWidth>0?Win.ActualWidth:Win.Width;
        return w<1100?0:w<1210?1:w<1350?2:3;}
    bool ShortWindow(){return (Win.ActualHeight>0?Win.ActualHeight:Win.Height)<880;}
    Panel ItemsPanel(){return cardMode?(Panel)Get<UniformGrid>("Tiles"):Get<StackPanel>("Rows");}
    Border ItemView(Entry e){return cardMode?Card(e):Row(e);}
    void InitSky(){
        Get<Border>("Banner").Background=new ImageBrush(Bitmap("Lake.png")){Stretch=Stretch.Fill};
        var balloon=Get<Image>("Balloon");balloon.Source=Bitmap("Balloon.png");
        if(SystemParameters.ClientAreaAnimation){
            var move=new TranslateTransform();balloon.RenderTransform=move;
            move.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(1,-4,TimeSpan.FromSeconds(3.8)){
                AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}});
        }
        Get<ContentControl>("Manual").Content=Label("activity","本地同步 · 开",Green,12,15);
        Get<ContentControl>("EmptyIcon").Content=Glyph("people",Blue,35);
        Btn("Add").Background=Gradient("#3986FF","#2363EE",20);
        Btn("First").Content=Label("plus","添加第一个账号","#FFFFFF");
        Btn("Cancel").Content=Label("close","取消", "#BF4051");
        Btn("VisibleOnly").Content=Label("refresh","刷新筛选结果",Blue,12,14);
        Btn("ListMode").Click+=delegate{SetMode(false);};Btn("GridMode").Click+=delegate{SetMode(true);};
        Btn("CardSort").Content=Glyph("sortCard",Blue,18);
        Btn("CardSort").Click+=delegate{
            var owner=Btn("CardSort");var menu=new ContextMenu{PlacementTarget=owner,Placement=PlacementMode.Bottom};
            var options=new[]{"账号编号","查询时间","短周期剩余","长周期剩余","积分","重置卡"};
            for(int i=0;i<options.Length;i++){
                int k=i;
                var item=new MenuItem{Header=options[i],Icon=Glyph(k==sorting?(descending?"down":"up"):"sort",k==sorting?Blue:Sub,15)};
                item.Click+=(s,a)=>Sort(k);menu.Items.Add(item);
            }
            menu.IsOpen=true;
        };
        for(int i=0;i<tabs.Length;i++){
            int f=tabs[i];var b=Btn(names[i]);b.ToolTip=f==0?"显示全部账号，清空搜索":f==2?"任一可用周期的剩余额度不超过 20%":"再次点击取消筛选";
            b.Click+=(s,a)=>{
                if(busy)return;
                var filter=Get<ComboBox>("Filter");
                if(f==0)Get<TextBox>("Search").Clear();
                filter.SelectedIndex=filter.SelectedIndex==f?0:f;Top();
            };
        }
    }
    void SetMode(bool cards){
        if(busy||cardMode==cards)return;
        cardMode=cards;Draw();Top();Fade(ItemsPanel());
    }
    void ResizePanels(){
        sizeGroup=SizeGroup();shortWindow=ShortWindow();
        var body=Get<Grid>("MainPanel");int pad=sizeGroup==0?15:sizeGroup==1?22:32;
        body.Margin=new Thickness(pad,0,pad,shortWindow?10:17);
        var main=body.RowDefinitions;
        main[0].Height=new GridLength(shortWindow?68:80);main[1].Height=new GridLength(shortWindow?148:181);
        main[2].Height=new GridLength(shortWindow?15:20);
        var bar=Get<Grid>("AccountBox").RowDefinitions;
        bar[0].Height=new GridLength(shortWindow?63:73);
        bar[1].Height=new GridLength(cardMode?0:shortWindow?38:43);
        bar[3].Height=new GridLength(shortWindow?39:45);
        Get<Image>("Balloon").Height=shortWindow?79:94;
        Get<UniformGrid>("Tiles").Columns=sizeGroup>=3?3:2;
        Btn("GoodFilter").Visibility=sizeGroup==0?Visibility.Collapsed:Visibility.Visible;
        Get<Border>("TableHead").Visibility=cardMode?Visibility.Collapsed:Visibility.Visible;
    }
    void ApplyLayout(){
        ResizePanels();
        var rows=Get<StackPanel>("Rows");var tiles=Get<UniformGrid>("Tiles");
        rows.Visibility=cardMode?Visibility.Collapsed:Visibility.Visible;
        tiles.Visibility=cardMode?Visibility.Visible:Visibility.Collapsed;
        if(cardMode)rows.Children.Clear();else tiles.Children.Clear();
        Get<ScrollViewer>("ListScroll").Background=cardMode?Ink("#F6F9FD"):Brushes.White;
        foreach(var id in new[]{"ListMode","GridMode"}){
            bool list=id=="ListMode", chosen=list!=cardMode;
            var b=Btn(id);b.IsEnabled=!busy;b.Background=chosen?Brushes.White:Brushes.Transparent;
            b.Content=Glyph(list?"list":"grid",chosen?Blue:Sub,18);Accessible(b,list?"列表视图":"卡片视图");
        }
        Btn("CardSort").Visibility=cardMode?Visibility.Visible:Visibility.Collapsed;Btn("CardSort").IsEnabled=!busy;
        Btn("Refresh").Visibility=busy?Visibility.Collapsed:Visibility.Visible;
        bool mask=Get<CheckBox>("Mask").IsChecked==true;
        Get<CheckBox>("Mask").Content=Label(mask?"hidden":"eye",mask?"显示邮箱":"隐藏邮箱","#516785",13,17);
    }
    void Summary(){
        var filter=Get<ComboBox>("Filter");int f=filter.SelectedIndex;
        string[] vals={real.Count.ToString(),real.Count(x=>x.State==1).ToString(),real.Count(x=>x.State==2).ToString(),
            real.Count(x=>x.State==3).ToString(),real.All(x=>x.Cards==null)?"—":real.Count(x=>x.HasCards).ToString()};
        for(int i=0;i<names.Length;i++){
            var b=Btn(names[i]);bool hot=f==tabs[i];
            b.IsEnabled=!busy;b.BorderBrush=hot?Ink(Blue):Brushes.Transparent;
            var line=Line();var caption=Label(tabIcons[i],titles[i],hot?Blue:"#586C84",sizeGroup<2?12:13,16,hot?Blue:tabColors[i]);
            var count=Chip(vals[i],hot?Blue:Sub,hot?"#E6F0FF":"#F0F3F8");
            count.Margin=new Thickness(6,0,0,0);line.Children.Add(caption);line.Children.Add(count);b.Content=line;
            b.Margin=new Thickness(0,0,sizeGroup<2?11:sizeGroup==2?14:22,0);Accessible(b,titles[i]+" "+vals[i]);
        }
        var unknown=real.Count(x=>x.Cards==null);
        Btn("CardsFilter").ToolTip="有重置卡的账号。未返回数量 "+unknown+" 个。";
        string extra=!tabs.Contains(f)&&f>=0?((ComboBoxItem)filter.SelectedItem).Content.ToString():"";
        filter.ToolTip=extra==""?"更多筛选":extra+"，点全部账号取消";
        Txt("Count").Text=(extra==""?"":extra+"  ·  ")+(ItemsPanel().Children.Count<real.Count?ItemsPanel().Children.Count+" / ":"")+real.Count+" 个账号";
        var now=real.FirstOrDefault(IsCurrent);
        if(!busy||!heroInitialized||displayedProfile!=now)DrawHero(now);
    }
    Entry displayedProfile;
    bool heroInitialized;
    static string DateLabel(Entry e){
        if(e.BillingPending)return "查询订阅中…";
        if(e.Billing==null||String.IsNullOrEmpty(e.Billing.Date))return e.LegacyCache?"刷新查看订阅日期":"订阅日期未取得";
        var d=e.Billing.Date;
        string day=d.Length>=10?d.Substring(0,10).Replace("-","/"):d;
        return (e.Billing.Kind=="本期有效至"?"本期至":e.Billing.Kind)+" "+day;
    }
    void DrawHero(Entry e){
        displayedProfile=e;heroInitialized=true;
        var box=Get<StackPanel>("Hero");box.Children.Clear();
        var rings=Get<UniformGrid>("Rings");rings.Children.Clear();
        box.ToolTip=null;
        var title=Line();
        var label=Label("screen",e==null?"Codex 桌面版":"当前 Codex 账号",e==null?Sub:Green,13,18);
        title.Children.Add(label);
        if(e!=null&&e.Plan!=""){
            var badge=Chip(e.Plan=="PLUS"?"Plus":e.Plan,Blue,"#EEFFFFFF");badge.Margin=new Thickness(10,0,0,0);title.Children.Add(badge);
        }
        if(e!=null&&e.Stale){
            var last=Chip("上次记录","#98540B","#FFF4DE");last.Margin=new Thickness(8,0,0,0);
            last.ToolTip=e.RefreshWarning;title.Children.Add(last);
        }
        box.Children.Add(title);
        var name=new DockPanel{HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,8,0,11)};
        if(e!=null){
            var copy=CopyAction(e);DockPanel.SetDock(copy,Dock.Right);copy.Background=Ink("#9AFFFFFF");copy.Margin=new Thickness(8,0,0,0);name.Children.Add(copy);
        }
        var email=Text(e==null?(real.Count==0?"欢迎使用额度管家":"未识别当前窗口"):Address(e,Get<CheckBox>("Mask").IsChecked==true),sizeGroup<=1?20:25,"#0C294E",true);
        email.Name="HeroEmail";name.Children.Add(e==null?(FrameworkElement)email:AccountLink(e,email));box.Children.Add(name);
        if(e==null)box.Children.Add(Text(real.Count==0?"添加账号后即可查看额度。":"用「切换并重启」打开后显示当前账号。",12,"#416184"));
        else{
            var meta=Line();
            if(e.Plan=="PLUS"){
                var date=Label("calendar",DateLabel(e),"#416184",12,15);
                date.ToolTip=e.Billing==null?"请刷新核对":e.Billing.Advice();date.Margin=new Thickness(0,0,14,0);meta.Children.Add(date);
            }
            var cards=Label("tickets",e.Cards==null?"重置卡未返回":e.Cards.Count+" 张重置卡","#416184",12,15);
            cards.ToolTip=e.Cards==null?"请手动刷新":e.Cards.Details();
            meta.Children.Add(cards);box.Children.Add(meta);
            box.ToolTip="由此配置启动的客户端正在运行。实际身份以 Codex 头像为准。";
        }
        rings.Children.Add(QuotaLink(e,false,Ring(e==null?null:e.Short,false)));
        rings.Children.Add(QuotaLink(e,true,Ring(e==null?null:e.Long,true)));
    }
    FrameworkElement Ring(Meter meter,bool weekly){
        var box=Line();var dial=new Grid{Height=100,Width=100};
        double value=meter==null?0:meter.Left;
        string color=value<=20?"#F6A22D":weekly?"#0AB7A4":"#307EFF";
        var drawing=new DrawingVisual();
        using(var dc=drawing.RenderOpen()){
            for(int i=0;i<52;i++){
                double a=i*Math.PI/26,x=Math.Sin(a),y=-Math.Cos(a);
                var pen=new Pen(Ink(i<value*.52?color:"#D7E4F1"),3.1){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
                dc.DrawLine(pen,new Point(50+x*46,50+y*46),new Point(50+x*37,50+y*37));
            }
        }
        var img=new DrawingImage(drawing.Drawing);img.Freeze();
        dial.Children.Add(new Image{Source=img,Margin=new Thickness(2)});
        var num=Text(meter==null?"—":value.ToString("0.#",CultureInfo.InvariantCulture)+"%",value%1==0?24:20,Navy,true);
        num.HorizontalAlignment=HorizontalAlignment.Center;num.ToolTip=null;dial.Children.Add(num);
        int size=sizeGroup==0?57:sizeGroup==1?66:shortWindow?74:82;
        box.Children.Add(new Viewbox{Width=size,Height=size,Child=dial,Margin=new Thickness(0,0,sizeGroup<2?7:12,0)});
        var desc=Stack();desc.Margin=new Thickness(0);
        desc.Children.Add(Text((meter==null||meter.Minutes==0?(weekly?"长周期":"短周期"):meter.Period)+"剩余",sizeGroup<2?12:14,Navy,true));
        var reset=Text(meter==null?"暂无数据":ResetText(meter),sizeGroup<2?11:12,"#516B8B");
        reset.Name=weekly?"WeeklyReset":"ShortReset";
        reset.ToolTip=meter==null?null:ResetTip(meter);
        reset.Margin=new Thickness(0,6,0,0);desc.Children.Add(reset);box.Children.Add(desc);
        box.HorizontalAlignment=HorizontalAlignment.Center;
        return box;
    }
}
}
