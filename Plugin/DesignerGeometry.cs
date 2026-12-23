// Diagram units. The native sequential thresholds are measured from centre.
namespace ShiftLab {
 internal static class DesignerGeometry {
    internal const double Mid=250,ZoneX=513,SeqX=408,Range=164;
    internal const double ThrowX=268,PointX=554;
    internal const double ColumnX=652,ColumnWidth=150,PositionY=458;
    internal const double TrackLeft=134,TrackWidth=326;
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
    internal static double Centre(double width,double position)=>297+Spare(width)*(position-50)/100;
 }
}
