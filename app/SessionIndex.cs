using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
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
    static readonly Regex Relative=new Regex(@"^sessions\\\d{4}\\\d\d\\\d\d\\rollout-\d{4}-\d\d-\d\dT\d\d-\d\d-\d\d-([0-9a-f-]{36})(?:_[0-9a-f-]{36})?\.jsonl$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    static string LocalPath(string stored){
        var path=stored.Replace('/','\\');
        return path.StartsWith(@"\\?\")?path.Substring(4):path;
    }
    static string Resolve(string home,string original,string id,string stored){
        string path=LocalPath(stored);
        if(!path.StartsWith(home+"\\",StringComparison.OrdinalIgnoreCase))return null;
        string relative=path.Substring(home.Length+1);
        var match=Relative.Match(relative);
        Guid key;
        if(!match.Success||!Guid.TryParseExact(id,"D",out key)||!String.Equals(match.Groups[1].Value,id,StringComparison.OrdinalIgnoreCase))return null;
        var file=Path.Combine(original,relative);
        if(!File.Exists(file))return null;
        for(string f=file;f!=original;f=Path.GetDirectoryName(f))if(!Plain(f))return null;
        return Header(file,id)==null?null:file;
    }
    static Map Header(string file,string id){
        // 只核对元数据首行，绝不根据会话 ID 猜选同一会话的其他分支文件。
        using(var input=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
            var bytes=new byte[Math.Min(16384L,input.Length)];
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
                var meta=Json.Parse(Encoding.UTF8.GetString(bytes,0,end).TrimStart('\uFEFF'));
                var payload=Json.Obj(meta,"payload");
                if(Json.Str(meta,"type")!="session_meta"||Json.Str(payload,"id")!=id)return null;
                return payload;
            }catch(ArgumentException){return null;}catch(InvalidOperationException){return null;}
        }
    }
    static void WithIndex(string original,bool write,Action<IntPtr> action){
        WithDatabase(original,"state_5.sqlite",write,action);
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
    internal static int Normalize(string original,IEnumerable<string> homes,string attached=null){
        if(!File.Exists(Path.Combine(original,"state_5.sqlite")))return 0;
        var allowed=new List<string>();
        foreach(var h in homes){
            if(!Directory.Exists(h)||(!File.Exists(LocalProfiles.Marker(h))&&h!=attached))continue;
            try{SharedHistory.Check(h,original);allowed.Add(h);}catch(Problem){}
        }
        if(allowed.Count==0)return 0;
        var fixes=new List<string[]>();
        WithIndex(original,true,db=>{
            Sql(db,"SELECT id,rollout_path FROM threads WHERE archived=0 AND instr(rollout_path,?1)=0",
                s=>{
                    string id=Text(s,0),path=Text(s,1);
                    foreach(var h in allowed){
                        var canonical=Resolve(h,original,id,path);
                        if(canonical==null)continue;
                        fixes.Add(new[]{canonical,id,path});break;
                    }
                },original+"\\");
            if(fixes.Count==0)return;
            Transaction(db,()=>{
                foreach(var change in fixes)
                    Sql(db,"UPDATE threads SET rollout_path=?1 WHERE id=?2 AND rollout_path=?3 AND archived=0",null,change);
            });
        });
        return fixes.Count;
    }
}
}
