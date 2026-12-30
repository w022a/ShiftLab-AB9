# Tuning ShiftLab AB9

Start with low Overall Force and change one setting at a time. H-pattern and Sequential remember separate gain and base forces. Polling and X Offset are global. The built-in Default profile is read-only. An asterisk means that current settings differ from the selected baseline. Use **Save as** for a named copy. To apply a stored profile, select the name, then **Load**. Loading while active can restart centring.

## Set the H-pattern geometry

| Control | Factory setting | What changes |
|---|---|---|
| Width | 100% | Drag either top stop to resize both sides. The centre moves only when an edge reaches the travel limit. |
| Position | 50% | Move the pattern within the remaining travel. At full width there is no spare movement. |
| Length | 100% | Shorten both ends of the throw equally. |
| Gate Width | 100% | Drag either stop below second gear. A narrower gate requires more precision, whilst a wider gate is more forgiving. The 80–120% scale changes all openings while keeping rail centres fixed. Narrow layouts cap each opening at 90% of rail spacing. |
| X Offset | 0% | Drag the centre ring to move the lateral spring target relative to the third gear column. Double-click to reset. |
| Neutral Zone | 35%, independent | Drag the amber handle to change clearance. Double-click to reset to 35%. Layout and width changes leave it fixed. The upper limit leaves room for the detent. |
| Detent Point | 40% | A larger percentage starts the pull into gear farther from the slot end. |
| Grind Point | 45% | Grinding can start only beyond both this point and the neutral boundary, with clutch effects active and the pedal below bite. |

## Choose the entrance shape

**Dynamic** is the factory choice. After a forward gear seats, the opposite divider tips move towards the straight-through gate. On a 4→5 shift the right-hand tip shifts towards third, giving more of the slope to fifth. The opening straight into third stays clear. A small flat tip still resists a direct push. The diagram shows the current geometry.

The 80/20 split describes the divider tip position, not a force multiplier. The entrances return to symmetry after about 400 ms resting in the inner half of neutral. Reverse and dedicated push-through walls do not receive the bias. Profiles saved with Angled Wide use Dynamic. Profiles from before 1.10 start on Round.

**Standard** has square entrances. **Round** eases the corners. **Angled** uses fixed straight bevels and leaves the middle 40% of an ordinary divider flat. Hover over the section heading to compare all four.

## Tune the shift

| If you want to change… | Try this first |
|---|---|
| Sideways return | Adjust Lateral Strength, initially 40%. Its effect fades as the lever moves towards the end of a slot. |
| Forward or rearward drift | Adjust Fore/Aft Strength, initially 15%. It works in the inner half of neutral and fades to zero across the outer half. Stronger existing divider resistance takes priority. |
| Effort entering a gear | Adjust Shift Resistance, initially 25%. It also sets the normal limit for detent force. It does not set the stiffness of the divider between gears. |
| Pull into the seated position | Adjust Detent Strength, initially 50%. If the change feels small, check the Shift Resistance limit. |
| Unwanted rapid movement | Check Damper first. Defaults are 30% in H-pattern and 20% in Sequential. Inertia and Friction both start at 0%. |

## Pedal and telemetry effects

[Choose the pedal source](COMMUNITY-SETUP.md#pedal-input) before tuning bite. DIRECT uses the same assigned axes in and out of the game. GAME INPUT follows the game’s pedal calibration.

The orange clutch marker sets the bite point, initially 70%. Below bite, the pedal bar is orange. At or above bite it turns teal. A dash indicates missing pedal data. Validate the readings in a running session before judging the effects.

- **Clutch Effects** starts at 100% Grind Strength and 30 Hz. Strength controls vibration magnitude. Frequency controls pulse rate, independently of engine RPM.
- **Torque Lock** starts at 60% Gear Retention and 40% Throttle Influence. With the clutch released, throttle can add up to 40 percentage points. Pressing the clutch to bite restores normal release.
- **Reverse Lockout** defaults to 16 km/h on supported patterns. The shared 5+R/6 layout uses Sixth From instead. See [pattern selection](COMMUNITY-SETUP.md#choosing-a-pattern).
- **Engine Vibration** is shared between modes. Strength defaults to 30% on the capped scale, Redline Frequency to 150 Hz and RPM Mix to 0%. Zero mix keeps amplitude steady as pitch rises. Higher mix reduces amplitude at lower RPM. Missing or stale RPM silences the effect.
- **Vibration limiter.** Repeated, rapid sideways movement can reduce or mute the engine effect in an H-pattern gear or anywhere in Sequential. A single rebound or a fore/aft shift alone does not trigger it. After 300 ms without another trigger the vibration ceiling rises by two percentage points every 40 ms. H-pattern neutral bypasses the limiter. If oscillation persists, stop forces and lower the vibration setting.

## Sequential

Push for downshift and pull for upshift. The throw stops control both ends. The detent point triggers a single 30 ms key press. Return to the reset region before the next stroke. A pending geometry edit takes effect when the lever reaches the common reset region of the previous and new settings.

Factory values are 86% Shifter Throw, 25% Detent Point, 50% Shift Reset Point, 30% Centring Spring, 26% Shift Resistance and 0% Detent Strength. Shift Resistance sets effort before the click. A zero detent still registers shifts.
