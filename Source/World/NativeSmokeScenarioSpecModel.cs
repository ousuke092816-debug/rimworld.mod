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
    [Flags]
    public enum NativeSmokeDlc { None = 0, Royalty = 1, Ideology = 2, Biotech = 4, Odyssey = 8 }

    public sealed class NativeSmokeScenario
    {
        public string Id { get; private set; }
        public NativeSmokeDlc Dlcs { get; private set; }
        public string Purpose { get; private set; }
        public ReadOnlyCollection<string> RequiredEvidence { get; private set; }
        internal NativeSmokeScenario(string id, NativeSmokeDlc dlcs, string purpose, params string[] evidence)
        {
            Id = id; Dlcs = dlcs; Purpose = purpose;
            RequiredEvidence = Array.AsReadOnly((string[])evidence.Clone());
        }
    }

    public sealed class NativeSmokeEvidence
    {
        public string ScenarioId { get; private set; }
        public string Role { get; private set; }
        public string Sha256 { get; private set; }
        public NativeSmokeEvidence(string scenarioId, string role, string sha256)
        {
            if (String.IsNullOrEmpty(scenarioId) || String.IsNullOrEmpty(role) || !NativeSmokeScenarioSpecModel.IsHash(sha256))
                throw new ArgumentException("Invalid evidence entry.");
            ScenarioId = scenarioId; Role = role; Sha256 = sha256;
        }
    }

    // A manifest is a claim about evidence, not proof of its origin or a formal review.
    public sealed class NativeSmokeScenarioSpecModel
    {
        private static readonly ReadOnlyCollection<NativeSmokeScenario> matrix = CreateMatrix();
        private readonly SortedDictionary<string, NativeSmokeEvidence> evidence = new SortedDictionary<string, NativeSmokeEvidence>(StringComparer.Ordinal);
        private readonly SortedSet<string> passed = new SortedSet<string>(StringComparer.Ordinal);
        public const string GameVersion = "1.7.5033 rev1153";
        public ReadOnlyCollection<NativeSmokeScenario> Scenarios { get { return matrix; } }
        public int PureOfflinePassed { get; private set; }
        public ReadOnlyCollection<NativeSmokeEvidence> Evidence { get { return new List<NativeSmokeEvidence>(evidence.Values).AsReadOnly(); } }
        public ReadOnlyCollection<string> ClaimedNativePasses { get { return new List<string>(passed).AsReadOnly(); } }
        public NativeSmokeScenarioSpecModel(int pureOfflinePassed)
        {
            if (pureOfflinePassed < 0) throw new ArgumentOutOfRangeException("pureOfflinePassed");
            PureOfflinePassed = pureOfflinePassed;
        }
        private static ReadOnlyCollection<NativeSmokeScenario> CreateMatrix()
        {
            NativeSmokeDlc all = NativeSmokeDlc.Royalty | NativeSmokeDlc.Ideology | NativeSmokeDlc.Biotech | NativeSmokeDlc.Odyssey;
            return new List<NativeSmokeScenario> {
                new NativeSmokeScenario("base", NativeSmokeDlc.None, "Base-only launch", "log", "configuration"),
                new NativeSmokeScenario("royalty", NativeSmokeDlc.Royalty, "Royalty-only launch", "log", "configuration"),
                new NativeSmokeScenario("ideology", NativeSmokeDlc.Ideology, "Ideology-only launch", "log", "configuration"),
                new NativeSmokeScenario("biotech", NativeSmokeDlc.Biotech, "Biotech-only launch", "log", "configuration"),
                new NativeSmokeScenario("odyssey", NativeSmokeDlc.Odyssey, "Odyssey-only launch", "log", "configuration"),
                new NativeSmokeScenario("all-four", all, "All four supported DLCs", "log", "configuration"),
                new NativeSmokeScenario("anomaly-rejection", NativeSmokeDlc.None, "Negative fixture: reject Anomaly", "log", "configuration"),
                new NativeSmokeScenario("ui-en-ja", all, "English and Japanese UI rendering", "log", "configuration", "screenshot-en", "screenshot-ja"),
                new NativeSmokeScenario("migration-core7-10", all, "Core7 to Core8 to Core9 to Core10", "log", "configuration", "core7", "core8", "core9", "core10"),
                new NativeSmokeScenario("p04-l1-warm", all, "P04 L1 warm round trip", "log", "configuration", "before-save", "after-save"),
                new NativeSmokeScenario("p04-l1-cold", all, "P04 L1 cold round trip", "log", "configuration", "before-save", "after-save"),
                new NativeSmokeScenario("p04-l8-warm", all, "P04 L8 warm round trip", "log", "configuration", "before-save", "after-save"),
                new NativeSmokeScenario("p04-l8-cold", all, "P04 L8 cold round trip", "log", "configuration", "before-save", "after-save"),
                new NativeSmokeScenario("p04-core8-warm", all, "P04 Core8 warm round trip", "log", "configuration", "before-save", "after-save"),
                new NativeSmokeScenario("p04-core8-cold", all, "P04 Core8 cold round trip", "log", "configuration", "before-save", "after-save")
            }.AsReadOnly();
        }
        private static NativeSmokeScenario Find(string id)
        {
            foreach (NativeSmokeScenario s in matrix) if (s.Id == id) return s;
            throw new ArgumentException("Unknown scenario: " + id);
        }
        internal static bool IsHash(string value)
        {
            if (value == null || value.Length != 64) return false;
            foreach (char c in value) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false;
            return true;
        }
        internal static string Key(string scenario, string role) { return scenario + "/" + role; }
        public void AddEvidence(NativeSmokeEvidence entry)
        {
            if (entry == null) throw new ArgumentNullException("entry");
            NativeSmokeScenario s = Find(entry.ScenarioId);
            if (!s.RequiredEvidence.Contains(entry.Role)) throw new ArgumentException("Unexpected evidence role.");
            evidence.Add(Key(entry.ScenarioId, entry.Role), entry);
        }
        public void ClaimNativePass(string scenarioId)
        {
            Find(scenarioId);
            if (!passed.Add(scenarioId)) throw new ArgumentException("Duplicate native pass.");
        }
        public static string ComputeSha256(byte[] bytes)
        {
            if (bytes == null) throw new ArgumentNullException("bytes");
            using (SHA256 hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }
        // Keys are scenarioId/role; callers supply the actual bundle bytes on every verification.
        public NativeSmokeVerification Verify(IDictionary<string, byte[]> bundle)
        {
            if (bundle == null) throw new ArgumentNullException("bundle");
            List<string> errors = new List<string>();
            foreach (KeyValuePair<string, NativeSmokeEvidence> e in evidence)
            {
                byte[] bytes;
                if (!bundle.TryGetValue(e.Key, out bytes) || bytes == null || bytes.Length == 0 || ComputeSha256(bytes) != e.Value.Sha256)
                    errors.Add("Missing or mismatched evidence: " + e.Key);
            }
            foreach (string key in bundle.Keys) if (!evidence.ContainsKey(key)) errors.Add("Unexpected bundle entry: " + key);
            int verified = 0;
            foreach (NativeSmokeScenario s in matrix)
            {
                bool valid = passed.Contains(s.Id);
                if (!valid) errors.Add("Native pass not claimed: " + s.Id);
                foreach (string role in s.RequiredEvidence)
                {
                    string key = Key(s.Id, role); NativeSmokeEvidence entry; byte[] bytes;
                    if (!evidence.TryGetValue(key, out entry) || !bundle.TryGetValue(key, out bytes) || bytes == null || bytes.Length == 0 || ComputeSha256(bytes) != entry.Sha256)
                    { valid = false; errors.Add("Required evidence unavailable: " + key); }
                }
                if (valid) verified++;
            }
            return new NativeSmokeVerification(verified, matrix.Count, errors);
        }
    }

    public sealed class NativeSmokeVerification
    {
        public int VerifiedScenarios { get; private set; }
        public int TotalScenarios { get; private set; }
        public ReadOnlyCollection<string> Errors { get; private set; }
        public bool NativeInGamePassed { get { return Errors.Count == 0 && VerifiedScenarios == TotalScenarios; } }
        // Native evidence coverage only; not overall product completion.
        public int NativeEvidenceCoveragePercent { get { return VerifiedScenarios * 100 / TotalScenarios; } }
        internal NativeSmokeVerification(int verified, int total, List<string> errors)
        { VerifiedScenarios = verified; TotalScenarios = total; Errors = errors.AsReadOnly(); }
    }

    public static class NativeSmokeSpecXmlCodec
    {
        private static string Body(NativeSmokeScenarioSpecModel model)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("NativeSmokeSpec"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("game", NativeSmokeScenarioSpecModel.GameVersion);
                w.WriteAttributeString("offlinePassed", model.PureOfflinePassed.ToString(CultureInfo.InvariantCulture));
                foreach (string id in model.ClaimedNativePasses) { w.WriteStartElement("Pass"); w.WriteAttributeString("scenario", id); w.WriteEndElement(); }
                foreach (NativeSmokeEvidence e in model.Evidence)
                { w.WriteStartElement("Evidence"); w.WriteAttributeString("scenario", e.ScenarioId); w.WriteAttributeString("role", e.Role); w.WriteAttributeString("sha256", e.Sha256); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string StateDigest(NativeSmokeScenarioSpecModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            return NativeSmokeScenarioSpecModel.ComputeSha256(Encoding.UTF8.GetBytes(Body(model)));
        }
        public static string Serialize(NativeSmokeScenarioSpecModel model)
        {
            string body = Body(model);
            return "<NativeSmokeEnvelope digest=\"" + StateDigest(model) + "\">" + body + "</NativeSmokeEnvelope>";
        }
        public static NativeSmokeScenarioSpecModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 1048576;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement envelope = doc.DocumentElement;
            if (doc.ChildNodes.Count != 1 || envelope == null || envelope.Name != "NativeSmokeEnvelope" || envelope.Attributes.Count != 1 || !envelope.HasAttribute("digest") || envelope.ChildNodes.Count != 1) throw new FormatException("Invalid envelope.");
            XmlElement root = envelope.FirstChild as XmlElement;
            if (root == null || root.Name != "NativeSmokeSpec" || root.Attributes.Count != 3 || root.GetAttribute("version") != "1" || root.GetAttribute("game") != NativeSmokeScenarioSpecModel.GameVersion || !root.HasAttribute("offlinePassed")) throw new FormatException("Invalid specification.");
            int offline;
            if (!Int32.TryParse(root.GetAttribute("offlinePassed"), NumberStyles.None, CultureInfo.InvariantCulture, out offline) || offline < 0) throw new FormatException("Invalid offline count.");
            NativeSmokeScenarioSpecModel model = new NativeSmokeScenarioSpecModel(offline);
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.HasChildNodes) throw new FormatException("Invalid entry.");
                if (e.Name == "Pass" && e.Attributes.Count == 1 && e.HasAttribute("scenario")) model.ClaimNativePass(e.GetAttribute("scenario"));
                else if (e.Name == "Evidence" && e.Attributes.Count == 3 && e.HasAttribute("scenario") && e.HasAttribute("role") && e.HasAttribute("sha256")) model.AddEvidence(new NativeSmokeEvidence(e.GetAttribute("scenario"), e.GetAttribute("role"), e.GetAttribute("sha256")));
                else throw new FormatException("Unknown entry.");
            }
            if (!NativeSmokeScenarioSpecModel.IsHash(envelope.GetAttribute("digest")) || envelope.GetAttribute("digest") != StateDigest(model) || root.OuterXml != Body(model)) throw new FormatException("Digest or canonical state mismatch.");
            return model;
        }
    }
}
