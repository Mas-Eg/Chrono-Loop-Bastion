using UnityEngine;
using ChronoLoop.Data;

namespace ChronoLoop.Gameplay
{
    /// <summary>
    /// Active control effects on one enemy. Plain C# so it has no scene dependencies.
    /// Slow keeps the strongest magnitude, stun and burn keep the longest duration.
    /// </summary>
    public sealed class StatusEffectSet
    {
        private const float MaxSlow = 0.9f;
        private float slowMagnitude, slowTime, stunTime, burnDps, burnTime, hasteMagnitude, hasteTime;

        public bool IsStunned => stunTime > 0f;
        public bool IsSlowed => slowTime > 0f && slowMagnitude > 0f;
        public bool IsBurning => burnTime > 0f && burnDps > 0f;
        public bool IsHasted => hasteTime > 0f && hasteMagnitude > 0f;

        /// <summary>Movement speed factor: 0 while stunned, otherwise (1 - slow) x (1 + haste).</summary>
        public float SpeedMultiplier
        {
            get
            {
                if (IsStunned) return 0f;
                float slow = IsSlowed ? 1f - slowMagnitude : 1f;
                float haste = IsHasted ? 1f + hasteMagnitude : 1f;
                return slow * haste;
            }
        }

        /// <param name="resistance">0..1 control resistance of the target; 1 blocks the effect.</param>
        public void Apply(StatusEffectType type, float magnitude, float duration, float resistance)
        {
            if (type == StatusEffectType.None || duration <= 0f) return;
            resistance = Mathf.Clamp01(resistance);
            if (resistance >= 1f) return;
            float scaledDuration = duration * (1f - resistance);

            switch (type)
            {
                case StatusEffectType.Slow:
                    float slow = Mathf.Clamp(magnitude * (1f - resistance), 0f, MaxSlow);
                    if (slow <= 0f) return;
                    slowMagnitude = Mathf.Max(slowMagnitude, slow);
                    slowTime = Mathf.Max(slowTime, scaledDuration);
                    break;
                case StatusEffectType.Stun:
                    stunTime = Mathf.Max(stunTime, scaledDuration);
                    break;
                case StatusEffectType.Haste:
                    // Haste is a boon, so control resistance does not reduce it.
                    if (magnitude <= 0f) return;
                    hasteMagnitude = Mathf.Max(hasteMagnitude, magnitude);
                    hasteTime = Mathf.Max(hasteTime, duration);
                    break;
                case StatusEffectType.Burn:
                    if (magnitude <= 0f) return;
                    burnDps = Mathf.Max(burnDps, magnitude);
                    burnTime = Mathf.Max(burnTime, scaledDuration);
                    break;
            }
        }

        /// <summary>Advances timers and returns the burn damage dealt during this step.</summary>
        public float Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return 0f;
            float burnDamage = 0f;

            if (burnTime > 0f)
            {
                burnDamage = burnDps * Mathf.Min(deltaTime, burnTime);
                burnTime -= deltaTime;
                if (burnTime <= 0f) { burnTime = 0f; burnDps = 0f; }
            }
            if (hasteTime > 0f)
            {
                hasteTime -= deltaTime;
                if (hasteTime <= 0f) { hasteTime = 0f; hasteMagnitude = 0f; }
            }
            if (slowTime > 0f)
            {
                slowTime -= deltaTime;
                if (slowTime <= 0f) { slowTime = 0f; slowMagnitude = 0f; }
            }
            if (stunTime > 0f)
            {
                stunTime -= deltaTime;
                if (stunTime < 0f) stunTime = 0f;
            }
            return burnDamage;
        }

        public void Clear()
        {
            slowMagnitude = slowTime = stunTime = burnDps = burnTime = hasteMagnitude = hasteTime = 0f;
        }
    }
}
