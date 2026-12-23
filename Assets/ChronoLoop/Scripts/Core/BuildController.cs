using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ChronoLoop.Data;
using ChronoLoop.Gameplay;

namespace ChronoLoop
{
    /// <summary>
    /// Player build input. By default a click plays the selected hand card; Tower mode (T) spends gold on towers.
    /// Free build tools (F1) exist only for debugging and bypass the card economy.
    /// Keys: 1-5 select card, X burn card, T tower mode, Tab next tower type, Backspace take back a road piece.
    /// </summary>
    public sealed class BuildController : MonoBehaviour
    {
        [SerializeField] private GridSystem grid;
        [SerializeField] private RoadBuilder roadBuilder;
        [SerializeField] private SynergySystem synergy;
        [SerializeField] private DeckController deck;
        [SerializeField] private ResourceManager resources;
        [SerializeField] private BuildMode mode = BuildMode.Cards;
        [SerializeField, Range(0, 4)] private int selectedCardIndex;
        [SerializeField] private List<TowerDataSO> towerOptions = new List<TowerDataSO>();
        private int towerIndex;
        private bool debugTools;

        /// <summary>Short result of the last build action ("Built Mage Tower", "Not enough mana"...).</summary>
        public event System.Action<string> Feedback;
        private void Report(string message) => Feedback?.Invoke(message);

        public BuildMode Mode => mode;
        public bool CardMode => mode == BuildMode.Cards;
        public bool DebugTools => debugTools;
        public int SelectedCardIndex => selectedCardIndex;
        public IReadOnlyList<TowerDataSO> TowerOptions => towerOptions;
        public int SelectedTowerIndex => towerIndex;

        public TileDataSO SelectedCard =>
            deck != null && selectedCardIndex >= 0 && selectedCardIndex < deck.Hand.Count ? deck.Hand[selectedCardIndex] : null;

        /// <summary>Tower type that Tower mode builds; falls back to the grid's default tower.</summary>
        public TowerDataSO SelectedTower
        {
            get
            {
                if (towerOptions != null && towerOptions.Count > 0)
                    return towerOptions[Mathf.Clamp(towerIndex, 0, towerOptions.Count - 1)];
                return grid != null ? grid.TowerDefinition : null;
            }
        }

        public void ConfigureTowers(IEnumerable<TowerDataSO> options)
        {
            towerOptions = new List<TowerDataSO>();
            if (options != null)
                foreach (TowerDataSO option in options)
                    if (option != null) towerOptions.Add(option);
            towerIndex = 0;
        }

        public void CycleTower()
        {
            if (towerOptions == null || towerOptions.Count == 0) return;
            towerIndex = (towerIndex + 1) % towerOptions.Count;
        }

        public void SelectTower(int index)
        {
            if (towerOptions == null || index < 0 || index >= towerOptions.Count) return;
            towerIndex = index;
            mode = BuildMode.Tower;
        }

        public void Initialize(GridSystem targetGrid, RoadBuilder targetRoadBuilder, SynergySystem targetSynergy)
        {
            UnsubscribeFromGrid();
            grid = targetGrid;
            roadBuilder = targetRoadBuilder;
            synergy = targetSynergy;
            SubscribeToGrid();
        }

        public void ConfigureCards(DeckController targetDeck, ResourceManager targetResources)
        {
            deck = targetDeck;
            resources = targetResources;
        }

        private void OnEnable() => SubscribeToGrid();
        private void OnDisable() => UnsubscribeFromGrid();

        private void SubscribeToGrid()
        {
            UnsubscribeFromGrid();
            if (grid != null) grid.CellClicked += OnCellClicked;
        }

        private void UnsubscribeFromGrid()
        {
            if (grid != null) grid.CellClicked -= OnCellClicked;
        }

        // ---- selection (also used by the HUD) ------------------------------------------------

        public void SelectCard(int index)
        {
            selectedCardIndex = Mathf.Clamp(index, 0, 4);
            mode = BuildMode.Cards;
        }

        public void SetTowerMode(bool on) => mode = on ? BuildMode.Tower : BuildMode.Cards;

        public void BurnSelectedCard()
        {
            if (deck == null || resources == null) return;
            TileDataSO card = SelectedCard;
            if (card == null) { Report("No card selected"); return; }
            deck.Burn(selectedCardIndex, resources);
            Report("Discarded " + card.displayName + " (+1 mana). A new card arrives soon");
        }

        public void UndoRoad()
        {
            if (roadBuilder == null) return;
            Report(roadBuilder.TryUndo() ? "Road piece taken back" : "Only roads you built can be taken back");
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.f1Key.wasPressedThisFrame)
            {
                debugTools = !debugTools;
                if (!debugTools && IsDebugMode(mode)) mode = BuildMode.Cards;
                Report(debugTools ? "Debug tools ON: F2 road, F3 forest, F4 rock, F5 erase, F6 auto-route" : "Debug tools OFF");
            }

            if (debugTools)
            {
                if (keyboard.f2Key.wasPressedThisFrame) mode = BuildMode.Road;
                else if (keyboard.f3Key.wasPressedThisFrame) mode = BuildMode.Forest;
                else if (keyboard.f4Key.wasPressedThisFrame) mode = BuildMode.Rock;
                else if (keyboard.f5Key.wasPressedThisFrame) mode = BuildMode.Erase;
                else if (keyboard.f6Key.wasPressedThisFrame && roadBuilder != null)
                    Report(roadBuilder.AutoComplete() ? "Route completed" : "No free path to the Citadel");
            }

            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) SelectCard(0);
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) SelectCard(1);
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) SelectCard(2);
            else if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) SelectCard(3);
            else if (keyboard.digit5Key.wasPressedThisFrame || keyboard.numpad5Key.wasPressedThisFrame) SelectCard(4);

            if (keyboard.tKey.wasPressedThisFrame) SetTowerMode(mode != BuildMode.Tower);
            if (keyboard.tabKey.wasPressedThisFrame)
            {
                mode = BuildMode.Tower;
                CycleTower();
            }
            if (keyboard.xKey.wasPressedThisFrame) BurnSelectedCard();
            if (keyboard.backspaceKey.wasPressedThisFrame) UndoRoad();
        }

        private static bool IsDebugMode(BuildMode value) =>
            value == BuildMode.Road || value == BuildMode.Forest || value == BuildMode.Rock || value == BuildMode.Erase;

        // ---- rules shared with the highlight --------------------------------------------------

        /// <summary>True when the current selection could go on this cell if it were affordable.</summary>
        public bool IsValidTarget(GridCell cell)
        {
            if (cell == null || grid == null) return false;

            switch (mode)
            {
                case BuildMode.Cards:
                    TileDataSO card = SelectedCard;
                    return card != null && deck != null &&
                           deck.CheckTarget(card, cell.Coordinates, grid, roadBuilder) == CardPlayResult.Ok;
                case BuildMode.Road:
                    return roadBuilder != null && roadBuilder.CanBuildRoadAt(cell.Coordinates);
                case BuildMode.Forest:
                case BuildMode.Rock:
                    return cell.Kind == TileKind.Grass;
                case BuildMode.Tower:
                    if (cell.Kind == TileKind.Tower)
                    {
                        TowerController tower = cell.Content != null ? cell.Content.GetComponent<TowerController>() : null;
                        return tower != null && tower.CanUpgrade;
                    }
                    return cell.Kind == TileKind.Grass && SelectedTower != null;
                case BuildMode.Erase:
                    return cell.Kind != TileKind.Grass && cell.Kind != TileKind.Road &&
                           cell.Kind != TileKind.Spawn && cell.Kind != TileKind.Citadel;
            }
            return false;
        }

        /// <summary>Whether the selection can be applied to this cell right now, including its cost.</summary>
        public PlacementState Evaluate(GridCell cell)
        {
            if (cell == null || grid == null) return PlacementState.None;
            if (!IsValidTarget(cell)) return PlacementState.Invalid;

            switch (mode)
            {
                case BuildMode.Cards:
                    return resources != null && resources.CanPlay(SelectedCard) ? PlacementState.Valid : PlacementState.Invalid;
                case BuildMode.Tower:
                    if (resources == null || resources.Wallet == null) return PlacementState.Valid;
                    if (cell.Kind == TileKind.Tower)
                    {
                        TowerController tower = cell.Content.GetComponent<TowerController>();
                        return resources.Wallet.Gold >= tower.UpgradeCost ? PlacementState.Valid : PlacementState.Invalid;
                    }
                    return resources.Wallet.Gold >= SelectedTower.buildCost ? PlacementState.Valid : PlacementState.Invalid;
                default:
                    return PlacementState.Valid;
            }
        }

        // ---- clicks ---------------------------------------------------------------------------

        private void OnCellClicked(GridCell cell)
        {
            if (cell == null || grid == null) return;
            Vector2Int position = cell.Coordinates;

            switch (mode)
            {
                case BuildMode.Cards: PlaySelectedCard(position); break;
                case BuildMode.Tower: HandleTowerClick(cell); break;
                case BuildMode.Road:
                    Report(roadBuilder != null && roadBuilder.TryExtend(position) ? "Road extended" : "A road must continue from the end of the route");
                    break;
                case BuildMode.Forest:
                    Report(grid.TryPlace(position, TileKind.Forest) ? "Forest placed" : "Cell is occupied");
                    break;
                case BuildMode.Rock:
                    Report(grid.TryPlace(position, TileKind.Rock) ? "Rock placed" : "Cell is occupied");
                    break;
                case BuildMode.Erase:
                    Report(grid.Remove(position) ? "Removed" : "Nothing to remove here");
                    break;
            }
        }

        private void PlaySelectedCard(Vector2Int position)
        {
            if (deck == null || resources == null) { Report("Cards are unavailable"); return; }
            TileDataSO card = SelectedCard;
            if (card == null) { Report("No card in this slot"); return; }

            CardPlayResult result = deck.TryPlay(selectedCardIndex, position, grid, roadBuilder, resources);
            switch (result)
            {
                case CardPlayResult.Ok: Report("Played " + card.displayName); break;
                case CardPlayResult.NotEnoughMana: Report("Not enough mana (" + card.manaCost + " needed)"); break;
                case CardPlayResult.RouteComplete: Report("The route is complete: Road cards have no use now. Press X to discard it"); break;
                case CardPlayResult.NotRouteEnd: Report("A road must continue from the end of the route (green marks)"); break;
                case CardPlayResult.BlockedCell: Report("Terrain cards need an empty grass cell"); break;
                default: Report("Cannot play this card"); break;
            }
        }

        private void HandleTowerClick(GridCell cell)
        {
            if (cell.Kind == TileKind.Tower)
            {
                TowerController existing = cell.Content != null ? cell.Content.GetComponent<TowerController>() : null;
                if (existing == null) return;
                if (!existing.CanUpgrade) { Report("Tower is at its maximum level"); return; }
                Report(existing.Upgrade(resources)
                    ? "Upgraded to level " + existing.Level
                    : "Not enough gold (" + existing.UpgradeCost + " needed)");
                return;
            }

            TowerDataSO tower = SelectedTower;
            if (tower == null)
            {
                Report("No tower type is configured. Rebuild the scene via Chrono-Loop > Build MVP Test Scene");
                return;
            }
            if (cell.Kind != TileKind.Grass) { Report("Towers need an empty grass cell"); return; }

            bool hasWallet = resources != null && resources.Wallet != null;
            if (hasWallet && !resources.Wallet.SpendGold(tower.buildCost))
            {
                Report("Not enough gold (" + tower.buildCost + " needed)");
                return;
            }
            if (grid.TryPlaceTower(cell.Coordinates, tower)) Report("Built " + tower.displayName);
            else
            {
                if (hasWallet) resources.Wallet.AddGold(tower.buildCost);
                Report("Cannot build here");
            }
        }
    }
}
