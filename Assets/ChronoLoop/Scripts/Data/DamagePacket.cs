using UnityEngine;

namespace ChronoLoop.Data
{
    /// <summary>
    /// Immutable description of one attack: damage, how armor treats it, splash and the
    /// status effect it carries. Produced by towers, consumed by enemies.
    /// </summary>
    public readonly struct DamagePacket
    {
        /// <summary>Armor can never reduce a hit below this fraction of its raw damage.</summary>
        public const float MinDamageFraction = 0.2f;

        public readonly float amount;
        public readonly bool magic;
        /// <summary>0..1: fraction of the target's armor that is ignored.</summary>
        public readonly float armorPenetration;
        public readonly float splashRadius;
        public readonly StatusEffectType status;
        public readonly float statusMagnitude;
        public readonly float statusDuration;

        public DamagePacket(float amount, bool magic, float armorPenetration = 0f, float splashRadius = 0f,
            StatusEffectType status = StatusEffectType.None, float statusMagnitude = 0f, float statusDuration = 0f)
        {
            this.amount = amount;
            this.magic = magic;
            this.armorPenetration = armorPenetration;
            this.splashRadius = splashRadius;
            this.status = status;
            this.statusMagnitude = statusMagnitude;
            this.statusDuration = statusDuration;
        }

        /// <summary>
        /// Flat armor with a floor: armor subtracts from damage, penetration shrinks the armor,
        /// and a hit always deals at least <see cref="MinDamageFraction"/> of its raw damage.
        /// </summary>
        public static float ApplyArmor(float rawDamage, float armor, float armorPenetration)
        {
            if (rawDamage <= 0f) return 0f;
            float effectiveArmor = Mathf.Max(0f, armor) * (1f - Mathf.Clamp01(armorPenetration));
            return Mathf.Max(rawDamage * MinDamageFraction, rawDamage - effectiveArmor);
        }
    }
}
