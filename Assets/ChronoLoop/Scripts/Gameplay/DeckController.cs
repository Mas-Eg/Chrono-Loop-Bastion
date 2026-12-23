using System.Collections.Generic;
using UnityEngine;
using ChronoLoop.Data;
using ChronoLoop.World;

namespace ChronoLoop.Gameplay
{
    public enum CardPlayResult
    {
        Ok,
        NoCard,
        NotEnoughMana,
        BlockedCell,
        RouteComplete,
        NotRouteEnd
    }

    /// <summary>
    /// Draw pile, hand and discard pile of terrain cards. Placement rules live here (single source of truth)
    /// so the build controller, the hover highlight and the valid-target markers all agree.
    /// </summary>
    public sealed class DeckController : MonoBehaviour
    {
        private const int ShuffleStream = 7;

        [SerializeField] private List<TileDataSO> startingDeck = new List<TileDataSO>();
        [SerializeField, Min(1)] private int handLimit = 5;
        [SerializeField, Min(0.1f)] private float drawEvery = 2.5f;
        private readonly List<TileDataSO> drawPile = new List<TileDataSO>();
        private readonly List<TileDataSO> discardPile = new List<TileDataSO>();
        private readonly List<TileDataSO> hand = new List<TileDataSO>();
        private SeededRandom rng;
        private float drawClock;
        private bool started;

        public IReadOnlyList<TileDataSO> Hand => hand;
        public int DrawPileCount => drawPile.Count;
        public int DiscardCount => discardPile.Count;
        public int HandLimit => handLimit;
        /// <summary>Seconds between draws after the Cartographer's Hall discount.</summary>
        public float DrawInterval => Mathf.Max(0.5f, drawEvery - CitadelBonuses.Get(CitadelEffectType.DrawIntervalReduction));
        public float SecondsToNextDraw => hand.Count >= handLimit ? 0f : Mathf.Max(0f, DrawInterval - drawClock);
        public event System.Action HandChanged;

        private void Start()
        {
            GridSystem grid = FindFirstObjectByType<GridSystem>();
            ResetDeck(grid != null ? grid.WorldSeed : 0);
            started = true;
        }

        /// <summary>Rebuilds the deck for a new loop. The shuffle order depends only on the seed.</summary>
        public void ResetDeck(int seed)
        {
            rng = new SeededRandom(seed, ShuffleStream);
            drawPile.Clear();
            discardPile.Clear();
            hand.Clear();
            drawClock = 0f;

            int missing = 0;
            int cartographer = CitadelBonuses.CartographerLevel;
            foreach (TileDataSO card in startingDeck)
            {
                if (card == null) { missing++; continue; }
                // Stronger cards join the deck as the Cartographer's Hall grows.
                if (card.requiredCartographerLevel > cartographer) continue;
                drawPile.Add(card);
            }
            if (missing > 0)
                Debug.LogError("DeckController: " + missing + " starting-deck card reference(s) are missing. " +
                               "Run Chrono-Loop > Build MVP Test Scene to regenerate the data assets.", this);

            Shuffle(drawPile);
            while (hand.Count < handLimit && Draw()) { }
            started = true;
            HandChanged?.Invoke();
        }

        private void Update()
        {
            if (!started || hand.Count >= handLimit || Time.timeScale <= 0f) return;
            drawClock += Time.deltaTime;
            if (drawClock < DrawInterval) return;
            drawClock = 0f;
            Draw();
        }

        /// <summary>Whether the card may be placed on the cell. Mana is checked separately.</summary>
        public CardPlayResult CheckTarget(TileDataSO card, Vector2Int target, GridSystem grid, RoadBuilder roads)
        {
            if (card == null || grid == null) return CardPlayResult.NoCard;

            if (card.type == TileType.Road)
            {
                if (roads == null) return CardPlayResult.NotRouteEnd;
                if (roads.IsComplete) return CardPlayResult.RouteComplete;
                return roads.CanBuildRoadAt(target) ? CardPlayResult.Ok : CardPlayResult.NotRouteEnd;
            }

            return grid.CanPlaceTerrain(target) ? CardPlayResult.Ok : CardPlayResult.BlockedCell;
        }

        public static bool TryGetKind(TileType type, out TileKind kind)
        {
            switch (type)
            {
                case TileType.Forest: kind = TileKind.Forest; return true;
                case TileType.Mountain: kind = TileKind.Mountain; return true;
                case TileType.Swamp: kind = TileKind.Swamp; return true;
                case TileType.Crystal: kind = TileKind.Crystal; return true;
                case TileType.Ruins: kind = TileKind.Ruins; return true;
                case TileType.Anomaly: kind = TileKind.Anomaly; return true;
                case TileType.Structure: kind = TileKind.Structure; return true;
                default: kind = TileKind.Grass; return false;
            }
        }

        public CardPlayResult TryPlay(int index, Vector2Int target, GridSystem grid, RoadBuilder roads, ResourceManager resources)
        {
            if (index < 0 || index >= hand.Count || grid == null || resources == null) return CardPlayResult.NoCard;
            TileDataSO card = hand[index];

            CardPlayResult targetCheck = CheckTarget(card, target, grid, roads);
            if (targetCheck != CardPlayResult.Ok) return targetCheck;
            if (!resources.CanPlay(card)) return CardPlayResult.NotEnoughMana;

            bool placed;
            if (card.type == TileType.Road)
            {
                placed = roads.TryExtend(target, card.visualPrefab);
            }
            else
            {
                placed = TryGetKind(card.type, out TileKind kind) && grid.TryPlaceCard(target, kind, card);
            }

            if (!placed) return CardPlayResult.BlockedCell;
            if (!resources.TrySpendMana(card.manaCost)) return CardPlayResult.NotEnoughMana;

            hand.RemoveAt(index);
            discardPile.Add(card);
            HandChanged?.Invoke();
            CardEvents.RaiseCardPlayed(card, target);
            return CardPlayResult.Ok;
        }

        /// <summary>Discards a card from the hand for a small mana refund. A new card arrives with the normal draw timer.</summary>
        public bool Burn(int index, ResourceManager resources)
        {
            if (resources == null || index < 0 || index >= hand.Count) return false;
            TileDataSO card = hand[index];
            hand.RemoveAt(index);
            discardPile.Add(card);
            resources.BurnCard();
            HandChanged?.Invoke();
            CardEvents.RaiseCardBurned(card);
            return true;
        }

        private bool Draw()
        {
            if (drawPile.Count == 0 && discardPile.Count > 0)
            {
                drawPile.AddRange(discardPile);
                discardPile.Clear();
                Shuffle(drawPile);
            }
            if (drawPile.Count == 0) return false;
            hand.Add(drawPile[0]);
            drawPile.RemoveAt(0);
            HandChanged?.Invoke();
            return true;
        }

        private void Shuffle(List<TileDataSO> cards)
        {
            if (rng == null) rng = new SeededRandom(0, ShuffleStream);
            for (int i = cards.Count - 1; i > 0; i--)
            {
                int j = rng.Range(0, i + 1);
                TileDataSO swap = cards[i];
                cards[i] = cards[j];
                cards[j] = swap;
            }
        }
    }
}
