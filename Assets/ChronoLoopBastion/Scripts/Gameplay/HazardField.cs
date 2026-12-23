using System.Collections.Generic;
using UnityEngine;

namespace ChronoLoop.Gameplay
{
    /// <summary>Ground effect an enemy suffers (or enjoys) while standing on a cell.</summary>
    public struct Hazard
    {
        public float burnPerSecond;
        public float slow;
        public float haste;
    }

    /// <summary>
    /// Per-cell ground effects published by independent systems (terrain synergies, temporal rifts) as named layers
    /// and sampled by enemies. Overlapping layers combine by taking the strongest value of each effect.
    /// </summary>
    public static class HazardField
    {
        public const string SynergyLayer = "synergy";
        public const string RiftLayer = "rifts";

        private static GridSystem grid;
        private static readonly Dictionary<string, Dictionary<Vector2Int, Hazard>> Layers =
            new Dictionary<string, Dictionary<Vector2Int, Hazard>>();

        public static int Count
        {
            get
            {
                int total = 0;
                foreach (var layer in Layers.Values) total += layer.Count;
                return total;
            }
        }

        /// <summary>Publishes the terrain-synergy layer (kept for the synergy system).</summary>
        public static void Publish(GridSystem sourceGrid, Dictionary<Vector2Int, Hazard> hazards) =>
            PublishLayer(sourceGrid, SynergyLayer, hazards);

        public static void PublishLayer(GridSystem sourceGrid, string layer, Dictionary<Vector2Int, Hazard> hazards)
        {
            grid = sourceGrid;
            Layers[layer] = hazards ?? new Dictionary<Vector2Int, Hazard>();
        }

        public static void ClearLayer(string layer) => Layers.Remove(layer);

        public static void Clear(GridSystem owner)
        {
            if (grid != owner) return;
            grid = null;
            Layers.Clear();
        }

        public static bool TrySample(Vector3 world, out Hazard hazard)
        {
            hazard = default;
            return grid != null && Layers.Count > 0 && TryGet(grid.WorldToCell(world), out hazard);
        }

        public static bool TryGet(Vector2Int cell, out Hazard hazard)
        {
            hazard = default;
            bool found = false;
            foreach (var layer in Layers.Values)
            {
                if (!layer.TryGetValue(cell, out Hazard value)) continue;
                found = true;
                hazard.burnPerSecond = Mathf.Max(hazard.burnPerSecond, value.burnPerSecond);
                hazard.slow = Mathf.Max(hazard.slow, value.slow);
                hazard.haste = Mathf.Max(hazard.haste, value.haste);
            }
            return found;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            grid = null;
            Layers.Clear();
        }
    }
}
