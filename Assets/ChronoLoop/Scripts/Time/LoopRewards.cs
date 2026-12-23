using System.Collections.Generic;
using UnityEngine;
using ChronoLoop.Data;

namespace ChronoLoop
{
    /// <summary>One line of the chronoshard payout, for the end-of-loop screen.</summary>
    public struct RewardLine
    {
        public string label;
        public int amount;
    }

    /// <summary>How many chronoshards a finished loop pays. Pure function of the loop's outcome and the config.</summary>
    public static class LoopRewards
    {
        /// <summary>The payout split into its sources; only sources that paid something are listed.</summary>
        public static List<RewardLine> Breakdown(EntropyConfigSO config, bool survived, int wavesCleared, bool bossDefeated, int extraFromTreasury)
        {
            float perWave = config != null ? config.fragmentsPerClearedWave : 0.5f;
            int bossBonus = config != null ? config.bossFragmentBonus : 2;
            int survivalBonus = config != null ? config.survivalFragmentBonus : 1;

            var lines = new List<RewardLine>();
            Add(lines, "Waves cleared (" + Mathf.Max(0, wavesCleared) + ")", Mathf.FloorToInt(Mathf.Max(0, wavesCleared) * perWave));
            if (bossDefeated) Add(lines, "Boss defeated", bossBonus);
            if (survived) Add(lines, "Survived to the end", survivalBonus);
            Add(lines, "Treasury", Mathf.Max(0, extraFromTreasury));
            return lines;
        }

        public static int Fragments(EntropyConfigSO config, bool survived, int wavesCleared, bool bossDefeated, int extraFromTreasury)
        {
            int total = 0;
            foreach (RewardLine line in Breakdown(config, survived, wavesCleared, bossDefeated, extraFromTreasury)) total += line.amount;
            return total;
        }

        private static void Add(List<RewardLine> lines, string label, int amount)
        {
            if (amount > 0) lines.Add(new RewardLine { label = label, amount = amount });
        }
    }
}
