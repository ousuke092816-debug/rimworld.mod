using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // Standalone planning model; it does not inspect installed mods or change game state.
    public sealed class ModuleCombinationSnapshot
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private const string Core = "inheritance.core";
        private const string Biotech = "ludeon.rimworld.biotech";
        private const string Har = "erdelf.humanoidalienraces";
        private readonly ReadOnlyCollection<string> modules;
        private readonly ReadOnlyCollection<string> external;

        public ReadOnlyCollection<string> Modules { get { return modules; } }
        public ReadOnlyCollection<string> ExternalPackages { get { return external; } }

        public ModuleCombinationSnapshot(IEnumerable<string> modules, IEnumerable<string> externalPackages)
        {
            this.modules = Normalize(modules, true);
            external = Normalize(externalPackages, false);
            if (this.modules.Count == 0) throw new ArgumentException("At least one module is required.", "modules");
        }

        private static ReadOnlyCollection<string> Normalize(IEnumerable<string> input, bool isModule)
        {
            if (input == null) throw new ArgumentNullException(isModule ? "modules" : "externalPackages");
            SortedSet<string> values = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string value in input)
            {
                if (String.IsNullOrWhiteSpace(value)) throw new ArgumentException("An identifier is empty.");
                string id = value.Trim().ToLowerInvariant();
                if (!(isModule ? IsModule(id) : IsExternal(id))) throw new ArgumentException("Unknown identifier.");
                if (!values.Add(id)) throw new ArgumentException("Duplicate identifier.");
            }
            return new List<string>(values).AsReadOnly();
        }

        private static bool IsExternal(string id)
        {
            return id == Biotech || id == Har || id == "ludeon.rimworld.royalty" ||
                id == "ludeon.rimworld.ideology" || id == "ludeon.rimworld.odyssey";
        }

        private static bool IsModule(string id)
        {
            if (id == Core || id == "inheritance.exchange" || id == "inheritance.genes" ||
                id == "inheritance.world" || id == "inheritance.starts" || id == "inheritance.settlement" ||
                id == "inheritance.storyteller" || id == "inheritance.enemy" ||
                id == "inheritance.replacement" || id == "inheritance.colony") return true;
            foreach (string culture in Cultures)
            {
                if (id == "inheritance.species." + culture || id == "inheritance.architecture." + culture ||
                    id == "inheritance.arsenal." + culture) return true;
            }
            return false;
        }

        public ReadOnlyCollection<string> MissingDependencies()
        {
            HashSet<string> present = new HashSet<string>(modules, StringComparer.Ordinal);
            present.UnionWith(external);
            SortedSet<string> missing = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string module in modules)
            {
                if (module != Core) AddMissing(missing, present, module, Core);
                if (module.StartsWith("inheritance.species.", StringComparison.Ordinal))
                {
                    AddMissing(missing, present, module, Biotech);
                    AddMissing(missing, present, module, Har);
                }
                if (module == "inheritance.genes" || module == "inheritance.starts")
                    AddMissing(missing, present, module, Biotech);
                if (module == "inheritance.starts") AddMissing(missing, present, module, "inheritance.settlement");
                if (module == "inheritance.replacement") AddMissing(missing, present, module, "inheritance.enemy");
            }
            return new List<string>(missing).AsReadOnly();
        }

        private static void AddMissing(SortedSet<string> missing, HashSet<string> present, string module, string dependency)
        {
            if (!present.Contains(dependency)) missing.Add(module + " requires " + dependency);
        }

        public bool IsValid { get { return MissingDependencies().Count == 0; } }
        public bool CanProvideEnemyUnits
        {
            get { return IsValid && modules.Contains("inheritance.world") && modules.Contains("inheritance.enemy"); }
        }

        // Cultures are the exact set required by a route or collaboration.
        public bool CanUseSpecies(IEnumerable<string> cultures)
        {
            if (cultures == null) throw new ArgumentNullException("cultures");
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            foreach (string value in cultures)
            {
                if (String.IsNullOrWhiteSpace(value)) throw new ArgumentException("Empty culture.", "cultures");
                string name = value.Trim().ToLowerInvariant();
                if (Array.IndexOf(Cultures, name) < 0 || !names.Add(name))
                    throw new ArgumentException("Unknown or duplicate culture.", "cultures");
            }
            if (names.Count == 0) throw new ArgumentException("A culture is required.", "cultures");
            if (!IsValid) return false;
            foreach (string name in names) if (!modules.Contains("inheritance.species." + name)) return false;
            return true;
        }

        public bool CanUseStart(IEnumerable<string> cultures)
        {
            if (cultures == null) throw new ArgumentNullException("cultures");
            List<string> names = new List<string>(cultures);
            bool available = CanUseSpecies(names);
            HashSet<string> normalized = new HashSet<string>(StringComparer.Ordinal);
            foreach (string name in names) normalized.Add(name.Trim().ToLowerInvariant());
            bool definedRoute = normalized.Count == 1 || normalized.Count == 6 ||
                (normalized.Count == 4 && normalized.Contains("starmound") && normalized.Contains("irontree") &&
                 normalized.Contains("forge") && normalized.Contains("whitecrown"));
            if (!definedRoute) throw new ArgumentException("No such start route.", "cultures");
            return available && modules.Contains("inheritance.starts");
        }

        public string ToXml()
        {
            return WriteXml(Digest());
        }

        public string Digest()
        {
            byte[] data = new UTF8Encoding(false, true).GetBytes(WriteXml(null));
            using (SHA256 algorithm = SHA256.Create())
            {
                byte[] hash = algorithm.ComputeHash(data);
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        private string WriteXml(string digest)
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            settings.Indent = false;
            settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("moduleCombination");
                writer.WriteAttributeString("version", "1");
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                foreach (string id in modules) { writer.WriteStartElement("module"); writer.WriteAttributeString("id", id); writer.WriteEndElement(); }
                foreach (string id in external) { writer.WriteStartElement("external"); writer.WriteAttributeString("id", id); writer.WriteEndElement(); }
                writer.WriteEndElement();
            }
            return buffer.ToString();
        }

        public static ModuleCombinationSnapshot FromXml(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is required.", "xml");
            if (xml.Length > 16384) throw new ArgumentOutOfRangeException("xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 16384;
            List<string> modules = new List<string>();
            List<string> external = new List<string>();
            string suppliedDigest;
            using (StringReader source = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(source, settings))
            {
                reader.MoveToContent();
                if (reader.NodeType != XmlNodeType.Element || reader.Name != "moduleCombination" || reader.NamespaceURI.Length != 0 ||
                    reader.AttributeCount != 2 || reader.GetAttribute("version") != "1") throw new FormatException("Invalid root.");
                suppliedDigest = reader.GetAttribute("sha256");
                if (suppliedDigest == null || suppliedDigest.Length != 64) throw new FormatException("Invalid digest.");
                if (reader.IsEmptyElement) throw new FormatException("Empty root.");
                reader.ReadStartElement();
                while (reader.MoveToContent() == XmlNodeType.Element)
                {
                    string name = reader.Name;
                    if ((name != "module" && name != "external") || reader.NamespaceURI.Length != 0 ||
                        reader.AttributeCount != 1 || reader.GetAttribute("id") == null || !reader.IsEmptyElement)
                        throw new FormatException("Invalid item.");
                    string id = reader.GetAttribute("id");
                    if (name == "module") modules.Add(id); else external.Add(id);
                    reader.Read();
                }
                reader.ReadEndElement();
                if (reader.MoveToContent() != XmlNodeType.None) throw new FormatException("Trailing content.");
            }
            ModuleCombinationSnapshot snapshot = new ModuleCombinationSnapshot(modules, external);
            if (!String.Equals(snapshot.Digest(), suppliedDigest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            if (!String.Equals(snapshot.ToXml(), xml, StringComparison.Ordinal)) throw new FormatException("Non-canonical XML.");
            return snapshot;
        }
    }
}
