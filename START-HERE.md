# ShiftLab AB9 0.88

**Please update before using engine vibration.** Strong vibration was reported on earlier builds. In 0.84, the maximum engine vibration command is one tenth of the previous maximum in both H-pattern and sequential modes. This limit applies only to engine vibration. Overall Force, springs, clutch grind and torque lock are unchanged.

| Previous strength | 0.84 strength |
| --- | --- |
| 1% | 10% |
| 5% (default) | 50% |
| 10% or higher | 100% |
| Off | Off |

The higher displayed number reflects the new scale. Existing settings convert automatically and saved profiles convert when loaded. Back up `%LOCALAPPDATA%\ShiftLab` before upgrading. Use **Save As** to keep older profiles for rollback. Profiles saved in 0.84 use format 7 and cannot be loaded by 0.83.

**Download `ShiftLab-AB9-0.88-x86.zip` for 32-bit SimHub on 64-bit Windows.** Back up `%LOCALAPPDATA%\ShiftLab`, stop forces, confirm release and close SimHub completely. If upgrading from 0.84, replace only `ShiftLab.dll` from `Install-x86` beside `SimHubWPF.exe`. For a new installation or an earlier version, copy the entire contents of `Install-x86` and preserve its subfolders. Reopen SimHub and check that ShiftLab shows **0.88**.

Windows x86 community release · ABI 182

Read [Installation and first drive](COMMUNITY-SETUP.md) before enabling forces.

**Upgrading from 0.74?** Back up `%LOCALAPPDATA%\ShiftLab` before installing. Check your layout and force level before engaging. Profiles using retired layouts cannot load. Keep a copy of your older profiles for rollback.

## Changes to check

- Check Overall Force and Polling in the toolbar. H-pattern and sequential retain their own overall force levels.
- Hover over Profile, Shift Pattern, Configure Keys and Start Forces. Check the contextual illustrations and divider. In 5+R/6 find Sixth From under Reverse Lockout.
- Check the pedal spacing and drag the orange clutch marker. Sequential mode hides the gear box and label.
- Loading a profile while monitoring leaves forces off. When forces are active, confirming Load releases output and automatically re-centres at the incoming profile's force level, even with the same layout. Check that level before confirming. Keep clear throughout. A cancelled or unconfirmed release must prevent restart.
- Back up existing profiles. Earlier builds with a 100 Hz ceiling cannot load frequencies above 100 Hz.

Drag the centre handle up to widen neutral on both sides, down to narrow it. Click a geometry value to type. Grind frequency now uses 10–200 Hz. The default 30 Hz is the same as 1,800 RPM. Old fractional settings are preserved until edited.

 
Close the game, keep the lever clear and have the power cutoff within reach. Check both H-pattern and sequential force at 5% before testing. Select a layout while stopped and confirm forces stay off. After starting, changing layout can move the lever automatically. STOP FORCES should cancel a pending restart. If release is uncertain, cut power and investigate before retrying.

With output stopped, power-cycle the AB9. Check that monitoring returns without forces. A confirmed disconnect requires a fresh start. A temporary access interruption during active output may still recover automatically.

Drag Gate depth, Neutral depth and Grind depth vertically. Check clutch colour below and at the bite point. The gear position display and illustrations need verification in SimHub.

Install both DLLs together. The matched pair distinguishes device removal from temporary access loss. The menu highlights the profile targeted by Load, Save or Delete. A tick marks the current profile in this session. An asterisk indicates differences from the baseline. Use Save as to make a new copy. Selecting a name alone does not apply settings.

With output stopped, check the status line, pedal readouts, clutch marker and gate entrance preview. No pedal data is shown as a dash. Hover effects only illustrate the settings. During active output a change to the Neutral depth applies immediately. Keep the lever clear. Sequential throw, reset and detent size wait for the common centre of the old and new reset regions. The displayed geometry previews your requested settings while a pending message is shown. Stop forces before editing keys. An active pattern change releases and automatically re-centres. Auto-centring temporarily locks geometry.

The installation contains Barlow Condensed, Inter, DM Mono and Space Grotesk. Keep the accompanying ShiftLab-Licences directory with the plugin.

Back up %LOCALAPPDATA%\ShiftLab and the installed plugin files before upgrading. Restore both the settings backup and the old binaries if you roll back. This build reads supported earlier profiles. New saves use format 7 for rescaled engine vibration, which earlier builds cannot read. Use Save As for test copies.

## Check the interface with output stopped

1. Confirm that the lever tracks across the overhead display. The green engage button requires active input monitoring. Check it dims on Disconnect, then use Reset DirectInput to resume monitoring.
2. Hover over Damper, Inertia, Friction and Grind strength. Only the illustration should move. Hover over Neutral depth and inspect its limits. Drag cyan dimensions horizontally or click, type and press Enter. Escape cancels typing. Edits can affect live forces.
3. Reduce width to enable position. Drag the orange clutch marker or click its percentage to type a value. Try each effect switch and make sure its controls dim. The clutch threshold also serves torque lock. Check 5+R/6 for the sixth gear speed setting.
4. Open the profile name to save a test copy. Change a value and load the copy. Verify sequential settings and both gains before engaging.

Close SimHub and replace both DLLs from Install-x86 together. Check both gains before engaging. The guide holds during the 400 ms stability check while the gearbox springs build. It releases once both conditions pass and the springs report playback. A reported spring playback failure cancels engagement. Start at 5% with the game closed, the lever clear and the physical power cutoff accessible. Requested gain does not guarantee physical torque.

Check hands-off engagement at 100% total depth first. Stop output before changing depth. Shorter H-pattern slots use a fixed spring target beyond the slot end. Stability on a physical base is unverified. Stop immediately if oscillation occurs.

**0.88 base preparation.** Engagement, mode changes and recovery check the AB9 configuration port. If any onboard spring, damper, inertia or friction is nonzero, ShiftLab temporarily sets torque to zero, clears those four effects, verifies them and restores the previous torque limit. The four effects stay at zero after Stop or uninstall. Record the original values before testing. Rolling back the DLLs will not restore them.

Use one AB9 in Flight Base mode with DirectInput enabled. Close other force controllers and port users, including Cockpit and Pit House, before the test. Keep the lever clear with power cutoff accessible. The hardware spring can release abruptly. With the game closed, set both gains to 5% before engaging. Check **Last preparation** in expanded diagnostics. If preparation fails, stop testing. Cut power for unexpected movement or uncertain shutdown. With ShiftLab closed, inspect torque and all four base effects in Cockpit. An interrupted write can leave torque at zero or settings partially changed. Verify the original limits before trying again.

ShiftLab scales DirectInput effect parameters in software. Use the matched 0.88 DLLs with ABI 182. The green **START FORCES** button to the right of **Configure keys** starts force feedback.

## Installation

Read [the setup guide](COMMUNITY-SETUP.md) before using the base. Stop output, confirm release, exit SimHub completely and back up the old files and settings. Run CHECK_WINDOWS.cmd on the extracted folder. Copy the contents of Install-x86 beside SimHubWPF.exe, replacing both DLLs together. Keep the visibility helper folder intact. Do not install the source folders into SimHub.

## Choosing a pattern

- **5+R** has a dedicated reverse below fifth. It never sends sixth. When locked at speed, the spring resists entering reverse and the reverse key is suppressed. Fifth stays available.
- **5+R/6** keeps the original shared slot. Speed at entry selects reverse or sixth until you return to neutral. A new selection needs valid speed telemetry. Existing 5+R profiles retain this behaviour under the new name.
- **4+R and 6+R** protect both forward gears beside the reverse column against rightward pressure once seated. Withdraw into neutral before entering reverse.
- **R+4, R+5 and R+6** use a push-through wall to the left of first and second. Push forward for reverse. At speed with the lock active, the outer column selects first or second.
- **7+R** keeps its existing shared push-through gate for seventh and reverse.

The optional **reverse speed lockout** appears on 4+R, 5+R, 6+R, R+4, R+5 and R+6. It defaults to 16 km/h and requests release below 12 km/h. A missing speed update holds the previous request. A new session without speed starts unlocked. Return to neutral on the forward side of the divider to complete a pending change. An already engaged reverse stays selected until withdrawal. The monitor shows a red R when locked.

## Check the right wall

Secure the base, keep the travel path clear and have a physical power cutoff within reach. Check saved gain before engagement. Begin at 5% gain with the game closed. Keep your hands clear during centring. If motion is unexpected or shutdown is uncertain, cut power.

Select 6+R. With reverse available, seat fifth and apply light pressure to the right. The gear indicator should stay at 5 while the lever remains at fifth's fore/aft depth. Check a normal withdrawal into neutral and a shift to sixth. From neutral, check reverse through the usual push-through gate. The new behaviour requires fifth to have engaged first. A direct forward push above reverse remains blocked when reverse is available.

## No monitoring

If the AB9 appears as an input controller without a force-feedback interface, ShiftLab suggests Flight Base mode in Pit House. This is an inference from DirectInput. Monitoring does not query firmware or change the mode. Engagement checks firmware and requires a compatible AB9 configuration port. If the AB9 is missing entirely, check the cable, power and Pit House mode. Monitoring retries automatically under ordinary conditions.

## Visibility and recovery

If the AB9 is already hidden, keep the existing visibility backup. To restore ordinary visibility, close games, stop output and use Restore AB9 Visibility. If restoration is unconfirmed, keep the backup, close SimHub and inspect AB9-report.txt before following the recovery steps in the setup guide. For a rollback, restore the previous matched DLLs, helpers and settings backup with SimHub closed.

Offline tests cover simulated input and force commands. Physical resistance, firmware mode presentation and Windows UI behaviour require verification on the rig.
