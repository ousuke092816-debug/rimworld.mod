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
    // Each cohort is a separately identified group from one city and culture.
    // Adaptation is a caller-assessed score, not a native game mechanic.
    public sealed class SiegeRefugeeCohort
    {
        public string Id { get; private set; }
        public string City { get; private set; }
        public string Culture { get; private set; }
        public int Arrived { get; private set; }
        public int Temporary { get; private set; }
        public int Settled { get; private set; }
        public int Returned { get; private set; }
        public int Adaptation { get; private set; }

        public SiegeRefugeeCohort(string id, string city, string culture, int arrived,
            int temporary, int settled, int returned, int adaptation)
        {
            SiegeRefugeeSnapshot.ValidateText(id, "id");
            SiegeRefugeeSnapshot.ValidateText(city, "city");
            SiegeRefugeeSnapshot.ValidateText(culture, "culture");
            if (arrived <= 0 || temporary < 0 || settled < 0 || returned < 0 ||
                (long)temporary + settled + returned != arrived)
                throw new ArgumentException("Invalid population accounting.");
            if (adaptation < 0 || adaptation > 100) throw new ArgumentOutOfRangeException("adaptation");
            Id = id; City = city; Culture = culture; Arrived = arrived;
            Temporary = temporary; Settled = settled; Returned = returned; Adaptation = adaptation;
        }
    }

    // Food is a per-period capacity, not an inventory. Both temporary and
    // settled people require one housing slot and FoodPerPerson food units.
    // Shortages are reported rather than silently rejecting arrivals.
    public sealed class SiegeRefugeeSnapshot
    {
        private readonly ReadOnlyCollection<SiegeRefugeeCohort> cohorts;
        public int FoodCapacity { get; private set; }
        public int HousingCapacity { get; private set; }
        public int FoodPerPerson { get; private set; }
        public IList<SiegeRefugeeCohort> Cohorts { get { return cohorts; } }
        public long Arrived { get; private set; }
        public long Temporary { get; private set; }
        public long Settled { get; private set; }
        public long Returned { get; private set; }
        public long Residents { get { return Temporary + Settled; } }
        public long FoodDemand { get { return Residents * FoodPerPerson; } }
        public long HousingDemand { get { return Residents; } }
        public long FoodShortage { get { return Math.Max(0L, FoodDemand - FoodCapacity); } }
        public long HousingShortage { get { return Math.Max(0L, HousingDemand - HousingCapacity); } }

        public SiegeRefugeeSnapshot(int foodCapacity, int housingCapacity, int foodPerPerson,
            IEnumerable<SiegeRefugeeCohort> cohorts)
        {
            if (foodCapacity < 0) throw new ArgumentOutOfRangeException("foodCapacity");
            if (housingCapacity < 0) throw new ArgumentOutOfRangeException("housingCapacity");
            if (foodPerPerson < 1 || foodPerPerson > 1000000) throw new ArgumentOutOfRangeException("foodPerPerson");
            if (cohorts == null) throw new ArgumentNullException("cohorts");
            List<SiegeRefugeeCohort> copy = new List<SiegeRefugeeCohort>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (SiegeRefugeeCohort cohort in cohorts)
            {
                if (cohort == null) throw new ArgumentException("Null cohort.", "cohorts");
                if (!ids.Add(cohort.Id)) throw new ArgumentException("Duplicate cohort id.", "cohorts");
                if (copy.Count >= 10000) throw new ArgumentException("Too many cohorts.", "cohorts");
                copy.Add(cohort);
                Arrived += cohort.Arrived; Temporary += cohort.Temporary;
                Settled += cohort.Settled; Returned += cohort.Returned;
            }
            copy.Sort(delegate(SiegeRefugeeCohort a, SiegeRefugeeCohort b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            this.cohorts = copy.AsReadOnly();
            FoodCapacity = foodCapacity; HousingCapacity = housingCapacity; FoodPerPerson = foodPerPerson;
        }

        internal static void ValidateText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value) || value != value.Trim() || value.Length > 128 ||
                value.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid text.", name);
            XmlConvert.VerifyXmlChars(value);
        }

        public SiegeRefugeeSnapshot Admit(string id, string city, string culture, int population, int adaptation)
        {
            List<SiegeRefugeeCohort> next = new List<SiegeRefugeeCohort>(cohorts);
            next.Add(new SiegeRefugeeCohort(id, city, culture, population, population, 0, 0, adaptation));
            return new SiegeRefugeeSnapshot(FoodCapacity, HousingCapacity, FoodPerPerson, next);
        }

        // A choice moves only people in temporary protection; settled or returned
        // people cannot be counted a second time. Return eligibility is supplied by the caller.
        public SiegeRefugeeSnapshot Choose(string id, int settle, int returnHome, bool returnAllowed)
        {
            ValidateText(id, "id");
            if (settle < 0 || returnHome < 0 || (long)settle + returnHome == 0)
                throw new ArgumentOutOfRangeException("settle");
            if (returnHome > 0 && !returnAllowed) throw new InvalidOperationException("Return is not allowed.");
            List<SiegeRefugeeCohort> next = new List<SiegeRefugeeCohort>();
            bool found = false;
            foreach (SiegeRefugeeCohort c in cohorts)
            {
                if (c.Id == id)
                {
                    found = true;
                    if ((long)settle + returnHome > c.Temporary) throw new InvalidOperationException("Insufficient temporary population.");
                    next.Add(new SiegeRefugeeCohort(c.Id, c.City, c.Culture, c.Arrived,
                        c.Temporary - settle - returnHome, c.Settled + settle, c.Returned + returnHome, c.Adaptation));
                }
                else next.Add(c);
            }
            if (!found) throw new ArgumentException("Unknown cohort.", "id");
            return new SiegeRefugeeSnapshot(FoodCapacity, HousingCapacity, FoodPerPerson, next);
        }

        public SiegeRefugeeSnapshot AssessAdaptation(string id, int adaptation)
        {
            ValidateText(id, "id");
            List<SiegeRefugeeCohort> next = new List<SiegeRefugeeCohort>();
            bool found = false;
            foreach (SiegeRefugeeCohort c in cohorts)
            {
                if (c.Id == id)
                {
                    found = true;
                    next.Add(new SiegeRefugeeCohort(c.Id, c.City, c.Culture, c.Arrived,
                        c.Temporary, c.Settled, c.Returned, adaptation));
                }
                else next.Add(c);
            }
            if (!found) throw new ArgumentException("Unknown cohort.", "id");
            return new SiegeRefugeeSnapshot(FoodCapacity, HousingCapacity, FoodPerPerson, next);
        }
    }

    public static class SiegeRefugeeXmlCodec
    {
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static void Attribute(XmlWriter w, string name, string value) { w.WriteAttributeString(name, value); }
        private static string StateXml(SiegeRefugeeSnapshot state)
        {
            if (state == null) throw new ArgumentNullException("state");
            StringBuilder result = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(result, settings))
            {
                w.WriteStartElement("state");
                Attribute(w, "food", Number(state.FoodCapacity)); Attribute(w, "housing", Number(state.HousingCapacity));
                Attribute(w, "foodPerPerson", Number(state.FoodPerPerson));
                foreach (SiegeRefugeeCohort c in state.Cohorts)
                {
                    w.WriteStartElement("cohort");
                    Attribute(w, "id", c.Id); Attribute(w, "city", c.City); Attribute(w, "culture", c.Culture);
                    Attribute(w, "arrived", Number(c.Arrived)); Attribute(w, "temporary", Number(c.Temporary));
                    Attribute(w, "settled", Number(c.Settled)); Attribute(w, "returned", Number(c.Returned));
                    Attribute(w, "adaptation", Number(c.Adaptation)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return result.ToString();
        }

        public static string Digest(SiegeRefugeeSnapshot state)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(StateXml(state));
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes);
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        public static string Serialize(SiegeRefugeeSnapshot state)
        {
            return "<refugees digest=\"" + Digest(state) + "\">" + StateXml(state) + "</refugees>";
        }

        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static int Integer(XmlElement element, string name)
        {
            int value; string text = element.GetAttribute(name);
            if (!Int32.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) || Number(value) != text)
                throw new FormatException("Invalid integer.");
            return value;
        }
        private static XmlElement Element(XmlNode node, string name)
        {
            XmlElement element = node as XmlElement;
            if (element == null || element.Name != name || element.NamespaceURI.Length != 0) throw new FormatException("Unexpected XML node.");
            return element;
        }
        public static SiegeRefugeeSnapshot Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 10000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 10000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            if (doc.ChildNodes.Count != 1) throw new FormatException("Unexpected document nodes.");
            XmlElement root = Element(doc.DocumentElement, "refugees"); Attributes(root, "digest");
            string digest = root.GetAttribute("digest");
            if (root.ChildNodes.Count != 1) throw new FormatException("Expected one state.");
            XmlElement state = Element(root.FirstChild, "state"); Attributes(state, "food", "housing", "foodPerPerson");
            List<SiegeRefugeeCohort> cohorts = new List<SiegeRefugeeCohort>();
            foreach (XmlNode node in state.ChildNodes)
            {
                XmlElement c = Element(node, "cohort");
                Attributes(c, "id", "city", "culture", "arrived", "temporary", "settled", "returned", "adaptation");
                if (c.HasChildNodes) throw new FormatException("Unexpected cohort content.");
                cohorts.Add(new SiegeRefugeeCohort(c.GetAttribute("id"), c.GetAttribute("city"), c.GetAttribute("culture"),
                    Integer(c, "arrived"), Integer(c, "temporary"), Integer(c, "settled"), Integer(c, "returned"), Integer(c, "adaptation")));
                if (cohorts.Count > 10000) throw new FormatException("Too many cohorts.");
            }
            SiegeRefugeeSnapshot result = new SiegeRefugeeSnapshot(Integer(state, "food"), Integer(state, "housing"), Integer(state, "foodPerPerson"), cohorts);
            if (!String.Equals(digest, Digest(result), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
