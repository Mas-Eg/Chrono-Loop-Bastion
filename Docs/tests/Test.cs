using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using ChronoLoop;
using ChronoLoop.Data;
using ChronoLoop.Gameplay;

public static class T
{
    static int fails;
    static void Check(bool ok, string what) { Console.WriteLine((ok ? "PASS " : "FAIL ") + what); if (!ok) fails++; }
    static bool Near(float a, float b, float e = 0.01f) => Math.Abs(a - b) <= e;
    static void Step(MonoBehaviour m, float dt = 0.02f)
    {
        Time.deltaTime = dt;
        m.GetType().GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(m, null);
    }
    static void Set(object o, string field, object v) =>
        o.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(o, v);

    static EnemyDataSO Enemy(float hp, float spd, float pa = 0, float ma = 0, MovementType mv = MovementType.Ground, int gold = 5)
    {
        var e = new EnemyDataSO { hp = hp, speed = spd, physicalArmor = pa, magicalArmor = ma, movement = mv, goldReward = gold, leakDamage = 1, visualScale = 1f, enrageSpeedMultiplier = 1f, flightHeight = 1.2f };
        e.prefab = new GameObject("p");
        return e;
    }
    static EnemyController Spawn(EnemyDataSO d, List<Vector3> route, CitadelHealth c = null, float hpm = 1f)
    {
        var go = new GameObject("enemy");
        var en = go.AddComponent<EnemyController>();
        en.Init(d, route, hpm, c);
        return en;
    }
    static void Reset() { typeof(EnemyRegistry).GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null); }

    public static int Main()
    {
        var route = new List<Vector3> { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(2, 0, 0), new Vector3(3, 0, 0), new Vector3(4, 0, 0) };

        // --- armor
        Check(Near(DamagePacket.ApplyArmor(10, 3, 0), 7), "armor subtracts flat");
        Check(Near(DamagePacket.ApplyArmor(10, 50, 0), 2), "armor floor = 20% of raw");
        Check(Near(DamagePacket.ApplyArmor(40, 6, 0.5f), 37), "penetration halves armor");
        Check(DamagePacket.ApplyArmor(0, 5, 0) == 0f, "zero damage stays zero");

        // --- status effects
        var s = new StatusEffectSet();
        s.Apply(StatusEffectType.Slow, 0.4f, 2f, 0f);
        Check(Near(s.SpeedMultiplier, 0.6f), "slow 40% -> x0.6");
        s.Apply(StatusEffectType.Slow, 0.2f, 5f, 0f);
        Check(Near(s.SpeedMultiplier, 0.6f), "weaker slow does not override");
        s.Tick(5.1f);
        Check(Near(s.SpeedMultiplier, 1f), "slow expires");
        s.Apply(StatusEffectType.Slow, 0.5f, 2f, 0.6f);
        Check(Near(s.SpeedMultiplier, 0.8f), "resistance weakens slow (0.5*0.4=0.2)");
        s.Clear();
        s.Apply(StatusEffectType.Slow, 0.5f, 2f, 1f);
        Check(!s.IsSlowed, "resistance 1 blocks slow");
        s.Apply(StatusEffectType.Stun, 0, 1f, 0f);
        Check(s.SpeedMultiplier == 0f, "stun stops movement");
        s.Tick(1.01f);
        Check(!s.IsStunned, "stun expires");
        s.Apply(StatusEffectType.Burn, 5f, 2f, 0f);
        float burn = s.Tick(1f) + s.Tick(1f) + s.Tick(1f);
        Check(Near(burn, 10f), "burn total = dps*duration (" + burn + ")");

        // --- enemy walks, leaks, damages citadel
        Reset();
        var citadelGo = new GameObject("c"); var citadel = citadelGo.AddComponent<CitadelHealth>();
        int leakEvents = 0; int leakDmg = 0;
        Action<EnemyController, int> onLeak = (e, d) => { leakEvents++; leakDmg += d; };
        CombatEvents.EnemyLeaked += onLeak;
        var runner = Spawn(Enemy(20, 2f), route, citadel);
        Check(EnemyRegistry.AliveCount == 1, "registry counts spawned enemy");
        for (int i = 0; i < 400 && runner.Alive; i++) Step(runner);
        Check(leakEvents == 1 && leakDmg == 1 && citadel.HP == 19, "leak raises event and damages citadel");
        Check(EnemyRegistry.AliveCount == 0, "leaked enemy no longer alive");
        CombatEvents.EnemyLeaked -= onLeak;

        // --- slow really slows
        Reset();
        var a = Spawn(Enemy(100, 2f), route); var b = Spawn(Enemy(100, 2f), route);
        b.Apply(new DamagePacket(1, true, 0, 0, StatusEffectType.Slow, 0.5f, 10f));
        for (int i = 0; i < 25; i++) { Step(a); Step(b); }   // 0.5s
        Check(Near(a.transform.position.x, 1.0f, 0.06f) && Near(b.transform.position.x, 0.5f, 0.06f),
            "slowed enemy moves half as far (" + a.transform.position.x + " vs " + b.transform.position.x + ")");

        // --- kill pays gold through the event
        Reset();
        int gold = 0; Action<EnemyController, int> onKill = (e, g) => gold += g;
        CombatEvents.EnemyKilled += onKill;
        var victim = Spawn(Enemy(10, 1f, gold: 7), route);
        victim.Hit(100, false);
        Check(gold == 7 && !victim.Alive, "kill event carries gold reward");
        victim.Hit(100, false);
        Check(gold == 7, "dead enemy cannot pay twice");
        CombatEvents.EnemyKilled -= onKill;

        // --- ResourceManager hears kills
        Reset();
        var rmGo = new GameObject("rm"); var rm = rmGo.AddComponent<ResourceManager>();
        int g0 = rm.Wallet.Gold;
        var v2 = Spawn(Enemy(5, 1f, gold: 9), route); v2.Hit(50, false);
        Check(rm.Wallet.Gold == g0 + 9, "ResourceManager adds gold on EnemyKilled");

        // --- air enemies fly straight and ignore ground-only towers
        Reset();
        var curvy = new List<Vector3> { new Vector3(0,0,0), new Vector3(0,0,5), new Vector3(5,0,5), new Vector3(5,0,0), new Vector3(10,0,0) };
        var air = Spawn(Enemy(20, 2f, mv: MovementType.Air), curvy);
        Check(Near(air.transform.position.y, 1.2f), "air enemy spawns at flight height");
        Check(EnemyRegistry.FindTarget(Vector3.zero, 5, TargetPriority.First, false) == null, "ground-only tower skips air");
        Check(EnemyRegistry.FindTarget(Vector3.zero, 5, TargetPriority.First, true) == air, "anti-air tower sees air");
        for (int i = 0; i < 100; i++) Step(air);   // 4 units
        Check(Near(air.transform.position.z, 0f, 0.01f) && air.transform.position.x > 3.9f, "air enemy flies straight");

        // --- boss traits
        Reset();
        var bd = Enemy(100, 1f); bd.controlResistance = 0.6f; bd.enrageHealthFraction = 0.5f; bd.enrageSpeedMultiplier = 2f; bd.isBoss = true;
        var boss = Spawn(bd, route);
        boss.Apply(new DamagePacket(1, true, 0, 0, StatusEffectType.Stun, 0, 2f));
        Check(boss.Status.IsStunned, "boss still stunnable");
        boss.Status.Tick(0.9f);
        Check(!boss.Status.IsStunned, "boss stun shortened by resistance (2*0.4=0.8s)");
        boss.Hit(55, true);
        float x0 = boss.transform.position.x; for (int i = 0; i < 50; i++) Step(boss);
        Check(Near(boss.transform.position.x - x0, 2f, 0.1f), "enrage doubles speed below 50% hp (" + (boss.transform.position.x - x0) + ")");

        // --- regen
        Reset();
        var rd = Enemy(100, 0f); rd.regenPerSecond = 10f;
        var regen = Spawn(rd, route); regen.Hit(50, false);
        for (int i = 0; i < 50; i++) Step(regen);
        Check(regen.CurrentHealth > 54f && regen.CurrentHealth <= 100f, "regeneration heals (" + regen.CurrentHealth + ")");

        // --- targeting priority
        Reset();
        var e1 = Spawn(Enemy(10, 0f), route); var e2 = Spawn(Enemy(80, 0f), route);
        e1.transform.position = new Vector3(3, 0, 0); e2.transform.position = new Vector3(1, 0, 0);
        Check(EnemyRegistry.FindTarget(Vector3.zero, 5, TargetPriority.Closest, true) == e2, "Closest picks nearest");
        Check(EnemyRegistry.FindTarget(Vector3.zero, 5, TargetPriority.Strongest, true) == e2, "Strongest picks highest hp");
        Check(EnemyRegistry.FindTarget(Vector3.zero, 0.5f, TargetPriority.First, true) == null, "out of range = none");

        // --- tower fires projectile, projectile kills, splash hits neighbours
        Reset();
        var tdata = new TowerDataSO { attackType = AttackType.Magic, damage = 10, attacksPerSecond = 2, range = 4, projectileSpeed = 10, splashRadius = 1f, targeting = TargetPriority.First, canTargetAir = true, projectileColor = Color.white };
        var towerGo = new GameObject("tower"); var tower = towerGo.AddComponent<TowerController>(); tower.SetDefinition(tdata);
        var t1 = Spawn(Enemy(25, 0f, ma: 2), route); var t2 = Spawn(Enemy(25, 0f, ma: 2), route);
        t1.transform.position = new Vector3(2, 0, 0); t2.transform.position = new Vector3(2.5f, 0, 0); // within splash
        var far = Spawn(Enemy(25, 0f, ma: 2), route); far.transform.position = new Vector3(3.9f, 0, 3.5f);
        for (int i = 0; i < 40; i++) { Step(tower); StepProjectiles(); }
        Check(t1.CurrentHealth < 25f && t2.CurrentHealth < 25f, "splash hit both clustered enemies (" + t1.CurrentHealth + "," + t2.CurrentHealth + ")");
        Check(Near(far.CurrentHealth, 25f), "splash does not reach distant enemy");

        // --- tower upgrade
        Reset();
        var tier2 = new TowerDataSO { damage = 20, attacksPerSecond = 1, range = 4, upgradeCost = 0 };
        tdata.nextTier = tier2; tdata.upgradeCost = 30;
        var rm2 = new GameObject("rm2").AddComponent<ResourceManager>();
        Check(!tower.Upgrade(null), "upgrade without wallet fails");
        int gb = rm2.Wallet.Gold; bool up = tower.Upgrade(rm2);
        Check(up && tower.Level == 2 && rm2.Wallet.Gold == gb - 30 && tower.Data == tier2, "upgrade spends gold, advances tier");
        Check(!tower.CanUpgrade, "no further tier");

        Console.WriteLine(fails == 0 ? "ALL PASSED" : fails + " FAILED");
        return fails;
    }

    static void StepProjectiles()
    {
        foreach (var go in GameObject.All.ToArray())
        {
            var p = go.GetComponent<ProjectileController>();
            if (p != null && go.activeSelf && !go.destroyed) Step(p);
        }
    }
}
