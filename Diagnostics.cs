using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Three {
// No exception messages, Xray text, user-provided strings, URLs or request bodies
// are written to disk. The elevated worker can only send one of these numeric codes.
internal enum Fault : byte {
    None=0, Dns=10, TlsMode, Certificate, Handshake, Timeout, Refused, Reset,
    NoRoute, Access, Reality, Configuration, Tun, Closed, Request, Cancelled
}
internal static class Journal {
    static readonly object sync=new object();
    static string FileName {get{return Path.Combine(Profile.Dir,"diagnostics.log");}}
    internal static bool Enabled;
    internal static void Write(string text){
        if(!Enabled)return;
        lock(sync)try{
            Directory.CreateDirectory(Profile.Dir);
            var f=new FileInfo(FileName);
            if(f.Exists&&f.Length>131072)File.WriteAllText(FileName,"",Encoding.UTF8);
            File.AppendAllText(FileName,DateTime.Now.ToString("dd.MM HH:mm:ss.fff")+"  "+text+Environment.NewLine,Encoding.UTF8);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    internal static string Read(){
        lock(sync)try{
            if(!File.Exists(FileName))return "Записей пока нет.";
            if(new FileInfo(FileName).Length>262144)return "Журнал слишком большой.";
            return File.ReadAllText(FileName,Encoding.UTF8);
        }catch(IOException){return "Не удалось прочитать журнал.";}
        catch(UnauthorizedAccessException){return "Нет доступа к журналу.";}
    }
    internal static Fault Classify(Exception e){
        Fault result=Fault.Request;
        for(;e!=null;e=e.InnerException){
            var a=e as ArgumentException;
            if(a!=null&&String.Equals(a.ParamName,"sslProtocolType",StringComparison.OrdinalIgnoreCase))return Fault.TlsMode;
            if(e is OperationCanceledException||e is TimeoutException)return Fault.Timeout;
            if(e is System.Security.Authentication.AuthenticationException)result=Fault.Handshake;
            var w=e as WebException;
            if(w!=null)switch(w.Status){
               case WebExceptionStatus.TrustFailure:return Fault.Certificate;
               case WebExceptionStatus.SecureChannelFailure:result=Fault.Handshake;break;
               case WebExceptionStatus.Timeout:return Fault.Timeout;
               case WebExceptionStatus.NameResolutionFailure:case WebExceptionStatus.ProxyNameResolutionFailure:return Fault.Dns;
               case WebExceptionStatus.ConnectionClosed:case WebExceptionStatus.ReceiveFailure:case WebExceptionStatus.SendFailure:result=Fault.Closed;break;
            }
            var s=e as SocketException;
            if(s!=null)switch(s.SocketErrorCode){
                case SocketError.TimedOut:return Fault.Timeout;
                case SocketError.ConnectionRefused:return Fault.Refused;
                case SocketError.ConnectionReset:case SocketError.ConnectionAborted:return Fault.Reset;
                case SocketError.HostNotFound:case SocketError.NoData:return Fault.Dns;
                case SocketError.NetworkUnreachable:case SocketError.HostUnreachable:return Fault.NoRoute;
                case SocketError.AccessDenied:return Fault.Access;
            }
        }
        return result;
    }
    internal static Fault Engine(string line){
        if(String.IsNullOrEmpty(line))return Fault.None;
        string s=line.ToLowerInvariant();
        if(s.Contains("no such host")||s.Contains("failed to lookup")||s.Contains("dns lookup"))return Fault.Dns;
        if(s.Contains("x509:")||s.Contains("certificate verify"))return Fault.Certificate;
        if(s.Contains("timeout")||s.Contains("timed out")||s.Contains("deadline exceeded"))return Fault.Timeout;
        if(s.Contains("connection refused")||s.Contains("actively refused"))return Fault.Refused;
        if(s.Contains("reset by peer")||s.Contains("forcibly closed"))return Fault.Reset;
        if(s.Contains("network is unreachable")||s.Contains("no route to host"))return Fault.NoRoute;
        if(s.Contains("access denied")||s.Contains("access is denied")||s.Contains("permission denied"))return Fault.Access;
        if(s.Contains("reality")&&(s.Contains("invalid connection")||s.Contains("verification failed")))return Fault.Reality;
        if(s.Contains("tls:")||s.Contains("handshake failed"))return Fault.Handshake;
        if(s.Contains("failed to build")||s.Contains("failed to load config"))return Fault.Configuration;
        if(s.Contains("failed")&&(s.Contains("wintun")||s.Contains("proxy/tun")))return Fault.Tun;
        if(s.Contains("unexpected eof")||s.Contains("connection closed"))return Fault.Closed;
        return Fault.None;
    }
    internal static string Describe(Fault f){
        switch(f){
            case Fault.Dns:return "DNS не определил адрес";
            case Fault.TlsMode:return "ошибка параметров TLS в .NET";
            case Fault.Certificate:return "не прошла проверка сертификата";
            case Fault.Handshake:return "сбой согласования TLS";
            case Fault.Timeout:return "истекло время ожидания";
            case Fault.Refused:return "в подключении отказано";
            case Fault.Reset:return "соединение сброшено";
            case Fault.NoRoute:return "нет маршрута";
            case Fault.Access:return "нет разрешения";
            case Fault.Reality:return "сбой проверки REALITY";
            case Fault.Configuration:return "не принята конфигурация";
            case Fault.Tun:return "ошибка адаптера TUN";
            case Fault.Closed:return "соединение прервано";
            case Fault.Cancelled:return "отменено";
            default:return "сбой запроса";
        }
    }
}
}
