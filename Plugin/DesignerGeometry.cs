// Diagram units. The native sequential thresholds are measured from centre.
namespace ShiftLab {
 internal static class DesignerGeometry {
    internal const double Mid=250,HMid=Mid+20,ZoneX=525,SeqX=408,Range=164;
    internal const double ThrowX=268,PointX=554;
    internal const double ColumnX=652,ColumnWidth=150,PositionY=60,DepthX=88;
    internal const double TrackLeft=144,TrackWidth=326,TrackCentre=TrackLeft+TrackWidth/2;
    // The measurement includes the outer slot walls. Device travel still uses rail centres.
    // Same limits as SlotPattern. Gate width scales X only, leaving at least
    // ten percent of the column spacing for the divider.
    internal static double GateLimit(double width,int columns)=>
        System.Math.Min(120,4.5*width/System.Math.Max(1,columns-1));
    internal static double HalfSlot(double width,int columns,double gate=100)=>
        TrackWidth*.001*System.Math.Min(gate,GateLimit(width,columns));
    internal static int LegacyZone(double width,int columns)=>
        (int)System.Math.Round(System.Math.Min(100,GateLimit(width,columns))*.2,System.MidpointRounding.AwayFromZero);
    internal static double OuterEdge(double width,double position,int columns,int side,double gate=100)=>
        Centre(width,position)+side*(TrackWidth*width/200+HalfSlot(width,columns,gate));
    internal static double SecondGate(Layout pattern,double width,double position)=>
        Centre(width,position)+TrackWidth*width*.01*((pattern.Slots.IndexOf('2')/2)/(double)(pattern.Slots.Length/2-1)-.5);
    internal static double GateY(double depth)=>HMid+Stroke(depth)+55;
    internal static double Home(Options o,double bias){
        string slots=Layout.All[o.layout].Slots;
        double rail=(slots.IndexOf('3')/2)/(double)(slots.Length/2-1);
        double fraction=System.Math.Max(0,System.Math.Min(1,rail+bias*.01));
        return Centre(o.width,o.position)+TrackWidth*o.width*.01*(fraction-.5);
    }
    internal static double Stroke(double travel)=>Range*travel/100;
    internal static double Shift(double travel,double size)=>Stroke(travel)*(100-size)/100;
    internal static double Reset(double travel,double size,double reset)=>Shift(travel,size)*reset/100;
    internal static double Spare(double width)=>TrackWidth*(100-width)/100;
    internal static double Centre(double width,double position)=>TrackCentre+Spare(width)*(position-50)/100;
 }
}
