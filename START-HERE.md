# ShiftLab AB9 0.62

Close SimHub and replace both DLLs from Install-x86 together. Check both gains before engaging. The normal centring springs and configured damper now start during the existing 400 ms neutral settling period. The guide eases off as the springs take over. A reported spring playback failure cancels engagement. Start at 5% with the game closed, the lever clear and the physical power cutoff accessible. Requested gain does not guarantee physical torque.

**0.62 changes your onboard settings.** Engagement, mode changes and recovery check the AB9 configuration port. If any onboard spring, damper, inertia or friction is nonzero, ShiftLab temporarily sets torque to zero, clears those four effects, verifies them and restores the previous torque limit. The four effects stay at zero after Stop or uninstall. Record the original values before testing. Rolling back the DLLs will not restore them.

Use one AB9 with 1.x firmware from 1.1.5.2 onwards in Flight Base mode with DirectInput enabled. Close other force controllers and port users, including Cockpit and Pit House, before the test. Keep the lever clear with power cutoff accessible. The hardware spring can release abruptly. With the game closed, set both gains to 5% before engaging. Check **Last preparation** in expanded diagnostics. If preparation fails, stop testing. Cut power for unexpected movement or uncertain shutdown. With ShiftLab closed, inspect torque and all four base effects in Cockpit. An interrupted write can leave torque at zero or settings partially changed. Verify the original limits before trying again.

This release scales DirectInput effect parameters in software. Use the matched 0.62 DLLs with ABI 162. The green **Auto-centre & engage** button to the right of **Configure keys** starts force feedback.

## Installation

Read [the setup guide](COMMUNITY-SETUP.md) before using the base. Stop output, confirm release, exit SimHub completely and back up the old files and settings. Run CHECK_WINDOWS.cmd on the extracted folder. Copy the contents of Install-x86 beside SimHubWPF.exe, replacing both DLLs together. Keep the visibility helper folder intact. Do not install the source folders into SimHub.

## Choosing a pattern

- **5+R** has a dedicated reverse below fifth. It never sends sixth. When locked at speed, the spring resists entering reverse and the reverse key is suppressed. Fifth stays available.
- **5+R/6** keeps the original shared slot. Speed at entry selects reverse or sixth until you return to neutral. A new selection needs valid speed telemetry. Existing 5+R profiles retain this behaviour under the new name.
- **4+R, 6+R and 8+R** protect both forward gears beside the reverse column against rightward pressure once seated. Withdraw into neutral before entering reverse.
- **7+R** keeps its existing shared push-through gate for seventh and reverse.

The optional **reverse speed lockout** appears on 4+R, 5+R, 6+R and 8+R. It defaults to 16 km/h and requests release below 12 km/h. A missing speed update holds the previous request. A new session without speed starts unlocked. Return to neutral on the forward side of the divider to complete a pending change. An already engaged reverse stays selected until withdrawal. The monitor shows a red R when locked.

## First engagement and gear checks

Secure the base, keep the travel path clear and have a physical power cutoff within reach. Check saved gain before engagement. Begin at 5% gain with the game closed. Keep your hands clear during centring. If motion is unexpected or shutdown is uncertain, cut power.

Select 6+R. With reverse available, seat fifth and apply light pressure to the right. The gear indicator should stay at 5 while the lever remains at fifth's fore/aft depth. Check a normal withdrawal into neutral and a shift to sixth. From neutral, check reverse through the usual push-through gate. The new behaviour requires fifth to have engaged first. A direct forward push above reverse remains blocked when reverse is available.

## No monitoring

If the AB9 appears as an input controller without a force-feedback interface, ShiftLab suggests Flight Base mode in Pit House. This is an inference from DirectInput. Monitoring does not query firmware or change the mode. Engagement checks firmware and requires a compatible AB9 configuration port. If the AB9 is missing entirely, check the cable, power and Pit House mode. Monitoring retries automatically under ordinary conditions.

## Visibility and recovery

If the AB9 is already hidden, keep the existing visibility backup. To restore ordinary visibility, close games, stop output and use Restore AB9 Visibility. If restoration is unconfirmed, keep the backup, close SimHub and inspect AB9-report.txt before following the recovery steps in the setup guide. For a rollback, restore the previous pair of DLLs and their matching helpers with SimHub closed.

Offline tests cover simulated input and force commands. Physical resistance, firmware mode presentation and Windows UI behaviour require verification on the rig.
