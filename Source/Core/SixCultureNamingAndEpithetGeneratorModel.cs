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
    public enum SixCultureNameKind { GivenName, FamilyName, DistrictName, WorkEpithet }

    public sealed class SixCultureNamingRequest
    {
        public string Id { get; private set; }
        public string Culture { get; private set; }
        public SixCultureNameKind Kind { get; private set; }

        public SixCultureNamingRequest(string id, string culture, SixCultureNameKind kind)
        {
            SixCultureNamingAndEpithetGeneratorModel.CheckId(id);
            SixCultureNamingAndEpithetGeneratorModel.CultureIndex(culture);
            if (kind < SixCultureNameKind.GivenName || kind > SixCultureNameKind.WorkEpithet)
                throw new ArgumentOutOfRangeException("kind");
            Id = id;
            Culture = culture;
            Kind = kind;
        }
    }

    public sealed class SixCultureGeneratedName
    {
        public string Id { get; private set; }
        public string Culture { get; private set; }
        public SixCultureNameKind Kind { get; private set; }
        public string Japanese { get; private set; }
        public string English { get; private set; }

        internal SixCultureGeneratedName(SixCultureNamingRequest request, string japanese, string english)
        {
            Id = request.Id;
            Culture = request.Culture;
            Kind = request.Kind;
            Japanese = japanese;
            English = english;
        }
    }

    // A snapshot is regenerated from its seed and requests. IDs must be stable:
    // adding a request can change a colliding request's number, so persist the snapshot.
    public sealed class SixCultureNamingAndEpithetGeneratorModel
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] CulturesJa = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private static readonly string[] KindJa = { "名", "姓", "街区", "作品" };
        private static readonly string[] KindEn = { "Given", "Family", "District", "Work" };
        private static readonly string[,] WordsJa = {
            { "石", "記録", "灯", "礎" }, { "根", "若葉", "森", "枝" },
            { "火", "槌", "鉄", "炉火" }, { "雪", "冠", "見張り", "冬" },
            { "潮", "波", "浜", "貝" }, { "空", "風", "標", "光" }
        };
        private static readonly string[,] WordsEn = {
            { "Stone", "Record", "Lamp", "Foundation" }, { "Root", "Sprout", "Grove", "Branch" },
            { "Flame", "Hammer", "Iron", "Hearth" }, { "Snow", "Crown", "Watch", "Winter" },
            { "Tide", "Wave", "Shore", "Shell" }, { "Sky", "Wind", "Beacon", "Light" }
        };
        private readonly ReadOnlyCollection<string> enabledDlcs;
        private readonly ReadOnlyCollection<SixCultureGeneratedName> names;
        public int Seed { get; private set; }
        public ReadOnlyCollection<string> EnabledDlcs { get { return enabledDlcs; } }
        public ReadOnlyCollection<SixCultureGeneratedName> Names { get { return names; } }

        public SixCultureNamingAndEpithetGeneratorModel(int seed, IEnumerable<string> dlcs, IEnumerable<SixCultureNamingRequest> requests)
        {
            if (seed < 0) throw new ArgumentOutOfRangeException("seed");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            if (requests == null) throw new ArgumentNullException("requests");
            Seed = seed;
            HashSet<string> selected = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                if (dlc == null) throw new ArgumentNullException("dlcs");
                if (Array.IndexOf(Dlcs, dlc) < 0) throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!selected.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "dlcs");
            }
            List<string> orderedDlcs = new List<string>();
            foreach (string dlc in Dlcs) if (selected.Contains(dlc)) orderedDlcs.Add(dlc);
            enabledDlcs = orderedDlcs.AsReadOnly();
            List<SixCultureNamingRequest> sorted = new List<SixCultureNamingRequest>();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (SixCultureNamingRequest request in requests)
            {
                if (request == null) throw new ArgumentException("Null request.", "requests");
                if (!ids.Add(request.Id)) throw new ArgumentException("Duplicate ID.", "requests");
                if (sorted.Count >= 10000) throw new ArgumentException("Too many requests.", "requests");
                sorted.Add(request);
            }
            if (sorted.Count == 0) throw new ArgumentException("At least one request is required.", "requests");
            sorted.Sort(delegate(SixCultureNamingRequest a, SixCultureNamingRequest b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            HashSet<int> used = new HashSet<int>();
            List<SixCultureGeneratedName> result = new List<SixCultureGeneratedName>();
            foreach (SixCultureNamingRequest request in sorted)
            {
                int culture = CultureIndex(request.Culture);
                int kind = (int)request.Kind;
                int number = Candidate(seed, request);
                while (!used.Add(number)) number = (number + 1) % 1000000;
                int word = number % 4;
                string serial = number.ToString("D6", CultureInfo.InvariantCulture);
                string ja = CulturesJa[culture] + "・" + KindJa[kind] + "・" + WordsJa[culture, word] + " " + serial;
                string en = Cultures[culture] + " " + KindEn[kind] + " " + WordsEn[culture, word] + " " + serial;
                result.Add(new SixCultureGeneratedName(request, ja, en));
            }
            names = result.AsReadOnly();
        }

        internal static void CheckId(string id)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (id.Length == 0 || id.Length > 128) throw new ArgumentException("Invalid ID length.", "id");
            foreach (char c in id)
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'))
                    throw new ArgumentException("Invalid ID.", "id");
        }

        internal static int CultureIndex(string culture)
        {
            if (culture == null) throw new ArgumentNullException("culture");
            int index = Array.IndexOf(Cultures, culture);
            if (index < 0) throw new ArgumentException("Unknown culture.", "culture");
            return index;
        }

        private static int Candidate(int seed, SixCultureNamingRequest request)
        {
            string key = seed.ToString(CultureInfo.InvariantCulture) + "\n" + request.Id + "\n" + request.Culture + "\n" + ((int)request.Kind).ToString(CultureInfo.InvariantCulture);
            byte[] hash;
            using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(key));
            uint value = ((uint)hash[0] << 24) | ((uint)hash[1] << 16) | ((uint)hash[2] << 8) | hash[3];
            return (int)(value % 1000000U);
        }

        private string DataXml()
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("data");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("seed", Seed.ToString(CultureInfo.InvariantCulture));
                foreach (string dlc in enabledDlcs) { writer.WriteStartElement("dlc"); writer.WriteAttributeString("name", dlc); writer.WriteEndElement(); }
                foreach (SixCultureGeneratedName name in names)
                {
                    writer.WriteStartElement("name");
                    writer.WriteAttributeString("id", name.Id);
                    writer.WriteAttributeString("culture", name.Culture);
                    writer.WriteAttributeString("kind", name.Kind.ToString());
                    writer.WriteAttributeString("ja", name.Japanese);
                    writer.WriteAttributeString("en", name.English);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return text.ToString();
        }

        private static string Digest(string text)
        {
            byte[] hash;
            using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
            StringBuilder hex = new StringBuilder(64);
            foreach (byte b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return hex.ToString();
        }

        public string IntegrityDigest { get { return Digest(DataXml()); } }

        public string ToXml()
        {
            string data = DataXml();
            return "<sixCultureNaming digest=\"" + Digest(data) + "\">" + data + "</sixCultureNaming>";
        }

        public static SixCultureNamingAndEpithetGeneratorModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 4000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 4000000;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "sixCultureNaming" || root.Attributes.Count != 1 || root.GetAttributeNode("digest") == null)
                throw new FormatException("Invalid root.");
            XmlElement data = root.FirstChild as XmlElement;
            if (data == null || data.Name != "data" || root.ChildNodes.Count != 1 || data.GetAttribute("version") != "1")
                throw new FormatException("Invalid data.");
            int seed;
            if (!Int32.TryParse(data.GetAttribute("seed"), NumberStyles.None, CultureInfo.InvariantCulture, out seed)) throw new FormatException("Invalid seed.");
            List<string> dlcs = new List<string>();
            List<SixCultureNamingRequest> requests = new List<SixCultureNamingRequest>();
            foreach (XmlNode node in data.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null) throw new FormatException("Unexpected node.");
                if (element.Name == "dlc") dlcs.Add(element.GetAttribute("name"));
                else if (element.Name == "name")
                {
                    SixCultureNameKind kind;
                    string kindText = element.GetAttribute("kind");
                    if (!Enum.TryParse<SixCultureNameKind>(kindText, false, out kind) || kind.ToString() != kindText) throw new FormatException("Invalid kind.");
                    requests.Add(new SixCultureNamingRequest(element.GetAttribute("id"), element.GetAttribute("culture"), kind));
                }
                else throw new FormatException("Unexpected element.");
            }
            SixCultureNamingAndEpithetGeneratorModel model = new SixCultureNamingAndEpithetGeneratorModel(seed, dlcs, requests);
            if (!String.Equals(root.OuterXml, model.ToXml(), StringComparison.Ordinal)) throw new FormatException("Invalid snapshot or digest.");
            return model;
        }
    }
}
