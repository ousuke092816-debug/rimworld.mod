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
    public enum CityFallPhase { Warning = 1, Fallen = 2, Recaptured = 3 }
    public enum EvacueeKind { Person = 1, Animal = 2 }

    // Weight is the space required on the convoy, in caller-defined integer units.
    public sealed class CityFallResident
    {
        public string Id { get; private set; }
        public string Name { get; private set; }
        public EvacueeKind Kind { get; private set; }
        public bool Child { get; private set; }
        public bool Injured { get; private set; }
        public int Health { get; private set; }
        public string State { get; private set; }
        public int Weight { get; private set; }

        public CityFallResident(string id, string name, EvacueeKind kind, bool child,
            bool injured, int health, string state, int weight)
        {
            CityFallValidation.Text(id, "id"); CityFallValidation.Text(name, "name");
            CityFallValidation.Text(state, "state");
            if (kind != EvacueeKind.Person && kind != EvacueeKind.Animal) throw new ArgumentOutOfRangeException("kind");
            if (kind == EvacueeKind.Animal && child) throw new ArgumentException("Child applies to people only.");
            if (health < 0 || health > 100) throw new ArgumentOutOfRangeException("health");
            if (weight <= 0 || weight > 1000000) throw new ArgumentOutOfRangeException("weight");
            Id = id; Name = name; Kind = kind; Child = child; Injured = injured;
            Health = health; State = state; Weight = weight;
        }
        internal int Priority { get { return Kind == EvacueeKind.Animal ? 3 : Child ? 0 : Injured ? 1 : 2; } }
    }

    public sealed class CityFallCargo
    {
        public string Id { get; private set; }
        public int Weight { get; private set; }
        public int Priority { get; private set; }
        public CityFallCargo(string id, int weight, int priority)
        {
            CityFallValidation.Text(id, "id");
            if (weight <= 0 || weight > 1000000) throw new ArgumentOutOfRangeException("weight");
            if (priority < 0 || priority > 1000000) throw new ArgumentOutOfRangeException("priority");
            Id = id; Weight = weight; Priority = priority;
        }
    }

    internal static class CityFallValidation
    {
        internal static void Text(string value, string name)
        {
            if (String.IsNullOrWhiteSpace(value)) throw new ArgumentException("Text is required.", name);
            if (value.Length > 512 || value != value.Trim() || value.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid text.", name);
            try { XmlConvert.VerifyXmlChars(value); }
            catch (XmlException e) { throw new ArgumentException("Invalid XML text.", name, e); }
        }
    }

    // A snapshot derives evacuation deterministically: children, injured people,
    // other people, animals, then cargo by ascending priority. Ties use ordinal ID.
    // Items that do not fit are left behind; later smaller items may still fit.
    public sealed class PlayerCityEvacuationAndRecaptureModel
    {
        private readonly ReadOnlyCollection<CityFallResident> residents;
        private readonly ReadOnlyCollection<CityFallCargo> cargo;
        private readonly ReadOnlyCollection<CityFallResident> evacuated;
        private readonly ReadOnlyCollection<CityFallResident> remaining;
        private readonly ReadOnlyCollection<CityFallCargo> loaded;
        public string CityId { get; private set; }
        public string ThreatId { get; private set; }
        public int WarningTick { get; private set; }
        public int AttackTick { get; private set; }
        public int PlayerCitiesBeforeFall { get; private set; }
        public int Capacity { get; private set; }
        public int UsedCapacity { get; private set; }
        public CityFallPhase Phase { get; private set; }
        public IList<CityFallResident> Residents { get { return residents; } }
        public IList<CityFallCargo> Cargo { get { return cargo; } }
        public IList<CityFallResident> Evacuated { get { return evacuated; } }
        public IList<CityFallResident> Remaining { get { return remaining; } }
        public IList<CityFallCargo> LoadedCargo { get { return loaded; } }
        public bool CampEstablished { get { return Phase != CityFallPhase.Warning && PlayerCitiesBeforeFall == 1 && evacuated.Count > 0; } }
        // On recapture these are the exact recorded individuals and their captured state.
        public IList<CityFallResident> RecapturedResidents { get { return Phase == CityFallPhase.Recaptured ? remaining : EmptyResidents; } }
        private static readonly ReadOnlyCollection<CityFallResident> EmptyResidents = new List<CityFallResident>().AsReadOnly();

        public PlayerCityEvacuationAndRecaptureModel(string cityId, string threatId, int warningTick,
            int attackTick, int playerCitiesBeforeFall, int capacity, CityFallPhase phase,
            IEnumerable<CityFallResident> residents, IEnumerable<CityFallCargo> cargo)
        {
            CityFallValidation.Text(cityId, "cityId"); CityFallValidation.Text(threatId, "threatId");
            if (warningTick < 0) throw new ArgumentOutOfRangeException("warningTick");
            if (attackTick <= warningTick) throw new ArgumentOutOfRangeException("attackTick");
            if (playerCitiesBeforeFall < 1) throw new ArgumentOutOfRangeException("playerCitiesBeforeFall");
            if (capacity < 0 || capacity > 1000000000) throw new ArgumentOutOfRangeException("capacity");
            if (phase != CityFallPhase.Warning && phase != CityFallPhase.Fallen && phase != CityFallPhase.Recaptured) throw new ArgumentOutOfRangeException("phase");
            if (residents == null) throw new ArgumentNullException("residents");
            if (cargo == null) throw new ArgumentNullException("cargo");
            List<CityFallResident> people = new List<CityFallResident>();
            List<CityFallCargo> goods = new List<CityFallCargo>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (CityFallResident person in residents)
            {
                if (person == null || !ids.Add(person.Id)) throw new ArgumentException("Null or duplicate resident.", "residents");
                if (people.Count >= 10000) throw new ArgumentException("Too many residents.", "residents");
                people.Add(person);
            }
            if (people.Count == 0) throw new ArgumentException("At least one resident is required.", "residents");
            ids.Clear();
            foreach (CityFallCargo item in cargo)
            {
                if (item == null || !ids.Add(item.Id)) throw new ArgumentException("Null or duplicate cargo.", "cargo");
                if (goods.Count >= 10000) throw new ArgumentException("Too much cargo.", "cargo");
                goods.Add(item);
            }
            people.Sort(delegate(CityFallResident a, CityFallResident b) { int c = a.Priority.CompareTo(b.Priority); return c != 0 ? c : StringComparer.Ordinal.Compare(a.Id, b.Id); });
            goods.Sort(delegate(CityFallCargo a, CityFallCargo b) { int c = a.Priority.CompareTo(b.Priority); return c != 0 ? c : StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<CityFallResident> ev = new List<CityFallResident>();
            List<CityFallResident> stay = new List<CityFallResident>();
            List<CityFallCargo> load = new List<CityFallCargo>();
            int used = 0;
            foreach (CityFallResident person in people) { if (person.Weight <= capacity - used) { ev.Add(person); used += person.Weight; } else stay.Add(person); }
            foreach (CityFallCargo item in goods) { if (item.Weight <= capacity - used) { load.Add(item); used += item.Weight; } }
            CityId = cityId; ThreatId = threatId; WarningTick = warningTick; AttackTick = attackTick;
            PlayerCitiesBeforeFall = playerCitiesBeforeFall; Capacity = capacity; UsedCapacity = used; Phase = phase;
            this.residents = people.AsReadOnly(); this.cargo = goods.AsReadOnly();
            evacuated = ev.AsReadOnly(); remaining = stay.AsReadOnly(); loaded = load.AsReadOnly();
        }
        public PlayerCityEvacuationAndRecaptureModel Fall(int tick)
        {
            if (Phase != CityFallPhase.Warning || tick < AttackTick) throw new InvalidOperationException("Fall requires a warning and an attack at or after its scheduled tick.");
            return Copy(CityFallPhase.Fallen);
        }
        public PlayerCityEvacuationAndRecaptureModel Recapture()
        {
            if (Phase != CityFallPhase.Fallen) throw new InvalidOperationException("Only a fallen city can be recaptured.");
            return Copy(CityFallPhase.Recaptured);
        }
        private PlayerCityEvacuationAndRecaptureModel Copy(CityFallPhase phase)
        {
            return new PlayerCityEvacuationAndRecaptureModel(CityId, ThreatId, WarningTick, AttackTick, PlayerCitiesBeforeFall, Capacity, phase, residents, cargo);
        }

        private static string N(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static void Attr(XmlWriter writer, string name, string value) { writer.WriteAttributeString(name, value); }
        private string WriteXml(string digest)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("cityFall"); Attr(w, "version", "1"); Attr(w, "city", CityId); Attr(w, "threat", ThreatId);
                Attr(w, "warning", N(WarningTick)); Attr(w, "attack", N(AttackTick)); Attr(w, "cities", N(PlayerCitiesBeforeFall));
                Attr(w, "capacity", N(Capacity)); Attr(w, "phase", N((int)Phase));
                if (digest != null) Attr(w, "sha256", digest);
                w.WriteStartElement("residents");
                foreach (CityFallResident p in residents)
                {
                    w.WriteStartElement("resident"); Attr(w, "id", p.Id); Attr(w, "name", p.Name); Attr(w, "kind", N((int)p.Kind));
                    Attr(w, "child", p.Child ? "1" : "0"); Attr(w, "injured", p.Injured ? "1" : "0");
                    Attr(w, "health", N(p.Health)); Attr(w, "state", p.State); Attr(w, "weight", N(p.Weight)); w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteStartElement("cargo");
                foreach (CityFallCargo c in cargo) { w.WriteStartElement("item"); Attr(w, "id", c.Id); Attr(w, "weight", N(c.Weight)); Attr(w, "priority", N(c.Priority)); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return b.ToString();
        }
        public string Digest
        {
            get
            {
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(WriteXml(null)));
                    StringBuilder b = new StringBuilder(64);
                    foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                    return b.ToString();
                }
            }
        }
        public string ToXml() { return WriteXml(Digest); }
        private static int IntAttr(XmlElement e, string name) { return Int32.Parse(e.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture); }
        private static bool BoolAttr(XmlElement e, string name)
        {
            string value = e.GetAttribute(name);
            if (value == "1") return true; if (value == "0") return false;
            throw new FormatException("Invalid boolean.");
        }
        public static PlayerCityEvacuationAndRecaptureModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 20000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "cityFall" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root.");
            XmlNodeList residentNodes = root.SelectNodes("residents/resident");
            XmlNodeList cargoNodes = root.SelectNodes("cargo/item");
            List<CityFallResident> people = new List<CityFallResident>();
            List<CityFallCargo> goods = new List<CityFallCargo>();
            foreach (XmlElement p in residentNodes) people.Add(new CityFallResident(p.GetAttribute("id"), p.GetAttribute("name"), (EvacueeKind)IntAttr(p, "kind"), BoolAttr(p, "child"), BoolAttr(p, "injured"), IntAttr(p, "health"), p.GetAttribute("state"), IntAttr(p, "weight")));
            foreach (XmlElement c in cargoNodes) goods.Add(new CityFallCargo(c.GetAttribute("id"), IntAttr(c, "weight"), IntAttr(c, "priority")));
            PlayerCityEvacuationAndRecaptureModel model = new PlayerCityEvacuationAndRecaptureModel(root.GetAttribute("city"), root.GetAttribute("threat"), IntAttr(root, "warning"), IntAttr(root, "attack"), IntAttr(root, "cities"), IntAttr(root, "capacity"), (CityFallPhase)IntAttr(root, "phase"), people, goods);
            // Exact canonical comparison rejects extra, missing, reordered or altered fields,
            // including a wrong digest, even if the XML parser would otherwise ignore them.
            if (!String.Equals(xml, model.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch.");
            return model;
        }
    }
}
