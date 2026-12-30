# ShiftLab AB9 1.40 · Windows x86 community release

> [!WARNING]
> The AB9 can move during startup, layout changes and recovery. Secure the base, keep the lever path clear and keep a physical power cutoff within reach. Start at 5% overall force in each mode with the game closed. Cut power if movement is unexpected or stopping is uncertain.

## Install or update

**Upgrading from 1.26?** Your existing Toggle Sequential assignment now opens the favourites selector. Use just one mapping. Older profiles keep your current stars until you save them again. Back up your profiles before saving because 1.26 cannot read the new format.

1. Stop forces, confirm release and exit the game and SimHub, including the tray icon. Back up both DLLs, AB9Visibility, the ShiftLab AB9 Status template and your settings outside SimHub.
2. Extract the ZIP and read START-HERE.txt.
3. Copy **everything inside Install-x86** into the SimHub folder beside SimHubWPF.exe. Merge folders and replace matching files. Leave unrelated dashboards and plugins in place.
4. Restart SimHub with Dash Studio enabled. Confirm 1.40 and Monitoring. Use your existing button first. For a new assignment choose ShiftLab.ToggleFavorites in Controls and events, single press with repeat disabled. Never map both names to the same button.

All notices are in Licences in the ZIP. The old ShiftLab-Licences folder can stay in place after an upgrade. The plugin does not read it.

### Using ShiftLab with MOZA Pit House

1. Close Pit House and any other app using the AB9. Start SimHub first and wait for ShiftLab to show that it has reserved the AB9 port.
2. Open Pit House for your other MOZA hardware. Pit House may report that it cannot detect the AB9 while ShiftLab holds the port. Check that your other devices still work.
3. To use the AB9 elsewhere, exit the game and click the **ShiftLab logo** at the top left. Wait for the grey logo and disabled message. **Stop Forces** alone keeps the port reserved. Restart Pit House if it needs to detect the base again.
4. To switch back, close the other app and click the logo again. ShiftLab reconnects in monitoring mode with forces off.

ShiftLab starts enabled by default. Disabling it persists across profiles and SimHub restarts. It detects the assigned COM port automatically. This workaround can help with port conflicts, but ownership can change if SimHub reloads the plugin. If the port is busy, close competing apps or serial plugins and restart SimHub first.

[Choose GAME INPUT or DIRECT and test your pedals](COMMUNITY-SETUP.md#pedal-input).

## Overlay

Check the white and teal ShiftLab AB9 title on the selector and force status views. The default 360 × 78 overlay sits 72 pixels from the top and right on a 3440 × 1440 display at 100% scaling. A saved SimHub placement takes precedence. The driver log records the position used.

## Saved favourites

Save and Save As include the current stars. Loading a saved profile restores its stars. Older profiles keep the current stars until saved again. Default restores 6+R and Sequential. Profile format 11 requires 1.31 or later. Back up the Profiles folder before overwriting older files if you may roll back.

## First checks

Keep the car stationary, the lever path clear and a physical power cutoff within reach. Start with 5% overall force in both modes. The lever can move automatically when the countdown finishes. Cut power if movement is unexpected or stopping is uncertain.

Press once to see the current layout. A cyan dot marks the current layout and an amber outline shows the selection. Each further press advances one favourite in menu order and resets the 2-second countdown. If the current layout is unstarred, it appears separately and the second press highlights the first favourite. The selector supports up to five stars. From an older set of more than five, the first five in menu order are used.

1. With forces off, press once and wait. The selector should close without changing anything.
2. Press twice and wait. Check that the chosen layout applies with forces still off.
3. With only 6+R and Sequential starred and one active, enable forces. Press three times with less than 2 seconds between presses. The highlight should return to the active layout and forces should continue uninterrupted.
4. Press twice and wait. The new selection should trigger one guided restart. Check that Disable Forces during another preview cancels it and stops forces.
5. Try five stars, then fewer than two. With fewer than two, the button does nothing. With forces off, save two test profiles with different stars. Switch between them and check that each restores its own set.

If feedback is missing, check the supplied template and `%LOCALAPPDATA%\ShiftLab\driver.log`. To roll back, stop forces, confirm release, exit SimHub and restore your backed-up installation and settings.

**Assetto Corsa Rally** can still crash at stage start with the AB9 visible to DirectInput. Optional auto-hide affects other applications and can persist after exit. Restore visibility before uninstalling. [Setup and recovery](COMMUNITY-SETUP.md)
