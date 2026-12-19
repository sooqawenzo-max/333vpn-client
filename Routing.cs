using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text.RegularExpressions;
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
    internal D Routes(){
        Validate(true);
        var rules=new List<D>{
            Config.Obj("inboundTag",new[]{"local"},"outboundTag","vless")
        };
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
internal sealed class Catalog {
    internal readonly List<string> Names;
    internal readonly HashSet<string> Background;
    internal Catalog(IEnumerable<string> visible,IEnumerable<string> hidden){
        var names=new HashSet<string>(visible,StringComparer.OrdinalIgnoreCase);
        Background=new HashSet<string>(hidden,StringComparer.OrdinalIgnoreCase);
        Background.ExceptWith(names);
        Names=names.OrderBy(x=>x,StringComparer.CurrentCultureIgnoreCase)
            .Concat(Background.OrderBy(x=>x,StringComparer.CurrentCultureIgnoreCase)).ToList();
    }
    internal static Catalog Running(){
        var visible=new List<string>();
        var hidden=new List<string>();
        int session;
        using(var me=Process.GetCurrentProcess())session=me.SessionId;
        foreach(var p in Process.GetProcesses())using(p){
            try{
                if(p.SessionId!=session||p.HasExited)continue;
                string name=p.ProcessName;
                if(!Policy.Valid(name))continue;
                try{var module=p.MainModule;if(module!=null)name=Policy.Name(module.FileName)??name;}catch(System.ComponentModel.Win32Exception){}
                if(!Policy.Valid(name))continue;
                if(p.MainWindowHandle!=IntPtr.Zero)visible.Add(name);
                else hidden.Add(name);
            }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}catch(NotSupportedException){}
        }
        return new Catalog(visible,hidden);
    }
}
}
