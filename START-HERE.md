# ShiftLab AB9 1.26 · Community release

**Keep the lever path clear and a physical power cutoff within reach.** Start Forces can move the lever out of gear and across neutral immediately. Actual force may exceed the requested gain. Effects can remain loaded if SimHub or the driver stops responding. If movement is unexpected or stopping is uncertain, cut base power.

## Changes in 1.26

- **Adaptive engine vibration.** If the lever starts bouncing rapidly from side to side, ShiftLab reduces engine vibration and gradually brings it back as the lever settles. This works in gear in H-pattern and throughout the sequential channel, including centre. Fore/aft movement alone leaves vibration unchanged. The limiter leaves the springs and vibration frequency alone.
- **Updated defaults.** H-pattern Lateral Strength rises from 35% to 40% and Shift Resistance from 20% to 25%. Engine Vibration strength rises from 20% to 30% in both modes. Existing saved settings stay in place.

## Install or upgrade

Keep the lever path clear during recovery or a layout change. Centring can begin as soon as the lever settles. Stop Forces cancels the wait.

1. Stop forces, confirm release and close the game and SimHub, including the tray icon. Back up the installed DLLs, helper folder and `%LOCALAPPDATA%\ShiftLab`. Preserve any visibility backup in place.
2. Extract the ZIP. Run `CHECK_WINDOWS.cmd` from the extracted directory. Expect **1.26.0.0** and **ABI 200**. If verification fails, keep the previous installation.
3. Copy the contents of `Install-x86` into the folder containing `SimHubWPF.exe`. Replace **ShiftLab.dll and ShiftLabNative.dll together**. Keep the AB9Visibility and ShiftLab-Licences folders intact.
4. Open SimHub and confirm **1.26** and **Monitoring**. Check the selected profile and Overall Force. The factory gain is 5%, but upgrading retains previous settings. Save a named copy of any unsaved tuning before loading another profile.

For a first installation, read [the full setup guide](COMMUNITY-SETUP.md) before engaging forces.

## Profiles and tuning

**Trying the new defaults.** Save your current tuning under a separate name. With forces off, choose **Default → Load**. The new H-pattern preset uses Dynamic entrances, 100% gate width, 35% neutral zone, 45% grind point, 30% damper, 40% lateral strength, 25% shift resistance and 50% detent strength. Gear retention is 60%, throttle influence is 40% and engine vibration strength is 30%.

Named 0.97 profiles load with Round entrances and 100% gate width. Their previously linked neutral zone becomes a fixed value. Keep a backup for rollback because 0.97 cannot read profiles saved in 1.26.

See [Tuning](TUNING.md) for the full list.

## Before engaging

Use one securely mounted AB9 with DirectInput enabled in Flight Simulation mode. Close other force controllers and applications using the configuration port. Record the base torque limit and onboard spring, damper, inertia and friction values. When preparation finds nonzero effects, ShiftLab temporarily reduces torque to zero, clears those four effects, verifies them and restores the previous torque limit. **The four onboard effects stay at zero after stopping or uninstalling.** If preparation is interrupted, check the base settings before retrying.

Start at **5% Overall Force** in each mode. Keep clear during centring, active profile or layout changes and automatic recovery. Stop Forces cancels a pending restart. Changing tabs, leaving a game or pausing does not stop output.

## First drive

With forces at 5%, check that the lever releases when you stop. In 6+R, try a diagonal shift from fourth to fifth and slide between fifth and sixth. A quick diagonal can select fifth at normal detent depth even if the dot moves outside the drawn rail. For reverse, start in neutral on the driving side, push sideways through the wall and then pull back. Check the gear indicator before using it in a game.

**Assetto Corsa Rally.** Intermittent stage-start crashes can still occur with the AB9 visible to DirectInput. Optional auto-hide is a workaround. It affects other applications and can persist after exit. Restore visibility before uninstalling. [Visibility instructions](COMMUNITY-SETUP.md#visibility-and-recovery)

## Before racing

- With the game closed, check the diagram follows the lever. Start and stop at low gain before driving. Confirm the lever releases and monitoring returns.
- In practice, check a straight 4→3, diagonal 4→5 and 2→3, then pause in neutral. With Dynamic selected, the opposite entrances should return to symmetry after settling.
- Compare neutral centring with your previous profile. At 0% Fore/Aft Strength, the extra return spring is off.
- Check the clutch and throttle bars with live telemetry. Verify that releasing the clutch changes retention and that the game accepts the expected key.
- If you use Sequential, check both strokes and the reset point. Check Shift Resistance affects the effort before the click.

Stop on unexpected movement, oscillation or unexplained loss of force. Expand the monitor and use **Copy report** to record a fault.

## Rollback

Stop output and confirm release. Exit the game and SimHub. Restore both previous DLLs, the matching helper folder and your backed-up settings together. Restoring plugin files does not restore onboard effects or DirectInput visibility. See [visibility and recovery](COMMUNITY-SETUP.md#visibility-and-recovery).
