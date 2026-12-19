using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using D=System.Collections.Generic.Dictionary<string,object>;

namespace Three {
public sealed class Policy {
    public bool All=false;
    public List<string> Apps=new List<string>();
    public const int Limit=80;
    internal static readonly string[] Reserved={"333","xray","system","idle","svchost","lsass","csrss","wininit","services","winlogon","smss","dwm","registry","fontdrvhost","sihost","memory compression","secure system"};
    internal static bool Valid(string s) {
        return !String.IsNullOrWhiteSpace(s)&&s.Length<=150&&s.Trim()==s&&s!="."&&s!=".."&&
            !s.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&s.IndexOfAny(Path.GetInvalidFileNameChars())<0&&
            !s.Any(Char.IsControl)&&!Reserved.Contains(s,StringComparer.OrdinalIgnoreCase);
    }
    internal static string Name(string file){
        if(String.IsNullOrWhiteSpace(file)||!file.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))return null;
        string stem=Path.GetFileNameWithoutExtension(file);
        return Valid(stem)?stem:null;
    }
    internal bool Selected(string name){return Apps.Contains(name,StringComparer.OrdinalIgnoreCase);}
    internal bool SameNames(List<string> other){
        if(other==null||Apps.Count!=other.Count)return false;
        if(Apps.SequenceEqual(other,StringComparer.OrdinalIgnoreCase))return true;
        return new HashSet<string>(Apps,StringComparer.OrdinalIgnoreCase).SetEquals(other);
    }
    internal bool Same(Policy other){
        return other!=null&&All==other.All&&(All||SameNames(other.Apps));
    }
    internal bool Ready { get {return All||Apps.Count>0;} }
    internal void Validate(bool starting){
        if(Apps==null||Apps.Count>Limit||Apps.Any(x=>!Valid(x)))throw new Problem("Проверь список программ.");
        Apps=Apps.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if(starting&&!Ready)throw new Problem("Выбери программу для VPN.");
    }
    internal string[] Matches(){
        // Process matching in the bundled core is case-sensitive. Preserve the EXE's actual case.
        return Apps.SelectMany(s=>new[]{s,s.ToLowerInvariant(),s.ToUpperInvariant(),s+".EXE"}).Distinct(StringComparer.Ordinal).ToArray();
    }
    internal D Routes(bool tunnelDns=false){
        Validate(true);
        var rules=new List<D>{
            Config.Obj("inboundTag",new[]{"local"},"outboundTag","vless")
        };
        // Windows resolves names for many different apps in the DNS Client service.
        // Match only the resolvers assigned to 333, before testing the owning EXE.
        if(tunnelDns){
            rules.Add(Config.Obj("inboundTag",new[]{"resolver"},"outboundTag","vless"));
            rules.Add(Config.Obj("inboundTag",new[]{"vpn"},"network","tcp,udp","ip",Config.Resolvers,
                "port","53","outboundTag","dns"));
        }
        if(!All)rules.Add(Config.Obj("inboundTag",new[]{"vpn"},"network","tcp,udp","process",Matches(),"outboundTag","vless"));
        rules.Add(Config.Obj("inboundTag",new[]{"vpn"},"outboundTag",All?"vless":"direct"));
        return Config.Obj("domainStrategy","AsIs","rules",rules);
    }
    internal bool Toggle(string name){
        if(!Valid(name))return false;
        int n=Apps.FindIndex(s=>String.Equals(s,name,StringComparison.OrdinalIgnoreCase));
        if(n>=0)Apps.RemoveAt(n);
        else if(Apps.Count<Limit)Apps.Add(name);
        else return false;
        return true;
    }
    internal Policy Copy(){return new Policy{All=All,Apps=new List<string>(Apps)};}
}
internal sealed class StartRequest {
    public string Password {get;set;}
    public Node Server {get;set;}
    public Policy Mode {get;set;}
}
}
