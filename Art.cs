using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;

namespace Three {
internal static class Art {
    internal static readonly Brush White=Brushes.White,Black=Brushes.Black;
    static readonly Dictionary<string,string[]> glyphs=new Dictionary<string,string[]>();
    static void Add(string name,params string[] lines){glyphs[name]=lines;}
    static Art(){
        Add("power","000001100000","000001100000","001001100100","011001100110","110001100011","110001100011","110000000011","110000000011","011000000110","001100001100","000111111000");
        Add("pin","0001111000","0011111100","0110000110","1100110011","1101111011","1100110011","0110000110","0111001110","0011111100","0001111000","0000110000");
        Add("apps","11111011111","10001010001","10001010001","10001010001","11111011111","00000000000","11111011111","10001011111","10001011111","10001011111","11111011111");
        Add("profile","0001111000","0010000100","0010000100","0010000100","0001111000","0000000000","0011111100","0100000010","1000000001","1111111111");
        Add("search","0011110000","0100001000","1000000100","1000000100","1000000100","1000000100","0100001100","0011110110","0000000011","0000000001");
        Add("arrow","11000","01100","00110","00011","00110","01100","11000");
        Add("left","00011","00110","01100","11000","01100","00110","00011");
        Add("down","110000011","011000110","001101100","000111000","000010000");
        Add("refresh","001111001","010000101","100000011","100001111","000000000","111100001","110000001","101000010","100111100");
        Add("add","00011000","00011000","00011000","11111111","11111111","00011000","00011000","00011000");
        Add("folder","11111000000","10001111111","10000000001","11111111111","10000000001","10000000001","10000000001","11111111111");
        Add("copy","111111100","100000100","101111111","101000001","101000001","101000001","111000001","001000001","001111111");
        Add("delete","000111000","111111111","010000010","010101010","010101010","010101010","010101010","010000010","011111110");
        Add("log","111111111","100000001","101111101","100000001","101111101","100000001","101110001","100000001","111111111");
        Add("tick","000000011","000000111","000001110","110011100","111111000","011110000","001100000");
        Add("x","110000011","011000110","001101100","000111000","000010000","000111000","001101100","011000110","110000011");
        Add("down","110000011","011000110","001101100","000111000","000010000");
        Add("link","0000011110","0000100001","0001000001","0010010010","0000100100","0101001000","1000010000","1000100000","0111000000");
        Add("clock","001111100","010010010","100010001","100010001","100011101","100000001","100000001","010000010","001111100");
        Add("shield","0000110000","0011111100","1110000111","1100000011","1100000011","1100000011","0110000110","0011001100","0001111000","0000110000");
        Add("chat","01111111110","11000000011","10000000001","10110101101","10000000001","11000000011","01111111110","00110000000","00100000000");
        Add("browser","11111111111","10000000001","11111111111","10000000001","10000000001","10000000001","10000000001","11111111111");
        Add("game","0011111100","0111111110","1101111011","1000111101","1101110111","1110000111","1100000011");
        Add("stop","11111111","11111111","11111111","11111111","11111111","11111111","11111111","11111111");
        Add("star","00000100000","00001110000","00001010000","11111011111","10000000001","01000000010","00100000100","00100100100","01001001010","01110001110","01000000010");
        Add("favorite","00000100000","00001110000","00001110000","11111111111","11111111111","01111111110","00111111100","00111111100","01111011110","01110001110","01000000010");
        Add("swap","00000001000","00000000100","11111111110","00000000100","00000001000","00010000000","00100000000","01111111111","00100000000","00010000000");
        Add("bolt","0000011100","0000111000","0001110000","0011100000","0111111110","1111111100","0000111000","0001110000","0011100000","0011000000","0010000000");
        Add("undo","00010000000","00110000000","01111111100","11111111110","01110000111","00110000011","00010000011","00000000111","00001111110","00001111100");
        Add("group","00000011000","00110100010","01001000010","01001011000","00110000010","00000011101","01111000001","10000100001","10000101111","11111100000");
        Add("graph","11000000000","11000000000","11000001111","11000001111","11011001111","11111011001","11101110000","11000000000","11111111111");
        Add("min","11111111");
        Add("tune","00110000000","11111111111","00110000000","00000001100","11111111111","00000001100","00000000000","00001100000","11111111111","00001100000");
        Add("help","001111100","011000110","110000011","000000011","000001110","000111000","000110000","000000000","000110000","000110000");
        Add("lock","00011111000","00110001100","01100000110","01100000110","01100000110","11111111111","11111111111","11110001111","11110001111","11111011111","11111011111","11111111111");
        Add("crest","0000000011100000000","0000001111111000000","0000111000001110000","0011100000000011100","1110000000000000111","1100000000000000011","1100000000000000011","1100000000000000011","1100000000000000011","1100000000000000011","1100000000000000011","1100000000000000011","1100000000000000011","0110000000000000110","0110000000000000110","0011000000000001100","0001100000000011000","0000111000001110000","0000001110111000000","0000000011100000000");
        Add("compact","111111111111","100000000001","100000000001","100001111111","100001000001","100001000001","100001000001","111111111111");
        Add("expand","11110001111","10000000001","10000000001","10000000001","00000000000","00000000000","10000000001","10000000001","10000000001","11110001111");
        Add("tack","00111111100","00010001000","00010001000","00010001000","00100000100","01000000010","01111111110","00000100000","00000100000","00000100000");
    }
    [ThreadStatic] static Dictionary<string,Bitmap> sprites;
    internal static void Clear(){
        if(sprites==null)return;
        foreach(var image in sprites.Values)image.Dispose();
        sprites.Clear();
    }
    internal static void Icon(Graphics g,string k,int x,int y,int size,Brush ink){
        string[] lines;
        if(!glyphs.TryGetValue(k,out lines))return;
        if(sprites==null)sprites=new Dictionary<string,Bitmap>();
        string key=(char)(size+(ink==White?32:0))+k;
        Bitmap sprite;
        if(!sprites.TryGetValue(key,out sprite)){
            sprite=new Bitmap(lines[0].Length*size,lines.Length*size,PixelFormat.Format32bppPArgb);
            using(var surface=Graphics.FromImage(sprite)){
                for(int i=0;i<lines.Length;i++)
                    for(int j=0;j<lines[i].Length;j++)
                        if(lines[i][j]=='1')surface.FillRectangle(ink,j*size,i*size,size,size);
            }
            sprites.Add(key,sprite);
        }
        g.DrawImageUnscaled(sprite,x-sprite.Width/2,y-sprite.Height/2);
    }
    internal static string AppIcon(string name){
        var s=name.ToLowerInvariant();
        if(s.Contains("discord")||s.Contains("gram")||s.Contains("chat")||s.Contains("whatsapp"))return "chat";
        if(s=="csgo"||s=="cs2"||s=="steam"||s.Contains("game")||s.Contains("dota")||s.Contains("valorant"))return "game";
        return "browser";
    }
    internal static void Dots(Graphics g,int x,int y,int width){
        if(sprites==null)sprites=new Dictionary<string,Bitmap>();
        string key="dot"+width;
        Bitmap tile;
        if(!sprites.TryGetValue(key,out tile)){
            tile=new Bitmap(width+1,2,PixelFormat.Format32bppPArgb);
            using(var c=Graphics.FromImage(tile))
                for(int k=0;k<width;k+=6)c.FillRectangle(White,k,0,2,2);
            sprites.Add(key,tile);
        }
        g.DrawImageUnscaled(tile,x,y);
    }
    internal static void Star(Graphics g,int x,int y,int size){
        g.FillRectangle(White,x-size,y,2*size+2,2);g.FillRectangle(White,x,y-size,2,2*size+2);
        if(size>=7){g.FillRectangle(White,x-2,y-2,6,6);g.FillRectangle(Black,x,y,2,2);}
    }
    internal static void Spinner(Graphics g,int x,int y,double t,Brush b){
        for(int i=0;i<7;i++){
            double a=2*Math.PI*(Math.Floor(t*16)-i)/10;
            int k=i<2?5:i<4?4:2;
            g.FillRectangle(b,x+(int)Math.Round(10*Math.Cos(a))-k/2,y+(int)Math.Round(10*Math.Sin(a))-k/2,k,k);
        }
    }
    internal static void Bars(Graphics g,int x,int y,int n,Brush ink){
        for(int j=0;j<4;j++){
            int h=j<n?4+j*4:2;
            g.FillRectangle(ink,x+j*6,y+8-h,4,h);
        }
    }
}
// Pixel globe. Project a hand-drawn equirectangular map onto the visible hemisphere.
internal sealed class Globe:IDisposable {
    const int R=26,N=R*2+1;
    readonly int[] lon=new int[N*N],lat=new int[N*N],shade=new int[N*N],kind=new int[N*N];
    readonly bool[,] land=new bool[360,181];
    readonly Bitmap tile=new Bitmap(N,N,PixelFormat.Format32bppArgb);
    readonly Bitmap[] orbit={Orbit(0),Orbit(1)};
    static Bitmap Orbit(int layer){
        var b=new Bitmap(304,114,PixelFormat.Format32bppPArgb);
        using(var canvas=Graphics.FromImage(b)){
            for(int pass=0;pass<2;pass++)for(int i=0;i<200;i++){
                double angle=i*Math.PI/100;
                if((Math.Sin(angle)>0?1:0)!=layer)continue;
                int x=(int)Math.Round(139*Math.Cos(angle)/2)*2;
                int y=(int)Math.Round((34*Math.Sin(angle)-.24*x)/2)*2;
                if(pass==0){if(layer==1)canvas.FillRectangle(Brushes.Black,152+x-3,57+y-3,9,9);}
                else if(i%2==0||Math.Abs(x)>115)canvas.FillRectangle(Brushes.White,152+x,57+y,3,3);
            }
        }
        return b;
    }
    readonly int[] data=new int[N*N];
    int last=int.MinValue;
    public Globe(){
        using(var map=new Bitmap(360,181))
        using(var g=Graphics.FromImage(map)){
            g.Clear(Color.Black);
            Action<int[]> add=xy=>{
                var points=new Point[xy.Length/2];
                for(int i=0;i<points.Length;i++)points[i]=new Point(180+xy[2*i],90-xy[2*i+1]);
                g.FillPolygon(Brushes.White,points);
            };
            add(new[]{-169,65,-147,72,-123,70,-111,76,-90,71,-84,63,-79,70,-64,63,-54,47,-70,43,-80,31,-81,24,-88,30,-96,25,-92,18,-79,9,-83,6,-103,18,-118,30,-126,48,-137,59,-148,60,-162,54});
            add(new[]{-81,8,-70,13,-59,8,-50,0,-34,-6,-43,-21,-52,-28,-64,-45,-66,-55,-74,-49,-72,-24,-81,-7});
            add(new[]{-72,78,-46,84,-20,79,-24,67,-42,60,-53,67});
            add(new[]{-17,21,-10,33,1,37,11,37,12,32,27,32,33,29,42,12,51,11,44,1,39,-6,41,-16,34,-23,27,-33,17,-35,12,-23,12,-10,8,2,-1,6,-10,5,-17,13});
            add(new[]{-10,36,-9,44,-2,44,0,49,10,55,18,55,28,61,41,67,61,70,75,72,89,78,105,73,118,73,136,68,155,72,177,65,161,59,160,50,151,47,143,54,132,44,128,34,120,31,116,22,106,16,107,9,101,6,96,19,88,22,78,8,68,23,58,25,48,30,39,35,29,39,22,38,19,44,13,46,16,40,9,43,5,45,0,42,-5,36});
            add(new[]{4,58,11,66,21,71,31,70,22,63,18,56,12,55});
            add(new[]{33,30,44,30,57,23,48,15,41,13});
            add(new[]{-9,50,-6,59,-1,57,1,51});add(new[]{-25,66,-16,67,-13,64,-25,63});
            add(new[]{48,-12,51,-15,47,-25,44,-21});
            add(new[]{110,-21,128,-12,139,-16,143,-11,154,-27,146,-39,132,-33,114,-36});
            add(new[]{96,4,109,-4,115,5,122,6,117,-9,104,-7});
            add(new[]{128,31,142,42,144,45,145,38,138,33});
            for(int j=0;j<=180;j++)for(int i=0;i<360;i++)land[i,j]=map.GetPixel(i,j).R==255;
        }
        for(int i=0;i<data.Length;i++){
            double x=(i%N-R)/(double)R,y=(R-i/N)/(double)R;
            double radius=x*x+y*y;
            if(radius>1.026)continue;
            kind[i]=radius>.935?2:1;
            double z=Math.Sqrt(Math.Max(0,1-radius));
            lon[i]=(int)Math.Round(180*Math.Atan2(x,z)/Math.PI)+540;
            lat[i]=(int)Math.Round(90-180*Math.Asin(Math.Max(-1,Math.Min(1,y)))/Math.PI);
            shade[i]=(int)((x-y)*7);
        }
    }
    void Project(int turn){
        if(last==turn)return;last=turn;
        for(int i=0;i<data.Length;i++){
            if(kind[i]==0)continue;
            int x=i%N,y=i/N,u=(lon[i]+turn)%360,v=lat[i];
            int grid=(x+y)%2;
            bool coast=land[u,v];
            bool light=kind[i]==2;
            if(!light&&coast){
                light=shade[i]<2||grid==0||(shade[i]<6&&x%3==0);
                if(shade[i]<2&&x%4==0&&y%4==0)light=false;
            }else if(!light)light=grid==0&&(u%30<2||Math.Abs(v-90)<2||v%30==0);
            data[i]=light?unchecked((int)0xffffffff):unchecked((int)0xff000000);
        }
        var bits=tile.LockBits(new Rectangle(0,0,N,N),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
        System.Runtime.InteropServices.Marshal.Copy(data,0,bits.Scan0,data.Length);tile.UnlockBits(bits);
    }
    static readonly int[] stars={43,185, 87,243, 128,145, 169,201, 60,137, 156,266, 398,134, 458,171, 512,249, 413,248, 474,280, 98,205, 385,213, 139,229, 504,126, 117,277, 59,266, 483,225, 175,123};
    public void Draw(Graphics g,double t,double rotation,double activity){
        int cx=280,cy=208+(int)Math.Round(2*Math.Sin(t*1.7));
        for(int i=0;i<stars.Length;i+=2){
            int radius=i%6==0?4+(int)Math.Round(3*Math.Sin(t*2.7+i)):i%4==0?2:0;
            Art.Star(g,stars[i],stars[i+1],radius);
        }
        Project(((int)rotation)%360);
        for(int layer=0;layer<=1;layer++){
            g.DrawImageUnscaled(orbit[layer],cx-152,cy-57);
            double a=(rotation*.054+2.35)%(2*Math.PI);
            if((Math.Sin(a)>0?1:0)==layer){
                int dx=(int)Math.Round(139*Math.Cos(a)),dy=(int)Math.Round(34*Math.Sin(a)-dx*.24);
                g.FillRectangle(Brushes.Black,cx+dx-7,cy+dy-7,16,16);
                Art.Star(g,cx+dx,cy+dy,7+(int)(activity*3));
            }
            if(layer==0){
                var s=g.Save();g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
                g.DrawImage(tile,new Rectangle(cx-79,cy-79,N*3,N*3));g.Restore(s);
            }
        }
    }
    internal void Small(Graphics g,int x,int y,double t,double rotation){
        Project(((int)rotation)%360);
        int py=y+(int)Math.Round(Math.Sin(t*2));
        g.DrawImageUnscaled(tile,x-26,py-26);
        Art.Star(g,x-30,py-29,2);
        Art.Star(g,x+32,py+19,3);
        double angle=rotation*.08;
        Art.Star(g,x+(int)(36*Math.Cos(angle)),py+(int)(36*Math.Sin(angle)),3);
    }
    public void Dispose(){tile.Dispose();foreach(var b in orbit)b.Dispose();}
}
}
