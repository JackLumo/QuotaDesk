using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace QuotaDesk {
internal sealed partial class Desk {
    bool tokensOpen,showModels;
    CancellationTokenSource tokenRead;
    TokenReport tokens;
    Dictionary<int,TokenTotals> tokenGroups;
    readonly HashSet<int> selection=new HashSet<int>();
    readonly Dictionary<int,CheckBox> tokenChecks=new Dictionary<int,CheckBox>();
#if QA
    internal TokenReport TokenFixture;
#endif
    bool ByCreator {get{return Get<ComboBox>("TokenMode").SelectedIndex==1;}}
    bool CountAgents {get{return Get<CheckBox>("TokenAgents").IsChecked==true;}}
    DateTime FromDay {
        get{
            int index=Get<ComboBox>("TokenRange").SelectedIndex;
            return index<=0?DateTime.MinValue:tokens.Captured.Date.AddDays(index==1?0:index==2?-6:-29);
        }
    }
    void InitTokens(){
        Btn("ShowTokens").Content=Label("stats","Token 统计",Blue,12,15);
        Btn("ShowTokens").Click+=delegate{
            if(tokensOpen||tasksOpen||detailAccount!=null||busy||closing)return;
            DismissNotice();tokensOpen=true;showModels=false;
            Get<ComboBox>("TokenMode").SelectedIndex=0;Get<ComboBox>("TokenRange").SelectedIndex=0;
            Get<CheckBox>("TokenAgents").IsChecked=true;
            Get<Grid>("MainPanel").IsEnabled=false;
            Get<Grid>("TokensPanel").Visibility=Visibility.Visible;
            InitSource("TokenSource");
            Btn("CloseTokens").Focus();
            LoadTokens();
        };
        Btn("CloseTokens").Content=Glyph("close",Sub,18);
        Btn("CloseTokens").Click+=delegate{HideTokens();};
        Get<Border>("TokensShade").MouseLeftButtonDown+=(s,e)=>{e.Handled=true;HideTokens();};
        Btn("ReloadTokens").Content=Label("refresh","重读",Blue,12,15);
        Btn("ReloadTokens").Click+=delegate{LoadTokens();};
        Get<ComboBox>("TokenSource").SelectionChanged+=delegate{
            if(!changingSource&&tokensOpen)LoadTokens();
        };
        Btn("TokenModels").Click+=delegate{showModels=!showModels;ShowTokenRows();};
        Btn("TokenAll").Click+=delegate{ChooseTokens(true,true);};
        Btn("TokenLinked").Click+=delegate{ChooseTokens(true,false);};
        Btn("TokenNone").Click+=delegate{ChooseTokens(false,false);};
        Get<CheckBox>("TokenAgents").Click+=delegate{ShowTokenRows();};
        Get<ComboBox>("TokenMode").SelectionChanged+=delegate{ShowTokenRows();};
        Get<ComboBox>("TokenRange").SelectionChanged+=delegate{ShowTokenRows();};
        Win.Closed+=delegate{if(tokenRead!=null)tokenRead.Cancel();};
    }
    void HideTokens(){
        if(!tokensOpen)return;
        if(tokenRead!=null)tokenRead.Cancel();
        tokensOpen=false;
        Get<Grid>("TokensPanel").Visibility=Visibility.Collapsed;
        ClearTokens();selection.Clear();
        Get<Grid>("MainPanel").IsEnabled=true;
        Btn("ShowTokens").Focus();
    }
    void ClearTokens(){
        tokens=null;tokenGroups=null;tokenChecks.Clear();
        Get<StackPanel>("TokenRows").Children.Clear();
        Txt("TokenSelection").Text="本机 Token 合计";
        Txt("TokenTotal").Text=Txt("TokenPrice").Text="—";
        Txt("TokenTotal").ToolTip=Txt("TokenPrice").ToolTip=null;
        Txt("TokenComposition").Text=Txt("TokenStatus").Text=Txt("TokenScope").Text=Txt("TokenWarning").Text="";
        Txt("TokenWarning").Visibility=Visibility.Collapsed;
        Get<StackPanel>("TokenOptions").IsEnabled=Get<DockPanel>("TokenToolbar").IsEnabled=false;
    }
    async void LoadTokens(){
        if(!tokensOpen||closing||tokenRead!=null&&!tokenRead.IsCancellationRequested)return;
        bool initial=tokens==null;
        var source=tokenRead=new CancellationTokenSource();
        ClearTokens();Btn("ReloadTokens").IsEnabled=false;
        Txt("TokenComposition").Text="正在只读统计本机用量…";
        try{
#if QA
            var report=await Task.FromResult(TokenFixture??new TokenReport(new TokenAccounts(real)));
#else
            var rows=real.Select(x=>x.UsageCopy()).ToArray();
            var progress=new Progress<int>(p=>{
                if(!closing&&tokensOpen&&source==tokenRead&&!source.IsCancellationRequested&&tokens==null)
                    Txt("TokenComposition").Text="正在只读统计本机用量…  "+p+"%";
            });
            var root=ChosenRoot("TokenSource",ActiveRow());
            var report=await Task.Run(()=>SessionIndex.Usage(root,rows,source.Token,progress));
#endif
            if(source!=tokenRead||source.IsCancellationRequested||!tokensOpen||closing)return;
            tokens=report;
            if(initial)ChooseTokens(true,true);
            Get<StackPanel>("TokenOptions").IsEnabled=Get<DockPanel>("TokenToolbar").IsEnabled=true;
            ShowTokenRows();
        }catch(OperationCanceledException){}
        catch{
            if(source==tokenRead&&!closing&&tokensOpen){
                ClearTokens();
                Get<DockPanel>("TokenToolbar").IsEnabled=true;
                Txt("TokenComposition").Text="无法读取本机用量，索引可能尚未就绪或版本不兼容。请稍后重读。";
            }
        }finally{
            if(source==tokenRead){tokenRead=null;Btn("ReloadTokens").IsEnabled=true;}
            source.Dispose();
        }
    }
    void ChooseTokens(bool accounts,bool unmatched){
        if(tokens==null)return;
        selection.Clear();
        if(accounts)foreach(var e in tokens.Accounts.Rows)selection.Add(e.Index);
        if(unmatched)selection.Add(0);
        foreach(var pair in tokenChecks)pair.Value.IsChecked=selection.Contains(pair.Key);
        if(tokenGroups!=null)UpdateTokenTotals();
    }
    static string Amount(long value){return TokenTotals.Numeric(value);}
    static string Composition(TokenTotals totals){
        return "普通输入  "+Amount(totals.Input)+"     缓存命中  "+Amount(totals.Read)+
            (totals.Write>0?"     缓存写入  "+Amount(totals.Write):"")+"     输出  "+Amount(totals.Output)+
            "     请求  "+Amount(totals.Requests);
    }
    void UpdateTokenTotals(){
        var all=new TokenTotals();
        foreach(var pair in tokenGroups)if(selection.Contains(pair.Key))all.Add(pair.Value);
        int chosen=tokens.Accounts.Rows.Count(r=>selection.Contains(r.Index));
        bool unknown=selection.Contains(0)&&tokenGroups[0].Total>0;
        bool entire=selection.Count==tokenGroups.Count;
        Txt("TokenSelection").Text=entire?"本机 Token 合计"+(unknown?"  ·  含未匹配":""):
            "已选 "+chosen+" 个账号"+(unknown?" + 未匹配":"")+"  ·  Token 合计";
        Txt("TokenTotal").Text=Amount(all.Total);
        Txt("TokenPrice").Text=all.Price;
        Txt("TokenTotal").ToolTip=Txt("TokenTotal").Text;
        Txt("TokenPrice").ToolTip=all.Price+"  ·  超过 272,000 输入的长上下文计价请求 "+Amount(all.LongRequests)+" 次";
        Txt("TokenComposition").Text=Composition(all);
        var warnings=new List<string>();
        if(tokens.Skipped>0)warnings.Add("无法核实 "+tokens.Skipped+" 条记录，已跳过");
        if(tokens.Partial>0)warnings.Add(tokens.Partial+" 条记录不完整或索引有变化，仅统计已核实的请求");
        if(all.Unpriced>0)warnings.Add("* "+Amount(all.Unpriced)+" Token 缺少适用价格或明细，未计入金额");
        if(all.High!=all.Low)warnings.Add("缓存写入按 30 分钟至 12 小时估价");
        Txt("TokenWarning").Text=String.Join("。",warnings);
        Txt("TokenWarning").Visibility=warnings.Count==0?Visibility.Collapsed:Visibility.Visible;
        Txt("TokenScope").Text=(ByCreator?"按会话创建者汇总，换号后继续的用量仍归创建者。":
            "按套餐和重置时间估算账号，无法唯一匹配的用量单列。")+
            "未匹配 "+Amount(tokenGroups[0].Total)+" Token"+(unknown?"，已计入合计。":"。");
        Txt("TokenStatus").Text="本机 "+tokens.Chats+" 条用户会话（含归档）"+(CountAgents?"、"+tokens.Agents+" 个子任务":"")+
            "  ·  "+tokens.Captured.ToString("MM-dd HH:mm")+"  ·  "+ApiRate.AsOf+" 标准文本价，不含工具费和税费，仅供估算。";
    }
    void ShowTokenRows(){
        if(!tokensOpen||tokens==null)return;
        var list=Get<StackPanel>("TokenRows");
        list.Children.Clear();tokenChecks.Clear();
        tokenGroups=tokens.ByAccount(ByCreator,FromDay,CountAgents);
        Btn("TokenModels").Content=showModels?"返回选择账号":"分模型查看";
        Txt("TokenSubject").Text=showModels?"所选范围内的模型":"账号";
        Get<StackPanel>("TokenChoices").Visibility=showModels?Visibility.Hidden:Visibility.Visible;
        if(showModels){
            var models=tokens.ByModel(ByCreator,FromDay,CountAgents,selection);
            foreach(var pair in models.OrderByDescending(x=>x.Value.Total))
                list.Children.Add(TokenRow(-1,pair.Key,pair.Value));
            if(models.Count==0)list.Children.Add(Text("当前选择没有可统计的请求。",13,Sub));
        }else{
            bool mask=Get<CheckBox>("Mask").IsChecked==true;
            if(tokenGroups[0].Total>0)list.Children.Add(TokenRow(0,"未匹配到账号",tokenGroups[0]));
            foreach(var row in tokens.Accounts.Rows.OrderByDescending(x=>tokenGroups[x.Index].Total).ThenBy(x=>x.Index)){
                string title=(!mask&&row.Email!=""?"#"+row.Index.ToString("00")+"   ":"")+row.Title(mask);
                list.Children.Add(TokenRow(row.Index,title,tokenGroups[row.Index]));
            }
        }
        Get<ScrollViewer>("TokenScroll").ScrollToTop();
        UpdateTokenTotals();
    }
    Border TokenRow(int index,string title,TokenTotals use){
        var grid=new Grid{Height=39,Margin=new Thickness(11,0,13,0)};
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        foreach(int width in new[]{94,160,170})grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(width)});
        var name=Text(title,13,index==0?"#995607":Navy,true);
        if(index<0)Cell(grid,name,0);
        else{
            var box=new CheckBox{Content=name,Cursor=System.Windows.Input.Cursors.Hand,IsChecked=selection.Contains(index),
                VerticalAlignment=VerticalAlignment.Stretch,VerticalContentAlignment=VerticalAlignment.Center,Padding=new Thickness(8,0,0,0)};
            System.Windows.Automation.AutomationProperties.SetName(box,title);
            box.Click+=delegate{
                // 从本机全部改选具体账号时，默认移除未匹配项，防止混入所选账号的合计。
                if(index>0&&selection.Count==tokenGroups.Count&&tokenChecks.ContainsKey(0)){
                    selection.Remove(0);tokenChecks[0].IsChecked=false;
                }
                if(box.IsChecked==true)selection.Add(index);else selection.Remove(index);
                UpdateTokenTotals();
            };
            tokenChecks.Add(index,box);Cell(grid,box,0);
        }
        int col=1;
        foreach(string value in new[]{use.Total==0?"—":Amount(use.Requests),use.Total==0?"—":Amount(use.Total),use.Price}){
            var text=Text(value,13,col==3&&use.Total!=0?Blue:col==1||use.Total==0?Sub:Navy,col>1);
            text.TextAlignment=TextAlignment.Right;
            text.ToolTip=use.Total==0?"没有可匹配的记录，可能存在未归属的用量。":
                value+"\n"+Composition(use)+(use.Unpriced==0?"":"\n未计价 "+Amount(use.Unpriced)+" Token");
            Cell(grid,text,col++);
        }
        return new Border{Child=grid,BorderBrush=Ink("#EAF0F7"),BorderThickness=new Thickness(0,0,0,1)};
    }
}
}
