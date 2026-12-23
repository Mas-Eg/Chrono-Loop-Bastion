# Chrono-Loop Bastion

Unity project foundation for an isometric hybrid-graphics Tower Defense / Roguelike Deckbuilder / Citadel builder.

## Pinned toolchain

The repository is configured for the following versions (see the project files as the source of truth):

- Unity **6000.3.30f1 LTS**
- Universal Render Pipeline **17.3.0**
- Input System **1.7.0**
- TextMeshPro **3.0.6**
- glTFast **6.11.0**
- Visual Studio
- Blender and Krita for the hybrid art pipeline

Open this repository root in Unity Hub. The project assets are under `Assets/`; the Editor version and package versions are pinned in `ProjectSettings/ProjectVersion.txt` and `Packages/manifest.json`.

## Create the MVP test scene

1. Open the repository root in Unity **6000.3.30f1** and wait for Package Manager resolution.
2. In **Edit → Project Settings → Player**, set **Active Input Handling** to **Input System Package (New)** or **Both**, then restart the Editor if prompted.
3. In **Project Settings → Graphics** (and Quality), assign `Assets/Settings/UniversalRP.asset` as the Scriptable Render Pipeline Asset.
4. Wait for the GLB models under `Assets/ChronoLoop/Art/Models` to import.
5. Choose **Chrono-Loop → Build MVP Test Scene**.
6. Open `Assets/ChronoLoop/Scenes/ChronoLoop_MVP.unity` and press Play.

## Controls

- **1–5** — build mode: road, forest, rock, tower, erase.
- **C** — toggle card mode.
- **1–5 in card mode** — select a card in hand.
- **Mouse click** — build on a cell or play the selected card.
- **R** — start the next time loop after a run ends.
- **Space** — pause/resume.
- Build a continuous road from the left spawn to the Citadel. The first wave begins after the route is complete.

## Source layout and ownership

- `Assets/ChronoLoop/Scripts/` contains the core grid, road, synergy, data, domain, campaign, narrative, save and time-loop systems.
- `Assets/ChronoLoopBastion/Scripts/` contains gameplay components used by the MVP scene builder, including combat, wave execution, Citadel health, day/night lighting and game speed. These components use the `ChronoLoop.Gameplay` namespace and are part of the current MVP, not a second copy of the core grid.
- `Assets/Scripts/` and `Assets/Editor/TDSceneBuilder.cs` are the original, separate Tower Defense starter prototype. They are retained for the legacy `Assets/TowerDefense_Starter.unity` scene and must not be used as the implementation source for new Chrono-Loop features.
- The authoritative grid type is `ChronoLoop.GridSystem` in `Assets/ChronoLoop/Scripts/Grid/GridSystem.cs`. Do not add a second GridSystem implementation.

See [ARCHITECTURE_AUDIT.md](ARCHITECTURE_AUDIT.md) for the duplicate-type audit and the rules for future cleanup.

## Included foundation

- Single authoritative 12×8 XZ grid and orthogonal RoadBuilder.
- Data-driven road/terrain cards, draw/hand/discard piles and mana economy.
- Ancient Grove forest synergy and tower range bonus.
- Data-driven tower/enemy definitions and sample wave.
- Route-following enemies, Citadel health, tower targeting and upgrades.
- Repeatable time loops: after a run, press R to rebuild the field, reset the run deck/resources and retain world memory, lore, chapter flags and Citadel shards.
- Road construction increases entropy; day/night lighting and pause controls are active in the sample scene.
- Time-loop progression, entropy, persistent world memory and JSON saves.
- Data-driven narrative events, five chapter definitions and three endings.
- Citadel buildings and persistent upgrade currency.
- Temporary debug HUD for MVP validation.

## Limitations

This is a foundation and test slice, not a finished commercial game. Production UI, all five era content, full boss phase logic, projectiles/AOE, barracks AI, advanced enemy behavior, audio, polish and localization remain future work. Static repository edits cannot replace Unity Editor compilation and Play Mode testing; those must be run locally.
