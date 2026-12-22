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
    public enum GridWeather { ColdWave, HeatWave }
    public enum GridCulture { Starmound, Irontree, Forge, Whitecrown, Tidering, Skymark }

    // All power values are watts, energy values watt-hours, and duration hours.
    public sealed class GridInsulationBuilding
    {
        public string Id { get; private set; }
        public GridCulture Culture { get; private set; }
        public int ReductionBasisPoints { get; private set; }
        public GridInsulationBuilding(string id, GridCulture culture, int reductionBasisPoints)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (String.IsNullOrWhiteSpace(id) || id != id.Trim() || id.Length > 128) throw new ArgumentException("Invalid identifier.", "id");
            XmlConvert.VerifyXmlChars(id);
            if (!Enum.IsDefined(typeof(GridCulture), culture)) throw new ArgumentOutOfRangeException("culture");
            if (reductionBasisPoints < 0 || reductionBasisPoints > 10000) throw new ArgumentOutOfRangeException("reductionBasisPoints");
            Id = id; Culture = culture; ReductionBasisPoints = reductionBasisPoints;
        }
    }

    public sealed class GridForecast
    {
        public decimal ThermalDemandWatts { get; private set; }
        public decimal AvailableThermalWatts { get; private set; }
        public decimal ThermalShortfallWatts { get; private set; }
        public decimal PowerShortfallWattHours { get; private set; }
        public decimal RemainingBatteryWattHours { get; private set; }
        internal GridForecast(decimal demand, decimal available, decimal shortfall, decimal powerShortfall, decimal battery)
        { ThermalDemandWatts = demand; AvailableThermalWatts = available; ThermalShortfallWatts = shortfall; PowerShortfallWattHours = powerShortfall; RemainingBatteryWattHours = battery; }
    }

    public sealed class ColonySeasonalPowerAndHeatingGridModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<GridInsulationBuilding> buildings;
        public GridWeather Weather { get; private set; }
        public int Hours { get; private set; }
        public long GenerationWatts { get; private set; }
        public long BaseLoadWatts { get; private set; }
        public long BatteryWattHours { get; private set; }
        public long ThermalDemandWatts { get; private set; }
        public long ThermalCapacityWatts { get; private set; }
        public IList<string> Dlcs { get { return dlcs; } }
        public IList<GridInsulationBuilding> Buildings { get { return buildings; } }
        public ColonySeasonalPowerAndHeatingGridModel(GridWeather weather, int hours, long generationWatts, long baseLoadWatts, long batteryWattHours, long thermalDemandWatts, long thermalCapacityWatts, IEnumerable<string> dlcs, IEnumerable<GridInsulationBuilding> buildings)
        {
            if (!Enum.IsDefined(typeof(GridWeather), weather)) throw new ArgumentOutOfRangeException("weather");
            if (hours < 1 || hours > 10000) throw new ArgumentOutOfRangeException("hours");
            CheckPower(generationWatts); CheckPower(baseLoadWatts); CheckPower(batteryWattHours); CheckPower(thermalDemandWatts); CheckPower(thermalCapacityWatts);
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (buildings == null) throw new ArgumentNullException("buildings");
            List<string> d = new List<string>(); HashSet<string> ds = new HashSet<string>(StringComparer.Ordinal);
            foreach (string x in dlcs) { if (x != "Royalty" && x != "Ideology" && x != "Biotech" && x != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs"); if (!ds.Add(x)) throw new ArgumentException("Duplicate DLC.", "dlcs"); d.Add(x); }
            d.Sort(StringComparer.Ordinal);
            List<GridInsulationBuilding> b = new List<GridInsulationBuilding>(); HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (GridInsulationBuilding x in buildings) { if (x == null || !ids.Add(x.Id)) throw new ArgumentException("Null or duplicate building.", "buildings"); if (b.Count >= 10000) throw new ArgumentException("Too many buildings.", "buildings"); b.Add(x); }
            b.Sort(delegate(GridInsulationBuilding a, GridInsulationBuilding c) { return StringComparer.Ordinal.Compare(a.Id, c.Id); });
            Weather = weather; Hours = hours; GenerationWatts = generationWatts; BaseLoadWatts = baseLoadWatts; BatteryWattHours = batteryWattHours; ThermalDemandWatts = thermalDemandWatts; ThermalCapacityWatts = thermalCapacityWatts; this.dlcs = d.AsReadOnly(); this.buildings = b.AsReadOnly();
        }
        private static void CheckPower(long value) { if (value < 0 || value > 1000000000000L) throw new ArgumentOutOfRangeException("value"); }
        // Each culture contributes only its strongest building; reductions compound, avoiding unbounded stacking.
        public GridForecast Forecast()
        {
            int[] best = new int[6]; foreach (GridInsulationBuilding b in buildings) best[(int)b.Culture] = Math.Max(best[(int)b.Culture], b.ReductionBasisPoints);
            decimal demand = ThermalDemandWatts; foreach (int rate in best) demand = demand * (10000 - rate) / 10000m;
            decimal requested = Math.Min(demand, ThermalCapacityWatts);
            decimal energy = (decimal)GenerationWatts * Hours + BatteryWattHours;
            decimal baseEnergy = (decimal)BaseLoadWatts * Hours;
            decimal thermalEnergy = Math.Max(0m, energy - baseEnergy);
            decimal available = Math.Min(requested, thermalEnergy / Hours);
            decimal total = baseEnergy + requested * Hours;
            return new GridForecast(demand, available, demand - available, Math.Max(0m, total - energy), Math.Max(0m, BatteryWattHours - Math.Max(0m, total - (decimal)GenerationWatts * Hours)));
        }
        private static string N(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder s = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(s, settings)) {
                w.WriteStartElement("grid"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("weather", Weather.ToString()); w.WriteAttributeString("hours", N(Hours)); w.WriteAttributeString("generation", N(GenerationWatts)); w.WriteAttributeString("baseLoad", N(BaseLoadWatts)); w.WriteAttributeString("battery", N(BatteryWattHours)); w.WriteAttributeString("demand", N(ThermalDemandWatts)); w.WriteAttributeString("capacity", N(ThermalCapacityWatts));
                w.WriteStartElement("dlcs"); foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); } w.WriteEndElement();
                w.WriteStartElement("buildings"); foreach (GridInsulationBuilding b in buildings) { w.WriteStartElement("building"); w.WriteAttributeString("id", b.Id); w.WriteAttributeString("culture", b.Culture.ToString()); w.WriteAttributeString("reduction", N(b.ReductionBasisPoints)); w.WriteEndElement(); } w.WriteEndElement(); w.WriteEndElement();
            } return s.ToString();
        }
        public string StateDigest { get { using (SHA256 h = SHA256.Create()) { byte[] bytes = h.ComputeHash(Encoding.UTF8.GetBytes(Payload())); return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant(); } } }
        public string ToXml() { return "<snapshot digest=\"" + StateDigest + "\">" + Payload() + "</snapshot>"; }
        private static long Number(XmlElement e, string name) { return Int64.Parse(e.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture); }
        public static ColonySeasonalPowerAndHeatingGridModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; using (StringReader s = new StringReader(xml)) using (XmlReader r = XmlReader.Create(s, settings)) doc.Load(r);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "snapshot") throw new FormatException("Invalid snapshot.");
            XmlElement grid = root.SelectSingleNode("grid") as XmlElement; if (grid == null) throw new FormatException("Missing grid.");
            GridWeather weather; if (!Enum.TryParse<GridWeather>(grid.GetAttribute("weather"), false, out weather)) throw new FormatException("Invalid weather.");
            List<string> d = new List<string>(); foreach (XmlNode node in grid.SelectNodes("dlcs/dlc")) d.Add(((XmlElement)node).GetAttribute("name"));
            List<GridInsulationBuilding> b = new List<GridInsulationBuilding>(); foreach (XmlNode node in grid.SelectNodes("buildings/building")) { XmlElement e = (XmlElement)node; GridCulture culture; if (!Enum.TryParse<GridCulture>(e.GetAttribute("culture"), false, out culture)) throw new FormatException("Invalid culture."); b.Add(new GridInsulationBuilding(e.GetAttribute("id"), culture, checked((int)Number(e, "reduction")))); }
            ColonySeasonalPowerAndHeatingGridModel result = new ColonySeasonalPowerAndHeatingGridModel(weather, checked((int)Number(grid, "hours")), Number(grid, "generation"), Number(grid, "baseLoad"), Number(grid, "battery"), Number(grid, "demand"), Number(grid, "capacity"), d, b);
            if (!String.Equals(doc.OuterXml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Invalid, noncanonical, or modified snapshot."); return result;
        }
    }
}
