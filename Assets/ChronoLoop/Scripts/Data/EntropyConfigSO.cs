using UnityEngine;
using UnityEngine.Serialization;

namespace ChronoLoop.Data
{
    /// <summary>Every tunable number of entropy: thresholds, sources, effects, carry-over and heirlooms.</summary>
    [CreateAssetMenu(menuName = "Chrono Loop/Entropy Config", fileName = "EntropyConfig")]
    public sealed class EntropyConfigSO : ScriptableObject
    {
        [Header("Where each state begins (entropy value). The loop collapses at 100.")]
        [Range(1, 99)] public int minorAnomaliesFrom = 25;
        [Range(1, 99)] public int cellMutationFrom = 50;
        [Range(1, 99)] public int severeDistortionsFrom = 70;
        [Range(1, 99)] public int cycleEndingFrom = 90;

        [Header("Entropy sources")]
        [Min(0)] public int roadPieceEntropy = 2;
        [Min(0)] public int waveStartEntropy = 3;
        [Min(0)] public int leakEntropy = 2;

        [Header("Relief")]
        [Min(0)] public int bossDefeatedRelief = 15;

        [Header("Carry-over between loops")]
        [Range(0f, 1f)] public float carryOverFraction = 0.25f;
        [Min(0)] public int maxCarryOver = 30;

        [Header("Temporal rifts: ground enemies passing near a rift speed up")]
        [Min(1f)] public float riftLifetime = 25f;
        [Min(0f)] public float riftHaste = 0.5f;
        [Min(0)] public int riftRadius = 1;
        [Tooltip("A rift opens on a free cell at most this many cells from the route.")]
        [Min(1)] public int riftMaxDistanceFromRoute = 2;
        [Min(0)] public int riftsPerWaveMinor = 1;
        [Min(0)] public int riftsPerWaveMutation = 1;
        [Min(0)] public int riftsPerWaveSevere = 2;
        [Min(0)] public int riftsPerWaveEnding = 3;

        [Header("Cell mutation: seconds between mutations while a wave is running")]
        [Min(1f)] public float mutationIntervalMutation = 25f;
        [Min(1f)] public float mutationIntervalSevere = 15f;
        [Min(1f)] public float mutationIntervalEnding = 8f;

        [Header("Echoes of the past: share of the previous wave that returns as ghosts")]
        [Range(0f, 1f)] public float echoFractionSevere = 0.4f;
        [Range(0f, 1f)] public float echoFractionEnding = 0.7f;
        [Range(0.1f, 1f)] public float echoHpMultiplier = 0.6f;

        [Header("Heirlooms: towers that survive into the next loop")]
        [Min(0)] public int inheritedTowerCount = 1;

        [Header("Loop rewards (chronoshards)")]
        [FormerlySerializedAs("collapseFragmentsPerWave")]
        [Tooltip("Fragments for every cleared wave, whatever way the loop ends.")]
        [Min(0f)] public float fragmentsPerClearedWave = 0.5f;
        [Min(0)] public int bossFragmentBonus = 2;
        [Tooltip("Extra fragments when the loop is survived to the last wave.")]
        [Min(0)] public int survivalFragmentBonus = 1;

        public EntropyState StateFor(int entropy)
        {
            if (entropy >= cycleEndingFrom) return EntropyState.CycleEnding;
            if (entropy >= severeDistortionsFrom) return EntropyState.SevereDistortions;
            if (entropy >= cellMutationFrom) return EntropyState.CellMutation;
            if (entropy >= minorAnomaliesFrom) return EntropyState.MinorAnomalies;
            return EntropyState.Stability;
        }

        public int RiftsPerWave(EntropyState state)
        {
            switch (state)
            {
                case EntropyState.MinorAnomalies: return riftsPerWaveMinor;
                case EntropyState.CellMutation: return riftsPerWaveMutation;
                case EntropyState.SevereDistortions: return riftsPerWaveSevere;
                case EntropyState.CycleEnding: return riftsPerWaveEnding;
                default: return 0;
            }
        }

        /// <summary>Seconds between mutations, or 0 when the state does not mutate cells.</summary>
        public float MutationInterval(EntropyState state)
        {
            switch (state)
            {
                case EntropyState.CellMutation: return mutationIntervalMutation;
                case EntropyState.SevereDistortions: return mutationIntervalSevere;
                case EntropyState.CycleEnding: return mutationIntervalEnding;
                default: return 0f;
            }
        }

        public float EchoFraction(EntropyState state)
        {
            switch (state)
            {
                case EntropyState.SevereDistortions: return echoFractionSevere;
                case EntropyState.CycleEnding: return echoFractionEnding;
                default: return 0f;
            }
        }

        public static string Label(EntropyState state)
        {
            switch (state)
            {
                case EntropyState.MinorAnomalies: return "Minor anomalies";
                case EntropyState.CellMutation: return "Cell mutation";
                case EntropyState.SevereDistortions: return "Severe distortions";
                case EntropyState.CycleEnding: return "Cycle ending";
                default: return "Stability";
            }
        }
    }
}
