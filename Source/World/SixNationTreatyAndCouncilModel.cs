using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum TreatyKind { NonAggression, TradePact, TechExchangeAccord, MutualDefense, Ceasefire }
    public enum CouncilResolution { Aid, Relief, JointDefense }
    public enum CouncilVote { No, Abstain, Yes }

    public sealed class TreatyRecord
    {
        public string NationA { get; internal set; }
        public string NationB { get; internal set; }
        public TreatyKind Kind { get; internal set; }
        public int StartDay { get; internal set; }
        public int EndDay { get; internal set; }
        public bool Breached { get; internal set; }
        public int CooldownUntilDay { get; internal set; }
        public bool IsActive(int day) { return !Breached && day >= StartDay && day < EndDay; }
    }
    public sealed class CouncilResult
    {
        private readonly Dictionary<string, CouncilVote> votes;
        internal CouncilResult(Dictionary<string, CouncilVote> values) { votes = values; }
        public CouncilVote VoteOf(string nation) { return votes[nation]; }
        public int Yes { get { int n = 0; foreach (CouncilVote v in votes.Values) if (v == CouncilVote.Yes) n++; return n; } }
        public int No { get { int n = 0; foreach (CouncilVote v in votes.Values) if (v == CouncilVote.No) n++; return n; } }
        public int Abstain { get { return 6 - Yes - No; } }
        // A majority of all six members must vote, and a majority of those voting must approve.
        public bool Passed { get { return Yes + No >= 4 && Yes > No; } }
    }
    internal sealed class TreatyCouncilEvent
    {
        internal string Kind, A, B, Value;
        internal int Number, Extra, Day;
    }
    internal sealed class TreatyCouncilPair
    {
        internal int Relation, Trust;
        internal bool War;
    }
    public sealed class SixNationTreatyAndCouncilModel
    {
        public const int BreachRelationPenalty = 20;
        public const int BreachTrustPenalty = 30;
        public const int BreachCooldownDays = 30;
        private readonly List<string> nations = new List<string>();
        private readonly Dictionary<string, TreatyCouncilPair> pairs = new Dictionary<string, TreatyCouncilPair>(StringComparer.Ordinal);
        private readonly List<TreatyRecord> treaties = new List<TreatyRecord>();
        private readonly List<TreatyCouncilEvent> events = new List<TreatyCouncilEvent>();
        private int lastDay;
        public SixNationTreatyAndCouncilModel(IEnumerable<string> nationIds)
        {
            if (nationIds == null) throw new ArgumentNullException("nationIds");
            foreach (string id in nationIds) { if (String.IsNullOrWhiteSpace(id) || id != id.Trim() || nations.Contains(id)) throw new ArgumentException("Invalid or duplicate nation"); nations.Add(id); }
            if (nations.Count != 6) throw new ArgumentException("Exactly six nations are required");
            nations.Sort(StringComparer.Ordinal);
            for (int i = 0; i < 6; i++) for (int j = i + 1; j < 6; j++) pairs.Add(Key(nations[i], nations[j]), new TreatyCouncilPair());
        }
        public IList<string> Nations { get { return nations.AsReadOnly(); } }
        public IList<TreatyRecord> Treaties { get { return treaties.AsReadOnly(); } }
        public int CurrentDay { get { return lastDay; } }
        internal IList<TreatyCouncilEvent> Events { get { return events.AsReadOnly(); } }
        private static string Key(string a, string b) { return a.Length.ToString(CultureInfo.InvariantCulture) + ":" + a + b; }
        private TreatyCouncilPair Pair(ref string a, ref string b)
        {
            if (a == null || b == null || a == b || !nations.Contains(a) || !nations.Contains(b)) throw new ArgumentException("Unknown or identical nations");
            if (StringComparer.Ordinal.Compare(a, b) > 0) { string t = a; a = b; b = t; }
            return pairs[Key(a, b)];
        }
        private void CheckDay(int day) { if (day < lastDay) throw new ArgumentOutOfRangeException("day", "Days must be nonnegative and monotonic"); }
        private void Add(string kind, string a, string b, string value, int number, int extra, int day)
        { events.Add(new TreatyCouncilEvent { Kind = kind, A = a, B = b, Value = value, Number = number, Extra = extra, Day = day }); lastDay = day; }
        public int Relation(string a, string b) { return Pair(ref a, ref b).Relation; }
        public int Trust(string a, string b) { return Pair(ref a, ref b).Trust; }
        public bool AtWar(string a, string b) { return Pair(ref a, ref b).War; }
        public void SetRelations(string a, string b, int relation, int trust, int day)
        {
            CheckDay(day); TreatyCouncilPair p = Pair(ref a, ref b);
            if (relation < -100 || relation > 100 || trust < -100 || trust > 100) throw new ArgumentOutOfRangeException("relation");
            p.Relation = relation; p.Trust = trust; Add("relations", a, b, "", relation, trust, day);
        }
        public static int MinimumRelation(TreatyKind kind)
        {
            switch (kind) { case TreatyKind.NonAggression: return 0; case TreatyKind.TradePact: return 20; case TreatyKind.TechExchangeAccord: return 40; case TreatyKind.MutualDefense: return 60; case TreatyKind.Ceasefire: return -100; default: throw new ArgumentOutOfRangeException("kind"); }
        }
        public void SetWar(string a, string b, bool war, int day)
        {
            CheckDay(day); TreatyCouncilPair p = Pair(ref a, ref b);
            if (war) foreach (TreatyRecord t in treaties) if (t.NationA == a && t.NationB == b && t.IsActive(day)) throw new InvalidOperationException("An active treaty prevents war; breach it first");
            p.War = war; Add("war", a, b, "", war ? 1 : 0, 0, day);
        }
        public TreatyRecord SignTreaty(string a, string b, TreatyKind kind, int durationDays, int day)
        {
            CheckDay(day); TreatyCouncilPair p = Pair(ref a, ref b); int threshold = MinimumRelation(kind);
            if (durationDays <= 0) throw new ArgumentOutOfRangeException("durationDays");
            int end = checked(day + durationDays);
            if (p.Relation < threshold) throw new InvalidOperationException("Insufficient relation");
            if (p.War && kind != TreatyKind.Ceasefire) throw new InvalidOperationException("Treaty cannot be signed during war");
            foreach (TreatyRecord t in treaties) if (t.NationA == a && t.NationB == b && t.Kind == kind && (t.IsActive(day) || day < t.CooldownUntilDay)) throw new InvalidOperationException("Treaty active or in breach cooldown");
            TreatyRecord record = new TreatyRecord { NationA = a, NationB = b, Kind = kind, StartDay = day, EndDay = end };
            treaties.Add(record); if (kind == TreatyKind.Ceasefire) p.War = false;
            Add("sign", a, b, kind.ToString(), durationDays, 0, day); return record;
        }
        public void BreachTreaty(string a, string b, TreatyKind kind, int day)
        {
            CheckDay(day); TreatyCouncilPair p = Pair(ref a, ref b); MinimumRelation(kind);
            TreatyRecord found = null; foreach (TreatyRecord t in treaties) if (t.NationA == a && t.NationB == b && t.Kind == kind && t.IsActive(day)) found = t;
            if (found == null) throw new InvalidOperationException("No active treaty");
            int cooldown = checked(day + BreachCooldownDays); found.Breached = true; found.CooldownUntilDay = cooldown;
            p.Relation = Math.Max(-100, p.Relation - BreachRelationPenalty); p.Trust = Math.Max(-100, p.Trust - BreachTrustPenalty);
            Add("breach", a, b, kind.ToString(), 0, 0, day);
        }
        // Each member's relation to the beneficiary, the shared threat (0..1000), and
        // the member's occupied cities determine a reproducible vote. These are model policy values.
        public CouncilResult Propose(CouncilResolution resolution, string proposer, string beneficiary, int threat, IDictionary<string, int> occupiedCities, int day)
        {
            CheckDay(day); if (!Enum.IsDefined(typeof(CouncilResolution), resolution)) throw new ArgumentOutOfRangeException("resolution");
            if (!nations.Contains(proposer) || !nations.Contains(beneficiary)) throw new ArgumentException("Unknown nation");
            if (threat < 0 || threat > 1000 || occupiedCities == null || occupiedCities.Count != 6) throw new ArgumentException("Invalid council inputs");
            Dictionary<string, CouncilVote> votes = new Dictionary<string, CouncilVote>(StringComparer.Ordinal); StringBuilder counts = new StringBuilder();
            foreach (string nation in nations)
            {
                int occupied; if (!occupiedCities.TryGetValue(nation, out occupied) || occupied < 0 || occupied > 1000000) throw new ArgumentException("Invalid occupied city count");
                if (counts.Length != 0) counts.Append(','); counts.Append(occupied.ToString(CultureInfo.InvariantCulture));
                int relation = nation == beneficiary ? 100 : Relation(nation, beneficiary);
                long score = relation + threat / 10 + Math.Min(occupied, 20) * 10;
                votes.Add(nation, score >= 60 ? CouncilVote.Yes : score < 0 ? CouncilVote.No : CouncilVote.Abstain);
            }
            Add("proposal", proposer, beneficiary, resolution.ToString() + ":" + counts.ToString(), threat, 0, day); return new CouncilResult(votes);
        }
        public string StateDigest { get { return SixNationTreatyCouncilXmlCodec.Digest(this); } }
    }

    public static class SixNationTreatyCouncilXmlCodec
    {
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Payload(SixNationTreatyAndCouncilModel model)
        {
            StringBuilder s = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false };
            using (XmlWriter w = XmlWriter.Create(s, settings))
            {
                w.WriteStartElement("state"); w.WriteAttributeString("version", "1");
                foreach (string n in model.Nations) { w.WriteStartElement("nation"); w.WriteAttributeString("id", n); w.WriteEndElement(); }
                foreach (TreatyCouncilEvent e in model.Events)
                {
                    w.WriteStartElement("event"); w.WriteAttributeString("kind", e.Kind); w.WriteAttributeString("a", e.A); w.WriteAttributeString("b", e.B); w.WriteAttributeString("value", e.Value); w.WriteAttributeString("number", Number(e.Number)); w.WriteAttributeString("extra", Number(e.Extra)); w.WriteAttributeString("day", Number(e.Day)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return s.ToString();
        }
        internal static string Digest(SixNationTreatyAndCouncilModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            using (SHA256 hash = SHA256.Create()) { byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(Payload(model))); StringBuilder s = new StringBuilder(); foreach (byte b in bytes) s.Append(b.ToString("x2", CultureInfo.InvariantCulture)); return s.ToString(); }
        }
        public static string Serialize(SixNationTreatyAndCouncilModel model)
        {
            string payload = Payload(model); return "<SixNationTreatyCouncil digest=\"" + Digest(model) + "\">" + payload + "</SixNationTreatyCouncil>";
        }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.NamespaceURI.Length != 0 || e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes or namespace");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute " + name);
        }
        private static int Int(string value) { int n; if (!Int32.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n) || Number(n) != value) throw new FormatException("Invalid integer"); return n; }
        private static T EnumValue<T>(string value) where T : struct
        { T result; if (!Enum.TryParse<T>(value, false, out result) || !Enum.IsDefined(typeof(T), result) || result.ToString() != value) throw new FormatException("Invalid enum"); return result; }
        public static SixNationTreatyAndCouncilModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreWhitespace = true, MaxCharactersInDocument = 4000000 };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "SixNationTreatyCouncil") throw new FormatException("Invalid root"); Attributes(root, "digest");
            if (doc.ChildNodes.Count != 1 || root.ChildNodes.Count != 1) throw new FormatException("Unexpected document content");
            XmlElement state = root.FirstChild as XmlElement; if (state == null || state.Name != "state") throw new FormatException("Missing state"); Attributes(state, "version"); if (state.GetAttribute("version") != "1") throw new FormatException("Unknown version");
            List<string> nations = new List<string>(); List<XmlElement> records = new List<XmlElement>(); bool started = false;
            foreach (XmlNode node in state.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.HasChildNodes) throw new FormatException("Unexpected state content");
                if (e.Name == "nation" && !started) { Attributes(e, "id"); nations.Add(e.GetAttribute("id")); }
                else if (e.Name == "event") { started = true; Attributes(e, "kind", "a", "b", "value", "number", "extra", "day"); records.Add(e); }
                else throw new FormatException("Unexpected state element");
            }
            SixNationTreatyAndCouncilModel model = new SixNationTreatyAndCouncilModel(nations);
            foreach (XmlElement e in records)
            {
                string kind = e.GetAttribute("kind"), a = e.GetAttribute("a"), b = e.GetAttribute("b"), value = e.GetAttribute("value"); int n = Int(e.GetAttribute("number")), x = Int(e.GetAttribute("extra")), day = Int(e.GetAttribute("day"));
                if (kind == "relations" && value == "") model.SetRelations(a, b, n, x, day);
                else if (kind == "war" && value == "" && x == 0 && (n == 0 || n == 1)) model.SetWar(a, b, n == 1, day);
                else if (kind == "sign" && x == 0) model.SignTreaty(a, b, EnumValue<TreatyKind>(value), n, day);
                else if (kind == "breach" && n == 0 && x == 0) model.BreachTreaty(a, b, EnumValue<TreatyKind>(value), day);
                else if (kind == "proposal" && x == 0)
                {
                    string[] parts = value.Split(':'); if (parts.Length != 2) throw new FormatException("Invalid proposal"); string[] counts = parts[1].Split(','); if (counts.Length != 6) throw new FormatException("Invalid counts");
                    Dictionary<string, int> occupied = new Dictionary<string, int>(StringComparer.Ordinal); for (int i = 0; i < 6; i++) occupied.Add(model.Nations[i], Int(counts[i]));
                    model.Propose(EnumValue<CouncilResolution>(parts[0]), a, b, n, occupied, day);
                }
                else throw new FormatException("Invalid event");
            }
            if (root.GetAttribute("digest") != Digest(model) || state.OuterXml != Payload(model)) throw new FormatException("State digest or canonical form mismatch");
            return model;
        }
    }
}
