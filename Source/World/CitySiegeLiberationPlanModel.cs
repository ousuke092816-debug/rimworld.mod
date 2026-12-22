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
    public enum SiegePlanSafety { Neutral = 0, SafeHinterland = 1, AlertZone = 2, WarZone = 3, SwarmInfested = 4 }
    public enum SiegePlanRelief { SteelAirlift = 1, ReliefFunds = 2, RefugeeShelter = 3 }

    // This is a detached planning model; safety and population are caller-provided observations.
    public sealed class SiegePlanCity
    {
        public string Id { get; private set; }
        public long Residents { get; private set; }
        public SiegePlanSafety NormalSafety { get; private set; }
        public bool Alert { get; private set; }
        public int AlertDay { get; private set; }
        public int Severity { get; private set; }
        public SiegePlanSafety Safety { get { return Alert ? SiegePlanSafety.WarZone : NormalSafety; } }

        public SiegePlanCity(string id, long residents, SiegePlanSafety normalSafety, bool alert, int alertDay, int severity)
        {
            CitySiegeLiberationPlanModel.ValidateCityId(id);
            if (residents < 0) throw new ArgumentOutOfRangeException("residents");
            if (normalSafety < SiegePlanSafety.Neutral || normalSafety > SiegePlanSafety.SwarmInfested) throw new ArgumentOutOfRangeException("normalSafety");
            if (alert && (alertDay < 0 || severity < 1 || severity > 3)) throw new ArgumentOutOfRangeException("severity");
            if (!alert && (alertDay != -1 || severity != 0)) throw new ArgumentException("Inactive alerts require day -1 and severity 0.");
            Id = id; Residents = residents; NormalSafety = normalSafety; Alert = alert; AlertDay = alertDay; Severity = severity;
        }
    }

    public sealed class CitySiegeLiberationPlanModel
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private readonly ReadOnlyCollection<SiegePlanCity> cities;
        public IList<SiegePlanCity> Cities { get { return cities; } }
        public long Steel { get; private set; }
        public long Silver { get; private set; }
        public long Sheltered { get; private set; }
        public long InitialPopulation { get; private set; }

        public CitySiegeLiberationPlanModel(IEnumerable<SiegePlanCity> cities, long steel, long silver, long sheltered, long initialPopulation)
        {
            if (cities == null) throw new ArgumentNullException("cities");
            if (steel < 0 || silver < 0 || sheltered < 0 || initialPopulation < 0) throw new ArgumentOutOfRangeException("population or resources");
            Dictionary<string, SiegePlanCity> byId = new Dictionary<string, SiegePlanCity>(StringComparer.Ordinal);
            long total = sheltered;
            foreach (SiegePlanCity city in cities)
            {
                if (city == null) throw new ArgumentException("A city is null.");
                if (byId.ContainsKey(city.Id)) throw new ArgumentException("Duplicate city.");
                byId.Add(city.Id, city);
                total = checked(total + city.Residents);
            }
            if (byId.Count != 24) throw new ArgumentException("Exactly 24 cities are required.");
            List<SiegePlanCity> ordered = new List<SiegePlanCity>();
            foreach (string culture in Cultures)
                for (int tier = 1; tier <= 4; tier++)
                {
                    string id = culture + "-" + tier.ToString(CultureInfo.InvariantCulture);
                    SiegePlanCity city;
                    if (!byId.TryGetValue(id, out city)) throw new ArgumentException("Missing canonical city.");
                    ordered.Add(city);
                }
            if (total != initialPopulation) throw new ArgumentException("Population is not conserved.");
            this.cities = ordered.AsReadOnly(); Steel = steel; Silver = silver; Sheltered = sheltered; InitialPopulation = initialPopulation;
        }

        internal static void ValidateCityId(string id)
        {
            if (id == null) throw new ArgumentNullException("id");
            foreach (string culture in Cultures)
                for (int tier = 1; tier <= 4; tier++)
                    if (String.Equals(id, culture + "-" + tier.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)) return;
            throw new ArgumentException("Invalid city identifier.", "id");
        }

        private SiegePlanCity Find(string id)
        {
            ValidateCityId(id);
            foreach (SiegePlanCity city in cities) if (city.Id == id) return city;
            throw new ArgumentException("Unknown city.", "id");
        }

        private CitySiegeLiberationPlanModel Replace(SiegePlanCity replacement, long steel, long silver, long sheltered)
        {
            List<SiegePlanCity> next = new List<SiegePlanCity>(cities);
            for (int i = 0; i < next.Count; i++) if (next[i].Id == replacement.Id) { next[i] = replacement; break; }
            return new CitySiegeLiberationPlanModel(next, steel, silver, sheltered, InitialPopulation);
        }

        public CitySiegeLiberationPlanModel IssueAlert(string cityId, int day, int severity)
        {
            SiegePlanCity city = Find(cityId);
            if (city.Alert) throw new InvalidOperationException("Alert already active.");
            return Replace(new SiegePlanCity(city.Id, city.Residents, city.NormalSafety, true, day, severity), Steel, Silver, Sheltered);
        }

        // Shelter transfers an explicit number of residents; it never creates or destroys people.
        public CitySiegeLiberationPlanModel Relieve(string cityId, SiegePlanRelief operation, long refugees)
        {
            SiegePlanCity city = Find(cityId);
            if (!city.Alert) throw new InvalidOperationException("No active alert.");
            if (operation < SiegePlanRelief.SteelAirlift || operation > SiegePlanRelief.RefugeeShelter) throw new ArgumentOutOfRangeException("operation");
            if (operation == SiegePlanRelief.RefugeeShelter)
            {
                if (refugees <= 0 || refugees > city.Residents) throw new ArgumentOutOfRangeException("refugees");
            }
            else if (refugees != 0) throw new ArgumentOutOfRangeException("refugees");
            long steel = Steel; long silver = Silver;
            if (operation == SiegePlanRelief.SteelAirlift) { if (steel < 30) throw new InvalidOperationException("Insufficient steel."); steel -= 30; }
            if (operation == SiegePlanRelief.ReliefFunds) { if (silver < 150) throw new InvalidOperationException("Insufficient funds."); silver -= 150; }
            return Replace(new SiegePlanCity(city.Id, city.Residents - refugees, city.NormalSafety, false, -1, 0), steel, silver, checked(Sheltered + refugees));
        }
    }

    public static class CitySiegeLiberationPlanXml
    {
        private static string Number(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Payload(CitySiegeLiberationPlanModel state)
        {
            if (state == null) throw new ArgumentNullException("state");
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("siegePlan"); writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("steel", Number(state.Steel)); writer.WriteAttributeString("silver", Number(state.Silver));
                writer.WriteAttributeString("sheltered", Number(state.Sheltered)); writer.WriteAttributeString("population", Number(state.InitialPopulation));
                foreach (SiegePlanCity city in state.Cities)
                {
                    writer.WriteStartElement("city"); writer.WriteAttributeString("id", city.Id); writer.WriteAttributeString("residents", Number(city.Residents));
                    writer.WriteAttributeString("safety", Number((int)city.NormalSafety)); writer.WriteAttributeString("alert", city.Alert ? "1" : "0");
                    writer.WriteAttributeString("day", Number(city.AlertDay)); writer.WriteAttributeString("severity", Number(city.Severity)); writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return buffer.ToString();
        }
        public static string Digest(CitySiegeLiberationPlanModel state)
        {
            byte[] hash;
            using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload(state)));
            StringBuilder result = new StringBuilder(64);
            foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return result.ToString();
        }
        public static string Serialize(CitySiegeLiberationPlanModel state)
        {
            return "<snapshot sha256=\"" + Digest(state) + "\">" + Payload(state) + "</snapshot>";
        }
        private static long LongAttribute(XmlElement e, string name)
        {
            return Int64.Parse(e.GetAttribute(name), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        }
        private static int IntAttribute(XmlElement e, string name)
        {
            return Int32.Parse(e.GetAttribute(name), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
        }
        public static CitySiegeLiberationPlanModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 100000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.ChildNodes.Count != 1) throw new FormatException("Invalid snapshot.");
            XmlElement data = root.FirstChild as XmlElement;
            if (data == null || data.Name != "siegePlan" || data.GetAttribute("version") != "1") throw new FormatException("Invalid plan.");
            List<SiegePlanCity> cities = new List<SiegePlanCity>();
            foreach (XmlNode node in data.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "city" || e.HasChildNodes) throw new FormatException("Invalid city.");
                string alert = e.GetAttribute("alert");
                if (alert != "0" && alert != "1") throw new FormatException("Invalid alert.");
                cities.Add(new SiegePlanCity(e.GetAttribute("id"), LongAttribute(e, "residents"), (SiegePlanSafety)IntAttribute(e, "safety"), alert == "1", IntAttribute(e, "day"), IntAttribute(e, "severity")));
            }
            CitySiegeLiberationPlanModel state = new CitySiegeLiberationPlanModel(cities, LongAttribute(data, "steel"), LongAttribute(data, "silver"), LongAttribute(data, "sheltered"), LongAttribute(data, "population"));
            if (!String.Equals(xml, Serialize(state), StringComparison.Ordinal)) throw new FormatException("Snapshot is not canonical or its digest does not match.");
            return state;
        }
    }
}
