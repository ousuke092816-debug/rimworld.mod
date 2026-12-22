using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum BalanceTreaty { Trade, Culture, Defense }
    public enum BalanceDecree { TradeCharter, SwarmContainment, HeritageCharter, FrontierRelief }

    public sealed class BalanceDividend
    {
        private readonly int[] stacks;
        internal BalanceDividend(int amount)
        {
            Amount = amount;
            List<int> parts = new List<int>();
            while (amount > 0) { int part = Math.Min(500, amount); parts.Add(part); amount -= part; }
            stacks = parts.ToArray();
        }
        public int Amount { get; private set; }
        public IList<int> Stacks { get { return Array.AsReadOnly(stacks); } }
    }

    public sealed class BalanceCouncilOutcome
    {
        internal BalanceCouncilOutcome(BalanceDecree decree)
        {
            Decree = decree;
            if (decree == BalanceDecree.TradeCharter) { Silver = 320; GoodwillPerNation = 3; }
            if (decree == BalanceDecree.SwarmContainment) { Steel = 60; Components = 2; SiegeSeverityReduction = 1; }
            if (decree == BalanceDecree.HeritageCharter) { GoodwillPerNation = 5; TreatyHope = true; }
            if (decree == BalanceDecree.FrontierRelief) { Medicine = 8; Meals = 12; GoodwillPerNation = 3; }
        }
        public BalanceDecree Decree { get; private set; }
        public int Silver { get; private set; }
        public int GoodwillPerNation { get; private set; }
        public int Steel { get; private set; }
        public int Components { get; private set; }
        public int SiegeSeverityReduction { get; private set; }
        public int Medicine { get; private set; }
        public int Meals { get; private set; }
        public bool TreatyHope { get; private set; }
    }

    // The six slots represent treaties between the player and each named nation.
    // Goods and non-silver council effects are projections; delivery is outside this model.
    public sealed class SixNationTreatyAndCouncilBalanceModel
    {
        private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private readonly int[] initialGoodwill = new int[6];
        private readonly int[] goodwill = new int[6];
        private readonly bool[,] signed = new bool[6, 3];
        private readonly List<BalanceEvent166> events = new List<BalanceEvent166>();
        private readonly long initialSilver;
        private int day, lastDividend = -1, lastCouncil = -1;
        private long silver, dividends, councilSilver, fees;

        public SixNationTreatyAndCouncilBalanceModel(long startingSilver, IEnumerable<int> startingGoodwill)
        {
            if (startingSilver < 0) throw new ArgumentOutOfRangeException("startingSilver");
            if (startingGoodwill == null) throw new ArgumentNullException("startingGoodwill");
            int i = 0;
            foreach (int value in startingGoodwill)
            {
                if (i == 6) throw new ArgumentException("Exactly six goodwill values are required.", "startingGoodwill");
                if (value < -100 || value > 100) throw new ArgumentOutOfRangeException("startingGoodwill");
                initialGoodwill[i] = value; goodwill[i++] = value;
            }
            if (i != 6) throw new ArgumentException("Exactly six goodwill values are required.", "startingGoodwill");
            initialSilver = startingSilver; silver = startingSilver;
        }

        public static IList<string> Nations { get { return Array.AsReadOnly((string[])Names.Clone()); } }
        public int Day { get { return day; } }
        public long Silver { get { return silver; } }
        public long TotalDividendSilver { get { return dividends; } }
        public long TotalCouncilSilver { get { return councilSilver; } }
        public long TotalCharterFees { get { return fees; } }
        public int LastDividendDay { get { return lastDividend; } }
        public int LastCouncilDay { get { return lastCouncil; } }
        public int EventCount { get { return events.Count; } }

        private static int Nation(string name)
        {
            if (name == null) throw new ArgumentNullException("name");
            for (int i = 0; i < Names.Length; i++) if (String.Equals(name, Names[i], StringComparison.Ordinal)) return i;
            throw new ArgumentException("Unknown nation.", "name");
        }
        private static int Treaty(BalanceTreaty treaty)
        {
            int n = (int)treaty;
            if (n < 0 || n >= 3) throw new ArgumentOutOfRangeException("treaty");
            return n;
        }
        private void CheckDay(int value)
        {
            if (value < day) throw new ArgumentOutOfRangeException("value", "Day must be nonnegative and monotonic.");
            if (events.Count >= 100000) throw new InvalidOperationException("Event limit reached.");
        }
        public int Goodwill(string nation) { return goodwill[Nation(nation)]; }
        public bool HasTreaty(string nation, BalanceTreaty treaty) { return signed[Nation(nation), Treaty(treaty)]; }
        public int SignedTreaties
        {
            get { int count = 0; foreach (bool b in signed) if (b) count++; return count; }
        }
        public int TradeTreaties
        {
            get { int count = 0; for (int i = 0; i < 6; i++) if (signed[i, 0]) count++; return count; }
        }
        // Fees apply only when goodwill is below the threshold and the caller opts in.
        public void Sign(string nation, BalanceTreaty treaty, bool payIfNeeded, int onDay)
        {
            int i = Nation(nation), kind = Treaty(treaty); CheckDay(onDay);
            if (signed[i, kind]) throw new InvalidOperationException("Treaty already signed.");
            int[] thresholds = { 25, 40, 60 }, costs = { 120, 150, 220 }, gains = { 5, 8, 10 };
            int cost = goodwill[i] < thresholds[kind] ? costs[kind] : 0;
            if (cost != 0 && !payIfNeeded) throw new InvalidOperationException("Insufficient goodwill.");
            if (silver < cost) throw new InvalidOperationException("Insufficient silver.");
            long newFees = checked(fees + cost);
            signed[i, kind] = true; goodwill[i] = Math.Min(100, goodwill[i] + gains[kind]);
            silver -= cost; fees = newFees; day = onDay;
            events.Add(new BalanceEvent166("sign", onDay, nation, kind, payIfNeeded));
        }
        public BalanceDividend ClaimDividend(int onDay)
        {
            CheckDay(onDay); int count = TradeTreaties;
            if (count == 0) throw new InvalidOperationException("A trade treaty is required.");
            if (lastDividend >= 0 && (long)onDay - lastDividend < 10) throw new InvalidOperationException("Dividend cooldown.");
            int amount = count * 140; long newSilver = checked(silver + amount), newTotal = checked(dividends + amount);
            silver = newSilver; dividends = newTotal; lastDividend = day = onDay;
            events.Add(new BalanceEvent166("dividend", onDay, "", 0, false));
            return new BalanceDividend(amount);
        }
        public BalanceCouncilOutcome Convene(BalanceDecree decree, int onDay)
        {
            int d = (int)decree;
            if (d < 0 || d > 3) throw new ArgumentOutOfRangeException("decree");
            CheckDay(onDay);
            if (lastCouncil >= 0 && (long)onDay - lastCouncil < 15) throw new InvalidOperationException("Council cooldown.");
            BalanceCouncilOutcome outcome = new BalanceCouncilOutcome(decree);
            long newSilver = checked(silver + outcome.Silver), newTotal = checked(councilSilver + outcome.Silver);
            for (int i = 0; i < 6; i++) goodwill[i] = Math.Min(100, goodwill[i] + outcome.GoodwillPerNation);
            silver = newSilver; councilSilver = newTotal; lastCouncil = day = onDay;
            events.Add(new BalanceEvent166("council", onDay, "", d, false));
            return outcome;
        }

        private string Body()
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(text, settings))
            {
                w.WriteStartElement("balance"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("silver", initialSilver.ToString(CultureInfo.InvariantCulture));
                for (int i = 0; i < 6; i++) w.WriteAttributeString("g" + i.ToString(CultureInfo.InvariantCulture), initialGoodwill[i].ToString(CultureInfo.InvariantCulture));
                foreach (BalanceEvent166 e in events)
                {
                    w.WriteStartElement("event"); w.WriteAttributeString("type", e.Type);
                    w.WriteAttributeString("day", e.Day.ToString(CultureInfo.InvariantCulture));
                    if (e.Type == "sign") { w.WriteAttributeString("nation", e.Nation); w.WriteAttributeString("treaty", e.Value.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("pay", e.Pay ? "1" : "0"); }
                    if (e.Type == "council") w.WriteAttributeString("decree", e.Value.ToString(CultureInfo.InvariantCulture));
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return text.ToString();
        }
        private static string Hash(string body)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(body)); StringBuilder s = new StringBuilder(64);
                foreach (byte b in bytes) s.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return s.ToString();
            }
        }
        public string Digest { get { return Hash(Body()); } }
        public string ToXml() { string body = Body(); return "<snapshot digest=\"" + Hash(body) + "\">" + body + "</snapshot>"; }

        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static int Number(string value)
        {
            int n;
            if (!Int32.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n) || n.ToString(CultureInfo.InvariantCulture) != value) throw new FormatException("Invalid integer.");
            return n;
        }
        private static List<XmlElement> Children(XmlElement e)
        {
            List<XmlElement> children = new List<XmlElement>();
            foreach (XmlNode n in e.ChildNodes)
            {
                XmlElement child = n as XmlElement;
                if (child != null) children.Add(child);
                else if (n.NodeType != XmlNodeType.Whitespace && n.NodeType != XmlNodeType.SignificantWhitespace) throw new FormatException("Unexpected content.");
            }
            return children;
        }
        public static SixNationTreatyAndCouncilBalanceModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 16000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 16000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid snapshot.");
            foreach (XmlNode n in doc.ChildNodes) if (n != root && n.NodeType != XmlNodeType.Whitespace && n.NodeType != XmlNodeType.XmlDeclaration) throw new FormatException("Unexpected document content.");
            Attributes(root, "digest"); List<XmlElement> roots = Children(root);
            if (roots.Count != 1 || roots[0].Name != "balance") throw new FormatException("Invalid balance.");
            XmlElement b = roots[0]; Attributes(b, "version", "silver", "g0", "g1", "g2", "g3", "g4", "g5");
            if (b.GetAttribute("version") != "1") throw new FormatException("Invalid version.");
            long start;
            string sv = b.GetAttribute("silver");
            if (!Int64.TryParse(sv, NumberStyles.None, CultureInfo.InvariantCulture, out start) || start.ToString(CultureInfo.InvariantCulture) != sv) throw new FormatException("Invalid silver.");
            int[] initial = new int[6]; for (int i = 0; i < 6; i++) initial[i] = Number(b.GetAttribute("g" + i.ToString(CultureInfo.InvariantCulture)));
            SixNationTreatyAndCouncilBalanceModel model = new SixNationTreatyAndCouncilBalanceModel(start, initial);
            foreach (XmlElement e in Children(b))
            {
                if (e.Name != "event" || Children(e).Count != 0) throw new FormatException("Invalid event.");
                string type = e.GetAttribute("type");
                if (type == "sign")
                {
                    Attributes(e, "type", "day", "nation", "treaty", "pay"); string pay = e.GetAttribute("pay");
                    if (pay != "0" && pay != "1") throw new FormatException("Invalid payment flag.");
                    model.Sign(e.GetAttribute("nation"), (BalanceTreaty)Number(e.GetAttribute("treaty")), pay == "1", Number(e.GetAttribute("day")));
                }
                else if (type == "dividend") { Attributes(e, "type", "day"); model.ClaimDividend(Number(e.GetAttribute("day"))); }
                else if (type == "council") { Attributes(e, "type", "day", "decree"); model.Convene((BalanceDecree)Number(e.GetAttribute("decree")), Number(e.GetAttribute("day"))); }
                else throw new FormatException("Unknown event.");
            }
            if (!String.Equals(root.GetAttribute("digest"), model.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }

    internal sealed class BalanceEvent166
    {
        internal readonly string Type, Nation;
        internal readonly int Day, Value;
        internal readonly bool Pay;
        internal BalanceEvent166(string type, int day, string nation, int value, bool pay) { Type = type; Day = day; Nation = nation; Value = value; Pay = pay; }
    }
}
