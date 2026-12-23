// Stand-in for IMGUI: enough surface for GameHud/HudTheme to run without drawing anything.
using System;
using UnityEngine;

namespace UnityEngine
{
    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public float xMax => x + width;
        public float yMax => y + height;
        public bool Contains(Vector2 p) => p.x >= x && p.x < xMax && p.y >= y && p.y < yMax;
        public bool Overlaps(Rect o) => x < o.xMax && xMax > o.x && y < o.yMax && yMax > o.y;
    }
    public static class Screen { public static int width = 1920, height = 1080; }
    public enum FontStyle { Normal, Bold }
    public enum TextAnchor { UpperLeft, MiddleLeft, MiddleCenter }
    public enum EventType { MouseDown, Repaint, Layout }
    public class Event { public static Event current = new Event(); public EventType type = EventType.Repaint; public int button; public Vector2 mousePosition; public bool used; public void Use() { used = true; } }
    public class Texture2D { public static Texture2D whiteTexture = new Texture2D(); }
    public struct Matrix4x4 { public static Matrix4x4 Scale(Vector3 v) => default(Matrix4x4); }
    public class GUIStyleState { public Color textColor; }
    public class GUIStyle
    {
        public int fontSize; public FontStyle fontStyle; public bool wordWrap, richText; public TextAnchor alignment;
        public GUIStyleState normal = new GUIStyleState();
        public GUIStyle() { }
        public GUIStyle(GUIStyle o) { fontSize = o.fontSize; fontStyle = o.fontStyle; wordWrap = o.wordWrap; richText = o.richText; alignment = o.alignment; }
    }
    public class GUISkin { public GUIStyle label = new GUIStyle(), button = new GUIStyle(), box = new GUIStyle(); }
    public static class GUI
    {
        public static GUISkin skin = new GUISkin(); public static Matrix4x4 matrix; public static bool enabled = true;
        public static Color color = Color.white, contentColor = Color.white, backgroundColor = Color.white;
        /// <summary>Texts passed to Label, so tests can check what the HUD says.</summary>
        public static readonly System.Collections.Generic.List<string> Drawn = new System.Collections.Generic.List<string>();
        /// <summary>Set by a test to the label of the button it wants to "click".</summary>
        public static string ClickLabel;
        public static void Label(Rect r, string text, GUIStyle s) { Drawn.Add(text ?? ""); }
        public static bool Button(Rect r, string text, GUIStyle s) { Drawn.Add("[" + text + "]"); if (enabled && ClickLabel != null && text == ClickLabel) { ClickLabel = null; return true; } return false; }
        public static void DrawTexture(Rect r, Texture2D t) { }
    }
}

namespace ChronoLoop
{
    /// <summary>Stand-in for the physics-based picker (needs Camera/Physics); tests set Hovered directly.</summary>
    public class GridPointerInput : UnityEngine.MonoBehaviour { public GridCell Hovered; }
}
