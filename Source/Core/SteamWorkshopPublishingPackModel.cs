using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public enum WorkshopLanguage { English, Japanese }

    public sealed class WorkshopDlcCompatibility
    {
        public string Name { get; private set; }
        public string PackageId { get; private set; }
        public bool Required { get { return false; } }
        public bool InGameVerified { get { return false; } }
        internal WorkshopDlcCompatibility(string name, string id) { Name = name; PackageId = id; }
    }

    // An immutable publishing proposal, not a claim about the installed About.xml files.
    public sealed class WorkshopReleaseSpec
    {
        public string ModuleName { get; private set; }
        public string PackageId { get; private set; }
        public string SupportedVersion { get { return "1.7"; } }
        public string TargetGameVersion { get { return "1.7.5033 rev1153"; } }
        public string ModVersion { get { return "0.4.17"; } }
        public bool AnomalyRequired { get { return false; } }
        public bool AnomalyExcluded { get { return true; } }
        public int PreviewWidth { get { return 640; } }
        public int PreviewHeight { get { return 360; } }
        public ReadOnlyCollection<string> RequiredDependencies { get; private set; }
        public ReadOnlyCollection<string> LoadAfter { get; private set; }
        public ReadOnlyCollection<WorkshopDlcCompatibility> OptionalDlcCompatibility { get; private set; }
        internal WorkshopReleaseSpec(string name, string id, bool requiresCore)
        {
            ModuleName = name; PackageId = id;
            List<string> dependencies = new List<string>();
            List<string> after = new List<string>();
            after.Add("ludeon.rimworld");
            string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
            List<WorkshopDlcCompatibility> matrix = new List<WorkshopDlcCompatibility>();
            foreach (string dlc in dlcs)
            {
                string dlcId = "ludeon.rimworld." + dlc.ToLowerInvariant();
                matrix.Add(new WorkshopDlcCompatibility(dlc, dlcId)); after.Add(dlcId);
            }
            if (requiresCore) { dependencies.Add("inheritance.core"); after.Add("inheritance.core"); }
            RequiredDependencies = dependencies.AsReadOnly(); LoadAfter = after.AsReadOnly();
            OptionalDlcCompatibility = matrix.AsReadOnly();
        }
    }

    public static class SteamWorkshopPublishingPackModel
    {
        public static ReadOnlyCollection<WorkshopReleaseSpec> CreateStandard()
        {
            return new List<WorkshopReleaseSpec> {
                new WorkshopReleaseSpec("Core", "inheritance.core", false),
                new WorkshopReleaseSpec("World", "inheritance.world", true),
                new WorkshopReleaseSpec("Colony", "inheritance.colony", true)
            }.AsReadOnly();
        }

        public static string RenderDescription(WorkshopReleaseSpec spec, WorkshopLanguage language)
        {
            RequireStandard(spec);
            if (!Enum.IsDefined(typeof(WorkshopLanguage), language)) throw new ArgumentOutOfRangeException("language");
            bool ja = language == WorkshopLanguage.Japanese;
            StringBuilder b = new StringBuilder();
            b.Append("[h1]").Append(ja ? "継承圏" : "Inheritance Sphere").Append(" — ").Append(spec.ModuleName).Append("[/h1]\n");
            b.Append("[b]").Append(ja ? "公開準備用メタデータ" : "Publishing metadata draft").Append("[/b]\n");
            b.Append(ja ? "対象: RimWorld 1.7.5033 rev1153 / MOD 0.4.17\n" : "Target: RimWorld 1.7.5033 rev1153 / mod 0.4.17\n");
            b.Append("[list]\n[*]").Append(ja ? "パッケージ: " : "Package: ").Append(spec.PackageId).Append('\n');
            if (spec.RequiredDependencies.Count != 0)
                b.Append("[*]").Append(ja ? "必須: inheritance.core。Core の後に配置してください。\n" : "Requires inheritance.core; load after Core.\n");
            else b.Append("[*]").Append(ja ? "World と Colony は Core の後に配置してください。\n" : "Load World and Colony after Core.\n");
            b.Append("[*]").Append(ja ? "Royalty、Ideology、Biotech、Odyssey は任意です。有効な DLC はこの MOD より前に配置してください。\n" : "Royalty, Ideology, Biotech and Odyssey are optional. Load enabled DLCs before this mod.\n");
            b.Append("[*]").Append(ja ? "Anomaly は対象外であり、必須ではありません。\n" : "Anomaly is excluded and is not required.\n");
            b.Append("[/list]\n");
            b.Append(ja ? "実機でのゲーム動作、DLC、セーブ互換性は未検証です。\n" : "In-game behavior, DLC and save compatibility have not been verified.\n");
            return b.ToString();
        }

        // This closed-world check does not attempt to fact-check arbitrary prose.
        public static bool ValidateDescription(WorkshopReleaseSpec spec, WorkshopLanguage language, string text)
        {
            return text != null && HasBalancedTags(text) && String.Equals(text, RenderDescription(spec, language), StringComparison.Ordinal);
        }

        public static bool HasBalancedTags(string text)
        {
            if (text == null) return false;
            Stack<string> tags = new Stack<string>();
            Stack<bool> items = new Stack<bool>();
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == ']') return false;
                if (text[i] != '[') continue;
                int end = text.IndexOf(']', i + 1);
                if (end < 0) return false;
                string tag = text.Substring(i + 1, end - i - 1);
                if (tag == "h1" || tag == "b" || tag == "list")
                { tags.Push(tag); if (tag == "list") items.Push(false); }
                else if (tag == "*")
                { if (tags.Count == 0 || tags.Peek() != "list") return false; items.Pop(); items.Push(true); }
                else if (tag == "/h1" || tag == "/b" || tag == "/list")
                {
                    string name = tag.Substring(1);
                    if (tags.Count == 0 || tags.Pop() != name) return false;
                    if (name == "list" && !items.Pop()) return false;
                }
                else return false;
                i = end;
            }
            return tags.Count == 0;
        }

        internal static void RequireStandard(WorkshopReleaseSpec spec)
        {
            if (spec == null) throw new ArgumentNullException("spec");
            foreach (WorkshopReleaseSpec item in CreateStandard())
                if (item.PackageId == spec.PackageId && item.ModuleName == spec.ModuleName) return;
            throw new ArgumentException("Unknown publishing spec.", "spec");
        }
    }

    // Read accepts only the exact canonical UTF-16 string representation emitted by Write.
    // The digest is SHA-256 over UTF-8 bytes of the canonical payload without the digest attribute.
    public static class WorkshopReleaseXmlCodec
    {
        public static string Write(WorkshopReleaseSpec spec)
        {
            SteamWorkshopPublishingPackModel.RequireStandard(spec);
            return Serialize(spec, Digest(Serialize(spec, null)));
        }
        public static string Sha256(WorkshopReleaseSpec spec)
        {
            SteamWorkshopPublishingPackModel.RequireStandard(spec);
            return Digest(Serialize(spec, null));
        }
        public static WorkshopReleaseSpec Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, new XmlReaderSettings {
                DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 100000 })) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "WorkshopRelease") throw new FormatException("Invalid workshop release root.");
            foreach (WorkshopReleaseSpec spec in SteamWorkshopPublishingPackModel.CreateStandard())
                if (spec.PackageId == root.GetAttribute("packageId"))
                {
                    if (!String.Equals(xml, Write(spec), StringComparison.Ordinal)) throw new FormatException("Noncanonical or altered workshop release.");
                    return spec;
                }
            throw new FormatException("Unknown package ID.");
        }
        private static string Serialize(WorkshopReleaseSpec spec, string digest)
        {
            StringBuilder output = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(output, new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize }))
            {
                w.WriteStartElement("WorkshopRelease");
                w.WriteAttributeString("schema", "1"); w.WriteAttributeString("packageId", spec.PackageId);
                if (digest != null) w.WriteAttributeString("sha256", digest);
                w.WriteElementString("Module", spec.ModuleName); w.WriteElementString("SupportedVersion", spec.SupportedVersion);
                w.WriteElementString("TargetGameVersion", spec.TargetGameVersion); w.WriteElementString("ModVersion", spec.ModVersion);
                w.WriteStartElement("ExcludedDlc"); w.WriteAttributeString("name", "Anomaly"); w.WriteAttributeString("required", "false"); w.WriteEndElement();
                w.WriteStartElement("Preview"); w.WriteAttributeString("width", "640"); w.WriteAttributeString("height", "360"); w.WriteEndElement();
                w.WriteStartElement("RequiredDependencies"); foreach (string id in spec.RequiredDependencies) w.WriteElementString("PackageId", id); w.WriteEndElement();
                w.WriteStartElement("LoadAfter"); foreach (string id in spec.LoadAfter) w.WriteElementString("PackageId", id); w.WriteEndElement();
                w.WriteStartElement("OptionalDlcCompatibility");
                foreach (WorkshopDlcCompatibility dlc in spec.OptionalDlcCompatibility)
                { w.WriteStartElement("Dlc"); w.WriteAttributeString("name", dlc.Name); w.WriteAttributeString("packageId", dlc.PackageId); w.WriteAttributeString("required", "false"); w.WriteAttributeString("inGameVerified", "false"); w.WriteEndElement(); }
                w.WriteEndElement();
                w.WriteElementString("DescriptionEn", SteamWorkshopPublishingPackModel.RenderDescription(spec, WorkshopLanguage.English));
                w.WriteElementString("DescriptionJa", SteamWorkshopPublishingPackModel.RenderDescription(spec, WorkshopLanguage.Japanese));
                w.WriteEndElement();
            }
            return output.ToString();
        }
        private static string Digest(string payload)
        {
            byte[] hash;
            using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder result = new StringBuilder(64);
            foreach (byte value in hash) result.Append(value.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
            return result.ToString();
        }
    }
}
