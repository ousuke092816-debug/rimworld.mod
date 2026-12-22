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
    // Rates and power are caller-supplied planning assumptions, not game balance constants.
    public enum SeasonalFoodSpecialty { Farming, Mining, Forging, Trading, Medical }
    public enum SeasonalFoodSeason { Spring, Summer, Autumn, Winter }
    public enum FoodReserveAlert { None, SevenDays, ThreeDays, Emergency }

    public sealed class SeasonalFoodShipment
    {
        public string Id { get; private set; }
        public long Food { get; private set; }
        public int ScheduledDay { get; private set; }
        public int DelayDays { get; private set; }
        public int ArrivalDay { get { return checked(ScheduledDay + DelayDays); } }
        public SeasonalFoodShipment(string id, long food, int scheduledDay, int delayDays)
        {
            SeasonalFoodAndHeatingModel.CheckId(id, "id");
            if (food <= 0 || food > 1000000000L || scheduledDay < 0 || scheduledDay > 1000000 || delayDays < 0 || delayDays > 10000 || scheduledDay + delayDays > 1000000) throw new ArgumentOutOfRangeException("shipment");
            Id = id; Food = food; ScheduledDay = scheduledDay; DelayDays = delayDays;
        }
    }

    public sealed class SeasonalFoodSite
    {
        private readonly ReadOnlyCollection<SeasonalFoodShipment> shipments;
        public string Id { get; private set; }
        public SeasonalFoodSpecialty Specialty { get; private set; }
        public int Residents { get; private set; }
        public long FoodStock { get; private set; }
        public int SpringRate { get; private set; }
        public int SummerRate { get; private set; }
        public int AutumnRate { get; private set; }
        public int WinterRate { get; private set; }
        public int WinterHeatingWatts { get; private set; }
        public IList<SeasonalFoodShipment> Shipments { get { return shipments; } }
        // Rates are integral food units per resident per day; heating is total site watts.
        public SeasonalFoodSite(string id, SeasonalFoodSpecialty specialty, int residents, long foodStock, int springRate, int summerRate, int autumnRate, int winterRate, int winterHeatingWatts, IEnumerable<SeasonalFoodShipment> shipments)
        {
            SeasonalFoodAndHeatingModel.CheckId(id, "id");
            if (!Enum.IsDefined(typeof(SeasonalFoodSpecialty), specialty) || residents < 0 || residents > 100000 || foodStock < 0 || foodStock > 1000000000000L || springRate < 0 || springRate > 100000 || summerRate < 0 || summerRate > 100000 || autumnRate < 0 || autumnRate > 100000 || winterRate < 0 || winterRate > 100000 || winterHeatingWatts < 0 || winterHeatingWatts > 1000000000) throw new ArgumentOutOfRangeException("site");
            if (shipments == null) throw new ArgumentNullException("shipments");
            List<SeasonalFoodShipment> copy = new List<SeasonalFoodShipment>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (SeasonalFoodShipment item in shipments)
            {
                if (item == null) throw new ArgumentException("Null shipment.", "shipments");
                if (!ids.Add(item.Id)) throw new ArgumentException("Duplicate shipment identifier.", "shipments");
                if (copy.Count >= 10000) throw new ArgumentException("Too many shipments.", "shipments");
                copy.Add(item);
            }
            copy.Sort(delegate(SeasonalFoodShipment a, SeasonalFoodShipment b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            Id = id; Specialty = specialty; Residents = residents; FoodStock = foodStock;
            SpringRate = springRate; SummerRate = summerRate; AutumnRate = autumnRate; WinterRate = winterRate; WinterHeatingWatts = winterHeatingWatts; this.shipments = copy.AsReadOnly();
        }
        public long DailyFood(SeasonalFoodSeason season)
        {
            int rate;
            switch (season) { case SeasonalFoodSeason.Spring: rate = SpringRate; break; case SeasonalFoodSeason.Summer: rate = SummerRate; break; case SeasonalFoodSeason.Autumn: rate = AutumnRate; break; case SeasonalFoodSeason.Winter: rate = WinterRate; break; default: throw new ArgumentOutOfRangeException("season"); }
            return (long)Residents * rate;
        }
    }

    public sealed class SeasonalFoodAssessment
    {
        public long DailyFood { get; internal set; }
        public int HeatingWatts { get; internal set; }
        public FoodReserveAlert Alert { get; internal set; }
        public int? NextArrivalDay { get; internal set; }
        public bool ShortfallBeforeNextArrival { get; internal set; }
    }

    public sealed class SeasonalFoodAndHeatingModel
    {
        private readonly ReadOnlyCollection<SeasonalFoodSite> sites;
        public int Day { get; private set; }
        public IList<SeasonalFoodSite> Sites { get { return sites; } }
        public SeasonalFoodSeason Season { get { return SeasonAt(Day); } }
        public string StateDigest { get { return SeasonalFoodAndHeatingXmlCodec.ComputeDigest(this); } }
        // Day 0 is the first day of spring; each of the four seasons lasts 15 days.
        public static SeasonalFoodSeason SeasonAt(int day) { if (day < 0 || day > 1000000) throw new ArgumentOutOfRangeException("day"); return (SeasonalFoodSeason)((day % 60) / 15); }
        internal static void CheckId(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (String.IsNullOrWhiteSpace(value) || value.Length > 128 || value != value.Trim() || value.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Invalid identifier.", name);
            XmlConvert.VerifyXmlChars(value);
        }
        public SeasonalFoodAndHeatingModel(int day, IEnumerable<SeasonalFoodSite> sites)
        {
            SeasonAt(day); if (sites == null) throw new ArgumentNullException("sites");
            List<SeasonalFoodSite> copy = new List<SeasonalFoodSite>(); HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (SeasonalFoodSite site in sites)
            {
                if (site == null) throw new ArgumentException("Null site.", "sites");
                if (!ids.Add(site.Id)) throw new ArgumentException("Duplicate site identifier.", "sites");
                if (copy.Count >= 10000) throw new ArgumentException("Too many sites.", "sites");
                foreach (SeasonalFoodShipment shipment in site.Shipments) if (shipment.ArrivalDay < day) throw new ArgumentException("Past shipments must be settled before taking a snapshot.", "sites");
                copy.Add(site);
            }
            if (copy.Count == 0) throw new ArgumentException("At least one site is required.", "sites");
            copy.Sort(delegate(SeasonalFoodSite a, SeasonalFoodSite b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); }); Day = day; this.sites = copy.AsReadOnly();
        }
        // Thresholds are inclusive: <= one day emergency, <= three days, <= seven days.
        // Zero demand has no depletion alert. Arrivals occur before consumption on their arrival day.
        public SeasonalFoodAssessment Assess(string siteId)
        {
            CheckId(siteId, "siteId"); SeasonalFoodSite site = null;
            foreach (SeasonalFoodSite candidate in sites) if (candidate.Id == siteId) { site = candidate; break; }
            if (site == null) throw new ArgumentException("Unknown site.", "siteId");
            long daily = site.DailyFood(Season); FoodReserveAlert alert = FoodReserveAlert.None;
            if (daily > 0) { if (site.FoodStock <= daily) alert = FoodReserveAlert.Emergency; else if (site.FoodStock <= daily * 3L) alert = FoodReserveAlert.ThreeDays; else if (site.FoodStock <= daily * 7L) alert = FoodReserveAlert.SevenDays; }
            int? arrival = null;
            foreach (SeasonalFoodShipment shipment in site.Shipments) if (!arrival.HasValue || shipment.ArrivalDay < arrival.Value) arrival = shipment.ArrivalDay;
            long remaining = site.FoodStock; bool shortage = false;
            if (arrival.HasValue) for (int d = Day; d < arrival.Value; d++) { long need = site.DailyFood(SeasonAt(d)); if (remaining < need) { shortage = true; break; } remaining -= need; }
            SeasonalFoodAssessment result = new SeasonalFoodAssessment(); result.DailyFood = daily; result.HeatingWatts = Season == SeasonalFoodSeason.Winter ? site.WinterHeatingWatts : 0; result.Alert = alert; result.NextArrivalDay = arrival; result.ShortfallBeforeNextArrival = shortage; return result;
        }
    }

    public static class SeasonalFoodAndHeatingXmlCodec
    {
        private static string N(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Write(SeasonalFoodAndHeatingModel model, string digest)
        {
            StringBuilder text = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(text, settings))
            {
                w.WriteStartElement("seasonalFoodHeating"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("day", N(model.Day)); if (digest != null) w.WriteAttributeString("sha256", digest);
                foreach (SeasonalFoodSite s in model.Sites)
                {
                    w.WriteStartElement("site"); w.WriteAttributeString("id", s.Id); w.WriteAttributeString("specialty", s.Specialty.ToString()); w.WriteAttributeString("residents", N(s.Residents)); w.WriteAttributeString("stock", N(s.FoodStock)); w.WriteAttributeString("spring", N(s.SpringRate)); w.WriteAttributeString("summer", N(s.SummerRate)); w.WriteAttributeString("autumn", N(s.AutumnRate)); w.WriteAttributeString("winter", N(s.WinterRate)); w.WriteAttributeString("heatingWatts", N(s.WinterHeatingWatts));
                    foreach (SeasonalFoodShipment x in s.Shipments) { w.WriteStartElement("shipment"); w.WriteAttributeString("id", x.Id); w.WriteAttributeString("food", N(x.Food)); w.WriteAttributeString("scheduledDay", N(x.ScheduledDay)); w.WriteAttributeString("delayDays", N(x.DelayDays)); w.WriteEndElement(); }
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return text.ToString();
        }
        public static string ComputeDigest(SeasonalFoodAndHeatingModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Write(model, null))); StringBuilder b = new StringBuilder(64); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public static string Serialize(SeasonalFoodAndHeatingModel model) { if (model == null) throw new ArgumentNullException("model"); return Write(model, ComputeDigest(model)); }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static long Number(XmlElement e, string name)
        {
            string s = e.GetAttribute(name); long n; if (!Int64.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out n) || N(n) != s) throw new FormatException("Invalid number."); return n;
        }
        private static int Int(XmlElement e, string name) { return checked((int)Number(e, name)); }
        public static SeasonalFoodAndHeatingModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml"); if (xml.Length == 0 || xml.Length > 10000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 10000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "seasonalFoodHeating" || doc.ChildNodes.Count != 1) throw new FormatException("Invalid root.");
            Attributes(root, "version", "day", "sha256"); if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<SeasonalFoodSite> sites = new List<SeasonalFoodSite>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement s = node as XmlElement; if (s == null || s.Name != "site") throw new FormatException("Invalid site element.");
                Attributes(s, "id", "specialty", "residents", "stock", "spring", "summer", "autumn", "winter", "heatingWatts");
                SeasonalFoodSpecialty specialty; string kind = s.GetAttribute("specialty"); if (!Enum.TryParse<SeasonalFoodSpecialty>(kind, false, out specialty) || !Enum.IsDefined(typeof(SeasonalFoodSpecialty), specialty) || specialty.ToString() != kind) throw new FormatException("Invalid specialty.");
                List<SeasonalFoodShipment> shipments = new List<SeasonalFoodShipment>();
                foreach (XmlNode child in s.ChildNodes)
                {
                    XmlElement x = child as XmlElement; if (x == null || x.Name != "shipment" || x.HasChildNodes) throw new FormatException("Invalid shipment element.");
                    Attributes(x, "id", "food", "scheduledDay", "delayDays"); shipments.Add(new SeasonalFoodShipment(x.GetAttribute("id"), Number(x, "food"), Int(x, "scheduledDay"), Int(x, "delayDays")));
                }
                sites.Add(new SeasonalFoodSite(s.GetAttribute("id"), specialty, Int(s, "residents"), Number(s, "stock"), Int(s, "spring"), Int(s, "summer"), Int(s, "autumn"), Int(s, "winter"), Int(s, "heatingWatts"), shipments));
            }
            SeasonalFoodAndHeatingModel model = new SeasonalFoodAndHeatingModel(Int(root, "day"), sites);
            if (!String.Equals(root.GetAttribute("sha256"), ComputeDigest(model), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
