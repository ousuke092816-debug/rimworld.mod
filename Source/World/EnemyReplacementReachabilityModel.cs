using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    // An offline, caller-supplied capability graph. It does not inspect game definitions.
    public enum EnemyReplacementPath
    {
        CrashedShip = 0, Hive = 1, AncientThreat = 2, Cluster = 3,
        Mechanitor = 4, Ideology = 5, Odyssey = 6, GravTechnology = 7, MaterialSubstitution = 8
    }

    internal static class EnemyReachabilityValidation
    {
        internal static string Token(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128 || value.Trim() != value)
                throw new ArgumentException("Invalid token length or whitespace.", name);
            if (value.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Unsupported content.", name);
            foreach (char c in value)
                if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') &&
                    !(c >= '0' && c <= '9') && c != '_' && c != '-' && c != '.')
                    throw new ArgumentException("Invalid token character.", name);
            return value;
        }

        internal static string Dlc(string value, string name, bool allowCore)
        {
            Token(value, name);
            if ((allowCore && value == "Core") || value == "Royalty" || value == "Ideology" ||
                value == "Biotech" || value == "Odyssey") return value;
            throw new ArgumentException("Unsupported content pack.", name);
        }

        internal static ReadOnlyCollection<string> Tokens(IEnumerable<string> values, string name, bool requireOne)
        {
            if (values == null) throw new ArgumentNullException(name);
            List<string> result = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string item in values)
            {
                string token = Token(item, name);
                if (!seen.Add(token)) throw new ArgumentException("Duplicate token.", name);
                result.Add(token);
                if (result.Count > 4096) throw new ArgumentOutOfRangeException(name);
            }
            if (requireOne && result.Count == 0) throw new ArgumentException("At least one token is required.", name);
            result.Sort(StringComparer.Ordinal);
            return result.AsReadOnly();
        }

        internal static string PathDlc(EnemyReplacementPath path)
        {
            switch (path)
            {
                case EnemyReplacementPath.Cluster: return "Royalty";
                case EnemyReplacementPath.Mechanitor: return "Biotech";
                case EnemyReplacementPath.Ideology: return "Ideology";
                case EnemyReplacementPath.Odyssey:
                case EnemyReplacementPath.GravTechnology: return "Odyssey";
                case EnemyReplacementPath.CrashedShip:
                case EnemyReplacementPath.Hive:
                case EnemyReplacementPath.AncientThreat:
                case EnemyReplacementPath.MaterialSubstitution: return "Core";
                default: throw new ArgumentOutOfRangeException("path");
            }
        }
    }

    public sealed class EnemyReplacementRoute
    {
        public EnemyReplacementPath Path { get; private set; }
        public string Replacement { get; private set; }
        public ReadOnlyCollection<string> RequiredCapabilities { get; private set; }
        public string RequiredDlc { get { return EnemyReachabilityValidation.PathDlc(Path); } }

        public EnemyReplacementRoute(EnemyReplacementPath path, string replacement, IEnumerable<string> requiredCapabilities)
        {
            EnemyReachabilityValidation.PathDlc(path);
            Path = path;
            Replacement = EnemyReachabilityValidation.Token(replacement, "replacement");
            RequiredCapabilities = EnemyReachabilityValidation.Tokens(requiredCapabilities, "requiredCapabilities", true);
        }
    }

    public sealed class EnemyCapabilityStep
    {
        public string Id { get; private set; }
        public string RequiredDlc { get; private set; }
        public string Output { get; private set; }
        public ReadOnlyCollection<string> Prerequisites { get; private set; }

        // Multiple steps may produce the same output, representing alternative ways to obtain it.
        public EnemyCapabilityStep(string id, string requiredDlc, string output, IEnumerable<string> prerequisites)
        {
            Id = EnemyReachabilityValidation.Token(id, "id");
            RequiredDlc = EnemyReachabilityValidation.Dlc(requiredDlc, "requiredDlc", true);
            Output = EnemyReachabilityValidation.Token(output, "output");
            Prerequisites = EnemyReachabilityValidation.Tokens(prerequisites, "prerequisites", true);
        }
    }

    public sealed class EnemyReachabilitySnapshot
    {
        public ReadOnlyCollection<string> ActiveDlcs { get; private set; }
        public ReadOnlyCollection<string> StartingCapabilities { get; private set; }
        public ReadOnlyCollection<EnemyReplacementRoute> Routes { get; private set; }
        public ReadOnlyCollection<EnemyCapabilityStep> Steps { get; private set; }

        public EnemyReachabilitySnapshot(IEnumerable<string> activeDlcs, IEnumerable<string> startingCapabilities,
            IEnumerable<EnemyReplacementRoute> routes, IEnumerable<EnemyCapabilityStep> steps)
        {
            ActiveDlcs = EnemyReachabilityValidation.Tokens(activeDlcs, "activeDlcs", false);
            foreach (string dlc in ActiveDlcs) EnemyReachabilityValidation.Dlc(dlc, "activeDlcs", false);
            StartingCapabilities = EnemyReachabilityValidation.Tokens(startingCapabilities, "startingCapabilities", false);
            if (routes == null) throw new ArgumentNullException("routes");
            if (steps == null) throw new ArgumentNullException("steps");
            List<EnemyReplacementRoute> routeList = new List<EnemyReplacementRoute>();
            HashSet<EnemyReplacementPath> pathSet = new HashSet<EnemyReplacementPath>();
            foreach (EnemyReplacementRoute route in routes)
            {
                if (route == null || !pathSet.Add(route.Path)) throw new ArgumentException("Null or duplicate route.", "routes");
                routeList.Add(route);
            }
            if (routeList.Count != 9) throw new ArgumentException("All nine routes are required.", "routes");
            routeList.Sort(delegate(EnemyReplacementRoute a, EnemyReplacementRoute b) { return a.Path.CompareTo(b.Path); });
            Routes = routeList.AsReadOnly();
            List<EnemyCapabilityStep> stepList = new List<EnemyCapabilityStep>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (EnemyCapabilityStep step in steps)
            {
                if (step == null || !ids.Add(step.Id)) throw new ArgumentException("Null or duplicate step.", "steps");
                stepList.Add(step);
                if (stepList.Count > 4096) throw new ArgumentOutOfRangeException("steps");
            }
            stepList.Sort(delegate(EnemyCapabilityStep a, EnemyCapabilityStep b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            Steps = stepList.AsReadOnly();
        }

        public EnemyReachabilityResult Evaluate()
        {
            HashSet<string> active = new HashSet<string>(ActiveDlcs, StringComparer.Ordinal);
            HashSet<string> reachable = new HashSet<string>(StartingCapabilities, StringComparer.Ordinal);
            bool changed;
            do
            {
                changed = false;
                foreach (EnemyCapabilityStep step in Steps)
                {
                    if (step.RequiredDlc != "Core" && !active.Contains(step.RequiredDlc)) continue;
                    bool ready = true;
                    foreach (string prerequisite in step.Prerequisites)
                        if (!reachable.Contains(prerequisite)) { ready = false; break; }
                    if (ready && reachable.Add(step.Output)) changed = true;
                }
            } while (changed);
            List<string> missing = new List<string>();
            List<EnemyReplacementPath> inactive = new List<EnemyReplacementPath>();
            foreach (EnemyReplacementRoute route in Routes)
            {
                if (route.RequiredDlc != "Core" && !active.Contains(route.RequiredDlc)) { inactive.Add(route.Path); continue; }
                foreach (string capability in route.RequiredCapabilities)
                    if (!reachable.Contains(capability)) missing.Add(route.Path.ToString() + ":" + capability);
            }
            List<string> sorted = new List<string>(reachable);
            sorted.Sort(StringComparer.Ordinal);
            return new EnemyReachabilityResult(sorted, missing, inactive);
        }
    }

    public sealed class EnemyReachabilityResult
    {
        public ReadOnlyCollection<string> Reachable { get; private set; }
        public ReadOnlyCollection<string> Missing { get; private set; }
        public ReadOnlyCollection<EnemyReplacementPath> InactivePaths { get; private set; }
        public bool AllActiveRequirementsReachable { get { return Missing.Count == 0; } }
        internal EnemyReachabilityResult(List<string> reachable, List<string> missing, List<EnemyReplacementPath> inactive)
        { Reachable = reachable.AsReadOnly(); Missing = missing.AsReadOnly(); InactivePaths = inactive.AsReadOnly(); }
    }

    public static class EnemyReachabilityXml
    {
        private static void WriteTokens(XmlWriter writer, string name, IEnumerable<string> values)
        {
            writer.WriteStartElement(name);
            foreach (string value in values) { writer.WriteStartElement("item"); writer.WriteAttributeString("id", value); writer.WriteEndElement(); }
            writer.WriteEndElement();
        }

        private static string Render(EnemyReachabilitySnapshot snapshot, string digest)
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("enemyReachability"); writer.WriteAttributeString("version", "1");
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                WriteTokens(writer, "dlcs", snapshot.ActiveDlcs);
                WriteTokens(writer, "starting", snapshot.StartingCapabilities);
                writer.WriteStartElement("routes");
                foreach (EnemyReplacementRoute route in snapshot.Routes)
                {
                    writer.WriteStartElement("route"); writer.WriteAttributeString("path", route.Path.ToString());
                    writer.WriteAttributeString("replacement", route.Replacement);
                    WriteTokens(writer, "requires", route.RequiredCapabilities); writer.WriteEndElement();
                }
                writer.WriteEndElement(); writer.WriteStartElement("steps");
                foreach (EnemyCapabilityStep step in snapshot.Steps)
                {
                    writer.WriteStartElement("step"); writer.WriteAttributeString("id", step.Id);
                    writer.WriteAttributeString("dlc", step.RequiredDlc); writer.WriteAttributeString("output", step.Output);
                    WriteTokens(writer, "requires", step.Prerequisites); writer.WriteEndElement();
                }
                writer.WriteEndElement(); writer.WriteEndElement();
            }
            return buffer.ToString();
        }

        public static string Digest(EnemyReachabilitySnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Render(snapshot, null)))).Replace("-", "").ToLowerInvariant();
        }

        public static string Serialize(EnemyReachabilitySnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            return Render(snapshot, Digest(snapshot));
        }

        private static XmlElement Element(XmlNode node, string name)
        {
            XmlElement element = node as XmlElement;
            if (element == null || element.Name != name || element.NamespaceURI.Length != 0)
                throw new FormatException("Unexpected XML element.");
            return element;
        }

        private static string Attribute(XmlElement element, string name)
        {
            if (!element.HasAttribute(name)) throw new FormatException("Missing XML attribute.");
            return element.GetAttribute(name);
        }

        private static List<string> ReadTokens(XmlNode node, string name)
        {
            XmlElement parent = Element(node, name);
            List<string> values = new List<string>();
            foreach (XmlNode child in parent.ChildNodes) values.Add(Attribute(Element(child, "item"), "id"));
            return values;
        }

        public static EnemyReachabilitySnapshot Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 4000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader text = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(text, settings)) document.Load(reader);
            XmlElement root = Element(document.DocumentElement, "enemyReachability");
            if (Attribute(root, "version") != "1" || root.ChildNodes.Count != 4) throw new FormatException("Invalid document structure.");
            string digest = Attribute(root, "sha256");
            List<string> dlcs = ReadTokens(root.ChildNodes[0], "dlcs");
            List<string> starting = ReadTokens(root.ChildNodes[1], "starting");
            List<EnemyReplacementRoute> routes = new List<EnemyReplacementRoute>();
            foreach (XmlNode node in Element(root.ChildNodes[2], "routes").ChildNodes)
            {
                XmlElement item = Element(node, "route");
                EnemyReplacementPath path;
                if (!Enum.TryParse<EnemyReplacementPath>(Attribute(item, "path"), false, out path) || item.ChildNodes.Count != 1)
                    throw new FormatException("Invalid route.");
                routes.Add(new EnemyReplacementRoute(path, Attribute(item, "replacement"), ReadTokens(item.ChildNodes[0], "requires")));
            }
            List<EnemyCapabilityStep> steps = new List<EnemyCapabilityStep>();
            foreach (XmlNode node in Element(root.ChildNodes[3], "steps").ChildNodes)
            {
                XmlElement item = Element(node, "step");
                if (item.ChildNodes.Count != 1) throw new FormatException("Invalid step.");
                steps.Add(new EnemyCapabilityStep(Attribute(item, "id"), Attribute(item, "dlc"), Attribute(item, "output"), ReadTokens(item.ChildNodes[0], "requires")));
            }
            EnemyReachabilitySnapshot snapshot = new EnemyReachabilitySnapshot(dlcs, starting, routes, steps);
            if (!String.Equals(digest, Digest(snapshot), StringComparison.Ordinal) || !String.Equals(xml, Serialize(snapshot), StringComparison.Ordinal))
                throw new FormatException("Digest mismatch or noncanonical XML.");
            return snapshot;
        }
    }
}
