using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Three {
internal sealed partial class Panel333 {
    static readonly Brush W=Art.White,K=Art.Black;
    void Outline(int x,int y,int w,int h,int line,Brush b){
        g.FillRectangle(b,x,y,w,line);g.FillRectangle(b,x,y+h-line,w,line);
        g.FillRectangle(b,x,y,line,h);g.FillRectangle(b,x+w-line,y,line,h);
    }
    void TextAt(string s,int x,int y,int size,Brush ink,int bold=0){PixelFont.Draw(g,s,x,y,size,ink,1,bold);}
    void Mid(string s,int cx,int y,int size,Brush ink,int bold=0){
        PixelFont.Center(g,s,cx,y,size,ink,1,bold);
    }
    static string Fit(string s,int width,int scale=2){
        if(PixelFont.Width(s,scale)<=width)return s;
        string end="…";
        if(s.Length>10&&width>=140){
            string tail=s.Substring(s.Length-4);
            if(PixelFont.Width(tail,scale)<width/2)end+=tail;
        }
        int left=0,right=s.Length;
        while(left<right){
            int mid=(left+right+1)/2;
            if(PixelFont.Width(s.Substring(0,mid)+end,scale)<=width)left=mid;
            else right=mid-1;
        }
        return s.Substring(0,left)+end;
    }
    bool Hot(string id){return (focus==id||hover==id)&&pressed!=id;}
    void Btn(string id,string label,int x,int y,int w,int h,Action click,bool solid=false,string glyph="",int size=2,bool loading=false){
        var box=new Rectangle(x,y,w,h);
        HitBox(id,box,click);
        bool hot=click!=null&&Hot(id),flip=solid^(hot&&id!="some"&&id!="every"&&id!="filter"&&id!="chartWeb"&&id!="chartChat"&&id!="stay");
        var ink=flip?K:W;
        if(flip)g.FillRectangle(W,box);
        else Outline(x,y,w,h,2,W);
        if(hot){
            int span=(int)((w-12)*(hover==id?HoverTime:1));
            if(span>0)g.FillRectangle(ink,x+(w-span)/2,y+h-6,span,2);
        }
        int adjust=pressed==id?2:0;
        if(pulseId==id&&PulseTime<1)adjust+=(int)((1-PulseTime)*3);
        int iconWidth=glyph.Length>0||loading?36:0;
        int cx=x+w/2+iconWidth/2,cy=y+h/2+adjust;
        if(iconWidth>0){
            int ix=x+w/2-(PixelFont.Width(label,size)+iconWidth)/2+11;
            if(loading)Art.Spinner(g,ix,cy,Now,ink);
            else Art.Icon(g,glyph,label==""?x+w/2:ix,cy,2,ink);
        }
        if(label.Length>0)Mid(label,cx,cy-7*size/2,size,ink,size==3?1:0);
    }
    void Header(){
        TextAt("333",25,12,4,W,1);
        bool tools=modal==Dialog.None&&Selected!=null;
        for(int i=0;i<4;i++)g.FillRectangle(W,115,16+i*6,tools?224:322,2);
        if(tools){
            HitBox("mini",new Rectangle(345,4,51,43),()=>SetCompact(true));
            if(Hot("mini"))g.FillRectangle(W,352,8,37,36);
            Art.Icon(g,"compact",370,26,2,Hot("mini")?K:W);
            HitBox("signal",new Rectangle(397,4,51,43),ShowSignal);
            bool light=Hot("signal");
            if(light)g.FillRectangle(W,402,8,39,36);
            for(int i=0;i<5;i++){
                int h=(Active||Busy)&&!ReduceMotion?6+(int)(15*(.5+.5*Math.Sin(Now*6-i*1.6))):4+4*i;
                g.FillRectangle(light?K:W,407+i*6,26-h/2,4,h);
            }
        }
        HitBox("min",new Rectangle(450,4,45,43),()=>WindowState=FormWindowState.Minimized);
        HitBox("exit",new Rectangle(499,4,52,43),Close);
        if(Hot("min"))g.FillRectangle(W,455,8,36,36);
        if(Hot("exit"))g.FillRectangle(W,505,8,36,36);
        g.FillRectangle(Hot("min")?K:W,465,32,16,2);
        Art.Icon(g,"x",523,26,2,Hot("exit")?K:W);
        g.FillRectangle(W,2,51,S-4,2);
        string[] labels={"VPN","Локации","Программы","Профиль"};
        if(modal!=Dialog.None){
            string parent=modal==Dialog.AddGroup||modal==Dialog.RemoveGroup?"Наборы":
                (modal==Dialog.Help||modal==Dialog.Log)&&previousPage==Dialog.Settings?"Настройки":
                firstUse?"Начало":labels[drawingPage];
            int end=PixelFont.Width(parent,2)+73;
            HitBox("up",new Rectangle(16,58,end-16,43),ReturnFromDialog);
            bool hot=Hot("up");
            if(hot)g.FillRectangle(W,18,62,end-18,36);
            Art.Icon(g,"left",34-(hot?(int)(3*HoverTime):0),80,2,hot?K:W);
            TextAt(parent,56,73,2,hot?K:W);
            Art.Dots(g,end+12,80,522-end);
            return;
        }
        if(firstUse){
            TextAt("НАЧАЛО",26,74,2,W,1);
            Art.Dots(g,127,81,345);
            TextAt("2.3.1",484,74,2,W);return;
        }
        string[] icons={"power","pin","apps","profile"};
        indicatorX=fromX+(TabX[drawingPage]-fromX)*SlideTime;
        indicatorW=fromW+(TabX[drawingPage+1]-TabX[drawingPage]-4-fromW)*SlideTime;
        var b=new Rectangle((int)indicatorX,62,(int)indicatorW,36);
        g.FillRectangle(W,b);
        for(int i=0;i<4;i++){
            int index=i;
            string id="tab"+i;
            int x=TabX[i],width=TabX[i+1]-x-4,cx=x+width/2;
            if(modal==Dialog.None)HitBox(id,new Rectangle(x,56,width,47),()=>Go((Page)index));
            int ty=Hot(id)&&i!=drawingPage?-2:0;
            int left=cx-(PixelFont.Width(labels[i],2)+30)/2;
            Art.Icon(g,icons[i],left+10,80+ty,2,W);
            TextAt(labels[i],left+30,73+ty,2,W);
            var clip=g.Save();g.SetClip(b);
            Art.Icon(g,icons[i],left+10,80+ty,2,K);
            TextAt(labels[i],left+30,73+ty,2,K);
            g.Restore(clip);
            if(Hot(id)&&i!=drawingPage)g.FillRectangle(W,x+6,97,(int)((width-12)*HoverTime),2);
        }
    }
    void Home(){
        globe.Draw(g,MotionClock,rotate,boost);
        string status=Busy?operation.ToUpperInvariant():Active?"В СЕТИ":"НЕ ПОДКЛЮЧЕНО";
        if(Active&&!Busy){
            var duration=DateTime.UtcNow-connectedAt;
            if(duration<TimeSpan.Zero)duration=TimeSpan.Zero;
            status+="   "+((int)duration.TotalHours).ToString("00")+duration.ToString(@"\:mm\:ss");
        }
        if(Active&&!Busy&&connectedIndex!=book.Selected)status=Fit("В СЕТИ · "+Names.Title(book.Nodes[connectedIndex].Name),482,3);
        if(Active&&noReply&&!Busy)status="НЕТ ОТВЕТА";
        if(closing)status="ЗАВЕРШЕНИЕ";
        Mid(status,S/2,304,3,W,1);
        var name=Selected==null?"Добавить подписку":Names.Title(Selected.Name);
        int ms=health.Ms(book.Selected,book.Prefs.Discord);
        string detail=ms==0?"":(book.Prefs.Discord?"Discord  ":"")+TimeLabel(ms);
        HomeRow("node",345,"pin",name,detail,()=>Go(Selected==null?Page.Profile:Page.Locations));
        var group=book.Prefs.Groups.FirstOrDefault(x=>x.Matches(book.Mode));
        string apps=group!=null?group.Name+"  ·  "+group.Apps.Count:book.Mode.All?"Все приложения":book.Mode.Apps.Count==0?"Выбрать программы":
            Fit(book.Mode.Apps[0],250)+(book.Mode.Apps.Count>1?"  +"+(book.Mode.Apps.Count-1):"");
        HomeRow("mode",400,"apps",apps,Dirty&&!book.Mode.Same(liveMode)?"Изменено":"",()=>Go(Page.Apps));
        string button=Busy?(operation=="Отключение"?"ОТКЛЮЧЕНИЕ":"ОТМЕНА"):Active&&!Dirty?(noReply?"ПОВТОРИТЬ":"ОТКЛЮЧИТЬ"):
            Selected==null?"ДОБАВИТЬ ПОДПИСКУ":!book.Mode.Ready?"ВЫБРАТЬ ПРОГРАММЫ":Dirty?"ПРИМЕНИТЬ":"ПОДКЛЮЧИТЬ";
        bool separate=(Dirty||noReply)&&!Busy;
        string action=Selected==null?"add":!book.Mode.Ready?"apps":Dirty?"tick":noReply?"refresh":"power";
        Btn("main",button,26,476,separate?(Dirty?356:432):508,58,Power,true,action,3,Busy);
        if(Dirty&&!Busy)Btn("undo","",392,476,66,58,Revert,false,"undo");
        if(separate)Btn("disconnect","",468,476,66,58,Disconnect,false,"power");
    }
    void HomeRow(string id,int y,string icon,string label,string detail,Action click){
        HitBox(id,new Rectangle(26,y,508,55),click);
        if(id=="node"&&detail.Length>0&&!Busy&&(!Active||connectedIndex==book.Selected)){
            int width=PixelFont.Width(detail,2)+20;
            HitBox("measure",new Rectangle(486-width,y+6,width,43),ShowSignal);
            if(Hot("measure"))Outline(486-width,y+9,width,37,1,W);
        }
        var ink=Hot(id)?K:W;
        if(Hot(id))g.FillRectangle(W,26,y,508,55);
        else Art.Dots(g,26,y,508);
        if(id=="mode")Art.Dots(g,26,y+54,508);
        Art.Icon(g,icon,49,y+27,2,ink);
        TextAt(Fit(label,detail.Length==0?395:Math.Max(150,373-PixelFont.Width(detail,2))),79,y+20,2,ink);
        if(id=="node"&&health.Pending.Contains(book.Selected))Art.Spinner(g,455,y+27,Now,ink);
        else TextAt(detail,476-PixelFont.Width(detail,2),y+20,2,ink);
        Art.Icon(g,"arrow",505+(Hot(id)?(int)(4*HoverTime):0),y+27,2,ink);
    }
    List<int> Locations(){
        return Finder.Locations(book,health,revealing,query);
    }
    void DrawScroll(){
        int max=MaxScroll;
        if(max<=0)return;
        int h=Math.Max(26,ListHeight*ListHeight/(ListCount*RowHeight));
        int pos=Math.Max(0,Math.Min(ListHeight-h,(int)(offsetY/max*(ListHeight-h))));
        g.FillRectangle(W,531,ListStart,1,ListHeight);
        g.FillRectangle(W,529,ListStart+pos,5,h);
        HitBox("scroll",new Rectangle(520,ListStart,19,ListHeight),()=>{});
    }
    void SearchBox(int x,int y,int w,string placeholder){
        Outline(x,y,w,40,editing?2:1,W);
        HitBox("search",new Rectangle(x,y,query.Length>0?w-40:w,40),()=>editing=true);
        Art.Icon(g,"search",x+21,y+20,2,W);
        string shown=query;
        while(PixelFont.Width(shown,2)>w-94)shown=shown.Substring(1);
        TextAt(!editing&&shown==""?Fit(placeholder,w-55):shown,x+44,y+12,2,W);
        if(editing&&(int)(Now*2)%2==0)g.FillRectangle(W,x+47+PixelFont.Width(shown,2),y+9,2,20);
        if(query.Length>0){Art.Icon(g,"x",x+w-22,y+20,2,W);HitBox("erase",new Rectangle(x+w-40,y,40,40),()=>Search(""));}
    }
    void LocationPage(){
        if(Selected==null){NoProfile();return;}
        var visible=Locations();
        bool discord=book.Prefs.Discord;
        bool hidden=health.Hidden.Count>0;
        bool both=book.Prefs.ChatTest;
        SearchBox(26,114,both?(hidden?194:315):(hidden?350:508),"Локации  "+visible.Count);
        if(both)Btn("target",discord?"Discord":"Сайт",hidden?229:350,114,hidden?148:184,40,()=>SetTarget(!discord),false,"swap");
        if(hidden)Btn("show",revealing?"СКРЫТЬ":"СКРЫТО "+health.Hidden.Count,386,114,148,40,()=>{
            revealing=!revealing;ResetScroll();
        });
        var clip=g.Save();g.SetClip(new Rectangle(26,162,502,300),CombineMode.Intersect);
        double rowTime=RowTime;
        int moving=rowTime<1?visible.IndexOf(movingPin):-1;
        int start=Math.Max(0,Y/50-1),end=Math.Min(visible.Count,Y/50+8);
        for(int p=start;p<end+(moving>=0?1:0);p++){
            if(p==moving&&p<end)continue;
            int k=p==end?moving:p;
            int i=visible[k],dest=k*50-Y,previous;
            int y=162+dest;
            if(rowTime<1&&priorRows.TryGetValue(i,out previous)){
                if(i==movingPin)dest=Math.Max(-50,Math.Min(305,dest));
                previous=Math.Min(dest+300,Math.Max(dest-300,previous));
                y=162+(int)Math.Round(previous+(dest-previous)*rowTime);
            }
            if(y+49<162||y>=462)continue;
            var node=book.Nodes[i];
            string id="node-"+i,star="pin-"+i;
            HitBox(id,new Rectangle(26,y,448,49),()=>ChooseLocation(i),true);
            HitBox(star,new Rectangle(474,y,46,49),()=>Pin(i),true);
            bool on=Hot(id)||i==book.Selected||k==moving;
            var ink=on?K:W;
            if(on)g.FillRectangle(W,26,y,494,49);
            else Art.Dots(g,26,y+48,488);
            Outline(35,y+10,42,29,1,ink);
            Mid(Names.Code(node.Name,i),56,y+17,2,ink);
            TextAt(Fit(Names.Title(node.Name),211),90,y+17,2,ink);
            if(i==book.Selected)Art.Icon(g,"tick",317,y+24,2,ink);
            int ms=health.Ms(i,discord);
            if(health.Pending.Contains(i))Art.Spinner(g,427,y+24,Now,ink);
            else {
                string ping=ms==0?"—":ms<0?"Сбой":ms+" мс";
                if(ms>0)Art.Bars(g,343,y+24,ms<200?4:ms<500?3:ms<1000?2:1,ink);
                TextAt(ping,462-PixelFont.Width(ping,2),y+17,2,ink);
            }
            bool marked=book.Prefs.Pins.Contains(i);
            int lift=(Hot(star)?2:0)+(pulseId==star?(int)(5*(1-PulseTime)):0);
            if(Hot(star))Outline(480,y+7,34,34,1,ink);
            Art.Icon(g,marked?"favorite":"star",497,y+24-lift,2,ink);
        }
        if(visible.Count==0)Mid("Ничего не найдено",280,299,2,W);
        g.Restore(clip);DrawScroll();
        if(Active){
            Btn("stats","СВЯЗЬ",26,476,185,58,ShowSignal,false,"graph");
            Btn("tohome",Dirty?"К ПОДКЛЮЧЕНИЮ":"НА ГЛАВНУЮ",222,476,312,58,()=>Go(Page.Home),true,"arrow",2);
        }else if(testing!=null){
            Btn("test",singleProbe?"СТОП":"СТОП  "+checkedCount+" / "+book.Nodes.Count,26,476,singleProbe?508:255,58,()=>Scan(true),false,"",2,true);
            if(!singleProbe){
                Btn("fast",pickWhenReady?"ПОДБОР":"БЫСТРЫЙ",292,476,242,58,()=>SelectFastest(true),true,pickWhenReady?"tick":"bolt",3);
                int width=(int)(508.0*checkedCount/Math.Max(1,book.Nodes.Count));
                g.FillRectangle(W,26,541,width,3);
            }
        }else{
            Btn("test","ПРОВЕРИТЬ ВСЕ",26,476,255,58,()=>Scan(true),false,"refresh");
            Btn("fast","БЫСТРЫЙ",292,476,242,58,()=>SelectFastest(true),true,"bolt",3);
        }
    }
    void NoProfile(){
        Art.Icon(g,"link",280,250,6,W);Mid("Нет подписки",280,310,2,W);
        Btn("subscribe","ДОБАВИТЬ",26,476,508,58,()=>Go(Page.Profile),true,"add",3);
    }
    void AppsPage(){
        Btn("some","ВЫБРАННЫЕ   "+book.Mode.Apps.Count,26,116,302,41,SelectScope,!book.Mode.All);
        Btn("every","ВСЕ",336,116,198,41,()=>SetMode(true),book.Mode.All);
        var state=g.Save();
        int entry=(int)((1-ModeTime)*22);
        g.SetClip(new Rectangle(4,161,552,305),CombineMode.Intersect);
        g.TranslateTransform(0,entry);
        if(book.Mode.All){
            int wave=(int)Math.Round(3*Math.Sin(MotionClock*3));
            for(int i=0;i<3;i++){
                int x=168+i*112;
                Art.Icon(g,i==1?"browser":i==2?"game":"chat",x,262+(i==1?wave:-wave),5,W);
                g.FillRectangle(W,x-1,299,2,24);g.FillRectangle(W,168,321,225,2);
            }
            Art.Icon(g,"shield",280,339,4,W);
            Mid("VPN для всех приложений",280,387,2,W);
        }else{
            SearchBox(26,169,251,onlySelected?"Мои правила":"Найти программу");
            Btn("filter",ViewLabel,286,169,130,40,OpenFilter,view!=AppView.Network||filterOpen,"down");
            Btn("fileexe","EXE",425,169,109,40,AddExe,false,"add");
            var clip=g.Save();g.SetClip(new Rectangle(26,220,500,240),CombineMode.Intersect);
            for(int j=Y/48;j<Math.Min(choices.Count,Y/48+6);j++){
                var app=choices[j];int y=220+j*48-Y;
                string id="app-"+app;
                bool selected=book.Mode.Selected(app),hot=Hot(id);
                Brush ink=hot?K:W;
                HitBox(id,new Rectangle(26,y,494,47),()=>ToggleApp(app),true);
                if(hot)g.FillRectangle(W,26,y,494,47);
                else Art.Dots(g,26,y+46,488);
                Art.Icon(g,Art.AppIcon(app),51,y+23,2,ink);
                string detail=AppDetail(app);
                int right=453-PixelFont.Width(detail,2);
                TextAt(Fit(app,right-108),84,y+16,2,ink,selected?1:0);
                TextAt(detail,right,y+16,2,ink);
                int lift=pulseId==id?(int)((1-PulseTime)*4):0;
                Outline(479-lift,y+10-lift,27+lift*2,27+lift*2,2,ink);
                if(selected){g.FillRectangle(ink,479,y+10,27,27);Art.Icon(g,"tick",492,y+23,2,hot?W:K);}
            }
            if(choices.Count==0)EmptyApps();
            g.Restore(clip);DrawScroll();
        }
        g.Restore(state);
        Btn("groups","НАБОРЫ",26,476,215,58,ShowGroups,false,"apps");
        if(book.Mode.Ready)Btn("done","ГОТОВО",253,476,281,58,()=>Go(Page.Home),true,"tick",3);
        else Btn("done","НА ГЛАВНУЮ",253,476,281,58,()=>Go(Page.Home),false,"arrow");
        if(filterOpen)DrawFilter();
    }
    void DrawModal(){
        if(modal==Dialog.Settings){DrawSettings();return;}
        if(modal==Dialog.Help){DrawGuide();return;}
        if(modal==Dialog.Signal){DrawSignal();return;}
        if(modal==Dialog.Groups||modal==Dialog.RemoveGroup||modal==Dialog.AddGroup){DrawGroups();return;}
        if(modal==Dialog.Log){
            TextAt("ЖУРНАЛ",26,121,3,W,1);
            var saved=g.Save();g.SetClip(new Rectangle(26,166,484,272),CombineMode.Intersect);
            for(int i=Y/27;i<Math.Min(journal.Count,Y/27+12);i++)
                TextAt(journal[i],26,166+i*27-Y,2,W);
            g.Restore(saved);DrawScroll();
            Btn("back","ГОТОВО",26,476,508,58,ReturnFromDialog,true,"tick",3);return;
        }
        ImportDialog(modal==Dialog.Forget);
    }
    void Toast(){
        var lines=PixelFont.Wrap(notice,458,2);
        int count=Math.Min(4,lines.Count);
        int y=113-(ReduceMotion?0:(int)(18*(1-Math.Min(Ease((Now-noticeStart)/.18),Ease((noticeUntil-Now)/.25)))));
        g.FillRectangle(K,19,y-4,522,30+count*21);
        g.FillRectangle(W,24,y,512,22+count*21);
        HitBox("toast",new Rectangle(19,y-4,522,30+count*21),()=>notice="");
        for(int i=0;i<count;i++)Mid(lines[i],280,y+11+i*21,2,K);
    }
}
}
