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
    public enum CommissionKind { Weapon, Armor, Relic }

    public sealed class CommissionMaterial
    {
        public string Id { get; private set; }
        public int Quality { get; private set; }
        public int Weight { get; private set; }
        public CommissionMaterial(string id, int quality, int weight)
        {
            MasterworkCommissionQueueModel.CheckId(id, "id");
            if (quality < 0 || quality > 100) throw new ArgumentOutOfRangeException("quality");
            if (weight < 1 || weight > 10000) throw new ArgumentOutOfRangeException("weight");
            Id = id; Quality = quality; Weight = weight;
        }
    }

    public sealed class MasterworkCommission
    {
        private readonly ReadOnlyCollection<CommissionMaterial> materials;
        public string Id { get; private set; }
        public CommissionKind Kind { get; private set; }
        public string Dlc { get; private set; }
        public int DueTick { get; private set; }
        public int BaseFame { get; private set; }
        public IList<CommissionMaterial> Materials { get { return materials; } }
        public int WeightedQuality { get; private set; }
        public MasterworkCommission(string id, CommissionKind kind, string dlc, int dueTick, int baseFame, IEnumerable<CommissionMaterial> materials)
        {
            MasterworkCommissionQueueModel.CheckId(id, "id");
            if (!Enum.IsDefined(typeof(CommissionKind), kind)) throw new ArgumentOutOfRangeException("kind");
            if (dlc == null) throw new ArgumentNullException("dlc");
            if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlc");
            if (dueTick < 0) throw new ArgumentOutOfRangeException("dueTick");
            if (baseFame < 0 || baseFame > 1000000) throw new ArgumentOutOfRangeException("baseFame");
            if (materials == null) throw new ArgumentNullException("materials");
            List<CommissionMaterial> copy = new List<CommissionMaterial>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            long total = 0, weighted = 0;
            foreach (CommissionMaterial material in materials)
            {
                if (material == null) throw new ArgumentException("Null material.", "materials");
                if (!ids.Add(material.Id)) throw new ArgumentException("Duplicate material.", "materials");
                if (copy.Count >= 1000) throw new ArgumentException("Too many materials.", "materials");
                copy.Add(material); total += material.Weight; weighted += (long)material.Quality * material.Weight;
            }
            if (copy.Count == 0) throw new ArgumentException("Materials required.", "materials");
            copy.Sort(delegate(CommissionMaterial a, CommissionMaterial b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            Id = id; Kind = kind; Dlc = dlc; DueTick = dueTick; BaseFame = baseFame;
            this.materials = copy.AsReadOnly(); WeightedQuality = (int)(weighted / total);
        }
        // On-time completion earns the weighted quality percentage of base fame; late earns half.
        public int FameAt(int completionTick)
        {
            if (completionTick < 0) throw new ArgumentOutOfRangeException("completionTick");
            long fame = (long)BaseFame * WeightedQuality / 100;
            if (completionTick > DueTick) fame /= 2;
            return (int)fame;
        }
    }

    public sealed class MasterworkCommissionQueueModel
    {
        private readonly ReadOnlyCollection<MasterworkCommission> orders;
        public IList<MasterworkCommission> Orders { get { return orders; } }
        internal static void CheckId(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128 || value.Trim() != value) throw new ArgumentException("Invalid identifier.", name);
            XmlConvert.VerifyXmlChars(value);
        }
        public MasterworkCommissionQueueModel(IEnumerable<MasterworkCommission> orders)
        {
            if (orders == null) throw new ArgumentNullException("orders");
            List<MasterworkCommission> copy = new List<MasterworkCommission>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (MasterworkCommission order in orders)
            {
                if (order == null) throw new ArgumentException("Null order.", "orders");
                if (!ids.Add(order.Id)) throw new ArgumentException("Duplicate order.", "orders");
                if (copy.Count >= 10000) throw new ArgumentException("Too many orders.", "orders");
                copy.Add(order);
            }
            this.orders = copy.AsReadOnly();
        }
        public MasterworkCommissionQueueModel Enqueue(MasterworkCommission order)
        {
            if (order == null) throw new ArgumentNullException("order");
            List<MasterworkCommission> copy = new List<MasterworkCommission>(orders); copy.Add(order);
            return new MasterworkCommissionQueueModel(copy);
        }
        public MasterworkCommissionQueueModel Dequeue()
        {
            if (orders.Count == 0) throw new InvalidOperationException("Queue is empty.");
            List<MasterworkCommission> copy = new List<MasterworkCommission>(orders); copy.RemoveAt(0);
            return new MasterworkCommissionQueueModel(copy);
        }
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder result = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(result, settings))
            {
                w.WriteStartElement("Queue"); w.WriteAttributeString("version", "1");
                foreach (MasterworkCommission o in orders)
                {
                    w.WriteStartElement("Order"); w.WriteAttributeString("id", o.Id); w.WriteAttributeString("kind", o.Kind.ToString()); w.WriteAttributeString("dlc", o.Dlc); w.WriteAttributeString("due", Number(o.DueTick)); w.WriteAttributeString("fame", Number(o.BaseFame));
                    foreach (CommissionMaterial m in o.Materials)
                    {
                        w.WriteStartElement("Material"); w.WriteAttributeString("id", m.Id); w.WriteAttributeString("quality", Number(m.Quality)); w.WriteAttributeString("weight", Number(m.Weight)); w.WriteEndElement();
                    }
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return result.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder s = new StringBuilder(64);
                foreach (byte b in bytes) s.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return s.ToString();
            }
        }
        public string ToXml() { return "<Snapshot digest=\"" + Digest() + "\">" + Payload() + "</Snapshot>"; }
        private static int ParseNumber(string value) { return Int32.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture); }
        public static MasterworkCommissionQueueModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 10000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "Snapshot" || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement queue = root.FirstChild as XmlElement;
            if (queue == null || queue.Name != "Queue") throw new FormatException("Invalid queue.");
            List<MasterworkCommission> orders = new List<MasterworkCommission>();
            foreach (XmlNode node in queue.ChildNodes)
            {
                XmlElement o = node as XmlElement;
                if (o == null || o.Name != "Order") throw new FormatException("Invalid order.");
                CommissionKind kind;
                if (!Enum.TryParse<CommissionKind>(o.GetAttribute("kind"), false, out kind) || !Enum.IsDefined(typeof(CommissionKind), kind)) throw new FormatException("Invalid kind.");
                List<CommissionMaterial> materials = new List<CommissionMaterial>();
                foreach (XmlNode child in o.ChildNodes)
                {
                    XmlElement m = child as XmlElement;
                    if (m == null || m.Name != "Material" || m.HasChildNodes) throw new FormatException("Invalid material.");
                    materials.Add(new CommissionMaterial(m.GetAttribute("id"), ParseNumber(m.GetAttribute("quality")), ParseNumber(m.GetAttribute("weight"))));
                }
                orders.Add(new MasterworkCommission(o.GetAttribute("id"), kind, o.GetAttribute("dlc"), ParseNumber(o.GetAttribute("due")), ParseNumber(o.GetAttribute("fame")), materials));
            }
            MasterworkCommissionQueueModel result = new MasterworkCommissionQueueModel(orders);
            if (!String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupted snapshot.");
            return result;
        }
    }
}
