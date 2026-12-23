# Chrono-Loop Bastion — MVP Foundation

Unity **6000.3.30f1 LTS** / URP **17.3.0**. This folder contains gameplay components used by the current MVP scene builder. It is not a second, independent copy of the core project.

## Included gameplay components

- `CitadelHealth` — runtime Citadel health and damage events.
- `DayNightCycle` — day/night interpolation for the configured URP 2D or directional light.
- `EnemyController` — enemy health, armor and route-following behavior.
- `GameSpeed` — pause and time-scale controls.
- `TowerController` — tower targeting and combat behavior.
- `WaveDirector` — data-driven wave spawning along the route returned by the authoritative `RoadBuilder`.
- `MVPDebugHUD` — temporary runtime diagnostics.
- `ObjectPool` — generic pooling foundation.

All gameplay components use the `ChronoLoop.Gameplay` namespace and are referenced by `Assets/ChronoLoop/Scripts/Editor/MVPProjectSetup.cs`.

## Authoritative system ownership

- The only grid implementation is `ChronoLoop.GridSystem` in `Assets/ChronoLoop/Scripts/Grid/GridSystem.cs`.
- `GridCell`, `RoadBuilder`, `SynergySystem` and `BuildController` operate on that grid.
- `DeckController` uses the same grid through `GridSystem.TryPlace` and `RoadBuilder.TryExtend`; there is no separate `ChronoLoop.Gameplay.GridSystem` implementation in the current `main` branch.
- `RunEconomy` is defined once in `Assets/ChronoLoop/Scripts/Domain/RunEconomy.cs`; `ResourceManager` is its MonoBehaviour adapter.
- `DayNightCycle` and `GameSpeed` are separate, single-purpose components. Do not combine their type declarations into a `WorldCycle` file or redeclare either class elsewhere.
- Time-loop state and progression are owned by `TimeLoopManager`, `RunSessionController`, `CampaignManager` and the domain save models. Do not recreate these types in aggregate files such as `WorldCycle` or `CampaignDefinitions`.

## Legacy prototype boundary

The original starter Tower Defense implementation remains under `Assets/Scripts/` and is associated with `Assets/TowerDefense_Starter.unity`. It is retained as a separate legacy sample. Do not wire its global `GameManager`, `BuildManager`, `Enemy`, `Tower` or `EnemySpawner` into the Chrono-Loop MVP. Remove that prototype only as a separate migration task after confirming that its scene and assets are no longer needed.

## Build and verification

1. Open the repository root with Unity **6000.3.30f1**.
2. Resolve packages from `Packages/manifest.json`.
3. Import the GLB models in `Assets/ChronoLoop/Art/Models`.
4. Run **Chrono-Loop → Build MVP Test Scene**.
5. Check the Console, open `Assets/ChronoLoop/Scenes/ChronoLoop_MVP.unity`, and test the generated scene in Play Mode.

The source audit is static. A successful GitHub commit does not prove that Unity compilation, serialized scene references, imported model materials or Play Mode behavior are valid; those checks must be completed in the Editor.
