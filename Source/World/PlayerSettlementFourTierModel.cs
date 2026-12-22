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
    public enum SettlementPeaceSpecialization { None, Medical, Trade, Research, Culture }

    // Food uses decimal nutrition units. Metrics are supplied by the caller, not measured here.
    public sealed class SettlementTierMetrics
    {
        public int Colonists { get; private set; }
        public int Beds { get; private set; }
        public decimal Food { get; private set; }
        public int Production { get; private set; }
        public int Culture { get; private set; }
        public int Silver { get; private set; }

        public SettlementTierMetrics(int colonists, int beds, decimal food, int production, int culture, int silver)
        {
            if (colonists < 0 || beds < 0 || food < 0 || production < 0 || culture < 0 || silver < 0)
                throw new ArgumentOutOfRangeException("metrics");
            Colonists = colonists; Beds = beds; Food = food; Production = production; Culture = culture; Silver = silver;
        }

        public int QualifiedTier
        {
            get
            {
                if (Colonists >= 12 && Beds >= 12 && Food >= 60 && Production >= 8 && Culture >= 4 && Silver >= 1500) return 4;
                if (Colonists >= 8 && Beds >= 8 && Food >= 35 && Production >= 5 && Culture >= 2 && Silver >= 500) return 3;
                if (Colonists >= 5 && Beds >= 5 && Food >= 15 && Production >= 2) return 2;
                return 1;
            }
        }
    }

    public sealed class SettlementTierSnapshot
    {
        public string Id { get; private set; }
        public int Tier { get; private set; }
        public SettlementPeaceSpecialization Specialization { get; private set; }
        public SettlementTierMetrics Metrics { get; private set; }
        public bool MaintenanceWarning { get { return Metrics.QualifiedTier < Tier; } }

        public SettlementTierSnapshot(string id, int tier, SettlementPeaceSpecialization specialization, SettlementTierMetrics metrics)
        {
            PlayerSettlementFourTierModel.ValidateId(id);
            if (tier < 1 || tier > 4) throw new ArgumentOutOfRangeException("tier");
            if (!Enum.IsDefined(typeof(SettlementPeaceSpecialization), specialization)) throw new ArgumentOutOfRangeException("specialization");
            if (metrics == null) throw new ArgumentNullException("metrics");
            if (tier < metrics.QualifiedTier) throw new ArgumentException("Tier must include the current qualification.");
            if (tier == 1 && specialization != SettlementPeaceSpecialization.None) throw new ArgumentException("Specialization requires tier 2.");
            Id = id; Tier = tier; Specialization = specialization; Metrics = metrics;
        }

        public SettlementTierSnapshot Evaluate(SettlementTierMetrics metrics)
        {
            if (metrics == null) throw new ArgumentNullException("metrics");
            return new SettlementTierSnapshot(Id, Math.Max(Tier, metrics.QualifiedTier), Specialization, metrics);
        }

        public SettlementTierSnapshot SelectSpecialization(SettlementPeaceSpecialization specialization)
        {
            if (Tier < 2) throw new InvalidOperationException("Specialization requires tier 2.");
            return new SettlementTierSnapshot(Id, Tier, specialization, Metrics);
        }
    }

    // An immutable collection; a null capital represents no designation.
    public sealed class PlayerSettlementFourTierModel
    {
        private readonly ReadOnlyCollection<SettlementTierSnapshot> settlements;
        public ReadOnlyCollection<SettlementTierSnapshot> Settlements { get { return settlements; } }
        public string CapitalId { get; private set; }

        public PlayerSettlementFourTierModel(IEnumerable<SettlementTierSnapshot> values, string capitalId)
        {
            if (values == null) throw new ArgumentNullException("values");
            List<SettlementTierSnapshot> copy = new List<SettlementTierSnapshot>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (SettlementTierSnapshot value in values)
            {
                if (value == null) throw new ArgumentException("Null settlement.", "values");
                if (!ids.Add(value.Id)) throw new ArgumentException("Duplicate settlement identifier.", "values");
                copy.Add(value);
            }
            if (capitalId != null)
            {
                ValidateId(capitalId);
                if (!ids.Contains(capitalId)) throw new ArgumentException("Capital must identify a settlement.", "capitalId");
            }
            copy.Sort(delegate(SettlementTierSnapshot a, SettlementTierSnapshot b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            settlements = copy.AsReadOnly(); CapitalId = capitalId;
        }

        internal static void ValidateId(string id)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (String.IsNullOrWhiteSpace(id) || id != id.Trim() || id.Length > 256) throw new ArgumentException("Invalid identifier.", "id");
            if (id.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported identifier.", "id");
            XmlConvert.VerifyXmlChars(id);
        }

        public PlayerSettlementFourTierModel SetCapital(string id)
        {
            if (id == null) throw new ArgumentNullException("id");
            return new PlayerSettlementFourTierModel(settlements, id);
        }

        public PlayerSettlementFourTierModel Replace(SettlementTierSnapshot value)
        {
            if (value == null) throw new ArgumentNullException("value");
            List<SettlementTierSnapshot> copy = new List<SettlementTierSnapshot>(settlements);
            int index = copy.FindIndex(delegate(SettlementTierSnapshot item) { return item.Id == value.Id; });
            if (index < 0) throw new ArgumentException("Unknown settlement.", "value");
            if (value.Tier < copy[index].Tier) throw new ArgumentException("A settlement cannot be demoted.", "value");
            copy[index] = value;
            return new PlayerSettlementFourTierModel(copy, CapitalId);
        }
    }

    // The digest covers the UTF-8 bytes of the canonical payload, and is not an authentication code.
    public static class PlayerSettlementFourTierXml
    {
        private static string Integer(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string FormatDecimal(decimal value) { return value.ToString("0.############################", CultureInfo.InvariantCulture); }

        private static string Payload(PlayerSettlementFourTierModel model)
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("settlements");
                writer.WriteAttributeString("version", "1");
                if (model.CapitalId != null) writer.WriteAttributeString("capital", model.CapitalId);
                foreach (SettlementTierSnapshot item in model.Settlements)
                {
                    writer.WriteStartElement("settlement");
                    writer.WriteAttributeString("id", item.Id);
                    writer.WriteAttributeString("tier", Integer(item.Tier));
                    writer.WriteAttributeString("specialization", item.Specialization.ToString());
                    writer.WriteAttributeString("colonists", Integer(item.Metrics.Colonists));
                    writer.WriteAttributeString("beds", Integer(item.Metrics.Beds));
                    writer.WriteAttributeString("food", FormatDecimal(item.Metrics.Food));
                    writer.WriteAttributeString("production", Integer(item.Metrics.Production));
                    writer.WriteAttributeString("culture", Integer(item.Metrics.Culture));
                    writer.WriteAttributeString("silver", Integer(item.Metrics.Silver));
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return text.ToString();
        }

        private static string Hash(string payload)
        {
            byte[] bytes = new UTF8Encoding(false, true).GetBytes(payload);
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes);
                StringBuilder text = new StringBuilder(64);
                foreach (byte b in hash) text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return text.ToString();
            }
        }

        public static string Digest(PlayerSettlementFourTierModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            return Hash(Payload(model));
        }

        public static string Serialize(PlayerSettlementFourTierModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            string payload = Payload(model);
            return "<playerSettlementState sha256=\"" + Hash(payload) + "\">" + payload + "</playerSettlementState>";
        }

        private static string Attribute(XmlElement element, string name)
        {
            if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
            return element.GetAttribute(name);
        }

        private static int ReadInteger(XmlElement element, string name)
        {
            int value;
            if (!Int32.TryParse(Attribute(element, name), NumberStyles.None, CultureInfo.InvariantCulture, out value)) throw new FormatException("Invalid integer: " + name);
            return value;
        }

        public static PlayerSettlementFourTierModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 4000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "playerSettlementState" || root.Attributes.Count != 1 || root.ChildNodes.Count != 1) throw new FormatException("Invalid state envelope.");
            string digest = Attribute(root, "sha256");
            XmlElement payload = root.FirstChild as XmlElement;
            if (payload == null || payload.Name != "settlements" || Attribute(payload, "version") != "1") throw new FormatException("Invalid payload.");
            string capital = payload.HasAttribute("capital") ? payload.GetAttribute("capital") : null;
            List<SettlementTierSnapshot> values = new List<SettlementTierSnapshot>();
            foreach (XmlNode node in payload.ChildNodes)
            {
                XmlElement item = node as XmlElement;
                if (item == null || item.Name != "settlement" || item.HasChildNodes) throw new FormatException("Invalid settlement element.");
                decimal food;
                if (!DecimalTryParse(Attribute(item, "food"), out food)) throw new FormatException("Invalid food.");
                SettlementPeaceSpecialization specialization;
                string name = Attribute(item, "specialization");
                if (!Enum.TryParse<SettlementPeaceSpecialization>(name, false, out specialization) || !Enum.IsDefined(typeof(SettlementPeaceSpecialization), specialization)) throw new FormatException("Invalid specialization.");
                SettlementTierMetrics metrics = new SettlementTierMetrics(ReadInteger(item, "colonists"), ReadInteger(item, "beds"), food, ReadInteger(item, "production"), ReadInteger(item, "culture"), ReadInteger(item, "silver"));
                values.Add(new SettlementTierSnapshot(Attribute(item, "id"), ReadInteger(item, "tier"), specialization, metrics));
            }
            PlayerSettlementFourTierModel model = new PlayerSettlementFourTierModel(values, capital);
            // Reject extra fields, altered order, alternate encodings, and noncanonical numbers.
            if (!String.Equals(digest, Digest(model), StringComparison.Ordinal) || !String.Equals(xml, Serialize(model), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupt state.");
            return model;
        }

        private static bool DecimalTryParse(string value, out decimal result)
        {
            return Decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out result);
        }
    }
}
