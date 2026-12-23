using UnityEngine;
using ChronoLoop.Data;
using ChronoLoop.World;

namespace ChronoLoop
{
    /// <summary>
    /// One board cell. A ground tile is always present; trees, rocks and towers stand on top of it
    /// instead of replacing it. Roads are built from procedural pieces that follow the route, so
    /// straights, turns and ends all connect without needing a model per shape.
    /// </summary>
    public sealed class GridCell : MonoBehaviour
    {
        private const float MinColliderHeight = 0.3f;
        private const float MaxColliderHeight = 3f;
        private const float ColliderFootprint = 0.96f;
        private const float RoadWidth = 0.42f;
        private const float RoadEdgeExtra = 0.10f;
        private const float RoadEdgeThickness = 0.020f;
        private const float RoadTopThickness = 0.035f;
        private static readonly Color RoadEdgeColor = new Color(0.27f, 0.24f, 0.21f);
        private static MaterialPropertyBlock tintBlock;

        private GameObject ground;
        private GameObject overlay;
        private GameObject roadRoot;
        private BoxCollider pickCollider;
        private Color groundTint = Color.clear;
        private Color biomeColor = Color.clear;
        private RoadConnections roadConnections;

        public Vector2Int Coordinates { get; private set; }
        public TileKind Kind { get; private set; }
        public bool IsOccupied => Kind != TileKind.Grass;
        public GridSystem Grid { get; private set; }
        public BiomeType Biome { get; private set; }
        /// <summary>The card that created this cell's content, if any. Effects read their parameters from it.</summary>
        public TileDataSO Source { get; private set; }

        public void SetSource(TileDataSO card) => Source = card;

        /// <summary>The object occupying the cell: the standing object if any, otherwise the ground tile.</summary>
        public GameObject Content => overlay != null ? overlay : ground;

        private float CellSize => Grid != null ? Grid.CellSize : 1f;
        private float SurfaceHeight => ModelFit.SurfaceHeight(CellSize);

        public static bool IsGroundKind(TileKind kind) => kind == TileKind.Swamp;

        public void Initialize(GridSystem grid, Vector2Int coordinates, GameObject groundModel, TileKind kind)
        {
            Grid = grid;
            Coordinates = coordinates;
            Kind = kind;
            SetGround(groundModel, kind.ToString());

            pickCollider = GetComponent<BoxCollider>();
            if (pickCollider == null) pickCollider = gameObject.AddComponent<BoxCollider>();
            RefreshCollider();
        }

        public void SetBiome(BiomeType biome, Color groundColor)
        {
            Biome = biome;
            biomeColor = groundColor;
            groundTint = groundColor;
            ApplyTint(ground, groundTint);
        }

        public bool TrySet(TileKind kind, GameObject visual) => TrySet(kind, visual, CellStyle.Default);

        public bool TrySet(TileKind kind, GameObject visual, CellStyle style)
        {
            if (kind == TileKind.Grass || kind == TileKind.Spawn || kind == TileKind.Citadel) return false;
            if (Kind != TileKind.Grass) return false;

            ClearOverlay();
            if (kind == TileKind.Road)
            {
                // The road is drawn by SetRoadConnections once the route knows its neighbours.
            }
            else if (IsGroundKind(kind))
            {
                if (style.tint.a > 0f) groundTint = style.tint;
                SetGround(visual, kind.ToString());
            }
            else
            {
                overlay = Spawn(visual, kind.ToString(), SurfaceHeight, style);
            }

            Kind = kind;
            if (kind == TileKind.Road && roadConnections == RoadConnections.None)
                SetRoadConnections(RoadConnections.PlusX | RoadConnections.MinusX);
            RefreshCollider();
            return true;
        }

        public void SetKind(TileKind kind) => Kind = kind;

        public void SetGroundVisual(GameObject groundModel)
        {
            ClearOverlay();
            SetGround(groundModel, groundModel != null ? groundModel.name : "Grass");
            RefreshCollider();
        }

        public void ClearToGrass(GameObject grassVisual)
        {
            if (Kind == TileKind.Citadel || Kind == TileKind.Spawn) return;
            ClearOverlay();
            groundTint = biomeColor;
            SetGround(grassVisual, "Grass");
            SetRoadConnections(RoadConnections.None);
            Source = null;
            Kind = TileKind.Grass;
            RefreshCollider();
        }

        /// <summary>Rebuilds the road pieces for the given neighbour directions; None removes them.</summary>
        public void SetRoadConnections(RoadConnections connections)
        {
            if (connections == roadConnections && (roadRoot != null || connections == RoadConnections.None)) return;
            roadConnections = connections;

            if (roadRoot != null)
            {
                Destroy(roadRoot);
                roadRoot = null;
            }
            if (connections == RoadConnections.None) return;

            roadRoot = new GameObject("RoadPieces");
            roadRoot.transform.SetParent(transform, false);
            roadRoot.transform.localPosition = new Vector3(0f, SurfaceHeight + 0.002f, 0f);

            BuildRoadLayer(connections, RoadWidth + RoadEdgeExtra, RoadEdgeThickness, true);
            BuildRoadLayer(connections, RoadWidth, RoadTopThickness, false);
        }

        private void BuildRoadLayer(RoadConnections connections, float widthUnits, float thicknessUnits, bool isEdge)
        {
            float cs = CellSize;
            float width = widthUnits * cs;
            float thickness = thicknessUnits * cs;
            float half = cs * 0.5f;
            float armLength = half - width * 0.5f;
            float armCenter = width * 0.5f + armLength * 0.5f;

            AddRoadPiece(Vector3.zero, new Vector3(width, thickness, width), thickness, isEdge);
            if ((connections & RoadConnections.PlusX) != 0)
                AddRoadPiece(new Vector3(armCenter, 0f, 0f), new Vector3(armLength, thickness, width), thickness, isEdge);
            if ((connections & RoadConnections.MinusX) != 0)
                AddRoadPiece(new Vector3(-armCenter, 0f, 0f), new Vector3(armLength, thickness, width), thickness, isEdge);
            if ((connections & RoadConnections.PlusZ) != 0)
                AddRoadPiece(new Vector3(0f, 0f, armCenter), new Vector3(width, thickness, armLength), thickness, isEdge);
            if ((connections & RoadConnections.MinusZ) != 0)
                AddRoadPiece(new Vector3(0f, 0f, -armCenter), new Vector3(width, thickness, armLength), thickness, isEdge);
        }

        private void AddRoadPiece(Vector3 center, Vector3 size, float thickness, bool isEdge)
        {
            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = isEdge ? "RoadEdge" : "RoadTop";
            Collider collider = piece.GetComponent<Collider>();
            if (collider != null) Destroy(collider);

            piece.transform.SetParent(roadRoot.transform, false);
            piece.transform.localPosition = new Vector3(center.x, thickness * 0.5f, center.z);
            piece.transform.localScale = size;

            ModelMaterialBinder.ApplyForced(piece, "Road");
            if (isEdge) ApplyTint(piece, RoadEdgeColor);
        }

        private void SetGround(GameObject model, string role)
        {
            if (ground != null) Destroy(ground);
            ground = Spawn(model, role, 0f, CellStyle.Default);
            ApplyTint(ground, groundTint);
        }

        private void ClearOverlay()
        {
            if (overlay == null) return;
            Destroy(overlay);
            overlay = null;
        }

        private GameObject Spawn(GameObject model, string role, float height, CellStyle style)
        {
            if (model == null) return null;
            GameObject instance = Instantiate(model, transform);
            ModelFit.Apply(instance.transform, CellSize);
            instance.transform.localRotation = Quaternion.Euler(0f, style.yaw, 0f) * ModelFit.Correction;
            instance.transform.localScale *= style.scale > 0f ? style.scale : 1f;
            instance.transform.localPosition = new Vector3(0f, height, 0f);
            ModelMaterialBinder.Apply(instance, role);
            ApplyTint(instance, style.tint);
            return instance;
        }

        private static void ApplyTint(GameObject target, Color color)
        {
            if (target == null || color.a <= 0f) return;
            if (tintBlock == null) tintBlock = new MaterialPropertyBlock();
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                renderers[i].GetPropertyBlock(tintBlock);
                tintBlock.SetColor("_BaseColor", color);
                tintBlock.SetColor("_Color", color);
                renderers[i].SetPropertyBlock(tintBlock);
            }
        }

        /// <summary>Sizes the pick collider to the visible object so tall towers are clickable.</summary>
        private void RefreshCollider()
        {
            if (pickCollider == null) return;

            float height = SurfaceHeight;
            if (overlay != null)
            {
                Renderer[] renderers = overlay.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                    height = Mathf.Max(height, renderers[i].bounds.max.y - transform.position.y);
            }

            height = Mathf.Clamp(height + 0.05f, MinColliderHeight, MaxColliderHeight);
            float footprint = CellSize * ColliderFootprint;
            pickCollider.size = new Vector3(footprint, height, footprint);
            pickCollider.center = new Vector3(0f, height * 0.5f, 0f);
        }
    }
}
