using System.Collections.Generic;
using UnityEngine;
using ChronoLoop.Data;
using ChronoLoop.World;

namespace ChronoLoop.Gameplay
{
    /// <summary>
    /// Turns the entropy of the current loop into events on the board. It owns every source of entropy
    /// (roads, cards, waves, leaks) and every effect of it: temporal rifts, cell mutation and echoes of the past.
    /// The loop manager only keeps the number and the state; this class decides what that state does.
    /// </summary>
    public sealed class EntropyDirector : MonoBehaviour
    {
        private const string RiftColorProperty = "_BaseColor";
        private const int MaxLogLines = 5;
        private const int RngStream = 11;
        private static readonly Color RiftColor = new Color(0.75f, 0.25f, 1f);
        private static MaterialPropertyBlock colorBlock;

        private sealed class Rift
        {
            public Vector2Int cell;
            public float expiresAt;
            public GameObject visual;
        }

        [SerializeField] private TimeLoopManager timeLoop;
        [SerializeField] private GridSystem grid;
        [SerializeField] private RoadBuilder roads;
        [SerializeField] private WaveDirector waves;

        private readonly List<Rift> rifts = new List<Rift>();
        private readonly List<string> log = new List<string>();
        private SeededRandom rng;
        private float mutationClock;
        private int lastRoadPathCount;

        public EntropyState State => timeLoop != null ? timeLoop.EntropyState : EntropyState.Stability;
        public EntropyConfigSO Config => timeLoop != null ? timeLoop.EntropyConfig : null;
        public int ActiveRiftCount => rifts.Count;
        public IReadOnlyList<string> Log => log;
        public event System.Action<string> Logged;

        /// <summary>Share of the previous wave that returns as ghost enemies in the current state.</summary>
        public float EchoFraction => Config != null ? Config.EchoFraction(State) : 0f;
        public float EchoHpMultiplier => Config != null ? Config.echoHpMultiplier : 0.6f;

        private void Awake()
        {
            if (timeLoop == null) timeLoop = FindFirstObjectByType<TimeLoopManager>();
            if (grid == null) grid = FindFirstObjectByType<GridSystem>();
            if (roads == null) roads = FindFirstObjectByType<RoadBuilder>();
            if (waves == null) waves = FindFirstObjectByType<WaveDirector>();
            ResetForNewWorld();
        }

        private void OnEnable()
        {
            if (timeLoop != null) timeLoop.EntropyStateChanged += OnStateChanged;
            if (grid != null) grid.WorldGenerated += ResetForNewWorld;
            if (waves != null)
            {
                waves.WaveStarted += OnWaveStarted;
                waves.WaveCleared += OnWaveCleared;
            }
            if (roads != null)
            {
                roads.PathChanged += OnRoadPathChanged;
                roads.RouteGenerated += OnRouteGenerated;
            }
            CardEvents.CardPlayed += OnCardPlayed;
            CombatEvents.EnemyLeaked += OnEnemyLeaked;
            CombatEvents.EnemyKilled += OnEnemyKilled;
        }

        private void OnDisable()
        {
            if (timeLoop != null) timeLoop.EntropyStateChanged -= OnStateChanged;
            if (grid != null) grid.WorldGenerated -= ResetForNewWorld;
            if (waves != null)
            {
                waves.WaveStarted -= OnWaveStarted;
                waves.WaveCleared -= OnWaveCleared;
            }
            if (roads != null)
            {
                roads.PathChanged -= OnRoadPathChanged;
                roads.RouteGenerated -= OnRouteGenerated;
            }
            CardEvents.CardPlayed -= OnCardPlayed;
            CombatEvents.EnemyLeaked -= OnEnemyLeaked;
            CombatEvents.EnemyKilled -= OnEnemyKilled;
            HazardField.ClearLayer(HazardField.RiftLayer);
        }

        /// <summary>Forgets rifts and timers when a new world replaces the board.</summary>
        public void ResetForNewWorld()
        {
            rifts.Clear();
            HazardField.ClearLayer(HazardField.RiftLayer);
            rng = new SeededRandom(grid != null ? grid.WorldSeed : 0, RngStream);
            mutationClock = 0f;
            lastRoadPathCount = roads != null ? roads.Path.Count : 0;
        }

        private bool LoopActive => timeLoop != null && timeLoop.Phase == LoopPhase.Active && Config != null;

        // ---- sources of entropy --------------------------------------------------------------

        private void AddEntropy(int amount)
        {
            if (LoopActive && amount != 0) timeLoop.AddEntropy(amount);
        }

        private void OnRouteGenerated(IReadOnlyList<Vector2Int> path) => lastRoadPathCount = path != null ? path.Count : 0;

        private void OnRoadPathChanged(IReadOnlyList<Vector2Int> path)
        {
            if (!LoopActive || path == null) return;
            int added = Mathf.Max(0, path.Count - lastRoadPathCount);
            lastRoadPathCount = path.Count;
            // Closing the route onto the Citadel is not a new road piece.
            if (roads != null && roads.IsComplete && added > 0) added--;
            AddEntropy(added * Config.roadPieceEntropy);
        }

        private void OnCardPlayed(TileDataSO card, Vector2Int cell)
        {
            if (card != null) AddEntropy(card.entropyCost);
        }

        private void OnEnemyLeaked(EnemyController enemy, int damage) => AddEntropy(Config != null ? Config.leakEntropy : 0);

        private void OnEnemyKilled(EnemyController enemy, int gold)
        {
            if (!LoopActive || enemy == null || !enemy.IsBoss || enemy.IsEcho) return;
            timeLoop.RecordBossDefeated();
            AddEntropy(-Config.bossDefeatedRelief);
            Announce("The boss falls. Time steadies (-" + Config.bossDefeatedRelief + " entropy)");
        }

        private void OnWaveCleared(int wave)
        {
            if (timeLoop != null) timeLoop.RecordWaveCleared(wave);
        }

        private void OnWaveStarted(int wave)
        {
            if (!LoopActive) return;
            AddEntropy(Config.waveStartEntropy);

            int count = Config.RiftsPerWave(State);
            for (int i = 0; i < count; i++) TryOpenRift();
        }

        private void OnStateChanged(EntropyState previous, EntropyState current)
        {
            if (current > previous)
                Announce("Entropy rises: " + EntropyConfigSO.Label(current));
            else
                Announce("Time steadies: " + EntropyConfigSO.Label(current));
            mutationClock = 0f;
        }

        // ---- effects -------------------------------------------------------------------------

        private void Update()
        {
            if (!LoopActive || grid == null) return;

            ExpireRifts();
            PulseRifts();

            float interval = Config.MutationInterval(State);
            bool waveRunning = waves != null && waves.CurrentWave > 0 && !waves.WaitingForRoute;
            if (interval <= 0f || !waveRunning || Time.timeScale <= 0f) return;

            mutationClock += Time.deltaTime;
            if (mutationClock < interval) return;
            mutationClock = 0f;
            MutateRandomCell();
        }

        private void ExpireRifts()
        {
            bool changed = false;
            for (int i = rifts.Count - 1; i >= 0; i--)
            {
                if (Time.time < rifts[i].expiresAt) continue;
                if (rifts[i].visual != null) Destroy(rifts[i].visual);
                rifts.RemoveAt(i);
                changed = true;
            }
            if (changed) PublishRiftHazards();
        }

        private void PulseRifts()
        {
            float pulse = 1f + 0.12f * Mathf.Sin(Time.time * 4f);
            float width = pulse * grid.CellSize * 0.3f;
            for (int i = 0; i < rifts.Count; i++)
            {
                if (rifts[i].visual == null) continue;
                Transform t = rifts[i].visual.transform;
                t.localScale = new Vector3(width, t.localScale.y, width);
                t.localRotation = Quaternion.Euler(0f, Time.time * 90f, 0f);
            }
        }

        /// <summary>Opens a temporal rift on a free cell close to the route. Returns false when there is no room.</summary>
        public bool TryOpenRift()
        {
            if (grid == null || roads == null || Config == null) return false;

            var candidates = new List<GridCell>();
            foreach (GridCell cell in grid.AllCells)
            {
                if (cell.Kind != TileKind.Grass || RiftAt(cell.Coordinates) != null) continue;
                if (DistanceToRoute(cell.Coordinates) > Config.riftMaxDistanceFromRoute) continue;
                candidates.Add(cell);
            }
            if (candidates.Count == 0) return false;

            GridCell chosen = candidates[rng.Range(0, candidates.Count)];
            rifts.Add(new Rift
            {
                cell = chosen.Coordinates,
                expiresAt = Time.time + Config.riftLifetime,
                visual = CreateRiftVisual(chosen)
            });
            PublishRiftHazards();
            Announce("A temporal rift opens at " + chosen.Coordinates.x + "," + chosen.Coordinates.y + " (enemies nearby speed up)");
            return true;
        }

        private Rift RiftAt(Vector2Int cell)
        {
            for (int i = 0; i < rifts.Count; i++)
                if (rifts[i].cell == cell) return rifts[i];
            return null;
        }

        private bool OnRoute(Vector2Int cell)
        {
            if (roads == null) return false;
            foreach (Vector2Int p in roads.Path)
                if (p == cell) return true;
            return false;
        }

        private int DistanceToRoute(Vector2Int cell)
        {
            int best = int.MaxValue;
            foreach (Vector2Int p in roads.Path)
                best = Mathf.Min(best, Mathf.Abs(p.x - cell.x) + Mathf.Abs(p.y - cell.y));
            return best;
        }

        private GameObject CreateRiftVisual(GridCell cell)
        {
            GameObject column = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            column.name = "TemporalRift";
            Collider collider = column.GetComponent<Collider>();
            if (collider != null) Destroy(collider);

            column.transform.SetParent(cell.transform, false);
            float height = grid.CellSize * 1.3f;
            column.transform.localScale = new Vector3(grid.CellSize * 0.3f, height * 0.5f, grid.CellSize * 0.3f);
            column.transform.localPosition = new Vector3(0f, grid.SurfaceHeight + height * 0.5f, 0f);

            ModelMaterialBinder.ApplyForced(column, "Grass");
            if (colorBlock == null) colorBlock = new MaterialPropertyBlock();
            Renderer renderer = column.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.GetPropertyBlock(colorBlock);
                colorBlock.SetColor(RiftColorProperty, RiftColor);
                colorBlock.SetColor("_Color", RiftColor);
                renderer.SetPropertyBlock(colorBlock);
            }
            return column;
        }

        private void PublishRiftHazards()
        {
            var map = new Dictionary<Vector2Int, Hazard>();
            foreach (Rift rift in rifts)
            {
                int radius = Config.riftRadius;
                for (int dx = -radius; dx <= radius; dx++)
                for (int dy = -radius; dy <= radius; dy++)
                {
                    if (Mathf.Abs(dx) + Mathf.Abs(dy) > radius) continue;
                    var p = new Vector2Int(rift.cell.x + dx, rift.cell.y + dy);
                    if (!grid.InBounds(p)) continue;
                    map.TryGetValue(p, out Hazard hazard);
                    hazard.haste = Mathf.Max(hazard.haste, Config.riftHaste);
                    map[p] = hazard;
                }
            }
            HazardField.PublishLayer(grid, HazardField.RiftLayer, map);
        }

        /// <summary>Changes the terrain of one random cell. Roads, towers, structures and the generated route are never touched.</summary>
        public bool MutateRandomCell()
        {
            if (grid == null || grid.Layout == null) return false;

            var candidates = new List<GridCell>();
            foreach (GridCell cell in grid.AllCells)
            {
                if (!IsMutable(cell.Kind) || grid.Layout.reserved.Contains(cell.Coordinates)) continue;
                if (OnRoute(cell.Coordinates)) continue;
                // Terrain mutates twice as often as bare grass, so the board visibly churns.
                candidates.Add(cell);
                if (cell.Kind != TileKind.Grass) candidates.Add(cell);
            }
            if (candidates.Count == 0) return false;

            GridCell chosen = candidates[rng.Range(0, candidates.Count)];
            TileKind from = chosen.Kind;
            TileKind to = PickMutation(chosen);
            Vector2Int position = chosen.Coordinates;

            if (from != TileKind.Grass && !grid.Remove(position)) return false;
            if (to != TileKind.Grass && !grid.TryPlace(position, to))
                return false;

            Announce("Cell " + position.x + "," + position.y + " mutates: " + from + " -> " + to);
            return true;
        }

        private static bool IsMutable(TileKind kind) =>
            kind == TileKind.Grass || kind == TileKind.Forest || kind == TileKind.Rock || kind == TileKind.Mountain ||
            kind == TileKind.Swamp || kind == TileKind.Crystal || kind == TileKind.Ruins;

        private static readonly TileKind[] MutationTargets =
        {
            TileKind.Forest, TileKind.Rock, TileKind.Mountain, TileKind.Swamp, TileKind.Crystal, TileKind.Ruins, TileKind.Grass
        };

        private TileKind PickMutation(GridCell cell)
        {
            // Bare land grows the terrain of its biome; existing terrain becomes anything else.
            if (cell.Kind == TileKind.Grass)
            {
                switch (cell.Biome)
                {
                    case BiomeType.Woodland: return TileKind.Forest;
                    case BiomeType.Highland: return TileKind.Mountain;
                    case BiomeType.Marsh: return TileKind.Swamp;
                    case BiomeType.CrystalField: return TileKind.Crystal;
                    case BiomeType.Ruins: return TileKind.Ruins;
                    default: return TileKind.Rock;
                }
            }

            TileKind pick;
            do { pick = MutationTargets[rng.Range(0, MutationTargets.Length)]; } while (pick == cell.Kind);
            return pick;
        }

        // ---- log -----------------------------------------------------------------------------

        public void Announce(string message)
        {
            log.Add(message);
            while (log.Count > MaxLogLines) log.RemoveAt(0);
            Logged?.Invoke(message);
        }
    }
}
