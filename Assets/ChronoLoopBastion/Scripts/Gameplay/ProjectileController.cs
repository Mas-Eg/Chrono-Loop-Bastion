using System.Collections.Generic;
using UnityEngine;
using ChronoLoop.Data;

namespace ChronoLoop.Gameplay
{
    /// <summary>
    /// Homing projectile. Instances are pooled; when no prefab is configured a small sphere is used.
    /// If the target dies in flight the projectile finishes at the last known position, so splash still lands.
    /// </summary>
    public sealed class ProjectileController : MonoBehaviour
    {
        private const float HitDistance = 0.12f;
        private const float MaxLifetime = 6f;
        private const float FallbackScale = 0.22f;

        // Pools are keyed by prefab instance id; 0 is the built-in fallback sphere.
        private static readonly Dictionary<int, Stack<ProjectileController>> Pools =
            new Dictionary<int, Stack<ProjectileController>>();
        private static readonly List<EnemyController> SplashBuffer = new List<EnemyController>(16);
        private static MaterialPropertyBlock colorBlock;

        private EnemyController target;
        private Vector3 lastKnownPoint;
        private DamagePacket packet;
        private float speed;
        private float age;
        private bool active;
        private int poolKey;
        private Renderer[] renderers;

        /// <summary>Launches a projectile, or applies the hit at once when speed is zero.</summary>
        public static void Fire(GameObject prefab, Vector3 origin, EnemyController target,
            DamagePacket packet, float speed, Color color)
        {
            if (target == null) return;
            if (speed <= 0f)
            {
                ApplyAt(target.AimPoint, target, packet);
                return;
            }

            ProjectileController projectile = Acquire(prefab);
            projectile.Launch(origin, target, packet, speed, color);
        }

        /// <summary>Applies a packet at a point: to everything in splash radius, or to the target alone.</summary>
        public static void ApplyAt(Vector3 point, EnemyController target, DamagePacket packet)
        {
            if (packet.splashRadius > 0f)
            {
                EnemyRegistry.CollectInRadius(point, packet.splashRadius, SplashBuffer, true);
                for (int i = 0; i < SplashBuffer.Count; i++)
                    if (SplashBuffer[i] != null) SplashBuffer[i].Apply(packet);
                SplashBuffer.Clear();
            }
            else if (target != null && target.Alive)
            {
                target.Apply(packet);
            }
        }

        private static ProjectileController Acquire(GameObject prefab)
        {
            int key = prefab != null ? prefab.GetInstanceID() : 0;
            if (!Pools.TryGetValue(key, out Stack<ProjectileController> pool))
            {
                pool = new Stack<ProjectileController>();
                Pools[key] = pool;
            }

            while (pool.Count > 0)
            {
                ProjectileController pooled = pool.Pop();
                if (pooled != null) return pooled;
            }

            GameObject instance;
            if (prefab != null)
            {
                instance = Instantiate(prefab);
            }
            else
            {
                instance = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                instance.name = "Projectile";
                Collider collider = instance.GetComponent<Collider>();
                if (collider != null) Destroy(collider);
                instance.transform.localScale = Vector3.one * FallbackScale;
            }

            ProjectileController created = instance.GetComponent<ProjectileController>();
            if (created == null) created = instance.AddComponent<ProjectileController>();
            created.poolKey = key;
            created.renderers = instance.GetComponentsInChildren<Renderer>(true);
            return created;
        }

        private void Launch(Vector3 origin, EnemyController newTarget, DamagePacket newPacket, float newSpeed, Color color)
        {
            transform.position = origin;
            target = newTarget;
            lastKnownPoint = newTarget.AimPoint;
            packet = newPacket;
            speed = newSpeed;
            age = 0f;
            active = true;
            Tint(color);
            gameObject.SetActive(true);
        }

        private void Tint(Color color)
        {
            if (renderers == null) return;
            if (colorBlock == null) colorBlock = new MaterialPropertyBlock();
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null) continue;
                renderer.GetPropertyBlock(colorBlock);
                colorBlock.SetColor("_BaseColor", color);
                colorBlock.SetColor("_Color", color);
                renderer.SetPropertyBlock(colorBlock);
            }
        }

        private void Update()
        {
            if (!active) return;

            age += Time.deltaTime;
            if (age > MaxLifetime)
            {
                Release();
                return;
            }

            if (target != null && target.Alive) lastKnownPoint = target.AimPoint;

            Vector3 toPoint = lastKnownPoint - transform.position;
            float step = speed * Time.deltaTime;
            if (toPoint.magnitude <= step + HitDistance)
            {
                ApplyAt(lastKnownPoint, target, packet);
                Release();
                return;
            }

            transform.position += toPoint.normalized * step;
        }

        private void Release()
        {
            active = false;
            target = null;
            gameObject.SetActive(false);
            if (!Pools.TryGetValue(poolKey, out Stack<ProjectileController> pool))
            {
                pool = new Stack<ProjectileController>();
                Pools[poolKey] = pool;
            }
            pool.Push(this);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Pools.Clear();
            SplashBuffer.Clear();
            colorBlock = null;
        }
    }
}
