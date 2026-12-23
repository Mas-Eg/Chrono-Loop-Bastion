using UnityEngine;

public class Enemy : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private int maxHealth = 30;
    [SerializeField] private int reward = 10;
    [SerializeField] private int baseDamage = 1;

    private int currentHealth;
    private Transform[] path;
    private int waypointIndex;
    private bool initialized;

    public float Progress { get; private set; }
    public bool IsAlive => currentHealth > 0;

    public void Initialize(Transform[] waypoints, float speedMultiplier, int healthMultiplier)
    {
        path = waypoints;
        moveSpeed *= speedMultiplier;
        maxHealth *= healthMultiplier;
        currentHealth = maxHealth;
        initialized = path != null && path.Length > 0;
        if (initialized) transform.position = path[0].position;
    }

    private void Update()
    {
        if (!initialized || GameManager.Instance == null || GameManager.Instance.IsGameOver) return;
        if (waypointIndex >= path.Length) { ReachBase(); return; }

        Vector3 target = path[waypointIndex].position;
        transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);

        if ((transform.position - target).sqrMagnitude < 0.01f)
        {
            waypointIndex++;
            Progress = waypointIndex;
            if (waypointIndex >= path.Length) ReachBase();
        }
    }

    public void TakeDamage(int damage)
    {
        if (currentHealth <= 0) return;
        currentHealth -= damage;
        if (currentHealth <= 0)
        {
            GameManager.Instance?.AddGold(reward);
            Destroy(gameObject);
        }
    }

    private void ReachBase()
    {
        GameManager.Instance?.DamageBase(baseDamage);
        Destroy(gameObject);
    }
}
