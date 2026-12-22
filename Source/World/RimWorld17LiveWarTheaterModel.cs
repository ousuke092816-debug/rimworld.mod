using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;

namespace Inheritance.World
{
    public enum TheaterPartyKind
    {
        Warband = 0, Trader = 1, Scout = 2, ReliefForce = 3, SwarmColumn = 4, Envoy = 5, BanditRaider = 6
    }

    public sealed class TheaterPartyRecord
    {
        public int Id;
        public TheaterPartyKind Kind;
        public int NationIndex, TargetNationIndex = -1;
        public int OriginTile, CurrentTile, NextTile = -1, DestinationTile;
        public int CombatPower;
        public float SegmentProgress, TilesPerDay;
        public bool PlayerRequested;
        public int CreatedDay;
        public string LabelJa = String.Empty, LabelEn = String.Empty;
        public List<int> RouteTiles = new List<int>();
        // Index of the next waypoint. Accept routes both with and without the origin.
        public int RouteCursor;

        public int RemainingSteps()
        {
            return RouteTiles == null ? 0 : Math.Max(0, RouteTiles.Count - RouteCursor);
        }
    }

    public sealed class SettlementGarrisonRecord
    {
        public int Tile, NationIndex, CombatPower, MaxPower, LastUpdateDay;
    }

    public sealed class WarExhaustionRecord
    {
        public int NationA, NationB, Exhaustion;
        public bool ActiveWar;
    }

    public struct TheaterSiegeOutcome
    {
        public readonly bool AttackerWon;
        public readonly int RemainingAttackerPower, RemainingDefenderPower, ExhaustionGain;

        public TheaterSiegeOutcome(bool won, int attackers, int defenders, int gain)
        {
            AttackerWon = won;
            RemainingAttackerPower = attackers;
            RemainingDefenderPower = defenders;
            ExhaustionGain = gain;
        }
    }

    public sealed class LiveWarTheaterModel
    {
        public const int MaxActiveParties = 24;
        public const int MaxPartiesPerNation = 3;
        public const int MaxSwarmColumns = 4;
        public const int MaxBanditRaiders = 3;
        private const int LogLimit = 30;

        public List<TheaterPartyRecord> Parties { get; private set; }
        public Dictionary<int, SettlementGarrisonRecord> Garrisons { get; private set; }
        public List<WarExhaustionRecord> ExhaustionPairs { get; private set; }
        public List<string> ChronicleLog { get; private set; }
        public int CoalitionEndDay { get; set; }
        public int NextPartyId { get; set; }

        public LiveWarTheaterModel()
        {
            Parties = new List<TheaterPartyRecord>();
            Garrisons = new Dictionary<int, SettlementGarrisonRecord>();
            ExhaustionPairs = new List<WarExhaustionRecord>();
            ChronicleLog = new List<string>();
            NextPartyId = 1;
        }

        public static int DefaultGarrisonForRank(CityRank rank)
        {
            switch (rank)
            {
                case CityRank.Capital: return 3200;
                case CityRank.Major: return 2000;
                case CityRank.Regional: return 1100;
                case CityRank.Delegated: return 900;
                case CityRank.Player: return 1200;
                default: return 600;
            }
        }

        public SettlementGarrisonRecord GetOrCreateGarrison(int tile, int nationIndex, CityRank rank, int day)
        {
            SettlementGarrisonRecord g;
            int max = DefaultGarrisonForRank(rank);
            if (!Garrisons.TryGetValue(tile, out g))
            {
                g = new SettlementGarrisonRecord { Tile = tile, NationIndex = nationIndex,
                    CombatPower = max, MaxPower = max, LastUpdateDay = day };
                Garrisons.Add(tile, g);
            }
            else if (g.NationIndex != nationIndex || g.MaxPower != max)
            {
                g.NationIndex = nationIndex;
                g.MaxPower = max;
                g.CombatPower = Math.Min(max, g.CombatPower);
                g.LastUpdateDay = day;
            }
            return g;
        }

        public bool CanLaunchParty(int nationIndex, TheaterPartyKind kind)
        {
            if (nationIndex < 0 || nationIndex > 7 || Parties.Count >= MaxActiveParties ||
                kind < TheaterPartyKind.Warband || kind > TheaterPartyKind.BanditRaider) return false;
            int cap = nationIndex == 6 ? MaxSwarmColumns : nationIndex == 7 ? MaxBanditRaiders : MaxPartiesPerNation;
            int count = 0;
            foreach (TheaterPartyRecord p in Parties)
                if (p.NationIndex == nationIndex && ++count >= cap) return false;
            return true;
        }

        public TheaterPartyRecord TryLaunchParty(TheaterPartyKind kind, int nationIndex, int targetNationIndex,
            int originTile, int destinationTile, int power, float tilesPerDay, bool playerRequested, int day,
            string labelJa, string labelEn, List<int> routeTiles)
        {
            if (!CanLaunchParty(nationIndex, kind) || targetNationIndex < -1 || targetNationIndex > 7 ||
                power <= 0 || !(tilesPerDay > 0) || Single.IsInfinity(tilesPerDay)) return null;
            var p = new TheaterPartyRecord {
                Id = NextPartyId++, Kind = kind, NationIndex = nationIndex, TargetNationIndex = targetNationIndex,
                OriginTile = originTile, CurrentTile = originTile, DestinationTile = destinationTile,
                CombatPower = power, TilesPerDay = tilesPerDay, PlayerRequested = playerRequested, CreatedDay = day,
                LabelJa = labelJa ?? String.Empty, LabelEn = labelEn ?? String.Empty
            };
            if (routeTiles != null) p.RouteTiles.AddRange(routeTiles);
            if (p.RouteTiles.Count > 0 && p.RouteTiles[0] == originTile) p.RouteCursor++;
            if (p.RemainingSteps() > 0) p.NextTile = p.RouteTiles[p.RouteCursor];

            SettlementGarrisonRecord origin;
            if ((kind == TheaterPartyKind.Warband || kind == TheaterPartyKind.ReliefForce) &&
                Garrisons.TryGetValue(originTile, out origin))
            {
                origin.CombatPower = Math.Max(250, origin.CombatPower - (int)(power * 45L / 100));
                origin.LastUpdateDay = day;
            }
            Parties.Add(p);
            return p;
        }

        // Seeded local rolls keep simulation independent of the game's shared random stream.
        public static TheaterSiegeOutcome ResolveSiege(int attackerPower, int defenderPower, int seed)
        {
            int attack = Math.Max(0, attackerPower), defense = Math.Max(0, defenderPower);
            Random rng = new Random(seed);
            long a = attack * (long)rng.Next(85, 116);
            long b = defense * (long)rng.Next(85, 116);
            bool won = a > b;
            int winner = won ? attack : defense;
            int loser = won ? defense : attack;
            int survivors = winner == 0 ? 0 : Math.Max(1, winner - (int)(loser * 3L / 4));
            int gain = (int)Math.Min(30L, 5L + ((long)attack + defense - survivors) / 100);
            return new TheaterSiegeOutcome(won, won ? survivors : 0, won ? 0 : survivors, gain);
        }

        public int ResolveFieldClash(TheaterPartyRecord a, TheaterPartyRecord b, int seed)
        {
            TheaterSiegeOutcome result = ResolveSiege(a.CombatPower, b.CombatPower, seed);
            a.CombatPower = result.RemainingAttackerPower;
            b.CombatPower = result.RemainingDefenderPower;
            return result.AttackerWon ? a.Id : b.Id;
        }

        private WarExhaustionRecord Pair(int a, int b)
        {
            int first = Math.Min(a, b), second = Math.Max(a, b);
            foreach (WarExhaustionRecord pair in ExhaustionPairs)
                if (pair.NationA == first && pair.NationB == second) return pair;
            return null;
        }

        public int GetWarExhaustion(int a, int b)
        {
            WarExhaustionRecord pair = Pair(a, b);
            return pair == null ? 0 : pair.Exhaustion;
        }

        public void AddWarExhaustion(int a, int b, int delta, bool activeWar)
        {
            if (a == b || a < 0 || b < 0 || a > 7 || b > 7) return;
            WarExhaustionRecord pair = Pair(a, b);
            if (pair == null)
            {
                pair = new WarExhaustionRecord { NationA = Math.Min(a, b), NationB = Math.Max(a, b) };
                ExhaustionPairs.Add(pair);
            }
            pair.Exhaustion = (int)Math.Max(0L, Math.Min(100L, (long)pair.Exhaustion + delta));
            pair.ActiveWar = activeWar;
        }

        public int MediateCeasefire(int a, int b)
        {
            if (a == b) return 0;
            WarExhaustionRecord pair = Pair(a, b);
            if (pair != null)
            {
                pair.ActiveWar = false;
                pair.Exhaustion = 0;
            }
            return Parties.RemoveAll(delegate(TheaterPartyRecord p) {
                return p.Kind == TheaterPartyKind.Warband &&
                    ((p.NationIndex == a && p.TargetNationIndex == b) ||
                     (p.NationIndex == b && p.TargetNationIndex == a));
            });
        }

        public int ActivateCoalitionTruce(int currentDay, int durationDays)
        {
            CoalitionEndDay = Math.Max(CoalitionEndDay, currentDay + durationDays);
            return Parties.RemoveAll(delegate(TheaterPartyRecord p) {
                return p.Kind == TheaterPartyKind.Warband && p.NationIndex < 6 &&
                    p.TargetNationIndex >= 0 && p.TargetNationIndex < 6 && p.TargetNationIndex != p.NationIndex;
            });
        }

        public bool IsCoalitionActive(int currentDay) { return currentDay < CoalitionEndDay; }

        public void AddLog(string entry)
        {
            if (String.IsNullOrEmpty(entry)) return;
            ChronicleLog.Insert(0, entry);
            if (ChronicleLog.Count > LogLimit) ChronicleLog.RemoveRange(LogLimit, ChronicleLog.Count - LogLimit);
        }

        private static XmlElement Append(XmlElement parent, string name)
        {
            XmlElement node = parent.OwnerDocument.CreateElement(name);
            parent.AppendChild(node);
            return node;
        }

        private static void Put(XmlElement node, string key, int value)
        {
            node.SetAttribute(key, XmlConvert.ToString(value));
        }

        public string ToXml()
        {
            var doc = new XmlDocument { XmlResolver = null };
            XmlElement root = doc.CreateElement("Theater");
            doc.AppendChild(root);
            Put(root, "next", NextPartyId);
            Put(root, "coalitionEnd", CoalitionEndDay);
            foreach (TheaterPartyRecord p in Parties)
            {
                XmlElement e = Append(root, "Party");
                Put(e, "id", p.Id);
                Put(e, "kind", (int)p.Kind);
                Put(e, "nation", p.NationIndex);
                Put(e, "target", p.TargetNationIndex);
                Put(e, "origin", p.OriginTile);
                Put(e, "tile", p.CurrentTile);
                Put(e, "next", p.NextTile);
                Put(e, "destination", p.DestinationTile);
                Put(e, "power", p.CombatPower);
                Put(e, "day", p.CreatedDay);
                Put(e, "cursor", p.RouteCursor);
                e.SetAttribute("progress", XmlConvert.ToString(p.SegmentProgress));
                e.SetAttribute("speed", XmlConvert.ToString(p.TilesPerDay));
                e.SetAttribute("requested", XmlConvert.ToString(p.PlayerRequested));
                e.SetAttribute("ja", p.LabelJa);
                e.SetAttribute("en", p.LabelEn);
                e.InnerText = String.Join(",", p.RouteTiles.ConvertAll<string>(XmlConvert.ToString).ToArray());
            }
            var tiles = new List<int>(Garrisons.Keys);
            tiles.Sort();
            foreach (int tile in tiles)
            {
                SettlementGarrisonRecord g = Garrisons[tile];
                XmlElement e = Append(root, "Garrison");
                Put(e, "tile", g.Tile);
                Put(e, "nation", g.NationIndex);
                Put(e, "power", g.CombatPower);
                Put(e, "max", g.MaxPower);
                Put(e, "day", g.LastUpdateDay);
            }
            foreach (WarExhaustionRecord pair in ExhaustionPairs)
            {
                XmlElement e = Append(root, "War");
                Put(e, "a", pair.NationA);
                Put(e, "b", pair.NationB);
                Put(e, "exhaustion", pair.Exhaustion);
                e.SetAttribute("active", XmlConvert.ToString(pair.ActiveWar));
            }
            foreach (string entry in ChronicleLog) Append(root, "Log").InnerText = entry;
            return doc.OuterXml;
        }

        private static int ReadInt(XmlElement node, string key)
        {
            int value;
            if (!Int32.TryParse(node.GetAttribute(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
                throw new XmlException("Invalid theater attribute " + key);
            return value;
        }

        private static TheaterPartyRecord ReadParty(XmlElement e)
        {
            var p = new TheaterPartyRecord {
                Id = ReadInt(e, "id"), Kind = (TheaterPartyKind)ReadInt(e, "kind"),
                NationIndex = ReadInt(e, "nation"), TargetNationIndex = ReadInt(e, "target"),
                OriginTile = ReadInt(e, "origin"), CurrentTile = ReadInt(e, "tile"), NextTile = ReadInt(e, "next"),
                DestinationTile = ReadInt(e, "destination"), CombatPower = ReadInt(e, "power"),
                CreatedDay = ReadInt(e, "day"), RouteCursor = ReadInt(e, "cursor"),
                SegmentProgress = XmlConvert.ToSingle(e.GetAttribute("progress")),
                TilesPerDay = XmlConvert.ToSingle(e.GetAttribute("speed")),
                PlayerRequested = XmlConvert.ToBoolean(e.GetAttribute("requested")),
                LabelJa = e.GetAttribute("ja"), LabelEn = e.GetAttribute("en")
            };
            if (e.InnerText.Length != 0)
                foreach (string tile in e.InnerText.Split(',')) p.RouteTiles.Add(XmlConvert.ToInt32(tile));
            if (p.Id < 1 || p.Id == Int32.MaxValue || p.TargetNationIndex < -1 || p.TargetNationIndex > 7 ||
                p.RouteCursor < 0 || p.RouteCursor > p.RouteTiles.Count || !(p.TilesPerDay > 0) ||
                Single.IsInfinity(p.TilesPerDay) || !(p.SegmentProgress >= 0 && p.SegmentProgress < 1))
                throw new XmlException("Invalid theater party.");
            return p;
        }

        public static LiveWarTheaterModel FromXml(string xml)
        {
            var model = new LiveWarTheaterModel();
            if (String.IsNullOrWhiteSpace(xml)) return model;
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null,
                MaxCharactersInDocument = 8388608, IgnoreComments = true };
            var doc = new XmlDocument { XmlResolver = null };
            using (var reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "Theater") throw new XmlException("Missing theater root.");
            model.NextPartyId = Math.Max(1, ReadInt(root, "next"));
            model.CoalitionEndDay = ReadInt(root, "coalitionEnd");
            var ids = new HashSet<int>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null) continue;
                switch (e.Name)
                {
                    case "Party":
                        TheaterPartyRecord p = ReadParty(e);
                        if (!model.CanLaunchParty(p.NationIndex, p.Kind) || !ids.Add(p.Id))
                            throw new XmlException("Invalid theater roster.");
                        model.Parties.Add(p);
                        model.NextPartyId = Math.Max(model.NextPartyId, p.Id + 1);
                        break;
                    case "Garrison":
                        var g = new SettlementGarrisonRecord { Tile = ReadInt(e, "tile"), NationIndex = ReadInt(e, "nation"),
                            CombatPower = ReadInt(e, "power"), MaxPower = ReadInt(e, "max"), LastUpdateDay = ReadInt(e, "day") };
                        model.Garrisons[g.Tile] = g;
                        break;
                    case "War":
                        model.AddWarExhaustion(ReadInt(e, "a"), ReadInt(e, "b"), ReadInt(e, "exhaustion"),
                            XmlConvert.ToBoolean(e.GetAttribute("active")));
                        break;
                    case "Log":
                        if (model.ChronicleLog.Count < LogLimit) model.ChronicleLog.Add(e.InnerText);
                        break;
                }
            }
            return model;
        }
    }
}
