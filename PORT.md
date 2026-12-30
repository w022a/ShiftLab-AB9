# ShiftLab AB9 · Source and verification notes

This is a new SimHub plugin. Source adapted on 13 December 2026 from Ken Monteith's [BonusFFB revision 361c6740](https://github.com/kgmonteith/BonusFFB/tree/361c67406df0474a831ba65abdae2e30e6930d50) and the supplied AZOM v13.8 experimental RC7 branch. See LICENSE.txt. The adapted BonusFFB sources retain their GPL-3.0-or-later notices. The combined source is supplied under GPLv3. SimHub reference assemblies from the supplied build tree (version file 9.13.9) are separate build dependencies belonging to their respective owners.

Shift Lab replaces the BonusFFB Qt application, vJoy output and external telemetry connection with an in-process SimHub plugin, WPF monitor, direct key routing and a native DirectInput worker. The native slot, guard, shifter and sequential logic derives from BonusFFB. The keyboard and telemetry-driven vibration code draws on the supplied [AZOM](https://github.com/giantorth/AZOM) development tree. The source review identified no copied Gugic plugin code. This is a limited provenance review.

## 1.40 community release

The managed plugin uses SimHub’s AxisPickerControl and AxisAssignment for optional pedal input. DIRECT skips the game clutch and throttle fields and their DataCore fallbacks. Speed, RPM and gear follow the same path across layouts. The native driver remains at ABI 203. The managed suite covers source selection, missing readings, persistence and layout changes.

## 1.36 community release

The x86 plugin and native driver use ABI 203. A full start checks the AB9 configuration through the detected serial interface. A healthy layout switch retains the DirectInput session and reuses layout initialisation. The logo stops the worker, restores managed visibility when needed and releases the serial reservation. Reconnecting creates a fresh session.

## 1.33 community release

The overlay title is a transparent 320 × 48 PNG embedded in the Dash Studio template. It uses the bundled Barlow Condensed Bold font and a 16-pixel gap at four times display size. The extra font notice copies were removed from Install-x86. Keep Notices with the archive.

The visibility utility was rebuilt for Windows x64 with updated prompts and reports. The backup marker, visibility policy, probes and native driver remain compatible with 1.32. Live SimHub rendering and operation of the Windows utility require verification on the rig.

## 1.32 private test

Managed x86 plugin targeting .NET Framework 4.8. The ABI 201 native driver is unchanged from 1.31. The template contains both views. The plugin supplies layout IDs, state and countdown values. Both the template and plugin must be upgraded together.

Verification includes the current managed suite, simulated startup, simulated driver, geometry, diagonal and outer rail checks. The defaults test uses a temporary architecture-neutral copy for host verification. Hardware and live SimHub rendering require Windows testing.

## 1.31 private test

Save and Save As include the current stars. Loading a saved profile restores its stars. Older profiles keep the current stars until saved again. Default restores 6+R and Sequential. Profile format 11 requires 1.31 or later. Back up the Profiles folder before overwriting older files if you may roll back. The compact status display and selector share the same template, diagrams and status bar. The native driver is unchanged.

## 1.30 private test

Press once to see the current layout. A cyan dot marks the current layout and an amber outline shows the selection. Each further press advances one favourite in menu order and resets the 2-second countdown. If the current layout is unstarred, it appears separately and the second press highlights the first favourite. The selector supports up to five stars. From an older set of more than five, the first five in menu order are used.

## 1.29 private test

The managed plugin and Dash Studio template add layout favourites and an amber countdown. Install the updated template from Install-x86/DashTemplates when rebuilding. The driver is unchanged from 1.28. Automated checks exercise selection, cancellation, saved preferences and the action callbacks with a simulated clock. Button assignments and overlay rendering need verification in SimHub.

## 1.28 private test

The two DLLs use ABI 201 to prevent a mixed installation. The native driver was cross-compiled for Windows x86 with MinGW-w64. The managed x86 build targets .NET Framework 4.8. Host checks use simulated DirectInput calls and a temporary architecture-neutral copy of the managed assembly for profile verification. Windows rendering, SimHub layout selection and hardware timing require testing on the rig.

## 1.26 engineering notes

The managed x86 plugin was built from source with .NET SDK 8.0.416 targeting .NET Framework 4.8. The native ABI 200 binary is identical to the 1.25 test build. Its lateral vibration limiter tracks three alternating strokes within 80 ms of the first turning point. The shortest stroke determines the cut. H-pattern neutral clears the history. Sequential uses one continuous history across both strokes and centre.

Host checks covered managed preferences, native logic, simulated driver behaviour, diagonal shifts and outer rails. The profile round trip used a temporary copy of the managed assembly with the x86 requirement cleared for the host. The shipped assembly requires x86. These checks do not exercise Windows, SimHub or physical hardware.

## 1.22 engineering notes

SlReopen and SlResume now use a common passive wait until stability or deadline. The automatic path inherits the remaining recovery budget. Native timeout diagnostics include stability reset count and peak axis deviation from the current rest reference. The powered guide and ABI 200 are unchanged.

## 1.21 engineering notes

The matched pair uses native ABI 200. The new SlStepPeak export reports the longest timed call of the latest step. The per-step maximum is independent of the rolling monitor. Routine device health checks use 1000 ms. Startup, guidance, stall revalidation and stop proof remain separate. Inactive-axis offsets are ignored only for comparison in the steady spring filter. The last transmitted payload remains authoritative.

Profile format 10 keeps manualChannel for compatibility. Old linked profiles migrate to the displayed percentage once when loaded. Current H-pattern geometry uses the stored independent channel. The detent safety margin still applies. Back up settings for rollback.

Dedicated reverse columns use the physical X position for the wall and the adjacent forward rail for slot geometry. A sideways crossing in neutral from within 30% of the column spacing to at least 60% requests the existing reverse push-through. Speed lockout can veto it. A driving shift from the adjacent inner gear on the opposite row can enter the unused half through neutral within 450 ms of the last confirmed sample. The outer rail supplies the slot geometry while raw X controls resistance. A blank-side miss can rejoin the physical gate even at detent depth. Blocked reverse attempts still require neutral.

A phase-two progress stall can be considered only inside the existing 2300-count handover envelope, outside the ordinary 2000-count acceptance window, within Y tolerance and after at least 1000 counts of net lateral approach. Both stop readbacks must confirm stopped. Retry uses the existing cancellation, budget, identity and rest checks with the same target. It does not raise guide gain or relax engagement thresholds. Proximity and prior movement cannot prove the lever is unobstructed. Keep the path clear.

## Distribution

Keep copyright and licence notices with the source. MinGW-w64 and GCC notices accompany this build. SimHub reference DLLs are excluded. Before sharing, establish permission to distribute the GPL-derived plugin linked with proprietary SimHub, including any required exceptions from rights holders. A source archive alone does not resolve that question.
