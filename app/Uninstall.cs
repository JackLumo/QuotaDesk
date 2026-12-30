using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace QuotaDesk {
// 只处理当前运行的文件，无路径参数、卸载清单、临时脚本、计划任务或重启删除项。
internal static class Uninstall {
    internal static string Validate(string assembly,string process){
        if(String.IsNullOrWhiteSpace(assembly)||!Path.IsPathRooted(assembly)||
           !String.Equals(assembly,process,StringComparison.OrdinalIgnoreCase)||
           !String.Equals(Path.GetExtension(assembly),".exe",StringComparison.OrdinalIgnoreCase)||
           !String.Equals(Path.GetFullPath(assembly),assembly,StringComparison.OrdinalIgnoreCase)||
           assembly.StartsWith(@"\\",StringComparison.Ordinal)||assembly.IndexOf(':',2)>=0)
            throw new IOException("unrecognized program path");
        var file=new FileInfo(assembly);
        if(!file.Exists||(file.Attributes&(FileAttributes.ReadOnly|FileAttributes.ReparsePoint|FileAttributes.Directory))!=0)
            throw new IOException("not a writable executable");
        for(var dir=file.Directory;dir!=null;dir=dir.Parent)
            if((dir.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("redirected folder");
        return file.FullName;
    }

    internal static void Prepare(){
        using(var self=Process.GetCurrentProcess()){
            var exe=Validate(Assembly.GetExecutingAssembly().Location,self.MainModule.FileName);
            string script;
            using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("Uninstall.ps1"))
            using(var reader=new StreamReader(input,Encoding.UTF8))script=reader.ReadToEnd();
            // 路径只作为进程环境中的数据传递，绝不拼进 PowerShell 命令。
            if(script.Contains("\""))throw new InvalidDataException();
            if(String.IsNullOrWhiteSpace(script))throw new InvalidDataException();
            var ps=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe");
            var info=new ProcessStartInfo(ps,"-NoLogo -NoProfile -NonInteractive -WindowStyle Hidden -Command \""+script+"\""){
                UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,
                WorkingDirectory=Environment.SystemDirectory,RedirectStandardInput=true,RedirectStandardOutput=true};
            info.EnvironmentVariables["QD_PROGRAM_FILE"]=exe;
            info.EnvironmentVariables["QD_PROGRAM_PID"]=self.Id.ToString(CultureInfo.InvariantCulture);
            info.EnvironmentVariables["QD_PROGRAM_START"]=self.StartTime.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture);
            using(var file=new FileStream(exe,FileMode.Open,FileAccess.Read,FileShare.Read))
            using(var sha=SHA256.Create()){
                info.EnvironmentVariables["QD_PROGRAM_HASH"]=Convert.ToBase64String(sha.ComputeHash(file));
                using(var helper=Process.Start(info)){
                    try{
                        var ready=helper.StandardOutput.ReadLineAsync();
                        if(!ready.Wait(12000)||ready.Result!="READY")throw new IOException("uninstall unavailable");
                        helper.StandardInput.WriteLine("CONFIRM");
                        helper.StandardInput.Flush();
                    }finally{helper.StandardInput.Close();}
                }
            }
        }
    }
}
}
