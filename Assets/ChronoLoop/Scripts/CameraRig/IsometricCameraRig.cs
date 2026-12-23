using UnityEngine;
using UnityEngine.InputSystem;

namespace ChronoLoop
{
    /// <summary>
    /// Orthographic isometric camera. Pitch and yaw give a true isometric projection by default
    /// (35.264 degrees / 45 degrees); the view is framed from the projected board bounds, so any board
    /// size fits at any aspect ratio. Mouse wheel zooms, right-drag pans, Home resets.
    /// Depth ordering of the 3D models is handled by the depth buffer; only transparent or sprite
    /// elements added later need explicit sorting.
    /// </summary>
    public sealed class IsometricCameraRig : MonoBehaviour
    {
        private const float CameraDistance = 60f;
        private const float WheelStep = 0.0012f;

        [SerializeField] private Camera targetCamera;
        [SerializeField] private GridSystem grid;
        [Tooltip("35.264 is true isometric; 30 gives the classic 2:1 game look.")]
        [SerializeField, Range(20f, 60f)] private float pitch = 35.264f;
        [SerializeField, Range(0f, 360f)] private float yaw = 45f;
        [SerializeField, Min(0f)] private float padding = 0.75f;
        [Tooltip("Height of the tallest object above the ground, used so towers are not cropped.")]
        [SerializeField, Min(0f)] private float objectHeight = 3f;
        [SerializeField, Range(0.3f, 1f)] private float minZoom = 0.45f;

        private float fitSize = 5f;
        private float zoom = 1f;
        private Vector3 panOffset;
        private Vector3 baseFocus;
        private int lastScreenWidth, lastScreenHeight;
        private float maxPan = 4f;

        public void Initialize(Camera cameraToDrive, GridSystem targetGrid)
        {
            targetCamera = cameraToDrive;
            grid = targetGrid;
        }

        private void Start()
        {
            if (targetCamera == null) targetCamera = GetComponent<Camera>();
            if (grid == null) grid = FindFirstObjectByType<GridSystem>();
            Frame();
        }

        /// <summary>Recomputes the framing from the board bounds and resets zoom and pan.</summary>
        public void Frame()
        {
            if (targetCamera == null || grid == null) return;

            targetCamera.orthographic = true;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            targetCamera.transform.rotation = rotation;
            Vector3 right = rotation * Vector3.right;
            Vector3 up = rotation * Vector3.up;

            float cs = grid.CellSize;
            Vector3 first = grid.CellToWorld(Vector2Int.zero);
            Vector3 last = grid.CellToWorld(new Vector2Int(grid.Width - 1, grid.Height - 1));
            float minX = Mathf.Min(first.x, last.x) - cs * 0.5f, maxX = Mathf.Max(first.x, last.x) + cs * 0.5f;
            float minZ = Mathf.Min(first.z, last.z) - cs * 0.5f, maxZ = Mathf.Max(first.z, last.z) + cs * 0.5f;
            float groundY = Mathf.Min(first.y, last.y);

            float minScreenX = float.MaxValue, maxScreenX = float.MinValue;
            float minScreenY = float.MaxValue, maxScreenY = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? minX : maxX,
                                         groundY + ((i & 2) == 0 ? 0f : objectHeight),
                                         (i & 4) == 0 ? minZ : maxZ);
                float sx = Vector3.Dot(corner, right), sy = Vector3.Dot(corner, up);
                minScreenX = Mathf.Min(minScreenX, sx); maxScreenX = Mathf.Max(maxScreenX, sx);
                minScreenY = Mathf.Min(minScreenY, sy); maxScreenY = Mathf.Max(maxScreenY, sy);
            }

            float halfWidth = (maxScreenX - minScreenX) * 0.5f + padding;
            float halfHeight = (maxScreenY - minScreenY) * 0.5f + padding;
            float aspect = Mathf.Max(0.1f, targetCamera.aspect);
            fitSize = Mathf.Max(halfHeight, halfWidth / aspect);
            maxPan = Mathf.Max(grid.Width, grid.Height) * cs * 0.4f;

            baseFocus = right * ((minScreenX + maxScreenX) * 0.5f) + up * ((minScreenY + maxScreenY) * 0.5f);
            zoom = 1f;
            panOffset = Vector3.zero;
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            Apply();
        }

        private void Update()
        {
            if (targetCamera == null || grid == null) return;
            if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight) Frame();

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (!Mathf.Approximately(scroll, 0f))
                    zoom = Mathf.Clamp(zoom * (1f - scroll * WheelStep), minZoom, 1f);

                if (mouse.rightButton.isPressed)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    float unitsPerPixel = 2f * fitSize * zoom / Mathf.Max(1, Screen.height);
                    Transform t = targetCamera.transform;
                    panOffset -= (t.right * delta.x + t.up * delta.y) * unitsPerPixel;
                    panOffset = Vector3.ClampMagnitude(panOffset, maxPan);
                }
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.homeKey.wasPressedThisFrame) Frame();
            Apply();
        }

        private void Apply()
        {
            targetCamera.orthographicSize = fitSize * zoom;
            Transform t = targetCamera.transform;
            t.position = baseFocus + panOffset - t.forward * CameraDistance;
            targetCamera.nearClipPlane = 0.1f;
            targetCamera.farClipPlane = CameraDistance * 2f + 20f;
        }
    }
}
