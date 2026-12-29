# ShiftLab AB9 · Technical findings

**Scope** · MOZA AB9 and SimHub · ShiftLab AB9 through version 0.49 (sections 1–7) and standalone Workbench 0.5.0–0.6.0 (section 8), December 2026

I tested one base, primarily in 5+R and 6+R, with Assetto Corsa EVO and Assetto Corsa Rally. I did not measure shaft torque, record frame times or run a controlled study across multiple units. My observations of resistance, vibration and shift quality are subjective. The tables identify software outputs separately from physical observations.

The file paths in sections 1–7 refer to the 0.49 source archive. Historical comparisons require the corresponding earlier source or recorded output. A repeatable simulation result establishes what the controller did for the specified inputs.

## 1. Native shifter mode and force control

**Question.** Could I place a sustained force on one side of an individual gate while retaining the native shifter layout?

**Evidence.** I reviewed the AZOM protocol notes in `docs/protocol/devices/ab9-shifter.md` and tested host-side changes with an experimental AZOM branch. The USB capture interpretations below come from the upstream notes. I did not modify the AB9 firmware.

| Interface | Recorded observation | Implication |
|---|---|---|
| Native HID buttons | Reverse used index 0 and gears 1–8 used indices 1–8 in the capture notes. No active gear indicated neutral. | A gear transition alone arrives too late to resist entry before selection. |
| Position readings | D7 and D8 provided X and Y position. | Position permits an earlier trigger. |
| Settings | D6 controlled mechanical resistance, AF spring, B0 damping, B2 friction and A9 torque limit. | I could change overall resistance. I did not establish independent control of a local gate wall. |
| Gear Notchiness | One settings capture showed no corresponding write when the slider moved. | The capture does not establish whether the host applied the value later or used another mechanism. |

**Effect isolation.** In the v14 experiments I separated the reference shift, rumble, engagement ramp and neutral ramp and compared signed commands. The command scale used an observed peak of 517. No conversion to shaft torque was available. The surviving records are insufficient to establish a repeatable physical direction and magnitude for both signs.

**Design decision.** I selected Flight Simulation mode with DirectInput effects. ShiftLab determines the active rail, gate and detent from lever position. The base executes the effects. I did not establish that every possible native command had been tested.

## 2. Gate entry and lateral guidance

**5→4 sensitivity analysis.** The model imposed a fore/aft trajectory, with no lateral steering input, clutch depressed and reverse locked. The controller sampled every 5 ms. X position was integrated every millisecond using assumed damping, drag and natural frequency. The outcome was whether fourth registered first among the rear gears by 80 ms after the pull ended.

With Angled Wide, 38% neutral width, X spring 45%, Y spring 30%, full width and depth, and detent size 35%, each cell counts qualifying cases among 30 parameter combinations.

| Imposed duration | 0.36 | 0.37 with bidirectional chamfer |
|---|---:|---:|
| 80 ms | 13 | 13 |
| 100 ms | 17 | 20 |
| 120 ms | 23 | 24 |
| 140 ms | 26 | 26 |

The largest difference in this subset was three additional cases at 100 ms. These are sensitivity counts. They cannot estimate a human miss rate. I found the revised geometry more forgiving on track. See `Verification/Downshift.md`, the two CSVs alongside it and `Tests/FastDownshift.cpp`.

**4→3 alignment.** I could still catch the entrance to third slightly left of the centre rail. Increasing X strength beyond 45% made shifts within the outer columns less comfortable for me. A replay used 38% neutral width, about 29% forward travel and a lateral offset of approximately 15% of the column spacing.

| Controller output at the sampled position | 0.38 | 0.39 |
|---|---:|---:|
| Local lateral spring coefficient | 0 | 7,638 |
| Fore/aft slot coefficient | 3,252 | 1,776 |
| Selected gear | Neutral | Neutral |

Coefficients use a 10,000-unit scale. The separate neutral X spring remained active. The controller used the previous seated gear and an observed neutral crossing to guide a same-column shift. Assistance expired after 450 ms or a lateral displacement of 45% of column spacing. Selection still required the ordinary gear criteria. I completed one race without a missed shift at 5 ms. I did not collect enough paired runs to estimate an effect size.

**Regression coverage.** During generalisation I found that guidance for 5→6 could oppose movement towards fourth. The final 0.40 comparison against 0.39 produced identical output hashes for 139,104 reference-rail rows, 6,480 cross-column rows and 2,430 fast-downshift rows. Both versions missed some imposed trajectories. See `Verification/Regression40.md` for conditions and hashes.

## 3. Reverse wall and gear retention

| Intervention | My observation | Decision |
|---|---|---|
| Increase the reverse wall anchor multiplier from 1.3 to 5.0 at speed | I felt little additional resistance and experienced oscillation. On one shift the physical position and game indication disagreed. | Restore the original wall. Retain speed-based reverse exclusion in 6+R. |
| Short breakaway near the seated position | I experienced unintended releases in two configurations, including one with zero throttle influence. | Preserve the ordinary detent and require seating before applying additional retention. |
| Increase friction or mechanical resistance | I felt little extra resistance to leaving gear. | Keep these separate from torque lock. |
| Add a spring over a short displacement | I could barely distinguish clutch up from clutch down. | Use more of the available travel. |
| Increase detent size under load | I felt substantially greater resistance while retaining full throw. | Extend the active detent within bounds after a gear is seated. |

I did not verify motor saturation. I tested constant-force gate walls later in the standalone Workbench (see [section 8](#8-moza-flight-sdk-vs-directinput-for-force-feedback)). In 7+R, seventh and reverse share the outer column. A complete speed lock on that column would prevent seventh selection.

**Torque lock.** The controller waits 250 ms after seating and tracks withdrawal relative to the deepest seated position. With 50% retention and 40% throttle influence, full throttle can raise the load term to 90%. At 100% retention there is no additional headroom. Pressing the clutch removes the extra retention.

**Clutchless entry.** When pushing through torque lock from third to fourth, I initially found the resistance on entry too weak. With the revised grind logic, a 35% detent begins at 65% of travel and clutchless capture is delayed to approximately 88.3%. Grinding can continue until the lever seats. A partial retreat on the same rail can rearm vibration without generating a second gear press. I confirmed the resulting resistance on the physical base.

## 4. Input sampling and frame pacing

I perceived less visual stutter at 4 ms than at 1 ms in Rally. I retained 5 ms for subsequent tests. No frame-time trace was collected, so the cause remains unresolved.

For an imposed 100 ms 4→3 shift, the replay varied the sample phase at integer millisecond offsets. At 3 ms it averaged two samples in the approach band. At 5 ms it averaged 1.2. Both settings registered third for every tested phase. An imposed trajectory cannot measure how the lever would react to a physical obstruction. See `Verification/CentreShift.txt`.

ShiftLab reads position each active iteration and calls DirectInput Poll only when the data format requires it. A simulated nine-channel session recorded 54 renewal starts over four seconds. This counts API calls, not USB transactions. Longer effect lifetimes reduce renewal frequency but permit residual force during a host freeze. See `Verification/Driver.txt`.

## 5. AC Rally and DirectInput visibility

**Observed conditions.** I reproduced first-stage crashes with force output active and the AB9 visible. I did not reproduce the crash during monitoring alone. Starting forces after reaching the stage also worked in my tests. In a later visibility retest, one of two launches crashed. The crash stack included pid and dinput8. A crash also occurred while ShiftLab remained active.

**Enumeration test.** I compared 32-bit and 64-bit DirectInput scans. Both produced the same counts.

| AB9 enumeration | Baseline | Hidden | Restored |
|---|---:|---:|---:|
| Ordinary device scan | 1 | 0 | 1 |
| Ordinary force-feedback scan | 1 | 0 | 1 |
| Include-hidden force-feedback scan | 1 | 1 | 1 |

The restore readback matched the original records and flags. The test demonstrates selective enumeration. It does not identify a defect in Unreal Engine, Rally, the device software or DirectInput. I retained optional hiding because it improved compatibility on my rig. The setting affects other applications and does not prevent clients from explicitly including hidden devices.

## 6. Keyboard output and startup

I reproduced retained gears in Rally by pressing and releasing physical number keys with shifter output off. A separate neutral binding cleared the gear. I reduced game debounce from 250 ms to 50 ms. ShiftLab neutral dwell was separately reduced from 150 to 75 and then 50 ms. Its 70 ms neutral pulse ends early if a gear engages. I did not isolate the contribution of each timing change. Games that release to neutral on key-up can leave the neutral binding clear.

I also observed that a mapped engagement could fail after startup until SimHub received focus. The revised startup path initialises monitoring independently of the settings panel and supplies its own DirectInput window. I confirmed operation without first opening the panel. This change did not eliminate the visible-device Rally crash.

## 7. Guided startup and H-pattern switching

**Timing precision.** The guide speed check allows 900 position counts plus 55 per millisecond. For a 917-count displacement, the minimum elapsed time is approximately 309.1 microseconds. The timing replay rejected 309 microseconds and accepted 310. Version 0.46 changed timing precision while retaining the movement limit.

**Active switch test.** Three 0.47 switch attempts logged a clean release, the requested layout, exclusive reacquisition and a deviation fault. Times below are differences between log events, rounded to milliseconds.

| Target | Exclusive acquisition time, UTC | Time to deviation |
|---|---|---:|
| Sequential | 10:40:14.172 | 56 ms |
| Sequential | 10:40:39.628 | 59 ms |
| 6+R | 10:41:37.196 | 55 ms |

I could engage the newly selected layout manually. The logs exclude a failure to select the layout in these trials. They did not record the individual deviation check or a lever trajectory. Residual motion was a hypothesis.

**Intervention and result.** Version 0.48 requires the same device and 500 ms of stable position before establishing a fresh guide reference. Continued motion cancels the attempt after five seconds. The simulated device completed both directions and produced no force starts during the continuous-motion test. I confirmed that switching worked on my AB9. The required settling period resolved my observed symptom. The original motion was not independently measured.

Version 0.49 retains that implementation. See `Native/DriverTest.cpp`, `Native/Tuning.h`, `Verification/Driver.txt` and `Verification/Managed.txt`.

## 8. MOZA Flight SDK vs DirectInput for force feedback

**Question.** Could the MOZA Flight SDK replace DirectInput and produce firmer gate walls without oscillation? I wanted to lean against a wall and slide along it without pushing through or feeling the lever kick back.

**Method.** I used Workbench 0.5.0 to compare synchronous and asynchronous SDK commands at a 4 ms target interval. The timing probes sent zero-magnitude commands without starting an effect. I then tested constant-force walls on the AB9. In Workbench 0.6.0 I kept a DirectInput effect running and changed its magnitude as the lever moved.

| Test | Mean software timing |
|---|---:|
| SDK synchronous constant-force command (727 writes) | 7.82 ms to return |
| SDK asynchronous constant-force command (522 writes) | 0.04 ms to submit, 7.59 ms from submission to reply |
| DirectInput continuous wall (24,024 effect calls) | 0.89 ms per call |

These measurements cover different stages of the software path. I did not measure motor response time or physical torque.

**Findings.** Asynchronous submission freed the application to process input. I allowed one outstanding request per command type to avoid queuing stale forces. Under that limit, a constant-force reply still took nearly two target intervals. I also found that the SDK needed repeated torque queries to sustain forces in this setup.

With both APIs, a steep increase in force produced buzzing or kickback. Spreading the increase over more travel made the wall easier to push through. With DirectInput, reducing the force during withdrawal introduced more buzzing. Equal force in both directions felt steadier, but I could still push through the wall.

**Decision.** I retained DirectInput and ShiftLab’s existing spring-based gates. The SDK did not improve gate feel enough to justify the slower command updates.
