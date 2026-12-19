using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Reflection;
using D=System.Collections.Generic.Dictionary<string,object>;
namespace Three {
public static class Config {
 internal static readonly string[] Resolvers={"1.1.1.1","1.0.0.1"};
 public static D Obj(params object[] fields){var d=new D();for(int i=0;i<fields.Length;i+=2)d.Add((string)fields[i],fields[i+1]);return d;}
 internal static D ProbeInbound(int port,string password){
    Guid id;
    if(!Guid.TryParseExact(password,"N",out id)||id==Guid.Empty)throw new Problem("Сбой временного ключа.");
    return Obj("listen","127.0.0.1","port",port,"tag","local","protocol","http","settings",
        Obj("users",new[]{Obj("user","333","pass",password)}));
 }
 public static string Make(Node n,int port,bool tun,int mtu,string ip=null,Policy policy=null,string password=null,string[] gateway=null){
    if(!n.Check()||port<1024||port>65535||!new[]{1280,1400,1500}.Contains(mtu))throw new Problem("Некорректные параметры.");
    var stream=Obj("network",n.Transport,"security",n.Security);
    var tls=Obj("serverName",n.Sni,"fingerprint",n.Fingerprint);
    if(n.Security=="reality"){
        tls["password"]=n.Key;tls["shortId"]=n.Sid;stream["realitySettings"]=tls;
    }else stream["tlsSettings"]=tls;
    if(n.Transport=="ws")stream["wsSettings"]=Obj("host",n.Header,"path",n.Path);
    if(n.Transport=="grpc")stream["grpcSettings"]=Obj("serviceName",n.Service,"multiMode",n.Mode=="multi");
    if(n.Transport=="xhttp")stream["xhttpSettings"]=Obj("host",n.Header,"path",n.Path,"mode",n.Mode==""?"auto":n.Mode);
    var server=Obj("address",ip??n.Host,"port",n.Port,"id",n.Id,"encryption","none","flow",n.Flow);
    var output=Obj("tag","vless","protocol","vless","settings",server,"streamSettings",stream);
    var inputs=new List<D>{ProbeInbound(port,password??Guid.NewGuid().ToString("N"))};
    if(tun){
        var st=Obj("name","333","desc","333","mtu",mtu,"gateway",gateway??TunnelNetworks.Select(new TunnelNetworks.Prefix[0]),
            "dns",Resolvers,"autoSystemRoutingTable",new[]{"0.0.0.0/0","::/0"},"autoOutboundsInterface","auto","autoSystemWfpBlockLeak",new[]{"dns","misconfigtun"});
        inputs.Add(Obj("protocol","tun","tag","vpn","settings",st));
    }
    var root=Obj("log",Obj("loglevel","warning","access","none"),"inbounds",inputs,"outbounds",new[]{output});
    if(tun){
        var mode=policy??new Policy{All=true};
        root["routing"]=mode.Routes(true);
        // Numeric DoH endpoints avoid a bootstrap lookup inside the tunnel.
        // Other record types (including HTTPS/SVCB) must not be replaced by NODATA.
        root["dns"]=Obj("tag","resolver","servers",Resolvers.Select(a=>"https://"+a+"/dns-query").ToArray());
        var dns=Obj("tag","dns","protocol","dns","settings",Obj("rules",new[]{
            Obj("action","hijack","qType","1,28"),Obj("action","direct")}),
            "streamSettings",Obj("sockopt",Obj("dialerProxy","vless")));
        root["outbounds"]=mode.All?new[]{output,dns}:new[]{Obj("tag","direct","protocol","freedom","settings",Obj()),output,dns};
    }
    return Profile.Json().Serialize(root);
 }
}
public class Core:IDisposable {
 public static string Base {get{return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);}}
 static string engine=Path.Combine(Profile.Dir,"core-26.11.9");
 static string exe=Path.Combine(engine,"xray.exe");
 static bool checkedFiles;
 static readonly object gate=new object();
 static void Verify(string name,string hash) {
    if(!File.Exists(name)){
        Directory.CreateDirectory(engine);
        string tmp=Path.Combine(engine,Guid.NewGuid().ToString("N")+".tmp");
        try{
            using(var resource=Assembly.GetExecutingAssembly().GetManifestResourceStream(Path.GetFileName(name)+".gz"))
            using(var packed=new System.IO.Compression.GZipStream(resource,System.IO.Compression.CompressionMode.Decompress))
            using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))packed.CopyTo(output);
            using(var file=File.OpenRead(tmp))
            using(var sha=SHA256.Create())if(BitConverter.ToString(sha.ComputeHash(file)).Replace("-","")!=hash)throw new Problem("Ошибка распаковки ядра.");
            try{File.Move(tmp,name);}catch(IOException){if(!File.Exists(name))throw;}
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    using(var f=File.OpenRead(name))
    using(var sha=SHA256.Create())
      if(BitConverter.ToString(sha.ComputeHash(f)).Replace("-","")!=hash)throw new Problem("Проверка целостности ядра не пройдена.");
 }
 public static void CheckFiles(){
    lock(gate){
        if(checkedFiles)return;
        Verify(exe,"1CA7A2CF61BA2C5D20B21A80D405B57933939751081CB289F07BD8DDF7CC3185");
        Verify(Path.Combine(engine,"wintun.dll"),"E5DA8447DC2C320EDC0FC52FA01885C103DE8C118481F683643CACC3220DAFCE");
        checkedFiles=true;
    }
 }
 public static int FreePort(){
    var l=new TcpListener(IPAddress.Loopback,0);
    try{l.Start();return ((IPEndPoint)l.LocalEndpoint).Port;}finally{l.Stop();}
 }
 public static bool OtherTunnel(){
    try{return NetworkInterface.GetAllNetworkInterfaces().Any(a=>a.OperationalStatus==OperationalStatus.Up&&
        (a.Name=="333"||a.Description.IndexOf("Meta Tunnel",StringComparison.OrdinalIgnoreCase)>=0||
        a.Description.IndexOf("Wintun",StringComparison.OrdinalIgnoreCase)>=0||a.Description.IndexOf("WireGuard",StringComparison.OrdinalIgnoreCase)>=0));}
    catch(NetworkInformationException){return true;}
 }
 readonly Process p;
 internal volatile Fault LastFault;
 void Capture(object sender,DataReceivedEventArgs e){
    var f=Journal.Engine(e.Data);
    if(f==Fault.None||f==LastFault)return;
    LastFault=f;
    Journal.Write("Xray · "+Journal.Describe(f));
 }
 public int Port;
 public bool Running {get{try{return p!=null&&!p.HasExited;}catch{return false;}}}
 bool tunnel;
 public Core(string config,int port,bool tun,bool checkOnly=false){
    CheckFiles();Port=port;tunnel=tun&&!checkOnly;
    // Both the elevated TUN worker and plain latency probes use a windowless console.
    var psi=new ProcessStartInfo(exe,"run "+(checkOnly?"-test ":"")+"-format json -config stdin:"){
        CreateNoWindow=true,UseShellExecute=false,WindowStyle=ProcessWindowStyle.Hidden,WorkingDirectory=engine,
        RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
    foreach(string k in psi.EnvironmentVariables.Keys.Cast<string>().ToArray())if(k.StartsWith("XRAY_",StringComparison.OrdinalIgnoreCase)||k.StartsWith("xray.",StringComparison.OrdinalIgnoreCase))psi.EnvironmentVariables.Remove(k);
    p=Process.Start(psi);
    try{
        p.OutputDataReceived+=Capture;p.ErrorDataReceived+=Capture;
        p.BeginOutputReadLine();p.BeginErrorReadLine();
        var data=Encoding.UTF8.GetBytes(config);
        p.StandardInput.BaseStream.Write(data,0,data.Length);p.StandardInput.BaseStream.Flush();p.StandardInput.Close();
        if(checkOnly){if(!p.WaitForExit(8000)||p.ExitCode!=0)throw new Problem("Ядро отклонило настройки сервера.");return;}
        var clock=Stopwatch.StartNew();
        while(!p.HasExited&&clock.ElapsedMilliseconds<(tun?15000:5000)){
            if(IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(a=>a.Address.Equals(IPAddress.Loopback)&&a.Port==port)&&
               (!tun||NetworkInterface.GetAllNetworkInterfaces().Any(a=>a.Name=="333"&&a.OperationalStatus==OperationalStatus.Up))){
                Thread.Sleep(100);
                if(!p.HasExited)return;
            }
            Thread.Sleep(60);
        }
        throw new Problem(tun?"Туннель не запустился. Проверь другие VPN и права Windows.":"Сервер не принят Xray или порт занят.");
    }catch{Dispose();throw;}
 }
 public void Dispose(){
    try{
        if(Running&&tunnel)Shutdown.Interrupt(p);
        if(Running){p.Kill();p.WaitForExit(3000);}
    }catch(InvalidOperationException){}finally{if(p!=null)p.Dispose();}
 }
}
// On .NET Framework GetHostAddressesAsync has no CancellationToken overload.
// Bound the wait, including the initial lookup before a subscription download.
internal static class Lookup {
 internal static async Task<IPAddress[]> Wait(Task<IPAddress[]> query,CancellationToken token,int timeout){
    using(var timer=CancellationTokenSource.CreateLinkedTokenSource(token)){
        var deadline=Task.Delay(timeout,timer.Token);
        if(await Task.WhenAny(query,deadline).ConfigureAwait(false)!=query){
            Observe(query);
            token.ThrowIfCancellationRequested();
            throw new TimeoutException();
        }
        timer.Cancel();
        var result=await query.ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        return result;
    }
 }
 static void Observe(Task query){
    query.ContinueWith(t=>{var ignored=t.Exception;},TaskContinuationOptions.OnlyOnFaulted|TaskContinuationOptions.ExecuteSynchronously);
 }
 internal static Task<IPAddress[]> Resolve(string host,CancellationToken token,int timeout=6000){
    token.ThrowIfCancellationRequested();
    return Wait(Dns.GetHostAddressesAsync(host),token,timeout);
 }
 internal static string PublicAddress(IEnumerable<IPAddress> addresses){
    var ip=addresses.Where(a=>Node.ValidHost(a.ToString()))
        .OrderBy(a=>a.AddressFamily==AddressFamily.InterNetwork?0:1).FirstOrDefault();
    if(ip==null)throw new Problem("Не удалось определить внешний адрес сервера.");
    return ip.ToString();
 }
 internal static async Task<string> Server(string host,CancellationToken token){
    return PublicAddress(await Resolve(host,token).ConfigureAwait(false));
 }
 internal static async Task<bool> Site(string host,CancellationToken token){
    try{await Server(host,token).ConfigureAwait(false);return true;}
    catch(SocketException){return false;}
    catch(TimeoutException){return false;}
    catch(Problem){return false;}
 }
 internal static string Report(bool web,bool account,bool google){
    if(web&&account&&google)return "DNS доступен для YouTube и входа Google.";
    var missing=new List<string>();
    if(!web)missing.Add("www.youtube.com");
    if(!account)missing.Add("accounts.youtube.com");
    if(!google)missing.Add("accounts.google.com");
    return "DNS не вернул адрес для "+String.Join(", ",missing)+".";
 }
}
public sealed class Probe {
 public int First=-1,Discord=-1;
 public bool Ok {get{return First>0||Discord>0;}}
 public string Message="";
 public static string Format(int ms){return ms>0?ms+" мс":"—";}
 static async Task<int> Time(HttpClient c,string addr,string target,string label,Action<string> reason,CancellationToken ct){
    var watch=Stopwatch.StartNew();
    var prefix=label+" · "+target+" · ";
    try {
       using(var resp=await c.GetAsync(addr,HttpCompletionOption.ResponseHeadersRead,ct).ConfigureAwait(false)){
        var status="HTTP "+(int)resp.StatusCode;
        Journal.Write(prefix+status+" · "+watch.ElapsedMilliseconds+" мс");
        if(addr.Contains("gstatic")?(int)resp.StatusCode!=204:!resp.IsSuccessStatusCode){reason(status);return -1;}
        return Math.Max(1,(int)watch.ElapsedMilliseconds);
       }
    }catch(Exception e){
        var msg=Journal.Describe(ct.IsCancellationRequested?Fault.Cancelled:Journal.Classify(e));
        Journal.Write(prefix+msg+" · "+watch.ElapsedMilliseconds+" мс");
        ct.ThrowIfCancellationRequested();reason(msg);return -1;
    }
 }
 internal static WebProxy Local(int port,string password){
    return new WebProxy("http://127.0.0.1:"+port,false){Credentials=new NetworkCredential("333",password)};
 }
 public static async Task<Probe> Test(int port,string password,CancellationToken ct,int number,bool chat){
    using(var handler=new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false})
    using(var client=new HttpClient(handler)){
        handler.Proxy=Local(port,password);
        client.Timeout=TimeSpan.FromSeconds(8);
        const string test="https://www.gstatic.com/generate_204";
        var result=new Probe();
        string webError="",discordError="";
        string label=(number>0?"№"+number+" · ":"")+(port>0?"Прокси":"VPN");
        var discord=chat?Time(client,"https://discord.com/api/v10/gateway","Discord",label,x=>discordError=x,ct):Task.FromResult(0);
        var web=Time(client,test,"Gstatic",label,x=>webError=x,ct);
        await Task.WhenAll(web,discord).ConfigureAwait(false);
        result.First=web.Result;
        result.Discord=discord.Result;
        if(!chat){if(!result.Ok)result.Message="Проверка HTTPS — "+webError+".";return result;}
        if(!result.Ok)result.Message=webError==discordError?"Оба теста HTTPS — "+webError+".":"Gstatic — "+webError+". Discord — "+discordError+".";
        else if(result.Discord<1)result.Message="Тестовый сайт доступен. Discord — "+discordError+".";
        else if(result.First<1)result.Message="Discord доступен. Gstatic — "+webError+".";
        return result;
    }
 }
 public static async Task<Probe> Single(Node n,CancellationToken token,int number,bool chat){
    try{
        token.ThrowIfCancellationRequested();
        // Probe the same kind of resolved destination used by the TUN worker.
        string ip=await Lookup.Server(n.Host,token).ConfigureAwait(false);
        var port=Core.FreePort();
        var password=Guid.NewGuid().ToString("N");
        using(var child=new Core(Config.Make(n.Copy(),port,false,1400,ip,password:password),port,false))
            return await Test(port,password,token,number,chat).ConfigureAwait(false);
    }catch(OperationCanceledException){throw;}catch(Problem e){return new Probe{Message=e.Message};}
    catch(Exception e){Journal.Write("№"+number+" · Сбой запуска проверки · "+Journal.Describe(Journal.Classify(e)));return new Probe{Message="Не удалось провести проверку."};}
 }
}
}
