using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ChronoLoop.World;

public static class WorldTest
{
    static int fails;
    static void Check(bool ok, string w) { Console.WriteLine((ok ? "PASS " : "FAIL ") + w); if (!ok) fails++; }

    static string Fingerprint(WorldLayout l)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var p in l.route) sb.Append(p.x).Append(',').Append(p.y).Append(';');
        for (int x = 0; x < l.width; x++) for (int y = 0; y < l.height; y++)
        { var c = l.cells[x, y]; sb.Append((int)c.biome).Append((int)c.feature).Append(c.yaw.ToString("F3")).Append(c.scale.ToString("F3")).Append(c.tone.ToString("F3")); }
        return sb.ToString();
    }

    public static int Main()
    {
        var spawn = new Vector2Int(0, 4); var citadel = new Vector2Int(10, 4);

        // RNG determinism / range
        var a = new SeededRandom(42, 1); var b = new SeededRandom(42, 1); var c = new SeededRandom(42, 2);
        bool same = true, diffStream = false;
        for (int i = 0; i < 100; i++) { uint x = a.NextUInt(), y = b.NextUInt(), z = c.NextUInt(); if (x != y) same = false; if (x != z) diffStream = true; }
        Check(same, "same seed+stream -> identical sequence");
        Check(diffStream, "different stream -> different sequence");
        var r = new SeededRandom(7); bool inRange = true; int[] hist = new int[6];
        for (int i = 0; i < 60000; i++) { int v = r.Range(0, 6); if (v < 0 || v > 5) inRange = false; hist[v]++; }
        Check(inRange && hist.All(h => h > 9000 && h < 11000), "Range(0,6) uniform within 10% (" + string.Join(",", hist) + ")");
        float lo = 1, hi = 0; for (int i = 0; i < 10000; i++) { float f = r.NextFloat(); lo = Math.Min(lo, f); hi = Math.Max(hi, f); }
        Check(lo >= 0f && hi < 1f, "NextFloat in [0,1)");
        Check(SeededRandom.Mix(5, 1) != SeededRandom.Mix(5, 2) && SeededRandom.Mix(5, 1) == SeededRandom.Mix(5, 1), "Mix is deterministic and spreads");
        var arr = Enumerable.Range(0, 10).ToArray(); new SeededRandom(3).Shuffle(arr);
        Check(arr.OrderBy(v => v).SequenceEqual(Enumerable.Range(0, 10)), "Shuffle keeps all elements");

        // determinism of whole world
        var w1 = WorldGenerator.Generate(12345, 12, 8, spawn, citadel);
        var w2 = WorldGenerator.Generate(12345, 12, 8, spawn, citadel);
        Check(Fingerprint(w1) == Fingerprint(w2), "same seed -> identical world");
        Check(Fingerprint(w1) != Fingerprint(WorldGenerator.Generate(12346, 12, 8, spawn, citadel)), "different seed -> different world");

        // route validity across many seeds
        int invalid = 0, straight = 0, tooShort = 0; var lengths = new List<int>();
        int blockedFeatures = 0, noBiomeVariety = 0, reservedViolations = 0;
        for (int seed = 0; seed < 600; seed++)
        {
            var w = WorldGenerator.Generate(seed, 12, 8, spawn, citadel);
            if (!WorldGenerator.IsValidRoute(w.route, 12, 8, spawn, citadel)) { invalid++; straight++; }
            else if (w.route.Count == 11) straight++;
            lengths.Add(w.route.Count);
            foreach (var p in w.route) if (w.cells[p.x, p.y].feature != FeatureType.None) reservedViolations++;
            for (int x = 0; x < 12; x++) for (int y = 0; y < 8; y++)
            {
                var p = new Vector2Int(x, y);
                if ((WorldGenerator.Manhattan(p, spawn) <= 1 || WorldGenerator.Manhattan(p, citadel) <= 1) && w.cells[x, y].feature != FeatureType.None) blockedFeatures++;
            }
            int distinct = Enum.GetValues(typeof(BiomeType)).Cast<BiomeType>().Count(bt => w.CountBiome(bt) > 0);
            if (distinct < 4) noBiomeVariety++;
        }
        Check(invalid == 0, "all 600 routes valid (invalid " + invalid + ")");
        Check(straight < 30, "winding route found for >95% of seeds (fallback straight: " + straight + ")");
        Check(lengths.Min() >= 16, "route never shorter than Manhattan+6 (min " + lengths.Min() + ", avg " + lengths.Average().ToString("F1") + ", max " + lengths.Max() + ")");
        Check(reservedViolations == 0, "no decoration on route cells");
        Check(blockedFeatures == 0, "no decoration beside spawn / citadel");
        Check(noBiomeVariety < 30, "worlds show >=4 biomes in >95% of seeds (poor: " + noBiomeVariety + ")");

        // plausible density: buildable space remains
        double free = 0; for (int seed = 0; seed < 200; seed++) { var w = WorldGenerator.Generate(seed, 12, 8, spawn, citadel);
            int occupied = w.route.Count; for (int x = 0; x < 12; x++) for (int y = 0; y < 8; y++) if (w.cells[x, y].feature != FeatureType.None) occupied++;
            free += (96 - occupied) / 96.0; }
        free /= 200; Check(free > 0.45, "average free buildable fraction " + free.ToString("P0") + " (> 45%)");

        // features of every kind appear across seeds
        var seen = new HashSet<FeatureType>(); for (int seed = 0; seed < 50; seed++) { var w = WorldGenerator.Generate(seed, 12, 8, spawn, citadel);
            for (int x = 0; x < 12; x++) for (int y = 0; y < 8; y++) seen.Add(w.cells[x, y].feature); }
        Check(seen.Count == 6, "all 6 feature types occur");

        // other board size works
        var big = WorldGenerator.Generate(9, 16, 10, new Vector2Int(0, 5), new Vector2Int(14, 5));
        Check(WorldGenerator.IsValidRoute(big.route, 16, 10, new Vector2Int(0, 5), new Vector2Int(14, 5)), "16x10 board route valid");

        Console.WriteLine(fails == 0 ? "ALL PASSED" : fails + " FAILED");
        return fails;
    }
}
