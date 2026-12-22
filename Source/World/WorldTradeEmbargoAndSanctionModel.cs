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
    public sealed class WorldTradeSanction
    {
        public string Id { get; private set; }
        public string Issuer { get; private set; }
        public string Target { get; private set; }
        public string Dlc { get; private set; }
        public int StartDay { get; private set; }
        public int EndDay { get; private set; }
        public bool Embargo { get; private set; }
        public int TariffBasisPoints { get; private set; }
        public int SmugglingRiskBasisPoints { get; private set; }
        public int MinimumRelationsForRelease { get; private set; }
        public bool RequireComplianceForRelease { get; private set; }

        public WorldTradeSanction(string id, string issuer, string target, string dlc, int startDay, int endDay, bool embargo, int tariffBasisPoints, int smugglingRiskBasisPoints, int minimumRelationsForRelease, bool requireComplianceForRelease)
        {
            ValidateText(id, "id"); ValidateText(issuer, "issuer"); ValidateText(target, "target");
            if (String.Equals(issuer, target, StringComparison.Ordinal)) throw new ArgumentException("Issuer and target must differ.");
            if (dlc == null) throw new ArgumentNullException("dlc");
            if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlc");
            if (startDay < 0 || endDay < startDay) throw new ArgumentOutOfRangeException("endDay");
            if (tariffBasisPoints < 0 || tariffBasisPoints > 10000) throw new ArgumentOutOfRangeException("tariffBasisPoints");
            if (smugglingRiskBasisPoints < 0 || smugglingRiskBasisPoints > 10000) throw new ArgumentOutOfRangeException("smugglingRiskBasisPoints");
            if (minimumRelationsForRelease < -100 || minimumRelationsForRelease > 100) throw new ArgumentOutOfRangeException("minimumRelationsForRelease");
            Id = id; Issuer = issuer; Target = target; Dlc = dlc; StartDay = startDay; EndDay = endDay; Embargo = embargo;
            TariffBasisPoints = tariffBasisPoints; SmugglingRiskBasisPoints = smugglingRiskBasisPoints;
            MinimumRelationsForRelease = minimumRelationsForRelease; RequireComplianceForRelease = requireComplianceForRelease;
        }

        internal static void ValidateText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value != value.Trim()) throw new ArgumentException("A non-empty trimmed value is required.", name);
            XmlConvert.VerifyXmlChars(value);
        }

        public bool IsActive(int day, int relations, bool compliant)
        {
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            if (relations < -100 || relations > 100) throw new ArgumentOutOfRangeException("relations");
            return day >= StartDay && day <= EndDay && !(relations >= MinimumRelationsForRelease && (!RequireComplianceForRelease || compliant));
        }
    }

    public sealed class WorldTradeAssessment
    {
        public bool Embargoed { get; private set; }
        public int TariffBasisPoints { get; private set; }
        public int SmugglingRiskBasisPoints { get; private set; }
        internal WorldTradeAssessment(bool embargoed, int tariff, int risk) { Embargoed = embargoed; TariffBasisPoints = tariff; SmugglingRiskBasisPoints = risk; }
        public decimal CalculateTariff(decimal goodsValue)
        {
            if (goodsValue < 0) throw new ArgumentOutOfRangeException("goodsValue");
            return goodsValue / 10000m * TariffBasisPoints;
        }
    }

    public sealed class WorldTradeEmbargoAndSanctionModel
    {
        private readonly ReadOnlyCollection<WorldTradeSanction> sanctions;
        public ReadOnlyCollection<WorldTradeSanction> Sanctions { get { return sanctions; } }

        public WorldTradeEmbargoAndSanctionModel(IEnumerable<WorldTradeSanction> entries)
        {
            if (entries == null) throw new ArgumentNullException("entries");
            List<WorldTradeSanction> list = new List<WorldTradeSanction>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (WorldTradeSanction entry in entries)
            {
                if (entry == null) throw new ArgumentException("Null sanction.", "entries");
                if (!ids.Add(entry.Id)) throw new ArgumentException("Duplicate sanction ID.", "entries");
                list.Add(entry);
            }
            list.Sort(delegate(WorldTradeSanction a, WorldTradeSanction b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            sanctions = list.AsReadOnly();
        }

        public WorldTradeAssessment Assess(string issuer, string target, int day, int relations, bool compliant)
        {
            WorldTradeSanction.ValidateText(issuer, "issuer"); WorldTradeSanction.ValidateText(target, "target");
            if (issuer == target) throw new ArgumentException("Issuer and target must differ.");
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            if (relations < -100 || relations > 100) throw new ArgumentOutOfRangeException("relations");
            bool embargo = false; int tariff = 0; int risk = 0;
            foreach (WorldTradeSanction s in sanctions)
            {
                if (s.Issuer != issuer || s.Target != target || !s.IsActive(day, relations, compliant)) continue;
                embargo |= s.Embargo;
                tariff = (int)Math.Min(10000L, (long)tariff + s.TariffBasisPoints);
                risk = Math.Max(risk, s.SmugglingRiskBasisPoints);
            }
            return new WorldTradeAssessment(embargo, tariff, risk);
        }

        private string Payload()
        {
            StringBuilder builder = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(builder, settings))
            {
                writer.WriteStartElement("sanctions"); writer.WriteAttributeString("version", "1");
                foreach (WorldTradeSanction s in sanctions)
                {
                    writer.WriteStartElement("sanction");
                    writer.WriteAttributeString("id", s.Id); writer.WriteAttributeString("issuer", s.Issuer); writer.WriteAttributeString("target", s.Target); writer.WriteAttributeString("dlc", s.Dlc);
                    writer.WriteAttributeString("start", XmlConvert.ToString(s.StartDay)); writer.WriteAttributeString("end", XmlConvert.ToString(s.EndDay));
                    writer.WriteAttributeString("embargo", XmlConvert.ToString(s.Embargo)); writer.WriteAttributeString("tariff", XmlConvert.ToString(s.TariffBasisPoints));
                    writer.WriteAttributeString("risk", XmlConvert.ToString(s.SmugglingRiskBasisPoints)); writer.WriteAttributeString("relations", XmlConvert.ToString(s.MinimumRelationsForRelease));
                    writer.WriteAttributeString("compliance", XmlConvert.ToString(s.RequireComplianceForRelease)); writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return builder.ToString();
        }

        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public string ToXml()
        {
            return "<tradeSnapshot digest=\"" + Digest() + "\">" + Payload() + "</tradeSnapshot>";
        }

        public static WorldTradeEmbargoAndSanctionModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader source = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(source, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "tradeSnapshot" || root.Attributes.Count != 1 || !root.HasAttribute("digest") || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement payload = root.FirstChild as XmlElement;
            if (payload == null || payload.Name != "sanctions" || payload.Attributes.Count != 1 || payload.GetAttribute("version") != "1") throw new FormatException("Invalid payload.");
            List<WorldTradeSanction> list = new List<WorldTradeSanction>();
            foreach (XmlNode node in payload.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "sanction" || e.Attributes.Count != 11 || e.HasChildNodes) throw new FormatException("Invalid sanction.");
                string[] names = { "id", "issuer", "target", "dlc", "start", "end", "embargo", "tariff", "risk", "relations", "compliance" };
                foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute.");
                list.Add(new WorldTradeSanction(e.GetAttribute("id"), e.GetAttribute("issuer"), e.GetAttribute("target"), e.GetAttribute("dlc"), XmlConvert.ToInt32(e.GetAttribute("start")), XmlConvert.ToInt32(e.GetAttribute("end")), XmlConvert.ToBoolean(e.GetAttribute("embargo")), XmlConvert.ToInt32(e.GetAttribute("tariff")), XmlConvert.ToInt32(e.GetAttribute("risk")), XmlConvert.ToInt32(e.GetAttribute("relations")), XmlConvert.ToBoolean(e.GetAttribute("compliance"))));
            }
            WorldTradeEmbargoAndSanctionModel model = new WorldTradeEmbargoAndSanctionModel(list);
            if (!String.Equals(xml, model.ToXml(), StringComparison.Ordinal)) throw new FormatException("Non-canonical or invalid digest.");
            return model;
        }
    }
}
