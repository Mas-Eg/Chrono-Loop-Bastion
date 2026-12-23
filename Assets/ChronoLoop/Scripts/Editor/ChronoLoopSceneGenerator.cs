#if UNITY_EDITOR
using UnityEditor;

namespace ChronoLoop.Editor
{
    /// <summary>
    /// Preserves the old menu entry but delegates to the complete MVP builder.
    /// It does not bake the entire model grid into the scene asset.
    /// </summary>
    public static class ChronoLoopSceneGenerator
    {
        [MenuItem("Chrono-Loop/Generate Grid-Road-Synergy Scene")]
        public static void Generate()
        {
            MVPProjectSetup.Build();
        }
    }
}
#endif
