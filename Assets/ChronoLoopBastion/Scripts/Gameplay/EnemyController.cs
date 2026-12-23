using System.Collections.Generic;
using UnityEngine;
using ChronoLoop.Data;

namespace ChronoLoop.Gameplay
{
    /// <summary>
    /// One enemy walking a route (ground) or flying straight to the Citadel (air).
    /// Rewards and Citadel damage are announced through <see cref="CombatEvents"/>.
    /// </summary>
    public sealed class EnemyController : MonoBehaviour
    {
        private const float WaypointTolerance = 0.04f;
        private static MaterialPropertyBlock tintBlock;

        private readonly StatusEffectSet status = new StatusEffectSet();
        private EnemyDataSO data;
        private IReadOnlyList<Vector3> path;
        private CitadelHealth citadel;
        private int pathIndex;
        private float segmentLength = 1f;
        private float hp;
        private float maxHp;
        private bool blocked;
        private bool finished;
        private bool isEcho;

        public bool Alive => !finished && hp > 0f && data != null;
        public EnemyDataSO Data => data;
        public float CurrentHealth => Mathf.Max(0f, hp);
        public float MaxHealth => maxHp;
        public float HealthFraction => maxHp > 0f ? Mathf.Clamp01(hp / maxHp) : 0f;
        public bool IsAir => data != null && data.movement == MovementType.Air;
        public bool IsBoss => data != null && data.isBoss;
        /// <summary>A ghost replayed from an earlier wave: it pays no reward.</summary>
        public bool IsEcho => isEcho;
        public StatusEffectSet Status => status;
        public Vector3 AimPoint => transform.position + Vector3.up * 0.5f;

        /// <summary>Route progress in waypoint units; larger means closer to the Citadel.</summary>
        public float PathProgress
        {
            get
            {
                if (path == null || pathIndex >= path.Count) return path != null ? path.Count : 0f;
                float remaining = Vector3.Distance(transform.position, path[pathIndex]);
                return pathIndex - Mathf.Clamp01(remaining / Mathf.Max(0.01f, segmentLength));
            }
        }

        private void OnEnable() => EnemyRegistry.Register(this);
        private void OnDisable() => EnemyRegistry.Unregister(this);

        public void Init(EnemyDataSO enemyData, IReadOnlyList<Vector3> route, float hpMultiplier = 1f,
            CitadelHealth targetCitadel = null)
        {
            if (enemyData == null || route == null || route.Count < 2)
            {
                Debug.LogError("EnemyController requires enemy data and a route with at least two points.", this);
                finished = true;
                hp = 0f;
                return;
            }

            data = enemyData;
            citadel = targetCitadel;
            path = data.movement == MovementType.Air ? BuildFlightPath(route, data.flightHeight) : route;
            maxHp = Mathf.Max(1f, data.hp * Mathf.Max(0.01f, hpMultiplier));
            hp = maxHp;
            finished = false;
            isEcho = false;
            blocked = false;
            status.Clear();

            ChronoLoop.ModelMaterialBinder.Apply(gameObject, "Enemy");
            ApplyPresentation();

            transform.position = path[0];
            pathIndex = 1;
            segmentLength = Vector3.Distance(path[0], path[1]);
            CombatEvents.RaiseEnemySpawned(this);
        }

        private static List<Vector3> BuildFlightPath(IReadOnlyList<Vector3> route, float height)
        {
            Vector3 lift = Vector3.up * height;
            return new List<Vector3> { route[0] + lift, route[route.Count - 1] + lift };
        }

        private void ApplyPresentation()
        {
            transform.localScale = Vector3.one * Mathf.Max(0.1f, data.visualScale);
            if (data.tint.a <= 0f) return;

            if (tintBlock == null) tintBlock = new MaterialPropertyBlock();
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                renderers[i].GetPropertyBlock(tintBlock);
                tintBlock.SetColor("_BaseColor", data.tint);
                tintBlock.SetColor("_Color", data.tint);
                renderers[i].SetPropertyBlock(tintBlock);
            }
        }

        private void Update()
        {
            if (!Alive || path == null) return;

            float deltaTime = Time.deltaTime;
            float burn = status.Tick(deltaTime);
            if (burn > 0f)
            {
                hp -= burn;
                if (hp <= 0f)
                {
                    Die();
                    return;
                }
            }

            ApplyGroundHazard();
            if (!Alive) return;

            if (data.regenPerSecond > 0f && hp < maxHp)
                hp = Mathf.Min(maxHp, hp + data.regenPerSecond * deltaTime);

            if (blocked || pathIndex >= path.Count) return;

            float speed = data.speed * status.SpeedMultiplier * EnrageMultiplier();
            if (speed <= 0f) return;

            transform.position = Vector3.MoveTowards(transform.position, path[pathIndex], speed * deltaTime);
            if (Vector3.Distance(transform.position, path[pathIndex]) >= WaypointTolerance) return;

            pathIndex++;
            if (pathIndex < path.Count)
            {
                segmentLength = Vector3.Distance(path[pathIndex - 1], path[pathIndex]);
                return;
            }

            Leak();
        }

        private const float HazardRefresh = 0.4f;

        private void ApplyGroundHazard()
        {
            if (IsAir || !HazardField.TrySample(transform.position, out Hazard hazard)) return;
            if (hazard.burnPerSecond > 0f)
                status.Apply(StatusEffectType.Burn, hazard.burnPerSecond, HazardRefresh, data.controlResistance);
            if (hazard.slow > 0f)
                status.Apply(StatusEffectType.Slow, hazard.slow, HazardRefresh, data.controlResistance);
            if (hazard.haste > 0f)
                status.Apply(StatusEffectType.Haste, hazard.haste, HazardRefresh, 0f);
        }

        private float EnrageMultiplier() =>
            data.enrageHealthFraction > 0f && HealthFraction <= data.enrageHealthFraction
                ? Mathf.Max(1f, data.enrageSpeedMultiplier)
                : 1f;

        public void SetBlocked(bool value) => blocked = value;

        /// <summary>Turns a freshly initialised enemy into an echo of the past: ghostly, smaller, worth nothing.</summary>
        public void MarkEcho()
        {
            if (data == null || isEcho) return;
            isEcho = true;
            transform.localScale *= 0.9f;
            if (tintBlock == null) tintBlock = new MaterialPropertyBlock();
            Color ghost = new Color(0.55f, 0.85f, 1f);
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                renderers[i].GetPropertyBlock(tintBlock);
                tintBlock.SetColor("_BaseColor", ghost);
                tintBlock.SetColor("_Color", ghost);
                renderers[i].SetPropertyBlock(tintBlock);
            }
        }

        /// <summary>Compatibility wrapper for plain damage.</summary>
        public void Hit(float damage, bool magic) => Apply(new DamagePacket(damage, magic));

        public void Apply(DamagePacket packet)
        {
            if (!Alive || packet.amount <= 0f) return;

            float armor = packet.magic ? data.magicalArmor : data.physicalArmor;
            float applied = DamagePacket.ApplyArmor(packet.amount, armor, packet.armorPenetration);
            if (applied > 0f)
            {
                hp -= applied;
                CombatEvents.RaiseEnemyDamaged(this, applied);
            }

            if (hp <= 0f)
            {
                Die();
                return;
            }

            status.Apply(packet.status, packet.statusMagnitude, packet.statusDuration, data.controlResistance);
        }

        private void Die()
        {
            if (finished) return;
            finished = true;
            CombatEvents.RaiseEnemyKilled(this, isEcho ? 0 : data.goldReward);
            Destroy(gameObject);
        }

        private void Leak()
        {
            if (finished) return;
            finished = true;
            int damage = Mathf.Max(1, data.leakDamage);
            if (citadel != null) citadel.Damage(damage);
            CombatEvents.RaiseEnemyLeaked(this, damage);
            Destroy(gameObject);
        }
    }
}
