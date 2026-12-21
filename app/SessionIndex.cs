using System;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Map=System.Collections.Generic.Dictionary<string,object>;

namespace QuotaDesk {
internal static partial class SessionIndex {
    const string Native="winsqlite3.dll";
    const CallingConvention C=CallingConvention.Cdecl;
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Native,CallingConvention=C)] static extern int sqlite3_open_v2(byte[] path,out IntPtr db,int flags,IntPtr vfs);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Native,CallingConvention=C)] static extern int sqlite3_close(IntPtr db);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Native,CallingConvention=C)] static extern int sqlite3_busy_timeout(IntPtr db,int ms);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Native,CallingConvention=C)] static extern int sqlite3_prepare_v2(IntPtr db,byte[] sql,int len,out IntPtr stmt,IntPtr end);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Native,CallingConvention=C)] static extern int sqlite3_step(IntPtr stmt);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Native,CallingConvention=C)] static extern int sqlite3_finalize(IntPtr stmt);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Native,CallingConvention=C)] static extern IntPtr sqlite3_column_text16(IntPtr stmt,int index);
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport(Native,CallingConvention=C,CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern int sqlite3_bind_text16(IntPtr stmt,int i,string s,int n,IntPtr copy);
    static byte[] Utf(string s){return Encoding.UTF8.GetBytes(s+"\0");}
    static void Sql(IntPtr db,string sql,Action<IntPtr> row,params string[] args){
        IntPtr stmt;
        if(sqlite3_prepare_v2(db,Utf(sql),-1,out stmt,IntPtr.Zero)!=0)throw new IOException();
        try{
            for(int i=0;i<args.Length;i++)
                if(sqlite3_bind_text16(stmt,i+1,args[i],-1,new IntPtr(-1))!=0)throw new IOException();
            int rc;
            while((rc=sqlite3_step(stmt))==100)if(row!=null)row(stmt);
            if(rc!=101)throw new IOException();
        }finally{sqlite3_finalize(stmt);}
    }
    static string Text(IntPtr s,int i){return Marshal.PtrToStringUni(sqlite3_column_text16(s,i))??"";}
    static bool Plain(string file){return (File.GetAttributes(file)&FileAttributes.ReparsePoint)==0;}
    const string Rollout=@"rollout-\d{4}-\d\d-\d\dT\d\d-\d\d-\d\d-([0-9a-f-]{36})(?:_[0-9a-f-]{36})?\.jsonl\z";
    static readonly Regex Relative=new Regex(@"\Asessions\\\d{4}\\\d\d\\\d\d\\"+Rollout,RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static readonly Regex ArchivedRelative=new Regex(@"\Aarchived_sessions\\"+Rollout,RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static string LocalPath(string stored){
        var path=(stored??"").Replace('/','\\');
        return path.StartsWith(@"\\?\")?path.Substring(4):path;
    }
    static string LogicalPath(string stored){
        var path=LocalPath(stored);
        return path.EndsWith(".jsonl.zst",StringComparison.OrdinalIgnoreCase)?path.Substring(0,path.Length-4):path;
    }
    static string Resolve(string home,string original,string id,string stored,bool sharedOnly=false,Action<Map> inspect=null,bool archived=false){
        string path=LogicalPath(stored);
        if(!path.StartsWith(home+"\\",StringComparison.OrdinalIgnoreCase))return null;
        string relative=path.Substring(home.Length+1);
        var match=(archived?ArchivedRelative:Relative).Match(relative);
        Guid key;
        if(!match.Success||!Guid.TryParseExact(id,"D",out key)||!String.Equals(match.Groups[1].Value,id,StringComparison.OrdinalIgnoreCase))return null;
        var logical=Path.Combine(original,relative);
        // 客户端压缩后索引仍可保留 .jsonl。只允许同一完整文件名的 .zst，不能按 ID 猜选分支。
        var file=File.Exists(logical)?logical:logical+".zst";
        if(!File.Exists(file))return null;
        for(string f=file;f!=original;f=Path.GetDirectoryName(f))if(!Plain(f))return null;
        var meta=Header(file,id);
        if(meta==null||(sharedOnly&&!Object.Equals(Json.Val(meta,"account_scoped"),false)))return null;
        if(inspect!=null)inspect(meta);
        return logical;
    }
    static Map Header(string file,string id){
        // 只核对元数据首行，绝不根据会话 ID 猜选同一会话的其他分支文件。
        try{using(var input=CompressedHistory.Open(file)){
            var bytes=new byte[16384];
            int size=0,end=-1;
            while(size<2097152){
                if(size==bytes.Length){
                    if(size==0)break;
                    Array.Resize(ref bytes,Math.Min(size*2,2097152));
                }
                int n=input.Read(bytes,size,bytes.Length-size);
                if(n==0)break;
                end=Array.IndexOf(bytes,(byte)10,size,n);
                if(end>=0)break;
                size+=n;
            }
            if(end<0)return null;
            try{
                var meta=Json.Parse(new UTF8Encoding(false,true).GetString(bytes,0,end).TrimStart('\uFEFF'));
                var payload=Json.Obj(meta,"payload");
                if(Json.Str(meta,"type")!="session_meta"||Json.Str(payload,"id")!=id)return null;
                return payload;
            }catch(ArgumentException){return null;}catch(InvalidOperationException){return null;}
        }}catch(Exception){return null;}
    }
    static void WithIndex(string original,Action<IntPtr> action){
        WithDatabase(original,"state_5.sqlite",false,action);
    }
    static void WithDatabase(string original,string name,bool write,Action<IntPtr> action){
        string file=Path.Combine(original,name);
        if(!File.Exists(file)||!Plain(original)||!Plain(file))throw new IOException();
        foreach(var suffix in new[]{"-wal","-shm","-journal"})if(File.Exists(file+suffix)&&!Plain(file+suffix))throw new IOException();
        IntPtr db;
        int result=sqlite3_open_v2(Utf(file),out db,write?2:1,IntPtr.Zero);
        try{
            if(result!=0)throw new IOException();
            sqlite3_busy_timeout(db,write?1200:500);
            Sql(db,"PRAGMA trusted_schema=OFF",null);
            if(!write)Sql(db,"PRAGMA query_only=ON",null);
            action(db);
        }finally{if(db!=IntPtr.Zero)sqlite3_close(db);}
    }
    static void Transaction(IntPtr db,Action update){
        Sql(db,"BEGIN IMMEDIATE",null);
        try{update();Sql(db,"COMMIT",null);}
        catch{try{Sql(db,"ROLLBACK",null);}catch{}throw;}
    }
}
}
