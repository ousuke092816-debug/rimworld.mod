using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum MultiYearRelation { Hostile, Neutral, Allied }
    public enum MultiYearSecurity { Critical, Insecure, Guarded, Secure }

    // Standalone scenario policy: 60 days per year, bounded bilateral goodwill,
    // and one D01..D10 event every five days. It does not change game state.
    public sealed class MultiYearDiplomacyStabilityModel
    {
        private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly int[,] Targets = { { 0, 4 }, { 2, 3 }, { 1, 5 }, { 0, 3 }, { 3, 1 }, { 2, 0 }, { 4, 1 }, { 3, 5 }, { 0, 5 }, { 0, 2 } };
        private static readonly int[,] Gains = { { 8, 4 }, { 8, 5 }, { 9, 5 }, { 4, 2 }, { 10, 5 }, { 10, 5 }, { 9, 4 }, { 8, 4 }, { 8, 4 }, { 6, 3 } };
        private readonly int[] initial;
        private readonly int[] scores;
        private readonly List<int> choices;
        private readonly List<int> shocks;

        // Initial values use the canonical unordered pair order (0,1), (0,2), ..., (4,5).
        public MultiYearDiplomacyStabilityModel(IEnumerable<int> initialGoodwill)
        {
            if (initialGoodwill == null) throw new ArgumentNullException("initialGoodwill");
            List<int> values = new List<int>();
            foreach (int value in initialGoodwill)
            {
                if (value < -100 || value > 100) throw new ArgumentOutOfRangeException("initialGoodwill");
                values.Add(value);
                if (values.Count > 15) throw new ArgumentException("Exactly fifteen pairs are required.", "initialGoodwill");
            }
            if (values.Count != 15) throw new ArgumentException("Exactly fifteen pairs are required.", "initialGoodwill");
            initial = values.ToArray(); scores = (int[])initial.Clone();
            choices = new List<int>(); shocks = new List<int>();
        }

        private MultiYearDiplomacyStabilityModel(MultiYearDiplomacyStabilityModel source)
        {
            initial = (int[])source.initial.Clone(); scores = (int[])source.scores.Clone();
            choices = new List<int>(source.choices); shocks = new List<int>(source.shocks);
        }
        public static IList<string> NationNames { get { return Array.AsReadOnly((string[])Nations.Clone()); } }
        public int Day { get { return choices.Count * 5; } }
        public int EventCount { get { return choices.Count; } }
        public bool Complete { get { return Day == 600; } }
        public string NextEventId { get { return Complete ? null : EventId(choices.Count); } }
        private static string EventId(int count) { return "D" + (count % 10 + 1).ToString("00", CultureInfo.InvariantCulture); }
        private static int NationIndex(string name)
        {
            if (name == null) throw new ArgumentNullException("name");
            int result = Array.IndexOf(Nations, name);
            if (result < 0) throw new ArgumentException("Unknown nation.", "name");
            return result;
        }
        private static int Pair(int a, int b)
        {
            if (a == b) throw new ArgumentException("A pair must contain distinct nations.");
            if (a > b) { int tmp = a; a = b; b = tmp; }
            return a * (11 - a) / 2 + b - a - 1;
        }
        public int Goodwill(string nationA, string nationB) { return scores[Pair(NationIndex(nationA), NationIndex(nationB))]; }
        public MultiYearRelation Relation(string nationA, string nationB)
        {
            int score = Goodwill(nationA, nationB);
            if (score <= -40) return MultiYearRelation.Hostile;
            if (score >= 60) return MultiYearRelation.Allied;
            return MultiYearRelation.Neutral;
        }
        // Security is determined by the most hostile neighbouring nation, in four bands.
        public MultiYearSecurity Security(string nation)
        {
            int index = NationIndex(nation), lowest = 100;
            for (int i = 0; i < 6; i++) if (i != index) lowest = Math.Min(lowest, scores[Pair(index, i)]);
            if (lowest <= -40) return MultiYearSecurity.Critical;
            if (lowest < 0) return MultiYearSecurity.Insecure;
            if (lowest < 60) return MultiYearSecurity.Guarded;
            return MultiYearSecurity.Secure;
        }
        // Choices 0/1 follow the event catalogue's gains; 2 declines. The external
        // shock applies to affected pairs, and is an explicit scenario input.
        // D04 and D10 affect all six nations; the bilateral projection applies
        // their gain and shock to all fifteen pairs as an explicit model assumption.
        public MultiYearDiplomacyStabilityModel Advance(string eventId, int choice, int shock)
        {
            if (eventId == null) throw new ArgumentNullException("eventId");
            if (Complete) throw new InvalidOperationException("Ten-year horizon reached.");
            if (eventId != NextEventId) throw new ArgumentException("Unexpected event ID.", "eventId");
            if (choice < 0 || choice > 2) throw new ArgumentOutOfRangeException("choice");
            if (shock < -20 || shock > 20) throw new ArgumentOutOfRangeException("shock");
            MultiYearDiplomacyStabilityModel result = new MultiYearDiplomacyStabilityModel(this);
            int e = choices.Count % 10;
            int delta = shock + (choice == 2 ? 0 : Gains[e, choice]);
            if (e == 3 || e == 9)
                for (int i = 0; i < 15; i++) result.scores[i] = Math.Max(-100, Math.Min(100, result.scores[i] + delta));
            else
            {
                int pair = Pair(Targets[e, 0], Targets[e, 1]);
                result.scores[pair] = Math.Max(-100, Math.Min(100, result.scores[pair] + delta));
            }
            result.choices.Add(choice); result.shocks.Add(shock);
            return result;
        }
        public int SaturatedPairCount
        {
            get { int count = 0; foreach (int score in scores) if (Math.Abs(score) == 100) count++; return count; }
        }
        // Explicit tolerance exposes divergence between same-day scenarios; equal
        // current state does not establish equal history or future behaviour.
        public int MaxDifference(MultiYearDiplomacyStabilityModel other)
        {
            if (other == null) throw new ArgumentNullException("other");
            if (Day != other.Day) throw new ArgumentException("Days differ.", "other");
            int max = 0; for (int i = 0; i < 15; i++) max = Math.Max(max, Math.Abs(scores[i] - other.scores[i]));
            return max;
        }
        public bool DivergedFrom(MultiYearDiplomacyStabilityModel other, int tolerance)
        {
            if (tolerance < 0 || tolerance > 200) throw new ArgumentOutOfRangeException("tolerance");
            return MaxDifference(other) > tolerance;
        }
        private static string Num(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string WriteXml(string digest)
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(output, settings))
            {
                w.WriteStartElement("multiYearDiplomacy"); w.WriteAttributeString("version", "1");
                if (digest != null) w.WriteAttributeString("sha256", digest);
                for (int a = 0; a < 6; a++) for (int b = a + 1; b < 6; b++)
                {
                    w.WriteStartElement("pair"); w.WriteAttributeString("a", Nations[a]); w.WriteAttributeString("b", Nations[b]);
                    w.WriteAttributeString("initial", Num(initial[Pair(a, b)])); w.WriteEndElement();
                }
                for (int i = 0; i < choices.Count; i++)
                {
                    w.WriteStartElement("event"); w.WriteAttributeString("day", Num((i + 1) * 5));
                    w.WriteAttributeString("id", EventId(i)); w.WriteAttributeString("choice", Num(choices[i]));
                    w.WriteAttributeString("shock", Num(shocks[i])); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return output.ToString();
        }
        public string Digest
        {
            get
            {
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(WriteXml(null)));
                    StringBuilder result = new StringBuilder(64);
                    foreach (byte value in hash) result.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                    return result.ToString();
                }
            }
        }
        public string Serialize() { return WriteXml(Digest); }
        private static int ParseInt(string value)
        {
            int number;
            if (!Int32.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out number) || Num(number) != value)
                throw new FormatException("Invalid integer.");
            return number;
        }
        public static MultiYearDiplomacyStabilityModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 50000) throw new ArgumentException("Invalid snapshot size.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "multiYearDiplomacy" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root.");
            List<int> values = new List<int>(); int pairIndex = 0;
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.Name != "pair") break;
                XmlElement pair = node as XmlElement;
                if (pair == null || pairIndex >= 15) throw new FormatException("Invalid pair.");
                int a = NationIndex(pair.GetAttribute("a")), b = NationIndex(pair.GetAttribute("b"));
                if (a >= b || Pair(a, b) != pairIndex) throw new FormatException("Pair order or duplicate is invalid.");
                values.Add(ParseInt(pair.GetAttribute("initial"))); pairIndex++;
            }
            MultiYearDiplomacyStabilityModel result = new MultiYearDiplomacyStabilityModel(values);
            for (int i = pairIndex; i < root.ChildNodes.Count; i++)
            {
                XmlElement item = root.ChildNodes[i] as XmlElement;
                if (item == null || item.Name != "event" || ParseInt(item.GetAttribute("day")) != result.Day + 5) throw new FormatException("Invalid event.");
                result = result.Advance(item.GetAttribute("id"), ParseInt(item.GetAttribute("choice")), ParseInt(item.GetAttribute("shock")));
            }
            // Require canonical bytes: this also rejects extra attributes, nodes,
            // duplicate or reordered content, noncanonical spelling and bad digest.
            if (!String.Equals(xml, result.Serialize(), StringComparison.Ordinal)) throw new FormatException("Snapshot is not canonical or its digest is invalid.");
            return result;
        }
    }
}
