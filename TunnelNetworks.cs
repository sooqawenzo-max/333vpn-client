using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Three {
// Picks addresses for the virtual interface. No system routes are added here.
internal static class TunnelNetworks {
    internal struct Prefix {
        readonly byte[] address;
        readonly int bits;
        internal Prefix(IPAddress ip,int length){
            address=ip.GetAddressBytes();
            if(length<0||length>address.Length*8)throw new ArgumentOutOfRangeException("length");
            bits=length;
        }
        internal bool Overlaps(Prefix other){
            if(address.Length!=other.address.Length)return false;
            int count=Math.Min(bits,other.bits);
            for(int i=0;count>0;i++,count-=8){
                int mask=count>=8?255:255<<(8-count);
                if((address[i]&mask)!=(other.address[i]&mask))return false;
            }
            return true;
        }
    }
    internal static string[] Select(IEnumerable<Prefix> networks){
        var used=networks.ToArray();
        string v4=null,v6=null;
        for(int i=0;i<256&&(v4==null||v6==null);i++){
            if(v4==null){
                int subnet=(239+61*i)%256;
                string[] addresses={
                    "172."+(16+((13+i)%16))+"."+subnet+".1",
                    "10."+((209+23*i)%256)+"."+subnet+".1",
                    "192.168."+subnet+".1"
                };
                foreach(string address in addresses){
                    var block=new Prefix(IPAddress.Parse(address),30);
                    if(!used.Any(n=>n.Overlaps(block))){v4=address+"/30";break;}
                }
            }
            if(v6==null){
                string address="fd"+((113+59*i)%256).ToString("x2")+":791e:cc39::1";
                var block=new Prefix(IPAddress.Parse(address),126);
                if(!used.Any(n=>n.Overlaps(block)))v6=address+"/126";
            }
        }
        if(v4==null||v6==null)throw new Problem("Нет свободной подсети для VPN.");
        return new[]{v4,v6};
    }
    internal static string[] ForCurrentMachine(){
        var reserved=new List<Prefix>();
        foreach(var network in NetworkInterface.GetAllNetworkInterfaces()){
            if(network.OperationalStatus!=OperationalStatus.Up||network.NetworkInterfaceType==NetworkInterfaceType.Loopback)continue;
            var properties=network.GetIPProperties();
            foreach(var entry in properties.UnicastAddresses){
                var ip=entry.Address;
                if(ip.AddressFamily!=AddressFamily.InterNetwork&&ip.AddressFamily!=AddressFamily.InterNetworkV6)continue;
                // Skip unusable network prefixes reported on point-to-point adapters.
                int bits=entry.PrefixLength;
                reserved.Add(new Prefix(ip,bits==0?ip.GetAddressBytes().Length*8:bits));
            }
            foreach(var gateway in properties.GatewayAddresses){
                var ip=gateway.Address;
                reserved.Add(new Prefix(ip,ip.GetAddressBytes().Length*8));
            }
        }
        return Select(reserved);
    }
}
}
