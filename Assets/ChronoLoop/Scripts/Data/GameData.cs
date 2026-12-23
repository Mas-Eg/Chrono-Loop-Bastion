namespace ChronoLoop.Data
{
    // Shared enums only. Unity-serializable ScriptableObject types live in
    // individual files with matching names.
    public enum TileType { Road, Forest, Mountain, Swamp, Crystal, Ruins, Anomaly, Structure }
    public enum AttackType { Physical, Magic, Siege, Barracks }
    public enum MovementType { Ground, Air }

    /// <summary>Control / damage-over-time effects a tower attack can apply to an enemy.</summary>
    public enum StatusEffectType { None, Slow, Stun, Burn, Haste }

    /// <summary>The five stages of temporal instability, driven by the entropy value of a loop.</summary>
    public enum EntropyState
    {
        Stability,
        MinorAnomalies,
        CellMutation,
        SevereDistortions,
        CycleEnding
    }

    /// <summary>How a tower chooses among the enemies in range.</summary>
    public enum TargetPriority
    {
        /// <summary>Furthest along the route (closest to the Citadel).</summary>
        First,
        /// <summary>Closest to the tower.</summary>
        Closest,
        /// <summary>Highest current hit points.</summary>
        Strongest
    }
}
