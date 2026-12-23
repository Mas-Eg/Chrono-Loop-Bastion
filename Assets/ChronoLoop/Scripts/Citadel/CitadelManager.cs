using System;
using System.Collections.Generic;
using UnityEngine;
using ChronoLoop.Data;

namespace ChronoLoop
{
    public enum UpgradeResult { Ok, UnknownModule, MaxLevel, LoopActive, NotEnoughShards }

    /// <summary>
    /// Permanent progression: six Citadel modules that are upgraded with chronoshards between loops. The levels live in the
    /// save file; this class turns them into <see cref="CitadelBonuses"/> that the rest of the game reads.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class CitadelManager : MonoBehaviour
    {
        /// <summary>Total module levels at which the Citadel's overall development stage rises (stage 1 is the start).</summary>
        private static readonly int[] StageFromTotal = { 0, 10, 15, 21, 27 };

        [SerializeField] private TimeLoopManager timeLoop;
        [SerializeField] private List<CitadelBuildingDefinition> buildings = new List<CitadelBuildingDefinition>();

        public event Action<CitadelBuildingDefinition, int> BuildingUpgraded;
        /// <summary>Raised whenever levels or bonuses change.</summary>
        public event Action Changed;

        public IReadOnlyList<CitadelBuildingDefinition> Buildings => buildings;
        public int Shards => timeLoop != null && timeLoop.SaveData != null ? timeLoop.SaveData.citadel.chronoshards : 0;
        /// <summary>Upgrades are made between loops, so they never change a run that is already in progress.</summary>
        public bool CanUpgradeNow => timeLoop != null && timeLoop.Phase != LoopPhase.Active;

        public int TotalLevels
        {
            get
            {
                int total = 0;
                foreach (CitadelBuildingDefinition definition in buildings)
                    if (definition != null) total += GetLevel(definition.buildingId);
                return total;
            }
        }

        public int MaxTotalLevels
        {
            get
            {
                int total = 0;
                foreach (CitadelBuildingDefinition definition in buildings)
                    if (definition != null) total += definition.maximumLevel;
                return total;
            }
        }

        /// <summary>Overall development stage 1-5 of the Citadel, from the sum of all module levels.</summary>
        public int Stage
        {
            get
            {
                int total = TotalLevels, stage = 1;
                for (int i = 1; i < StageFromTotal.Length; i++)
                    if (total >= StageFromTotal[i]) stage = i + 1;
                return stage;
            }
        }

        public static int StageCount => StageFromTotal.Length;

        private void Awake()
        {
            if (timeLoop == null) timeLoop = FindFirstObjectByType<TimeLoopManager>();
            if (timeLoop != null)
                foreach (CitadelBuildingDefinition definition in buildings)
                    if (definition != null && !string.IsNullOrWhiteSpace(definition.buildingId) &&
                        timeLoop.GetBuildingLevel(definition.buildingId) == 0)
                        timeLoop.SetBuildingLevel(definition.buildingId, 1);
            Recompute();
        }

        private void OnDestroy() => CitadelBonuses.Clear();

        public int GetLevel(string id) => timeLoop != null ? Mathf.Max(1, timeLoop.GetBuildingLevel(id)) : 1;

        public CitadelBuildingDefinition Find(string id) => buildings.Find(x => x != null && x.buildingId == id);

        /// <summary>Shards needed for the next level of a module, or -1 at the maximum.</summary>
        public int NextCost(string id)
        {
            CitadelBuildingDefinition definition = Find(id);
            return definition != null ? definition.CostFrom(GetLevel(id)) : -1;
        }

        public UpgradeResult TryUpgrade(string id)
        {
            CitadelBuildingDefinition definition = Find(id);
            if (timeLoop == null || definition == null || string.IsNullOrWhiteSpace(definition.buildingId)) return UpgradeResult.UnknownModule;
            if (!CanUpgradeNow) return UpgradeResult.LoopActive;

            int level = GetLevel(id);
            int cost = definition.CostFrom(level);
            if (cost < 0) return UpgradeResult.MaxLevel;
            if (!timeLoop.TrySpendChronoshards(cost)) return UpgradeResult.NotEnoughShards;

            int nextLevel = level + 1;
            timeLoop.SetBuildingLevel(id, nextLevel);
            if (nextLevel >= definition.maximumLevel)
                foreach (string cardId in definition.unlockCardIdsAtMaximumLevel)
                    timeLoop.UnlockCard(cardId);

            Recompute();
            BuildingUpgraded?.Invoke(definition, nextLevel);
            return UpgradeResult.Ok;
        }

        /// <summary>Rebuilds the published bonuses from the saved module levels.</summary>
        public void Recompute()
        {
            var values = new Dictionary<CitadelEffectType, float>();
            var levels = new Dictionary<string, int>();
            foreach (CitadelBuildingDefinition definition in buildings)
            {
                if (definition == null || string.IsNullOrWhiteSpace(definition.buildingId)) continue;
                int level = GetLevel(definition.buildingId);
                levels[definition.buildingId] = level;
                foreach (CitadelEffect effect in definition.effects)
                {
                    if (effect == null) continue;
                    values.TryGetValue(effect.type, out float current);
                    values[effect.type] = current + effect.perLevel * Mathf.Max(0, level - 1);
                }
            }
            CitadelBonuses.Publish(values, levels);
            Changed?.Invoke();
        }
    }
}
