# Stage 4 — Entropy and time loops

## Model
Entropy is a number 0-100 per loop. `TimeLoopManager` owns it and derives one of five states (thresholds in `EntropyConfigSO`):

| State | From | What it does |
|---|---|---|
| Stability | 0 | nothing |
| Minor anomalies | 25 | every wave opens **temporal rifts** (1) |
| Cell mutation | 50 | rifts (1) + terrain **mutates** every 25 s while a wave runs |
| Severe distortions | 70 | rifts (2), mutation every 15 s, **echoes**: 40% of the previous wave returns as ghosts |
| Cycle ending | 90 | rifts (3), mutation every 8 s, echoes 70% |
| collapse | 100 | the cycle ends (loop Failed, flagged `endedByCollapse`, fragments = cleared waves x 0.5) |

`TimeLoopManager` raises `EntropyChanged`, `EntropyStateChanged(previous, current)` and `CollapseReached` (once).

## Sources and relief (`EntropyDirector`, all numbers in the config)
Road piece laid by the player +2 (the generated route is free), card entropy cost (Chrono Rift +4), wave start +3,
an enemy reaching the Citadel +2. Killing the **boss** relieves 15 and is now recorded in the loop result (it never was before).
Wave clears are recorded too. Ghost bosses give no relief.

## Effects
- **Temporal rift**: a purple column on a free cell at most 2 cells from the route; for 25 s ground enemies within 1 cell
  move 50% faster (new `Haste` status, boon not reduced by control resistance; published as a `HazardField` layer, which now
  supports independent named layers). Flying enemies ignore it.
- **Cell mutation**: a random terrain cell changes (bare grass grows its biome's terrain, terrain becomes something else, terrain
  twice as likely as grass). Roads, towers, structures, anomalies, endpoints and the whole generated route never mutate, so the
  route can never be cut. Synergies recompute automatically, so mutation can break or create them.
- **Echoes of the past**: `WaveDirector` replays a fraction of the previous wave as ghost enemies (60% HP, ghost tint, no gold,
  never the boss). A wave is not cleared until its echoes have finished spawning and died.
- All random choices come from a stream seeded by the world seed.

## Between loops
- **Residue**: 25% of a loop's final entropy (max 30) scars the next loop; it is spent when that loop begins.
- **Heirlooms**: the highest-level tower(s) (config: 1) are saved when a loop ends (any of the three endings) and stand again
  on the new board with their level, on the same cell or the nearest free one, never on the generated route. They persist in
  the save file (`WorldMemory.inheritedTowers`) and are marked HEIRLOOM in the inspector.
- A new world is generated for every loop (seed derived from the base seed).

## Code structure
`EntropyConfigSO` (data), `TimeLoopManager` (state machine, carry-over), `EntropyDirector` (sources + effects),
`LoopInheritance` (capture/restore, pure board logic), `RunSessionController` (loop life cycle only: start, three endings, hand-over),
`HazardField` (layers), `StatusEffectSet` (haste). Entropy bookkeeping that used to live in the session controller moved into the director.

## HUD
Entropy value, state name, a bar with the four thresholds marked, open rifts, the last three entropy events
("A temporal rift opens at 7,1", "Cell 4,2 mutates: Forest -> Swamp", "Echoes of wave 1 rise: 2 ghosts"), HEIRLOOM in the tower inspector.
Markers (synergy discs, target marks, hover highlight) now use the project's URP material; they rendered near-white before.

## Verified / not verified
`Docs/tests/run_all.sh` (6 suites, real sources): state thresholds and events, collapse once, carry-over, every entropy source and
relief, rifts (placement near the route, haste zone, expiry, flyers immune, determinism), 300 mutations with invariants (route,
towers, wells intact), echo waves through the real `WaveDirector` coroutines (count, no boss, no gold, run waits for the echoes),
no echoes at stability, heirloom capture/restore (level, blocked cell, unknown id). The harness also caught a real compile error
(`IReadOnlyList.Contains`) before it reached Unity.
Not verified in Unity: the visuals (rift columns, mutation look, marker colours), the HUD bar, `RunSessionController` end-to-end
(it needs the Input System), and saving/loading the heirloom list through the real `SaveService` / `JsonUtility`.
Numbers are first-pass: with the default 5 waves a normal run reaches the low states; push entropy with Chrono Rifts and
road building to see the higher ones.

## Required step
Re-run **Chrono-Loop > Build MVP Test Scene** (creates `EntropyConfig` and the `EntropyDirector`).

## Planned next (requested by the user)
Route building will change to grow from the Citadel outward instead of from the map border to the Citadel, and map tiles must be
extendable. This touches generation (`WorldGenerator` route), `RoadBuilder`, wave routing (enemies would come from the open end)
and the camera framing; it is scheduled after the Citadel and UI stages.
