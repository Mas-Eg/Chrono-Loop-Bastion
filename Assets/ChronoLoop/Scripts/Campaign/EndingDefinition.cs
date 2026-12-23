using System.Collections.Generic;
using UnityEngine;

namespace ChronoLoop.Campaign
{
    [CreateAssetMenu(menuName = "Chrono Loop/Campaign/Ending", fileName = "Ending")]
    public sealed class EndingDefinition : ScriptableObject
    {
        public string endingId;
        public string displayName;
        [TextArea(2, 5)] public string description;
        [Min(0)] public int minimumLoops;
        [Min(0)] public int minimumBossVictories;
        public List<string> requiredLoreIds = new List<string>();
        public List<string> requiredCompletedChapterIds = new List<string>();
    }
}
