using UnityEngine;
using ChronoLoop.Data;

namespace ChronoLoop.Gameplay
{
    /// <summary>Finds targets through <see cref="EnemyRegistry"/> and fires projectiles built from <see cref="TowerDataSO"/>.</summary>
    public sealed class TowerController : MonoBehaviour
    {
        private const float ScanInterval = 0.1f;
        private const float MuzzleHeight = 1.8f;
        private const float ScalePerLevel = 0.08f;
        private static MaterialPropertyBlock tintBlock;

        [SerializeField] private TowerDataSO data;
        private TowerSynergyReceiver synergy;
        private float cooldown;
        private float scanTimer;
        private int level = 1;
        private Vector3 baseScale = Vector3.one;
        private bool baseScaleCaptured;

        public int Level => level;
        /// <summary>Loop number this tower was inherited from, or 0 for a tower built in this loop.</summary>
        public int HeirloomFromLoop { get; private set; }
        public bool IsHeirloom => HeirloomFromLoop > 0;

        /// <summary>Restores the level of a tower whose upgraded data was assigned directly (inheritance).</summary>
        public void RestoreLevel(int restoredLevel)
        {
            level = Mathf.Max(1, restoredLevel);
            ApplyVisuals();
        }

        public void MarkHeirloom(int fromLoop) => HeirloomFromLoop = Mathf.Max(1, fromLoop);
        public TowerDataSO Data => data;
        public bool CanUpgrade => data != null && data.nextTier != null;
        /// <summary>Upgrade price after the Arsenal discount.</summary>
        public int UpgradeCost => data != null ? Mathf.CeilToInt(data.upgradeCost * CitadelBonuses.UpgradeCostMultiplier) : 0;

        private TowerSynergyReceiver Receiver
        {
            get
            {
                if (synergy == null) synergy = GetComponent<TowerSynergyReceiver>();
                return synergy;
            }
        }

        public float DamageMultiplier => (Receiver != null ? Receiver.DamageMultiplier : 1f) * CitadelBonuses.TowerDamageMultiplier;
        public float AttackSpeedMultiplier => Receiver != null ? Receiver.AttackSpeedMultiplier : 1f;
        public float CurrentDamage => data != null ? data.damage * DamageMultiplier : 0f;
        public float CurrentAttacksPerSecond => data != null ? data.attacksPerSecond * AttackSpeedMultiplier : 0f;
        public System.Collections.Generic.IReadOnlyList<SynergyType> ActiveSynergies =>
            Receiver != null ? Receiver.ActiveSynergies : System.Array.Empty<SynergyType>();

        /// <summary>Range after synergy bonuses. The tower data is the single source of the base range.</summary>
        public float CurrentRange
        {
            get
            {
                if (data == null) return 0f;
                return data.range * (Receiver != null ? Receiver.RangeMultiplier : 1f);
            }
        }

        private void Update()
        {
            if (data == null || data.attackType == AttackType.Barracks) return;

            float deltaTime = Time.deltaTime;
            if (cooldown > 0f)
            {
                cooldown -= deltaTime;
                return;
            }

            scanTimer -= deltaTime;
            if (scanTimer > 0f) return;
            scanTimer = ScanInterval;

            EnemyController target = EnemyRegistry.FindTarget(
                transform.position, CurrentRange, data.targeting, data.canTargetAir);
            if (target == null) return;

            Vector3 muzzle = transform.position + Vector3.up * MuzzleHeight;
            ProjectileController.Fire(data.projectilePrefab, muzzle, target, data.CreatePacket(DamageMultiplier),
                data.projectileSpeed, data.projectileColor);
            cooldown = 1f / Mathf.Max(0.05f, CurrentAttacksPerSecond);
        }

        public bool Upgrade(ResourceManager resources)
        {
            if (!CanUpgrade || resources == null || resources.Wallet == null ||
                !resources.Wallet.SpendGold(UpgradeCost)) return false;

            data = data.nextTier;
            level++;
            ApplyVisuals();
            CombatEvents.RaiseTowerUpgraded(this);
            return true;
        }

        public void SetDefinition(TowerDataSO definition)
        {
            data = definition;
            ApplyVisuals();
        }

        private void ApplyVisuals()
        {
            if (!baseScaleCaptured)
            {
                baseScale = transform.localScale;
                baseScaleCaptured = true;
            }
            transform.localScale = baseScale * (1f + ScalePerLevel * (level - 1));

            if (data == null || data.tint.a <= 0f) return;
            if (tintBlock == null) tintBlock = new MaterialPropertyBlock();
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                renderers[i].GetPropertyBlock(tintBlock);
                tintBlock.SetColor("_BaseColor", data.tint);
                tintBlock.SetColor("_Color", data.tint);
                renderers[i].SetPropertyBlock(tintBlock);
            }
        }
    }
}
