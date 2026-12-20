// BonusFFB PresetPatterns. Paired forward/back positions. X is closed.
namespace ShiftLab {
 internal sealed class Layout {
    // Stable profile IDs. Menu order is independent of storage order.
    internal const int Shared=0,FourR=12,SixR=13,SevenR=14,EightR=15,Seq=16,Classic=17;
    internal static bool HasLock(int id)=>id==FourR||id==Classic||id==SixR||id==EightR;
    internal static int LastH(int id)=>id==Seq?SixR:id;
    internal static bool ReverseRequest(int layout,bool enabled,bool previous,double speed,bool fresh,int threshold){
        if(!HasLock(layout)||!enabled)return false;
        if(!fresh||double.IsNaN(speed)||System.Math.Abs(speed)>=1000)return previous;
        return System.Math.Abs(speed)>=(previous?threshold-4:threshold);
    }
    internal readonly string Name,Slots;
    internal readonly int Wall;
    Layout(string name,string slots,int wall){Name=name;Slots=slots;Wall=wall;}
    public override string ToString()=>Name;
    internal static readonly Layout[] All={
        new Layout("5+R/6","12345R",0),
        new Layout("R+4","RX1234",-1),
        new Layout("R+5","RX12345X",-1),
        new Layout("R+6","RX123456",-1),
        new Layout("R+7","RX1234567X",-1),
        new Layout("R+8","RX12345678",-1),
        new Layout("R over 1+3","R123",0),
        new Layout("R over 1+4","R1234X",0),
        new Layout("R over 1+5","R12345",0),
        new Layout("R over 1+6","R123456X",0),
        new Layout("R over 1+7","R1234567",0),
        new Layout("R over 1+8","R12345678X",0),
        new Layout("4+R","1234XR",1),
        new Layout("6+R","123456XR",1),
        new Layout("7+R","1234567R",1),
        new Layout("8+R","12345678XR",1),
        new Layout("Sequential","-+",0),
        new Layout("5+R","12345R",0)
    };
    internal static readonly Layout[] Menu=BuildMenu();
    static Layout[] BuildMenu(){
        var menu=new Layout[All.Length];
        menu[0]=All[Classic];
        System.Array.Copy(All,0,menu,1,Classic);
        return menu;
    }
 }
}
