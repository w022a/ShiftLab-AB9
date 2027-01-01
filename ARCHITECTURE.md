# How ShiftLab works

Start with [Host.cs](Plugin/Lifecycle/Host.cs) for plugin lifetime, [PluginSession.cs](Plugin/Lifecycle/PluginSession.cs) for the worker and [ControllerRoute.cs](Plugin/Controller/ControllerRoute.cs) for the button decision.

## From lever to game

1. SimHub calls Host.Init. The reusable Host creates a fresh PluginSession, which checks compatibility and loads preferences. A disabled session does not start monitoring.
2. The session reserves the configuration port and asks the native DLL to hide the physical AB9. Monitoring waits for verification. The visibility code records the original settings before changing them. A base already hidden by another application has no ShiftLab backup to restore.
3. The DirectInput worker reads position and calls [Core.h](Native/Physics/Core.h). The core combines two axes with tuning and telemetry to calculate forces and the physical gear. The monitoring path keeps forces off.
4. ControllerRoute converts the physical sample into a button. ControllerOutput serialises reports on a dedicated thread. SimHubButtons talks to SimHub's controller driver. The H-pattern state refreshes every second, while a sequential stroke produces a single pulse. The shared 6/R gate needs fresh speed information for its first decision.
5. The settings page and dashboard read snapshots. A hover illustration does not send forces. The game controls how it handles held buttons after a pause.

## Where to make a change

| Area | Source | Regression checks |
|---|---|---|
| Plugin loading, disablement and game switches | Plugin/Lifecycle | Tests/Managed/Lifecycle and Core/ActionHarness.cs |
| Slot identity, installation and reports | Plugin/Controller | Lifecycle/ControllerTests.cs and Core/ButtonTests.cs |
| Port reservation and visibility | Plugin/Hardware and Native/Visibility | Lifecycle/StartupTests.cs, Core/BaseTests.cs and Native/VisibilityTest.cpp |
| Telemetry and pedals | Plugin/Telemetry | Core/PedalTests.cs and Core/Program.cs |
| Layout IDs, profiles and defaults | Plugin/Settings | Core/ProfilesTest.cs |
| Screen, hover artwork and dashboard properties | Plugin/UI, Plugin/Assets and DashTemplates | Core/MonitorTextTest.cs and Core/OverlayTests.cs |
| H-pattern, sequential and assist calculations | Native/Physics | Tests/Native/Test.cpp and trajectory replays |
| Device acquisition, effects and watchdog | Native/DirectInput | Tests/Native/DriverTest.cpp |

Core and Lifecycle in the checks column are under `Tests/Managed`. Native tests are under `Tests/Native`.

## Three different kinds of stop

**Stop forces** returns to monitoring. The physical base stays reserved. **Logo disable** persists a user preference across profiles, releases the base and leaves the virtual controller installed. **SimHub plugin disable** can remove the virtual slot.

SimHub also calls End during game changes. End releases the current session. FinalizePlugin requests removal only when the plugin has ended, the previous and current managers are not exiting, and the current nonempty plugin list excludes ShiftLab. It rechecks before issuing the request. The registration and every matching HID name must agree. Uncertain ownership leaves the slot alone.

The [recovery script](restore-ab9-visibility.cmd) provides independent physical restore and virtual removal paths. Physical restoration uses the native DLL in the extracted ZIP. Virtual removal requires the installed SimHub utility. Keep the same ownership checks in both paths.

## Fork checklist

- Change the plugin identity in Host.cs, project assembly name, WPF resource URIs, embedded resource names and dashboard bindings together. Check SimHub action names and the settings directory before installing alongside the original.
- Choose a distinct controller name and slot in ControllerSlot.cs. Keep the product ID, registered name and slot arguments in the recovery script consistent. The original uses VID 8888 and PID 9784 in hexadecimal for slot 4. Never remove a slot based on its number alone.
- Change the GitHub repository in Plugin/Settings/ReleaseCheck.cs, release links and issue templates. Otherwise update notifications will point to the upstream project.
- Preserve stored layout IDs. Add new IDs to Layouts.cs and the native pattern table together. Use Profiles.cs for defaults and explicit migrations. Preserve unknown preferences when retiring a setting.
- For other hardware, review BaseSetup.cs, Engine.cpp and Visibility.cpp together. The USB configuration protocol, device identity and backup checks are AB9-specific. Do not send AB9 setup commands to another device.
- Compare the interop types in Plugin/Telemetry/Feed.cs and Native/Physics/Tuning.h before changing any field. Keep release verification, motor interlocks and watchdog tests intact.
- Retain the original source headers, [licence](LICENSE.txt) and [credits](THIRD_PARTY_NOTICES.md). Read the [research notes](docs/Research.md) for the limits of the offline models.
