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
    // Planning assumptions only: protected animals retain a configurable fraction of carrying capacity.
    public sealed class LivestockAnimal
    {
        public string Id { get; private set; }
        public decimal Capacity { get; private set; }
        public decimal DailyFeed { get; private set; }
        public bool Breeding { get; private set; }
        public bool Injured { get; private set; }

        public LivestockAnimal(string id, decimal capacity, decimal dailyFeed, bool breeding, bool injured)
        {
            LivestockSnapshot.CheckId(id);
            if (capacity < 0 || capacity > 1000000) throw new ArgumentOutOfRangeException("capacity");
            if (dailyFeed < 0 || dailyFeed > 1000000) throw new ArgumentOutOfRangeException("dailyFeed");
            Id = id; Capacity = capacity; DailyFeed = dailyFeed; Breeding = breeding; Injured = injured;
        }
    }

    public sealed class LivestockSnapshot
    {
        private readonly ReadOnlyCollection<LivestockAnimal> animals;
        private readonly ReadOnlyCollection<string> dlcs;
        public ReadOnlyCollection<LivestockAnimal> Animals { get { return animals; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public int WinterDays { get; private set; }
        public decimal FeedStock { get; private set; }
        public decimal Cargo { get; private set; }
        public decimal BreedingCapacityFraction { get; private set; }
        public decimal InjuryCapacityFraction { get; private set; }

        public LivestockSnapshot(IEnumerable<LivestockAnimal> animals, IEnumerable<string> dlcs, int winterDays,
            decimal feedStock, decimal cargo, decimal breedingCapacityFraction, decimal injuryCapacityFraction)
        {
            if (animals == null) throw new ArgumentNullException("animals");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (winterDays < 0 || winterDays > 10000) throw new ArgumentOutOfRangeException("winterDays");
            if (feedStock < 0 || feedStock > 1000000000) throw new ArgumentOutOfRangeException("feedStock");
            if (cargo < 0 || cargo > 1000000000) throw new ArgumentOutOfRangeException("cargo");
            if (breedingCapacityFraction < 0 || breedingCapacityFraction > 1) throw new ArgumentOutOfRangeException("breedingCapacityFraction");
            if (injuryCapacityFraction < 0 || injuryCapacityFraction > 1) throw new ArgumentOutOfRangeException("injuryCapacityFraction");
            List<LivestockAnimal> a = new List<LivestockAnimal>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (LivestockAnimal item in animals)
            {
                if (item == null) throw new ArgumentException("Null animal.", "animals");
                if (!ids.Add(item.Id)) throw new ArgumentException("Duplicate animal ID.", "animals");
                if (a.Count >= 10000) throw new ArgumentException("Too many animals.", "animals");
                a.Add(item);
            }
            if (a.Count == 0) throw new ArgumentException("At least one animal is required.", "animals");
            a.Sort(delegate(LivestockAnimal x, LivestockAnimal y) { return StringComparer.Ordinal.Compare(x.Id, y.Id); });
            List<string> d = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string item in dlcs)
            {
                if (item != "Royalty" && item != "Ideology" && item != "Biotech" && item != "Odyssey")
                    throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(item)) throw new ArgumentException("Duplicate DLC.", "dlcs");
                d.Add(item);
            }
            d.Sort(StringComparer.Ordinal);
            this.animals = a.AsReadOnly(); this.dlcs = d.AsReadOnly();
            WinterDays = winterDays; FeedStock = feedStock; Cargo = cargo;
            BreedingCapacityFraction = breedingCapacityFraction; InjuryCapacityFraction = injuryCapacityFraction;
        }

        internal static void CheckId(string id)
        {
            if (String.IsNullOrEmpty(id) || id.Length > 128 || id.Trim() != id) throw new ArgumentException("Invalid ID.", "id");
            foreach (char c in id) if (Char.IsControl(c) || Char.IsSurrogate(c)) throw new ArgumentException("Invalid ID.", "id");
        }

        public decimal EffectiveCapacity
        {
            get
            {
                decimal sum = 0;
                foreach (LivestockAnimal a in animals)
                {
                    decimal fraction = 1;
                    if (a.Breeding) fraction = Math.Min(fraction, BreedingCapacityFraction);
                    if (a.Injured) fraction = Math.Min(fraction, InjuryCapacityFraction);
                    sum += a.Capacity * fraction;
                }
                return sum;
            }
        }
        public decimal WinterFeedRequired { get { decimal n = 0; foreach (LivestockAnimal a in animals) n += a.DailyFeed; return n * WinterDays; } }
        public decimal FeedShortfall { get { return Math.Max(0, WinterFeedRequired - FeedStock); } }
        public decimal CargoShortfall { get { return Math.Max(0, Cargo - EffectiveCapacity); } }
    }

    public static class ColonyLivestockAndPackAnimalModel
    {
        private static string Number(decimal n) { return n.ToString("0.############################", CultureInfo.InvariantCulture); }
        private static string Payload(LivestockSnapshot s)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("livestock");
                w.WriteAttributeString("days", s.WinterDays.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("feed", Number(s.FeedStock)); w.WriteAttributeString("cargo", Number(s.Cargo));
                w.WriteAttributeString("breedingFraction", Number(s.BreedingCapacityFraction)); w.WriteAttributeString("injuryFraction", Number(s.InjuryCapacityFraction));
                foreach (string d in s.Dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (LivestockAnimal a in s.Animals)
                {
                    w.WriteStartElement("animal"); w.WriteAttributeString("id", a.Id); w.WriteAttributeString("capacity", Number(a.Capacity));
                    w.WriteAttributeString("feed", Number(a.DailyFeed)); w.WriteAttributeString("breeding", a.Breeding ? "true" : "false");
                    w.WriteAttributeString("injured", a.Injured ? "true" : "false"); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Digest(LivestockSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(snapshot)));
                StringBuilder b = new StringBuilder(); foreach (byte x in bytes) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString();
            }
        }
        public static string Serialize(LivestockSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            return "<envelope sha256=\"" + Digest(snapshot) + "\">" + Payload(snapshot) + "</envelope>";
        }
        private static decimal DecimalValue(string s) { return Decimal.Parse(s, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture); }
        private static bool BoolValue(string s) { if (s == "true") return true; if (s == "false") return false; throw new FormatException("Invalid Boolean."); }
        public static LivestockSnapshot Deserialize(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.", "xml");
            if (xml.Length > 4000000) throw new ArgumentException("XML too large.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement envelope = doc.DocumentElement;
            if (envelope == null || envelope.Name != "envelope") throw new FormatException("Invalid envelope.");
            XmlElement root = envelope.FirstChild as XmlElement;
            if (root == null || root.Name != "livestock") throw new FormatException("Invalid payload.");
            List<LivestockAnimal> animals = new List<LivestockAnimal>(); List<string> dlcs = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null) throw new FormatException("Invalid payload node.");
                if (e.Name == "dlc") dlcs.Add(e.GetAttribute("name"));
                else if (e.Name == "animal") animals.Add(new LivestockAnimal(e.GetAttribute("id"), DecimalValue(e.GetAttribute("capacity")), DecimalValue(e.GetAttribute("feed")), BoolValue(e.GetAttribute("breeding")), BoolValue(e.GetAttribute("injured"))));
                else throw new FormatException("Invalid payload element.");
            }
            LivestockSnapshot result = new LivestockSnapshot(animals, dlcs, Int32.Parse(root.GetAttribute("days"), NumberStyles.None, CultureInfo.InvariantCulture), DecimalValue(root.GetAttribute("feed")), DecimalValue(root.GetAttribute("cargo")), DecimalValue(root.GetAttribute("breedingFraction")), DecimalValue(root.GetAttribute("injuryFraction")));
            if (!String.Equals(xml, Serialize(result), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return result;
        }
    }
}
