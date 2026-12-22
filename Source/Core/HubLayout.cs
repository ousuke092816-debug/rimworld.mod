using System;
using System.Collections.Generic;

namespace Inheritance.Core
{
    public delegate float HubMeasure(string text, float width);

    public struct HubBox
    {
        public readonly float X, Y, W, H;
        public HubBox(float x, float y, float width, float height)
        { X = x; Y = y; W = width; H = height; }
        public float Bottom { get { return Y + H; } }
        public float Right { get { return X + W; } }
    }

    public sealed class HubRow
    {
        public readonly string Text;
        public string RightText;
        public string Tip;
        public bool Disclosure;
        public bool Hero;
        public bool Heading;
        public bool SingleLine;
        public bool Muted;
        public bool HasSwatch;
        public float SwatchR;
        public float SwatchG;
        public float SwatchB;
        public bool KeepVisible;
        public readonly Action Click;
        public readonly HubKey Key;
        public readonly float Progress;
        public HubRow(HubKey key, string text, Action click, float progress)
        { Key = key; Text = String.IsNullOrEmpty(text) ? "—" : text; Click = click; Progress = Math.Min(1f, progress); }

        public HubRow WithSwatch(float r, float g, float b)
        {
            HasSwatch = true;
            SwatchR = r;
            SwatchG = g;
            SwatchB = b;
            return this;
        }
    }

    public sealed class HubCard
    {
        public readonly List<HubRow> Rows = new List<HubRow>();
        public readonly bool Warning;
        public bool FullWidth;
        public HubCard(bool warning) { Warning = warning; }
    }

    public sealed class HubFrame
    {
        public readonly int[] Badges = new int[5];
        public readonly List<HubCard> Cards = new List<HubCard>();
        public readonly bool Dev;
        public readonly HubNavigation Nav;
        public string HeaderTitle;
        public string HeaderMeta;
        public string HeaderToggleLabel;
        public Action HeaderToggleAction;
        private readonly Func<HubKey, string> translate;
        public HubFrame(HubNavigation nav, bool dev, Func<HubKey, string> translate)
        { Nav = nav; Dev = dev; this.translate = translate; }
        public string T(HubKey key, params object[] args)
        { return args.Length == 0 ? translate(key) : String.Format(translate(key), args); }

        public void Card(HubKey key, params object[] args) { Start(false, key, T(key, args)); }
        public void Start(bool warning, HubKey key, string text)
        {
            if (!Dev && HubNavigation.Development(key)) return;
            Cards.Add(new HubCard(warning));
            Line(key, text, null, -1f);
        }
        public HubCard StartFull(bool warning, HubKey key, string text)
        {
            Start(warning, key, text);
            HubCard card = Cards[Cards.Count - 1];
            card.FullWidth = true;
            return card;
        }
        public HubRow Line(HubKey key, string text, Action click, float progress)
        {
            if (!Dev && HubNavigation.Development(key)) return null;
            HubRow row = new HubRow(key, text, click, progress);
            Cards[Cards.Count - 1].Rows.Add(row);
            return row;
        }
        public void Note(HubKey key, params object[] args) { Line(key, T(key, args), null, -1f); }
        public void Button(HubKey key, Action action) { Line(key, T(key), action, -1f); }
        public void Jump(HubKey key, HubKey destination)
        { Button(key, delegate { Nav.Select(destination); }); }
    }

    public sealed class HubLayout
    {
        public const int Rail = 216, Bar = 20, Gap = 6, BannerHeight = 44;
        public readonly HubBox Banner, Sidebar, Header, Body;
        public readonly List<HubBox> Categories = new List<HubBox>();
        public readonly List<HubBox> Tabs = new List<HubBox>();
        public readonly List<HubBox> Cards = new List<HubBox>();
        public readonly List<HubBox> Rows = new List<HubBox>();
        public readonly float LeftHeight, TabHeight, ContentHeight;

        public static float Clamp(float y, float total, float area)
        { return Math.Max(0f, Math.Min(y, total - area)); }

        public static string Count(int count)
        { return count > 99 ? "99+" : count.ToString(); }

        public static float Required(HubMeasure measure, string text, float width)
        { return Math.Max(30f, (float)Math.Ceiling(measure(text, Math.Max(40f, width - 12f))) + 8f); }

        public HubLayout(float width, float height, HubFrame frame, HubMeasure measure)
        {
            bool hasBanner = !String.IsNullOrEmpty(frame.HeaderTitle);
            float topOffset = hasBanner ? BannerHeight + 10f : 0f;
            Banner = hasBanner ? new HubBox(0, 0, width, BannerHeight) : new HubBox(0, 0, 0, 0);
            float mainHeight = Math.Max(140f, height - topOffset);

            Sidebar = new HubBox(0, topOffset, Rail, mainHeight);
            float y = 0f;
            foreach (HubKey[] group in frame.Nav.Groups)
            {
                float h = Math.Max(42f, Required(measure, frame.T(group[0]), Rail - Bar - 42));
                h = Math.Max(h, Required(measure, Count(frame.Badges[Categories.Count]), 42));
                Categories.Add(new HubBox(0, y, Rail - Bar, h));
                y += h + Gap;
            }
            LeftHeight = Math.Max(mainHeight, y);

            float x = Rail + 12, right = Math.Max(260f, width - x), usable = Math.Max(220f, right - Bar);
            HubKey[] groupKeys = frame.Nav.Groups[frame.Nav.Section];
            int n = groupKeys.Length == 2 ? 0 : groupKeys.Length - 1;
            int columns = Math.Min(Math.Max(1, n), Math.Max(1, (int)((usable + Gap) / 112f)));
            float w = (float)Math.Floor((usable + Gap) / columns) - Gap;
            y = 0f;
            for (int i = 1; i <= n; i += columns)
            {
                int count = Math.Min(columns, n - i + 1);
                float h = 36f;
                for (int j = 0; j < count; j++)
                    h = Math.Max(h, Required(measure, frame.T(groupKeys[i + j]), w));
                for (int j = 0; j < count; j++)
                    Tabs.Add(new HubBox(j * (w + Gap), y, w, h));
                y += h + Gap;
            }
            TabHeight = y;
            float headerH = n == 0 ? 0f : Math.Min(y + 4f, (float)Math.Floor(mainHeight * .32f));
            Header = new HubBox(x, topOffset, right, headerH);
            Body = new HubBox(x, topOffset + headerH, right, Math.Max(100f, mainHeight - headerH));

            y = 0f;
            bool paired = right >= 680f;
            float halfWidth = paired ? (float)Math.Floor((usable - 12f) / 2f) : usable;
            bool inRightSlot = false;
            float pairTop = 0f, pairBottom = 0f;

            foreach (HubCard card in frame.Cards)
            {
                bool full = card.FullWidth || !paired;
                if (full && inRightSlot)
                {
                    y = pairBottom + 12f;
                    inRightSlot = false;
                }

                float cardWidth = full ? usable : halfWidth;
                float left;
                if (full)
                {
                    left = 0f;
                    pairTop = y;
                }
                else if (inRightSlot)
                {
                    left = halfWidth + 12f;
                    y = pairTop;
                }
                else
                {
                    left = 0f;
                    pairTop = y;
                }

                float top = y;
                y += 12f;
                foreach (HubRow row in card.Rows)
                {
                    float h;
                    if (row.SingleLine)
                    {
                        h = row.Heading ? 26f : row.Hero ? 40f : row.Click != null ? 34f : 28f;
                    }
                    else
                    {
                        h = Required(measure, row.Text, cardWidth - 28f);
                    }
                    if (row.Progress >= 0f) h += 10f;
                    Rows.Add(new HubBox(left + 14f, y, cardWidth - 28f, h));
                    y += h + 6f;
                }
                y += 6f;
                float cardBottom = y;
                Cards.Add(new HubBox(left, top, cardWidth, cardBottom - top));

                if (full)
                {
                    y = cardBottom + 12f;
                    inRightSlot = false;
                }
                else if (inRightSlot)
                {
                    y = Math.Max(cardBottom, pairBottom) + 12f;
                    inRightSlot = false;
                }
                else
                {
                    pairBottom = cardBottom;
                    inRightSlot = true;
                }
            }
            if (inRightSlot) y = pairBottom + 12f;
            ContentHeight = Math.Max(Body.H, y);
        }
    }
}
