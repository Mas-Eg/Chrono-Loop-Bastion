using UnityEngine;

public class Tower : MonoBehaviour
{
    [SerializeField] private float range = 3.5f;
    [SerializeField] private float shotsPerSecond = 1f;
    [SerializeField] private int damage = 10;
    [SerializeField] private Projectile projectilePrefab;
    [SerializeField] private Transform firePoint;

    private float cooldown;

    private void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.IsGameOver) return;
        cooldown -= Time.deltaTime;
        Enemy target = FindTarget();
        if (target == null || cooldown > 0f) return;

        if (projectilePrefab != null)
        {
            Transform origin = firePoint != null ? firePoint : transform;
            Projectile projectile = Instantiate(projectilePrefab, origin.position, Quaternion.identity);
            projectile.Initialize(target, damage);
        }
        else
        {
            target.TakeDamage(damage);
        }

        cooldown = 1f / Mathf.Max(0.01f, shotsPerSecond);
    }

    private Enemy FindTarget()
    {
        Enemy[] enemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
        Enemy best = null;
        float bestProgress = float.MinValue;
        foreach (Enemy enemy in enemies)
        {
            if (enemy == null || !enemy.IsAlive) continue;
            float distance = Vector2.Distance(transform.position, enemy.transform.position);
            if (distance <= range && enemy.Progress > bestProgress)
            {
                best = enemy;
                bestProgress = enemy.Progress;
            }
        }
        return best;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, range);
    }
}
