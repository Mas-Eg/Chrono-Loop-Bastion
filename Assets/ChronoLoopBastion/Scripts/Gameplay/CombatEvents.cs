using System;
using UnityEngine;

namespace ChronoLoop.Gameplay
{
    /// <summary>
    /// Event hub for combat. Systems that need to react to combat (economy, UI, loop tracking,
    /// entropy) subscribe here instead of holding references to enemies and towers.
    /// Static events are cleared on every Play Mode start so no handler survives a domain-reload-free enter.
    /// </summary>
    public static class CombatEvents
    {
        public static event Action<EnemyController> EnemySpawned;
        /// <summary>Enemy, gold reward.</summary>
        public static event Action<EnemyController, int> EnemyKilled;
        /// <summary>Enemy, Citadel damage dealt.</summary>
        public static event Action<EnemyController, int> EnemyLeaked;
        /// <summary>Enemy, damage actually applied after armor.</summary>
        public static event Action<EnemyController, float> EnemyDamaged;
        public static event Action<TowerController> TowerPlaced;
        public static event Action<TowerController> TowerUpgraded;

        public static void RaiseEnemySpawned(EnemyController enemy) => EnemySpawned?.Invoke(enemy);
        public static void RaiseEnemyKilled(EnemyController enemy, int gold) => EnemyKilled?.Invoke(enemy, gold);
        public static void RaiseEnemyLeaked(EnemyController enemy, int damage) => EnemyLeaked?.Invoke(enemy, damage);
        public static void RaiseEnemyDamaged(EnemyController enemy, float applied) => EnemyDamaged?.Invoke(enemy, applied);
        public static void RaiseTowerPlaced(TowerController tower) => TowerPlaced?.Invoke(tower);
        public static void RaiseTowerUpgraded(TowerController tower) => TowerUpgraded?.Invoke(tower);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            EnemySpawned = null;
            EnemyKilled = null;
            EnemyLeaked = null;
            EnemyDamaged = null;
            TowerPlaced = null;
            TowerUpgraded = null;
        }
    }
}
