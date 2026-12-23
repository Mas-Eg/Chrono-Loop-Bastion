using System;
using UnityEngine;

namespace ChronoLoop
{
    /// <summary>Per-object look applied when a model is placed on a cell. Alpha 0 on tint keeps the model's own colour.</summary>
    public struct CellStyle
    {
        public Color tint;
        public float scale;
        public float yaw;

        public static CellStyle Default => new CellStyle { tint = Color.clear, scale = 1f, yaw = 0f };
    }

    /// <summary>Directions a road piece connects to. Grid +x is world +X and grid +y is world +Z.</summary>
    [Flags]
    public enum RoadConnections
    {
        None = 0,
        PlusX = 1,
        MinusX = 2,
        PlusZ = 4,
        MinusZ = 8
    }
}
