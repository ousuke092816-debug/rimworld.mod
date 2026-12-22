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
    // Policy values are supplied by the caller; this is not a native game controller.
    public sealed class LiraCrisisPolicy
    {
        public int Budget { get; private set; }
        public int LargeThreshold { get; private set; }
        public int LargeCooldownDays { get; private set; }
        public int ProtectionDays { get; private set; }
        public int ProtectedLimit { get; private set; }
        public LiraCrisisPolicy(int budget, int largeThreshold, int largeCooldownDays, int protectionDays, int protectedLimit)
        {
            LiraCrisisValidation.Range(budget, 1, 1000000000, "budget");
            LiraCrisisValidation.Range(largeThreshold, 1, budget, "largeThreshold");
            LiraCrisisValidation.Range(largeCooldownDays, 1, 1000000, "largeCooldownDays");
            LiraCrisisValidation.Range(protectionDays, 0, 1000000, "protectionDays");
            LiraCrisisValidation.Range(protectedLimit, 0, largeThreshold - 1, "protectedLimit");
            Budget = budget; LargeThreshold = largeThreshold; LargeCooldownDays = largeCooldownDays;
            ProtectionDays = protectionDays; ProtectedLimit = protectedLimit;
        }
    }

    internal static class LiraCrisisValidation
    {
        internal static void Range(int value, int min, int max, string name)
        {
            if (value < min || value > max) throw new ArgumentOutOfRangeException(name);
        }
        internal static void Id(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128 || value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid identifier.", name);
            foreach (char c in value)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'))
                    throw new ArgumentException("Invalid identifier.", name);
        }
    }

    public sealed class LiraCrisisSettlement
    {
        public string Id { get; private set; }
        public int FoundedDay { get; private set; }
        public int RecoveryDay { get; private set; }
        public int Residents { get; private set; }
        public LiraCrisisSettlement(string id, int foundedDay, int recoveryDay, int residents)
        {
            LiraCrisisValidation.Id(id, "id");
            LiraCrisisValidation.Range(foundedDay, 0, Int32.MaxValue, "foundedDay");
            LiraCrisisValidation.Range(recoveryDay, foundedDay, Int32.MaxValue, "recoveryDay");
            LiraCrisisValidation.Range(residents, 0, 1000000, "residents");
            Id = id; FoundedDay = foundedDay; RecoveryDay = recoveryDay; Residents = residents;
        }
    }

    public sealed class LiraCrisisNation
    {
        public string Id { get; private set; }
        public int MilitaryStrength { get; private set; }
        public LiraCrisisNation(string id, int militaryStrength)
        {
            LiraCrisisValidation.Id(id, "id");
            if (id != "Starmound" && id != "Irontree" && id != "Forge" && id != "Whitecrown" && id != "Tidering" && id != "Skymark")
                throw new ArgumentException("Unknown nation.", "id");
            LiraCrisisValidation.Range(militaryStrength, 0, 1000000000, "militaryStrength");
            Id = id; MilitaryStrength = militaryStrength;
        }
    }

    public sealed class LiraActiveCrisis
    {
        public string Id { get; private set; }
        public string SettlementId { get; private set; }
        public string NationId { get; private set; }
        public int Strength { get; private set; }
        public int StartedDay { get; private set; }
        public bool Arrived { get; private set; }
        public LiraActiveCrisis(string id, string settlementId, string nationId, int strength, int startedDay, bool arrived)
        {
            LiraCrisisValidation.Id(id, "id"); LiraCrisisValidation.Id(settlementId, "settlementId");
            LiraCrisisValidation.Id(nationId, "nationId");
            LiraCrisisValidation.Range(strength, 1, 1000000000, "strength");
            LiraCrisisValidation.Range(startedDay, 0, Int32.MaxValue, "startedDay");
            Id = id; SettlementId = settlementId; NationId = nationId; Strength = strength; StartedDay = startedDay; Arrived = arrived;
        }
    }

    // Snapshots are trust boundaries: callers must persist and restore the latest state and stable IDs.
    public sealed class LiraSharedCrisisSnapshot
    {
        private readonly ReadOnlyCollection<LiraCrisisSettlement> settlements;
        private readonly ReadOnlyCollection<LiraCrisisNation> nations;
        private readonly ReadOnlyCollection<LiraActiveCrisis> crises;
        private readonly ReadOnlyCollection<string> expansions;
        public int Day { get; private set; }
        public int LastLargeDay { get; private set; }
        public LiraCrisisPolicy Policy { get; private set; }
        public ReadOnlyCollection<LiraCrisisSettlement> Settlements { get { return settlements; } }
        public ReadOnlyCollection<LiraCrisisNation> Nations { get { return nations; } }
        public ReadOnlyCollection<LiraActiveCrisis> Crises { get { return crises; } }
        public ReadOnlyCollection<string> Expansions { get { return expansions; } }
        public int UsedBudget { get; private set; }

        public LiraSharedCrisisSnapshot(int day, int lastLargeDay, LiraCrisisPolicy policy,
            IEnumerable<LiraCrisisSettlement> settlements, IEnumerable<LiraCrisisNation> nations,
            IEnumerable<LiraActiveCrisis> crises, IEnumerable<string> expansions)
        {
            LiraCrisisValidation.Range(day, 0, Int32.MaxValue, "day");
            LiraCrisisValidation.Range(lastLargeDay, -1, day, "lastLargeDay");
            if (policy == null) throw new ArgumentNullException("policy");
            if (settlements == null || nations == null || crises == null || expansions == null) throw new ArgumentNullException("collections");
            List<LiraCrisisSettlement> ss = new List<LiraCrisisSettlement>(settlements);
            List<LiraCrisisNation> ns = new List<LiraCrisisNation>(nations);
            List<LiraActiveCrisis> cs = new List<LiraActiveCrisis>(crises);
            List<string> es = new List<string>(expansions);
            if (ss.Count > 10000 || ns.Count > 6 || cs.Count > 10000 || es.Count > 4) throw new ArgumentException("Collection too large.");
            Dictionary<string, LiraCrisisSettlement> sm = new Dictionary<string, LiraCrisisSettlement>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, LiraCrisisNation> nm = new Dictionary<string, LiraCrisisNation>(StringComparer.OrdinalIgnoreCase);
            foreach (LiraCrisisSettlement s in ss) { if (s == null) throw new ArgumentException("Null settlement."); if (s.RecoveryDay > day || sm.ContainsKey(s.Id)) throw new ArgumentException("Invalid settlement."); sm.Add(s.Id, s); }
            foreach (LiraCrisisNation n in ns) { if (n == null || nm.ContainsKey(n.Id)) throw new ArgumentException("Invalid nation."); nm.Add(n.Id, n); }
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, long> committed = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            long total = 0;
            foreach (LiraActiveCrisis c in cs)
            {
                if (c == null || !ids.Add(c.Id) || !targets.Add(c.SettlementId)) throw new ArgumentException("Invalid or duplicate crisis.");
                if (!sm.ContainsKey(c.SettlementId) || !nm.ContainsKey(c.NationId) || c.StartedDay > day || c.StartedDay < sm[c.SettlementId].FoundedDay) throw new ArgumentException("Invalid crisis reference.");
                if (c.Strength >= policy.LargeThreshold && (lastLargeDay < c.StartedDay || lastLargeDay < 0)) throw new ArgumentException("Missing large-crisis history.");
                total += c.Strength;
                long previous; committed.TryGetValue(c.NationId, out previous); committed[c.NationId] = previous + c.Strength;
                if (committed[c.NationId] > nm[c.NationId].MilitaryStrength) throw new ArgumentException("Nation forces exceeded.");
            }
            if (total > policy.Budget) throw new ArgumentException("Shared budget exceeded.");
            HashSet<string> packSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string e in es)
            {
                if (e != "Royalty" && e != "Ideology" && e != "Biotech" && e != "Odyssey") throw new ArgumentException("Unsupported expansion.");
                if (!packSet.Add(e)) throw new ArgumentException("Duplicate expansion.");
            }
            ss.Sort(delegate(LiraCrisisSettlement a, LiraCrisisSettlement b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            ns.Sort(delegate(LiraCrisisNation a, LiraCrisisNation b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            cs.Sort(delegate(LiraActiveCrisis a, LiraActiveCrisis b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            es.Sort(StringComparer.Ordinal);
            Day = day; LastLargeDay = lastLargeDay; Policy = policy; UsedBudget = (int)total;
            this.settlements = ss.AsReadOnly(); this.nations = ns.AsReadOnly(); this.crises = cs.AsReadOnly(); this.expansions = es.AsReadOnly();
        }

        private LiraSharedCrisisSnapshot Copy(int day, int last, IEnumerable<LiraCrisisSettlement> ss, IEnumerable<LiraActiveCrisis> cs)
        { return new LiraSharedCrisisSnapshot(day, last, Policy, ss, nations, cs, expansions); }
        public LiraSharedCrisisSnapshot AdvanceTo(int day)
        { LiraCrisisValidation.Range(day, Day, Int32.MaxValue, "day"); return Copy(day, LastLargeDay, settlements, crises); }
        public LiraSharedCrisisSnapshot AddSettlement(LiraCrisisSettlement settlement)
        {
            if (settlement == null) throw new ArgumentNullException("settlement");
            if (settlement.FoundedDay != Day || settlement.RecoveryDay != Day) throw new ArgumentException("New settlement must start today.");
            List<LiraCrisisSettlement> next = new List<LiraCrisisSettlement>(settlements); next.Add(settlement);
            return Copy(Day, LastLargeDay, next, crises);
        }
        // Evacuation never removes a settlement or an active crisis; recovery restarts protection.
        public LiraSharedCrisisSnapshot UpdateSettlement(string id, int residents, bool beginRecovery)
        {
            LiraCrisisValidation.Id(id, "id"); LiraCrisisValidation.Range(residents, 0, 1000000, "residents");
            List<LiraCrisisSettlement> next = new List<LiraCrisisSettlement>(); bool found = false;
            foreach (LiraCrisisSettlement s in settlements)
                if (String.Equals(s.Id, id, StringComparison.Ordinal)) { found = true; next.Add(new LiraCrisisSettlement(s.Id, s.FoundedDay, beginRecovery ? Day : s.RecoveryDay, residents)); }
                else next.Add(s);
            if (!found) throw new ArgumentException("Unknown settlement.", "id");
            return Copy(Day, LastLargeDay, next, crises);
        }
        public LiraSharedCrisisSnapshot StartCrisis(string id, string settlementId, string nationId, int strength)
        {
            LiraActiveCrisis item = new LiraActiveCrisis(id, settlementId, nationId, strength, Day, false);
            LiraCrisisSettlement target = null;
            foreach (LiraCrisisSettlement s in settlements) if (s.Id == settlementId) target = s;
            if (target == null) throw new ArgumentException("Unknown settlement.", "settlementId");
            if (target.Residents == 0) throw new InvalidOperationException("An empty settlement cannot receive a new crisis.");
            if ((long)Day - target.RecoveryDay < Policy.ProtectionDays && strength > Policy.ProtectedLimit) throw new InvalidOperationException("Settlement protection applies.");
            bool large = strength >= Policy.LargeThreshold;
            if (large && LastLargeDay >= 0 && (long)Day - LastLargeDay < Policy.LargeCooldownDays) throw new InvalidOperationException("Shared large-crisis cooldown applies.");
            List<LiraActiveCrisis> next = new List<LiraActiveCrisis>(crises); next.Add(item);
            return Copy(Day, large ? Day : LastLargeDay, settlements, next);
        }
        public LiraSharedCrisisSnapshot MarkArrived(string id)
        {
            LiraCrisisValidation.Id(id, "id"); List<LiraActiveCrisis> next = new List<LiraActiveCrisis>(); bool found = false;
            foreach (LiraActiveCrisis c in crises)
                if (c.Id == id) { found = true; next.Add(new LiraActiveCrisis(c.Id, c.SettlementId, c.NationId, c.Strength, c.StartedDay, true)); } else next.Add(c);
            if (!found) throw new ArgumentException("Unknown crisis.", "id");
            return Copy(Day, LastLargeDay, settlements, next);
        }
        // The caller must explicitly report resolution; evacuation is not resolution.
        public LiraSharedCrisisSnapshot ResolveCrisis(string id)
        {
            LiraCrisisValidation.Id(id, "id"); List<LiraActiveCrisis> next = new List<LiraActiveCrisis>(); bool found = false;
            foreach (LiraActiveCrisis c in crises) if (c.Id == id) found = true; else next.Add(c);
            if (!found) throw new ArgumentException("Unknown crisis.", "id");
            return Copy(Day, LastLargeDay, settlements, next);
        }
    }

    public static class LiraSharedCrisisXml
    {
        private static void A(XmlWriter w, string key, object value) { w.WriteAttributeString(key, Convert.ToString(value, CultureInfo.InvariantCulture)); }
        private static string Payload(LiraSharedCrisisSnapshot s)
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("LiraSharedCrisis"); A(w, "version", 1); A(w, "day", s.Day); A(w, "lastLargeDay", s.LastLargeDay);
                w.WriteStartElement("Policy"); A(w, "budget", s.Policy.Budget); A(w, "large", s.Policy.LargeThreshold); A(w, "cooldown", s.Policy.LargeCooldownDays); A(w, "protection", s.Policy.ProtectionDays); A(w, "limit", s.Policy.ProtectedLimit); w.WriteEndElement();
                w.WriteStartElement("Expansions"); foreach (string e in s.Expansions) { w.WriteStartElement("Expansion"); A(w, "id", e); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("Settlements"); foreach (LiraCrisisSettlement x in s.Settlements) { w.WriteStartElement("Settlement"); A(w, "id", x.Id); A(w, "founded", x.FoundedDay); A(w, "recovery", x.RecoveryDay); A(w, "residents", x.Residents); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("Nations"); foreach (LiraCrisisNation x in s.Nations) { w.WriteStartElement("Nation"); A(w, "id", x.Id); A(w, "strength", x.MilitaryStrength); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("Crises"); foreach (LiraActiveCrisis x in s.Crises) { w.WriteStartElement("Crisis"); A(w, "id", x.Id); A(w, "settlement", x.SettlementId); A(w, "nation", x.NationId); A(w, "strength", x.Strength); A(w, "started", x.StartedDay); A(w, "arrived", x.Arrived ? 1 : 0); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteEndElement();
            }
            return b.ToString();
        }
        private static string Digest(string payload)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload)); StringBuilder b = new StringBuilder();
                foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString();
            }
        }
        public static string Serialize(LiraSharedCrisisSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            string p = Payload(snapshot); return "<Snapshot sha256=\"" + Digest(p) + "\">" + p + "</Snapshot>";
        }
        private static string Attr(XmlElement e, string name)
        { if (!e.HasAttribute(name)) throw new FormatException("Missing attribute: " + name); return e.GetAttribute(name); }
        private static int Int(XmlElement e, string name)
        { int n; if (!Int32.TryParse(Attr(e, name), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n)) throw new FormatException("Invalid integer: " + name); return n; }
        private static XmlElement Child(XmlElement e, string name)
        { XmlElement child = e[name]; if (child == null) throw new FormatException("Missing element: " + name); return child; }
        public static LiraSharedCrisisSnapshot Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 5000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 5000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader source = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(source, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "Snapshot") throw new FormatException("Invalid root.");
            XmlElement p = Child(root, "LiraSharedCrisis"); if (Int(p, "version") != 1) throw new FormatException("Unsupported version.");
            XmlElement q = Child(p, "Policy"); LiraCrisisPolicy policy = new LiraCrisisPolicy(Int(q, "budget"), Int(q, "large"), Int(q, "cooldown"), Int(q, "protection"), Int(q, "limit"));
            List<string> es = new List<string>(); foreach (XmlNode node in Child(p, "Expansions").ChildNodes) { XmlElement e = node as XmlElement; if (e == null || e.Name != "Expansion") throw new FormatException("Invalid expansion."); es.Add(Attr(e, "id")); }
            List<LiraCrisisSettlement> ss = new List<LiraCrisisSettlement>(); foreach (XmlNode node in Child(p, "Settlements").ChildNodes) { XmlElement e = node as XmlElement; if (e == null || e.Name != "Settlement") throw new FormatException("Invalid settlement."); ss.Add(new LiraCrisisSettlement(Attr(e, "id"), Int(e, "founded"), Int(e, "recovery"), Int(e, "residents"))); }
            List<LiraCrisisNation> ns = new List<LiraCrisisNation>(); foreach (XmlNode node in Child(p, "Nations").ChildNodes) { XmlElement e = node as XmlElement; if (e == null || e.Name != "Nation") throw new FormatException("Invalid nation."); ns.Add(new LiraCrisisNation(Attr(e, "id"), Int(e, "strength"))); }
            List<LiraActiveCrisis> cs = new List<LiraActiveCrisis>(); foreach (XmlNode node in Child(p, "Crises").ChildNodes) { XmlElement e = node as XmlElement; if (e == null || e.Name != "Crisis") throw new FormatException("Invalid crisis."); int arrived = Int(e, "arrived"); LiraCrisisValidation.Range(arrived, 0, 1, "arrived"); cs.Add(new LiraActiveCrisis(Attr(e, "id"), Attr(e, "settlement"), Attr(e, "nation"), Int(e, "strength"), Int(e, "started"), arrived == 1)); }
            LiraSharedCrisisSnapshot snapshot = new LiraSharedCrisisSnapshot(Int(p, "day"), Int(p, "lastLargeDay"), policy, ss, ns, cs, es);
            if (!String.Equals(xml, Serialize(snapshot), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return snapshot;
        }
    }
}
