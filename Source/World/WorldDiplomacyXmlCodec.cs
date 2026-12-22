using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public static class WorldDiplomacyXmlCodec
    {
        public const int CurrentFormatVersion = 1;
        private sealed class Utf8Writer : StringWriter { public override Encoding Encoding { get { return Encoding.UTF8; } } }
        private static readonly string[] RootFields = { "format", "scopeId", "startTick", "nationCount", "cityCount", "diplomacyEventCount", "levelEventCount", "governanceEventCount", "threatEventCount", "nations", "cities", "diplomacyEvents", "levelEvents", "governanceEvents", "threatEvents" };
        private static readonly string[] NationFields = { "nationId", "generationKey", "cultureKey", "name", "originalCapitalCityId" };
        private static readonly string[] CityFields = { "cityId", "generationKey", "cultureKey", "initialOwnerNationId", "initialLevel" };
        private static readonly string[] OperationFields = { "sequence", "kind", "cause", "a", "b", "number", "extra", "duration", "tick", "result", "digest" };
        private static string F(object value) { return Convert.ToString(value, CultureInfo.InvariantCulture); }
        private static void E(XmlWriter w, string name, object value) { w.WriteElementString(name, F(value)); }
        private static string Group(string kind)
        {
            switch (kind)
            {
                case "diplomacy": case "expire": return "diplomacyEvents";
                case "level": return "levelEvents";
                case "capture": case "evacuate": case "reclaim": return "governanceEvents";
                case "threat": return "threatEvents";
                default: throw new FormatException("Unknown operation kind");
            }
        }
        public static string Serialize(WorldDiplomacyAndGrowthEngine engine)
        {
            if (engine == null || engine.IsFaulted) throw new InvalidOperationException("Engine is null or faulted");
            engine.Validate();
            WorldGrowthOperation[] operations = engine.Journal.ToArray();
            using (Utf8Writer output = new Utf8Writer())
            {
                using (XmlWriter w = XmlWriter.Create(output, new XmlWriterSettings { Encoding = Encoding.UTF8, Indent = true }))
                {
                    w.WriteStartElement("WorldDiplomacyAndGrowth");
                    E(w, "format", CurrentFormatVersion); E(w, "scopeId", engine.ScopeId); E(w, "startTick", engine.StartTick);
                    E(w, "nationCount", engine.BaselineNations.Count()); E(w, "cityCount", engine.BaselineCities.Count());
                    E(w, "diplomacyEventCount", engine.DiplomacyJournal.Count()); E(w, "levelEventCount", engine.LevelJournal.Count());
                    E(w, "governanceEventCount", engine.GovernanceJournal.Count()); E(w, "threatEventCount", engine.ThreatJournal.Count());
                    w.WriteStartElement("nations");
                    foreach (WorldBaselineNation n in engine.BaselineNations)
                    { w.WriteStartElement("nation"); E(w,"nationId",n.NationId); E(w,"generationKey",n.GenerationKey); E(w,"cultureKey",n.CultureKey); E(w,"name",n.Name); E(w,"originalCapitalCityId",n.OriginalCapitalCityId); w.WriteEndElement(); }
                    w.WriteEndElement(); w.WriteStartElement("cities");
                    foreach (WorldBaselineCity c in engine.BaselineCities)
                    { w.WriteStartElement("city"); E(w,"cityId",c.CityId); E(w,"generationKey",c.GenerationKey); E(w,"cultureKey",c.CultureKey); E(w,"initialOwnerNationId",c.InitialOwnerNationId); E(w,"initialLevel",c.InitialLevel); w.WriteEndElement(); }
                    w.WriteEndElement();
                    foreach (string group in new string[] { "diplomacyEvents", "levelEvents", "governanceEvents", "threatEvents" })
                    {
                        w.WriteStartElement(group);
                        for (int i = 0; i < operations.Length; i++)
                        {
                            WorldGrowthOperation op = operations[i]; if (Group(op.Kind) != group) continue;
                            w.WriteStartElement("operation"); E(w,"sequence",i); E(w,"kind",op.Kind); E(w,"cause",op.Cause);
                            if (op.A != null) E(w,"a",op.A); if (op.B != null) E(w,"b",op.B);
                            E(w,"number",op.Number); E(w,"extra",op.Extra); E(w,"duration",op.Duration); E(w,"tick",op.Tick); E(w,"result",op.Result); E(w,"digest",op.Digest); w.WriteEndElement();
                        }
                        w.WriteEndElement();
                    }
                    w.WriteEndElement();
                }
                return output.ToString();
            }
        }
        private static Dictionary<string, XmlElement> Fields(XmlElement parent, string[] allowed)
        {
            CheckElement(parent); Dictionary<string, XmlElement> result = new Dictionary<string, XmlElement>(StringComparer.Ordinal);
            foreach (XmlNode node in parent.ChildNodes)
            {
                XmlElement child = node as XmlElement;
                if (child == null || !allowed.Contains(child.Name) || result.ContainsKey(child.Name)) throw new FormatException("Unexpected or duplicate element in " + parent.Name);
                CheckElement(child); result.Add(child.Name, child);
            }
            return result;
        }
        private static void CheckElement(XmlElement e)
        { if (e.HasAttributes || e.NamespaceURI.Length != 0 || e.Prefix.Length != 0) throw new FormatException("Attributes and namespaces are not allowed"); }
        private static string Value(Dictionary<string, XmlElement> fields, string name, bool optional)
        {
            XmlElement e; if (!fields.TryGetValue(name, out e)) { if (optional) return null; throw new FormatException("Missing " + name); }
            foreach (XmlNode node in e.ChildNodes) if (node.NodeType != XmlNodeType.Text && node.NodeType != XmlNodeType.CDATA && node.NodeType != XmlNodeType.Whitespace && node.NodeType != XmlNodeType.SignificantWhitespace) throw new FormatException("Invalid scalar " + name);
            return e.InnerText;
        }
        private static int Int(string s) { return Int32.Parse(s, NumberStyles.Integer, CultureInfo.InvariantCulture); }
        private static long Long(string s) { return Int64.Parse(s, NumberStyles.Integer, CultureInfo.InvariantCulture); }
        private static IEnumerable<XmlElement> Items(XmlElement container, string name)
        {
            CheckElement(container);
            foreach (XmlNode node in container.ChildNodes)
            { XmlElement e = node as XmlElement; if (e == null || e.Name != name) throw new FormatException("Unexpected collection content"); CheckElement(e); yield return e; }
        }
        private static XmlElement Required(Dictionary<string, XmlElement> fields, string name)
        { XmlElement e; if (!fields.TryGetValue(name, out e)) throw new FormatException("Missing " + name); return e; }
        private static string V(Dictionary<string, XmlElement> f, string n) { return Value(f,n,false); }
        public static WorldDiplomacyAndGrowthEngine Deserialize(string xml, string expectedScopeId = null)
        {
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreComments = true, IgnoreWhitespace = true };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            if (doc.DocumentElement == null || doc.DocumentElement.Name != "WorldDiplomacyAndGrowth") throw new FormatException("Invalid root");
            Dictionary<string, XmlElement> f = Fields(doc.DocumentElement, RootFields);
            if (Int(V(f,"format")) != CurrentFormatVersion) throw new FormatException("Unsupported format");
            string scope = V(f,"scopeId"); if (expectedScopeId != null && scope != expectedScopeId) throw new FormatException("Scope mismatch");
            long start = Long(V(f,"startTick"));
            List<WorldBaselineNation> nations = new List<WorldBaselineNation>();
            foreach (XmlElement e in Items(Required(f,"nations"), "nation")) { var x = Fields(e,NationFields); nations.Add(new WorldBaselineNation(V(x,"nationId"),V(x,"generationKey"),V(x,"cultureKey"),V(x,"name"),V(x,"originalCapitalCityId"))); }
            List<WorldBaselineCity> cities = new List<WorldBaselineCity>();
            foreach (XmlElement e in Items(Required(f,"cities"), "city")) { var x = Fields(e,CityFields); cities.Add(new WorldBaselineCity(V(x,"cityId"),V(x,"generationKey"),V(x,"cultureKey"),V(x,"initialOwnerNationId"),Int(V(x,"initialLevel")))); }
            if (Int(V(f,"nationCount")) != nations.Count || Int(V(f,"cityCount")) != cities.Count) throw new FormatException("Baseline count mismatch");
            SortedDictionary<int, WorldGrowthOperation> ops = new SortedDictionary<int, WorldGrowthOperation>();
            foreach (string group in new string[] { "diplomacyEvents", "levelEvents", "governanceEvents", "threatEvents" })
                foreach (XmlElement e in Items(Required(f,group),"operation"))
                {
                    var x = Fields(e,OperationFields); int seq = Int(V(x,"sequence")); string kind = V(x,"kind"); int number = Int(V(x,"number"));
                    if (seq < 0 || ops.ContainsKey(seq) || Group(kind) != group) throw new FormatException("Invalid operation sequence or group");
                    if (kind == "diplomacy" && !Enum.IsDefined(typeof(DiplomacyStance), number)) throw new FormatException("Invalid stance");
                    ops.Add(seq, new WorldGrowthOperation(kind,V(x,"cause"),Value(x,"a",true),Value(x,"b",true),number,Int(V(x,"extra")),Long(V(x,"duration")),Long(V(x,"tick")),Int(V(x,"result")),V(x,"digest")));
                }
            for (int i = 0; i < ops.Count; i++) if (!ops.ContainsKey(i)) throw new FormatException("Missing operation sequence");
            WorldDiplomacyAndGrowthEngine engine = new WorldDiplomacyAndGrowthEngine(scope,start,nations,cities,ops.Values);
            WorldGrowthOperation[] actual = engine.Journal.ToArray();
            for (int i = 0; i < actual.Length; i++) { WorldGrowthOperation a = actual[i], b = ops[i]; if (a.Kind != b.Kind || a.Cause != b.Cause || a.A != b.A || a.B != b.B || a.Number != b.Number || a.Extra != b.Extra || a.Duration != b.Duration || a.Tick != b.Tick || a.Result != b.Result || a.Digest != b.Digest) throw new FormatException("Noncanonical operation"); }
            if (Int(V(f,"diplomacyEventCount")) != engine.DiplomacyJournal.Count() || Int(V(f,"levelEventCount")) != engine.LevelJournal.Count() || Int(V(f,"governanceEventCount")) != engine.GovernanceJournal.Count() || Int(V(f,"threatEventCount")) != engine.ThreatJournal.Count()) throw new FormatException("Event count mismatch");
            engine.Validate(); return engine;
        }
    }
}
