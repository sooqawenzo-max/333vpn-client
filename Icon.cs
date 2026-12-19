using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Collections.Generic;

class MakeIcon {
 static void Main(){
  var sizes=new[]{16,24,32,48,64,128,256};
  var icons=new List<byte[]>();
  foreach(int n in sizes){
   using(var b=new Bitmap(n,n,PixelFormat.Format32bppArgb))
   using(var g=Graphics.FromImage(b))
   using(var ms=new MemoryStream()){
    g.Clear(Color.Black);
    int d=Math.Max(1,n/32);
    for(int i=0;i<d;i++)g.DrawRectangle(Pens.White,i,i,n-1-2*i,n-1-2*i);
    int unit=Math.Max(1,(n-2*d)/13);
    int x=(n-11*unit)/2,y=(n-7*unit)/2;
    for(int i=0;i<3;i++){
     int l=x+4*unit*i;
     for(int j=0;j<3;j++)g.FillRectangle(Brushes.White,l,y+j*3*unit,3*unit,unit);
     g.FillRectangle(Brushes.White,l+2*unit,y,unit,7*unit);
    }
    b.Save(ms,ImageFormat.Png); icons.Add(ms.ToArray());
   }
  }
  using(var w=new BinaryWriter(File.Create(@"app\333.ico"))){
   w.Write((short)0);w.Write((short)1);w.Write((short)sizes.Length);
   int pos=6+16*sizes.Length;
   for(int i=0;i<sizes.Length;i++){
    int n=sizes[i];w.Write((byte)n);w.Write((byte)n);w.Write((short)0);
    w.Write((short)1);w.Write((short)32);w.Write(icons[i].Length);w.Write(pos);pos+=icons[i].Length;
   }
   foreach(var bytes in icons)w.Write(bytes);
  }
 }
}
