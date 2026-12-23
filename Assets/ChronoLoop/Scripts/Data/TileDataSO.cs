using UnityEngine;

namespace ChronoLoop.Data
{
    /// <summary>A terrain / effect card. Gameplay effects come from the card type plus the parameters below.</summary>
    [CreateAssetMenu(menuName = "Chrono Loop/Tile Data", fileName = "TileData")]
    public sealed class TileDataSO : ScriptableObject
    {
        public string id;
        public string displayName;
        public TileType type;
        [Min(0)] public int manaCost;
        public GameObject visualPrefab;
        [Tooltip("Shown on the card. Describes the synergy or effect in player terms.")]
        [TextArea] public string synergyRules;

        [Header("Effect parameters (Anomaly / Structure)")]
        [Tooltip("Anomaly: cells around the card in which the effect works.")]
        [Min(0)] public int effectRadius = 2;
        [Tooltip("Anomaly: fraction of enemy speed removed. Structure: bonus value (e.g. mana per second).")]
        [Min(0f)] public float effectMagnitude = 0.35f;

        [Header("Progression")]
        [Tooltip("The card only enters the deck once the Cartographer's Hall has reached this level.")]
        [Min(1)] public int requiredCartographerLevel = 1;

        [Header("Cost of changing time")]
        [Tooltip("Entropy added to the loop when this card is played.")]
        [Min(0)] public int entropyCost;
    }
}
