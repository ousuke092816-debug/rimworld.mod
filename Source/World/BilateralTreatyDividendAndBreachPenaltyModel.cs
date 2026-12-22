using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum BilateralTreatyType { TradeCompact, CulturalFellowship, MutualDefensePact }

    // A detached policy model: a breach starts war, and ceasefire and restoration are
    // separate actions. Penalties are retained after restoration. No delivery is implied.
    public sealed class BilateralTreatyDividendAndBreachPenaltyModel
    {
        public const int DividendIntervalDays = 10;
        public const int SilverPerTradeCompact = 140;
        public const int SilverStackLimit = 500;
        public const int BreachRelationPenalty = 20;
        public const int BreachTrustPenalty = 30;
        public const int BreachCooldownDays = 30;
        private static readonly string[] NationNames = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Goods = { "INH_Good_StarmoundTablet", "INH_Good_IrontreeSap", "INH_Good_ForgeIron", "INH_Good_WhitecrownTextile", "INH_Good_TideringSalt", "INH_Good_SkymarkLens" };
        private readonly List<string> dlc;
        private readonly List<Event> events;
        private readonly int[,] slots = new int[6, 3]; // 0 unsigned, 1 signed, 2 breached
        private readonly int[,] cooldown = new int[6, 3];
        private readonly bool[] war = new bool[6];
        private readonly int[] relation = new int[6];
        private readonly int[] trust = new int[6];
        private int day;
        private int lastDividend = -1;
        private int dividendClaims;

        private sealed class Event
        {
            internal readonly string Action;
            internal readonly int Nation, Kind, Day;
            internal Event(string action, int nation, int kind, int dayValue)
            { Action = action; Nation = nation; Kind = kind; Day = dayValue; }
        }

        public BilateralTreatyDividendAndBreachPenaltyModel(IEnumerable<string> enabledDlc)
        {
            if (enabledDlc == null) throw new ArgumentNullException("enabledDlc");
            dlc = new List<string>(); events = new List<Event>();
            foreach (string pack in enabledDlc)
            {
                if (pack == null) throw new ArgumentNullException("enabledDlc");
                if (pack != "Royalty" && pack != "Ideology" && pack != "Biotech" && pack != "Odyssey") throw new ArgumentException("Unsupported DLC.", "enabledDlc");
                if (dlc.Contains(pack)) throw new ArgumentException("Duplicate DLC.", "enabledDlc");
                dlc.Add(pack);
            }
            dlc.Sort(StringComparer.Ordinal);
        }

        private BilateralTreatyDividendAndBreachPenaltyModel(BilateralTreatyDividendAndBreachPenaltyModel source)
        {
            dlc = new List<string>(source.dlc); events = new List<Event>(source.events);
            Array.Copy(source.slots, slots, source.slots.Length); Array.Copy(source.cooldown, cooldown, source.cooldown.Length);
            Array.Copy(source.war, war, 6); Array.Copy(source.relation, relation, 6); Array.Copy(source.trust, trust, 6);
            day = source.day; lastDividend = source.lastDividend; dividendClaims = source.dividendClaims;
        }

        public int Day { get { return day; } }
        public int LastDividendDay { get { return lastDividend; } }
        public int DividendClaims { get { return dividendClaims; } }
        public ReadOnlyCollection<string> Dlc { get { return dlc.AsReadOnly(); } }
        public static ReadOnlyCollection<string> Nations { get { return Array.AsReadOnly(NationNames); } }
        private static int Nation(string nation)
        {
            if (nation == null) throw new ArgumentNullException("nation");
            for (int i = 0; i < NationNames.Length; i++) if (nation == NationNames[i]) return i;
            throw new ArgumentException("Unknown nation.", "nation");
        }
        private static int Kind(BilateralTreatyType kind)
        {
            int n = (int)kind; if (n < 0 || n >= 3) throw new ArgumentOutOfRangeException("kind"); return n;
        }
        public bool IsSigned(string nation, BilateralTreatyType kind) { return slots[Nation(nation), Kind(kind)] == 1; }
        public bool IsBreached(string nation, BilateralTreatyType kind) { return slots[Nation(nation), Kind(kind)] == 2; }
        public bool IsActive(string nation, BilateralTreatyType kind) { int n = Nation(nation); return slots[n, Kind(kind)] == 1 && !war[n]; }
        public bool AtWar(string nation) { return war[Nation(nation)]; }
        public int Relation(string nation) { return relation[Nation(nation)]; }
        public int Trust(string nation) { return trust[Nation(nation)]; }
        public int CooldownUntilDay(string nation, BilateralTreatyType kind) { return cooldown[Nation(nation), Kind(kind)]; }
        public int ActiveTradeCompacts
        {
            get { int count = 0; for (int i = 0; i < 6; i++) if (!war[i] && slots[i, 0] == 1) count++; return count; }
        }
        public bool CanClaimDividend(int onDay)
        {
            if (onDay < day) throw new ArgumentOutOfRangeException("onDay");
            return ActiveTradeCompacts > 0 && (lastDividend < 0 || (long)onDay - lastDividend >= DividendIntervalDays);
        }
        public ReadOnlyCollection<int> DividendSilverStacks(int onDay)
        {
            if (!CanClaimDividend(onDay)) throw new InvalidOperationException("Dividend is not available.");
            List<int> result = new List<int>(); int remaining = ActiveTradeCompacts * SilverPerTradeCompact;
            while (remaining > 0) { int part = Math.Min(SilverStackLimit, remaining); result.Add(part); remaining -= part; }
            return result.AsReadOnly();
        }
        public ReadOnlyCollection<string> DividendSpecialtyGoods(int onDay)
        {
            if (!CanClaimDividend(onDay)) throw new InvalidOperationException("Dividend is not available.");
            List<string> result = new List<string>();
            for (int i = 0; i < 6; i++) if (!war[i] && slots[i, 0] == 1) result.Add(Goods[i]);
            return result.AsReadOnly();
        }
        public BilateralTreatyDividendAndBreachPenaltyModel Sign(string nation, BilateralTreatyType kind, int onDay) { return Next("sign", Nation(nation), Kind(kind), onDay); }
        public BilateralTreatyDividendAndBreachPenaltyModel Breach(string nation, BilateralTreatyType kind, int onDay) { return Next("breach", Nation(nation), Kind(kind), onDay); }
        public BilateralTreatyDividendAndBreachPenaltyModel Ceasefire(string nation, int onDay) { return Next("ceasefire", Nation(nation), -1, onDay); }
        public BilateralTreatyDividendAndBreachPenaltyModel Restore(string nation, BilateralTreatyType kind, int onDay) { return Next("restore", Nation(nation), Kind(kind), onDay); }
        public BilateralTreatyDividendAndBreachPenaltyModel ClaimDividend(int onDay) { return Next("claim", -1, -1, onDay); }

        private BilateralTreatyDividendAndBreachPenaltyModel Next(string action, int n, int k, int onDay)
        {
            if (onDay < day) throw new ArgumentOutOfRangeException("onDay");
            BilateralTreatyDividendAndBreachPenaltyModel copy = new BilateralTreatyDividendAndBreachPenaltyModel(this);
            if (action == "sign")
            {
                if (war[n] || slots[n, k] != 0) throw new InvalidOperationException("Cannot sign this treaty.");
                copy.slots[n, k] = 1;
            }
            else if (action == "breach")
            {
                if (war[n] || slots[n, k] != 1) throw new InvalidOperationException("No active treaty to breach.");
                copy.cooldown[n, k] = checked(onDay + BreachCooldownDays); copy.slots[n, k] = 2; copy.war[n] = true;
                copy.relation[n] = Math.Max(-100, relation[n] - BreachRelationPenalty); copy.trust[n] = Math.Max(-100, trust[n] - BreachTrustPenalty);
            }
            else if (action == "ceasefire")
            {
                if (!war[n]) throw new InvalidOperationException("No war to end."); copy.war[n] = false;
            }
            else if (action == "restore")
            {
                if (war[n] || slots[n, k] != 2 || onDay < cooldown[n, k]) throw new InvalidOperationException("Treaty cannot yet be restored.");
                copy.slots[n, k] = 1; copy.cooldown[n, k] = 0;
            }
            else if (action == "claim")
            {
                if (!CanClaimDividend(onDay)) throw new InvalidOperationException("Dividend is not available.");
                copy.lastDividend = onDay; copy.dividendClaims = checked(dividendClaims + 1);
            }
            else throw new ArgumentException("Unknown action.");
            copy.day = onDay; copy.events.Add(new Event(action, n, k, onDay)); return copy;
        }

        private static string Number(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder text = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(text, settings))
            {
                w.WriteStartElement("state"); w.WriteAttributeString("version", "1");
                foreach (string pack in dlc) { w.WriteStartElement("dlc"); w.WriteAttributeString("id", pack); w.WriteEndElement(); }
                foreach (Event e in events)
                {
                    w.WriteStartElement("event"); w.WriteAttributeString("action", e.Action);
                    w.WriteAttributeString("nation", Number(e.Nation)); w.WriteAttributeString("kind", Number(e.Kind)); w.WriteAttributeString("day", Number(e.Day)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return text.ToString();
        }
        public string Digest
        {
            get
            {
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder hex = new StringBuilder();
                    foreach (byte b in bytes) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture)); return hex.ToString();
                }
            }
        }
        public string Serialize() { return "<bilateralTreaties digest=\"" + Digest + "\">" + Payload() + "</bilateralTreaties>"; }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.NamespaceURI.Length != 0 || element.Attributes.Count != names.Length) throw new FormatException("Invalid attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static int ParseInt(string value)
        {
            int n; if (!Int32.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n) || Number(n) != value) throw new FormatException("Invalid integer."); return n;
        }
        public static BilateralTreatyDividendAndBreachPenaltyModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "bilateralTreaties" || doc.ChildNodes.Count != 1 || root.ChildNodes.Count != 1) throw new FormatException("Invalid document.");
            Attributes(root, "digest"); XmlElement state = root.FirstChild as XmlElement;
            if (state == null || state.Name != "state") throw new FormatException("Missing state.");
            Attributes(state, "version"); if (state.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<string> packs = new List<string>(); List<XmlElement> records = new List<XmlElement>(); bool seenEvent = false;
            foreach (XmlNode node in state.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.HasChildNodes) throw new FormatException("Invalid state content.");
                if (e.Name == "dlc" && !seenEvent) { Attributes(e, "id"); packs.Add(e.GetAttribute("id")); }
                else if (e.Name == "event") { Attributes(e, "action", "nation", "kind", "day"); seenEvent = true; records.Add(e); }
                else throw new FormatException("Invalid state element.");
            }
            BilateralTreatyDividendAndBreachPenaltyModel model = new BilateralTreatyDividendAndBreachPenaltyModel(packs);
            foreach (XmlElement e in records)
            {
                string action = e.GetAttribute("action"); int n = ParseInt(e.GetAttribute("nation")); int k = ParseInt(e.GetAttribute("kind")); int d = ParseInt(e.GetAttribute("day"));
                if (action == "claim" && n == -1 && k == -1) model = model.ClaimDividend(d);
                else if (action == "ceasefire" && n >= 0 && n < 6 && k == -1) model = model.Ceasefire(NationNames[n], d);
                else if (n >= 0 && n < 6 && k >= 0 && k < 3)
                {
                    if (action == "sign") model = model.Sign(NationNames[n], (BilateralTreatyType)k, d);
                    else if (action == "breach") model = model.Breach(NationNames[n], (BilateralTreatyType)k, d);
                    else if (action == "restore") model = model.Restore(NationNames[n], (BilateralTreatyType)k, d);
                    else throw new FormatException("Invalid action.");
                }
                else throw new FormatException("Invalid event.");
            }
            if (model.Serialize() != xml) throw new FormatException("Digest or canonical form mismatch.");
            return model;
        }
    }
}
