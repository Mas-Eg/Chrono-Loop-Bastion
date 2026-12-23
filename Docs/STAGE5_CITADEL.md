# Stage 5 — Citadel development

Permanent progression, paid in **chronoshards** and spent **between loops** (so an upgrade never changes a run in progress).
The existing `CitadelManager` / `CitadelBuildingDefinition` / save fields were extended; the three placeholder buildings
(`keeper_tower`, `library`, `workshop`) had no gameplay effect and were replaced by the six modules of the specification.

## The six modules (5 levels each, upgrade costs 2 / 3 / 5 / 8 shards, effects grow linearly above level 1)
| Module | Per level above 1 | What it affects |
|---|---|---|
| Central Tower | Citadel HP +5, cannon damage +6 (cannon exists from level 2, range 2.6, 0.9 shots/s) | `CitadelHealth.MaxHP`, new `CitadelCannon` |
| Magic Core | +0.25 mana/s, +1 starting mana | `ResourceManager` |
| Arsenal | +6% tower damage, -8% tower upgrade cost (floor: 20% of the price) | `TowerController` |
| Altar of Time | +0.5 heirloom towers (L3: +1, L5: +2), -15% entropy carried over, -1 starting entropy | `RunSessionController`, `TimeLoopManager` |
| Treasury | +25 starting gold, +5% gold from kills, +0.5 shards per loop (rounded down) | `ResourceManager`, `LoopRewards` |
| Cartographer's Hall | cards arrive 0.25 s faster, +5% of the route pre-laid (cap 95%), card tiers | `DeckController`, `RoadBuilder` |

Cartographer card tiers: Ruins from level 2, Chrono Rift from 3, Mana Well from 4 (`TileDataSO.requiredCartographerLevel`).
All numbers are data (`CitadelBuildingDefinition.effects`), so balance changes need no code.

## Architecture
- `CitadelManager` turns the saved levels into `CitadelBonuses` (a static, read-only provider). Systems read the bonus at the moment
  they need it and need no reference to the Citadel; with no Citadel in the scene every bonus is zero and the game plays as before.
- `[DefaultExecutionOrder]` on `TimeLoopManager` (-100) and `CitadelManager` (-50) guarantees the save is loaded and the bonuses are
  published before the first run's economy and Citadel hit points are created.
- `LoopRewards.Fragments` is the single place that computes the shard payout: 0.5 per cleared wave + 2 for the boss + 1 for
  surviving + Treasury bonus (previously a loss paid nothing and a win paid a flat 1).

## Visual stages (`CitadelVisuals`)
The Citadel model grows 7% per overall stage (total module levels 6 / 10 / 15 / 21 / 27 -> stages 1-5); each module stands beside it as a
coloured pylon whose height is its level; a golden crown appears at stage 5. Rebuilt whenever a new world is generated or a module changes.

## Interface
Press **C** (or it opens by itself when a loop ends): the six modules with level pips, a description, what the module does *now* and at the
*next* level, the price and an Upgrade button. Buttons are disabled while a loop is running. Debug (F1): **F7** ends the loop through a
collapse, **F8** grants 10 shards.

## Notes for an existing save
Your save already has chronoshards; the new modules start at level 1. **The deck now starts without Ruins, Chrono Rift and Mana Well**
until the Cartographer's Hall is upgraded (that is the card-tier progression). Old levels of the three removed buildings stay in the save, unused.

## Verified / not verified
`Docs/tests/run_all.sh` (7 suites, real sources): upgrade rules and costs (loop active, no shards, unknown, max), persistence, and every
effect on its target: HP and heal cap, cannon (inactive at L1, range, damage), mana rate and starting mana, tower damage and the price
actually charged, heirloom count, carry-over and starting entropy, starting gold, kill gold, shard formula, draw interval, card tiers, pre-laid
route cap, stage thresholds, model growth, pylons, crown, pylons after regeneration.
Not verified in Unity: the Citadel panel (IMGUI), pylon/crown look and the growth of the real model, the cannon's visual, and the numbers' balance
(first-pass: maxing everything costs 108 shards).

## Required step
Re-run **Chrono-Loop > Build MVP Test Scene** (creates the six modules and the Citadel components).

## Next
Stage 6: production UI and the end-of-loop screen (the Citadel panel and HUD here are the debug versions it will replace).
The requested route concept (growing from the Citadel outward, extendable map tiles) follows as its own stage; the Cartographer's Hall is its natural home.
