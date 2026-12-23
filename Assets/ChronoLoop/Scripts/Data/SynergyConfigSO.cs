using UnityEngine;

namespace ChronoLoop.Data
{
    /// <summary>All tunable numbers of the biome synergies, so balance changes need no code edits.</summary>
    [CreateAssetMenu(menuName = "Chrono Loop/Synergy Config", fileName = "SynergyConfig")]
    public sealed class SynergyConfigSO : ScriptableObject
    {
        [Header("Ancient Grove: connected forests widen the range of nearby towers")]
        [Min(2)] public int groveClusterThreshold = 3;
        [Min(1)] public int groveRadius = 1;
        public float groveRangeBonus = 0.20f;
        public float groveRangePerExtraForest = 0.03f;
        public float groveRangeBonusMax = 0.35f;

        [Header("Crystal Resonance: linked crystals empower magic towers")]
        [Min(2)] public int crystalClusterThreshold = 2;
        [Min(1)] public int crystalRadius = 2;
        public float crystalDamageBonus = 0.20f;
        public float crystalDamagePerExtraCrystal = 0.05f;
        public float crystalDamageBonusMax = 0.40f;

        [Header("Plague Marsh: linked swamps poison and slow enemies passing beside them")]
        [Min(1)] public int marshClusterThreshold = 2;
        [Min(1)] public int marshRadius = 1;
        public float marshBurnPerSecond = 3f;
        public float marshSlow = 0.15f;

        [Header("Forgotten Ruins: towers near ruins attack faster")]
        [Min(1)] public int ruinsRadius = 2;
        public float ruinsRatePerRuin = 0.12f;
        [Min(1)] public int ruinsMaxCounted = 3;

        [Header("Mountain Fortress: towers beside mountains hit harder")]
        [Min(1)] public int mountainRadius = 1;
        public float mountainDamagePerMountain = 0.15f;
        [Min(1)] public int mountainMaxCounted = 2;

        [Header("Convergence: a tower fed by several different synergies")]
        [Min(2)] public int convergenceMinSynergies = 3;
        public float convergenceDamageBonus = 0.10f;

        [Header("Hard caps on total bonuses per tower")]
        public float maxRangeBonus = 0.45f;
        public float maxDamageBonus = 0.60f;
        public float maxRateBonus = 0.45f;

        [Header("Structures")]
        [Tooltip("Upper limit of mana per second added by all Mana Wells together.")]
        public float maxStructureManaPerSecond = 2f;
    }
}
