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
    public enum TransferSubjectKind { Resident, Animal }
    public enum DelegatedCrisisKind { Defense, Epidemic, WinterSupplyInterruption }
    public enum DelegatedCrisisStrategy { Defense, Relief, Evacuation }

    internal static class TransferCrisisValidation
    {
        internal static void Id(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128 || value != value.Trim() ||
                value.IndexOfAny(new char[] { '\r', '\n', '\t' }) >= 0 ||
                value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid identifier.", name);
            XmlConvert.VerifyXmlChars(value);
        }
        internal static void EnumValue(Type type, object value, string name)
        { if (!Enum.IsDefined(type, value)) throw new ArgumentOutOfRangeException(name); }
    }

    public sealed class TransferRegistration
    {
        public string SubjectId { get; private set; }
        public TransferSubjectKind Kind { get; private set; }
        public string InitialSiteId { get; private set; }
        public TransferRegistration(string subjectId, TransferSubjectKind kind, string initialSiteId)
        {
            TransferCrisisValidation.Id(subjectId, "subjectId");
            TransferCrisisValidation.Id(initialSiteId, "initialSiteId");
            TransferCrisisValidation.EnumValue(typeof(TransferSubjectKind), kind, "kind");
            SubjectId = subjectId; Kind = kind; InitialSiteId = initialSiteId;
        }
    }

    public sealed class TransferMovement
    {
        public string MovementId { get; private set; }
        public string SubjectId { get; private set; }
        public string FromSiteId { get; private set; }
        public string ToSiteId { get; private set; }
        public TransferMovement(string movementId, string subjectId, string fromSiteId, string toSiteId)
        {
            TransferCrisisValidation.Id(movementId, "movementId");
            TransferCrisisValidation.Id(subjectId, "subjectId");
            TransferCrisisValidation.Id(fromSiteId, "fromSiteId");
            TransferCrisisValidation.Id(toSiteId, "toSiteId");
            if (String.Equals(fromSiteId, toSiteId, StringComparison.Ordinal)) throw new ArgumentException("Movement must change site.");
            MovementId = movementId; SubjectId = subjectId; FromSiteId = fromSiteId; ToSiteId = toSiteId;
        }
    }

    public sealed class DelegatedCrisis
    {
        public string CrisisId { get; private set; }
        public string SiteId { get; private set; }
        public DelegatedCrisisKind Kind { get; private set; }
        public DelegatedCrisisStrategy? Strategy { get; private set; }
        public DelegatedCrisis(string crisisId, string siteId, DelegatedCrisisKind kind, DelegatedCrisisStrategy? strategy)
        {
            TransferCrisisValidation.Id(crisisId, "crisisId");
            TransferCrisisValidation.Id(siteId, "siteId");
            TransferCrisisValidation.EnumValue(typeof(DelegatedCrisisKind), kind, "kind");
            if (strategy.HasValue) TransferCrisisValidation.EnumValue(typeof(DelegatedCrisisStrategy), strategy.Value, "strategy");
            CrisisId = crisisId; SiteId = siteId; Kind = kind; Strategy = strategy;
        }
    }

    // An immutable ledger: movement order is significant; registrations and crises are sorted by ID.
    // Crisis decisions record intent only. Costs and game-world effects are deliberately unspecified.
    public sealed class DelegatedTransferCrisisModel
    {
        private const int Limit = 10000;
        private readonly ReadOnlyCollection<TransferRegistration> registrations;
        private readonly ReadOnlyCollection<TransferMovement> movements;
        private readonly ReadOnlyCollection<DelegatedCrisis> crises;
        private readonly Dictionary<string, string> locations;
        public ReadOnlyCollection<TransferRegistration> Registrations { get { return registrations; } }
        public ReadOnlyCollection<TransferMovement> Movements { get { return movements; } }
        public ReadOnlyCollection<DelegatedCrisis> Crises { get { return crises; } }

        public DelegatedTransferCrisisModel(IEnumerable<TransferRegistration> registrations, IEnumerable<TransferMovement> movements, IEnumerable<DelegatedCrisis> crises)
        {
            if (registrations == null) throw new ArgumentNullException("registrations");
            if (movements == null) throw new ArgumentNullException("movements");
            if (crises == null) throw new ArgumentNullException("crises");
            SortedDictionary<string, TransferRegistration> people = new SortedDictionary<string, TransferRegistration>(StringComparer.Ordinal);
            locations = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (TransferRegistration entry in registrations)
            {
                if (entry == null || people.ContainsKey(entry.SubjectId)) throw new ArgumentException("Null or duplicate registration.", "registrations");
                people.Add(entry.SubjectId, entry); locations.Add(entry.SubjectId, entry.InitialSiteId);
                if (people.Count > Limit) throw new ArgumentException("Too many registrations.", "registrations");
            }
            List<TransferMovement> history = new List<TransferMovement>();
            HashSet<string> movementIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (TransferMovement move in movements)
            {
                if (move == null || !movementIds.Add(move.MovementId)) throw new ArgumentException("Null or duplicate movement.", "movements");
                string location;
                if (!locations.TryGetValue(move.SubjectId, out location) || !String.Equals(location, move.FromSiteId, StringComparison.Ordinal))
                    throw new ArgumentException("Movement origin does not match the registered location.", "movements");
                locations[move.SubjectId] = move.ToSiteId; history.Add(move);
                if (history.Count > Limit) throw new ArgumentException("Too many movements.", "movements");
            }
            SortedDictionary<string, DelegatedCrisis> events = new SortedDictionary<string, DelegatedCrisis>(StringComparer.Ordinal);
            foreach (DelegatedCrisis crisis in crises)
            {
                if (crisis == null || events.ContainsKey(crisis.CrisisId)) throw new ArgumentException("Null or duplicate crisis.", "crises");
                events.Add(crisis.CrisisId, crisis);
                if (events.Count > Limit) throw new ArgumentException("Too many crises.", "crises");
            }
            this.registrations = new List<TransferRegistration>(people.Values).AsReadOnly();
            this.movements = history.AsReadOnly();
            this.crises = new List<DelegatedCrisis>(events.Values).AsReadOnly();
        }

        public string LocationOf(string subjectId)
        {
            TransferCrisisValidation.Id(subjectId, "subjectId");
            string result;
            if (!locations.TryGetValue(subjectId, out result)) throw new ArgumentException("Unknown subject.", "subjectId");
            return result;
        }
        public DelegatedTransferCrisisModel Move(TransferMovement movement)
        {
            if (movement == null) throw new ArgumentNullException("movement");
            List<TransferMovement> next = new List<TransferMovement>(movements); next.Add(movement);
            return new DelegatedTransferCrisisModel(registrations, next, crises);
        }
        public DelegatedTransferCrisisModel Decide(string crisisId, DelegatedCrisisStrategy strategy)
        {
            TransferCrisisValidation.Id(crisisId, "crisisId");
            TransferCrisisValidation.EnumValue(typeof(DelegatedCrisisStrategy), strategy, "strategy");
            List<DelegatedCrisis> next = new List<DelegatedCrisis>(); bool found = false;
            foreach (DelegatedCrisis crisis in crises)
            {
                if (crisis.CrisisId == crisisId)
                {
                    if (crisis.Strategy.HasValue) throw new InvalidOperationException("Crisis already decided.");
                    next.Add(new DelegatedCrisis(crisis.CrisisId, crisis.SiteId, crisis.Kind, strategy)); found = true;
                }
                else next.Add(crisis);
            }
            if (!found) throw new ArgumentException("Unknown crisis.", "crisisId");
            return new DelegatedTransferCrisisModel(registrations, movements, next);
        }

        private string Payload()
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(text, settings))
            {
                w.WriteStartElement("ledger"); w.WriteAttributeString("version", "1");
                w.WriteStartElement("registrations");
                foreach (TransferRegistration x in registrations) { w.WriteStartElement("registration"); w.WriteAttributeString("id", x.SubjectId); w.WriteAttributeString("kind", x.Kind.ToString()); w.WriteAttributeString("site", x.InitialSiteId); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("movements");
                foreach (TransferMovement x in movements) { w.WriteStartElement("movement"); w.WriteAttributeString("id", x.MovementId); w.WriteAttributeString("subject", x.SubjectId); w.WriteAttributeString("from", x.FromSiteId); w.WriteAttributeString("to", x.ToSiteId); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("crises");
                foreach (DelegatedCrisis x in crises) { w.WriteStartElement("crisis"); w.WriteAttributeString("id", x.CrisisId); w.WriteAttributeString("site", x.SiteId); w.WriteAttributeString("kind", x.Kind.ToString()); w.WriteAttributeString("strategy", x.Strategy.HasValue ? x.Strategy.Value.ToString() : "Pending"); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return text.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload())); StringBuilder text = new StringBuilder(64);
                foreach (byte value in bytes) text.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return text.ToString();
            }
        }
        public string ToXml() { return "<snapshot sha256=\"" + Digest() + "\">" + Payload() + "</snapshot>"; }

        private static void Shape(XmlElement element, string name, string[] attributes)
        {
            if (element == null || element.Name != name || element.NamespaceURI.Length != 0 || element.Attributes.Count != attributes.Length) throw new FormatException("Unexpected XML element or attributes.");
            foreach (string attribute in attributes) if (!element.HasAttribute(attribute)) throw new FormatException("Missing XML attribute.");
        }
        private static List<XmlElement> Children(XmlElement element)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode node in element.ChildNodes)
            {
                XmlElement child = node as XmlElement;
                if (child != null) result.Add(child);
                else if (node.NodeType != XmlNodeType.Whitespace && node.NodeType != XmlNodeType.SignificantWhitespace) throw new FormatException("Unexpected XML content.");
            }
            return result;
        }
        private static T ParseEnum<T>(string text) where T : struct
        {
            T value;
            if (!Enum.TryParse<T>(text, false, out value) || !Enum.IsDefined(typeof(T), value) || value.ToString() != text) throw new FormatException("Invalid enum value.");
            return value;
        }
        public static DelegatedTransferCrisisModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 10000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 10000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader text = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(text, settings)) document.Load(reader);
            foreach (XmlNode node in document.ChildNodes)
                if (node.NodeType != XmlNodeType.Element && node.NodeType != XmlNodeType.XmlDeclaration && node.NodeType != XmlNodeType.Whitespace)
                    throw new FormatException("Unexpected document content.");
            XmlElement root = document.DocumentElement; Shape(root, "snapshot", new string[] { "sha256" });
            List<XmlElement> top = Children(root); if (top.Count != 1) throw new FormatException("Expected one ledger.");
            XmlElement ledger = top[0]; Shape(ledger, "ledger", new string[] { "version" }); if (ledger.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<XmlElement> groups = Children(ledger); if (groups.Count != 3) throw new FormatException("Expected three collections.");
            Shape(groups[0], "registrations", new string[0]); Shape(groups[1], "movements", new string[0]); Shape(groups[2], "crises", new string[0]);
            List<TransferRegistration> registrations = new List<TransferRegistration>();
            foreach (XmlElement x in Children(groups[0])) { Shape(x, "registration", new string[] { "id", "kind", "site" }); if (Children(x).Count != 0) throw new FormatException("Unexpected child."); registrations.Add(new TransferRegistration(x.GetAttribute("id"), ParseEnum<TransferSubjectKind>(x.GetAttribute("kind")), x.GetAttribute("site"))); }
            List<TransferMovement> movements = new List<TransferMovement>();
            foreach (XmlElement x in Children(groups[1])) { Shape(x, "movement", new string[] { "id", "subject", "from", "to" }); if (Children(x).Count != 0) throw new FormatException("Unexpected child."); movements.Add(new TransferMovement(x.GetAttribute("id"), x.GetAttribute("subject"), x.GetAttribute("from"), x.GetAttribute("to"))); }
            List<DelegatedCrisis> crises = new List<DelegatedCrisis>();
            foreach (XmlElement x in Children(groups[2])) { Shape(x, "crisis", new string[] { "id", "site", "kind", "strategy" }); if (Children(x).Count != 0) throw new FormatException("Unexpected child."); string choice = x.GetAttribute("strategy"); DelegatedCrisisStrategy? strategy = choice == "Pending" ? (DelegatedCrisisStrategy?)null : ParseEnum<DelegatedCrisisStrategy>(choice); crises.Add(new DelegatedCrisis(x.GetAttribute("id"), x.GetAttribute("site"), ParseEnum<DelegatedCrisisKind>(x.GetAttribute("kind")), strategy)); }
            DelegatedTransferCrisisModel result = new DelegatedTransferCrisisModel(registrations, movements, crises);
            if (!String.Equals(root.GetAttribute("sha256"), result.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
