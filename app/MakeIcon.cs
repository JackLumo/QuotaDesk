using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
class MakeIcon {
 static byte[] Icon(int px){
     var source=new BitmapImage();
     source.BeginInit();
     source.CacheOption=BitmapCacheOption.OnLoad;
     source.UriSource=new Uri(Path.GetFullPath("QuotaDesk.png"));
     source.DecodePixelWidth=px;
     source.EndInit();
     if(source.PixelWidth!=px||source.PixelHeight!=px)throw new InvalidDataException("Expected a square QuotaDesk.png");
     var bitmap=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);
     var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
     using(var stream=new MemoryStream()){png.Save(stream);return stream.ToArray();}
 }
 [STAThread] static void Main(){
     var sizes=new[]{16,20,24,32,40,48,64,96,128,256};
     var frames=new List<byte[]>();
     using(var file=new BinaryWriter(File.Create("QuotaDesk.ico"))){
         file.Write((short)0);file.Write((short)1);file.Write((short)sizes.Length);
         int offset=6+sizes.Length*16;
         foreach(int px in sizes){
             byte[] f=Icon(px);frames.Add(f);
             file.Write((byte)px);file.Write((byte)px);file.Write((short)0);file.Write((short)1);file.Write((short)32);
             file.Write(f.Length);file.Write(offset);offset+=f.Length;
         }
         foreach(var f in frames)file.Write(f);
     }
 }
}
