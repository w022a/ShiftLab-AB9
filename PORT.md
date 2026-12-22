# Source and verification notes

This is a new SimHub plugin. Source adapted on 13 December 2026 from Ken Monteith's [BonusFFB revision 361c6740](https://github.com/kgmonteith/BonusFFB/tree/361c67406df0474a831ba65abdae2e30e6930d50) and the supplied AZOM v13.8 experimental RC7 branch. See LICENSE.txt. The adapted BonusFFB sources retain their GPL-3.0-or-later notices. The combined source is supplied under GPLv3. SimHub reference assemblies from the supplied build tree (version file 9.13.9) are separate build dependencies belonging to their respective owners.

## Modifications through 15 December 2026

Shift Lab replaces the BonusFFB Qt application, vJoy output and external telemetry connection with an in-process SimHub plugin, WPF monitor, direct key routing and a native DirectInput worker. The native slot, guard, shifter and sequential logic derives from BonusFFB. The keyboard and telemetry-driven vibration code draws on the supplied [AZOM](https://github.com/giantorth/AZOM) development tree. The source review identified no copied Gugic plugin code. This is a limited provenance review.

0.20 adds versioned car files, panel changes and prompt-free mapped engagement. Removed obsolete control and persistence paths. The 0.19 force algorithms remain in use. Keep managed and native DLLs together (ABI 120). No native MOZA SDK backend runs here.

## Lifecycle and verification

The session owns the driver, independently of the settings page. Cold start monitors only. Guided starts require settling. Explicit stop cancels recovery. Uncertain release blocks normal reactivation. In-process plugin checks cannot enforce exclusive access across all external applications. Visibility is a separate Windows configuration operation.

Profiles use a validated allowlist of 42 integers. A profile omits transient state, device identity, keyboard permission, polling, telemetry source and recovery preferences. The local working settings are separate from named snapshots.

Verification contains offline managed and simulated native results, panel comparisons and binary inspection. Windows binaries were cross-built with .NET and MinGW-w64. The local Windows rebuild uses MSVC. Neither driver behaviour nor Windows UI operation was verified on a rig for this release.

## Distribution

Keep copyright and licence notices with the source. MinGW-w64 and GCC notices accompany this build. SimHub reference DLLs are excluded. Before sharing, establish permission to distribute the GPL-derived plugin linked with proprietary SimHub, including any required exceptions from rights holders. A source archive alone does not resolve that question.

## 0.20.1 • 15 December 2026

Panel layout and hint changes. Managed checks rerun. Native DLL, ABI 120, visibility utilities and native test results retained from 0.20.

## 0.21 • 15 December 2026

Install both DLLs together (ABI 121). The existing per-tick limit field now carries a hysteretic reverse request in 6+R. Sequential retains its previous semantics. Core projects outboard X to the fifth/sixth column for gear detection while the wall is locked. Original X drives the monitor, stall checks and a full-coefficient lateral spring with a bounded 2.2 multiplier for the moving anchor. No extra effect, polling interval change or key delay. The native tests exercise nine geometries plus the simulated SlStep path. The measured physical force, stability and Windows UI remain unverified.

## 0.22 • 15 December 2026

Matched DLL pair with ABI 122. The 6+R wall uses a 5.0 moving anchor multiplier while locked. The original 1.3 low-speed wall and taper are unchanged. The per-layout description was removed below the selector for every pattern. Active polling delay follows the selector. No change to saved settings, speed thresholds or gear mapping. Tests verify the two anchor calculations across nine geometries. Physical stability requires rig testing.

## 0.23 • 15 December 2026

Use both DLLs together (ABI 123). Removed the special high-speed wall override. The original SlotGuard processes actual X throughout neutral. Outside neutral, locked outboard travel follows the fifth/sixth rail to avoid the blocked half above reverse. The monitor retains raw coordinates. Speed thresholds, keyboard routing and profile format are unchanged.

All H layouts get a position margin only after a gear is confirmed. Lateral tolerance grows by 8% of column spacing, capped at 49% total. Withdrawal tolerance grows by up to 4% of slot depth, retaining five percentage points of clearance from the neutral channel. Where torque lock already extends further, that boundary wins. No timer or additional qualifying sample is required. Normal entry, genuine neutral, shutdown and cross-slot protections remain. This reduces false releases inside the margin. Larger rebounds can still release the gear.

## 0.24 • 15 December 2026

Matched pair ABI 124, Sample 136 bytes. The active input loop checks DIDC_POLLEDDATAFORMAT after SetDataFormat on each open. GetDeviceState remains unconditional. Microsoft describes this check at https://learn.microsoft.com/en-us/previous-versions/windows/desktop/ee418748(v=vs.85).

Mechanical channels use a two-second lifetime and one-second renewal interval. Engine, grind and pushback retain one-second lifetimes and 400 ms renewals. Guided centring remains 250 ms. Starts use individual phases after initial engagement. The ordinary device check runs every 150 ms in active driving. Individual playback checks run once per second per channel, staggered. A delayed tick still requires a full synchronous device and effect check before recovery. Timer resolution and driver delays affect actual rates.

Steady RPM commands are coalesced every 20 ms with immediate onset and cancellation. Steady H slot and neutral springs tolerate offset or coefficient differences up to eight DirectInput units from the last submitted value. Sign changes, zero transitions, saturation, deadband and gain changes bypass that tolerance. Gear, clutch, detent and torque transitions remain synchronous. The keyboard path uses every successful sample. Routine status text targets 5 Hz and map updates 20 Hz.

The simulated driver records 54 renewals, 36 individual playback checks and 26 device checks over four seconds with nine channels at 4 ms ticks. The prior release tested 90 renewals for the same duration. Neither figure measures actual frame pacing. Windows runtime and AB9 behaviour remain unverified.

## 0.25 • 15 December 2026

ABI 125. Established full-pattern sessions with a gap above 100 ms and below one second request fresh input, settings and telemetry. Continuation requires valid effect lifetimes, device health, all active channels playing, compatible axes and unchanged gear and neutral state. At 250 ms the worker also resends all channels. At 500 ms it restarts the gain ramp. Slow calls inside the driver retain the prior full refresh and ramp policy. Failed calls, expiry, unsafe movement and repeated delays can still stop the session. The 150 ms keyboard watchdog is independent. A previously held H key can resume after validation in the same foreground window. Sequential pulses are never replayed.

Automatic guided reopen requires 500 ms within 250 counts per axis before starting the guide, with a five-second timeout. Manual guide setup also samples again after effect creation. Existing overspeed limits remain active and report displacement and elapsed time.

H entry after observed neutral with clutch below threshold and grind enabled uses the last third of the configured detent for initial capture. The existing opposing spring saturation rises from mechanical resistance towards 100% with travel, scaled by clutch deficit. This is a command ceiling, not measured force. The existing vibration and pushback use the same engagement boundary as the keyboard. The saved detent and torque lock handle withdrawal. No extra effects, profile fields or UI settings. Sequential mode is unchanged.

Verification uses Linux-hosted native simulation, address and undefined behaviour sanitizers, managed tests and x86 Windows cross-compilation. The timing tests inject simulated gaps. No Windows host, physical force or game testing was performed for this release.

## 0.26 • 17 December 2026

Managed keyboard release. Native ABI 125, hardware code and DirectInput visibility policy retained from 0.25. The foreground check matches SimHub selection and process name. It caches process lookup until the window, PID or game changes and checks the foreground again immediately before key-down. Events still use the Windows keyboard path. Matching is best effort and does not authenticate executable files.

Keyboard restoration retains only the same held H gear in the same process. The delay is 150 ms after focus or driving resumes. A new physical shift cancels the pending key. Explicit menu states allow fresh bindings. Paused driving and replay suppress strokes. Telemetry freshness remains necessary for new shared-gate decisions. No sequential restoration. Global mappings use binding0 through binding10 in the per-user settings file. The old keys flag is ignored and preserved for downgrade.

Offline verification covers the routing state machine using simulated focus, clock, game and keyboard inputs. The Windows foreground API, WPF dialog, event reception, actual AB9 and game stability require PC testing.

## 0.26.1 • 17 December 2026

The existing 350 ms dispatcher timer refreshes a snapshot from PluginManager.GameManager.GetProcesseNames(). The keyboard worker checks manager identity and selection before using the snapshot. Process names are compared exactly ignoring case, with optional directory and .exe suffix removed. No prefix, wildcard, title or generic application fallback. The selected manager may expose aliases or launchers. A process name match is not an authentication guarantee.

Visibility preflight also checks SimHub.Plugins.Configuration.Games and the active manager. Unknown catalogue or discovery errors inhibit writes. No game catalogue polling in the force loop. Synthetic manager and catalogue tests exercise detection, failure cases, switching and visibility interlocks. Windows runtime behaviour remains unverified.

## 0.27 • 17 December 2026

Visibility starts read-only unless the user requests auto-hide. A positive marker in the per-user visibility directory records the requesting SimHub process start time. A later process start is required. The existing keep-visible marker takes priority. Cancel and restore disable future hiding. Existing hidden devices remain discoverable with INCLUDEHIDDEN. Visibility writes still require the game and device interlocks and native verification.

The key dialog checks uniqueness separately for H and sequential controls. Stored assignments are read before defaults are applied. Tooltip text lives in Plugin/SettingHelp.cs. Help is constructed on the UI thread. Native sources, DLL and visibility helpers are unchanged. Windows rendering and AB9 operation require testing.

Diagnostics shows sample age, the elapsed time since the latest SimHub DataUpdate sampling timestamp. This does not measure property lookup duration or motor update time.

## 0.28 • 17 December 2026

Native ABI 128 adds a shape integer. Core calculates the home column from third gear, then applies global trim before scaling and positioning. The guide and X spring share that target. SlotGuard holds the configured lateral coefficient across neutral and reduces it linearly to zero at normal detent entry. Extended retention and delayed grind capture do not move these ramp endpoints.

SlotPattern::railScale reduces only existing X spring coefficients at eligible mouths. Maximum relief is 15% of column spacing, tapering back to the normal rail over at most 20% of half travel and before the normal detent. Rounded uses a smooth curve. Angled uses a linear taper on the side facing the next higher forward gear across columns. Original reverse wall overrides remain downstream. Key detection, torque lock, grind capture, fore/aft centring and sequential mechanics are unchanged.

Built on Linux with .NET SDK and MinGW-w64 targeting Windows x86. Verification contains host simulations and static checks. No Windows runtime, SimHub UI or AB9 testing performed here. Visibility binaries are unchanged from 0.27.

## 0.29 • 17 December 2026

ABI 129 prevents mixing the new option ranges with an older DLL. Profile format 3 retains indices 0–2 and adds 3 for Angled Wide. Maximum lateral relief increases only for this new option, with the same taper and direction checks as Angled. Neutral exclusion is explicit in isInGrindZone. The monitor displays the effective onset. No change to the existing resistance ramp, X or Y centring, key logic, visibility or recovery.

Managed assembly compiled for x86 .NET Framework 4.8 and native DLL cross-compiled with MinGW-w64. Tests are host simulations and static checks. No Windows, SimHub UI or physical AB9 runtime validation.

## 0.30 • 17 December 2026

ABI 130 pairs the monitor and native gate tables. The 7+R preset differs from the original Bonus FFB layout by adding a shared right wall for 7/R. Both faces of that boundary are exempt from entrance relief. Speed lock remains exclusive to 6+R.

SlotGuard receives physical X separately from the clamped gear sample. The slotted rail and push-through wall use the same lateral target over normal 5/6 travel. For excessive locked overtravel the correction is bounded at slot tolerance and fades back to the previous target by one column spacing. This preserves the original lock decisions. Independent lateral centring, Y effects and detents can still change total perceived force.

Cross-compiled Windows x86 binaries. Host simulations check X target and coefficient continuity, gear selection and the neutral wall. No AB9, Windows or SimHub runtime test.

## 0.31 • UI and recovery

Managed-only update on native ABI 130. The former recovery preference is retired. Existing active-session, cancellation, clean release, identity and fault checks remain in force. Fresh startup only monitors. The four-button toolbar uses guided engagement exclusively. Diagnostics now expand from the top summary and persist independently of profiles. DirectInput visibility uses the helper result independently of the requested startup preference. A failed verification after authorising a visibility write marks visibility unconfirmed. No hardware or Windows runtime tests performed here.

## 0.32 • 18 December 2026

ABI 132. Frame first, with field-level DataCore fallback. Format 4 drops inversion and imports legacy formats 1–3 without inversion. No simulator-specific exceptions. Gearbox settings replaces Geometry. Staggered effect queries occur once after first start. A stall still triggers synchronous verification of all effects. Device fault flags are sampled independently and renewals retain their existing deadlines. Silent loss of an effect between checks may go undiagnosed. Cross-compiled and tested with host simulations only.

## 0.33 • 18 December 2026

Panel-only update. Auto-centre & engage and Configure keys share the active and pending state checks. The activation warning remains. Reset DirectInput remains in expanded diagnostics. Native DLL and simulation results carried forward from 0.32. No Windows UI or device validation performed.

## 0.35 • 18 December 2026

ABI 135 requires the updated native logic. The synchroniser accepts the confirmed button state instead of raw depth. Same-rail retries track the minimum depth after release, independently of torque and keyboard state. Travel back into the slot of 3% of configured depth can restore feedback. This is an experimental noise margin. Off-rail samples suspend the retry and reset the motion reference. Neutral resets tracking. Existing gear and key safeguards remain in effect.

## 0.37 • 18 December 2026

ABI 137. The two angled shapes use a bidirectional chamfer. Each slot checks the neighbouring column on the side of the current X deviation for a forward gear numbered one higher or lower. The existing taper, relief amounts and divider fade are unchanged. No velocity estimate, steering override or new force effect is involved. Neither reverse nor an empty slot qualifies. The 7/R push-through wall remains excluded on both sides. Third/fourth centring, grind retries, torque lock, polling and gear key thresholds are unchanged.

Format 5 imports discard the two retired fields. New saves use the same 41-field format 4 as 0.33. Legacy fields are cleaned from per-user settings. No external playback library or embedded samples remain. The optional controller sensitivity study in Tests/FastDownshift.cpp uses synthetic X dynamics. See Verification/Downshift.md. Cross-compiled for Windows x86 and tested offline. Windows execution, SimHub UI and physical AB9 response have not been tested for this version.

## 0.38 RC

ABI 138 verifies VID 346E and PID 1000 for visible and hidden bases. Removed assembly discovery, assembly load events, named process scans and the plugin lookup tools. RecoveryCycle limits driver retries per session independently of guided restart backoff. Game changes retain their separate handover rules. New profile defaults use the tested 6+R setup with 5% initial gain. Saved settings remain independent.

Managed and Driver verification logs were regenerated for this release. Geometry, downshift, panel, visibility and preset evidence covers earlier builds. No hardware or Windows runtime tests were performed for 0.38.

## 0.39 RC

ABI 139. For a quick straight 3↔4 movement through neutral, both angled shapes restore lateral guidance and reduce the fore/aft corner spring near the opposite entrance. Guidance fades towards the divider and into the slot. It reaches out to 37.5% of column spacing on each side for Angled Wide and 33.5% for Angled. The original slot and detent tests still control engagement. Memory expires 450 ms after the last seated sample or at 45% lateral deviation. Other columns and cross-column transitions retain their existing geometry. No changes to polling, base gains or profiles.

The offline Tests/CentreGuard.cpp and Tests/CentreShift.cpp checks use the actual Core controller. See Verification/CentreShift.txt for the sampling comparison. The trace forces the lever through the full path. It cannot measure missed shifts or predict physical resistance on a real AB9.

## 0.40 RC

ABI 140. Straight-through guidance follows the actual column and the two consecutive positive gear numbers in that column. The untrimmed home column retains the 0.39 angled behaviour. Other columns receive at most half the blend, with guidance fading as the lever moves away from the rail. Newly guided approaches exclude push-through faces. The seated-gear requirement, 450 ms timeout, neutral crossing and lateral cancellation remain. No change to key capture, polling, detent, clutch or profile format. See Verification/Regression40.md.

## 0.41 RC

Keyboard-only revision using the unchanged ABI 140 native engine. Neutral occupies binding11. A stored zero disables an output, whereas virtual key 48 is the digit 0. After a mapped H selection the driving session can send one neutral pulse after 150 ms of sampled channel occupancy. Leaving the channel releases the pulse before another selection. No separate worker or retry. A gear-to-gear jump with no intervening release sample retains the original latch as in 0.40. Managed tests use a recording sender and simulated timestamps. They do not measure game acceptance or real Windows timing.

## 0.42 RC

The neutral dwell drops from 150 to 75 ms. Pulse duration stays at 70 ms and leaving neutral still cuts the pulse short. The separate 150 ms pause and focus recovery delay is unchanged. Native ABI 140 and device control are unchanged. Keyboard checks use simulated inputs and a recording sender.

## 0.43 RC

Reduced the neutral dwell from 75 to 50 ms. The 70 ms pulse remains interruptible. The 150 ms focus recovery delay and native ABI 140 are unchanged.

## 0.44 RC

A one-shot timer starts the visibility check two seconds after registration independently of the WPF timer and main window. On completion the plugin posts a normal-priority dispatcher callback for the existing session checks. The 350 ms watcher remains available for late windows and retries. DirectInput still requires a valid SimHub window. No button request is stored while waiting for monitoring. Keyboard, force calculations, native ABI 140 and game-switch eligibility are unchanged.

Run `dotnet run --project Verification/Startup -c Release` for the additional startup checks. The timer and Sessions.cs are real. Window, dispatcher, visibility and hardware calls are simulated. The test cannot predict startup latency in SimHub.

## 0.45 RC

A hidden top-level HwndSource on the existing UI dispatcher supplies the DirectInput handle at first use. It has no parent and requests WS_POPUP without WS_VISIBLE, plus WS_EX_NOACTIVATE and WS_EX_TOOLWINDOW. The input session, panel and mapped engagement, game handoff and verification use that handle. Opening the main SimHub window cannot replace it. The optional pinned display still uses the main window.

Window creation failure requires reset and does not arm output. On plugin shutdown the dispatcher disposes the window after the worker exits. If the join times out, the existing watcher defers disposal. The WPF simulation tests the session code and requested styles with a mock window. Real window creation and driver operation require testing in Windows.

## 0.46 RC

The startup guide uses QueryPerformanceCounter for its movement window. At each sampled position the limit remains 900 counts plus 55 per millisecond. The comparison keeps microsecond precision. At 917 counts the first passing integer interval is 310 microseconds. No elapsed time was recoverable from the original 0 ms log entry. Other guide deadlines, ramp steps, force equations and stall policy retain their previous clocks and limits.

ABI 146 adds SlStepDiUs. It reads the accumulated time inside already instrumented DirectInput calls on the current and previous steps. Those totals exclude uninstrumented work. The managed step timing message reports previous and current native durations, the gap from previous return to current call (including configured sleep), and the process-wide generation-zero collection count change since the preceding entry. Collections can overlap a delay without causing it. Failed steps may include native cleanup. Timings are wall time and can include descheduling. The first step has no previous timing. The new log line is emitted only on a discarded or failed step.

The fake driver replays dx 207, dy 917 at a fixed coarse timestamp and independently advances simulated microseconds. Hardware, Windows scheduling and USB behaviour still require live validation.


## 0.47 RC · 19 December 2026

Added ShiftLab.ToggleSequential. The dispatcher uses the existing layout selector and saves the last H-pattern in local preferences. Active switching waits for a clean worker exit and confirmed release before starting the regular assisted guide. Stop invalidates the pending request. Monitoring switches without arming. No native or ABI changes. Offline checks only.

## 0.48 RC · 19 December 2026

Active mode switches now reopen the original AB9 through the existing guided recovery entry point. The button expiry check still runs at acquisition. Motion resets the 500 ms quiet period, with a five-second limit. The guide starts from the newly measured position. No changes to ordinary engagement, guide thresholds or automatic retry policy. Deviation faults identify the failed check and measured and target positions. Replace both DLLs (ABI 148). Tests use simulated devices.

## 0.49 · 19 December 2026

Updated the assembly version, displayed version, package verification and documentation. Force behaviour, native ABI 148, settings and controls are unchanged from 0.48.

## 0.54 · 20 December 2026

Based on 0.49, ABI 148. In 6+R, seated fifth uses the actual lateral displacement for the spring target while keeping gear detection on the fifth rail during rightward overtravel. The neutral push-through and reverse speed rules remain separate. When no force-feedback AB9 is found, a read-only DirectInput controller scan looks for an AB9 and provides a Pit House mode hint. No firmware writes.

## 0.55 · 20 December 2026

The original five-speed layout keeps profile ID 0 under the name 5+R/6. Classic 5+R uses ID 17 and shares its geometry. Sequential retains ID 16. The dedicated reverse-column rule now covers both adjacent forward gears on 4+R, 6+R and 8+R. The optional speed lock applies to those layouts and classic 5+R. Updated monitor, settings and toolbar. Both plugin components require ABI 155.

## 0.57 local experiment · ABI 157

AB9 configuration follows the protocol documented by [Gugic and contributors](https://github.com/Gugic/ab9-shifter-simhub-plugin/blob/main/docs/native-ab9.md). ShiftLab checks the USB serial interface, firmware (1.1.5.2 or newer within 1.x), flight and feedback modes, and output levels. Reads and verified writes occur synchronously after exclusive DirectInput acquisition and effect reset. No serial writes occur during monitoring or the active motion loop. A failed transaction inhibits engagement and can leave changes in place. The brief torque mute is a configuration operation, not a physical safety interlock.

Software gain uses transient copies of condition, pulse and vibration parameters. DirectInput effect gain remains nominal. Startup scaling and the existing gain ramp remain active. Device behaviour requires bench testing.

## 0.58 guide experiment · ABI 158

The startup spring uses a coefficient of 2500 and per-axis saturation of 200 or 300. The moving target, progress timer, overspeed protection and ordinary output are unchanged. Stall reports include phase, position, target and saturation. Driver and geometry tests were rerun. Managed and startup test transcripts are from 0.57.

## 0.59 guide experiment · ABI 159

The guide alone uses a spring coefficient of 5000. Requested per-axis saturation begins at 200. After 300 ms without measured progress, it rises by one unit every 3 ms up to 800. It holds the achieved limit when motion resumes and returns to 200 when lateral centring starts. Actual force depends on position error and hardware response. Target travel and safety checks remain unchanged. Native driver and geometry tests were rerun. Managed and startup transcripts are historical.

## 0.60 guide rollback · ABI 160

Restored the 0.56 guide spring, target motion and DirectInput gain requests. Retained 0.59 onboard preparation, stall position reporting and software scaling after engagement. Native tests cover the commands, not physical torque. Managed and startup test transcripts are historical.

## 0.61 guided handover · ABI 161

After the guide stops successfully, the normal effects start at the lesser of 3% and the selected gain. The handover adds a percentage point every 5 ms, limited to two points per update. At 100% this takes about 485 ms under regular scheduling. Delayed updates discard excess catch-up. Changing the target ends the fast handover. Live gain increases, direct starts and post-stall ramp resets retain their prior timing.

## 0.62 continuous centring · ABI 162

The existing settling interval starts the slot and neutral springs and any configured damper. The guide coefficient decreases with the applied centring gain. DirectInput must report both spring channels playing before guide release. The remaining effects keep their own 0.61 start ramp. Keyboard output is inhibited through settling. Reported playback does not confirm mechanical force. Bench validation is required.


## 0.65 startup and slot depth

The temporary guide keeps its stiffness through settling. The 400 ms stability check runs concurrently with the normal support ramp. Both must complete before checking spring playback, releasing the guide and refreshing the axes. The separate fade has been removed. The remaining effects still ramp independently. No change to travel limits or maximum guide gain.

With a centred simulated lever sampled every 4 ms, phase 3 took 400 ms at 5% gain and 492 ms at 100% gain in 6+R and sequential. The 0.64 comparison measured 576 ms and 1040 ms respectively. These measurements exclude initial setup and travel. A replay at X 22441 and Y 28290 verifies that a sustained excursion still aborts and a transient excursion requires a fresh dwell after return.

In H-pattern the end stop now holds its target at the selected slot depth. The former target moved by 2.5 times the additional travel. Tests cover both directions from 65% to 100% slot depth. A 264-sample comparison at 98%, 99% and 100% found changes only in the fore/aft target beyond shortened stops. No physical stability or force measurements were made.

## 0.66 experimental H-pattern divider forces · ABI 166

Within the neutral channel the configured fore/aft spring sets the Y response independently of X. Beyond the channel a divider resists overtravel relative to the nearest channel edge. The former moving target on the far side of neutral is removed. Closed slots retain their separate exclusion guard. No changes to lateral rail guidance, detents, clutch logic, startup or sequential shifting.

The neutral sweep test covers both directions, all four entrance shapes, four channel widths and three fore/aft strengths. In 6+R at 38% neutral width and 15% fore/aft strength, the Y spring coefficient remained 789/10000 at 30% rearward travel across half the distance from second to fourth. The 0.65 command reached 10000/10000. These are software commands, not measurements of torque. The 6480 cross-column simulated trajectories matched 0.65 with imposed Y movement. Physical feel under free movement still needs testing.

## 0.67 experimental H-pattern retention and divider resistance · ABI 167

The confirmed gear supplies the rail for both gear recognition and spring targeting on the same side of neutral. Physical displacement still drives the lateral force. Fore/aft withdrawal uses the existing thresholds including torque lock. This replaces the dedicated outer rail latch and sideways release margin. Entry still requires a real slot. DirectInput offset and gain limits are unchanged.

Resistance blends from the edge of the open slot to the midpoint between rails. At the midpoint the spring targets the neutral centreline. Inside an open entrance the configured fore/aft centring remains in control. The space between slots has no detent. Closed slots and reverse speed rules retain their separate guards.

Tests cover lateral sweeps across all 17 H layouts and both clutch extremes. With a 38% channel the simulated midpoint spring demand at 38% travel was approximately 38% at full gain, compared with zero in 0.66. The 6480 cross-column replays gave identical results to 0.66. Those replays prescribe fore/aft movement and cannot predict physical feel.

## 0.68 experimental outer spring assistance and divider correction · ABI 168

After gear confirmation, when normal X centring has faded to zero and the requested rail anchor exceeds the physical axis range, the existing neutral spring targets the same physical edge as the clipped rail. Its coefficient covers the missing pull up to one additional rail coefficient and the remaining nominal command budget. This uses the existing master gain. Normal centring is recomputed on every sample, including early returns. No layout or gain defaults change.

With 6+R, full width and full gain, a 2184-count displacement from first or second produces two nominal 6.67% contributions. The combined 13.34% assumes additive effects. DirectInput playback and the offline harness cannot establish how the AB9 firmware mixes the two springs or the resulting motor torque.

Between slots the mechanical resistance and detent channel now stays silent on either side of the neutral boundary. The divider spring remains active. Replays cover all four forward-gear dividers in 6+R, gain scaling and release. The 6480 cross-column simulations matched 0.67. These simulations prescribe fore/aft motion and cannot verify physical stability.

## 0.69 community profile · ABI 169

I completed a race on 0.68 without a missed shift. This is a single observation on one rig. The built-in profile now uses 0% friction, 30% lateral spring, 15% fore/aft spring, 15% mechanical resistance and 5% engine vibration. Both gain defaults remain at 5%. The force calculations are unchanged from 0.68.

## 0.71 private torque lock test · ABI 171

Based directly on 0.69. The torque spring target is limited to the configured H slot depth. The 0.69 detent, end stop, throttle and clutch response, and gear recognition are retained. The 0.70 experiment is excluded. A smaller target displacement may reduce the pull during withdrawal at shorter depths.

Tests cover both directions and depths from 65% through 100%. At 90% the torque target stays within the slot during simulated withdrawal and rebound with zero and full throttle. The separate full-depth comparison matched 0.69 for 786,420 samples across six gears for gear output and fore/aft slot, detent and torque spring conditions. Prescribed movement cannot establish physical stability.

## 0.73 private forward-gear divider test · ABI 173

I used 0.71 as the baseline. The neutral-facing wall gains a flat central quarter between neighbouring forward slots. The existing single-axis detent channel provides extra support there with its anchor at neutral, a maximum coefficient magnitude of 6000 and saturation 2500 before gain. The added contribution fades to zero before either slot lip. The detent and mechanical resistance remain separate from this support. No new effect, setting or polling loop. The built-in retention and throttle defaults change to 40% and 30%. The 0.71 torque ramp and target cap remain in place.

With 6+R at full width, 38% neutral channel and 90% depth, the 3/5 divider has peak coefficients at 45%, 50% and 55% across. At the channel boundary this gives a nominal 38% plus 22.8% if both conditions add as intended. These are software requests. Hardware mixing, stability and feel remain unverified.

Comparisons against 0.71 matched for 6,480 cross-column scenarios, 2,430 fast downshifts and 33 centre-shift timing cases. The replays prescribe fore/aft movement. A separate sweep matched 124,512 samples of selected gear and Y spring parameters in slot mouths and across excluded dividers at the neutral boundary, spanning 17 H layouts, four shapes, two widths, two depths and both directions.

## 0.74 community release - ABI 174

The 0.73 force model is unchanged. The settings page checks GitHub for a newer stable release. I verified version comparisons using the public response and simulated local versions. The 0.72 ramp experiment was excluded.

## 0.83 community release · ABI 182

- **Gearbox Designer** combines live lever and pedal readings with editable dimensions. Drag the handles to adjust gate, grind and neutral depth, or click a value to type. Hover over a setting to see how it works.
- **Overall Force** and **Polling** are in the top bar. H-pattern and sequential modes keep separate force levels.
- **Profiles and layouts** can be changed with forces active. Confirming a profile load releases the forces and automatically re-centres the lever, even when the layout stays the same. Loading while monitoring leaves forces off.
- **Eight H-patterns plus Sequential** are available. R+4, R+5 and R+6 put reverse at the top left behind a push-through gate. On 5+R/6, set **Sixth From** under **Reverse Lockout**.
- **Clutch grind** now uses 10–200 Hz. Drag the orange bite marker directly on the clutch meter.

## 0.84 engine vibration hotfix · ABI 182

**Please update before using engine vibration.** Strong vibration was reported on earlier builds. In 0.84, the maximum engine vibration command is one tenth of the previous maximum in both H-pattern and sequential modes. This limit applies only to engine vibration. Overall Force, springs, clutch grind and torque lock are unchanged.

| Previous strength | 0.84 strength |
| --- | --- |
| 1% | 10% |
| 5% (default) | 50% |
| 10% or higher | 100% |
| Off | Off |

The higher displayed number reflects the new scale. Existing settings convert automatically and saved profiles convert when loaded. Back up `%LOCALAPPDATA%\ShiftLab` before upgrading. Use **Save As** to keep older profiles for rollback. Profiles saved in 0.84 use format 7 and cannot be loaded by 0.83.
