using System.Collections.Generic;
using UnityEngine;

namespace ChronoLoop
{
    /// <summary>
    /// Screen areas covered by interface panels. World picking ignores clicks inside them, so pressing a
    /// card button does not also click the board cell behind it.
    /// </summary>
    public static class UiPointerBlocker
    {
        private static readonly List<Rect> Rects = new List<Rect>();

        public static void Clear() => Rects.Clear();

        /// <summary>Adds a rectangle given in GUI space (top-left origin) and the scale the GUI is drawn with.</summary>
        public static void Add(Rect guiRect, float guiScale)
        {
            Rects.Add(new Rect(guiRect.x * guiScale, guiRect.y * guiScale, guiRect.width * guiScale, guiRect.height * guiScale));
        }

        /// <summary>True when a screen position (bottom-left origin, as the mouse reports it) is over a panel.</summary>
        public static bool IsBlocked(Vector2 mouseScreenPosition)
        {
            var gui = new Vector2(mouseScreenPosition.x, Screen.height - mouseScreenPosition.y);
            for (int i = 0; i < Rects.Count; i++)
                if (Rects[i].Contains(gui)) return true;
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Rects.Clear();
    }
}
