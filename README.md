# ShiftLab AB9

A SimHub plugin that turns a MOZA AB9 flight base into a force-feedback H-pattern or sequential shifter. Choose from 16 H-patterns, feel the gate and detent, and use clutch and throttle telemetry to change how the lever resists a shift. Game input uses configurable keyboard bindings.

## First drive

Use the 0.49 Windows x86 release ZIP for 32-bit SimHub on 64-bit Windows. Read the [installation and first-drive guide](COMMUNITY-SETUP.md) before enabling output. SimHub is installed separately. Use one AB9 in Flight Simulation mode and disable other controllers that drive its forces.

**Keep the lever path clear and the power cutoff accessible.** Guided starts, mode changes and automatic recovery can move the lever. Test at low gain while stationary. If shutdown is unconfirmed, cut power and investigate.

Map a single press of `ShiftLab.ToggleForces` to engage or stop. Map `ShiftLab.ToggleSequential` to switch between Sequential and your last H-pattern. With forces on, let the lever settle and centre before shifting. With forces off, the layout changes without engaging.

## Compatibility

Most driving tests used 5+R and 6+R. In AC Rally, testing found intermittent stage-start crashes when the AB9 was visible to DirectInput. The optional visibility control affects other applications too. Restore visibility before uninstalling. If a game holds a gear on key release, bind Neutral to 0. Clear that mapping when the game handles neutral automatically.

## Development

See [build instructions](BUILD.md), [source history](PORT.md), [licence](LICENSE.txt) and [attribution](THIRD_PARTY_NOTICES.md). The [research report](docs/Research.md) separates observations on the AB9 from replay and simulated device results.
