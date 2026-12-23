# Main branch architecture and duplicate-type audit

Audit date: 2026-12-07  
Repository: `Mas-Eg/test_td`  
Audited ref: `main` at commit `678357c20e856ae9cb26cf4bf1ca35ac807fdb39` (the source snapshot before this audit's documentation commits).

## Result

The tracked source tree contains 46 C# files. The audit found:

- No duplicate C# source filenames.
- No second `GridSystem` declaration. The authoritative type is `ChronoLoop.GridSystem` in `Assets/ChronoLoop/Scripts/Grid/GridSystem.cs`.
- No `WorldCycle.cs` or `CampaignDefinitions.cs` in the audited `main` tree.
- `DayNightCycle` is declared once in `Assets/ChronoLoopBastion/Scripts/Gameplay/DayNightCycle.cs`.
- `GameSpeed` is declared once in `Assets/ChronoLoopBastion/Scripts/Gameplay/GameSpeed.cs`.
- `RunEconomy` is declared once in `Assets/ChronoLoop/Scripts/Domain/RunEconomy.cs`; `ResourceManager` is a separate MonoBehaviour adapter, not a second economy implementation.
- `DeckController` uses the one scene-backed `ChronoLoop.GridSystem` and `RoadBuilder`. The previous README statement about a second `ChronoLoop.Gameplay.GridSystem` was stale and has been corrected.
- `WaveDirector` uses `RoadBuilder.GetWorldPath()` when the player-created road is complete. Its two-transform route is only a legacy fallback; the previous README description of the route as a two-point placeholder was stale.

No C# class was deleted or renamed as part of this audit because the current `main` branch does not contain the reported duplicate class declarations. Removing distinct systems merely because their names or responsibilities are similar would risk breaking the MVP.

## Similar responsibilities that are intentional

The repository still contains the original starter Tower Defense prototype alongside Chrono-Loop:

| Legacy starter prototype | Chrono-Loop implementation |
| --- | --- |
| `Assets/Scripts/GameManager.cs` | `TimeLoopManager`, `RunSessionController`, `ResourceManager` |
| `Assets/Scripts/BuildManager.cs` | `BuildController` |
| `Assets/Scripts/Enemy.cs` | `EnemyController` |
| `Assets/Scripts/Tower.cs` | `TowerController` |
| `Assets/Scripts/EnemySpawner.cs` | `WaveDirector` |

These are separate types in different namespaces (the starter classes are in the global namespace) and belong to separate scene flows. The legacy classes are associated with `Assets/TowerDefense_Starter.unity`; the Chrono-Loop MVP builder uses the newer systems. They are overlapping product concepts, not duplicate declarations with the same fully qualified C# type name. Keep the starter prototype until its scene is intentionally retired.

## Authoritative ownership map

- Grid and cells: `GridSystem`, `GridCell` — `Assets/ChronoLoop/Scripts/Grid/`.
- Terrain/build input: `BuildController`, `TileKind` — `Assets/ChronoLoop/Scripts/Core/`.
- Roads: `RoadBuilder` — `Assets/ChronoLoop/Scripts/Road/`.
- Terrain synergy: `SynergySystem` — `Assets/ChronoLoop/Scripts/Synergy/`.
- Cards: `DeckController`, `TileDataSO` — `Assets/ChronoLoop/Scripts/Gameplay/` and `Assets/ChronoLoop/Scripts/Data/`.
- Run economy: `RunEconomy` plus the `ResourceManager` adapter.
- Time-loop persistence: `TimeLoopManager`, domain save models and `SaveService`.
- Campaign and narrative: `CampaignManager`, chapter/ending definitions, `NarrativeManager` and narrative definitions.
- Runtime combat and presentation components: `Assets/ChronoLoopBastion/Scripts/Gameplay/`; these are consumed by `MVPProjectSetup`.

## Rules for future changes

1. Do not introduce aggregate source files that redeclare existing MonoBehaviours or ScriptableObjects. In particular, keep `DayNightCycle` and `GameSpeed` in their own matching source files.
2. Keep one authoritative grid and make new gameplay systems depend on `ChronoLoop.GridSystem`.
3. Before adding a class, search the full `Assets` tree for its declaration and namespace, not just for a matching filename.
4. Do not remove the legacy starter prototype as part of unrelated refactoring. Retire its scene and scripts together in a dedicated migration.
5. Keep Unity MonoBehaviour and ScriptableObject class names aligned with their source filenames and preserve their `.meta` files when moving scripts.

## Verification limits

This is a static GitHub source/tree audit. It does not inspect untracked or ignored files in a developer's local Unity workspace, and it does not replace Unity compilation, scene deserialization checks or Play Mode testing. The repository is configured for Unity `6000.3.30f1` and URP `17.3.0`; use that Editor version when validating the result.
