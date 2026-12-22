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
    public enum DoctrineTactic { Assault, Siege, DropPod }
    public enum DoctrineCounter { Fortifications, Artillery, AirDefense }

    public sealed class DoctrineUnit
    {
        public string Id { get; private set; }
        public int Cost { get; private set; }
        public int Count { get; private set; }
        public DoctrineUnit(string id, int cost, int count)
        {
            ReductionSwarmInvasionDoctrineModel.CheckId(id);
            if (cost < 1 || cost > 1000000) throw new ArgumentOutOfRangeException("cost");
            if (count < 0 || count > 1000000) throw new ArgumentOutOfRangeException("count");
            Id = id; Cost = cost; Count = count;
        }
    }

    // Scores and adaptation weights are caller-supplied policy, not native game rules.
    public sealed class ReductionSwarmInvasionDoctrineModel
    {
        private readonly ReadOnlyCollection<DoctrineUnit> units;
        private readonly ReadOnlyCollection<string> dlcs;
        private readonly int[] scores, counters, matrix;
        public int Budget { get; private set; }
        public long Spent { get; private set; }
        public long Remaining { get { return Budget - Spent; } }
        public ReadOnlyCollection<DoctrineUnit> Units { get { return units; } }
        public ReadOnlyCollection<string> Dlcs { get { return dlcs; } }
        internal static void CheckId(string id)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (id.Length < 1 || id.Length > 64) throw new ArgumentException("Invalid unit identifier.", "id");
            foreach (char c in id) if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9') && c != '_' && c != '-' && c != '.') throw new ArgumentException("Invalid unit identifier.", "id");
        }
        private static int[] CopyValues(int[] values, int length, int min, int max, string name)
        {
            if (values == null) throw new ArgumentNullException(name);
            if (values.Length != length) throw new ArgumentException("Incorrect array length.", name);
            int[] copy = (int[])values.Clone();
            foreach (int value in copy) if (value < min || value > max) throw new ArgumentOutOfRangeException(name);
            return copy;
        }
        public ReductionSwarmInvasionDoctrineModel(int budget, IEnumerable<DoctrineUnit> units, IEnumerable<string> dlcs, int[] baseScores, int[] counterLevels, int[] adaptationMatrix)
        {
            if (budget < 1 || budget > 1000000000) throw new ArgumentOutOfRangeException("budget");
            if (units == null) throw new ArgumentNullException("units");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            Budget = budget; var list = new List<DoctrineUnit>(); var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (DoctrineUnit unit in units)
            {
                if (unit == null) throw new ArgumentException("Null unit.", "units");
                if (!ids.Add(unit.Id)) throw new ArgumentException("Duplicate unit.", "units");
                if (list.Count == 8) throw new ArgumentException("Exactly eight unit types required.", "units");
                list.Add(unit); Spent += (long)unit.Cost * unit.Count;
            }
            if (list.Count != 8 || Spent == 0 || Spent > budget) throw new ArgumentException("Invalid formation or budget.", "units");
            list.Sort(delegate(DoctrineUnit a, DoctrineUnit b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            this.units = list.AsReadOnly();
            var packs = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string pack in dlcs)
            {
                if (pack == null) throw new ArgumentException("Null DLC.", "dlcs");
                if (pack != "Royalty" && pack != "Ideology" && pack != "Biotech" && pack != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!packs.Add(pack)) throw new ArgumentException("Duplicate DLC.", "dlcs");
            }
            this.dlcs = new List<string>(packs).AsReadOnly();
            scores = CopyValues(baseScores, 3, 0, 1000, "baseScores");
            counters = CopyValues(counterLevels, 3, 0, 100, "counterLevels");
            matrix = CopyValues(adaptationMatrix, 9, -1000, 1000, "adaptationMatrix");
        }
        public int BaseScore(DoctrineTactic tactic) { return scores[Index(tactic)]; }
        public int CounterLevel(DoctrineCounter counter) { return counters[Index(counter)]; }
        public int Adaptation(DoctrineTactic tactic, DoctrineCounter counter) { return matrix[Index(tactic) * 3 + Index(counter)]; }
        private static int Index(DoctrineTactic value) { if (!Enum.IsDefined(typeof(DoctrineTactic), value)) throw new ArgumentOutOfRangeException("value"); return (int)value; }
        private static int Index(DoctrineCounter value) { if (!Enum.IsDefined(typeof(DoctrineCounter), value)) throw new ArgumentOutOfRangeException("value"); return (int)value; }
        public int Score(DoctrineTactic tactic)
        {
            int i = Index(tactic), result = scores[i] * 100;
            for (int j = 0; j < 3; j++) result += matrix[i * 3 + j] * counters[j];
            return result;
        }
        public DoctrineTactic SelectTactic()
        {
            DoctrineTactic best = DoctrineTactic.Assault;
            for (int i = 1; i < 3; i++) if (Score((DoctrineTactic)i) > Score(best)) best = (DoctrineTactic)i;
            return best;
        }
        private static string Num(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string Payload()
        {
            var sb = new StringBuilder();
            var settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None };
            using (XmlWriter w = XmlWriter.Create(sb, settings))
            {
                w.WriteStartElement("doctrine"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("budget", Num(Budget));
                foreach (string pack in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", pack); w.WriteEndElement(); }
                foreach (DoctrineUnit u in units) { w.WriteStartElement("unit"); w.WriteAttributeString("id", u.Id); w.WriteAttributeString("cost", Num(u.Cost)); w.WriteAttributeString("count", Num(u.Count)); w.WriteEndElement(); }
                for (int i = 0; i < 3; i++) { w.WriteStartElement("tactic"); w.WriteAttributeString("id", Num(i)); w.WriteAttributeString("score", Num(scores[i])); for (int j = 0; j < 3; j++) w.WriteAttributeString("m" + Num(j), Num(matrix[i * 3 + j])); w.WriteEndElement(); }
                for (int j = 0; j < 3; j++) { w.WriteStartElement("counter"); w.WriteAttributeString("id", Num(j)); w.WriteAttributeString("level", Num(counters[j])); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return sb.ToString();
        }
        public string Digest()
        {
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload())); var sb = new StringBuilder(); foreach (byte b in hash) sb.Append(b.ToString("x2", CultureInfo.InvariantCulture)); return sb.ToString(); }
        }
        public string ToXml() { string payload = Payload(); return payload.Insert(payload.IndexOf('>'), " digest=\"" + Digest() + "\""); }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.NamespaceURI.Length != 0 || e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static int Number(string value)
        {
            int n; if (!Int32.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n) || Num(n) != value) throw new FormatException("Invalid number."); return n;
        }
        public static ReductionSwarmInvasionDoctrineModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 100000) throw new ArgumentException("Invalid XML length.", "xml");
            var doc = new XmlDocument(); doc.XmlResolver = null;
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 100000, IgnoreWhitespace = true };
            using (var input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "doctrine") throw new FormatException("Invalid root.");
            Attributes(root, "version", "budget", "digest"); if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            var us = new List<DoctrineUnit>(); var ds = new List<string>(); int[] s = new int[3], c = new int[3], m = new int[9]; bool[] seenT = new bool[3], seenC = new bool[3];
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.HasChildNodes) throw new FormatException("Unexpected content.");
                if (e.Name == "dlc") { Attributes(e, "name"); ds.Add(e.GetAttribute("name")); }
                else if (e.Name == "unit") { Attributes(e, "id", "cost", "count"); us.Add(new DoctrineUnit(e.GetAttribute("id"), Number(e.GetAttribute("cost")), Number(e.GetAttribute("count")))); }
                else if (e.Name == "tactic") { Attributes(e, "id", "score", "m0", "m1", "m2"); int i = Number(e.GetAttribute("id")); if (i < 0 || i > 2 || seenT[i]) throw new FormatException("Invalid tactic."); seenT[i] = true; s[i] = Number(e.GetAttribute("score")); for (int j = 0; j < 3; j++) m[i * 3 + j] = Number(e.GetAttribute("m" + Num(j))); }
                else if (e.Name == "counter") { Attributes(e, "id", "level"); int i = Number(e.GetAttribute("id")); if (i < 0 || i > 2 || seenC[i]) throw new FormatException("Invalid counter."); seenC[i] = true; c[i] = Number(e.GetAttribute("level")); }
                else throw new FormatException("Unknown element.");
            }
            for (int i = 0; i < 3; i++) if (!seenT[i] || !seenC[i]) throw new FormatException("Incomplete matrix.");
            var result = new ReductionSwarmInvasionDoctrineModel(Number(root.GetAttribute("budget")), us, ds, s, c, m);
            if (!String.Equals(root.GetAttribute("digest"), result.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
