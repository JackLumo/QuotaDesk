using System;
using System.Text;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;

namespace QuotaDesk {
internal static class Desktop {
    internal static string Data(string id){
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"QuotaDesk","Desktop",id);
    }
    internal static bool Valid(string id){Guid g;return Guid.TryParseExact(id,"N",out g);}
    internal static Process Existing(string id,string stamp){
        if(!Valid(id)||String.IsNullOrEmpty(stamp))return null;
        int pid;long ticks;var parts=stamp.Split(' ');
        if(parts.Length!=2||!Int32.TryParse(parts[0],out pid)||!long.TryParse(parts[1],out ticks))return null;
        Process proc=null;
        try{
            proc=Process.GetProcessById(pid);
            if(proc.StartTime.ToUniversalTime().Ticks==ticks&&proc.ProcessName.Equals("ChatGPT",StringComparison.OrdinalIgnoreCase)
                &&Official.Verify(proc.MainModule.FileName))return proc;
        }catch{}
        if(proc!=null)proc.Dispose();
        return null;
    }
    internal static bool Running(string home){
        try{
            var id=Path.GetFileName(home);
            if(!Valid(id))return false;
            string stamp=Path.Combine(Data(id),"quota-window.pid");
            if(!File.Exists(stamp))return false;
            using(var app=Existing(id,File.ReadAllText(stamp)))return app!=null;
        }catch{return true;}
    }
}
}
