using UnityEngine;
using ChronoLoop.Data;

namespace ChronoLoop
{
    /// <summary>Shared look of the immediate-mode HUD: styles, colours and small drawing helpers.</summary>
    public static class HudTheme
    {
        public static readonly Color PanelColor = new Color(0.04f, 0.05f, 0.08f, 0.88f);
        public static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
        public static readonly Color Muted = new Color(1f, 1f, 1f, 0.6f);

        public static GUIStyle Label, Small, Rich, Title, Body, Button, Big;

        /// <summary>Creates the styles on first use; must be called from OnGUI.</summary>
        public static void Ensure()
        {
            if (Label != null) return;
            Label = new GUIStyle(GUI.skin.label) { fontSize = 15, normal = { textColor = Color.white } };
            Small = new GUIStyle(Label) { fontSize = 13, wordWrap = true };
            Rich = new GUIStyle(Small) { richText = true };
            Title = new GUIStyle(Label) { fontSize = 14, fontStyle = FontStyle.Bold, wordWrap = true, alignment = TextAnchor.MiddleLeft };
            Body = new GUIStyle(Label) { fontSize = 12, wordWrap = true, alignment = TextAnchor.UpperLeft };
            Big = new GUIStyle(Label) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            Button = new GUIStyle(GUI.skin.button) { fontSize = 13 };
        }

        public static void Fill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        public static void Frame(Rect rect, Color color, float thickness)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.y, thickness, rect.height), color);
            Fill(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        public static void Panel(Rect rect)
        {
            Fill(rect, PanelColor);
            Frame(rect, new Color(1f, 1f, 1f, 0.18f), 1f);
        }

        /// <summary>A horizontal bar filled to <paramref name="fraction"/>, with optional tick marks (0..1 positions).</summary>
        public static void Bar(Rect rect, float fraction, Color fill, float[] ticks = null)
        {
            Fill(rect, new Color(1f, 1f, 1f, 0.12f));
            Fill(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(fraction), rect.height), fill);
            if (ticks != null)
                foreach (float tick in ticks)
                    Fill(new Rect(rect.x + rect.width * tick - 1f, rect.y, 2f, rect.height), new Color(0f, 0f, 0f, 0.7f));
            Frame(rect, new Color(1f, 1f, 1f, 0.35f), 1f);
        }

        public static Color EntropyColor(EntropyState state)
        {
            switch (state)
            {
                case EntropyState.MinorAnomalies: return new Color(0.55f, 0.80f, 0.35f);
                case EntropyState.CellMutation: return new Color(0.95f, 0.80f, 0.25f);
                case EntropyState.SevereDistortions: return new Color(0.95f, 0.50f, 0.20f);
                case EntropyState.CycleEnding: return new Color(0.90f, 0.20f, 0.25f);
                default: return new Color(0.35f, 0.70f, 0.95f);
            }
        }

        public static Color TypeColor(TileType type)
        {
            switch (type)
            {
                case TileType.Road: return new Color(0.55f, 0.55f, 0.58f);
                case TileType.Forest: return new Color(0.25f, 0.62f, 0.30f);
                case TileType.Mountain: return new Color(0.50f, 0.54f, 0.62f);
                case TileType.Swamp: return new Color(0.55f, 0.38f, 0.75f);
                case TileType.Crystal: return new Color(0.25f, 0.72f, 0.82f);
                case TileType.Ruins: return new Color(0.80f, 0.58f, 0.22f);
                case TileType.Anomaly: return new Color(0.78f, 0.28f, 0.92f);
                default: return new Color(0.92f, 0.78f, 0.25f);
            }
        }

        public static Color OutcomeColor(LoopOutcome outcome)
        {
            switch (outcome)
            {
                case LoopOutcome.Victory: return Gold;
                case LoopOutcome.Collapse: return new Color(0.75f, 0.4f, 1f);
                default: return new Color(0.95f, 0.35f, 0.3f);
            }
        }
    }
}
