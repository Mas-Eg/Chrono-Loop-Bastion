using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ChronoLoop.Data;
using ChronoLoop.Gameplay;

namespace ChronoLoop
{
    /// <summary>
    /// Owns the life cycle of a loop: start, the three ways it can end (all waves cleared, Citadel fallen,
    /// entropy collapse) and the hand-over to the next loop (new world, heirloom towers, fresh resources).
    /// Entropy sources and effects live in <see cref="EntropyDirector"/>.
    /// </summary>
    public sealed class RunSessionController : MonoBehaviour
    {
        [SerializeField] private TimeLoopManager timeLoop;
        [SerializeField] private WaveDirector waveDirector;
        [SerializeField] private CitadelHealth citadelHealth;
        [SerializeField] private RoadBuilder roads;
        [SerializeField] private GridSystem grid;
        [SerializeField] private SynergySystem synergy;
        [SerializeField] private ResourceManager resources;
        [SerializeField] private DeckController deck;
        [SerializeField] private BuildController build;
        private bool finished;

        public bool LoopFinished => finished;

        private void Awake()
        {
            if (timeLoop == null) timeLoop = FindFirstObjectByType<TimeLoopManager>();
            if (waveDirector == null) waveDirector = FindFirstObjectByType<WaveDirector>();
            if (citadelHealth == null) citadelHealth = FindFirstObjectByType<CitadelHealth>();
            if (roads == null) roads = FindFirstObjectByType<RoadBuilder>();
            if (grid == null) grid = FindFirstObjectByType<GridSystem>();
            if (synergy == null) synergy = FindFirstObjectByType<SynergySystem>();
            if (resources == null) resources = FindFirstObjectByType<ResourceManager>();
            if (deck == null) deck = FindFirstObjectByType<DeckController>();
            if (build == null) build = FindFirstObjectByType<BuildController>();
        }

        private void OnEnable()
        {
            if (waveDirector != null) waveDirector.RunCompleted += OnRunCompleted;
            if (citadelHealth != null) citadelHealth.Fallen += OnCitadelFallen;
            if (timeLoop != null) timeLoop.CollapseReached += OnCollapse;
        }

        private void OnDisable()
        {
            if (waveDirector != null) waveDirector.RunCompleted -= OnRunCompleted;
            if (citadelHealth != null) citadelHealth.Fallen -= OnCitadelFallen;
            if (timeLoop != null) timeLoop.CollapseReached -= OnCollapse;
        }

        private void Start()
        {
            if (timeLoop == null)
            {
                Debug.LogError("RunSessionController requires TimeLoopManager.", this);
                enabled = false;
                return;
            }
            timeLoop.BeginLoop();
            RestoreHeirlooms();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (finished && keyboard != null && keyboard.rKey.wasPressedThisFrame)
                StartNextLoop();
        }

        public bool StartNextLoop()
        {
            if (!finished || timeLoop == null || timeLoop.Phase == LoopPhase.Active) return false;
            finished = false;
            grid?.Regenerate(timeLoop.CurrentLoopNumber + 1);
            roads?.ResetPath();
            roads?.BuildGeneratedRoute();
            citadelHealth?.ResetHealth();
            resources?.ResetForNewRun();
            deck?.ResetDeck(grid != null ? grid.WorldSeed : 0);
            if (!timeLoop.BeginLoop()) { finished = true; return false; }
            RestoreHeirlooms();
            synergy?.RecalculateAll();
            waveDirector?.StartRun();
            return true;
        }

        // ---- ending a loop ---------------------------------------------------------------------

        private void OnRunCompleted()
        {
            if (!BeginFinish()) return;
            Finish(true, false);
        }

        private void OnCitadelFallen()
        {
            if (!BeginFinish()) return;
            waveDirector?.CancelRun();
            Finish(false, false);
        }

        /// <summary>Entropy reached 100: time itself ends the cycle. Cleared waves still pay some fragments.</summary>
        private void OnCollapse()
        {
            if (!BeginFinish()) return;
            waveDirector?.CancelRun();
            Finish(false, true);
        }

        private int CurrentWave => waveDirector != null ? waveDirector.CurrentWave : 0;

        private void Finish(bool survived, bool collapsed)
        {
            bool boss = waveDirector != null && waveDirector.BossDefeated;
            int fragments = LoopRewards.Fragments(timeLoop.EntropyConfig, survived, CurrentWave, boss, CitadelBonuses.ExtraCompletionShards);
            timeLoop.CompleteLoop(survived, CurrentWave, boss, fragments, collapsed);
        }

        /// <summary>Marks the loop finished once and remembers the heirloom towers before the board changes.</summary>
        private bool BeginFinish()
        {
            if (finished || timeLoop == null || timeLoop.Phase != LoopPhase.Active) return false;
            finished = true;
            CaptureHeirlooms();
            return true;
        }

        // ---- heirlooms -------------------------------------------------------------------------

        private void CaptureHeirlooms()
        {
            if (timeLoop == null || timeLoop.Memory == null) return;
            int count = (timeLoop.EntropyConfig != null ? timeLoop.EntropyConfig.inheritedTowerCount : 0) + CitadelBonuses.HeirloomTowers;
            timeLoop.Memory.inheritedTowers = LoopInheritance.Capture(grid, count, timeLoop.CurrentLoopNumber);
        }

        private void RestoreHeirlooms()
        {
            if (timeLoop == null || timeLoop.Memory == null || grid == null) return;
            IReadOnlyList<ChronoLoop.Domain.InheritedTowerSave> saved = timeLoop.Memory.inheritedTowers;
            if (saved == null || saved.Count == 0) return;

            int restored = LoopInheritance.Restore(grid, saved, build != null ? build.TowerOptions : null);
            if (restored > 0)
                FindFirstObjectByType<EntropyDirector>()?.Announce(restored + " heirloom tower" + (restored > 1 ? "s" : "") + " carried over from the last loop");
        }
    }
}
