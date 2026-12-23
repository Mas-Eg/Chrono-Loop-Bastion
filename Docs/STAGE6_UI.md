# Stage 6 — Interface and end-of-loop screen

`MVPDebugHUD` is replaced by **`GameHud`** (`Assets/ChronoLoop/Scripts/UI`). The interface stays on immediate-mode GUI: it already worked in Play Mode,
and a uGUI/UI Toolkit rewrite could not be verified here. What changed is structure: geometry, look, view-models and drawing are separate,
and the first three are covered by tests.

## Screen
- **Top bar**: loop number (and phase), wave counter with the countdown to the next wave, **Citadel HP bar**, **entropy bar** with the four state
  thresholds marked and the open-rift count, mana (with its income), gold, chronoshards, **game speed buttons** (pause, 1x, 2x, 3x),
  Citadel and Help buttons.
- **Left**: tower list (gold costs, selected type), and a status panel with the route state, seed, mode, enemy count and the last entropy events.
- **Right**: the hover inspector and a collapsible synergy legend with live counts.
- **Bottom**: the card hand (cards shrink to fit narrow windows), draw/discard counts, the discard button, a fading toast with the result of the last action.
- **Modal screens** (everything behind them is inert and blocks board clicks): end of loop, Citadel upgrades, Help.

## End-of-loop screen
Opens by itself when a loop ends: outcome headline (CYCLE COMPLETE / THE CITADEL HAS FALLEN / TIME HAS COLLAPSED), waves cleared, boss, final entropy
and its state, bosses defeated overall, the **chronoshard payout broken down by source** (waves, boss, survival, Treasury) with the new total,
the heirloom towers kept and the entropy carried over, and the buttons **Citadel upgrades (C)** (returns here when closed) and **Start next loop (R)**.
`LoopSummary` builds all of it from the saved `LoopResult`; the saved payout is shown even if the breakdown cannot explain all of it.

## Controls added
Space pauses, **F** cycles 1x/2x/3x (`GameSpeed`, also buttons), **H** help, **C** Citadel, **Esc** closes a screen.

## Layout guarantee
The HUD scale keeps at least a 1280 x 800 GUI space on any window (`HudLayout.ScaleFor`: 1.35 at 1080p, 1.8 at 1440p, 0.9 at 720p, minimum 0.75).
`HudLayout.Compute` places every panel; a test checks 1,000+ combinations (10 resolutions incl. 4K, ultrawide and 4:3, 0-6 towers, 0-6 cards,
legend open/closed) for panels leaving the screen or overlapping each other.

## Verified / not verified
`Docs/tests/run_all.sh` (8 suites): layout, summary/rewards, speed control, `BuildController` key and click handling (including every refusal message),
the whole `RunSessionController` life cycle (defeat, collapse, completion through the real wave coroutines, single ending, next loop, heirloom restored,
fresh Citadel/economy/deck), and `GameHud` running through every screen with its buttons (speed, Citadel, upgrade, next loop, card click, modal blocking).
The test also showed the layout needs the legend to stay collapsed on short windows; that is built in.
Not verified in Unity: how the IMGUI actually looks (colours, text fit inside the boxes, font sizes), mouse picking/camera, and the scene builder.
If a text overflows its box on your screen, the box sizes are in `GameHud` and `HudLayout` only.

## Required step
Re-run **Chrono-Loop > Build MVP Test Scene** (the HUD object is now `GameHud`).

## Next
All six stages of the plan are implemented. Open items: the route concept you asked for (growing from the Citadel outward, extendable map
tiles), proper art and audio, balance passes with real play data, Steam integration, and the mobile version after the PC release.
