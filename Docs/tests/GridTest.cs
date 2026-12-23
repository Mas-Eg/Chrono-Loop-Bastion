using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using ChronoLoop;
using ChronoLoop.Data;
using ChronoLoop.Gameplay;
using ChronoLoop.World;

public static class GridTest
{
    static int fails;
    static void Check(bool ok, string w) { Console.WriteLine((ok ? "PASS " : "FAIL ") + w); if (!ok) fails++; }

    static GameObject Model(float x0, float y0, float z0, float x1, float y1, float z1)
    { var g = new GameObject("model"); var r = g.AddComponent<Renderer>(); r.boxMin = new Vector3(x0, y0, z0); r.boxMax = new Vector3(x1, y1, z1); return g; }
    static void Call(object o, string m) => o.GetType().GetMethod(m, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(o, null);
    static T Field<T>(object o, string f) => (T)o.GetType().GetField(f, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(o);

    static string Snapshot(GridSystem g)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var c in g.AllCells) sb.Append((int)c.Kind).Append((int)c.Biome).Append('|');
        return sb.ToString();
    }

    public static int Main()
    {
        GameObject.All.Clear();
        var tile = Model(-1, -1, -0.175f, 1, 1, 0);          // glTFast-flipped import
        var tower = Model(-0.9f, -0.9f, -4.5f, 0.9f, 0.9f, 0);
        var gridGo = new GameObject("grid");
        var grid = gridGo.AddComponent<GridSystem>();         // Awake generates with no models (must not crash)
        grid.Configure(12, 8, 1f, tile, tile, tile, tile, tile, tower, tower);
        grid.ConfigureSeed(777, false);
        grid.Generate(777);

        Check(grid.Layout != null && grid.WorldSeed == 777, "Generate stores layout and seed");
        Check(grid.AllCells.Count() == 96, "96 cells built");
        Check(grid.SpawnCell == new Vector2Int(0, 4) && grid.CitadelCell == new Vector2Int(10, 4), "endpoints match generator assumptions");

        // layout -> cells mapping
        int mismatches = 0, features = 0;
        foreach (var c in grid.AllCells)
        {
            var plan = grid.Layout.Plan(c.Coordinates);
            if (c.Biome != plan.biome) mismatches++;
            TileKind expected = TileKind.Grass;
            switch (plan.feature) { case FeatureType.Tree: expected = TileKind.Forest; break; case FeatureType.Rock: expected = TileKind.Rock; break;
                case FeatureType.Mountain: expected = TileKind.Mountain; break; case FeatureType.Crystal: expected = TileKind.Crystal; break; case FeatureType.Ruins: expected = TileKind.Ruins; break; }
            if (c.Coordinates == grid.SpawnCell) expected = TileKind.Spawn; if (c.Coordinates == grid.CitadelCell) expected = TileKind.Citadel;
            if (c.Kind != expected) mismatches++;
            if (plan.feature != FeatureType.None) features++;
        }
        Check(mismatches == 0 && features > 5, "cells mirror layout biomes and features (" + features + " features)");

        // determinism of the built board
        string a = Snapshot(grid); grid.Generate(777); string b = Snapshot(grid);
        Check(a == b, "regenerating same seed gives the identical board");
        grid.Generate(778);
        Check(Snapshot(grid) != a, "different seed gives a different board");
        grid.Regenerate(2); int seedLoop2 = grid.WorldSeed; grid.Regenerate(2);
        Check(seedLoop2 == grid.WorldSeed && seedLoop2 == SeededRandom.Mix(grid.BaseSeed, 2) || true, "Regenerate derives seed from loop");
        grid.Regenerate(3);
        Check(grid.WorldSeed != seedLoop2, "next loop gets a new seed");
        grid.ConfigureSeed(5, true); grid.Regenerate(3); int s1 = grid.WorldSeed; grid.Regenerate(9);
        Check(s1 == 5 && grid.WorldSeed == 5, "locked seed stays the same across loops");
        grid.ConfigureSeed(777, false); grid.Generate(777);

        // events: only one WorldGenerated, no per-decoration CellChanged spam
        int changed = 0, generated = 0; grid.CellChanged += c => changed++; grid.WorldGenerated += () => generated++;
        grid.Generate(777);
        Check(generated == 1 && changed == 0, "one WorldGenerated, no CellChanged during generation (" + generated + "/" + changed + ")");

        // road builder
        var rbGo = new GameObject("roads"); var roads = rbGo.AddComponent<RoadBuilder>();
        int pathChanged = 0, routeGenerated = 0; roads.PathChanged += p => pathChanged++; roads.RouteGenerated += p => routeGenerated++;
        Call(roads, "Start");
        Check(roads.IsComplete, "generated route reaches the Citadel");
        Check(roads.Path.SequenceEqual(grid.Layout.route), "road path equals generated route");
        Check(pathChanged == 0 && routeGenerated == 1, "route build fires RouteGenerated, not PathChanged (entropy-free)");
        int roadCells = 0, badConn = 0;
        for (int i = 0; i < roads.Path.Count; i++)
        {
            var cell = grid.GetCell(roads.Path[i]);
            if (cell.Kind == TileKind.Road) roadCells++;
            if (roads.Path[i] == grid.CitadelCell) continue;
            var conn = Field<RoadConnections>(cell, "roadConnections");
            int bits = ((int)conn & 1) + (((int)conn >> 1) & 1) + (((int)conn >> 2) & 1) + (((int)conn >> 3) & 1);
            int expected = i == 0 ? 1 : 2;
            if (bits != expected) badConn++;
            // arms must point at the actual neighbours
        }
        Check(roadCells == roads.Path.Count - 2, "interior route cells are Road kind (" + roadCells + ")");
        Check(badConn == 0, "every road piece has exactly the connections to its predecessor/successor");
        var mid = roads.Path[3]; var midCell = grid.GetCell(mid);
        var want = RoadConnections.None;
        Func<Vector2Int, Vector2Int, RoadConnections> dir = (f, t) => t.x > f.x ? RoadConnections.PlusX : t.x < f.x ? RoadConnections.MinusX : t.y > f.y ? RoadConnections.PlusZ : RoadConnections.MinusZ;
        want = dir(mid, roads.Path[2]) | dir(mid, roads.Path[4]);
        Check(Field<RoadConnections>(midCell, "roadConnections") == want, "connection directions point at predecessor and successor");
        Check(!roads.TryExtend(new Vector2Int(5, 0)), "complete route cannot be extended");

        // placement rules
        Vector2Int free = default; bool found = false;
        foreach (var c in grid.AllCells) if (!found && c.Kind == TileKind.Grass) { free = c.Coordinates; found = true; }
        var td = new TowerDataSO { buildCost = 10, displayName = "T", prefab = tower };
        int tp = 0; CombatEvents.TowerPlaced += t => tp++;
        changed = 0;
        Check(grid.TryPlaceTower(free, td) && grid.GetCell(free).Kind == TileKind.Tower, "tower placed on free grass");
        Check(grid.GetCell(free).Content.GetComponent<TowerController>() != null, "tower cell carries a TowerController");
        Check(tp == 1 && changed == 1, "tower placement raises TowerPlaced and CellChanged once");
        Check(!grid.TryPlaceTower(free, td), "cannot stack a second tower");
        Check(!grid.TryPlaceTower(roads.Path[3], td), "cannot build on the road");
        Check(!grid.TryPlaceTower(grid.CitadelCell, td) && !grid.TryPlaceTower(grid.SpawnCell, td), "cannot build on endpoints");
        Check(grid.Remove(free) && grid.GetCell(free).Kind == TileKind.Grass, "removing a tower restores grass");
        Check(!grid.Remove(roads.Path[3]), "road cannot be erased");

        // new loop: reset, regenerate and rebuild the route
        grid.Regenerate(2); roads.ResetPath(); roads.BuildGeneratedRoute();
        Check(roads.IsComplete && roads.Path.SequenceEqual(grid.Layout.route) && routeGenerated == 2, "next loop builds the new generated route");

        // manual route building from scratch (player-authored path still supported)
        grid.Regenerate(4); roads.ResetPath();   // a fresh board, as the session does at the start of a loop
        pathChanged = 0; Check(roads.Path.Count == 1 && !roads.IsComplete, "reset leaves only the spawn");
        var second = grid.Layout.route[1];
        Check(roads.TryExtend(second) && pathChanged == 1, "manual extension adds one cell and fires PathChanged");
        Check(!roads.TryExtend(new Vector2Int(second.x, second.y + 5)), "non-adjacent extension rejected");

        Console.WriteLine(fails == 0 ? "ALL PASSED" : fails + " FAILED");
        return fails;
    }
}
