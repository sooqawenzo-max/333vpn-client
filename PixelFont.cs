using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Drawing.Imaging;

namespace Three {
// Original bitmap face. Each pair is one row, with two extra rows for descenders.
internal static class PixelFont {
    sealed class Glyph {
        internal readonly int[] Rows;
        internal readonly int Width;
        internal Glyph(string bytes){
            Rows=Enumerable.Range(0,bytes.Length/2).Select(i=>Int32.Parse(bytes.Substring(i*2,2),NumberStyles.HexNumber,CultureInfo.InvariantCulture)).ToArray();
            int bits=Rows.Aggregate(0,(a,b)=>a|b);
            while(bits>0){Width++;bits>>=1;}
            if(Width==0)Width=3;
        }
    }
    static readonly Dictionary<char,Glyph> glyphs=new Dictionary<char,Glyph>();
    static void Add(string chars,string rows){
        var glyph=new Glyph(rows);
        foreach(char c in chars)glyphs.Add(c,glyph);
    }
    static PixelFont(){
        Add(" ","00"); Add("0","0e11131519110e"); Add("1","02060202020207");
        Add("2","0e11010204081f"); Add("3","1f01020e01110e"); Add("4","02060a121f0202");
        Add("5","1f101e0101110e"); Add("6","0608101e11110e"); Add("7","1f010204080808");
        Add("8","0e11110e11110e"); Add("9","0e11110f01020c");
        Add("AА","0e11111f111111"); Add("BВ","1e11111e11111e"); Add("CС","0f10101010100f");
        Add("D","1e11111111111e"); Add("EЕ","1f10101e10101f"); Add("F","1f10101e101010");
        Add("G","0f10101711110f"); Add("HН","1111111f111111"); Add("I","07020202020207");
        Add("J","0701010101110e"); Add("KК","11121418141211"); Add("L","1010101010101f");
        Add("MМ","111b1515111111"); Add("N","11111915131111"); Add("OО","0e11111111110e");
        Add("PР","1e11111e101010"); Add("Q","0e11111115120d"); Add("R","1e11111e141211");
        Add("S","0f10100e01011e"); Add("TТ","1f040404040404"); Add("U","1111111111110e");
        Add("V","11111111110a04"); Add("W","1111111515150a"); Add("XХ","11110a040a1111");
        Add("Y","11110a04040404"); Add("Z","1f01020408101f");
        Add("Б","1f10101e11111e"); Add("Г","1f101010101010"); Add("Д","0e0a0a0a0a121f11");
        Add("Ё","0a001f101e101f"); Add("Ж","49492a1c2a4949"); Add("З","1e01010e01011e");
        Add("И","11111315191111"); Add("Й","0a041113151911"); Add("Л","0f090909091111");
        Add("П","1f111111111111"); Add("У","1111110f01011e"); Add("Ф","041f1515151f04");
        Add("Ц","1212121212121f01"); Add("Ч","1111110f010101"); Add("Ш","1515151515151f");
        Add("Щ","2a2a2a2a2a2a3f01"); Add("Ъ","1808080e09090e"); Add("Ы","1111111d15151d");
        Add("Ь","1010101e11111e"); Add("Э","1e01010f01011e"); Add("Ю","4e51517151514e");
        Add("Я","0f11110f050911");
        Add("aа","00000e010f110f"); Add("b","10101e1111111e"); Add("cс","00000f1010100f");
        Add("d","01010f1111110f"); Add("eе","00000e111f100f"); Add("f","0304040e040404");
        Add("g","00000f1111110f010e"); Add("h","10101e11111111"); Add("i","01000101010101");
        Add("j","010001010101010106"); Add("k","101011121c1211"); Add("l","02020202020201");
        Add("m","00001a15151515"); Add("n","00001e11111111"); Add("oо","00000e1111110e");
        Add("pр","00001e1111111e1010"); Add("q","00000f1111110f0101"); Add("r","00000b0c080808");
        Add("s","00000f100e011e"); Add("t","04040e04040403"); Add("u","0000111111110f");
        Add("v","00001111110a04"); Add("w","0000111115150a"); Add("xх","0000110a040a11");
        Add("yу","0000111111110f010e"); Add("z","00001f0204081f");
        Add("б","030c101e11110e"); Add("в","00001e111e111e"); Add("г","00000f08080808");
        Add("д","00000e0a0a121f11"); Add("ё","0a000e111f100f"); Add("ж","0000492a1c2a49");
        Add("з","00001e010e011e"); Add("и","00001113151911"); Add("й","0a041113151911");
        Add("к","000011121c1211"); Add("л","00000f09090911"); Add("м","0000111b151111");
        Add("н","000011111f1111"); Add("п","00001f11111111"); Add("т","00001f04040404");
        Add("ф","04040e1515150e0404"); Add("ц","0000121212121f01"); Add("ч","000011110f0101");
        Add("ш","0000151515151f"); Add("щ","00002a2a2a2a3f01"); Add("ъ","000018080e090e");
        Add("ы","000011111d151d"); Add("ь","000010101e111e"); Add("э","00001e010f011e");
        Add("ю","00004e5171514e"); Add("я","00000f110f0911");
        Add(".","00000000000001"); Add(",","0000000000030102"); Add(":","00000100000100");
        Add("!","01010101010001"); Add("?","0e110102040004"); Add("%","18190204081303");
        Add("/","01010204081010"); Add("\\","10100804020101"); Add("«","0000050a140a05");
        Add("»","0000140a050a14"); Add("-","0000000f000000"); Add("—","0000007f000000");
        Add("·","00000001000000"); Add("(","01020404040201"); Add(")","04020101010204");
        Add("[","03020202020203"); Add("]","03010101010103"); Add("+","0004041f040400");
        Add("_","0000000000001f"); Add("…","00000000000015"); Add("#","0a0a1f0a1f0a0a");
        Add("=","00001f001f0000"); Add("|","01010101010101"); Add("\"","05050000000000");
        Add("№","444a6a54565c44"); Add("@","0e11151717100e"); Add("&","0c12140c15120d");
        Add("*","00150e1f0e1500"); Add("'’","01010100000000"); Add(";","0000010000010102");
        Add("<","01020408040201"); Add(">","08040201020408"); Add("~","00000916000000");
        Add("$","040f140e051e04"); Add("^","040a1100000000"); Add("–","0000001f000000");
        Add("І","07020202020207");Add("і","01000101010101");Add("Ї","05070202020207");
        Add("ї","05000202020202");Add("Є","0e11101e10110e");Add("є","00000e101e100e");
        Add("Ґ","011f1010101010");Add("ґ","0000010f080808");Add("Ў","0a0011110f010e");
        Add("ў","0a001111110f010e");Add("ß","0c12121c12121c");Add("ı","00000101010101");
        Add("Ł","1012161c18101f");Add("ł","01010301030101");Add("Ø","0e11131519110e");Add("ø","00000f1315191e");
        Add("Ä","0a000e111f1111");Add("Ö","0a000e1111110e");Add("Ü","0a00111111110e");
        Add("ä","0a000e010f110f");Add("ö","0a000e1111110e");Add("ü","0a00111111110f");
        Add("°","02050200000000");Add("‑‐","0000000f000000");Add("\u00a0","00");Add("×","00110a040a1100");
        for(int c=0xC0;c<=0x17F;c++){
            if(glyphs.ContainsKey((char)c))continue;
            string baseForm=((char)c).ToString().Normalize(System.Text.NormalizationForm.FormD);
            Glyph basic;
            if(baseForm.Length>1&&glyphs.TryGetValue(baseForm[0],out basic))glyphs.Add((char)c,basic);
        }
    }
    static Glyph Get(char c){Glyph g;return glyphs.TryGetValue(c,out g)?g:glyphs['?'];}
    internal static bool Covers(string text){return text.All(c=>glyphs.ContainsKey(c)||c=='\n'||c=='\r');}
    internal static int Width(string s,int scale,int gap=1){
        if(s.Length==0)return 0;
        int width=-gap;
        foreach(char c in s)width+=Get(c).Width+gap;
        return width*scale;
    }
    // Keep a bounded set of frequently redrawn monochrome labels on the UI thread.
    // The main window and preview renderer both use the same integer coordinates.
    [ThreadStatic] static Dictionary<string,Bitmap> cached;
    [ThreadStatic] static Queue<string> order;
    internal static void Clear(){
        if(cached==null)return;
        foreach(Bitmap b in cached.Values)b.Dispose();
        cached.Clear();order.Clear();
    }
    internal static void Draw(Graphics g,string text,int x,int y,int size,Brush brush,int gap=1,int bold=0){
        if(text.Length==0)return;
        if(text.Length>70||gap!=1||bold>1||size<1||size>4||(brush!=Brushes.Black&&brush!=Brushes.White)){
            Raster(g,text,x,y,size,brush,gap,bold);return;
        }
        if(cached==null){cached=new Dictionary<string,Bitmap>(StringComparer.Ordinal);order=new Queue<string>();}
        string key=(char)(size+bold*8+(brush==Brushes.White?16:0))+text;
        Bitmap label;
        if(!cached.TryGetValue(key,out label)){
            if(cached.Count>=192){
                string oldest=order.Dequeue();
                cached[oldest].Dispose();cached.Remove(oldest);
            }
            label=new Bitmap(Width(text,size,gap)+bold,9*size,PixelFormat.Format32bppPArgb);
            using(var canvas=Graphics.FromImage(label))Raster(canvas,text,0,0,size,brush,gap,bold);
            cached.Add(key,label);order.Enqueue(key);
        }
        g.DrawImageUnscaled(label,x,y);
    }
    static void Raster(Graphics g,string text,int x,int y,int size,Brush brush,int gap,int bold){
        foreach(char c in text){
            var letter=Get(c);
            for(int row=0;row<letter.Rows.Length;row++){
                int bits=letter.Rows[row];
                for(int i=0;i<letter.Width;i++)
                    if((bits&(1<<(letter.Width-1-i)))!=0)
                        g.FillRectangle(brush,x+i*size,y+row*size,size+bold,size);
            }
            x+=(letter.Width+gap)*size;
        }
    }
    internal static void Center(Graphics g,string s,int cx,int y,int scale,Brush brush,int gap=1,int bold=0){
        Draw(g,s,cx-(Width(s,scale,gap)+bold)/2,y,scale,brush,gap,bold);
    }
    internal static List<string> Wrap(string text,int limit,int scale){
        var lines=new List<string>();
        foreach(var para in text.Replace("\r","").Split('\n')){
            string line="";
            foreach(string word in para.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries)){
                string next=line.Length==0?word:line+" "+word;
                if(Width(next,scale)<=limit){line=next;continue;}
                if(line.Length>0)lines.Add(line);
                line="";
                foreach(var c in word){
                    if(Width(line+c,scale)>limit){lines.Add(line);line="";}
                    line+=c;
                }
            }
            if(line.Length>0)lines.Add(line);
        }
        return lines;
    }
}
}
