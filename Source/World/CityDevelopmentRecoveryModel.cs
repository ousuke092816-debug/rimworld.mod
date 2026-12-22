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
    // Planning inputs, not native game rules. Indices are percentages in [0,100].
    public sealed class CityDevelopmentThreshold
    {
        public int Tier { get; private set; }
        public int Population { get; private set; }
        public int Security { get; private set; }
        public int Food { get; private set; }
        public int Infrastructure { get; private set; }

        public CityDevelopmentThreshold(int tier, int population, int security, int food, int infrastructure)
        {
            if (tier < 2 || tier > 4) throw new ArgumentOutOfRangeException("tier");
            CityDevelopmentSnapshot.CheckPopulation(population, "population");
            CityDevelopmentSnapshot.CheckIndex(security, "security");
            CityDevelopmentSnapshot.CheckIndex(food, "food");
            CityDevelopmentSnapshot.CheckIndex(infrastructure, "infrastructure");
            Tier = tier; Population = population; Security = security; Food = food; Infrastructure = infrastructure;
        }
    }

    public enum CityRecoveryPhase { Healthy = 0, Relief = 1, Stabilization = 2, Reconstruction = 3 }

    public sealed class CityDevelopmentSnapshot
    {
        public string Id { get; private set; }
        public int Tier { get; private set; }
        public int Population { get; private set; }
        public int Security { get; private set; }
        public int Food { get; private set; }
        public int Infrastructure { get; private set; }
        public CityRecoveryPhase Phase { get; private set; }
        public int GoalPopulation { get; private set; }
        public int GoalSecurity { get; private set; }
        public int GoalFood { get; private set; }
        public int GoalInfrastructure { get; private set; }

        public CityDevelopmentSnapshot(string id, int tier, int population, int security, int food, int infrastructure,
            CityRecoveryPhase phase, int goalPopulation, int goalSecurity, int goalFood, int goalInfrastructure)
        {
            CheckId(id);
            if (tier < 1 || tier > 4) throw new ArgumentOutOfRangeException("tier");
            CheckPopulation(population, "population"); CheckPopulation(goalPopulation, "goalPopulation");
            CheckIndex(security, "security"); CheckIndex(food, "food"); CheckIndex(infrastructure, "infrastructure");
            CheckIndex(goalSecurity, "goalSecurity"); CheckIndex(goalFood, "goalFood"); CheckIndex(goalInfrastructure, "goalInfrastructure");
            if (phase < CityRecoveryPhase.Healthy || phase > CityRecoveryPhase.Reconstruction) throw new ArgumentOutOfRangeException("phase");
            if (phase == CityRecoveryPhase.Healthy && (goalPopulation != 0 || goalSecurity != 0 || goalFood != 0 || goalInfrastructure != 0))
                throw new ArgumentException("Healthy cities cannot carry recovery goals.");
            if (phase == CityRecoveryPhase.Stabilization && (security * 2 < goalSecurity || food * 2 < goalFood))
                throw new ArgumentException("Stabilization requires completed relief.");
            if (phase == CityRecoveryPhase.Reconstruction && (security < goalSecurity || food < goalFood))
                throw new ArgumentException("Reconstruction requires completed stabilization.");
            Id = id; Tier = tier; Population = population; Security = security; Food = food; Infrastructure = infrastructure;
            Phase = phase; GoalPopulation = goalPopulation; GoalSecurity = goalSecurity; GoalFood = goalFood; GoalInfrastructure = goalInfrastructure;
        }
        internal static void CheckId(string id)
        {
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentException("City identifier is required.", "id");
            if (id != id.Trim() || id.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid city identifier.", "id");
            try { XmlConvert.VerifyXmlChars(id); } catch (XmlException) { throw new ArgumentException("Invalid city identifier.", "id"); }
        }
        internal static void CheckPopulation(int value, string name) { if (value < 0 || value > 100000000) throw new ArgumentOutOfRangeException(name); }
        internal static void CheckIndex(int value, string name) { if (value < 0 || value > 100) throw new ArgumentOutOfRangeException(name); }
    }

    // Operations return new snapshots. A siege records the pre-war recovery goals.
    public sealed class CityDevelopmentRecoveryModel
    {
        private readonly ReadOnlyCollection<CityDevelopmentSnapshot> cities;
        public IList<CityDevelopmentSnapshot> Cities { get { return cities; } }
        public CityDevelopmentRecoveryModel(IEnumerable<CityDevelopmentSnapshot> source)
        {
            if (source == null) throw new ArgumentNullException("source");
            List<CityDevelopmentSnapshot> list = new List<CityDevelopmentSnapshot>();
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (CityDevelopmentSnapshot city in source)
            {
                if (city == null) throw new ArgumentException("Null city.", "source");
                if (!ids.Add(city.Id)) throw new ArgumentException("Duplicate city identifier.", "source");
                list.Add(city);
                if (list.Count > 24) throw new ArgumentException("Exactly 24 cities are required.", "source");
            }
            if (list.Count != 24) throw new ArgumentException("Exactly 24 cities are required.", "source");
            list.Sort(delegate(CityDevelopmentSnapshot a, CityDevelopmentSnapshot b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            cities = list.AsReadOnly();
        }
        private CityDevelopmentSnapshot Find(string id)
        {
            CityDevelopmentSnapshot.CheckId(id);
            foreach (CityDevelopmentSnapshot city in cities) if (String.Equals(city.Id, id, StringComparison.Ordinal)) return city;
            throw new ArgumentException("Unknown city.", "id");
        }
        private CityDevelopmentRecoveryModel Replace(CityDevelopmentSnapshot replacement)
        {
            List<CityDevelopmentSnapshot> result = new List<CityDevelopmentSnapshot>(cities.Count);
            foreach (CityDevelopmentSnapshot city in cities) result.Add(city.Id == replacement.Id ? replacement : city);
            return new CityDevelopmentRecoveryModel(result);
        }
        public CityDevelopmentRecoveryModel Develop(string id, CityDevelopmentThreshold threshold)
        {
            if (threshold == null) throw new ArgumentNullException("threshold");
            CityDevelopmentSnapshot c = Find(id);
            if (c.Phase != CityRecoveryPhase.Healthy || threshold.Tier != c.Tier + 1 || c.Population < threshold.Population ||
                c.Security < threshold.Security || c.Food < threshold.Food || c.Infrastructure < threshold.Infrastructure)
                throw new InvalidOperationException("Development conditions are not met.");
            return Replace(new CityDevelopmentSnapshot(c.Id, threshold.Tier, c.Population, c.Security, c.Food, c.Infrastructure, c.Phase, 0, 0, 0, 0));
        }
        public CityDevelopmentRecoveryModel ApplySiege(string id, int casualties, int securityDamage, int foodDamage, int infrastructureDamage)
        {
            CityDevelopmentSnapshot c = Find(id);
            if (c.Phase != CityRecoveryPhase.Healthy) throw new InvalidOperationException("City is already recovering.");
            CityDevelopmentSnapshot.CheckPopulation(casualties, "casualties");
            CityDevelopmentSnapshot.CheckIndex(securityDamage, "securityDamage"); CityDevelopmentSnapshot.CheckIndex(foodDamage, "foodDamage");
            CityDevelopmentSnapshot.CheckIndex(infrastructureDamage, "infrastructureDamage");
            if (casualties > c.Population || securityDamage > c.Security || foodDamage > c.Food || infrastructureDamage > c.Infrastructure)
                throw new ArgumentException("Damage exceeds available population or indices.");
            if (casualties == 0 && securityDamage == 0 && foodDamage == 0 && infrastructureDamage == 0) throw new ArgumentException("Siege must cause damage.");
            return Replace(new CityDevelopmentSnapshot(c.Id, c.Tier, c.Population - casualties, c.Security - securityDamage,
                c.Food - foodDamage, c.Infrastructure - infrastructureDamage, CityRecoveryPhase.Relief, c.Population, c.Security, c.Food, c.Infrastructure));
        }
        public CityDevelopmentRecoveryModel Recover(string id, int populationGain, int securityGain, int foodGain, int infrastructureGain)
        {
            CityDevelopmentSnapshot c = Find(id);
            if (c.Phase == CityRecoveryPhase.Healthy) throw new InvalidOperationException("City is not recovering.");
            CityDevelopmentSnapshot.CheckPopulation(populationGain, "populationGain");
            CityDevelopmentSnapshot.CheckIndex(securityGain, "securityGain"); CityDevelopmentSnapshot.CheckIndex(foodGain, "foodGain"); CityDevelopmentSnapshot.CheckIndex(infrastructureGain, "infrastructureGain");
            long population = (long)c.Population + populationGain;
            if (population > 100000000 || c.Security + securityGain > 100 || c.Food + foodGain > 100 || c.Infrastructure + infrastructureGain > 100)
                throw new ArgumentOutOfRangeException("populationGain", "Recovery exceeds model limits.");
            return Replace(new CityDevelopmentSnapshot(c.Id, c.Tier, (int)population, c.Security + securityGain, c.Food + foodGain,
                c.Infrastructure + infrastructureGain, c.Phase, c.GoalPopulation, c.GoalSecurity, c.GoalFood, c.GoalInfrastructure));
        }
        // Relief requires half of the original food and security; stabilization requires their full restoration.
        // Reconstruction requires all four original values. Each call advances exactly one phase.
        public CityDevelopmentRecoveryModel AdvanceRecovery(string id)
        {
            CityDevelopmentSnapshot c = Find(id);
            if (c.Phase == CityRecoveryPhase.Healthy) throw new InvalidOperationException("City is not recovering.");
            if (c.Phase == CityRecoveryPhase.Relief && (c.Security * 2 < c.GoalSecurity || c.Food * 2 < c.GoalFood)) throw new InvalidOperationException("Relief conditions are not met.");
            if (c.Phase == CityRecoveryPhase.Stabilization && (c.Security < c.GoalSecurity || c.Food < c.GoalFood)) throw new InvalidOperationException("Stabilization conditions are not met.");
            if (c.Phase == CityRecoveryPhase.Reconstruction && (c.Population < c.GoalPopulation || c.Security < c.GoalSecurity || c.Food < c.GoalFood || c.Infrastructure < c.GoalInfrastructure)) throw new InvalidOperationException("Reconstruction conditions are not met.");
            CityRecoveryPhase next = c.Phase == CityRecoveryPhase.Reconstruction ? CityRecoveryPhase.Healthy : c.Phase + 1;
            return Replace(new CityDevelopmentSnapshot(c.Id, c.Tier, c.Population, c.Security, c.Food, c.Infrastructure, next,
                next == CityRecoveryPhase.Healthy ? 0 : c.GoalPopulation, next == CityRecoveryPhase.Healthy ? 0 : c.GoalSecurity,
                next == CityRecoveryPhase.Healthy ? 0 : c.GoalFood, next == CityRecoveryPhase.Healthy ? 0 : c.GoalInfrastructure));
        }
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        public string ToXml()
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("cityDevelopment"); writer.WriteAttributeString("version", "1");
                foreach (CityDevelopmentSnapshot c in cities)
                {
                    writer.WriteStartElement("city"); writer.WriteAttributeString("id", c.Id); writer.WriteAttributeString("tier", Number(c.Tier));
                    writer.WriteAttributeString("population", Number(c.Population)); writer.WriteAttributeString("security", Number(c.Security));
                    writer.WriteAttributeString("food", Number(c.Food)); writer.WriteAttributeString("infrastructure", Number(c.Infrastructure));
                    writer.WriteAttributeString("phase", Number((int)c.Phase)); writer.WriteAttributeString("goalPopulation", Number(c.GoalPopulation));
                    writer.WriteAttributeString("goalSecurity", Number(c.GoalSecurity)); writer.WriteAttributeString("goalFood", Number(c.GoalFood));
                    writer.WriteAttributeString("goalInfrastructure", Number(c.GoalInfrastructure)); writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return buffer.ToString();
        }
        public string Sha256Digest()
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(ToXml()));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public bool VerifyDigest(string expected)
        {
            if (expected == null) throw new ArgumentNullException("expected");
            if (expected.Length != 64) throw new ArgumentException("Expected a lowercase SHA-256 hex digest.", "expected");
            foreach (char c in expected) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) throw new ArgumentException("Expected a lowercase SHA-256 hex digest.", "expected");
            string actual = Sha256Digest(); int difference = 0;
            for (int i = 0; i < actual.Length; i++) difference |= actual[i] ^ expected[i];
            return difference == 0;
        }
        private static int ReadNumber(XmlElement e, string name)
        {
            int result; string value = e.GetAttribute(name);
            if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out result)) throw new FormatException("Invalid " + name + ".");
            return result;
        }
        private static void Attributes(XmlElement e, string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
        }
        public static CityDevelopmentRecoveryModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (String.IsNullOrWhiteSpace(xml) || xml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Invalid XML input.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 1000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "cityDevelopment" || root.NamespaceURI.Length != 0) throw new FormatException("Invalid root.");
            Attributes(root, new string[] { "version" }); if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<CityDevelopmentSnapshot> list = new List<CityDevelopmentSnapshot>();
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace) continue;
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "city" || e.NamespaceURI.Length != 0 || e.HasChildNodes) throw new FormatException("Invalid city element.");
                Attributes(e, new string[] { "id", "tier", "population", "security", "food", "infrastructure", "phase", "goalPopulation", "goalSecurity", "goalFood", "goalInfrastructure" });
                list.Add(new CityDevelopmentSnapshot(e.GetAttribute("id"), ReadNumber(e, "tier"), ReadNumber(e, "population"), ReadNumber(e, "security"), ReadNumber(e, "food"), ReadNumber(e, "infrastructure"), (CityRecoveryPhase)ReadNumber(e, "phase"), ReadNumber(e, "goalPopulation"), ReadNumber(e, "goalSecurity"), ReadNumber(e, "goalFood"), ReadNumber(e, "goalInfrastructure")));
                if (list.Count > 24) throw new FormatException("Too many cities.");
            }
            return new CityDevelopmentRecoveryModel(list);
        }
    }
}
