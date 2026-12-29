using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Documents;
namespace ShiftLab {
 internal static class SettingHelp {
    internal static readonly string[] ShapeNames={"Standard","Round","Angled","Dynamic"};
    internal static readonly string[] Shapes={
        "Square entrance. Resistance builds closer to the edges of each opening.",
        "Rounded corners ease the transition between neutral and each gear.",
        "Straight bevels guide the lever into the adjacent gears. The middle 40% of the divider stays flat.",
        "After a gear seats, the opposite entrances favour diagonal shifts. Rest near the centre of neutral to restore symmetrical entrances. Reverse stays unchanged."
    };
    internal static readonly Dictionary<string,string> Copy=new Dictionary<string,string>{
        {"layout","Star layouts to cycle with Toggle Favorites. Choose two to five. Save the profile to remember your stars. Press once to see the current layout, then again to cycle. Pause for 1.5 seconds to apply the preview. On 7+R, push right through the wall in neutral for seventh or reverse. Both remain available at any speed. 4+R, 5+R, 6+R, R+4, R+5 and R+6 support reverse speed lockout. An active pattern change restarts centring. Sequential mode uses push and pull strokes."},
        {"gain","Scales the H-pattern forces together. Start at 5% and increase gradually. Changes apply while driving."},
        {"seqGain","Scales the sequential forces together. Start low and check both directions before increasing."},
        {"pollMs","Delay between active input and force updates. Shorter delays can improve response. Longer delays reduce calls and may improve frame pacing, but very brief movements may be missed. There is usually no reason to change the default."},
        {"reverseLock","Block new reverse selections at speed. On 5+R the lower gate below fifth closes. On layouts with a dedicated reverse column the outer forward gears stay available. An occupied reverse gear stays engaged until withdrawal."},
        {"reverseSpeed","Speed at which reverse locks. The lock releases below the threshold with a small margin to avoid rapid switching."},
        {"speed","On 5+R/6 the bottom-right slot selects reverse below this speed and sixth at or above it. The choice stays latched until neutral. New selections need a valid speed."},
        {"bite","Pedal travel needed to remove clutch pushback, grinding and extra gear retention. Lower values require less pedal travel. Partial pedal travel reduces resistance."},
        {"push","With live clutch data and a nonzero grind setting, resistance builds on entry and grinding continues deeper into the slot. A forced shift sends its key only once the gear seats."},
        {"grind","Controls how strongly the lever vibrates when you try to engage a gear without pressing the clutch far enough."},
        {"grindRpm","Sets how fast the grinding vibration pulses, independently of engine speed. Higher frequencies produce a finer buzz."},
        {"torque","When the clutch pedal is up, torque lock extends the seated gear’s detent towards neutral and increases the spring resistance to pulling out. Pressing the pedal to the clutch threshold restores normal release."},
        {"retention","Sets the base resistance to leaving a seated gear with the clutch pedal released. Higher values extend the holding zone and raise the spring force limit."},
        {"load","Adds retention as you press the throttle, up to the selected number of percentage points at full throttle. Total retention is capped at 100%, so leave some headroom to feel the difference."},
        {"rpm","Sets maximum engine vibration strength. Vibration follows live engine speed and stops when engine data is unavailable."},
        {"hz","Vibration frequency at redline. Pitch follows engine RPM with a 20 Hz minimum while active. If the game supplies no redline, Shift Lab uses 8,000 RPM."},
        {"influence","At 0% the strength stays steady while pitch follows RPM. At 100% the strength also rises in proportion to RPM, reaching the selected strength at redline."},
        {"channel","Drag the amber handle up to widen the neutral zone or down to narrow it. Both sides move equally. Double-click the handle to reset to 35%. The maximum leaves room for the detent."},
        {"gateWidth","Drag either stop beneath second gear to widen or narrow every gate. A narrower gate requires more precision, whilst a wider gate is more forgiving. The gear centres stay fixed. On narrow layouts the spacing limit keeps neighbouring gates separate."},
        {"width","Drag either teal end stop on the top line to resize both sides together. The centre stays fixed until an edge reaches the travel limit. Narrowing it brings the slots closer together and leaves room to move the whole pattern sideways."},
        {"depth","Drag either teal end stop on the vertical line to adjust both sides equally around neutral. Lower values shorten the throw and bring the detents closer to neutral."},
        {"position","Drag the centre dot on the top line sideways to move the whole pattern within unused travel. At 100% width there is no spare travel to shift it."},
        {"centre","Sets the lateral spring strength towards the third gear column plus your lateral offset. Full strength across neutral, fading to zero at the detent."},
        {"longitudinal","Returns the lever to centre if it drifts forward or back. The spring fades through the outer half of neutral and releases at the edge. Set to 0% to turn it off."},
        {"xTrim","Drag the ring to shift the spring centre from the third gear column. Double-click to reset. The orange dot shows the lever. Applies across profiles and to auto-centring."},
        {"detent","Controls how firmly the lever is pulled into gear and held in place once engaged."},
        {"resistance","Controls the effort required to push the lever into gear. Higher values give a firmer, more mechanical shift. Also limits the maximum normal detent force."},
        {"zone","Distance from centre before grinding starts when the clutch pedal is below threshold. Adjust up to 45%. Grinding begins only outside neutral. The red handle marks your setting. Grinding starts beyond both it and neutral."},
        {"size","Sets where the lever begins pulling into gear. Measured from the slot end. Higher values start the pull closer to neutral."},
        {"seqThrow","Total forward or backward lever travel for a sequential shift. Lower values shorten the stroke."},
        {"seqSize","The detent point sets where the click and shift occur. Higher values move this point closer to neutral."},
        {"seqReset","How close to centre the lever must return before another shift. Increase for quicker repeated shifts with less return travel."},
        {"seqCentre","Strength of the fore/aft spring returning the lever to neutral after a stroke."},
        {"seqDetent","Strength of the click at the shift point. At 0% the shift still registers without extra detent pull."},
        {"seqDrag","Resistance before the sequential click. Increase for a heavier push or pull."},
        {"damper","Resists rapid lever movement, like the viscous resistance of gearbox oil. At least 20% is recommended to help reduce oscillation, especially with engine vibration enabled."},
        {"inertia","Resists changes in movement speed. Increase to make the lever feel heavier when starting or reversing travel."},
        {"friction","Adds drag as the lever moves. Increase to reduce a loose or slippery feel."},
        {"Configure keys…","Assign shared keyboard settings for all car profiles. You can edit mappings while forces are active. After changing them, return to neutral before shifting. The same key can serve one H gear and one sequential direction."},
        {"Profile","Save a gearbox setup for each car. Loading a profile also changes the shift pattern. Active forces stop and re-centre automatically. Keep clear."},
        {"mapping","Press one key without modifiers. Letters, digits, F1–F24, punctuation, navigation, Space, Tab, Enter, Backspace and numpad digits and operators are supported. Each mode needs unique keys, but the two modes can share them."},
        {"Restore defaults","Set neutral to 0, reverse to 9, gears to 1–7, downshift to [ and upshift to ]. Choose Save to apply across profiles."}
    };
    internal static void Attach(FrameworkElement control,string id){
        control.ToolTip=new ToolTip{
            Background=new SolidColorBrush(Color.FromRgb(22,38,54)),Foreground=Brushes.White,
            BorderBrush=new SolidColorBrush(Color.FromRgb(68,108,120)),Padding=new Thickness(12,9,12,9),
            Content=new TextBlock{Text=Copy[id],Foreground=Brushes.White,FontSize=16,FontFamily=Host.HelpFont,MaxWidth=315,TextWrapping=TextWrapping.Wrap}};
        ToolTipService.SetInitialShowDelay(control,400);
        ToolTipService.SetShowDuration(control,20000);
        ToolTipService.SetShowOnDisabled(control,true);
    }
    internal static TextBlock Label(TextBlock label,string id){
        label.Inlines.Add(new Run("  ⓘ"){Foreground=new SolidColorBrush(Color.FromRgb(108,201,207)),FontSize=12});
        Attach(label,id);
        return label;
    }
 }
}
