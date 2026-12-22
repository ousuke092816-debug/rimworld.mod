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
    // These inputs are observations supplied by the caller, not native game state.
    public sealed class InheritanceStarNation
    {
        public string Name { get; private set; }
        public bool Cooperating { get; private set; }

        public InheritanceStarNation(string name, bool cooperating)
        {
            InheritanceStarGrandGoalModel.CheckText(name, "name");
            if (!InheritanceStarGrandGoalModel.IsNationName(name))
                throw new ArgumentException("Unknown nation.", "name");
            Name = name;
            Cooperating = cooperating;
        }
    }

    public sealed class InheritanceStarGeneration
    {
        public int Generation { get; private set; }
        public int Day { get; private set; }
        public string Successor { get; private set; }
        public string Account { get; private set; }

        public InheritanceStarGeneration(int generation, int day, string successor, string account)
        {
            if (generation < 1) throw new ArgumentOutOfRangeException("generation");
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            InheritanceStarGrandGoalModel.CheckText(successor, "successor");
            InheritanceStarGrandGoalModel.CheckText(account, "account");
            Generation = generation; Day = day; Successor = successor; Account = account;
        }
    }

    public sealed class InheritanceStarGrandGoalModel
    {
        private static readonly string[] NationNames = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] DlcNames = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<InheritanceStarNation> nations;
        private readonly ReadOnlyCollection<InheritanceStarGeneration> generations;
        private readonly ReadOnlyCollection<string> dlc;
        public int Prosperity { get; private set; }
        public bool ReductionSwarmPurified { get; private set; }
        public IList<InheritanceStarNation> Nations { get { return nations; } }
        public IList<InheritanceStarGeneration> Generations { get { return generations; } }
        public IList<string> Dlc { get { return dlc; } }
        public bool AllNationsCooperate
        {
            get { foreach (InheritanceStarNation nation in nations) if (!nation.Cooperating) return false; return true; }
        }
        public bool Achieved { get { return Prosperity >= 850 && AllNationsCooperate && ReductionSwarmPurified; } }

        public InheritanceStarGrandGoalModel(int prosperity, bool reductionSwarmPurified,
            IEnumerable<InheritanceStarNation> nationValues, IEnumerable<InheritanceStarGeneration> generationValues,
            IEnumerable<string> installedDlc)
        {
            if (prosperity < 0 || prosperity > 1000) throw new ArgumentOutOfRangeException("prosperity");
            if (nationValues == null) throw new ArgumentNullException("nationValues");
            if (generationValues == null) throw new ArgumentNullException("generationValues");
            if (installedDlc == null) throw new ArgumentNullException("installedDlc");
            InheritanceStarNation[] ordered = new InheritanceStarNation[NationNames.Length];
            foreach (InheritanceStarNation nation in nationValues)
            {
                if (nation == null) throw new ArgumentException("Null nation.", "nationValues");
                int index = Array.IndexOf(NationNames, nation.Name);
                if (index < 0 || ordered[index] != null) throw new ArgumentException("Unknown or duplicate nation.", "nationValues");
                ordered[index] = nation;
            }
            foreach (InheritanceStarNation nation in ordered)
                if (nation == null) throw new ArgumentException("All six nations are required.", "nationValues");
            List<InheritanceStarGeneration> history = new List<InheritanceStarGeneration>();
            HashSet<string> successors = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int previousGeneration = 0, previousDay = -1;
            foreach (InheritanceStarGeneration entry in generationValues)
            {
                if (entry == null) throw new ArgumentException("Null generation.", "generationValues");
                if (entry.Generation <= previousGeneration || entry.Day < previousDay || !successors.Add(entry.Successor))
                    throw new ArgumentException("Generations must increase, days must not decrease, and successors must be unique.", "generationValues");
                if (history.Count >= 10000) throw new ArgumentException("Too many generations.", "generationValues");
                history.Add(entry); previousGeneration = entry.Generation; previousDay = entry.Day;
            }
            bool[] selected = new bool[DlcNames.Length];
            foreach (string name in installedDlc)
            {
                CheckText(name, "installedDlc");
                int index = Array.IndexOf(DlcNames, name);
                if (index < 0 || selected[index]) throw new ArgumentException("Unsupported or duplicate DLC.", "installedDlc");
                selected[index] = true;
            }
            List<string> selectedNames = new List<string>();
            for (int i = 0; i < selected.Length; i++) if (selected[i]) selectedNames.Add(DlcNames[i]);
            Prosperity = prosperity; ReductionSwarmPurified = reductionSwarmPurified;
            nations = Array.AsReadOnly(ordered); generations = history.AsReadOnly(); dlc = selectedNames.AsReadOnly();
        }

        internal static void CheckText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value) || value != value.Trim() || value.Length > 4096 ||
                value.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid text.", name);
            try { XmlConvert.VerifyXmlChars(value); }
            catch (XmlException) { throw new ArgumentException("Invalid XML text.", name); }
        }

        internal static bool IsNationName(string value) { return Array.IndexOf(NationNames, value) >= 0; }

        // The chronicle is a deterministic projection of observations, not an ending or escape.
        public string GenerateChronicle()
        {
            StringBuilder result = new StringBuilder();
            result.Append("継承圏の星 | 繁栄度: ").Append(Prosperity.ToString(CultureInfo.InvariantCulture));
            result.Append(" | 六国協調: ").Append(AllNationsCooperate ? "成立" : "未成立");
            result.Append(" | 還元群浄化: ").Append(ReductionSwarmPurified ? "完了" : "未完了");
            result.Append(" | 達成: ").Append(Achieved ? "はい" : "いいえ");
            foreach (InheritanceStarGeneration entry in generations)
                result.Append('\n').Append("第").Append(entry.Generation.ToString(CultureInfo.InvariantCulture))
                    .Append("世代 / 日 ").Append(entry.Day.ToString(CultureInfo.InvariantCulture))
                    .Append(" / ").Append(entry.Successor).Append(" / ").Append(entry.Account);
            return result.ToString();
        }

        public string Digest { get { return Hash(WriteXml(false)); } }
        public string ToXml() { return WriteXml(true); }

        private string WriteXml(bool includeDigest)
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("inheritanceStar");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("prosperity", XmlConvert.ToString(Prosperity));
                writer.WriteAttributeString("purified", XmlConvert.ToString(ReductionSwarmPurified));
                if (includeDigest) writer.WriteAttributeString("sha256", Digest);
                writer.WriteStartElement("dlc");
                foreach (string name in dlc) { writer.WriteStartElement("item"); writer.WriteAttributeString("name", name); writer.WriteEndElement(); }
                writer.WriteEndElement();
                writer.WriteStartElement("nations");
                foreach (InheritanceStarNation nation in nations)
                {
                    writer.WriteStartElement("nation"); writer.WriteAttributeString("name", nation.Name);
                    writer.WriteAttributeString("cooperating", XmlConvert.ToString(nation.Cooperating)); writer.WriteEndElement();
                }
                writer.WriteEndElement();
                writer.WriteStartElement("generations");
                foreach (InheritanceStarGeneration entry in generations)
                {
                    writer.WriteStartElement("generation");
                    writer.WriteAttributeString("number", XmlConvert.ToString(entry.Generation));
                    writer.WriteAttributeString("day", XmlConvert.ToString(entry.Day));
                    writer.WriteAttributeString("successor", entry.Successor);
                    writer.WriteString(entry.Account); writer.WriteEndElement();
                }
                writer.WriteEndElement(); writer.WriteEndElement();
            }
            return buffer.ToString();
        }

        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        // Only the canonical representation is accepted; this also rejects unknown fields.
        public static InheritanceStarGrandGoalModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 50000000 || xml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid XML input.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 50000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "inheritanceStar" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root.");
            int prosperity = XmlConvert.ToInt32(root.GetAttribute("prosperity"));
            bool purified = XmlConvert.ToBoolean(root.GetAttribute("purified"));
            string digest = root.GetAttribute("sha256");
            if (root.ChildNodes.Count != 3 || root.ChildNodes[0].Name != "dlc" || root.ChildNodes[1].Name != "nations" || root.ChildNodes[2].Name != "generations")
                throw new FormatException("Invalid sections.");
            List<string> dlcs = new List<string>();
            foreach (XmlNode node in root.ChildNodes[0].ChildNodes)
            {
                XmlElement item = node as XmlElement;
                if (item == null || item.Name != "item") throw new FormatException("Invalid DLC entry.");
                dlcs.Add(item.GetAttribute("name"));
            }
            List<InheritanceStarNation> nations = new List<InheritanceStarNation>();
            foreach (XmlNode node in root.ChildNodes[1].ChildNodes)
            {
                XmlElement item = node as XmlElement;
                if (item == null || item.Name != "nation") throw new FormatException("Invalid nation entry.");
                nations.Add(new InheritanceStarNation(item.GetAttribute("name"), XmlConvert.ToBoolean(item.GetAttribute("cooperating"))));
            }
            List<InheritanceStarGeneration> generations = new List<InheritanceStarGeneration>();
            foreach (XmlNode node in root.ChildNodes[2].ChildNodes)
            {
                XmlElement item = node as XmlElement;
                if (item == null || item.Name != "generation") throw new FormatException("Invalid generation entry.");
                generations.Add(new InheritanceStarGeneration(XmlConvert.ToInt32(item.GetAttribute("number")),
                    XmlConvert.ToInt32(item.GetAttribute("day")), item.GetAttribute("successor"), item.InnerText));
            }
            InheritanceStarGrandGoalModel result = new InheritanceStarGrandGoalModel(prosperity, purified, nations, generations, dlcs);
            if (!String.Equals(result.Digest, digest, StringComparison.Ordinal) || !String.Equals(result.ToXml(), xml, StringComparison.Ordinal))
                throw new FormatException("Digest mismatch or noncanonical XML.");
            return result;
        }
    }
}
