using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Windows.Automation;
using System.Globalization;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Diagnostics;

namespace QuotaDesk {
internal sealed partial class Desk {
    int sorting=-1,toastId;
    bool descending;
    Action<string> toClipboard=address=>Clipboard.SetText(address,TextDataFormat.UnicodeText);
    internal Action<string> CopySink {set{toClipboard=value;}}
    static FrameworkElement Glyph(string icon,string color,int size){
        var path=new System.Windows.Shapes.Path{Data=icons[icon],Stroke=Ink(color),StrokeThickness=icon=="more"?4.2:2,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round};
        var canvas=new Canvas{Height=24,Width=24};canvas.Children.Add(path);
        return new Viewbox{Height=size,Width=size,Child=canvas,Tag=icon,VerticalAlignment=VerticalAlignment.Center};
    }
    static StackPanel Label(string icon,string title,string color,double size=13,int width=16,string iconColor=null){
        var box=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        var glyph=Glyph(icon,iconColor??color,width);glyph.Margin=new Thickness(0,0,7,0);box.Children.Add(glyph);
        var text=Text(title,size,color,true);text.ToolTip=null;box.Children.Add(text);return box;
    }
    static void Accessible(Button b,string name){
        AutomationProperties.SetName(b,name);
    }

    void Columns(Grid g){
        var widths=sizeGroup==0?new[]{26,-94,18,18,-54,-80,-177}:
                   sizeGroup==1?new[]{25,-102,18,18,-60,-94,-180}:new[]{24,-115,18,18,-72,-112,-182};
        foreach(int w in widths)g.ColumnDefinitions.Add(new ColumnDefinition{
            Width=w<0?new GridLength(-w):new GridLength(w,GridUnitType.Star)});
    }
    void Headers(){
        var h=Get<Grid>("Head");h.Children.Clear();h.ColumnDefinitions.Clear();Columns(h);
        bool five=real.Any(x=>x.Short!=null)&&real.All(x=>x.Short==null||x.Short.Minutes==300);
        bool week=real.Any(x=>x.Long!=null)&&real.All(x=>x.Long==null||x.Long.Minutes==10080);
        string[] title={"账号与订阅","状态",five?"5 小时剩余":"短周期剩余",week?"7 天剩余":"长周期剩余","积分","重置卡","操作"};
        string[] symbols={"mail","activity","clock","calendar","wallet","tickets"};
        for(int i=0;i<title.Length;i++){
            int col=i;bool sorted=sorting==col;
            if(col==6){
                var label=Text(title[i],12,"#556A72",true);label.HorizontalAlignment=HorizontalAlignment.Center;Cell(h,label,i);continue;
            }
            var pair=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
            if(sizeGroup>1){
                var symbol=Glyph(symbols[i],sorted?Blue:Sub,14);symbol.Margin=new Thickness(0,0,5,0);pair.Children.Add(symbol);
            }
            var txt=Text(title[i],12,sorted?"#2369ED":"#536B73",true);txt.ToolTip=null;pair.Children.Add(txt);
            var arrow=Glyph(sorted?(descending?"down":"up"):"sort",sorted?"#2369ED":"#8397A1",14);
            arrow.Margin=new Thickness(4,0,0,0);pair.Children.Add(arrow);
            var order=new Button{Style=(Style)Win.FindResource("icon"),HorizontalAlignment=HorizontalAlignment.Left,Content=pair,
                Padding=new Thickness(4,4,4,4),Margin=new Thickness(-4,0,0,0),IsEnabled=!busy,ToolTip="按"+(i==0?"编号":i==1?"查询时间":title[i])+"排序，第三次点击还原"};
            Accessible(order,title[i]+"排序");
            order.Click+=(s,a)=>Sort(col);
            Cell(h,order,i);
        }
    }
    void Sort(int col){
        if(busy)return;
        if(sorting!=col){sorting=col;descending=false;}
        else if(!descending)descending=true;
        else {sorting=-1;descending=false;}
        Draw();Top();
    }
    double? Value(Entry x){
        double n;
        switch(sorting){
            case 1:return x.Attempted.HasValue?(double?)x.Attempted.Value.Ticks:null;
            case 2:return x.Short==null?(double?)null:x.Short.Left;
            case 3:return x.Long==null?(double?)null:x.Long.Left;
            case 4:return double.TryParse(x.Credits,NumberStyles.Float,CultureInfo.InvariantCulture,out n)?n:(double?)null;
            case 5:return x.Cards==null?(double?)null:x.Cards.Count;
            default:return x.Index;
        }
    }
    internal IEnumerable<Entry> Showing(){
        var visible=real.Where(Visible);
        if(sorting<0)return visible;
        return visible.OrderBy(x=>!Value(x).HasValue).ThenBy(x=>(descending?-1d:1d)*Value(x).GetValueOrDefault()).ThenBy(x=>x.Index);
    }
    void Top(){Get<ScrollViewer>("ListScroll").ScrollToTop();}
    void ResetFilter(){
        if(busy)return;
        Get<TextBox>("Search").Clear();
        Get<ComboBox>("Filter").SelectedIndex=0;Top();
    }
    static void Fade(UIElement panel){
        if(SystemParameters.ClientAreaAnimation)panel.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0.45,1,TimeSpan.FromMilliseconds(140)));
    }
    void DismissNotice(){
        toastId++;Get<Border>("Toast").Visibility=Visibility.Collapsed;Txt("ToastText").Text="";
    }
    async void Notify(string msg,bool error=false){
        var n=++toastId;
        var toast=Get<Border>("Toast");toast.Background=Ink(error?"#963A42":"#192C48");
        Txt("ToastText").Text=msg;
        toast.Visibility=Visibility.Visible;Fade(toast);
        await Task.Delay(error?4500:1700);
        if(n==toastId&&!closing)toast.Visibility=Visibility.Collapsed;
    }
    internal static bool CanCopy(Entry e){return !String.IsNullOrWhiteSpace(e.Email)&&e.Email.IndexOf('@')>0&&!e.Email.Any(Char.IsControl);}
    async void CopyEmail(Entry e,Button trigger){
        if(!CanCopy(e))return;
        for(int i=0;;i++){
            bool retry=false;
            try{toClipboard(e.Email.Trim());}
            catch(ExternalException){retry=true;}
            catch{Notify("无法写入剪贴板，请重试",true);return;}
            if(!retry)break;
            if(i>=2){Notify("剪贴板正忙，请再试一次",true);return;}
            await Task.Delay(90);if(closing)return;
        }
        Notify("已复制 "+e.Index.ToString("00")+" 号账号的完整邮箱");
        if(trigger!=null){
            var old=trigger.Content;
            if(trigger.Tag as string=="copied")return;
            trigger.Tag="copied";trigger.Content=Glyph("check","#058060",16);
            await Task.Delay(1350);
            if(!closing){trigger.Tag=null;trigger.Content=old;}
        }
    }
    Button CopyAction(Entry e){
        var b=new Button{Style=(Style)Win.FindResource("icon"),Content=Glyph("copy","#8094B1",16),Width=26,Height=26,
            Name="CopyEmail",ToolTip="复制完整邮箱",Padding=new Thickness(3),VerticalAlignment=VerticalAlignment.Center,
            IsEnabled=CanCopy(e),Visibility=CanCopy(e)?Visibility.Visible:Visibility.Collapsed};
        Accessible(b,"复制完整邮箱");b.Click+=(s,a)=>CopyEmail(e,b);return b;
    }
    string Address(Entry e,bool mask){
        if(!CanCopy(e))return "账号 "+e.Index.ToString("00");
        int at=e.Email.LastIndexOf('@');
        return mask?e.Email.Substring(0,Math.Min(at,2))+"•••"+e.Email.Substring(at):e.Email;
    }

    static readonly string[][] lands={
        new[]{"#62A6FF","#DDF7FF","#84BBEF","#458BE7","#1355BD","#173D89"},
        new[]{"#3ABCD0","#E7FFDF","#77D7BC","#23B69F","#058784","#05676C"},
        new[]{"#FF9568","#FFF1C1","#FFAE6C","#FC8255","#D3494B","#8B374D"},
        new[]{"#7279EB","#FFE0FC","#BA9DF8","#9078E9","#6256C7","#43368C"},
        new[]{"#FA92AD","#FFF0E1","#FFABC2","#F4749D","#CE5686","#863C73"}};
    static readonly ImageSource[] avatars=new ImageSource[5];
    static ImageSource Landscape(int index){
        int k=Math.Max(0,index-1)%5;
        if(avatars[k]!=null)return avatars[k];
        var p=lands[k];var d=new DrawingVisual();
        using(var dc=d.RenderOpen()){
            dc.PushClip(new RectangleGeometry(new Rect(0,0,64,64),19,19));
            dc.DrawRectangle(Gradient(p[0],p[1],90),null,new Rect(0,0,64,64));
            if(k%2==1)dc.PushTransform(new ScaleTransform(-1,1,32,32));
            dc.DrawEllipse(Ink("#FFF9DA"),null,new Point(k==2?31:46,k==3?16:22),k==2?12:7,k==2?12:7);
            dc.DrawGeometry(Ink(p[2]),null,Geometry.Parse("M0 35L10 27L18 33L30 21L39 31L46 26L64 38V64H0Z"));
            if(k==0)dc.DrawGeometry(Brushes.White,null,Geometry.Parse("M15 34L30 21L37 29L32 27L31 30L28 27Z"));
            dc.DrawGeometry(Ink(p[3]),null,Geometry.Parse("M0 26L15 33L29 40Q49 32 64 34V64H0Z"));
            dc.DrawGeometry(Ink(p[4]),null,Geometry.Parse("M0 37Q10 33 37 47L54 38L64 35V64H0Z"));
            dc.DrawGeometry(Ink(p[5]),null,Geometry.Parse("M0 64L0 51L16 47L31 53L52 42L64 40V64Z"));
            dc.DrawGeometry(null,new Pen(Ink(p[5]),1.4),Geometry.Parse("M12 17Q15 17 16 19Q17 16 20 16M20 12Q22 12 23 13Q24 11 27 11"));
            if(k%2==1)dc.Pop();dc.Pop();
        }
        var source=new DrawingImage(d.Drawing);source.Freeze();avatars[k]=source;return source;
    }
    Button AccountLink(Entry e,TextBlock address){
        var link=new Button{Name="DetailButton",Content=address,Style=(Style)Win.FindResource("accountLink"),
            IsEnabled=!busy,ToolTip="查看账号详情"};
        Accessible(link,"查看账号详情，"+address.Text);
        link.Click+=(s,a)=>Details(e,link);
        return link;
    }
    Grid Account(Entry e,bool mask,bool inDetails=false){
        var box=new Grid{Margin=new Thickness(0,0,7,0),VerticalAlignment=VerticalAlignment.Center};
        box.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});box.ColumnDefinitions.Add(new ColumnDefinition());
        int size=inDetails?46:sizeGroup<2?36:42;
        var avatar=new Grid{Width=size,Height=size,Margin=new Thickness(0,0,sizeGroup<2?7:12,0),ToolTip="账号编号 "+e.Index.ToString("00")};
        avatar.Children.Add(new Image{Source=Landscape(e.Index)});
        if(IsCurrent(e)){
            var on=Signal(14,"#11BE8D");on.BorderBrush=Brushes.White;on.BorderThickness=new Thickness(2);
            on.HorizontalAlignment=HorizontalAlignment.Right;on.VerticalAlignment=VerticalAlignment.Bottom;on.Margin=new Thickness(0,0,-2,-2);avatar.Children.Add(on);
        }
        if(inDetails)Cell(box,avatar,0);
        else {
            var link=new Button{Name="AvatarButton",Content=avatar,Style=(Style)Win.FindResource("accountLink"),
                Margin=avatar.Margin,IsEnabled=!busy,ToolTip="查看账号 "+e.Index.ToString("00")+" 的详情"};
            avatar.Margin=new Thickness(0);avatar.ToolTip=null;
            Accessible(link,"查看账号 "+e.Index.ToString("00")+" 的详情");
            link.Click+=(s,a)=>Details(e,link);
            Cell(box,link,0);
        }
        var stack=Stack();stack.Margin=new Thickness(0);
        var line=new DockPanel{LastChildFill=true,HorizontalAlignment=HorizontalAlignment.Left};
        if(!inDetails){var copy=CopyAction(e);DockPanel.SetDock(copy,Dock.Right);line.Children.Add(copy);}
        var email=Text(Address(e,mask),inDetails?16:sizeGroup<2?13:14.5,Navy,true);email.Name="Address";
        line.Children.Add(inDetails?(FrameworkElement)email:AccountLink(e,email));stack.Children.Add(line);
        var plan=new DockPanel{Margin=new Thickness(0,3,0,0)};
        bool plus=e.Plan=="PLUS";
        var badge=Chip(plus?"Plus":e.Plan==""?"套餐未知":e.Plan,Blue,"#EAF1FF");
        badge.Margin=new Thickness(0,0,7,0);DockPanel.SetDock(badge,Dock.Left);plan.Children.Add(badge);
        string sub=plus?DateLabel(e):!mask&&e.Workspace!=""?e.Workspace:"账号 "+e.Index.ToString("00");
        var text=Text(sub,!inDetails&&sizeGroup<2?11:12,Sub);text.Name="PlanDate";
        if(plus)text.ToolTip=e.BillingPending?"正在查询会员日期":e.Billing!=null?e.Billing.Advice():"请手动刷新或核对账单。";
        plan.Children.Add(text);stack.Children.Add(plan);Cell(box,stack,1);return box;
    }
    static string ResetText(Meter m,bool full=false){
        if(!m.Reset.HasValue)return "重置时间未知";
        return m.Reset.Value.ToString(full?"yyyy/MM/dd HH:mm":"MM/dd HH:mm",CultureInfo.InvariantCulture)+" 重置";
    }
    static string ResetTip(Meter m){
        return m.Reset.HasValue?m.Reset.Value.ToString("yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture)+" 重置（本地时间）":"未返回重置时间";
    }
    static string Amount(Meter m){
        return m.Left.ToString("0.#",CultureInfo.InvariantCulture)+"%";
    }
    FrameworkElement QuotaLink(Entry row,bool weekly,FrameworkElement content){
        var meter=row==null?null:weekly?row.Long:row.Short;
        if(meter==null)return content;
        var link=new Button{Name=weekly?"WeeklyQuota":"ShortQuota",Content=content,
            Style=(Style)Win.FindResource("icon"),HorizontalContentAlignment=HorizontalAlignment.Stretch,
            VerticalAlignment=VerticalAlignment.Center,Padding=new Thickness(0),IsEnabled=!busy,
            Margin=content.Margin,ToolTip=ResetTip(meter)+"\n点击查看账号详情"};
        content.Margin=new Thickness(0);
        Accessible(link,"账号 "+row.Index.ToString("00")+"，"+meter.Period+"剩余 "+Amount(meter)+"，查看详情");
        link.Click+=(s,a)=>Details(row,link,weekly);
        return link;
    }
    FrameworkElement Bar(Meter m,bool weekly,bool wide,bool detail=false){
        var panel=Stack();panel.Margin=detail?new Thickness(0):wide?new Thickness(0,7,0,7):new Thickness(0,0,sizeGroup<2?15:26,0);
        if(m==null){panel.Children.Add(Text(wide?(weekly?"长周期未返回":"短周期未返回"):"—",13,Sub));return panel;}
        var title=new DockPanel();bool low=m.Left<=20;
        bool stacked=detail||(!wide&&sizeGroup<3);
        var reset=Text(ResetText(m,detail),!detail&&sizeGroup<2?11:12,"#566F90");
        reset.Name=weekly?"WeeklyReset":"ShortReset";reset.ToolTip=ResetTip(m);
        if(!stacked){DockPanel.SetDock(reset,Dock.Right);title.Children.Add(reset);}
        var value=Text(Amount(m),detail?20:sizeGroup<2?16:17,low?"#C7660B":Navy,true);value.ToolTip=null;
        if(detail){DockPanel.SetDock(value,Dock.Right);title.Children.Add(value);}
        if(wide){
            var label=Text(m.Period+"剩余",detail?13:12,detail?Navy:Sub,detail);
            label.Margin=new Thickness(0,0,8,0);label.ToolTip=null;title.Children.Add(label);
        }
        if(!detail)title.Children.Add(value);
        panel.Children.Add(title);
        var bar=new Grid{Height=7,Margin=new Thickness(0,stacked&&!detail?4:7,0,0)};
        bar.Children.Add(new Border{Background=Ink("#EAF0F7"),CornerRadius=new CornerRadius(4)});
        var fill=new Grid();
        fill.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(m.Left,GridUnitType.Star)});
        fill.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(100-m.Left,GridUnitType.Star)});
        fill.Children.Add(new Border{CornerRadius=new CornerRadius(4),Background=low?Gradient("#FFBC55","#FF9A25"):weekly?Gradient("#32CEB7","#10B8A1"):Gradient("#539EFF","#2979FA")});
        bar.Children.Add(fill);panel.Children.Add(bar);
        if(stacked){reset.Margin=new Thickness(0,detail?9:4,0,0);panel.Children.Add(reset);}
        panel.ToolTip=m.Period+"  ·  已用 "+(100-m.Left).ToString("0.#")+"%  ·  剩余 "+Amount(m)+(m.Reset.HasValue?"\n"+m.Reset.Value.ToString("yyyy-MM-dd HH:mm:ss")+" 重置":"");
        return panel;
    }
    FrameworkElement State(Entry e){
        bool red=e.AccountClosed||e.NeedsLogin,low=e.State==2;
        string color=e.Busy||e.Unqueried?Sub:red?"#D23E54":e.State==3||low?"#C46D11":"#008966";
        string label=!e.Busy&&!e.Stale&&!e.Unqueried&&e.Error==""&&!e.Restricted&&e.UsageAllowed==true&&e.State!=3?(low?"额度偏低":"正常"):e.Health;
        var line=Line();line.Children.Add(Signal(7,color));
        var t=Text(label,12,color,true);t.Margin=new Thickness(6,0,0,0);t.ToolTip=null;line.Children.Add(t);
        line.Name="AccountStatus";line.HorizontalAlignment=HorizontalAlignment.Left;line.Margin=new Thickness(2,3,2,3);
        line.ToolTip=e.Health+"\n"+e.Basis+"\n"+e.Explanation;
        return line;
    }
    TextBlock When(Entry e){
        if(!e.Busy&&e.Stale&&e.Checked.HasValue){
            var date=e.LiveUtc==DateTime.MinValue?e.Checked.Value:e.LiveUtc.ToLocalTime();
            var cached=Text("记录 "+date.ToString(date.Date==DateTime.Today?"HH:mm":"MM/dd HH:mm"),11.5,"#A6600D");
            cached.ToolTip=e.RefreshWarning+"\n记录时间 "+date.ToString("yyyy-MM-dd HH:mm:ss");
            return cached;
        }
        if(!e.Busy&&e.LiveUtc!=DateTime.MinValue){
            var at=e.LiveUtc.ToLocalTime();
            string stamp=at.ToString(at.Date==DateTime.Today?"HH:mm:ss":"MM/dd HH:mm");
            var live=Text("本地 "+stamp,11.5,Green);live.ToolTip="本地额度更新  "+stamp;return live;
        }
        var t=Text(e.Busy?"正在获取…":e.Attempted.HasValue?(e.Cached?"上次 ":"")+e.Attempted.Value.ToString(e.Attempted.Value.Date==DateTime.Today?"HH:mm":"MM/dd HH:mm")+(e.Cached?"":" 更新"):"未查询",11.5,Sub);
        if(!e.Busy&&e.Attempted.HasValue)t.ToolTip=e.Attempted.Value.ToString("yyyy-MM-dd HH:mm:ss");
        return t;
    }
    FrameworkElement Tickets(Entry e,bool inline){
        if(!e.HasCards)return Text(e.Cards==null?(inline?"重置卡 —":"—"):inline?"0 张重置卡":"0 张",13,Sub);
        var panel=Stack();panel.Margin=new Thickness(0,0,5,0);
        var label=Label("tickets",e.Cards.Count+(inline?" 张重置卡":" 张"),"#6654DA",13,17);
        panel.Children.Add(label);
        if(!inline){
            var s=e.Cards.ShortText();
            var date=Text(s.EndsWith(" 到期")&&s.Length>=11?s.Substring(0,5)+" 到期":s,11.5,Sub);
            date.Margin=new Thickness(0,5,0,0);date.ToolTip=null;panel.Children.Add(date);
        }
        panel.Name="TicketCount";panel.HorizontalAlignment=HorizontalAlignment.Left;
        panel.ToolTip=e.Cards.Details();return panel;
    }
    FrameworkElement ErrorView(Entry e){
        var grid=new DockPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,3,9,3)};
        string c=e.AccountClosed||e.NeedsLogin?"#CC415B":"#B86A16";
        var mark=Glyph(e.NeedsLogin?"lock":"warn",c,17);mark.Margin=new Thickness(0,0,8,0);
        grid.Children.Add(mark);
        var t=Text(e.Error,12,"#52657C");t.TextWrapping=TextWrapping.Wrap;t.MaxHeight=52;t.ToolTip=e.Basis+"\n"+e.Error;
        grid.Children.Add(t);return grid;
    }
    Button Tool(string icon,string name,Action action){
        var b=new Button{Content=Glyph(icon,"#617893",17),Padding=new Thickness(4),Width=30,Height=32,
            Style=(Style)Win.FindResource("icon"),ToolTip=name,IsEnabled=!busy};
        b.Click+=(s,a)=>action();Accessible(b,name);return b;
    }
    MenuItem Option(string id,string name,Action action,bool danger=false){
        var c=danger?"#D23E54":"#486482";
        var m=new MenuItem{Header=name,Icon=Glyph(id,c,16),Foreground=Ink(c),Padding=new Thickness(7,6,9,6)};
        m.Click+=(s,a)=>action();return m;
    }
    StackPanel Actions(Entry e){
        var tools=Line();tools.HorizontalAlignment=HorizontalAlignment.Center;
        var go=Tool("refresh","刷新此账号",()=>Run(new List<Entry>{e},false));go.Name="RowRefresh";tools.Children.Add(go);
        bool current=IsCurrent(e),login=!current&&e.NeedsLogin;
        if(current){
            var marker=new Border{Name="CurrentWindow",Width=107,Height=34,Margin=new Thickness(4,0,4,0),CornerRadius=new CornerRadius(10),
                Background=Ink(Mint),ToolTip="当前窗口由此配置启动。实际登录以 Codex 头像为准。",
                Child=Label("screen","当前窗口",Green,12,16)};
            marker.Child.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
            tools.Children.Add(marker);
        }else{
            string icon=login?"login":"swap",title=login?"重新授权":"切换并重启";
            var swap=new Button{Content=Label(icon,title,login?"#D23E54":"#335679",12,16),
                Height=34,Width=107,Margin=new Thickness(4,0,4,0),Padding=new Thickness(4),Name="RowSwitch",
                Background=Ink(login?"#FFF9F9":"#FFFFFF"),BorderBrush=Ink(login?"#FFDCE0":"#DAE5F5"),
                ToolTip=login?"通过官网重新授权":"使用本机配置直接重启 Codex，不等刷新和任务完成。2 秒未退出会强制关闭，可能丢失未保存的内容。不改写会话和项目。"};
            swap.IsEnabled=login?!busy:(!busy||refreshing)&&e.CanSwitchLocally;
            if(!swap.IsEnabled&&!busy)swap.ToolTip=e.AccountClosed?"账号已停用，请核对服务端状态。":"未识别本机账号，请从「•••」重新授权。";
            swap.Click+=(s,a)=>{if(login)Login(e);else SwitchRow(e);};
            Accessible(swap,title);ToolTipService.SetShowOnDisabled(swap,true);tools.Children.Add(swap);
        }
        var more=Tool("more","更多操作",()=>{});more.Name="RowMenu";
        var menu=new ContextMenu{Padding=new Thickness(4),FontFamily=Win.FontFamily,MinWidth=185};
        menu.Items.Add(Option("details","账号详情",()=>Details(e,more)));
        var copy=Option("copy","复制邮箱",()=>CopyEmail(e,null));copy.IsEnabled=CanCopy(e);menu.Items.Add(copy);
        menu.Items.Add(Option("refresh","重新检查状态",()=>Run(new List<Entry>{e},false)));
        menu.Items.Add(new Separator());
        menu.Items.Add(Option("chain","重新授权…",()=>Login(e)));
        menu.Items.Add(Option("unlink","断开本机历史目录联接",()=>ReleaseHistory(e)));
        menu.Items.Add(new Separator());
        menu.Items.Add(Option("remove","仅从列表移除…",()=>Remove(e,false),true));
        menu.Items.Add(Option("login","退出并移除…",()=>Remove(e,true),true));
        more.ContextMenu=menu;more.Click+=(s,a)=>{menu.PlacementTarget=more;menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;menu.IsOpen=true;};
        tools.Children.Add(more);return tools;
    }
    Border WrapItem(Entry e,Grid grid,bool card){
        bool current=IsCurrent(e);
        var bg=Ink(current&&!card?"#F2F7FF":"#FFFFFF");
        var result=new Border{Child=grid,Background=bg,BorderBrush=Ink(card&&current?"#83B4FF":"#E6EBF3"),
            BorderThickness=card?new Thickness(1):new Thickness(0,0,0,1),CornerRadius=new CornerRadius(card?16:0),
            Margin=card?new Thickness(7):new Thickness(0)};
        result.MouseEnter+=delegate{result.Background=Ink(current?"#EDF4FF":"#F8FAFF");};
        result.MouseLeave+=delegate{result.Background=bg;};
        return result;
    }
    Border Row(Entry e){
        var g=new Grid{Margin=new Thickness(21,6,21,6),MinHeight=shortWindow?55:67};
        Columns(g);Cell(g,Account(e,Get<CheckBox>("Mask").IsChecked==true),0);
        var state=Stack();state.Margin=new Thickness(0,0,5,0);state.Children.Add(State(e));
        var time=When(e);time.Margin=new Thickness(2,3,0,0);state.Children.Add(time);Cell(g,state,1);
        if(e.Error!=""&&!e.Busy){
            var err=ErrorView(e);Grid.SetColumnSpan(err,4);Cell(g,err,2);
        }else{
            Cell(g,QuotaLink(e,false,Bar(e.Short,false,false)),2);Cell(g,QuotaLink(e,true,Bar(e.Long,true,false)),3);
            Cell(g,Text(e.Credits,14.5,Navy,true),4);Cell(g,Tickets(e,false),5);
        }
        Cell(g,Actions(e),6);
        if(IsCurrent(e)){
            var mark=new Border{Background=Ink("#3A86FF"),Width=3,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(-21,-6,0,-6)};
            g.Children.Add(mark);
        }
        var item=WrapItem(e,g,false);item.Tag=time;return item;
    }
    Border Card(Entry e){
        var box=new Grid{Margin=new Thickness(17,15,17,13)};
        foreach(var h in new[]{55,-1,39,49})box.RowDefinitions.Add(new RowDefinition{Height=h==-1?new GridLength(1,GridUnitType.Star):new GridLength(h)});
        var top=new DockPanel();var state=State(e);DockPanel.SetDock(state,Dock.Right);top.Children.Add(state);
        top.Children.Add(Account(e,Get<CheckBox>("Mask").IsChecked==true));box.Children.Add(top);
        var quotas=new StackPanel{MinHeight=110,VerticalAlignment=VerticalAlignment.Center};
        if(e.Error!=""&&!e.Busy)quotas.Children.Add(ErrorView(e));
        else {quotas.Children.Add(QuotaLink(e,false,Bar(e.Short,false,true)));quotas.Children.Add(QuotaLink(e,true,Bar(e.Long,true,true)));}
        Grid.SetRow(quotas,1);box.Children.Add(quotas);
        var meta=new DockPanel();meta.Children.Add(Label("wallet","积分  "+e.Credits,Sub,13,15));
        var ticket=Tickets(e,true);ticket.HorizontalAlignment=HorizontalAlignment.Right;meta.Children.Add(ticket);
        Grid.SetRow(meta,2);box.Children.Add(meta);
        var bottom=new DockPanel{Margin=new Thickness(0,10,0,0)};
        var tools=Actions(e);DockPanel.SetDock(tools,Dock.Right);bottom.Children.Add(tools);var time=When(e);bottom.Children.Add(time);
        var border=new Border{Child=bottom,BorderBrush=Ink("#E6EBF3"),BorderThickness=new Thickness(0,1,0,0)};
        Grid.SetRow(border,3);box.Children.Add(border);
        var item=WrapItem(e,box,true);item.Tag=time;return item;
    }
    Button AddCard(){
        var b=new Button{Content=Label("plus","添加账号","#497AB9",14,21),Background=Ink("#F6F9FD"),
            BorderBrush=Ink("#C4D6F0"),Margin=new Thickness(7),MinHeight=180};
        b.Click+=(s,a)=>Login(null);return b;
    }

    Entry detailAccount;
    Button detailTrigger;
    bool? selectedDetail;
    System.Windows.Controls.Primitives.UniformGrid detailMeters;
    TextBlock detailSync;
    TextBlock Fact(StackPanel box,string key,string value,bool warn=false){
        var row=new Grid{Margin=new Thickness(0,8,0,8)};
        row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(133)});
        row.ColumnDefinitions.Add(new ColumnDefinition());
        string glyph=key=="判断依据"?"details":key=="重置卡"?"tickets":key=="积分"?"wallet":key=="Plus 订阅"?"calendar":key=="工作区"?"people":warn?"warn":"activity";
        var title=Label(glyph,key,warn?"#B83D4E":Sub,13,16);
        title.VerticalAlignment=VerticalAlignment.Top;title.Margin=new Thickness(0,2,0,0);
        var val=Text(value,13.5,warn?"#AA3344":Navy);val.TextWrapping=TextWrapping.Wrap;val.LineHeight=22;val.ToolTip=null;
        Cell(row,title,0);Cell(row,val,1);box.Children.Add(row);
        return val;
    }
    Border DetailQuota(Meter m,bool weekly,bool selected){
        return new Border{Name=weekly?"WeeklyDetail":"ShortDetail",CornerRadius=new CornerRadius(13),Padding=new Thickness(14,10,14,12),
            BorderThickness=new Thickness(2),BorderBrush=selected?Ink(weekly?"#10B8A1":"#3986FF"):Brushes.Transparent,
            Margin=weekly?new Thickness(6,0,0,0):new Thickness(0,0,6,0),
            Background=Ink(weekly?"#EDFAF7":"#EFF5FF"),Child=Bar(m,weekly,true,true)};
    }
    void RefreshDetailUsage(Entry e,bool changed){
        if(detailAccount!=e)return;
        if(changed&&detailMeters!=null){
            detailMeters.Children.Clear();
            if(e.Short!=null)detailMeters.Children.Add(DetailQuota(e.Short,false,selectedDetail==false));
            if(e.Long!=null)detailMeters.Children.Add(DetailQuota(e.Long,true,selectedDetail==true));
        }
        if(detailSync==null||e.LiveUtc==DateTime.MinValue)return;
        detailSync.Text=e.LiveUtc.ToLocalTime().ToString("yyyy/MM/dd HH:mm:ss")+" 更新额度，订阅及账号状态以上次查询为准。";
        ((Grid)detailSync.Parent).Visibility=Visibility.Visible;
    }
    void Details(Entry e,Button trigger,bool? weekly=null){
        if(busy||tokensOpen||tasksOpen||detailAccount!=null||!real.Contains(e))return;
        detailAccount=e;detailTrigger=trigger;selectedDetail=weekly;
        var mask=Get<CheckBox>("Mask").IsChecked==true;
        var box=Get<StackPanel>("DetailItems");box.Children.Clear();
        Txt("DetailNumber").Text="账号 "+e.Index.ToString("00");
        Txt("DetailChecked").Text=e.Attempted.HasValue?"上次查询  "+e.Attempted.Value.ToString("yyyy/MM/dd HH:mm:ss",CultureInfo.InvariantCulture):"尚未查询";
        Btn("DetailCopy").IsEnabled=CanCopy(e);
        var top=new DockPanel{Margin=new Thickness(0,0,0,14)};
        var status=State(e);DockPanel.SetDock(status,Dock.Right);top.Children.Add(status);
        top.Children.Add(Account(e,mask,true));box.Children.Add(top);
        if(e.Error==""&&(e.Short!=null||e.Long!=null)){
            detailMeters=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Margin=new Thickness(0,0,0,9)};
            box.Children.Add(detailMeters);
        }
        detailSync=Fact(box,"本地同步","");
        ((Grid)detailSync.Parent).Visibility=Visibility.Collapsed;
        RefreshDetailUsage(e,true);
        Fact(box,"账号状态",e.Explanation,e.AccountClosed||e.NeedsLogin||e.Stale);
        if(e.Stale&&e.Checked.HasValue)Fact(box,"上次成功",e.Checked.Value.ToString("yyyy/MM/dd HH:mm:ss"));
        Fact(box,"判断依据",e.Basis);
        if(!mask&&e.Workspace!="")Fact(box,"工作区",e.Workspace);
        if(e.Plan=="PLUS")Fact(box,"Plus 订阅",e.Billing==null?"未取得日期，请刷新或核对账单。":e.Billing.Advice());
        Fact(box,"重置卡",e.Cards==null?"未收到卡片数量":e.Cards.Details());
        if(e.Error=="")Fact(box,"积分",e.Credits);
        var main=Get<Grid>("MainPanel");main.IsHitTestVisible=false;
        KeyboardNavigation.SetTabNavigation(main,KeyboardNavigationMode.None);
        var panel=Get<Grid>("DetailsPanel");panel.Visibility=Visibility.Visible;
        Get<ScrollViewer>("DetailScroll").ScrollToTop();
        Btn("CloseDetails").Focus();
    }
    void HideDetails(){
        if(detailAccount==null)return;
        var back=detailTrigger;detailTrigger=null;detailAccount=null;
        detailMeters=null;detailSync=null;selectedDetail=null;
        Get<Grid>("DetailsPanel").Visibility=Visibility.Collapsed;
        Get<StackPanel>("DetailItems").Children.Clear();
        var main=Get<Grid>("MainPanel");main.IsHitTestVisible=true;
        main.ClearValue(KeyboardNavigation.TabNavigationProperty);
        if(back!=null&&back.IsVisible&&back.IsEnabled)back.Focus();
        if(held!=null)Win.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,
            new Action(FlushLocal));
    }
    void InitControls(){
        Btn("Chain").Content=Label("chain","连续授权","#38575D",13,17);Accessible(Btn("Chain"),"连续授权");
        Btn("Add").Content=Label("plus","添加账号","#FFFFFF",13,17);Accessible(Btn("Add"),"添加账号");
        Btn("Refresh").Content=Label("refresh","刷新全部","#2369ED",13,16);Accessible(Btn("Refresh"),"刷新全部");
        Btn("CloseDetails").Content=Glyph("close","#415D66",18);Btn("Clear").Content=Glyph("close","#607880",15);
        Btn("DetailRefresh").Content=Label("refresh","刷新此账号","#FFFFFF");
        Btn("DetailRefresh").Click+=delegate{
            var row=detailAccount;HideDetails();
            if(row!=null&&!busy&&real.Contains(row))Run(new List<Entry>{row},false);
        };
        Btn("DetailCopy").Content=Label("copy","复制完整邮箱",Blue);
        Btn("DetailCopy").Click+=delegate{if(detailAccount!=null)CopyEmail(detailAccount,null);};
        Btn("CloseDetails").Click+=delegate{HideDetails();};
        Get<Border>("Shade").MouseLeftButtonDown+=(s,a)=>{a.Handled=true;HideDetails();};
        Btn("Clear").Click+=delegate{Get<TextBox>("Search").Clear();Get<TextBox>("Search").Focus();};
        Btn("Reset").Click+=delegate{ResetFilter();};
        Win.PreviewKeyDown+=(s,e)=>{
            if(tokensOpen){
                if(e.Key==Key.Escape&&!Get<ComboBox>("TokenMode").IsDropDownOpen&&!Get<ComboBox>("TokenRange").IsDropDownOpen){
                    HideTokens();e.Handled=true;
                }
                return;
            }
            if(tasksOpen){
                if(e.Key==Key.Escape){HideTasks();e.Handled=true;}return;
            }
            if(Get<Grid>("DetailsPanel").Visibility==Visibility.Visible){
                if(e.Key==Key.Escape){HideDetails();e.Handled=true;}return;
            }
            if(busy||Get<ComboBox>("Filter").IsDropDownOpen||Get<ComboBox>("AutoRefresh").IsDropDownOpen)return;
            if(e.Key==Key.K&&Keyboard.Modifiers==ModifierKeys.Control){var search=Get<TextBox>("Search");search.Focus();search.SelectAll();e.Handled=true;}
            if(e.Key==Key.Escape){ResetFilter();e.Handled=true;}
        };

    }

}
}
