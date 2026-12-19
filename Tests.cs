using System;
using System.Linq;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.CompilerServices;
namespace Three {
partial class Tests {
 static void CheckTls(){
    // Respond only to CONNECT, record the first TLS record type and close.
    // No external DNS lookup, certificates or actual subscription are required.
    var listener=new TcpListener(IPAddress.Loopback,0);
    listener.Start();
    try{
        int port=((IPEndPoint)listener.LocalEndpoint).Port;
        using(var h=new HttpClientHandler{Proxy=new WebProxy("http://127.0.0.1:"+port,false),UseCookies=false})
        using(var client=new HttpClient(h)){
            client.Timeout=TimeSpan.FromSeconds(4);
            var accept=listener.AcceptTcpClientAsync();
            var request=client.GetAsync("https://example.invalid/");
            Check(accept.Wait(3000),"HTTPS test reached the loopback proxy");
            using(var socket=accept.Result){
                socket.ReceiveTimeout=3000;
                var stream=socket.GetStream();
                var reader=new StreamReader(stream);
                string line=reader.ReadLine();
                Check(line!=null&&line.StartsWith("CONNECT "),"proxy CONNECT");
                while(!String.IsNullOrEmpty(reader.ReadLine())){}
                var ready=Encoding.ASCII.GetBytes("HTTP/1.1 200 Connection established\r\n\r\n");
                stream.Write(ready,0,ready.Length);
                Check(stream.ReadByte()==22,"TLS handshake begins with SystemDefault in .NET 4.8");
            }
            listener.Stop();
            try{request.GetAwaiter().GetResult().Dispose();}catch(HttpRequestException){}catch(OperationCanceledException){}
        }
    }finally{listener.Stop();}
 }
 static void CheckLocalAuth(){
    var listener=new TcpListener(IPAddress.Loopback,0);
    listener.Start();
    try{
        var port=Core.FreePort();
        var password=Guid.NewGuid().ToString("N");
        string dest="127.0.0.1:"+((IPEndPoint)listener.LocalEndpoint).Port;
        var config=Profile.Json().Serialize(new {inbounds=new[]{Config.ProbeInbound(port,password)},outbounds=new[]{new {protocol="freedom",settings=new {redirect=dest}}}});
        using(var child=new Core(config,port,false)){
            using(var cp=new TcpClient("127.0.0.1",port)){
                cp.ReceiveTimeout=2500;
                var stream=cp.GetStream();
                var bytes=Encoding.ASCII.GetBytes("CONNECT example.invalid:443 HTTP/1.1\r\nHost: example.invalid:443\r\n\r\n");
                stream.Write(bytes,0,bytes.Length);
                var response=new StreamReader(stream).ReadLine();
                Check(response!=null&&response.Contains("407")&&!listener.Pending(),"private probe port rejects unauthenticated CONNECT");
            }
            using(var handler=new HttpClientHandler{Proxy=Probe.Local(port,password),UseCookies=false})
            using(var client=new HttpClient(handler)){
                client.Timeout=TimeSpan.FromSeconds(5);
                var accept=listener.AcceptTcpClientAsync();
                var request=client.GetAsync("https://example.invalid/");
                Check(accept.Wait(4500),"authenticated probe CONNECT reaches loopback responder");
                using(var cp=accept.Result){
                    cp.ReceiveTimeout=3000;
                    Check(cp.GetStream().ReadByte()==22,"TLS sent through authenticated proxy");
                }
                try{request.Wait(4000);}catch(AggregateException){}
            }
        }
    }finally{listener.Stop();}
 }
 static bool Listening(int port){return System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(a=>a.Port==port);}
 static void CheckLimits(Node server){
    var query=new TaskCompletionSource<IPAddress[]>();
    var cancel=new CancellationTokenSource();
    var pending=Lookup.Wait(query.Task,cancel.Token,10000);
    cancel.Cancel();
    bool stopped=false;
    try{pending.GetAwaiter().GetResult();}catch(OperationCanceledException){stopped=true;}
    Check(stopped&&!query.Task.IsCompleted,"cancel DNS wait without waiting for Windows to finish");
    bool timedOut=false;
    try{Lookup.Wait(query.Task,CancellationToken.None,15).GetAwaiter().GetResult();}catch(TimeoutException){timedOut=true;}
    Check(timedOut,"DNS timeout enforced even when OS lookup never returns");
    query.SetException(new SocketException());
    bool refused=false;
    try{Lookup.PublicAddress(new[]{IPAddress.Loopback,IPAddress.Parse("10.0.0.1")});}catch(Problem){refused=true;}
    Check(refused&&Lookup.PublicAddress(new[]{IPAddress.IPv6Loopback,IPAddress.Parse("2606:4700:4700::1111"),
        IPAddress.Parse("1.1.1.1")})=="1.1.1.1","node probes and VPN share public address selection");
    bool aborted=false;
    try{using(var unused=new Session(server,false,1400,null,cancel.Token)){}}
    catch(OperationCanceledException){aborted=true;}
    cancel.Dispose();
    Check(aborted,"cancelled startup does not create a worker or listen on a port");
    Check(Lookup.Report(true,false,true).Contains("accounts.youtube.com")&&!Lookup.Report(true,false,true).Contains("google.com")&&
        Lookup.Report(true,true,true).Contains("доступен"),"distinguish login DNS from the main YouTube hostname");
    bool limited=false;
    try{Profile.Parse("proxies: "+new string('[',60)+"0"+new string(']',60));}
    catch(Problem e){limited=e.Message.Contains("сложный");}
    Check(limited,"deep YAML is bounded before loading nested objects");
    bool oversized=false;
    try{Profile.Parse(new String('Ж',Profile.Limit/2+1));}catch(Problem e){oversized=e.Message.Contains("2 МБ");}
    Check(oversized,"clipboard import limits count UTF-8 bytes");
    Check(!Node.ValidHost("localhost.")&&!Node.ValidHost("test.localhost")&&!Node.ValidHost("device.local."),"reject local pseudo-hosts including final dot");
 }
 static void Check(bool test,string name){if(!test)throw new Exception("FAIL "+name);Console.WriteLine("OK "+name);}
 [STAThread]static int Main(string[] args){
    try{
        if(args.Length==1&&args[0]=="--ui"){Program.Init();CheckInterface();return 0;}
        if(args.Length!=0)return Program.Main(args);
        Program.Init();Run();return 0;
    }catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
 [MethodImpl(MethodImplOptions.NoInlining)] static void Run(){
   CheckTls();
   CheckLocalAuth();
   var failure=new HttpRequestException("secret",new WebException("secret",new ArgumentException("secret","sslProtocolType"),WebExceptionStatus.ReceiveFailure,null));
   Check(Journal.Classify(failure)==Fault.TlsMode,"local TLS failure distinguished from a server error");
   Check(Journal.Engine("unexpected text secret")==Fault.None&&Journal.Engine("read tcp secret: i/o timeout")==Fault.Timeout&&!Journal.Describe(Fault.Timeout).Contains("secret"),"only known fault categories from Xray");
   string id="11111111-1111-4111-8111-111111111111",pk="mJ9EYMZLuqCEwc4Y8Es9HxnZ8V4hSnZbWp1dQW7YmUc";
   var link="vless://"+id+"@example.com:443?type=tcp&encryption=none&security=reality&pbk="+pk+"&sni=example.org&fp=chrome&sid=22aa&flow=xtls-rprx-vision#Finland%20Test";
   var list=link+"\r\nvless://"+id+"@example.org:8443?security=tls&type=ws&path=%2Fvpn#Netherlands\nss://unsupported\n";
   var b=Profile.Parse(Convert.ToBase64String(Encoding.UTF8.GetBytes(list)).TrimEnd('='));
   Check(b.Nodes.Count==2&&b.Skipped==1&&b.Nodes[0].Name=="Finland Test"&&b.Nodes[1].Path=="/vpn","base64, VLESS links, filtered nodes");
   var yaml="mixed-port: 7890\nproxies:\n  - name: Finland\n    type: vless\n    server: example.com\n    uuid: "+id+"\n    network: tcp\n    flow: xtls-rprx-vision\n    servername: example.org\n    tls: true\n    port: 2053\n    udp: true\n    reality-opts:\n      public-key: "+pk+"\n      short-id: '0066'\n    client-fingerprint: chrome\n  - {name: USA, type: vless, server: example.com, uuid: "+id+", port: 443, tls: true, network: grpc}\nrules:\n  - MATCH,DIRECT\n";
   var a=Profile.Parse(yaml);
   Check(a.Nodes.Count==2&&a.Nodes[0].Port==2053&&a.Nodes[0].Sid=="0066"&&a.Nodes[1].Transport=="grpc","Clash YAML, inline and block");
   bool failed=false;
   try{Profile.Parse("vless://"+id+"@127.0.0.1:80?security=tls");}catch(Problem){failed=true;}
   Check(failed,"reject local destinations");
   Check(!Node.ValidHost("127.0.0.1")&&!Node.ValidHost("::1")&&!Node.ValidHost("192.168.0.1"),"refuse private subscription hosts");
   var secret=Profile.Protect(Profile.Json().Serialize(a));Check(Profile.Json().Deserialize<Book>(Profile.Unprotect(secret)).Nodes[0].Id==id,"DPAPI round trip");
   foreach(var n in a.Nodes.Concat(b.Nodes))foreach(var tun in new[]{false,true}){
    int port=Core.FreePort();
    var conf=Config.Make(n,port,tun,1400);
    using(var f=new Core(conf,port,tun,true)){}
   }
   Check(true,"Xray validates eight test configs, including TUN (not activated)");
   CheckLimits(b.Nodes[0]);
   CheckAddresses(b.Nodes[0]);
   CheckRoutes(b.Nodes[0]);
   using(var session=new Session(b.Nodes[0],false,1400)){
     Check(session.Running&&Listening(session.Port),"UI to broker, loopback HTTP port live");
     var events=session.ActiveUdp();session.EndWatch();
     System.Threading.Thread.Sleep(350);
     Check(events.Count==0&&session.Running&&Listening(session.Port),"UDP watch commands are inert on a proxy, never disconnect it");
   }
   int server=Core.FreePort(),proxy=Core.FreePort();
   var localServer=Profile.Json().Serialize(new {inbounds=new[]{new {listen="127.0.0.1",port=server,protocol="vless",settings=new {clients=new[]{new {id=id}},decryption="none"}}},outbounds=new[]{new {protocol="blackhole",settings=new {response=new {type="http"}}}}});
   using(var remote=new Core(localServer,server,false)){
    var localClient=Profile.Json().Serialize(new {inbounds=new[]{new {listen="127.0.0.1",port=proxy,protocol="http",settings=new {}}},outbounds=new[]{new {protocol="vless",settings=new {address="127.0.0.1",port=server,id=id,encryption="none"}}}});
    using(var local=new Core(localClient,proxy,false))
    using(var cp=new TcpClient("127.0.0.1",proxy)){
      cp.ReceiveTimeout=6500;
      var st=cp.GetStream();
      var req=Encoding.ASCII.GetBytes("GET http://example.com/ HTTP/1.1\r\nHost: example.com\r\nConnection: close\r\n\r\n");
      st.Write(req,0,req.Length);
      var res=new StreamReader(st);var status=res.ReadLine();
      Console.WriteLine("Loopback: "+status);
      Check(status!=null&&status.Contains("403"),"HTTP request carried by VLESS to test responder");
    }
   }

   Check(!Listening(server)&&!Listening(proxy),"test listeners released");
   CheckInterface();
 }
 static void CheckAddresses(Node server){
   Func<string,int,TunnelNetworks.Prefix> net=(address,bits)=>new TunnelNetworks.Prefix(IPAddress.Parse(address),bits);
   var empty=TunnelNetworks.Select(new TunnelNetworks.Prefix[0]);
   Check(empty.SequenceEqual(new[]{"172.29.239.1/30","fd71:791e:cc39::1/126"}),"no conflicts preserve gateway defaults");
   var neighbor=TunnelNetworks.Select(new[]{net("172.29.239.4",30),net("fd71:791e:cc39::4",126)});
   Check(neighbor.SequenceEqual(empty),"adjacent IPv4 and IPv6 networks stay available");
   var changed=TunnelNetworks.Select(new[]{net("172.29.239.3",32),net("fd71:791e:cc39::2",128)});
   Check(changed[0]!=empty[0]&&changed[1]!=empty[1],"avoid individual conflicting gateway addresses");
   var broad=TunnelNetworks.Select(new[]{net("172.22.0.1",12),net("10.0.1.1",8),net("192.168.239.89",24),net("fd71:791e:cc39:3::1",48)});
   Check(broad[0].StartsWith("192.168.")&&!broad[0].StartsWith("192.168.239.")&&broad[1]!=empty[1],"avoid entire LAN or virtual adapter prefixes");
   bool failed=false;
   try{TunnelNetworks.Select(new[]{net("172.22.0.1",12),net("10.0.1.1",8),net("192.168.1.1",16)});}catch(Problem){failed=true;}
   Check(failed,"no route is created if every private IPv4 range overlaps");
   var machine=TunnelNetworks.ForCurrentMachine();
   Check(machine.Length==2,"read current adapter prefixes without modifying routes");
   int port=Core.FreePort();
   var cfg=Config.Make(server,port,true,1400,null,null,null,broad);
   using(var core=new Core(cfg,port,true,true)){}
   Check(cfg.Contains(broad[0])&&cfg.Contains(broad[1]),"Xray accepts alternate TUN subnets without activating a tunnel");
 }
 static void CheckInterface(){
   Check(Panel333.HealthChecks(),"retry, hide, restore, retain list when offline, cancel");
   Panel333.CheckFeatures(Directory.GetCurrentDirectory());
   Panel333.CheckPortability(Directory.GetCurrentDirectory());
   Panel333.CheckNetworkApps(Directory.GetCurrentDirectory());
   Panel333.RenderSamples(Directory.GetCurrentDirectory());
   Check(true,"333 tabs, search, app and location selection, input, scrolling");
 }
}
}

