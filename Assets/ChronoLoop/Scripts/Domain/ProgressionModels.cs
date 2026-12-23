using System;
using System.Collections.Generic;

namespace ChronoLoop.Domain
{
    [Serializable] public sealed class LoopResult
    {
        public int loopNumber;
        public int wavesCompleted;
        public bool citadelSurvived;
        public bool bossDefeated;
        public int fragmentsCollected;
        public int finalEntropy;
        public bool endedByCollapse;
        public string endedAtUtc;
    }

    /// <summary>A tower that survives into the next loop (an heirloom).</summary>
    [Serializable] public sealed class InheritedTowerSave
    {
        public string towerId;
        public int x;
        public int y;
        public int level = 1;
        public int fromLoop;
    }

    [Serializable] public sealed class CharacterAffinity
    {
        public string characterId;
        public int value;
    }

    [Serializable] public sealed class WorldMemory
    {
        public int totalLoopsStarted;
        public int totalLoopsCompleted;
        public int bossVictories;
        public int fragmentsCollected;
        /// <summary>Part of the previous loop's entropy that scars the next one.</summary>
        public int entropyResidue;
        public List<InheritedTowerSave> inheritedTowers = new List<InheritedTowerSave>();
        public List<string> discoveredLoreIds = new List<string>();
        public List<string> completedEventIds = new List<string>();
        public List<CharacterAffinity> characterAffinities = new List<CharacterAffinity>();
        public List<LoopResult> recentLoops = new List<LoopResult>();

        public bool HasLore(string id) => !string.IsNullOrWhiteSpace(id) && discoveredLoreIds.Contains(id);
        public bool HasCompletedEvent(string id) => !string.IsNullOrWhiteSpace(id) && completedEventIds.Contains(id);
        public int GetAffinity(string id)
        {
            CharacterAffinity entry = characterAffinities.Find(x => x != null && x.characterId == id);
            return entry != null ? entry.value : 0;
        }
        public void AddAffinity(string id, int amount)
        {
            if (string.IsNullOrWhiteSpace(id) || amount == 0) return;
            CharacterAffinity entry = characterAffinities.Find(x => x != null && x.characterId == id);
            if (entry == null) { entry = new CharacterAffinity { characterId = id }; characterAffinities.Add(entry); }
            entry.value = Math.Max(-100, Math.Min(100, entry.value + amount));
        }
    }

    [Serializable] public sealed class CampaignProgress
    {
        public List<string> unlockedChapterIds = new List<string>();
        public List<string> completedChapterIds = new List<string>();
        public List<string> unlockedEndingIds = new List<string>();
    }

    [Serializable] public sealed class CitadelBuildingLevel
    {
        public string buildingId;
        public int level = 1;
    }

    [Serializable] public sealed class CitadelProgress
    {
        public int chronoshards;
        public List<CitadelBuildingLevel> buildings = new List<CitadelBuildingLevel>();
        public List<string> unlockedCardIds = new List<string>();

        public int GetBuildingLevel(string id)
        {
            CitadelBuildingLevel entry = buildings.Find(x => x != null && x.buildingId == id);
            return entry != null ? Math.Max(0, entry.level) : 0;
        }
        public void SetBuildingLevel(string id, int level)
        {
            if (string.IsNullOrWhiteSpace(id)) return;
            CitadelBuildingLevel entry = buildings.Find(x => x != null && x.buildingId == id);
            if (entry == null) { entry = new CitadelBuildingLevel { buildingId = id }; buildings.Add(entry); }
            entry.level = Math.Max(0, level);
        }
    }

    [Serializable] public sealed class GameSaveData
    {
        public int saveVersion = 1;
        public WorldMemory worldMemory = new WorldMemory();
        public CampaignProgress campaign = new CampaignProgress();
        public CitadelProgress citadel = new CitadelProgress();

        public void Normalize()
        {
            if (worldMemory == null) worldMemory = new WorldMemory();
            if (campaign == null) campaign = new CampaignProgress();
            if (citadel == null) citadel = new CitadelProgress();
            if (worldMemory.discoveredLoreIds == null) worldMemory.discoveredLoreIds = new List<string>();
            if (worldMemory.completedEventIds == null) worldMemory.completedEventIds = new List<string>();
            if (worldMemory.characterAffinities == null) worldMemory.characterAffinities = new List<CharacterAffinity>();
            if (worldMemory.recentLoops == null) worldMemory.recentLoops = new List<LoopResult>();
            if (worldMemory.inheritedTowers == null) worldMemory.inheritedTowers = new List<InheritedTowerSave>();
            if (campaign.unlockedChapterIds == null) campaign.unlockedChapterIds = new List<string>();
            if (campaign.completedChapterIds == null) campaign.completedChapterIds = new List<string>();
            if (campaign.unlockedEndingIds == null) campaign.unlockedEndingIds = new List<string>();
            if (citadel.buildings == null) citadel.buildings = new List<CitadelBuildingLevel>();
            if (citadel.unlockedCardIds == null) citadel.unlockedCardIds = new List<string>();
        }
    }
}
