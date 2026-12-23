using System.Collections.Generic;
using UnityEngine;
using ChronoLoop.Data;

namespace ChronoLoop
{
    /// <summary>
    /// Shows the Citadel's development on the board: the whole building grows through five stages, and every module
    /// stands next to it as a pylon whose height is its level. Rebuilt whenever a new world is generated or a module changes.
    /// </summary>
    public sealed class CitadelVisuals : MonoBehaviour
    {
        private const float GrowthPerStage = 0.07f;
        private const float PylonRing = 0.62f;
        private const float PylonBaseHeight = 0.25f;
        private const float PylonStep = 0.2f;
        private static readonly Color CrownColor = new Color(1f, 0.85f, 0.3f);
        private static MaterialPropertyBlock colorBlock;

        [SerializeField] private GridSystem grid;
        [SerializeField] private CitadelManager citadel;

        private readonly List<GameObject> created = new List<GameObject>();

        public int PylonCount => created.Count;

        private void Awake()
        {
            if (grid == null) grid = FindFirstObjectByType<GridSystem>();
            if (citadel == null) citadel = FindFirstObjectByType<CitadelManager>();
        }

        private void OnEnable()
        {
            if (grid != null) grid.WorldGenerated += Refresh;
            if (citadel != null) citadel.Changed += Refresh;
        }

        private void OnDisable()
        {
            if (grid != null) grid.WorldGenerated -= Refresh;
            if (citadel != null) citadel.Changed -= Refresh;
        }

        private void Start() => Refresh();

        public void Refresh()
        {
            if (grid == null || citadel == null) return;
            foreach (GameObject old in created)
                if (old != null) Destroy(old);
            created.Clear();

            GridCell cell = grid.GetCell(grid.CitadelCell);
            if (cell == null) return;

            int stage = citadel.Stage;
            Transform visual = cell.transform.Find("CitadelVisual");
            if (visual != null)
            {
                float growth = 1f + GrowthPerStage * (stage - 1);
                float baseScale = ModelFit.ScaleFor(grid.CellSize);
                visual.localScale = Vector3.one * baseScale * growth;
            }

            // One pylon per module around the base: height = level, colour = module.
            IReadOnlyList<CitadelBuildingDefinition> buildings = citadel.Buildings;
            int count = 0;
            foreach (CitadelBuildingDefinition definition in buildings) if (definition != null) count++;
            int index = 0;
            foreach (CitadelBuildingDefinition definition in buildings)
            {
                if (definition == null) continue;
                float angle = (index / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + Mathf.PI * 0.25f;
                var offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (PylonRing * grid.CellSize);
                int level = citadel.GetLevel(definition.buildingId);
                created.Add(CreatePylon(cell.transform, offset, level, definition.color));
                index++;
            }

            // A golden crown over the Citadel once it is fully developed.
            if (stage >= CitadelManager.StageCount)
                created.Add(CreateCrown(cell.transform));
        }

        private GameObject CreatePylon(Transform parent, Vector3 offset, int level, Color color)
        {
            GameObject pylon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pylon.name = "ModulePylon";
            Collider collider = pylon.GetComponent<Collider>();
            if (collider != null) Destroy(collider);

            float height = (PylonBaseHeight + PylonStep * (level - 1)) * grid.CellSize;
            float width = 0.16f * grid.CellSize;
            pylon.transform.SetParent(parent, false);
            // A unit cylinder is 2 high, so the scale is half the wanted height.
            pylon.transform.localScale = new Vector3(width, height * 0.5f, width);
            pylon.transform.localPosition = offset + new Vector3(0f, grid.SurfaceHeight + height * 0.5f, 0f);
            Tint(pylon, color);
            return pylon;
        }

        private GameObject CreateCrown(Transform parent)
        {
            GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.name = "CitadelCrown";
            Collider collider = crown.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            crown.transform.SetParent(parent, false);
            crown.transform.localScale = Vector3.one * 0.3f * grid.CellSize;
            crown.transform.localPosition = new Vector3(0f, grid.SurfaceHeight + 2.9f * grid.CellSize, 0f);
            Tint(crown, CrownColor);
            return crown;
        }

        private static void Tint(GameObject target, Color color)
        {
            ModelMaterialBinder.ApplyForced(target, "Grass");
            if (colorBlock == null) colorBlock = new MaterialPropertyBlock();
            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer == null) return;
            renderer.GetPropertyBlock(colorBlock);
            colorBlock.SetColor("_BaseColor", color);
            colorBlock.SetColor("_Color", color);
            renderer.SetPropertyBlock(colorBlock);
        }
    }
}
