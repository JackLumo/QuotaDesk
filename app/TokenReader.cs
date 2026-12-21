using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace QuotaDesk {
internal static partial class SessionIndex {
    sealed class TokenSource {
        internal string Id,Path,User,Workspace,Provider;
        internal long Indexed;
        internal bool Agent,Archived;
        internal bool Accept(Map meta){
            if(meta==null||Json.Str(meta,"id")!=Id)return false;
            if(Agent?Json.Str(meta,"thread_source")!="subagent":!Interactive(meta))return false;
            return (User==""||User==Json.Str(meta,"creator_user_id"))&&
                (Workspace==""||String.Equals(Workspace,Json.Str(meta,"creator_account_id"),StringComparison.OrdinalIgnoreCase));
        }
    }
    static List<TokenSource> TokenFiles(string root,CancellationToken stop){
        var files=new List<TokenSource>();
        if(!File.Exists(Path.Combine(root,"state_5.sqlite"))&&(!Directory.Exists(root)||
           SessionIndex.EmptyHistory(root)&&SharedHistory.EmptyOrMissing(Path.Combine(root,"sessions"))&&
           SharedHistory.EmptyOrMissing(Path.Combine(root,"archived_sessions"))))return files;
        WithIndex(root,db=>{
            var cols=Columns(db);
            Func<string,string> column=x=>cols.Contains(x)?x:"NULL";
            string kind=column("thread_source");
            string where="("+UserRows(cols,true)+")";
            if(cols.Contains("thread_source"))where+=" OR (archived IN (0,1) AND thread_source='subagent')";
            Sql(db,"SELECT id,rollout_path,archived,"+kind+","+column("creator_user_id")+","+
                column("creator_account_id")+","+column("tokens_used")+","+column("model_provider")+
                " FROM threads WHERE "+where,s=>{
                stop.ThrowIfCancellationRequested();
                long indexed;
                if(!Int64.TryParse(Text(s,6),NumberStyles.None,CultureInfo.InvariantCulture,out indexed))indexed=-1;
                files.Add(new TokenSource{Id=Text(s,0),Path=Text(s,1),Archived=Text(s,2)=="1",Agent=Text(s,3)=="subagent",
                    User=Text(s,4),Workspace=Text(s,5),Indexed=indexed,Provider=Text(s,7)});
            });
        });
        return files;
    }

    sealed class TokenScan {
        readonly TokenSource source;
        internal readonly TokenReport Report;
        internal Map HeaderInfo;
        internal long Last,Counted,Inherited,Lines,StartOrdinal;
        internal int Creator;
        internal bool Partial;
        string model="";
        bool openai;
        static readonly UTF8Encoding Strict=new UTF8Encoding(false,true);
        static readonly Regex Slug=new Regex(@"\A[a-zA-Z0-9][a-zA-Z0-9_.-]{0,79}\z",RegexOptions.CultureInvariant);
        internal TokenScan(TokenSource file,TokenAccounts rows){source=file;Report=new TokenReport(rows);}
        internal static long Number(Map map,string key,long missing=-1){
            if(map==null||!map.ContainsKey(key))return missing;
            long x;
            return Int64.TryParse(Json.Str(map,key),NumberStyles.None,CultureInfo.InvariantCulture,out x)&&x<=1000000000000000L?x:-1;
        }
        void Header(Map envelope,Map meta){
            if(Json.Str(envelope,"type")!="session_meta"||!source.Accept(meta))throw new InvalidDataException();
            HeaderInfo=meta;StartOrdinal=Number(envelope,"ordinal");
            Creator=Report.Accounts.Creator(Json.Str(meta,"creator_user_id"),Json.Str(meta,"creator_account_id"));
            string provider=Json.Str(meta,"model_provider");
            openai=(provider==""||provider=="openai")&&(source.Provider==""||source.Provider=="openai");
        }
        void Count(Map envelope,Map payload){
            var info=Json.Obj(payload,"info");
            if(info==null)return;
            long value=Number(Json.Obj(info,"total_token_usage"),"total_tokens");
            if(value<Last){Partial=true;return;}
            if(value==Last)return; // 同一请求可能因额度更新而重复上报。
            long delta=value-Last;
            bool first=Last==0;
            Last=value;
            var recent=Json.Obj(info,"last_token_usage");
            long input=Number(recent,"input_tokens"),output=Number(recent,"output_tokens");
            long read=Number(recent,"cached_input_tokens",0),write=Number(recent,"cache_write_input_tokens",0);
            long used=Number(recent,"total_tokens");
            if(input<0||output<0||read<0||write<0||read+write>input||used<=0||input+output!=used||used>delta){
                Partial=true;return;
            }
            if(first)Inherited=delta-used;
            else if(used<delta)Partial=true;
            DateTimeOffset stamp;
            bool dated=DateTimeOffset.TryParse(Json.Str(envelope,"timestamp"),CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out stamp);
            if(!dated)Partial=true;
            var evt=UsageEvent.ParseEnvelope(envelope);
            int actor=Report.Accounts.Estimate(evt);
            // 缓存命中已经包含在输入中，推理 Token 也已包含在输出中。
            var quote=ApiRate.Quote(model,input,read,write,output,openai&&recent.ContainsKey("cached_input_tokens"));
            Report.Add(actor,Creator,dated?stamp.LocalDateTime.Date:DateTime.MinValue,model==""?"未知模型":model,source.Agent,quote);
            Counted=checked(Counted+used);
        }
        void Line(byte[] bytes,int length,bool tooLong){
            bool first=Lines++==0;
            string prefix=Encoding.ASCII.GetString(bytes,0,Math.Min(1024,length));
            bool context=prefix.Contains("\"turn_context\"");
            if(!first&&!context&&!prefix.Contains("\"token_count\""))return;
            if(context)model="";
            if(tooLong){
                if(first)throw new InvalidDataException();
                Partial=true;return;
            }
            Map envelope;
            try{envelope=Json.Parse(Strict.GetString(bytes,0,length).TrimStart('\uFEFF'));}
            catch(ArgumentException){Partial=true;return;}
            catch(InvalidOperationException){Partial=true;return;}
            var payload=Json.Obj(envelope,"payload");
            string type=Json.Str(envelope,"type");
            if(first){Header(envelope,payload);return;}
            if(type=="turn_context"){
                string name=Json.Str(payload,"model");
                model=Slug.IsMatch(name)?name:"";
            }else if(type=="event_msg"&&Json.Str(payload,"type")=="token_count")Count(envelope,payload);
        }
        // 按行读取普通文件或 zstd 流。超长工具输出直接跳过，尚未写完的末行留到下次重读。
        internal void Read(string logical,long limit,CancellationToken stop){
            string file=File.Exists(logical)?logical:logical+".zst";
            if(!Plain(file))throw new IOException();
            using(var stream=CompressedHistory.Open(file)){
                var chunk=new byte[65536];var line=new byte[8192];
                int size=0;bool oversized=false;
                if(limit<0&&stream.CanSeek)limit=stream.Length;
                long remaining=limit;
                while(remaining!=0){
                    stop.ThrowIfCancellationRequested();
                    int n=stream.Read(chunk,0,remaining<0?chunk.Length:(int)Math.Min(chunk.Length,remaining));
                    if(n==0)break;
                    if(remaining>0)remaining-=n;
                    int offset=0;
                    while(offset<n){
                        int end=Array.IndexOf(chunk,(byte)10,offset,n-offset);
                        int take=(end<0?n:end)-offset;
                        if(!oversized){
                            int copy=Math.Min(take,2097152-size);
                            if(size+copy>line.Length)Array.Resize(ref line,Math.Min(2097152,Math.Max(line.Length*2,size+copy)));
                            Buffer.BlockCopy(chunk,offset,line,size,copy);size+=copy;
                            oversized=copy!=take;
                        }
                        if(end<0)break;
                        Line(line,size,oversized);
                        if(HeaderInfo==null)throw new InvalidDataException();
                        size=0;oversized=false;offset=end+1;
                    }
                }
                if(HeaderInfo==null||remaining>0)throw new InvalidDataException();
                if(size!=0||oversized)Partial=true;
            }
        }
    }

    // 仅在 history_base 显式指向同一线程时核对原始前缀。绝不把其他线程的继承上下文当作新请求。
    static TokenScan ReadPrior(string root,string logical,TokenSource file,TokenScan current,CancellationToken stop){
        var pointer=Json.Obj(current.HeaderInfo,"history_base");
        long before=TokenScan.Number(pointer,"end_ordinal_exclusive"),bytes=TokenScan.Number(pointer,"end_byte_offset");
        if(file.Agent||current.Inherited<=0||Json.Str(pointer,"thread_id")!=file.Id||before<=0||bytes<=0||
           before!=current.StartOrdinal||Json.Str(current.HeaderInfo,"forked_from_id")!="")return null;
        var matches=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(string candidate in Directory.EnumerateFiles(Path.GetDirectoryName(logical),"rollout-*-"+file.Id+".jsonl*")){
            stop.ThrowIfCancellationRequested();
            string path=LogicalPath(candidate);
            if(path.EndsWith("-"+file.Id+".jsonl",StringComparison.OrdinalIgnoreCase)&&
               !String.Equals(logical,path,StringComparison.OrdinalIgnoreCase))matches.Add(path);
            if(matches.Count>1)return null;
        }
        if(matches.Count!=1)return null;
        string prior=Resolve(root,root,file.Id,matches.First(),false,null,file.Archived);
        if(prior==null)return null;
        var scan=new TokenScan(file,current.Report.Accounts);
        scan.Read(prior,bytes,stop);
        if(scan.Partial||scan.StartOrdinal!=0||scan.Lines!=before||scan.Counted!=current.Inherited||
           scan.Last!=current.Inherited||Json.Obj(scan.HeaderInfo,"history_base")!=null||
           Json.Str(scan.HeaderInfo,"forked_from_id")!="")return null;
        foreach(string k in new[]{"creator_user_id","creator_account_id","model_provider"})
            if(Json.Str(current.HeaderInfo,k)!=Json.Str(scan.HeaderInfo,k))return null;
        return scan;
    }
    internal static TokenReport Usage(string root,IEnumerable<Entry> entries,CancellationToken stop,IProgress<int> progress=null){
        stop.ThrowIfCancellationRequested();
        var result=new TokenReport(new TokenAccounts(entries));
        var files=TokenFiles(root,stop);
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int processed=0,lastPercent=-1;
        foreach(var file in files){
            stop.ThrowIfCancellationRequested();
            int percent=100*processed++/files.Count;
            if(progress!=null&&percent!=lastPercent)progress.Report(lastPercent=percent);
            if(!seen.Add(file.Id)){result.Skipped++;continue;}
            TokenScan scan=null,prior=null;
            try{
                var logical=VerifiedFile(root,null,file.Id,file.Path,false,null,file.Archived);
                if(logical==null)throw new InvalidDataException();
                scan=new TokenScan(file,result.Accounts);
                scan.Read(logical,-1,stop);
                if(scan.Inherited>0){
                    try{prior=ReadPrior(root,logical,file,scan,stop);}
                    catch(OperationCanceledException){throw;}
                    catch{scan.Partial=true;}
                }
            }catch(OperationCanceledException){throw;}
            catch{result.Skipped++;continue;}
            if(file.Agent)result.Agents++;else result.Chats++;
            result.Merge(scan.Report);
            if(prior!=null){result.Merge(prior.Report);result.Prior++;}
            long confirmed=scan.Counted+(prior==null?0:prior.Counted);
            if(file.Indexed>confirmed)result.Gap=checked(result.Gap+(file.Indexed-confirmed));
            if(scan.Partial||scan.Inherited>0&&prior==null||file.Indexed>=0&&file.Indexed!=confirmed)result.Partial++;
        }
        stop.ThrowIfCancellationRequested();
        result.Captured=DateTime.Now;
        return result;
    }
}
}
