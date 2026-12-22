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
    public enum FiveSpecialty { Farming, Mining, Forging, Trading, Medical }

    // A caller-supplied average aptitude, expressed as a percentage (0..200).
    public sealed class FiveSpecialtyAllocation
    {
        public FiveSpecialty Specialty { get; private set; }
        public int Workers { get; private set; }
        public int AptitudePercent { get; private set; }

        public FiveSpecialtyAllocation(FiveSpecialty specialty, int workers, int aptitudePercent)
        {
            if ((int)specialty < 0 || (int)specialty >= 5) throw new ArgumentOutOfRangeException("specialty");
            if (workers < 0 || workers > 100) throw new ArgumentOutOfRangeException("workers");
            if (aptitudePercent < 0 || aptitudePercent > 200) throw new ArgumentOutOfRangeException("aptitudePercent");
            Specialty = specialty; Workers = workers; AptitudePercent = aptitudePercent;
        }
    }

    // Detached planning snapshot, not native game balance or a physical production ledger.
    // Marginal worker weights: 1..5 = 100%, 6..10 = 75%, 11..20 = 50%,
    // 21..100 = 25%. Base milli-units per effective worker: 1000, 800,
    // 600, 700, 500 in enum order. Output is floored once after multiplying
    // by average aptitude and food supply (0..100%); no minimum output.
    public sealed class DelegatedFiveSpecialtyOutputCurveModel
    {
        private static readonly int[] BaseMilliUnits = { 1000, 800, 600, 700, 500 };
        private static readonly string[] SupportedDlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<FiveSpecialtyAllocation> allocations;
        private readonly ReadOnlyCollection<string> dlc;

        public string SiteId { get; private set; }
        public int FoodSupplyPercent { get; private set; }
        public ReadOnlyCollection<FiveSpecialtyAllocation> Allocations { get { return allocations; } }
        public ReadOnlyCollection<string> Dlc { get { return dlc; } }

        public DelegatedFiveSpecialtyOutputCurveModel(string siteId, int foodSupplyPercent,
            IEnumerable<FiveSpecialtyAllocation> allocations, IEnumerable<string> dlc)
        {
            CheckId(siteId);
            if (foodSupplyPercent < 0 || foodSupplyPercent > 100) throw new ArgumentOutOfRangeException("foodSupplyPercent");
            if (allocations == null) throw new ArgumentNullException("allocations");
            if (dlc == null) throw new ArgumentNullException("dlc");
            FiveSpecialtyAllocation[] ordered = new FiveSpecialtyAllocation[5];
            foreach (FiveSpecialtyAllocation allocation in allocations)
            {
                if (allocation == null) throw new ArgumentException("Null allocation.", "allocations");
                int index = (int)allocation.Specialty;
                if (ordered[index] != null) throw new ArgumentException("Duplicate specialty.", "allocations");
                ordered[index] = allocation;
            }
            foreach (FiveSpecialtyAllocation allocation in ordered)
                if (allocation == null) throw new ArgumentException("All five specialties are required.", "allocations");
            bool[] enabled = new bool[4];
            foreach (string item in dlc)
            {
                if (item == null) throw new ArgumentException("Null DLC.", "dlc");
                int index = Array.IndexOf(SupportedDlc, item);
                if (index < 0) throw new ArgumentException("Unsupported DLC.", "dlc");
                if (enabled[index]) throw new ArgumentException("Duplicate DLC.", "dlc");
                enabled[index] = true;
            }
            List<string> names = new List<string>();
            for (int i = 0; i < enabled.Length; i++) if (enabled[i]) names.Add(SupportedDlc[i]);
            SiteId = siteId; FoodSupplyPercent = foodSupplyPercent;
            this.allocations = new List<FiveSpecialtyAllocation>(ordered).AsReadOnly();
            this.dlc = names.AsReadOnly();
        }

        private static void CheckId(string id)
        {
            if (id == null) throw new ArgumentNullException("siteId");
            if (String.IsNullOrWhiteSpace(id) || id.Length > 128 || id != id.Trim() ||
                id.IndexOfAny(new char[] { '\r', '\n', '\t' }) >= 0 ||
                id.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid site identifier.", "siteId");
            XmlConvert.VerifyXmlChars(id);
        }

        public long OutputMilliUnits(FiveSpecialty specialty)
        {
            int index = (int)specialty;
            if (index < 0 || index >= 5) throw new ArgumentOutOfRangeException("specialty");
            FiveSpecialtyAllocation allocation = allocations[index];
            int count = allocation.Workers;
            int quarters = Math.Min(count, 5) * 4 + Math.Min(Math.Max(count - 5, 0), 5) * 3 +
                Math.Min(Math.Max(count - 10, 0), 10) * 2 + Math.Max(count - 20, 0);
            return (long)quarters * BaseMilliUnits[index] * allocation.AptitudePercent * FoodSupplyPercent / 40000L;
        }

        public string StateDigest { get { return Digest(Payload()); } }

        private string Payload()
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize };
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("curve");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("site", SiteId);
                writer.WriteAttributeString("food", FoodSupplyPercent.ToString(CultureInfo.InvariantCulture));
                foreach (string name in dlc)
                {
                    writer.WriteStartElement("dlc"); writer.WriteAttributeString("name", name); writer.WriteEndElement();
                }
                foreach (FiveSpecialtyAllocation allocation in allocations)
                {
                    writer.WriteStartElement("allocation");
                    writer.WriteAttributeString("specialty", allocation.Specialty.ToString());
                    writer.WriteAttributeString("workers", allocation.Workers.ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("aptitude", allocation.AptitudePercent.ToString(CultureInfo.InvariantCulture));
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return buffer.ToString();
        }

        private static string Digest(string payload)
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(payload));
                StringBuilder result = new StringBuilder(64);
                foreach (byte value in bytes) result.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public string Serialize()
        {
            string payload = Payload();
            return "<outputCurveState digest=\"" + Digest(payload) + "\">" + payload + "</outputCurveState>";
        }

        private static string Attribute(XmlElement element, string name)
        {
            if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
            return element.GetAttribute(name);
        }

        private static int Number(XmlElement element, string name)
        {
            return Int32.Parse(Attribute(element, name), NumberStyles.None, CultureInfo.InvariantCulture);
        }

        public static DelegatedFiveSpecialtyOutputCurveModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 100000 };
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "outputCurveState" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid root.");
            XmlElement curve = (XmlElement)root.FirstChild;
            if (curve.Name != "curve" || Attribute(curve, "version") != "1") throw new FormatException("Unsupported curve.");
            List<string> names = new List<string>();
            List<FiveSpecialtyAllocation> entries = new List<FiveSpecialtyAllocation>();
            foreach (XmlNode node in curve.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.HasChildNodes) throw new FormatException("Invalid curve child.");
                if (element.Name == "dlc") names.Add(Attribute(element, "name"));
                else if (element.Name == "allocation")
                {
                    string name = Attribute(element, "specialty");
                    FiveSpecialty specialty;
                    if (!Enum.TryParse<FiveSpecialty>(name, false, out specialty) || specialty.ToString() != name) throw new FormatException("Invalid specialty.");
                    entries.Add(new FiveSpecialtyAllocation(specialty, Number(element, "workers"), Number(element, "aptitude")));
                }
                else throw new FormatException("Unknown curve child.");
            }
            DelegatedFiveSpecialtyOutputCurveModel model = new DelegatedFiveSpecialtyOutputCurveModel(Attribute(curve, "site"), Number(curve, "food"), entries, names);
            if (!String.Equals(model.Serialize(), xml, StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupt state.");
            return model;
        }
    }
}
