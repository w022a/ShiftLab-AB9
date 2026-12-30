# ShiftLab AB9

**[Download ShiftLab AB9 1.40 for Windows x86](https://github.com/w022a/ShiftLab-AB9/releases/tag/v1.40)** · **[Watch the ShiftLab AB9 setup and features walkthrough](https://youtu.be/Uyb9QfIHj5o)**

[Installation and first drive](COMMUNITY-SETUP.md) · [What’s new](#changes-in-140) · [Tuning](TUNING.md) · [Compatibility](#compatibility) · [Acknowledgements](#acknowledgements)

**[Report a bug](https://github.com/w022a/ShiftLab-AB9/issues/new?template=bug.md)** · **[Request a feature](https://github.com/w022a/ShiftLab-AB9/issues/new?template=feature.md)** · [View existing issues](https://github.com/w022a/ShiftLab-AB9/issues) · **[Research findings](docs/Research.md)**

A SimHub plugin that turns a MOZA AB9 flight base into an H-pattern or sequential shifter that actually works well. Choose from eight H-patterns, with the most popular racing layouts fine-tuned for a precise shift. Feel the gate and detent, and use clutch and throttle telemetry to change how the lever resists a shift. Game input uses configurable keyboard bindings.

> [!WARNING]
> **Risk of injury and equipment damage. Use ShiftLab AB9 at your own risk.**
>
> ShiftLab controls the motors in the [MOZA AB9](https://uk.mozaracing.com/products/ab9-base), which MOZA rates at **12 N·m peak torque**. The lever can move suddenly during engagement, mode changes or automatic recovery, even when the game is closed. It can strike or trap fingers and damage nearby equipment.
>
> Secure the base and lever, keep everyone clear of the full travel path during startup and keep a physical power cutoff within reach. Check the gain before every test, especially after loading a saved profile. Start at **5% gain**. If the lever oscillates, moves unexpectedly or fails to stop, **cut power to the base immediately**. Do not try to restrain the lever. A stalled driver can delay the software stop.

**Independent community project.** ShiftLab AB9 is not affiliated with, authorised by, endorsed by or supported by MOZA Racing. MOZA and AB9 are used solely to identify compatible hardware.

**Warranty and liability.** This software is provided as is, without warranty, to the fullest extent permitted by applicable law. To that same extent, the authors and contributors accept no responsibility for personal injury, damage to equipment or other property, or other loss arising from installation or use. Nothing in this notice excludes or limits liability that cannot legally be excluded or limited.

## Design philosophy

> **Every feature should earn its place by improving the driving experience.**

The aim of ShiftLab AB9 is to transform the MOZA AB9 into a convincing, high-quality active gearbox, offering a compelling alternative to significantly more expensive dedicated active shifters.

### 1. Exceptional out-of-the-box experience

- Carefully tuned defaults based on extensive driving tests.
- No manual calibration or complex initial configuration.
- A usable gearbox from the first engagement.
- A single-page interface.
- Meaningful settings without overwhelming the user.
- Easily save and load profiles for different cars and gearbox characteristics.

### 2. Mechanical authenticity

- Convincing physical gates, detents and gear engagement.
- Natural resistance when shifting under load.
- Clutch-dependent gear entry, grinding and torque lock.
- Progressive, tactile feedback that feels mechanical.

### 3. Shift quality above feature quantity

- Particular emphasis on 5+R, 6+R and 7+R H-pattern gearboxes.
- Forgiving, natural gear entrances without compromising the distinction between gears.
- Reliable shifting under aggressive racing conditions.
- Continual refinement through actual driving experience.

### 4. Stability and performance

- Avoid oscillation and maintain predictable force behaviour.
- Low processing overhead and minimal DirectInput traffic.
- Consistent frame pacing.
- Resilient operation across game launches, interruptions and transitions.

### 5. Simplicity

- No unnecessary dependencies, background applications or virtual controllers.
- Simple button-box integration.

### 6. Game independence

- No hardcoded game-specific behaviour.
- Standard keyboard output for broad compatibility.
- Standardised SimHub telemetry wherever available.
- Useful mechanical behaviour even without game telemetry.

### 7. Accessibility and openness

- Freely available to the community.
- Open source, with appropriate upstream attribution.
- Transparent documentation of successful and unsuccessful experiments.
- Encouragement of further community research and development.

Throughout development, features have been deliberately removed, experiments abandoned and unnecessary configuration avoided where they haven't materially improved the experience behind the wheel.

---

## Acknowledgements

### [Bonus FFB](https://github.com/kgmonteith/BonusFFB) · Ken Monteith

**Bonus FFB is the foundation of ShiftLab AB9’s gearbox simulation.** I adapted Ken’s work on gate layouts, slot guidance, detents, synchronisation, sequential shifting and parts of the DirectInput implementation. I’m especially grateful to Ken for making that work available to the community.

### [AB9 Active Shifter](https://github.com/Gugic/ab9-shifter-simhub-plugin) · Gugic and contributors

**I recommend trying Gugic’s AB9 Active Shifter first.** It’s the most configurable AB9 shifter implementation I’ve tried and, in my view, represents the forefront of community research into active shifting on the AB9.

Gugic’s innovative use of dynamically calculated constant forces to simulate physical gate walls allows for an impressive degree of control over gearbox geometry, resistance and mechanical behaviour. His extensive research and willingness to share both successful and unsuccessful experiments have been particularly valuable to this project.

During my own testing, I experienced latency and oscillation on my particular rig. This led me to explore an alternative approach using device-side DirectInput spring effects to simulate gate boundaries, drawing on the foundations established by Bonus FFB.

ShiftLab AB9 may be more suited to those looking for a simpler, more out-of-the-box experience, or anyone experiencing similar oscillation issues on their own hardware.

### [AZOM](https://github.com/giantorth/AZOM) · giantorth and contributors

My early work on keyboard output and RPM-dependent vibration began in an experimental branch of AZOM. Thank you to giantorth and the contributors for sharing the project. ShiftLab AB9 runs independently of AZOM.

See the [full credits and licence notices](THIRD_PARTY_NOTICES.md) for source revisions and attribution details.

---

## Changes in 1.40

**Try the clutch and throttle with the game closed.** In an H-pattern layout, stop forces and open the **PEDALS** cog. Select **DIRECT** to assign your pedals with SimHub’s axis picker and check live percentages. You can test gear grinding, clutch pushback and torque lock before heading out on track.

**GAME INPUT** remains the default. Your pedal source and assignments are shared across profiles and remembered after restarting SimHub. [Set up pedal input](COMMUNITY-SETUP.md#pedal-input).

## Changes in 1.36

- **AB9 port reservation.** ShiftLab now tries to reserve the configuration port at startup so Pit House is less likely to take over when a game launches.
- **Click the logo to release the AB9.** Switch to another application without closing SimHub. Click again to reconnect with forces off.
- **Layout switching.** A healthy session keeps DirectInput open and reuses the existing hardware checks when changing layouts. Favourites now give you two seconds to choose.
- **Guided startup.** ShiftLab waits for 500 ms of stable lever position before guiding. Expanded diagnostics help identify overspeed and port errors.
- **Simpler installation.** Copy everything inside `Install-x86` beside `SimHubWPF.exe`. Licences and the short setup guide stay outside SimHub.

### Using ShiftLab with MOZA Pit House

1. Close Pit House and any other app using the AB9. Start SimHub first and wait for ShiftLab to show that it has reserved the AB9 port.
2. Open Pit House for your other MOZA hardware. Pit House may report that it cannot detect the AB9 while ShiftLab holds the port. Check that your other devices still work.
3. To use the AB9 elsewhere, exit the game and click the **ShiftLab logo** at the top left. Wait for the grey logo and disabled message. **Stop Forces** alone keeps the port reserved. Restart Pit House if it needs to detect the base again.
4. To switch back, close the other app and click the logo again. ShiftLab reconnects in monitoring mode with forces off.

ShiftLab starts enabled by default. Disabling it persists across profiles and SimHub restarts. It detects the assigned COM port automatically. This workaround can help with port conflicts, but ownership can change if SimHub reloads the plugin. If the port is busy, close competing apps or serial plugins and restart SimHub first.

## Changes in 1.33

- **Favourite layouts.** Star two to five patterns in the layout menu. 6+R and Sequential are selected by default. Save a profile to remember its stars.
- **One button to preview and switch.** Map `ShiftLab.ToggleFavorites` with repeat disabled. The first press shows the current layout. Each further press moves the amber highlight. Pause for 2 seconds to apply the choice. The cyan dot marks the active layout. Returning to it leaves forces uninterrupted. If forces are off, they stay off.
- **In-game force status.** The overlay follows startup, auto-centring, engagement, recovery and shutdown. Enable Dash Studio and install the supplied template. No separate overlay setup is required. Saved SimHub placements take precedence.
- **Startup recovery.** Eligible interruptions during guided startup can now retry after a confirmed release. The lever must settle before automatic re-engagement. Stop Forces cancels a pending retry.
- **Updated H-pattern default.** The detent point is now 40%. Existing saved tuning is preserved.

**Upgrading from 1.26?** Your existing Toggle Sequential assignment now opens the favourites selector. Use just one mapping. Older profiles keep your current stars until you save them again. Back up your profiles before saving because 1.26 cannot read the new format.

Stop forces, confirm release and fully exit the game and SimHub, including the tray icon. Back up your installed files and `%LOCALAPPDATA%\ShiftLab`. Extract the Windows ZIP. Copy **everything inside `Install-x86`** beside `SimHubWPF.exe`, merging folders and replacing matching files. Restart SimHub and check for **1.40** in Monitoring.

## Changes in 1.26

- **Adaptive engine vibration.** If the lever starts bouncing rapidly from side to side, ShiftLab reduces engine vibration and gradually brings it back as the lever settles. This works in gear in H-pattern and throughout the sequential channel, including centre. Fore/aft movement alone leaves vibration unchanged. The limiter leaves the springs and vibration frequency alone.
- **Updated defaults.** H-pattern Lateral Strength rises from 35% to 40% and Shift Resistance from 20% to 25%. Engine Vibration strength rises from 20% to 30% in both modes. Existing saved settings stay in place.

## Changes in 1.22

**Automatic centring now waits longer for the lever to settle.** In 1.21, changing layouts could leave forces off after five seconds of movement. Automatic recovery could give up after ten seconds. Both now wait for 500 ms of stability within a 30-second window. Automatic recovery uses the time left in its original window.

**Keep the lever path clear throughout the wait.** Centring can start automatically as soon as the lever settles. Use Stop Forces to cancel. If time runs out, forces stay off. Version 1.22 retained the 1.21 gearbox feel and defaults.

## Changes in 1.21 since 0.97

- **Cleaner shifts into fifth.** On 6+R, a quick fourth-to-fifth shift can finish in fifth even if you push past the rail towards the empty corner. Keep light outward pressure on the lever to slide between fifth and sixth. Layouts with reverse on the left get the same guidance between first and second.
- **More control over the gate.** Adjust Gate Width from 80% to 120% without moving the gear centres. Set Neutral Zone independently of pattern width. Choose Standard, Round, Angled or Dynamic entrances. Dynamic adjusts the divider tips based on the gear you just left.
- **Reverse and recovery.** To select reverse on a dedicated outer column, move sideways through neutral from the driving gears, then enter R. A stale speed lock can clear after game exit and a return to neutral. A near-centre stall can trigger one automatic retry after ShiftLab verifies that the same base has stopped.
- **Lower DirectInput traffic.** Routine force-feedback health checks run once per second. The active polling interval is unchanged. Delayed updates now log the slowest timed call in `driver.log`.
- **Smaller plugin and corrected preview.** The engine vibration preview moves left and right around the measured lever position. Unused fonts and artwork have been removed.

**Trying the new defaults.** Save your current tuning under a separate name. With forces off, choose **Default → Load**. The new H-pattern preset uses Dynamic entrances, 100% gate width, 35% neutral zone, 45% grind point, 30% damper, 40% lateral strength, 25% shift resistance and 50% detent strength. Gear retention is 60%, throttle influence is 40% and engine vibration strength is 30%.

Named 0.97 profiles load with Round entrances and 100% gate width. Their previously linked neutral zone becomes a fixed value. Keep a backup for rollback because 0.97 cannot read profiles saved in 1.26.

See the [tuning guide](TUNING.md) and [visibility and recovery instructions](COMMUNITY-SETUP.md#visibility-and-recovery).

## Changes in 0.97 since 0.92

- Drag either end of **Total Width** to resize the gearbox symmetrically until a travel limit is reached. Drag the centre dot to reposition it. Dotted guides show unused travel.
- **Total Depth** and sequential **Shifter Throw** now use matching end stops. Drag either end to adjust both sides together.
- Hover over a setting to see its default value where available. Reverse lockout highlights the reverse slot in red, and engine vibration previews appear around the lever indicator.

Force calculations and defaults are unchanged from 0.92.

## Changes in 0.92 since 0.88

- Drag the **X Offset** ring in the H-pattern neutral channel to adjust the spring centre. A dotted guide shows the original centre. Double-click the ring to reset. The orange dot tracks the lever.
- Use the full-width **Position** slider to move the whole gearbox when Total Width is below 100%.
- The gearbox designer now uses **Detent Zone**, **Neutral Zone** and **Grind Zone** with aligned handles and subtler measurement lines. Sequential mode also uses **Detent Zone**.

Force calculations and defaults are unchanged from 0.88.

## Changes in 0.88 since 0.84

- **Sequential** now has draggable handles for Shifter Throw, Detent Size and Shift Reset Point. The two right-hand handles line up vertically. The pedal display is hidden in this mode, and Detent Strength defaults to 0% for new setups.
- **H-pattern** gets a horizontal position handle beneath the gearbox and a list of gate entrance shapes with hover previews. X Offset is now Lateral Offset under Springs.
- **Monitor** has a heavier gear readout and a narrower status bar, leaving more room for the controls.

The engine vibration limit introduced in 0.84 remains in place. The native driver is unchanged.

## 0.84 engine vibration hotfix

**Please update before using engine vibration.** Strong vibration was reported on earlier builds. In 0.84, the maximum engine vibration command is one tenth of the previous maximum in both H-pattern and sequential modes. This limit applies only to engine vibration. Overall Force, springs, clutch grind and torque lock are unchanged.

| Previous strength | 0.84 strength |
| --- | --- |
| 1% | 10% |
| 5% (default) | 50% |
| 10% or higher | 100% |
| Off | Off |

The higher displayed number reflects the new scale. Existing settings convert automatically and saved profiles convert when loaded. Back up `%LOCALAPPDATA%\ShiftLab` before upgrading. Use **Save As** to keep older profiles for rollback. Profiles saved in 0.84 use format 7 and cannot be loaded by 0.83.

## Changes in 0.83 since 0.74

- **Gearbox Designer** combines live lever and pedal readings with editable dimensions. Drag the handles to adjust gate, grind and neutral depth, or click a value to type. Hover over a setting to see how it works.
- **Overall Force** and **Polling** are in the top bar. H-pattern and sequential modes keep separate force levels.
- **Profiles and layouts** can be changed with forces active. Confirming a profile load releases the forces and automatically re-centres the lever, even when the layout stays the same. Loading while monitoring leaves forces off.
- **Eight H-patterns plus Sequential** are available. R+4, R+5 and R+6 put reverse at the top left behind a push-through gate. On 5+R/6, set **Sixth From** under **Reverse Lockout**.
- **Clutch grind** now uses 10–200 Hz. Drag the orange bite marker directly on the clutch meter.

**Upgrading from 0.74?** Back up `%LOCALAPPDATA%\ShiftLab` before installing. Check your layout and force level before engaging. Profiles using retired layouts cannot load. Keep a copy of your older profiles for rollback.

## First drive

Use the 1.40 Windows x86 ZIP for 32-bit SimHub on 64-bit Windows. Read the [installation and first-drive guide](COMMUNITY-SETUP.md) before enabling output. SimHub is installed separately. Use one AB9 in Flight Simulation mode and disable other controllers that drive its forces.

**Keep the lever path clear and the power cutoff accessible.** Guided starts, mode changes and automatic recovery can move the lever. Test at low gain while stationary. If shutdown is unconfirmed, cut power and investigate.

Map a single press of `ShiftLab.ToggleForces` to engage or stop. Star at least two layouts in the dropdown. Press `ShiftLab.ToggleFavorites` once to see your current layout and again to cycle. Pause for 2 seconds to apply the last choice. With forces on, let the lever settle and centre before shifting. With forces off, the layout changes without engaging.

### Choosing a gearbox

- **5+R** puts reverse below fifth. **5+R/6** uses speed to choose between reverse and sixth in that slot. Existing 5+R profiles keep their shared-slot behaviour under the new name.
- **4+R and 6+R** use a dedicated right-hand reverse column. **R+4, R+5 and R+6** put reverse on the left.
- **Reverse speed lockout** is optional on those five layouts and classic 5+R. It needs speed telemetry. **7+R** shares the outer column between seventh and reverse and has no speed lockout.

## Compatibility

Most driving tests used the shared 5+R/6 layout and 6+R. In AC Rally, testing found intermittent stage-start crashes when the AB9 was visible to DirectInput. The optional visibility control affects other applications too. Restore visibility before uninstalling. If a game holds a gear on key release, bind Neutral to 0. Clear that mapping when the game handles neutral automatically.

## Development

See [build instructions](BUILD.md), [source history](PORT.md), [licence](LICENSE.txt) and [attribution](THIRD_PARTY_NOTICES.md). The [research report](docs/Research.md) separates observations on the AB9 from replay and simulated device results.
