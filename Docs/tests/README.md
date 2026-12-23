# Out-of-Unity test harness

`UnityStub.cs` (plus `UnityStubInput.cs` for the Input System and `UnityStubGui.cs` for IMGUI) is a minimal stand-in for the parts of Unity the game code touches. `common.sh` lists the real game
sources, the `build*.sh` scripts compile them against the stub with Mono's `mcs`, and `run_all.sh` runs every suite
(`SRC=/path/to/Assets ./run_all.sh` to point it at another checkout).

| Suite | Covers |
|---|---|
| `Test.cs` | combat: armor, status effects, enemies, towers, projectiles, events, economy |
| `FitTest.cs` | `ModelFit` rotation calibration for three import conventions |
| `WorldTest.cs` | seeded RNG, deterministic world generation, route validity over 600 seeds |
| `GridTest.cs` | `GridSystem`/`GridCell`/`RoadBuilder`: layout -> cells, road connections, placement rules, loop regeneration |
| `EntropyTest.cs` | entropy states and thresholds, collapse, carry-over, all entropy sources, rifts, cell mutation, echo waves through the real `WaveDirector`, heirloom towers |
| `CitadelTest.cs` | the six Citadel modules: upgrade rules and costs, every effect on its target system, development stages and visuals, persistence |
| `UiTest.cs` | HUD layout (no overlaps over 10 resolutions), end-of-loop summary and rewards, game speed, `BuildController` keys and clicks, the full `RunSessionController` life cycle, and `GameHud` drawing every screen and handling its buttons |
| `CardTest.cs` | deck rules, burn/refill, all five biome synergies, caps, convergence, hazards, anomalies, mana wells, partial route and undo |

This is a logic check, not a replacement for Play Mode: actual rendering, mouse picking and camera (`GridPointerInput`, `IsometricCameraRig`),
how IMGUI looks, and the editor scene builder cannot be exercised here.
