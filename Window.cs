using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;

namespace Three {
internal sealed partial class Panel333 {
    const int S=560,ContentTop=106;
    sealed class Hit {
        internal Rectangle Box;
        internal Action Run;
        internal string Key;
    }
    readonly List<Hit> hits=new List<Hit>();
    readonly Bitmap frame=new Bitmap(S,S);
    readonly Bitmap oldFrame=new Bitmap(S,S);
    readonly Globe globe=new Globe();
    readonly Timer clock=new Timer{Interval=15};
    readonly Stopwatch watch=Stopwatch.StartNew();
    readonly bool sample;
    float scale;
    readonly NotifyIcon tray;
    readonly System.Threading.EventWaitHandle restoreSignal;
    Graphics g;
    string hover="",pressed="",focus="",pulseId="";
    double slide=-1,fromX,fromW,indicatorX,indicatorW,hoverStart,pulseStart=-1,lastTime,rotate=10,boost;
    int direction=1,drawingPage;
    double targetY,offsetY,simTime=8,modeStart=-1,returnScroll;
    readonly Dictionary<int,int> priorRows=new Dictionary<int,int>();
    double pinStart=-1;
    int movingPin=-1;
    double RowTime {get{return ReduceMotion?1:Ease((Now-pinStart)/.31);}}
    bool editing,dragThumb,restoring;
    Point pointer=new Point(-1,-1);
    double Now{get{return sample?simTime:watch.Elapsed.TotalSeconds;}}
    static double Sat(double x){return Math.Max(0,Math.Min(1,x));}
    static double Ease(double x){return 1-Math.Pow(1-Sat(x),3);}
    static readonly int[] TabX={20,116,253,421,540};
    double SlideTime {get{return ReduceMotion?1:Ease((Now-slide)/.29);}}
    double ModeTime {get{return ReduceMotion?1:Ease((Now-modeStart)/.20);}}
    double PulseTime {get{return ReduceMotion?1:Ease((Now-pulseStart)/.22);}}
    double HoverTime {get{return ReduceMotion?1:Ease((Now-hoverStart)/.14);}}
    int Y {get{return (int)Math.Round(offsetY);}}
    int ListStart {get{return modal==Dialog.Log?166:page==Page.Apps?220:162;}}
    int ListHeight {get{return modal==Dialog.Log?272:page==Page.Apps?240:300;}}
    int RowHeight {get{return modal==Dialog.Log?27:page==Page.Apps?48:50;}}
    int ListCount {get{
        if(modal==Dialog.Log)return journal.Count;
        if(modal!=Dialog.None)return 0;
        if(page==Page.Apps&&!book.Mode.All)return choices.Count;
        if(page==Page.Locations)return query.Length==0?book.Nodes.Count-(revealing?0:health.Hidden.Count):Locations().Count;
        return 0;
    }}
    int MaxScroll {get{return Math.Max(0,ListCount*RowHeight-ListHeight);}}
    void ClampScroll(){targetY=Math.Min(Math.Max(0,targetY),MaxScroll);offsetY=Math.Min(Math.Max(0,offsetY),MaxScroll);}
    void ResetScroll(){targetY=offsetY=0;}
    void WakeAnimation(){if(!sample&&Visible)clock.Interval=15;Invalidate();}
    void Pulse(string id){pulseId=id;pulseStart=Now;WakeAnimation();}
    void Go(Page next){
        if(modal!=Dialog.None||closing)return;
        if(firstUse&&next!=Page.Profile)return;
        filterOpen=false;
        if(next!=Page.Locations)pickWhenReady=false;
        if(compact){SetCompact(false);page=next;slide=-1;query="";view=AppView.Network;ResetScroll();if(page==Page.Apps)LoadApps();return;}
        if(page==next){if(page==Page.Apps)LoadApps();return;}
        using(var c=Graphics.FromImage(oldFrame))c.DrawImageUnscaled(frame,0,0);
        direction=next>page?1:-1;fromX=indicatorX;fromW=indicatorW;slide=Now;
        page=next;editing=false;view=AppView.Network;query="";focus=hover=pressed="";ResetScroll();notice="";
        if(next==Page.Locations){
            revealing=false;
            int k=Locations().IndexOf(book.Selected);
            targetY=offsetY=Math.Max(0,(k-3)*RowHeight);ClampScroll();
        }
        if(next==Page.Apps)LoadApps();
        WakeAnimation();
    }
    internal Panel333(bool preview,int size=0,System.Threading.EventWaitHandle signal=null,Store storageOverride=null){
        storage=storageOverride??new Store(Profile.Dir);
        restoreSignal=signal;
        sample=preview;Text="333";AccessibleName="333 VPN";
        FormBorderStyle=FormBorderStyle.None;AutoScaleMode=AutoScaleMode.None;
        BackColor=Color.Black;ForeColor=Color.White;StartPosition=FormStartPosition.CenterScreen;
        MaximizeBox=false;DoubleBuffered=true;KeyPreview=true;
        if(!sample)LoadBook();
        InitialSize(size);
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        if(!sample){
            FileDropHandlers();
            tray=new NotifyIcon{Icon=Icon,Text="333"};
            BuildTray();
            Resize+=(s,e)=>{
                if(!restoring&&WindowState==FormWindowState.Minimized){UpdateTray();tray.Visible=true;Hide();}
            };
            clock.Tick+=(s,e)=>TickUi();
            Shown+=(s,e)=>{lastTime=Now;Listen();clock.Start();};
        }
        FormClosing+=ClosingForm;
        KeyDown+=OnShortcut;
        KeyPress+=(s,e)=>{
            if(Char.IsControl(e.KeyChar)||Busy||closing||compact||filterOpen)return;
            if(modal==Dialog.AddGroup){
                if(groupName.Length<AppGroup.MaxName&&PixelFont.Covers(e.KeyChar.ToString()))groupName+=e.KeyChar;
                e.Handled=true;Invalidate();return;
            }
            if(modal!=Dialog.None)return;
            if(page!=Page.Locations&&(page!=Page.Apps||book.Mode.All))return;
            if(query.Length<48)Search(query+e.KeyChar);
            e.Handled=true;
        };
    }
    void RestoreWindow(){
        if(IsDisposed||closing)return;
        restoring=true;
        try{
            Show();WindowState=FormWindowState.Normal;
            Refit();Activate();tray.Visible=false;clock.Interval=15;Invalidate();
        }finally{restoring=false;}
    }
    void TickUi(){
        if(restoreSignal!=null&&restoreSignal.WaitOne(0))RestoreWindow();
        Persist(false);
        Schedule();
        if(IsDisposed)return;
        RefreshApps();
        double now=Now,dt=Math.Min(.09,Math.Max(0,now-lastTime));
        bool changedSecond=(int)lastTime!=(int)now;
        lastTime=now;
        if(tray!=null&&tray.Visible)UpdateTray();
        if(!Visible){clock.Interval=500;return;}
        bool moving=Math.Abs(targetY-offsetY)>.4||SlideTime<1||HoverTime<1||PulseTime<1||ModeTime<1||RowTime<1||now-switchAt<.19||now-filterAt<.2||
            (modal!=Dialog.None&&now-dialogStart<.22)||(modal==Dialog.Signal&&now-graphStart<.55)||
            (notice!=""&&(now-noticeStart<.2||noticeUntil-now<.32));
        bool animated=compact||(modal==Dialog.None&&(page==Page.Home||firstUse||page==Page.Apps&&book.Mode.All))||
            modal==Dialog.AddGroup||(modal==Dialog.Groups&&book.Prefs.Groups.Count==0)||Active||testing!=null;
        int previous=clock.Interval;
        clock.Interval=ReduceMotion?(testing!=null||Busy?90:120):moving||Busy?15:animated?30:80;
        boost+=((Busy?2.8:Active?1:0)-boost)*(1-Math.Exp(-dt*5));
        if(!ReduceMotion)rotate=(rotate+dt*(6+boost*13))%3600;
        offsetY=ReduceMotion?targetY:offsetY+(targetY-offsetY)*(1-Math.Exp(-dt*17));
        if(Math.Abs(offsetY-targetY)<.4)offsetY=targetY;
        if(notice!=""&&now>=noticeUntil){notice="";Invalidate();}
        bool hintStarting=hover!=""&&now-hoverStart>.55&&now-hoverStart<.83;
        bool idleFrame=ReduceMotion?(Active||modal==Dialog.AddGroup)&&changedSecond:animated;
        if(previous==15||idleFrame||moving||Busy||editing||hintStarting||testing!=null||checking!=null)Invalidate();
    }
    protected override void Dispose(bool disposing){
        if(disposing){
            Persist(true);
            Unlisten();
            clock.Dispose();if(tray!=null){tray.Visible=false;tray.Dispose();}
            if(trayMenu!=null)trayMenu.Dispose();
            frame.Dispose();oldFrame.Dispose();globe.Dispose();PixelFont.Clear();Art.Clear();
        }
        base.Dispose(disposing);
    }
    protected override void WndProc(ref Message m){
        if(ProcessDisplayMessage(ref m))return;
        base.WndProc(ref m);
        if(m.Msg==0x84&&m.Result==(IntPtr)1&&scale>0){
            var p=PointToClient(new Point(unchecked((int)m.LParam.ToInt64())));
            if(p.Y<(compact?42:50)*scale&&p.X<(compact?238:modal!=Dialog.None||firstUse?444:344)*scale)m.Result=(IntPtr)2;
        }
    }
    void HitBox(string key,Rectangle box,Action run,bool clip=false){
        if(clip)box=Rectangle.Intersect(box,new Rectangle(0,ListStart,S,ListHeight));
        if(box.Width>0&&box.Height>0&&run!=null)
            hits.Add(new Hit{Key=key,Box=box,Run=run});
    }
    Hit At(Point p){
        if(closing)return null;
        if(SlideTime<1&&p.Y>=ContentTop)return null;
        if(!compact&&modal==Dialog.None&&page==Page.Locations&&RowTime<1&&p.Y>=ListStart&&p.Y<ListStart+ListHeight)return null;
        return hits.LastOrDefault(h=>h.Box.Contains(p));
    }
    Point Logical(Point p){return new Point((int)(p.X/scale),(int)(p.Y/scale));}
    void Hover(){
        var h=At(pointer);string key=h==null?"":h.Key;
        if(key==hover)return;
        hover=key;hoverStart=Now;Cursor=key==""||key=="outside"?Cursors.Default:key=="search"?Cursors.IBeam:Cursors.Hand;WakeAnimation();
    }
    protected override void OnMouseMove(MouseEventArgs e){
        base.OnMouseMove(e);pointer=Logical(e.Location);
        if(dragThumb)MoveThumb(pointer.Y);
        Hover();
        if(hintVisible)Invalidate();
    }
    protected override void OnMouseLeave(EventArgs e){
        base.OnMouseLeave(e);hover="";pointer=new Point(-1,-1);Cursor=Cursors.Default;Invalidate();
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        base.OnMouseCaptureChanged(e);
        if(!Capture&&MouseButtons==MouseButtons.None){pressed="";dragThumb=false;}
    }
    void MoveThumb(int y){
        int h=Math.Max(26,ListHeight*ListHeight/Math.Max(ListHeight,ListCount*RowHeight));
        if(h>=ListHeight)return;
        targetY=offsetY=MaxScroll*Sat((y-ListStart-h/2.0)/(ListHeight-h));Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e){
        base.OnMouseDown(e);
        if(e.Button!=MouseButtons.Left)return;
        pointer=Logical(e.Location);var item=At(pointer);
        hoverStart=Now;
        pressed=item==null?"":item.Key;focus="";editing=pressed=="search"||pressed=="erase";
        if(pressed=="scroll"){dragThumb=true;Capture=true;MoveThumb(pointer.Y);}
        if(pressed!="toast")notice="";
        Invalidate();
    }
    protected override void OnMouseUp(MouseEventArgs e){
        string key=pressed;
        base.OnMouseUp(e);dragThumb=false;Capture=false;
        if(e.Button!=MouseButtons.Left)return;
        var item=At(Logical(e.Location));pressed="";
        if(item!=null&&item.Key==key){Pulse(key);item.Run();}
        Invalidate();
    }
    protected override void OnMouseWheel(MouseEventArgs e){
        base.OnMouseWheel(e);
        if(filterOpen||compact)return;
        targetY-=e.Delta/120.0*RowHeight*2;ClampScroll();focus="";WakeAnimation();
    }
    void Search(string next){
        query=next;editing=true;focus="";ResetScroll();
        if(page==Page.Apps)OrderApps();
        Invalidate();
    }
    protected override bool IsInputKey(Keys k){
        switch(k&Keys.KeyCode){
            case Keys.Tab:case Keys.Down:case Keys.Up:case Keys.Left:case Keys.Right:case Keys.Enter:
            case Keys.Home:case Keys.End:case Keys.PageUp:case Keys.PageDown:return true;
        }
        return base.IsInputKey(k);
    }
    bool BrowseRows(Keys key){
        if(key!=Keys.Up&&key!=Keys.Down&&key!=Keys.PageUp&&key!=Keys.PageDown&&key!=Keys.Home&&key!=Keys.End)return false;
        if(ListCount==0)return false;
        int step=key==Keys.Home||key==Keys.End?ListCount:
            key==Keys.PageUp||key==Keys.PageDown?Math.Max(1,ListHeight/RowHeight):1;
        if(key==Keys.Home||key==Keys.Up||key==Keys.PageUp)step=-step;
        if(modal==Dialog.Log){
            targetY+=RowHeight*step;ClampScroll();return true;
        }
        var ids=page==Page.Locations?Locations().Select(i=>"node-"+i).ToList():choices.Select(n=>"app-"+n).ToList();
        if(ids.Count==0)return false;
        int index=ids.IndexOf(focus);
        if(index<0&&Math.Abs(step)==1)index=Y/RowHeight+(step>0?-1:ListHeight/RowHeight);
        else if(index<0)index=Y/RowHeight;
        index=Math.Max(0,Math.Min(ids.Count-1,index+step));
        int top=index*RowHeight;
        targetY=Math.Max(top+RowHeight-ListHeight,Math.Min(top,targetY));ClampScroll();
        if(top<Y||top+RowHeight>Y+ListHeight)offsetY=targetY;
        editing=false;notice=hover="";focus=ids[index];return true;
    }
    bool RunFocusedRow(){
        if(modal!=Dialog.None||focus.Length==0)return false;
        if(page==Page.Apps&&focus.StartsWith("app-",StringComparison.Ordinal)){
            var name=focus.Substring(4);
            int index=choices.IndexOf(name);
            if(index<0)return true;
            ToggleApp(name);
            if(!choices.Contains(name))focus=choices.Count>0?"app-"+choices[Math.Min(index,choices.Count-1)]:"filter";
            return true;
        }
        int i;
        if(page==Page.Locations&&focus.StartsWith("node-",StringComparison.Ordinal)&&Int32.TryParse(focus.Substring(5),out i)){
            if(Locations().Contains(i))ChooseLocation(i);
            return true;
        }
        return false;
    }
    void OnShortcut(object sender,KeyEventArgs e){
        if(closing)return;
        if(filterOpen){FilterKey(e);return;}
        if(!firstUse&&e.Control&&e.KeyCode==Keys.M){SetCompact(!compact);e.SuppressKeyPress=true;return;}
        if(!compact&&e.Control&&(e.KeyCode==Keys.Oemplus||e.KeyCode==Keys.Add||e.KeyCode==Keys.OemMinus||e.KeyCode==Keys.Subtract||e.KeyCode==Keys.D0||e.KeyCode==Keys.NumPad0)){
            Zoom(e.KeyCode==Keys.Oemplus||e.KeyCode==Keys.Add?1:e.KeyCode==Keys.OemMinus||e.KeyCode==Keys.Subtract?-1:0);
            e.SuppressKeyPress=true;return;
        }
        if(compact){
            if(e.KeyCode==Keys.Escape)WindowState=FormWindowState.Minimized;
            else if(e.KeyCode==Keys.Enter)MiniPower();
            else return;
            e.SuppressKeyPress=true;return;
        }
        if(e.KeyCode==Keys.F1&&!Busy&&(modal==Dialog.None||modal==Dialog.Settings))Guide();
        else if(e.KeyCode==Keys.Escape){
            if(modal!=Dialog.None)ReturnFromDialog();
            else if(editing||query!="")SearchDone();
            else if(Busy)job.Cancel();
            else if(page!=Page.Home&&!firstUse)Go(Page.Home);
            else WindowState=FormWindowState.Minimized;
        }else if(BrowseRows(e.KeyCode)){}
        else if(e.KeyCode==Keys.Tab){
            var targets=hits.Where(h=>h.Key!="exit"&&h.Key!="min"&&h.Key!="scroll"&&h.Key!="toast"&&
                !h.Key.StartsWith("sample-",StringComparison.Ordinal)).ToList();
            if(targets.Count>0){
                int current=targets.FindIndex(h=>h.Key==focus);
                int n=current<0?(e.Shift?targets.Count-1:0):(current+(e.Shift?-1:1)+targets.Count)%targets.Count;
                focus=targets[n].Key;editing=focus=="search";
            }
        }else if(e.KeyCode==Keys.Enter||(e.KeyCode==Keys.Space&&!editing&&focus!="")){
            var hit=hits.FirstOrDefault(x=>x.Key==focus);
            if(RunFocusedRow()){}
            else if(editing&&modal==Dialog.None&&page==Page.Locations){
                var matches=Locations();if(matches.Count>0)ChooseLocation(matches[0]);
            }
            else if(editing&&modal==Dialog.None&&page==Page.Apps){if(choices.Count>0)ToggleApp(choices[0]);}
            else if(hit!=null)hit.Run();
            else if(modal==Dialog.AddGroup)SaveGroup();
            else if(modal==Dialog.Replace)ConfirmImport();
            else if(modal==Dialog.None&&page==Page.Home)Power();
            else if(modal==Dialog.None&&page==Page.Apps)Go(Page.Home);
        }else if(modal!=Dialog.None){
            if(modal==Dialog.AddGroup&&e.KeyCode==Keys.Back){
                groupName=groupName.Length>0?groupName.Substring(0,groupName.Length-1):"";
            }
            else return;
        }else if(e.Control&&e.KeyCode==Keys.V){
            if(editing){try{var s=Clipboard.GetText().Trim();if(s.Length<=48&&!s.Contains("://"))Search(s);}catch{}}
            else Paste();
        }else if(firstUse)return;
        else if(e.Control&&e.KeyCode==Keys.F){
            if(page==Page.Locations)Search("");
            else {if(page!=Page.Apps)Go(Page.Apps);if(!book.Mode.All)Search("");}
        }
        else if(e.Control&&e.KeyCode==Keys.Z&&page==Page.Home){Revert();}
        else if(e.Control&&e.KeyCode==Keys.R){
            if(page==Page.Locations&&!Active)Scan(true);
            else if(page==Page.Apps)LoadApps();
            else ShowSignal();
        }
        else if(e.Control&&e.KeyCode==Keys.G){Go(Page.Apps);ShowGroups();}
        else if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right){
            Go((Page)(((int)page+(e.KeyCode==Keys.Right?1:3))%4));
        }else if(e.KeyCode==Keys.Back&&editing){if(query.Length>0)Search(query.Substring(0,query.Length-1));}
        else return;
        e.SuppressKeyPress=true;WakeAnimation();
    }
    void SearchDone(){Search("");editing=false;}
    protected override void OnPaint(PaintEventArgs e){
        Render();
        if(ClientSize.Width==ViewW&&ClientSize.Height==ViewH){
            e.Graphics.DrawImageUnscaledAndClipped(frame,ClientRectangle);return;
        }
        e.Graphics.InterpolationMode=InterpolationMode.NearestNeighbor;
        e.Graphics.PixelOffsetMode=PixelOffsetMode.Half;
        e.Graphics.DrawImage(frame,ClientRectangle,new Rectangle(0,0,ViewW,ViewH),GraphicsUnit.Pixel);
    }
    void Render(){
        hits.Clear();drawingPage=(int)page;
        using(var canvas=Graphics.FromImage(frame)){
            g=canvas;g.SmoothingMode=SmoothingMode.None;g.Clear(Color.Black);
            if(compact)Mini();
            else{
            Header();
            var state=g.Save();
            g.SetClip(new Rectangle(2,ContentTop,S-4,S-ContentTop-2));
            if(SlideTime<1){
                int shift=(int)Math.Round(S*(1-SlideTime))*direction;
                g.DrawImageUnscaled(oldFrame,shift-S*direction,0);
                g.TranslateTransform(shift,0);
            }
            if(modal!=Dialog.None){if(!ReduceMotion)g.TranslateTransform(0,(int)(18*(1-Ease((Now-dialogStart)/.17))));DrawModal();}
            else switch(page){
                case Page.Home:Home();break;
                case Page.Locations:LocationPage();break;
                case Page.Apps:AppsPage();break;
                case Page.Profile:ProfilePage();break;
            }
            g.Restore(state);
            if(fileHover)DropHint();
            if(notice!="")Toast();
            }
            DrawFocus();
            DrawHint();
            Outline(0,0,ViewW,ViewH,2,Art.White);
        }
        g=null;Hover();
    }
    void DrawFocus(){
        if(focus==""||focus=="search"||SlideTime<1||notice!="")return;
        var item=hits.FirstOrDefault(h=>h.Key==focus);
        if(item==null)return;
        var box=item.Box;
        if(box.Width<15||box.Height<15)return;
        using(var p=new Pen(Hot(focus)&&focus.StartsWith("app-",StringComparison.Ordinal)?K:W,1)){
            p.DashStyle=DashStyle.Dot;
            if(focus.StartsWith("app-",StringComparison.Ordinal))box.Inflate(-3,-3);
            else box.Inflate(2,2);
            g.DrawRectangle(p,box);
        }
    }
}
}
