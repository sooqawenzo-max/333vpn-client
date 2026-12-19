using System;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Three {
internal sealed partial class Panel333 {
    enum AppView { Windows, Selected, Processes }
    AppView view;
    bool filterOpen;
    double filterAt=-1;
    int filterFocus;
    HashSet<string> background=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    bool onlySelected {get{return view==AppView.Selected;}}
    string ViewLabel {get{return onlySelected?"МОИ":view==AppView.Processes||!String.IsNullOrWhiteSpace(query)?"ВСЕ EXE":"ОКНА";}}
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
        if(view==AppView.Windows)query="";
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
        int y=212+(ReduceMotion?0:(int)(10*(1-Ease((Now-filterAt)/.15))));
        const int x=95,w=321,hgt=210;
        g.FillRectangle(K,x-6,y-2,w+12,hgt+8);
        Outline(x,y,w,hgt,2,W);
        string[] labels={"Окна и выбранные","Только выбранные","Все процессы","Обновить список"};
        for(int i=0;i<labels.Length;i++){
            int index=i,top=y+6+i*49+(i==3?4:0);
            string key="view-"+i;
            var box=new Rectangle(x+6,top,w-12,48);
            HitBox(key,box,()=>PickFilter(index));
            bool hot=Hot(key);
            var ink=hot?K:W;
            if(i==3)Art.Dots(g,x+13,top-4,w-26);
            if(hot)g.FillRectangle(W,box);
            if(i==(int)view||i==3)Art.Icon(g,i==3?"refresh":"tick",x+31,top+23,2,ink);
            TextAt(labels[i],x+59,top+16,2,ink);
        }
    }
}
}
