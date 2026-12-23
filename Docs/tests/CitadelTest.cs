using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using ChronoLoop;
using ChronoLoop.Data;
using ChronoLoop.Domain;
using ChronoLoop.Gameplay;

public static class CitadelTest
{
    static int fails;
    static void Check(bool ok, string w) { Console.WriteLine((ok ? "PASS " : "FAIL ") + w); if (!ok) fails++; }
    static bool Near(float a, float b, float e = 0.001f) => Math.Abs(a - b) <= e;
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static void Call(object o, string m) => o.GetType().GetMethod(m, Any).Invoke(o, null);
    static void SetField(object o, string f, object v) => o.GetType().GetField(f, Any).SetValue(o, v);
    static GameObject Model(float x0, float y0, float z0, float x1, float y1, float z1)
    { var g = new GameObject("model"); var r = g.AddComponent<Renderer>(); r.boxMin = new Vector3(x0, y0, z0); r.boxMax = new Vector3(x1, y1, z1); return g; }

    static GridSystem grid; static RoadBuilder roads; static ResourceManager res; static TimeLoopManager loop; static CitadelManager citadel; static GameObject towerModel, tile;

    static CitadelEffect Fx(CitadelEffectType t, float per) => new CitadelEffect { type = t, perLevel = per };
    static CitadelBuildingDefinition Mod(string id, params CitadelEffect[] fx) =>
        new CitadelBuildingDefinition { buildingId = id, displayName = id, maximumLevel = 5, upgradeCosts = new List<int> { 2, 3, 5, 8 }, effects = fx.ToList(), color = Color.white };

    // The same table the scene builder creates.
    static List<CitadelBuildingDefinition> Modules() => new List<CitadelBuildingDefinition>
    {
        Mod("central_tower", Fx(CitadelEffectType.CitadelMaxHp, 5f), Fx(CitadelEffectType.CitadelCannonDamage, 6f)),
        Mod("magic_core", Fx(CitadelEffectType.ManaPerSecond, 0.25f), Fx(CitadelEffectType.StartingMana, 1f)),
        Mod("arsenal", Fx(CitadelEffectType.TowerDamagePercent, 6f), Fx(CitadelEffectType.TowerUpgradeDiscountPercent, 8f)),
        Mod("time_altar", Fx(CitadelEffectType.HeirloomTowers, 0.5f), Fx(CitadelEffectType.EntropyCarryReductionPercent, 15f), Fx(CitadelEffectType.StartingEntropyReduction, 1f)),
        Mod("treasury", Fx(CitadelEffectType.StartingGold, 25f), Fx(CitadelEffectType.KillGoldPercent, 5f), Fx(CitadelEffectType.CompletionShards, 0.5f)),
        Mod("cartographer_hall", Fx(CitadelEffectType.DrawIntervalReduction, 0.25f), Fx(CitadelEffectType.RoutePrebuiltPercent, 5f)),
    };

    static void World()
    {
        foreach (var t in new[] { typeof(CombatEvents), typeof(CardEvents), typeof(EnemyRegistry), typeof(HazardField), typeof(CitadelBonuses) })
            t.GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        Scheduler.Reset(); GameObject.All.Clear(); Time.time = 0; Time.timeScale = 1;
        tile = Model(-1, -1, -0.175f, 1, 1, 0); towerModel = Model(-0.9f, -0.9f, -4.5f, 0.9f, 0.9f, 0);
        grid = new GameObject("grid").AddComponent<GridSystem>();
        grid.Configure(12, 8, 1f, tile, tile, tile, tile, tile, towerModel, towerModel);
        roads = new GameObject("roads").AddComponent<RoadBuilder>();
        loop = new GameObject("loop").AddComponent<TimeLoopManager>();
        grid.Generate(4242);
        foreach (var c in grid.AllCells.ToList()) if (c.Kind != TileKind.Grass && c.Kind != TileKind.Spawn && c.Kind != TileKind.Citadel) grid.Remove(c.Coordinates);
        roads.ConfigureRoute(1f); roads.BuildGeneratedRoute();
        citadel = new GameObject("citadel").AddComponent<CitadelManager>();
        SetField(citadel, "buildings", Modules()); Call(citadel, "Awake");   // Awake again with the module list set
        res = new GameObject("res").AddComponent<ResourceManager>();
        loop.BeginLoop();
    }

    /// <summary>Ends the loop and grants shards, then upgrades a module to the wanted level.</summary>
    static void Level(string id, int level)
    {
        if (loop.Phase == LoopPhase.Active) loop.CompleteLoop(true, 5, false, 0);
        loop.AddChronoshards(100);
        while (citadel.GetLevel(id) < level) if (citadel.TryUpgrade(id) != UpgradeResult.Ok) throw new Exception("could not upgrade " + id);
        if (loop.Phase != LoopPhase.Active) loop.BeginLoop();
    }

    static void StepProjectiles()
    {
        foreach (var go in GameObject.All.ToArray())
        {
            var p = go.GetComponent<ProjectileController>();
            if (p != null && go.activeSelf && !go.destroyed) { Time.deltaTime = 0.02f; Call(p, "Update"); }
        }
    }

    public static int Main()
    {
        // ---- definition math and text
        var def = Mod("x", Fx(CitadelEffectType.CitadelMaxHp, 5f), Fx(CitadelEffectType.StartingMana, 1f));
        Check(Near(def.ValueAt(CitadelEffectType.CitadelMaxHp, 1), 0f) && Near(def.ValueAt(CitadelEffectType.CitadelMaxHp, 4), 15f), "effects grow linearly from level 1 (0 at L1, +15 at L4)");
        Check(def.CostFrom(1) == 2 && def.CostFrom(4) == 8 && def.CostFrom(5) == -1 && def.CostFrom(0) == -1, "upgrade costs per level, none at the maximum");
        Check(def.Describe(3) == "Citadel HP +10; +2 starting mana", "level text lists every effect (" + def.Describe(3) + ")");
        Check(CitadelEffectText.Format(CitadelEffectType.CitadelCannonDamage, 0f) == "no cannon", "level 1 central tower has no cannon");

        // ---- manager: upgrades, costs, rules
        World();
        Check(citadel.TotalLevels == 6 && citadel.Stage == 1, "six modules start at level 1 (stage 1)");
        Check(citadel.TryUpgrade("arsenal") == UpgradeResult.LoopActive, "no upgrades while a loop is running");
        loop.CompleteLoop(true, 5, false, 0);
        Check(citadel.TryUpgrade("arsenal") == UpgradeResult.NotEnoughShards, "no shards, no upgrade");
        Check(citadel.TryUpgrade("nope") == UpgradeResult.UnknownModule, "unknown module is refused");
        loop.AddChronoshards(30); int changed = 0; citadel.Changed += () => changed++;
        CitadelBuildingDefinition upgraded = null; int newLevel = 0; citadel.BuildingUpgraded += (d, l) => { upgraded = d; newLevel = l; };
        int shards0 = citadel.Shards;
        Check(citadel.TryUpgrade("central_tower") == UpgradeResult.Ok && citadel.Shards == shards0 - 2 && citadel.GetLevel("central_tower") == 2, "upgrade spends the listed cost and raises the level");
        Check(upgraded != null && upgraded.buildingId == "central_tower" && newLevel == 2 && changed == 1, "upgrade raises BuildingUpgraded and Changed");
        Check(citadel.NextCost("central_tower") == 3, "next cost shown for the next level");
        for (int i = 0; i < 3; i++) citadel.TryUpgrade("central_tower");
        Check(citadel.GetLevel("central_tower") == 5 && citadel.NextCost("central_tower") == -1 && citadel.TryUpgrade("central_tower") == UpgradeResult.MaxLevel, "levels stop at 5 (total cost 2+3+5+8 = 18)");
        Check(citadel.Shards == shards0 - 18, "maxing a module cost exactly 18 shards");

        // persistence across a reload of the manager
        var again = new GameObject("citadel2").AddComponent<CitadelManager>(); SetField(again, "buildings", Modules()); Call(again, "Awake");
        Check(again.GetLevel("central_tower") == 5 && again.GetLevel("arsenal") == 1, "levels persist in the save data and are read back");

        // ---- Central Tower: hit points and cannon
        World(); var health = new GameObject("hp").AddComponent<CitadelHealth>();
        Check(health.MaxHP == 20 && health.HP == 20, "base Citadel has 20 HP");
        Level("central_tower", 3);
        Check(health.MaxHP == 30, "Central Tower L3: +10 max HP");
        health.ResetHealth(); Check(health.HP == 30, "a new loop starts at the raised maximum");
        health.Damage(7); health.Restore(100); Check(health.HP == 30, "healing cannot pass the raised maximum");

        World(); var cannon = new GameObject("cannon").AddComponent<CitadelCannon>(); var eData = new EnemyDataSO { hp = 100, speed = 0f, enrageSpeedMultiplier = 1f, visualScale = 1f, leakDamage = 1, flightHeight = 1f };
        Func<EnemyController> near = () => { var e = new GameObject("e").AddComponent<EnemyController>(); e.Init(eData, roads.GetWorldPath(), 1f, null); e.transform.position = grid.CellToWorld(grid.CitadelCell) + new Vector3(1f, 0f, 0f); return e; };
        var target = near();
        Check(!cannon.Active, "level 1: no cannon");
        for (int i = 0; i < 150; i++) { Time.deltaTime = 0.02f; Call(cannon, "Update"); StepProjectiles(); }
        Check(Near(target.CurrentHealth, 100f), "an inactive cannon never fires");
        Level("central_tower", 2); Check(cannon.Active && Near(cannon.Damage, 6f), "level 2: cannon with 6 damage");
        for (int i = 0; i < 150; i++) { Time.deltaTime = 0.02f; Call(cannon, "Update"); StepProjectiles(); }
        Check(target.CurrentHealth < 100f && target.CurrentHealth >= 100f - 6f * 5, "the cannon shoots enemies next to the Citadel (hp " + target.CurrentHealth + ")");
        var far = near(); far.transform.position = grid.CellToWorld(grid.CitadelCell) + new Vector3(5f, 0f, 0f); float farHp = far.CurrentHealth;
        target.Hit(1e6f, false);
        for (int i = 0; i < 150; i++) { Time.deltaTime = 0.02f; Call(cannon, "Update"); StepProjectiles(); }
        Check(Near(far.CurrentHealth, farHp), "the cannon ignores enemies outside its range");

        // ---- Magic Core
        World(); Check(Near(res.TotalManaPerSecond, 1f) && res.Wallet.Mana == 5, "base economy: 1 mana/s, 5 starting mana");
        Level("magic_core", 3);
        Check(Near(res.TotalManaPerSecond, 1.5f), "Magic Core L3: +0.5 mana/s");
        res.ResetForNewRun(); Check(res.Wallet.Mana == 7, "Magic Core L3: +2 starting mana on the next run");

        // ---- Arsenal
        World(); var tw3 = new TowerDataSO { id = "a3", buildCost = 1, prefab = towerModel, damage = 10, attacksPerSecond = 1, range = 3 };
        var tw1 = new TowerDataSO { id = "a1", buildCost = 1, prefab = towerModel, damage = 10, attacksPerSecond = 1, range = 3, upgradeCost = 50, nextTier = tw3 };
        var spot = grid.AllCells.First(c => c.Kind == TileKind.Grass && c.Coordinates != grid.SpawnCell && c.Coordinates != grid.CitadelCell).Coordinates;
        grid.TryPlaceTower(spot, tw1); var tower = grid.GetCell(spot).Content.GetComponent<TowerController>();
        Check(Near(tower.CurrentDamage, 10f) && tower.UpgradeCost == 50, "base tower: 10 damage, upgrade costs 50");
        Level("arsenal", 3);
        Check(Near(tower.CurrentDamage, 11.2f) && tower.UpgradeCost == 42, "Arsenal L3: +12% damage, upgrade costs 42 (-16%)");
        res.Wallet.AddGold(1000); int gold = res.Wallet.Gold; tower.Upgrade(res);
        Check(res.Wallet.Gold == gold - 42, "the discounted price is what is actually charged");
        Level("arsenal", 5); Check(Near(CitadelBonuses.UpgradeCostMultiplier, 0.68f), "Arsenal L5: -32% upgrade cost");

        // ---- Altar of Time
        World(); Check(CitadelBonuses.HeirloomTowers == 0, "no extra heirlooms at level 1");
        Level("time_altar", 3); Check(CitadelBonuses.HeirloomTowers == 1, "Altar L3: +1 heirloom tower");
        Level("time_altar", 5); Check(CitadelBonuses.HeirloomTowers == 2, "Altar L5: +2 heirloom towers");
        World(); Level("time_altar", 3);
        loop.AddEntropy(100); // collapse
        loop.CompleteLoop(false, 3, false, 0, true);
        Check(loop.Memory.entropyResidue == 18, "Altar L3: carry-over 25 x 0.70 = 18 (instead of 25)");
        loop.BeginLoop();
        Check(loop.CurrentEntropy == 16, "Altar L3: -2 starting entropy (18 -> 16)");

        // ---- Treasury
        World(); Check(res.Wallet.Gold == 100, "base starting gold 100");
        Level("treasury", 3); res.ResetForNewRun();
        Check(res.Wallet.Gold == 150, "Treasury L3: +50 starting gold");
        int paid = 0; res.Wallet.SpendGold(res.Wallet.Gold); var money = new GameObject("m").AddComponent<EnemyController>(); money.Init(new EnemyDataSO { hp = 5, goldReward = 10, speed = 0, enrageSpeedMultiplier = 1, visualScale = 1, flightHeight = 1 }, roads.GetWorldPath(), 1f, null);
        money.Hit(100, false); paid = res.Wallet.Gold;
        Check(paid == 11, "Treasury L3: +10% gold from kills (10 -> 11)");
        var cfg = loop.EntropyConfig;
        Check(LoopRewards.Fragments(cfg, true, 5, true, CitadelBonuses.ExtraCompletionShards) == 2 + 2 + 1 + 1, "reward: 5 waves (2) + boss (2) + survived (1) + Treasury L3 (1) = 6");
        Check(LoopRewards.Fragments(cfg, false, 3, false, 0) == 1 && LoopRewards.Fragments(cfg, false, 0, false, 0) == 0, "a lost loop pays a share per cleared wave only");

        // ---- Cartographer's Hall
        World(); var deckObj = new GameObject("deck").AddComponent<DeckController>();
        var forest = new TileDataSO { type = TileType.Forest, requiredCartographerLevel = 1 }; var ruins = new TileDataSO { type = TileType.Ruins, requiredCartographerLevel = 2 };
        var rift = new TileDataSO { type = TileType.Anomaly, requiredCartographerLevel = 3 }; var well = new TileDataSO { type = TileType.Structure, requiredCartographerLevel = 4 };
        SetField(deckObj, "startingDeck", new List<TileDataSO> { forest, ruins, rift, well });
        Func<int> deckSize = () => { deckObj.ResetDeck(1); return deckObj.Hand.Count + deckObj.DrawPileCount; };
        Check(deckSize() == 1 && Near(deckObj.DrawInterval, 2.5f), "level 1: only the basic card, cards every 2.5 s");
        Level("cartographer_hall", 2); Check(deckSize() == 2, "Cartographer L2 adds Ruins");
        Level("cartographer_hall", 3); Check(deckSize() == 3 && Near(deckObj.DrawInterval, 2.0f), "L3 adds Chrono Rift, cards every 2.0 s");
        Level("cartographer_hall", 4); Check(deckSize() == 4 && Near(deckObj.DrawInterval, 1.75f), "L4 adds Mana Well, cards every 1.75 s");
        Level("cartographer_hall", 5); Check(Near(deckObj.DrawInterval, 1.5f), "L5: cards every 1.5 s");
        roads.ConfigureRoute(0.7f); Check(Near(roads.EffectivePrebuiltFraction, 0.9f), "L5: 70% + 20% of the route is pre-laid");
        roads.ConfigureRoute(0.85f); Check(Near(roads.EffectivePrebuiltFraction, 0.95f), "pre-laid share is capped at 95%");
        roads.ConfigureRoute(1f); Check(Near(roads.EffectivePrebuiltFraction, 1f), "a fully pre-laid route stays complete");

        // ---- development stages and visuals
        World(); var visuals = new GameObject("vis").AddComponent<CitadelVisuals>(); Call(visuals, "Awake"); visuals.Refresh();
        Func<Transform> visual = () => grid.GetCell(grid.CitadelCell).transform.Find("CitadelVisual");
        Check(citadel.Stage == 1 && visuals.PylonCount == 6, "stage 1 with one pylon per module");
        float scale1 = visual().localScale.x;
        Level("arsenal", 4); // total 9 -> still stage 1
        Check(citadel.TotalLevels == 9 && citadel.Stage == 1, "stage rises only at the thresholds (9 levels: still 1)");
        Level("magic_core", 2); Check(citadel.TotalLevels == 10 && citadel.Stage == 2, "10 levels: stage 2");
        Check(visual().localScale.x > scale1 * 1.06f && visual().localScale.x < scale1 * 1.08f, "the Citadel model grows with the stage (" + scale1 + " -> " + visual().localScale.x + ")");
        Level("arsenal", 5); Level("magic_core", 5); Level("treasury", 4);
        Check(citadel.TotalLevels == 17 && citadel.Stage == 3, "17 levels: stage 3");
        foreach (var id in new[] { "central_tower", "time_altar", "cartographer_hall", "treasury" }) Level(id, 5);
        Check(citadel.TotalLevels == 30 && citadel.Stage == 5, "all modules maxed: stage 5");
        Check(grid.GetCell(grid.CitadelCell).transform.children.Any(t => t.gameObject.name == "CitadelCrown"), "stage 5 adds the golden crown");
        var pylons = grid.GetCell(grid.CitadelCell).transform.children.Where(t => t.gameObject.name == "ModulePylon").ToList();
        Check(pylons.Count == 6 && pylons.All(p => Near(p.localScale.y, (0.25f + 0.2f * 4) * 0.5f, 0.001f)), "maxed pylons are all level-5 tall");
        grid.Regenerate(9);
        Check(grid.GetCell(grid.CitadelCell).transform.children.Count(t => t.gameObject.name == "ModulePylon") == 6, "a new world gets its pylons back");

        Console.WriteLine(fails == 0 ? "ALL PASSED" : fails + " FAILED");
        return fails;
    }
}
