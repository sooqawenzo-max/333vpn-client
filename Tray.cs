using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Three {
internal sealed partial class Panel333 {
    ContextMenu trayMenu;
    string lastTip="";
    static string SafeLabel(string value,int max){
        value=new string((value??"").Where(ch=>!Char.IsControl(ch)&&!Char.IsSurrogate(ch)).ToArray()).Trim();
        return value.Length<=max?value:value.Substring(0,max-1)+"…";
    }
    string StatusTip(){
        if(Busy)return "333  ·  "+operation;
        if(!Active)return "333  ·  Отключено";
        string server=SafeLabel(Names.Title(book.Nodes[connectedIndex].Name),25);
        string scope=liveMode.All?"Все":liveMode.Apps.Count+" прогр.";
        string detail=noReply?"Нет ответа":scope;
        return SafeLabel("333  ·  "+server+"  ·  "+detail,62);
    }
    void UpdateTray(){
        if(tray==null)return;
        string tip=StatusTip();
        if(lastTip!=tip){tray.Text=tip;lastTip=tip;}
    }
    void TrayHome(){
        RestoreWindow();
        if(modal==Dialog.None)Go(Page.Home);
    }
    void TrayPower(){
        if(closing||Busy||modal!=Dialog.None||choosing)return;
        if(Active){Disconnect();return;}
        if(Selected==null||!book.Mode.Ready){
            RestoreWindow();Go(Selected==null?Page.Profile:Page.Apps);return;
        }
        Power();
    }
    void ToggleMinimize(){
        if(Busy||closing)return;
        book.Prefs.MinimizeOnConnect=!book.Prefs.MinimizeOnConnect;
        Save();WakeAnimation();
    }
    static MenuItem Item(string name,Action action,bool enabled=true,bool on=false){
        return new MenuItem(name.Replace("&","&&"),(s,e)=>action()){Checked=on,Enabled=enabled};
    }
    MenuItem[] TrayItems(){
        bool ready=!closing&&!Busy&&modal==Dialog.None&&!choosing;
        string action=Busy?operation+"…":Active?"Отключить VPN":Selected==null?"Добавить подписку…":
            book.Mode.Ready?"Подключить VPN":"Выбрать программы…";
        var rows=new List<MenuItem>{
            Item("Открыть 333",RestoreWindow),
            new MenuItem("-"),Item(action,TrayPower,ready)
        };
        rows[0].DefaultItem=true;
        if(Active&&Dirty)rows.Add(Item("К изменениям…",TrayHome,ready));
        if(Selected!=null){
            var menu=new MenuItem("Локации"){Enabled=ready};
            var all=Finder.Locations(book,health,false,"");
            var nodes=all.Where(i=>i==book.Selected||book.Prefs.Pins.Contains(i)).Concat(all).Distinct().Take(10).ToList();
            foreach(int index in nodes){
                int i=index;
                string prefix=book.Prefs.Pins.Contains(i)?"★  ":"";
                int ms=health.Ms(i,book.Prefs.Discord);
                var nodeTitle=prefix+SafeLabel(Names.Title(book.Nodes[i].Name),35)+(ms>0?"    "+ms+" мс":"");
                menu.MenuItems.Add(Item(nodeTitle,()=>{
                    if(Busy||closing||modal!=Dialog.None||i>=book.Nodes.Count)return;
                    ChooseLocation(i);
                    if(Active)TrayHome();
                },true,i==book.Selected));
            }
            if(nodes.Count<all.Count){
                menu.MenuItems.Add(new MenuItem("-"));
                menu.MenuItems.Add(Item("Все локации…",()=>{RestoreWindow();Go(Page.Locations);}));
            }
            rows.Add(menu);
        }
        var groups=book.Prefs.Groups;
        if(groups.Count>0&&Selected!=null){
            var select=new MenuItem("Наборы программ"){Enabled=ready};
            for(int i=0;i<groups.Count;i++){
                int k=i;
                select.MenuItems.Add(Item(groups[k].Name,()=>{
                    if(Busy||closing||modal!=Dialog.None||k>=groups.Count)return;
                    UseGroup(k);
                    if(Active)TrayHome();
                },true,groups[k].Matches(book.Mode)));
            }
            rows.Add(select);
        }
        rows.Add(Item("Качество связи…",()=>{RestoreWindow();ShowSignal();},ready&&Selected!=null));
        rows.Add(Item(compact?"Полное окно":"Мини-режим",()=>{RestoreWindow();SetCompact(!compact);},ready&&Selected!=null));
        rows.Add(new MenuItem("-"));
        rows.Add(Item("В трей после подключения",ToggleMinimize,ready,book.Prefs.MinimizeOnConnect));
        rows.Add(Item("Выход",Close,!closing));
        return rows.ToArray();
    }
    void BuildTray(){
        trayMenu=new ContextMenu();
        trayMenu.Popup+=(s,e)=>{
            while(trayMenu.MenuItems.Count>0){
                var obsolete=trayMenu.MenuItems[0];
                trayMenu.MenuItems.RemoveAt(0);obsolete.Dispose();
            }
            trayMenu.MenuItems.AddRange(TrayItems());
        };
        tray.ContextMenu=trayMenu;
        tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)RestoreWindow();};
        UpdateTray();
    }
}
}
