using System;
using System.Collections.Generic;
using UnityEngine;
using ChronoLoop.Data;

namespace ChronoLoop
{
    /// <summary>
    /// The current permanent bonuses from the Citadel modules, published by <see cref="CitadelManager"/>.
    /// Gameplay systems read them at the moment they need them, so they need no reference to the Citadel
    /// and behave normally (all zero) when no Citadel exists.
    /// </summary>
    public static class CitadelBonuses
    {
        public const string CartographerId = "cartographer_hall";

        private static readonly Dictionary<CitadelEffectType, float> Values = new Dictionary<CitadelEffectType, float>();
        private static readonly Dictionary<string, int> Levels = new Dictionary<string, int>();

        public static event Action Changed;

        public static float Get(CitadelEffectType type) => Values.TryGetValue(type, out float value) ? value : 0f;
        public static int GetLevel(string buildingId) => buildingId != null && Levels.TryGetValue(buildingId, out int level) ? level : 1;

        public static float TowerDamageMultiplier => 1f + Get(CitadelEffectType.TowerDamagePercent) / 100f;
        public static float UpgradeCostMultiplier => Mathf.Clamp(1f - Get(CitadelEffectType.TowerUpgradeDiscountPercent) / 100f, 0.2f, 1f);
        public static float KillGoldMultiplier => 1f + Get(CitadelEffectType.KillGoldPercent) / 100f;
        public static float EntropyCarryMultiplier => Mathf.Clamp01(1f - Get(CitadelEffectType.EntropyCarryReductionPercent) / 100f);
        public static int HeirloomTowers => Mathf.FloorToInt(Get(CitadelEffectType.HeirloomTowers));
        public static int ExtraCompletionShards => Mathf.FloorToInt(Get(CitadelEffectType.CompletionShards));
        public static int CitadelMaxHpBonus => Mathf.RoundToInt(Get(CitadelEffectType.CitadelMaxHp));
        public static int CartographerLevel => GetLevel(CartographerId);

        public static void Publish(Dictionary<CitadelEffectType, float> values, Dictionary<string, int> levels)
        {
            Values.Clear();
            Levels.Clear();
            if (values != null) foreach (var pair in values) Values[pair.Key] = pair.Value;
            if (levels != null) foreach (var pair in levels) Levels[pair.Key] = pair.Value;
            Changed?.Invoke();
        }

        public static void Clear() => Publish(null, null);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Values.Clear();
            Levels.Clear();
            Changed = null;
        }
    }
}
