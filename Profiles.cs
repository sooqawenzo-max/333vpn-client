using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Script.Serialization;
using YamlDotNet.RepresentationModel;

namespace Three {
public sealed class Problem : Exception {
    public Problem(string message):base(message){}
}
public sealed class Node {
    public string Name, Host, Id, Security, Flow, Sni, Key, Sid, Fingerprint, Transport, Path, Header, Service, Mode;
    public int Port;
    public override string ToString() { return Name; }
    internal Node Copy(){return (Node)MemberwiseClone();}
    public static bool ValidHost(string s) {
        if(String.IsNullOrWhiteSpace(s)||s.Length>253||s.Trim()!=s||s.Any(c=>Char.IsControl(c))) return false;
        IPAddress ip;
        if(IPAddress.TryParse(s.Trim('[',']'), out ip)){
            if(ip.IsIPv4MappedToIPv6)ip=ip.MapToIPv4();
            var b=ip.GetAddressBytes();
            if(IPAddress.IsLoopback(ip)||ip.IsIPv6LinkLocal||ip.IsIPv6Multicast||ip.IsIPv6SiteLocal||ip.Equals(IPAddress.IPv6Any)) return false;
            if(b.Length==4) return b[0]>0&&b[0]!=10&&b[0]<224&&!(b[0]==192&&b[1]==168)&&!(b[0]==169&&b[1]==254)&&!(b[0]==172&&b[1]>=16&&b[1]<=31)&&!(b[0]==100&&b[1]>=64&&b[1]<128);
            return (b[0]&254)!=252;
        }
        string host=s.TrimEnd('.');
        return !host.EndsWith(".local",StringComparison.OrdinalIgnoreCase)&&
            !host.EndsWith(".localhost",StringComparison.OrdinalIgnoreCase)&&host.Contains(".")&&Uri.CheckHostName(s)==UriHostNameType.Dns;
    }
    public bool Check() {
        Guid uuid;
        if(!ValidHost(Host)||Port<1||Port>65535||!Guid.TryParse(Id,out uuid)||uuid==Guid.Empty) return false;
        Id=uuid.ToString("D");
        Name=Regex.Replace(Name??"",@"[\p{Cc}\p{Cf}]","").Trim();
        if(Name.Length==0||Name.Length>100||Name.Contains("://")) Name="Сервер VLESS";
        Flow=Flow??""; Sni=Sni??""; Key=Key??""; Sid=Sid??""; Transport=String.IsNullOrEmpty(Transport)?"tcp":Transport.ToLowerInvariant();
        if(Transport=="raw") Transport="tcp";
        if(Flow!=""&&Flow!="xtls-rprx-vision"&&Flow!="xtls-rprx-vision-udp443")return false;
        if(Transport!="tcp"&&Transport!="ws"&&Transport!="grpc"&&Transport!="xhttp")return false;
        if(Security!="tls"&&Security!="reality")return false;
        if(Security=="reality"&&(!Regex.IsMatch(Key,@"^[a-zA-Z0-9_-]{43}$")||!Regex.IsMatch(Sid,@"^(?:[a-fA-F0-9]{2}){0,8}$")||String.IsNullOrEmpty(Sni)))return false;
        if(String.IsNullOrEmpty(Sni)) Sni=Host;
        if(Uri.CheckHostName(Sni)==UriHostNameType.Unknown)return false;
        Fingerprint=String.IsNullOrEmpty(Fingerprint)?"chrome":Fingerprint;
        if(!Regex.IsMatch(Fingerprint,"^[A-Za-z0-9_-]{1,50}$"))return false;
        Header=Header??""; Path=String.IsNullOrEmpty(Path)?"/":Path; Service=Service??""; Mode=Mode??"";
        return new[]{Header,Path,Service,Mode}.All(x=>x.Length<=1024&&!x.Any(Char.IsControl));
    }
}
public sealed class Book {
    public int Schema=0;
    public string Url="";
    public List<Node> Nodes=new List<Node>();
    public int Selected=0, Skipped=0;
    public string Updated="";
    public int Mtu=1400;
    public Policy Mode=new Policy();
    public Preferences Prefs=new Preferences();
    internal Book Snapshot(){
        var copy=(Book)MemberwiseClone();
        copy.Mode=Mode.Copy();copy.Prefs=Prefs.Copy();
        copy.Nodes=Nodes.Select(n=>n.Copy()).ToList();
        return copy;
    }
}
public static class Profile {
    // Limit nesting before the representation model descends into child nodes.
    sealed class LimitedYaml:YamlDotNet.Core.IParser {
        readonly YamlDotNet.Core.Parser reader;
        int depth,events;
        internal LimitedYaml(TextReader input){reader=new YamlDotNet.Core.Parser(input);}
        public YamlDotNet.Core.Events.ParsingEvent Current {get{return reader.Current;}}
        public bool MoveNext(){
            if(!reader.MoveNext())return false;
            depth+=Current.NestingIncrease;
            if(depth>48||++events>160000)throw new Problem("Слишком сложный YAML. Выбери список VLESS.");
            return true;
        }
    }
    public const int Limit=2097152;
    public static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=8388608,RecursionLimit=30};}
    public static string Dir {get{return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"333");}}
    public static string FileName {get{return Path.Combine(Dir,"profile.bin");}}
    static readonly byte[] salt=Encoding.UTF8.GetBytes("333/v1");
    public static byte[] Protect(string x){return ProtectedData.Protect(Encoding.UTF8.GetBytes(x),salt,DataProtectionScope.CurrentUser);}
    public static string Unprotect(byte[] data){return Encoding.UTF8.GetString(ProtectedData.Unprotect(data,salt,DataProtectionScope.CurrentUser));}
    internal static Book ReadBook(string json){
        var b=Json().Deserialize<Book>(json);
        if(b!=null&&b.Schema>1)throw new FutureProfile();
        if(b==null||b.Nodes==null||b.Nodes.Count>256||b.Nodes.Any(n=>n==null||!n.Check()))throw new Problem("Не удалось прочитать профиль.");
        if(!String.IsNullOrEmpty(b.Url)){
            Uri u;
            if(!Uri.TryCreate(b.Url,UriKind.Absolute,out u))throw new Problem("Некорректная ссылка.");
            ValidateUrl(u);
        }
        if(b.Selected<0||b.Selected>=b.Nodes.Count)b.Selected=0;
        if(b.Mode==null)b.Mode=new Policy();
        if(b.Prefs==null)b.Prefs=new Preferences();
        if(b.Schema==0&&b.Nodes.Count>0)b.Prefs.ChatTest=true;
        b.Schema=1;
        b.Prefs.Clean(b.Nodes.Count);
        b.Mode.Validate(false);
        if(b.Mtu!=1280&&b.Mtu!=1400&&b.Mtu!=1500)b.Mtu=1400;
        return b;
    }
    static string Get(YamlNode n,string key){
        var m=n as YamlMappingNode;YamlNode v;
        return m!=null&&m.Children.TryGetValue(new YamlScalarNode(key),out v)&&v is YamlScalarNode?((YamlScalarNode)v).Value:null;
    }
    static YamlNode Child(YamlNode n,string name){
        var m=n as YamlMappingNode;YamlNode v;
        return m!=null&&m.Children.TryGetValue(new YamlScalarNode(name),out v)?v:null;
    }
    static Node FromYaml(YamlNode n){
        if(Get(n,"type")!="vless")return null;
        int port;Int32.TryParse(Get(n,"port"),out port);
        var real=Child(n,"reality-opts");
        var ws=Child(n,"ws-opts");
        var grpc=Child(n,"grpc-opts");
        var x=Child(n,"xhttp-opts");
        return new Node{Name=Get(n,"name"),Host=Get(n,"server"),Port=port,Id=Get(n,"uuid"),Security=real!=null?"reality":(Get(n,"tls")=="true"?"tls":""),
            Sni=Get(n,"servername")??Get(n,"sni"),Key=Get(real,"public-key"),Sid=Get(real,"short-id"),Flow=Get(n,"flow"),
            Fingerprint=Get(n,"client-fingerprint"),Transport=Get(n,"network"),Path=Get(ws,"path")??Get(x,"path"),Mode=Get(x,"mode"),
            Header=Get(Child(ws,"headers"),"Host")??Get(x,"host"),Service=Get(grpc,"grpc-service-name")};
    }
    static Node FromUri(string line){
        Uri u;if(!Uri.TryCreate(line,UriKind.Absolute,out u)||u.Scheme!="vless")return null;
        var q=HttpUtility.ParseQueryString(u.Query);
        if(!String.IsNullOrEmpty(q["encryption"])&&q["encryption"]!="none")return null;
        return new Node{Name=Uri.UnescapeDataString(u.Fragment.TrimStart('#')),Host=u.IdnHost.Trim('[',']'),Id=Uri.UnescapeDataString(u.UserInfo),Port=u.Port,Security=q["security"],
          Sni=q["sni"]??q["serverName"],Key=q["pbk"]??q["publicKey"],Sid=q["sid"]??q["shortId"],Fingerprint=q["fp"],Flow=q["flow"],Transport=q["type"],Header=q["host"],Path=q["path"],Mode=q["mode"],Service=q["serviceName"]};
    }
    static string Decode(string v){
        string s=Regex.Replace(v,@"\s","").Replace('-','+').Replace('_','/');
        return Encoding.UTF8.GetString(Convert.FromBase64String(s.PadRight((s.Length+3)/4*4,'=')));
    }
    public static Book Parse(string text){
        if(text==null||text.Length>Limit||Encoding.UTF8.GetByteCount(text)>Limit)throw new Problem("Подписка пустая или больше 2 МБ.");
        string t=text.Trim().TrimStart('\uFEFF').Trim();
        if(t.Length==0)throw new Problem("Пустая подписка.");
        if(!t.Contains("://")&&!t.Contains("proxies:")&&!t.StartsWith("{"))try{t=Decode(t).Trim().TrimStart('\uFEFF').Trim();}catch(FormatException){}
        Book b=new Book();
        Action<Node> add=n=>{
           if(n==null||!n.Check()){b.Skipped++;return;}
           if(b.Nodes.Count==256)throw new Problem("Слишком много серверов. Максимум 256.");
           b.Nodes.Add(n);
        };
        if(Regex.IsMatch(t,@"(?im)^\s*proxies\s*:")||t.StartsWith("{")){
            try{
                var stream=new YamlStream();
                using(var input=new StringReader(t))stream.Load(new LimitedYaml(input));
                if(stream.Documents.Count!=1)throw new Problem("Нужен один YAML-профиль.");
                var ns=Child(stream.Documents[0].RootNode,"proxies") as YamlSequenceNode;
                if(ns==null)throw new Problem("В YAML нет списка proxies.");
                foreach(var n in ns.Children)add(FromYaml(n));
            }catch(Problem){throw;}catch(Exception){throw new Problem("Ошибка формата YAML. Попробуй ссылку для VLESS.");}
        }else{
            foreach(string l in t.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)){
                if(l.TrimStart().StartsWith("#")) continue;
                try{add(FromUri(l.Trim()));}catch(UriFormatException){b.Skipped++;}
            }
        }
        if(b.Nodes.Count==0)throw new Problem("Нет подходящих серверов. Нужен VLESS с Reality или TLS, список Base64 либо Clash YAML.");
        b.Updated=DateTime.Now.ToString("dd.MM.yyyy HH:mm");
        return b;
    }
    static void ValidateUrl(Uri uri){
        if(uri==null||!uri.IsAbsoluteUri||uri.Scheme!="https"||uri.UserInfo!=""||!Node.ValidHost(uri.IdnHost)||uri.IsLoopback||uri.AbsoluteUri.Length>8192) throw new Problem("Нужна HTTPS-ссылка провайдера.");
    }
    public static async Task<Book> Import(string input,CancellationToken ct){
        input=(input??"").Trim();
        if(!input.StartsWith("https://",StringComparison.OrdinalIgnoreCase)){
            if(input.StartsWith("http:",StringComparison.OrdinalIgnoreCase))throw new Problem("Ссылку с ключом можно загрузить только по HTTPS.");
            return Parse(input);
        }
        Uri url;
        if(!Uri.TryCreate(input,UriKind.Absolute,out url))throw new Problem("Некорректная ссылка.");
        ValidateUrl(url);
        using(var handler=new HttpClientHandler{AllowAutoRedirect=false,AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate,UseCookies=false})
        using(var client=new HttpClient(handler))
        using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct)){
            client.DefaultRequestHeaders.UserAgent.ParseAdd("333/2.3.1");
            timeout.CancelAfter(25000);
            for(int step=0;step<4;step++){
                IPAddress[] ips;
                try{ips=await Lookup.Resolve(url.IdnHost,timeout.Token,10000).ConfigureAwait(false);}
                catch(TimeoutException){throw new Problem("DNS долго не отвечает. Проверь сеть.");}
                catch(System.Net.Sockets.SocketException){throw new Problem("DNS не определил адрес подписки.");}
                if(ips.Length==0||ips.Any(ip=>!Node.ValidHost(ip.ToString())))throw new Problem("Ссылка указывает на локальную сеть. Загрузка отменена.");
                using(var r=await client.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,timeout.Token).ConfigureAwait(false)){
                    if((int)r.StatusCode>=300&&(int)r.StatusCode<400&&r.Headers.Location!=null){
                        var next=new Uri(url,r.Headers.Location);ValidateUrl(next);
                        if(next.IdnHost!=url.IdnHost||next.Port!=url.Port)throw new Problem("Провайдер отправил на другой домен. Укажи конечную HTTPS-ссылку.");
                        url=next;continue;
                    }
                    if(!r.IsSuccessStatusCode)throw new Problem("Сервер подписки ответил HTTP "+(int)r.StatusCode+". Проверь ссылку или выбери файл.");
                    using(var stream=await r.Content.ReadAsStreamAsync().ConfigureAwait(false))
                    using(timeout.Token.Register(()=>{try{stream.Dispose();}catch(IOException){}catch(ObjectDisposedException){}}))
                    using(var ms=new MemoryStream()){
                        byte[] block=new byte[8192];int read;
                        try{
                            while((read=await stream.ReadAsync(block,0,block.Length,timeout.Token).ConfigureAwait(false))>0){
                                if(ms.Length+read>Limit)throw new Problem("Подписка больше 2 МБ.");
                                ms.Write(block,0,read);
                            }
                        }catch(Exception){timeout.Token.ThrowIfCancellationRequested();throw;}
                        timeout.Token.ThrowIfCancellationRequested();
                        var b=Parse(Encoding.UTF8.GetString(ms.ToArray()));b.Url=input;return b;
                    }
                }
            }
            throw new Problem("Слишком много перенаправлений.");
        }
    }
    public static Book FromFile(string path){
        using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
            if(file.Length>Limit)throw new Problem("Файл больше 2 МБ.");
            using(var reader=new StreamReader(file,Encoding.UTF8,true))return Parse(reader.ReadToEnd());
        }
    }
}
}
