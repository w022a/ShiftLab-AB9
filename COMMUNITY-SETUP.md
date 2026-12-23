# ShiftLab AB9 · First drive

**Please update before using engine vibration.** Strong vibration was reported on earlier builds. In 0.84, the maximum engine vibration command is one tenth of the previous maximum in both H-pattern and sequential modes. This limit applies only to engine vibration. Overall Force, springs, clutch grind and torque lock are unchanged.

| Previous strength | 0.84 strength |
| --- | --- |
| 1% | 10% |
| 5% (default) | 50% |
| 10% or higher | 100% |
| Off | Off |

The higher displayed number reflects the new scale. Existing settings convert automatically and saved profiles convert when loaded. Back up `%LOCALAPPDATA%\ShiftLab` before upgrading. Use **Save As** to keep older profiles for rollback. Profiles saved in 0.84 use format 7 and cannot be loaded by 0.83.

**Download `ShiftLab-AB9-0.92-x86.zip` for 32-bit SimHub on 64-bit Windows.** Back up `%LOCALAPPDATA%\ShiftLab`, stop forces, confirm release and close SimHub completely. If upgrading from 0.88, replace only `ShiftLab.dll` from `Install-x86` beside `SimHubWPF.exe`. For a new installation or an earlier version, copy the entire contents of `Install-x86` and preserve its subfolders. Reopen SimHub and check that ShiftLab shows **0.92**.

**0.92 base preparation.** Engagement, mode changes and recovery check the AB9 configuration port. If any onboard spring, damper, inertia or friction is nonzero, ShiftLab temporarily sets torque to zero, clears those four effects, verifies them and restores the previous torque limit. The four effects stay at zero after Stop or uninstall. Record the original values before testing. Rolling back the DLLs will not restore them.

Use one AB9 in Flight Base mode with DirectInput enabled. Close other force controllers and port users, including Cockpit and Pit House, before the test. Keep the lever clear with power cutoff accessible. The hardware spring can release abruptly. With the game closed, set both gains to 5% before engaging. Check **Last preparation** in expanded diagnostics. If preparation fails, stop testing. Cut power for unexpected movement or uncertain shutdown. With ShiftLab closed, inspect torque and all four base effects in Cockpit. An interrupted write can leave torque at zero or settings partially changed. Verify the original limits before trying again.

**0.92 · Windows x86 plugin · MOZA AB9 only**

## Before power or movement

- Secure the base and lever. Check the full sweep for fingers, cables, the seat and nearby controls. Keep other people clear. Follow the base manufacturer's mounting and power instructions.
- Keep a physical way to cut power within reach. STOP FORCES is a software request and can be delayed by a blocked driver. **If movement is unexpected or shutdown is unconfirmed, cut device power. Do not fight the lever or retry repeatedly.**
- Connect one AB9 in **Flight Simulation mode**. If the base has its own centring force, remove that effect before tuning. Avoid running two controllers against the same base. Disable other AB9 force plugins and close tools that write AB9 profiles. Installed DLLs need not be deleted. Other peripherals can keep their own software if it leaves the AB9 alone.
- Use 32-bit SimHub on 64-bit Windows with .NET Framework 4.8. Install SimHub separately. The game must accept keyboard bindings for the selected shift mode. No vJoy, SimHub Control Mapper or serial port configuration is required.

## Install or update

1. If upgrading, stop output and confirm release. Exit games and fully exit SimHub, including its tray icon. Back up the two old DLLs and the AB9Visibility folder outside SimHub. Back up `%LOCALAPPDATA%\ShiftLab`. Preserve `%LOCALAPPDATA%\ShiftLab-AB9-Visibility` in place.
2. Extract the complete Windows ZIP locally. Check its SHA-256 against the release digest before running files. Run `CHECK_WINDOWS.cmd` from the extracted folder. Look for the matching x86 plugin and **ABI 182**. If any check fails, stop. The check loads the native DLL to read its version without opening the device. It does not authenticate the publisher.
3. Copy the **contents** of `Install-x86` beside `SimHubWPF.exe`. Replace both DLLs together. Keep the subfolder intact. The install directory should contain these items.

```text
SimHubWPF.exe
ShiftLab.dll
ShiftLabNative.dll
AB9Visibility/
    AB9-Visibility.exe
    Probe32.exe
    Probe64.exe
```

4. Start SimHub and enable **ShiftLab AB9** if prompted. Open the page. Check for **0.92** and **Monitoring**. If upgrading, previous settings can include high gain. Check the gain even if the profile list says Default.
5. Leave DirectInput visibility as it is for a normal installation. Hiding is optional and can persist across applications. Read the relevant section of START-HERE.md first if you need it.

## Choosing a pattern

- **5+R** has a dedicated reverse below fifth. It never sends sixth. When locked at speed, the spring resists entering reverse and the reverse key is suppressed. Fifth stays available.
- **5+R/6** keeps the original shared slot. Speed at entry selects reverse or sixth until you return to neutral. A new selection needs valid speed telemetry. Existing 5+R profiles retain this behaviour under the new name.
- **4+R and 6+R** protect both forward gears beside the reverse column against rightward pressure once seated. Withdraw into neutral before entering reverse.
- **R+4, R+5 and R+6** use a push-through wall to the left of first and second. Push forward for reverse. At speed with the lock active, the outer column selects first or second.
- **7+R** keeps its existing shared push-through gate for seventh and reverse.

The optional **reverse speed lockout** appears on 4+R, 5+R, 6+R, R+4, R+5 and R+6. It defaults to 16 km/h and requests release below 12 km/h. A missing speed update holds the previous request. A new session without speed starts unlocked. Return to neutral on the forward side of the divider to complete a pending change. An already engaged reverse stays selected until withdrawal. The monitor shows a red R when locked.


## Check the lever before driving

1. With forces off, move the lever gently and check that the monitor follows it. The map shows physical travel. The simulator may report a different gear.
2. Select **6+R**, **Angled Wide** and **5% overall force**. Leave the active delay at **5 ms**. Stop output before configuring keys. Loading a profile while forces are active will release and automatically re-centre the lever. Check the incoming force level and keep clear.
3. Clear the lever path. Select **START FORCES** and read the prompt. The lever may leave a gear and move towards centre. Wait for full pattern. Do not hold the lever against the guide.
4. Press **STOP FORCES**. Confirm forces cease and monitoring returns. If release is uncertain, cut power. Only proceed after a clean stop.
5. Re-engage at low gain. Check neutral and the six forward slots before increasing force in small increments. Test in practice, away from competitive sessions. Stop on oscillation or unexplained force loss.

## Bind the game

With output stopped, **Configure keys** accepts single keys including punctuation, arrows, navigation keys and numeric keypad operators. Press the key without modifiers. Escape cancels capture. Bind the same physical key in the game.

Use the game's control settings to assign the **top-row** digits. Typing the keys directly during setup avoids relying on active telemetry or a running motor.

| Game action | Default key |
|---|---|
| Gears 1 through 7, where available | Matching digit 1 through 7 |
| Neutral, if required | 0 |
| Reverse | 9 |
| Sequential downshift, push | `[` |
| Sequential upshift, pull | `]` |

H gears hold the key while selected. Leaving gear releases it immediately. After a mapped gear, 50 ms continuously in neutral triggers one 70 ms neutral pulse while driving. The pulse ends early on exit. Clear a row to disable its output. Sequential strokes tap a key. Existing saved bindings take precedence. To use the new defaults without disturbing custom gears, remap only the two sequential rows. Use **Configure keys** while stopped. Bindings are global across ShiftLab AB9 car profiles.

- **AC Rally** — Bind neutral to 0 and reverse to 9. Try 50 ms gearshift debounce as a starting point. Check a rapid 4→3→2, then deliberately pause in neutral and select second. Confirm the game accepts the next gear in both cases.
- **AC EVO** — If releasing a gear already selects neutral, leave 0 unbound to all actions in the game. Keep the ShiftLab mapping for Rally. Check that reverse is on 9 and test a fast 4→3 and a slow shift through neutral. ShiftLab still sends 0 on a long neutral stop unless you clear it globally.

In practice, confirm that SimHub sees the game and that the pedal bars move in the expected direction. Press the clutch past the threshold and try first, neutral and second. Check the game display as well as the monitor. If either disagrees, see the relevant section of START-HERE.md.

## Bind a button box

## Switching between H-pattern and Sequential

In SimHub **Controls and events**, bind a spare button to `ShiftLab.ToggleSequential` on a single press with repeat disabled. Press once for Sequential and again to return to the last H-pattern selected. If there is no previous H-pattern, the fallback is 6+R. This changes only the layout. Check the gain and game bindings for both modes.

Test while stationary at low gain with the lever path clear. With forces active, the button releases the held key and stops output, then changes layout and waits for 500 ms of stillness on the same AB9 before automatically centring and engaging without a prompt. Keep the lever clear during the pause. If movement continues for five seconds, output stays off. The lever can move even if you started in gear. Wait for centring to finish. In monitoring, the same button changes layout with forces off.

Stop Forces cancels a pending restart. A late request or unconfirmed release prevents the restart. Check the status before trying again. Never retry through a stop warning.

## Force controls

In SimHub **Controls and events**, assign a single press, with repeat disabled, to `ShiftLab.ToggleForces`. The first press can move the lever immediately through the guided start without a confirmation dialog. A second press stops output or cancels pending recovery. Test both while stationary.

Separate actions are `ShiftLab.DisableForces` and `ShiftLab.AutoCentreAndEngage`. Avoid assigning multiple actions to the same press. Stop output explicitly before leaving the rig. Changing tabs, losing focus and pausing a game are not stop commands.

## Roll back or uninstall

1. Stop output and verify release. Close all games. If auto-hide is pending, cancel it. If hidden, **restore AB9 visibility before removing the tools** and verify Visible. See the relevant section of START-HERE.md if this fails.
2. Exit SimHub fully. Remove only the two ShiftLab DLLs and the dedicated AB9Visibility folder. For rollback, restore the previous matched pair, its helper folder and settings backup together.
3. Remove obsolete SimHub button bindings if uninstalling. Retain the visibility backup until normal discovery is verified. Keep your settings folder if you want your profiles later.

## Update notices

Opening the settings page checks the public GitHub releases API at most once per 24 hours. The request contains no profile, telemetry or device data. The timestamp and any newer stable tag are cached in `%LOCALAPPDATA%\ShiftLab\release-check.txt`. Click **View release** to open GitHub in your browser. No files are installed automatically. A failed check stays silent and does not prevent offline use.
