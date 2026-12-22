using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum InspectorObjectKind { City, Refuge, SwarmStronghold }
    public enum InspectorStance { Unknown, Allied, Neutral, Hostile, Truce }
    public enum InspectorSiege { None, Besieged }
    public enum InspectorEvacuation { None, Preparing, InProgress, Complete }
    public enum InspectorActionKind { DispatchCaravan, RequestAid, Evacuate, NegotiateTruce, LaunchCounterattack }

    // Facts are supplied by the host. Null numeric values mean unknown or not applicable.
    // Permission flags are authoritative host observations and default to false.
    public sealed class WorldInspectorFacts
    {
        public string Id, Name, Culture;
        public InspectorObjectKind Kind;
        public int? Tier, Population, Garrison, Goodwill, RestockDays;
        public InspectorStance Stance;
        public InspectorSiege Siege;
        public InspectorEvacuation Evacuation;
        public bool CaravanReady, AidAvailable, EvacuationRouteReady, TruceAvailable, CounterattackReady;
        public string[] Decrees = new string[0];
        public string[] Permits = new string[0];
    }

    public sealed class WorldInspectorAction
    {
        public InspectorActionKind Kind { get; private set; }
        public string LabelEn { get; private set; }
        public string LabelJa { get; private set; }
        public bool Enabled { get; private set; }
        public string DisabledReasonEn { get; private set; }
        public string DisabledReasonJa { get; private set; }
        internal WorldInspectorAction(InspectorActionKind kind, string en, string ja, string reasonEn, string reasonJa)
        { Kind = kind; LabelEn = en; LabelJa = ja; DisabledReasonEn = reasonEn; DisabledReasonJa = reasonJa; Enabled = reasonEn == null; }
    }

    public sealed class RimWorld17WorldInspectorTabModel
    {
        private readonly WorldInspectorFacts facts;
        private readonly WorldInspectorAction[] actions;
        public WorldInspectorFacts Facts { get { return Copy(facts); } }
        public string CultureEn { get; private set; }
        public string CultureJa { get; private set; }
        public int ActionCount { get { return actions.Length; } }
        public WorldInspectorAction ActionAt(int index) { return actions[index]; }
        public RimWorld17WorldInspectorTabModel(WorldInspectorFacts input)
        {
            if (input == null) throw new ArgumentNullException("input");
            facts = Copy(input); Validate(facts);
            switch (facts.Culture) {
                case "starmound": CultureEn = "Starmound"; CultureJa = "星墓"; break;
                case "irontree": CultureEn = "Irontree"; CultureJa = "鉄樹"; break;
                case "forge": CultureEn = "Forge"; CultureJa = "炉"; break;
                case "whitecrown": CultureEn = "Whitecrown"; CultureJa = "白冠"; break;
                case "tidering": CultureEn = "Tidering"; CultureJa = "潮環"; break;
                case "skymark": CultureEn = "Skymark"; CultureJa = "空標"; break;
                default: CultureEn = "Reduction Swarm"; CultureJa = "還元群"; break;
            }
            actions = new WorldInspectorAction[5];
            bool civilian = facts.Kind != InspectorObjectKind.SwarmStronghold;
            bool friendly = facts.Stance == InspectorStance.Allied || facts.Stance == InspectorStance.Neutral || facts.Stance == InspectorStance.Truce;
            actions[0] = Action(InspectorActionKind.DispatchCaravan, "Dispatch Caravan", "キャラバンを派遣", !civilian ? "Caravans cannot be dispatched to this stronghold." : !facts.CaravanReady ? "No dispatchable caravan or valid route." : null, !civilian ? "この拠点にはキャラバンを派遣できません。" : !facts.CaravanReady ? "派遣可能なキャラバンまたは有効な経路がありません。" : null);
            actions[1] = Action(InspectorActionKind.RequestAid, "Request Aid", "援助を要請", !civilian ? "Aid is unavailable at a swarm stronghold." : !friendly ? "A non-hostile known stance is required." : !facts.AidAvailable ? "Aid is currently unavailable." : null, !civilian ? "還元群の拠点には援助を要請できません。" : !friendly ? "敵対していない既知の関係が必要です。" : !facts.AidAvailable ? "現在、援助を要請できません。" : null);
            actions[2] = Action(InspectorActionKind.Evacuate, "Evacuate", "避難", !civilian ? "A swarm stronghold cannot be evacuated." : !facts.Population.HasValue ? "Population is unknown." : facts.Population.Value == 0 ? "There are no residents to evacuate." : facts.Evacuation != InspectorEvacuation.None ? "Evacuation is already underway or complete." : !facts.EvacuationRouteReady ? "No evacuation route is available." : null, !civilian ? "還元群の拠点は避難できません。" : !facts.Population.HasValue ? "人口が不明です。" : facts.Population.Value == 0 ? "避難する住民がいません。" : facts.Evacuation != InspectorEvacuation.None ? "避難は既に進行中か完了しています。" : !facts.EvacuationRouteReady ? "避難経路がありません。" : null);
            actions[3] = Action(InspectorActionKind.NegotiateTruce, "Negotiate Truce", "停戦を交渉", !civilian ? "A truce cannot be negotiated with this stronghold." : facts.Stance != InspectorStance.Hostile ? "A hostile stance is required." : !facts.TruceAvailable ? "Truce negotiations are currently unavailable." : null, !civilian ? "この拠点とは停戦交渉できません。" : facts.Stance != InspectorStance.Hostile ? "敵対関係が必要です。" : !facts.TruceAvailable ? "現在、停戦交渉できません。" : null);
            actions[4] = Action(InspectorActionKind.LaunchCounterattack, "Launch Counterattack", "反撃を開始", civilian && facts.Siege != InspectorSiege.Besieged ? "The site is not under siege." : !facts.CounterattackReady ? "No counterattack force is ready." : null, civilian && facts.Siege != InspectorSiege.Besieged ? "この地点は包囲されていません。" : !facts.CounterattackReady ? "反撃可能な部隊がありません。" : null);
        }
        private static WorldInspectorAction Action(InspectorActionKind kind, string en, string ja, string re, string rj) { return new WorldInspectorAction(kind, en, ja, re, rj); }
        internal static WorldInspectorFacts Copy(WorldInspectorFacts x)
        {
            return new WorldInspectorFacts { Id = x.Id, Name = x.Name, Culture = x.Culture, Kind = x.Kind, Tier = x.Tier, Population = x.Population, Garrison = x.Garrison, Goodwill = x.Goodwill, RestockDays = x.RestockDays, Stance = x.Stance, Siege = x.Siege, Evacuation = x.Evacuation, CaravanReady = x.CaravanReady, AidAvailable = x.AidAvailable, EvacuationRouteReady = x.EvacuationRouteReady, TruceAvailable = x.TruceAvailable, CounterattackReady = x.CounterattackReady, Decrees = x.Decrees == null ? null : (string[])x.Decrees.Clone(), Permits = x.Permits == null ? null : (string[])x.Permits.Clone() };
        }
        internal static void Text(string s)
        {
            if (String.IsNullOrWhiteSpace(s) || s.Length > 256) throw new ArgumentException("Invalid text");
            try { XmlConvert.VerifyXmlChars(s); } catch (XmlException e) { throw new ArgumentException("Invalid XML text", e); }
        }
        private static void List(string[] items)
        {
            if (items == null || items.Length > 128) throw new ArgumentException("Invalid list");
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string s in items) { Text(s); if (!seen.Add(s)) throw new ArgumentException("Duplicate item"); }
        }
        private static void Validate(WorldInspectorFacts f)
        {
            Text(f.Id); Text(f.Name);
            if (f.Kind < InspectorObjectKind.City || f.Kind > InspectorObjectKind.SwarmStronghold || f.Stance < InspectorStance.Unknown || f.Stance > InspectorStance.Truce || f.Siege < InspectorSiege.None || f.Siege > InspectorSiege.Besieged || f.Evacuation < InspectorEvacuation.None || f.Evacuation > InspectorEvacuation.Complete) throw new ArgumentException("Invalid enum");
            if (f.Kind == InspectorObjectKind.SwarmStronghold) { if (f.Culture != null || f.Tier.HasValue) throw new ArgumentException("Stronghold has no city culture or tier"); }
            else { if (f.Culture != "starmound" && f.Culture != "irontree" && f.Culture != "forge" && f.Culture != "whitecrown" && f.Culture != "tidering" && f.Culture != "skymark") throw new ArgumentException("Unknown culture"); if (f.Kind == InspectorObjectKind.City && !f.Tier.HasValue) throw new ArgumentException("City tier required"); }
            if (f.Tier.HasValue && (f.Tier < 1 || f.Tier > 4)) throw new ArgumentException("Invalid tier");
            if ((f.Population.HasValue && f.Population < 0) || (f.Garrison.HasValue && f.Garrison < 0) || (f.RestockDays.HasValue && f.RestockDays < 0) || (f.Goodwill.HasValue && (f.Goodwill < -100 || f.Goodwill > 100))) throw new ArgumentException("Invalid numeric fact");
            List(f.Decrees); List(f.Permits);
        }
    }

    public static class WorldInspectorSnapshotCodec
    {
        private const int MaxLength = 262144;
        private static string N(int? x) { return x.HasValue ? x.Value.ToString(CultureInfo.InvariantCulture) : ""; }
        private static string B(bool x) { return x ? "true" : "false"; }
        private static void Attribute(XmlWriter w, string name, string value) { w.WriteAttributeString(name, value); }
        private static string Document(WorldInspectorFacts f, string digest)
        {
            StringBuilder sb = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(sb, settings)) {
                w.WriteStartElement("inspector"); Attribute(w, "version", "1"); if (digest != null) Attribute(w, "sha256", digest);
                Attribute(w, "id", f.Id); Attribute(w, "name", f.Name); Attribute(w, "kind", f.Kind.ToString()); Attribute(w, "culture", f.Culture ?? "");
                Attribute(w, "tier", N(f.Tier)); Attribute(w, "population", N(f.Population)); Attribute(w, "garrison", N(f.Garrison)); Attribute(w, "goodwill", N(f.Goodwill)); Attribute(w, "restockDays", N(f.RestockDays));
                Attribute(w, "stance", f.Stance.ToString()); Attribute(w, "siege", f.Siege.ToString()); Attribute(w, "evacuation", f.Evacuation.ToString());
                Attribute(w, "caravanReady", B(f.CaravanReady)); Attribute(w, "aidAvailable", B(f.AidAvailable)); Attribute(w, "evacuationRouteReady", B(f.EvacuationRouteReady)); Attribute(w, "truceAvailable", B(f.TruceAvailable)); Attribute(w, "counterattackReady", B(f.CounterattackReady));
                foreach (string s in f.Decrees) { w.WriteStartElement("decree"); Attribute(w, "name", s); w.WriteEndElement(); }
                foreach (string s in f.Permits) { w.WriteStartElement("permit"); Attribute(w, "name", s); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return sb.ToString();
        }
        private static string Hash(string s)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(s); byte[] hash;
            using (SHA256 sha = SHA256.Create()) { hash = sha.ComputeHash(bytes); }
            StringBuilder sb = new StringBuilder(64); foreach (byte b in hash) sb.Append(b.ToString("x2", CultureInfo.InvariantCulture)); return sb.ToString();
        }
        public static string Serialize(RimWorld17WorldInspectorTabModel model)
        {
            if (model == null) throw new ArgumentNullException("model"); WorldInspectorFacts f = model.Facts;
            string result = Document(f, Hash(Document(f, null))); if (result.Length > MaxLength) throw new ArgumentException("Snapshot too large"); return result;
        }
        private static int? ParseNumber(string s) { if (s == "") return null; return Int32.Parse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture); }
        private static T ParseEnum<T>(string s) { return (T)Enum.Parse(typeof(T), s, false); }
        public static RimWorld17WorldInspectorTabModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml"); if (xml.Length > MaxLength) throw new ArgumentException("Snapshot too large");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = MaxLength;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (XmlReader r = XmlReader.Create(new StringReader(xml), settings)) { doc.Load(r); }
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "inspector" || root.GetAttribute("version") != "1") throw new FormatException("Invalid snapshot root or version");
            WorldInspectorFacts f = new WorldInspectorFacts();
            f.Id = root.GetAttribute("id"); f.Name = root.GetAttribute("name"); f.Kind = ParseEnum<InspectorObjectKind>(root.GetAttribute("kind")); f.Culture = root.GetAttribute("culture"); if (f.Culture == "") f.Culture = null;
            f.Tier = ParseNumber(root.GetAttribute("tier")); f.Population = ParseNumber(root.GetAttribute("population")); f.Garrison = ParseNumber(root.GetAttribute("garrison")); f.Goodwill = ParseNumber(root.GetAttribute("goodwill")); f.RestockDays = ParseNumber(root.GetAttribute("restockDays"));
            f.Stance = ParseEnum<InspectorStance>(root.GetAttribute("stance")); f.Siege = ParseEnum<InspectorSiege>(root.GetAttribute("siege")); f.Evacuation = ParseEnum<InspectorEvacuation>(root.GetAttribute("evacuation"));
            f.CaravanReady = Boolean.Parse(root.GetAttribute("caravanReady")); f.AidAvailable = Boolean.Parse(root.GetAttribute("aidAvailable")); f.EvacuationRouteReady = Boolean.Parse(root.GetAttribute("evacuationRouteReady")); f.TruceAvailable = Boolean.Parse(root.GetAttribute("truceAvailable")); f.CounterattackReady = Boolean.Parse(root.GetAttribute("counterattackReady"));
            List<string> decrees = new List<string>(), permits = new List<string>();
            foreach (XmlNode node in root.ChildNodes) { XmlElement e = node as XmlElement; if (e == null) throw new FormatException("Unexpected node"); if (e.Name == "decree") decrees.Add(e.GetAttribute("name")); else if (e.Name == "permit") permits.Add(e.GetAttribute("name")); else throw new FormatException("Unexpected element"); }
            f.Decrees = decrees.ToArray(); f.Permits = permits.ToArray(); RimWorld17WorldInspectorTabModel model = new RimWorld17WorldInspectorTabModel(f);
            if (!String.Equals(xml, Serialize(model), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupt snapshot"); return model;
        }
    }
}
