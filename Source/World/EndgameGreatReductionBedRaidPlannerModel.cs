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
    public sealed class EndgameRaidReinforcement
    {
        public string Nation { get; private set; }
        public int Fighters { get; private set; }
        public int ArrivalTick { get; private set; }
        public EndgameRaidReinforcement(string nation, int fighters, int arrivalTick)
        {
            if (nation == null) throw new ArgumentNullException("nation");
            if (nation != "Starmound" && nation != "Irontree" && nation != "Forge" && nation != "Whitecrown" && nation != "Tidering" && nation != "Skymark") throw new ArgumentException("Unknown nation.", "nation");
            if (fighters < 1 || fighters > 100000) throw new ArgumentOutOfRangeException("fighters");
            if (arrivalTick < 0) throw new ArgumentOutOfRangeException("arrivalTick");
            Nation = nation; Fighters = fighters; ArrivalTick = arrivalTick;
        }
    }

    public sealed class EndgameGreatReductionBedRaidPlannerModel
    {
        private readonly ReadOnlyCollection<EndgameRaidReinforcement> reinforcements;
        private readonly ReadOnlyCollection<string> dlcs;
        public string BaseId { get; private set; }
        public int Food { get; private set; }
        public int Medicine { get; private set; }
        public int Ammunition { get; private set; }
        public int RequiredFood { get; private set; }
        public int RequiredMedicine { get; private set; }
        public int RequiredAmmunition { get; private set; }
        public int AssaultTick { get; private set; }
        public int SuppressionStartTick { get; private set; }
        public int SuppressionDurationTicks { get; private set; }
        public long SuppressionEndTick { get { return (long)SuppressionStartTick + SuppressionDurationTicks; } }
        public IList<EndgameRaidReinforcement> Reinforcements { get { return reinforcements; } }
        public IList<string> Dlcs { get { return dlcs; } }
        public bool SuppliesReady { get { return Food >= RequiredFood && Medicine >= RequiredMedicine && Ammunition >= RequiredAmmunition; } }
        public bool SuppressionActiveAtAssault { get { return AssaultTick >= SuppressionStartTick && (long)AssaultTick < SuppressionEndTick; } }
        public int FightersAtAssault { get { int n = 0; foreach (EndgameRaidReinforcement r in reinforcements) if (r.ArrivalTick <= AssaultTick) n += r.Fighters; return n; } }
        public bool AllSixNationsPresent { get { return reinforcements.Count == 6 && AllArrived(); } }
        public bool Ready { get { return SuppliesReady && SuppressionActiveAtAssault && AllSixNationsPresent; } }
        private bool AllArrived() { foreach (EndgameRaidReinforcement r in reinforcements) if (r.ArrivalTick > AssaultTick) return false; return true; }
        private static void Nonnegative(int value, string name) { if (value < 0) throw new ArgumentOutOfRangeException(name); }
        public EndgameGreatReductionBedRaidPlannerModel(string baseId, int food, int medicine, int ammunition, int requiredFood, int requiredMedicine, int requiredAmmunition, int assaultTick, int suppressionStartTick, int suppressionDurationTicks, IEnumerable<EndgameRaidReinforcement> reinforcements, IEnumerable<string> dlcs)
        {
            if (baseId == null) throw new ArgumentNullException("baseId");
            if (baseId.Trim().Length == 0 || baseId != baseId.Trim()) throw new ArgumentException("Invalid base identifier.", "baseId");
            XmlConvert.VerifyXmlChars(baseId);
            Nonnegative(food, "food"); Nonnegative(medicine, "medicine"); Nonnegative(ammunition, "ammunition");
            Nonnegative(requiredFood, "requiredFood"); Nonnegative(requiredMedicine, "requiredMedicine"); Nonnegative(requiredAmmunition, "requiredAmmunition");
            Nonnegative(assaultTick, "assaultTick"); Nonnegative(suppressionStartTick, "suppressionStartTick");
            if (suppressionDurationTicks <= 0) throw new ArgumentOutOfRangeException("suppressionDurationTicks");
            if (reinforcements == null) throw new ArgumentNullException("reinforcements");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<EndgameRaidReinforcement> rs = new List<EndgameRaidReinforcement>();
            HashSet<string> nations = new HashSet<string>(StringComparer.Ordinal);
            foreach (EndgameRaidReinforcement r in reinforcements) { if (r == null) throw new ArgumentException("Null reinforcement.", "reinforcements"); if (!nations.Add(r.Nation)) throw new ArgumentException("Duplicate nation.", "reinforcements"); rs.Add(r); }
            rs.Sort(delegate(EndgameRaidReinforcement a, EndgameRaidReinforcement b) { return StringComparer.Ordinal.Compare(a.Nation, b.Nation); });
            List<string> ds = new List<string>(); HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string d in dlcs) { if (d == null) throw new ArgumentException("Null DLC.", "dlcs"); if (d != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey") throw new ArgumentException("Unknown DLC.", "dlcs"); if (!seen.Add(d)) throw new ArgumentException("Duplicate DLC.", "dlcs"); ds.Add(d); }
            ds.Sort(StringComparer.Ordinal);
            BaseId = baseId; Food = food; Medicine = medicine; Ammunition = ammunition; RequiredFood = requiredFood; RequiredMedicine = requiredMedicine; RequiredAmmunition = requiredAmmunition; AssaultTick = assaultTick; SuppressionStartTick = suppressionStartTick; SuppressionDurationTicks = suppressionDurationTicks;
            this.reinforcements = rs.AsReadOnly(); this.dlcs = ds.AsReadOnly();
        }
        private static void Attribute(XmlWriter w, string name, int value) { w.WriteAttributeString(name, value.ToString(CultureInfo.InvariantCulture)); }
        public string ToXml()
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false; s.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, s)) {
                w.WriteStartElement("raidPlan"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("base", BaseId);
                Attribute(w, "food", Food); Attribute(w, "medicine", Medicine); Attribute(w, "ammunition", Ammunition); Attribute(w, "requiredFood", RequiredFood); Attribute(w, "requiredMedicine", RequiredMedicine); Attribute(w, "requiredAmmunition", RequiredAmmunition); Attribute(w, "assaultTick", AssaultTick); Attribute(w, "suppressionStartTick", SuppressionStartTick); Attribute(w, "suppressionDurationTicks", SuppressionDurationTicks);
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (EndgameRaidReinforcement r in reinforcements) { w.WriteStartElement("reinforcement"); w.WriteAttributeString("nation", r.Nation); Attribute(w, "fighters", r.Fighters); Attribute(w, "arrivalTick", r.ArrivalTick); w.WriteEndElement(); }
                w.WriteEndElement();
            } return b.ToString();
        }
        public string Digest() { using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(ToXml())); StringBuilder b = new StringBuilder(64); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); } }
        private static int Number(XmlElement e, string name) { return XmlConvert.ToInt32(e.GetAttribute(name)); }
        public static EndgameGreatReductionBedRaidPlannerModel FromXml(string xml, string expectedDigest)
        {
            if (xml == null) throw new ArgumentNullException("xml"); if (expectedDigest == null) throw new ArgumentNullException("expectedDigest");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 1000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "raidPlan" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root.");
            List<string> ds = new List<string>(); List<EndgameRaidReinforcement> rs = new List<EndgameRaidReinforcement>();
            foreach (XmlNode node in root.ChildNodes) { XmlElement e = node as XmlElement; if (e == null) throw new FormatException("Invalid child."); if (e.Name == "dlc") ds.Add(e.GetAttribute("name")); else if (e.Name == "reinforcement") rs.Add(new EndgameRaidReinforcement(e.GetAttribute("nation"), Number(e, "fighters"), Number(e, "arrivalTick"))); else throw new FormatException("Unknown child."); }
            EndgameGreatReductionBedRaidPlannerModel plan = new EndgameGreatReductionBedRaidPlannerModel(root.GetAttribute("base"), Number(root, "food"), Number(root, "medicine"), Number(root, "ammunition"), Number(root, "requiredFood"), Number(root, "requiredMedicine"), Number(root, "requiredAmmunition"), Number(root, "assaultTick"), Number(root, "suppressionStartTick"), Number(root, "suppressionDurationTicks"), rs, ds);
            if (!String.Equals(xml, plan.ToXml(), StringComparison.Ordinal)) throw new FormatException("XML is not canonical.");
            if (!String.Equals(expectedDigest, plan.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch."); return plan;
        }
    }
}
