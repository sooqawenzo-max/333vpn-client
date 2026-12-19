using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
namespace Three {
internal sealed class Reading {
    internal readonly int Web,Discord;
    internal readonly DateTime At;
    internal Reading(int web,int discord,DateTime timestamp){
        Web=web;Discord=discord;At=timestamp;
    }
    internal bool Works {get{return Web>0||Discord>0;}}
    internal int Value(bool discord){return discord?Discord:Web;}
}
internal sealed class Health {
    internal const int Capacity=24;
    internal readonly HashSet<int> Hidden=new HashSet<int>();
    internal readonly HashSet<int> Pending=new HashSet<int>();
    readonly Dictionary<int,List<Reading>> samples=new Dictionary<int,List<Reading>>();
    static readonly Reading[] empty=new Reading[0];
    internal IList<Reading> History(int index){
        List<Reading> data;
        if(samples.TryGetValue(index,out data))return data;
        return empty;
    }
    internal Reading Last(int index){
        var log=History(index);
        return log.Count==0?null:log[log.Count-1];
    }
    internal int Ms(int index,bool discord=false){
        var last=Last(index);return last==null?0:last.Value(discord);
    }
    internal bool Available(int index){
        var last=Last(index);return last!=null&&last.Works;
    }
    internal int AvailableCount {get{return samples.Values.Count(s=>s.Count>0&&s[s.Count-1].Works);}}
    internal void Record(int index,Probe result,DateTime? at=null){
        List<Reading> data;
        if(!samples.TryGetValue(index,out data))samples.Add(index,data=new List<Reading>(Capacity));
        if(data.Count>=Capacity)data.RemoveAt(0);
        var value=new Reading(result.First,result.Discord,at??DateTime.UtcNow);
        data.Add(value);
        if(value.Works)Hidden.Remove(index);
    }
    internal static int Median(IEnumerable<int> numbers){
        var a=numbers.Where(n=>n>0).OrderBy(n=>n).ToArray();
        if(a.Length==0)return -1;
        return (int)(((long)a[a.Length/2]+a[(a.Length-1)/2])/2);
    }
    // Only compare recent answers for the requested service. Record failures separately
    // so a fast response from a different service can never win by mistake.
    internal int Fastest(bool discord,DateTime now){
        var earliest=now.AddMinutes(-10);
        int best=-1;long minimum=long.MaxValue;
        foreach(var entry in samples.OrderBy(p=>p.Key)){
            if(Hidden.Contains(entry.Key)||Pending.Contains(entry.Key))continue;
            var last=entry.Value.Last();
            if(last.At<earliest||last.At>now.AddSeconds(30)||last.Value(discord)<=0)continue;
            var recent=entry.Value.AsEnumerable().Reverse().Where(r=>r.At>=earliest)
                .Take(3).Select(r=>r.Value(discord)).ToArray();
            int median=Median(recent);
            long score=(long)median+recent.Count(n=>n<1)*1000L;
            if(score<minimum){minimum=score;best=entry.Key;}
        }
        return best;
    }
    internal int Best(int current,bool discord=false){
        if(!Hidden.Contains(current))return current;
        var now=DateTime.UtcNow;
        int i=Fastest(discord,now);
        if(i<0)i=Fastest(!discord,now);
        if(i<0)i=samples.Keys.Where(k=>Available(k)&&!Hidden.Contains(k)).OrderBy(k=>k).DefaultIfEmpty(current).First();
        return i;
    }
    internal void Finish(int count){
        Hidden.Clear();
        if(AvailableCount==0)return;
        for(int i=0;i<count;i++)if(Last(i)!=null&&!Available(i))Hidden.Add(i);
    }
    internal async Task Scan(int count,Func<int,CancellationToken,Task<Probe>> probe,
        Action<int> progress,CancellationToken cancel,int delay=700){
        int n=0,done=0;
        var failures=new HashSet<int>();
        var gate=new object();
        Func<Task> runner=async()=>{
            while(true){
                cancel.ThrowIfCancellationRequested();
                int index;
                lock(gate){
                    if(n>=count)return;
                    index=n++;Pending.Add(index);progress(done);
                }
                try{
                    var result=await probe(index,cancel);
                    if(!result.Ok){
                        await Task.Delay(delay,cancel);
                        result=await probe(index,cancel);
                    }
                    cancel.ThrowIfCancellationRequested();
                    lock(gate){
                        Record(index,result);
                        if(!result.Ok)failures.Add(index);
                    }
                }finally{lock(gate)Pending.Remove(index);}
                lock(gate)progress(++done);
            }
        };
        // Show successful results as soon as they arrive. Only a completed scan
        // can hide a server, and a total outage keeps all locations visible.
        await Task.WhenAll(runner(),runner(),runner());
        cancel.ThrowIfCancellationRequested();
        // Use only results from this run, even if other measurements exist.
        Hidden.Clear();
        if(failures.Count<count)Hidden.UnionWith(failures);
    }
}
internal static class Names {
    static readonly string[][] aliases={
        new[]{"Finland","Финляндия","FI"},new[]{"Estonia","Эстония","EE"},
        new[]{"Germany","Германия","DE"},new[]{"Netherlands","Нидерланды","NL"},
        new[]{"Kazakhstan","Казахстан","KZ"},new[]{"Serbia","Сербия","RS"},
        new[]{"USA","США","US"},new[]{"Poland","Польша","PL"},
        new[]{"Turkey","Турция","TR"},new[]{"United Kingdom","Британия","GB"},
        new[]{"France","Франция","FR"},new[]{"Sweden","Швеция","SE"},
        new[]{"Russia","Россия","RU"},new[]{"Japan","Япония","JP"},
        new[]{"Canada","Канада","CA"},new[]{"United States","США","US"}
    };
    static string Plain(string name){
        var s=Regex.Replace(name??"", @"[\p{Cs}\p{So}\p{Cf}\uFE0F]","").Trim();
        return String.IsNullOrEmpty(s)?"VLESS":s;
    }
    internal static string Title(string name){
        string s=Plain(name);
        foreach(var a in aliases)if(String.Equals(a[0],s,StringComparison.OrdinalIgnoreCase))return a[1];
        return s;
    }
    internal static string Code(string name,int index){
        // Read the two regional indicators even if the OS has no flag emoji font.
        for(int j=0;name!=null&&j+3<name.Length;j++){
            if(name[j]!='\ud83c'||name[j+2]!='\ud83c')continue;
            int a=name[j+1]-'\udde6',b=name[j+3]-'\udde6';
            if(a>=0&&a<26&&b>=0&&b<26)return new String(new[]{(char)('A'+a),(char)('A'+b)});
        }
        string s=Plain(name);
        if(s.Length>=4&&s[0]=='['&&s[3]==']')s=s.Substring(1);
        if(s.Length>=2&&s[0]>='A'&&s[0]<='Z'&&s[1]>='A'&&s[1]<='Z'&&(s.Length==2||!Char.IsLetter(s[2])))
            return s.Substring(0,2);
        foreach(var a in aliases)
            if(s.StartsWith(a[0],StringComparison.OrdinalIgnoreCase)||s.StartsWith(a[1],StringComparison.OrdinalIgnoreCase))return a[2];
        return (index+1).ToString("00");
    }
}
}
