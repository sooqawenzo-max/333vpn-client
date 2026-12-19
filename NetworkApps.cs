using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Three {
internal sealed class Activity {
    internal int Tcp;
    internal bool Udp;
    internal string Label {get{return Tcp>0?(Udp?"TCP + UDP":"TCP ×"+Tcp):Udp?"UDP":"—";}}
}

// Everything returned to the UI is keyed by the same EXE stem used for routing.
// Neither addresses nor process paths are kept in the catalog or in the journal.
internal sealed class Catalog {
    internal readonly Dictionary<string,Activity> Online=
        new Dictionary<string,Activity>(StringComparer.OrdinalIgnoreCase);
    internal bool Unavailable;
    static readonly HashSet<string> Shell=new HashSet<string>(new[]{
        "explorer","ApplicationFrameHost","SystemSettings","ShellExperienceHost","StartMenuExperienceHost",
        "SearchHost","SearchApp","RuntimeBroker","TextInputHost","backgroundTaskHost","LockApp",
        "WindowsInternal.ComposableShell.Experiences.TextInput.InputApp","Widgets","WidgetService",
        "taskhostw","dllhost","SearchIndexer","SearchProtocolHost","SystemSettingsBroker"
    },StringComparer.OrdinalIgnoreCase);
    internal void Add(string name,int tcp,bool udp){
        // Ignore shell infrastructure only in discovery. Existing rules remain editable.
        if(!Policy.Valid(name)||Shell.Contains(name)||(tcp<=0&&!udp))return;
        Activity item;
        if(!Online.TryGetValue(name,out item))Online.Add(name,item=new Activity());
        item.Tcp+=Math.Max(0,tcp);item.Udp|=udp;
    }
    internal List<string> Names(Policy mode){
        return Online.Keys.OrderByDescending(mode.Selected).ThenBy(n=>n,StringComparer.CurrentCultureIgnoreCase).ToList();
    }
    [DllImport("kernel32.dll",ExactSpelling=true)]
    static extern SafeProcessHandle OpenProcess(uint access,bool inherit,int pid);
    [DllImport("kernel32.dll",ExactSpelling=true)]
    internal static extern bool ProcessIdToSessionId(int pid,out int sessionId);
    [DllImport("kernel32.dll",ExactSpelling=true)]
    static extern bool GetProcessTimes(SafeProcessHandle handle,out long started,out long exited,out long kernel,out long user);
    [DllImport("kernel32.dll",ExactSpelling=true)]
    static extern bool GetExitCodeProcess(SafeProcessHandle handle,out uint code);
    [DllImport("kernel32.dll",ExactSpelling=true,CharSet=CharSet.Unicode)]
    static extern bool QueryFullProcessImageNameW(SafeProcessHandle handle,uint flags,StringBuilder path,ref int size);

    internal static Catalog Running(IDictionary<int,long> udp){
        var result=new Catalog();
        long before=DateTime.UtcNow.ToFileTimeUtc();
        var counts=ConnectionTable.Snapshot(out result.Unavailable);
        int session,self;
        using(var current=Process.GetCurrentProcess()){session=current.SessionId;self=current.Id;}
        var path=new StringBuilder(32768);
        foreach(int pid in counts.Keys.Union(udp.Keys)){
            int desktop;
            if(pid<=4||pid==self||!ProcessIdToSessionId(pid,out desktop)||desktop!=session)continue;
            // PROCESS_QUERY_LIMITED_INFORMATION works for elevated clients too.
            using(var handle=OpenProcess(0x1000,false,pid)){
                long created,ended,kernel,user,last;uint code;
                if(handle.IsInvalid||!GetProcessTimes(handle,out created,out ended,out kernel,out user)||
                   created>before||!GetExitCodeProcess(handle,out code)||code!=259)continue;
                int tcp,length=path.Capacity;
                path.Clear();
                if(!QueryFullProcessImageNameW(handle,0,path,ref length))continue;
                string name=Policy.Name(path.ToString());
                counts.TryGetValue(pid,out tcp);
                bool sent=udp.TryGetValue(pid,out last)&&last>=created&&last<=before&&before-last<=5*TimeSpan.TicksPerSecond;
                result.Add(name,tcp,sent);
            }
        }
        return result;
    }
}

internal static class ConnectionTable {
    const int V4=2,V6=23,OwnerConnections=4,Established=5;
    const int BufferTooSmall=122,NotSupported=50;
    [DllImport("iphlpapi.dll",ExactSpelling=true)]
    static extern int GetExtendedTcpTable([Out]byte[] table,ref int size,bool sorted,int family,int tableClass,int reserved);

    internal static bool Internet(byte[] b,int i,bool v6){
        if(v6){
            int j=0;
            while(j<10&&b[i+j]==0)j++;
            if(j==10&&b[i+10]==255&&b[i+11]==255)return Internet(b,i+12,false);
            if(b[i]==0&&b[i+1]==0x64&&b[i+2]==0xff&&b[i+3]==0x9b){
                for(int k=4;k<12;k++)if(b[i+k]!=0)return false;
                return Internet(b,i+12,false);
            }
            // Global unicast only. This also excludes unspecified, ULA, loopback,
            // multicast and link-local peers.
            return (b[i]&0xe0)==0x20;
        }
        int a=b[i],s=b[i+1];
        return a!=0&&a!=10&&a!=127&&a<224&&!(a==169&&s==254)&&
            !(a==100&&s>=64&&s<=127)&&!(a==172&&s>=16&&s<=31)&&!(a==192&&s==168);
    }

    // MIB_TCPROW_OWNER_PID is 24 bytes, MIB_TCP6ROW_OWNER_PID is 56.
    // Addresses are byte strings in network order, other fields are DWORDs.
    internal static bool Parse(byte[] table,int size,bool v6,Dictionary<int,int> counts){
        if(table==null||size<4||size>table.Length)return false;
        int stride=v6?56:24,n=BitConverter.ToInt32(table,0);
        if(n<0||n>(size-4)/stride)return false;
        for(int i=4;i<4+n*stride;i+=stride){
            if(BitConverter.ToInt32(table,i+(v6?48:0))!=Established)continue;
            int remote=i+(v6?24:12);
            if(!Internet(table,remote,v6))continue;
            int local=i+(v6?0:4),len=v6?16:4,j=0;
            while(j<len&&table[remote+j]==table[local+j])j++;
            if(j==len)continue;
            int pid=BitConverter.ToInt32(table,i+stride-4),old;
            if(pid<=0)continue;
            counts.TryGetValue(pid,out old);
            counts[pid]=old+1;
        }
        return true;
    }
    static bool Read(int family,Dictionary<int,int> counts){
        int size=16384;
        for(int attempt=0;attempt<5&&size>0&&size<=32*1024*1024;attempt++){
            byte[] bytes=new byte[size];
            int code=GetExtendedTcpTable(bytes,ref size,false,family,OwnerConnections,0);
            if(code==0)return Parse(bytes,size,family==V6,counts);
            if(code==NotSupported&&family==V6)return true;
            if(code!=BufferTooSmall)return false;
            size+=4096;
        }
        return false;
    }
    internal static Dictionary<int,int> Snapshot(out bool unavailable){
        var counts=new Dictionary<int,int>();
        bool v4=Read(V4,counts),v6=Read(V6,counts);
        unavailable=!v4||!v6;
        return counts;
    }
}
}
