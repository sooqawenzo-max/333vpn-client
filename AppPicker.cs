using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Three {
internal sealed partial class Panel333 {
    enum AppView { Network, Selected, Recent }
    AppView view;
    bool filterOpen;
    double filterAt=-1;
    int filterFocus;
    Catalog activity=new Catalog();
    readonly Dictionary<string,double> lastSeen=new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);
    const int RecentSeconds=120;
    double nextApps,nextExpiry;
    bool hasSnapshot;
    bool onlySelected {get{return view==AppView.Selected;}}
    void SelectScope(){
        if(Busy||closing)return;
        if(book.Mode.All)SetMode(false);
        else PickFilter(onlySelected||!book.Mode.Ready?0:1);
    }
    string ViewLabel {get{return onlySelected?"МОИ":view==AppView.Recent?"НЕДАВНО":"СЕТЬ";}}
    void EmptyApps(){
        if(!hasSnapshot&&loadingApps&&!onlySelected){Art.Spinner(g,280,307,Now,W);Mid("Ищу подключения…",280,345,2,W);return;}
        string line=query!=""?"Ничего не найдено":onlySelected?"Пока нет правил":
            view==AppView.Recent?"Нет недавних подключений":activity.Unavailable?"Список временно недоступен":"Нет внешних подключений";
        string icon=query!=""?"search":onlySelected?"apps":view==AppView.Recent?"clock":"graph";
        Art.Icon(g,icon,280,262,3,W);
        Mid(line,280,300,2,W,1);
        Mid(query!=""?"Проверь фильтр или добавь EXE":view==AppView.Recent?"Здесь видны завершённые сеансы":
            onlySelected?"Выбери программу в списке сети":"Открой программу или добавь EXE",280,330,2,W);
        if(view==AppView.Network&&book.Mode.Apps.Count>0)
            Btn("myRules","МОИ ПРАВИЛА   "+book.Mode.Apps.Count,130,375,300,46,()=>PickFilter(1),false,"tick");
        else if(view!=AppView.Network)
            Btn("toNetwork","К СПИСКУ",160,375,240,46,()=>PickFilter(0),false,"arrow");
        else Btn("refreshApps","ОБНОВИТЬ",160,375,240,46,()=>{query="";LoadApps();},false,"refresh");
    }
    bool WatchApps {get{return !sample&&!closing&&Visible&&!compact&&page==Page.Apps&&!book.Mode.All&&
        modal==Dialog.None&&!choosing&&!Busy&&WindowState==FormWindowState.Normal;}}
    void OrderApps(){
        IEnumerable<string> source=catalog;
        if(view==AppView.Recent)source=lastSeen.Where(p=>Now-p.Value<RecentSeconds&&!activity.Online.ContainsKey(p.Key))
            .OrderByDescending(p=>p.Value).ThenBy(p=>p.Key,StringComparer.CurrentCultureIgnoreCase).Select(p=>p.Key);
        choices=Finder.Apps(book.Mode,source,query,onlySelected);
        ClampScroll();
    }
    void Expire(double now){
        int before=lastSeen.Count;
        foreach(string key in lastSeen.Where(p=>now-p.Value>=RecentSeconds).Select(p=>p.Key).ToList())lastSeen.Remove(key);
        if(before!=lastSeen.Count&&view==AppView.Recent&&!filterOpen&&!dragThumb&&pressed==""){
            OrderApps();Invalidate();
        }
        nextExpiry=now+1;
    }
    void ApplySnapshot(Catalog next,bool reset){
        int top=Y/48;
        string anchor=choices.Count>top&&Y>0?choices[top]:null;
        activity=next;
        var incoming=next.Names(book.Mode);
        if(!reset&&hasSnapshot){
            var spellings=incoming.ToDictionary(n=>n,StringComparer.OrdinalIgnoreCase);
            var keep=catalog.Where(spellings.ContainsKey).Select(n=>spellings[n]);
            incoming=keep.Concat(incoming).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }
        catalog=incoming;hasSnapshot=true;
        double now=Now;
        Expire(now);
        foreach(string name in incoming){lastSeen.Remove(name);lastSeen.Add(name,now);}
        OrderApps();
        if(anchor!=null&&!reset){
            int pos=choices.IndexOf(anchor);
            if(pos>=0&&pos!=top){targetY=offsetY=pos*48;ClampScroll();}
        }
        if(focus.StartsWith("app-",StringComparison.Ordinal)&&!choices.Contains(focus.Substring(4)))focus="filter";
    }
    string AppDetail(string name){
        Activity item;
        if(activity.Online.TryGetValue(name,out item))return item.Label;
        double at;
        if(view==AppView.Recent&&lastSeen.TryGetValue(name,out at)){
            int age=Math.Max(0,(int)(Now-at));
            return age<60?age+" с":"1 мин";
        }
        return "—";
    }
    void RefreshApps(){
        if(lastSeen.Count>0&&Now>=nextExpiry&&!filterOpen&&!dragThumb&&pressed=="")Expire(Now);
        if(!WatchApps){
            var live=session as Session;
            if(live!=null)live.EndWatch();
            if(hasSnapshot&&(!Visible||compact||page!=Page.Apps||book.Mode.All)){
                activity=new Catalog();catalog.Clear();choices.Clear();hasSnapshot=false;
                if(page==Page.Apps)OrderApps();
            }
            nextApps=0;return;
        }
        if(!filterOpen&&!dragThumb&&pressed==""&&!loadingApps&&Now>=nextApps)LoadApps(false);
    }
    IDictionary<int,long> UdpActivity(){
        var live=session as Session;
        return live==null?new Dictionary<int,long>():live.ActiveUdp();
    }
    async void LoadApps(bool manual=true){
        if(manual)OrderApps();
        if(loadingApps||!WatchApps)return;
        loadingApps=true;
        var snapshot=new Catalog{Unavailable=true};
        try{
            var udp=UdpActivity();
            snapshot=await Task.Run(()=>Catalog.Running(udp));
        }catch(SystemException){Journal.Write("Список подключений временно недоступен");}
        finally{
            loadingApps=false;
            if(!IsDisposed&&WatchApps&&pressed==""&&!dragThumb&&!filterOpen){
                ApplySnapshot(snapshot,manual);
                nextApps=Now+(snapshot.Unavailable?5:2);
                WakeAnimation();
            }else nextApps=Now+.4;
        }
    }
    void OpenFilter(){
        if(Busy||closing||book.Mode.All||modal!=Dialog.None)return;
        filterAt=Now;filterOpen=true;filterFocus=(int)view;editing=false;focus=hover="";
        targetY=offsetY;
        WakeAnimation();
    }
    void CloseFilter(){
        filterOpen=false;focus=hover=pressed="";WakeAnimation();
    }
    void PickFilter(int index){
        CloseFilter();
        if(index==3){LoadApps();return;}
        if(index<0||index>2)return;
        view=(AppView)index;
        query="";editing=false;
        ResetScroll();OrderApps();
    }
    void FilterKey(KeyEventArgs e){
        int step=e.KeyCode==Keys.Up||e.KeyCode==Keys.Tab&&e.Shift?-1:1;
        switch(e.KeyCode){
            case Keys.Down:case Keys.Up:case Keys.Tab:
                filterFocus=(filterFocus+step+4)%4;focus="view-"+filterFocus;
                break;
            case Keys.Enter:case Keys.Space:PickFilter(filterFocus);break;
            case Keys.Escape:CloseFilter();focus="filter";break;
            case Keys.R:if(e.Control)PickFilter(3);break;
        }
        WakeAnimation();e.SuppressKeyPress=true;
    }
    void DrawFilter(){
        hits.RemoveAll(h=>h.Key!="min"&&h.Key!="exit");
        HitBox("outside",new Rectangle(4,54,552,502),CloseFilter);
        int y=219+(ReduceMotion?0:(int)(8*(1-Ease((Now-filterAt)/.15))));
        const int x=26,w=508,hgt=238;
        g.FillRectangle(K,18,211,524,260);
        Outline(x,y,w,hgt,2,W);
        string[] labels={"Сейчас в сети","Мои правила","Недавние  ·  2 мин","Обновить список"};
        string[] icons={"graph","apps","clock","refresh"};
        string[] details={activity.Online.Count.ToString(),book.Mode.Apps.Count.ToString(),
            lastSeen.Count(p=>!activity.Online.ContainsKey(p.Key)).ToString(),"Ctrl+R"};
        for(int i=0;i<labels.Length;i++){
            int index=i,top=y+7+i*55+(i==3?4:0);
            string key="view-"+i;
            var box=new Rectangle(x+6,top,w-12,54);
            HitBox(key,box,()=>PickFilter(index));
            bool hot=Hot(key)||i==(int)view;
            var ink=hot?K:W;
            if(i==3)Art.Dots(g,x+13,top-4,w-26);
            if(hot)g.FillRectangle(W,box);
            Art.Icon(g,icons[i],x+35,top+27,2,ink);
            TextAt(labels[i],x+63,top+19,2,ink);
            TextAt(details[i],455-PixelFont.Width(details[i],2),top+19,2,ink);
            if(i==(int)view)Art.Icon(g,"tick",494,top+27,2,ink);
            else if(Hot(key))Art.Icon(g,"arrow",494,top+27,2,ink);
        }
    }
}
}
