using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ChronoLoop
{
    /// <summary>
    /// Mouse picking for the board using the Input System (the legacy OnMouseDown message does not
    /// fire when the project uses only the new Input System). Draws the hover highlight (green where the
    /// current selection can be applied, red where it cannot) and small markers on every valid target cell.
    /// </summary>
    public sealed class GridPointerInput : MonoBehaviour
    {
        private const float MaxPickDistance = 200f;
        private const float HighlightInset = 0.9f;
        private const float HighlightThickness = 0.03f;
        private const float TargetRefreshInterval = 0.2f;
        private static readonly Color ValidColor = new Color(0.25f, 0.85f, 0.35f);
        private static readonly Color InvalidColor = new Color(0.9f, 0.25f, 0.2f);
        private static readonly Color NeutralColor = new Color(0.85f, 0.85f, 0.9f);
        private static readonly Color TargetColor = new Color(0.55f, 1f, 0.55f);

        [SerializeField] private GridSystem grid;
        [SerializeField] private BuildController build;
        [SerializeField] private Camera pickCamera;

        private GameObject highlight;
        private Renderer highlightRenderer;
        private MaterialPropertyBlock colorBlock;
        private readonly List<GameObject> targetMarkers = new List<GameObject>();
        private float targetTimer;

        /// <summary>The cell under the mouse, or null (also null while the mouse is over an interface panel).</summary>
        public GridCell Hovered { get; private set; }

        public void Initialize(GridSystem targetGrid, BuildController targetBuild)
        {
            grid = targetGrid;
            build = targetBuild;
        }

        private void Awake()
        {
            if (grid == null) grid = FindFirstObjectByType<GridSystem>();
            if (build == null) build = FindFirstObjectByType<BuildController>();
        }

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || grid == null) return;
            if (pickCamera == null) pickCamera = Camera.main;
            if (pickCamera == null) return;

            Vector2 pointer = mouse.position.ReadValue();
            bool overUi = UiPointerBlocker.IsBlocked(pointer);
            Hovered = overUi ? null : Pick(pointer);
            UpdateHighlight(Hovered);

            targetTimer -= Time.unscaledDeltaTime;
            if (targetTimer <= 0f)
            {
                targetTimer = TargetRefreshInterval;
                RefreshTargetMarkers();
            }

            if (Hovered != null && mouse.leftButton.wasPressedThisFrame)
            {
                grid.HandleCellClicked(Hovered);
                targetTimer = 0f;
            }
        }

        private GridCell Pick(Vector2 screenPosition)
        {
            Ray ray = pickCamera.ScreenPointToRay(screenPosition);
            return Physics.Raycast(ray, out RaycastHit hit, MaxPickDistance)
                ? hit.collider.GetComponentInParent<GridCell>()
                : null;
        }

        private void UpdateHighlight(GridCell cell)
        {
            if (cell == null)
            {
                if (highlight != null) highlight.SetActive(false);
                return;
            }

            EnsureHighlight();
            highlight.SetActive(true);
            highlight.transform.position = cell.transform.position + Vector3.up * (grid.SurfaceHeight + HighlightThickness * 0.5f);

            PlacementState state = build != null ? build.Evaluate(cell) : PlacementState.None;
            Color color = state == PlacementState.Valid ? ValidColor
                : state == PlacementState.Invalid ? InvalidColor
                : NeutralColor;
            Tint(highlightRenderer, color);
        }

        private void EnsureHighlight()
        {
            if (highlight != null) return;

            highlight = GameObject.CreatePrimitive(PrimitiveType.Cube);
            highlight.name = "HoverHighlight";
            highlight.transform.SetParent(transform, false);
            float footprint = grid.CellSize * HighlightInset;
            highlight.transform.localScale = new Vector3(footprint, HighlightThickness, footprint);

            Collider collider = highlight.GetComponent<Collider>();
            if (collider != null) Destroy(collider);

            // The project's URP material, so the colour block behaves like it does on the models.
            ModelMaterialBinder.ApplyForced(highlight, "Grass");
            highlightRenderer = highlight.GetComponent<Renderer>();
            colorBlock = new MaterialPropertyBlock();
        }

        /// <summary>Small marks on every cell where the selected card or tool can be used.</summary>
        private void RefreshTargetMarkers()
        {
            int used = 0;
            if (build != null)
            {
                foreach (GridCell cell in grid.AllCells)
                {
                    if (!build.IsValidTarget(cell)) continue;
                    GameObject marker = GetMarker(used++);
                    marker.SetActive(true);
                    marker.transform.position = cell.transform.position + Vector3.up * (grid.SurfaceHeight + 0.018f);
                }
            }
            for (int i = used; i < targetMarkers.Count; i++)
                if (targetMarkers[i] != null) targetMarkers[i].SetActive(false);
        }

        private GameObject GetMarker(int index)
        {
            while (targetMarkers.Count <= index) targetMarkers.Add(null);
            if (targetMarkers[index] != null) return targetMarkers[index];

            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "ValidTargetMarker";
            Collider collider = marker.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            marker.transform.SetParent(transform, false);
            float size = grid.CellSize * 0.22f;
            marker.transform.localScale = new Vector3(size, 0.012f, size);
            ModelMaterialBinder.ApplyForced(marker, "Grass");
            Tint(marker.GetComponent<Renderer>(), TargetColor);
            targetMarkers[index] = marker;
            return marker;
        }

        private void Tint(Renderer renderer, Color color)
        {
            if (renderer == null) return;
            if (colorBlock == null) colorBlock = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(colorBlock);
            colorBlock.SetColor("_BaseColor", color);
            colorBlock.SetColor("_Color", color);
            renderer.SetPropertyBlock(colorBlock);
        }
    }
}
