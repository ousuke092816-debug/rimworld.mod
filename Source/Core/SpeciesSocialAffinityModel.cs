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
    public enum SocialActivity { SharedFestival, JointWork, Friction }

    public sealed class SocialPopulation
    {
        public string Species { get; private set; }
        public string Xenotype { get; private set; }
        public int Count { get; private set; }
        public SocialPopulation(string species, string xenotype, int count)
        {
            SpeciesSocialAffinityModel.ValidateSpecies(species);
            SpeciesSocialAffinityModel.ValidateXenotype(xenotype);
            if (count < 1 || count > 10000) throw new ArgumentOutOfRangeException("count");
            Species = species; Xenotype = xenotype; Count = count;
        }
    }

    // Detached policy model: scores are integers, with no game or DLC state access.
    public sealed class SpeciesSocialAffinityModel
    {
        private static readonly string[] SpeciesNames = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] XenoNames = { "INH_Xeno_Starmound", "INH_Xeno_Irontree", "INH_Xeno_Forge", "INH_Xeno_Whitecrown", "INH_Xeno_Tidering", "INH_Xeno_Skymark", "INH_Xeno_FrontierExplorer", "INH_Xeno_HeavyArtificer", "INH_Xeno_FortressArtificer", "INH_Xeno_BioPurifier", "INH_Xeno_HorizonPathfinder", "INH_Xeno_SphereArbiter", "INH_Xeno_CataclysmVanguard", "INH_Xeno_DeepArchiveSage", "INH_Xeno_ThermalColossus", "INH_Xeno_TideStrider" };
        private static readonly int[,] Baselines = {
            { 70, 58, 64, 52, 55, 50 }, { 58, 70, 54, 55, 64, 57 },
            { 64, 54, 70, 58, 50, 53 }, { 52, 55, 58, 70, 51, 64 },
            { 55, 64, 50, 51, 70, 62 }, { 50, 57, 53, 64, 62, 70 }
        };
        private readonly int[,] scores = new int[6, 6];
        public int Day { get; private set; }
        public static ReadOnlyCollection<string> Species { get { return Array.AsReadOnly((string[])SpeciesNames.Clone()); } }
        public static ReadOnlyCollection<string> Xenotypes { get { return Array.AsReadOnly((string[])XenoNames.Clone()); } }
        public SpeciesSocialAffinityModel()
        {
            for (int a = 0; a < 6; a++) for (int b = a; b < 6; b++) scores[a, b] = Baselines[a, b];
        }
        private static int Index(string name, string[] names, string param)
        {
            if (name == null) throw new ArgumentNullException(param);
            int i = Array.IndexOf(names, name);
            if (i < 0) throw new ArgumentException("Unknown identifier.", param);
            return i;
        }
        internal static int ValidateSpecies(string value) { return Index(value, SpeciesNames, "species"); }
        internal static int ValidateXenotype(string value) { return Index(value, XenoNames, "xenotype"); }
        private static void Order(ref int a, ref int b) { if (a > b) { int t = a; a = b; b = t; } }
        public static int BaselineAffinity(string first, string second)
        {
            int a = ValidateSpecies(first), b = ValidateSpecies(second); Order(ref a, ref b);
            return Baselines[a, b];
        }
        public int Harmony(string first, string second)
        {
            int a = ValidateSpecies(first), b = ValidateSpecies(second); Order(ref a, ref b);
            return scores[a, b];
        }
        public int Compatibility(string firstSpecies, string firstXenotype, string secondSpecies, string secondXenotype)
        {
            int x = ValidateXenotype(firstXenotype), y = ValidateXenotype(secondXenotype);
            return Math.Min(100, Harmony(firstSpecies, secondSpecies) + (x == y ? 2 : 0));
        }
        public void Apply(string first, string second, SocialActivity activity)
        {
            int a = ValidateSpecies(first), b = ValidateSpecies(second); Order(ref a, ref b);
            int delta;
            switch (activity)
            {
                case SocialActivity.SharedFestival: delta = 8; break;
                case SocialActivity.JointWork: delta = 4; break;
                case SocialActivity.Friction: delta = -10; break;
                default: throw new ArgumentOutOfRangeException("activity");
            }
            scores[a, b] = Math.Max(20, Math.Min(100, scores[a, b] + delta));
        }
        public void AdvanceDays(int days)
        {
            if (days < 0 || days > int.MaxValue - Day) throw new ArgumentOutOfRangeException("days");
            for (int a = 0; a < 6; a++) for (int b = a; b < 6; b++)
            {
                int value = scores[a, b], baseline = Baselines[a, b];
                if (value < baseline) scores[a, b] = value + Math.Min(days, baseline - value);
                else scores[a, b] = value - Math.Min(days, value - baseline);
            }
            Day += days;
        }
        // Average over unordered distinct individuals, including within each population group.
        public int PopulationHarmony(IEnumerable<SocialPopulation> population)
        {
            if (population == null) throw new ArgumentNullException("population");
            var counts = new int[6, 16]; int total = 0;
            foreach (SocialPopulation p in population)
            {
                if (p == null) throw new ArgumentException("Null population.", "population");
                if (p.Count > 10000 - total) throw new ArgumentException("Population exceeds 10000.", "population");
                total += p.Count;
                counts[ValidateSpecies(p.Species), ValidateXenotype(p.Xenotype)] += p.Count;
            }
            if (total < 2) throw new ArgumentException("At least two individuals required.", "population");
            long weighted = 0, pairs = (long)total * (total - 1) / 2;
            for (int i = 0; i < 96; i++)
            {
                int n = counts[i / 16, i % 16];
                if (n == 0) continue;
                for (int j = i; j < 96; j++)
                {
                    int m = counts[j / 16, j % 16];
                    long count = i == j ? (long)n * (n - 1) / 2 : (long)n * m;
                    int a = i / 16, b = j / 16; Order(ref a, ref b);
                    int score = Math.Min(100, scores[a, b] + (i % 16 == j % 16 ? 2 : 0));
                    weighted += count * score;
                }
            }
            return (int)(weighted / pairs);
        }
        internal int ScoreAt(int a, int b) { return scores[a, b]; }
        internal void Restore(int day, int[,] values)
        {
            if (day < 0) throw new FormatException("Invalid day.");
            for (int a = 0; a < 6; a++) for (int b = a; b < 6; b++)
            {
                if (values[a, b] < 20 || values[a, b] > 100) throw new FormatException("Invalid harmony.");
                scores[a, b] = values[a, b];
            }
            Day = day;
        }
    }

    public static class SpeciesSocialAffinityXmlCodec
    {
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Write(SpeciesSocialAffinityModel model, string digest)
        {
            if (model == null) throw new ArgumentNullException("model");
            var text = new StringBuilder();
            var settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None };
            using (XmlWriter w = XmlWriter.Create(text, settings))
            {
                w.WriteStartElement("speciesSocialAffinity"); w.WriteAttributeString("version", "1");
                w.WriteAttributeString("day", Number(model.Day));
                if (digest != null) w.WriteAttributeString("digest", digest);
                for (int a = 0; a < 6; a++) for (int b = a; b < 6; b++)
                {
                    w.WriteStartElement("pair"); w.WriteAttributeString("a", Number(a));
                    w.WriteAttributeString("b", Number(b)); w.WriteAttributeString("value", Number(model.ScoreAt(a, b))); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return text.ToString();
        }
        public static string StateDigest(SpeciesSocialAffinityModel model)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Write(model, null));
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes); var result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public static string Serialize(SpeciesSocialAffinityModel model) { return Write(model, StateDigest(model)); }
        private static int Parse(string value)
        {
            int n;
            if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n)) throw new FormatException("Invalid integer.");
            return n;
        }
        public static SpeciesSocialAffinityModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > 16000) throw new FormatException("XML too large.");
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 16000 };
            var doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (var input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "speciesSocialAffinity" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root.");
            int day = Parse(root.GetAttribute("day")); var values = new int[6, 6]; int position = 0;
            for (int a = 0; a < 6; a++) for (int b = a; b < 6; b++)
            {
                if (position >= root.ChildNodes.Count) throw new FormatException("Missing pair.");
                XmlElement pair = root.ChildNodes[position++] as XmlElement;
                if (pair == null || pair.Name != "pair" || Parse(pair.GetAttribute("a")) != a || Parse(pair.GetAttribute("b")) != b) throw new FormatException("Invalid pair.");
                values[a, b] = Parse(pair.GetAttribute("value"));
            }
            if (position != root.ChildNodes.Count) throw new FormatException("Extra pair.");
            var model = new SpeciesSocialAffinityModel(); model.Restore(day, values);
            if (!String.Equals(xml, Serialize(model), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupted XML.");
            return model;
        }
    }
}
