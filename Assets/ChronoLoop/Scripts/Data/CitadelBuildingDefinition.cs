using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace ChronoLoop.Data
{
    /// <summary>What a Citadel module changes. Each effect grows linearly with the module level above 1.</summary>
    public enum CitadelEffectType
    {
        CitadelMaxHp,
        CitadelCannonDamage,
        ManaPerSecond,
        StartingMana,
        TowerDamagePercent,
        TowerUpgradeDiscountPercent,
        HeirloomTowers,
        EntropyCarryReductionPercent,
        StartingEntropyReduction,
        StartingGold,
        KillGoldPercent,
        CompletionShards,
        DrawIntervalReduction,
        RoutePrebuiltPercent
    }

    [Serializable]
    public sealed class CitadelEffect
    {
        public CitadelEffectType type;
        [Tooltip("Value added for every level above 1.")]
        public float perLevel;
    }

    [CreateAssetMenu(menuName = "Chrono Loop/Citadel/Building", fileName = "CitadelBuilding")]
    public sealed class CitadelBuildingDefinition : ScriptableObject
    {
        public string buildingId;
        public string displayName;
        [TextArea] public string description;
        [Tooltip("Colour of the module's pylon on the Citadel.")]
        public Color color = Color.white;
        [Min(1)] public int maximumLevel = 5;
        [Tooltip("Index 0 is the cost to upgrade from level 1 to level 2.")]
        public List<int> upgradeCosts = new List<int>();
        public List<CitadelEffect> effects = new List<CitadelEffect>();
        public List<string> unlockCardIdsAtMaximumLevel = new List<string>();

        public float ValueAt(CitadelEffectType type, int level)
        {
            float total = 0f;
            foreach (CitadelEffect effect in effects)
                if (effect != null && effect.type == type) total += effect.perLevel * Mathf.Max(0, level - 1);
            return total;
        }

        /// <summary>Cost of the upgrade from <paramref name="level"/> to the next one, or -1 at the maximum.</summary>
        public int CostFrom(int level)
        {
            if (level >= maximumLevel || level < 1 || upgradeCosts == null || level - 1 >= upgradeCosts.Count) return -1;
            return Mathf.Max(0, upgradeCosts[level - 1]);
        }

        /// <summary>Player-facing text of everything this module does at the given level.</summary>
        public string Describe(int level)
        {
            var sb = new StringBuilder();
            foreach (CitadelEffect effect in effects)
            {
                if (effect == null) continue;
                if (sb.Length > 0) sb.Append("; ");
                sb.Append(CitadelEffectText.Format(effect.type, effect.perLevel * Mathf.Max(0, level - 1)));
            }
            return sb.Length > 0 ? sb.ToString() : "-";
        }
    }

    public static class CitadelEffectText
    {
        public static string Format(CitadelEffectType type, float value)
        {
            int whole = Mathf.RoundToInt(value);
            switch (type)
            {
                case CitadelEffectType.CitadelMaxHp: return "Citadel HP +" + whole;
                case CitadelEffectType.CitadelCannonDamage: return value > 0f ? "Citadel cannon " + whole + " dmg" : "no cannon";
                case CitadelEffectType.ManaPerSecond: return "+" + value.ToString("0.##") + " mana/s";
                case CitadelEffectType.StartingMana: return "+" + whole + " starting mana";
                case CitadelEffectType.TowerDamagePercent: return "+" + whole + "% tower damage";
                case CitadelEffectType.TowerUpgradeDiscountPercent: return "-" + whole + "% tower upgrade cost";
                case CitadelEffectType.HeirloomTowers: return "+" + Mathf.FloorToInt(value) + " heirloom tower" + (Mathf.FloorToInt(value) == 1 ? "" : "s");
                case CitadelEffectType.EntropyCarryReductionPercent: return "-" + whole + "% entropy carried over";
                case CitadelEffectType.StartingEntropyReduction: return "-" + whole + " starting entropy";
                case CitadelEffectType.StartingGold: return "+" + whole + " starting gold";
                case CitadelEffectType.KillGoldPercent: return "+" + whole + "% gold from kills";
                case CitadelEffectType.CompletionShards: return "+" + Mathf.FloorToInt(value) + " shard" + (Mathf.FloorToInt(value) == 1 ? "" : "s") + " per loop";
                case CitadelEffectType.DrawIntervalReduction: return "cards arrive " + value.ToString("0.##") + "s faster";
                case CitadelEffectType.RoutePrebuiltPercent: return "+" + whole + "% of the route pre-laid";
                default: return type + " " + value;
            }
        }
    }
}
