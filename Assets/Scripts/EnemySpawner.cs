using System.Collections;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private Enemy enemyPrefab;
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float timeBetweenEnemies = 0.8f;
    [SerializeField] private float timeBetweenWaves = 4f;
    [SerializeField] private int enemiesInFirstWave = 5;
    [SerializeField] private float speedIncreasePerWave = 0.08f;
    [SerializeField] private int healthIncreaseEveryWaves = 2;

    public int CurrentWave { get; private set; }
    public event System.Action<int> OnWaveChanged;

    private IEnumerator Start()
    {
        if (enemyPrefab == null || waypoints == null || waypoints.Length < 2)
        {
            Debug.LogError("EnemySpawner: assign an enemy prefab and at least two waypoints.");
            yield break;
        }

        while (GameManager.Instance != null && !GameManager.Instance.IsGameOver)
        {
            CurrentWave++;
            OnWaveChanged?.Invoke(CurrentWave);
            int count = enemiesInFirstWave + (CurrentWave - 1) * 2;
            float speed = 1f + (CurrentWave - 1) * speedIncreasePerWave;
            int health = 1 + (CurrentWave - 1) / Mathf.Max(1, healthIncreaseEveryWaves);

            for (int i = 0; i < count; i++)
            {
                if (GameManager.Instance.IsGameOver) yield break;
                Enemy enemy = Instantiate(enemyPrefab, waypoints[0].position, Quaternion.identity);
                enemy.Initialize(waypoints, speed, health);
                yield return new WaitForSeconds(timeBetweenEnemies);
            }

            while (FindObjectsByType<Enemy>(FindObjectsSortMode.None).Length > 0)
            {
                if (GameManager.Instance.IsGameOver) yield break;
                yield return null;
            }
            yield return new WaitForSeconds(timeBetweenWaves);
        }
    }
}
