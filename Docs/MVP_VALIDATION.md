# MVP validation checklist

Run this checklist in Unity Editor after the package import and scene generation.

## Project and scene
- [ ] Unity opens the repository root without Package Manager resolution errors.
- [ ] GLB models are imported and visible in the Project window.
- [ ] **Chrono-Loop → Build MVP Test Scene** creates `Assets/ChronoLoop/Scenes/ChronoLoop_MVP.unity`.
- [ ] Pressing Play creates the 12×8 board and shows the MVP HUD.

## Grid and road
- [ ] The grid contains 96 cells.
- [ ] The spawn is at the left edge and the Citadel at the right edge.
- [ ] Road mode accepts only an orthogonally adjacent next cell.
- [ ] A repeated cell, diagonal step, occupied terrain cell or disconnected placement is rejected.
- [ ] The wave director waits until the road reaches the Citadel.
- [ ] Terrain and tower placement cannot overwrite a road cell or either endpoint.

## Cards and economy
- [ ] The initial hand contains up to five cards.
- [ ] A card is drawn after the configured interval when hand space exists.
- [ ] Road cards use RoadBuilder; terrain cards use GridSystem.
- [ ] An invalid placement does not spend mana or discard the card.
- [ ] A successful card placement spends mana and moves the card to discard.
- [ ] Tower placement spends the configured gold cost; invalid placement refunds it.

## Combat and loop
- [ ] The sample enemy follows every point of the completed road.
- [ ] Towers select enemies in the XZ plane and respect their range.
- [ ] Citadel HP decreases when an enemy reaches the end.
- [ ] Losing the Citadel ends the run once; clearing the wave ends it once.
- [ ] Road construction increases run entropy.
- [ ] Pressing R after a completed/failed run resets grid, road, Citadel HP, deck and run resources.
- [ ] The next loop increments the persistent loop counter while preserving lore and Citadel shards.
- [ ] The Eliana memory event becomes eligible at loop two.
- [ ] Pressing Space pauses and resumes the game.
- [ ] Day/night lighting transitions over the configured phase duration.

## Persistence
- [ ] Close and reopen Play Mode; loop count, lore, Citadel shards and campaign flags remain.
- [ ] The save file is created under `Application.persistentDataPath`.
- [ ] A missing or malformed save falls back to a new save without crashing.

Record Unity version, Console errors and any failed checklist items before considering the branch ready to merge.
