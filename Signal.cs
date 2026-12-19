using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;

namespace Three {
internal sealed partial class Panel333 {
    double dialogStart=-1,graphStart=-1;
    int chartIndex=-1,chosenReading=-1;
    bool chartDiscord;
    bool testingDns;
    // Only run this user-requested check on the live tunnel. The HTTP probe can
    // succeed even if the Windows resolver used by a browser returns NXDOMAIN.
    async void CheckVideoDns(){
        if(sample||closing||Busy||!Active||modal!=Dialog.Signal||checking!=null||testing!=null)return;
        var current=session;
        var cts=checking=new CancellationTokenSource();
        testingDns=true;WakeAnimation();
        try{
            bool[] results=await Task.WhenAll(Lookup.Site("www.youtube.com",cts.Token),
                Lookup.Site("accounts.youtube.com",cts.Token),Lookup.Site("accounts.google.com",cts.Token));
            if(cts.IsCancellationRequested||current!=session||!current.Running||closing||Busy)return;
            Journal.Write(results.All(x=>x)?"DNS · YouTube · OK":"DNS · YouTube · сбой");
            if(modal==Dialog.Signal)Notify(Lookup.Report(results[0],results[1],results[2]));
        }catch(OperationCanceledException){}
         catch{if(!closing&&modal==Dialog.Signal)Notify("Не удалось проверить DNS.");}
        finally{
            testingDns=false;
            if(checking==cts)checking=null;
            cts.Dispose();
            if(!IsDisposed){WakeAnimation();CheckClosing();}
        }
    }
    void OpenDialog(Dialog next){
        if(closing)return;
        if(compact)SetCompact(false);
        if(modal==Dialog.None)returnScroll=targetY;
        modal=next;notice=focus=hover=pressed="";editing=filterOpen=false;
        dialogStart=Now;
        ResetScroll();WakeAnimation();
    }
    void ShowSignal(){
        if(Busy||closing)return;
        if(Selected==null){Go(Page.Profile);return;}
        chartIndex=Active?connectedIndex:book.Selected;chosenReading=-1;
        chartDiscord=book.Prefs.Discord;
        graphStart=Now;
        OpenDialog(Dialog.Signal);
    }
    void ChartTarget(bool discord){
        if(chartDiscord!=discord){chartDiscord=discord;graphStart=Now;WakeAnimation();}
    }
    async void CheckOne(){
        if(sample||closing||Busy||modal!=Dialog.Signal||chartIndex<0||chartIndex>=book.Nodes.Count)return;
        chosenReading=-1;
        if(checking!=null){StopCheck();return;}
        if(testing!=null){testing.Cancel();return;}
        if(Active){CheckConnection();return;}
        if(Core.OtherTunnel()){Notify("Отключи другой VPN перед проверкой.");return;}
        var i=chartIndex;var data=health;var node=book.Nodes[i];bool chat=book.Prefs.ChatTest;
        var cts=testing=new CancellationTokenSource();
        var token=cts.Token;
        data.Pending.Add(i);checkedCount=0;singleProbe=true;
        try{
            var result=await Task.Run(()=>Probe.Single(node,token,i+1,chat),token);
            if(!result.Ok){
                await Task.Delay(700,token);
                result=await Task.Run(()=>Probe.Single(node,token,i+1,chat),token);
            }
            token.ThrowIfCancellationRequested();
            if(data!=health||Busy||Active||closing)return;
            data.Record(i,result);
            if(!result.Ok)Notify(result.Message==""?"Нет ответа от сервера.":result.Message);
            nextScan=Math.Max(nextScan,Now+12);
        }catch(OperationCanceledException){}
         catch{if(!closing)Notify("Не удалось проверить локацию.");}
        finally{
            data.Pending.Remove(i);
            if(testing==cts){testing=null;singleProbe=false;}
            cts.Dispose();
            if(!IsDisposed){WakeAnimation();CheckClosing();}
        }
    }
    static string TimeLabel(int value){
        return value>0?value+" мс":value<0?"Сбой":"—";
    }
    void DrawSignal(){
        var log=health.History(chartIndex);
        int view=chosenReading;
        if(hover.StartsWith("sample-",StringComparison.Ordinal)){
            int v;if(Int32.TryParse(hover.Substring(7),out v))view=v;
        }
        if(view>=log.Count)view=-1;
        var latest=view<0?health.Last(chartIndex):log[view];
        string title=Names.Title(book.Nodes[chartIndex].Name);
        TextAt(Fit(title,325,3),26,122,3,W,1);
        string time=latest==null?"HTTPS":"HTTPS · "+latest.At.ToLocalTime().ToString("HH:mm:ss");
        TextAt(time,534-PixelFont.Width(time,2),128,2,W);
        if(book.Prefs.ChatTest){
            Btn("chartWeb","Сайт   "+TimeLabel(latest==null?0:latest.Web),26,166,246,47,()=>ChartTarget(false),!chartDiscord);
            Btn("chartChat","Discord  "+TimeLabel(latest==null?0:latest.Discord),282,166,252,47,()=>ChartTarget(true),chartDiscord);
        }else{
            TextAt("Время ответа",26,181,2,W);
            string elapsed=TimeLabel(latest==null?0:latest.Web);
            TextAt(elapsed,534-PixelFont.Width(elapsed,3),176,3,W,1);
        }
        int[] values=log.Select(s=>s.Value(chartDiscord)).ToArray();
        int high=Math.Max(1,values.DefaultIfEmpty(0).Max());
        const int bottom=370;
        if(values.Length<2){
            Art.Dots(g,26,238,506);Art.Dots(g,26,bottom,506);
            if(values.Length==0){
                Art.Icon(g,"graph",280,279,4,W);
                Mid(health.Pending.Contains(chartIndex)?"Проверка…":"Пока нет измерений",280,320,2,W);
            }else{
                int ms=values[0];
                Mid(ms>0?TimeLabel(ms):"Нет ответа",280,263,4,W,1);
                Mid("Первый замер",280,322,2,W);
            }
        }else{
            for(int y=238;y<=bottom;y+=33)Art.Dots(g,26,y,506);
            double step=504.0/values.Length;
            for(int i=0;i<values.Length;i++){
                int k=i,n=values[i],x=28+(int)(i*step),w=(int)((i+1)*step)-(int)(i*step);
                HitBox("sample-"+k,new Rectangle(x,234,w,138),()=>{chosenReading=chosenReading==k?-1:k;});
                int width=Math.Min(w-5,54),left=x+(w-width)/2;
                if(n<=0){Art.Icon(g,"x",x+w/2,bottom-11,1,W);if(i==view)Outline(x+w/2-9,bottom-21,19,20,1,W);continue;}
                double t=ReduceMotion?1:Ease((Now-graphStart-i*.008)/.28);
                int h=(int)Math.Max(4,t*130*n/high);
                if(i==(view<0?values.Length-1:view))g.FillRectangle(W,left,bottom-h,width,h);
                else Outline(left,bottom-h,width,h,2,W);
            }
        }
        string median=TimeLabel(Health.Median(values));
        TextAt("Медиана  "+(values.Any(v=>v>0)?median:"—"),26,391,2,W);
        string ok="Ответы  "+values.Count(n=>n>0)+" / "+values.Length;
        TextAt(ok,534-PixelFont.Width(ok,2),391,2,W);
        Mid(chartDiscord?"HTTPS к Discord  /  без голоса":"HTTPS к сайту Gstatic",280,430,2,W);
        bool video=Active&&!Busy;
        Btn("back","НАЗАД",26,476,video?117:165,58,Dismiss,false);
        bool pending=checking!=null||testing!=null;
        if(video)Btn("videoDns",testingDns?"DNS…":"DNS YouTube",154,476,177,58,
            pending?(Action)null:CheckVideoDns,false,"",2,testingDns);
        string text=checking!=null?"СТОП":testing!=null?(singleProbe?"СТОП":"СТОП  "+checkedCount+" / "+book.Nodes.Count):"ПРОВЕРИТЬ";
        Btn("probe",text,video?342:203,476,video?192:331,58,CheckOne,!pending,"refresh",pending||video?2:3,pending);
    }
    bool singleProbe;
}
}
