using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace QuotaDesk {
// 程序只在需要时从自身资源载入固定版本的托管解压库。磁盘上不生成解压后的聊天文件。
internal static class CompressedHistory {
    static readonly Lazy<ConstructorInfo> Decoder=new Lazy<ConstructorInfo>(Load);
    static ConstructorInfo Load(){
        var libraries=new Dictionary<string,Assembly>(StringComparer.Ordinal);
        Assembly host=typeof(CompressedHistory).Assembly;
        foreach(string name in new[]{"System.Buffers","System.Numerics.Vectors","System.Runtime.CompilerServices.Unsafe",
            "System.Memory","System.Threading.Tasks.Extensions","ZstdSharp"}){
            using(var stream=host.GetManifestResourceStream("QuotaDesk.Embedded."+name+".dll")){
                if(stream==null||stream.Length>2048000)throw new InvalidDataException();
                using(var output=new MemoryStream()){
                    stream.CopyTo(output);
                    Assembly library=Assembly.Load(output.ToArray());
                    if(library.GetName().Name!=name)throw new InvalidDataException();
                    libraries.Add(name,library);
                }
            }
        }
        AppDomain.CurrentDomain.AssemblyResolve+=(sender,args)=>{
            if(args.RequestingAssembly==null||!libraries.ContainsValue(args.RequestingAssembly))return null;
            Assembly library;
            var expected=new AssemblyName(args.Name);
            if(!libraries.TryGetValue(expected.Name,out library))return null;
            var actual=library.GetName();
            return BitConverter.ToString(expected.GetPublicKeyToken()??new byte[0])==
                   BitConverter.ToString(actual.GetPublicKeyToken()??new byte[0])?library:null;
        };
        return libraries["ZstdSharp"].GetType("ZstdSharp.DecompressionStream",true)
            .GetConstructor(new[]{typeof(Stream),typeof(int),typeof(bool),typeof(bool)});
    }
    internal static Stream Open(string file){
        var raw=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
        if(!file.EndsWith(".zst",StringComparison.OrdinalIgnoreCase))return raw;
        try{return (Stream)Decoder.Value.Invoke(new object[]{raw,32768,true,false});}
        catch{raw.Dispose();throw new InvalidDataException();}
    }
}
}
