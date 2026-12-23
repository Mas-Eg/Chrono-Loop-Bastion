# Stage 3 — Cards, synergies and a playable card loop

## Why the cards "did nothing" (analysis of the earlier build)
1. **The deck was 73% dead cards.** 11 of 15 cards were Road cards, but the generated route was already complete, so they
   could never be played. A card leaves the hand only when it is played or burned, so the hand filled with unplayable
   cards and no new card was ever drawn.
2. **Burning was unreachable.** `DeckController.Burn` existed but nothing called it.
3. **Three of five card types had no effect.** Only Forest had a synergy; Mountain, Swamp and Crystal were models only.
4. **Free build modes bypassed the cards.** Modes 2, 3 and 5 placed forests/rocks/erased for free, so there was no reason to use cards.
5. **Nothing was observable.** The hand was a text list with no selection marker, no costs on the board, no effect markers.

## What changed
### Card loop
- Click-to-play is the default: `1-5` or a click selects a card, valid cells are marked on the board, a click plays it.
  `X` burns the selected card (+1 mana; the replacement arrives with the draw timer, so burning cannot be farmed).
  `T` switches to towers (gold), `Tab` cycles the tower type, `Backspace` takes back a road piece you laid.
  `F1` enables the old free tools (F2 road, F3 forest, F4 rock, F5 erase, F6 auto-route) for debugging only.
- The route is only partly laid at the start (`RoutePrebuiltFraction`, default 70%) so the "build the route" step of the
  game loop exists and Road cards are useful; waves start once it is complete. Set it to 1 for the old behaviour (the
  deck then contains no Road cards).
- Placement rules live in one place, `DeckController.CheckTarget`, used by the click, the hover colour and the target markers.
  `TryPlay` returns a reason (`NotEnoughMana`, `BlockedCell`, `RouteComplete`, `NotRouteEnd`) that the HUD shows.
- The shuffle is seeded (`SeededRandom`), so the same world seed gives the same deck order. `CardEvents` reports plays and burns.
- Card types: Road, Forest, Mountain, Swamp, Crystal, **Ruins, Anomaly, Structure** (new). Each card carries its own radius,
  magnitude and entropy cost (`TileDataSO`).

### Synergies (`SynergySystem`, tunables in `SynergyConfigSO`)
| Synergy | Source | Effect |
|---|---|---|
| Ancient Grove | 3+ orthogonally linked forests | towers within 1 cell: +20% range (+3% per extra forest, max +35%) |
| Crystal Resonance | 2+ linked crystals | **magic** towers within 2: +20% damage (+5% per extra, max +40%) |
| Plague Marsh | 2+ linked swamps | ground enemies beside them burn 3/s and slow 15% |
| Forgotten Ruins | ruin cells | towers within 2: +12% attack speed per ruin, at most 3 count |
| Mountain Fortress | mountain cells | towers within 1: +15% damage per mountain, at most 2 count |
| Convergence | 3+ different synergies on one tower | +10% damage |
| Chrono Rift (Anomaly card) | placed cell | ground enemies within 2 slow 35%; costs 4 entropy |
| Mana Well (Structure card) | placed cell | +0.5 mana/s each, all wells together max +2 |

Anti-snowball rules: a bonus type takes the **maximum** of its sources (clusters never add up), count-based bonuses have a
count cap, and the total per tower is clamped (range +45%, damage +60%, attack speed +45%).
Everything is visible: coloured discs under active source cells, coloured gems above towers (one per synergy), a legend with
live counts and rules, and a hover inspector that explains any cell ("Forest cluster of 2: needs 1 more linked").

## Bugs found and fixed by the new tests
- A card's source (anomaly/well parameters) was stored after the cell-changed event, so rifts and wells had no effect at the
  moment they were placed.
- A manually reset deck never started drawing.

## Verified / not verified
Verified with `Docs/tests/run_all.sh` (5 suites, real game sources): every synergy, cap, convergence, hazards on ground and
flying enemies, anomaly radius, mana-well cap, deck rules and refusals, burn and refill (no dead-hand lock), deterministic
deal, partial route, undo, auto-route, plus all earlier suites.
Not verified (needs Play Mode): the IMGUI card hand and panels, input handling, the target markers and synergy visuals,
camera behaviour, and the editor scene builder.

## Required step
Re-run **Chrono-Loop > Build MVP Test Scene**: new cards, synergy config, route fraction and deck are created there.
