# Stage 1 — Combat foundation

## What changed
| Area | Before | After |
|---|---|---|
| Target lookup | `FindObjectsByType` in every tower `Update` and in `WaveDirector` | `EnemyRegistry` (static list, XZ-distance queries, 0.1 s scan interval per tower) |
| Attacks | Instant `Hit(damage, magic)` | `DamagePacket` -> homing pooled `ProjectileController`, optional splash |
| Armor | Flat subtraction, could reach 0 damage | Flat subtraction with a floor of 20 % of raw damage; `armorPenetration` ignores part of the armor |
| Control | none | `StatusEffectSet`: Slow (strongest wins), Stun, Burn; enemy `controlResistance` shortens/weakens them |
| Rewards / leaks | `EnemyController` wrote to wallet and citadel directly | `CombatEvents.EnemyKilled` (ResourceManager adds gold), `EnemyLeaked` (citadel damage = `leakDamage`) |
| Towers | 1 (Archer) | Archer, Mage (magic splash), Ballista (ground only, armor piercing, targets strongest), Frost (slow); 3 tiers each |
| Enemies | 1 | Ashen Raider, Skitterling (fast swarm), Iron Brute (armored), Hexwing (air, flies straight), Mireling (regen), Warden of the Loop (boss: resist, enrage, leak 10) |
| Waves | 1 | 5, wave 5 is the boss wave |

## New / changed code
- New: `DamagePacket`, `StatusEffectSet`, `CombatEvents`, `EnemyRegistry`, `ProjectileController`, `TowerSynergyReceiver` (moved out of `SynergySystem.cs`, its duplicate `baseRange` removed — `TowerDataSO.range` is the single source).
- Extended: `TowerDataSO`, `EnemyDataSO`, `GameData` (enums), `GridSystem.TryPlaceTower`, `BuildController` (Tab cycles tower type, clicking a tower upgrades it — `TowerController.Upgrade` previously had no caller), `MVPProjectSetup`, `MVPDebugHUD`.
- Removed: the unused `resources` parameter of `EnemyController.Init` and the unused `resources` field of `WaveDirector`.
- No class was duplicated; `ObjectPool` was not reused because it is scene-bound and prefab-only, while projectiles need a prefab-less fallback.

## How to apply
1. Open the project, let Unity recompile.
2. Run **Chrono-Loop > Build MVP Test Scene** (regenerates the data assets and the scene).
3. Controls: `4` Tower mode, `Tab` cycle tower type, click empty cell = build, click tower = upgrade.

## Verification done outside Unity
`Docs/tests/` holds a stub-based harness (`mcs` + minimal UnityEngine stub) that compiles the combat code and runs 35 behavioural checks: armor floor, penetration, slow/stun/burn/resistance, leak and kill events, gold via `ResourceManager`, air flight path and targeting filters, boss stun shortening and enrage, regeneration, target priorities, projectile + splash, tower upgrade. All pass.
Not verified: compilation of `GridSystem`, `BuildController`, `MVPDebugHUD`, `WaveDirector`, `MVPProjectSetup` against the real Unity API (only syntax was checked) and everything in Play Mode (projectile visuals, tints, balance).

## Known limits / next stages
- Tower and enemy visuals reuse the existing archer and goblin models, differentiated by tint and scale only; dedicated art comes with the art pass.
- Boss death is not yet reported to `TimeLoopManager.RecordBossDefeated` (still derived from `bossWave`); entropy stage will subscribe to `CombatEvents`.
- Balance numbers are first-pass.

---

# Stage 1b — MVP scene and building fixes

## Root causes found
1. **Tiles stood on edge.** The GLB models are authored Z-up (a tile is 2 x 2 x 0.175, thin axis = Z), so after import every tile was a vertical wall.
2. **Wrong scale.** A tile is 2 units wide but the grid step is 1, so neighbours overlapped by half.
3. **Objects replaced the ground.** Trees, rocks and towers were instantiated *instead of* the grass tile, leaving holes under them.
4. **Clicks never arrived.** Cells used `OnMouseDown`, a legacy-input message that does not fire when the project uses only the new Input System (the rest of the code already uses `Keyboard.current`).
5. **Silent data failures.** A scene with missing ScriptableObject references produced an empty hand and a run that completed instantly ("Phase: Completed", wave 0) with no error.

## Fixes
- `ModelFit` (new): detects the rotation that lays the grass tile flat from its renderer bounds (works for Z-flipped, raw Z-up and already-Y-up imports), scales every model to the cell size, and exposes the ground surface height.
- `GridCell`: ground tile is always kept; trees/rocks/towers stand on it. Road and swamp swap the ground. Pick collider is sized to the visible object so towers are clickable.
- `GridSystem.CellToWorld` returns the top of the ground, so enemies and the Citadel stand on the tiles.
- `GridPointerInput` (new): Input System mouse picking + hover highlight, green where the current selection is valid, red where it is not (`BuildController.Evaluate`).
- `WaveDirector` and `DeckController` now log a clear error and refuse to run on missing wave/card references instead of completing the loop silently.
- Camera orthographic size is computed from the board size; the debug HUD scales with screen height.
- `MVPProjectSetup` calibrates the models first and bakes the correct rotation/scale into the enemy prefab.

## Required step
Re-run **Chrono-Loop > Build MVP Test Scene**. The scene saved before these fixes contains the old geometry and, per the screenshot, broken data references.

## Notes
- The default winding road is complete at start, so Road mode and Road cards have nothing left to extend; towers, forests, rocks and the other cards are the building actions in this MVP. Whether the player should author the route instead is a design decision for the generation stage.
- Verified outside Unity: `Docs/tests/FitTest.cs` runs the calibration against three simulated import conventions (tile flat 1x1, tower upright 2.27 tall). `GridCell`, `GridSystem`, `GridPointerInput` and the builder were only syntax-checked; they need a Play Mode pass.
