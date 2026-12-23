using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private float speed = 10f;
    [SerializeField] private float lifeTime = 3f;

    private Enemy target;
    private int damage;

    public void Initialize(Enemy newTarget, int hitDamage)
    {
        target = newTarget;
        damage = hitDamage;
        Destroy(gameObject, lifeTime);
    }

    private void Update()
    {
        if (target == null || !target.IsAlive) { Destroy(gameObject); return; }

        Vector3 direction = target.transform.position - transform.position;
        transform.position = Vector3.MoveTowards(transform.position, target.transform.position, speed * Time.deltaTime);

        if (direction.sqrMagnitude < 0.12f)
        {
            target.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}
