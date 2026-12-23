using System;
using System.Collections.Generic;
using UnityEngine;
using ChronoLoop.Domain;

namespace ChronoLoop.Narrative
{
    public sealed class NarrativeManager : MonoBehaviour
    {
        [SerializeField] private TimeLoopManager timeLoop;
        [SerializeField] private List<NarrativeEventDefinition> events = new List<NarrativeEventDefinition>();
        private readonly HashSet<string> triggeredThisLoop = new HashSet<string>();
        private bool evaluating;

        public event Action<NarrativeEventDefinition> EventTriggered;

        private void Awake() { if (timeLoop == null) timeLoop = FindFirstObjectByType<TimeLoopManager>(); }
        private void OnEnable()
        {
            if (timeLoop == null) return;
            timeLoop.LoopStarted += OnLoopStarted;
            timeLoop.MemoryChanged += EvaluateAvailableEvents;
        }
        private void OnDisable()
        {
            if (timeLoop == null) return;
            timeLoop.LoopStarted -= OnLoopStarted;
            timeLoop.MemoryChanged -= EvaluateAvailableEvents;
        }
        private void Start() => EvaluateAvailableEvents();
        private void OnLoopStarted(int _) { triggeredThisLoop.Clear(); EvaluateAvailableEvents(); }

        public void EvaluateAvailableEvents()
        {
            if (evaluating || timeLoop == null || timeLoop.Memory == null) return;
            evaluating = true;
            try
            {
                foreach (NarrativeEventDefinition definition in events)
                {
                    if (definition == null || string.IsNullOrWhiteSpace(definition.eventId)) continue;
                    if (definition.triggerOnce && timeLoop.Memory.HasCompletedEvent(definition.eventId)) continue;
                    if (triggeredThisLoop.Contains(definition.eventId) || !ConditionsMet(definition)) continue;

                    triggeredThisLoop.Add(definition.eventId);
                    if (definition.triggerOnce) timeLoop.MarkEventCompleted(definition.eventId);
                    if (definition.unlockLoreIds != null)
                        foreach (string loreId in definition.unlockLoreIds) timeLoop.DiscoverLore(loreId);
                    EventTriggered?.Invoke(definition);
                }
            }
            finally { evaluating = false; }
        }

        private bool ConditionsMet(NarrativeEventDefinition definition)
        {
            foreach (NarrativeCondition condition in definition.conditions)
            {
                if (condition == null) continue;
                bool passed;
                switch (condition.type)
                {
                    case NarrativeConditionType.MinimumLoopCount:
                        passed = timeLoop.Memory.totalLoopsStarted >= condition.value; break;
                    case NarrativeConditionType.MinimumBossVictories:
                        passed = timeLoop.Memory.bossVictories >= condition.value; break;
                    case NarrativeConditionType.MinimumEntropy:
                        passed = timeLoop.CurrentEntropy >= condition.value; break;
                    case NarrativeConditionType.LoreDiscovered:
                        passed = timeLoop.Memory.HasLore(condition.id); break;
                    case NarrativeConditionType.CharacterAffinityAtLeast:
                        passed = timeLoop.GetCharacterAffinity(condition.id) >= condition.value; break;
                    default: passed = false; break;
                }
                if (!passed) return false;
            }
            return true;
        }
    }
}
