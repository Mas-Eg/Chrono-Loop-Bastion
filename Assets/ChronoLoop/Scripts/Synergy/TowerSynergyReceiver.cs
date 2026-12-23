using System.Collections.Generic;
using UnityEngine;

namespace ChronoLoop
{
    public enum SynergyType
    {
        AncientGrove,
        CrystalResonance,
        PlagueMarsh,
        ForgottenRuins,
        MountainFortress,
        Convergence
    }

    /// <summary>
    /// Holds the synergy multipliers of one tower. Base stats come from TowerDataSO; the synergy
    /// system writes the (already capped) bonuses here.
    /// </summary>
    public sealed class TowerSynergyReceiver : MonoBehaviour
    {
        private readonly List<SynergyType> active = new List<SynergyType>(4);

        public float RangeMultiplier { get; private set; } = 1f;
        public float DamageMultiplier { get; private set; } = 1f;
        public float AttackSpeedMultiplier { get; private set; } = 1f;
        public IReadOnlyList<SynergyType> ActiveSynergies => active;
        public bool HasAncientGroveBonus => active.Contains(SynergyType.AncientGrove);

        public void Apply(float rangeBonus, float damageBonus, float rateBonus, IEnumerable<SynergyType> synergies)
        {
            RangeMultiplier = 1f + Mathf.Max(0f, rangeBonus);
            DamageMultiplier = 1f + Mathf.Max(0f, damageBonus);
            AttackSpeedMultiplier = 1f + Mathf.Max(0f, rateBonus);
            active.Clear();
            if (synergies != null) active.AddRange(synergies);
        }

        public void Clear() => Apply(0f, 0f, 0f, null);
    }
}
