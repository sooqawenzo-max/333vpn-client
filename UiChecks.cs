using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Three {
internal sealed partial class Panel333 {
    internal static bool HealthChecks(){
        var h=new Health();
        int[] calls=new int[3];
        int progress=0;
        h.Scan(3,(i,c)=>Task.FromResult(new Probe{First=++calls[i]==1||i==2?-1:128-i}),n=>progress=n,CancellationToken.None,0).GetAwaiter().GetResult();
        if(progress!=3||h.Pending.Count>0||calls.Any(x=>x!=2)||!h.Hidden.SetEquals(new[]{2})||h.Best(2)!=1||h.Best(0)!=0)return false;
        for(int i=0;i<3;i++)h.Record(i,new Probe());h.Finish(3);
        if(h.Hidden.Count>0)return false;
        h.Record(1,new Probe{First=90});h.Record(2,new Probe{First=118});h.Finish(3);
        var cts=new CancellationTokenSource();
        try{
            h.Scan(3,(i,c)=>{cts.Cancel();return Task.FromResult(new Probe{First=98});},n=>{},cts.Token,0).GetAwaiter().GetResult();
        }catch(OperationCanceledException){return h.Ms(2)==118&&h.Hidden.SetEquals(new[]{0})&&h.Pending.Count==0;}
        finally{cts.Dispose();}
        return false;
    }
    void InitSample(){
        health=new Health();
        book=new Book{Url="https://example.invalid/",Selected=6,Updated="18.12.2026  19:30"};
        book.Prefs.ChatTest=true;
        foreach(string s in new[]{"Netherlands","Germany","Estonia","Poland","Serbia","USA","Finland","Kazakhstan"})
            book.Nodes.Add(new Node{Name=s});
        book.Mode.Apps.AddRange(new[]{"Discord","Telegram"});
        var online=new Catalog();
        online.Add("Discord",3,false);online.Add("Telegram",5,false);online.Add("chrome",12,false);
        online.Add("Steam",2,false);online.Add("Spotify",4,false);online.Add("firefox",6,false);
        online.Add("Zoom",1,false);
        ApplySnapshot(online,true);
        var web=new[]{108,-1,94,99,143,-1,82,153};
        var chat=new[]{167,-1,108,105,181,-1,119,204};
        for(int i=0;i<web.Length;i++)health.Record(i,new Probe{First=web[i],Discord=chat[i]});
        health.Finish(web.Length);
        OrderApps();
    }
    void ClickTest(string id){
        var h=hits.FirstOrDefault(x=>x.Key==id);
        if(h==null)throw new Exception("Missing button "+id);
        var e=new MouseEventArgs(MouseButtons.Left,1,(int)((h.Box.Left+h.Box.Width/2)*scale),(int)((h.Box.Top+h.Box.Height/2)*scale),0);
        OnMouseDown(e);OnMouseUp(e);
    }
    void Snap(string file){
        simTime+=.4;Render();frame.Save(file+".png",ImageFormat.Png);
    }
    internal static void RenderSamples(string path){
        using(var ui=new Panel333(true,560)){
            ui.page=Page.Profile;ui.Snap(Path.Combine(path,"Empty"));
            ui.InitSample();ui.page=Page.Home;ui.Snap(Path.Combine(path,"Home"));
            ui.ClickTest("signal");ui.Snap(Path.Combine(path,"One"));
            for(int i=0;i<23;i++)ui.health.Record(6,new Probe{First=115+i%5*31,Discord=i==9?-1:79+(i*37)%143+(i==12?143:0)});
            ui.ClickTest("chartChat");ui.Snap(Path.Combine(path,"Signal"));
            ui.ClickTest("back");ui.InitSample();ui.Render();
            ui.ClickTest("tab1");ui.Snap(Path.Combine(path,"Locations"));
            ui.ClickTest("target");ui.Snap(Path.Combine(path,"Discord"));ui.ClickTest("target");ui.Render();
            if(ui.Locations().Count!=6)throw new Exception("Bad location count");
            ui.ClickTest("show");ui.Render();
            if(ui.Locations().Count!=8)throw new Exception("Show failed");
            ui.ClickTest("node-3");ui.simTime+=.3;ui.Render();
            if(ui.book.Selected!=3||ui.page!=Page.Home)throw new Exception("Location selection");
            ui.ClickTest("mode");ui.Snap(Path.Combine(path,"Apps"));
            ui.OnMouseWheel(new MouseEventArgs(MouseButtons.None,0,180,250,-120));
            if(ui.targetY<=0)throw new Exception("Scrolling failed");
            ui.Search("chro");ui.Render();
            if(ui.choices.Count!=1)throw new Exception("Search failed");
            ui.ClickTest("app-chrome");ui.Render();
            if(!ui.book.Mode.Selected("chrome"))throw new Exception("App selection failed");
            ui.ClickTest("every");ui.Snap(Path.Combine(path,"All"));
            ui.ClickTest("some");ui.Render();
            if(ui.book.Mode.All||ui.book.Mode.Apps.Count!=3)throw new Exception("Mode lost list");
            ui.ClickTest("tab3");ui.Snap(Path.Combine(path,"Profile"));
            ui.Notify("Сначала отключи другой VPN.");ui.Render();
            ui.ClickTest("toast");if(!String.IsNullOrEmpty(ui.notice))throw new Exception("Notice not dismissed");
            ui.ClickTest("back");ui.simTime+=.3;ui.Render();
            var timer=Stopwatch.StartNew();
            for(int i=0;i<100;i++){ui.rotate+=.2;ui.simTime+=.02;ui.Render();}
            Console.WriteLine("100 home frames rendered offscreen in "+timer.ElapsedMilliseconds+" ms");
        }
        if(Environment.GetEnvironmentVariable("DEMO333")=="1"){
            using(var ui=new Panel333(true,560)){ui.InitSample();ui.Movie(Path.Combine(path,"demo"));}
        }
    }
    void Movie(string path){
        Directory.CreateDirectory(path);
        book.Prefs.Groups.Add(new AppGroup{Name="Общение",Apps=new List<string>{"Discord","Telegram"}});
        book.Prefs.Groups.Add(new AppGroup{Name="Игры",Apps=new List<string>{"Discord","Steam","cs2"}});
        book.Prefs.Groups.Add(new AppGroup{Name="Браузеры",Apps=new List<string>{"chrome","msedge","firefox"}});
        var epoch=new DateTime(2026,12,19,21,15,0,DateTimeKind.Local).ToUniversalTime();
        for(int j=0;j<23;j++)health.Record(6,new Probe{First=77+(53*j)%211,Discord=j==13?-1:98+(43*j)%144+(j==10?187:0)},epoch.AddSeconds((j-22)*90));
        int[,] keys={
            {0,477,277},{32,477,277},{57,195,374},{68,195,374},
            {97,491,384},{110,491,384},{140,307,133},{162,307,133},{193,333,80},
            {217,333,80},{243,486,332},{259,486,332},{285,380,188},{305,380,188},
            {307,257,286},{318,257,286},{335,143,504},{356,143,504},{388,167,234},{404,167,234},
            {442,395,506},{453,395,506},{490,419,27},{514,419,27},
            {551,222,312},{590,478,316},{613,335,194},{643,335,194},
            {678,96,510},{694,96,510},{735,368,28},{749,368,28},
            {784,321,307},{808,397,227},{821,397,227},{854,468,79},{870,468,79},
            {900,309,505},{923,309,505},{970,52,403},{1000,52,403},{1030,140,502},{1050,140,502},{1099,499,266}
        };
        int k=0;
        using(var movie=new Bitmap(S,S)){
        for(int i=0;i<1100;i++){
            simTime=8+i*.02;
            rotate+=.18;
            while(i>keys[k+1,0])k++;
            double u=(i-keys[k,0])/(double)(keys[k+1,0]-keys[k,0]);u=u*u*(3-2*u);
            var pos=new Point((int)(keys[k,1]*(1-u)+keys[k+1,1]*u),(int)(keys[k,2]*(1-u)+keys[k+1,2]*u));
            switch(i){
                case 61:ClickTest("node");break;
                case 103:ClickTest("pin-6");break;
                case 145:ClickTest("target");break;
                case 200:ClickTest("tab2");break;
                case 248:ClickTest("app-chrome");break;
                case 291:ClickTest("filter");break;
                case 313:ClickTest("view-1");break;
                case 339:ClickTest("groups");break;
                case 393:ClickTest("group-1");break;
                case 446:ClickTest("done");break;
                case 497:ClickTest("signal");break;
                case 622:ClickTest("chartWeb");break;
                case 683:ClickTest("back");break;
                case 741:ClickTest("mini");break;
                case 815:ClickTest("expand");break;
                case 861:ClickTest("tab3");break;
                case 909:ClickTest("settings");break;
                case 1038:ClickTest("help");break;
            }
            int ox=compact?92:0,oy=compact?205:0;
            pointer=new Point(pos.X-ox,pos.Y-oy);Hover();Render();
            using(var canvas=Graphics.FromImage(movie)){
                canvas.Clear(Color.Black);
                canvas.DrawImageUnscaled(frame,ox,oy);
                var cursor=new[]{new Point(0,0),new Point(0,20),new Point(5,15),new Point(9,24),
                    new Point(13,22),new Point(9,14),new Point(16,14)};
                canvas.TranslateTransform(pos.X,pos.Y);
                canvas.FillPolygon(Brushes.White,cursor);
                using(var pen=new Pen(Color.Black,2))canvas.DrawPolygon(pen,cursor);
            }
            movie.Save(Path.Combine(path,"f"+i.ToString("0000")+".png"),ImageFormat.Png);
        }
        }
    }
}
}
