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
    // An offline ledger; it does not grant items or perform a game-world scan.
    public sealed class OrbitalSurveyRecovery
    {
        public string SiteId { get; private set; }
        public string RelicId { get; private set; }
        public string Culture { get; private set; }
        public int Tick { get; private set; }
        public OrbitalSurveyRecovery(string siteId, string relicId, string culture, int tick)
        {
            OrbitalSurveyRules.Token(siteId, "siteId");
            OrbitalSurveyRules.Token(relicId, "relicId");
            OrbitalSurveyRules.Culture(culture);
            if (tick < 0) throw new ArgumentOutOfRangeException("tick");
            SiteId = siteId; RelicId = relicId; Culture = culture; Tick = tick;
        }
    }

    internal static class OrbitalSurveyRules
    {
        internal static void Token(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128) throw new ArgumentException("Invalid identifier.", name);
            foreach (char c in value)
                if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9') && c != '-' && c != '_' && c != '.')
                    throw new ArgumentException("Invalid identifier.", name);
        }
        internal static void Culture(string value)
        {
            if (value == null) throw new ArgumentNullException("culture");
            if (value != "Starmound" && value != "Irontree" && value != "Forge" && value != "Whitecrown" && value != "Tidering" && value != "Skymark")
                throw new ArgumentException("Unknown culture.", "culture");
        }
        internal static void Dlc(string value)
        {
            if (value == null) throw new ArgumentNullException("dlc");
            if (value != "Royalty" && value != "Ideology" && value != "Biotech" && value != "Odyssey")
                throw new ArgumentException("Unsupported DLC.", "dlc");
        }
    }

    public sealed class OdysseyOrbitalRelaySurveyModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<OrbitalSurveyRecovery> recoveries;
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ReadOnlyCollection<OrbitalSurveyRecovery> Recoveries { get { return recoveries; } }
        public bool UsesOrbitalSurvey { get { return dlcs.Contains("Odyssey"); } }
        public string SurveyMethod { get { return UsesOrbitalSurvey ? "Orbital" : "Ground"; } }

        public OdysseyOrbitalRelaySurveyModel(IEnumerable<string> enabledDlcs, IEnumerable<OrbitalSurveyRecovery> entries)
        {
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            if (entries == null) throw new ArgumentNullException("entries");
            SortedSet<string> packs = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string pack in enabledDlcs)
            {
                OrbitalSurveyRules.Dlc(pack);
                if (!packs.Add(pack)) throw new ArgumentException("Duplicate DLC.", "enabledDlcs");
            }
            List<OrbitalSurveyRecovery> records = new List<OrbitalSurveyRecovery>();
            HashSet<string> sites = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> relics = new HashSet<string>(StringComparer.Ordinal);
            foreach (OrbitalSurveyRecovery entry in entries)
            {
                if (entry == null) throw new ArgumentException("Null recovery.", "entries");
                if (!sites.Add(entry.SiteId) || !relics.Add(entry.RelicId)) throw new ArgumentException("Duplicate site or relic.", "entries");
                records.Add(entry);
            }
            records.Sort(delegate(OrbitalSurveyRecovery a, OrbitalSurveyRecovery b) { return StringComparer.Ordinal.Compare(a.SiteId, b.SiteId); });
            dlcs = new List<string>(packs).AsReadOnly(); recoveries = records.AsReadOnly();
        }
        public OdysseyOrbitalRelaySurveyModel RecordRecovery(OrbitalSurveyRecovery entry)
        {
            if (entry == null) throw new ArgumentNullException("entry");
            List<OrbitalSurveyRecovery> copy = new List<OrbitalSurveyRecovery>(recoveries); copy.Add(entry);
            return new OdysseyOrbitalRelaySurveyModel(dlcs, copy);
        }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("survey"); w.WriteAttributeString("version", "1");
                foreach (string pack in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", pack); w.WriteEndElement(); }
                foreach (OrbitalSurveyRecovery e in recoveries)
                {
                    w.WriteStartElement("recovery"); w.WriteAttributeString("site", e.SiteId); w.WriteAttributeString("relic", e.RelicId);
                    w.WriteAttributeString("culture", e.Culture); w.WriteAttributeString("tick", e.Tick.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest
        {
            get
            {
                byte[] bytes = Encoding.UTF8.GetBytes(Payload());
                using (SHA256 hash = SHA256.Create())
                {
                    StringBuilder b = new StringBuilder();
                    foreach (byte value in hash.ComputeHash(bytes)) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                    return b.ToString();
                }
            }
        }
        // Canonical representation: digest is over the UTF-8 payload, not the envelope.
        public string ToXml() { return "<ledger digest=\"" + Digest + "\">" + Payload() + "</ledger>"; }
        public static OdysseyOrbitalRelaySurveyModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "ledger" || root.Attributes.Count != 1 || !root.HasAttribute("digest") || root.ChildNodes.Count != 1) throw new FormatException("Invalid ledger.");
            XmlElement survey = root.FirstChild as XmlElement;
            if (survey == null || survey.Name != "survey" || survey.Attributes.Count != 1 || survey.GetAttribute("version") != "1") throw new FormatException("Invalid survey.");
            List<string> packs = new List<string>(); List<OrbitalSurveyRecovery> records = new List<OrbitalSurveyRecovery>();
            foreach (XmlNode node in survey.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.HasChildNodes) throw new FormatException("Invalid entry.");
                if (e.Name == "dlc" && e.Attributes.Count == 1 && e.HasAttribute("name")) packs.Add(e.GetAttribute("name"));
                else if (e.Name == "recovery" && e.Attributes.Count == 4 && e.HasAttribute("site") && e.HasAttribute("relic") && e.HasAttribute("culture") && e.HasAttribute("tick"))
                {
                    int tick;
                    if (!Int32.TryParse(e.GetAttribute("tick"), NumberStyles.None, CultureInfo.InvariantCulture, out tick)) throw new FormatException("Invalid tick.");
                    records.Add(new OrbitalSurveyRecovery(e.GetAttribute("site"), e.GetAttribute("relic"), e.GetAttribute("culture"), tick));
                }
                else throw new FormatException("Invalid entry.");
            }
            OdysseyOrbitalRelaySurveyModel result = new OdysseyOrbitalRelaySurveyModel(packs, records);
            if (!String.Equals(root.GetAttribute("digest"), result.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
