// Stand-in for the file-based save service; only needed by suites that compile TimeLoopManager.
using System;

namespace ChronoLoop.Infrastructure
{
    public static class SaveService
    {
        public static bool TryLoad(out ChronoLoop.Domain.GameSaveData data) { data = null; return false; }
        public static void Save(ChronoLoop.Domain.GameSaveData data) { }
    }
}
