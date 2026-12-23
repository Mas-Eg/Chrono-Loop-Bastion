using UnityEngine;

namespace ChronoLoop
{
    /// <summary>
    /// Where every HUD panel goes. Pure geometry so it can be tested: for any supported screen the panels stay on screen and
    /// never overlap each other. Coordinates are in GUI space (top-left origin), after the HUD scale has been applied.
    /// </summary>
    public struct HudRects
    {
        public Rect topBar;
        public Rect towerPanel;
        public Rect eventsPanel;
        public Rect inspector;
        public Rect legend;
        public Rect handBand;
        public Rect toast;
        public Rect narrative;
        public Rect modal;
        public float cardWidth;
        public float cardHeight;
        public float cardGap;
        public float handLeft;
        public float handTop;
    }

    public static class HudLayout
    {
        public const float TopBarHeight = 52f;
        public const float Margin = 12f;
        public const float Gap = 8f;
        public const float LeftColumnWidth = 360f;
        public const float RightColumnWidth = 360f;
        public const float CardWidth = 168f;
        public const float CardHeight = 156f;
        public const float CardGap = 10f;
        public const float HandBandHeight = 200f;
        public const float LegendHeaderHeight = 30f;
        public const float LegendOpenHeight = 200f;
        public const float InspectorHeight = 236f;
        public const float ToastHeight = 28f;
        /// <summary>The smallest GUI space the layout is designed for (see <see cref="ScaleFor"/>).</summary>
        public const float MinWidth = 1280f;
        public const float MinHeight = 800f;

        /// <summary>
        /// GUI scale that keeps at least a 1280 x 800 GUI space on any window: the HUD is drawn smaller on small
        /// windows and larger on high-resolution ones, never below 0.75.
        /// </summary>
        public static float ScaleFor(float screenWidth, float screenHeight) =>
            Mathf.Max(0.75f, Mathf.Min(screenHeight / MinHeight, screenWidth / MinWidth));

        public static HudRects Compute(float width, float height, int towerCount, int handCount, bool legendExpanded)
        {
            var r = new HudRects();
            r.topBar = new Rect(0f, 0f, width, TopBarHeight);

            // hand along the bottom
            int cards = Mathf.Max(handCount, 1);
            float available = width - 2f * Margin;
            r.cardGap = CardGap;
            r.cardHeight = CardHeight;
            r.cardWidth = Mathf.Clamp((available - (cards - 1) * CardGap) / cards, 100f, CardWidth);
            float handWidth = cards * r.cardWidth + (cards - 1) * CardGap;
            r.handLeft = Mathf.Max(Margin, (width - handWidth) * 0.5f);
            float bandY = height - HandBandHeight - Margin * 0.5f;
            r.handBand = new Rect(r.handLeft - 8f, bandY, handWidth + 16f, HandBandHeight);
            r.handTop = bandY + 8f;

            // left column: towers, then recent events
            float y = TopBarHeight + Gap;
            float towerHeight = 34f + Mathf.Max(0, towerCount) * 30f;
            r.towerPanel = new Rect(Margin, y, 250f, towerHeight);
            y += towerHeight + Gap;
            float eventsHeight = Mathf.Min(124f, Mathf.Max(60f, bandY - Gap - y));
            r.eventsPanel = new Rect(Margin, y, LeftColumnWidth, eventsHeight);

            // right column: inspector, then the synergy legend (collapsible)
            float rightX = width - RightColumnWidth - Margin;
            float inspectorY = TopBarHeight + Gap;
            r.inspector = new Rect(rightX, inspectorY, RightColumnWidth, InspectorHeight);
            float legendY = inspectorY + InspectorHeight + Gap;
            float legendRoom = bandY - Gap - legendY;
            float legendHeight = legendExpanded && legendRoom >= 90f ? Mathf.Min(LegendOpenHeight, legendRoom) : LegendHeaderHeight;
            r.legend = new Rect(rightX, legendY, RightColumnWidth, legendHeight);

            r.toast = new Rect((width - 520f) * 0.5f, bandY - ToastHeight - 4f, 520f, ToastHeight);
            r.narrative = new Rect((width - 520f) * 0.5f, r.toast.y - Gap - 138f, 520f, 138f);

            float modalWidth = Mathf.Min(720f, width - 2f * Margin);
            float modalHeight = Mathf.Min(560f, height - 2f * Margin);
            r.modal = new Rect((width - modalWidth) * 0.5f, (height - modalHeight) * 0.5f, modalWidth, modalHeight);
            return r;
        }
    }
}
