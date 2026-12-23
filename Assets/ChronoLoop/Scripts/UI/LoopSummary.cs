using System;
using System.Collections.Generic;
using ChronoLoop.Data;
using ChronoLoop.Domain;

namespace ChronoLoop
{
    public enum LoopOutcome { Victory, Defeat, Collapse }

    /// <summary>Everything the end-of-loop screen shows, computed once from the saved result. Pure data, no drawing.</summary>
    public sealed class LoopSummary
    {
        public LoopOutcome outcome;
        public string headline;
        public string subtitle;
        public int loopNumber;
        public int wavesCleared;
        public int totalWaves;
        public bool bossDefeated;
        public int finalEntropy;
        public EntropyState entropyState;
        public int shardsEarned;
        public int shardsTotal;
        public List<RewardLine> rewards = new List<RewardLine>();
        public List<string> heirlooms = new List<string>();
        public int carriedEntropy;
        public int bossVictoriesTotal;

        public static LoopSummary Create(LoopResult result, EntropyConfigSO config, int totalWaves, WorldMemory memory,
            int shardsTotal, int treasuryBonus, Func<string, string> towerName = null)
        {
            if (result == null) return null;

            var summary = new LoopSummary
            {
                loopNumber = result.loopNumber,
                wavesCleared = result.wavesCompleted,
                totalWaves = totalWaves,
                bossDefeated = result.bossDefeated,
                finalEntropy = result.finalEntropy,
                entropyState = config != null ? config.StateFor(result.finalEntropy) : EntropyState.Stability,
                shardsTotal = shardsTotal
            };

            if (result.endedByCollapse)
            {
                summary.outcome = LoopOutcome.Collapse;
                summary.headline = "TIME HAS COLLAPSED";
                summary.subtitle = "Entropy reached 100 and the cycle ended on its own.";
            }
            else if (result.citadelSurvived)
            {
                summary.outcome = LoopOutcome.Victory;
                summary.headline = "CYCLE COMPLETE";
                summary.subtitle = "The Citadel stood through every wave.";
            }
            else
            {
                summary.outcome = LoopOutcome.Defeat;
                summary.headline = "THE CITADEL HAS FALLEN";
                summary.subtitle = "The enemy broke through. The loop starts over.";
            }

            // The saved payout is the truth; the breakdown only explains it.
            summary.rewards = LoopRewards.Breakdown(config, result.citadelSurvived, result.wavesCompleted, result.bossDefeated, treasuryBonus);
            int explained = 0;
            foreach (RewardLine line in summary.rewards) explained += line.amount;
            summary.shardsEarned = result.fragmentsCollected;
            if (explained < result.fragmentsCollected)
                summary.rewards.Add(new RewardLine { label = "Other", amount = result.fragmentsCollected - explained });

            if (memory != null)
            {
                summary.carriedEntropy = memory.entropyResidue;
                summary.bossVictoriesTotal = memory.bossVictories;
                if (memory.inheritedTowers != null)
                    foreach (InheritedTowerSave saved in memory.inheritedTowers)
                    {
                        if (saved == null) continue;
                        string name = towerName != null ? towerName(saved.towerId) : saved.towerId;
                        summary.heirlooms.Add((string.IsNullOrEmpty(name) ? saved.towerId : name) + " (level " + saved.level + ")");
                    }
            }
            return summary;
        }
    }
}
