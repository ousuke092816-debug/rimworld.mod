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
    public enum EvidenceBetrayalMethod { ReinforcementWithdrawal, SecretPact, ExportDiversion, PassageAbuse, BorderDefection }
    public enum EvidenceSign { SuspiciousTrade, MissingEnvoy, GarrisonMovement }
    public enum EvidenceInvestigation { None, Envoy, SpecialistNetwork }
    public enum EvidenceCaseStage { Suspected, Requested, Confirmed, Misinformation, Corrected, Resolved }
    public enum EvidenceResolution { None, Protest, Sanctions, QuietTolerance }

    // Immutable offline record: the caller supplies investigation findings; suspicion alone changes no relations.
    public sealed class IntrigueEvidenceCase
    {
        private static readonly string[] Nations = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private readonly ReadOnlyCollection<string> observers;
        public string Id { get; private set; }
        public string Accuser { get; private set; }
        public string Target { get; private set; }
        public EvidenceBetrayalMethod Method { get; private set; }
        public EvidenceSign Sign { get; private set; }
        public EvidenceCaseStage Stage { get; private set; }
        public EvidenceInvestigation Investigation { get; private set; }
        public EvidenceResolution Resolution { get; private set; }
        public int CreatedDay { get; private set; }
        public int RequestedDay { get; private set; }
        public int FindingsDay { get; private set; }
        public int ClosedDay { get; private set; }
        public ReadOnlyCollection<string> Observers { get { return observers; } }

        public IntrigueEvidenceCase(string id, string accuser, string target, EvidenceBetrayalMethod method,
            EvidenceSign sign, IEnumerable<string> observers, int createdDay)
            : this(id, accuser, target, method, sign, observers, createdDay, -1, -1, -1,
                EvidenceCaseStage.Suspected, EvidenceInvestigation.None, EvidenceResolution.None) { }

        internal IntrigueEvidenceCase(string id, string accuser, string target, EvidenceBetrayalMethod method,
            EvidenceSign sign, IEnumerable<string> observers, int createdDay, int requestedDay, int findingsDay,
            int closedDay, EvidenceCaseStage stage, EvidenceInvestigation investigation, EvidenceResolution resolution)
        {
            ValidateText(id, "id");
            ValidateNation(accuser, "accuser");
            ValidateNation(target, "target");
            if (accuser == target) throw new ArgumentException("The two parties must differ.");
            if (!Enum.IsDefined(typeof(EvidenceBetrayalMethod), method)) throw new ArgumentOutOfRangeException("method");
            if (!Enum.IsDefined(typeof(EvidenceSign), sign)) throw new ArgumentOutOfRangeException("sign");
            if (!Enum.IsDefined(typeof(EvidenceCaseStage), stage)) throw new ArgumentOutOfRangeException("stage");
            if (!Enum.IsDefined(typeof(EvidenceInvestigation), investigation)) throw new ArgumentOutOfRangeException("investigation");
            if (!Enum.IsDefined(typeof(EvidenceResolution), resolution)) throw new ArgumentOutOfRangeException("resolution");
            if (createdDay < 0) throw new ArgumentOutOfRangeException("createdDay");
            if (observers == null) throw new ArgumentNullException("observers");
            List<string> copy = new List<string>();
            HashSet<string> unique = new HashSet<string>(StringComparer.Ordinal);
            foreach (string nation in observers)
            {
                ValidateNation(nation, "observers");
                if (nation == accuser || nation == target || !unique.Add(nation))
                    throw new ArgumentException("Observers must be distinct third parties.", "observers");
                copy.Add(nation);
            }
            copy.Sort(StringComparer.Ordinal);
            bool requested = stage != EvidenceCaseStage.Suspected;
            bool findings = stage != EvidenceCaseStage.Suspected && stage != EvidenceCaseStage.Requested;
            bool closed = stage == EvidenceCaseStage.Corrected || stage == EvidenceCaseStage.Resolved;
            if ((!requested && (requestedDay != -1 || investigation != EvidenceInvestigation.None)) ||
                (requested && (requestedDay < createdDay || investigation == EvidenceInvestigation.None)) ||
                (!findings && findingsDay != -1) || (findings && findingsDay < requestedDay) ||
                (!closed && closedDay != -1) || (closed && closedDay < findingsDay) ||
                (stage == EvidenceCaseStage.Resolved && resolution == EvidenceResolution.None) ||
                (stage != EvidenceCaseStage.Resolved && resolution != EvidenceResolution.None))
                throw new ArgumentException("Inconsistent stage, dates, investigation, or resolution.");
            Id = id; Accuser = accuser; Target = target; Method = method; Sign = sign;
            Stage = stage; Investigation = investigation; Resolution = resolution;
            CreatedDay = createdDay; RequestedDay = requestedDay; FindingsDay = findingsDay; ClosedDay = closedDay;
            this.observers = copy.AsReadOnly();
        }

        internal static void ValidateText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128 || value != value.Trim()) throw new ArgumentException("Invalid text.", name);
            // Construct the excluded token without embedding a content reference in this model.
            if (value.IndexOf(string.Concat("Ano", "maly"), StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Unsupported content.", name);
            try { XmlConvert.VerifyXmlChars(value); }
            catch (XmlException ex) { throw new ArgumentException("Invalid XML characters.", name, ex); }
        }

        private static void ValidateNation(string value, string name)
        {
            ValidateText(value, name);
            if (Array.IndexOf(Nations, value) < 0) throw new ArgumentException("Unknown nation.", name);
        }

        private IntrigueEvidenceCase Change(EvidenceCaseStage stage, EvidenceInvestigation investigation,
            EvidenceResolution resolution, int requested, int findings, int closed)
        {
            return new IntrigueEvidenceCase(Id, Accuser, Target, Method, Sign, observers, CreatedDay,
                requested, findings, closed, stage, investigation, resolution);
        }

        public IntrigueEvidenceCase RequestInvestigation(EvidenceInvestigation method, int day, int availableSilver)
        {
            if (Stage != EvidenceCaseStage.Suspected) throw new InvalidOperationException("A request is only allowed for a suspicion.");
            if (method != EvidenceInvestigation.Envoy && method != EvidenceInvestigation.SpecialistNetwork)
                throw new ArgumentOutOfRangeException("method");
            if (day < CreatedDay) throw new ArgumentOutOfRangeException("day");
            if (availableSilver < 0) throw new ArgumentOutOfRangeException("availableSilver");
            if (method == EvidenceInvestigation.SpecialistNetwork && availableSilver < 80)
                throw new InvalidOperationException("Insufficient silver.");
            return Change(EvidenceCaseStage.Requested, method, EvidenceResolution.None, day, -1, -1);
        }

        public IntrigueEvidenceCase RecordFindings(bool confirmedBetrayal, int day)
        {
            if (Stage != EvidenceCaseStage.Requested) throw new InvalidOperationException("An investigation must be requested first.");
            if (day < RequestedDay) throw new ArgumentOutOfRangeException("day");
            return Change(confirmedBetrayal ? EvidenceCaseStage.Confirmed : EvidenceCaseStage.Misinformation,
                Investigation, EvidenceResolution.None, RequestedDay, day, -1);
        }

        public IntrigueEvidenceCase CorrectMisinformation(int day)
        {
            if (Stage != EvidenceCaseStage.Misinformation) throw new InvalidOperationException("Only misinformation can be corrected.");
            if (day < FindingsDay) throw new ArgumentOutOfRangeException("day");
            return Change(EvidenceCaseStage.Corrected, Investigation, EvidenceResolution.None, RequestedDay, FindingsDay, day);
        }

        public IntrigueEvidenceCase Resolve(EvidenceResolution resolution, int day)
        {
            if (Stage != EvidenceCaseStage.Confirmed) throw new InvalidOperationException("Only a confirmed case can be resolved.");
            if (resolution != EvidenceResolution.Protest && resolution != EvidenceResolution.Sanctions && resolution != EvidenceResolution.QuietTolerance)
                throw new ArgumentOutOfRangeException("resolution");
            if (day < FindingsDay) throw new ArgumentOutOfRangeException("day");
            return Change(EvidenceCaseStage.Resolved, Investigation, resolution, RequestedDay, FindingsDay, day);
        }

        public int SilverCost { get { return Investigation == EvidenceInvestigation.SpecialistNetwork ? 80 : 0; } }
        public int TargetGoodwillDelta
        {
            get
            {
                int result = Investigation == EvidenceInvestigation.Envoy ? -2 : 0;
                if (Stage == EvidenceCaseStage.Corrected) result += 8;
                if (Resolution == EvidenceResolution.Protest) result -= 8;
                if (Resolution == EvidenceResolution.Sanctions) result -= 18;
                if (Resolution == EvidenceResolution.QuietTolerance) result += 4;
                return result;
            }
        }
        public bool ThirdPartiesAlerted { get { return Stage == EvidenceCaseStage.Confirmed || Stage == EvidenceCaseStage.Resolved; } }
        public int ThirdPartyGoodwillDelta
        {
            get { return Resolution == EvidenceResolution.Protest ? 3 : Resolution == EvidenceResolution.Sanctions ? 6 : 0; }
        }
        public int CompensationSteel { get { return Resolution == EvidenceResolution.Protest ? 45 : 0; } }
        public int CompensationSilver { get { return Resolution == EvidenceResolution.Sanctions ? 180 : Resolution == EvidenceResolution.QuietTolerance ? 240 : 0; } }
    }

    // A snapshot is sorted by ordinal ID; XML is canonical for this model, and its hash detects accidental changes.
    public sealed class IntrigueEvidenceSnapshot
    {
        private readonly ReadOnlyCollection<IntrigueEvidenceCase> cases;
        public ReadOnlyCollection<IntrigueEvidenceCase> Cases { get { return cases; } }

        public IntrigueEvidenceSnapshot(IEnumerable<IntrigueEvidenceCase> cases)
        {
            if (cases == null) throw new ArgumentNullException("cases");
            List<IntrigueEvidenceCase> copy = new List<IntrigueEvidenceCase>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (IntrigueEvidenceCase item in cases)
            {
                if (item == null) throw new ArgumentException("Null case.", "cases");
                if (!ids.Add(item.Id)) throw new ArgumentException("Duplicate case ID.", "cases");
                copy.Add(item);
            }
            copy.Sort(delegate(IntrigueEvidenceCase a, IntrigueEvidenceCase b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            this.cases = copy.AsReadOnly();
        }

        private static XmlWriterSettings WriterSettings()
        {
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.Entitize;
            return settings;
        }
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static void Attribute(XmlWriter writer, string name, string value) { writer.WriteAttributeString(name, value); }
        private void WriteCases(XmlWriter writer)
        {
            foreach (IntrigueEvidenceCase c in cases)
            {
                writer.WriteStartElement("case");
                Attribute(writer, "id", c.Id); Attribute(writer, "accuser", c.Accuser); Attribute(writer, "target", c.Target);
                Attribute(writer, "method", Number((int)c.Method)); Attribute(writer, "sign", Number((int)c.Sign));
                Attribute(writer, "stage", Number((int)c.Stage)); Attribute(writer, "investigation", Number((int)c.Investigation));
                Attribute(writer, "resolution", Number((int)c.Resolution)); Attribute(writer, "created", Number(c.CreatedDay));
                Attribute(writer, "requested", Number(c.RequestedDay)); Attribute(writer, "findings", Number(c.FindingsDay));
                Attribute(writer, "closed", Number(c.ClosedDay));
                foreach (string observer in c.Observers) { writer.WriteStartElement("observer"); Attribute(writer, "nation", observer); writer.WriteEndElement(); }
                writer.WriteEndElement();
            }
        }
        private string Payload()
        {
            StringBuilder text = new StringBuilder();
            using (XmlWriter writer = XmlWriter.Create(text, WriterSettings()))
            { writer.WriteStartElement("cases"); WriteCases(writer); writer.WriteEndElement(); }
            return text.ToString();
        }
        public string Digest
        {
            get
            {
                byte[] bytes = Encoding.UTF8.GetBytes(Payload());
                using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
            }
        }
        public string ToXml()
        {
            StringBuilder text = new StringBuilder();
            using (XmlWriter writer = XmlWriter.Create(text, WriterSettings()))
            { writer.WriteStartElement("intrigueEvidence"); Attribute(writer, "version", "1"); Attribute(writer, "sha256", Digest); WriteCases(writer); writer.WriteEndElement(); }
            return text.ToString();
        }
        private static string Required(XmlElement element, string name)
        {
            if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
            return element.GetAttribute(name);
        }
        private static int Integer(XmlElement element, string name)
        {
            int value;
            if (!int.TryParse(Required(element, name), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value))
                throw new FormatException("Invalid integer: " + name);
            return value;
        }
        public static IntrigueEvidenceSnapshot FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 4000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 4000000;
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            using (StringReader text = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(text, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "intrigueEvidence" || Required(root, "version") != "1") throw new FormatException("Invalid root or version.");
            string digest = Required(root, "sha256");
            List<IntrigueEvidenceCase> cases = new List<IntrigueEvidenceCase>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "case") throw new FormatException("Unexpected case node.");
                List<string> observers = new List<string>();
                foreach (XmlNode child in element.ChildNodes)
                {
                    XmlElement observer = child as XmlElement;
                    if (observer == null || observer.Name != "observer" || observer.HasChildNodes) throw new FormatException("Unexpected observer node.");
                    observers.Add(Required(observer, "nation"));
                }
                cases.Add(new IntrigueEvidenceCase(Required(element, "id"), Required(element, "accuser"), Required(element, "target"),
                    (EvidenceBetrayalMethod)Integer(element, "method"), (EvidenceSign)Integer(element, "sign"), observers,
                    Integer(element, "created"), Integer(element, "requested"), Integer(element, "findings"), Integer(element, "closed"),
                    (EvidenceCaseStage)Integer(element, "stage"), (EvidenceInvestigation)Integer(element, "investigation"),
                    (EvidenceResolution)Integer(element, "resolution")));
            }
            IntrigueEvidenceSnapshot snapshot = new IntrigueEvidenceSnapshot(cases);
            if (!String.Equals(digest, snapshot.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            if (!String.Equals(xml, snapshot.ToXml(), StringComparison.Ordinal)) throw new FormatException("XML is not canonical.");
            return snapshot;
        }
    }
}
