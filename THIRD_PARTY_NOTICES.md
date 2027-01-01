# ShiftLab AB9 · Acknowledgements

ShiftLab AB9 is an independent community project. The combined project is offered under GNU GPL version 3, without warranty. See LICENSE.txt. Keep the original copyright, licence and warranty notices when redistributing. Individual upstream files retain their original grants.

## Code and adaptations

**Ken Monteith · [Bonus FFB](https://github.com/kgmonteith/BonusFFB)**  
Copyright © 2024–2026 Ken Monteith. [Source revision 361c6740](https://github.com/kgmonteith/BonusFFB/tree/361c67406df0474a831ba65abdae2e30e6930d50). The retained source headers permit GPL version 3 or later. The pattern definitions, slot and detent logic, synchronisation, sequential behaviour and parts of DirectInput handling derive from this work. See Native/Physics, Native/DirectInput/Engine.cpp and Plugin/Settings/Layouts.cs.

**giantorth and contributors · [AZOM](https://github.com/giantorth/AZOM)**  
GPL version 3. The keyboard routing and RPM vibration work came through our own experimental branch of AZOM. That branch is part of this project's development history. The current RPM planner is in Plugin/Telemetry/BonusTelemetryVibration.cs. The earlier keyboard router has been retired. No separate AZOM installation is required.

**Changes by the ShiftLab AB9 project, 13–31 December 2026.** Adapted these components for an in-process SimHub plugin with a native DirectInput worker. Added guided engagement and recovery, modified torque retention and clutch entry, shape-dependent assistance, telemetry and virtual controller routing, profile handling, monitoring, automatic DirectInput visibility management and offline regression tests. The source package records the development history and release changes.

## Research credit

**Gugic and AB9 Active Shifter contributors · [AB9 Active Shifter](https://github.com/Gugic/ab9-shifter-simhub-plugin)**  
Thank you for publishing your research and implementation. The [AB9 configuration notes](https://github.com/Gugic/ab9-shifter-simhub-plugin/blob/main/docs/native-ab9.md) and implementation informed our USB configuration protocol, torque muting and readback checks. The project also informed our approach to software gain scaling. This acknowledgement does not imply endorsement.

## Tools and dependencies

The Windows build uses SimHub interfaces from a separately installed copy. SimHub assemblies, MOZA software and the Windows SDK are not included. See Notices/GCC.txt and Notices/MinGW-w64.txt for compiler and runtime notices. Product names identify compatibility. No upstream project, simulator publisher, SimHub or MOZA is represented as sponsoring or supporting ShiftLab AB9.

## Fonts

See the Barlow Condensed and DM Mono licence files in Notices.
