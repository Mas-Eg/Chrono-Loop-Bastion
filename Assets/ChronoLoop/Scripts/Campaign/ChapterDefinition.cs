using System.Collections.Generic;
using UnityEngine;

namespace ChronoLoop.Campaign
{
    [CreateAssetMenu(menuName = "Chrono Loop/Campaign/Chapter", fileName = "Chapter")]
    public sealed class ChapterDefinition : ScriptableObject
    {
        public string chapterId;
        public string displayName;
        [TextArea(2, 5)] public string synopsis;
        public bool unlockedByDefault;
        [Min(0)] public int minimumLoops;
        [Min(0)] public int minimumBossVictories;
        public List<string> requiredLoreIds = new List<string>();
        public List<string> requiredChapterIds = new List<string>();
    }
}
