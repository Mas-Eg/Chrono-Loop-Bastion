using UnityEngine;

namespace ChronoLoop
{
    /// <summary>
    /// Fits the imported GLB models to the grid. The source models are authored Z-up at 2 x 2
    /// units per tile; Unity needs them Y-up and scaled to the cell size. The correct rotation is
    /// detected once from the grass tile (the only model whose thin axis must end up vertical)
    /// instead of being hard-coded, so it holds for whichever importer axis convention is active.
    /// </summary>
    public static class ModelFit
    {
        /// <summary>Footprint of one authored ground tile, in model units.</summary>
        public const float ModelUnitsPerCell = 2f;
        /// <summary>Authored thickness of a ground tile, in model units.</summary>
        public const float TileThickness = 0.175f;

        private static Quaternion correction = Quaternion.Euler(90f, 0f, 0f);
        private static bool calibrated;

        public static Quaternion Correction => correction;
        public static bool IsCalibrated => calibrated;

        public static float ScaleFor(float cellSize) => cellSize / ModelUnitsPerCell;
        public static float SurfaceHeight(float cellSize) => TileThickness * ScaleFor(cellSize);

        /// <summary>Orients and scales a model instance relative to its parent. Position is left to the caller.</summary>
        public static void Apply(Transform instance, float cellSize)
        {
            if (instance == null) return;
            instance.localRotation = correction;
            instance.localScale = Vector3.one * ScaleFor(cellSize);
        }

        /// <summary>Finds the rotation that lays the ground tile flat and standing on its pivot.</summary>
        public static void Calibrate(GameObject groundTile)
        {
            if (calibrated || groundTile == null) return;

            GameObject probe = Object.Instantiate(groundTile, new Vector3(0f, -1000f, 0f), Quaternion.identity);
            try
            {
                Renderer[] renderers = probe.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0)
                {
                    Debug.LogWarning("ModelFit: ground tile has no renderers; using default Z-up correction.");
                    return;
                }

                Quaternion[] candidates =
                {
                    Quaternion.identity,
                    Quaternion.Euler(90f, 0f, 0f),
                    Quaternion.Euler(-90f, 0f, 0f)
                };

                foreach (Quaternion candidate in candidates)
                {
                    probe.transform.rotation = candidate;
                    Bounds bounds = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);

                    Vector3 size = bounds.size;
                    bool flat = size.y < size.x * 0.5f && size.y < size.z * 0.5f;
                    bool standsOnPivot = bounds.min.y >= probe.transform.position.y - size.y * 0.25f;
                    if (!flat || !standsOnPivot) continue;

                    correction = candidate;
                    calibrated = true;
                    Debug.Log("ModelFit: model correction rotation = " + candidate.eulerAngles);
                    return;
                }

                Debug.LogWarning("ModelFit: no rotation lays the ground tile flat; using default Z-up correction.");
            }
            finally
            {
                Object.DestroyImmediate(probe);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            calibrated = false;
            correction = Quaternion.Euler(90f, 0f, 0f);
        }
    }
}
