using System;
using UnityEngine;
using Verse;

namespace Inheritance.Core
{
    // Coordinates are logical pixels. Verse already accounts for the user's UI scale.
    public static class WindowUi
    {
        public static Vector2 Size(float width, float height)
        {
            return new Vector2(UI.screenWidth > 0 ? Math.Min(width, UI.screenWidth) : width,
                UI.screenHeight > 0 ? Math.Min(height, UI.screenHeight) : height);
        }

        // The learning readout is drawn above ordinary windows at the top right.
        // Keep the player's preferences intact, including in the new-game flow.
        public static Rect ClearLearningHelper(Rect rect)
        {
            if (Current.Game == null || Find.PlaySettings == null || Find.Tutor == null ||
                Find.Tutor.learningReadout == null || !RimWorld.TutorSystem.AdaptiveTrainingEnabled) return rect;
            int lessons = Find.Tutor.learningReadout.ActiveConceptsCount;
            if ((!Find.PlaySettings.showLearningHelper && lessons == 0) || rect.yMin >= 50f + 24f * lessons) return rect;
            float right = UI.screenWidth - 216f;
            if (rect.xMax <= right) return rect;
            if (right >= 1060f)
            {
                rect.width = Math.Min(rect.width, right - 8f);
                rect.x = right - rect.width;
            }
            else
            {
                float top = Math.Min(50f + 24f * lessons, UI.screenHeight * 0.35f);
                rect.y = top;
                rect.height = Math.Min(rect.height, UI.screenHeight - top - 8f);
            }
            return rect;
        }

        // Leave the native close control outside the scrolling content even with a 12px margin.
        // Keep a separate offset per window so inner lists retain their own scroll positions.
        public static void Draw(Rect bounds, ref Vector2 offset, float minWidth, float minHeight,
            bool closeButton, Action<Rect> draw)
        {
            bool enabled = GUI.enabled;
            bool wrap = Text.WordWrap;
            try
            {
                float top = 20f;
                Rect area = new Rect(bounds.x, bounds.y + top, bounds.width,
                    bounds.height - top - (closeButton ? 48f : 0f));
                if (area.width <= 20f || area.height <= 20f) return;
                if (area.width >= minWidth && area.height >= minHeight)
                {
                    offset = Vector2.zero;
                    GUI.BeginGroup(area);
                    try { draw(new Rect(0f, 0f, area.width, area.height)); }
                    finally { GUI.EndGroup(); }
                    return;
                }

                const float bar = 20f;
                bool vertical = area.height < minHeight;
                bool horizontal = area.width - (vertical ? bar : 0f) < minWidth;
                vertical = area.height - (horizontal ? bar : 0f) < minHeight;
                float width = area.width - (vertical ? bar : 0f);
                float height = area.height - (horizontal ? bar : 0f);
                Rect canvas = new Rect(0f, 0f, Math.Max(minWidth, width), Math.Max(minHeight, height));
                offset.x = UiWindowLayoutContract.ClampScroll(offset.x, canvas.width, width);
                offset.y = UiWindowLayoutContract.ClampScroll(offset.y, canvas.height, height);
                Widgets.BeginScrollView(area, ref offset, canvas);
                try { draw(canvas); }
                finally { Widgets.EndScrollView(); }
            }
            finally
            {
                GUI.enabled = enabled;
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                Text.WordWrap = wrap;
            }
        }

        public static void BeginScrollView(Rect area, ref Vector2 scroll, Rect view, bool showScrollbars = true)
        {
            area.width = Math.Max(1f, area.width);
            area.height = Math.Max(1f, area.height);
            view.width = Math.Max(1f, view.width);
            view.height = Math.Max(1f, view.height);
            Widgets.BeginScrollView(area, ref scroll, view, showScrollbars);
        }

        public static bool ButtonText(Rect rect, string label, bool background = true,
            bool sound = true, bool active = true)
        {
            if (rect.width <= 0f || rect.height <= 0f) return false;
            return Widgets.ButtonText(rect, Fit(rect, label, true), background, sound, active);
        }

        public static void Label(Rect rect, string label)
        {
            if (rect.width <= 0f || rect.height <= 0f) return;
            Widgets.Label(rect, Fit(rect, label, false));
        }

        private static string Fit(Rect rect, string text, bool button)
        {
            if (String.IsNullOrEmpty(text)) return "";
            float width = Math.Max(1f, rect.width - (button ? 12f : 2f));
            if (text.IndexOf('\n') < 0 && Text.CalcSize(text).x <= width) return text;
            if (!button && Text.WordWrap && Text.CalcHeight(text, width) <= rect.height) return text;

            TooltipHandler.TipRegion(rect, text);
            // Never split a formatting tag. The tooltip keeps the original formatting.
            string plain = text.IndexOf('<') < 0 ? text : text.StripTags();
            plain = plain.Replace('\n', ' ').Replace('\r', ' ');
            int lo = 0, hi = plain.Length;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (Text.CalcSize(plain.Substring(0, mid) + "…").x <= width) lo = mid;
                else hi = mid - 1;
            }
            if (lo > 0 && Char.IsHighSurrogate(plain[lo - 1])) lo--;
            return plain.Substring(0, lo) + "…";
        }
    }
}