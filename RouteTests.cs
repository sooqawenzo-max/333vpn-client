using System;
using System.Net;
using System.Net.Sockets;
using System.Diagnostics;
using System.Threading;
using System.Linq;
using System.Text;
using System.IO;
using System.Collections.Generic;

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
    static void CheckRoutes(Node n){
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
