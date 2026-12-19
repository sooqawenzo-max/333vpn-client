using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;

namespace Three {
internal sealed partial class Panel333 {
    static void Require(bool ok,string scenario){
        if(!ok)throw new Exception("FAIL "+scenario);
        Console.WriteLine("OK "+scenario);
    }
    static void CheckRanking(){
        var schedule=new Recheck();
        schedule.Changed();
        if(schedule.Ready(1,false))throw new Exception("Network event not debounced");
        for(int i=2;i<13;i++){schedule.Changed();if(schedule.Ready(i,false))throw new Exception("Recheck burst");}
        Require(!schedule.Ready(13,true)&&schedule.Ready(16,false)&&!schedule.Ready(17,false),"adapter events defer until stable and idle, then trigger only once");
        schedule.Changed();schedule.Ready(18,false);
        Require(!schedule.Ready(24,false)&&schedule.Ready(41,false),"network event rate limit");
        schedule.Changed();schedule.Reset(42);
        Require(!schedule.Ready(60,false),"TUN startup ignores its own adapter events");
        var h=new Health();
        var now=DateTime.UtcNow;
        h.Record(0,new Probe{First=98,Discord=1450},now);
        h.Record(1,new Probe{First=557,Discord=238},now);
        h.Record(2,new Probe{First=112,Discord=-1},now);
        h.Record(3,new Probe{First=50,Discord=50},now.AddMinutes(-11));
        h.Finish(4);
        Require(h.Fastest(false,now)==0&&h.Fastest(true,now)==1&&h.Hidden.Count==0,"web / Discord targets differ, stale readings ignored, partial outage retained");
        h.Record(0,new Probe{First=112,Discord=1199},now);
        h.Record(0,new Probe{First=281,Discord=9},now);
        Require(h.Fastest(true,now)==1,"single outlier cannot beat consistent HTTPS results");
        h.Record(1,new Probe{First=242,Discord=-1},now);
        Require(h.Fastest(true,now)==0,"last failed Discord reading cannot win");
        Require(Health.Median(new[]{1,5,3,2,-1,0})==2&&Health.Median(new[]{-1,7,13})==10&&Health.Median(new int[0])<0,"median excludes failures");
        for(int i=1;i<=60;i++)h.Record(0,new Probe{First=i,Discord=i+1},now);
        Require(h.History(0).Count==Health.Capacity&&h.History(0)[0].Web==37&&h.History(0).Last().Web==60,"bounded history keeps latest 24");
        var cts=new CancellationTokenSource();
        try{
            h.Scan(3,(i,c)=>{if(i==1)cts.Cancel();return Task.FromResult(new Probe{First=214,Discord=101});},n=>{},cts.Token,0).GetAwaiter().GetResult();
            throw new Exception("Cancellation not observed");
        }catch(OperationCanceledException){
            Require(h.Ms(0)==214&&h.Ms(1)==242&&h.Pending.Count==0,"completed results survive cancelled scan");
        }finally{cts.Dispose();}
    }
    static void CheckTransfer(){
        var first=new Book{Selected=1};
        first.Nodes.Add(new Node{Name="Finland",Host="a.example.org",Port=443});
        first.Nodes.Add(new Node{Name="Finland",Host="b.example.org",Port=443});
        first.Nodes.Add(new Node{Name="Kazakhstan",Host="c.example.org",Port=443});
        first.Prefs.Pins.AddRange(new[]{1,2,0});first.Prefs.Discord=true;
        first.Mode.Apps.AddRange(new[]{"Discord","steam"});
        first.Prefs.Groups.Add(new AppGroup{Name="Игры",Apps=new List<string>{"steam","cs2"}});
        var second=new Book();
        second.Nodes.Add(new Node{Name="Finland",Host="b.example.org",Port=443});
        second.Nodes.Add(new Node{Name="Finland",Host="a.example.org",Port=443});
        Transfer.Settings(first,second);
        Require(second.Selected==0&&second.Prefs.Pins.SequenceEqual(new[]{0,1})&&second.Prefs.Discord,"preserve pins across reordered and removed nodes with duplicate labels");
        second.Mode.Apps.Clear();second.Prefs.Groups[0].Apps.Clear();
        Require(first.Mode.Apps.Count==2&&first.Prefs.Groups[0].Apps.Count==2,"import uses independent copies");
        var previous=Profile.ReadBook("{\"Mode\":{\"All\":false,\"Apps\":[\"Discord\",\"Steam\"]}}");
        Require(previous.Prefs.Pins.Count==0&&previous.Mode.Apps.Count==2&&!previous.Prefs.MinimizeOnConnect,"v2.0 profile upgrades without changing existing scope");
        previous.Prefs.Groups.Add(first.Prefs.Groups[0]);
        previous.Prefs.Groups.Add(new AppGroup{Name="игры",Apps=new List<string>{"cs2"}});
        previous.Prefs.Groups.Add(new AppGroup{Name="bad",Apps=new List<string>{"..\\bad"}});
        previous.Prefs.Pins.AddRange(new[]{-1,4,8,4});
        var saved=Profile.ReadBook(Profile.Unprotect(Profile.Protect(Profile.Json().Serialize(previous))));
        Require(saved.Prefs.Groups.Count==1&&saved.Prefs.Groups[0].Name=="Игры"&&saved.Prefs.Pins.Count==0,"DPAPI round trip, invalid groups and stale pins ignored");
    }
    static void CheckFinder(){
        var names=new[]{"TestDiscord","Discord","chrome","steam","cs2","obs64","spotify"};
        var mode=new Policy();mode.Toggle("Telegram");
        Require(Finder.Apps(mode,names,"вшы",false).First()=="Discord"&&Finder.Apps(mode,names,"дискорд",false).Single()=="Discord","Russian aliases and wrong keyboard layout");
        Require(Finder.Apps(mode,names,"Телега",true).Single()=="Telegram"&&!Finder.Apps(mode,names,"chrome",true).Any(),"selected-only filter");
        Require(Finder.Apps(mode,names,"DISCORD.EXE",false).First()=="Discord"&&Finder.Apps(mode,names,"КС2",false).First()=="cs2","EXE and common names");
        Require(IsExeBatch(new[]{@"C:\apps\game.exe",@"D:\apps\Chat.EXE"})&&!IsExeBatch(new[]{@"C:\a.txt"})&&!IsExeBatch(new[]{@"\\host\share\app.exe"}),"drop only local EXE lists");
    }
    static void CheckForms(string path){
        using(var ui=new Panel333(true,560)){
            ui.InitSample();ui.Render();
            var full=ui.ClientSize;
            ui.ClickTest("mini");ui.simTime+=.4;ui.Render();
            using(var cropped=ui.frame.Clone(new Rectangle(0,0,Narrow,Short),System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                cropped.Save(Path.Combine(path,"Mini.png"),System.Drawing.Imaging.ImageFormat.Png);
            Require(ui.compact&&ui.ClientSize.Width<full.Width,"mini mode uses native smaller bounds");
            ui.ClickTest("expand");ui.Render();
            Require(!ui.compact&&ui.ClientSize==full,"restore full window dimensions");
            ui.ClickTest("tab1");ui.simTime+=.4;ui.Render();
            ui.testing=new CancellationTokenSource();ui.checkedCount=5;
            ui.Render();ui.ClickTest("fast");ui.Snap(Path.Combine(path,"Picking"));
            Require(ui.pickWhenReady,"queue fastest selection during current scan");
            ui.ClickTest("fast");ui.testing.Dispose();ui.testing=null;ui.Render();
            Require(!ui.pickWhenReady,"cancel queued selection without restarting a scan");
            ui.ClickTest("pin-6");ui.simTime+=.09;ui.Render();
            Require(ui.At(new Point(493,388))==null&&ui.At(new Point(155,388))==null,"block accidental row clicks during pin animation");
            ui.Snap(Path.Combine(path,"Favorite"));
            Require(ui.Locations().First()==6,"pinned server comes first");
            ui.Search("FI");ui.Render();
            Require(ui.Locations().SequenceEqual(new[]{6}),"search country code");
            ui.Search("аш");ui.Render();
            Require(ui.Locations().SequenceEqual(new[]{6}),"search country code with another layout");
            ui.SearchDone();ui.Render();ui.ClickTest("target");ui.Render();ui.ClickTest("fast");
            Require(ui.book.Selected==3&&ui.page==Page.Home,"one click chooses by selected target without connecting");
            ui.simTime+=.4;ui.Render();ui.ClickTest("mode");ui.simTime+=.4;ui.Render();
            ui.ClickTest("groups");ui.Snap(Path.Combine(path,"NoGroups"));
            ui.ClickTest("new");ui.Snap(Path.Combine(path,"AddGroup"));
            ui.ClickTest("suggest1");ui.Render();ui.ClickTest("save");ui.simTime+=.3;ui.Render();
            Require(ui.book.Prefs.Groups.Count==1&&ui.book.Prefs.Groups[0].Name=="Общение","create named app group");
            ui.ClickTest("back");ui.Render();
            ui.AddPrograms(new[]{@"C:\a\CS2.exe",@"D:\b\cs2.EXE",@"D:\apps\steam.exe"});
            Require(ui.book.Mode.Apps.Count==4,"drag batch deduplicates case-insensitively");
            ui.notice="";ui.Render();ui.ClickTest("groups");ui.simTime+=.3;ui.Render();
            ui.ClickTest("new");ui.simTime+=.3;ui.Render();ui.ClickTest("suggest0");ui.Render();
            ui.ClickTest("save");ui.Snap(Path.Combine(path,"Groups"));
            ui.ClickTest("group-0");ui.Render();
            Require(ui.book.Mode.Apps.Count==2&&ui.onlySelected&&ui.choices.Count==2,"apply group, list scoped to selected apps");
            ui.notice="";ui.Render();ui.ClickTest("groups");ui.simTime+=.3;ui.Render();
            ui.ClickTest("delete-0");ui.Snap(Path.Combine(path,"RemoveGroup"));
            ui.ClickTest("remove");ui.Render();
            Require(ui.book.Prefs.Groups.Count==1&&ui.book.Mode.Apps.Count==2,"deleting a group keeps current app selection");
            ui.Dismiss();ui.Render();
            var rows=ui.TrayItems();
            try{
                Require(rows.Any(a=>a.Text=="Локации"&&a.MenuItems.Count==6)&&rows.Any(a=>a.Text=="Наборы программ"&&a.MenuItems.Count==1),"tray has pinned and available nodes plus saved groups");
                rows.First(a=>a.Text=="В трей после подключения").PerformClick();
                Require(ui.book.Prefs.MinimizeOnConnect,"tray option changes preference");
            }finally{foreach(var a in rows)a.Dispose();}
        }
    }
    sealed class SampleConnection:IConnection {
        bool closed;
        public bool Running {get{return !closed;}}
        public string Password {get{throw new InvalidOperationException("No secrets for test connection");}}
        public int Port {get{throw new InvalidOperationException("Unexpected network activity");}}
        public void Dispose(){closed=true;}
    }
    void ConnectSample(){
        if(!sample)throw new InvalidOperationException();
        connectedIndex=book.Selected;
        liveMode=book.Mode.Copy();
        session=new SampleConnection();
        connectedAt=DateTime.UtcNow.AddMinutes(-5).AddSeconds(-14);
    }
    static void ActiveScenarios(string path){
        using(var ui=new Panel333(true,560)){
            ui.InitSample();ui.ConnectSample();
            ui.Snap(Path.Combine(path,"Connected"));
            string tip=ui.StatusTip();
            ui.book.Prefs.Discord=true;
            ui.ChooseLocation(3);ui.ToggleApp("chrome");
            ui.Snap(Path.Combine(path,"Pending"));
            Require(ui.Dirty&&ui.StatusTip()==tip&&ui.session.Running&&ui.connectedIndex==6&&ui.liveMode.Apps.Count==2,
                "staged app and location changes keep original connection and tray status");
            ui.ClickTest("undo");ui.Render();
            Require(!ui.Dirty&&ui.session.Running&&ui.book.Selected==6&&!ui.book.Mode.Selected("chrome"),"undo both pending changes without switching a server");
            ui.notice="";ui.Render();ui.ClickTest("mini");ui.simTime+=.4;ui.Render();
            using(var cropped=ui.frame.Clone(new Rectangle(0,0,Narrow,Short),System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                cropped.Save(Path.Combine(path,"MiniOn.png"),System.Drawing.Imaging.ImageFormat.Png);
            ui.ClickTest("stay");ui.Render();
            Require(ui.TopMost,"mini window pin on");
            ui.ClickTest("expand");ui.Render();
            Require(!ui.TopMost&&ui.Active,"normal window drops topmost flag and keeps connection");
            ui.ClickTest("measure");ui.simTime+=.3;ui.Render();
            Require(ui.modal==Dialog.Signal&&ui.chartIndex==6,"HTTPS numbers link to the active node");
            ui.Snap(Path.Combine(path,"DnsCheck"));
            Require(ui.hits.Any(x=>x.Key=="videoDns")&&ui.hits.Any(x=>x.Key=="probe"),"DNS test is separate from latency and scoped to the live tunnel");
            ui.testingDns=true;ui.checking=new CancellationTokenSource();
            ui.Render();
            Require(!ui.hits.Any(x=>x.Key=="videoDns"),"no duplicate DNS check while the first is in flight");
            ui.Dismiss();
            Require(ui.checking.IsCancellationRequested,"closing the graph cancels the manual DNS test");
            ui.checking.Dispose();ui.checking=null;ui.testingDns=false;ui.ShowSignal();ui.simTime+=.4;ui.Render();
            ui.ClickTest("back");ui.noReply=true;ui.health.Record(6,new Probe());ui.Snap(Path.Combine(path,"NoReply"));
            Require(ui.StatusTip().Contains("Нет ответа")&&ui.hits.Any(x=>x.Key=="disconnect"),"explicit disconnect remains available when node stops responding");
            ui.session.Dispose();ui.session=null;
        }
    }
    internal static void CheckFeatures(string path){
        CheckRanking();CheckTransfer();CheckFinder();CheckForms(path);ActiveScenarios(path);
        Stress(path);
        CheckCache();
    }
    static void CheckCache(){
        using(var bmp=new Bitmap(280,42))
        using(var g=Graphics.FromImage(bmp)){
            g.Clear(Color.Black);PixelFont.Draw(g,"333",7,7,4,Brushes.White);
            var expected=bmp.GetPixel(8,8);
            for(int i=0;i<1000;i++){
                g.Clear(Color.White);
                PixelFont.Draw(g,"Время  "+i+" мс",5,7,2,Brushes.Black,1,i%2);
                if(i%40==0)Art.Icon(g,"apps",250,18,2,Brushes.Black);
            }
            g.Clear(Color.Black);PixelFont.Draw(g,"333",7,7,4,Brushes.White);
            Require(expected.R==255&&bmp.GetPixel(8,8)==expected,"pixel label restored after 1,000 changes and cache eviction");
            PixelFont.Clear();Art.Clear();
            g.Clear(Color.White);PixelFont.Draw(g,"333",7,7,4,Brushes.Black);
            Require(bmp.GetPixel(8,8).R==0,"cached label rebuilt in inverse color after disposal");
            PixelFont.Clear();
        }
    }
    static void Stress(string path){
        foreach(int actual in new[]{448,560,700,840}){
            using(var ui=new Panel333(true,actual)){
                ui.InitSample();ui.Render();ui.ClickTest("tab2");ui.simTime+=.4;ui.Render();
                ui.ClickTest("app-chrome");ui.simTime+=.3;ui.Render();
                if(!ui.book.Mode.Selected("chrome"))throw new Exception("Scaling of app checkbox");
                ui.ClickTest("tab1");ui.simTime+=.4;ui.Render();
                ui.ClickTest("pin-7");ui.simTime+=.4;ui.Render();
                ui.ClickTest("node-7");ui.simTime+=.3;ui.Render();
                if(ui.book.Selected!=7||ui.page!=Page.Home)throw new Exception("DPI hit targets");
                ui.ClickTest("mini");ui.simTime+=.3;ui.Render();ui.ClickTest("expand");ui.simTime+=.3;ui.Render();
                if(ui.compact||ui.ClientSize.Width!=ui.ClientSize.Height)throw new Exception("DPI mini restore");
                using(var b=new Bitmap(ui.ClientSize.Width,ui.ClientSize.Height))
                using(var g=Graphics.FromImage(b)){
                    ui.OnPaint(new PaintEventArgs(g,ui.ClientRectangle));
                    if(b.GetPixel(0,0).R<200||b.GetPixel(b.Width-1,b.Height-1).R<200)throw new Exception("Scaled borders");
                    if(actual==700)b.Save(Path.Combine(path,"Scaled.png"),System.Drawing.Imaging.ImageFormat.Png);
                }
            }
        }
        Require(true,"app, pin, location, mini restore and border rendering at 4 viewport sizes");
        using(var ui=new Panel333(true,560)){
            ui.InitSample();
            while(ui.book.Nodes.Count<256)ui.book.Nodes.Add(new Node{Name="Finland "+new string('Ж',75)+ui.book.Nodes.Count});
            ui.book.Selected=255;
            for(int i=0;i<256;i++){
                if(i%2==0)ui.book.Prefs.Pin(i);
                ui.health.Record(i,new Probe{First=i<155?-1:7900,Discord=i<155?-1:8105});
            }
            ui.health.Finish(256);
            ui.Render();ui.ClickTest("tab1");ui.simTime+=.4;ui.Render();
            if(ui.Locations().Count!=101||ui.MaxScroll<=0||ui.Y!=ui.MaxScroll)throw new Exception("Large list initial position");
            ui.Snap(Path.Combine(path,"LongLocations"));
            ui.MoveThumb(162);ui.Render();ui.ClickTest("show");ui.Render();
            if(ui.Locations().Count!=256)throw new Exception("Reveal all nodes");
            ui.Search("Пустой поиск");ui.Render();
            if(ui.Y!=0||ui.Locations().Count!=0||ui.MaxScroll!=0)throw new Exception("Filter scroll");
            ui.SearchDone();ui.catalog=Enumerable.Range(0,196).Select(i=>"mock"+i).ToList();
            ui.Go(Page.Apps);ui.simTime+=.4;ui.Render();
            ui.MoveThumb(460);ui.Render();
            if(ui.Y!=ui.MaxScroll||!ui.hits.Any(t=>t.Key=="app-mock195"))throw new Exception("Last app hidden");
            foreach(var name in ui.catalog.Take(78))ui.ToggleApp(name);
            ui.ToggleApp("overflow");
            if(ui.book.Mode.Apps.Count!=80||String.IsNullOrEmpty(ui.notice))throw new Exception("App count limit");
            ui.notice="";ui.Search("mock47");ui.Render();
            ui.OnShortcut(ui,new KeyEventArgs(Keys.Enter));ui.Render();
            if(ui.book.Mode.Selected("mock47"))throw new Exception("Remove search result");
            ui.OnShortcut(ui,new KeyEventArgs(Keys.Escape));ui.Render();
            if(ui.query.Length!=0||ui.editing)throw new Exception("Exit search");
            ui.book.Mode.Apps.Clear();ui.Go(Page.Home);ui.simTime+=.4;ui.Snap(Path.Combine(path,"ChooseApps"));
            ui.OnShortcut(ui,new KeyEventArgs(Keys.Control|Keys.M));ui.Render();
            ui.ClickTest("quick");ui.Render();
            if(ui.compact||ui.page!=Page.Apps)throw new Exception("Mini must not connect on empty apps");
            Require(true,"256 nodes, 155 hidden, long labels, scroll, 80-app cap, keyboard and empty-list safeguards");
            var rng=new Random(333);
            for(int i=0;i<240;i++){
                ui.Go((Page)rng.Next(0,4));ui.simTime+=.01*rng.Next(1,37);ui.Render();
                if(ui.hits.Select(t=>t.Key).Distinct().Count()!=ui.hits.Count)throw new Exception("Overlapping action identifiers");
                if(ui.hits.Any(t=>t.Box.X<0||t.Box.Y<0||t.Box.Right>S||t.Box.Bottom>S))throw new Exception("Offscreen hit target");
            }
            Require(true,"240 rapid and interrupted tab changes, unique visible targets");
        }
    }
}
}
