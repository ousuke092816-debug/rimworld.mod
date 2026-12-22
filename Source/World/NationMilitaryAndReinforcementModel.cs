using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    // These profiles and thresholds are planning policy, not native RimWorld rules.
    public enum MilitaryDoctrine { Starmound, Irontree, Forge, Whitecrown, Tidering, Skymark }
    public enum ReinforcementPhase { Prepared, EnRoute, Deployed, Returned, Lost }

    public sealed class MilitaryForce
    {
        public int Infantry { get; private set; }
        public int Ranged { get; private set; }
        public int Heavy { get; private set; }
        public int Scouts { get; private set; }
        public int Engineers { get; private set; }
        public int Total { get { return checked(Infantry + Ranged + Heavy + Scouts + Engineers); } }
        public MilitaryForce(int infantry, int ranged, int heavy, int scouts, int engineers)
        {
            if (infantry < 0 || ranged < 0 || heavy < 0 || scouts < 0 || engineers < 0 ||
                (long)infantry + ranged + heavy + scouts + engineers > 1000000) throw new ArgumentOutOfRangeException("infantry");
            Infantry = infantry; Ranged = ranged; Heavy = heavy; Scouts = scouts; Engineers = engineers;
        }
        internal bool Contains(MilitaryForce b) { return Infantry >= b.Infantry && Ranged >= b.Ranged && Heavy >= b.Heavy && Scouts >= b.Scouts && Engineers >= b.Engineers; }
        internal MilitaryForce Add(MilitaryForce b) { return new MilitaryForce(checked(Infantry + b.Infantry), checked(Ranged + b.Ranged), checked(Heavy + b.Heavy), checked(Scouts + b.Scouts), checked(Engineers + b.Engineers)); }
        internal MilitaryForce Subtract(MilitaryForce b) { if (!Contains(b)) throw new InvalidOperationException("Insufficient force"); return new MilitaryForce(Infantry - b.Infantry, Ranged - b.Ranged, Heavy - b.Heavy, Scouts - b.Scouts, Engineers - b.Engineers); }
        internal string Encode() { return String.Join(",", new string[] { N(Infantry), N(Ranged), N(Heavy), N(Scouts), N(Engineers) }); }
        private static string N(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        internal static MilitaryForce Decode(string text)
        {
            string[] p = text.Split(','); if (p.Length != 5) throw new FormatException("Expected five force counts");
            int[] n = new int[5]; for (int i = 0; i < 5; i++) { if (!Int32.TryParse(p[i], NumberStyles.None, CultureInfo.InvariantCulture, out n[i]) || N(n[i]) != p[i]) throw new FormatException("Invalid force count"); }
            return new MilitaryForce(n[0], n[1], n[2], n[3], n[4]);
        }
        public static MilitaryForce Empty { get { return new MilitaryForce(0, 0, 0, 0, 0); } }
    }
    public sealed class MilitaryCity
    {
        public string Id { get; internal set; }
        public MilitaryDoctrine Nation { get; internal set; }
        public int Tier { get; internal set; }
        public MilitaryForce Capacity { get; internal set; }
        public MilitaryForce Garrison { get; internal set; }
        public int CooldownUntilDay { get; internal set; }
    }
    public sealed class ReinforcementDispatch
    {
        public string Id { get; internal set; }
        public string OriginCityId { get; internal set; }
        public MilitaryDoctrine DestinationNation { get; internal set; }
        public ReinforcementPhase Phase { get; internal set; }
        public MilitaryForce Sent { get; internal set; }
        public MilitaryForce Survivors { get; internal set; }
        public MilitaryForce Casualties { get; internal set; }
    }
    internal sealed class MilitaryEvent
    {
        internal string Kind, A, B, C, Force;
        internal int Day;
    }
    public sealed class NationMilitaryAndReinforcementModel
    {
        public const int HighRelation = 70;
        public const int DispatchCooldownDays = 5;
        private readonly Dictionary<string, MilitaryCity> cities = new Dictionary<string, MilitaryCity>(StringComparer.Ordinal);
        private readonly Dictionary<string, ReinforcementDispatch> dispatches = new Dictionary<string, ReinforcementDispatch>(StringComparer.Ordinal);
        private readonly List<MilitaryEvent> events = new List<MilitaryEvent>();
        private int day;
        public int CurrentDay { get { return day; } }
        public string StateDigest { get { return NationMilitaryXmlCodec.Digest(this); } }
        internal IList<MilitaryEvent> Events { get { return events.AsReadOnly(); } }
        public MilitaryCity City(string id) { MilitaryCity c; if (id == null || !cities.TryGetValue(id, out c)) throw new ArgumentException("Unknown city"); return c; }
        public ReinforcementDispatch Dispatch(string id) { ReinforcementDispatch d; if (id == null || !dispatches.TryGetValue(id, out d)) throw new ArgumentException("Unknown dispatch"); return d; }
        private static void ValidId(string id) { if (String.IsNullOrWhiteSpace(id) || id != id.Trim() || id.Length > 128) throw new ArgumentException("Invalid identifier"); XmlConvert.VerifyXmlChars(id); }
        private static void ValidNation(MilitaryDoctrine nation) { if (!Enum.IsDefined(typeof(MilitaryDoctrine), nation)) throw new ArgumentOutOfRangeException("nation"); }
        private void CheckDay(int value) { if (value < day) throw new ArgumentOutOfRangeException("day"); }
        private void Record(string kind, string a, string b, string c, MilitaryForce force, int when)
        { events.Add(new MilitaryEvent { Kind = kind, A = a, B = b, C = c, Force = force == null ? "" : force.Encode(), Day = when }); day = when; }
        public static MilitaryForce PlannedGarrison(MilitaryDoctrine nation, int tier)
        {
            ValidNation(nation); if (tier < 1 || tier > 4) throw new ArgumentOutOfRangeException("tier");
            int[,] profiles = { { 6, 4, 1, 2, 2 }, { 8, 3, 1, 2, 1 }, { 4, 3, 4, 1, 3 }, { 5, 5, 2, 1, 2 }, { 4, 5, 1, 4, 1 }, { 3, 4, 1, 5, 2 } };
            int i = (int)nation; return new MilitaryForce(profiles[i, 0] * tier, profiles[i, 1] * tier, profiles[i, 2] * tier, profiles[i, 3] * tier, profiles[i, 4] * tier);
        }
        public void AddCity(string id, MilitaryDoctrine nation, int tier, int when)
        {
            CheckDay(when); ValidId(id); MilitaryForce force = PlannedGarrison(nation, tier);
            if (cities.ContainsKey(id)) throw new InvalidOperationException("Duplicate city");
            cities.Add(id, new MilitaryCity { Id = id, Nation = nation, Tier = tier, Capacity = force, Garrison = force });
            Record("city", id, nation.ToString(), tier.ToString(CultureInfo.InvariantCulture), null, when);
        }
        public MilitaryForce NationGarrison(MilitaryDoctrine nation)
        { ValidNation(nation); MilitaryForce total = MilitaryForce.Empty; foreach (MilitaryCity c in cities.Values) if (c.Nation == nation) total = total.Add(c.Garrison); return total; }
        public MilitaryForce NationCapacity(MilitaryDoctrine nation)
        { ValidNation(nation); MilitaryForce total = MilitaryForce.Empty; foreach (MilitaryCity c in cities.Values) if (c.Nation == nation) total = total.Add(c.Capacity); return total; }
        private MilitaryForce Outstanding(string cityId)
        { MilitaryForce total = MilitaryForce.Empty; foreach (ReinforcementDispatch d in dispatches.Values) if (d.OriginCityId == cityId && d.Phase != ReinforcementPhase.Returned && d.Phase != ReinforcementPhase.Lost) total = total.Add(d.Survivors); return total; }
        // Diplomatic inputs must be supplied from an authoritative snapshot at this day.
        public void Prepare(string id, string origin, MilitaryDoctrine destination, MilitaryForce force, bool activeMutualDefense, int relation, bool atWar, int when)
        {
            CheckDay(when); ValidId(id); ValidNation(destination); MilitaryCity city = City(origin);
            if (force == null) throw new ArgumentNullException("force");
            if (relation < -100 || relation > 100) throw new ArgumentOutOfRangeException("relation");
            if (destination == city.Nation || atWar || (!activeMutualDefense && relation < HighRelation)) throw new InvalidOperationException("Reinforcement not authorized");
            if (dispatches.ContainsKey(id) || when < city.CooldownUntilDay || force.Total == 0 || !city.Garrison.Contains(force)) throw new InvalidOperationException("Dispatch unavailable");
            int until = checked(when + DispatchCooldownDays); MilitaryForce remaining = city.Garrison.Subtract(force);
            city.Garrison = remaining; city.CooldownUntilDay = until;
            dispatches.Add(id, new ReinforcementDispatch { Id = id, OriginCityId = origin, DestinationNation = destination, Phase = ReinforcementPhase.Prepared, Sent = force, Survivors = force, Casualties = MilitaryForce.Empty });
            Record("prepare", id, origin, destination.ToString() + ":" + (activeMutualDefense ? "1" : "0") + ":" + relation.ToString(CultureInfo.InvariantCulture) + ":" + (atWar ? "1" : "0"), force, when);
        }
        public void Advance(string id, ReinforcementPhase phase, int when)
        {
            CheckDay(when); ReinforcementDispatch d = Dispatch(id);
            bool valid = (d.Phase == ReinforcementPhase.Prepared && phase == ReinforcementPhase.EnRoute) || (d.Phase == ReinforcementPhase.EnRoute && phase == ReinforcementPhase.Deployed) || (d.Phase == ReinforcementPhase.Deployed && phase == ReinforcementPhase.Returned);
            if (!valid) throw new InvalidOperationException("Invalid dispatch transition");
            if (phase == ReinforcementPhase.Returned) { MilitaryCity city = City(d.OriginCityId); city.Garrison = city.Garrison.Add(d.Survivors); }
            d.Phase = phase; Record("advance", id, phase.ToString(), "", null, when);
        }
        public void BattleCasualties(string id, MilitaryForce casualties, int when)
        {
            CheckDay(when); ReinforcementDispatch d = Dispatch(id);
            if (d.Phase != ReinforcementPhase.Deployed || casualties == null || casualties.Total == 0 || !d.Survivors.Contains(casualties)) throw new InvalidOperationException("Invalid casualties");
            MilitaryForce survivors = d.Survivors.Subtract(casualties); MilitaryForce dead = d.Casualties.Add(casualties);
            d.Survivors = survivors; d.Casualties = dead; if (survivors.Total == 0) d.Phase = ReinforcementPhase.Lost;
            Record("casualties", id, "", "", casualties, when);
        }
        public void Lose(string id, int when)
        {
            CheckDay(when); ReinforcementDispatch d = Dispatch(id);
            if (d.Phase == ReinforcementPhase.Returned || d.Phase == ReinforcementPhase.Lost) throw new InvalidOperationException("Dispatch already closed");
            d.Casualties = d.Casualties.Add(d.Survivors); d.Survivors = MilitaryForce.Empty; d.Phase = ReinforcementPhase.Lost;
            Record("lose", id, "", "", null, when);
        }
        public void Replenish(string cityId, MilitaryForce recruits, int when)
        {
            CheckDay(when); MilitaryCity city = City(cityId); if (recruits == null || recruits.Total == 0) throw new ArgumentException("Empty recruits");
            MilitaryForce occupied = city.Garrison.Add(Outstanding(cityId));
            if (!city.Capacity.Subtract(occupied).Contains(recruits)) throw new InvalidOperationException("Recruits exceed vacant capacity");
            city.Garrison = city.Garrison.Add(recruits); Record("replenish", cityId, "", "", recruits, when);
        }
    }
    public static class NationMilitaryXmlCodec
    {
        private static string Payload(NationMilitaryAndReinforcementModel model)
        {
            StringBuilder s = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false };
            using (XmlWriter w = XmlWriter.Create(s, settings))
            {
                w.WriteStartElement("military"); w.WriteAttributeString("version", "1");
                foreach (MilitaryEvent e in model.Events) { w.WriteStartElement("event"); w.WriteAttributeString("kind", e.Kind); w.WriteAttributeString("a", e.A); w.WriteAttributeString("b", e.B); w.WriteAttributeString("c", e.C); w.WriteAttributeString("force", e.Force); w.WriteAttributeString("day", e.Day.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return s.ToString();
        }
        private static string Hash(string value)
        { using (SHA256 h = SHA256.Create()) { StringBuilder s = new StringBuilder(); foreach (byte b in h.ComputeHash(Encoding.UTF8.GetBytes(value))) s.Append(b.ToString("x2", CultureInfo.InvariantCulture)); return s.ToString(); } }
        public static string Digest(NationMilitaryAndReinforcementModel model) { if (model == null) throw new ArgumentNullException("model"); return Hash(Payload(model)); }
        public static string Serialize(NationMilitaryAndReinforcementModel model) { string payload = Payload(model); return "<state digest=\"" + Hash(payload) + "\">" + payload + "</state>"; }
        private static MilitaryDoctrine Nation(string value) { MilitaryDoctrine result; if (!Enum.TryParse<MilitaryDoctrine>(value, false, out result) || !Enum.IsDefined(typeof(MilitaryDoctrine), result) || result.ToString() != value) throw new FormatException("Invalid nation"); return result; }
        private static int Number(string value) { int n; if (!Int32.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n.ToString(CultureInfo.InvariantCulture) != value) throw new FormatException("Invalid integer"); return n; }
        private static bool Bit(string value) { if (value == "1") return true; if (value == "0") return false; throw new FormatException("Invalid boolean"); }
        public static NationMilitaryAndReinforcementModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 10000000 };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "state" || root.Attributes.Count != 1 || !root.HasAttribute("digest") || root.ChildNodes.Count != 1) throw new FormatException("Invalid state");
            XmlElement payload = root.FirstChild as XmlElement; if (payload == null || payload.Name != "military" || payload.Attributes.Count != 1 || payload.GetAttribute("version") != "1") throw new FormatException("Invalid payload");
            NationMilitaryAndReinforcementModel model = new NationMilitaryAndReinforcementModel();
            foreach (XmlNode node in payload.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.Name != "event" || e.Attributes.Count != 6 || e.HasChildNodes || !e.HasAttribute("kind") || !e.HasAttribute("a") || !e.HasAttribute("b") || !e.HasAttribute("c") || !e.HasAttribute("force") || !e.HasAttribute("day")) throw new FormatException("Invalid event");
                string kind = e.GetAttribute("kind"), a = e.GetAttribute("a"), b = e.GetAttribute("b"), c = e.GetAttribute("c"), f = e.GetAttribute("force"); int day = Number(e.GetAttribute("day"));
                if (kind == "city") model.AddCity(a, Nation(b), Number(c), day);
                else if (kind == "prepare") { string[] p = c.Split(':'); if (p.Length != 4) throw new FormatException("Invalid authorization"); model.Prepare(a, b, Nation(p[0]), MilitaryForce.Decode(f), Bit(p[1]), Number(p[2]), Bit(p[3]), day); }
                else if (kind == "advance") { ReinforcementPhase phase; if (!Enum.TryParse<ReinforcementPhase>(b, false, out phase) || phase.ToString() != b) throw new FormatException("Invalid phase"); model.Advance(a, phase, day); }
                else if (kind == "casualties") model.BattleCasualties(a, MilitaryForce.Decode(f), day);
                else if (kind == "lose") model.Lose(a, day);
                else if (kind == "replenish") model.Replenish(a, MilitaryForce.Decode(f), day);
                else throw new FormatException("Unknown event");
            }
            if (Serialize(model) != xml) throw new FormatException("Noncanonical, invalid digest, or inconsistent state");
            return model;
        }
    }
}
