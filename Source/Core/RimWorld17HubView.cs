using System;
using UnityEngine;
using Verse;

namespace Inheritance.Core
{
    public interface IHubOutposts
    {
        int AlertCount { get; }
        int SiteCount { get; }
        void Populate(HubFrame frame, HubKey page);
        void Populate(HubFrame frame);
        void Open(HubKey key);
    }

    public sealed class RimWorld17HubView
    {
        private Vector2 left, top, body, outer;
        private HubKey previous;
        private int section = -1;
        private Action pending;
        public int RegisteredTips { get; private set; }

        private static readonly Color Gold = new Color(.97f, .80f, .46f);
        private static readonly Color Mint = new Color(.48f, .85f, .76f);
        private static readonly Color Amber = new Color(1f, .56f, .36f);
        private static readonly Color MutedInk = new Color(.67f, .74f, .80f);
        private static readonly Color BannerBg = new Color(.09f, .13f, .17f, .98f);
        private static readonly Color Panel = new Color(.12f, .16f, .20f, .96f);
        private static readonly Color CardBorder = new Color(.23f, .31f, .39f, .92f);
        private static readonly Color Divider = new Color(.20f, .27f, .34f, .85f);
        private static readonly Color Active = new Color(.17f, .31f, .34f, .98f);
        private static readonly Color BtnBg = new Color(.17f, .22f, .28f, .98f);
        private static readonly Color BtnBorder = new Color(.31f, .42f, .51f, .95f);
        private static readonly Color BarTrack = new Color(.08f, .11f, .14f, .95f);

        public static string Translate(HubKey key) { return ("INH_Hub_" + key).Translate().ToString(); }
        private static float Measure(string text, float width) { return Text.CalcHeight(text, width); }
        private static Rect R(HubBox box) { return new Rect(box.X, box.Y, box.W, box.H); }

        private static void DrawBorder(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            Widgets.DrawBox(rect, 1);
            GUI.color = prev;
        }

        private static void Label(Rect box, string text, Color color, bool center)
        {
            Text.Anchor = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            GUI.color = color;
            WindowUi.Label(new Rect(box.x + 6, box.y + 2, Math.Max(4f, box.width - 12), Math.Max(4f, box.height - 4)), text);
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
        }

        private static void RightLabel(Rect box, string text, Color color)
        {
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = color;
            WindowUi.Label(new Rect(box.x + 6, box.y + 2, Math.Max(4f, box.width - 12), Math.Max(4f, box.height - 4)), text);
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
        }

        private static bool NavButton(Rect box, bool selected, bool topTab)
        {
            Widgets.DrawBoxSolid(box, selected ? Active : Panel);
            DrawBorder(box, selected ? Mint : CardBorder);
            if (selected)
            {
                if (topTab) Widgets.DrawBoxSolid(new Rect(box.x, box.yMax - 3f, box.width, 3f), Mint);
                else Widgets.DrawBoxSolid(new Rect(box.x, box.y, 3f, box.height), Mint);
            }
            Widgets.DrawHighlightIfMouseover(box);
            return Widgets.ButtonInvisible(box);
        }

        private static bool ActionButton(Rect box, bool disclosure)
        {
            Widgets.DrawBoxSolid(box, disclosure ? BannerBg : BtnBg);
            DrawBorder(box, disclosure ? Divider : BtnBorder);
            Widgets.DrawHighlightIfMouseover(box);
            return Widgets.ButtonInvisible(box);
        }

        private static void Scroll(HubBox box, float total, ref Vector2 offset, Action draw)
        {
            offset.x = 0;
            offset.y = HubLayout.Clamp(offset.y, total, box.H);
            Widgets.BeginScrollView(R(box), ref offset, new Rect(0, 0, Math.Max(10f, box.W - HubLayout.Bar), total));
            try { draw(); }
            finally { Widgets.EndScrollView(); }
        }

        public bool Draw(Rect bounds, bool closeButton, HubFrame f)
        {
            pending = null;
            if (section != f.Nav.Section) top = Vector2.zero;
            if (previous != f.Nav.Page) body = Vector2.zero;
            section = f.Nav.Section;
            previous = f.Nav.Page;
            Color color = GUI.color;
            GameFont font = Text.Font;
            TextAnchor anchor = Text.Anchor;
            bool wrap = Text.WordWrap, enabled = GUI.enabled;
            try
            {
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                Text.WordWrap = true;
                Text.Anchor = TextAnchor.UpperLeft;
                WindowUi.Draw(bounds, ref outer, 560f, 230f, closeButton, delegate(Rect area)
                {
                    HubLayout layout = new HubLayout(area.width, area.height, f, Measure);

                    if (layout.Banner.H > 0f)
                    {
                        Rect banner = R(layout.Banner);
                        Widgets.DrawBoxSolid(banner, BannerBg);
                        DrawBorder(banner, CardBorder);
                        Widgets.DrawBoxSolid(new Rect(banner.x, banner.y, 4f, banner.height), Gold);

                        float rightEdge = banner.xMax - 10f;
                        if (f.HeaderToggleAction != null && !String.IsNullOrEmpty(f.HeaderToggleLabel))
                        {
                            float btnW = Math.Min(175f, Math.Max(120f, Text.CalcSize(f.HeaderToggleLabel).x + 28f));
                            Rect tBtn = new Rect(rightEdge - btnW, banner.y + 7f, btnW, banner.height - 14f);
                            if (ActionButton(tBtn, false)) pending = f.HeaderToggleAction;
                            Label(tBtn, f.HeaderToggleLabel, Mint, true);
                            rightEdge = tBtn.x - 10f;
                        }

                        Rect titleRect = new Rect(banner.x + 12f, banner.y + 4f, Math.Min(160f, Math.Max(80f, rightEdge - banner.x - 16f)), banner.height - 8f);
                        Text.Font = GameFont.Medium;
                        Text.WordWrap = false;
                        Label(titleRect, f.HeaderTitle, Gold, false);
                        Text.Font = GameFont.Small;

                        if (!String.IsNullOrEmpty(f.HeaderMeta) && rightEdge > titleRect.xMax + 40f)
                        {
                            Rect metaRect = new Rect(titleRect.xMax + 6f, banner.y + 6f, rightEdge - titleRect.xMax - 10f, banner.height - 12f);
                            Label(metaRect, f.HeaderMeta, MutedInk, false);
                        }
                        Text.WordWrap = true;
                    }

                    Scroll(layout.Sidebar, layout.LeftHeight, ref left, delegate
                    {
                        for (int i = 0; i < layout.Categories.Count; ++i)
                        {
                            HubKey key = f.Nav.Groups[i][0];
                            Rect box = R(layout.Categories[i]);
                            if (NavButton(box, section == i, false)) pending = delegate { f.Nav.Select(key); };
                            Rect badge = new Rect(box.xMax - 40, box.y, 40, box.height);
                            Rect textRect = new Rect(box.x + 4f, box.y, box.width - 42f, box.height);
                            Label(textRect, f.T(key), section == i ? Mint : Color.white, false);
                            if (f.Badges[i] > 0) Label(badge, HubLayout.Count(f.Badges[i]), i == 4 ? Amber : Gold, true);
                        }
                    });

                    if (layout.Tabs.Count != 0) Scroll(layout.Header, layout.TabHeight, ref top, delegate
                    {
                        for (int i = 0; i < layout.Tabs.Count; ++i)
                        {
                            HubKey key = f.Nav.Groups[section][i + 1];
                            Rect box = R(layout.Tabs[i]);
                            if (NavButton(box, key == previous, true)) pending = delegate { f.Nav.Select(key); };
                            Label(box, f.T(key), key == previous ? Mint : Color.white, true);
                        }
                    });

                    Scroll(layout.Body, layout.ContentHeight, ref body, delegate
                    {
                        RegisteredTips = 0;
                        int index = 0;
                        for (int i = 0; i < f.Cards.Count; ++i)
                        {
                            HubCard card = f.Cards[i];
                            Rect panel = R(layout.Cards[i]);
                            Color accent = card.Warning ? Amber : Gold;
                            Widgets.DrawBoxSolid(panel, Panel);
                            DrawBorder(panel, card.Warning ? Amber : CardBorder);
                            Widgets.DrawBoxSolid(new Rect(panel.x, panel.y, 3f, panel.height), accent);

                            for (int j = 0; j < card.Rows.Count; ++j)
                            {
                                HubRow row = card.Rows[j];
                                Rect box = R(layout.Rows[index++]);
                                if (!String.IsNullOrEmpty(row.Tip))
                                {
                                    TooltipHandler.TipRegion(box, row.Tip);
                                    RegisteredTips++;
                                }

                                Rect drawRect = box;
                                if (row.Progress >= 0f)
                                {
                                    drawRect.height -= 10f;
                                    Rect bar = new Rect(box.x + 6f, drawRect.yMax + 2f, Math.Max(4f, box.width - 12f), 5f);
                                    Widgets.DrawBoxSolid(bar, BarTrack);
                                    if (row.HasSwatch && row.Key == HubKey.Powers)
                                    {
                                        float middle = bar.center.x;
                                        float delta = (row.Progress - 0.5f) * bar.width;
                                        bar.x = middle + Math.Min(0f, delta);
                                        bar.width = Math.Abs(delta);
                                        if (bar.width > 0f) Widgets.DrawBoxSolid(bar, delta < 0f ? Amber : Mint);
                                        Widgets.DrawBoxSolid(new Rect(middle - 1f, bar.y - 1f, 2f, 7f), Color.white);
                                    }
                                    else
                                    {
                                        bar.width *= Math.Max(0f, Math.Min(1f, row.Progress));
                                        if (bar.width > 0f) Widgets.DrawBoxSolid(bar, card.Warning ? Amber : Mint);
                                    }
                                }

                                bool clickable = row.Click != null;
                                if (clickable && ActionButton(drawRect, row.Disclosure)) pending = row.Click;

                                if (row.Heading)
                                {
                                    Widgets.DrawBoxSolid(new Rect(drawRect.x, drawRect.yMax - 1f, drawRect.width, 1f), Divider);
                                }

                                Rect textRect = drawRect;
                                if (row.HasSwatch)
                                {
                                    Rect sw = new Rect(drawRect.x + 8f, drawRect.y + (drawRect.height - 10f) * 0.5f, 10f, 10f);
                                    Widgets.DrawBoxSolid(sw, new Color(row.SwatchR, row.SwatchG, row.SwatchB, 1f));
                                    DrawBorder(sw, new Color(1f, 1f, 1f, 0.35f));
                                    textRect.x += 18f;
                                    textRect.width = Math.Max(20f, textRect.width - 18f);
                                }

                                string rightTxt = row.RightText;
                                if (clickable && !row.Disclosure && String.IsNullOrEmpty(rightTxt))
                                    rightTxt = "›";

                                if (!String.IsNullOrEmpty(rightTxt))
                                {
                                    float rw = Math.Min(textRect.width * 0.48f, Math.Max(24f, Text.CalcSize(rightTxt).x + 16f));
                                    Rect rBox = new Rect(textRect.xMax - rw, textRect.y, rw, textRect.height);
                                    textRect.width = Math.Max(20f, textRect.width - rw);
                                    Color rInk = row.Muted ? MutedInk : card.Warning ? Amber : clickable ? Mint : Gold;
                                    Text.Font = GameFont.Small;
                                    Text.WordWrap = false;
                                    RightLabel(rBox, rightTxt, rInk);
                                }

                                Text.Font = row.Heading ? GameFont.Tiny : row.Hero ? GameFont.Medium : GameFont.Small;
                                Text.WordWrap = !row.SingleLine;
                                Color ink = row.Heading || row.Disclosure || row.Muted ? MutedInk :
                                    card.Warning ? Amber : row.Hero ? Gold : clickable ? Color.white : Color.white;
                                bool centered = row.Disclosure;
                                Label(textRect, row.Text, ink, centered);
                                Text.Font = GameFont.Small;
                                Text.WordWrap = true;
                            }
                        }
                    });
                });
            }
            finally
            {
                GUI.enabled = enabled;
                GUI.color = color;
                Text.Anchor = anchor;
                Text.Font = font;
                Text.WordWrap = wrap;
            }
            if (pending == null) return false;
            if (f.Dev == Prefs.DevMode) pending();
            return true;
        }
    }
}
