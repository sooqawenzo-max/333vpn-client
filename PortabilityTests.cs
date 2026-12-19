using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Drawing;
using System.Security.Cryptography;
using System.Windows.Forms;

namespace Three {
internal sealed partial class Panel333 {
    const string Example="vless://11111111-1111-4111-8111-111111111111@stream.example.org:443?security=tls&type=ws&path=%2F#Example";
    static void StorageScenarios(string root){
        var s=new Store(root);var empty=s.Load();
        Require(empty.Nodes.Count==0&&!empty.Prefs.ChatTest&&empty.Mode.Apps.Count==0&&!File.Exists(s.Current),
            "empty profile uses no legacy files, application lists or Discord checks");
        var b=Profile.Parse(Example);
        b.Url="https://subscription.example.org/p/not-a-real-credential";b.Mode.Toggle("ClientX");
        b.Prefs.Scale=125;b.Prefs.QuietMotion=true;b.Prefs.AutoScan=false;
        var frozen=b.Snapshot();
        frozen.Mode.Apps.Clear();frozen.Prefs.Pins.Add(0);frozen.Nodes[0].Name="Renamed";
        Require(b.Mode.Selected("ClientX")&&b.Prefs.Pins.Count==0&&b.Nodes[0].Name=="Example","background saves own an immutable snapshot of live choices");
        s.Save(b);
        var read=new Store(root).Load();
        Require(read.Schema==1&&read.Nodes.Count==1&&read.Mode.Selected("clientX")&&!read.Prefs.ChatTest&&
            read.Prefs.Scale==125&&read.Prefs.QuietMotion&&!read.Prefs.AutoScan,"new profile settings survive relaunch in path containing Unicode and spaces");
        Require(!Encoding.UTF8.GetString(File.ReadAllBytes(s.Current)).Contains("not-a-real-credential"),"encrypted profile contains no plaintext subscription");
        b.Prefs.Scale=85;s.Save(b);b.Prefs.Scale=100;s.Save(b);
        Require(new Store(root).Load().Prefs.Scale==100&&File.Exists(s.Backup),"several consecutive atomic replacements");
        File.WriteAllBytes(s.Current,new byte[]{33,33,33});
        var recovery=new Store(root);
        var recovered=recovery.Load();
        Require(recovery.Recovered&&recovered.Prefs.Scale==85&&recovered.Mode.Selected("clientX"),"damaged profile opens last intact encrypted copy");
        byte[] backup=File.ReadAllBytes(s.Backup);
        recovery.Save(recovered);
        Require(backup.SequenceEqual(File.ReadAllBytes(s.Backup))&&new Store(root).Load().Prefs.Scale==85,"repair never rotates corruption over good copy");
        var old=Profile.Parse(Example);
        var oldJson=Profile.Json().Serialize(old);
        Require(Profile.ReadBook(oldJson).Prefs.ChatTest,"2.1 profile preserves existing secondary HTTPS check");
        recovery.Save(new Book());
        Require(!File.Exists(s.Backup)&&new Store(root).Load().Nodes.Count==0,"forget clears backup and cannot resurrect subscription");
        byte[] future=Profile.Protect("{\"Schema\":20,\"Nodes\":null}");
        File.WriteAllBytes(s.Current,future);
        var incompatible=new Store(root);
        bool rejected=false,unsaved=false;
        try{incompatible.Load();}catch(FutureProfile){rejected=true;}
        try{incompatible.Save(b,true);}catch(FutureProfile){unsaved=true;}
        Require(rejected&&unsaved&&future.SequenceEqual(File.ReadAllBytes(s.Current)),"newer document is protected against overwrite");
        File.WriteAllBytes(s.Current,new byte[]{1,2,3,4});
        var invalid=new Store(root);
        try{invalid.Load();}catch(CryptographicException){}
        bool blocked=false;try{invalid.Save(b);}catch(Problem){blocked=true;}
        Require(invalid.Unreadable&&blocked,"damaged document cannot be replaced by an ordinary setting change");
        invalid.Save(b,true);
        Require(invalid.Load().Nodes.Count==1&&!invalid.Unreadable,"explicit import after recovery failure");
        Require(!Directory.EnumerateFiles(root,"*.tmp").Any(),"profile saves leave no plaintext or temporary artifacts");
    }
    static void LayoutScenarios(string output){
        int[] dpis={96,120,144,168,192,240,288};
        int[] percentages={0,85,100,125,150,175,200};
        Rectangle[] work={new Rectangle(-1920,0,1920,1040),new Rectangle(0,0,800,560),
            new Rectangle(0,0,1366,728),new Rectangle(1920,-360,2560,1400),
            new Rectangle(-1080,-200,1080,1880),new Rectangle(0,0,3840,2080)};
        foreach(var area in work)foreach(int dpi in dpis)foreach(int percent in percentages){
            int side=BoundSide(area,dpi,percent);
            var proposed=new Rectangle(3690,-500,side,side);
            if(side>Math.Min(area.Width,area.Height)-16||!area.Contains(KeepInside(proposed,area)))
                throw new Exception("Bounds outside usable area");
        }
        Require(BoundSide(work[5],192,0)==1120&&BoundSide(work[5],192,100)==560,"294 monitor geometry and UI scale combinations, including negative coordinates");
        using(var ui=new Panel333(true,560)){
            ui.page=Page.Profile;
            ui.Render();ui.ClickTest("guide");ui.Snap(Path.Combine(output,"Guide"));
            ui.ClickTest("settings");ui.Snap(Path.Combine(output,"Settings"));
            ui.ClickTest("quiet");ui.Snap(Path.Combine(output,"Reduced"));
            Require(ui.ReduceMotion&&ui.SlideTime==1&&ui.RowTime==1&&ui.MotionClock==0,"reduced motion stops idle animations");
            ui.ClickTest("checkChat");ui.Render();ui.ClickTest("autoScan");ui.Render();
            Require(ui.book.Prefs.ChatTest&&!ui.book.Prefs.AutoScan,"independent scan and service preferences");
            ui.ClickTest("back");ui.Render();
            ui.book=Profile.Parse(Example);ui.page=Page.Home;ui.Render();ui.ClickTest("node");ui.Snap(Path.Combine(output,"Neutral"));
            Require(!ui.hits.Any(x=>x.Key=="target"),"no service-specific switch on a new installation");
            ui.ClickTest("signal");ui.Snap(Path.Combine(output,"NoSignal"));
            Require(!ui.hits.Any(x=>x.Key=="videoDns"),"no standalone DNS check on a disconnected profile");
            Require(ui.hits.Any(x=>x.Key=="probe")&&!ui.hits.Any(x=>x.Key=="chartChat"),"neutral HTTPS graph hides optional service");
            ui.Dismiss();ui.Go(Page.Profile);ui.Snap(Path.Combine(output,"LocalFile"));
            ui.pendingFile=@"C:\Example\profile.yaml";ui.OpenDialog(Dialog.Replace);ui.Snap(Path.Combine(output,"Replace"));
            ui.Dismiss();Require(ui.pendingFile==""&&ui.pendingImport=="","dismissal clears pending imports");
            ui.SetCompact(true);ui.Adapt(work[2],new Rectangle(1800,1024,640,640),192,false);
            bool fits=work[2].Contains(ui.Bounds)&&work[2].Contains(ui.fullBounds);
            Require(fits,"mini and full window stay reachable after simulated monitor change");
        }
        Require(IsProfileFile(new[]{@"C:\folder\x.YAML"})&&!IsProfileFile(new[]{@"\\host\x.yml"})&&
          !IsProfileFile(new[]{@"C:\foo\x.txt",@"C:\foo\second.yml"})&&!IsProfileFile(new[]{@"C:\test.dll"}),"profile drop filters unsupported, network and multi-file data");
    }
    static void PumpUntil(Func<bool> done){
        var time=System.Diagnostics.Stopwatch.StartNew();
        while(!done()&&time.Elapsed.TotalSeconds<12){
            Application.DoEvents();
            System.Threading.Thread.Sleep(10);
        }
        if(!done())throw new Exception("UI operation timed out");
    }
    static void InstallationScenarios(string root){
        Directory.CreateDirectory(root);
        string path=Path.Combine(root,"Тестовый профиль.txt");
        File.WriteAllText(path,Example,Encoding.UTF8);
        var store=new Store(root);
        using(var fresh=new Panel333(false,560,null,store)){
            fresh.nextScan=Double.PositiveInfinity;
            fresh.book.Prefs.AutoScan=false;
            fresh.Opacity=0;fresh.ShowInTaskbar=false;
            var handle=fresh.Handle;
            fresh.Render();
            Require(fresh.firstUse&&fresh.hits.Any(h=>h.Key=="paste")&&!fresh.hits.Any(h=>h.Key=="signal"||h.Key=="mini"),
                "clean production form only offers actions available without a subscription");
            fresh.OnShortcut(fresh,new KeyEventArgs(Keys.Right));
            fresh.OnShortcut(fresh,new KeyEventArgs(Keys.Control|Keys.G));
            Require(fresh.firstUse&&fresh.modal==Dialog.None,"shortcuts respect first use");
            fresh.ConfirmFile(path);fresh.Render();fresh.ClickTest("up");
            Require(!File.Exists(store.Current)&&fresh.pendingFile=="","cancel file import without writing");
            fresh.ConfirmFile(path);fresh.Render();fresh.ClickTest("yes");
            PumpUntil(()=>!fresh.Busy&&!fresh.loadingApps);
            Require(fresh.page==Page.Apps&&!fresh.book.Mode.Ready&&!fresh.Active&&fresh.testing==null&&
                new Store(root).Load().Nodes.Count==1&&fresh.notice=="","actual offline production import opens unobstructed application picker");
            fresh.nextScan=Double.PositiveInfinity;
            fresh.Show();
            PumpUntil(()=>fresh.hasSnapshot&&!fresh.loadingApps);
            Require(!fresh.activity.Unavailable&&fresh.choices.All(n=>fresh.activity.Online.ContainsKey(n)),
                "production form populates from Windows without connection, saved choices or background testing");
            Catalog previous=fresh.activity;fresh.nextApps=0;
            PumpUntil(()=>!Object.ReferenceEquals(previous,fresh.activity)&&!fresh.loadingApps);
            Require(fresh.testing==null&&!fresh.Active&&fresh.nextApps>fresh.Now,
                "UI timer refreshes network discovery without starting VPN or probing a server");
            fresh.Hide();fresh.RefreshApps();
            Require(!fresh.WatchApps&&!fresh.hasSnapshot&&fresh.catalog.Count==0&&!fresh.loadingApps,
                "hidden window suspends scanning and drops the live catalog");
            fresh.AddPrograms(new[]{@"C:\Apps\ChosenEditor.exe"});
            fresh.ToggleMotion();
            for(int i=0;i<80;i++)fresh.ToggleApp("NewTool");
            Require(fresh.writing==null&&!Double.IsPositiveInfinity(fresh.saveAt)&&!File.Exists(store.Backup),"rapid edits coalesce before writing to disk");
            fresh.saveAt=0;fresh.Persist(false);
            fresh.ToggleApp("FinalTool");
            fresh.Persist(true);
            Require(new Store(root).Load().Mode.Selected("FinalTool")&&fresh.writing==null&&Double.IsPositiveInfinity(fresh.saveAt),
                "pending write cannot race the newest snapshot");
            fresh.Go(Page.Profile);
            File.WriteAllText(path,"this is not a subscription");
            fresh.ConfirmFile(path);fresh.ConfirmImport();
            PumpUntil(()=>!fresh.Busy);
            Require(fresh.notice!=""&&fresh.book.Nodes.Count==1&&fresh.book.Mode.Selected("ChosenEditor")&&
                new Store(root).Load().Nodes[0].Name=="Example","invalid replacement leaves previous profile intact");
            fresh.ToggleApp("LastEdit");fresh.Close();
        }
        using(var again=new Panel333(false,560,null,new Store(root))){
            again.nextScan=Double.PositiveInfinity;
            Require(again.page==Page.Home&&again.book.Mode.Selected("ChosenEditor")&&again.book.Mode.Selected("LastEdit")&&again.ReduceMotion&&
                !again.book.Prefs.AutoScan&&!again.Active,"relaunch restores choices without connecting");
            again.ToggleApp("Transient");again.saveAt=0;again.Persist(false);
            again.Go(Page.Profile);again.OpenDialog(Dialog.Forget);again.Forget();again.Persist(true);
            Require(again.firstUse&&!File.Exists(store.Backup)&&new Store(root).Load().Nodes.Count==0,"forget succeeds on reopened production form");
            again.Close();
        }
    }
    static void NavigationScenarios(string output){
        Require(Names.Code("\ud83c\udde8\ud83c\udded Zürich",0)=="CH"&&Names.Code("[SG] Singapore",5)=="SG"&&
            Names.Code("USA",9)=="US"&&PixelFont.Covers("№ 23 · Zürich / São Paulo + Köln & Київ"),
            "country markers and common accents do not depend on a particular provider");
        var snapshot=new Catalog();
        snapshot.Add("ToolZ",1,false);snapshot.Add("ToolA",2,false);snapshot.Add("toola",3,true);
        snapshot.Add("idle-helper",0,false);snapshot.Add("online-helper",1,false);
        Require(snapshot.Online.Count==3&&snapshot.Online["ToolA"].Tcp==5&&snapshot.Online["TOOLA"].Udp,
            "network activity uses one row for the same EXE across PIDs and protocols");
        using(var ui=new Panel333(true,560)){
            ui.InitSample();ui.ApplySnapshot(snapshot,true);
            ui.Go(Page.Apps);ui.simTime+=.4;ui.Render();
            Require(ui.choices.SequenceEqual(new[]{"online-helper","ToolA","ToolZ"}),"network view excludes idle windows and offline rules");
            ui.ClickTest("filter");ui.Snap(Path.Combine(output,"Filter"));
            ui.ClickTest("view-2");ui.Render();
            Require(ui.choices.Contains("Discord")&&!ui.choices.Contains("ToolZ")&&!ui.book.Mode.All,"recent view contains only previously observed network applications");
            ui.ClickTest("filter");ui.Render();ui.OnShortcut(ui,new KeyEventArgs(Keys.Up));ui.OnShortcut(ui,new KeyEventArgs(Keys.Enter));
            Require(ui.onlySelected&&ui.choices.Count==2,"choose filter by keyboard");
            ui.Render();ui.ClickTest("filter");ui.Render();ui.ClickTest("view-0");
            ui.Search("helper");ui.Render();
            Require(ui.choices.Single()=="online-helper","search includes only network helpers");
            ui.SearchDone();ui.catalog=Enumerable.Range(0,150).Select(i=>"Application"+i).ToList();
            ui.OrderApps();ui.Render();
            ui.OnShortcut(ui,new KeyEventArgs(Keys.End));ui.Render();
            ui.OnShortcut(ui,new KeyEventArgs(Keys.Space));ui.Render();
            Require(ui.book.Mode.Selected("Application149")&&ui.offsetY==ui.MaxScroll,"keyboard reaches and checks last item in long list");
            ui.ClickTest("groups");ui.Render();ui.ClickTest("up");ui.Render();
            Require(ui.offsetY>0&&ui.modal==Dialog.None,"return from dialog preserves list position");
            ui.OnShortcut(ui,new KeyEventArgs(Keys.Home));ui.Render();
            Require(ui.focus=="app-Application0"&&ui.offsetY==0,"Home key gets back to the top");
            ui.Go(Page.Locations);ui.simTime+=.4;ui.Render();
            ui.OnShortcut(ui,new KeyEventArgs(Keys.End));ui.OnShortcut(ui,new KeyEventArgs(Keys.Enter));
            Require(ui.page==Page.Home&&ui.book.Selected==7,"keyboard chooses a location before next paint");
            ui.Go(Page.Profile);ui.simTime+=.4;ui.Render();ui.ClickTest("settings");ui.Render();
            ui.ClickTest("help");ui.Render();ui.ClickTest("up");ui.Render();
            Require(ui.modal==Dialog.Settings&&!ui.hits.Any(h=>h.Key.StartsWith("tab")),"dialog hierarchy has a functional back button");
            ui.Dismiss();ui.OpenDialog(Dialog.Groups);
            int before=ui.book.Mode.Apps.Count;ui.ToggleApp("WrongApp");
            Require(ui.book.Mode.Apps.Count==before,"stale click on a row cannot edit routing behind a dialog");
            ui.Dismiss();ui.Go(Page.Locations);ui.pickWhenReady=true;
            int version=ui.selectionVersion;
            ui.ChooseLocation(1);ui.KeepChoice(ui.health,1);
            Require(version!=ui.selectionVersion&&!ui.pickWhenReady&&ui.book.Selected==1&&!ui.health.Hidden.Contains(1),
                "manual location selection takes priority over scan completion");
        }
    }
    internal static void CheckPortability(string output){
        string root=Path.Combine(output,"Тест ПК 333 "+Guid.NewGuid().ToString("N"));
        try{
            StorageScenarios(root);
            string second=Path.Combine(root,"Проверка установки");
            try{InstallationScenarios(second);}
            finally{
                if(Directory.Exists(second)){
                    foreach(string name in new[]{"profile.bin","profile.bak","Тестовый профиль.txt"})File.Delete(Path.Combine(second,name));
                    Directory.Delete(second,false);
                }
            }
        }
        finally{
            if(Directory.Exists(root)){
                foreach(string name in new[]{"profile.bin","profile.bak"})File.Delete(Path.Combine(root,name));
                Directory.Delete(root,false);
            }
        }
        LayoutScenarios(output);
        NavigationScenarios(output);
    }
}
}
