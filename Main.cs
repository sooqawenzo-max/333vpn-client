using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Collections.Generic;

namespace Three {
internal static class MainApp {
    internal static int Start(EventWaitHandle signal){
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Journal.Enabled=true;
        using(var form=new Panel333(false,0,signal)){
            Application.Run(form);
        }
        return 0;
    }
}
internal enum Page { Home,Locations,Apps,Profile }
internal enum Dialog { None,Replace,Forget,Log,Signal,Groups,AddGroup,RemoveGroup,Settings,Help }
internal sealed partial class Panel333:Form {
    Book book=new Book();
    readonly Store storage;
    Health health=new Health();
    IConnection session;
    Page page=Page.Home;
    Dialog modal;
    string pendingImport="",query="",notice="",operation="";
    double noticeUntil,noticeStart,nextScan=4,nextTick,nextCheck;
    bool revealing,closing,loadingApps,choosing,noReply,pickWhenReady;
    int checkedCount,connectedIndex=-1;
    DateTime connectedAt;
    Policy liveMode;
    CancellationTokenSource job,testing,checking;
    List<string> catalog=new List<string>(),choices=new List<string>();
    List<string> journal=new List<string>();
    bool Busy {get{return job!=null;}}
    bool Active {get{return session!=null;}}
    bool Dirty {get{return Active&&(connectedIndex!=book.Selected||!book.Mode.Same(liveMode));}}
    Node Selected {get{return book.Nodes.Count>0?book.Nodes[book.Selected]:null;}}
    void Notify(string msg){
        notice=msg;noticeStart=Now;noticeUntil=Now+Math.Max(3.2,Math.Min(6.5,msg.Length*.06));WakeAnimation();
        if(!sample&&!Visible&&tray!=null&&tray.Visible&&!closing){
            try{tray.ShowBalloonTip(3500,"333",SafeLabel(msg,190),ToolTipIcon.None);}catch(InvalidOperationException){}
        }
    }
    void LoadBook(){
        try{
            book=storage.Load();
            if(storage.Recovered)Notify("Открыта резервная копия профиля.");
            if(book.Nodes.Count==0)page=Page.Profile;
        }catch(FutureProfile){page=Page.Profile;Notify("Обнови 333, чтобы открыть этот профиль.");}
        catch{page=Page.Profile;Notify("Не удалось открыть профиль. Добавь подписку заново.");}
        Journal.Write("333 · запуск");
    }
    void Schedule(){
        if(sample||closing||Now<nextTick)return;
        nextTick=Now+1;
        PlanCheck();
        if(!Busy&&Active&&!session.Running){
            StopCheck();noReply=false;
            IConnection old=session;session=null;
            Task.Run(()=>old.Dispose());
            Notify("Связь прервана. Подключись заново.");
            nextScan=Now+4;
        }
        if(Active&&!Busy&&checking==null&&Now>=nextCheck)CheckConnection();
        if(!Active&&!Busy&&testing==null&&book.Prefs.AutoScan&&Now>=nextScan&&Selected!=null&&modal==Dialog.None&&!choosing){
            nextScan=Now+12;
            Scan(false);
        }
    }
    void StopCheck(){if(checking!=null)checking.Cancel();}
    async void CheckConnection(){
        if(sample||Busy||closing||!Active||checking!=null)return;
        var current=session;
        var cts=checking=new CancellationTokenSource();
        int i=connectedIndex;
        try{
            for(int attempt=0;attempt<2;attempt++){
                if(attempt>0)await Task.Delay(1500,cts.Token);
                var test=await Probe.Test(current.Port,current.Password,cts.Token,i+1,book.Prefs.ChatTest);
                if(cts.IsCancellationRequested||current!=session||closing||Busy)return;
                if(test.Ok){
                    health.Record(i,test);
                    if(noReply)Notify("Связь восстановлена.");
                    noReply=false;return;
                }
            }
            if(!noReply)Notify("Нет ответа от сервера. Туннель оставлен включённым.");
            noReply=true;health.Record(i,new Probe());
        }catch(OperationCanceledException){}
         catch{Journal.Write("Сбой проверки соединения");}
        finally{
            if(checking==cts)checking=null;
            if(current==session&&(!cts.IsCancellationRequested||nextCheck<=Now))nextCheck=Now+(noReply?20:90);
            cts.Dispose();
            if(!IsDisposed){Invalidate();CheckClosing();}
        }
    }
    async void Scan(bool manual,bool pick=false){
        if(sample||Busy||Active||Selected==null||closing)return;
        if(testing!=null){if(manual)testing.Cancel();return;}
        if(Core.OtherTunnel()){
            if(manual)Notify("Отключи другой VPN перед проверкой.");
            nextScan=Now+12;return;
        }
        var cts=testing=new CancellationTokenSource();var h=health;var b=book;
        pickWhenReady=pick;
        checkedCount=0;nextScan=Now+300;
        var token=cts.Token;
        try{
            bool chat=b.Prefs.ChatTest;
            await Task.Run(()=>Core.CheckFiles(),token);
            await h.Scan(b.Nodes.Count,(i,t)=>Task.Run(()=>Probe.Single(b.Nodes[i],t,i+1,chat),t),
                n=>{checkedCount=n;Invalidate();},token);
            if(!closing&&ReferenceEquals(book,b)&&!Busy&&!Active){
                if(pickWhenReady&&page==Page.Locations&&modal==Dialog.None&&h.AvailableCount>0){
                    SelectFastest(false);
                }else if(h.Hidden.Contains(b.Selected)){
                    b.Selected=h.Best(b.Selected,b.Prefs.Discord);Save();
                    Notify("Выбрана доступная локация");
                }else if(h.AvailableCount==0){
                    Notify("Нет ответа. Список сохранён.");nextScan=Now+60;
                }else if(manual)Notify("Доступно "+(b.Nodes.Count-h.Hidden.Count)+" из "+b.Nodes.Count);
                if(h.Hidden.Count==0)revealing=false;
                ClampScroll();
            }
        }catch(OperationCanceledException){}
         catch(Problem ex){if(!closing)Notify(ex.Message);}
         catch{if(!closing)Notify("Проверка прервана. Проверь доступ к папке 333.");}
        finally{
            h.Pending.Clear();pickWhenReady=false;
            if(testing==cts)testing=null;
            cts.Dispose();
            if(!IsDisposed){Invalidate();CheckClosing();}
        }
    }
    void CancelScan(){if(testing!=null)testing.Cancel();}
    void StartWork(string name){
        CancelScan();StopCheck();job=new CancellationTokenSource();operation=name;notice="";
        Invalidate();
    }
    void EndWork(){
        recheck.Reset(Now);
        job.Dispose();job=null;operation="";
        Invalidate();CheckClosing();
    }
    void CheckClosing(){
        if(closing&&!Busy&&testing==null&&checking==null&&!IsDisposed)BeginInvoke(new Action(Close));
    }
    async Task Release(){
        IConnection old=session;session=null;noReply=false;
        if(old!=null)await Task.Run(()=>old.Dispose());
        connectedIndex=-1;liveMode=null;
    }
    void ClosingForm(object sender,FormClosingEventArgs e){
        if(sample)return;
        closing=true;CancelScan();StopCheck();
        if(Busy||testing!=null||checking!=null){
            e.Cancel=true;if(job!=null)job.Cancel();return;
        }
        if(Active&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Disconnect();return;}
        Persist(true);
        clock.Stop();
        if(session!=null){session.Dispose();session=null;}
    }
    async void Disconnect(){
        if(Busy||!Active||sample)return;
        StartWork("Отключение");
        try{await Release();nextScan=Now+3;Journal.Write("Отключено");}
        catch{Notify("Проверь состояние адаптера.");}
        finally{EndWork();}
    }
    async void Power(){
        if(sample||closing)return;
        if(Busy){if(job!=null&&operation!="Отключение")job.Cancel();return;}
        if(Active&&!Dirty&&!noReply){Disconnect();return;}
        if(Selected==null){Go(Page.Profile);return;}
        if(!book.Mode.Ready){Go(Page.Apps);return;}
        if(!Active&&Core.OtherTunnel()){Notify("Сначала отключи другой VPN.");return;}
        StartWork("Подключение");
        var ct=job.Token;var mode=book.Mode.Copy();int index=book.Selected;var n=Selected;
        Session candidate=null;
        try{
            if(Active)await Release();
            ct.ThrowIfCancellationRequested();
            await Task.Run(()=>Core.CheckFiles(),ct);
            ct.ThrowIfCancellationRequested();
            Journal.Write("Подключение · №"+(index+1)+" · "+(mode.All?"все":"программ "+mode.Apps.Count));
            candidate=await Task.Run(()=>new Session(n,true,book.Mtu,mode),ct);
            ct.ThrowIfCancellationRequested();
            operation="Проверка связи";
            // The local probe inbound is always routed through VLESS, even in app-only mode.
            var result=await Probe.Test(candidate.Port,candidate.Password,ct,index+1,book.Prefs.ChatTest);
            ct.ThrowIfCancellationRequested();
            if(!result.Ok||!candidate.Running){
                if(!result.Ok)health.Record(index,result);
                throw new Problem(result.Ok?"Соединение прервано.":result.Message);
            }
            health.Record(index,result);
            liveMode=mode;connectedAt=DateTime.UtcNow;connectedIndex=index;
            session=candidate;candidate=null;noReply=false;nextCheck=Now+90;
            Save();Journal.Write("VPN включён");
            if(book.Prefs.MinimizeOnConnect&&!closing)WindowState=FormWindowState.Minimized;
        }catch(OperationCanceledException){Notify("Подключение отменено.");}
         catch(System.ComponentModel.Win32Exception e){
            Journal.Write("Windows · запуск модуля · "+e.NativeErrorCode);
            Notify(e.NativeErrorCode==1223?"Запрос прав отменён. VPN не включён.":"Windows не разрешила запуск VPN.");
         }
         catch(Problem e){Journal.Write("Подключение не завершено");Notify(e.Message);}
         catch(Exception){Notify("Не удалось запустить VPN. Открой журнал.");}
        try{if(candidate!=null)await Task.Run(()=>candidate.Dispose());}
        catch{Notify("Проверь состояние адаптера.");}
        finally{if(!Active)nextScan=Now+2;EndWork();}
    }
    void ChooseLocation(int index){
        if(Busy||closing||index<0||index>=book.Nodes.Count)return;
        book.Selected=index;Save();Go(Page.Home);
    }
    void SelectFastest(bool allowScan){
        if(Busy||Active||closing||Selected==null)return;
        if(allowScan&&testing!=null&&!singleProbe){pickWhenReady=!pickWhenReady;WakeAnimation();return;}
        bool discord=book.Prefs.Discord;
        int best=health.Fastest(discord,DateTime.UtcNow);
        if(best<0){
            if(allowScan&&testing==null){Scan(true,true);return;}
            if(health.Hidden.Contains(book.Selected)){book.Selected=health.Best(book.Selected,discord);Save();}
            Notify(discord?"Нет ответа от Discord.":"Нет ответа от сайта.");
            return;
        }
        ChooseLocation(best);
        Notify("Выбрано по времени ответа "+(discord?"Discord":"сайта"));
    }
    void SetTarget(bool discord){
        if(discord&&!book.Prefs.ChatTest){Settings();return;}
        book.Prefs.Discord=discord;
        pickWhenReady=false;
        Save();WakeAnimation();
    }
    void Pin(int index){
        if(Busy||closing||index<0||index>=book.Nodes.Count)return;
        var old=Locations();
        priorRows.Clear();
        for(int j=0;j<old.Count;j++)priorRows[old[j]]=j*50-Y;
        pinStart=Now;movingPin=index;
        bool added=book.Prefs.Pin(index);
        Save();Pulse("pin-"+index);
        if(added)ResetScroll();
        ClampScroll();
    }
    void Revert(){
        if(Busy||!Dirty||closing)return;
        book.Selected=connectedIndex;book.Mode=liveMode.Copy();
        Save();Notify("Вернул текущие настройки VPN.");
    }
    void OrderApps(){
        IEnumerable<string> source=catalog;
        if(view==AppView.Windows&&String.IsNullOrWhiteSpace(query))
            source=catalog.Where(a=>!background.Contains(a));
        choices=Finder.Apps(book.Mode,source,query,onlySelected);
        ClampScroll();
    }
    async void LoadApps(){
        OrderApps();
        if(loadingApps||sample||closing)return;
        loadingApps=true;
        try{
            var snapshot=await Task.Run(()=>Catalog.Running());
            catalog=snapshot.Names;background=snapshot.Background;
            if(!IsDisposed&&page==Page.Apps)OrderApps();
        }catch{if(!IsDisposed)Notify("Добавь программу через EXE.");}
        finally{loadingApps=false;if(!IsDisposed)Invalidate();}
    }
    void ToggleApp(string name){
        if(Busy||book.Mode.All)return;
        if(!book.Mode.Toggle(name)){Notify("Можно выбрать до "+Policy.Limit+" программ.");return;}
        if(onlySelected||!book.Mode.Selected(name)&&(!catalog.Contains(name,StringComparer.OrdinalIgnoreCase)||
            view==AppView.Windows&&query.Trim()==""&&background.Contains(name)))OrderApps();
        Save();Pulse("app-"+name);Invalidate();
    }
    void SetMode(bool all){
        if(Busy)return;
        if(book.Mode.All!=all){modeStart=Now;WakeAnimation();}
        book.Mode.All=all;query="";editing=false;view=AppView.Windows;filterOpen=false;ResetScroll();Save();OrderApps();
    }
    void AddExe(){
        if(Busy||sample)return;
        choosing=true;
        try{
            using(var file=new OpenFileDialog{Title="333  /  Программы",Filter="Программы (*.exe)|*.exe",Multiselect=true,CheckFileExists=true,RestoreDirectory=true}){
                if(file.ShowDialog(this)!=DialogResult.OK)return;
                AddPrograms(file.FileNames);
            }
        }catch{Notify("Не удалось выбрать программу.");}
        finally{choosing=false;}
    }
    bool CanImport(){
        if(Busy||sample)return false;
        if(storage.Newer){Notify("Для этого профиля нужна новая версия 333.");return false;}
        if(Active){Notify("Сначала отключи VPN.");return false;}
        return true;
    }
    void Paste(){
        if(!CanImport())return;
        try{
            var input=Clipboard.GetText().Trim();
            if(input.Length==0||input.Length>Profile.Limit){Notify("Скопируй ссылку подписки.");return;}
            pendingImport=input;OpenDialog(Dialog.Replace);
        }catch{Notify("Буфер обмена занят.");}
    }
    void PickFile(){
        if(!CanImport())return;
        choosing=true;
        try{
            using(var dlg=new OpenFileDialog{Title="333  /  Подписка",Filter="Подписки|*.yml;*.yaml;*.txt;*.conf|Все файлы|*.*",RestoreDirectory=true}){
                if(dlg.ShowDialog(this)==DialogResult.OK)ConfirmFile(dlg.FileName);
            }
        }catch{Notify("Файл недоступен.");}
        finally{choosing=false;}
    }
    async void Import(string input,string file){
        if(!CanImport())return;
        Dismiss();StartWork("Загрузка");
        var token=job.Token;
        try{
            var next=file==null?await Task.Run(()=>Profile.Import(input,token),token):await Task.Run(()=>Profile.FromFile(file),token);
            token.ThrowIfCancellationRequested();
            Transfer.Settings(book,next);
            Persist(true);
            storage.Save(next,true);book=next;health=new Health();revealing=false;
            nextScan=Now+.5;Go(next.Mode.Ready?Page.Home:Page.Apps);
            if(next.Mode.Ready)Notify("Локаций — "+next.Nodes.Count);
        }catch(Problem ex){Notify(ex.Message);}
         catch(OperationCanceledException){Notify(token.IsCancellationRequested?"Загрузка отменена.":"Сервер подписки долго не отвечает.");}
         catch(System.Net.Http.HttpRequestException){Notify("Нет связи с сервером подписки. Проверь интернет и ссылку.");}
         catch(UnauthorizedAccessException){Notify("Нет доступа к файлу или папке профиля.");}
         catch(IOException){Notify("Не удалось прочитать файл или сохранить профиль.");}
         catch{Notify("Не удалось открыть подписку.");}
        finally{EndWork();}
    }
    void Forget(){
        if(!CanImport())return;
        Dismiss();CancelScan();
        try{
            var fresh=new Book();Transfer.Settings(book,fresh);
            Persist(true);
            storage.Save(fresh);book=fresh;health=new Health();revealing=false;Notify("Подписка удалена из 333.");
        }catch{Notify("Не удалось удалить подписку.");}
    }
    void Log(){
        previousPage=modal;
        journal=Journal.Read().Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries).Reverse().Take(60)
            .SelectMany(s=>PixelFont.Wrap(s.Trim(),460,2)).ToList();
        OpenDialog(Dialog.Log);
    }
    void Dismiss(){
        modal=Dialog.None;pendingFile=pendingImport=focus=hover=notice="";editing=false;
        targetY=offsetY=returnScroll;ClampScroll();WakeAnimation();
    }
}
}
