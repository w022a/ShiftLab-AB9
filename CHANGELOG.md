# ShiftLab AB9 changes

## 1.61

- Moved controller setup results into driver.log and removed routine UI, process and lifecycle traces.
- Report a missing base once while startup checks continue. Keep detailed visibility reports for failures.
- Removed garbage collection counters from the force loop. Slow steps and faults still include DirectInput timings.

## 1.60

- Organised the managed plugin, native code and tests by responsibility. Moved startup and controller lifecycle checks into the build.
- Removed unused settings from the previous output implementation. Existing profile format 12 and the import path for older profiles remain supported.
- Added release checksums and consolidated setup, build and contributor documentation. No changes to force calculations, defaults or controller timings.

## 1.59

- Install the missing ShiftLab controller automatically when enabled. Request removal when disabled in SimHub. Preserve it on normal exit, game changes and logo disablement.

## 1.58

- Added virtual controller removal to the recovery script and logged plugin lifecycle events.

## 1.57

- Moved DirectInput visibility management into the native DLL. Hide while enabled and restore owned changes on release. Removed the manual visibility controls and probe executables.

## 1.54–1.56

- Separated virtual controller routing from keyboard output, then retired keyboard output. Require SimHub 9.13.15 or later. Refresh held and neutral states every second.

## 1.49–1.53

- Introduced experimental native SimHub controller output and refined held-button reliability.

---

Earlier release notes describe the controls available at the time. Follow the [current installation guide](README.md#installation) for new installations.

## Changes in 1.48

The Lateral strength help preview now uses the Fore/Aft return motion on the horizontal axis. The live gearbox display is unchanged.

## Changes in 1.47

Shorter diagnostics in the monitor. Copy report retains the full text.

## Changes in 1.46

Guided recovery now covers communication errors during setup and temporary driver failures after the base is identified. The original AB9 can centre and engage again automatically. Stop or Toggle cancels the retry. Read the recovery instructions before testing.

New H-pattern defaults are 30% lateral and 20% fore/aft. Saved profiles keep their values. The PEDALS cog sits two units lower.

## Changes in 1.45

Dynamic eases the extra lateral spring pull as the source gate opens towards neutral. The PEDALS cog is smaller with the same click area.

## Changes in 1.44

Dynamic mirrors the 80/20 divider split across neutral after a forward gear seats. Gate Width now accepts 75–125% with the existing spacing cap and 100% default.

## Changes in 1.43

- The guide waits for 250 ms of stable input before movement. The final settling check is unchanged.
- The pedal source now sits beside the cog on the right of the PEDALS header.
- The overlay keeps the action or destination layout in the heading and shows progress underneath.

## Changes in 1.42

The private 1.42 build supersedes 1.41. The driver now classifies recovery at the point of failure, independently of the wording shown in diagnostics. Initial starts, layout switches and retries share one guide state. The plugin records recovery completion once when the guide hands over.

- Guided starts, layout changes and automatic recovery use a fixed 3% guide capped by overall force. The spring target advances at up to 20 axis counts per millisecond. Lateral travel begins once the withdrawal target is reached and the lever is inside the neutral channel. The intermediate pause has been removed.
- The guide waits for stable positioning and verified spring support. A separate settling timeout distinguishes drift from stalled travel.
- Sequential and H-pattern use the same orange position marker and horizontal vibration preview.

## Changes in 1.40

**Try the clutch and throttle with the game closed.** In an H-pattern layout, stop forces and open the **PEDALS** cog. Select **DIRECT** to assign your pedals with SimHub’s axis picker and check live percentages. You can test gear grinding, clutch pushback and torque lock before heading out on track.

**GAME INPUT** remains the default. Your pedal source and assignments are shared across profiles and remembered after restarting SimHub. Set up pedal input.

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

Stop forces, confirm release and fully exit the game and SimHub, including the tray icon. Back up your installed files and `%LOCALAPPDATA%\ShiftLab`. Extract the Windows ZIP. Copy **everything inside `Install-x86`** beside `SimHubWPF.exe`, merging folders and replacing matching files. Restart SimHub and check for **1.43** in Monitoring.

## Changes in 1.26

- **Adaptive engine vibration.** If the lever starts bouncing rapidly from side to side, ShiftLab reduces engine vibration and gradually brings it back as the lever settles. This works in gear in H-pattern and throughout the sequential channel, including centre. Fore/aft movement alone leaves vibration unchanged. The limiter leaves the springs and vibration frequency alone.
- **Updated defaults.** H-pattern Lateral Strength rises from 35% to 40% and Shift Resistance from 20% to 25%. Engine Vibration strength rises from 20% to 30% in both modes. Existing saved settings stay in place.

## Changes in 1.22

**Automatic centring now waits longer for the lever to settle.** In 1.21, changing layouts could leave forces off after five seconds of movement. Automatic recovery could give up after ten seconds. Both now wait for 500 ms of stability within a 30-second window. Automatic recovery uses the time left in its original window.

**Keep the lever path clear throughout the wait.** Centring can start automatically as soon as the lever settles. Use Stop Forces to cancel. If time runs out, forces stay off. Version 1.22 retained the 1.21 gearbox feel and defaults.

## Changes in 1.21 since 0.97

- **Cleaner shifts into fifth.** On 6+R, a quick fourth-to-fifth shift can finish in fifth even if you push past the rail towards the empty corner. Keep light outward pressure on the lever to slide between fifth and sixth. Layouts with reverse on the left get the same guidance between first and second.
- **More control over the gate.** Adjust Gate Width from 75% to 125% without moving the gear centres. Set Neutral Zone independently of pattern width. Choose Standard, Round, Angled or Dynamic entrances. Dynamic adjusts the divider tips based on the gear you just left.
- **Reverse and recovery.** To select reverse on a dedicated outer column, move sideways through neutral from the driving gears, then enter R. A stale speed lock can clear after game exit and a return to neutral. A near-centre stall can trigger one automatic retry after ShiftLab verifies that the same base has stopped.
- **Lower DirectInput traffic.** Routine force-feedback health checks run once per second. The active polling interval is unchanged. Delayed updates now log the slowest timed call in `driver.log`.
- **Smaller plugin and corrected preview.** The engine vibration preview moves left and right around the measured lever position. Unused fonts and artwork have been removed.

**Trying the new defaults.** Save your current tuning under a separate name. With forces off, choose **Default → Load**. The new H-pattern preset uses Dynamic entrances, 100% gate width, 35% neutral zone, 45% grind point, 30% damper, 40% lateral strength, 25% shift resistance and 50% detent strength. Gear retention is 60%, throttle influence is 40% and engine vibration strength is 30%.

Named 0.97 profiles load with Round entrances and 100% gate width. Their previously linked neutral zone becomes a fixed value. Keep a backup for rollback because 0.97 cannot read profiles saved in 1.26.

See the tuning guide and visibility and recovery instructions.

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
