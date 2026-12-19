using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Three {
internal sealed partial class Panel333 {
    string pendingFile="";
    bool firstUse {get{return Selected==null&&page==Page.Profile;}}
    void CancelWork(){if(job!=null)job.Cancel();}
    void ConfirmFile(string path){
        if(!CanImport())return;
        pendingImport="";pendingFile=path;OpenDialog(Dialog.Replace);
    }
    void ConfirmImport(){
        if(modal!=Dialog.Replace)return;
        Import(pendingImport,String.IsNullOrEmpty(pendingFile)?null:pendingFile);
    }
    static bool IsProfileFile(string[] files){
        if(files==null||files.Length!=1||String.IsNullOrWhiteSpace(files[0]))return false;
        string s=files[0];
        if(s.Length<4||s[1]!=':'||s[2]!='\\')return false;
        return new[]{".txt",".yml",".yaml",".conf"}.Contains(Path.GetExtension(s),StringComparer.OrdinalIgnoreCase);
    }
    void WelcomeArt(){
        double t=MotionClock;
        int y=172+(int)Math.Round(Math.Sin(t*2)*3);
        for(int i=0;i<2;i++){
            int x=i==0?82:422;
            Outline(x,y-26,56,42,3,W);
            g.FillRectangle(W,x+24,y+16,8,8);
            g.FillRectangle(W,x+13,y+24,30,3);
            if(i==0)Art.Icon(g,"apps",x+28,y-5,2,W);
            else Art.Icon(g,"browser",x+28,y-5,2,W);
            int left=i==0?149:348;
            for(int a=0;a<8;a++){
                bool highlight=a==(int)(t*8)%8;
                int d=highlight?6:2;
                g.FillRectangle(W,left+9*a-d/2,y-3-d/2,d,d);
            }
        }
        for(int i=0;i<10;i++){
            int[] xs={49,137,182,204,174,355,423,493,371,56};
            int[] ys={192,111,242,141,210,113,218,144,230,123};
            Art.Star(g,xs[i],ys[i],i%3==0?4+(int)Math.Round(Math.Sin(t*3+i)*2):1);
        }
        Art.Icon(g,"crest",280,y,6,W);
        Art.Icon(g,"lock",280,y-3,4,W);
    }
    void Welcome(){
        WelcomeArt();
        Mid(Busy?"ЗАГРУЗКА":"ДОБАВИТЬ ПОДПИСКУ",280,264,3,W,1);
        Mid("VLESS   /   Base64   /   Clash YAML",280,305,2,W);
        if(Busy)Btn("cancel","ОТМЕНА",26,350,508,60,CancelWork,true,"",3,true);
        else Btn("paste","ВСТАВИТЬ ССЫЛКУ",26,350,508,60,Paste,true,"copy",3);
        Btn("import","ИЗ ФАЙЛА",26,421,248,50,PickFile,false,"folder");
        Btn("settings","НАСТРОЙКИ",286,421,248,50,Settings,false,"tune");
        HitBox("guide",new Rectangle(26,480,508,55),Guide);
        Mid("Как подключиться?",280,498,2,W);
        if(Hot("guide"))g.FillRectangle(W,182,521,196,2);
    }
    void ProfilePage(){
        if(Selected==null){Welcome();return;}
        bool link=!String.IsNullOrEmpty(book.Url);
        TextAt("ПОДПИСКА",26,125,3,W,1);
        Btn("forget","",481,114,53,42,()=>{if(CanImport())OpenDialog(Dialog.Forget);},false,"delete");
        Art.Icon(g,link?"link":"folder",41,187,2,W);
        TextAt("Локаций  "+book.Nodes.Count,67,book.Skipped>0?164:180,2,W);
        if(book.Skipped>0){
            TextAt("Пропущено  "+book.Skipped,67,189,2,W);
            HitBox("skipped",new Rectangle(26,159,239,50),()=>Notify("Поддерживается VLESS с TLS или REALITY."));
            if(Hot("skipped"))g.FillRectangle(W,67,206,170,1);
        }
        if(!String.IsNullOrEmpty(book.Updated)){
            string stamp=Fit(book.Updated,262);
            TextAt(stamp,534-PixelFont.Width(stamp,2),180,2,W);
        }
        Art.Dots(g,26,211,508);
        if(Busy)Btn("cancel","ОТМЕНА",26,231,508,55,CancelWork,true,"",3,true);
        else if(link)Btn("update","ОБНОВИТЬ ПОДПИСКУ",26,231,508,55,()=>Import(book.Url,null),true,"refresh",3);
        else Btn("paste","ВСТАВИТЬ ССЫЛКУ",26,231,508,55,Paste,true,"copy",3);
        if(!link||Busy)Btn("help","КАК ДОБАВИТЬ",26,298,248,48,Guide,false,"help");
        else Btn("paste","НОВАЯ ССЫЛКА",26,298,248,48,Paste,false,"copy");
        Btn("import","ИЗ ФАЙЛА",286,298,248,48,PickFile,false,"folder");
        SettingRow("startTray","После подключения в трей",367,book.Prefs.MinimizeOnConnect,ToggleMinimize);
        Art.Dots(g,26,433,508);
        Btn("log","ЖУРНАЛ",26,475,162,58,Log,false,"log");
        Btn("settings","НАСТРОЙКИ",198,475,213,58,Settings,false,"tune");
        Btn("back","VPN",421,475,113,58,()=>Go(Page.Home),true,"arrow");
    }
    void ImportDialog(bool delete){
        bool file=pendingFile!="";
        Art.Icon(g,delete?"delete":file?"folder":"link",280,202,6,W);
        string label=delete?"УДАЛИТЬ ПОДПИСКУ?":Selected==null&&!storage.Unreadable?"ДОБАВИТЬ ПОДПИСКУ?":"ЗАМЕНИТЬ ПОДПИСКУ?";
        Mid(label,280,269,3,W,1);
        if(delete){
            Mid("Удалятся профиль и его копия.",280,327,2,W);
            Mid("Наборы программ останутся.",280,361,2,W);
        }else{
            Mid(file?"Файл подписки":pendingImport.StartsWith("https://",StringComparison.OrdinalIgnoreCase)?"Ссылка HTTPS скрыта":"Данные из буфера скрыты",280,327,2,W);
            Mid("Сохраняется в этой учётной записи",280,361,2,W);
        }
        Btn("no","ОТМЕНА",26,469,241,60,Dismiss);
        Btn("yes",delete?"УДАЛИТЬ":"ЗАГРУЗИТЬ",280,469,254,60,()=>{if(delete)Forget();else ConfirmImport();},true);
    }
}
}
