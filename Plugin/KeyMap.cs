using System;
using System.Linq;
using System.Collections.Generic;
namespace ShiftLab {
 internal sealed class KeyMap {
    internal const int Neutral=11; // Append to preserve the existing preference indices.
    internal static readonly string[] Labels={"Reverse","Gear 1","Gear 2","Gear 3","Gear 4","Gear 5","Gear 6","Gear 7","","Push • downshift","Pull • upshift","Neutral"};
    internal static readonly int[] Defaults={57,49,50,51,52,53,54,55,0,219,221,48};
    internal readonly int[] Codes;
    internal KeyMap(int[] codes=null){Codes=(int[])(codes??Defaults).Clone();}
    // Store physical Windows virtual keys. OEM characters vary by keyboard layout.
    static readonly Dictionary<int,string> Extra=new Dictionary<int,string>{
        {8,"Backspace"},{9,"Tab"},{13,"Enter"},{32,"Space"},
        {33,"Page Up"},{34,"Page Down"},{35,"End"},{36,"Home"},
        {37,"Left"},{38,"Up"},{39,"Right"},{40,"Down"},{45,"Insert"},{46,"Delete"},
        {106,"Num *"},{107,"Num +"},{109,"Num -"},{110,"Num decimal"},{111,"Num /"},
        {186,"OEM 1"},{187,"OEM Plus"},{188,"OEM Comma"},{189,"OEM Minus"},
        {190,"OEM Period"},{191,"OEM 2"},{192,"OEM 3"},{219,"OEM 4"},
        {220,"OEM 5"},{221,"OEM 6"},{222,"OEM 7"},{223,"OEM 8"},{226,"OEM 102"}
    };
    internal static bool Extended(int n)=>(n>=33&&n<=40)||n==45||n==46||n==111;
    internal static bool Valid(int n)=>Extra.ContainsKey(n)||(n>=48&&n<=57)||(n>=65&&n<=90)||(n>=96&&n<=105)||(n>=112&&n<=135);
    internal static string Name(int n)=>n==0?"Unassigned":Extra.TryGetValue(n,out string name)?name:n>=112?"F"+(n-111):n>=96?"Num "+(n-96):((char)n).ToString();
    internal static int Code(string key){
        int index=Array.FindIndex(Names,x=>x==key);
        if(index<=0)throw new ArgumentException("Invalid gear key");
        return index;
    }
    static readonly string[] Names=Enumerable.Range(0,256).Select(n=>Valid(n)?Name(n):null).ToArray();
    internal string this[int i]=>Names[Codes[i]]??"";
    static bool Sequential(int i)=>i==9||i==10;
    internal static string Error(int[] c){
        if(c.Length!=Defaults.Length||c.Any(n=>n!=0&&!Valid(n)))return "Choose one supported key without modifiers.";
        for(int i=0;i<c.Length;i++)for(int j=0;j<i;j++)
            if(c[i]!=0&&Sequential(i)==Sequential(j)&&c[i]==c[j])return Labels[i]+" and "+Labels[j]+" both use "+Name(c[i])+".";
        return "";
    }
    internal static KeyMap Load(Preferences prefs){
        var c=new KeyMap().Codes;
        const string old="ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        int down=prefs.Get("seqDown",25,0,35),up=prefs.Get("seqUp",0,0,35);
        if(down!=25||up!=0){c[9]=old[down];c[10]=old[up];}
        // Explicitly saved maps, including an old saved default, take priority.
        if(prefs.Get("binding0",-1,0,255)>=0)c[Neutral]=0;
        for(int i=0;i<c.Length;i++)if(i!=8)c[i]=prefs.Get("binding"+i,c[i],0,255);
        // A damaged global map must never route two gears to the same key.
        return Error(c)==""?new KeyMap(c):new KeyMap();
    }
 }
}
