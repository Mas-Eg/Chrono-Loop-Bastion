namespace ChronoLoop
{
    public enum TileKind
    {
        Grass,
        Road,
        Forest,
        Rock,
        Mountain,
        Crystal,
        Swamp,
        Tower,
        Citadel,
        Spawn,
        Ruins,
        Anomaly,
        Structure
    }

    public enum BuildMode
    {
        Road,
        Forest,
        Rock,
        Tower,
        Erase,
        /// <summary>Default: clicks play the selected hand card.</summary>
        Cards
    }

    /// <summary>Whether the current build selection can be applied to a hovered cell.</summary>
    public enum PlacementState
    {
        None,
        Valid,
        Invalid
    }
}
