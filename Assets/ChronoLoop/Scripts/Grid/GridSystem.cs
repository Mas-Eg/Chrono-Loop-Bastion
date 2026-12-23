using System;
using System.Collections.Generic;
using UnityEngine;
using ChronoLoop.Data;
using ChronoLoop.Gameplay;
using ChronoLoop.World;

namespace ChronoLoop
{
    public sealed class GridSystem : MonoBehaviour
    {
        [Header("Grid")]
        [SerializeField, Min(2)] private int width = 12;
        [SerializeField, Min(2)] private int height = 8;
        [SerializeField, Min(0.5f)] private float cellSize = 1f;
        [SerializeField] private Vector3 origin = Vector3.zero;

        [Header("Models")]
        [SerializeField] private GameObject grassModel;
        [SerializeField] private GameObject dirtModel;
        [SerializeField] private GameObject roadModel;
        [SerializeField] private GameObject treeModel;
        [SerializeField] private GameObject rockModel;
        [SerializeField] private GameObject towerModel;
        [SerializeField] private GameObject citadelModel;
        [SerializeField] private TowerDataSO towerDefinition;

        [Header("Endpoints")]
        [SerializeField] private Vector2Int spawnCell = new Vector2Int(0, 3);
        [SerializeField] private Vector2Int citadelCell = new Vector2Int(10, 4);

        [Header("World generation")]
        [SerializeField] private int baseSeed = 20260101;
        [Tooltip("When on, every time loop rebuilds the same world. When off, each loop derives a new seed.")]
        [SerializeField] private bool lockSeedAcrossLoops;

        private GridCell[,] cells;
        private bool suppressCellEvents;

        public int Width => width;
        public int Height => height;
        public float CellSize => cellSize;
        /// <summary>Height of the ground surface above the board plane for the current cell size.</summary>
        public float SurfaceHeight => ModelFit.SurfaceHeight(cellSize);
        public int BaseSeed => baseSeed;
        /// <summary>Seed of the world that is currently on the board.</summary>
        public int WorldSeed { get; private set; }
        public WorldLayout Layout { get; private set; }
        public Vector2Int SpawnCell => spawnCell;
        public Vector2Int CitadelCell => citadelCell;
        public TowerDataSO TowerDefinition => towerDefinition;
        public int TowerBuildCost => towerDefinition != null ? Mathf.Max(0, towerDefinition.buildCost) : 0;
        public event Action<GridCell> CellChanged;
        public event Action<GridCell> CellClicked;
        /// <summary>Raised once after a board has been generated and decorated.</summary>
        public event Action WorldGenerated;

        public IEnumerable<GridCell> AllCells
        {
            get
            {
                if (cells == null)
                    yield break;

                for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    yield return cells[x, y];
            }
        }

        private void Awake()
        {
            if (cells == null) Generate(baseSeed);
        }

        public void Configure(int w, int h, float size, GameObject grass, GameObject dirt,
            GameObject road, GameObject tree, GameObject rock, GameObject tower, GameObject citadel)
        {
            width = Mathf.Max(2, w);
            height = Mathf.Max(2, h);
            cellSize = Mathf.Max(0.5f, size);

            grassModel = grass;
            dirtModel = dirt;
            roadModel = road;
            treeModel = tree;
            rockModel = rock;
            towerModel = tower;
            citadelModel = citadel;

            spawnCell = new Vector2Int(0, height / 2);
            // Keep one full cell of visual margin beyond the Citadel footprint.
            citadelCell = new Vector2Int(Mathf.Max(1, width - 2), height / 2);
        }

        public void ConfigureTowerDefinition(TowerDataSO definition) => towerDefinition = definition;

        /// <summary>Rebuilds the current world from its own seed.</summary>
        public void ResetBoard() => Generate(WorldSeed);

        private void BuildGrid()
        {
            if (width < 2 || height < 2 || cellSize <= 0f)
            {
                Debug.LogError("GridSystem: width/height must be >= 2 and cellSize must be positive.", this);
                return;
            }

            if (!InBounds(spawnCell) || !InBounds(citadelCell) || spawnCell == citadelCell)
            {
                Debug.LogError("GridSystem: Spawn and Citadel cells must be distinct coordinates inside the grid.", this);
                return;
            }

            ModelFit.Calibrate(grassModel);
            ClearChildren();
            cells = new GridCell[width, height];

            for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                Vector2Int coordinates = new Vector2Int(x, y);
                var cellObject = new GameObject($"Cell_{x}_{y}");
                cellObject.transform.SetParent(transform, false);
                cellObject.transform.localPosition = origin + new Vector3(x * cellSize, 0f, y * cellSize);

                GridCell cell = cellObject.AddComponent<GridCell>();
                cell.Initialize(this, coordinates, grassModel, TileKind.Grass);
                cells[x, y] = cell;
            }

            GridCell spawn = GetCell(spawnCell);
            spawn.SetGroundVisual(dirtModel);
            spawn.SetKind(TileKind.Spawn);

            GridCell citadel = GetCell(citadelCell);
            citadel.SetGroundVisual(dirtModel);
            citadel.SetKind(TileKind.Citadel);

            if (citadelModel != null)
            {
                GameObject citadelInstance = Instantiate(citadelModel, citadel.transform);
                citadelInstance.name = "CitadelVisual";
                ModelFit.Apply(citadelInstance.transform, cellSize);
                citadelInstance.transform.localPosition = new Vector3(0f, SurfaceHeight, 0f);
                ModelMaterialBinder.Apply(citadelInstance, "Citadel");
            }
        }

        // ---- world generation ---------------------------------------------------------------

        /// <summary>Builds a fresh board from a seed: terrain, biomes, decoration and the route to follow.</summary>
        public void Generate(int seed)
        {
            WorldSeed = seed;
            BuildGrid();
            if (cells == null) return;

            Layout = WorldGenerator.Generate(seed, width, height, spawnCell, citadelCell);
            ApplyLayout(Layout);
            WorldGenerated?.Invoke();
        }

        /// <summary>New board for a time loop. The seed is derived from the base seed unless it is locked.</summary>
        public void Regenerate(int loopNumber) =>
            Generate(lockSeedAcrossLoops ? baseSeed : SeededRandom.Mix(baseSeed, loopNumber));

        public void ConfigureSeed(int seed, bool lockAcrossLoops)
        {
            baseSeed = seed;
            lockSeedAcrossLoops = lockAcrossLoops;
        }

        private void ApplyLayout(WorldLayout layout)
        {
            suppressCellEvents = true;
            for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
            {
                var position = new Vector2Int(x, y);
                CellPlan plan = layout.Plan(position);
                GridCell cell = GetCell(position);
                if (cell == null) continue;

                bool plainGround = cell.Kind == TileKind.Grass;
                cell.SetBiome(plan.biome, plainGround ? BiomeGroundColor(plan.biome) * plan.tone : Color.clear);
                if (plainGround && plan.feature != FeatureType.None) PlaceFeature(position, plan);
            }
            suppressCellEvents = false;
        }

        private static Color BiomeGroundColor(BiomeType biome)
        {
            Color color;
            switch (biome)
            {
                case BiomeType.Woodland:     color = new Color(0.17f, 0.40f, 0.18f); break;
                case BiomeType.Highland:     color = new Color(0.38f, 0.45f, 0.33f); break;
                case BiomeType.Marsh:        color = new Color(0.26f, 0.33f, 0.19f); break;
                case BiomeType.CrystalField: color = new Color(0.22f, 0.46f, 0.42f); break;
                case BiomeType.Ruins:        color = new Color(0.42f, 0.42f, 0.30f); break;
                default:                     color = new Color(0.27f, 0.50f, 0.21f); break;
            }
            color.a = 1f;
            return color;
        }

        private void PlaceFeature(Vector2Int position, CellPlan plan)
        {
            TileKind kind;
            switch (plan.feature)
            {
                case FeatureType.Tree: kind = TileKind.Forest; break;
                case FeatureType.Rock: kind = TileKind.Rock; break;
                case FeatureType.Mountain: kind = TileKind.Mountain; break;
                case FeatureType.Crystal: kind = TileKind.Crystal; break;
                case FeatureType.Ruins: kind = TileKind.Ruins; break;
                default: return;
            }

            CellStyle style = DefaultStyle(kind);
            style.scale *= plan.scale;
            style.yaw = plan.yaw;
            PlaceInternal(position, kind, null, null, style);
        }

        /// <summary>Look of an object kind when the caller does not supply one (cards, build modes).</summary>
        public static CellStyle DefaultStyle(TileKind kind)
        {
            CellStyle style = CellStyle.Default;
            switch (kind)
            {
                case TileKind.Mountain: style.tint = new Color(0.52f, 0.54f, 0.58f); style.scale = 1.35f; break;
                case TileKind.Crystal:  style.tint = new Color(0.45f, 0.92f, 1.00f); style.scale = 0.85f; break;
                case TileKind.Ruins:    style.tint = new Color(0.62f, 0.55f, 0.42f); style.scale = 0.80f; break;
                case TileKind.Anomaly:  style.tint = new Color(0.80f, 0.30f, 1.00f); style.scale = 0.70f; break;
                case TileKind.Structure: style.tint = new Color(1.00f, 0.84f, 0.30f); style.scale = 0.75f; break;
                case TileKind.Swamp:    style.tint = new Color(0.20f, 0.27f, 0.16f); break;
            }
            return style;
        }

        private void ClearChildren()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                GameObject child = transform.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }

            cells = null;
        }

        public bool InBounds(Vector2Int position)
        {
            return position.x >= 0 && position.y >= 0 &&
                   position.x < width && position.y < height;
        }

        public GridCell GetCell(Vector2Int position)
        {
            return InBounds(position) && cells != null ? cells[position.x, position.y] : null;
        }

        public Vector3 CellToWorld(Vector2Int position)
        {
            // Y is the top of the ground tile, so units walking the route stand on it.
            Vector3 localPosition = origin + new Vector3(position.x * cellSize, SurfaceHeight, position.y * cellSize);
            return transform.TransformPoint(localPosition);
        }

        public Vector2Int WorldToCell(Vector3 worldPosition)
        {
            Vector3 localPosition = transform.InverseTransformPoint(worldPosition) - origin;
            return new Vector2Int(
                Mathf.RoundToInt(localPosition.x / cellSize),
                Mathf.RoundToInt(localPosition.z / cellSize));
        }

        public List<GridCell> GetOrthogonalNeighbors(Vector2Int position)
        {
            var result = new List<GridCell>(4);
            Vector2Int[] offsets =
            {
                Vector2Int.up,
                Vector2Int.down,
                Vector2Int.left,
                Vector2Int.right
            };

            foreach (Vector2Int offset in offsets)
            {
                GridCell neighbor = GetCell(position + offset);
                if (neighbor != null)
                    result.Add(neighbor);
            }

            return result;
        }

        public GameObject GetVisual(TileKind kind)
        {
            switch (kind)
            {
                case TileKind.Road: return roadModel;
                case TileKind.Forest: return treeModel;
                case TileKind.Rock:
                case TileKind.Mountain:
                case TileKind.Crystal:
                case TileKind.Ruins:
                case TileKind.Anomaly:
                case TileKind.Structure: return rockModel;
                case TileKind.Swamp: return dirtModel;
                case TileKind.Tower: return towerModel;
                default: return grassModel;
            }
        }

        public bool TryPlace(Vector2Int position, TileKind kind) =>
            TryPlace(position, kind, null);

        public bool TryPlace(Vector2Int position, TileKind kind, GameObject visualOverride) =>
            PlaceInternal(position, kind, visualOverride, null, DefaultStyle(kind));

        /// <summary>Places terrain created by a card; the card is remembered on the cell for its effect parameters.</summary>
        public bool TryPlaceCard(Vector2Int position, TileKind kind, TileDataSO card)
        {
            return PlaceInternal(position, kind, card != null ? card.visualPrefab : null, null, DefaultStyle(kind), card);
        }

        /// <summary>Whether a card of this kind could be placed on the cell (ignores mana).</summary>
        public bool CanPlaceTerrain(Vector2Int position)
        {
            GridCell cell = GetCell(position);
            return cell != null && cell.Kind == TileKind.Grass && position != spawnCell && position != citadelCell;
        }

        /// <summary>Clears a road cell back to grass (used when a road piece is taken back).</summary>
        public bool RemoveRoad(Vector2Int position)
        {
            GridCell cell = GetCell(position);
            if (cell == null || cell.Kind != TileKind.Road) return false;
            cell.ClearToGrass(grassModel);
            CellChanged?.Invoke(cell);
            return true;
        }

        /// <summary>Places a tower of a specific type; the plain Tower kind uses the default definition.</summary>
        public bool TryPlaceTower(Vector2Int position, TowerDataSO definition) =>
            definition != null && PlaceInternal(position, TileKind.Tower, null, definition, CellStyle.Default);

        private bool PlaceInternal(Vector2Int position, TileKind kind, GameObject visualOverride,
            TowerDataSO towerOverride, CellStyle style, TileDataSO source = null)
        {
            GridCell cell = GetCell(position);
            if (cell == null || position == spawnCell || position == citadelCell) return false;
            if (kind == TileKind.Grass || kind == TileKind.Spawn || kind == TileKind.Citadel) return false;
            if (cell.Kind != TileKind.Grass) return false;

            TowerDataSO tower = kind == TileKind.Tower ? (towerOverride != null ? towerOverride : towerDefinition) : null;
            GameObject visual = visualOverride;
            if (visual == null && tower != null && tower.prefab != null) visual = tower.prefab;
            if (visual == null) visual = GetVisual(kind);
            bool success = cell.TrySet(kind, visual, style);
            if (!success) return false;

            // The source must be known before CellChanged fires, or effects read it too late.
            if (source != null) cell.SetSource(source);

            TowerController placed = null;
            if (tower != null && cell.Content != null)
            {
                placed = cell.Content.GetComponent<TowerController>();
                if (placed == null) placed = cell.Content.AddComponent<TowerController>();
                placed.SetDefinition(tower);
            }

            if (!suppressCellEvents) CellChanged?.Invoke(cell);
            if (placed != null) CombatEvents.RaiseTowerPlaced(placed);
            return true;
        }

        public bool Remove(Vector2Int position)
        {
            GridCell cell = GetCell(position);
            if (cell == null || position == spawnCell || position == citadelCell ||
                cell.Kind == TileKind.Road)
                return false;

            cell.ClearToGrass(grassModel);
            CellChanged?.Invoke(cell);
            return true;
        }

        public void HandleCellClicked(GridCell cell) => CellClicked?.Invoke(cell);

        public bool IsModelConfigured =>
            grassModel != null && dirtModel != null && roadModel != null && treeModel != null &&
            rockModel != null && towerModel != null && citadelModel != null;
    }
}
