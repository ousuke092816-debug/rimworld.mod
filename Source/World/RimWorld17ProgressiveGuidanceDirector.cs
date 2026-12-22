using System;
using System.Collections.Generic;

namespace Inheritance.World
{
    internal sealed class Progress11
    {
        internal int Day;
        internal string Territory, Nearest;
        internal bool Named, AllegianceChosen, Supplies, Caravan, Visited, Quest, Treaty, Siege;
    }

    internal sealed class Guidance11
    {
        internal string Location;
        internal readonly List<Inheritance.Core.HubKey> Targets = new List<Inheritance.Core.HubKey>();
        internal void Add(Inheritance.Core.HubKey target, string goal)
        {
            Targets.Add(target);
            Goals.Add(goal);
        }
        internal readonly List<string> Goals = new List<string>();
    }

    internal static class RimWorld17ProgressiveGuidanceDirector
    {
        internal static Guidance11 Now(Progress11 p, bool ja = true)
        {
            if (p == null || p.Day < 1) throw new ArgumentException("進行状況を確認してください。");
            Guidance11 g = new Guidance11();
            g.Location = (ja ? "降下地点　" : "Landing site  ") + (String.IsNullOrEmpty(p.Territory) ? (ja ? "辺境" : "Frontier") : p.Territory)
                + (ja ? "　最寄りの都市　" : "   Nearest city  ") + (String.IsNullOrEmpty(p.Nearest) ? (ja ? "調査中" : "Surveying") : p.Nearest);
            if (!p.Named) g.Add(Inheritance.Core.HubKey.Growth, ja ? "開拓地と派閥に名前を付ける" : "Name your settlement and faction");
            else if (!p.AllegianceChosen) g.Add(Inheritance.Core.HubKey.Allegiance, ja ? "庇護を受けるか、無所属で暮らすかを決める" : "Decide whether to accept protection or stay independent");
            if (!p.Supplies && !p.Visited) g.Add(Inheritance.Core.HubKey.Sites, ja ? "旅の食料と医薬品を備蓄する" : "Stock food and medicine for the journey");
            if (p.Day == 1 || !p.Named || !p.AllegianceChosen)
            {
                if (g.Goals.Count == 0) g.Add(Inheritance.Core.HubKey.Powers, ja ? "最寄りの都市と道のりを地図で確認する" : "Find the nearest city and check the route");
                return g;
            }
            if (p.Siege) g.Add(Inheritance.Core.HubKey.Threat, ja ? "継承圏報で還元群の包囲を確認し、救援物資を用意する" : "Read the siege report and prepare relief supplies");
            if (!p.Visited)
            {
                if (p.Supplies || p.Caravan) g.Add(Inheritance.Core.HubKey.Powers, p.Caravan ? (ja ? "都市に到着したら地区に入る" : "Enter the district when your caravan arrives") : (ja ? "訪問先を選び、キャラバンを編成する" : "Choose a city and form a caravan"));
            }
            else
            {
                if (!p.Quest) g.Add(Inheritance.Core.HubKey.Treaties, ja ? "訪問先の依頼を引き受け、必要な品を届ける" : "Accept a local request and deliver the goods");
                else if (!p.Treaty) g.Add(Inheritance.Core.HubKey.Treaties, ja ? "譲歩の条件と費用を確認して協定を結ぶ" : "Review the costs and sign a concession agreement");
                else g.Add(Inheritance.Core.HubKey.Goals, ja ? "独立建国、6国連合、《この星の家》の進捗を見比べる" : "Compare independence, the six-nation union and A Home on This World");
            }
            return g;
        }
    }

    internal enum NewsKind11 { Caravan, Border, Relief }
    internal sealed class News11
    {
        internal readonly NewsKind11 Kind;
        internal readonly string Origin, Destination, Text, Mark;
        internal News11(NewsKind11 kind, string a, string b)
        {
            Kind = kind; Origin = a; Destination = b;
            string from = Nations11.Names[Nations11.CityNation(a)];
            string to = Nations11.Names[Nations11.CityNation(b)];
            if (kind == NewsKind11.Relief)
            {
                Mark = "救援"; Text = to + "の都市を還元群が包囲。" + from + "に救援を要請。";
            }
            else if (kind == NewsKind11.Border)
            {
                Mark = "国境"; Text = from + "と" + to + "の国境で小競り合いが発生。";
            }
            else
            {
                Mark = "商隊"; Text = from + "から" + to + "へ特産品を運ぶ商隊が出発。";
            }
        }
    }

    internal static class SixNationActivity11
    {
        // Five rounds cover all fifteen pairs. Use the same bulletin for both the map and the gazette.
        internal static List<News11> ForDay(int day, Func<string, string, int> relation, IEnumerable<string> sieges)
        {
            if (day < 1 || relation == null || sieges == null) throw new ArgumentException();
            var news = new List<News11>();
            var blocked = new HashSet<string>();
            foreach (string city in sieges)
            {
                int i = Nations11.CityNation(city);
                if (i < 0 || !blocked.Add(city)) continue;
                int ally = -1, best = Int32.MinValue;
                for (int j = 0; j < 6; j++)
                {
                    if (i == j) continue;
                    int value = relation(Nations11.Keys[i], Nations11.Keys[j]);
                    if (value > best && value >= -20) { best = value; ally = j; }
                }
                if (ally >= 0) news.Add(new News11(NewsKind11.Relief, Nations11.Keys[ally] + "-4", city));
            }
            int round = (day - 1) % 5;
            for (int k = 0; k < 3; k++)
            {
                int i = k == 0 ? 5 : (round + k) % 5;
                int j = (round + 5 - k) % 5;
                if ((day / 5) % 2 == 1) { int t = i; i = j; j = t; }
                string a = Nations11.Keys[i], b = Nations11.Keys[j];
                int score = relation(a, b);
                bool border = score < -20;
                string source = a + (border ? "-1" : "-4");
                string destination = b + (border ? "-1" : "-3");
                if (!blocked.Contains(source) && !blocked.Contains(destination))
                    news.Add(new News11(border ? NewsKind11.Border : NewsKind11.Caravan, source, destination));
            }
            return news;
        }
    }
}
