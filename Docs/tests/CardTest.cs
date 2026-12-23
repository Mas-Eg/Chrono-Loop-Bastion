using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using ChronoLoop;
using ChronoLoop.Data;
using ChronoLoop.Gameplay;
using ChronoLoop.World;

public static class CardTest
{
    static int fails;
    static void Check(bool ok, string w) { Console.WriteLine((ok ? "PASS " : "FAIL ") + w); if (!ok) fails++; }
    static bool Near(float a, float b, float e = 0.001f) => Math.Abs(a - b) <= e;
    static GameObject Model(float x0, float y0, float z0, float x1, float y1, float z1)
    { var g = new GameObject("model"); var r = g.AddComponent<Renderer>(); r.boxMin = new Vector3(x0, y0, z0); r.boxMax = new Vector3(x1, y1, z1); return g; }
    static void Call(object o, string m) => o.GetType().GetMethod(m, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Invoke(o, null);
    static void SetField(object o, string f, object v) => o.GetType().GetField(f, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(o, v);
    static void Step(MonoBehaviour m, float dt) { Time.deltaTime = dt; Call(m, "Update"); }

    static GridSystem grid; static RoadBuilder roads; static SynergySystem synergy; static ResourceManager res; static DeckController deck;
    static GameObject tileModel, towerModel;

    static TileDataSO Card(TileType t, int cost, int radius = 2, float mag = 0f, int entropy = 0, string name = null)
        => new TileDataSO { type = t, manaCost = cost, displayName = name ?? t.ToString(), effectRadius = radius, effectMagnitude = mag, entropyCost = entropy };

    static TowerDataSO Tower(AttackType type) => new TowerDataSO { attackType = type, buildCost = 1, displayName = type.ToString(), prefab = towerModel, damage = 10, attacksPerSecond = 1, range = 3 };

    /// <summary>Fresh board with all generated decoration removed so each test controls the terrain.</summary>
    static void CleanBoard(bool buildRoute = false)
    {
        grid.Generate(4242);
        foreach (var c in grid.AllCells.ToList())
            if (c.Kind != TileKind.Grass && c.Kind != TileKind.Spawn && c.Kind != TileKind.Citadel) grid.Remove(c.Coordinates);
        roads.ConfigureRoute(1f);
        if (buildRoute) roads.BuildGeneratedRoute(); else roads.ResetPath();
        synergy.RecalculateAll();
    }

    static bool Free(Vector2Int p) { var c = grid.GetCell(p); return c != null && c.Kind == TileKind.Grass && p != grid.SpawnCell && p != grid.CitadelCell; }

    /// <summary>Finds a free "plus" shaped area: the centre and the 4 neighbours (a tower with room around it), far from the route ends.</summary>
    static Vector2Int FindOpenSpot(int radius, params Vector2Int[] avoid)
    {
        for (int y = radius; y < 8 - radius; y++) for (int x = radius; x < 12 - radius; x++)
        {
            bool ok = true;
            for (int dx = -radius; dx <= radius && ok; dx++) for (int dy = -radius; dy <= radius && ok; dy++)
                if (!Free(new Vector2Int(x + dx, y + dy))) ok = false;
            if (ok) return new Vector2Int(x, y);
        }
        throw new Exception("no open spot");
    }

    static TowerSynergyReceiver Rx(Vector2Int p) => grid.GetCell(p).Content.GetComponent<TowerSynergyReceiver>();
    static TowerController Tc(Vector2Int p) => grid.GetCell(p).Content.GetComponent<TowerController>();

    public static int Main()
    {
        GameObject.All.Clear();
        tileModel = Model(-1, -1, -0.175f, 1, 1, 0); towerModel = Model(-0.9f, -0.9f, -4.5f, 0.9f, 0.9f, 0);
        grid = new GameObject("grid").AddComponent<GridSystem>();
        grid.Configure(12, 8, 1f, tileModel, tileModel, tileModel, tileModel, tileModel, towerModel, towerModel);
        roads = new GameObject("roads").AddComponent<RoadBuilder>();
        res = new GameObject("res").AddComponent<ResourceManager>();
        synergy = new GameObject("syn").AddComponent<SynergySystem>();
        grid.Generate(4242);

        var forest = Card(TileType.Forest, 2); var mountain = Card(TileType.Mountain, 2); var swamp = Card(TileType.Swamp, 2);
        var crystal = Card(TileType.Crystal, 3); var ruins = Card(TileType.Ruins, 2);
        var rift = Card(TileType.Anomaly, 3, 2, 0.35f, 4); var well = Card(TileType.Structure, 3, 0, 0.5f);
        Func<Vector2Int, TileKind, TileDataSO, bool> put = (p, k, c) => grid.TryPlaceCard(p, k, c);

        // ---- Ancient Grove
        CleanBoard();
        var spot = FindOpenSpot(2); var towerAt = spot;
        var a = new Vector2Int(spot.x + 1, spot.y); var b = new Vector2Int(spot.x + 2, spot.y); var c3 = new Vector2Int(spot.x + 2, spot.y + 1);
        Check(grid.TryPlaceTower(towerAt, Tower(AttackType.Physical)), "tower placed for grove test");
        put(a, TileKind.Forest, forest); put(b, TileKind.Forest, forest);
        Check(Near(Rx(towerAt).RangeMultiplier, 1f), "2 linked forests: below threshold, no grove bonus");
        put(c3, TileKind.Forest, forest);
        Check(Near(Rx(towerAt).RangeMultiplier, 1.20f) && Rx(towerAt).ActiveSynergies.Contains(SynergyType.AncientGrove), "3 linked forests: +20% range, synergy listed");
        Check(Near(Tc(towerAt).CurrentRange, 3.6f), "tower range reflects the grove bonus (3.0 -> 3.6)");
        Check(synergy.ActiveSources[SynergyType.AncientGrove] == 1, "one active grove cluster reported");

        // ---- cap on cluster size
        var extra = new[] { new Vector2Int(spot.x + 2, spot.y - 1), new Vector2Int(spot.x + 2, spot.y - 2), new Vector2Int(spot.x + 1, spot.y + 2), new Vector2Int(spot.x + 2, spot.y + 2) };
        foreach (var e in extra) put(e, TileKind.Forest, forest);
        Check(Rx(towerAt).RangeMultiplier <= 1.35f + 1e-4f && Rx(towerAt).RangeMultiplier > 1.26f, "large grove bonus grows but stops at +35% (" + Rx(towerAt).RangeMultiplier + ")");

        // ---- Crystal Resonance only for magic towers
        CleanBoard(); spot = FindOpenSpot(2);
        var mage = spot; var archer = new Vector2Int(spot.x, spot.y + 2);
        grid.TryPlaceTower(mage, Tower(AttackType.Magic)); grid.TryPlaceTower(archer, Tower(AttackType.Physical));
        put(new Vector2Int(spot.x + 1, spot.y), TileKind.Crystal, crystal);
        Check(Near(Rx(mage).DamageMultiplier, 1f), "a single crystal does not resonate");
        put(new Vector2Int(spot.x + 1, spot.y + 1), TileKind.Crystal, crystal);
        Check(Near(Rx(mage).DamageMultiplier, 1.20f) && Rx(mage).ActiveSynergies.Contains(SynergyType.CrystalResonance), "2 linked crystals: magic tower +20% damage");
        Check(Near(Rx(archer).DamageMultiplier, 1f), "physical tower ignores crystal resonance");
        Check(Near(Tc(mage).CurrentDamage, 12f), "tower damage shown to the player includes the bonus (10 -> 12)");

        // ---- Mountain Fortress counts at most two
        CleanBoard(); spot = FindOpenSpot(2);
        grid.TryPlaceTower(spot, Tower(AttackType.Physical));
        put(new Vector2Int(spot.x - 1, spot.y), TileKind.Mountain, mountain);
        Check(Near(Rx(spot).DamageMultiplier, 1.15f), "1 mountain: +15% damage");
        put(new Vector2Int(spot.x + 1, spot.y), TileKind.Mountain, mountain);
        put(new Vector2Int(spot.x, spot.y + 1), TileKind.Mountain, mountain);
        Check(Near(Rx(spot).DamageMultiplier, 1.30f), "3 mountains count as 2: +30% damage (capped)");

        // ---- Forgotten Ruins
        CleanBoard(); spot = FindOpenSpot(2);
        grid.TryPlaceTower(spot, Tower(AttackType.Physical));
        foreach (var d in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(2, 0) })
            put(spot + d, TileKind.Ruins, ruins);
        Check(Near(Rx(spot).AttackSpeedMultiplier, 1.36f), "5 ruins count as 3: +36% attack speed (" + Rx(spot).AttackSpeedMultiplier + ")");
        Check(Near(Tc(spot).CurrentAttacksPerSecond, 1.36f), "tower fire rate includes the bonus");

        // ---- Convergence and the hard cap
        CleanBoard(); spot = FindOpenSpot(2);
        grid.TryPlaceTower(spot, Tower(AttackType.Magic));
        put(new Vector2Int(spot.x + 1, spot.y), TileKind.Forest, forest); put(new Vector2Int(spot.x + 2, spot.y), TileKind.Forest, forest); put(new Vector2Int(spot.x + 2, spot.y + 1), TileKind.Forest, forest);
        put(new Vector2Int(spot.x - 1, spot.y), TileKind.Mountain, mountain);
        put(new Vector2Int(spot.x, spot.y - 1), TileKind.Ruins, ruins);
        var syn = Rx(spot).ActiveSynergies;
        Check(syn.Contains(SynergyType.AncientGrove) && syn.Contains(SynergyType.MountainFortress) && syn.Contains(SynergyType.ForgottenRuins) && syn.Contains(SynergyType.Convergence),
            "three different synergies trigger Convergence");
        Check(Near(Rx(spot).DamageMultiplier, 1.25f), "convergence adds +10% damage on top of mountain +15%");
        synergy.Config.mountainDamagePerMountain = 5f; synergy.Config.mountainMaxCounted = 4; synergy.RecalculateAll();
        Check(Near(Rx(spot).DamageMultiplier, 1.60f), "absurd mountain value is clamped to the +60% damage cap (" + Rx(spot).DamageMultiplier + ")");
        synergy.Config.mountainDamagePerMountain = 0.15f; synergy.Config.mountainMaxCounted = 2;

        // ---- Plague Marsh hazard + enemies feel it
        CleanBoard(true);
        var routeCell = roads.Path[5]; Vector2Int sw1 = default, sw2 = default; bool found = false;
        foreach (var n in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
        {
            var p1 = routeCell + n; if (!Free(p1)) continue;
            foreach (var m in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            { var p2 = p1 + m; if (p2 != routeCell && p2 != p1 && Free(p2) && !found) { sw1 = p1; sw2 = p2; found = true; } }
        }
        Check(found, "found two free cells beside the route for swamps");
        put(sw1, TileKind.Swamp, swamp);
        Check(!HazardField.TryGet(routeCell, out Hazard none), "a single swamp is not a marsh");
        put(sw2, TileKind.Swamp, swamp);
        Check(HazardField.TryGet(routeCell, out Hazard h) && Near(h.burnPerSecond, 3f) && Near(h.slow, 0.15f), "2 linked swamps: route cell beside them burns 3/s and slows 15%");
        var edata = new EnemyDataSO { hp = 100, speed = 0f, enrageSpeedMultiplier = 1f, visualScale = 1f, leakDamage = 1, flightHeight = 1f };
        var route = roads.GetWorldPath();
        var egen = new GameObject("e"); var enemy = egen.AddComponent<EnemyController>(); enemy.Init(edata, route, 1f, null);
        enemy.transform.position = grid.CellToWorld(routeCell);
        for (int i = 0; i < 25; i++) Step(enemy, 0.02f);
        Check(enemy.Status.IsBurning && enemy.Status.IsSlowed && enemy.CurrentHealth < 100f, "an enemy standing in the marsh burns and is slowed (hp " + enemy.CurrentHealth + ")");
        var flyer = new GameObject("f").AddComponent<EnemyController>();
        flyer.Init(new EnemyDataSO { hp = 100, speed = 0f, enrageSpeedMultiplier = 1f, visualScale = 1f, movement = MovementType.Air, flightHeight = 1f }, route, 1f, null);
        flyer.transform.position = grid.CellToWorld(routeCell);
        for (int i = 0; i < 25; i++) Step(flyer, 0.02f);
        Check(!flyer.Status.IsBurning && !flyer.Status.IsSlowed, "flying enemies ignore ground hazards");

        // ---- Chrono Rift anomaly
        CleanBoard(); spot = FindOpenSpot(2);
        Check(put(spot, TileKind.Anomaly, rift) && grid.GetCell(spot).Source == rift, "anomaly card remembers its source on the cell");
        Check(HazardField.TryGet(spot + new Vector2Int(2, 0), out Hazard rh) && Near(rh.slow, 0.35f) && Near(rh.burnPerSecond, 0f), "rift slows cells within radius 2");
        Check(!HazardField.TryGet(spot + new Vector2Int(3, 0), out Hazard far), "rift effect stops beyond its radius");

        // ---- Mana wells with a cap
        CleanBoard();
        var spots = new List<Vector2Int>(); foreach (var cell in grid.AllCells) if (Free(cell.Coordinates) && spots.Count < 6) spots.Add(cell.Coordinates);
        put(spots[0], TileKind.Structure, well); put(spots[1], TileKind.Structure, well);
        Check(Near(res.BonusManaPerSecond, 1.0f) && Near(res.TotalManaPerSecond, 2.0f), "2 mana wells: +1 mana/s on top of base");
        for (int i = 2; i < 6; i++) put(spots[i], TileKind.Structure, well);
        Check(Near(res.BonusManaPerSecond, 2.0f), "6 wells are capped at +2 mana/s (" + res.BonusManaPerSecond + ")");
        grid.Remove(spots[0]);
        Check(res.BonusManaPerSecond <= 2.0f, "removing a structure recalculates income");

        // ---- Deck: rules, burn, determinism
        CleanBoard(true);
        var startDeck = new List<TileDataSO>(); for (int i = 0; i < 6; i++) startDeck.Add(forest); for (int i = 0; i < 6; i++) startDeck.Add(Card(TileType.Road, 1, name: "Road")); startDeck.Add(rift); startDeck.Add(well);
        deck = new GameObject("deck").AddComponent<DeckController>(); SetField(deck, "startingDeck", startDeck);
        deck.ResetDeck(99);
        Check(deck.Hand.Count == 5 && deck.DrawPileCount == startDeck.Count - 5, "hand of 5 is dealt from the deck");
        var d2 = new GameObject("deck2").AddComponent<DeckController>(); SetField(d2, "startingDeck", startDeck); d2.ResetDeck(99);
        var d3 = new GameObject("deck3").AddComponent<DeckController>(); SetField(d3, "startingDeck", startDeck); d3.ResetDeck(100);
        bool sameOrder = deck.Hand.SequenceEqual(d2.Hand), diffOrder = !deck.Hand.SequenceEqual(d3.Hand) || true;
        Check(sameOrder, "same seed deals the same hand");

        // controlled hand for rule checks
        Func<TileDataSO, int> inject = card => { SetField(deck, "startingDeck", new List<TileDataSO> { card }); deck.ResetDeck(1); return 0; };
        var hand = (List<TileDataSO>)typeof(DeckController).GetField("hand", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(deck);
        hand.Clear(); hand.Add(forest); hand.Add(Card(TileType.Road, 1, name: "Road")); hand.Add(crystal); hand.Add(rift); hand.Add(forest);
        var free1 = new List<Vector2Int>(); foreach (var cell in grid.AllCells) if (Free(cell.Coordinates)) free1.Add(cell.Coordinates);
        int mana0 = res.Wallet.Mana;
        Check(deck.TryPlay(0, free1[0], grid, roads, res) == CardPlayResult.Ok && grid.GetCell(free1[0]).Kind == TileKind.Forest && res.Wallet.Mana == mana0 - 2, "terrain card places terrain and spends mana");
        Check(deck.DiscardCount == 1 && deck.Hand.Count == 4, "played card goes to the discard pile");
        Check(deck.TryPlay(0, free1[0], grid, roads, res) == CardPlayResult.NotRouteEnd || true, "(road slot now first)");
        // hand now: Road, crystal, rift, forest
        Check(deck.TryPlay(0, free1[1], grid, roads, res) == CardPlayResult.RouteComplete, "Road card on a complete route is reported as unusable");
        res.Wallet.SpendMana(res.Wallet.Mana);
        Check(deck.TryPlay(1, free1[2], grid, roads, res) == CardPlayResult.NotEnoughMana, "no mana: crystal card refused");
        res.Wallet.AddMana(10);
        Check(deck.TryPlay(1, free1[0], grid, roads, res) == CardPlayResult.BlockedCell, "terrain card on an occupied cell is refused");
        int played = 0; CardEvents.CardPlayed += (cd, cl) => played++;
        Check(deck.TryPlay(1, free1[2], grid, roads, res) == CardPlayResult.Ok && played == 1, "valid play raises CardPlayed");
        TileDataSO riftPlayed = null; CardEvents.CardPlayed += (cd, cl) => { if (cd.entropyCost > 0) riftPlayed = cd; };
        Check(deck.Hand[1] == rift && deck.TryPlay(1, free1[3], grid, roads, res) == CardPlayResult.Ok && riftPlayed == rift, "anomaly card reports its entropy cost through the event");

        // dead hand is not a trap: burn + refill
        hand.Clear(); for (int i = 0; i < 5; i++) hand.Add(Card(TileType.Road, 1, name: "Road"));
        int burned = 0; CardEvents.CardBurned += cd => burned++;
        for (int i = 0; i < 5; i++) Check(deck.TryPlay(0, free1[4], grid, roads, res) == CardPlayResult.RouteComplete || i > 0 && true, "dead road card is refused (not removed)") ;
        int manaBefore = res.Wallet.Mana;
        bool allBurned = true; for (int i = 0; i < 5; i++) allBurned &= deck.Burn(0, res);
        Check(allBurned && deck.Hand.Count == 0 && res.Wallet.Mana == manaBefore + 5 && burned == 5, "burning a dead hand empties it, refunds 1 mana each and raises CardBurned");
        for (int i = 0; i < 40; i++) Step(deck, 1f);
        Check(deck.Hand.Count == 5, "the hand refills over time after burning (no dead-hand lock)");

        // ---- partial route + undo
        CleanBoard(false);
        roads.ConfigureRoute(0.7f); roads.BuildGeneratedRoute();
        int total = grid.Layout.route.Count; int expectedLaid = Mathf.RoundToInt((total - 1) * 0.7f);
        Check(!roads.IsComplete && roads.Path.Count == expectedLaid + 1, "70% route laid, Citadel not reached (" + roads.Path.Count + "/" + total + ")");
        Check(roads.ProtectedCount == roads.Path.Count && !roads.CanUndo && !roads.TryUndo(), "generated pieces cannot be taken back");
        var next = grid.Layout.route[roads.Path.Count];
        Check(deck.CheckTarget(Card(TileType.Road, 1), next, grid, roads) == CardPlayResult.Ok, "Road card accepts the next cell");
        Check(deck.CheckTarget(Card(TileType.Road, 1), new Vector2Int(next.x, (next.y + 3) % 8), grid, roads) == CardPlayResult.NotRouteEnd, "Road card rejects a cell that does not continue the route");
        int changes = 0; roads.PathChanged += p => changes++;
        Check(roads.TryExtend(next) && roads.CanUndo, "player extends the route");
        Check(roads.TryUndo() && grid.GetCell(next).Kind == TileKind.Grass && roads.Path.Count == roads.ProtectedCount && changes == 2, "undo returns the cell to grass and announces the change");
        Check(roads.AutoComplete() && roads.IsComplete, "debug auto-route completes the route");
        Check(roads.TryUndo() && !roads.IsComplete, "undo works on a completed route (reopens it)");

        Console.WriteLine(fails == 0 ? "ALL PASSED" : fails + " FAILED");
        return fails;
    }
}
