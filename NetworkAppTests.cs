using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Three {
internal sealed partial class Panel333 {
    static void Word(byte[] b,int pos,int n){Buffer.BlockCopy(BitConverter.GetBytes(n),0,b,pos,4);}
    static byte[] Table(bool ipv6,int state,int pid,string destination){
        int size=ipv6?56:24;
        var table=new byte[4+size];Word(table,0,1);
        var ip=IPAddress.Parse(destination).GetAddressBytes();
        ip.CopyTo(table,ipv6?28:16);
        Word(table,ipv6?52:4,state);Word(table,size,pid);
        return table;
    }
    static void TcpTables(){
        var counts=new Dictionary<int,int>();
        foreach(var destination in new[]{"0.0.0.0","127.0.0.1","127.0.0.7","10.0.0.8","192.168.5.1","169.254.10.23",
            "100.111.13.4","172.19.2.3","239.255.255.250","255.255.255.255","::1","::","fe80::10","ff02::fb",
            "fd71:791e:cc39::1","::ffff:127.0.0.1","::ffff:192.168.1.1","64:ff9b::a00:1"}){
            var v6=destination.Contains(":");var t=Table(v6,5,2020,destination);
            if(!ConnectionTable.Parse(t,t.Length,v6,counts)||counts.Count!=0)throw new Exception("Private or local-only socket leaked into apps");
        }
        Require(true,"IPv4, IPv6, mapped IPv4, NAT64, loopback, multicast, link-local and private destinations");
        foreach(bool v6 in new[]{false,true}){
            foreach(int state in new[]{1,2,3,4,6,7,8,9,10,11,12}){
                var inactive=Table(v6,state,180,v6?"2606:4700:4700::1111":"1.1.1.1");
                ConnectionTable.Parse(inactive,inactive.Length,v6,counts);
            }
        }
        Require(counts.Count==0,"listening TCP ports, failed and closing connections are not active");
        var a=Table(false,5,180,"1.1.1.1");
        var b=Table(true,5,180,"2606:4700:4700::1111");
        var other=Table(false,5,190,"8.8.8.8");
        var multi=new byte[a.Length+other.Length-4];a.CopyTo(multi,0);Word(multi,0,2);
        Buffer.BlockCopy(other,4,multi,a.Length,other.Length-4);
        Require(ConnectionTable.Parse(multi,multi.Length,false,counts)&&ConnectionTable.Parse(b,b.Length,true,counts)&&
            counts.Count==2&&counts[180]==2&&counts[190]==1,"x64 TCP row offsets, multiple PIDs and both IP families");
        Word(a,0,Int32.MaxValue);
        Require(!ConnectionTable.Parse(a,a.Length,false,counts)&&!ConnectionTable.Parse(b,b.Length-1,true,counts)&&
            !ConnectionTable.Parse(null,0,false,counts)&&counts[180]==2,"truncated or excessive socket counts never create phantom programs");
    }
    static void SendSample(UdpActivity watch,int id,int pid,string destination,long stamp,int size=52){
        var bytes=new byte[52];Word(bytes,0,pid);Word(bytes,4,224);
        IPAddress.Parse(destination).GetAddressBytes().CopyTo(bytes,8);
        var handle=GCHandle.Alloc(bytes,GCHandleType.Pinned);
        try{watch.Accept(id,size,handle.AddrOfPinnedObject(),stamp);}
        finally{handle.Free();}
    }
    static void UdpSamples(){
        using(var watch=new UdpActivity()){
            SendSample(watch,43,667,"1.1.1.1",1);
            SendSample(watch,42,668,"127.0.0.1",2);
            SendSample(watch,58,669,"fe80::1",3);
            SendSample(watch,58,670,"2606:4700:4700::1111",4,10);
            SendSample(watch,42,671,"224.0.0.251",5);
            SendSample(watch,42,4,"1.1.1.1",6);
            Require(watch.Take()==null,"ignore incoming datagrams, local discovery, system and malformed UDP events");
            SendSample(watch,42,221,"8.8.8.8",100,28);
            SendSample(watch,42,221,"1.1.1.1",90,28);
            SendSample(watch,58,222,"2606:4700:4700::1111",101);
            var summary=watch.Take();
            Require(summary.Count==2&&summary[221]==100&&summary[222]==101&&watch.Take()==null,
                "synthetic UDP sends keep only newest timestamp per PID, batches drained");
        }
    }
    static void LiveTable(){
        using(var own=System.Diagnostics.Process.GetCurrentProcess())
        using(var listener=new Socket(AddressFamily.InterNetwork,SocketType.Stream,ProtocolType.Tcp))
        using(var client=new Socket(AddressFamily.InterNetwork,SocketType.Stream,ProtocolType.Tcp))
        using(var idle=new UdpClient(new IPEndPoint(IPAddress.Any,0))){
            listener.Bind(new IPEndPoint(IPAddress.Loopback,0));listener.Listen(1);
            client.Connect(listener.LocalEndPoint);
            using(var server=listener.Accept()){
                bool partial;
                var active=ConnectionTable.Snapshot(out partial);
                Require(!partial&&!active.ContainsKey(own.Id),"native Windows socket scan ignores live loopback pair and an idle UDP port");
            }
        }
        var snapshot=Catalog.Running(new Dictionary<int,long>());
        Require(!snapshot.Unavailable&&snapshot.Online.All(p=>p.Value.Tcp>0&&Policy.Valid(p.Key)&&!p.Value.Udp),
            "live process lookup requires eligible established connections without a UDP source");
    }
    internal static void CheckNetworkApps(string output){
        TcpTables();UdpSamples();LiveTable();
        using(var ui=new Panel333(true,560)){
            ui.InitSample();
            var first=new Catalog();first.Add("game",1,false);ui.ApplySnapshot(first,true);
            var names=new Catalog();
            foreach(string shell in new[]{"Explorer","SystemSettings","applicationframehost","SearchHost","RuntimeBroker","ShellExperienceHost","svchost","333","xray"})
                names.Add(shell,90,true);
            names.Add("Offline",0,false);
            names.Add("Game",0,true);names.Add("Discord",3,true);names.Add("Chrome",5,false);
            ui.ApplySnapshot(names,true);ui.Go(Page.Apps);ui.simTime+=.4;ui.Render();
            Require(ui.choices.SequenceEqual(new[]{"Discord","Chrome","Game"})&&ui.AppDetail("Game")=="UDP",
                "shell and idle programs hidden, genuine UDP-only and mixed network apps included");
            ui.ClickTest("some");ui.Render();
            Require(ui.onlySelected&&ui.choices.SequenceEqual(ui.book.Mode.Apps),"click selected count to see saved rules");
            ui.ClickTest("some");ui.Render();
            Require(ui.view==AppView.Network&&!ui.book.Mode.All&&ui.book.Mode.Apps.Count==2,"click again to return to live list without changing routing");
            ui.Search("Explorer");ui.Render();
            Require(ui.choices.Count==0&&!ui.hits.Any(h=>h.Key.StartsWith("app-")),"no search bypass for Windows Explorer");
            ui.SearchDone();ui.Render();
            ui.ClickTest("app-Chrome");ui.Render();
            var newer=new Catalog();newer.Add("Chrome",4,false);newer.Add("Aardvark",3,false);newer.Add("Discord",2,true);
            ui.ApplySnapshot(newer,false);
            Require(ui.choices.SequenceEqual(new[]{"Discord","Chrome","Aardvark"})&&ui.book.Mode.Selected("Chrome"),
                "refresh keeps existing order and appends newly detected applications");
            ui.simTime+=3;ui.PickFilter(2);ui.Snap(Path.Combine(output,"Recent"));
            Require(ui.choices.Contains("Game")&&!ui.choices.Contains("Chrome")&&!ui.choices.Contains("chrome"),"recent apps keep the newest EXE casing, separate from connected apps");
            ui.simTime+=121;ui.ApplySnapshot(newer,false);ui.Render();
            Require(ui.choices.Count==0,"recent entries expire after two minutes");
            ui.PickFilter(0);ui.ApplySnapshot(new Catalog(),false);ui.Snap(Path.Combine(output,"NetworkEmpty"));
            Require(ui.choices.Count==0&&ui.book.Mode.Selected("Chrome"),"losing a connection never removes a routing rule");
            ui.ClickTest("myRules");ui.Snap(Path.Combine(output,"Rules"));
            Require(ui.choices.Count==3&&ui.AppDetail("Chrome")=="—","offline rules editable even with an empty network view");
            ui.ClickTest("app-Chrome");ui.Render();
            Require(!ui.book.Mode.Selected("Chrome")&&ui.choices.Count==2,"offline rule can be removed independently");
            ui.AddPrograms(new[]{@"C:\Example\Closed.exe"});ui.Render();
            Require(ui.onlySelected&&ui.choices.Contains("Closed")&&ui.book.Mode.Selected("Closed"),"manual addition immediately visible under My rules");
            ui.PickFilter(0);ui.Search("Closed");
            Require(ui.choices.Count==0,"inactive manual rules do not leak into network search");
            ui.SearchDone();ui.ApplySnapshot(names,true);ui.Render();
            var down=new MouseEventArgs(MouseButtons.Left,1,(int)(99*ui.scale),(int)(290*ui.scale),0);
            ui.OnMouseDown(down);
            var swap=new Catalog();swap.Add("Discord",1,false);swap.Add("Other",1,false);
            ui.ApplySnapshot(swap,false);ui.Render();ui.OnMouseUp(down);
            Require(!ui.book.Mode.Selected("Other")&&!ui.book.Mode.Selected("Chrome"),"changing the row under a held mouse button cannot select a different program");
        }
    }
}
}
