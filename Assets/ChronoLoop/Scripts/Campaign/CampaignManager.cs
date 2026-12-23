using System;
using System.Collections.Generic;
using UnityEngine;
using ChronoLoop.Domain;

namespace ChronoLoop.Campaign
{
    public sealed class CampaignManager : MonoBehaviour
    {
        [SerializeField] private TimeLoopManager timeLoop;
        [SerializeField] private List<ChapterDefinition> chapters = new List<ChapterDefinition>();
        [SerializeField] private List<EndingDefinition> endings = new List<EndingDefinition>();
        private bool evaluating;

        public event Action<ChapterDefinition> ChapterUnlocked;
        public event Action<EndingDefinition> EndingUnlocked;

        private void Awake() { if (timeLoop == null) timeLoop = FindFirstObjectByType<TimeLoopManager>(); }
        private void OnEnable() { if (timeLoop != null) timeLoop.MemoryChanged += EvaluateProgress; }
        private void OnDisable() { if (timeLoop != null) timeLoop.MemoryChanged -= EvaluateProgress; }
        private void Start() => EvaluateProgress();

        public void EvaluateProgress()
        {
            if (evaluating || timeLoop == null || timeLoop.Memory == null) return;
            evaluating = true;
            try
            {
                foreach (ChapterDefinition chapter in chapters)
                {
                    if (chapter == null || string.IsNullOrWhiteSpace(chapter.chapterId) ||
                        timeLoop.IsChapterUnlocked(chapter.chapterId)) continue;
                    if (chapter.unlockedByDefault || ChapterRequirementsMet(chapter))
                        if (timeLoop.UnlockChapter(chapter.chapterId)) ChapterUnlocked?.Invoke(chapter);
                }
                foreach (EndingDefinition ending in endings)
                {
                    if (ending == null || string.IsNullOrWhiteSpace(ending.endingId) ||
                        timeLoop.SaveData.campaign.unlockedEndingIds.Contains(ending.endingId)) continue;
                    if (EndingRequirementsMet(ending) && timeLoop.UnlockEnding(ending.endingId))
                        EndingUnlocked?.Invoke(ending);
                }
            }
            finally { evaluating = false; }
        }

        public void CompleteChapter(string id)
        {
            if (timeLoop != null && timeLoop.IsChapterUnlocked(id)) timeLoop.CompleteChapter(id);
        }

        private bool ChapterRequirementsMet(ChapterDefinition chapter)
        {
            WorldMemory memory = timeLoop.Memory;
            if (memory.totalLoopsCompleted < chapter.minimumLoops ||
                memory.bossVictories < chapter.minimumBossVictories) return false;
            foreach (string id in chapter.requiredLoreIds)
                if (!memory.HasLore(id)) return false;
            foreach (string id in chapter.requiredChapterIds)
                if (!timeLoop.SaveData.campaign.completedChapterIds.Contains(id)) return false;
            return true;
        }

        private bool EndingRequirementsMet(EndingDefinition ending)
        {
            WorldMemory memory = timeLoop.Memory;
            if (memory.totalLoopsCompleted < ending.minimumLoops ||
                memory.bossVictories < ending.minimumBossVictories) return false;
            foreach (string id in ending.requiredLoreIds)
                if (!memory.HasLore(id)) return false;
            foreach (string id in ending.requiredCompletedChapterIds)
                if (!timeLoop.SaveData.campaign.completedChapterIds.Contains(id)) return false;
            return true;
        }
    }
}
