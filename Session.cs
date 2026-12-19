using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Security.AccessControl;
using System.Threading;
using System.Threading.Tasks;

namespace Three {
static class Shutdown {
 [DllImport("kernel32.dll")]static extern bool AttachConsole(uint processId);
 [DllImport("kernel32.dll")]static extern bool FreeConsole();
 [DllImport("kernel32.dll")]static extern uint GetConsoleProcessList([Out]uint[] list,uint size);
 [DllImport("kernel32.dll")]static extern bool SetConsoleCtrlHandler(IntPtr routine,bool add);
 [DllImport("kernel32.dll")]static extern bool GenerateConsoleCtrlEvent(uint type,uint group);
 public static void Interrupt(Process child){
    if(!AttachConsole((uint)child.Id))return;
    try{
        var ids=new uint[8];uint count=GetConsoleProcessList(ids,8);
        // Send the normal Ctrl+C exit signal only inside our dedicated Xray console.
        if(count==2&&ids.Contains((uint)child.Id)&&ids.Contains((uint)Process.GetCurrentProcess().Id)){
            SetConsoleCtrlHandler(IntPtr.Zero,true);
            if(GenerateConsoleCtrlEvent(0,0))child.WaitForExit(4500);
        }
    }finally{FreeConsole();}
 }
}
internal interface IConnection:IDisposable {
    string Password {get;}
    int Port {get;}
    bool Running {get;}
}
internal sealed class Session:IConnection {
 public string Password {get;private set;}
 public int Port {get;private set;}
 Process worker;
 NamedPipeServerStream pipe;
 public bool Running {get{try{return worker!=null&&!worker.HasExited&&pipe!=null&&pipe.IsConnected;}catch{return false;}}}
 public Session(Node node,bool tun,int mtu,Policy policy=null){
    Password=Guid.NewGuid().ToString("N");
    var mode=(policy??new Policy{All=true}).Copy();
    mode.Validate(true);
    if(tun&&Core.OtherTunnel())throw new Problem("Отключи другой VPN перед запуском TUN.");
    Port=Core.FreePort();
    var key=Guid.NewGuid().ToString("N");
    var sec=new PipeSecurity();
    sec.SetAccessRuleProtection(true,false);
    sec.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User,PipeAccessRights.FullControl,AccessControlType.Allow));
    pipe=new NamedPipeServerStream("VPN333-"+key,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096,sec);
    try{
        var info=new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,(tun?"--tun ":"--proxy ")+key){
            UseShellExecute=true,WorkingDirectory=Core.Base,WindowStyle=ProcessWindowStyle.Hidden};
        if(tun)info.Verb="runas";
        worker=Process.Start(info);
        var connected=pipe.WaitForConnectionAsync();
        var timer=Stopwatch.StartNew();
        while(!connected.Wait(150)){
            if(worker==null||worker.HasExited){
                if(tun&&worker!=null&&worker.ExitCode==5)throw new Problem("Подтверди запуск VPN в той же учётной записи Windows.");
                throw new Problem("Модуль завершился до запуска. Проверь доступ к 333.exe.");
            }
            if(timer.ElapsedMilliseconds>=12000)throw new Problem("Нет ответа от модуля подключения.");
        }
        using(var w=new BinaryWriter(pipe,System.Text.Encoding.UTF8,true)){
            w.Write(Port);w.Write(mtu);
            var protectedNode=Profile.Protect(Profile.Json().Serialize(new StartRequest{Server=node,Mode=mode,Password=Password}));
            w.Write(protectedNode.Length);w.Write(protectedNode);w.Flush();
        }
        var buf=new byte[1];var ready=pipe.ReadAsync(buf,0,1);
        if(!ready.Wait(25000)||ready.Result!=1)throw new Problem("Модуль подключения не ответил.");
        if(buf[0]!=1)Journal.Write("Модуль подключения · код "+buf[0]);
        if(buf[0]==2)throw new Problem("Отключи другой VPN перед запуском TUN.");
        if(buf[0]==3)throw new Problem("Не удалось определить адрес сервера.");
        if(buf[0]==4)throw new Problem("Нет свободной подсети для VPN. Проверь сетевые адаптеры.");
        if(buf[0]==5)throw new Problem("Не удалось прочитать параметры сетевых адаптеров.");
        if(buf[0]==6)throw new Problem("Туннель не запустился. Проверь права Windows и другие VPN.");
        if(buf[0]!=1)throw new Problem("Ошибка запуска Xray. Проверь сервер и доступ к сети.");
        Observe(pipe);
    }catch{Dispose();throw;}
 }
 const byte RequestUdp=240,EndUdp=241,UdpSample=242;
 readonly Dictionary<int,long> udp=new Dictionary<int,long>();
 volatile bool watchingUdp;
 async void UdpControl(byte command){
    var channel=pipe;
    if(channel==null)return;
    try{await channel.WriteAsync(new[]{command},0,1).ConfigureAwait(false);}
    catch(IOException){}catch(InvalidOperationException){}catch(OperationCanceledException){}
 }
 internal IDictionary<int,long> ActiveUdp(){
    watchingUdp=true;UdpControl(RequestUdp);
    lock(udp){
        long min=DateTime.UtcNow.AddSeconds(-5).ToFileTimeUtc();
        foreach(int key in udp.Where(p=>p.Value<min).Select(p=>p.Key).ToArray())udp.Remove(key);
        return new Dictionary<int,long>(udp);
    }
 }
 internal void EndWatch(){
    if(!watchingUdp)return;
    watchingUdp=false;UdpControl(EndUdp);
    lock(udp)udp.Clear();
 }
 async void Observe(NamedPipeServerStream channel){
    var buf=new byte[1];
    var body=new byte[12];
    try{
        while(await channel.ReadAsync(buf,0,1).ConfigureAwait(false)==1){
            if(buf[0]==UdpSample){
                int pos=0;
                while(pos<body.Length){
                    int n=await channel.ReadAsync(body,pos,body.Length-pos).ConfigureAwait(false);
                    if(n==0)return;
                    pos+=n;
                }
                int pid=BitConverter.ToInt32(body,0);long time=BitConverter.ToInt64(body,4);
                lock(udp)if(watchingUdp&&pid>4&&time<=DateTime.UtcNow.ToFileTimeUtc()&&udp.Count<1024)udp[pid]=time;
                continue;
            }
            Fault f=(Fault)buf[0];
            if(f!=Fault.None&&Enum.IsDefined(typeof(Fault),f))Journal.Write("Xray · "+Journal.Describe(f));
        }
    }catch(IOException){}catch(InvalidOperationException){}catch(OperationCanceledException){}
 }
 public void Dispose(){
    if(pipe!=null){try{pipe.Dispose();}catch{}pipe=null;}
    if(worker!=null){try{worker.WaitForExit(8500);}catch{}worker.Dispose();worker=null;}
 }
 static void WatchCore(NamedPipeClientStream pipe,Core child,bool tun){
    int desktop;
    using(var self=Process.GetCurrentProcess())desktop=self.SessionId;
    var command=new byte[1];var next=pipe.ReadAsync(command,0,1);
    var timer=Stopwatch.StartNew();
    long lease=0,deliver=0,retry=0;
    UdpActivity watch=null;
    Fault sent=Fault.None;
    try{
        while(child.Running){
            long now=timer.ElapsedMilliseconds;
            if(next.IsCompleted){
                if(next.Status!=TaskStatus.RanToCompletion||next.Result==0)break;
                if(tun&&command[0]==RequestUdp){
                    lease=now+5000;
                    if(watch==null&&now>=retry){
                        watch=new UdpActivity();
                        if(!watch.Start()){watch.Dispose();watch=null;retry=now+60000;}
                    }
                }else lease=0;
                next=pipe.ReadAsync(command,0,1);
            }
            if(watch!=null&&now>=lease){watch.Dispose();watch=null;}
            if(watch!=null&&now>=deliver){
                deliver=now+500;
                var batch=watch.Take();
                if(batch!=null)using(var w=new BinaryWriter(pipe,System.Text.Encoding.UTF8,true)){
                    foreach(var pair in batch){
                        int session;
                        if(!Catalog.ProcessIdToSessionId(pair.Key,out session)||session!=desktop)continue;
                        w.Write(UdpSample);w.Write(pair.Key);w.Write(pair.Value);
                    }
                }
            }
            var error=child.LastFault;
            if(error!=Fault.None&&error!=sent){pipe.WriteByte((byte)error);sent=error;}
            Thread.Sleep(100);
        }
    }finally{if(watch!=null)watch.Dispose();}
 }
 public static int Serve(string key,bool tun){
    Guid id;if(!Guid.TryParseExact(key,"N",out id))return 1;
    using(var pipe=new NamedPipeClientStream(".","VPN333-"+key,PipeDirection.InOut,PipeOptions.Asynchronous,TokenImpersonationLevel.Identification)){
        try{
            try{pipe.Connect(8000);}
            catch(UnauthorizedAccessException){return 5;}
            int port,mtu;StartRequest req;
            using(var reader=new BinaryReader(pipe,System.Text.Encoding.UTF8,true)){
                port=reader.ReadInt32();mtu=reader.ReadInt32();
                int count=reader.ReadInt32();
                if(count<1||count>65536)throw new Exception();
                req=Profile.Json().Deserialize<StartRequest>(Profile.Unprotect(reader.ReadBytes(count)));
            }
            var n=req.Server;
            if(!n.Check())throw new Exception();
            req.Mode.Validate(true);
            string resolved=null;
            string[] gateway=null;
            if(tun){
                if(Core.OtherTunnel()){pipe.WriteByte(2);return 1;}
                try{gateway=TunnelNetworks.ForCurrentMachine();}
                catch(Problem){pipe.WriteByte(4);return 1;}
                catch(SystemException){pipe.WriteByte(5);return 1;}
                try{
                    var lookup=Dns.GetHostAddressesAsync(n.Host);
                    if(!lookup.Wait(6000))throw new Exception();
                    var ip=lookup.Result.Where(a=>Node.ValidHost(a.ToString())).OrderBy(a=>a.AddressFamily==AddressFamily.InterNetwork?0:1).First();
                    resolved=ip.ToString();
                }catch{pipe.WriteByte(3);return 1;}
            }
            using(var child=new Core(Config.Make(n,port,tun,mtu,resolved,req.Mode,req.Password,gateway),port,tun)){
                pipe.WriteByte(1);pipe.Flush();
                WatchCore(pipe,child,tun);
            }
            return 0;
        }catch(Problem){try{pipe.WriteByte((byte)(tun?6:0));}catch{}return 2;}
        catch{try{pipe.WriteByte(0);}catch{}return 2;}
    }
 }
}
}
