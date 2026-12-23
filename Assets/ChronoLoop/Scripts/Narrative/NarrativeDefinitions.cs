using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChronoLoop.Narrative
{
    public enum NarrativeConditionType
    {
        MinimumLoopCount,
        MinimumBossVictories,
        MinimumEntropy,
        LoreDiscovered,
        CharacterAffinityAtLeast
    }

    [Serializable] public sealed class NarrativeCondition
    {
        public NarrativeConditionType type;
        public string id;
        [Min(0)] public int value;
    }

    [CreateAssetMenu(menuName = "Chrono Loop/Narrative/Event", fileName = "NarrativeEvent")]
    public sealed class NarrativeEventDefinition : ScriptableObject
    {
        public string eventId;
        public string title;
        [TextArea(2, 6)] public string summary;
        public bool triggerOnce = true;
        public List<NarrativeCondition> conditions = new List<NarrativeCondition>();
        public List<string> unlockLoreIds = new List<string>();
    }
}
