using System.Collections.Generic;
using UnityEngine;

namespace ChronoLoop.World
{
    /// <summary>Terrain character of a region. Each biome backs one synergy planned for the card stage.</summary>
    public enum BiomeType
    {
        Meadow,
        Woodland,     // Ancient Grove
        Highland,     // Mountain Fortress
        Marsh,        // Plague Marsh
        CrystalField, // Crystal Resonance
        Ruins         // Forgotten Ruins
    }

    /// <summary>Standing object placed on a cell by the generator.</summary>
    public enum FeatureType
    {
        None,
        Tree,
        Rock,
        Mountain,
        Crystal,
        Ruins
    }

    /// <summary>Everything the generator decided about one cell.</summary>
    public struct CellPlan
    {
        public BiomeType biome;
        public FeatureType feature;
        /// <summary>Rotation of the feature around the vertical axis, degrees.</summary>
        public float yaw;
        /// <summary>Size multiplier applied to the feature, around 1.</summary>
        public float scale;
        /// <summary>Brightness multiplier for the ground tile, around 1.</summary>
        public float tone;
    }

    /// <summary>Pure-data result of world generation; contains no scene objects.</summary>
    public sealed class WorldLayout
    {
        public readonly int seed;
        public readonly int width;
        public readonly int height;
        public readonly CellPlan[,] cells;
        public readonly List<Vector2Int> route;
        public readonly HashSet<Vector2Int> reserved;

        public WorldLayout(int seed, int width, int height, List<Vector2Int> route)
        {
            this.seed = seed;
            this.width = width;
            this.height = height;
            this.route = route;
            cells = new CellPlan[width, height];
            reserved = new HashSet<Vector2Int>(route);
        }

        public CellPlan Plan(Vector2Int position) => cells[position.x, position.y];

        public int CountFeature(FeatureType type)
        {
            int count = 0;
            for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                if (cells[x, y].feature == type) count++;
            return count;
        }

        public int CountBiome(BiomeType type)
        {
            int count = 0;
            for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                if (cells[x, y].biome == type) count++;
            return count;
        }
    }
}
