// Diagram units. The native sequential thresholds are measured from centre.
namespace ShiftLab {
 internal static class DesignerGeometry {
    internal const double Mid=250,SeqX=408,Range=164;
    internal const double ThrowX=268,PointX=554;
    internal const double ColumnX=652,ColumnWidth=150,PositionY=458;
    internal static double Stroke(double travel)=>Range*travel/100;
    internal static double Shift(double travel,double size)=>Stroke(travel)*(100-size)/100;
    internal static double Reset(double travel,double size,double reset)=>Shift(travel,size)*reset/100;
    internal static double Spare(double width)=>326*(100-width)/100;
    internal static double Centre(double width,double position)=>297+Spare(width)*(position-50)/100;
 }
}
