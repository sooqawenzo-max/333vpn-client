using System;
using System.Drawing;
using System.Windows.Forms;

namespace Three {
internal sealed partial class Panel333 {
    const int Narrow=376,Short=150;
    bool compact;
    Rectangle fullBounds;
    Point compactOrigin;
    double compactStart=-1;
    int ViewW {get{return compact?Narrow:S;}}
    int ViewH {get{return compact?Short:S;}}
    static Rectangle KeepInside(Rectangle r,Rectangle area){
        r.X=Math.Max(area.Left,Math.Min(r.Left,area.Right-r.Width));
        r.Y=Math.Max(area.Top,Math.Min(r.Top,area.Bottom-r.Height));
        return r;
    }
    void SetCompact(bool next){
        if(closing||modal!=Dialog.None||compact==next)return;
        if(!sample&&WindowState==FormWindowState.Minimized)RestoreWindow();
        Rectangle area=Screen.FromRectangle(Bounds).WorkingArea;
        if(next){
            fullBounds=Bounds;
            int w=(int)Math.Round(Narrow*scale),h=(int)Math.Round(Short*scale);
            compact=true;
            Bounds=KeepInside(new Rectangle(Right-w,Top,w,h),area);
            compactOrigin=Location;
        }else{
            compact=false;
            TopMost=false;
            var r=fullBounds;
            r.Offset(Left-compactOrigin.X,Top-compactOrigin.Y);
            Bounds=KeepInside(r,area);
        }
        compactStart=Now;slide=-1;filterOpen=false;notice=pressed=focus=hover="";
        pointer=new Point(-1,-1);editing=false;hits.Clear();WakeAnimation();
    }
    void MiniHome(){
        SetCompact(false);Go(Page.Home);slide=-1;WakeAnimation();
    }
    void MiniPower(){
        if(Dirty||noReply||(!Active&&!Busy&&(Selected==null||!book.Mode.Ready))){
            MiniHome();
            if(!Active)Go(Selected==null?Page.Profile:Page.Apps);
            return;
        }
        Power();
    }
    void Mini(){
        TextAt("333",15,11,3,W,1);
        for(int j=0;j<3;j++)g.FillRectangle(W,81,14+6*j,150,2);
        Btn("stay","",243,5,34,33,()=>{TopMost=!TopMost;},TopMost,"tack");
        Btn("expand","",288,5,34,33,()=>SetCompact(false),false,"expand");
        Btn("min","",330,5,34,33,()=>WindowState=FormWindowState.Minimized,false,"min");
        g.FillRectangle(W,2,42,Narrow-4,2);
        var s=g.Save();
        int dx=ReduceMotion?0:(int)(10*(1-Ease((Now-compactStart)/.24)));
        g.TranslateTransform(dx,0);
        globe.Small(g,51,96,MotionClock,rotate);
        int index=Active?connectedIndex:book.Selected;
        string title=Selected==null?"Добавить профиль":Names.Title(book.Nodes[index].Name);
        string state=Busy?operation:Active?noReply?"Нет ответа":"В сети":"Отключено";
        string detail=state;
        int ms=health.Ms(index,book.Prefs.Discord);
        if(Active&&!Busy&&!noReply&&ms>0)detail+="  ·  "+ms+" мс";
        if(Dirty)detail="Есть изменения";
        if(closing)detail="Завершение";
        HitBox("miniNode",new Rectangle(6,48,269,92),()=>{
            SetCompact(false);
            Go(Selected==null?Page.Profile:Page.Locations);slide=-1;
        });
        if(Hot("miniNode"))Art.Dots(g,105,124,160);
        TextAt(Fit(title,168),105,70,2,W,1);
        TextAt(Fit(detail,169),105,102,2,W);
        bool open=Dirty||noReply||!Busy&&!Active&&(!book.Mode.Ready||Selected==null);
        Btn("quick","",292,65,68,63,MiniPower,true,open?"arrow":"power",2,Busy);
        g.Restore(s);
        if(notice!=""||fileHover){
            g.FillRectangle(K,4,47,368,98);
            var lines=PixelFont.Wrap(fileHover?(profileHover?"Добавить подписку":"Добавить EXE"):notice,342,2);
            int count=Math.Min(lines.Count,4);
            for(int i=0;i<count;i++)Mid(lines[i],188,88-(count-1)*11+i*22,2,W);
            HitBox("toast",new Rectangle(3,45,370,102),()=>notice="");
        }
    }
}
}
