// BonusFFB PresetPatterns. Paired forward/back positions. X is closed.
namespace ShiftLab {
 internal sealed class Layout {
    // Stable profile IDs. Menu order is independent of storage order.
    internal const int Shared=0,FourR=12,SixR=13,SevenR=14,LeftFour=1,LeftFive=2,LeftSix=3,Seq=16,Classic=17;
    internal static bool HasLock(int id)=>id==FourR||id==Classic||id==SixR||id==LeftFour||id==LeftFive||id==LeftSix;
    internal static int LastH(int id)=>id==Seq||!Supported(id)?SixR:id;
    internal static bool ExitConfirmed(bool known,bool detected,System.Func<bool> running)
        => known&&!detected&&!running();
    internal static bool ReverseRequest(int layout,bool enabled,bool previous,double speed,bool fresh,int threshold){
        if(!HasLock(layout)||!enabled)return false;
        if(!fresh||double.IsNaN(speed)||System.Math.Abs(speed)>=1000)return previous;
        return System.Math.Abs(speed)>=(previous?threshold-4:threshold);
    }
    internal readonly string Name,Slots;
    internal readonly int Wall;
    Layout(string name,string slots,int wall){Name=name;Slots=slots;Wall=wall;}
    public override string ToString()=>Name;
    internal static readonly Layout[] All=new Layout[Classic+1];
    internal static readonly Layout[] Menu;
    internal static bool Supported(int id)=>id>=0&&id<All.Length&&All[id]!=null;
    static Layout(){
        All[Shared]=new Layout("5+R/6","12345R",0);
        All[LeftFour]=new Layout("R+4","RX1234",-1);
        All[LeftFive]=new Layout("R+5","RX12345X",-1);
        All[LeftSix]=new Layout("R+6","RX123456",-1);
        All[FourR]=new Layout("4+R","1234XR",1);
        All[SixR]=new Layout("6+R","123456XR",1);
        All[SevenR]=new Layout("7+R","1234567R",1);
        All[Seq]=new Layout("Sequential","-+",0);
        All[Classic]=new Layout("5+R","12345R",0);
        Menu=new[]{All[FourR],All[Classic],All[Shared],All[SixR],All[SevenR],
                   All[LeftFour],All[LeftFive],All[LeftSix],All[Seq]};
    }
 }
}
