using System;
using System.Drawing;
using System.Linq;
namespace Three {
internal sealed partial class Panel333 {
    string Hint(string key){
        switch(key){
            case "up":return "Назад  ·  Esc";
            case "guide":case "help":return "Быстрый старт  ·  F1";
            case "smaller":return "Уменьшить  ·  Ctrl + минус";
            case "larger":return "Увеличить  ·  Ctrl + плюс";
            case "resetZoom":return "По масштабу экрана  ·  Ctrl+0";
            case "quiet":return "Без вращения и переходов";
            case "autoScan":return "В фоне при отключённом VPN";
            case "skipped":return "Показать поддерживаемые форматы";
            case "checkChat":return "Дополнительный HTTPS-запрос к Discord";
            case "mini":return "Мини-режим  ·  Ctrl+M";
            case "expand":return "Полное окно  ·  Ctrl+M";
            case "stay":return TopMost?"Снять закрепление":"Поверх других окон";
            case "min":return "Свернуть в трей";
            case "exit":return Active?"Отключить VPN и выйти":"Выход";
            case "quick":return Dirty?"Открыть изменения":Busy?"Отменить":Active?(noReply?"Нет ответа":"Отключить VPN"):
                Selected==null?"Добавить подписку":!book.Mode.Ready?"Выбрать программы":"Подключить VPN";
            case "miniNode":return Selected==null?"Добавить подписку":"Выбрать локацию";
            case "filter":return filterOpen?"":"Сеть, мои правила и недавние";
            case "view-0":return Active?"Внешние подключения  ·  TCP и UDP":"TCP  ·  игры без TCP добавь через EXE";
            case "view-1":return "Выбранные EXE, включая закрытые";
            case "view-2":return "Были в сети за последние 2 мин";
            case "view-3":return "Обновить сейчас  ·  Ctrl+R";
            case "myRules":return "Включая закрытые приложения";
            case "tab2":return page==Page.Apps?"Обновить список  ·  Ctrl+R":"";
            case "search":return page==Page.Apps&&view==AppView.Network?"Поиск среди приложений в сети":"";
            case "every":return "VPN для всех программ";
            case "some":return book.Mode.All?"VPN для выбранных EXE":onlySelected?"Вернуться к приложениям в сети":
                book.Mode.Ready?"Открыть мои правила":"Программы в сети";
            case "fileexe":return "Выбрать или перетащить EXE";
            case "disconnect":return "Отключить VPN";
            case "undo":return "Отменить изменения  ·  Ctrl+Z";
            case "forget":return "Удалить подписку из 333";
            case "signal":case "measure":return "Проверки HTTPS и история";
            case "videoDns":return "Проверить DNS YouTube и входа Google";
            case "groups":return "Наборы программ  ·  Ctrl+G";
            case "target":return book.Prefs.Discord?"Сравнить ответы сайта":"Сравнить ответы Discord";
            case "fast":return pickWhenReady?"Отменить подбор":"Подобрать по ответам "+(book.Prefs.Discord?"Discord":"сайта");
            case "show":return revealing?"Спрятать недоступные":"Показать недоступные";
            case "erase":return "Сбросить поиск";
            case "mode":return "Программы через VPN";
            case "new":return "Запомнить текущий выбор";
            case "goApps":return "Выбрать программы";
            case "startTray":return "Сворачивать после подключения";
        }
        int i;
        if(key.StartsWith("pin-",StringComparison.Ordinal)&&Int32.TryParse(key.Substring(4),out i))
            return book.Prefs.Pins.Contains(i)?"Открепить":"Закрепить вверху";
        if(key.StartsWith("delete-",StringComparison.Ordinal))return "Удалить набор";
        if(key.StartsWith("node-",StringComparison.Ordinal)&&Int32.TryParse(key.Substring(5),out i)&&i>=0&&i<book.Nodes.Count){
            string title=Names.Title(book.Nodes[i].Name);
            if(PixelFont.Width(title,2)>211)return title;
            var sample=health.Last(i);
            if(sample!=null)return "HTTPS  ·  "+sample.At.ToLocalTime().ToString("HH:mm")+"  ·  "+TimeLabel(sample.Value(book.Prefs.Discord));
        }
        if(key.StartsWith("app-",StringComparison.Ordinal)){
            string name=key.Substring(4);
            Activity info;
            if(activity.Online.TryGetValue(name,out info)&&info.Tcp>0)
                return name+".exe  ·  "+info.Tcp+" TCP"+(info.Udp?" + UDP":"");
            var detail=AppDetail(name);
            return name+".exe  ·  "+(detail=="—"?"Нет данных о связи":view==AppView.Recent?detail+" назад":detail);
        }
        return "";
    }
    bool hintVisible;
    void DrawHint(){
        hintVisible=false;
        if(hover==""||pressed!=""||notice!=""||closing||fileHover||SlideTime<1||Now-hoverStart<.58)return;
        var h=hits.LastOrDefault(item=>item.Key==hover);
        if(h==null)return;
        string text=Hint(hover);
        if(text=="")return;
        text=Fit(text,ViewW-54);
        int w=PixelFont.Width(text,2)+26;
        int x=Math.Max(8,Math.Min(ViewW-w-8,pointer.X-w/2));
        int y=h.Box.Bottom+6;
        if(y+39>ViewH-3)y=h.Box.Top-43;
        y=Math.Max(6,y)+(ReduceMotion?0:(int)(4*(1-Ease((Now-hoverStart-.58)/.12))));
        g.FillRectangle(K,x-3,y-3,w+6,43);
        g.FillRectangle(W,x,y,w,37);
        TextAt(text,x+13,y+10,2,K);
        hintVisible=true;
    }
}
}
