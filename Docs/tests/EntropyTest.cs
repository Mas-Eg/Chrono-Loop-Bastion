using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using ChronoLoop;
using ChronoLoop.Data;
using ChronoLoop.Domain;
using ChronoLoop.Gameplay;
using ChronoLoop.World;

public static class EntropyTest
{
    static int fails;
    static void Check(bool ok, string w) { Console.WriteLine((ok ? "PASS " : "FAIL ") + w); if (!ok) fails++; }
    static bool Near(float a, float b, float e = 0.001f) => Math.Abs(a - b) <= e;
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static void Call(object o, string m, params object[] args) => o.GetType().GetMethod(m, Any).Invoke(o, args);
    static void SetField(object o, string f, object v) => o.GetType().GetField(f, Any).SetValue(o, v);
    static GameObject Model(float x0, float y0, float z0, float x1, float y1, float z1)
    { var g = new GameObject("model"); var r = g.AddComponent<Renderer>(); r.boxMin = new Vector3(x0, y0, z0); r.boxMax = new Vector3(x1, y1, z1); return g; }

    static GridSystem grid; static RoadBuilder roads; static ResourceManager res; static TimeLoopManager loop; static EntropyDirector director;
    static GameObject tile, towerModel;

    static void ResetStatics()
    {
        foreach (var t in new[] { typeof(CombatEvents), typeof(CardEvents), typeof(EnemyRegistry), typeof(HazardField) })
            t.GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        Scheduler.Reset(); Time.time = 0f; Time.timeScale = 1f; Time.deltaTime = 0.02f;
    }

    /// <summary>Fresh board with a complete generated route, a loop manager and an entropy director.</summary>
    static void World(int seed = 4242, bool withWaves = false)
    {
        ResetStatics(); GameObject.All.Clear();
        tile = Model(-1, -1, -0.175f, 1, 1, 0); towerModel = Model(-0.9f, -0.9f, -4.5f, 0.9f, 0.9f, 0);
        grid = new GameObject("grid").AddComponent<GridSystem>();
        grid.Configure(12, 8, 1f, tile, tile, tile, tile, tile, towerModel, towerModel);
        roads = new GameObject("roads").AddComponent<RoadBuilder>();
        res = new GameObject("res").AddComponent<ResourceManager>();
        loop = new GameObject("loop").AddComponent<TimeLoopManager>();
        grid.Generate(seed);
        foreach (var c in grid.AllCells.ToList())
            if (c.Kind != TileKind.Grass && c.Kind != TileKind.Spawn && c.Kind != TileKind.Citadel) grid.Remove(c.Coordinates);
        roads.ConfigureRoute(1f); roads.BuildGeneratedRoute();
        loop.BeginLoop();
        director = new GameObject("director").AddComponent<EntropyDirector>();
    }

    static EnemyController Enemy(EnemyDataSO data, bool echo = false)
    {
        var e = new GameObject("e").AddComponent<EnemyController>(); e.Init(data, roads.GetWorldPath(), 1f, null); if (echo) e.MarkEcho(); return e;
    }
    static EnemyDataSO EData(float hp = 50, float speed = 0f, bool boss = false, int gold = 7) => new EnemyDataSO { hp = hp, speed = speed, goldReward = gold, isBoss = boss, enrageSpeedMultiplier = 1f, visualScale = 1f, leakDamage = 1, flightHeight = 1f };

    public static int Main()
    {
        // ---- config thresholds
        var cfg = ScriptableObject.CreateInstance<EntropyConfigSO>();
        var expect = new (int v, EntropyState s)[] { (0, EntropyState.Stability), (24, EntropyState.Stability), (25, EntropyState.MinorAnomalies), (49, EntropyState.MinorAnomalies),
            (50, EntropyState.CellMutation), (69, EntropyState.CellMutation), (70, EntropyState.SevereDistortions), (89, EntropyState.SevereDistortions), (90, EntropyState.CycleEnding), (100, EntropyState.CycleEnding) };
        Check(expect.All(x => cfg.StateFor(x.v) == x.s), "five entropy states at the configured thresholds (boundaries 24/25, 49/50, 69/70, 89/90)");
        Check(cfg.RiftsPerWave(EntropyState.Stability) == 0 && cfg.RiftsPerWave(EntropyState.SevereDistortions) == 2 && cfg.MutationInterval(EntropyState.MinorAnomalies) == 0f && cfg.EchoFraction(EntropyState.CellMutation) == 0f,
            "stability has no effects; minor anomalies do not mutate; echoes start at severe distortions");

        // ---- haste and layered hazards
        var st = new StatusEffectSet();
        st.Apply(StatusEffectType.Haste, 0.5f, 2f, 0f);
        Check(Near(st.SpeedMultiplier, 1.5f) && st.IsHasted, "haste 50% -> speed x1.5");
        st.Apply(StatusEffectType.Slow, 0.4f, 2f, 0f);
        Check(Near(st.SpeedMultiplier, 0.9f), "slow 40% and haste 50% combine to x0.9");
        st.Tick(2.1f);
        Check(Near(st.SpeedMultiplier, 1f) && !st.IsHasted, "haste expires");
        var st2 = new StatusEffectSet(); st2.Apply(StatusEffectType.Haste, 0.5f, 2f, 0.9f);
        Check(Near(st2.SpeedMultiplier, 1.5f), "control resistance does not weaken haste");

        // ---- loop manager: state machine, collapse, carry-over
        World();
        var changes = new List<(EntropyState, EntropyState)>(); int collapses = 0, entropyEvents = 0;
        loop.EntropyStateChanged += (a, b) => changes.Add((a, b)); loop.CollapseReached += () => collapses++; loop.EntropyChanged += v => entropyEvents++;
        loop.AddEntropy(30);
        Check(loop.EntropyState == EntropyState.MinorAnomalies && changes.Count == 1 && changes[0].Item1 == EntropyState.Stability, "crossing 25 raises MinorAnomalies once");
        loop.AddEntropy(5);
        Check(changes.Count == 1 && entropyEvents == 2, "no state event inside a state");
        loop.AddEntropy(-10);
        Check(loop.CurrentEntropy == 25 && loop.EntropyState == EntropyState.MinorAnomalies, "relief lowers entropy");
        loop.AddEntropy(-5);
        Check(loop.EntropyState == EntropyState.Stability && changes.Last().Item2 == EntropyState.Stability, "relief can bring the state back down");
        loop.AddEntropy(200);
        Check(loop.CurrentEntropy == 100 && loop.EntropyState == EntropyState.CycleEnding && collapses == 1, "entropy is capped at 100 and collapse fires once");
        loop.AddEntropy(5);
        Check(collapses == 1, "collapse does not fire again");
        loop.CompleteLoop(false, 3, false, 1, true);
        var result = loop.Memory.recentLoops.Last();
        Check(result.endedByCollapse && result.finalEntropy == 100 && loop.Phase == LoopPhase.Failed, "collapsed loop is recorded as such");
        Check(loop.Memory.entropyResidue == 25, "25% of the final entropy is carried over (100 -> 25)");
        loop.BeginLoop();
        Check(loop.CurrentEntropy == 25 && loop.EntropyState == EntropyState.MinorAnomalies && loop.Memory.entropyResidue == 0, "next loop starts scarred by the residue, which is then spent");
        loop.CompleteLoop(true, 5, true, 1); 
        Check(loop.Memory.entropyResidue == 6, "a calm loop leaves a small scar (25 -> 6)");

        // ---- sources of entropy
        World(); var cfg2 = loop.EntropyConfig;
        CardEvents.RaiseCardPlayed(new TileDataSO { entropyCost = 4 }, Vector2Int.zero);
        Check(loop.CurrentEntropy == 4, "a card's entropy cost is charged when it is played");
        CardEvents.RaiseCardPlayed(new TileDataSO { entropyCost = 0 }, Vector2Int.zero);
        Check(loop.CurrentEntropy == 4, "a free card costs no entropy");
        var leaker = Enemy(EData()); CombatEvents.RaiseEnemyLeaked(leaker, 1);
        Check(loop.CurrentEntropy == 4 + cfg2.leakEntropy, "a leaking enemy destabilises time");
        int before = loop.CurrentEntropy;
        roads.ConfigureRoute(0.7f); roads.ResetPath(); grid.Regenerate(5); roads.ResetPath(); roads.BuildGeneratedRoute();
        Check(loop.CurrentEntropy == before, "a generated route costs no entropy");
        var next = grid.Layout.route[roads.Path.Count];
        roads.TryExtend(next);
        Check(loop.CurrentEntropy == before + cfg2.roadPieceEntropy, "a road piece laid by the player costs entropy");
        roads.TryUndo();
        Check(loop.CurrentEntropy == before + cfg2.roadPieceEntropy, "taking a piece back is not refunded");
        loop.AddEntropy(40);
        var boss = Enemy(EData(10, boss: true)); int e0 = loop.CurrentEntropy;
        boss.Hit(100, false);
        Check(loop.CurrentEntropy == e0 - cfg2.bossDefeatedRelief, "killing the boss relieves entropy");
        var bossEcho = Enemy(EData(10, boss: true), echo: true); int e1 = loop.CurrentEntropy;
        bossEcho.Hit(100, false);
        Check(loop.CurrentEntropy == e1, "a ghost boss gives no relief");
        loop.CompleteLoop(true, 5, false, 0);
        Check(loop.Memory.recentLoops.Last().bossDefeated, "the boss kill is recorded in the loop result");

        // ---- echo enemies pay nothing
        World(); int gold = 0; CombatEvents.EnemyKilled += (en, g) => gold += g;
        var ghost = Enemy(EData(10, gold: 9), echo: true); ghost.Hit(99, false);
        var real = Enemy(EData(10, gold: 9)); real.Hit(99, false);
        Check(gold == 9 && ghost.IsEcho, "an echo pays no gold, a real enemy does");

        // ---- rifts
        World(); loop.AddEntropy(25);
        Check(director.State == EntropyState.MinorAnomalies, "director follows the loop's state");
        Call(director, "OnWaveStarted", 1);
        Check(director.ActiveRiftCount == 1 && loop.CurrentEntropy == 25 + cfg2.waveStartEntropy, "a wave start opens one rift (minor anomalies) and adds wave entropy");
        var riftLine = director.Log.Last(); Check(riftLine.Contains("temporal rift"), "the rift is announced");
        // find the rift cell via hazard: route cell or neighbour with haste
        Vector2Int hasteCell = default; bool hasHaste = false;
        foreach (var c in grid.AllCells) if (HazardField.TryGet(c.Coordinates, out Hazard hz) && hz.haste > 0) { hasteCell = c.Coordinates; hasHaste = true; }
        Check(hasHaste && Near(HazardField.TryGet(hasteCell, out Hazard h2) ? h2.haste : 0f, loop.EntropyConfig.riftHaste), "the rift publishes a haste zone");
        var riderRoute = roads.GetWorldPath();
        var rider = Enemy(EData(100, 0f)); rider.transform.position = grid.CellToWorld(hasteCell);
        Time.deltaTime = 0.02f; Call(rider, "Update");
        Check(rider.Status.IsHasted, "an enemy standing in the rift zone is hasted");
        var flyer = Enemy(new EnemyDataSO { hp = 100, speed = 0f, movement = MovementType.Air, enrageSpeedMultiplier = 1f, visualScale = 1f, flightHeight = 1f }); flyer.transform.position = grid.CellToWorld(hasteCell);
        Call(flyer, "Update"); Check(!flyer.Status.IsHasted, "flying enemies ignore rifts");
        Time.time += loop.EntropyConfig.riftLifetime + 1f; Time.deltaTime = 0.02f; Call(director, "Update");
        Check(director.ActiveRiftCount == 0 && !HazardField.TryGet(hasteCell, out Hazard gone), "the rift expires and its zone disappears");
        loop.AddEntropy(45); // 78 -> severe
        Call(director, "OnWaveStarted", 2);
        Check(director.State == EntropyState.SevereDistortions && director.ActiveRiftCount == 2, "severe distortions open two rifts per wave");
        var rifts = Enumerable.Range(0, 1).Select(_ => string.Join("|", director.Log.Where(l => l.Contains("rift")))).First();

        // determinism of rift placement
        Func<int, string> Run = seed => { World(seed); loop.AddEntropy(60); Call(director, "OnWaveStarted", 1); Call(director, "OnWaveStarted", 2); return string.Join("|", director.Log.Where(l => l.Contains("rift"))); };
        Check(Run(4242) == Run(4242) && Run(4242) != Run(7), "rift placement is deterministic per world seed");

        // ---- mutation
        World(); loop.AddEntropy(55);
        var routeKinds = roads.Path.ToDictionary(p => p, p => grid.GetCell(p).Kind);
        var tw = new TowerDataSO { buildCost = 1, displayName = "T", prefab = towerModel, id = "t" };
        var spots = grid.AllCells.Where(c => c.Kind == TileKind.Grass && c.Coordinates != grid.SpawnCell && c.Coordinates != grid.CitadelCell).Select(c => c.Coordinates).ToList();
        grid.TryPlaceTower(spots[0], tw);
        var wellCard = new TileDataSO { type = TileType.Structure, effectMagnitude = 0.5f };
        grid.TryPlaceCard(spots[1], TileKind.Structure, wellCard);
        for (int i = 2; i < 14; i++) grid.TryPlace(spots[i], TileKind.Forest);
        int mutated = 0, protectedHit = 0;
        for (int i = 0; i < 300; i++)
        {
            var snapshot = grid.AllCells.ToDictionary(c => c.Coordinates, c => c.Kind);
            if (director.MutateRandomCell()) mutated++;
            foreach (var c in grid.AllCells)
            {
                bool changed = snapshot[c.Coordinates] != c.Kind;
                if (changed && (snapshot[c.Coordinates] == TileKind.Road || snapshot[c.Coordinates] == TileKind.Tower || snapshot[c.Coordinates] == TileKind.Structure ||
                    snapshot[c.Coordinates] == TileKind.Spawn || snapshot[c.Coordinates] == TileKind.Citadel || grid.Layout.reserved.Contains(c.Coordinates))) protectedHit++;
            }
        }
        Check(mutated > 250, "cells mutate when asked (" + mutated + "/300)");
        Check(protectedHit == 0, "roads, towers, structures, endpoints and the generated route never mutate");
        Check(grid.GetCell(spots[0]).Kind == TileKind.Tower && grid.GetCell(spots[1]).Kind == TileKind.Structure, "player towers and wells survive 300 mutations");
        Check(roads.Path.All(p => grid.GetCell(p).Kind == routeKinds[p]), "the route is intact after mutations");
        Check(director.Log.Any(l => l.Contains("mutates")), "mutations are announced");
        var kinds = grid.AllCells.Select(c => c.Kind).Distinct().Count();
        Check(kinds >= 6, "mutation produces a variety of terrain (" + kinds + " kinds present)");

        // ---- heirloom inheritance
        World();
        var t3 = new TowerDataSO { id = "arch_l3", displayName = "Archer L3", buildCost = 40, prefab = towerModel, upgradeCost = 0 };
        var t2 = new TowerDataSO { id = "arch_l2", displayName = "Archer L2", buildCost = 40, prefab = towerModel, upgradeCost = 80, nextTier = t3 };
        var t1 = new TowerDataSO { id = "arch", displayName = "Archer", buildCost = 40, prefab = towerModel, upgradeCost = 50, nextTier = t2 };
        var other = new TowerDataSO { id = "mage", displayName = "Mage", buildCost = 60, prefab = towerModel, upgradeCost = 50 };
        var catalog = new[] { t1, other };
        var free = grid.AllCells.Where(c => c.Kind == TileKind.Grass && c.Coordinates != grid.SpawnCell && c.Coordinates != grid.CitadelCell).Select(c => c.Coordinates).ToList();
        res.Wallet.AddGold(1000);
        grid.TryPlaceTower(free[0], t1); grid.TryPlaceTower(free[1], other); grid.TryPlaceTower(free[2], t1);
        var best = grid.GetCell(free[2]).Content.GetComponent<TowerController>(); best.Upgrade(res); best.Upgrade(res);
        Check(best.Level == 3 && best.Data == t3, "setup: a level-3 tower");
        var saved = LoopInheritance.Capture(grid, 1, 7);
        Check(saved.Count == 1 && saved[0].towerId == "arch_l3" && saved[0].level == 3 && saved[0].x == free[2].x && saved[0].fromLoop == 7, "the highest-level tower is chosen as the heirloom");
        Check(LoopInheritance.Capture(grid, 0, 7).Count == 0 && LoopInheritance.Capture(grid, 5, 7).Count == 3, "count limits the heirlooms");
        Check(LoopInheritance.Resolve("arch_l3", catalog) == t3 && LoopInheritance.Resolve("nope", catalog) == null, "tower ids resolve through upgrade chains");

        grid.Regenerate(8); roads.ResetPath(); roads.BuildGeneratedRoute();
        int placed = LoopInheritance.Restore(grid, saved, catalog);
        var back = grid.GetCell(new Vector2Int(saved[0].x, saved[0].y));
        TowerController heir = null; foreach (var c in grid.AllCells) if (c.Kind == TileKind.Tower) heir = c.Content.GetComponent<TowerController>();
        Check(placed == 1 && heir != null && heir.Data == t3 && heir.Level == 3 && heir.IsHeirloom && heir.HeirloomFromLoop == 7, "the heirloom stands again with its level and is marked");
        Vector2Int heirCell = Vector2Int.zero; foreach (var c in grid.AllCells) if (c.Kind == TileKind.Tower) heirCell = c.Coordinates;
        Check(!grid.Layout.reserved.Contains(heirCell), "the heirloom never sits on the generated route");

        // blocked original cell: nearest free cell is used
        grid.Regenerate(9); roads.ResetPath(); roads.BuildGeneratedRoute();
        var wanted = new Vector2Int(saved[0].x, saved[0].y);
        var blockingSaved = new List<InheritedTowerSave> { new InheritedTowerSave { towerId = "arch", x = grid.Layout.route[3].x, y = grid.Layout.route[3].y, level = 1, fromLoop = 2 } };
        Check(LoopInheritance.Restore(grid, blockingSaved, catalog) == 1, "a heirloom whose cell is now road moves to a nearby free cell");
        Check(LoopInheritance.Restore(grid, new List<InheritedTowerSave> { new InheritedTowerSave { towerId = "missing", x = 1, y = 1 } }, catalog) == 0, "an unknown tower id is skipped safely");

        // ---- echoes of the past through the real wave director (coroutines pumped by the test)
        ResetStatics(); World();
        var prefab = new GameObject("enemyPrefab"); prefab.cloneTypes.Add(typeof(EnemyController));
        var raider = new EnemyDataSO { id = "raider", hp = 30, speed = 0f, goldReward = 5, enrageSpeedMultiplier = 1f, visualScale = 1f, prefab = prefab, leakDamage = 1, flightHeight = 1f };
        var wardenData = new EnemyDataSO { id = "boss", hp = 300, speed = 0f, goldReward = 50, isBoss = true, enrageSpeedMultiplier = 1f, visualScale = 1f, prefab = prefab, leakDamage = 5, flightHeight = 1f };
        var swarm = new EnemyDataSO { id = "swarm", hp = 10, speed = 0f, goldReward = 2, enrageSpeedMultiplier = 1f, visualScale = 1f, prefab = prefab, leakDamage = 1, flightHeight = 1f };
        Func<int, List<WaveConfigSO.Spawn>, WaveConfigSO> mk = (n, sp) => new WaveConfigSO { wave = n, spawns = sp };
        var w1 = mk(1, new List<WaveConfigSO.Spawn> { new WaveConfigSO.Spawn { enemy = raider, count = 5, delay = 0.5f, interval = 0.5f }, new WaveConfigSO.Spawn { enemy = wardenData, count = 1, delay = 0.5f, interval = 0.5f } });
        var w2 = mk(2, new List<WaveConfigSO.Spawn> { new WaveConfigSO.Spawn { enemy = swarm, count = 3, delay = 0.5f, interval = 0.5f } });
        var wd = new GameObject("waves").AddComponent<WaveDirector>();
        SetField(wd, "waves", new List<WaveConfigSO> { w1, w2 }); SetField(wd, "entropy", director); SetField(director, "waves", wd);
        Call(director, "OnDisable"); Call(director, "OnEnable");
        loop.AddEntropy(85);   // severe distortions; stays severe even after the boss relief (-15)
        Call(wd, "StartRun");

        Func<IEnumerable<EnemyController>> allEnemies = () => GameObject.All.Where(g => !g.destroyed).Select(g => g.GetComponent<EnemyController>()).Where(e => e != null && e.Alive);
        int maxEchoes = 0; int echoesBeforeWave2 = 0; bool sawWave2 = false; int mutationsLogged = 0; bool runDone = false;
        wd.RunCompleted += () => runDone = true;
        int echoKills = 0, bossEchoes = 0; CombatEvents.EnemyKilled += (en, g) => { if (en.IsEcho) { echoKills++; if (en.IsBoss) bossEchoes++; } };
        for (int step = 0; step < 2400 && !runDone; step++)
        {
            Scheduler.Pump(0.25f); Call(director, "Update");
            if (wd.CurrentWave == 1) echoesBeforeWave2 = Math.Max(echoesBeforeWave2, allEnemies().Count(e => e.IsEcho));
            if (wd.CurrentWave == 2) { sawWave2 = true; maxEchoes = Math.Max(maxEchoes, allEnemies().Count(e => e.IsEcho)); }
            foreach (var e in allEnemies().ToList()) if (e.Data != null && (e.IsEcho || wd.CurrentWave >= 1)) { if (e.Data.isBoss && !e.IsEcho && step % 3 != 0) continue; e.Hit(1e6f, false); }
        }
        mutationsLogged = director.Log.Count(l => l.Contains("mutates"));
        Check(echoesBeforeWave2 == 0, "no echoes in the first wave (there is no past yet)");
        Check(echoKills == 2 && bossEchoes == 0 && maxEchoes >= 1, "severe distortions replay 40% of wave 1 as ghosts: ceil(5 x 0.4) = 2 raiders, never the boss (ghosts " + echoKills + ")");
        Check(director.Log.Any(l => l.Contains("Echoes of wave 1 rise: 2 ghosts")), "the echoes are announced with their number");
        Check(runDone, "the run completes only after the echo spawner has finished");
        Check(loop.CurrentEntropy > 70 && loop.CurrentEntropy < 100, "wave starts raised entropy without collapsing (" + loop.CurrentEntropy + ")");

        // stability: no echoes at all
        ResetStatics(); World();
        wd = new GameObject("waves2").AddComponent<WaveDirector>();
        SetField(wd, "waves", new List<WaveConfigSO> { w1, w2 }); SetField(wd, "entropy", director); SetField(director, "waves", wd);
        Call(director, "OnDisable"); Call(director, "OnEnable");
        bool calmDone = false; wd.RunCompleted += () => calmDone = true;
        Call(wd, "StartRun"); int ghosts = 0;
        for (int step = 0; step < 2400 && !calmDone; step++)
        {
            Scheduler.Pump(0.25f);
            ghosts = Math.Max(ghosts, allEnemies().Count(e => e.IsEcho));
            foreach (var e in allEnemies().ToList()) e.Hit(1e6f, false);
        }
        Check(ghosts == 0 && calmDone, "at stability the whole run completes without echoes");

        Console.WriteLine(fails == 0 ? "ALL PASSED" : fails + " FAILED");
        return fails;
    }
}
