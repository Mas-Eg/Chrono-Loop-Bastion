using UnityEngine;

namespace ChronoLoop.Data
{
    [CreateAssetMenu(menuName = "Chrono Loop/Tower Data", fileName = "TowerData")]
    public sealed class TowerDataSO : ScriptableObject
    {
        public string id;
        public string displayName;
        public AttackType attackType;
        [Min(0)] public int buildCost;
        [Min(0)] public int upgradeCost = 50;
        [Min(0f)] public float damage = 10f;
        [Min(0.05f)] public float attacksPerSecond = 1f;
        [Min(0f)] public float range = 3f;
        public GameObject prefab;
        public GameObject projectilePrefab;
        public TowerDataSO nextTier;

        [Header("Targeting")]
        public TargetPriority targeting = TargetPriority.First;
        public bool canTargetAir = true;

        [Header("Projectile")]
        [Tooltip("World units per second. 0 = the hit lands instantly.")]
        [Min(0f)] public float projectileSpeed = 9f;
        [Tooltip("Radius in world units around the impact point. 0 = single target.")]
        [Min(0f)] public float splashRadius;
        [Tooltip("Fraction of target armor ignored by this tower.")]
        [Range(0f, 1f)] public float armorPenetration;

        [Header("Status effect")]
        public StatusEffectType statusEffect;
        [Tooltip("Slow: fraction of speed removed (0.4 = 40%). Burn: damage per second. Stun: unused.")]
        [Min(0f)] public float statusMagnitude;
        [Min(0f)] public float statusDuration;

        [Header("Presentation")]
        [Tooltip("Alpha 0 keeps the model's own material colour.")]
        public Color tint = Color.clear;
        public Color projectileColor = Color.white;

        public DamagePacket CreatePacket(float damageMultiplier = 1f) => new DamagePacket(
            damage * damageMultiplier, attackType == AttackType.Magic, armorPenetration, splashRadius,
            statusEffect, statusMagnitude, statusDuration);
    }
}
