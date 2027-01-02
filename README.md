# ShiftLab AB9

ShiftLab turns a MOZA AB9 flight base into a force-feedback shifter. Choose one of eight H-patterns or Sequential, bind the **ShiftLab AB9** controller in your game and tune the mechanical feel from one SimHub page.

**[Download ShiftLab AB9 1.61 for Windows x86](https://github.com/w022a/ShiftLab-AB9/releases/tag/v1.61)** · [Video walkthrough of an earlier version](https://youtu.be/Uyb9QfIHj5o)

**[Report a bug](https://github.com/w022a/ShiftLab-AB9/issues/new?template=bug.md)** · **[Request a feature](https://github.com/w022a/ShiftLab-AB9/issues/new?template=feature.md)** · [View existing issues](https://github.com/w022a/ShiftLab-AB9/issues) · **[Research findings](docs/Research.md)**

[Releases](https://github.com/w022a/ShiftLab-AB9/releases) · [Tuning](TUNING.md) · [Changes](CHANGELOG.md) · [Build](BUILD.md) · [Architecture](ARCHITECTURE.md)

> [!WARNING]
> **Risk of injury and equipment damage. Use ShiftLab AB9 at your own risk.**
>
> ShiftLab controls the motors in the [MOZA AB9](https://uk.mozaracing.com/products/ab9-base), which MOZA rates at **12 N·m peak torque**. The lever can move suddenly during engagement, mode changes or automatic recovery, even when the game is closed. It can strike or trap fingers and damage nearby equipment.
>
> Secure the base and lever, keep everyone clear of the full travel path during startup and keep a physical power cutoff within reach. Check the gain before every test, especially after loading a saved profile. Start at **5% gain**. If the lever oscillates, moves unexpectedly or fails to stop, **cut power to the base immediately**. Do not try to restrain the lever. A stalled driver can delay the software stop.

**Independent community project.** ShiftLab AB9 is not affiliated with, authorised by, endorsed by or supported by MOZA Racing. MOZA and AB9 are used solely to identify compatible hardware.

**Warranty and liability.** This software is provided as is, without warranty, to the fullest extent permitted by applicable law. To that same extent, the authors and contributors accept no responsibility for personal injury, damage to equipment or other property, or other loss arising from installation or use. Nothing in this notice excludes or limits liability that cannot legally be excluded or limited.

## Upgrading from 1.40

**SimHub 9.13.15 or newer is required.** ShiftLab now uses SimHub’s native virtual controller for every game. Replace your old keyboard bindings with the controller buttons below. No vJoy or separate mapping profile is needed.

Back up your profiles before saving them in the new format. The old `AB9Visibility` helper folder is no longer used. Once you have backed it up, you can remove that ShiftLab folder from SimHub. Keep the new recovery script with the extracted release files.

## Installation

1. Use 32-bit SimHub 9.13.15 or later on 64-bit Windows. Power on one AB9 in Flight mode. Stop forces and exit games, SimHub and MOZA configuration tools before copying files.
2. Back up your existing DLLs and `%LOCALAPPDATA%\ShiftLab`. Extract the release ZIP. Copy the **contents** of `Install-x86` into the folder containing `SimHubWPF.exe`. Replace both DLLs and merge DashTemplates. Keep the whole extracted package for recovery.
3. Start SimHub before Pit House. Enable ShiftLab AB9 in SimHub. ShiftLab requests installation in virtual controller slot 4 if missing. Approve Windows setup or restart if requested. If another controller owns that slot, resolve the conflict before trying again.
4. Leave forces off and start with **6+R**. Open `joy.cpl`, select ShiftLab AB9 and open **Properties → Test**. Move from fourth to neutral to fifth. You should see button 4, no buttons and then button 5.
5. Bind the buttons in each game. Verify pedal movement and the bite point. With the lever clear, start at 5% overall force and use the engagement control. Saved profiles can override the initial gain.

## Choosing a pattern

| Layout | Behaviour |
|---|---|
| 5+R, 4+R, 6+R, 7+R | Dedicated reverse on the right |
| R+4, R+5, R+6 | Dedicated reverse on the left |
| 5+R/6 | Shared position selects sixth at or above the speed threshold and reverse below it. Requires valid speed data and retains the decision until withdrawal. |
| Sequential | Pull to shift up and push to shift down. Return through the reset region before the next shift. |

| Controller button | Function |
|---|---|
| 1–7 | Forward gears, held while seated |
| 8 | Reverse |
| 9 and 10 | Sequential up and down, one 30 ms pulse per stroke |

Neutral releases every button. Monitoring works outside games. H-pattern reports refresh once a second. Game pause and focus changes do not trigger artificial releases.

In SimHub **Controls and events**, bind `ShiftLab.ToggleForces` or the separate `ShiftLab.AutoCentreAndEngage` and `ShiftLab.DisableForces` actions. Star layouts in the menu and bind `ShiftLab.ToggleFavorites` once with repeat off. The older ToggleSequential assignment still works as an alias.

## Releasing the base

| Action | Physical AB9 | Virtual controller |
|---|---|---|
| Stop forces | Remains reserved and hidden from ordinary DirectInput enumeration | Reports gear positions |
| Disable via ShiftLab logo | Releases the base and attempts to restore its visibility | Remains installed, inactive |
| Quit SimHub | Attempts to restore visibility | Remains installed, inactive |
| Disable in SimHub’s plugin list | Attempts to restore visibility | Requests removal when SimHub confirms the plugin is absent and both slot names match |

Close games before switching applications. Reloads can briefly change the controller list. Earlier testing found intermittent AC Rally stage-start crashes when the physical AB9 was visible. A verified recovery can centre and re-engage the lever automatically. Keep its travel clear after a fault.

## Recovery

Fully quit SimHub and close games and controller tools. Run `restore-ab9-visibility.cmd` from the extracted ZIP under the same Windows account. Choose **1** for physical visibility, **2** for virtual controller removal or **3** for both. Physical recovery uses the bundled DLL and a verified backup. Virtual removal uses SimHub's installed utility, so run it before uninstalling SimHub. Reinstallation may require rebinding.

For support, include the version, gear transition, game and relevant redacted entries from `%LOCALAPPDATA%\ShiftLab\driver.log` or `%LOCALAPPDATA%\ShiftLab-AB9-Visibility\AB9-report.txt`. [Report an issue](https://github.com/w022a/ShiftLab-AB9/issues/new/choose).

## Development and credit

Start with the [build guide](BUILD.md) and [architecture map](ARCHITECTURE.md). The [research notes](docs/Research.md) preserve the experiments behind the design.

ShiftLab is distributed under [GPL v3](LICENSE.txt). Thanks to Ken Monteith for BonusFFB, giantorth and the AZOM contributors, and Gugic and the AB9 Active Shifter contributors. See [attribution and changes](THIRD_PARTY_NOTICES.md).
