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
    public enum SevenUnitKind { Glider, Ingester, MembraneShield, PressureShooter, CoagulatedShell, Carrier, GreatReductionBed }
    public enum SevenUnitThreat { Low, Moderate, High, Extreme }

    // Percentages are provisional resistance values, not native combat stats.
    public sealed class SevenUnitSpec
    {
        public SevenUnitKind Kind { get; private set; }
        public string JapaneseName { get; private set; }
        public string TacticalRole { get; private set; }
        public string ArtKey { get; private set; }
        public int KineticResistance { get; private set; }
        public int HeatResistance { get; private set; }
        public int ToxicResistance { get; private set; }

        public SevenUnitSpec(SevenUnitKind kind, string japaneseName, string tacticalRole, string artKey,
            int kineticResistance, int heatResistance, int toxicResistance)
        {
            SevenUnitValidation.Kind(kind);
            SevenUnitValidation.Text(japaneseName, "japaneseName");
            SevenUnitValidation.Text(tacticalRole, "tacticalRole");
            SevenUnitValidation.Text(artKey, "artKey");
            SevenUnitValidation.Percent(kineticResistance, "kineticResistance");
            SevenUnitValidation.Percent(heatResistance, "heatResistance");
            SevenUnitValidation.Percent(toxicResistance, "toxicResistance");
            Kind = kind; JapaneseName = japaneseName; TacticalRole = tacticalRole; ArtKey = artKey;
            KineticResistance = kineticResistance; HeatResistance = heatResistance; ToxicResistance = toxicResistance;
        }
    }

    public sealed class SevenUnitEntry
    {
        public SevenUnitSpec Spec { get; private set; }
        public int Count { get; private set; }
        public SevenUnitEntry(SevenUnitSpec spec, int count)
        {
            if (spec == null) throw new ArgumentNullException("spec");
            if (count < 0 || count > 10000) throw new ArgumentOutOfRangeException("count");
            Spec = spec; Count = count;
        }
    }

    public sealed class ReductionSwarmSevenUnitModel
    {
        public SevenUnitThreat Threat { get; private set; }
        public ReadOnlyCollection<SevenUnitEntry> Entries { get; private set; }

        public ReductionSwarmSevenUnitModel(SevenUnitThreat threat, IEnumerable<SevenUnitEntry> entries)
        {
            if (!Enum.IsDefined(typeof(SevenUnitThreat), threat)) throw new ArgumentOutOfRangeException("threat");
            if (entries == null) throw new ArgumentNullException("entries");
            SevenUnitEntry[] ordered = new SevenUnitEntry[7];
            HashSet<string> artKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (SevenUnitEntry entry in entries)
            {
                if (entry == null) throw new ArgumentException("Null entry.", "entries");
                int index = (int)entry.Spec.Kind;
                if (ordered[index] != null) throw new ArgumentException("Duplicate unit kind.", "entries");
                if (!artKeys.Add(entry.Spec.ArtKey)) throw new ArgumentException("Duplicate art key.", "entries");
                ordered[index] = entry;
            }
            foreach (SevenUnitEntry entry in ordered)
                if (entry == null) throw new ArgumentException("All seven unit kinds are required.", "entries");
            Threat = threat; Entries = new List<SevenUnitEntry>(ordered).AsReadOnly();
        }

        // The composition and resistance values are design placeholders for later review.
        public static ReductionSwarmSevenUnitModel CreateDefault(SevenUnitThreat threat)
        {
            if (!Enum.IsDefined(typeof(SevenUnitThreat), threat)) throw new ArgumentOutOfRangeException("threat");
            SevenUnitSpec[] specs = {
                new SevenUnitSpec(SevenUnitKind.Glider, "滑走体", "偵察・側面機動", "ReductionSwarm/Glider", 10, 5, 60),
                new SevenUnitSpec(SevenUnitKind.Ingester, "摂取体", "近接攻撃・回収", "ReductionSwarm/Ingester", 20, 10, 70),
                new SevenUnitSpec(SevenUnitKind.MembraneShield, "膜盾体", "前衛の防護", "ReductionSwarm/MembraneShield", 50, 20, 60),
                new SevenUnitSpec(SevenUnitKind.PressureShooter, "圧射体", "遠距離制圧", "ReductionSwarm/PressureShooter", 20, 15, 60),
                new SevenUnitSpec(SevenUnitKind.CoagulatedShell, "凝殻体", "耐久前衛・障害排除", "ReductionSwarm/CoagulatedShell", 60, 30, 70),
                new SevenUnitSpec(SevenUnitKind.Carrier, "運搬体", "資源運搬・後方支援", "ReductionSwarm/Carrier", 15, 10, 70),
                new SevenUnitSpec(SevenUnitKind.GreatReductionBed, "大還元床", "固定拠点・群れの支援", "ReductionSwarm/GreatReductionBed", 70, 40, 80)
            };
            int[,] counts = { { 3, 2, 0, 0, 0, 1, 0 }, { 5, 4, 1, 2, 0, 1, 0 },
                              { 8, 6, 2, 4, 2, 2, 1 }, { 12, 10, 4, 6, 4, 3, 1 } };
            List<SevenUnitEntry> entries = new List<SevenUnitEntry>();
            for (int i = 0; i < specs.Length; i++) entries.Add(new SevenUnitEntry(specs[i], counts[(int)threat, i]));
            return new ReductionSwarmSevenUnitModel(threat, entries);
        }
    }

    internal static class SevenUnitValidation
    {
        internal static void Kind(SevenUnitKind value)
        { if (!Enum.IsDefined(typeof(SevenUnitKind), value)) throw new ArgumentOutOfRangeException("kind"); }
        internal static void Percent(int value, string name)
        { if (value < 0 || value > 100) throw new ArgumentOutOfRangeException(name); }
        internal static void Text(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 256 || value.Trim() != value ||
                value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid text.", name);
            try { XmlConvert.VerifyXmlChars(value); }
            catch (XmlException ex) { throw new ArgumentException("Invalid XML characters.", name, ex); }
        }
    }

    // Only the exact canonical representation emitted by Serialize is accepted.
    // SHA-256 detects accidental changes; it does not authenticate the author.
    public static class ReductionSwarmSevenUnitXmlCodec
    {
        private static string Number(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder b = new StringBuilder(64);
                foreach (byte item in bytes) b.Append(item.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        private static string Body(ReductionSwarmSevenUnitModel model)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true;
            settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("swarm"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("threat", Number((int)model.Threat));
                foreach (SevenUnitEntry entry in model.Entries)
                {
                    SevenUnitSpec s = entry.Spec;
                    w.WriteStartElement("unit");
                    w.WriteAttributeString("kind", Number((int)s.Kind)); w.WriteAttributeString("name", s.JapaneseName);
                    w.WriteAttributeString("role", s.TacticalRole); w.WriteAttributeString("art", s.ArtKey);
                    w.WriteAttributeString("kinetic", Number(s.KineticResistance)); w.WriteAttributeString("heat", Number(s.HeatResistance));
                    w.WriteAttributeString("toxic", Number(s.ToxicResistance)); w.WriteAttributeString("count", Number(entry.Count));
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Serialize(ReductionSwarmSevenUnitModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            string body = Body(model);
            return "<snapshot sha256=\"" + Hash(body) + "\">" + body + "</snapshot>";
        }
        private static int Integer(XmlElement element, string name)
        {
            int value;
            if (!element.HasAttribute(name) || !Int32.TryParse(element.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture, out value))
                throw new FormatException("Invalid integer: " + name);
            return value;
        }
        private static string Attribute(XmlElement element, string name)
        {
            if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
            return element.GetAttribute(name);
        }
        public static ReductionSwarmSevenUnitModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > 100000) throw new FormatException("Snapshot too large.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null; settings.MaxCharactersInDocument = 100000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement swarm = root.FirstChild as XmlElement;
            if (swarm == null || swarm.Name != "swarm" || Attribute(swarm, "version") != "1") throw new FormatException("Invalid swarm.");
            List<SevenUnitEntry> entries = new List<SevenUnitEntry>();
            foreach (XmlNode node in swarm.ChildNodes)
            {
                XmlElement unit = node as XmlElement;
                if (unit == null || unit.Name != "unit" || unit.HasChildNodes) throw new FormatException("Invalid unit.");
                SevenUnitSpec spec = new SevenUnitSpec((SevenUnitKind)Integer(unit, "kind"), Attribute(unit, "name"),
                    Attribute(unit, "role"), Attribute(unit, "art"), Integer(unit, "kinetic"), Integer(unit, "heat"), Integer(unit, "toxic"));
                entries.Add(new SevenUnitEntry(spec, Integer(unit, "count")));
                if (entries.Count > 7) throw new FormatException("Too many units.");
            }
            ReductionSwarmSevenUnitModel model = new ReductionSwarmSevenUnitModel((SevenUnitThreat)Integer(swarm, "threat"), entries);
            if (!String.Equals(xml, Serialize(model), StringComparison.Ordinal)) throw new FormatException("Snapshot is noncanonical or integrity check failed.");
            return model;
        }
    }
}
