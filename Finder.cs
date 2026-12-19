using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;

namespace Three {
internal static class Finder {
    const string russian="ёйцукенгшщзхъфывапролджэячсмитьбю";
    const string english="\u0060qwertyuiop[]asdfghjkl;'zxcvbnm,.";
    static readonly Dictionary<string,string> labels=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
        {"discord","дискорд дс голос"}, {"discordptb","дискорд дс птб"}, {"discordcanary","дискорд дс канарейка"},
        {"telegram","телеграм телега тг"}, {"ayugram","телеграм аюграм тг"}, {"steam","стим"},
        {"steamwebhelper","стим браузер"}, {"csgo","ксго кс го контр страйк"}, {"cs2","кс2 кс 2 контр страйк"},
        {"chrome","гугл хром браузер"}, {"msedge","эдж браузер"}, {"firefox","файрфокс мозилла браузер"},
        {"opera","опера браузер"}, {"spotify","спотифай музыка"}, {"brave","брейв браузер"},
        {"whatsapp","ватсап"}, {"obs64","обс запись"}, {"browser","яндекс браузер"}
    };
    internal static string Layout(string input){
        var result=new StringBuilder(input.Length);
        foreach(char c in input.ToLowerInvariant()){
            int r=russian.IndexOf(c),e=english.IndexOf(c);
            result.Append(r>=0?english[r]:e>=0?russian[e]:c);
        }
        return result.ToString();
    }
    internal static bool Has(string text,string query){
        return text.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0;
    }
    static int Rank(string name,string query,string alternate){
        var exe=name+".exe";
        if(name.Equals(query,StringComparison.OrdinalIgnoreCase)||exe.Equals(query,StringComparison.OrdinalIgnoreCase))return 0;
        if(name.StartsWith(query,StringComparison.OrdinalIgnoreCase))return 1;
        if(Has(exe,query))return 2;
        if(name.StartsWith(alternate,StringComparison.OrdinalIgnoreCase))return 3;
        if(Has(exe,alternate))return 4;
        string extra;
        if(labels.TryGetValue(name,out extra)&&(Has(extra,query)||Has(extra,alternate)))return 5;
        return 6;
    }
    internal static List<string> Apps(Policy mode,IEnumerable<string> catalog,string input,bool onlySelected){
        var all=mode.Apps.Concat(onlySelected?Enumerable.Empty<string>():catalog).Distinct(StringComparer.OrdinalIgnoreCase);
        string q=input.Trim();
        if(q=="")return all.ToList();
        string alt=Layout(q);
        return all.Select(n=>new{Name=n,Order=Rank(n,q,alt)}).Where(x=>x.Order<6)
            .OrderBy(x=>x.Order).Select(x=>x.Name).ToList();
    }
    internal static List<int> Locations(Book book,Health health,bool reveal,string input){
        var all=Enumerable.Range(0,book.Nodes.Count).Where(i=>reveal||!health.Hidden.Contains(i));
        string q=input.Trim();
        if(q.Length!=0){
            string alt=Layout(q);
            all=all.Where(i=>{
                string n=book.Nodes[i].Name;
                string title=n+" "+Names.Title(n)+" "+Names.Code(n,i);
                return Has(title,q)||Has(title,alt);
            });
        }
        var pins=book.Prefs.Pins;
        if(pins.Count==0)return all.ToList();
        var map=pins.Select((i,k)=>new{Index=i,Order=k}).ToDictionary(p=>p.Index,p=>p.Order);
        return all.OrderBy(i=>map.ContainsKey(i)?map[i]:Int32.MaxValue).ToList();
    }
}
}
