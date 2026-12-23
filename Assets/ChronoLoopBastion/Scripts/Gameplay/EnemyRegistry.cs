using System.Collections.Generic;
using UnityEngine;
using ChronoLoop.Data;

namespace ChronoLoop.Gameplay
{
    /// <summary>
    /// Single list of live enemies. Towers, projectiles and the wave director query it instead of
    /// calling FindObjectsByType every frame.
    /// </summary>
    public static class EnemyRegistry
    {
        private static readonly List<EnemyController> Active = new List<EnemyController>(64);

        public static int Count => Active.Count;

        public static int AliveCount
        {
            get
            {
                int alive = 0;
                for (int i = 0; i < Active.Count; i++)
                    if (Active[i] != null && Active[i].Alive) alive++;
                return alive;
            }
        }

        internal static void Register(EnemyController enemy)
        {
            if (enemy != null && !Active.Contains(enemy)) Active.Add(enemy);
        }

        internal static void Unregister(EnemyController enemy) => Active.Remove(enemy);

        /// <summary>Best living enemy within <paramref name="range"/> (XZ plane) by priority, or null.</summary>
        public static EnemyController FindTarget(Vector3 origin, float range, TargetPriority priority, bool canTargetAir)
        {
            EnemyController best = null;
            float bestScore = float.NegativeInfinity;
            float rangeSqr = range * range;

            for (int i = 0; i < Active.Count; i++)
            {
                EnemyController enemy = Active[i];
                if (enemy == null || !enemy.Alive) continue;
                if (enemy.IsAir && !canTargetAir) continue;

                float distanceSqr = FlatDistanceSqr(origin, enemy.transform.position);
                if (distanceSqr > rangeSqr) continue;

                float score;
                switch (priority)
                {
                    case TargetPriority.Closest: score = -distanceSqr; break;
                    case TargetPriority.Strongest: score = enemy.CurrentHealth; break;
                    default: score = enemy.PathProgress; break;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    best = enemy;
                }
            }

            return best;
        }

        /// <summary>Fills <paramref name="buffer"/> with living enemies within radius of a point. Returns the count.</summary>
        public static int CollectInRadius(Vector3 center, float radius, List<EnemyController> buffer, bool includeAir)
        {
            if (buffer == null) return 0;
            buffer.Clear();
            float radiusSqr = radius * radius;

            for (int i = 0; i < Active.Count; i++)
            {
                EnemyController enemy = Active[i];
                if (enemy == null || !enemy.Alive) continue;
                if (enemy.IsAir && !includeAir) continue;
                if (FlatDistanceSqr(center, enemy.transform.position) <= radiusSqr) buffer.Add(enemy);
            }

            return buffer.Count;
        }

        private static float FlatDistanceSqr(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return dx * dx + dz * dz;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Active.Clear();
    }
}
