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
    // Planning coefficients are caller-supplied and are not native game rules.
    public sealed class OrbitalCargo
    {
        public string Id { get; private set; }
        public decimal Mass { get; private set; }
        public decimal Value { get; private set; }
        public OrbitalCargo(string id, decimal mass, decimal value)
        {
            OrbitalGravshipExpeditionFuelModel.CheckId(id);
            OrbitalGravshipExpeditionFuelModel.CheckNumber(mass, false);
            OrbitalGravshipExpeditionFuelModel.CheckNumber(value, true);
            Id = id; Mass = mass; Value = value;
        }
    }

    public sealed class OrbitalGravshipExpeditionFuelModel
    {
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly ReadOnlyCollection<OrbitalCargo> cargo;
        public IList<string> Dlcs { get { return dlcs; } }
        public IList<OrbitalCargo> Cargo { get { return cargo; } }
        public decimal Capacity { get; private set; }
        public decimal FuelAvailable { get; private set; }
        public decimal Distance { get; private set; }
        public decimal BaseFuelPerDistance { get; private set; }
        public decimal FuelPerMassDistance { get; private set; }
        public decimal BaseRisk { get; private set; }
        public decimal RiskPerMass { get; private set; }
        public decimal RiskLimit { get; private set; }
        public OrbitalGravshipExpeditionFuelModel(IEnumerable<string> dlcs, IEnumerable<OrbitalCargo> cargo,
            decimal capacity, decimal fuelAvailable, decimal distance, decimal baseFuelPerDistance,
            decimal fuelPerMassDistance, decimal baseRisk, decimal riskPerMass, decimal riskLimit)
        {
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (cargo == null) throw new ArgumentNullException("cargo");
            CheckNumber(capacity, false); CheckNumber(fuelAvailable, true); CheckNumber(distance, false);
            CheckNumber(baseFuelPerDistance, true); CheckNumber(fuelPerMassDistance, true);
            CheckProbability(baseRisk); CheckProbability(riskPerMass); CheckProbability(riskLimit);
            List<string> packs = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string pack in dlcs)
            {
                if (pack != "Royalty" && pack != "Ideology" && pack != "Biotech" && pack != "Odyssey") throw new ArgumentException("Unsupported DLC.");
                if (!seen.Add(pack)) throw new ArgumentException("Duplicate DLC.");
                packs.Add(pack);
            }
            if (!seen.Contains("Odyssey")) throw new ArgumentException("Odyssey is required.");
            packs.Sort(StringComparer.Ordinal);
            List<OrbitalCargo> items = new List<OrbitalCargo>();
            seen.Clear();
            foreach (OrbitalCargo item in cargo)
            {
                if (item == null) throw new ArgumentException("Null cargo.");
                if (!seen.Add(item.Id)) throw new ArgumentException("Duplicate cargo.");
                items.Add(item);
                if (items.Count > 20) throw new ArgumentException("At most 20 cargo items are supported.");
            }
            items.Sort(delegate(OrbitalCargo a, OrbitalCargo b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            this.dlcs = packs.AsReadOnly(); this.cargo = items.AsReadOnly();
            Capacity = capacity; FuelAvailable = fuelAvailable; Distance = distance;
            BaseFuelPerDistance = baseFuelPerDistance; FuelPerMassDistance = fuelPerMassDistance;
            BaseRisk = baseRisk; RiskPerMass = riskPerMass; RiskLimit = riskLimit;
        }
        internal static void CheckId(string value)
        {
            if (String.IsNullOrEmpty(value) || value.Trim() != value || value.Length > 128) throw new ArgumentException("Invalid identifier.");
            XmlConvert.VerifyXmlChars(value);
        }
        internal static void CheckNumber(decimal value, bool zero)
        {
            if (value < 0 || (!zero && value == 0) || value > 1000000m) throw new ArgumentOutOfRangeException("value");
        }
        private static void CheckProbability(decimal value)
        {
            if (value < 0 || value > 1) throw new ArgumentOutOfRangeException("value");
        }
        public decimal FuelFor(decimal mass)
        {
            CheckNumber(mass, true);
            return Distance * (BaseFuelPerDistance + FuelPerMassDistance * mass);
        }
        public decimal RiskFor(decimal mass)
        {
            CheckNumber(mass, true);
            return Math.Min(1m, BaseRisk + RiskPerMass * mass);
        }
        // Returns null when even the empty flight is infeasible. Ties prefer lower mass,
        // then the first ordinal subset encountered.
        public IList<OrbitalCargo> OptimizeCargo()
        {
            decimal bestValue = -1m, bestMass = 0m;
            int best = 0, combinations = 1 << cargo.Count;
            for (int mask = 0; mask < combinations; mask++)
            {
                decimal mass = 0m, value = 0m;
                for (int i = 0; i < cargo.Count; i++) if ((mask & (1 << i)) != 0) { mass += cargo[i].Mass; value += cargo[i].Value; }
                if (mass > Capacity || FuelFor(mass) > FuelAvailable || RiskFor(mass) > RiskLimit) continue;
                if (value > bestValue || (value == bestValue && mass < bestMass)) { bestValue = value; bestMass = mass; best = mask; }
            }
            if (bestValue < 0) return null;
            List<OrbitalCargo> result = new List<OrbitalCargo>();
            for (int i = 0; i < cargo.Count; i++) if ((best & (1 << i)) != 0) result.Add(cargo[i]);
            return result.AsReadOnly();
        }
        private static string Num(decimal n) { return n.ToString("0.############################", CultureInfo.InvariantCulture); }
        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false; s.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("expedition");
                w.WriteAttributeString("capacity", Num(Capacity)); w.WriteAttributeString("fuel", Num(FuelAvailable));
                w.WriteAttributeString("distance", Num(Distance)); w.WriteAttributeString("baseFuel", Num(BaseFuelPerDistance));
                w.WriteAttributeString("massFuel", Num(FuelPerMassDistance)); w.WriteAttributeString("baseRisk", Num(BaseRisk));
                w.WriteAttributeString("massRisk", Num(RiskPerMass)); w.WriteAttributeString("riskLimit", Num(RiskLimit));
                foreach (string d in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", d); w.WriteEndElement(); }
                foreach (OrbitalCargo c in cargo) { w.WriteStartElement("cargo"); w.WriteAttributeString("id", c.Id); w.WriteAttributeString("mass", Num(c.Mass)); w.WriteAttributeString("value", Num(c.Value)); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
                StringBuilder b = new StringBuilder();
                foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public string ToXml() { return "<orbital digest=\"" + Digest() + "\">" + Payload() + "</orbital>"; }
        private static decimal ReadNumber(XmlElement e, string name)
        {
            decimal n;
            if (!decimal.TryParse(e.GetAttribute(name), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out n)) throw new FormatException("Invalid number: " + name);
            return n;
        }
        public static OrbitalGravshipExpeditionFuelModel FromXml(string xml)
        {
            if (String.IsNullOrEmpty(xml)) throw new ArgumentException("XML is required.");
            XmlReaderSettings s = new XmlReaderSettings(); s.DtdProcessing = DtdProcessing.Prohibit; s.XmlResolver = null; s.MaxCharactersInDocument = 1000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader r = XmlReader.Create(input, s)) doc.Load(r);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "orbital" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid envelope.");
            XmlElement e = (XmlElement)root.FirstChild;
            if (e.Name != "expedition") throw new FormatException("Invalid payload.");
            List<string> packs = new List<string>(); List<OrbitalCargo> items = new List<OrbitalCargo>();
            foreach (XmlNode node in e.ChildNodes)
            {
                XmlElement child = node as XmlElement;
                if (child == null) throw new FormatException("Invalid child.");
                if (child.Name == "dlc") packs.Add(child.GetAttribute("name"));
                else if (child.Name == "cargo") items.Add(new OrbitalCargo(child.GetAttribute("id"), ReadNumber(child, "mass"), ReadNumber(child, "value")));
                else throw new FormatException("Unknown child.");
            }
            OrbitalGravshipExpeditionFuelModel model = new OrbitalGravshipExpeditionFuelModel(packs, items, ReadNumber(e, "capacity"), ReadNumber(e, "fuel"), ReadNumber(e, "distance"), ReadNumber(e, "baseFuel"), ReadNumber(e, "massFuel"), ReadNumber(e, "baseRisk"), ReadNumber(e, "massRisk"), ReadNumber(e, "riskLimit"));
            if (!String.Equals(xml, model.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return model;
        }
    }
}
