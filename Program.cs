using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Net;
// The command-line Framework compiler does not add a target attribute automatically.
// Legacy compatibility mode rejects SystemDefault before TLS sends a ClientHello.
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
[assembly: AssemblyTitle("333")]
[assembly: AssemblyProduct("333")]
[assembly: AssemblyVersion("2.2.0.0")]
[assembly: AssemblyFileVersion("2.2.0.0")]
namespace Three {
static class Program {
 public static void Init(){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.SystemDefault;
  ServicePointManager.DefaultConnectionLimit=24;
  AppDomain.CurrentDomain.AssemblyResolve+=(o,e)=>{
    if(new AssemblyName(e.Name).Name!="YamlDotNet")return null;
    using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("YamlDotNet.dll"))
    using(var ms=new MemoryStream()){s.CopyTo(ms);return Assembly.Load(ms.ToArray());}
  };
 }
 [STAThread]public static int Main(string[] args){
    Init();
    if(args.Length==2&&(args[0]=="--tun"||args[0]=="--proxy"))return Session.Serve(args[1],args[0]=="--tun");
    string tag=@"Local\Desktop333-"+System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
    using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,tag+"-show"))
    using(var only=new Mutex(false,tag)){
     try{if(!only.WaitOne(0)){signal.Set();return 0;}}catch(AbandonedMutexException){}
     try{return MainApp.Start(signal);}
     catch(Exception){System.Windows.Forms.MessageBox.Show("Не удалось запустить приложение.","333");return 2;}
     finally{only.ReleaseMutex();}
    }
 }
}
}
