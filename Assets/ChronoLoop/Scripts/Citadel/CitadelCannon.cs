using UnityEngine;
using ChronoLoop.Data;
using ChronoLoop.Gameplay;

namespace ChronoLoop
{
    /// <summary>
    /// The Central Tower's own weapon: a last line of defence that shoots enemies close to the Citadel.
    /// It exists from Central Tower level 2 and grows with it.
    /// </summary>
    public sealed class CitadelCannon : MonoBehaviour
    {
        private const float MuzzleHeight = 2.2f;
        private const float ProjectileSpeed = 12f;
        private const float ScanInterval = 0.1f;
        private static readonly Color ShotColor = new Color(1f, 0.85f, 0.35f);

        [SerializeField] private GridSystem grid;
        [SerializeField] private TimeLoopManager timeLoop;
        [SerializeField, Min(0.5f)] private float range = 2.6f;
        [SerializeField, Min(0.1f)] private float shotsPerSecond = 0.9f;

        private float cooldown;
        private float scanTimer;

        public float Damage => CitadelBonuses.Get(CitadelEffectType.CitadelCannonDamage);
        public float Range => range;
        public bool Active => Damage > 0f;

        private void Awake()
        {
            if (grid == null) grid = FindFirstObjectByType<GridSystem>();
            if (timeLoop == null) timeLoop = FindFirstObjectByType<TimeLoopManager>();
        }

        private void Update()
        {
            if (!Active || grid == null || (timeLoop != null && timeLoop.Phase != LoopPhase.Active)) return;

            if (cooldown > 0f)
            {
                cooldown -= Time.deltaTime;
                return;
            }
            scanTimer -= Time.deltaTime;
            if (scanTimer > 0f) return;
            scanTimer = ScanInterval;

            Vector3 origin = grid.CellToWorld(grid.CitadelCell);
            EnemyController target = EnemyRegistry.FindTarget(origin, range, TargetPriority.Closest, true);
            if (target == null) return;

            ProjectileController.Fire(null, origin + Vector3.up * MuzzleHeight, target,
                new DamagePacket(Damage, false), ProjectileSpeed, ShotColor);
            cooldown = 1f / shotsPerSecond;
        }
    }
}
