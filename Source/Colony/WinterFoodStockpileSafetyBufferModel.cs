using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    // Food quantities and daily consumption use the same caller-defined unit.
    public sealed class WinterFoodSite
    {
        public string Id { get; private set; }
        public bool IsHome { get; private set; }
        public decimal Stock { get; private set; }
        public decimal DailyNeed { get; private set; }

        public WinterFoodSite(string id, bool isHome, decimal stock, decimal dailyNeed)
        {
            if (String.IsNullOrEmpty(id) || id.Trim() != id || id.Length > 128)
                throw new ArgumentException("Invalid site ID.", "id");
            XmlConvert.VerifyXmlChars(id);
            if (stock < 0m || stock > 1000000000m) throw new ArgumentOutOfRangeException("stock");
            if (dailyNeed <= 0m || dailyNeed > 1000000m) throw new ArgumentOutOfRangeException("dailyNeed");
            Id = id; IsHome = isHome; Stock = stock; DailyNeed = dailyNeed;
        }

        public decimal ThirtyDayNeed { get { return DailyNeed * 30m; } }
        public decimal SafetyBuffer { get { return Stock - ThirtyDayNeed; } }
        public decimal EmergencyDailyRation { get { return Math.Min(DailyNeed, Stock / 30m); } }
    }

    public sealed class WinterFoodStockpileSafetyBufferModel
    {
        private readonly ReadOnlyCollection<WinterFoodSite> sites;
        private readonly ReadOnlyCollection<string> dlcs;
        public ReadOnlyCollection<WinterFoodSite> Sites { get { return sites; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public decimal TotalStock { get; private set; }
        public decimal TotalThirtyDayNeed { get; private set; }
        public decimal TotalSafetyBuffer { get { return TotalStock - TotalThirtyDayNeed; } }
        public bool EmergencyRationRequired { get; private set; }

        public WinterFoodStockpileSafetyBufferModel(IEnumerable<WinterFoodSite> sites, IEnumerable<string> dlcs)
        {
            if (sites == null) throw new ArgumentNullException("sites");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            List<WinterFoodSite> siteList = new List<WinterFoodSite>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            int homes = 0;
            foreach (WinterFoodSite site in sites)
            {
                if (site == null || !ids.Add(site.Id)) throw new ArgumentException("Null or duplicate site.", "sites");
                if (siteList.Count >= 10000) throw new ArgumentException("Too many sites.", "sites");
                siteList.Add(site);
                if (site.IsHome) homes++;
                TotalStock += site.Stock;
                TotalThirtyDayNeed += site.ThirtyDayNeed;
                if (site.SafetyBuffer < 0m) EmergencyRationRequired = true;
            }
            if (homes != 1) throw new ArgumentException("Exactly one home site is required.", "sites");
            siteList.Sort(delegate(WinterFoodSite a, WinterFoodSite b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<string> packs = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string pack in dlcs)
            {
                if (pack != "Royalty" && pack != "Ideology" && pack != "Biotech" && pack != "Odyssey")
                    throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(pack)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                packs.Add(pack);
            }
            packs.Sort(StringComparer.Ordinal);
            this.sites = siteList.AsReadOnly();
            this.dlcs = packs.AsReadOnly();
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("winterFood");
                w.WriteAttributeString("version", "1");
                w.WriteStartElement("dlcs");
                foreach (string pack in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", pack); w.WriteEndElement(); }
                w.WriteEndElement();
                w.WriteStartElement("sites");
                foreach (WinterFoodSite site in sites)
                {
                    w.WriteStartElement("site");
                    w.WriteAttributeString("id", site.Id);
                    w.WriteAttributeString("home", site.IsHome ? "true" : "false");
                    w.WriteAttributeString("stock", site.Stock.ToString("G29", CultureInfo.InvariantCulture));
                    w.WriteAttributeString("dailyNeed", site.DailyNeed.ToString("G29", CultureInfo.InvariantCulture));
                    w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }

        public string Digest
        {
            get
            {
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                    StringBuilder b = new StringBuilder(64);
                    foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                    return b.ToString();
                }
            }
        }

        public string ToXml()
        {
            return "<winterFoodEnvelope digest=\"" + Digest + "\">" + Payload() + "</winterFoodEnvelope>";
        }

        public static WinterFoodStockpileSafetyBufferModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement envelope = doc.DocumentElement;
            if (envelope == null || envelope.Name != "winterFoodEnvelope" || envelope.Attributes.Count != 1 || !envelope.HasAttribute("digest"))
                throw new FormatException("Invalid envelope.");
            XmlNodeList payloads = envelope.ChildNodes;
            if (payloads.Count != 1 || payloads[0].Name != "winterFood") throw new FormatException("Invalid payload.");
            XmlElement root = (XmlElement)payloads[0];
            if (root.Attributes.Count != 1 || root.GetAttribute("version") != "1" || root.ChildNodes.Count != 2 || root.ChildNodes[0].Name != "dlcs" || root.ChildNodes[1].Name != "sites")
                throw new FormatException("Invalid structure.");
            XmlElement packRoot = (XmlElement)root.ChildNodes[0];
            XmlElement siteRoot = (XmlElement)root.ChildNodes[1];
            if (packRoot.Attributes.Count != 0 || siteRoot.Attributes.Count != 0) throw new FormatException("Invalid container.");
            List<string> packs = new List<string>();
            foreach (XmlNode node in packRoot.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "dlc" || e.Attributes.Count != 1 || !e.HasAttribute("name") || e.HasChildNodes) throw new FormatException("Invalid DLC.");
                packs.Add(e.GetAttribute("name"));
            }
            List<WinterFoodSite> sites = new List<WinterFoodSite>();
            foreach (XmlNode node in siteRoot.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "site" || e.Attributes.Count != 4 || !e.HasAttribute("id") || !e.HasAttribute("home") || !e.HasAttribute("stock") || !e.HasAttribute("dailyNeed") || e.HasChildNodes) throw new FormatException("Invalid site.");
                string home = e.GetAttribute("home");
                if (home != "true" && home != "false") throw new FormatException("Invalid home flag.");
                sites.Add(new WinterFoodSite(e.GetAttribute("id"), home == "true", Decimal.Parse(e.GetAttribute("stock"), NumberStyles.Float, CultureInfo.InvariantCulture), Decimal.Parse(e.GetAttribute("dailyNeed"), NumberStyles.Float, CultureInfo.InvariantCulture)));
            }
            WinterFoodStockpileSafetyBufferModel model = new WinterFoodStockpileSafetyBufferModel(sites, packs);
            if (envelope.GetAttribute("digest") != model.Digest || xml != model.ToXml()) throw new FormatException("Digest mismatch or noncanonical XML.");
            return model;
        }
    }
}
