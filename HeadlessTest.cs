using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using Three;

// Standalone GUI-subsystem host, like the actual elevated worker. Only loopback is used.
static class HeadlessTest {
    [DllImport("kernel32.dll")] static extern bool AttachConsole(uint processId);
    [DllImport("kernel32.dll")] static extern bool FreeConsole();
    [DllImport("kernel32.dll")] static extern IntPtr GetConsoleWindow();
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);

    static int Main(){
        try {
            int port=Core.FreePort();
            string json="{\"inbounds\":[{\"protocol\":\"http\",\"listen\":\"127.0.0.1\",\"port\":"+port+"}],\"outbounds\":[{\"protocol\":\"blackhole\"}]}";
            using(var instance=new Core(json,port,false)){
                var child=(Process)typeof(Core).GetField("p",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(instance);
                if(!instance.Running||child.MainWindowHandle!=IntPtr.Zero)return 10;
                if(!AttachConsole((uint)child.Id))return 11;
                try{
                    var win=GetConsoleWindow();
                    if(win!=IntPtr.Zero&&IsWindowVisible(win))return 12;
                }finally{FreeConsole();}
                var stop=typeof(Core).Assembly.GetType("Three.Shutdown").GetMethod("Interrupt");
                stop.Invoke(null,new object[]{child});
                if(instance.Running)return 13;
                if(child.ExitCode!=0)return 14;
            }
            return 0;
        }catch{return 15;}
    }
}
