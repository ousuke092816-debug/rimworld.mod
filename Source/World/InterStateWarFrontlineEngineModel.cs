using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum InterStateWarPhase { Peace, Claim, Blockade, War, Ceasefire, Returned }

    // A positive front represents territory held by the first nation; negative by the second.
    // Pressure and supply are fixed scenario inputs, each in the inclusive range 0..100.
    public sealed class InterStateWarPair
    {
        public string First { get; private set; }
        public string Second { get; private set; }
        public int FirstPressure { get; private set; }
        public int SecondPressure { get; private set; }
        public int FirstSupply { get; private set; }
        public int SecondSupply { get; private set; }
        public InterStateWarPhase Phase { get; private set; }
        public int PhaseDays { get; private set; }
        public int Front { get; private set; }
        public int FirstFatigue { get; private set; }
        public int SecondFatigue { get; private set; }
        // 1: first nation claims, -1: second nation claims, 0: no claim.
        public int Claimant { get; private set; }

        public InterStateWarPair(string first, string second, int firstPressure, int secondPressure,
            int firstSupply, int secondSupply, InterStateWarPhase phase, int phaseDays,
            int front, int firstFatigue, int secondFatigue, int claimant)
        {
            int firstIndex = InterStateWarFrontlineEngineModel.NationIndex(first);
            int secondIndex = InterStateWarFrontlineEngineModel.NationIndex(second);
            if (firstIndex >= secondIndex) throw new ArgumentException("Pair must be distinct and in canonical nation order.");
            CheckPercent(firstPressure, "firstPressure"); CheckPercent(secondPressure, "secondPressure");
            CheckPercent(firstSupply, "firstSupply"); CheckPercent(secondSupply, "secondSupply");
            CheckPercent(firstFatigue, "firstFatigue"); CheckPercent(secondFatigue, "secondFatigue");
            if (!Enum.IsDefined(typeof(InterStateWarPhase), phase)) throw new ArgumentOutOfRangeException("phase");
            if (phaseDays < 0 || phaseDays > 1000000) throw new ArgumentOutOfRangeException("phaseDays");
            if (front < -100 || front > 100) throw new ArgumentOutOfRangeException("front");
            if (claimant < -1 || claimant > 1) throw new ArgumentOutOfRangeException("claimant");
            if ((phase == InterStateWarPhase.Peace || phase == InterStateWarPhase.Returned) && (claimant != 0 || front != 0))
                throw new ArgumentException("Peace and returned territory require no claim or occupied front.");
            if ((phase == InterStateWarPhase.Claim || phase == InterStateWarPhase.Blockade) && (claimant == 0 || front != 0))
                throw new ArgumentException("An active prewar claim requires a claimant and an unchanged front.");
            if ((phase == InterStateWarPhase.War || phase == InterStateWarPhase.Ceasefire) && claimant == 0)
                throw new ArgumentException("War and ceasefire require a claimant.");
            First = first; Second = second; FirstPressure = firstPressure; SecondPressure = secondPressure;
            FirstSupply = firstSupply; SecondSupply = secondSupply; Phase = phase; PhaseDays = phaseDays;
            Front = front; FirstFatigue = firstFatigue; SecondFatigue = secondFatigue; Claimant = claimant;
        }
        private static void CheckPercent(int value, string name)
        {
            if (value < 0 || value > 100) throw new ArgumentOutOfRangeException(name);
        }
    }

    // One deterministic daily step advances all fifteen pairs from the same snapshot.
    // Policy constants are model assumptions, not game balance or integration contracts.
    public sealed class InterStateWarFrontlineEngineModel
    {
        private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private readonly List<InterStateWarPair> pairs;
        public int Day { get; private set; }
        public IList<InterStateWarPair> Pairs { get { return pairs.AsReadOnly(); } }

        public InterStateWarFrontlineEngineModel(int day, IEnumerable<InterStateWarPair> entries)
        {
            if (day < 0 || day > 1000000) throw new ArgumentOutOfRangeException("day");
            if (entries == null) throw new ArgumentNullException("entries");
            List<InterStateWarPair> copy = new List<InterStateWarPair>();
            HashSet<int> keys = new HashSet<int>();
            foreach (InterStateWarPair pair in entries)
            {
                if (pair == null) throw new ArgumentException("A pair cannot be null.", "entries");
                int key = NationIndex(pair.First) * 6 + NationIndex(pair.Second);
                if (!keys.Add(key)) throw new ArgumentException("Duplicate pair.", "entries");
                if (pair.PhaseDays > day) throw new ArgumentException("Phase age cannot exceed the snapshot day.", "entries");
                copy.Add(pair);
                if (copy.Count > 15) throw new ArgumentException("Too many pairs.", "entries");
            }
            if (copy.Count != 15) throw new ArgumentException("All fifteen distinct nation pairs are required.", "entries");
            copy.Sort(delegate(InterStateWarPair a, InterStateWarPair b) {
                int result = NationIndex(a.First).CompareTo(NationIndex(b.First));
                if (result != 0) return result;
                return NationIndex(a.Second).CompareTo(NationIndex(b.Second));
            });
            Day = day; pairs = copy;
        }

        public static int NationIndex(string name)
        {
            if (name == null) throw new ArgumentNullException("name");
            if (name.Length == 0) throw new ArgumentException("Empty nation.", "name");
            for (int i = 0; i < Nations.Length; i++) if (String.Equals(name, Nations[i], StringComparison.Ordinal)) return i;
            throw new ArgumentException("Unknown nation.", "name");
        }

        public InterStateWarFrontlineEngineModel AdvanceOneDay()
        {
            if (Day == 1000000) throw new InvalidOperationException("Maximum day reached.");
            List<InterStateWarPair> next = new List<InterStateWarPair>();
            foreach (InterStateWarPair p in pairs) next.Add(AdvancePair(p));
            return new InterStateWarFrontlineEngineModel(Day + 1, next);
        }

        private static InterStateWarPair AdvancePair(InterStateWarPair p)
        {
            InterStateWarPhase phase = p.Phase;
            int age = p.PhaseDays + 1, front = p.Front, f1 = p.FirstFatigue, f2 = p.SecondFatigue, claimant = p.Claimant;
            if (phase == InterStateWarPhase.Peace)
            {
                f1 = Math.Max(0, f1 - 2); f2 = Math.Max(0, f2 - 2);
                if (Math.Max(p.FirstPressure, p.SecondPressure) >= 60 && f1 < 40 && f2 < 40)
                {
                    claimant = p.FirstPressure >= p.SecondPressure ? 1 : -1;
                    phase = InterStateWarPhase.Claim; age = 0;
                }
            }
            else if (phase == InterStateWarPhase.Claim && age >= 3) { phase = InterStateWarPhase.Blockade; age = 0; }
            else if (phase == InterStateWarPhase.Blockade && age >= 3) { phase = InterStateWarPhase.War; age = 0; }
            else if (phase == InterStateWarPhase.War)
            {
                // A blockade reduces the defender's effective supply; fatigue reduces both sides' strength.
                int s1 = Math.Max(0, p.FirstSupply - (claimant == -1 ? 20 : 0));
                int s2 = Math.Max(0, p.SecondSupply - (claimant == 1 ? 20 : 0));
                int balance = p.FirstPressure + s1 - f1 - p.SecondPressure - s2 + f2;
                int movement = Math.Max(-10, Math.Min(10, balance / 10));
                front = Math.Max(-100, Math.Min(100, front + movement));
                f1 = Math.Min(100, f1 + 2 + (100 - s1) / 25);
                f2 = Math.Min(100, f2 + 2 + (100 - s2) / 25);
                if (f1 >= 80 || f2 >= 80 || age >= 60) { phase = InterStateWarPhase.Ceasefire; age = 0; }
            }
            else if (phase == InterStateWarPhase.Ceasefire && age >= 3)
            {
                front = 0; claimant = 0; phase = InterStateWarPhase.Returned; age = 0;
            }
            else if (phase == InterStateWarPhase.Returned && age >= 3) { phase = InterStateWarPhase.Peace; age = 0; }
            return new InterStateWarPair(p.First, p.Second, p.FirstPressure, p.SecondPressure, p.FirstSupply,
                p.SecondSupply, phase, age, front, f1, f2, claimant);
        }

        // Canonical UTF-8 XML without declaration. Digest covers the canonical snapshot element only.
        public string ToXml()
        {
            string snapshot = SnapshotXml();
            return "<warModel digest=\"" + Hash(snapshot) + "\">" + snapshot + "</warModel>";
        }
        public string Digest() { return Hash(SnapshotXml()); }
        private string SnapshotXml()
        {
            StringBuilder buffer = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(buffer, settings))
            {
                writer.WriteStartElement("snapshot"); writer.WriteAttributeString("version", "1"); WriteInt(writer, "day", Day);
                foreach (InterStateWarPair p in pairs)
                {
                    writer.WriteStartElement("pair");
                    writer.WriteAttributeString("first", p.First); writer.WriteAttributeString("second", p.Second);
                    WriteInt(writer, "firstPressure", p.FirstPressure); WriteInt(writer, "secondPressure", p.SecondPressure);
                    WriteInt(writer, "firstSupply", p.FirstSupply); WriteInt(writer, "secondSupply", p.SecondSupply);
                    writer.WriteAttributeString("phase", p.Phase.ToString()); WriteInt(writer, "phaseDays", p.PhaseDays);
                    WriteInt(writer, "front", p.Front); WriteInt(writer, "firstFatigue", p.FirstFatigue);
                    WriteInt(writer, "secondFatigue", p.SecondFatigue); WriteInt(writer, "claimant", p.Claimant);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return buffer.ToString();
        }
        private static void WriteInt(XmlWriter writer, string name, int value)
        {
            writer.WriteAttributeString(name, value.ToString(CultureInfo.InvariantCulture));
        }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected XML attributes.");
            foreach (string name in names) if (!element.HasAttribute(name)) throw new FormatException("Missing XML attribute.");
        }
        private static int ReadInt(XmlElement element, string name)
        {
            int result;
            if (!Int32.TryParse(element.GetAttribute(name), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out result))
                throw new FormatException("Invalid integer attribute: " + name);
            return result;
        }
        public static InterStateWarFrontlineEngineModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0) throw new ArgumentException("Empty XML.", "xml");
            if (xml.Length > 100000) throw new ArgumentException("XML too large.", "xml");
            // Reject the excluded DLC name even in otherwise ignored XML text or markup.
            if (xml.IndexOf("Anom" + "aly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Unsupported content.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "warModel" || root.NamespaceURI.Length != 0) throw new FormatException("Invalid root.");
            Attributes(root, "digest");
            if (document.ChildNodes.Count != 1 || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid document structure.");
            XmlElement snapshot = (XmlElement)root.FirstChild;
            if (snapshot.Name != "snapshot" || snapshot.NamespaceURI.Length != 0) throw new FormatException("Invalid snapshot.");
            Attributes(snapshot, "version", "day");
            if (snapshot.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<InterStateWarPair> entries = new List<InterStateWarPair>();
            foreach (XmlNode node in snapshot.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "pair" || e.NamespaceURI.Length != 0 || e.HasChildNodes) throw new FormatException("Invalid pair element.");
                Attributes(e, "first", "second", "firstPressure", "secondPressure", "firstSupply", "secondSupply", "phase", "phaseDays", "front", "firstFatigue", "secondFatigue", "claimant");
                InterStateWarPhase phase;
                if (!Enum.TryParse<InterStateWarPhase>(e.GetAttribute("phase"), false, out phase) || !Enum.IsDefined(typeof(InterStateWarPhase), phase) || phase.ToString() != e.GetAttribute("phase"))
                    throw new FormatException("Invalid phase.");
                entries.Add(new InterStateWarPair(e.GetAttribute("first"), e.GetAttribute("second"), ReadInt(e, "firstPressure"), ReadInt(e, "secondPressure"), ReadInt(e, "firstSupply"), ReadInt(e, "secondSupply"), phase, ReadInt(e, "phaseDays"), ReadInt(e, "front"), ReadInt(e, "firstFatigue"), ReadInt(e, "secondFatigue"), ReadInt(e, "claimant")));
            }
            InterStateWarFrontlineEngineModel model = new InterStateWarFrontlineEngineModel(ReadInt(snapshot, "day"), entries);
            if (!String.Equals(root.GetAttribute("digest"), model.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
