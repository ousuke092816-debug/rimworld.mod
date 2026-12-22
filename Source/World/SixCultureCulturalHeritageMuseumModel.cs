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
    public enum MuseumCollectionKind { Specialty = 0, Heirloom = 1, Landmark = 2 }

    public sealed class MuseumCollectionItem
    {
        public MuseumCollectionKind Kind { get; private set; }
        public int Id { get; private set; }
        public MuseumCollectionItem(MuseumCollectionKind kind, int id)
        {
            int maximum;
            switch (kind)
            {
                case MuseumCollectionKind.Specialty: maximum = 60; break;
                case MuseumCollectionKind.Heirloom: maximum = 18; break;
                case MuseumCollectionKind.Landmark: maximum = 24; break;
                default: throw new ArgumentOutOfRangeException("kind");
            }
            if (id < 1 || id > maximum) throw new ArgumentOutOfRangeException("id");
            Kind = kind; Id = id;
        }
    }

    public sealed class SixCultureCulturalHeritageMuseumModel
    {
        private readonly ReadOnlyCollection<MuseumCollectionItem> items;
        private readonly ReadOnlyCollection<string> dlcs;
        public ReadOnlyCollection<MuseumCollectionItem> Items { get { return items; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public int SpecialtyCount { get; private set; }
        public int HeirloomCount { get; private set; }
        public int LandmarkCount { get; private set; }
        // A full collection scores 150; tier thresholds are 0, 25, 60, 100 and 150.
        public int PrestigeScore { get { return SpecialtyCount + HeirloomCount * 2 + LandmarkCount * 2 + (SpecialtyCount == 60 && HeirloomCount == 18 && LandmarkCount == 24 ? 6 : 0); } }
        public int PrestigeTier { get { int s = PrestigeScore; return s >= 150 ? 4 : s >= 100 ? 3 : s >= 60 ? 2 : s >= 25 ? 1 : 0; } }
        // Relative attraction points, with an additional bonus for each complete category.
        public int TourismAttraction { get { return PrestigeScore + PrestigeTier * 10 + (SpecialtyCount == 60 ? 10 : 0) + (HeirloomCount == 18 ? 10 : 0) + (LandmarkCount == 24 ? 10 : 0); } }

        public SixCultureCulturalHeritageMuseumModel(IEnumerable<MuseumCollectionItem> collection, IEnumerable<string> enabledDlcs)
        {
            if (collection == null) throw new ArgumentNullException("collection");
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            List<MuseumCollectionItem> copy = new List<MuseumCollectionItem>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (MuseumCollectionItem item in collection)
            {
                if (item == null) throw new ArgumentException("Collection contains null.", "collection");
                MuseumCollectionItem safe = new MuseumCollectionItem(item.Kind, item.Id);
                string key = ((int)safe.Kind).ToString(CultureInfo.InvariantCulture) + ":" + safe.Id.ToString(CultureInfo.InvariantCulture);
                if (!seen.Add(key)) throw new ArgumentException("Duplicate collection item.", "collection");
                copy.Add(safe);
                if (safe.Kind == MuseumCollectionKind.Specialty) SpecialtyCount++;
                else if (safe.Kind == MuseumCollectionKind.Heirloom) HeirloomCount++;
                else LandmarkCount++;
            }
            copy.Sort(delegate(MuseumCollectionItem a, MuseumCollectionItem b) { int c = a.Kind.CompareTo(b.Kind); return c != 0 ? c : a.Id.CompareTo(b.Id); });
            List<string> dcopy = new List<string>();
            seen.Clear();
            foreach (string dlc in enabledDlcs)
            {
                if (dlc == null) throw new ArgumentException("DLC is null.", "enabledDlcs");
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "enabledDlcs");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "enabledDlcs");
                dcopy.Add(dlc);
            }
            dcopy.Sort(StringComparer.Ordinal);
            items = copy.AsReadOnly(); dlcs = dcopy.AsReadOnly();
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None }))
            {
                w.WriteStartElement("Museum"); w.WriteAttributeString("version", "1");
                foreach (string dlc in dlcs) { w.WriteStartElement("Dlc"); w.WriteAttributeString("name", dlc); w.WriteEndElement(); }
                foreach (MuseumCollectionItem item in items) { w.WriteStartElement("Item"); w.WriteAttributeString("kind", item.Kind.ToString()); w.WriteAttributeString("id", item.Id.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement(); }
                w.WriteEndElement();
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
                    StringBuilder result = new StringBuilder(64);
                    foreach (byte value in hash) result.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                    return result.ToString();
                }
            }
        }
        public string ToXml()
        {
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.LoadXml(Payload());
            doc.DocumentElement.SetAttribute("sha256", Digest);
            return doc.OuterXml;
        }
        public static SixCultureCulturalHeritageMuseumModel FromXml(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is empty.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreWhitespace = true, MaxCharactersInDocument = 100000 };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "Museum" || root.NamespaceURI.Length != 0 || root.Attributes.Count != 2 || root.GetAttribute("version") != "1" || !root.HasAttribute("sha256")) throw new FormatException("Invalid museum root.");
            foreach (XmlNode node in doc.ChildNodes) if (node != root && node.NodeType != XmlNodeType.XmlDeclaration && node.NodeType != XmlNodeType.Whitespace) throw new FormatException("Unexpected document content.");
            List<MuseumCollectionItem> collection = new List<MuseumCollectionItem>(); List<string> enabled = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.NamespaceURI.Length != 0 || e.HasChildNodes) throw new FormatException("Invalid museum entry.");
                if (e.Name == "Dlc" && e.Attributes.Count == 1 && e.HasAttribute("name")) enabled.Add(e.GetAttribute("name"));
                else if (e.Name == "Item" && e.Attributes.Count == 2 && e.HasAttribute("kind") && e.HasAttribute("id"))
                {
                    MuseumCollectionKind kind; string k = e.GetAttribute("kind");
                    if (k == "Specialty") kind = MuseumCollectionKind.Specialty; else if (k == "Heirloom") kind = MuseumCollectionKind.Heirloom; else if (k == "Landmark") kind = MuseumCollectionKind.Landmark; else throw new FormatException("Invalid kind.");
                    int id; string value = e.GetAttribute("id");
                    if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out id) || id.ToString(CultureInfo.InvariantCulture) != value) throw new FormatException("Invalid id.");
                    collection.Add(new MuseumCollectionItem(kind, id));
                }
                else throw new FormatException("Unexpected museum entry.");
            }
            SixCultureCulturalHeritageMuseumModel model = new SixCultureCulturalHeritageMuseumModel(collection, enabled);
            if (!String.Equals(root.GetAttribute("sha256"), model.Digest, StringComparison.Ordinal)) throw new FormatException("Museum digest mismatch.");
            return model;
        }
    }
}
