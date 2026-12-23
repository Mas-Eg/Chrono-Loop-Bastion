using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using ChronoLoop;
using ChronoLoop.Data;
using ChronoLoop.Domain;
using ChronoLoop.Gameplay;
using ChronoLoop.Narrative;

public static class UiTest
{
    static int fails;
    static void Check(bool ok, string w) { Console.WriteLine((ok ? "PASS " : "FAIL ") + w); if (!ok) fails++; }
    static bool Near(float a, float b, float e = 0.001f) => Math.Abs(a - b) <= e;
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    static void Call(object o, string m, params object[] a) => o.GetType().GetMethod(m, Any).Invoke(o, a);
    static T Get<T>(object o, string f) => (T)o.GetType().GetField(f, Any).GetValue(o);
    static void SetField(object o, string f, object v) => o.GetType().GetField(f, Any).SetValue(o, v);
    static GameObject Model(float x0, float y0, float z0, float x1, float y1, float z1)
    { var g = new GameObject("model"); var r = g.AddComponent<Renderer>(); r.boxMin = new Vector3(x0, y0, z0); r.boxMax = new Vector3(x1, y1, z1); return g; }

    static void Press(ButtonControl key, MonoBehaviour target) { key.wasPressedThisFrame = true; Call(target, "Update"); Keyboard.current.Release(); }

    // ---- world ----------------------------------------------------------------------------------------
    static GridSystem grid; static RoadBuilder roads; static ResourceManager res; static TimeLoopManager loop; static CitadelHealth hp; static DeckController deck;
    static SynergySystem synergy; static CitadelManager modules; static BuildController build; static EntropyDirector director; static WaveDirector wd;
    static RunSessionController session; static GameHud hud; static GameSpeed speed; static GridPointerInput pointer;
    static GameObject tile, towerModel, enemyPrefab; static TowerDataSO t1, t2, mage; static List<WaveConfigSO> waveList;

    static void ResetStatics()
    {
        foreach (var t in new[] { typeof(CombatEvents), typeof(CardEvents), typeof(EnemyRegistry), typeof(HazardField), typeof(CitadelBonuses), typeof(UiPointerBlocker) })
            t.GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        Scheduler.Reset(); GameObject.All.Clear(); Time.time = 0f; Time.timeScale = 1f; Time.deltaTime = 0.02f;
        Keyboard.current = new Keyboard(); GUI.Drawn.Clear(); GUI.enabled = true; GUI.ClickLabel = null;
    }

    static List<CitadelBuildingDefinition> Modules()
    {
        Func<string, CitadelEffect[], CitadelBuildingDefinition> mod = (id, fx) => new CitadelBuildingDefinition { buildingId = id, displayName = id, description = "d", maximumLevel = 5, upgradeCosts = new List<int> { 2, 3, 5, 8 }, effects = fx.ToList() };
        return new List<CitadelBuildingDefinition> {
            mod("central_tower", new[] { new CitadelEffect { type = CitadelEffectType.CitadelMaxHp, perLevel = 5 } }),
            mod("arsenal", new[] { new CitadelEffect { type = CitadelEffectType.TowerDamagePercent, perLevel = 6 } }),
            mod("cartographer_hall", new[] { new CitadelEffect { type = CitadelEffectType.DrawIntervalReduction, perLevel = 0.25f } }) };
    }

    static void World(bool withWaves = true)
    {
        ResetStatics();
        tile = Model(-1, -1, -0.175f, 1, 1, 0); towerModel = Model(-0.9f, -0.9f, -4.5f, 0.9f, 0.9f, 0);
        t2 = new TowerDataSO { id = "arch_l2", displayName = "Archer L2", buildCost = 40, prefab = towerModel, damage = 12, attacksPerSecond = 1, range = 3 };
        t1 = new TowerDataSO { id = "arch", displayName = "Archer Tower", buildCost = 40, upgradeCost = 50, prefab = towerModel, damage = 10, attacksPerSecond = 1, range = 3, nextTier = t2 };
        mage = new TowerDataSO { id = "mage", displayName = "Mage Tower", buildCost = 60, upgradeCost = 70, prefab = towerModel, damage = 14, attacksPerSecond = 1, range = 3, attackType = AttackType.Magic };
        grid = new GameObject("grid").AddComponent<GridSystem>();
        grid.Configure(12, 8, 1f, tile, tile, tile, tile, tile, towerModel, towerModel);
        roads = new GameObject("roads").AddComponent<RoadBuilder>();
        loop = new GameObject("loop").AddComponent<TimeLoopManager>();
        modules = new GameObject("citadel").AddComponent<CitadelManager>(); SetField(modules, "buildings", Modules()); Call(modules, "Awake");
        res = new GameObject("res").AddComponent<ResourceManager>();
        hp = new GameObject("hp").AddComponent<CitadelHealth>();
        grid.Generate(4242);
        foreach (var c in grid.AllCells.ToList()) if (c.Kind != TileKind.Grass && c.Kind != TileKind.Spawn && c.Kind != TileKind.Citadel) grid.Remove(c.Coordinates);
        roads.ConfigureRoute(1f); roads.BuildGeneratedRoute();
        deck = new GameObject("deck").AddComponent<DeckController>();
        var forest = new TileDataSO { type = TileType.Forest, displayName = "Forest", manaCost = 2, synergyRules = "grove" };
        var road = new TileDataSO { type = TileType.Road, displayName = "Road", manaCost = 1 };
        SetField(deck, "startingDeck", new List<TileDataSO> { forest, forest, forest, road, road, forest, forest, forest });
        deck.ResetDeck(7);
        synergy = new GameObject("syn").AddComponent<SynergySystem>(); synergy.Initialize(grid);
        build = new GameObject("build").AddComponent<BuildController>(); build.Initialize(grid, roads, synergy); build.ConfigureCards(deck, res); build.ConfigureTowers(new[] { t1, mage });
        director = new GameObject("director").AddComponent<EntropyDirector>();
        enemyPrefab = new GameObject("enemyPrefab"); enemyPrefab.cloneTypes.Add(typeof(EnemyController));
        var raider = new EnemyDataSO { id = "raider", hp = 30, speed = 0f, goldReward = 5, enrageSpeedMultiplier = 1f, visualScale = 1f, prefab = enemyPrefab, leakDamage = 1, flightHeight = 1f };
        waveList = new List<WaveConfigSO> {
            new WaveConfigSO { wave = 1, spawns = new List<WaveConfigSO.Spawn> { new WaveConfigSO.Spawn { enemy = raider, count = 2, delay = 0.25f, interval = 0.25f } } },
            new WaveConfigSO { wave = 2, spawns = new List<WaveConfigSO.Spawn> { new WaveConfigSO.Spawn { enemy = raider, count = 2, delay = 0.25f, interval = 0.25f } } } };
        wd = new GameObject("waves").AddComponent<WaveDirector>(); SetField(wd, "waves", waveList); SetField(wd, "entropy", director); SetField(director, "waves", wd);
        Call(director, "OnDisable"); Call(director, "OnEnable");
        speed = new GameObject("speed").AddComponent<GameSpeed>();
        pointer = new GameObject("pointer").AddComponent<GridPointerInput>();
        session = new GameObject("session").AddComponent<RunSessionController>();
        hud = new GameObject("hud").AddComponent<GameHud>();
        SetField(hud, "pointer", pointer);
        Call(session, "Start");   // BeginLoop + heirlooms
    }

    static GridCell FreeCell(int skip = 0) => grid.AllCells.Where(c => c.Kind == TileKind.Grass && c.Coordinates != grid.SpawnCell && c.Coordinates != grid.CitadelCell && !grid.Layout.reserved.Contains(c.Coordinates)).Skip(skip).First();
    static void Pump(int steps, float dt = 0.25f, bool killEverything = false)
    {
        for (int i = 0; i < steps; i++)
        {
            Scheduler.Pump(dt);
            if (killEverything)
                foreach (var go in GameObject.All.ToArray()) { var e = go.destroyed ? null : go.GetComponent<EnemyController>(); if (e != null && e.Alive) e.Hit(1e6f, false); }
        }
    }
    static void Draw() { GUI.Drawn.Clear(); Call(hud, "OnGUI"); }
    static bool Said(string fragment) => GUI.Drawn.Any(t => t.Contains(fragment));
    static string ModalName() => Get<object>(hud, "modal").ToString();

    public static int Main()
    {
        // ---- rewards and summary --------------------------------------------------------------------
        var cfg = ScriptableObject.CreateInstance<EntropyConfigSO>();
        var lines = LoopRewards.Breakdown(cfg, true, 5, true, 1);
        Check(lines.Sum(l => l.amount) == LoopRewards.Fragments(cfg, true, 5, true, 1) && lines.Count == 4, "breakdown adds up to the payout and lists each source (" + string.Join(", ", lines.Select(l => l.label + " " + l.amount)) + ")");
        Check(LoopRewards.Breakdown(cfg, false, 0, false, 0).Count == 0 && LoopRewards.Fragments(cfg, false, 1, false, 0) == 0, "an empty loop pays nothing and lists nothing");

        var mem = new WorldMemory { entropyResidue = 12, bossVictories = 3, inheritedTowers = new List<InheritedTowerSave> { new InheritedTowerSave { towerId = "arch_l2", level = 2, x = 3, y = 3, fromLoop = 4 } } };
        Func<string, string> names = id => id == "arch_l2" ? "Archer L2" : id;
        var won = LoopSummary.Create(new LoopResult { loopNumber = 4, wavesCompleted = 5, citadelSurvived = true, bossDefeated = true, fragmentsCollected = 6, finalEntropy = 40 }, cfg, 5, mem, 17, 1, names);
        Check(won.outcome == LoopOutcome.Victory && won.headline == "CYCLE COMPLETE" && won.shardsEarned == 6 && won.shardsTotal == 17 && won.entropyState == EntropyState.MinorAnomalies, "victory summary: headline, shards, entropy state");
        Check(won.heirlooms.Count == 1 && won.heirlooms[0] == "Archer L2 (level 2)" && won.carriedEntropy == 12 && won.bossVictoriesTotal == 3, "summary lists heirlooms by name, carried entropy and boss total");
        var lost = LoopSummary.Create(new LoopResult { wavesCompleted = 2, citadelSurvived = false, fragmentsCollected = 1 }, cfg, 5, mem, 5, 0);
        var collapsed = LoopSummary.Create(new LoopResult { wavesCompleted = 2, citadelSurvived = false, endedByCollapse = true, finalEntropy = 100, fragmentsCollected = 1 }, cfg, 5, mem, 5, 0);
        Check(lost.outcome == LoopOutcome.Defeat && collapsed.outcome == LoopOutcome.Collapse && collapsed.entropyState == EntropyState.CycleEnding, "defeat and collapse are told apart");
        var odd = LoopSummary.Create(new LoopResult { wavesCompleted = 0, citadelSurvived = true, fragmentsCollected = 5 }, cfg, 5, mem, 5, 0);
        Check(odd.shardsEarned == 5 && odd.rewards.Sum(r => r.amount) == 5, "the saved payout is shown even if the breakdown cannot explain all of it");
        Check(LoopSummary.Create(null, cfg, 5, mem, 0, 0) == null, "no result, no summary");

        // ---- layout ---------------------------------------------------------------------------------
        Check(Near(HudLayout.ScaleFor(1920, 1080), 1.35f) && Near(HudLayout.ScaleFor(2560, 1440), 1.8f) && Near(HudLayout.ScaleFor(1280, 720), 0.9f) && Near(HudLayout.ScaleFor(600, 400), 0.75f), "HUD scale: 1.35 at 1080p, 1.8 at 1440p, 0.9 at 720p, never below 0.75");
        var sizes = new[] { new Vector2(1280, 720), new Vector2(1366, 768), new Vector2(1600, 900), new Vector2(1920, 1080), new Vector2(2560, 1440), new Vector2(3840, 2160), new Vector2(1280, 1024), new Vector2(1024, 768), new Vector2(2560, 1080), new Vector2(1000, 640) };
        int layouts = 0, bad = 0; string firstBad = null;
        foreach (var size in sizes)
        {
            float scale = HudLayout.ScaleFor(size.x, size.y); float w = size.x / scale, h = size.y / scale;
            for (int towers = 0; towers <= 6; towers += 2) for (int cards = 0; cards <= 6; cards++) foreach (bool legend in new[] { false, true })
            {
                var r = HudLayout.Compute(w, h, towers, cards, legend); layouts++;
                var panels = new List<KeyValuePair<string, Rect>> { new KeyValuePair<string, Rect>("top", r.topBar), new KeyValuePair<string, Rect>("events", r.eventsPanel), new KeyValuePair<string, Rect>("inspector", r.inspector),
                    new KeyValuePair<string, Rect>("legend", r.legend), new KeyValuePair<string, Rect>("hand", r.handBand), new KeyValuePair<string, Rect>("toast", r.toast), new KeyValuePair<string, Rect>("narrative", r.narrative) };
                if (towers > 0) panels.Add(new KeyValuePair<string, Rect>("towers", r.towerPanel));
                foreach (var p in panels) if (p.Value.x < -0.01f || p.Value.y < -0.01f || p.Value.xMax > w + 0.01f || p.Value.yMax > h + 0.01f) { bad++; firstBad = firstBad ?? "offscreen " + p.Key + " at " + size + " t" + towers + " c" + cards; }
                for (int i = 0; i < panels.Count; i++) for (int j = i + 1; j < panels.Count; j++)
                    if (panels[i].Value.Overlaps(panels[j].Value)) { bad++; firstBad = firstBad ?? panels[i].Key + " overlaps " + panels[j].Key + " at " + size + " (GUI " + w + "x" + h + ") t" + towers + " c" + cards + " legend " + legend; }
                if (cards > 0 && (r.handLeft < 0 || r.handLeft + cards * r.cardWidth + (cards - 1) * r.cardGap > w + 0.01f)) { bad++; firstBad = firstBad ?? "hand off screen at " + size; }
                if (r.modal.x < 0 || r.modal.yMax > h + 0.01f) { bad++; firstBad = firstBad ?? "modal off screen at " + size; }
            }
        }
        Check(bad == 0, "panels stay on screen and never overlap across " + layouts + " layouts (10 resolutions x towers x cards x legend)" + (firstBad != null ? " - first problem: " + firstBad : ""));
        Check(HudLayout.Compute(1422, 800, 4, 5, true).legend.height > HudLayout.LegendHeaderHeight && Near(HudLayout.Compute(1422, 800, 4, 5, false).legend.height, HudLayout.LegendHeaderHeight), "the legend opens and collapses");

        // ---- game speed -----------------------------------------------------------------------------
        World(); int speedChanges = 0; speed.Changed += () => speedChanges++;
        Check(Near(Time.timeScale, 1f) && !speed.Paused, "starts at normal speed");
        Press(Keyboard.current.spaceKey, speed); Check(speed.Paused && Near(Time.timeScale, 0f), "Space pauses");
        Press(Keyboard.current.spaceKey, speed); Check(!speed.Paused && Near(Time.timeScale, 1f), "Space resumes");
        Press(Keyboard.current.fKey, speed); Check(Near(Time.timeScale, 2f) && speed.StepIndex == 1, "F: 2x");
        Press(Keyboard.current.fKey, speed); Check(Near(Time.timeScale, 3f), "F: 3x");
        Press(Keyboard.current.fKey, speed); Check(Near(Time.timeScale, 1f), "F: back to 1x");
        speed.Pause(); speed.SetSpeed(2); Check(!speed.Paused && Near(Time.timeScale, 3f), "choosing a speed resumes from pause");
        speed.SetSpeed(99); Check(speed.StepIndex == 2, "speed index is clamped");
        Check(speedChanges >= 7, "every change is announced"); Call(speed, "OnDisable"); Check(Near(Time.timeScale, 1f), "disabling the controller restores normal speed");

        // ---- build controller: keys and clicks --------------------------------------------------------
        World(); var kb = Keyboard.current; string last = null; build.Feedback += m => last = m;
        Check(build.CardMode && build.SelectedCardIndex == 0, "starts in card mode, first card selected");
        Press(kb.digit3Key, build); Check(build.SelectedCardIndex == 2 && build.CardMode, "key 3 selects the third card");
        Press(kb.numpad5Key, build); Check(build.SelectedCardIndex == 4, "numpad 5 selects the fifth card");
        Press(kb.tKey, build); Check(build.Mode == BuildMode.Tower, "T enters tower mode");
        Press(kb.tKey, build); Check(build.CardMode, "T again returns to cards");
        Press(kb.tabKey, build); Check(build.Mode == BuildMode.Tower && build.SelectedTowerIndex == 1 && build.SelectedTower == mage, "Tab enters tower mode and cycles the tower type");
        Press(kb.tabKey, build); Check(build.SelectedTower == t1, "Tab wraps around");
        Press(kb.f2Key, build); Check(build.Mode == BuildMode.Tower, "debug tools are off: F2 does nothing");
        Press(kb.f1Key, build); Check(build.DebugTools && last.Contains("Debug tools ON"), "F1 turns debug tools on");
        Press(kb.f3Key, build); Check(build.Mode == BuildMode.Forest, "F3 selects the free forest tool");
        Press(kb.f1Key, build); Check(!build.DebugTools && build.CardMode, "leaving debug tools returns to cards");

        // a known hand: forest, road, forest, forest, forest
        var handList = (List<TileDataSO>)typeof(DeckController).GetField("hand", Any).GetValue(deck);
        var forestCard = handList.First(c => c.type == TileType.Forest); var roadCard = deck.Hand.Concat(((List<TileDataSO>)typeof(DeckController).GetField("drawPile", Any).GetValue(deck))).First(c => c.type == TileType.Road);
        handList.Clear(); handList.AddRange(new[] { forestCard, roadCard, forestCard, forestCard, forestCard });
        build.SelectCard(0); var card0 = build.SelectedCard; int mana0 = res.Wallet.Mana; var cell = FreeCell();
        Check(build.Evaluate(cell) == PlacementState.Valid && build.IsValidTarget(cell), "a forest card shows green on a free cell");
        grid.HandleCellClicked(cell);
        Check(cell.Kind == TileKind.Forest && res.Wallet.Mana == mana0 - 2 && last == "Played Forest", "clicking plays the card: terrain placed, mana spent, feedback shown");
        build.SelectCard(1);   // the road card moved to slot 0 when the forest was played
        grid.HandleCellClicked(cell); Check(last.Contains("empty grass") , "clicking an occupied cell is explained");
        Check(build.Evaluate(cell) == PlacementState.Invalid, "an occupied cell shows red");
        res.Wallet.SpendMana(res.Wallet.Mana); build.SelectCard(1); grid.HandleCellClicked(FreeCell(3));
        Check(last.StartsWith("Not enough mana"), "no mana is explained");
        Check(build.Evaluate(FreeCell(3)) == PlacementState.Invalid && build.IsValidTarget(FreeCell(3)), "target marks stay valid while the hover turns red when you cannot pay");
        res.Wallet.AddMana(20); build.SelectCard(1);
        int hand0 = deck.Hand.Count; var burned = build.SelectedCard; Press(kb.xKey, build);
        Check(deck.Hand.Count == hand0 - 1 && last.StartsWith("Discarded"), "X discards the selected card");
        handList.Insert(0, roadCard); build.SelectCard(0); grid.HandleCellClicked(FreeCell(5));
        Check(last.Contains("route is complete"), "a Road card on a finished route explains itself");

        // towers
        build.SetTowerMode(true); res.Wallet.AddGold(500); int gold0 = res.Wallet.Gold; var tc = FreeCell(8);
        grid.HandleCellClicked(tc);
        Check(tc.Kind == TileKind.Tower && res.Wallet.Gold == gold0 - 40 && last == "Built Archer Tower", "tower mode builds the selected tower for gold");
        grid.HandleCellClicked(tc); Check(last == "Upgraded to level 2" && res.Wallet.Gold == gold0 - 40 - 50, "clicking a tower upgrades it");
        grid.HandleCellClicked(tc); Check(last.Contains("maximum level"), "a maxed tower says so");
        res.Wallet.SpendGold(res.Wallet.Gold); grid.HandleCellClicked(FreeCell(9));
        Check(last.StartsWith("Not enough gold") && FreeCell(9).Kind == TileKind.Grass, "no gold: nothing is built and nothing is charged");

        // debug free tools and undo
        World(); roads.ConfigureRoute(0.6f); roads.ResetPath(); grid.Regenerate(5); roads.ResetPath(); roads.BuildGeneratedRoute(); kb = Keyboard.current; string msg = null; build.Feedback += m => msg = m;
        Press(kb.f1Key, build); Press(kb.f6Key, build);
        Check(roads.IsComplete && msg == "Route completed", "F6 completes the route in debug mode");
        Press(kb.backspaceKey, build); Check(!roads.IsComplete && msg == "Road piece taken back", "Backspace takes the last piece back");
        Press(kb.f2Key, build); var next = grid.Layout.route[roads.Path.Count]; grid.HandleCellClicked(grid.GetCell(next));
        Check(roads.Path.Contains2(next) && msg == "Road extended", "the free road tool extends the route");

        // ---- session life cycle ------------------------------------------------------------------------
        World(); var spot = FreeCell(); grid.TryPlaceTower(spot.Coordinates, t1); var heir = spot.Content.GetComponent<TowerController>(); res.Wallet.AddGold(500); heir.Upgrade(res);
        int seedBefore = grid.WorldSeed; Check(loop.Phase == LoopPhase.Active && !session.LoopFinished, "the session starts the loop");
        hp.Damage(999);
        Check(session.LoopFinished && loop.Phase == LoopPhase.Failed && !loop.Memory.recentLoops.Last().endedByCollapse, "the Citadel falling ends the loop as a defeat");
        Check(loop.Memory.inheritedTowers.Count == 1 && loop.Memory.inheritedTowers[0].towerId == "arch_l2", "the strongest tower was remembered before the board changed");
        loop.AddEntropy(100);
        Check(loop.Memory.recentLoops.Count == 1, "a second ending is ignored (the loop only ends once)");
        Check(!session.StartNextLoop() == false, "R starts the next loop after the end");
        Check(loop.Phase == LoopPhase.Active && grid.WorldSeed != seedBefore && !session.LoopFinished, "a new loop on a new world");
        var heirTower = grid.AllCells.Where(c => c.Kind == TileKind.Tower).Select(c => c.Content.GetComponent<TowerController>()).FirstOrDefault();
        Check(heirTower != null && heirTower.IsHeirloom && heirTower.Level == 2 && heirTower.Data == t2, "the heirloom tower stands on the new board with its level");
        Check(hp.HP == hp.MaxHP && res.Wallet.Gold == 100 && deck.Hand.Count == 5, "Citadel, economy and deck are fresh");
        Check(!session.StartNextLoop(), "an active loop cannot be restarted");

        World(); Pump(0, 0.25f); Call(wd, "StartRun"); loop.AddEntropy(100);
        Check(loop.Phase == LoopPhase.Failed && loop.Memory.recentLoops.Last().endedByCollapse, "entropy 100 ends the loop as a collapse (and cancels the waves)");
        World(); Call(wd, "StartRun"); bool done = false; wd.RunCompleted += () => done = true;
        for (int i = 0; i < 1200 && !done; i++) Pump(1, 0.25f, killEverything: true);
        var finished = loop.Memory.recentLoops.LastOrDefault();
        Check(done && loop.Phase == LoopPhase.Completed && finished.wavesCompleted == 2 && finished.fragmentsCollected == LoopRewards.Fragments(loop.EntropyConfig, true, 2, false, 0), "clearing every wave completes the loop with the computed payout (" + (finished != null ? finished.fragmentsCollected : -1) + " shards)");

        // ---- HUD: every screen draws, buttons work -----------------------------------------------------
        World(); Draw();
        Check(Said("LOOP 1") && Said("CITADEL  20/20") && Said("ENTROPY 0") && Said("MANA") && Said("GOLD") && Said("[Citadel]") && Said("[2x]") && Said("[II]"), "the top bar shows loop, Citadel, entropy, resources and the controls");
        Check(Said("Wave") && Said("INSPECTOR") && Said("TOWERS") && Said("[Archer Tower   40g]") && Said("Forest"), "panels, towers and the card hand are drawn");
        GUI.ClickLabel = "2x"; Draw(); Check(speed.StepIndex == 1 && Near(Time.timeScale, 2f), "the 2x button changes the game speed");
        GUI.ClickLabel = "II"; Draw(); Check(speed.Paused, "the pause button pauses"); speed.SetSpeed(0);
        GUI.ClickLabel = "Citadel"; Draw(); Check(ModalName() == "Citadel", "the Citadel button opens the Citadel screen");
        Draw(); Check(Said("Upgrades are made between loops") && Said("[Upgrade (2)]"), "during a loop the Citadel screen is read-only");
        Press(Keyboard.current.escapeKey, hud); Check(ModalName() == "None", "Esc closes it");
        Press(Keyboard.current.hKey, hud); Draw(); Check(ModalName() == "Help" && Said("HOW TO PLAY"), "H opens the help"); Press(Keyboard.current.hKey, hud);

        // card click through the real event path
        var layout = HudLayout.Compute(Screen.width / HudLayout.ScaleFor(Screen.width, Screen.height), Screen.height / HudLayout.ScaleFor(Screen.width, Screen.height), 2, deck.Hand.Count, false);
        build.SelectCard(0); Event.current.type = EventType.MouseDown; Event.current.button = 0; Event.current.used = false;
        Event.current.mousePosition = new Vector2(layout.handLeft + 2 * (layout.cardWidth + layout.cardGap) + 20f, layout.handTop + 40f);
        Draw(); Event.current.type = EventType.Repaint;
        Check(build.SelectedCardIndex == 2 && Event.current.used, "clicking the third card selects it");
        Event.current.used = false;

        // end-of-loop screen
        hp.Damage(999); Press(Keyboard.current.cKey, hud); Press(Keyboard.current.cKey, hud);   // phase detection runs on Update
        Check(loop.Phase == LoopPhase.Failed, "setup: loop lost");
        World(); Call(wd, "StartRun"); Pump(4); loop.AddEntropy(100); Call(hud, "Update"); Draw();
        Check(ModalName() == "LoopEnd" && Said("TIME HAS COLLAPSED") && Said("CHRONOSHARDS") && Said("[Start next loop (R)]") && Said("[Citadel upgrades (C)]"), "a finished loop opens the end screen with its outcome and buttons");
        Check(Said("Entropy carried over:") && Said("No heirloom tower"), "it explains what carries into the next loop");
        // upgrade from the end screen and return to it
        loop.AddChronoshards(10); GUI.ClickLabel = "Citadel upgrades (C)"; Draw(); Check(ModalName() == "Citadel", "the end screen opens the Citadel");
        Draw(); Check(Said("[Upgrade (2)]"), "between loops the upgrades are available");
        int shardsBefore = modules.Shards; GUI.ClickLabel = "Upgrade (2)"; Draw();
        Check(modules.Shards == shardsBefore - 2 && Get<string>(hud, "citadelMessage").Contains("upgraded"), "an upgrade is bought from the screen");
        Press(Keyboard.current.escapeKey, hud); Check(ModalName() == "LoopEnd", "closing the Citadel returns to the end screen");
        GUI.ClickLabel = "Start next loop (R)"; Draw();
        Check(loop.Phase == LoopPhase.Active, "the end-screen button starts the next loop");
        Call(hud, "Update"); Check(ModalName() == "None", "the end screen closes when the new loop begins");

        // modal blocks the world behind it
        World(); Call(hud, "OnGUI"); Press(Keyboard.current.hKey, hud); Draw();
        Check(UiPointerBlocker.IsBlocked(new Vector2(5, 5)) && UiPointerBlocker.IsBlocked(new Vector2(Screen.width - 5, Screen.height / 2)), "while a screen is open the whole window blocks the board");
        Press(Keyboard.current.hKey, hud); Draw(); Check(!UiPointerBlocker.IsBlocked(new Vector2(Screen.width / 2, Screen.height / 2 - 150)), "and the middle of the board is free again after it closes");

        Console.WriteLine(fails == 0 ? "ALL PASSED" : fails + " FAILED");
        return fails;
    }

    static bool Contains2(this IReadOnlyList<Vector2Int> list, Vector2Int p) { foreach (var x in list) if (x == p) return true; return false; }
}
