using System;
using System.Linq;
using System.Collections.Generic;

namespace Three {
// Stored in the same per-user DPAPI document. A saved group never includes the
// whole-computer mode or a subscription credential.
public sealed class AppGroup {
    public const int MaxGroups=6, MaxName=22;
    public string Name="";
    public List<string> Apps=new List<string>();
    internal static string Label(string name){
        return (name??"").Trim();
    }
    internal bool Valid(){
        Name=Label(Name);
        if(Name.Length<1||Name.Length>MaxName||Name.Any(Char.IsControl)||Name.Contains("://")||
           Apps==null||Apps.Count==0||Apps.Count>Policy.Limit||Apps.Any(s=>!Policy.Valid(s)))return false;
        Apps=Apps.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return true;
    }
    internal AppGroup Copy(){return new AppGroup{Name=Name,Apps=new List<string>(Apps)};}
    internal bool Matches(Policy mode){return !mode.All&&mode.SameNames(Apps);}
}
public sealed class Preferences {
    public bool ChatTest=false;
    public bool AutoScan=true;
    public bool QuietMotion=false;
    public int Scale=0;
    public bool Discord=false;
    public bool MinimizeOnConnect=false;
    public List<int> Pins=new List<int>();
    public List<AppGroup> Groups=new List<AppGroup>();

    internal void Clean(int count){
        if(Scale!=0&&Scale!=85&&Scale!=100&&Scale!=125&&Scale!=150&&Scale!=175&&Scale!=200)Scale=0;
        if(!ChatTest)Discord=false;
        Pins=(Pins??new List<int>()).Where(i=>i>=0&&i<count).Distinct().ToList();
        var labels=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Groups=(Groups??new List<AppGroup>()).Where(g=>g!=null&&g.Valid()&&labels.Add(g.Name))
            .Take(AppGroup.MaxGroups).ToList();
    }
    internal bool Pin(int index){
        if(Pins.Remove(index))return false;
        Pins.Insert(0,index);return true;
    }
    internal Preferences Copy(){
        return new Preferences{Discord=Discord,ChatTest=ChatTest,AutoScan=AutoScan,QuietMotion=QuietMotion,Scale=Scale,MinimizeOnConnect=MinimizeOnConnect,
            Pins=new List<int>(Pins),Groups=Groups.Select(g=>g.Copy()).ToList()};
    }
}
internal static class Transfer {
    // Numeric indexes belong to one edition of a subscription only.
    static int Match(Node previous,List<Node> nodes){
        Func<Node,bool> name=n=>String.Equals(n.Name,previous.Name,StringComparison.OrdinalIgnoreCase);
        Func<Node,bool> address=n=>!String.IsNullOrEmpty(n.Host)&&n.Port==previous.Port&&
            String.Equals(n.Host,previous.Host,StringComparison.OrdinalIgnoreCase);
        int index=nodes.FindIndex(n=>name(n)&&address(n));
        if(index>=0)return index;
        if(nodes.Count(address)==1)return nodes.FindIndex(n=>address(n));
        if(nodes.Count(name)==1)return nodes.FindIndex(n=>name(n));
        return -1;
    }
    internal static void Settings(Book previous,Book next){
        next.Mode=previous.Mode.Copy();
        next.Mtu=previous.Mtu;
        next.Prefs=previous.Prefs.Copy();
        next.Prefs.Pins.Clear();
        if(previous.Nodes.Count==0||next.Nodes.Count==0)return;
        next.Selected=Math.Max(0,Match(previous.Nodes[previous.Selected],next.Nodes));
        foreach(int before in previous.Prefs.Pins){
            int i=Match(previous.Nodes[before],next.Nodes);
            if(i>=0&&!next.Prefs.Pins.Contains(i))next.Prefs.Pins.Add(i);
        }
    }
}
}
