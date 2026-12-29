# ShiftLab AB9 · Source and verification notes

This is a new SimHub plugin. Source adapted on 13 December 2026 from Ken Monteith's [BonusFFB revision 361c6740](https://github.com/kgmonteith/BonusFFB/tree/361c67406df0474a831ba65abdae2e30e6930d50) and the supplied AZOM v13.8 experimental RC7 branch. See LICENSE.txt. The adapted BonusFFB sources retain their GPL-3.0-or-later notices. The combined source is supplied under GPLv3. SimHub reference assemblies from the supplied build tree (version file 9.13.9) are separate build dependencies belonging to their respective owners.

Shift Lab replaces the BonusFFB Qt application, vJoy output and external telemetry connection with an in-process SimHub plugin, WPF monitor, direct key routing and a native DirectInput worker. The native slot, guard, shifter and sequential logic derives from BonusFFB. The keyboard and telemetry-driven vibration code draws on the supplied [AZOM](https://github.com/giantorth/AZOM) development tree. The source review identified no copied Gugic plugin code. This is a limited provenance review.

## 1.26 engineering notes

The managed x86 plugin was built from source with .NET SDK 8.0.416 targeting .NET Framework 4.8. The native ABI 200 binary is identical to the 1.25 test build. Its lateral vibration limiter tracks three alternating strokes within 80 ms of the first turning point. The shortest stroke determines the cut. H-pattern neutral clears the history. Sequential uses one continuous history across both strokes and centre.

Host checks covered managed preferences, native logic, simulated driver behaviour, diagonal shifts and outer rails. The profile round trip used a temporary copy of the managed assembly with the x86 requirement cleared for the host. The shipped assembly requires x86. These checks do not exercise Windows, SimHub or physical hardware.

## 1.22 engineering notes

SlReopen and SlResume now use a common passive wait until stability or deadline. The automatic path inherits the remaining recovery budget. Native timeout diagnostics include stability reset count and peak axis deviation from the current rest reference. The powered guide and ABI 200 are unchanged.

The native DLL is identical to the hardware-tested recovery candidate. The managed DLL uses the 1.21 binary with updated version metadata and module ID. Verification/Driver.txt includes simulated motion for 12 seconds followed by settling, cancellation and expiry on each path. Verification/Defaults.txt covers the updated assembly. Visual.txt records the earlier 1.21 comparison.

## 1.21 engineering notes

The matched pair uses native ABI 200. The new SlStepPeak export reports the longest timed call of the latest step. The per-step maximum is independent of the rolling monitor. Routine device health checks use 1000 ms. Startup, guidance, stall revalidation and stop proof remain separate. Inactive-axis offsets are ignored only for comparison in the steady spring filter. The last transmitted payload remains authoritative.

Profile format 10 keeps manualChannel for compatibility. Old linked profiles migrate to the displayed percentage once when loaded. Current H-pattern geometry uses the stored independent channel. The detent safety margin still applies. Back up settings for rollback.

Dedicated reverse columns use the physical X position for the wall and the adjacent forward rail for slot geometry. A sideways crossing in neutral from within 30% of the column spacing to at least 60% requests the existing reverse push-through. Speed lockout can veto it. A driving shift from the adjacent inner gear on the opposite row can enter the unused half through neutral within 450 ms of the last confirmed sample. The outer rail supplies the slot geometry while raw X controls resistance. A blank-side miss can rejoin the physical gate even at detent depth. Blocked reverse attempts still require neutral.

A phase-two progress stall can be considered only inside the existing 2300-count handover envelope, outside the ordinary 2000-count acceptance window, within Y tolerance and after at least 1000 counts of net lateral approach. Both stop readbacks must confirm stopped. Retry uses the existing cancellation, budget, identity and rest checks with the same target. It does not raise guide gain or relax engagement thresholds. Proximity and prior movement cannot prove the lever is unobstructed. Keep the path clear.

## Verification scope

The 1.21 checks are recorded in Verification/Visual.txt and Defaults.txt. Geometry, Driver, Diagonal and OuterRail results cover the same native implementation used in 1.20. Earlier files retained from 0.97, including Managed.txt, Panel.txt and the Startup harness, are historical records.

The 1.21 managed assembly was edited with Mono.Cecil to match the source changes to the animation and embedded resources. The native DLL and its regression reports are unchanged from 1.20. See Verification/Visual.txt for the new checks. The offline checks do not test Windows rendering or physical force response.

## Distribution

Keep copyright and licence notices with the source. MinGW-w64 and GCC notices accompany this build. SimHub reference DLLs are excluded. Before sharing, establish permission to distribute the GPL-derived plugin linked with proprietary SimHub, including any required exceptions from rights holders. A source archive alone does not resolve that question.
