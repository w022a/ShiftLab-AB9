# Fast fifth to fourth with a light hand

This is an uncalibrated sensitivity study. Each version uses the actual Core controller, a prescribed smooth fore/aft movement from fifth to full rearward travel, clutch down, reverse locked, and no lateral hand force. The starting X is fifth at rest. The model updates X every millisecond from the rail and neutral spring commands with damping and drag. Controller samples arrive every 5 ms. The Y path is imposed, so the model cannot predict how long a physical wall will block the hand. It can report a wrong gate even when a real driver would pause at the divider.

6+R, full depth and width, X 45%, Y 30%, zero X trim, 35% detent size. Each cell counts cases where fourth was the first rear gear registered by 80 ms after the pull ended. Each group has 30 combinations of five assumed natural frequencies, three damping ratios and two drag levels. These are hypothetical responses, not a calibrated mapping from damper and friction sliders. No human steering, engine vibration, USB timing jitter or real motor dynamics. Counts are not success probabilities.

## Angled Wide

| Pull duration | Neutral 33% old → new | Neutral 38% old → new | Neutral 45% old → new |
|---|---|---|---|
| 80 ms | 9 → 9 | 13 → 13 | 13 → 14 |
| 100 ms | 17 → 17 | 17 → 20 | 20 → 20 |
| 120 ms | 20 → 21 | 23 → 24 | 26 → 26 |
| 140 ms | 24 → 26 | 26 → 26 | 26 → 26 |
| 160 ms | 26 → 26 | 27 → 29 | 29 → 29 |
| 180 ms | 29 → 29 | 29 → 29 | 29 → 29 |
| 200 ms | 29 → 29 | 29 → 29 | 30 → 30 |
| 240 ms | 30 → 30 | 30 → 30 | 30 → 30 |
| 300 ms | 30 → 30 | 30 → 30 | 30 → 30 |

Standard traces matched across both versions. Very quick pulls still miss in some cases. No software forces selection of fourth. The accompanying CSVs include Standard (0), Angled (2) and Angled Wide (3). Gear 0 means no rear gear was registered. Lower X at neutral exit means further left, towards fourth until X reaches 21845.

Compile Tests/FastDownshift.cpp with a C++17 compiler using the Native include directory from each version. Redirect the output to CSV. The production build does not run the model.
