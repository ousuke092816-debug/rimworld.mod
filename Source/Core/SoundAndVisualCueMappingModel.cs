using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public enum CueEvent { WeaponFire = 0, ConstructionComplete = 1, TreatySigned = 2, SiegeAlert = 3, SeasonalFestival = 4 }
    public enum CueAssetKind { Sound = 0, Icon = 1 }
    public enum CuePack { Core = 0, Royalty = 1, Ideology = 2, Biotech = 3, Odyssey = 4 }

    // Asset availability and provenance are assertions supplied by the caller, not a game probe.
    public sealed class CueAsset
    {
        public CueAssetKind Kind { get; private set; }
        public string Id { get; private set; }
        public CuePack Pack { get; private set; }
        public bool Available { get; private set; }
        public CueAsset(CueAssetKind kind, string id, CuePack pack, bool available)
        {
            CueValidation.EnumValue(typeof(CueAssetKind), kind);
            CueValidation.EnumValue(typeof(CuePack), pack);
            CueValidation.Id(id);
            Kind = kind; Id = id; Pack = pack; Available = available;
        }
    }

    public sealed class CueMapping
    {
        public CueEvent Event { get; private set; }
        public string Sound { get; private set; }
        public string SoundFallback { get; private set; }
        public string Icon { get; private set; }
        public string IconFallback { get; private set; }
        public CueMapping(CueEvent cueEvent, string sound, string soundFallback, string icon, string iconFallback)
        {
            CueValidation.EnumValue(typeof(CueEvent), cueEvent);
            CueValidation.Id(sound); CueValidation.Id(soundFallback); CueValidation.Id(icon); CueValidation.Id(iconFallback);
            Event = cueEvent; Sound = sound; SoundFallback = soundFallback; Icon = icon; IconFallback = iconFallback;
        }
    }

    public sealed class CueResolution
    {
        public string Id { get; private set; }
        public bool UsedFallback { get; private set; }
        internal CueResolution(string id, bool fallback) { Id = id; UsedFallback = fallback; }
    }

    internal static class CueValidation
    {
        internal static void EnumValue(Type type, object value)
        { if (!Enum.IsDefined(type, value)) throw new ArgumentOutOfRangeException("value"); }
        internal static void Id(string id)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (id.Length == 0 || id.Length > 256 || id.IndexOf("\u0041nomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid asset identifier.", "id");
            string[] parts = id.Split('/');
            foreach (string part in parts)
            {
                if (part.Length == 0 || part == "." || part == "..") throw new ArgumentException("Invalid asset identifier.", "id");
                foreach (char c in part)
                    if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'))
                        throw new ArgumentException("Invalid asset identifier.", "id");
            }
        }
    }

    public sealed class SoundAndVisualCueMappingModel
    {
        private readonly ReadOnlyCollection<CuePack> packs;
        private readonly ReadOnlyCollection<CueAsset> assets;
        private readonly ReadOnlyCollection<CueMapping> mappings;
        private readonly Dictionary<string, CueAsset> index;
        public IList<CuePack> EnabledPacks { get { return packs; } }
        public IList<CueAsset> Assets { get { return assets; } }
        public IList<CueMapping> Mappings { get { return mappings; } }
        public string StateDigest { get { return CueMappingXmlCodec.Digest(this); } }
        private static string Key(CueAssetKind kind, string id) { return ((int)kind).ToString(CultureInfo.InvariantCulture) + ":" + id; }

        public SoundAndVisualCueMappingModel(IEnumerable<CuePack> enabledPacks, IEnumerable<CueAsset> inventory, IEnumerable<CueMapping> cueMappings)
        {
            if (enabledPacks == null) throw new ArgumentNullException("enabledPacks");
            if (inventory == null) throw new ArgumentNullException("inventory");
            if (cueMappings == null) throw new ArgumentNullException("cueMappings");
            List<CuePack> p = new List<CuePack>();
            HashSet<CuePack> seen = new HashSet<CuePack>();
            foreach (CuePack pack in enabledPacks)
            {
                CueValidation.EnumValue(typeof(CuePack), pack);
                if (pack == CuePack.Core || !seen.Add(pack)) throw new ArgumentException("Invalid or duplicate enabled pack.", "enabledPacks");
                p.Add(pack);
            }
            p.Sort(); packs = p.AsReadOnly();
            index = new Dictionary<string, CueAsset>(StringComparer.Ordinal);
            List<CueAsset> a = new List<CueAsset>();
            foreach (CueAsset asset in inventory)
            {
                if (asset == null || a.Count >= 10000) throw new ArgumentException("Invalid inventory.", "inventory");
                string key = Key(asset.Kind, asset.Id);
                if (index.ContainsKey(key)) throw new ArgumentException("Duplicate inventory reference.", "inventory");
                index.Add(key, asset); a.Add(asset);
            }
            a.Sort(delegate(CueAsset x, CueAsset y) { int k = x.Kind.CompareTo(y.Kind); return k != 0 ? k : StringComparer.Ordinal.Compare(x.Id, y.Id); });
            assets = a.AsReadOnly();
            List<CueMapping> m = new List<CueMapping>();
            HashSet<CueEvent> events = new HashSet<CueEvent>();
            foreach (CueMapping mapping in cueMappings)
            {
                if (mapping == null || !events.Add(mapping.Event)) throw new ArgumentException("Invalid or duplicate cue.", "cueMappings");
                RequireFallback(CueAssetKind.Sound, mapping.SoundFallback);
                RequireFallback(CueAssetKind.Icon, mapping.IconFallback);
                m.Add(mapping);
            }
            if (m.Count != 5) throw new ArgumentException("All five cue events are required.", "cueMappings");
            m.Sort(delegate(CueMapping x, CueMapping y) { return x.Event.CompareTo(y.Event); });
            mappings = m.AsReadOnly();
        }

        private void RequireFallback(CueAssetKind kind, string id)
        {
            CueAsset asset;
            if (!index.TryGetValue(Key(kind, id), out asset) || asset.Pack != CuePack.Core || !asset.Available)
                throw new ArgumentException("Fallback must be an available Core asset of the requested kind.");
        }
        public CueResolution Resolve(CueEvent cueEvent, CueAssetKind kind)
        {
            CueValidation.EnumValue(typeof(CueEvent), cueEvent); CueValidation.EnumValue(typeof(CueAssetKind), kind);
            CueMapping m = mappings[(int)cueEvent];
            string primary = kind == CueAssetKind.Sound ? m.Sound : m.Icon;
            string fallback = kind == CueAssetKind.Sound ? m.SoundFallback : m.IconFallback;
            CueAsset asset;
            if (index.TryGetValue(Key(kind, primary), out asset) && asset.Available && (asset.Pack == CuePack.Core || packs.Contains(asset.Pack)))
                return new CueResolution(primary, false);
            return new CueResolution(fallback, true);
        }
    }

    public static class CueMappingXmlCodec
    {
        private static string Write(SoundAndVisualCueMappingModel model, string digest)
        {
            if (model == null) throw new ArgumentNullException("model");
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(output, settings))
            {
                w.WriteStartElement("CueMapping"); w.WriteAttributeString("version", "1");
                if (digest != null) w.WriteAttributeString("sha256", digest);
                w.WriteStartElement("Packs");
                foreach (CuePack p in model.EnabledPacks) { w.WriteStartElement("Pack"); w.WriteAttributeString("name", p.ToString()); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("Assets");
                foreach (CueAsset a in model.Assets)
                {
                    w.WriteStartElement("Asset"); w.WriteAttributeString("kind", a.Kind.ToString()); w.WriteAttributeString("id", a.Id);
                    w.WriteAttributeString("pack", a.Pack.ToString()); w.WriteAttributeString("available", a.Available ? "true" : "false"); w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteStartElement("Mappings");
                foreach (CueMapping m in model.Mappings)
                {
                    w.WriteStartElement("Mapping"); w.WriteAttributeString("event", m.Event.ToString()); w.WriteAttributeString("sound", m.Sound);
                    w.WriteAttributeString("soundFallback", m.SoundFallback); w.WriteAttributeString("icon", m.Icon);
                    w.WriteAttributeString("iconFallback", m.IconFallback); w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return output.ToString();
        }
        public static string Digest(SoundAndVisualCueMappingModel model)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Write(model, null));
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes); StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public static string Serialize(SoundAndVisualCueMappingModel model) { return Write(model, Digest(model)); }
        private static string Attr(XmlElement element, string name)
        {
            if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
            return element.GetAttribute(name);
        }
        private static T ParseEnum<T>(string value) where T : struct
        {
            T result;
            if (!Enum.TryParse<T>(value, false, out result) || !Enum.IsDefined(typeof(T), result) || !String.Equals(result.ToString(), value, StringComparison.Ordinal))
                throw new FormatException("Invalid enum value.");
            return result;
        }
        public static SoundAndVisualCueMappingModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "CueMapping" || Attr(root, "version") != "1" || root.ChildNodes.Count != 3) throw new FormatException("Invalid root.");
            XmlElement ps = root.ChildNodes[0] as XmlElement, inv = root.ChildNodes[1] as XmlElement, ms = root.ChildNodes[2] as XmlElement;
            if (ps == null || inv == null || ms == null || ps.Name != "Packs" || inv.Name != "Assets" || ms.Name != "Mappings") throw new FormatException("Invalid sections.");
            List<CuePack> packs = new List<CuePack>(); List<CueAsset> assets = new List<CueAsset>(); List<CueMapping> maps = new List<CueMapping>();
            foreach (XmlNode n in ps.ChildNodes)
            {
                XmlElement e = n as XmlElement; if (e == null || e.Name != "Pack") throw new FormatException("Invalid pack.");
                packs.Add(ParseEnum<CuePack>(Attr(e, "name")));
            }
            foreach (XmlNode n in inv.ChildNodes)
            {
                XmlElement e = n as XmlElement; if (e == null || e.Name != "Asset") throw new FormatException("Invalid asset.");
                string available = Attr(e, "available"); if (available != "true" && available != "false") throw new FormatException("Invalid availability.");
                assets.Add(new CueAsset(ParseEnum<CueAssetKind>(Attr(e, "kind")), Attr(e, "id"), ParseEnum<CuePack>(Attr(e, "pack")), available == "true"));
            }
            foreach (XmlNode n in ms.ChildNodes)
            {
                XmlElement e = n as XmlElement; if (e == null || e.Name != "Mapping") throw new FormatException("Invalid mapping.");
                maps.Add(new CueMapping(ParseEnum<CueEvent>(Attr(e, "event")), Attr(e, "sound"), Attr(e, "soundFallback"), Attr(e, "icon"), Attr(e, "iconFallback")));
            }
            SoundAndVisualCueMappingModel model = new SoundAndVisualCueMappingModel(packs, assets, maps);
            if (!String.Equals(xml, Serialize(model), StringComparison.Ordinal)) throw new FormatException("XML is not canonical or its digest is invalid.");
            return model;
        }
    }
}
