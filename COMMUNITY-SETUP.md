# ShiftLab AB9 1.40 · Setup and recovery

Use the complete extracted package. See [Start here](START-HERE.md) for the short upgrade checklist and [Tuning](TUNING.md) for the force settings.

**Starting forces, switching profiles and automatic recovery can move the lever without another prompt.** Effects can continue outside SimHub. Keep clear and keep a physical means of cutting power within reach.

## Before power or movement

- Secure the base and lever. Check the full sweep for fingers, cables, the seat and nearby controls. Keep other people clear. Follow the base manufacturer's mounting and power instructions.
- Keep a physical way to cut power within reach. STOP FORCES is a software request and can be delayed by a blocked driver. **If movement is unexpected or shutdown is unconfirmed, cut device power. Do not fight the lever or retry repeatedly.**
- Connect one AB9 in **Flight Simulation mode**. If the base has its own centring force, remove that effect before tuning. Avoid running two controllers against the same base. Disable other AB9 force plugins and close tools that write AB9 profiles. Installed DLLs need not be deleted. Other peripherals can keep their own software if it leaves the AB9 alone.
- Use 32-bit SimHub on 64-bit Windows with .NET Framework 4.8. Install SimHub separately. The game must accept keyboard bindings for the selected shift mode. No vJoy, SimHub Control Mapper or serial port configuration is required.

### Base preparation

Before engaging, record your torque limit and the base’s own spring, damper, inertia and friction settings. ShiftLab checks the configuration port. If any of these effects are active, it temporarily sets torque to zero, clears the four effects and verifies them before restoring the torque limit. The cleared effects stay at zero after Stop or uninstall. Close Cockpit, Pit House and other applications using the port before starting SimHub.

If preparation fails, stop testing. With ShiftLab closed, inspect the torque limit and effects in Cockpit. An interrupted write can leave settings partially changed. Verify the original limits before trying again.

## Install or update

**Replace both DLLs and install the supplied DashTemplates and AB9Visibility folders.** Back up your profiles before saving in the new format. [Read about profile migration](START-HERE.md#saved-favourites).

1. If upgrading, stop output and confirm release. Exit games and fully exit SimHub, including its tray icon. Back up the two old DLLs and the AB9Visibility folder outside SimHub. Back up `%LOCALAPPDATA%\ShiftLab`. Preserve `%LOCALAPPDATA%\ShiftLab-AB9-Visibility` in place.
2. Extract the Windows ZIP. Read START-HERE.txt and keep the Licences folder outside SimHub.
3. Copy the **contents** of `Install-x86` beside `SimHubWPF.exe`. Replace both DLLs together. Merge the supplied subfolders without removing your existing dashboards. The install directory should contain these items.

```text
SimHubWPF.exe
ShiftLab.dll
ShiftLabNative.dll
AB9Visibility/
    AB9-Visibility.exe
    Probe32.exe
    Probe64.exe
DashTemplates/ShiftLab AB9 Status/
```

4. Start SimHub and enable **ShiftLab AB9** if prompted. Open the page. Check for **1.40** and **Monitoring**. If upgrading, previous settings can include high gain. Check the gain even if the profile list says Default.
5. Leave DirectInput visibility as it is for a normal installation. Hiding is optional and can persist across applications. Read [Visibility and recovery](#visibility-and-recovery) before enabling it.

### Using ShiftLab with MOZA Pit House

1. Close Pit House and any other app using the AB9. Start SimHub first and wait for ShiftLab to show that it has reserved the AB9 port.
2. Open Pit House for your other MOZA hardware. Pit House may report that it cannot detect the AB9 while ShiftLab holds the port. Check that your other devices still work.
3. To use the AB9 elsewhere, exit the game and click the **ShiftLab logo** at the top left. Wait for the grey logo and disabled message. **Stop Forces** alone keeps the port reserved. Restart Pit House if it needs to detect the base again.
4. To switch back, close the other app and click the logo again. ShiftLab reconnects in monitoring mode with forces off.

ShiftLab starts enabled by default. Disabling it persists across profiles and SimHub restarts. It detects the assigned COM port automatically. This workaround can help with port conflicts, but ownership can change if SimHub reloads the plugin. If the port is busy, close competing apps or serial plugins and restart SimHub first.

## Pedal input

**GAME INPUT** is the default. Both pedals use live game telemetry. Existing installations need no changes.

**DIRECT** reads the controller axes you assign in SimHub, even with the game closed. This lets you test clutch pushback, gear grinding and throttle-dependent gear retention before driving.

1. Stop forces, select an H-pattern layout and click the cog beside **PEDALS**.
2. Choose **DIRECT**. Assign the clutch and throttle separately using SimHub’s axis picker. Move only the pedal being assigned.
3. Check the live readings before saving. Each should show 0% released and 100% fully pressed. Either assignment can be left empty.
4. Save, then start with low force and check the bite point. Game calibration, curves and dead zones can make the same pedal position read differently in the game.

A dash means the input is unavailable. DIRECT never switches to game pedals automatically. Without a clutch reading, clutch pushback, grinding and extra gear retention are bypassed. Without a throttle reading, there is no added throttle influence.

The choice applies across profiles and restarts. Switch back to **GAME INPUT** to use telemetry again without losing your mappings. RPM, speed and game gear still come from the game.

## Choosing a pattern

- **5+R** has a dedicated reverse below fifth. It never sends sixth. When locked at speed, the spring resists entering reverse and the reverse key is suppressed. Fifth stays available.
- **5+R/6** keeps the original shared slot. Speed at entry selects reverse or sixth until you return to neutral. A new selection needs valid speed telemetry. Legacy shared-slot profiles use this layout.
- **4+R and 6+R** protect both forward gears beside the reverse column against rightward pressure once seated. Withdraw into neutral before entering reverse.
- **R+4, R+5 and R+6** use a push-through wall to the left of first and second. Push forward for reverse. The lock prevents a new reverse selection.
- **7+R** keeps its existing shared push-through gate for seventh and reverse.

The optional **reverse speed lockout** appears on 4+R, 5+R, 6+R, R+4, R+5 and R+6. It defaults to 16 km/h and requests release below 12 km/h. A pause or temporary loss of speed holds the last request. When telemetry stops and the known game process is confirmed absent, the request clears. Unknown process identity retains the interlock. After a blocked reverse attempt, return to neutral. A diagonal shift towards the unused corner can still engage the adjacent forward gear, even when the marker is outside the rail. Return to neutral on the forward side of the divider to complete a pending change. An already engaged reverse stays selected until withdrawal. The monitor shows a red R when locked.


## Check the lever before driving

1. With forces off, move the lever gently and check that the monitor follows it. The map shows physical travel. The simulator may report a different gear.
2. Select **6+R**, **100% gate width** and **5% overall force**. Leave Polling at **5 ms**. Loading a profile while forces are active will release and automatically re-centre the lever. Check the incoming force level and keep clear.
3. Clear the lever path. Read the hover warning, then select **START FORCES**. Centring starts immediately. The lever may leave a gear and move towards centre. Wait for full pattern. Do not hold the lever against the guide.
4. Press **STOP FORCES**. Confirm forces cease and monitoring returns. If release is uncertain, cut power. Only proceed after a clean stop.
5. Re-engage at low gain. Check neutral and the six forward slots before increasing force in small increments. Test in practice, away from competitive sessions. Stop on oscillation or unexplained force loss.

## Bind the game

**Configure keys** accepts single keys including punctuation, arrows, navigation keys and numeric keypad operators. Press the key without modifiers. Escape cancels capture. Bind the same physical key in the game.

Use the game's control settings to assign the **top-row** digits. Typing the keys directly during setup avoids relying on active telemetry or a running motor.

| Game action | Default key |
|---|---|
| Gears 1 through 7, where available | Matching digit 1 through 7 |
| Neutral, if required | 0 |
| Reverse | 9 |
| Sequential downshift, push | `[` |
| Sequential upshift, pull | `]` |

H gears hold the key while selected. Leaving gear releases it immediately. After a mapped gear, 50 ms continuously in neutral triggers one 70 ms neutral pulse while driving. The pulse ends early on exit. Clear a row to disable its output. Sequential strokes tap a key. Existing saved bindings take precedence. To use the new defaults without disturbing custom gears, remap only the two sequential rows. Use **Configure keys** in monitoring or with forces active. Bindings are global across ShiftLab AB9 car profiles.

- **AC Rally** — Bind neutral to 0 and reverse to 9. Try 50 ms gearshift debounce as a starting point. Check a rapid 4→3→2, then deliberately pause in neutral and select second. Confirm the game accepts the next gear in both cases.
- **AC EVO** — If releasing a gear already selects neutral, leave 0 unbound to all actions in the game. Keep the ShiftLab mapping for Rally. Check that reverse is on 9 and test a fast 4→3 and a slow shift through neutral. ShiftLab still sends 0 on a long neutral stop unless you clear it globally.

In practice, confirm that SimHub sees the game and that the pedal bars move in the expected direction. Press the clutch past the threshold and try first, neutral and second. Check the game display as well as the monitor. If the game disagrees, check the foreground window, the key bindings and the game’s neutral behaviour.

## Dash Studio overlay

Enable Dash Studio in SimHub. The supplied ShiftLab AB9 Status template displays button actions, progress and the final force state. Its default top and right margins match on landscape displays. A saved SimHub placement overrides the default. If a layout is already displaying the template, ShiftLab uses it to avoid duplicates.

## Favourite gear layouts

Click a star in the layout dropdown to add or remove a favourite without changing layout. 6+R and Sequential are starred by default. Save and Save As include the current stars. Loading a saved profile restores its stars. Older profiles keep the current stars until saved again. Default restores 6+R and Sequential. Profile format 11 requires 1.31 or later. Back up the Profiles folder before overwriting older files if you may roll back.

Map `ShiftLab.ToggleFavorites` in SimHub Controls and events to a single press with repeat disabled. The previous `ShiftLab.ToggleSequential` assignment is registered as a hidden alias. Use only one mapping. Fewer than two stars disable cycling.

Press once to see the current layout. A cyan dot marks the current layout and an amber outline shows the selection. Each further press advances one favourite in menu order and resets the 2-second countdown. If the current layout is unstarred, it appears separately and the second press highlights the first favourite. The selector supports up to five stars. From an older set of more than five, the first five in menu order are used. Returning to the current pattern leaves forces and layout untouched. In monitoring, changing layout leaves forces off.

Test while stationary at low gain with the lever path clear. With forces active, committing a different layout releases the held key and stops output, then changes layout and waits for 500 ms of stillness on the same AB9 before automatically centring and engaging without a prompt. Keep the lever clear during the pause. Centring can start at any point within 30 seconds. Stop Forces cancels the wait. If the lever never settles, output stays off. The lever can move even if you started in gear. Wait for centring to finish. In monitoring, the same button changes layout with forces off.

Stop Forces cancels a pending restart. A late request or unconfirmed release prevents the restart. Check the status before trying again. Never retry through a stop warning.

## Force controls

In SimHub **Controls and events**, assign a single press, with repeat disabled, to `ShiftLab.ToggleForces`. The first press can move the lever immediately through the guided start without a confirmation dialog. A second press stops output or cancels pending recovery. Test both while stationary.

Separate actions are `ShiftLab.DisableForces` and `ShiftLab.AutoCentreAndEngage`. Avoid assigning multiple actions to the same press. Stop output explicitly before leaving the rig. Changing tabs, losing focus and pausing a game are not stop commands.

## Visibility and recovery

DirectInput visibility is optional and applies across applications. Leave the AB9 visible unless you have a reason to hide it. Assetto Corsa Rally can crash intermittently when starting a stage with a visible AB9. Auto-hide is a workaround. To try auto-hide, close games, choose **Enable DirectInput auto-hide** and restart SimHub. A pending request can be cancelled. Keep the visibility backup in place.

To restore visibility, close games, stop output and choose **Restore AB9 visibility**. Confirm Windows can see the base before removing the helper. If restoration is uncertain, close SimHub, retain the backup and use `Open-report.cmd` to view `%LOCALAPPDATA%\ShiftLab-AB9-Visibility\AB9-report.txt`.

| Symptom | What to do |
|---|---|
| No monitoring | Check power, USB, Flight Simulation mode and DirectInput. Input-only monitoring normally retries when the device becomes available. |
| Temporary loss of game or driver access | Keep clear. After confirmed release, an eligible guided start or active session can retry the same base for up to 30 seconds. Guided centring needs 500 ms of stability within the remaining time. Stop Forces cancels recovery. |
| Near-target stall | A single guided retry may follow movement towards home, two stop confirmations and a stable near-centre position on the same device. Keep clear. Stop cancels. |
| Device disconnected, watchdog stop or other centring failure | Expect forces to remain off. After release is verified, wait for monitoring and check the cause before starting manually. |
| Stop or release unconfirmed | Cut power. Resolve the fault before resuming. Do not repeatedly press Start. |
| Missing clutch or throttle readings | Check the PEDALS heading. For DIRECT, verify each assignment and connection. For GAME INPUT, check live game telemetry. |

Routine device health checks now run every 1,000 ms in steady driving. Conditions visible only through that check may take up to about 850 ms longer to detect than in 1.14. Startup, guided checks, watchdogs and stop verification keep their own timing.

Expand the monitor and use **Copy report** to capture the current state. Driver events are in `%LOCALAPPDATA%\ShiftLab\driver.log`. The visibility report is separate.

## Roll back or uninstall

1. Stop output and verify release. Close all games. If auto-hide is pending, cancel it. If hidden, **restore AB9 visibility before removing the tools** and verify Visible. See the relevant section of START-HERE.md if this fails.
2. Exit SimHub fully. Remove only the two ShiftLab DLLs and the dedicated AB9Visibility folder. For rollback, restore the previous matched pair, its helper folder and settings backup together.
3. Remove obsolete SimHub button bindings if uninstalling. Retain the visibility backup until normal discovery is verified. Keep your settings folder if you want your profiles later.
