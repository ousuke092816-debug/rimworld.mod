using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum RefugeeCityStatus { Besieged = 1, Occupied = 2, Liberated = 3 }

    public sealed class RefugeeCity
    {
        public string Id { get; internal set; }
        public RefugeeCityStatus Status { get; internal set; }
        public int Hosted { get; internal set; }
        public int Returned { get; internal set; }
        public int Resettled { get; internal set; }
        public int Lost { get; internal set; }
        public int Goodwill { get; internal set; }
        public long TotalTracked { get { return (long)Hosted + Returned + Resettled + Lost; } }
    }

    public sealed class PrisonerExchangeAgreement
    {
        public string Id { get; internal set; }
        public string Counterparty { get; internal set; }
        public int HostRelease { get; internal set; }
        public int CounterpartyRelease { get; internal set; }
        public bool Accepted { get; internal set; }
        public bool Completed { get; internal set; }
        public bool Cancelled { get; internal set; }
    }

    internal sealed class RefugeeEvent
    {
        internal string Type, Key, Subject;
        internal int A, B;
        internal RefugeeEvent(string type, string key, string subject, int a, int b)
        { Type = type; Key = key; Subject = subject; A = a; B = b; }
    }

    // Planning assumptions: one shelter and one food slot per hosted person;
    // each admitted person yields one goodwill. Food slots are reserved, not consumed.
    // Prisoners are a separate population and must not include tracked refugees.
    // One model's prisoner pools belong to the host and one counterparty.
    public sealed class RefugeeAndResettlementModel
    {
        private readonly Dictionary<string, RefugeeCity> cities = new Dictionary<string, RefugeeCity>(StringComparer.Ordinal);
        private readonly Dictionary<string, PrisonerExchangeAgreement> agreements = new Dictionary<string, PrisonerExchangeAgreement>(StringComparer.Ordinal);
        private readonly HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<RefugeeEvent> events = new List<RefugeeEvent>();
        private readonly int initialShelter, initialFood, initialHostPrisoners, initialOtherPrisoners;
        public int ShelterCapacity { get; private set; }
        public int FoodCapacity { get; private set; }
        public int HostHeldPrisoners { get; private set; }
        public int OtherHeldPrisoners { get; private set; }
        public string ExchangeCounterparty { get; private set; }
        public long HostReleasedPrisoners { get { return (long)initialHostPrisoners - HostHeldPrisoners; } }
        public long OtherReleasedPrisoners { get { return (long)initialOtherPrisoners - OtherHeldPrisoners; } }
        public long Hosted { get; private set; }
        public long Returned { get; private set; }
        public long Resettled { get; private set; }
        public long Lost { get; private set; }
        public long TotalTracked { get; private set; }
        public string StateDigest { get { return RefugeeResettlementXmlCodec.Digest(this); } }
        internal IList<RefugeeEvent> Events { get { return events.AsReadOnly(); } }
        internal int InitialShelter { get { return initialShelter; } }
        internal int InitialFood { get { return initialFood; } }
        internal int InitialHostPrisoners { get { return initialHostPrisoners; } }
        internal int InitialOtherPrisoners { get { return initialOtherPrisoners; } }

        public RefugeeAndResettlementModel(int shelterCapacity, int foodCapacity, int hostHeldPrisoners, int otherHeldPrisoners)
        {
            if (shelterCapacity < 0 || foodCapacity < 0 || hostHeldPrisoners < 0 || otherHeldPrisoners < 0) throw new ArgumentOutOfRangeException("capacity");
            initialShelter = ShelterCapacity = shelterCapacity; initialFood = FoodCapacity = foodCapacity;
            initialHostPrisoners = HostHeldPrisoners = hostHeldPrisoners; initialOtherPrisoners = OtherHeldPrisoners = otherHeldPrisoners;
        }
        private static void Identifier(string value)
        {
            if (String.IsNullOrWhiteSpace(value) || value != value.Trim() || value.Length > 128) throw new ArgumentException("Invalid identifier");
            XmlConvert.VerifyXmlChars(value);
        }
        private void Prepare(string key)
        {
            Identifier(key);
            if (keys.Contains(key)) throw new InvalidOperationException("Event key already used");
            if (events.Count >= 10000) throw new InvalidOperationException("Event limit reached");
        }
        private void Record(string type, string key, string subject, int a, int b)
        { keys.Add(key); events.Add(new RefugeeEvent(type, key, subject, a, b)); }
        public RefugeeCity GetCity(string id)
        { RefugeeCity city; Identifier(id); if (!cities.TryGetValue(id, out city)) throw new InvalidOperationException("Unknown city"); return city; }
        public PrisonerExchangeAgreement GetAgreement(string id)
        { PrisonerExchangeAgreement agreement; Identifier(id); if (!agreements.TryGetValue(id, out agreement)) throw new InvalidOperationException("Unknown agreement"); return agreement; }
        public void RegisterCity(string key, string id, RefugeeCityStatus status)
        {
            Prepare(key); Identifier(id);
            if (cities.ContainsKey(id) || (status != RefugeeCityStatus.Besieged && status != RefugeeCityStatus.Occupied)) throw new InvalidOperationException("Invalid city registration");
            cities.Add(id, new RefugeeCity { Id = id, Status = status }); Record("city", key, id, (int)status, 0);
        }
        public void SetCityStatus(string key, string id, RefugeeCityStatus status)
        {
            Prepare(key); RefugeeCity city = GetCity(id);
            if (city.Status == RefugeeCityStatus.Liberated || status == city.Status || (status != RefugeeCityStatus.Besieged && status != RefugeeCityStatus.Occupied && status != RefugeeCityStatus.Liberated)) throw new InvalidOperationException("Invalid city transition");
            city.Status = status; Record("status", key, id, (int)status, 0);
        }
        public void SetCapacity(string key, int shelter, int food)
        {
            Prepare(key);
            if (shelter < Hosted || food < Hosted) throw new InvalidOperationException("Capacity below current occupancy");
            ShelterCapacity = shelter; FoodCapacity = food; Record("capacity", key, "", shelter, food);
        }
        public int AvailableCapacity { get { return (int)Math.Min((long)ShelterCapacity - Hosted, (long)FoodCapacity - Hosted); } }
        public void Admit(string key, string cityId, int count)
        {
            Prepare(key); RefugeeCity city = GetCity(cityId);
            if (count <= 0 || count > AvailableCapacity || city.Status == RefugeeCityStatus.Liberated) throw new InvalidOperationException("Intake unavailable");
            int nextHosted = checked(city.Hosted + count), nextGoodwill = checked(city.Goodwill + count);
            city.Hosted = nextHosted; city.Goodwill = nextGoodwill; Hosted += count; TotalTracked += count;
            Record("admit", key, cityId, count, 0);
        }
        // Return and resettlement require explicit voluntary consent and liberation.
        public void Return(string key, string cityId, int count, bool voluntary)
        { Move(key, cityId, count, voluntary, "return"); }
        public void Resettle(string key, string cityId, int count, bool voluntary)
        { Move(key, cityId, count, voluntary, "resettle"); }
        public void RecordLoss(string key, string cityId, int count)
        { Move(key, cityId, count, true, "loss"); }
        private void Move(string key, string cityId, int count, bool voluntary, string type)
        {
            Prepare(key); RefugeeCity city = GetCity(cityId);
            if (!voluntary || count <= 0 || count > city.Hosted || (type != "loss" && city.Status != RefugeeCityStatus.Liberated)) throw new InvalidOperationException("Movement unavailable");
            int next = checked((type == "return" ? city.Returned : type == "resettle" ? city.Resettled : city.Lost) + count);
            city.Hosted -= count; Hosted -= count;
            if (type == "return") { city.Returned = next; Returned += count; }
            else if (type == "resettle") { city.Resettled = next; Resettled += count; }
            else { city.Lost = next; Lost += count; }
            Record(type, key, cityId, count, 0);
        }
        public void ProposeExchange(string key, string agreementId, string counterparty, int hostRelease, int counterpartyRelease)
        {
            Prepare(key); Identifier(agreementId); Identifier(counterparty);
            if (agreements.ContainsKey(agreementId) || (ExchangeCounterparty != null && ExchangeCounterparty != counterparty) || hostRelease < 0 || counterpartyRelease < 0 || (hostRelease == 0 && counterpartyRelease == 0)) throw new InvalidOperationException("Invalid agreement");
            // The agreement id and counterparty are stored in separate events' fields via a length-prefixed subject.
            string subject = agreementId.Length.ToString(CultureInfo.InvariantCulture) + ":" + agreementId + counterparty;
            agreements.Add(agreementId, new PrisonerExchangeAgreement { Id = agreementId, Counterparty = counterparty, HostRelease = hostRelease, CounterpartyRelease = counterpartyRelease });
            ExchangeCounterparty = counterparty;
            Record("propose", key, subject, hostRelease, counterpartyRelease);
        }
        public void AcceptExchange(string key, string agreementId, bool hostConsent, bool counterpartyConsent)
        {
            Prepare(key); PrisonerExchangeAgreement agreement = GetAgreement(agreementId);
            if (!hostConsent || !counterpartyConsent || agreement.Accepted || agreement.Cancelled || agreement.Completed) throw new InvalidOperationException("Agreement not accepted");
            agreement.Accepted = true; Record("accept", key, agreementId, 0, 0);
        }
        public void CompleteExchange(string key, string agreementId)
        {
            Prepare(key); PrisonerExchangeAgreement agreement = GetAgreement(agreementId);
            if (!agreement.Accepted || agreement.Completed || agreement.Cancelled || agreement.HostRelease > HostHeldPrisoners || agreement.CounterpartyRelease > OtherHeldPrisoners) throw new InvalidOperationException("Exchange unavailable");
            HostHeldPrisoners -= agreement.HostRelease; OtherHeldPrisoners -= agreement.CounterpartyRelease; agreement.Completed = true;
            Record("complete", key, agreementId, 0, 0);
        }
        public void CancelExchange(string key, string agreementId)
        {
            Prepare(key); PrisonerExchangeAgreement agreement = GetAgreement(agreementId);
            if (agreement.Completed || agreement.Cancelled) throw new InvalidOperationException("Agreement closed");
            agreement.Cancelled = true; Record("cancel", key, agreementId, 0, 0);
        }
    }

    public static class RefugeeResettlementXmlCodec
    {
        private static string Number(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string Write(RefugeeAndResettlementModel model, string digest)
        {
            if (model == null) throw new ArgumentNullException("model");
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize };
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("refugeeState"); writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("shelter", Number(model.InitialShelter)); writer.WriteAttributeString("food", Number(model.InitialFood));
                writer.WriteAttributeString("hostPrisoners", Number(model.InitialHostPrisoners)); writer.WriteAttributeString("otherPrisoners", Number(model.InitialOtherPrisoners));
                if (digest != null) writer.WriteAttributeString("digest", digest);
                foreach (RefugeeEvent e in model.Events)
                {
                    writer.WriteStartElement("event"); writer.WriteAttributeString("type", e.Type); writer.WriteAttributeString("key", e.Key);
                    writer.WriteAttributeString("subject", e.Subject); writer.WriteAttributeString("a", Number(e.A)); writer.WriteAttributeString("b", Number(e.B)); writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return text.ToString();
        }
        public static string Digest(RefugeeAndResettlementModel model)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Write(model, null))); StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public static string Serialize(RefugeeAndResettlementModel model) { return Write(model, Digest(model)); }
        private static int IntAttribute(XmlElement element, string name)
        { return Int32.Parse(element.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture); }
        public static RefugeeAndResettlementModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > 4000000) throw new ArgumentException("XML too large");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4000000 };
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "refugeeState" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root");
            RefugeeAndResettlementModel model = new RefugeeAndResettlementModel(IntAttribute(root, "shelter"), IntAttribute(root, "food"), IntAttribute(root, "hostPrisoners"), IntAttribute(root, "otherPrisoners"));
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "event") throw new FormatException("Invalid event");
                string type = e.GetAttribute("type"), key = e.GetAttribute("key"), subject = e.GetAttribute("subject");
                int a = IntAttribute(e, "a"), b = IntAttribute(e, "b");
                switch (type)
                {
                    case "city": model.RegisterCity(key, subject, (RefugeeCityStatus)a); break;
                    case "status": model.SetCityStatus(key, subject, (RefugeeCityStatus)a); break;
                    case "capacity": model.SetCapacity(key, a, b); break;
                    case "admit": model.Admit(key, subject, a); break;
                    case "return": model.Return(key, subject, a, true); break;
                    case "resettle": model.Resettle(key, subject, a, true); break;
                    case "loss": model.RecordLoss(key, subject, a); break;
                    case "propose":
                        int colon = subject.IndexOf(':'); int length;
                        if (colon <= 0 || !Int32.TryParse(subject.Substring(0, colon), NumberStyles.None, CultureInfo.InvariantCulture, out length) || length <= 0 || length > subject.Length - colon - 1) throw new FormatException("Invalid exchange subject");
                        model.ProposeExchange(key, subject.Substring(colon + 1, length), subject.Substring(colon + 1 + length), a, b); break;
                    case "accept": model.AcceptExchange(key, subject, true, true); break;
                    case "complete": model.CompleteExchange(key, subject); break;
                    case "cancel": model.CancelExchange(key, subject); break;
                    default: throw new FormatException("Unknown event");
                }
            }
            if (!String.Equals(xml, Serialize(model), StringComparison.Ordinal)) throw new FormatException("Noncanonical or altered state");
            return model;
        }
    }
}
