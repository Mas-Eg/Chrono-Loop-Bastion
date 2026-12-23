using System.Collections.Generic;
using UnityEngine;
using ChronoLoop.Data;
using ChronoLoop.Gameplay;

namespace ChronoLoop
{
    /// <summary>
    /// Turns the terrain on the board into gameplay effects: tower bonuses, ground hazards for enemies and
    /// structure income. Every bonus is the maximum (or a capped count) of its sources, never an open-ended
    /// sum, and the total per tower is clamped by the config caps.
    /// </summary>
    public sealed class SynergySystem : MonoBehaviour
    {
        private static readonly Color GroveColor = new Color(0.35f, 0.95f, 0.40f);
        private static readonly Color CrystalColor = new Color(0.35f, 0.90f, 1.00f);
        private static readonly Color MarshColor = new Color(0.70f, 0.45f, 0.95f);
        private static readonly Color RuinsColor = new Color(1.00f, 0.75f, 0.30f);
        private static readonly Color MountainColor = new Color(0.80f, 0.82f, 0.90f);
        private static readonly Color ConvergenceColor = new Color(1.00f, 1.00f, 1.00f);

        [SerializeField] private GridSystem grid;
        [SerializeField] private SynergyConfigSO config;
        [SerializeField] private ResourceManager resources;
        [SerializeField] private bool showMarkers = true;

        private readonly Dictionary<SynergyType, int> activeSources = new Dictionary<SynergyType, int>();
        private readonly List<GameObject> markers = new List<GameObject>();
        private static MaterialPropertyBlock colorBlock;

        public SynergyConfigSO Config => config;
        public float StructureManaPerSecond { get; private set; }
        public int ActiveGroveCount => CountOf(SynergyType.AncientGrove);
        /// <summary>Number of synergy source cells (or clusters for Grove) currently active, by type.</summary>
        public IReadOnlyDictionary<SynergyType, int> ActiveSources => activeSources;
        public int TowersWithSynergy { get; private set; }

        private int CountOf(SynergyType type) => activeSources.TryGetValue(type, out int count) ? count : 0;

        private void Awake()
        {
            if (grid == null) grid = FindFirstObjectByType<GridSystem>();
            if (resources == null) resources = FindFirstObjectByType<ResourceManager>();
            if (config == null) config = ScriptableObject.CreateInstance<SynergyConfigSO>();
            Subscribe();
        }

        private void Start() => RecalculateAll();

        public void Initialize(GridSystem targetGrid)
        {
            Unsubscribe();
            grid = targetGrid;
            Subscribe();
            RecalculateAll();
        }

        private void OnEnable() => Subscribe();

        private void OnDisable()
        {
            Unsubscribe();
            HazardField.Clear(grid);
        }

        private void Subscribe()
        {
            Unsubscribe();
            if (grid == null) return;
            grid.CellChanged += OnCellChanged;
            grid.WorldGenerated += RecalculateAll;
        }

        private void Unsubscribe()
        {
            if (grid == null) return;
            grid.CellChanged -= OnCellChanged;
            grid.WorldGenerated -= RecalculateAll;
        }

        private void OnCellChanged(GridCell _) => RecalculateAll();

        public void RecalculateAll()
        {
            if (grid == null || config == null) return;

            activeSources.Clear();
            ClearMarkers();

            // 1. Collect the terrain cells that can act as synergy sources.
            var forests = new List<Vector2Int>();
            var crystals = new List<Vector2Int>();
            var swamps = new List<Vector2Int>();
            var ruins = new List<Vector2Int>();
            var mountains = new List<Vector2Int>();
            var towers = new List<GridCell>();
            var anomalies = new List<GridCell>();
            float structureMana = 0f;

            foreach (GridCell cell in grid.AllCells)
            {
                switch (cell.Kind)
                {
                    case TileKind.Forest: forests.Add(cell.Coordinates); break;
                    case TileKind.Crystal: crystals.Add(cell.Coordinates); break;
                    case TileKind.Swamp: swamps.Add(cell.Coordinates); break;
                    case TileKind.Ruins: ruins.Add(cell.Coordinates); break;
                    case TileKind.Mountain: mountains.Add(cell.Coordinates); break;
                    case TileKind.Tower: towers.Add(cell); break;
                    case TileKind.Anomaly: anomalies.Add(cell); break;
                    case TileKind.Structure:
                        if (cell.Source != null && cell.Source.type == TileType.Structure)
                            structureMana += cell.Source.effectMagnitude;
                        break;
                }
            }

            // 2. Active clusters. Value = bonus the cluster grants (grove / crystal) or just membership.
            var groveCells = new Dictionary<Vector2Int, float>();
            int groveClusters = 0;
            foreach (List<Vector2Int> cluster in Clusters(forests, TileKind.Forest))
            {
                if (cluster.Count < config.groveClusterThreshold) continue;
                groveClusters++;
                float bonus = Mathf.Min(config.groveRangeBonusMax,
                    config.groveRangeBonus + config.groveRangePerExtraForest * (cluster.Count - config.groveClusterThreshold));
                foreach (Vector2Int p in cluster) groveCells[p] = bonus;
            }

            var crystalCells = new Dictionary<Vector2Int, float>();
            int crystalClusters = 0;
            foreach (List<Vector2Int> cluster in Clusters(crystals, TileKind.Crystal))
            {
                if (cluster.Count < config.crystalClusterThreshold) continue;
                crystalClusters++;
                float bonus = Mathf.Min(config.crystalDamageBonusMax,
                    config.crystalDamageBonus + config.crystalDamagePerExtraCrystal * (cluster.Count - config.crystalClusterThreshold));
                foreach (Vector2Int p in cluster) crystalCells[p] = bonus;
            }

            var marshCells = new List<Vector2Int>();
            int marshClusters = 0;
            foreach (List<Vector2Int> cluster in Clusters(swamps, TileKind.Swamp))
            {
                if (cluster.Count < config.marshClusterThreshold) continue;
                marshClusters++;
                marshCells.AddRange(cluster);
            }

            activeSources[SynergyType.AncientGrove] = groveClusters;
            activeSources[SynergyType.CrystalResonance] = crystalClusters;
            activeSources[SynergyType.PlagueMarsh] = marshClusters;
            activeSources[SynergyType.ForgottenRuins] = ruins.Count;
            activeSources[SynergyType.MountainFortress] = mountains.Count;

            // 3. Tower bonuses.
            var reached = new HashSet<Vector2Int>();
            TowersWithSynergy = 0;
            foreach (GridCell cell in towers)
            {
                TowerController tower = cell.Content != null ? cell.Content.GetComponent<TowerController>() : null;
                TowerSynergyReceiver receiver = cell.Content != null ? cell.Content.GetComponent<TowerSynergyReceiver>() : null;
                if (receiver == null && cell.Content != null) receiver = cell.Content.AddComponent<TowerSynergyReceiver>();
                if (receiver == null) continue;

                Vector2Int at = cell.Coordinates;
                var synergies = new List<SynergyType>(4);
                float range = 0f, damage = 0f, rate = 0f;

                float grove = MaxWithin(groveCells, at, config.groveRadius, reached);
                if (grove > 0f) { range += grove; synergies.Add(SynergyType.AncientGrove); }

                bool isMagic = tower != null && tower.Data != null && tower.Data.attackType == AttackType.Magic;
                float crystal = isMagic ? MaxWithin(crystalCells, at, config.crystalRadius, reached) : 0f;
                if (crystal > 0f) { damage += crystal; synergies.Add(SynergyType.CrystalResonance); }

                int mountainCount = Mathf.Min(config.mountainMaxCounted, CountWithin(mountains, at, config.mountainRadius, reached));
                if (mountainCount > 0) { damage += mountainCount * config.mountainDamagePerMountain; synergies.Add(SynergyType.MountainFortress); }

                int ruinCount = Mathf.Min(config.ruinsMaxCounted, CountWithin(ruins, at, config.ruinsRadius, reached));
                if (ruinCount > 0) { rate += ruinCount * config.ruinsRatePerRuin; synergies.Add(SynergyType.ForgottenRuins); }

                if (synergies.Count >= config.convergenceMinSynergies)
                {
                    damage += config.convergenceDamageBonus;
                    synergies.Add(SynergyType.Convergence);
                }

                receiver.Apply(Mathf.Min(range, config.maxRangeBonus), Mathf.Min(damage, config.maxDamageBonus),
                    Mathf.Min(rate, config.maxRateBonus), synergies);
                if (synergies.Count > 0)
                {
                    TowersWithSynergy++;
                    if (showMarkers) AddTowerMarkers(cell, synergies);
                }
            }

            // 4. Ground hazards for enemies.
            var hazards = new Dictionary<Vector2Int, Hazard>();
            foreach (Vector2Int swamp in marshCells)
                AddHazardArea(hazards, swamp, config.marshRadius, config.marshBurnPerSecond, config.marshSlow);
            foreach (GridCell anomaly in anomalies)
            {
                if (anomaly.Source == null) continue;
                AddHazardArea(hazards, anomaly.Coordinates, anomaly.Source.effectRadius, 0f, anomaly.Source.effectMagnitude);
            }
            HazardField.PublishLayer(grid, HazardField.SynergyLayer, hazards);

            // 5. Structure income, capped.
            StructureManaPerSecond = Mathf.Min(structureMana, config.maxStructureManaPerSecond);
            if (resources != null) resources.SetBonusManaPerSecond(StructureManaPerSecond);

            // 6. Source markers.
            if (showMarkers)
            {
                foreach (Vector2Int p in groveCells.Keys) AddSourceMarker(p, GroveColor);
                foreach (Vector2Int p in crystalCells.Keys) AddSourceMarker(p, CrystalColor);
                foreach (Vector2Int p in marshCells) AddSourceMarker(p, MarshColor);
                foreach (Vector2Int p in ruins) AddSourceMarker(p, RuinsColor);
                foreach (Vector2Int p in mountains) AddSourceMarker(p, MountainColor);
            }
        }

        /// <summary>One-line rule text for each synergy, taken from the live config numbers.</summary>
        public string RuleText(SynergyType type)
        {
            switch (type)
            {
                case SynergyType.AncientGrove:
                    return config.groveClusterThreshold + "+ linked forests: towers within " + config.groveRadius +
                           " get +" + Percent(config.groveRangeBonus) + " range";
                case SynergyType.CrystalResonance:
                    return config.crystalClusterThreshold + "+ linked crystals: magic towers within " + config.crystalRadius +
                           " get +" + Percent(config.crystalDamageBonus) + " damage";
                case SynergyType.PlagueMarsh:
                    return config.marshClusterThreshold + "+ linked swamps: enemies beside them burn " +
                           config.marshBurnPerSecond + "/s and slow " + Percent(config.marshSlow);
                case SynergyType.ForgottenRuins:
                    return "Ruins: towers within " + config.ruinsRadius + " attack +" + Percent(config.ruinsRatePerRuin) +
                           " faster per ruin (max " + config.ruinsMaxCounted + ")";
                case SynergyType.MountainFortress:
                    return "Mountains: towers within " + config.mountainRadius + " deal +" + Percent(config.mountainDamagePerMountain) +
                           " damage each (max " + config.mountainMaxCounted + ")";
                default:
                    return config.convergenceMinSynergies + "+ different synergies on one tower: +" +
                           Percent(config.convergenceDamageBonus) + " damage";
            }
        }

        private static string Percent(float fraction) => Mathf.RoundToInt(fraction * 100f) + "%";

        /// <summary>Plain-text explanation of what a board cell does, for the hover panel (rich text colours).</summary>
        public string DescribeCell(GridCell cell)
        {
            if (cell == null || config == null) return string.Empty;
            var sb = new System.Text.StringBuilder();
            sb.Append("Cell ").Append(cell.Coordinates.x).Append(',').Append(cell.Coordinates.y)
              .Append("  ").Append(cell.Biome).Append(" biome\n");

            switch (cell.Kind)
            {
                case TileKind.Tower:
                    TowerController tower = cell.Content != null ? cell.Content.GetComponent<TowerController>() : null;
                    if (tower == null || tower.Data == null) break;
                    sb.Append("<b>").Append(tower.Data.displayName).Append("</b>  lvl ").Append(tower.Level)
                      .Append(tower.IsHeirloom ? "  <color=#FFD54A>HEIRLOOM (loop " + tower.HeirloomFromLoop + ")</color>" : string.Empty)
                      .Append('\n');
                    sb.Append("Damage ").Append(tower.CurrentDamage.ToString("0.#"))
                      .Append("  Rate ").Append(tower.CurrentAttacksPerSecond.ToString("0.##")).Append("/s")
                      .Append("  Range ").Append(tower.CurrentRange.ToString("0.#")).Append('\n');
                    if (tower.ActiveSynergies.Count == 0) sb.Append("No synergies. Build next to forests, crystals, ruins or mountains.");
                    foreach (SynergyType type in tower.ActiveSynergies)
                        sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(ColorOf(type))).Append('>')
                          .Append(NameOf(type)).Append("</color>  ");
                    break;
                case TileKind.Forest:
                    sb.Append(ClusterLine("Forest", TileKind.Forest, cell.Coordinates, config.groveClusterThreshold, SynergyType.AncientGrove));
                    break;
                case TileKind.Crystal:
                    sb.Append(ClusterLine("Crystal", TileKind.Crystal, cell.Coordinates, config.crystalClusterThreshold, SynergyType.CrystalResonance));
                    break;
                case TileKind.Swamp:
                    sb.Append(ClusterLine("Swamp", TileKind.Swamp, cell.Coordinates, config.marshClusterThreshold, SynergyType.PlagueMarsh));
                    break;
                case TileKind.Ruins: sb.Append(RuleText(SynergyType.ForgottenRuins)); break;
                case TileKind.Mountain: sb.Append(RuleText(SynergyType.MountainFortress)); break;
                case TileKind.Anomaly:
                    if (cell.Source != null)
                        sb.Append("Chrono Rift: enemies within ").Append(cell.Source.effectRadius).Append(" slow ")
                          .Append(Percent(cell.Source.effectMagnitude));
                    break;
                case TileKind.Structure:
                    if (cell.Source != null)
                        sb.Append("Mana Well: +").Append(cell.Source.effectMagnitude.ToString("0.#")).Append(" mana/s");
                    break;
                case TileKind.Road: sb.Append("Road"); break;
                case TileKind.Spawn: sb.Append("Enemy spawn"); break;
                case TileKind.Citadel: sb.Append("Citadel"); break;
                default:
                    if (HazardField.TryGet(cell.Coordinates, out Hazard hazard))
                        sb.Append("Hazard here: slow ").Append(Percent(hazard.slow))
                          .Append(hazard.burnPerSecond > 0f ? ", burn " + hazard.burnPerSecond + "/s" : string.Empty);
                    else sb.Append("Empty grass");
                    break;
            }
            return sb.ToString();
        }

        private string ClusterLine(string label, TileKind kind, Vector2Int at, int threshold, SynergyType type)
        {
            int size = FloodSize(at, kind);
            string state = size >= threshold
                ? "<color=#" + ColorUtility.ToHtmlStringRGB(ColorOf(type)) + ">ACTIVE</color>"
                : "needs " + (threshold - size) + " more linked";
            return label + " cluster of " + size + ": " + NameOf(type) + " " + state + "\n" + RuleText(type);
        }

        public bool IsAncientGroveCell(Vector2Int p)
        {
            GridCell cell = grid != null ? grid.GetCell(p) : null;
            return cell != null && cell.Kind == TileKind.Forest && ActiveGroveCount > 0 && IsInActiveCluster(p, TileKind.Forest, config.groveClusterThreshold);
        }

        private bool IsInActiveCluster(Vector2Int p, TileKind kind, int threshold) =>
            FloodSize(p, kind) >= threshold;

        // ---- helpers -------------------------------------------------------------------------

        private IEnumerable<List<Vector2Int>> Clusters(List<Vector2Int> cells, TileKind kind)
        {
            var visited = new HashSet<Vector2Int>();
            foreach (Vector2Int start in cells)
            {
                if (visited.Contains(start)) continue;
                yield return Flood(start, kind, visited);
            }
        }

        private int FloodSize(Vector2Int start, TileKind kind) => Flood(start, kind, new HashSet<Vector2Int>()).Count;

        private List<Vector2Int> Flood(Vector2Int start, TileKind kind, HashSet<Vector2Int> visited)
        {
            var component = new List<Vector2Int>();
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            visited.Add(start);
            while (queue.Count > 0)
            {
                Vector2Int p = queue.Dequeue();
                component.Add(p);
                foreach (GridCell neighbor in grid.GetOrthogonalNeighbors(p))
                    if (neighbor.Kind == kind && visited.Add(neighbor.Coordinates)) queue.Enqueue(neighbor.Coordinates);
            }
            return component;
        }

        private static int Manhattan(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

        /// <summary>Largest bonus among source cells within the radius (sources never add up).</summary>
        private static float MaxWithin(Dictionary<Vector2Int, float> sources, Vector2Int at, int radius, HashSet<Vector2Int> reached)
        {
            float best = 0f;
            foreach (KeyValuePair<Vector2Int, float> source in sources)
            {
                if (Manhattan(source.Key, at) > radius) continue;
                reached.Add(source.Key);
                best = Mathf.Max(best, source.Value);
            }
            return best;
        }

        private static int CountWithin(List<Vector2Int> sources, Vector2Int at, int radius, HashSet<Vector2Int> reached)
        {
            int count = 0;
            foreach (Vector2Int p in sources)
            {
                if (Manhattan(p, at) > radius) continue;
                reached.Add(p);
                count++;
            }
            return count;
        }

        private void AddHazardArea(Dictionary<Vector2Int, Hazard> hazards, Vector2Int center, int radius, float burn, float slow)
        {
            for (int dx = -radius; dx <= radius; dx++)
            for (int dy = -radius; dy <= radius; dy++)
            {
                if (Mathf.Abs(dx) + Mathf.Abs(dy) > radius) continue;
                var p = new Vector2Int(center.x + dx, center.y + dy);
                if (!grid.InBounds(p)) continue;
                hazards.TryGetValue(p, out Hazard existing);
                existing.burnPerSecond = Mathf.Max(existing.burnPerSecond, burn);
                existing.slow = Mathf.Max(existing.slow, slow);
                hazards[p] = existing;
            }
        }

        // ---- visualisation -------------------------------------------------------------------

        private void ClearMarkers()
        {
            for (int i = 0; i < markers.Count; i++)
                if (markers[i] != null) Destroy(markers[i]);
            markers.Clear();
        }

        private void AddSourceMarker(Vector2Int position, Color color)
        {
            GridCell cell = grid.GetCell(position);
            if (cell == null) return;

            GameObject plate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plate.name = "SynergyMarker";
            Collider collider = plate.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            float diameter = grid.CellSize * 0.86f;
            plate.transform.SetParent(cell.transform, false);
            plate.transform.localScale = new Vector3(diameter, 0.006f, diameter);
            plate.transform.localPosition = new Vector3(0f, grid.SurfaceHeight + 0.012f, 0f);
            Tint(plate, color);
            markers.Add(plate);
        }

        private void AddTowerMarkers(GridCell cell, List<SynergyType> synergies)
        {
            float size = grid.CellSize * 0.16f;
            float spacing = size * 1.5f;
            float start = -(synergies.Count - 1) * spacing * 0.5f;
            for (int i = 0; i < synergies.Count; i++)
            {
                GameObject gem = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                gem.name = "SynergyGem";
                Collider collider = gem.GetComponent<Collider>();
                if (collider != null) Destroy(collider);
                gem.transform.SetParent(cell.transform, false);
                gem.transform.localScale = Vector3.one * size;
                gem.transform.localPosition = new Vector3(start + i * spacing, grid.SurfaceHeight + grid.CellSize * 2.55f, 0f);
                Tint(gem, ColorOf(synergies[i]));
                markers.Add(gem);
            }
        }

        public static Color ColorOf(SynergyType type)
        {
            switch (type)
            {
                case SynergyType.AncientGrove: return GroveColor;
                case SynergyType.CrystalResonance: return CrystalColor;
                case SynergyType.PlagueMarsh: return MarshColor;
                case SynergyType.ForgottenRuins: return RuinsColor;
                case SynergyType.MountainFortress: return MountainColor;
                default: return ConvergenceColor;
            }
        }

        public static string NameOf(SynergyType type)
        {
            switch (type)
            {
                case SynergyType.AncientGrove: return "Ancient Grove";
                case SynergyType.CrystalResonance: return "Crystal Resonance";
                case SynergyType.PlagueMarsh: return "Plague Marsh";
                case SynergyType.ForgottenRuins: return "Forgotten Ruins";
                case SynergyType.MountainFortress: return "Mountain Fortress";
                default: return "Convergence";
            }
        }

        private static void Tint(GameObject target, Color color)
        {
            ModelMaterialBinder.ApplyForced(target, "Grass");
            if (colorBlock == null) colorBlock = new MaterialPropertyBlock();
            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer == null) return;
            renderer.GetPropertyBlock(colorBlock);
            colorBlock.SetColor("_BaseColor", color);
            colorBlock.SetColor("_Color", color);
            renderer.SetPropertyBlock(colorBlock);
        }
    }
}
