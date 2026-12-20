# ShiftLab AB9

**[Watch the ShiftLab AB9 introduction on YouTube](https://youtu.be/2bC125jg7LM)**

**[Download ShiftLab AB9 0.62 for Windows x86](https://github.com/w022a/ShiftLab-AB9/releases/tag/v0.62)** · [Installation and first drive](COMMUNITY-SETUP.md) · [Compatibility](#compatibility) · [Acknowledgements](#acknowledgements)

**[Report a bug](https://github.com/w022a/ShiftLab-AB9/issues/new?template=bug.md)** · **[Request a feature](https://github.com/w022a/ShiftLab-AB9/issues/new?template=feature.md)** · [View existing issues](https://github.com/w022a/ShiftLab-AB9/issues) · **[Research findings](docs/Research.md)**

A SimHub plugin that turns a MOZA AB9 flight base into a force-feedback H-pattern or sequential shifter. Choose from 17 H-patterns, feel the gate and detent, and use clutch and throttle telemetry to change how the lever resists a shift. Game input uses configurable keyboard bindings.

> [!WARNING]
> **Risk of injury and equipment damage. Use ShiftLab AB9 at your own risk.**
>
> ShiftLab controls the motors in the [MOZA AB9](https://uk.mozaracing.com/products/ab9-base), which MOZA rates at **12 N·m peak torque**. The lever can move suddenly during engagement, mode changes or automatic recovery, even when the game is closed. It can strike or trap fingers and damage nearby equipment.
>
> Secure the base and lever, keep everyone clear of the full travel path during startup and keep a physical power cutoff within reach. Check the gain before every test, especially after loading a saved profile. Start at **5% gain**. If the lever oscillates, moves unexpectedly or fails to stop, **cut power to the base immediately**. Do not try to restrain the lever. A stalled driver can delay the software stop.

> [!IMPORTANT]
> **Before you engage forces, record your AB9 settings.** ShiftLab clears the base’s own spring, damper, inertia and friction so the plugin can control those effects. They stay at zero after you stop, uninstall or roll back. Restore them in MOZA Cockpit if you use the base for other purposes. An interrupted setup can leave the torque limit at zero. [Read the setup and recovery steps](COMMUNITY-SETUP.md) before trying again.

**Independent community project.** ShiftLab AB9 is not affiliated with, authorised by, endorsed by or supported by MOZA Racing. MOZA and AB9 are used solely to identify compatible hardware.

**Warranty and liability.** This software is provided as is, without warranty, to the fullest extent permitted by applicable law. To that same extent, the authors and contributors accept no responsibility for personal injury, damage to equipment or other property, or other loss arising from installation or use. Nothing in this notice excludes or limits liability that cannot legally be excluded or limited.

## Design philosophy

> **Every feature should earn its place by improving the driving experience.**

The aim of ShiftLab AB9 is to transform the MOZA AB9 into a convincing, high-quality active gearbox, offering a compelling alternative to significantly more expensive dedicated active shifters.

### 1. Exceptional out-of-the-box experience

- Carefully tuned defaults based on extensive driving tests.
- No manual calibration or complex initial configuration.
- A usable gearbox from the first engagement.
- A single-page interface.
- Meaningful settings without overwhelming the user.
- Easily save and load profiles for different cars and gearbox characteristics.

### 2. Mechanical authenticity

- Convincing physical gates, detents and gear engagement.
- Natural resistance when shifting under load.
- Clutch-dependent gear entry, grinding and torque lock.
- Progressive, tactile feedback that feels mechanical.

### 3. Shift quality above feature quantity

- Particular emphasis on 5+R, 6+R and 7+R H-pattern gearboxes.
- Forgiving, natural gear entrances without compromising the distinction between gears.
- Reliable shifting under aggressive racing conditions.
- Continual refinement through actual driving experience.

### 4. Stability and performance

- Avoid oscillation and maintain predictable force behaviour.
- Low processing overhead and minimal DirectInput traffic.
- Consistent frame pacing.
- Resilient operation across game launches, interruptions and transitions.

### 5. Simplicity

- No unnecessary dependencies, background applications or virtual controllers.
- Simple button-box integration.

### 6. Game independence

- No hardcoded game-specific behaviour.
- Standard keyboard output for broad compatibility.
- Standardised SimHub telemetry wherever available.
- Useful mechanical behaviour even without game telemetry.

### 7. Accessibility and openness

- Freely available to the community.
- Open source, with appropriate upstream attribution.
- Transparent documentation of successful and unsuccessful experiments.
- Encouragement of further community research and development.

Throughout development, features have been deliberately removed, experiments abandoned and unnecessary configuration avoided where they haven't materially improved the experience behind the wheel.

---

## Acknowledgements

### [Bonus FFB](https://github.com/kgmonteith/BonusFFB) · Ken Monteith

**Bonus FFB is the foundation of ShiftLab AB9’s gearbox simulation.** I adapted Ken’s work on gate layouts, slot guidance, detents, synchronisation, sequential shifting and parts of the DirectInput implementation. I’m especially grateful to Ken for making that work available to the community.

### [AB9 Active Shifter](https://github.com/Gugic/ab9-shifter-simhub-plugin) · Gugic and contributors

**I recommend trying Gugic’s AB9 Active Shifter first.** It’s the most configurable AB9 shifter implementation I’ve tried and, in my view, represents the forefront of community research into active shifting on the AB9.

Gugic’s innovative use of dynamically calculated constant forces to simulate physical gate walls allows for an impressive degree of control over gearbox geometry, resistance and mechanical behaviour. His extensive research and willingness to share both successful and unsuccessful experiments have been particularly valuable to this project.

During my own testing, I experienced latency and oscillation on my particular rig. This led me to explore an alternative approach using device-side DirectInput spring effects to simulate gate boundaries, drawing on the foundations established by Bonus FFB.

ShiftLab AB9 may be more suited to those looking for a simpler, more out-of-the-box experience, or anyone experiencing similar oscillation issues on their own hardware.

### [AZOM](https://github.com/giantorth/AZOM) · giantorth and contributors

My early work on keyboard output and RPM-dependent vibration began in an experimental branch of AZOM. Thank you to giantorth and the contributors for sharing the project. ShiftLab AB9 runs independently of AZOM.

See the [full credits and licence notices](THIRD_PARTY_NOTICES.md) for source revisions and attribution details.

---

## Changes in 0.62 since 0.49

- Choose a dedicated **5+R** layout or the speed-dependent **5+R/6** layout. Existing shared-slot profiles keep their behaviour.
- Use punctuation, arrow keys and more in **Configure keys**. The default sequential keys are `[` for downshift and `]` for upshift. Saved mappings take priority.
- Adjust H-pattern and sequential gain independently. ShiftLab now scales the force commands in software. Check both saved gains before engaging after an upgrade.
- The gearbox springs take over during the existing centring period to reduce forward movement when the guide releases.

## First drive

Use the 0.62 Windows x86 release ZIP for 32-bit SimHub on 64-bit Windows. Read the [installation and first-drive guide](COMMUNITY-SETUP.md) before enabling output. SimHub is installed separately. Use one AB9 in Flight Simulation mode and disable other controllers that drive its forces.

**Keep the lever path clear and the power cutoff accessible.** Guided starts, mode changes and automatic recovery can move the lever. Test at low gain while stationary. If shutdown is unconfirmed, cut power and investigate.

Map a single press of `ShiftLab.ToggleForces` to engage or stop. Map `ShiftLab.ToggleSequential` to switch between Sequential and your last H-pattern. With forces on, let the lever settle and centre before shifting. With forces off, the layout changes without engaging.

### Choosing a gearbox

- **5+R** puts reverse below fifth. **5+R/6** uses speed to choose between reverse and sixth in that slot. Existing 5+R profiles keep their shared-slot behaviour under the new name.
- **4+R, 6+R and 8+R** retain either outer forward gear when you push right towards the reverse column. Return to neutral to access reverse.
- **Reverse speed lockout** is optional on 4+R, classic 5+R, 6+R and 8+R. It depends on speed telemetry. Without an initial speed reading, reverse remains available.

## Compatibility

Most driving tests used the shared 5+R/6 layout and 6+R. In AC Rally, testing found intermittent stage-start crashes when the AB9 was visible to DirectInput. The optional visibility control affects other applications too. Restore visibility before uninstalling. If a game holds a gear on key release, bind Neutral to 0. Clear that mapping when the game handles neutral automatically.

## Development

See [build instructions](BUILD.md), [source history](PORT.md), [licence](LICENSE.txt) and [attribution](THIRD_PARTY_NOTICES.md). The [research report](docs/Research.md) separates observations on the AB9 from replay and simulated device results.
