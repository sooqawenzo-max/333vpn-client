using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Three {
internal sealed partial class Panel333 {
    string groupName="";
    int removeIndex=-1;
    bool fileHover,profileHover;
    void ShowGroups(){
        if(Busy||closing)return;
        removeIndex=-1;groupName="";
        OpenDialog(Dialog.Groups);
    }
    void NewGroup(){
        if(Busy||closing)return;
        if(book.Mode.All||!book.Mode.Ready){Notify("Сначала отметь программы.");return;}
        if(book.Prefs.Groups.Count>=AppGroup.MaxGroups){Notify("Можно сохранить до шести наборов.");return;}
        groupName="";OpenDialog(Dialog.AddGroup);
    }
    void SaveGroup(){
        if(Busy||closing||book.Mode.All||!book.Mode.Ready||book.Prefs.Groups.Count>=AppGroup.MaxGroups)return;
        var entry=new AppGroup{Name=groupName,Apps=new List<string>(book.Mode.Apps)};
        if(!entry.Valid()||!PixelFont.Covers(entry.Name)){Notify("Введи название набора.");return;}
        if(book.Prefs.Groups.Any(g=>String.Equals(g.Name,entry.Name,StringComparison.OrdinalIgnoreCase))){
            Notify("Это имя уже занято.");return;
        }
        book.Prefs.Groups.Add(entry);Save();ShowGroups();
    }
    void UseGroup(int i){
        if(closing||Busy||i<0||i>=book.Prefs.Groups.Count)return;
        if(modal!=Dialog.None)Dismiss();
        var group=book.Prefs.Groups[i];
        book.Mode.Apps=new List<string>(group.Apps);
        if(page!=Page.Apps)Go(Page.Apps);
        SetMode(false);view=AppView.Selected;OrderApps();
    }
    void RemoveGroup(){
        if(Busy||closing||removeIndex<0||removeIndex>=book.Prefs.Groups.Count)return;
        book.Prefs.Groups.RemoveAt(removeIndex);Save();ShowGroups();
    }
    void DrawGroups(){
        if(modal==Dialog.AddGroup){
            TextAt("НОВЫЙ НАБОР",26,134,3,W,1);
            TextAt("Программ  "+book.Mode.Apps.Count,26,189,2,W);
            Outline(26,236,508,56,2,W);
            TextAt(groupName.Length==0?"Название":groupName,46,256,2,W);
            if(((int)(Now*2))%2==0)g.FillRectangle(W,groupName.Length==0?40:50+PixelFont.Width(groupName,2),253,2,21);
            string[] names={"Игры","Общение","Работа"};
            for(int i=0;i<names.Length;i++){
                string name=names[i];
                Btn("suggest"+i,name,26+i*172,309,164,42,()=>groupName=name);
            }
            Art.Dots(g,26,404,508);
            Btn("back","ОТМЕНА",26,476,206,58,ShowGroups);
            Btn("save","СОХРАНИТЬ",242,476,292,58,SaveGroup,true,"tick",3);return;
        }
        if(modal==Dialog.RemoveGroup){
            Art.Icon(g,"delete",280,197,5,W);
            Mid("УДАЛИТЬ НАБОР?",280,266,3,W,1);
            Mid(Fit(book.Prefs.Groups[removeIndex].Name,458),280,312,2,W);
            Mid("Выбор программ сохранится",280,358,2,W);
            Btn("back","ОТМЕНА",26,476,248,58,ShowGroups);
            Btn("remove","УДАЛИТЬ",286,476,248,58,RemoveGroup,true);return;
        }
        TextAt("НАБОРЫ",26,123,3,W,1);
        string n=book.Prefs.Groups.Count+" / "+AppGroup.MaxGroups;
        TextAt(n,534-PixelFont.Width(n,2),127,2,W);
        if(book.Prefs.Groups.Count==0){
            int drift=(int)Math.Round(3*Math.Sin(MotionClock*2.5));
            Art.Icon(g,"apps",280,252+drift,6,W);
            Mid("Сохрани выбранные программы",280,328,2,W);
            Mid("и переключай их одним кликом",280,361,2,W);
        }
        for(int i=0;i<book.Prefs.Groups.Count;i++){
            int k=i,y=163+50*i;
            var a=book.Prefs.Groups[k];
            string id="group-"+i,trash="delete-"+i;
            HitBox(id,new Rectangle(26,y,453,48),()=>UseGroup(k));
            HitBox(trash,new Rectangle(482,y,52,48),()=>{removeIndex=k;OpenDialog(Dialog.RemoveGroup);});
            bool hot=Hot(id),current=a.Matches(book.Mode);
            Brush ink=hot?K:W;
            if(hot)g.FillRectangle(W,26,y,453,48);else Art.Dots(g,26,y+47,452);
            Art.Icon(g,current?"tick":"apps",53,y+24,2,ink);
            TextAt(Fit(a.Name,315),83,y+6,2,ink,current?1:0);
            string summary=String.Join("  ·  ",a.Apps.Take(3));
            if(a.Apps.Count>3)summary+="  +"+(a.Apps.Count-3);
            TextAt(Fit(summary,316),83,y+26,2,ink);
            Mid(a.Apps.Count.ToString(),444,y+16,2,ink);
            if(Hot(trash))Outline(488,y+5,39,38,1,W);
            Art.Icon(g,"delete",507,y+24,2,W);
        }
        Btn("back","НАЗАД",26,476,177,58,Dismiss);
        if(book.Mode.All||!book.Mode.Ready)
            Btn("goApps","К ПРОГРАММАМ",215,476,319,58,()=>{Dismiss();SetMode(false);},true,"apps");
        else Btn("new","СОХРАНИТЬ",215,476,319,58,NewGroup,true,"add",3);
    }
    static bool IsExeBatch(string[] files){
        return files!=null&&files.Length>0&&files.Length<=Policy.Limit&&
            files.All(f=>!String.IsNullOrEmpty(f)&&f.Length>3&&f[1]==':'&&f[2]=='\\'&&
                f.EndsWith(".exe",StringComparison.OrdinalIgnoreCase));
    }
    void AddPrograms(IEnumerable<string> files){
        if(Busy||closing||modal!=Dialog.None)return;
        if(firstUse){Notify("Сначала добавь подписку.");return;}
        var names=new List<string>();
        bool limit=false;
        foreach(string path in files){
            var name=Policy.Name(path);
            if(name==null||names.Contains(name,StringComparer.OrdinalIgnoreCase))continue;
            names.Add(name);
            if(book.Mode.Selected(name))continue;
            if(!book.Mode.Toggle(name))limit=true;
        }
        if(names.Count==0){Notify("Выбери файл программы с расширением .exe");return;}
        if(page!=Page.Apps||compact)Go(Page.Apps);
        SetMode(false);
        view=AppView.Selected;OrderApps();
        int index=choices.FindIndex(n=>String.Equals(n,names[0],StringComparison.OrdinalIgnoreCase));
        if(index>=5){targetY=offsetY=(index-4)*48;ClampScroll();}
        if(limit)Notify("До "+Policy.Limit+" программ. Часть не добавлена.");
        else Pulse("app-"+names[0]);
    }
    void FileDropHandlers(){
        AllowDrop=true;
        DragEnter+=(s,e)=>{
            try{
                var files=e.Data.GetDataPresent(DataFormats.FileDrop)?e.Data.GetData(DataFormats.FileDrop) as string[]:null;
                profileHover=IsProfileFile(files);
                bool ok=!Busy&&!closing&&modal==Dialog.None&&(!firstUse&&IsExeBatch(files)||profileHover);
                e.Effect=ok?(e.AllowedEffect&DragDropEffects.Copy):DragDropEffects.None;
                fileHover=e.Effect!=DragDropEffects.None;
            }catch{fileHover=false;e.Effect=DragDropEffects.None;}
            WakeAnimation();
        };
        DragLeave+=(s,e)=>{fileHover=false;Invalidate();};
        DragDrop+=(s,e)=>{
            fileHover=false;
            try{
                var files=e.Data.GetData(DataFormats.FileDrop) as string[];
                if(IsExeBatch(files))AddPrograms(files.Where(f=>File.Exists(f)));
                else if(IsProfileFile(files))ConfirmFile(files[0]);
            }catch{Notify("Не удалось открыть список файлов.");}
            Invalidate();
        };
    }
    void DropHint(){
        g.FillRectangle(K,15,116,530,430);
        Outline(25,126,510,410,2,W);
        Art.Icon(g,"add",280,275,7,W);
        Mid(profileHover?"ДОБАВИТЬ ПОДПИСКУ":"ДОБАВИТЬ EXE",280,356,3,W,1);
    }
}
}
