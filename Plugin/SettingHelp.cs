using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Documents;
namespace ShiftLab {
 internal static class SettingHelp {
    internal static readonly Dictionary<string,string> Copy=new Dictionary<string,string>{
        {"layout","On 7+R, push right through the wall in neutral for seventh or reverse. Both remain available at any speed. 4+R, 5+R, 6+R, R+4, R+5 and R+6 support reverse speed lockout. An active pattern change restarts centring. Sequential mode uses push and pull strokes."},
        {"gain","Scales the H-pattern forces together. Start at 5% and increase gradually. Changes apply while driving."},
        {"seqGain","Scales the sequential forces together. Start low and check both directions before increasing."},
        {"pollMs","Delay between active input and force updates. The default is 5 ms. Shorter delays can improve response. Longer delays reduce calls and may improve frame pacing, but very brief movements may be missed."},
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
        {"channel","Drag up to widen or down to narrow both sides. Neutral zone sets how far you can move fore or aft while crossing between gates. Increase it if you catch adjacent gates while crossing. Maximum 45%, reduced if necessary to leave room before the detent."},
        {"width","Drag either teal end stop on the top line to resize both sides together. The centre stays fixed until an edge reaches the travel limit. Narrowing it brings the slots closer together and leaves room to move the whole pattern sideways."},
        {"depth","Drag either teal end stop on the vertical line to adjust both sides equally around neutral. Lower values shorten the throw and bring the detents closer to neutral."},
        {"position","Drag the centre dot on the top line sideways to move the whole pattern within unused travel. At 100% total width there is no spare travel to shift it."},
        {"centre","Sets the lateral spring strength towards the third gear column plus your lateral offset. Full strength across neutral, fading to zero at the detent."},
        {"longitudinal","Sets the fore/aft return strength inside neutral. Increase gradually if the lever tends to rest forward."},
        {"xTrim","Drag the ring to shift the spring centre from the third gear column. Double-click to reset. The orange dot shows the lever. Applies across profiles and to auto-centring."},
        {"shape","All shapes guide quick straight shifts between consecutive forward gears sharing a column. Standard keeps firm corners. Rounded eases them gently. Angled adds a bidirectional chamfer for cross-column shifts. Angled Wide gives more room at the entrance. Gear detection and reverse boundaries stay unchanged."},
        {"detent","Controls how firmly the spring pulls the lever into gear and holds it there. Gate resistance limits this force."},
        {"resistance","Sets the effort needed to push through the gate. It also limits normal detent force."},
        {"zone","Distance from centre before grinding starts when the clutch pedal is below threshold. Adjust up to 45%. Grinding begins only outside neutral. The red handle marks your setting. Grinding starts beyond both it and neutral."},
        {"size","Sets where the lever begins pulling into gear. Measured from the slot end. Higher values start the pull closer to neutral."},
        {"seqThrow","Total forward or backward lever travel for a sequential shift. Lower values shorten the stroke."},
        {"seqSize","Size of the click zone at the end of a stroke. A larger zone triggers the click and shift earlier."},
        {"seqReset","How close to centre the lever must return before another shift. Increase for quicker repeated shifts with less return travel."},
        {"seqCentre","Strength of the fore/aft spring returning the lever to neutral after a stroke."},
        {"seqDetent","Strength of the click at the shift point. At 0% the shift still registers without extra detent pull."},
        {"seqDrag","Resistance before the sequential click. Increase for a heavier push or pull."},
        {"damper","Resists rapid lever movement, like the viscous resistance of gearbox oil. At least 20% is recommended to help reduce oscillation, especially with engine vibration enabled."},
        {"inertia","Resists changes in movement speed. Increase to make the lever feel heavier when starting or reversing travel."},
        {"friction","Adds drag as the lever moves. Increase to reduce a loose or slippery feel."},
        {"Configure keys…","Assign shared keyboard settings for all car profiles. Stop forces first. The same key can serve one H gear and one sequential direction."},
        {"Profile","Save a gearbox setup for each car. Loading a profile also changes the shift pattern. Active forces stop and re-centre automatically. Keep clear."},
        {"Save","Overwrite the selected car profile with the current tuning."},
        {"Save As","Create a new named car profile from the current tuning."},
        {"Load","Apply the selected tuning. Active forces release and re-centre automatically."},
        {"Delete","Remove the selected saved profile. Current tuning stays in effect."},
        {"DirectInput visibility","Hiding affects normal DirectInput discovery across applications and can persist after SimHub closes. Restore visibility before uninstalling or using the base elsewhere."},
        {"Enable auto-hide on next startup","Schedule hiding for the next full SimHub start. Close games before restarting. The visibility change can persist after SimHub exits."},
        {"Cancel auto-hide","Cancel the scheduled change and keep automatic hiding off."},
        {"Restore AB9 visibility","Close all games first. This stops output, disables automatic hiding and attempts to restore the saved DirectInput settings."},
        {"mapping","Press one key without modifiers. Letters, digits, F1–F24, punctuation, navigation, Space, Tab, Enter, Backspace and numpad digits and operators are supported. Each mode needs unique keys, but the two modes can share them."},
        {"Restore defaults","Set neutral to 0, reverse to 9, gears to 1–7, downshift to [ and upshift to ]. Choose Save to apply across profiles."}
    };
    internal static void Attach(FrameworkElement control,string id){
        if(id=="seqDamper"||id=="seqFriction"||id=="seqInertia")id=id.Substring(3).ToLowerInvariant();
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
