namespace ChronoLoop.World
{
    /// <summary>
    /// Small deterministic PCG32 generator. The same seed and stream always give the same sequence on
    /// every platform, unlike UnityEngine.Random. Separate streams keep independent parts of world
    /// generation (route, biomes, decoration) from disturbing each other when one of them changes.
    /// </summary>
    public sealed class SeededRandom
    {
        private ulong state;
        private readonly ulong increment;

        public SeededRandom(int seed, int stream = 0)
        {
            increment = ((ulong)(uint)stream << 1) | 1UL;
            state = 0UL;
            NextUInt();
            state += (ulong)(uint)seed;
            NextUInt();
        }

        public uint NextUInt()
        {
            ulong old = state;
            state = old * 6364136223846793005UL + increment;
            uint xorShifted = (uint)(((old >> 18) ^ old) >> 27);
            int rotation = (int)(old >> 59);
            return (xorShifted >> rotation) | (xorShifted << ((32 - rotation) & 31));
        }

        /// <summary>Uniform integer in [minInclusive, maxExclusive) without modulo bias.</summary>
        public int Range(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            uint span = (uint)(maxExclusive - minInclusive);
            uint threshold = (uint)(-(int)span) % span;
            uint value;
            do { value = NextUInt(); } while (value < threshold);
            return minInclusive + (int)(value % span);
        }

        /// <summary>Uniform float in [0, 1).</summary>
        public float NextFloat() => (NextUInt() >> 8) * (1f / 16777216f);

        public float Range(float min, float max) => min + (max - min) * NextFloat();

        public bool Chance(float probability) => NextFloat() < probability;

        public void Shuffle<T>(T[] items)
        {
            for (int i = items.Length - 1; i > 0; i--)
            {
                int j = Range(0, i + 1);
                T swap = items[i];
                items[i] = items[j];
                items[j] = swap;
            }
        }

        /// <summary>Mixes a base seed with an index (loop number, chapter, ...) into a new well-spread seed.</summary>
        public static int Mix(int seed, int index)
        {
            unchecked
            {
                uint h = (uint)seed * 2654435761u ^ ((uint)index + 0x9E3779B9u) * 2246822519u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
                return (int)h;
            }
        }
    }
}
