using System;
using System.Collections.Generic;
using Inheritance.Core;
using UnityEngine;
using Verse;

namespace Inheritance.World
{



    public sealed class RimWorld17CodexWindow : Window
    {
        private int section;
        private LiteraryExpansionCatalog library;
        private int page;
        private Vector2 scroll;
        public override Vector2 InitialSize { get { return WindowUi.Size(880f, 620f); } }

        public RimWorld17CodexWindow()
        {
            doCloseX = true;
            absorbInputAroundWindow = false;
        }

        private Vector2 viewportScroll;

        public override void DoWindowContents(Rect inRect)
        {
            WindowUi.Draw(inRect, ref viewportScroll, 690f, 300f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;

            float y = 0f;
            Text.Font = GameFont.Medium;
            WindowUi.Label(new Rect(0, y, inRect.width, 32f),
                ja ? "継承圏の手引き" : "Inheritance guide");
            Text.Font = GameFont.Small;
            y += 36f;

            string[] tabs = ja
                ? new string[] { "遊び方", "6国と文化", "暮らしと防衛" }
                : new string[] { "Getting started", "Six nations", "Life and defense" };
            float tw = inRect.width / tabs.Length;
            for (int i = 0; i < tabs.Length; i++)
            {
                if (WindowUi.ButtonText(new Rect(i * tw, y, tw - 4f, 30f), section == i ? ("[" + tabs[i] + "]") : tabs[i]))
                {
                    section = i;
                    scroll = Vector2.zero;
                }
            }
            y += 38f;

            if (library == null) library = LiteraryExpansionCatalog.Current();
            float width = inRect.width - 100f;
            int direction = WindowUi.ButtonText(new Rect(0, y, 44f, 28f), "<") ? -1 : 0;
            if (WindowUi.ButtonText(new Rect(width + 56f, y, 44f, 28f), ">")) direction = 1;
            if (direction != 0)
            {
                page = (page + direction + library.Count) % library.Count;
                section = 3;
                scroll = Vector2.zero;
            }
            string title = (ja ? "読み物" : "Library") + "   " + (page + 1) + "/" + library.Count + "   " + library[page].Title;
            if (WindowUi.ButtonText(new Rect(50f, y, width, 28f), title))
            {
                var choices = new List<FloatMenuOption>();
                for (int i = 0; i < library.Count; i++)
                {
                    int selected = i;
                    choices.Add(new FloatMenuOption(library[i].Title, delegate
                    {
                        page = selected;
                        section = 3;
                        scroll = Vector2.zero;
                    }));
                }
                Find.WindowStack.Add(new FloatMenu(choices));
            }
            y += 36f;
            List<string> lines = section == 3 ? library[page].Read() : BuildSectionLines(section, ja);
            Rect area = new Rect(0, y, inRect.width, Math.Max(0f, inRect.height - y));
            float viewW = Math.Max(1f, area.width - 20f);
            float totalH = 12f;
            for (int i = 0; i < lines.Count; i++)
                totalH += Math.Max(24f, Text.CalcHeight(lines[i], viewW - 2f) + 6f);

            scroll.y = UiWindowLayoutContract.ClampScroll(scroll.y, totalH, area.height);
            WindowUi.BeginScrollView(area, ref scroll, new Rect(0, 0, viewW, Math.Max(area.height, totalH)));
            try
            {
                float cy = 0f;
                for (int i = 0; i < lines.Count; i++)
                {
                    float h = Math.Max(24f, Text.CalcHeight(lines[i], viewW - 2f) + 6f);
                    WindowUi.Label(new Rect(0, cy, viewW, h), lines[i]);
                    cy += h;
                }
            }
            finally { Widgets.EndScrollView(); }
        }

        private static List<string> BuildSectionLines(int sec, bool ja)
        {
            var lines = new List<string>();
            if (sec == 0)
            {
                if (ja)
                {
                    lines.Add("■ 次の世代に受け継ぐ故郷をつくろう");
                    lines.Add("リラ・継ぎ手が語るのは、6国と交流し、技術を受け継ぎながら、この星で暮らす人々の物語です。");
                    lines.Add("");
                    lines.Add("■ はじめの一歩");
                    lines.Add("1. 画面下の「継承圏」を開き、ホームで所属といまの目標を確認しましょう。");
                    lines.Add("2. 「6国と外交・領土」の「国境」で近くの都市を探します。");
                    lines.Add("3. 「自都市と委任・輸送」で旅の計画を立て、キャラバンで目的の都市へ向かいます。");
                    lines.Add("4. 到着したら「都市に入る」を選びましょう。現地の市場で特産品を取引できます。");
                    lines.Add("5. 「対価外交」で依頼や贈り物を選び、6国との信頼を築きましょう。");
                }
                else
                {
                    lines.Add("■ Pass your home on to the next generation");
                    lines.Add("Storyteller Lira, the Inheritor focuses on multi-generational settlement life, Six-Nation diplomacy, cooperative technology, and multi-colony logistics.");
                    lines.Add("");
                    lines.Add("■ Five Steps to Start");
                    lines.Add("1. Open Inheritance to review your allegiance and current goals.");
                    lines.Add("2. Find nearby cities under Borders in Nations and diplomacy.");
                    lines.Add("3. Plan a caravan under Settlements and supplies and travel to the city.");
                    lines.Add("4. Enter from the arriving caravan to visit the market.");
                    lines.Add("5. Choose quests and gifts under Exchange to build trust.");
                }
            }
            else if (sec == 1)
            {
                if (ja)
                {
                    lines.Add("■ 六文化・六国家・首都一覧");
                    lines.Add("1. 星墓｜国家：碑原評議会｜首都：第一碑庭");
                    lines.Add("   強み：石造建築・採掘・金継ぎ修復・重装耐久。協働技術：補修防壁（×鉄樹）／重鍛造要塞扉（×炉）。");
                    lines.Add("2. 鉄樹｜国家：根海共同体｜首都：万根の庭");
                    lines.Add("   強み：生体木・共生菌・温室栽培・医療と森林適応。協働技術：補修防壁（×星墓）／浄水栽培槽（×潮環）。");
                    lines.Add("3. 炉｜国家：炉路氏族連盟｜首都：千炉環");
                    lines.Add("   強み：発電・重鍛造・高温耐性・工業工作。協働技術：重鍛造要塞扉（×星墓）／観測連動射撃陣地（×空標）。");
                    lines.Add("4. 白冠｜国家：白冠諸侯盟約｜首都：白冠の座");
                    lines.Add("   強み：寒冷耐性・白装甲・街道警備・外交調停。協働技術：沿岸斥候装具（×潮環）／観測哨戒塔（×空標）。");
                    lines.Add("5. 潮環｜国家：潮衡水務連邦｜首都：分水の都");
                    lines.Add("   強み：白陶と銅管・浄水配水・沿岸機動・交易。協働技術：浄水栽培槽（×鉄樹）／沿岸斥候装具（×白冠）。");
                    lines.Add("6. 空標｜国家：遠標観測同盟｜首都：灯群台");
                    lines.Add("   強み：高地観測塔・長距離通信・精密射撃と測量。協働技術：観測連動射撃陣地（×炉）／観測哨戒塔（×白冠）。");
                }
                else
                {
                    lines.Add("■ The Six Cultures, Nations & Capitals");
                    lines.Add("1. Starmound | Stelefield Council | Capital: First Stele Court — Stone masonry, excavation, kintsugi repair & heavy armor.");
                    lines.Add("2. Irontree | Rootsea Commonwealth | Capital: Garden of Ten Thousand Roots — Living timber, symbiotic medicine & greenhouses.");
                    lines.Add("3. Forge | Forgeroad Clan League | Capital: Thousand-Hearth Ring — Power generation, heavy smelting & industrial craft.");
                    lines.Add("4. Whitecrown | Whitecrown Compact | Capital: Seat of Whitecrown — Cold-weather armor, highway guards & diplomacy.");
                    lines.Add("5. Tidering | Tidebalance Hydro-Federation | Capital: City of Divided Waters — Water purification, coastal mobility & trade.");
                    lines.Add("6. Skymark | Farbeacon Observatory League | Capital: Lantern Array — Relay towers, optics, precision shooting & highland ops.");
                }
            }
            else
            {
                if (ja)
                {
                    lines.Add("■ 拡張要素");
                    lines.Add("• 6国の官位や勅許は「条約・官位」で確認できます。");
                    lines.Add("• 遺伝子図鑑では308種の遺伝子と16種のゼノタイプを調べられます。");
                    lines.Add("• 「祭事」で季節ごとの催しを調べ、各地の文化に触れてみましょう。");
                    lines.Add("• 空標の軌道中継を利用して、遺跡を調査できます。");

                    lines.Add("");
                    lines.Add("■ 還元群への備え");
                    lines.Add("• 「還元群と防衛」の「警戒」で脅威度を確認しましょう。");
                    lines.Add("• 「包囲救援」から救援に向かい、「退避・奪還」で避難した人々を助けましょう。");
                }
                else
                {
                    lines.Add("■ Expansion features");
                    lines.Add("• Review offices and charters in Treaties.");
                    lines.Add("• Browse 308 genes and 16 xenotypes in Genetics.");
                    lines.Add("• Check the calendar for seasonal festivals.");
                    lines.Add("• Survey ruins with the orbital relay.");

                    lines.Add("");
                    lines.Add("■ Reduction Swarm & City Siege Defense");
                    lines.Add("• Check the threat level under Swarm and defense.");
                    lines.Add("• Use Relief for besieged cities and Evacuation to help displaced people.");
                }
            }
            return lines;
        }
    }
}
