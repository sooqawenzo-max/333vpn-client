using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Three {
internal sealed partial class Panel333 {
    [StructLayout(LayoutKind.Sequential)]
    struct NativeBounds {public int Left,Top,Right,Bottom;}
    [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr hwnd);
    int monitorDpi=96;
    bool layoutReady,adjusting;
    static readonly int[] zoomSteps={85,100,125,150,175,200};
    bool ReduceMotion {get{return book.Prefs.QuietMotion;}}
    double MotionClock {get{return ReduceMotion?0:Now;}}
    static int BoundSide(Rectangle work,int dpi,int percent){
        int requested=(int)Math.Round(S*(percent==0?Math.Max(72,Math.Min(dpi,768))/96.0:percent/100.0));
        int room=Math.Max(1,Math.Min(work.Width,work.Height)-16);
        return Math.Max(1,Math.Min(requested,room));
    }
    int CurrentDpi(){
        try{
            int dpi=(int)GetDpiForWindow(Handle);
            if(dpi>=72)return dpi;
        }catch(EntryPointNotFoundException){}
        using(var canvas=CreateGraphics())return (int)Math.Round(canvas.DpiX);
    }
    void InitialSize(int forced){
        var work=Screen.FromPoint(Cursor.Position).WorkingArea;
        StartPosition=FormStartPosition.Manual;
        Location=new Point(work.Left+work.Width/2,work.Top+work.Height/2);
        monitorDpi=CurrentDpi();
        int side=forced>0?Math.Min(forced,Math.Max(1,Math.Min(work.Width,work.Height)-16)):BoundSide(work,monitorDpi,book.Prefs.Scale);
        scale=side/(float)S;
        Bounds=new Rectangle(work.X+(work.Width-side)/2,work.Y+(work.Height-side)/2,side,side);
        layoutReady=true;
    }
    void Adapt(Rectangle work,Rectangle suggested,int dpi,bool center){
        if(adjusting||closing||!layoutReady||work.Width<2||work.Height<2)return;
        adjusting=true;
        try{
            monitorDpi=dpi;
            int side=BoundSide(work,dpi,book.Prefs.Scale);
            scale=side/(float)S;
            int w=Math.Max(1,(int)Math.Round(ViewW*scale)),h=Math.Max(1,(int)Math.Round(ViewH*scale));
            int x=suggested.Left,y=suggested.Top;
            if(center){x+=(suggested.Width-w)/2;y+=(suggested.Height-h)/2;}
            var target=KeepInside(new Rectangle(x,y,w,h),work);
            if(compact){
                fullBounds=KeepInside(new Rectangle(target.Right-side,target.Top,side,side),work);
                compactOrigin=target.Location;
            }
            if(Bounds!=target)Bounds=target;
            Invalidate();
        }finally{adjusting=false;}
    }
    bool ProcessDisplayMessage(ref Message m){
        if(sample||closing||!layoutReady||adjusting||WindowState==FormWindowState.Minimized)return false;
        if(m.Msg==0x02E0&&m.LParam!=IntPtr.Zero){
            var rc=(NativeBounds)Marshal.PtrToStructure(m.LParam,typeof(NativeBounds));
            var suggested=Rectangle.FromLTRB(rc.Left,rc.Top,rc.Right,rc.Bottom);
            int dpi=(int)(m.WParam.ToInt64()&65535);
            Adapt(Screen.FromRectangle(suggested).WorkingArea,suggested,dpi,false);
            m.Result=IntPtr.Zero;return true;
        }
        if(m.Msg==0x007E||(m.Msg==0x001A&&m.WParam.ToInt64()==47)){
            BeginInvoke(new Action(Refit));
        }
        return false;
    }
    void Refit(){
        if(IsDisposed||closing||!Visible||WindowState!=FormWindowState.Normal||!layoutReady||sample)return;
        Adapt(Screen.FromRectangle(Bounds).WorkingArea,Bounds,CurrentDpi(),true);
    }
    void Zoom(int direction){
        if(Busy||closing||compact)return;
        int old=book.Prefs.Scale;
        int percent=old==0?(int)Math.Round(100*scale):old;
        int value=direction>0?zoomSteps.FirstOrDefault(x=>x>percent):
            direction<0?zoomSteps.LastOrDefault(x=>x<percent):0;
        if(direction!=0&&value==0)return;
        var work=Screen.FromRectangle(Bounds).WorkingArea;
        if(direction>0&&BoundSide(work,monitorDpi,value)<=Width){
            Notify("Достигнут предел экрана.");return;
        }
        book.Prefs.Scale=value;
        Adapt(work,Bounds,monitorDpi,true);Save();WakeAnimation();
    }
}
}
