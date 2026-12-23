using UnityEngine;

namespace ChronoLoop.Data
{
    [CreateAssetMenu(menuName = "Chrono Loop/Enemy Data", fileName = "EnemyData")]
    public sealed class EnemyDataSO : ScriptableObject
    {
        public string id;
        public string displayName;
        [Min(1f)] public float hp = 30f;
        [Min(0f)] public float speed = 1.5f;
        [Min(0f)] public float physicalArmor;
        [Min(0f)] public float magicalArmor;
        [Min(0)] public int goldReward = 5;
        public MovementType movement;
        public GameObject prefab;

        [Header("Behaviour")]
        [Tooltip("Citadel hit points lost when this enemy reaches the end of the route.")]
        [Min(1)] public int leakDamage = 1;
        [Tooltip("Hit points regenerated per second.")]
        [Min(0f)] public float regenPerSecond;
        [Tooltip("0 = fully affected by control effects, 1 = immune. Shortens duration and weakens slows.")]
        [Range(0f, 1f)] public float controlResistance;
        [Tooltip("Air units ignore the road and fly straight to the Citadel at this height.")]
        [Min(0f)] public float flightHeight = 1.2f;
        [Tooltip("Below this fraction of max HP the enemy enrages. 0 = never.")]
        [Range(0f, 1f)] public float enrageHealthFraction;
        [Min(1f)] public float enrageSpeedMultiplier = 1f;
        public bool isBoss;

        [Header("Presentation")]
        [Min(0.1f)] public float visualScale = 1f;
        [Tooltip("Alpha 0 keeps the model's own material colour.")]
        public Color tint = Color.clear;
    }
}
