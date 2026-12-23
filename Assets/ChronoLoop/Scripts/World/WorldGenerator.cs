using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChronoLoop.World
{
    /// <summary>
    /// Deterministic world generation: the same seed and dimensions always produce the same route,
    /// biome regions and decoration. Pure logic, no scene access, so it can be tested without Unity.
    /// </summary>
    public static class WorldGenerator
    {
        private const int StreamRoute = 1;
        private const int StreamBiomes = 2;
        private const int StreamFeatures = 3;
        private const int RouteAttempts = 96;

        private struct FeatureRule
        {
            public float tree, rock, mountain, crystal, ruins;
        }

        public static WorldLayout Generate(int seed, int width, int height, Vector2Int spawn, Vector2Int citadel)
        {
            if (width < 4 || height < 3) throw new ArgumentException("World must be at least 4 x 3 cells.");

            List<Vector2Int> route = BuildRoute(seed, width, height, spawn, citadel);
            var layout = new WorldLayout(seed, width, height, route);

            AssignBiomes(layout, spawn, citadel);
            PlaceFeatures(layout, spawn, citadel);
            return layout;
        }

        // ---- route ---------------------------------------------------------------------------

        private static List<Vector2Int> BuildRoute(int seed, int width, int height, Vector2Int spawn, Vector2Int citadel)
        {
            var rng = new SeededRandom(seed, StreamRoute);
            for (int attempt = 0; attempt < RouteAttempts; attempt++)
            {
                List<Vector2Int> route = TryWindingRoute(rng, width, height, spawn, citadel);
                if (route != null && IsValidRoute(route, width, height, spawn, citadel)) return route;
            }
            return StraightRoute(spawn, citadel);
        }

        private static List<Vector2Int> TryWindingRoute(SeededRandom rng, int width, int height, Vector2Int spawn, Vector2Int citadel)
        {
            int legs = rng.Range(3, 5);                       // intermediate waypoints
            var waypoints = new List<Vector2Int> { spawn };
            int previousY = spawn.y;
            for (int i = 1; i <= legs; i++)
            {
                float t = i / (float)(legs + 1);
                int x = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(spawn.x, citadel.x, t)) + rng.Range(-1, 2), 1, citadel.x - 1);
                int y = rng.Range(0, height);
                if (Mathf.Abs(y - previousY) < 2) y = Mathf.Clamp(previousY + (rng.Chance(0.5f) ? 2 : -2), 0, height - 1);
                waypoints.Add(new Vector2Int(x, y));
                previousY = y;
            }
            waypoints.Add(citadel);

            var route = new List<Vector2Int> { spawn };
            var visited = new HashSet<Vector2Int> { spawn };
            Vector2Int current = spawn;
            for (int i = 1; i < waypoints.Count; i++)
            {
                bool horizontalFirst = rng.Chance(0.5f);
                if (!Walk(ref current, waypoints[i], horizontalFirst, route, visited)) return null;
            }
            return route;
        }

        private static bool Walk(ref Vector2Int current, Vector2Int target, bool horizontalFirst, List<Vector2Int> route, HashSet<Vector2Int> visited)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                bool horizontal = (pass == 0) == horizontalFirst;
                while (horizontal ? current.x != target.x : current.y != target.y)
                {
                    if (horizontal) current.x += target.x > current.x ? 1 : -1;
                    else current.y += target.y > current.y ? 1 : -1;
                    if (!visited.Add(current)) return false;
                    route.Add(current);
                }
            }
            return true;
        }

        /// <summary>
        /// A route is valid when it is a simple 4-connected path from spawn to Citadel and no two
        /// non-consecutive cells touch, so every road piece connects only to its own neighbours.
        /// </summary>
        public static bool IsValidRoute(IReadOnlyList<Vector2Int> route, int width, int height, Vector2Int spawn, Vector2Int citadel)
        {
            if (route == null || route.Count < 2) return false;
            if (route[0] != spawn || route[route.Count - 1] != citadel) return false;
            if (route.Count < Manhattan(spawn, citadel) + 6) return false;
            if (route.Count > width * height / 2) return false;

            for (int i = 0; i < route.Count; i++)
            {
                Vector2Int p = route[i];
                if (p.x < 0 || p.y < 0 || p.x >= width || p.y >= height) return false;
                if (i > 0 && Manhattan(route[i - 1], p) != 1) return false;
                for (int j = i + 2; j < route.Count; j++)
                    if (Manhattan(p, route[j]) <= 1) return false;
            }
            return true;
        }

        private static List<Vector2Int> StraightRoute(Vector2Int spawn, Vector2Int citadel)
        {
            var route = new List<Vector2Int> { spawn };
            Vector2Int current = spawn;
            while (current.x != citadel.x) { current.x += citadel.x > current.x ? 1 : -1; route.Add(current); }
            while (current.y != citadel.y) { current.y += citadel.y > current.y ? 1 : -1; route.Add(current); }
            return route;
        }

        // ---- biomes --------------------------------------------------------------------------

        private static void AssignBiomes(WorldLayout layout, Vector2Int spawn, Vector2Int citadel)
        {
            var rng = new SeededRandom(layout.seed, StreamBiomes);
            BiomeType[] pool = (BiomeType[])Enum.GetValues(typeof(BiomeType));
            rng.Shuffle(pool);

            int regionCount = rng.Range(5, 8);
            var centers = new Vector2[regionCount];
            var regionBiome = new BiomeType[regionCount];
            for (int i = 0; i < regionCount; i++)
            {
                centers[i] = new Vector2(rng.Range(0f, layout.width - 1), rng.Range(0f, layout.height - 1));
                regionBiome[i] = pool[i % pool.Length];
            }

            for (int x = 0; x < layout.width; x++)
            for (int y = 0; y < layout.height; y++)
            {
                var position = new Vector2Int(x, y);
                BiomeType biome;
                // Keep the start and the Citadel surroundings neutral and readable.
                if (Manhattan(position, spawn) <= 2 || Manhattan(position, citadel) <= 2)
                {
                    biome = BiomeType.Meadow;
                }
                else
                {
                    int best = 0;
                    float bestDistance = float.MaxValue;
                    for (int i = 0; i < regionCount; i++)
                    {
                        float dx = centers[i].x - x, dy = centers[i].y - y;
                        float distance = dx * dx + dy * dy;
                        if (distance < bestDistance) { bestDistance = distance; best = i; }
                    }
                    biome = regionBiome[best];
                }
                layout.cells[x, y].biome = biome;
            }
        }

        // ---- decoration ----------------------------------------------------------------------

        private static FeatureRule RuleFor(BiomeType biome)
        {
            switch (biome)
            {
                case BiomeType.Woodland:     return new FeatureRule { tree = 0.45f, rock = 0.04f };
                case BiomeType.Highland:     return new FeatureRule { tree = 0.06f, mountain = 0.34f };
                case BiomeType.Marsh:        return new FeatureRule { tree = 0.10f, rock = 0.05f };
                case BiomeType.CrystalField: return new FeatureRule { rock = 0.05f, crystal = 0.20f };
                case BiomeType.Ruins:        return new FeatureRule { rock = 0.05f, ruins = 0.22f };
                default:                     return new FeatureRule { tree = 0.07f, rock = 0.03f };
            }
        }

        private static void PlaceFeatures(WorldLayout layout, Vector2Int spawn, Vector2Int citadel)
        {
            var rng = new SeededRandom(layout.seed, StreamFeatures);
            for (int x = 0; x < layout.width; x++)
            for (int y = 0; y < layout.height; y++)
            {
                var position = new Vector2Int(x, y);
                CellPlan plan = layout.cells[x, y];
                plan.tone = rng.Range(0.94f, 1.06f);
                plan.yaw = rng.Range(0f, 360f);
                plan.scale = rng.Range(0.9f, 1.15f);
                plan.feature = FeatureType.None;

                bool blocked = layout.reserved.Contains(position) ||
                               Manhattan(position, spawn) <= 1 || Manhattan(position, citadel) <= 1;
                if (!blocked)
                {
                    FeatureRule rule = RuleFor(plan.biome);
                    float roll = rng.NextFloat();
                    float edge = rule.tree;
                    if (roll < edge) plan.feature = FeatureType.Tree;
                    else if (roll < (edge += rule.rock)) plan.feature = FeatureType.Rock;
                    else if (roll < (edge += rule.mountain)) plan.feature = FeatureType.Mountain;
                    else if (roll < (edge += rule.crystal)) plan.feature = FeatureType.Crystal;
                    else if (roll < (edge + rule.ruins)) plan.feature = FeatureType.Ruins;
                }
                layout.cells[x, y] = plan;
            }
        }

        public static int Manhattan(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }
}
