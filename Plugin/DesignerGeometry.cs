// Diagram units. The native sequential thresholds are measured from centre.
namespace ShiftLab {
 internal static class DesignerGeometry {
    internal const double Mid=250,HMid=Mid+20,ZoneX=513,SeqX=408,Range=164;
    internal const double ThrowX=268,PointX=554;
    internal const double ColumnX=652,ColumnWidth=150,PositionY=60,DepthX=100;
    internal const double TrackLeft=144,TrackWidth=326,TrackCentre=TrackLeft+TrackWidth/2;
    // The measurement includes the outer slot walls. Device travel still uses rail centres.
    internal static double HalfSlot(double width,int columns)=>
        System.Math.Min(24,TrackWidth*width*.01/(columns-1)*.28);
    internal static double OuterEdge(double width,double position,int columns,int side)=>
        Centre(width,position)+side*(TrackWidth*width/200+HalfSlot(width,columns));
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
