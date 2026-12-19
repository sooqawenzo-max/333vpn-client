using System;
using System.Net.NetworkInformation;
using System.Threading;
using Microsoft.Win32;

namespace Three {
// Event callbacks can arrive from different threads. Only the main loop schedules
// checks, never an adapter event. Connection switching always requires a click.
internal sealed class Recheck {
    int pending;
    double due=Double.PositiveInfinity,nextAllowed,burstLimit;
    public void Changed(){Interlocked.Exchange(ref pending,1);}
    internal bool Ready(double now,bool busy){
        if(Interlocked.Exchange(ref pending,0)!=0){
            if(Double.IsPositiveInfinity(due))burstLimit=now+12;
            due=Math.Min(burstLimit,now+4);
        }
        if(busy||now<nextAllowed||now<due)return false;
        due=Double.PositiveInfinity;nextAllowed=now+25;
        return true;
    }
    internal void Reset(double now){
        Interlocked.Exchange(ref pending,0);
        due=Double.PositiveInfinity;nextAllowed=now+10;
    }
}
internal sealed partial class Panel333 {
    readonly Recheck recheck=new Recheck();
    void AddressChanged(object sender,EventArgs e){recheck.Changed();}
    void PowerChanged(object sender,PowerModeChangedEventArgs e){
        if(e.Mode==PowerModes.Resume)recheck.Changed();
    }
    bool listenAddress,listenPower;
    void Listen(){
        if(sample)return;
        try{NetworkChange.NetworkAddressChanged+=AddressChanged;listenAddress=true;}
        catch(NetworkInformationException){}catch(PlatformNotSupportedException){}
        try{SystemEvents.PowerModeChanged+=PowerChanged;listenPower=true;}
        catch(InvalidOperationException){}catch(System.Runtime.InteropServices.ExternalException){}
    }
    void Unlisten(){
        if(listenAddress){NetworkChange.NetworkAddressChanged-=AddressChanged;listenAddress=false;}
        if(listenPower){SystemEvents.PowerModeChanged-=PowerChanged;listenPower=false;}
    }
    void PlanCheck(){
        if(Selected==null||!recheck.Ready(Now,Busy||checking!=null||testing!=null||choosing))return;
        if(Active)nextCheck=Now;
        else if(!Double.IsPositiveInfinity(nextScan))nextScan=Now;
    }
}
}
