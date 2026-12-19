using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Three {
internal sealed partial class Panel333 {
    double switchAt=-1;
    string switchId="";
    Dialog previousPage=Dialog.None;
    void Settings(){
        if(Busy||closing)return;
        OpenDialog(Dialog.Settings);
    }
    void Guide(){
        if(Busy||closing)return;
        previousPage=modal==Dialog.Settings?Dialog.Settings:Dialog.None;
        OpenDialog(Dialog.Help);
    }
    void ReturnFromDialog(){
        if(modal==Dialog.AddGroup||modal==Dialog.RemoveGroup)ShowGroups();
        else if((modal==Dialog.Help||modal==Dialog.Log)&&previousPage==Dialog.Settings)Settings();
        else Dismiss();
    }
    void Switch(string key,Action toggle){
        if(closing||Busy)return;
        toggle();
        switchAt=Now;switchId=key;WakeAnimation();
    }
    void SettingRow(string key,string label,int y,bool on,Action action){
        HitBox(key,new Rectangle(26,y,508,49),()=>Switch(key,action));
        bool hot=Hot(key);
        if(hot)g.FillRectangle(W,26,y,508,48);
        var ink=hot?K:W;
        TextAt(label,38,y+16,2,ink);
        Outline(464,y+11,56,26,2,ink);
        double amount=key==switchId&&!ReduceMotion?Ease((Now-switchAt)/.16):1;
        int x=469+(int)((on?amount:1-amount)*26);
        g.FillRectangle(ink,x,y+16,20,16);
    }
    void ToggleChat(){
        bool chat=book.Prefs.ChatTest=!book.Prefs.ChatTest;
        if(!chat)book.Prefs.Discord=false;
        CancelScan();StopCheck();pickWhenReady=false;
        health=new Health();revealing=false;
        nextCheck=Now+3;nextScan=Now+3;
        Save();
    }
    void ToggleScan(){
        book.Prefs.AutoScan=!book.Prefs.AutoScan;
        if(book.Prefs.AutoScan)nextScan=Now+1;
        else if(!singleProbe)CancelScan();
        Save();
    }
    void ToggleMotion(){
        book.Prefs.QuietMotion=!book.Prefs.QuietMotion;
        if(ReduceMotion)offsetY=targetY;
        Save();
    }
    void DrawSettings(){
        TextAt("НАСТРОЙКИ",26,120,3,W,1);
        const string version="333  /  2.3.1";
        TextAt(version,534-PixelFont.Width(version,2),126,2,W);
        string value=book.Prefs.Scale==0?"Авто":book.Prefs.Scale+"%";
        TextAt("Масштаб окна",38,181,2,W);
        Btn("smaller","",342,169,44,39,()=>Zoom(-1),false,"min");
        Btn("resetZoom",value,394,169,85,39,()=>Zoom(0));
        Btn("larger","",487,169,47,39,()=>Zoom(1),false,"add");
        Art.Dots(g,26,219,508);
        SettingRow("quiet","Меньше анимаций",226,book.Prefs.QuietMotion,ToggleMotion);
        SettingRow("startTray","После подключения в трей",280,book.Prefs.MinimizeOnConnect,ToggleMinimize);
        Art.Dots(g,26,334,508);
        SettingRow("autoScan","Автопроверка локаций",340,book.Prefs.AutoScan,ToggleScan);
        SettingRow("checkChat","Проверять также Discord",394,book.Prefs.ChatTest,ToggleChat);
        Btn("help","СПРАВКА",26,476,204,58,Guide,false,"help");
        Btn("back","ГОТОВО",242,476,292,58,Dismiss,true,"tick",3);
    }
    void DrawGuide(){
        TextAt("БЫСТРЫЙ СТАРТ",26,122,3,W,1);
        string[] icons={"link","apps","pin","power"};
        string[] title={"Подписка","Программы","Локация","Подключение"};
        string[] line={"Ссылка HTTPS или файл VLESS","Отметь EXE или выбери «Все»","Выбери сервер или «Быстрый»","Подтверди запрос Windows"};
        for(int i=0;i<4;i++){
            int y=170+i*65;
            Art.Icon(g,icons[i],54,y+24,2,W);
            TextAt(title[i],91,y+3,2,W,1);
            TextAt(line[i],91,y+27,2,W);
            Art.Dots(g,26,y+55,508);
        }
        Mid("Ctrl+M  мини    Ctrl+F  поиск",280,442,2,W);
        if(previousPage==Dialog.Settings)
            Btn("back","К НАСТРОЙКАМ",26,476,508,58,ReturnFromDialog,true,"left",3);
        else{
            Btn("back","НАЗАД",26,476,191,58,ReturnFromDialog);
            Btn("settings","НАСТРОЙКИ",229,476,305,58,Settings,true,"tune",3);
        }
    }
}
}
