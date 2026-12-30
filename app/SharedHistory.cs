using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace QuotaDesk {
internal static class SharedHistory {
    const uint Junction=0xA0000003,SetPoint=0x900A4,GetPoint=0x900A8,DeletePoint=0x900AC;
    const uint OpenReparseDirectory=0x02200000;
    const string UnsafePath="无法确认会话目录的实际位置，已停止。未移动原会话。";
    const string Occupied="该账号目录已有独立会话，无法直接共享。请先保留并核对旧版记录。";
    static readonly string[] Folders={"sessions","archived_sessions"};
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
    static extern uint GetFileAttributesW(string path);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
    static extern SafeFileHandle CreateFileW(string path,uint access,uint share,IntPtr security,
        uint creation,uint flags,IntPtr template);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool DeviceIoControl(SafeFileHandle h,uint code,byte[] input,int inputLength,
        [Out] byte[] output,int outputLength,out int returned,IntPtr overlapped);
    [DllImport("kernel32.dll",SetLastError=true)]
    static extern bool GetFileInformationByHandle(SafeFileHandle h,[Out] byte[] info);
    static int Attr(string path){
        uint value=GetFileAttributesW(path);
        if(value!=uint.MaxValue)return (int)value;
        int error=Marshal.GetLastWin32Error();
        if(error==2||error==3)return -1;
        throw new Problem(UnsafePath);
    }
    static bool IsPlain(int attr){return attr>=0&&(attr&0x410)==0x10;}
    static string Root(string path){
        if(String.IsNullOrWhiteSpace(path)||!Regex.IsMatch(path,@"^[a-zA-Z]:\\"))throw new Problem(UnsafePath);
        var dir=new DirectoryInfo(path);
        if(dir.Parent==null)throw new Problem(UnsafePath);
        for(var here=dir;here!=null;here=here.Parent)
            if(!IsPlain(Attr(here.FullName)))throw new Problem(UnsafePath);
        return dir.FullName.TrimEnd('\\');
    }
    static SafeFileHandle Open(string folder,bool writable){
        var handle=CreateFileW(folder,writable?0x40000000U:0,3,IntPtr.Zero,3,OpenReparseDirectory,IntPtr.Zero);
        if(handle.IsInvalid){handle.Dispose();throw new Problem("无法锁定会话目录。请确认目录可访问并退出旧版独立窗口。");}
        return handle;
    }
    static bool IsPoint(SafeFileHandle handle){
        var info=new byte[52];
        if(!GetFileInformationByHandle(handle,info))throw new Problem(UnsafePath);
        int attr=BitConverter.ToInt32(info,0);
        if((attr&0x10)==0)throw new Problem(UnsafePath);
        return (attr&0x400)!=0;
    }
    static void CheckConfig(string path){
        string cfg=Path.Combine(path,"config.toml");
        int attrs=Attr(cfg);
        if(attrs==-1)return;
        if((attrs&0x410)!=0||new FileInfo(cfg).Length>4194304)throw new Problem(UnsafePath);
        foreach(string line in File.ReadLines(cfg)){
            if(Regex.IsMatch(line,@"^\s*(?:[^#=]*\.)?[""']?sqlite_home[""']?\s*=",RegexOptions.IgnoreCase))
                throw new Problem("检测到自定义 sqlite_home，无法安全共用默认会话索引。");
        }
    }
    static void Verify(SafeFileHandle h,string target){
        var buf=new byte[16384];int count;
        if(!DeviceIoControl(h,GetPoint,null,0,buf,buf.Length,out count,IntPtr.Zero)||
           count<16||BitConverter.ToUInt32(buf,0)!=Junction||
           8+BitConverter.ToUInt16(buf,4)!=count)throw new Problem(UnsafePath);
        int offset=16+BitConverter.ToUInt16(buf,8),length=BitConverter.ToUInt16(buf,10);
        if((offset&1)!=0||(length&1)!=0||length<=0||offset+length>count||
            !String.Equals(Encoding.Unicode.GetString(buf,offset,length),@"\??\"+target,StringComparison.OrdinalIgnoreCase))
            throw new Problem("已有目录链接指向其他位置，未更改该链接。");
    }
#if QA
    // 只有隔离测试需要构造旧版联接。正式版没有安装新联接的入口。
    static void Put16(byte[] dst,int offset,int value){
        Array.Copy(BitConverter.GetBytes(checked((ushort)value)),0,dst,offset,2);
    }
    static void Install(SafeFileHandle h,string target){
        byte[] nt=Encoding.Unicode.GetBytes(@"\??\"+target),display=Encoding.Unicode.GetBytes(target);
        byte[] data=new byte[20+nt.Length+display.Length];
        if(data.Length>16384)throw new Problem(UnsafePath);
        BitConverter.GetBytes(Junction).CopyTo(data,0);
        Put16(data,4,data.Length-8);Put16(data,10,nt.Length);
        Put16(data,12,nt.Length+2);Put16(data,14,display.Length);
        nt.CopyTo(data,16);display.CopyTo(data,18+nt.Length);
        int n;
        if(!DeviceIoControl(h,SetPoint,data,data.Length,null,0,out n,IntPtr.Zero))
            throw new Problem("Windows 无法建立会话目录联接。请检查本地 NTFS 权限和目录是否为空。");
        Verify(h,target);
    }
#endif
    static void Unlink(string local,string target){
        // 只移除联接，不遍历或删除目标目录。
        if(Attr(local)<0)return;
        using(var h=Open(local,true)){
            if(!IsPoint(h))return;
            Verify(h,target);
            byte[] header=new byte[8];BitConverter.GetBytes(Junction).CopyTo(header,0);
            int n;
            if(!DeviceIoControl(h,DeletePoint,header,header.Length,null,0,out n,IntPtr.Zero)||IsPoint(h))
                throw new Problem("未能解除会话目录联接，请关闭占用目录的程序后重试。");
        }
    }
    // 正式版仅检查已有目录，或在用户单独确认时断开无引用的旧版联接。
    static int Run(string profile,string original,int action,int mask=3){
        try{
            profile=Root(profile);original=Root(original);
            if((profile+"\\").StartsWith(original+"\\",StringComparison.OrdinalIgnoreCase)||
               (original+"\\").StartsWith(profile+"\\",StringComparison.OrdinalIgnoreCase))throw new Problem(UnsafePath);
            using(var p=Open(profile,false))using(var o=Open(original,false)){
                if(IsPoint(p)||IsPoint(o))throw new Problem(UnsafePath);
                if(action!=2){CheckConfig(profile);CheckConfig(original);}
                bool[] apply=new bool[2];
                for(int i=0;i<2;i++){
                    if((mask&(1<<i))==0)continue;
                    string target=Path.Combine(original,Folders[i]),local=Path.Combine(profile,Folders[i]);
                    int sourceAttr=Attr(target),destAttr=Attr(local);
                    if(sourceAttr!=-1&&!IsPlain(sourceAttr))throw new Problem(UnsafePath);
                    if(action!=2&&i==0&&sourceAttr==-1)throw new Problem("原 Codex 还没有 sessions 目录，无法共享会话。");
                    if(destAttr!=-1){
                        using(var h=Open(local,false)){
                            if(IsPoint(h)){
                                Verify(h,target);
                                if(action!=2&&sourceAttr==-1)throw new Problem("原会话目录缺失，请先核对。");
                                apply[i]=action==2;
                                continue;
                            }
                            if(action!=2&&Directory.EnumerateFileSystemEntries(local).Any())throw new Problem(Occupied);
                        }
                    }
                    if(action==3)throw new Problem("会话目录联接已变化，请重新切换。");
                    apply[i]=action==1;
                }
                if(action==0||action==3)return 0;
                if(action==2){
                    for(int i=0;i<2;i++)if(apply[i])
                        Unlink(Path.Combine(profile,Folders[i]),Path.Combine(original,Folders[i]));
                    return 0;
                }
#if QA
                int created=0;
                bool[] made=new bool[2];
                try{
                    for(int i=0;i<2;i++){
                        if(!apply[i])continue;
                        string target=Path.Combine(original,Folders[i]),local=Path.Combine(profile,Folders[i]);
                        // 在首次归档之前也必须联接，否则客户端会在账号目录里独立创建归档。
                        if(i==1&&Attr(target)==-1)Directory.CreateDirectory(target);
                        using(var source=Open(target,false)){
                            if(IsPoint(source))throw new Problem(UnsafePath);
                            if(Attr(local)==-1)Directory.CreateDirectory(local);
                            using(var h=Open(local,true)){
                                if(IsPoint(h))throw new Problem(UnsafePath);
                                if(Directory.EnumerateFileSystemEntries(local).Any())throw new Problem(Occupied);
                                Install(h,target);made[i]=true;created|=1<<i;
                            }
                        }
                    }
                }catch{
                    for(int i=0;i<2;i++)if(made[i])Unlink(Path.Combine(profile,Folders[i]),Path.Combine(original,Folders[i]));
                    throw;
                }
                return created;
#else
                throw new Problem(UnsafePath);
#endif
            }
        }catch(Problem){throw;}catch{throw new Problem(UnsafePath);}
    }
    internal static void Check(string profile,string original){Run(profile,original,0);}
    // 只识别已经存在的布局。切换和启动均不得创建、拆除或更换联接。
    // 存在独立会话的配置沿用自己的数据库，避免把独立文件登记到默认索引。
    internal static string IndexRoot(string profile,string original){
        Root(profile);
        CheckConfig(profile);
        if(!HasLinks(profile))return profile;
        RequireLinks(profile,original);
        return original;
    }
    internal static bool EmptyOrMissing(string path){
        int attr=Attr(path);
        return attr==-1||IsPlain(attr)&&!Directory.EnumerateFileSystemEntries(path).Any();
    }
    internal static bool HasLinks(string profile){
        Root(profile);
        foreach(string folder in Folders){
            int attr=Attr(Path.Combine(profile,folder));
            if(attr<0)continue;
            if((attr&0x400)!=0)return true;
            if(!IsPlain(attr))throw new Problem(UnsafePath);
        }
        return false;
    }
#if QA
    // 新用户尚未发起过任务时可能没有 .codex 或 sessions。已有会话却少了目录时不做初始化。
    internal static bool FirstUse(string profile,string original){
        var source=Path.Combine(original,"sessions");
        if(Attr(source)!=-1){Check(profile,original);return false;}
        Root(profile);CheckConfig(profile);
        if(Attr(original)==-1)Root(Path.GetDirectoryName(original));
        else{
            Root(original);CheckConfig(original);
            string archived=Path.Combine(original,"archived_sessions"),lookup=Path.Combine(original,"session_index.jsonl");
            int lookupAttr=Attr(lookup);
            if(!EmptyOrMissing(archived)||
               lookupAttr!=-1&&((lookupAttr&0x410)!=0||new FileInfo(lookup).Length>0)||
               !SessionIndex.EmptyHistory(original))
                throw new Problem("发现历史索引但原 sessions 目录缺失。请核对原目录后再切换。");
        }
        foreach(string name in Folders){
            string local=Path.Combine(profile,name);
            if(Attr(local)!=-1&&(!IsPlain(Attr(local))||Directory.EnumerateFileSystemEntries(local).Any()))
                throw new Problem(Occupied);
        }
        return true;
    }
    internal static int Mount(string profile,string original){
        if(FirstUse(profile,original)){
            Directory.CreateDirectory(original);
            Root(original);
            using(var h=Open(original,false)){
                if(IsPoint(h))throw new Problem(UnsafePath);
                Directory.CreateDirectory(Path.Combine(original,"sessions"));
            }
        }
        return Ensure(profile,original);
    }
    internal static int Ensure(string profile,string original){return Run(profile,original,1);}
#endif
    internal static void RequireLinks(string profile,string original){Run(profile,original,3);}
    internal static void Detach(string profile,string original){Run(profile,original,2);}
}
}
