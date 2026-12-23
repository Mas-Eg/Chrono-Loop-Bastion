using System;
using System.Collections.Generic;
using UnityEngine;
using ChronoLoop.Data;

namespace ChronoLoop
{
    public sealed class RoadBuilder : MonoBehaviour
    {
        [SerializeField] private GridSystem grid;
        [Tooltip("Share of the generated route that is laid at the start. 1 = the whole route; less leaves the rest to Road cards.")]
        [SerializeField, Range(0f, 1f)] private float prebuiltFraction = 1f;
        private int protectedCount = 1;

        private readonly List<Vector2Int> path = new List<Vector2Int>();

        public IReadOnlyList<Vector2Int> Path => path;
        public Vector2Int CurrentEndpoint =>
            path.Count > 0 ? path[path.Count - 1] : (grid != null ? grid.SpawnCell : default);
        public bool IsComplete { get; private set; }
        public float PrebuiltFraction => prebuiltFraction;
        /// <summary>Pre-laid share of the route including the Cartographer's Hall bonus (never the whole route unless configured so).</summary>
        public float EffectivePrebuiltFraction => prebuiltFraction >= 0.999f
            ? 1f
            : Mathf.Min(0.95f, prebuiltFraction + CitadelBonuses.Get(CitadelEffectType.RoutePrebuiltPercent) / 100f);
        /// <summary>Route cells (including the spawn) that came from generation and cannot be taken back.</summary>
        public int ProtectedCount => protectedCount;
        public bool CanUndo => path.Count > protectedCount;

        public void ConfigureRoute(float fraction) => prebuiltFraction = Mathf.Clamp01(fraction);

        public event Action<IReadOnlyList<Vector2Int>> PathChanged;
        public event Action PathCompleted;
        /// <summary>Raised after a generated route has been laid out in one go (no entropy cost).</summary>
        public event Action<IReadOnlyList<Vector2Int>> RouteGenerated;

        private void Awake()
        {
            if (grid == null) grid = FindFirstObjectByType<GridSystem>();
            path.Clear();
            if (grid != null) path.Add(grid.SpawnCell);
        }

        private void Start()
        {
            if (grid == null)
                grid = FindFirstObjectByType<GridSystem>();

            if (grid == null)
            {
                Debug.LogError("RoadBuilder: GridSystem was not found; default route was not generated.", this);
                return;
            }

            if (path.Count <= 1)
                BuildGeneratedRoute();
        }

        /// <summary>Lays the route chosen by world generation, without charging entropy for it.</summary>
        public void BuildGeneratedRoute()
        {
            if (grid == null || grid.Layout == null)
            {
                Debug.LogError("RoadBuilder: no generated world layout is available to build a route from.", this);
                return;
            }

            ResetPathSilently();
            IReadOnlyList<Vector2Int> route = grid.Layout.route;
            // The Citadel is the last route cell; a partial route stops well before it.
            float fraction = EffectivePrebuiltFraction;
            int lastIndex = fraction >= 0.999f
                ? route.Count - 1
                : Mathf.Clamp(Mathf.RoundToInt((route.Count - 1) * fraction), 0, route.Count - 2);
            for (int i = 1; i <= lastIndex; i++)
            {
                if (!ExtendPath(route[i], null, false))
                {
                    Debug.LogError("RoadBuilder: failed to lay generated route at " + route[i] + ".", this);
                    break;
                }
            }

            protectedCount = path.Count;
            RefreshVisuals();
            RouteGenerated?.Invoke(path.AsReadOnly());
        }

        /// <summary>Takes back the last road piece the player laid (generated pieces are protected).</summary>
        public bool TryUndo()
        {
            if (grid == null || !CanUndo) return false;

            Vector2Int last = path[path.Count - 1];
            path.RemoveAt(path.Count - 1);
            bool wasComplete = IsComplete;
            IsComplete = false;
            if (!wasComplete || last != grid.CitadelCell) grid.RemoveRoad(last);

            RefreshVisuals();
            PathChanged?.Invoke(path.AsReadOnly());
            return true;
        }

        /// <summary>
        /// Debug helper: completes the route with the shortest free path to the Citadel.
        /// Returns false when the Citadel can no longer be reached.
        /// </summary>
        public bool AutoComplete()
        {
            if (grid == null || IsComplete) return false;

            Vector2Int start = CurrentEndpoint;
            var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            cameFrom[start] = start;
            while (queue.Count > 0 && !cameFrom.ContainsKey(grid.CitadelCell))
            {
                Vector2Int current = queue.Dequeue();
                foreach (GridCell neighbor in grid.GetOrthogonalNeighbors(current))
                {
                    Vector2Int next = neighbor.Coordinates;
                    if (cameFrom.ContainsKey(next)) continue;
                    if (next != grid.CitadelCell && neighbor.Kind != TileKind.Grass) continue;
                    cameFrom[next] = current;
                    queue.Enqueue(next);
                }
            }
            if (!cameFrom.ContainsKey(grid.CitadelCell)) return false;

            var steps = new List<Vector2Int>();
            for (Vector2Int p = grid.CitadelCell; p != start; p = cameFrom[p]) steps.Add(p);
            steps.Reverse();
            foreach (Vector2Int step in steps)
                if (!TryExtend(step)) return false;
            return true;
        }

        /// <summary>Gives every route cell the road pieces that connect it to its predecessor and successor.</summary>
        public void RefreshVisuals()
        {
            if (grid == null) return;
            for (int i = 0; i < path.Count; i++)
            {
                if (path[i] == grid.CitadelCell) continue;
                GridCell cell = grid.GetCell(path[i]);
                if (cell == null) continue;

                RoadConnections connections = RoadConnections.None;
                if (i > 0) connections |= Direction(path[i], path[i - 1]);
                if (i < path.Count - 1) connections |= Direction(path[i], path[i + 1]);
                if (i == 0 && connections == RoadConnections.None) continue;
                cell.SetRoadConnections(connections);
            }
        }

        private static RoadConnections Direction(Vector2Int from, Vector2Int to)
        {
            if (to.x > from.x) return RoadConnections.PlusX;
            if (to.x < from.x) return RoadConnections.MinusX;
            return to.y > from.y ? RoadConnections.PlusZ : RoadConnections.MinusZ;
        }

        public void Initialize(GridSystem targetGrid)
        {
            grid = targetGrid;
            path.Clear();
            IsComplete = false;

            if (grid == null)
            {
                Debug.LogError("RoadBuilder: cannot initialize without a GridSystem.", this);
                return;
            }

            path.Add(grid.SpawnCell);
        }

        public void ResetPath()
        {
            ResetPathSilently();
            PathChanged?.Invoke(path.AsReadOnly());
        }

        private void ResetPathSilently()
        {
            path.Clear();
            IsComplete = false;
            protectedCount = 1;
            if (grid != null) path.Add(grid.SpawnCell);
        }

        // Optional visual keeps compatibility with callers that only provide a cell.
        public bool TryExtend(Vector2Int next, GameObject visualOverride = null)
        {
            if (!ExtendPath(next, visualOverride, true)) return false;
            RefreshVisuals();
            return true;
        }

        private bool ExtendPath(Vector2Int next, GameObject visualOverride, bool notify)
        {
            if (grid == null || path.Count == 0 || IsComplete || !grid.InBounds(next))
                return false;

            Vector2Int endpoint = CurrentEndpoint;
            if (Manhattan(endpoint, next) != 1 || path.Contains(next))
                return false;

            if (next == grid.CitadelCell)
            {
                path.Add(next);
                IsComplete = true;
                if (notify)
                {
                    PathChanged?.Invoke(path.AsReadOnly());
                    PathCompleted?.Invoke();
                }
                return true;
            }

            GridCell cell = grid.GetCell(next);
            if (cell == null || cell.Kind != TileKind.Grass ||
                !grid.TryPlace(next, TileKind.Road, visualOverride))
                return false;

            path.Add(next);
            if (notify) PathChanged?.Invoke(path.AsReadOnly());
            return true;
        }

        public List<Vector3> GetWorldPath()
        {
            var worldPath = new List<Vector3>(path.Count);
            if (grid == null)
                return worldPath;

            foreach (Vector2Int cell in path)
                worldPath.Add(grid.CellToWorld(cell));

            return worldPath;
        }

        public bool IsRoadCell(Vector2Int position) => path.Contains(position);

        public static int Manhattan(Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }

        public bool CanBuildRoadAt(Vector2Int position)
        {
            if (grid == null || path.Count == 0 || IsComplete || !grid.InBounds(position))
                return false;

            if (Manhattan(CurrentEndpoint, position) != 1 || path.Contains(position))
                return false;

            if (position == grid.CitadelCell)
                return true;

            GridCell cell = grid.GetCell(position);
            return cell != null && cell.Kind == TileKind.Grass;
        }
    }
}
