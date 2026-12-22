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
    public enum HomeVictoryDifficulty { Peaceful = 0, Standard = 1, Hard = 2 }

    public sealed class HomeVictoryRelaxationSnapshot
    {
        private readonly ReadOnlyCollection<string> dlcs;
        public HomeVictoryDifficulty Difficulty { get; private set; }
        public int Day { get; private set; }
        public int Score { get; private set; }
        public int Population { get; private set; }
        public int Allies { get; private set; }
        public int Homes { get; private set; }
        public int Treaties { get; private set; }
        public int Technologies { get; private set; }
        public bool Qualified { get; private set; }
        public bool RitualCompleted { get; private set; }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        public int RequiredScore { get { return HomeVictoryRelaxationCurveContractModel.RequiredScore(Difficulty, Day); } }

        public HomeVictoryRelaxationSnapshot(HomeVictoryDifficulty difficulty, int day, int score, int population, int allies, int homes, int treaties, int technologies, bool qualified, bool ritualCompleted, IEnumerable<string> dlcNames)
        {
            HomeVictoryRelaxationCurveContractModel.ValidateDifficulty(difficulty);
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            if (score < 0 || score > 1000) throw new ArgumentOutOfRangeException("score");
            if (population < 0) throw new ArgumentOutOfRangeException("population");
            if (allies < 0) throw new ArgumentOutOfRangeException("allies");
            if (homes < 0) throw new ArgumentOutOfRangeException("homes");
            if (treaties < 0) throw new ArgumentOutOfRangeException("treaties");
            if (technologies < 0) throw new ArgumentOutOfRangeException("technologies");
            if (ritualCompleted && !qualified) throw new ArgumentException("A completed ritual requires qualification.");
            Difficulty = difficulty; Day = day; Score = score; Population = population; Allies = allies;
            Homes = homes; Treaties = treaties; Technologies = technologies;
            Qualified = qualified; RitualCompleted = ritualCompleted;
            dlcs = HomeVictoryRelaxationCurveContractModel.NormalizeDlcs(dlcNames).AsReadOnly();
        }

        public HomeVictoryRelaxationSnapshot Evaluate()
        {
            bool eligible = Day >= 180 && (Score >= RequiredScore ||
                (Population >= 11 + (int)Difficulty && Allies >= 3) ||
                (Homes >= 2 && Treaties >= 4 + (int)Difficulty && Technologies >= 3 + (int)Difficulty));
            return new HomeVictoryRelaxationSnapshot(Difficulty, Day, Score, Population, Allies, Homes, Treaties, Technologies, Qualified || eligible, RitualCompleted, dlcs);
        }
    }

    public static class HomeVictoryRelaxationCurveContractModel
    {
        private static readonly string[] Names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        internal static void ValidateDifficulty(HomeVictoryDifficulty difficulty)
        {
            if (difficulty < HomeVictoryDifficulty.Peaceful || difficulty > HomeVictoryDifficulty.Hard) throw new ArgumentOutOfRangeException("difficulty");
        }
        internal static List<string> NormalizeDlcs(IEnumerable<string> values)
        {
            if (values == null) throw new ArgumentNullException("values");
            bool[] found = new bool[4];
            foreach (string value in values)
            {
                if (value == null) throw new ArgumentException("Null DLC.", "values");
                int index = Array.IndexOf(Names, value);
                if (index < 0) throw new ArgumentException("Unsupported DLC.", "values");
                if (found[index]) throw new ArgumentException("Duplicate DLC.", "values");
                found[index] = true;
            }
            List<string> result = new List<string>();
            for (int i = 0; i < Names.Length; i++) if (found[i]) result.Add(Names[i]);
            return result;
        }
        public static int RequiredScore(HomeVictoryDifficulty difficulty, int day)
        {
            ValidateDifficulty(difficulty);
            if (day < 0) throw new ArgumentOutOfRangeException("day");
            int tier = (int)difficulty;
            int elapsed = day <= 300 ? 0 : day >= 480 ? 180 : day - 300;
            return 650 + 50 * tier - (100 + 25 * tier) * elapsed / 180;
        }
        public static string ToXml(HomeVictoryRelaxationSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("HomeVictory");
                writer.WriteAttributeString("difficulty", snapshot.Difficulty.ToString());
                writer.WriteAttributeString("day", XmlConvert.ToString(snapshot.Day));
                writer.WriteAttributeString("score", XmlConvert.ToString(snapshot.Score));
                writer.WriteAttributeString("population", XmlConvert.ToString(snapshot.Population));
                writer.WriteAttributeString("allies", XmlConvert.ToString(snapshot.Allies));
                writer.WriteAttributeString("homes", XmlConvert.ToString(snapshot.Homes));
                writer.WriteAttributeString("treaties", XmlConvert.ToString(snapshot.Treaties));
                writer.WriteAttributeString("technologies", XmlConvert.ToString(snapshot.Technologies));
                writer.WriteAttributeString("qualified", XmlConvert.ToString(snapshot.Qualified));
                writer.WriteAttributeString("ritualCompleted", XmlConvert.ToString(snapshot.RitualCompleted));
                foreach (string dlc in snapshot.Dlcs) writer.WriteElementString("Dlc", dlc);
                writer.WriteEndElement();
            }
            return text.ToString();
        }
        public static HomeVictoryRelaxationSnapshot FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 16384;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "HomeVictory" || root.NamespaceURI.Length != 0 || root.Attributes.Count != 10) throw new FormatException("Invalid root.");
            string[] keys = { "difficulty", "day", "score", "population", "allies", "homes", "treaties", "technologies", "qualified", "ritualCompleted" };
            foreach (string key in keys) if (!root.HasAttribute(key)) throw new FormatException("Missing attribute.");
            HomeVictoryDifficulty difficulty;
            string name = root.GetAttribute("difficulty");
            if (name == "Peaceful") difficulty = HomeVictoryDifficulty.Peaceful;
            else if (name == "Standard") difficulty = HomeVictoryDifficulty.Standard;
            else if (name == "Hard") difficulty = HomeVictoryDifficulty.Hard;
            else throw new FormatException("Invalid difficulty.");
            List<string> dlcs = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.SignificantWhitespace) continue;
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "Dlc" || element.NamespaceURI.Length != 0 || element.Attributes.Count != 0 || element.ChildNodes.Count != 1 || element.FirstChild.NodeType != XmlNodeType.Text) throw new FormatException("Invalid DLC element.");
                dlcs.Add(element.InnerText);
            }
            return new HomeVictoryRelaxationSnapshot(difficulty, XmlConvert.ToInt32(root.GetAttribute("day")), XmlConvert.ToInt32(root.GetAttribute("score")), XmlConvert.ToInt32(root.GetAttribute("population")), XmlConvert.ToInt32(root.GetAttribute("allies")), XmlConvert.ToInt32(root.GetAttribute("homes")), XmlConvert.ToInt32(root.GetAttribute("treaties")), XmlConvert.ToInt32(root.GetAttribute("technologies")), XmlConvert.ToBoolean(root.GetAttribute("qualified")), XmlConvert.ToBoolean(root.GetAttribute("ritualCompleted")), dlcs);
        }
        public static string Digest(HomeVictoryRelaxationSnapshot snapshot)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(ToXml(snapshot));
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes);
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in hash) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
    }
}
