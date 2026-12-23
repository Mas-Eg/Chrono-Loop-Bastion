using System;
using UnityEngine;
using ChronoLoop.Data;
using ChronoLoop.Domain;
using ChronoLoop.Infrastructure;

namespace ChronoLoop
{
    public enum LoopPhase { Idle, Active, Completed, Failed }

    [DefaultExecutionOrder(-100)]
    public sealed class TimeLoopManager : MonoBehaviour
    {
        private const int CurrentSaveVersion = 1;
        private const int MaxRecentLoops = 20;
        [SerializeField] private bool loadSaveOnAwake = true;
        [SerializeField, Range(0, 100)] private int startingEntropy;
        [SerializeField] private EntropyConfigSO entropyConfig;
        public const int MaxEntropy = 100;

        private GameSaveData saveData;
        private int currentLoopNumber;
        private int currentEntropy;
        private int currentWaves;
        private bool currentBossDefeated;

        public GameSaveData SaveData => saveData;
        public WorldMemory Memory => saveData != null ? saveData.worldMemory : null;
        public LoopPhase Phase { get; private set; } = LoopPhase.Idle;
        public int CurrentLoopNumber => currentLoopNumber;
        public int CurrentEntropy => currentEntropy;
        public EntropyConfigSO EntropyConfig => entropyConfig;
        public EntropyState EntropyState { get; private set; }
        public event Action<int> EntropyChanged;
        public event Action<EntropyState, EntropyState> EntropyStateChanged;
        /// <summary>Raised once when entropy reaches 100: the cycle ends.</summary>
        public event Action CollapseReached;
        public event Action<int> LoopStarted;
        public event Action<LoopResult> LoopEnded;
        public event Action MemoryChanged;

        private void Awake()
        {
            if (loadSaveOnAwake && SaveService.TryLoad(out GameSaveData loaded)) saveData = loaded;
            else saveData = new GameSaveData();
            saveData.Normalize();
            saveData.saveVersion = CurrentSaveVersion;
            if (entropyConfig == null) entropyConfig = ScriptableObject.CreateInstance<EntropyConfigSO>();
        }

        public bool BeginLoop()
        {
            if (Phase == LoopPhase.Active) return false;
            currentLoopNumber = ++saveData.worldMemory.totalLoopsStarted;
            // Part of the last loop's entropy scars this one, then the scar is spent.
            int calmed = Mathf.RoundToInt(CitadelBonuses.Get(CitadelEffectType.StartingEntropyReduction));
            currentEntropy = Mathf.Clamp(startingEntropy + saveData.worldMemory.entropyResidue - calmed, 0, MaxEntropy - 1);
            saveData.worldMemory.entropyResidue = 0;
            SetEntropyState(entropyConfig.StateFor(currentEntropy));
            currentWaves = 0;
            currentBossDefeated = false;
            Phase = LoopPhase.Active;
            SaveNow();
            MemoryChanged?.Invoke();
            LoopStarted?.Invoke(currentLoopNumber);
            return true;
        }

        public bool CompleteLoop(bool survived, int waves, bool bossDefeated, int fragments, bool collapsed = false)
        {
            if (Phase != LoopPhase.Active) return false;
            currentWaves = Mathf.Max(currentWaves, waves);
            currentBossDefeated |= bossDefeated;
            fragments = Mathf.Max(0, fragments);

            WorldMemory memory = saveData.worldMemory;
            memory.totalLoopsCompleted++;
            memory.fragmentsCollected += fragments;
            if (currentBossDefeated) memory.bossVictories++;

            var result = new LoopResult
            {
                loopNumber = currentLoopNumber,
                wavesCompleted = currentWaves,
                citadelSurvived = survived,
                bossDefeated = currentBossDefeated,
                fragmentsCollected = fragments,
                finalEntropy = currentEntropy,
                endedByCollapse = collapsed,
                endedAtUtc = DateTime.UtcNow.ToString("O")
            };
            memory.recentLoops.Add(result);
            while (memory.recentLoops.Count > MaxRecentLoops) memory.recentLoops.RemoveAt(0);
            saveData.citadel.chronoshards += fragments;
            memory.entropyResidue = Mathf.Min(entropyConfig.maxCarryOver,
                Mathf.RoundToInt(currentEntropy * entropyConfig.carryOverFraction * CitadelBonuses.EntropyCarryMultiplier));
            Phase = survived ? LoopPhase.Completed : LoopPhase.Failed;
            SaveNow();
            MemoryChanged?.Invoke();
            LoopEnded?.Invoke(result);
            return true;
        }

        public void RecordWaveCleared(int wave) { if (Phase == LoopPhase.Active) currentWaves = Mathf.Max(currentWaves, wave); }
        public void RecordBossDefeated() { if (Phase == LoopPhase.Active) currentBossDefeated = true; }

        public void AddEntropy(int amount)
        {
            if (Phase != LoopPhase.Active || amount == 0) return;
            int previous = currentEntropy;
            currentEntropy = Mathf.Clamp(currentEntropy + amount, 0, MaxEntropy);
            if (previous == currentEntropy) return;

            MemoryChanged?.Invoke();
            EntropyChanged?.Invoke(currentEntropy);
            SetEntropyState(entropyConfig.StateFor(currentEntropy));
            if (currentEntropy >= MaxEntropy) CollapseReached?.Invoke();
        }

        private void SetEntropyState(EntropyState next)
        {
            if (next == EntropyState) return;
            EntropyState previous = EntropyState;
            EntropyState = next;
            EntropyStateChanged?.Invoke(previous, next);
        }

        public bool DiscoverLore(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || saveData.worldMemory.discoveredLoreIds.Contains(id)) return false;
            saveData.worldMemory.discoveredLoreIds.Add(id);
            SaveNow(); MemoryChanged?.Invoke(); return true;
        }

        public bool MarkEventCompleted(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || saveData.worldMemory.completedEventIds.Contains(id)) return false;
            saveData.worldMemory.completedEventIds.Add(id);
            SaveNow(); MemoryChanged?.Invoke(); return true;
        }

        public void AddCharacterAffinity(string id, int amount)
        {
            saveData.worldMemory.AddAffinity(id, amount);
            SaveNow(); MemoryChanged?.Invoke();
        }

        public int GetCharacterAffinity(string id) => saveData.worldMemory.GetAffinity(id);
        public bool TrySpendChronoshards(int amount)
        {
            if (amount < 0 || saveData.citadel.chronoshards < amount) return false;
            saveData.citadel.chronoshards -= amount;
            SaveNow(); MemoryChanged?.Invoke(); return true;
        }
        public void AddChronoshards(int amount)
        {
            if (amount <= 0) return;
            saveData.citadel.chronoshards += amount;
            SaveNow(); MemoryChanged?.Invoke();
        }
        public int GetBuildingLevel(string id) => saveData.citadel.GetBuildingLevel(id);
        public void SetBuildingLevel(string id, int level)
        {
            saveData.citadel.SetBuildingLevel(id, level);
            SaveNow(); MemoryChanged?.Invoke();
        }
        public bool UnlockCard(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || saveData.citadel.unlockedCardIds.Contains(id)) return false;
            saveData.citadel.unlockedCardIds.Add(id);
            SaveNow(); MemoryChanged?.Invoke(); return true;
        }
        public bool IsChapterUnlocked(string id) => saveData.campaign.unlockedChapterIds.Contains(id);
        public bool UnlockChapter(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || IsChapterUnlocked(id)) return false;
            saveData.campaign.unlockedChapterIds.Add(id);
            SaveNow(); MemoryChanged?.Invoke(); return true;
        }
        public void CompleteChapter(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || saveData.campaign.completedChapterIds.Contains(id)) return;
            saveData.campaign.completedChapterIds.Add(id);
            SaveNow(); MemoryChanged?.Invoke();
        }
        public bool UnlockEnding(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || saveData.campaign.unlockedEndingIds.Contains(id)) return false;
            saveData.campaign.unlockedEndingIds.Add(id);
            SaveNow(); MemoryChanged?.Invoke(); return true;
        }

        public void SaveNow()
        {
            if (saveData == null) return;
            saveData.saveVersion = CurrentSaveVersion;
            SaveService.Save(saveData);
        }
        private void OnApplicationPause(bool paused) { if (paused) SaveNow(); }
        private void OnApplicationQuit() => SaveNow();
    }
}
