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
    // Standalone planning model. Percentages use integer arithmetic, rounded down.
    public enum SphereCorridorMode { Land, Sea, Gravship }

    public sealed class SphereCorridor
    {
        public string Id { get; private set; }
        public string From { get; private set; }
        public string To { get; private set; }
        public SphereCorridorMode Mode { get; private set; }
        public int Friction { get; private set; }
        public int Capacity { get; private set; }
        public int Disruption { get; private set; }
        public int DeliveredCapacity { get { return (int)((long)Capacity * (100 - Disruption) * (100 - Friction) / 10000); } }
        public bool IsCut { get { return DeliveredCapacity == 0; } }

        public SphereCorridor(string id, string from, string to, SphereCorridorMode mode, int friction, int capacity, int disruption)
        {
            SphereBorderFrictionAndCorridorModel.CheckId(id, "id");
            SphereBorderFrictionAndCorridorModel.CheckNation(from);
            SphereBorderFrictionAndCorridorModel.CheckNation(to);
            if (from == to) throw new ArgumentException("Corridor endpoints must differ.");
            if (!Enum.IsDefined(typeof(SphereCorridorMode), mode)) throw new ArgumentOutOfRangeException("mode");
            if (friction < 0 || friction > 100) throw new ArgumentOutOfRangeException("friction");
            if (capacity < 1 || capacity > 1000000) throw new ArgumentOutOfRangeException("capacity");
            if (disruption < 0 || disruption > 100) throw new ArgumentOutOfRangeException("disruption");
            Id = id; From = from; To = to; Mode = mode; Friction = friction; Capacity = capacity; Disruption = disruption;
        }
    }

    public sealed class SphereBorderFrictionAndCorridorModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<SphereCorridor> corridors;
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public ReadOnlyCollection<SphereCorridor> Corridors { get { return corridors; } }

        internal static void CheckId(string id, string parameter)
        {
            if (String.IsNullOrEmpty(id) || id.Length > 80) throw new ArgumentException("Invalid identifier.", parameter);
            foreach (char c in id) if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9') && c != '_' && c != '-') throw new ArgumentException("Invalid identifier.", parameter);
        }
        internal static void CheckNation(string nation)
        {
            if (nation != "Starmound" && nation != "Irontree" && nation != "Forge" && nation != "Whitecrown" && nation != "Tidering" && nation != "Skymark") throw new ArgumentException("Unknown nation.", "nation");
        }
        private static void CheckDlc(string dlc)
        {
            if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unknown DLC.", "dlc");
        }
        public SphereBorderFrictionAndCorridorModel(IEnumerable<string> enabledDlcs, IEnumerable<SphereCorridor> routes)
        {
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            if (routes == null) throw new ArgumentNullException("routes");
            List<string> d = new List<string>();
            HashSet<string> seenD = new HashSet<string>(StringComparer.Ordinal);
            foreach (string item in enabledDlcs) { CheckDlc(item); if (!seenD.Add(item)) throw new ArgumentException("Duplicate DLC."); d.Add(item); }
            d.Sort(StringComparer.Ordinal);
            List<SphereCorridor> c = new List<SphereCorridor>();
            HashSet<string> seenC = new HashSet<string>(StringComparer.Ordinal);
            foreach (SphereCorridor item in routes)
            {
                if (item == null) throw new ArgumentException("Null corridor.");
                if (!seenC.Add(item.Id)) throw new ArgumentException("Duplicate corridor identifier.");
                if (item.Mode == SphereCorridorMode.Gravship && !seenD.Contains("Odyssey")) throw new ArgumentException("Gravship requires Odyssey.");
                c.Add(item);
            }
            c.Sort(delegate(SphereCorridor a, SphereCorridor b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            dlcs = d.AsReadOnly(); corridors = c.AsReadOnly();
        }
        // Maximum deliverable amount between two nations through directed corridors.
        // A residual network accounts for shared bottlenecks and alternative routes.
        public long Supply(string from, string to)
        {
            CheckNation(from); CheckNation(to);
            if (from == to) throw new ArgumentException("Endpoints must differ.");
            string[] names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
            int source = Array.IndexOf(names, from), sink = Array.IndexOf(names, to);
            long[,] residual = new long[6, 6];
            foreach (SphereCorridor route in corridors) residual[Array.IndexOf(names, route.From), Array.IndexOf(names, route.To)] += route.DeliveredCapacity;
            long total = 0;
            while (true)
            {
                int[] parent = { -1, -1, -1, -1, -1, -1 }; parent[source] = source;
                Queue<int> queue = new Queue<int>(); queue.Enqueue(source);
                while (queue.Count > 0 && parent[sink] < 0)
                {
                    int u = queue.Dequeue();
                    for (int v = 0; v < 6; v++) if (parent[v] < 0 && residual[u, v] > 0) { parent[v] = u; queue.Enqueue(v); }
                }
                if (parent[sink] < 0) return total;
                long amount = Int64.MaxValue;
                for (int v = sink; v != source; v = parent[v]) amount = Math.Min(amount, residual[parent[v], v]);
                for (int v = sink; v != source; v = parent[v]) { residual[parent[v], v] -= amount; residual[v, parent[v]] += amount; }
                total += amount;
            }
        }
        public bool IsSupplyCut(string from, string to) { return Supply(from, to) == 0; }
        private string Payload()
        {
            StringBuilder s = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(s, settings))
            {
                w.WriteStartElement("Sphere"); w.WriteAttributeString("version", "1");
                foreach (string dlc in dlcs) { w.WriteStartElement("Dlc"); w.WriteAttributeString("name", dlc); w.WriteEndElement(); }
                foreach (SphereCorridor c in corridors)
                {
                    w.WriteStartElement("Corridor"); w.WriteAttributeString("id", c.Id); w.WriteAttributeString("from", c.From); w.WriteAttributeString("to", c.To);
                    w.WriteAttributeString("mode", c.Mode.ToString()); w.WriteAttributeString("friction", XmlConvert.ToString(c.Friction));
                    w.WriteAttributeString("capacity", XmlConvert.ToString(c.Capacity)); w.WriteAttributeString("disruption", XmlConvert.ToString(c.Disruption)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return s.ToString();
        }
        public string Digest()
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Payload());
            using (SHA256 hash = SHA256.Create())
            {
                StringBuilder result = new StringBuilder();
                foreach (byte b in hash.ComputeHash(bytes)) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public string ToXml() { return "<Snapshot digest=\"" + Digest() + "\">" + Payload() + "</Snapshot>"; }
        public static SphereBorderFrictionAndCorridorModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "Snapshot") throw new FormatException("Invalid snapshot.");
            XmlElement sphere = root.SelectSingleNode("Sphere") as XmlElement;
            if (sphere == null) throw new FormatException("Missing sphere.");
            List<string> d = new List<string>(); List<SphereCorridor> c = new List<SphereCorridor>();
            foreach (XmlNode node in sphere.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null) throw new FormatException("Invalid element.");
                if (e.Name == "Dlc") d.Add(e.GetAttribute("name"));
                else if (e.Name == "Corridor")
                {
                    SphereCorridorMode mode;
                    if (!Enum.TryParse<SphereCorridorMode>(e.GetAttribute("mode"), false, out mode) || !Enum.IsDefined(typeof(SphereCorridorMode), mode)) throw new FormatException("Invalid mode.");
                    c.Add(new SphereCorridor(e.GetAttribute("id"), e.GetAttribute("from"), e.GetAttribute("to"), mode, XmlConvert.ToInt32(e.GetAttribute("friction")), XmlConvert.ToInt32(e.GetAttribute("capacity")), XmlConvert.ToInt32(e.GetAttribute("disruption"))));
                }
                else throw new FormatException("Unknown element.");
            }
            SphereBorderFrictionAndCorridorModel model = new SphereBorderFrictionAndCorridorModel(d, c);
            if (!String.Equals(document.OuterXml, model.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupted snapshot.");
            return model;
        }
    }
}
