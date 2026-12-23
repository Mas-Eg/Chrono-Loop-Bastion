using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ChronoLoop;
using ChronoLoop.Data;

namespace ChronoLoop.Gameplay
{
    public sealed class WaveDirector : MonoBehaviour
    {
        [SerializeField] private List<WaveConfigSO> waves = new List<WaveConfigSO>();
        [SerializeField] private GridSystem grid;
        [SerializeField] private RoadBuilder roadBuilder;
        [SerializeField] private Transform legacySpawn;
        [SerializeField] private Transform legacyRouteEnd;
        [SerializeField] private CitadelHealth citadel;
        [SerializeField, Min(0f)] private float intermission = 8f;
        [SerializeField] private EntropyDirector entropy;

        public int CurrentWave { get; private set; }
        public int TotalWaves { get; private set; }
        public float SecondsUntilNextWave { get; private set; }
        public bool WaitingForRoute { get; private set; }
        public bool BossDefeated { get; private set; }
        public event System.Action<int> WaveStarted;
        public event System.Action<int> WaveCleared;
        public event System.Action RunCompleted;
        private Coroutine run;
        private WaveConfigSO previousWave;
        private int echoSpawners;

        private void Awake()
        {
            if (grid == null) grid = FindFirstObjectByType<GridSystem>();
            if (roadBuilder == null) roadBuilder = FindFirstObjectByType<RoadBuilder>();
            if (citadel == null) citadel = FindFirstObjectByType<CitadelHealth>();
            if (entropy == null) entropy = FindFirstObjectByType<EntropyDirector>();
        }

        private void Start() => StartRun();

        public void StartRun()
        {
            CancelRun();
            CurrentWave = 0;
            BossDefeated = false;
            previousWave = null;
            echoSpawners = 0;
            if (!HasPlayableWave())
            {
                Debug.LogError("WaveDirector: no valid waves are assigned (missing or empty WaveConfigSO references). " +
                               "Run Chrono-Loop > Build MVP Test Scene to regenerate the data assets.", this);
                return;
            }
            TotalWaves = CountPlayableWaves();
            run = StartCoroutine(RunWaves());
        }

        public void CancelRun()
        {
            // Also stops any echo spawners that are still running.
            StopAllCoroutines();
            run = null;
            echoSpawners = 0;
        }

        private IEnumerator RunWaves()
        {
            // The route is player-authored; do not spawn enemies until it reaches the Citadel.
            WaitingForRoute = true;
            while (!HasValidRoute()) yield return null;
            WaitingForRoute = false;

            foreach (WaveConfigSO wave in waves)
            {
                if (wave == null) continue;
                for (float remaining = intermission; remaining > 0f; remaining -= Time.deltaTime)
                {
                    SecondsUntilNextWave = remaining;
                    yield return null;
                }
                SecondsUntilNextWave = 0f;
                if (citadel != null && citadel.HP <= 0) yield break;

                CurrentWave = wave.wave;
                WaveStarted?.Invoke(CurrentWave);
                List<Vector3> route = ResolveRoute();
                if (route == null || route.Count < 2)
                {
                    Debug.LogError("WaveDirector: route became invalid before wave " + wave.wave, this);
                    yield break;
                }

                if (wave.spawns == null)
                {
                    Debug.LogError("Wave " + wave.wave + " has no spawn list.", this);
                    continue;
                }

                // High entropy replays part of the previous wave as ghosts that pay nothing.
                float echoFraction = entropy != null ? entropy.EchoFraction : 0f;
                if (previousWave != null && echoFraction > 0f)
                    StartCoroutine(SpawnEchoes(previousWave, echoFraction, route));
                previousWave = wave;

                foreach (WaveConfigSO.Spawn config in wave.spawns)
                {
                    if (config == null || config.enemy == null || config.enemy.prefab == null)
                    {
                        Debug.LogError("Wave " + wave.wave + " has an incomplete spawn entry.", this);
                        continue;
                    }
                    yield return new WaitForSeconds(config.delay);
                    for (int i = 0; i < config.count; i++)
                    {
                        SpawnEnemy(config.enemy, route, config.hpMultiplier, false);
                        yield return new WaitForSeconds(config.interval);
                    }
                }

                while (EnemyRegistry.AliveCount > 0 || echoSpawners > 0)
                {
                    if (citadel != null && citadel.HP <= 0) yield break;
                    yield return null;
                }

                if (wave.bossWave) BossDefeated = true;
                WaveCleared?.Invoke(CurrentWave);
            }

            RunCompleted?.Invoke();
            run = null;
        }

        private EnemyController SpawnEnemy(EnemyDataSO data, List<Vector3> route, float hpMultiplier, bool echo)
        {
            GameObject instance = Instantiate(data.prefab, route[0], Quaternion.identity);
            EnemyController enemy = instance.GetComponent<EnemyController>();
            if (enemy == null)
            {
                Debug.LogError("Enemy prefab '" + instance.name + "' lacks EnemyController.", instance);
                Destroy(instance);
                return null;
            }
            enemy.Init(data, route, hpMultiplier, citadel);
            if (echo) enemy.MarkEcho();
            return enemy;
        }

        /// <summary>Ghosts of the previous wave: a fraction of its enemies, weaker, worth nothing. Bosses never echo.</summary>
        private IEnumerator SpawnEchoes(WaveConfigSO source, float fraction, List<Vector3> route)
        {
            echoSpawners++;
            int total = 0;
            foreach (WaveConfigSO.Spawn config in source.spawns)
            {
                if (config == null || config.enemy == null || config.enemy.prefab == null || config.enemy.isBoss) continue;
                int count = Mathf.CeilToInt(config.count * fraction);
                if (count <= 0) continue;

                yield return new WaitForSeconds(Mathf.Max(0.5f, config.delay * 0.5f));
                for (int i = 0; i < count; i++)
                {
                    if (SpawnEnemy(config.enemy, route, config.hpMultiplier * entropy.EchoHpMultiplier, true) != null) total++;
                    yield return new WaitForSeconds(config.interval * 1.3f);
                }
            }
            if (total > 0) entropy.Announce("Echoes of wave " + source.wave + " rise: " + total + " ghosts");
            echoSpawners--;
        }

        private int CountPlayableWaves()
        {
            int count = 0;
            foreach (WaveConfigSO wave in waves)
                if (wave != null && wave.spawns != null && wave.spawns.Count > 0) count++;
            return count;
        }

        private bool HasPlayableWave()
        {
            foreach (WaveConfigSO wave in waves)
                if (wave != null && wave.spawns != null && wave.spawns.Count > 0) return true;
            return false;
        }

        private bool HasValidRoute()
        {
            if (grid != null && roadBuilder != null) return roadBuilder.IsComplete;
            return legacySpawn != null && legacyRouteEnd != null;
        }

        private List<Vector3> ResolveRoute()
        {
            if (grid != null && roadBuilder != null && roadBuilder.IsComplete)
                return roadBuilder.GetWorldPath();
            if (legacySpawn != null && legacyRouteEnd != null)
                return new List<Vector3> { legacySpawn.position, legacyRouteEnd.position };
            return null;
        }
    }
}
