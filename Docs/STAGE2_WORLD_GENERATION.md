# Stage 2 — Deterministic world generation and isometric view

## Scene-builder fix (blocking bug from Stage 1)
`MVPProjectSetup` created the data assets (cards, waves, towers) and only then called `NewScene`. Switching scenes makes
Unity unload the freshly created ScriptableObjects, so every reference assigned afterwards became "None": an empty deck
(15 missing cards), no waves, no tower data (so no tower could be built). The new scene is now opened **first**, and all
generated assets are pinned with `HideFlags.DontUnloadUnusedAsset`.

## World generation
- `SeededRandom` (PCG32): same seed -> same sequence on every platform; independent streams for route, biomes and decoration.
- `WorldGenerator` (pure, no scene access) -> `WorldLayout`:
  - **Route**: random winding path from the spawn to the Citadel; validated as a simple 4-connected path in which no two
    non-consecutive cells touch (so every road piece connects only to its own neighbours). Fallback: straight route.
  - **Biomes**: 5-7 Voronoi regions drawn from Meadow, Woodland, Highland, Marsh, CrystalField, Ruins (they map to the
    Ancient Grove, Mountain Fortress, Plague Marsh, Crystal Resonance and Forgotten Ruins synergies of the next stage).
    Cells within two steps of the spawn and the Citadel stay Meadow.
  - **Decoration / resources**: per-biome densities of trees, rocks, mountains, crystal nodes and ruins, each with a
    deterministic yaw, scale and ground tone. Never on the route or next to the endpoints.
- `GridSystem.Generate(seed)` / `Regenerate(loopNumber)`; the base seed is serialized, and a toggle locks the world across
  loops. A new `WorldGenerated` event lets `SynergySystem` recompute once instead of once per decoration.
- `RoadBuilder.BuildGeneratedRoute()` lays the route without charging entropy (new `RouteGenerated` event; the previous
  default route silently added 30 entropy at the start of every run). `RunSessionController` regenerates the world and the
  route at the start of each new loop (previously the second loop started on a bare board with no road).

## Roads
One cobblestone model cannot show turns, so roads are built from procedural pieces (a centre block plus an arm towards each
neighbour on the route, with a darker edge layer). Straights, turns and the start all connect automatically, and the road
shares the model material. They are placeholders until dedicated corner/junction models exist.

## Isometric camera
`IsometricCameraRig`: orthographic, true isometric by default (pitch 35.264 degrees, yaw 45), framed from the projected
bounds of the board plus tall-object height at any aspect ratio. Mouse wheel zooms, right-drag pans, Home resets.
Depth ordering of the 3D models is done by the depth buffer; only transparent or sprite elements added later need sorting.

## Feedback
Every build click reports its result in the HUD ("Built Frost Tower", "Not enough gold (60 needed)", "Cell is occupied"...),
the HUD shows the world seed, the wave counter and the time until the next wave, or that it is waiting for a route.

## Verified / not verified
Verified outside Unity with the harness in `Docs/tests` (`run_all.sh`): determinism, 600-seed route validity, biome variety,
free-space ratio, layout -> cell mapping, road connection directions, placement rules, loop regeneration, entropy-free route
build, and the previous combat and calibration suites.
Not verified (needs Play Mode): scene builder, procedural road look, biome tints, camera framing and input, hover highlight.

## Required step
Re-run **Chrono-Loop > Build MVP Test Scene** (the old scene serializes broken references and the old camera).
