using System;
using System.Net;
using System.Net.Sockets;
using System.Diagnostics;
using System.Threading;
using System.Linq;
using System.Text;
using System.IO;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;

namespace Three {
partial class Tests {
    static Socket Receiver(bool udp,int port=0){
        var socket=new Socket(AddressFamily.InterNetwork,udp?SocketType.Dgram:SocketType.Stream,
            udp?ProtocolType.Udp:ProtocolType.Tcp);
        try{
            socket.ExclusiveAddressUse=true;
            socket.Bind(new IPEndPoint(IPAddress.Loopback,port));
            if(!udp)socket.Listen(4);
            return socket;
        }catch{socket.Dispose();throw;}
    }
    static int Number(Socket socket){return ((IPEndPoint)socket.LocalEndPoint).Port;}
    static int DualPort(){
        // The test's dokodemo door explicitly listens on both protocols.
        // Checking a free TCP port alone is insufficient on a busy Windows host.
        for(int i=0;i<50;i++){
            using(var tcp=Receiver(false)){
                int port=Number(tcp);
                try{using(var udp=Receiver(true,port))return port;}
                catch(SocketException ex){
                    if(ex.SocketErrorCode!=SocketError.AddressAlreadyInUse&&ex.SocketErrorCode!=SocketError.AccessDenied)throw;
                }
            }
        }
        throw new Exception("Could not reserve a free TCP + UDP test port.");
    }
    static bool Reaches(bool selected,bool udp,bool all){
        var mode=new Policy{All=all};
        using(var me=Process.GetCurrentProcess())mode.Apps.Add(selected?me.ProcessName:"DeliberatelyOther");
        using(var left=Receiver(udp))
        using(var right=Receiver(udp)){
            int port=DualPort();
            var conf=Profile.Json().Serialize(Config.Obj(
              "log",Config.Obj("loglevel","warning","access","none"),
              "inbounds",new[]{Config.Obj("listen","127.0.0.1","port",port,"tag","vpn","protocol","dokodemo-door","settings",Config.Obj("address","127.0.0.1","port",Number(left),"network","tcp,udp"))},
              "outbounds",new[]{
                Config.Obj("tag","direct","protocol","freedom","settings",Config.Obj()),
                Config.Obj("tag","vless","protocol","freedom","settings",Config.Obj("redirect","127.0.0.1:"+Number(right)))
              },"routing",mode.Routes()));
            using(var child=new Core(conf,port,false))
            using(var sender=new Socket(AddressFamily.InterNetwork,udp?SocketType.Dgram:SocketType.Stream,udp?ProtocolType.Udp:ProtocolType.Tcp)){
                sender.Connect(IPAddress.Loopback,port);
                byte[] data=Encoding.ASCII.GetBytes("route probe");
                sender.Send(data);
                var ready=new List<Socket>{left,right};
                Socket.Select(ready,null,null,4000000);
                if(ready.Count!=1)throw new Exception("Route test has no unique receiver.");
                var dest=ready[0];
                var inbound=udp?dest:dest.Accept();
                try{
                    inbound.ReceiveTimeout=2000;
                    var got=new byte[data.Length];
                    int total=0;
                    do{
                        int n=inbound.Receive(got,total,got.Length-total,SocketFlags.None);
                        if(n==0)break;
                        total+=n;
                    }while(!udp&&total<got.Length);
                    if(total!=data.Length||!data.SequenceEqual(got))throw new Exception("Wrong route payload.");
                }finally{if(!udp)inbound.Dispose();}
                return dest==right;
            }
        }
    }
    // Exercise the exact routing table in the bundled Xray. Replace the adapter
    // and outbound transports with loopback endpoints, never changing Windows DNS.
    static string Destination(bool all,bool selected,bool udp,string inbound,string address,int target){
        var mode=new Policy{All=all};
        using(var me=Process.GetCurrentProcess())mode.Apps.Add(selected?me.ProcessName:"OtherProcess");
        using(var direct=Receiver(udp))
        using(var server=Receiver(udp))
        using(var dns=Receiver(udp)){
            int port=DualPort();
            Func<string,Socket,D> redirect=(tag,socket)=>Config.Obj("tag",tag,"protocol","freedom",
                "settings",Config.Obj("redirect","127.0.0.1:"+Number(socket)));
            var conf=Profile.Json().Serialize(Config.Obj(
                "log",Config.Obj("loglevel","warning","access","none"),
                "inbounds",new[]{Config.Obj("listen","127.0.0.1","port",port,"tag",inbound,"protocol","dokodemo-door",
                    "settings",Config.Obj("address",address,"port",target,"network","tcp,udp"))},
                "outbounds",new[]{redirect("direct",direct),redirect("vless",server),redirect("dns",dns)},
                "routing",mode.Routes(true)));
            using(var child=new Core(conf,port,false))
            using(var sender=new Socket(AddressFamily.InterNetwork,udp?SocketType.Dgram:SocketType.Stream,udp?ProtocolType.Udp:ProtocolType.Tcp)){
                sender.Connect(IPAddress.Loopback,port);
                sender.Send(Encoding.ASCII.GetBytes("routing test"));
                var ready=new List<Socket>{direct,server,dns};
                Socket.Select(ready,null,null,3000000);
                if(ready.Count!=1)throw new Exception("DNS rule had no unique receiver");
                return ready[0]==server?"vless":ready[0]==dns?"dns":"direct";
            }
        }
    }
    static void CheckDnsTransport(Node n,bool doh){
        // All destinations, even on a routing failure, are loopback only.
        // Only the mock VPN output can reach the listening test endpoint.
        int port=DualPort();
        var mode=new Policy();mode.Apps.Add("OtherProcess");
        var cfg=(D)Profile.Json().DeserializeObject(Config.Make(n,port,true,1400,"192.0.2.1",mode));
        var dns=((object[])cfg["outbounds"]).Cast<D>().Single(o=>(string)o["tag"]=="dns");
        ((D)cfg["dns"])["servers"]=new[]{"https://127.0.0.1:1/dns-query"};
        var resolverRule=((object[])((D)cfg["routing"])["rules"]).Cast<D>().Single(r=>(string)r["outboundTag"]=="dns");
        resolverRule["ip"]=new[]{"127.0.0.1"};
        cfg["inbounds"]=new[]{Config.Obj("listen","127.0.0.1","port",port,"tag","vpn","protocol","dokodemo-door",
            "settings",Config.Obj("address","127.0.0.1","port",53,"network","tcp,udp"))};
        using(var target=Receiver(!doh)){
            cfg["outbounds"]=new[]{Config.Obj("protocol","blackhole","tag","direct"),
                Config.Obj("protocol","freedom","tag","vless","settings",
                    Config.Obj("redirect","127.0.0.1:"+Number(target))),dns};
            using(var core=new Core(Profile.Json().Serialize(cfg),port,false))
            using(var client=new UdpClient("127.0.0.1",port)){
                byte[] payload={12,34,1,0,0,1,0,0,0,0,0,0,3,119,119,119,7,101,120,97,109,112,108,101,3,99,111,109,0,0,1,0,1};
                if(!doh)payload[payload.Length-3]=65;
                client.Send(payload,payload.Length);
                if(!target.Poll(4000000,SelectMode.SelectRead))throw new Exception("No DNS transport through mock VPN, DoH="+doh);
                if(doh){
                    using(var tcp=target.Accept()){
                        tcp.ReceiveTimeout=2500;
                        var first=new byte[1];
                        Check(tcp.Receive(first)==1&&first[0]==22,"A lookup starts TLS to DoH via mock VPN, never plaintext");
                    }
                }else{
                    var data=new byte[512];int length=target.Receive(data);
                    Check(data.Take(length).SequenceEqual(payload),"HTTPS record query reaches mock VPN intact");
                }
            }
        }
    }
    static void CheckDns(Node n){
        CheckDnsTransport(n,true);
        CheckDnsTransport(n,false);
        foreach(bool udp in new[]{true,false}){
            string proto=udp?"UDP":"TCP";
            Check(Destination(false,false,udp,"vpn","1.1.1.1",53)=="dns",proto+" shared resolver reaches DNS without a selected process");
            Check(Destination(false,true,udp,"vpn","1.0.0.1",53)=="dns",proto+" secondary resolver wins over app routing");
            Check(Destination(true,false,udp,"vpn","1.1.1.1",53)=="dns",proto+" all apps use same DNS path");
            Check(Destination(false,false,udp,"vpn","1.1.1.1",443)=="direct",proto+" resolver address at another port stays direct");
            Check(Destination(false,false,udp,"vpn","192.168.1.1",53)=="direct",proto+" custom LAN DNS stays on original app route");
        }
        Check(Destination(false,false,false,"resolver","1.1.1.1",443)=="vless","DoH transport uses VPN even in split mode");
        Check(Destination(false,false,false,"local","1.1.1.1",53)=="vless","private health checks keep their own route");
        foreach(bool all in new[]{false,true}){
            var mode=new Policy{All=all};mode.Apps.Add("chrome");
            string conf=Config.Make(n,Core.FreePort(),true,1400,"192.0.2.1",mode);
            var cfg=(D)Profile.Json().DeserializeObject(conf);
            var settings=(D)cfg["dns"];
            var outbound=((object[])cfg["outbounds"]).Cast<D>().Single(o=>(string)o["tag"]=="dns");
            var sockopt=(D)((D)outbound["streamSettings"])["sockopt"];
            var rules=((object[])((D)outbound["settings"])["rules"]).Cast<D>().ToArray();
            Check((string)settings["tag"]=="resolver"&&((object[])settings["servers"]).Cast<string>()
                .SequenceEqual(new[]{"https://1.1.1.1/dns-query","https://1.0.0.1/dns-query"})&&
                (string)sockopt["dialerProxy"]=="vless"&&(string)rules[0]["qType"]=="1,28"&&
                (string)rules[0]["action"]=="hijack"&&(string)rules[1]["action"]=="direct",
                (all?"all":"split")+" DoH with numeric bootstrap and forwarding for HTTPS/SVCB");
        }
        Check(!Config.Make(n,Core.FreePort(),false,1400).Contains("dns-query"),"standalone latency probe leaves system resolver alone");
    }
    static void CheckRoutes(Node n){
        CheckDns(n);
        foreach(var udp in new[]{false,true}){
            string proto=udp?"UDP":"TCP";
            Check(Reaches(true,udp,false),proto+" selected process uses VPN outbound");
            Check(!Reaches(false,udp,false),proto+" unselected process takes direct outbound");
            Check(Reaches(false,udp,true),proto+" all apps uses VPN outbound");
        }
        var mode=new Policy();mode.Toggle("Discord");mode.Toggle("msedge");
        var port=Core.FreePort();
        using(var verify=new Core(Config.Make(n,port,true,1400,null,mode),port,true,true)){}
        Check(mode.Selected("discord")&&mode.Matches().Contains("Discord"),"real Xray split TUN config and case handling");
        Check(!Policy.Valid("../example")&&!Policy.Valid("")&&!Policy.Valid("xray")&&Policy.Name(@"C:\Test\DiscOrd.exe")=="DiscOrd","validate app names");
        mode.Toggle("DISCORD");mode.Toggle("msedge");
        bool empty=false;try{mode.Routes();}catch(Problem){empty=true;}
        Check(empty,"empty split list cannot start full VPN");
    }
}
}
