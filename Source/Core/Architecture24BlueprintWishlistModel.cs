using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public sealed class Architecture24Material
    {
        public string Id { get; private set; }
        public int Amount { get; private set; }
        public Architecture24Material(string id, int amount)
        {
            Architecture24BlueprintWishlistModel.ValidateId(id);
            if (amount < 0) throw new ArgumentOutOfRangeException("amount");
            Id = id; Amount = amount;
        }
    }

    public sealed class Architecture24Blueprint
    {
        public string Id { get; private set; }
        public string RequiredDlc { get; private set; }
        public int Count { get; private set; }
        public ReadOnlyCollection<Architecture24Material> Materials { get; private set; }
        // An empty DLC is represented by the explicit string Core.
        public Architecture24Blueprint(string id, string requiredDlc, int count, IEnumerable<Architecture24Material> materials)
        {
            Architecture24BlueprintWishlistModel.ValidateId(id);
            if (requiredDlc != "Core" && requiredDlc != "Royalty" && requiredDlc != "Ideology" && requiredDlc != "Biotech" && requiredDlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "requiredDlc");
            if (count < 1) throw new ArgumentOutOfRangeException("count");
            if (materials == null) throw new ArgumentNullException("materials");
            List<Architecture24Material> copy = Architecture24BlueprintWishlistModel.CopyMaterials(materials, true);
            if (copy.Count == 0) throw new ArgumentException("At least one material is required.", "materials");
            Id = id; RequiredDlc = requiredDlc; Count = count; Materials = copy.AsReadOnly();
        }
    }

    public sealed class Architecture24Balance
    {
        public string Id { get; private set; }
        public long Required { get; private set; }
        public long Available { get; private set; }
        public long Shortage { get { return Math.Max(0L, Required - Available); } }
        public long Surplus { get { return Math.Max(0L, Available - Required); } }
        internal Architecture24Balance(string id, long required, long available) { Id = id; Required = required; Available = available; }
    }

    public sealed class Architecture24BlueprintWishlistModel
    {
        public ReadOnlyCollection<Architecture24Blueprint> Blueprints { get; private set; }
        public ReadOnlyCollection<Architecture24Material> Inventory { get; private set; }

        internal static void ValidateId(string id)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (id.Length == 0 || id.Length > 128) throw new ArgumentException("Invalid ID length.", "id");
            foreach (char c in id)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.')) throw new ArgumentException("Invalid ID character.", "id");
        }

        internal static List<Architecture24Material> CopyMaterials(IEnumerable<Architecture24Material> source, bool positive)
        {
            List<Architecture24Material> result = new List<Architecture24Material>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (Architecture24Material item in source)
            {
                if (item == null) throw new ArgumentException("Null material.", "source");
                if (positive && item.Amount == 0) throw new ArgumentException("Material cost must be positive.", "source");
                if (!ids.Add(item.Id)) throw new ArgumentException("Duplicate material.", "source");
                result.Add(item);
            }
            result.Sort(delegate(Architecture24Material a, Architecture24Material b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            return result;
        }

        public Architecture24BlueprintWishlistModel(IEnumerable<Architecture24Blueprint> blueprints, IEnumerable<Architecture24Material> inventory)
        {
            if (blueprints == null) throw new ArgumentNullException("blueprints");
            if (inventory == null) throw new ArgumentNullException("inventory");
            List<Architecture24Blueprint> copy = new List<Architecture24Blueprint>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (Architecture24Blueprint item in blueprints)
            {
                if (item == null || !ids.Add(item.Id)) throw new ArgumentException("Null or duplicate blueprint.", "blueprints");
                copy.Add(item);
                if (copy.Count > 24) throw new ArgumentException("At most 24 blueprints are supported.", "blueprints");
            }
            copy.Sort(delegate(Architecture24Blueprint a, Architecture24Blueprint b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            Blueprints = copy.AsReadOnly(); Inventory = CopyMaterials(inventory, false).AsReadOnly();
        }

        public ReadOnlyCollection<Architecture24Balance> Calculate()
        {
            SortedDictionary<string, long> required = new SortedDictionary<string, long>(StringComparer.Ordinal);
            SortedDictionary<string, long> available = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (Architecture24Material item in Inventory) available.Add(item.Id, item.Amount);
            foreach (Architecture24Blueprint blueprint in Blueprints)
                foreach (Architecture24Material item in blueprint.Materials)
                {
                    long prior; required.TryGetValue(item.Id, out prior);
                    required[item.Id] = checked(prior + checked((long)item.Amount * blueprint.Count));
                }
            SortedSet<string> ids = new SortedSet<string>(required.Keys, StringComparer.Ordinal);
            ids.UnionWith(available.Keys);
            List<Architecture24Balance> result = new List<Architecture24Balance>();
            foreach (string id in ids) { long need, stock; required.TryGetValue(id, out need); available.TryGetValue(id, out stock); result.Add(new Architecture24Balance(id, need, stock)); }
            return result.AsReadOnly();
        }

        private static void WriteMaterial(XmlWriter writer, Architecture24Material material)
        {
            writer.WriteStartElement("material"); writer.WriteAttributeString("id", material.Id); writer.WriteAttributeString("amount", material.Amount.ToString(CultureInfo.InvariantCulture)); writer.WriteEndElement();
        }
        private string Payload()
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("wishlist"); writer.WriteAttributeString("version", "1");
                writer.WriteStartElement("blueprints");
                foreach (Architecture24Blueprint blueprint in Blueprints)
                {
                    writer.WriteStartElement("blueprint"); writer.WriteAttributeString("id", blueprint.Id); writer.WriteAttributeString("dlc", blueprint.RequiredDlc); writer.WriteAttributeString("count", blueprint.Count.ToString(CultureInfo.InvariantCulture));
                    foreach (Architecture24Material material in blueprint.Materials) WriteMaterial(writer, material);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement(); writer.WriteStartElement("inventory");
                foreach (Architecture24Material material in Inventory) WriteMaterial(writer, material);
                writer.WriteEndElement(); writer.WriteEndElement();
            }
            return text.ToString();
        }
        public string Digest()
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Payload());
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
        public string ToXml() { return "<architecture24 sha256=\"" + Digest() + "\">" + Payload() + "</architecture24>"; }

        private static void CheckElement(XmlElement element, string name, params string[] attributes)
        {
            if (element == null || element.Name != name || element.NamespaceURI.Length != 0 || element.Attributes.Count != attributes.Length) throw new FormatException("Unexpected XML element or attributes.");
            foreach (string attribute in attributes) if (!element.HasAttribute(attribute)) throw new FormatException("Missing XML attribute.");
        }
        private static List<XmlElement> Children(XmlElement parent)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode node in parent.ChildNodes)
            {
                XmlElement child = node as XmlElement;
                if (child == null) throw new FormatException("Unexpected XML content.");
                result.Add(child);
            }
            return result;
        }
        private static int Number(string value)
        {
            int result;
            if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out result) || result.ToString(CultureInfo.InvariantCulture) != value) throw new FormatException("Invalid integer.");
            return result;
        }
        private static List<Architecture24Material> ReadMaterials(XmlElement parent)
        {
            List<Architecture24Material> result = new List<Architecture24Material>();
            foreach (XmlElement element in Children(parent))
            {
                CheckElement(element, "material", "id", "amount");
                if (Children(element).Count != 0) throw new FormatException("Material must be empty.");
                result.Add(new Architecture24Material(element.GetAttribute("id"), Number(element.GetAttribute("amount"))));
            }
            return result;
        }
        public static Architecture24BlueprintWishlistModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.IgnoreWhitespace = true;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement; CheckElement(root, "architecture24", "sha256");
            List<XmlElement> outer = Children(root); if (outer.Count != 1) throw new FormatException("Expected one wishlist.");
            XmlElement payload = outer[0]; CheckElement(payload, "wishlist", "version"); if (payload.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<XmlElement> sections = Children(payload); if (sections.Count != 2) throw new FormatException("Expected two sections.");
            CheckElement(sections[0], "blueprints"); CheckElement(sections[1], "inventory");
            List<Architecture24Blueprint> blueprints = new List<Architecture24Blueprint>();
            foreach (XmlElement element in Children(sections[0]))
            {
                CheckElement(element, "blueprint", "id", "dlc", "count");
                blueprints.Add(new Architecture24Blueprint(element.GetAttribute("id"), element.GetAttribute("dlc"), Number(element.GetAttribute("count")), ReadMaterials(element)));
            }
            Architecture24BlueprintWishlistModel model = new Architecture24BlueprintWishlistModel(blueprints, ReadMaterials(sections[1]));
            if (!String.Equals(root.GetAttribute("sha256"), model.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
