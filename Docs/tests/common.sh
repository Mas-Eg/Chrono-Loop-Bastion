# Source tree of the game scripts (override with SRC=/path/to/Assets).
SRC=${SRC:-/home/claude/test_td/Assets}
C=$SRC/ChronoLoop/Scripts
G=$SRC/ChronoLoopBastion/Scripts/Gameplay
# Every game source the suites need, compiled against UnityStub.cs.
GAME="UnityStubSave.cs $C/Rendering/ModelFit.cs $C/Grid/GridSystem.cs $C/Grid/GridCell.cs $C/Grid/CellStyle.cs $C/Core/TileKind.cs \
$C/Road/RoadBuilder.cs $C/World/*.cs $C/Data/*.cs $C/Synergy/*.cs $C/Gameplay/DeckController.cs $C/Gameplay/CardEvents.cs \
$C/Gameplay/ResourceManager.cs $C/Domain/RunEconomy.cs $G/CombatEvents.cs $G/TowerController.cs $G/EnemyController.cs \
$G/EnemyRegistry.cs $G/ProjectileController.cs $G/StatusEffectSet.cs $G/HazardField.cs $G/CitadelHealth.cs $G/EntropyDirector.cs $G/WaveDirector.cs \
$C/Citadel/*.cs $C/Time/LoopRewards.cs $C/Time/TimeLoopManager.cs $C/Time/LoopInheritance.cs $C/Domain/ProgressionModels.cs"

# UI-facing sources: input handling, the HUD and its pure helpers. Compiled with UnityStubInput.cs and UnityStubGui.cs.
UI="UnityStubInput.cs UnityStubGui.cs $C/Core/BuildController.cs $C/Core/UiPointerBlocker.cs $C/Time/RunSessionController.cs \
$G/GameSpeed.cs $C/UI/*.cs $C/Narrative/*.cs"
