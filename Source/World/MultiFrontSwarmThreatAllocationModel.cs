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
    public sealed class SwarmFront
    {
        public string Id { get; private set; }
        public int Weight { get; private set; }
        public int Defense { get; private set; }
        public int Casualties { get; private set; }
        public int ReliefNeed { get; private set; }

        public SwarmFront(string id, int weight, int defense, int casualties, int reliefNeed)
        {
            MultiFrontSwarmThreatAllocationModel.ValidateId(id);
            MultiFrontSwarmThreatAllocationModel.ValidateNumber(weight, 1, "weight");
            MultiFrontSwarmThreatAllocationModel.ValidateNumber(defense, 0, "defense");
            MultiFrontSwarmThreatAllocationModel.ValidateNumber(casualties, 0, "casualties");
            MultiFrontSwarmThreatAllocationModel.ValidateNumber(reliefNeed, 0, "reliefNeed");
            Id = id; Weight = weight; Defense = defense; Casualties = casualties; ReliefNeed = reliefNeed;
        }
    }

    public sealed class SwarmFrontAllocation
    {
        public string Id { get; private set; }
        public int Pressure { get; private set; }
        public int DefenseTeams { get; private set; }
        public int Relief { get; private set; }
        internal SwarmFrontAllocation(string id, int pressure, int teams, int relief)
        { Id = id; Pressure = pressure; DefenseTeams = teams; Relief = relief; }
    }

    public sealed class MultiFrontSwarmThreatAllocationModel
    {
        private const int Limit = 1000000;
        private readonly ReadOnlyCollection<SwarmFront> fronts;
        private readonly ReadOnlyCollection<string> dlcs;
        public ReadOnlyCollection<SwarmFront> Fronts { get { return fronts; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public int TotalPressure { get; private set; }
        public int AvailableTeams { get; private set; }
        public int AvailableRelief { get; private set; }

        internal static void ValidateNumber(int value, int minimum, string name)
        { if (value < minimum || value > Limit) throw new ArgumentOutOfRangeException(name); }
        internal static void ValidateId(string id)
        {
            if (String.IsNullOrEmpty(id) || id.Length > 128 || id.Trim() != id)
                throw new ArgumentException("Invalid front id.", "id");
            XmlConvert.VerifyXmlChars(id);
        }

        public MultiFrontSwarmThreatAllocationModel(IEnumerable<SwarmFront> fronts, IEnumerable<string> dlcs,
            int totalPressure, int availableTeams, int availableRelief)
        {
            if (fronts == null) throw new ArgumentNullException("fronts");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            ValidateNumber(totalPressure, 0, "totalPressure");
            ValidateNumber(availableTeams, 0, "availableTeams");
            ValidateNumber(availableRelief, 0, "availableRelief");
            List<SwarmFront> fs = new List<SwarmFront>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (SwarmFront front in fronts)
            {
                if (front == null) throw new ArgumentException("Null front.", "fronts");
                if (!ids.Add(front.Id)) throw new ArgumentException("Duplicate front.", "fronts");
                fs.Add(front);
                if (fs.Count > 10000) throw new ArgumentException("Too many fronts.", "fronts");
            }
            if (fs.Count == 0) throw new ArgumentException("At least one front is required.", "fronts");
            fs.Sort(delegate(SwarmFront a, SwarmFront b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<string> ds = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")
                    throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                ds.Add(dlc);
            }
            ds.Sort(StringComparer.Ordinal);
            this.fronts = fs.AsReadOnly(); this.dlcs = ds.AsReadOnly();
            TotalPressure = totalPressure; AvailableTeams = availableTeams; AvailableRelief = availableRelief;
        }

        // Pressure uses largest remainders. Teams cover the greatest remaining deficit;
        // relief goes to the highest casualty count first. Ties use ordinal front IDs.
        public ReadOnlyCollection<SwarmFrontAllocation> Allocate()
        {
            int n = fronts.Count; long sum = 0; int assigned = 0;
            int[] pressure = new int[n]; int[] teams = new int[n]; int[] relief = new int[n];
            long[] remainder = new long[n];
            for (int i = 0; i < n; i++) sum += fronts[i].Weight;
            for (int i = 0; i < n; i++)
            {
                long product = (long)TotalPressure * fronts[i].Weight;
                pressure[i] = (int)(product / sum); remainder[i] = product % sum; assigned += pressure[i];
            }
            while (assigned < TotalPressure)
            {
                int best = 0;
                for (int i = 1; i < n; i++) if (remainder[i] > remainder[best]) best = i;
                pressure[best]++; remainder[best] = -1; assigned++;
            }
            for (int t = 0; t < AvailableTeams; t++)
            {
                int best = -1; int deficit = 0;
                for (int i = 0; i < n; i++)
                {
                    int d = pressure[i] - fronts[i].Defense - teams[i];
                    if (d > deficit) { deficit = d; best = i; }
                }
                if (best < 0) break;
                teams[best]++;
            }
            List<int> order = new List<int>();
            for (int i = 0; i < n; i++) order.Add(i);
            order.Sort(delegate(int a, int b) {
                int c = fronts[b].Casualties.CompareTo(fronts[a].Casualties);
                return c != 0 ? c : StringComparer.Ordinal.Compare(fronts[a].Id, fronts[b].Id);
            });
            int left = AvailableRelief;
            foreach (int i in order) { relief[i] = Math.Min(left, fronts[i].ReliefNeed); left -= relief[i]; }
            List<SwarmFrontAllocation> result = new List<SwarmFrontAllocation>();
            for (int i = 0; i < n; i++) result.Add(new SwarmFrontAllocation(fronts[i].Id, pressure[i], teams[i], relief[i]));
            return result.AsReadOnly();
        }

        private static string Num(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder sb = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true;
            using (XmlWriter w = XmlWriter.Create(sb, settings))
            {
                w.WriteStartElement("allocation"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("pressure", Num(TotalPressure)); w.WriteAttributeString("teams", Num(AvailableTeams));
                w.WriteAttributeString("relief", Num(AvailableRelief));
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (SwarmFront f in fronts)
                {
                    w.WriteStartElement("front"); w.WriteAttributeString("id", f.Id); w.WriteAttributeString("weight", Num(f.Weight));
                    w.WriteAttributeString("defense", Num(f.Defense)); w.WriteAttributeString("casualties", Num(f.Casualties));
                    w.WriteAttributeString("reliefNeed", Num(f.ReliefNeed)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return sb.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder b = new StringBuilder(64);
                foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public string ToXml()
        {
            return "<snapshot digest=\"" + Digest() + "\">" + Payload() + "</snapshot>";
        }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static int Integer(XmlElement e, string name)
        {
            int n;
            if (!Int32.TryParse(e.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture, out n))
                throw new FormatException("Invalid integer.");
            return n;
        }
        public static MultiFrontSwarmThreatAllocationModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 5000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot") throw new FormatException("Invalid root.");
            Attributes(root, "digest");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid snapshot.");
            XmlElement a = (XmlElement)root.FirstChild;
            if (a.Name != "allocation" || a.GetAttribute("version") != "1") throw new FormatException("Invalid allocation.");
            Attributes(a, "version", "pressure", "teams", "relief");
            List<SwarmFront> fs = new List<SwarmFront>(); List<string> ds = new List<string>();
            foreach (XmlNode node in a.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.HasChildNodes) throw new FormatException("Invalid entry.");
                if (e.Name == "dlc") { Attributes(e, "name"); ds.Add(e.GetAttribute("name")); }
                else if (e.Name == "front")
                {
                    Attributes(e, "id", "weight", "defense", "casualties", "reliefNeed");
                    fs.Add(new SwarmFront(e.GetAttribute("id"), Integer(e, "weight"), Integer(e, "defense"),
                        Integer(e, "casualties"), Integer(e, "reliefNeed")));
                }
                else throw new FormatException("Unknown entry.");
            }
            MultiFrontSwarmThreatAllocationModel model = new MultiFrontSwarmThreatAllocationModel(fs, ds,
                Integer(a, "pressure"), Integer(a, "teams"), Integer(a, "relief"));
            if (!String.Equals(model.Digest(), root.GetAttribute("digest"), StringComparison.Ordinal))
                throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
