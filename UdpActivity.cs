using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace Three {
// Windows x64, Microsoft-Windows-Kernel-Network. Run only during a short lease
// from the visible program picker in the existing TUN worker. No ETL files,
// payloads or destination log. Only outbound UDP send events count.
internal sealed class UdpActivity:IDisposable {
    const uint RealTime=0x100,EventRecord=0x10000000,SharedBuffers=0x10000000,TracedGuid=0x20000;
    static readonly Guid Provider=new Guid("7DD42A49-5329-4832-8DFD-43D979153A88");
    const int PropertiesSize=120,Space=PropertiesSize+1024;
    const ulong Invalid=ulong.MaxValue;
    readonly Dictionary<int,long> pending=new Dictionary<int,long>();
    readonly byte[] address=new byte[16];
    readonly string name="333-UDP-"+Guid.NewGuid().ToString("N");
    readonly Receive receive;
    IntPtr properties,loggerName;
    ulong controller,consumer=Invalid;
    Thread thread;
    volatile bool stopped;

    // EVENT_TRACE_LOGFILEW, EVENT_RECORD and EVENT_TRACE_PROPERTIES from the
    // x64 Windows SDK. Omitted output fields are reserved at their native size.
    [StructLayout(LayoutKind.Explicit,Size=448)]
    struct Logfile {
        [FieldOffset(8)]public IntPtr LoggerName;
        [FieldOffset(28)]public uint Mode;
        [FieldOffset(424)]public IntPtr Callback;
    }
    [StructLayout(LayoutKind.Explicit,Size=112)]
    struct Record {
        [FieldOffset(16)]public long Time;
        [FieldOffset(24)]public Guid Source;
        [FieldOffset(40)]public ushort Id;
        [FieldOffset(42)]public byte Version;
        [FieldOffset(86)]public ushort Length;
        [FieldOffset(96)]public IntPtr Data;
    }
    [StructLayout(LayoutKind.Explicit,Size=PropertiesSize)]
    struct Properties {
        [FieldOffset(0)]public uint Size;
        [FieldOffset(24)]public Guid SessionId;
        [FieldOffset(40)]public uint Clock;
        [FieldOffset(44)]public uint Flags;
        [FieldOffset(48)]public uint BufferKB;
        [FieldOffset(52)]public uint Min;
        [FieldOffset(56)]public uint Max;
        [FieldOffset(64)]public uint Mode;
        [FieldOffset(68)]public uint FlushSeconds;
        [FieldOffset(116)]public uint NameOffset;
    }
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    delegate void Receive(ref Record e);
    [StructLayout(LayoutKind.Sequential)]
    struct EnableOptions {
        public uint Version,Property,Flags;
        public Guid SourceId;
        public IntPtr Filter;
        public uint Count;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct FilterDescriptor {
        public IntPtr Address;
        public uint Size,Type;
    }
    [DllImport("advapi32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    static extern uint StartTraceW(out ulong handle,string name,IntPtr props);
    [DllImport("advapi32.dll",ExactSpelling=true)]
    static extern uint EnableTraceEx2(ulong handle,ref Guid provider,uint action,byte level,ulong any,ulong all,uint timeout,ref EnableOptions parameters);
    [DllImport("advapi32.dll",ExactSpelling=true)]
    static extern ulong OpenTraceW(ref Logfile file);
    [DllImport("advapi32.dll",ExactSpelling=true)]
    static extern uint ProcessTrace(ref ulong consumer,uint count,IntPtr from,IntPtr to);
    [DllImport("advapi32.dll",ExactSpelling=true)]
    static extern uint CloseTrace(ulong consumer);
    [DllImport("advapi32.dll",ExactSpelling=true)]
    static extern uint ControlTraceW(ulong handle,IntPtr name,IntPtr props,uint action);

    internal UdpActivity(){receive=OnEvent;}
    bool EnableSends(){
        // EVENT_FILTER_EVENT_ID: include only IPv4 and IPv6 UDP sends.
        byte[] events={1,0,2,0,42,0,58,0};
        var pinned=GCHandle.Alloc(events,GCHandleType.Pinned);
        IntPtr filter=IntPtr.Zero;
        try{
            var descriptor=new FilterDescriptor{Address=pinned.AddrOfPinnedObject(),Size=(uint)events.Length,Type=0x80000200};
            filter=Marshal.AllocHGlobal(Marshal.SizeOf(typeof(FilterDescriptor)));
            Marshal.StructureToPtr(descriptor,filter,false);
            var options=new EnableOptions{Version=2,Filter=filter,Count=1};
            var provider=Provider;
            return EnableTraceEx2(controller,ref provider,1,4,0x30,0,2000,ref options)==0;
        }finally{
            if(filter!=IntPtr.Zero)Marshal.FreeHGlobal(filter);
            pinned.Free();
        }
    }
    internal bool Start(){
        if(IntPtr.Size!=8||properties!=IntPtr.Zero||stopped)return false;
        bool ok=false;
        try{
            properties=Marshal.AllocHGlobal(Space);
            Marshal.Copy(new byte[Space],0,properties,Space);
            Marshal.StructureToPtr(new Properties{Size=Space,SessionId=Guid.NewGuid(),Clock=2,
                Flags=TracedGuid,BufferKB=32,Min=4,Max=32,Mode=RealTime|SharedBuffers,
                FlushSeconds=1,NameOffset=PropertiesSize},properties,false);
            ulong created;
            if(StartTraceW(out created,name,properties)!=0)return false;
            controller=created;
            loggerName=Marshal.StringToHGlobalUni(name);
            var options=new Logfile{LoggerName=loggerName,Mode=RealTime|EventRecord,Callback=Marshal.GetFunctionPointerForDelegate(receive)};
            consumer=OpenTraceW(ref options);
            if(consumer==Invalid)return false;
            if(!EnableSends())return false;
            thread=new Thread(Consume){IsBackground=true,Name="333 UDP"};
            thread.Start();
            ok=true;return true;
        }catch(SystemException){return false;}
        finally{if(!ok)Dispose();}
    }
    void Consume(){
        ulong handle=consumer;
        try{if(!stopped)ProcessTrace(ref handle,1,IntPtr.Zero,IntPtr.Zero);}
        catch(SystemException){}
        finally{GC.KeepAlive(receive);}
    }
    void OnEvent(ref Record e){
        if(stopped||e.Source!=Provider||e.Version!=0)return;
        try{Accept(e.Id,e.Length,e.Data,e.Time);}
        catch(SystemException){} // Exceptions must never cross the callback.
    }
    internal void Accept(int id,int length,IntPtr data,long time){
        bool v6=id==58;
        if(stopped||(!v6&&id!=42)||length<(v6?52:28)||data==IntPtr.Zero||time<=0)return;
        int pid=Marshal.ReadInt32(data);
        if(pid<=4||Marshal.ReadInt32(data,4)<=0)return;
        Marshal.Copy(IntPtr.Add(data,8),address,0,v6?16:4);
        if(!ConnectionTable.Internet(address,0,v6))return;
        lock(pending){
            long prev;
            if(pending.TryGetValue(pid,out prev)){if(time>prev)pending[pid]=time;}
            else if(pending.Count<512)pending[pid]=time;
        }
    }
    internal Dictionary<int,long> Take(){
        lock(pending){
            if(pending.Count==0)return null;
            var copy=new Dictionary<int,long>(pending);pending.Clear();return copy;
        }
    }
    public void Dispose(){
        if(stopped)return;
        stopped=true;
        if(controller!=0){
            ControlTraceW(controller,IntPtr.Zero,properties,1);
            controller=0;
        }
        if(consumer!=Invalid){CloseTrace(consumer);consumer=Invalid;}
        if(thread!=null&&thread.IsAlive)thread.Join(1500);
        if(loggerName!=IntPtr.Zero){Marshal.FreeHGlobal(loggerName);loggerName=IntPtr.Zero;}
        if(properties!=IntPtr.Zero){Marshal.FreeHGlobal(properties);properties=IntPtr.Zero;}
        GC.KeepAlive(receive);
    }
}
}
