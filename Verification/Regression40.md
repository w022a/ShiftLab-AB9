# Offline regression comparison with 0.39

Build each test in the 0.40 Tests folder twice using g++ -std=c++17 -O2 and -I pointing at the respective Native folder. Compare stdout. SHA-256 values below matched across both revisions.

* ReferenceRail covers Angled and Angled Wide in 5+R, 6+R and 7+R. Both directions, 3/5/10 ms, four durations, nine lateral offsets and both pedal extremes. Each line records gear, grinding state and the conditions of the slot, neutral, detent and torque springs.
* CrossColumn compares 6+R 5→4 and 2→3 in all four shapes. FastDownshift repeats the historical 5→4 study. Results include X at neutral exit, first registered gear and final gear. Some simulated paths miss in both versions. The comparison checks for changes, not success rates.
* CentreGuard exercises all 40 paired forward columns, including cancellation, walls and gear thresholds. See Geometry.txt for the native test results.

These simulations cannot establish physical feel, Windows driver timing or reliability on a real AB9. Older downshift and polling reports are historical.

ReferenceRail • 139104 rows • 1e8469d99059c5c125d4dd0b3e96b452e25c3d21b8e2823d92e104222c3ae078

CrossColumn • 6480 rows • 6fb59509270c8492b1591fcc47881d844237679e00e50f3b4e3083ca4e08964d

FastDownshift • 2430 rows • 97ebadf101fa09f0b07aa23c1d0331f963ae332351d913ced869620d1817306e
