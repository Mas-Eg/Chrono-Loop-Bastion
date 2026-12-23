using System.Collections.Generic;
using UnityEngine;

namespace ChronoLoop.Data
{
    [CreateAssetMenu(menuName = "Chrono Loop/Wave Config", fileName = "WaveConfig")]
    public sealed class WaveConfigSO : ScriptableObject
    {
        [System.Serializable]
        public sealed class Spawn
        {
            public EnemyDataSO enemy;
            [Min(0)] public int count = 5;
            [Min(0f)] public float delay = 1f;
            [Min(0f)] public float interval = 1f;
            [Min(0.01f)] public float hpMultiplier = 1f;
        }

        [Min(1)] public int wave = 1;
        public bool bossWave;
        public List<Spawn> spawns = new List<Spawn>();
    }
}
