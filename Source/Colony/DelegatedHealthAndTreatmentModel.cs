using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    public enum DelegatedStarvationStage { Fed, Hungry, Starving }
    public enum DelegatedTreatmentPhase { Prepared, Applied, Committed, HeldUnresolved, Cancelled }
    public enum DelegatedHealthCondition { Injury, Infection }

    // This is a journal for one original resident, not a replacement native pawn.
    public sealed class DelegatedHealthAndTreatmentModel
    {
        private readonly Dictionary<string, Treatment> orders = new Dictionary<string, Treatment>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> medicine = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> events = new Dictionary<string, string>(StringComparer.Ordinal);
        public string ResidentId { get; private set; }
        public long Tick { get; private set; }
        public DelegatedStarvationStage Starvation { get; private set; }
        public decimal Injury { get; private set; }
        public decimal Infection { get; private set; }
        public decimal Immunity { get; private set; }
        public bool IsAlive { get; private set; }
        public string CorpseId { get; private set; }
        public string CorpseOwnerId { get; private set; }

        private sealed class Treatment
        {
            internal string Key, Medic, Stack;
            internal bool RequiresFacility, Consumed, EffectApplied;
            internal long Start, Duration;
            internal DelegatedHealthCondition Condition;
            internal decimal Amount;
            internal DelegatedTreatmentPhase Phase;
        }

        public DelegatedHealthAndTreatmentModel(string residentId, long tick, DelegatedStarvationStage starvation, decimal injury, decimal infection, decimal immunity)
        {
            Token(residentId); ValidateTick(tick); Stage(starvation); Unit(injury); Unit(infection); Unit(immunity);
            ResidentId = residentId; Tick = tick; Starvation = starvation; Injury = injury; Infection = infection; Immunity = immunity; IsAlive = true;
        }
        private static void Token(string value) { if (String.IsNullOrEmpty(value) || value != value.Trim()) throw new ArgumentException("A nonempty trimmed identifier is required."); foreach (char c in value) if (Char.IsControl(c)) throw new ArgumentException("Invalid identifier."); }
        private static void Unit(decimal value) { if (value < 0m || value > 1m) throw new ArgumentOutOfRangeException("value"); }
        private static void Stage(DelegatedStarvationStage value) { if (value < DelegatedStarvationStage.Fed || value > DelegatedStarvationStage.Starving) throw new ArgumentOutOfRangeException("value"); }
        private static void ValidateTick(long tick) { if (tick < 0) throw new ArgumentOutOfRangeException("tick"); }
        private void Advance(long tick) { ValidateTick(tick); if (tick < Tick) throw new InvalidOperationException("Tick cannot move backwards."); Tick = tick; }
        private void Alive() { if (!IsAlive) throw new InvalidOperationException("The original resident is deceased."); }
        private static string Pack(params string[] values) { StringBuilder b = new StringBuilder(); foreach (string value in values) { string v = value ?? String.Empty; b.Append(v.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(v); } return b.ToString(); }
        private bool Replay(string key, string payload) { Token(key); string old; if (!events.TryGetValue(key, out old)) return false; if (old != payload) throw new InvalidOperationException("Cause key conflicts with its original request."); return true; }
        private static string N(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string D(decimal n) { return n.ToString(CultureInfo.InvariantCulture); }

        public void RegisterMedicine(string causeKey, string stackId, int uses, long tick)
        {
            Token(stackId); if (uses <= 0) throw new ArgumentOutOfRangeException("uses");
            string p = Pack("medicine", stackId, N(uses), N(tick)); if (Replay(causeKey, p)) return;
            if (medicine.ContainsKey(stackId)) throw new InvalidOperationException("Stack already registered.");
            Advance(tick); medicine.Add(stackId, uses); events.Add(causeKey, p);
        }
        public int MedicineUses(string stackId) { int count; if (!medicine.TryGetValue(stackId, out count)) throw new KeyNotFoundException(); return count; }
        public void UpdateHealth(string causeKey, long tick, DelegatedStarvationStage starvation, decimal injury, decimal infection, decimal immunity)
        {
            Stage(starvation); Unit(injury); Unit(infection); Unit(immunity);
            string p = Pack("health", N(tick), N((int)starvation), D(injury), D(infection), D(immunity)); if (Replay(causeKey, p)) return;
            Alive(); Advance(tick); Starvation = starvation; Injury = injury; Infection = infection; Immunity = immunity; events.Add(causeKey, p);
        }
        // The caller must supply evidence of an existing native corpse and its exclusive custodian.
        public void RecordDeath(string causeKey, long tick, string corpseId, string ownerId)
        {
            Token(corpseId); Token(ownerId); string p = Pack("death", N(tick), corpseId, ownerId); if (Replay(causeKey, p)) return;
            Alive(); Advance(tick); IsAlive = false; CorpseId = corpseId; CorpseOwnerId = ownerId;
            foreach (Treatment o in orders.Values) if (o.Phase == DelegatedTreatmentPhase.Prepared || o.Phase == DelegatedTreatmentPhase.Applied) o.Phase = DelegatedTreatmentPhase.HeldUnresolved;
            events.Add(causeKey, p);
        }
        public void PrepareTreatment(string causeKey, string medicId, string stackId, bool requiresFacility, long tick, long duration, DelegatedHealthCondition condition, decimal amount)
        {
            Token(medicId); Token(stackId); Unit(amount); if (amount == 0 || duration <= 0 || tick > Int64.MaxValue - duration) throw new ArgumentOutOfRangeException("duration");
            if (condition != DelegatedHealthCondition.Injury && condition != DelegatedHealthCondition.Infection) throw new ArgumentOutOfRangeException("condition");
            string p = Pack("treatment", medicId, stackId, requiresFacility ? "1" : "0", N(tick), N(duration), N((int)condition), D(amount)); if (Replay(causeKey, p)) return;
            Alive(); int available; if (!medicine.TryGetValue(stackId, out available) || available <= 0) throw new InvalidOperationException("Original medicine unavailable.");
            foreach (Treatment existing in orders.Values) if (existing.Phase != DelegatedTreatmentPhase.Committed && existing.Phase != DelegatedTreatmentPhase.Cancelled) throw new InvalidOperationException("Another order remains active or unresolved.");
            Advance(tick); Treatment o = new Treatment(); o.Key = causeKey; o.Medic = medicId; o.Stack = stackId; o.RequiresFacility = requiresFacility; o.Start = tick; o.Duration = duration; o.Condition = condition; o.Amount = amount; o.Phase = DelegatedTreatmentPhase.Prepared; orders.Add(causeKey, o); events.Add(causeKey, p);
        }
        public DelegatedTreatmentPhase TreatmentPhase(string causeKey) { return orders[causeKey].Phase; }
        public void ApplyTreatment(string causeKey, long tick, string medicId, string stackId, bool facilityAvailable, Action persistUnresolved, Action consumeOriginalMedicine, Action applyOriginalHealing)
        {
            Treatment o = orders[causeKey];
            if (o.Phase == DelegatedTreatmentPhase.Applied || o.Phase == DelegatedTreatmentPhase.Committed) return;
            if (o.Phase != DelegatedTreatmentPhase.Prepared) throw new InvalidOperationException("Treatment requires reconciliation.");
            Alive(); if (medicId != o.Medic || stackId != o.Stack || (o.RequiresFacility && !facilityAvailable) || tick < o.Start + o.Duration || persistUnresolved == null || consumeOriginalMedicine == null || applyOriginalHealing == null || medicine[o.Stack] <= 0) throw new InvalidOperationException("Treatment prerequisites are not satisfied.");
            Advance(tick);
            // Set the durable uncertainty barrier before either external operation. A caller must persist it before invoking external effects.
            o.Phase = DelegatedTreatmentPhase.HeldUnresolved; persistUnresolved();
            consumeOriginalMedicine(); o.Consumed = true; medicine[o.Stack]--; persistUnresolved();
            applyOriginalHealing(); o.EffectApplied = true;
            if (o.Condition == DelegatedHealthCondition.Injury) Injury = Math.Max(0m, Injury - o.Amount); else Infection = Math.Max(0m, Infection - o.Amount);
            o.Phase = DelegatedTreatmentPhase.Applied;
        }
        public void CommitTreatment(string causeKey, long tick)
        {
            Treatment o = orders[causeKey]; if (o.Phase == DelegatedTreatmentPhase.Committed) return;
            if (o.Phase != DelegatedTreatmentPhase.Applied) throw new InvalidOperationException("Treatment is not proven applied.");
            Advance(tick); o.Phase = DelegatedTreatmentPhase.Committed;
        }
        public void ResolveHeldTreatment(string orderId, string causeKey, bool confirmedApplied, int tick, string resolutionNote)
        {
            Token(orderId); Token(resolutionNote);
            string p = Pack("resolve-treatment", orderId, confirmedApplied ? "1" : "0", N(tick), resolutionNote);
            if (Replay(causeKey, p)) return;
            Treatment o; if (!orders.TryGetValue(orderId, out o) || o.Phase != DelegatedTreatmentPhase.HeldUnresolved) throw new InvalidOperationException("Treatment is not held unresolved.");
            if (!confirmedApplied && o.EffectApplied) throw new InvalidOperationException("Recorded treatment effect conflicts with resolution.");
            if (confirmedApplied && !o.Consumed && medicine[o.Stack] <= 0) throw new InvalidOperationException("Medicine accounting is inconsistent.");
            Advance(tick);
            if (confirmedApplied)
            {
                if (!o.Consumed) { medicine[o.Stack]--; o.Consumed = true; }
                if (!o.EffectApplied) { if (o.Condition == DelegatedHealthCondition.Injury) Injury = Math.Max(0m, Injury - o.Amount); else Infection = Math.Max(0m, Infection - o.Amount); o.EffectApplied = true; }
                o.Phase = DelegatedTreatmentPhase.Committed;
            }
            else o.Phase = DelegatedTreatmentPhase.Cancelled;
            events.Add(causeKey, p);
        }
        internal void Write(XmlWriter w)
        {
            w.WriteStartElement("state"); w.WriteAttributeString("resident", ResidentId); w.WriteAttributeString("tick", N(Tick)); w.WriteAttributeString("starvation", N((int)Starvation)); w.WriteAttributeString("injury", D(Injury)); w.WriteAttributeString("infection", D(Infection)); w.WriteAttributeString("immunity", D(Immunity)); w.WriteAttributeString("alive", IsAlive ? "1" : "0"); w.WriteAttributeString("corpse", CorpseId ?? ""); w.WriteAttributeString("owner", CorpseOwnerId ?? "");
            List<string> keys = new List<string>(medicine.Keys); keys.Sort(StringComparer.Ordinal); foreach (string key in keys) { w.WriteStartElement("medicine"); w.WriteAttributeString("id", key); w.WriteAttributeString("uses", N(medicine[key])); w.WriteEndElement(); }
            keys = new List<string>(events.Keys); keys.Sort(StringComparer.Ordinal); foreach (string key in keys) { w.WriteStartElement("event"); w.WriteAttributeString("key", key); w.WriteAttributeString("payload", events[key]); w.WriteEndElement(); }
            keys = new List<string>(orders.Keys); keys.Sort(StringComparer.Ordinal); foreach (string key in keys) { Treatment o = orders[key]; w.WriteStartElement("order"); w.WriteAttributeString("key", key); w.WriteAttributeString("medic", o.Medic); w.WriteAttributeString("stack", o.Stack); w.WriteAttributeString("facility", o.RequiresFacility ? "1" : "0"); w.WriteAttributeString("start", N(o.Start)); w.WriteAttributeString("duration", N(o.Duration)); w.WriteAttributeString("condition", N((int)o.Condition)); w.WriteAttributeString("amount", D(o.Amount)); w.WriteAttributeString("phase", N((int)o.Phase)); w.WriteAttributeString("consumed", o.Consumed ? "1" : "0"); w.WriteAttributeString("effect", o.EffectApplied ? "1" : "0"); w.WriteEndElement(); } w.WriteEndElement();
        }
        private static bool B(string s) { if (s == "1") return true; if (s == "0") return false; throw new FormatException("Invalid boolean."); }
        private static long L(string s) { return Int64.Parse(s, CultureInfo.InvariantCulture); }
        private static decimal M(string s) { return Decimal.Parse(s, CultureInfo.InvariantCulture); }
        internal static DelegatedHealthAndTreatmentModel Read(XmlElement e)
        {
            if (e.Name != "state") throw new FormatException("Expected state.");
            DelegatedHealthAndTreatmentModel m = new DelegatedHealthAndTreatmentModel(e.GetAttribute("resident"), L(e.GetAttribute("tick")), (DelegatedStarvationStage)L(e.GetAttribute("starvation")), M(e.GetAttribute("injury")), M(e.GetAttribute("infection")), M(e.GetAttribute("immunity")));
            m.IsAlive = B(e.GetAttribute("alive")); m.CorpseId = e.GetAttribute("corpse"); m.CorpseOwnerId = e.GetAttribute("owner"); if (m.IsAlive) { if (m.CorpseId != "" || m.CorpseOwnerId != "") throw new FormatException("Alive resident has corpse."); m.CorpseId = null; m.CorpseOwnerId = null; } else { Token(m.CorpseId); Token(m.CorpseOwnerId); }
            foreach (XmlNode node in e.ChildNodes) { XmlElement x = node as XmlElement; if (x == null) throw new FormatException("Invalid state child.");
                if (x.Name == "medicine") { string id = x.GetAttribute("id"); Token(id); int count = Int32.Parse(x.GetAttribute("uses"), CultureInfo.InvariantCulture); if (count < 0) throw new FormatException("Invalid medicine count."); m.medicine.Add(id, count); }
                else if (x.Name == "event") { string key = x.GetAttribute("key"); Token(key); m.events.Add(key, x.GetAttribute("payload")); }
                else if (x.Name == "order") { Treatment o = new Treatment(); o.Key = x.GetAttribute("key"); o.Medic = x.GetAttribute("medic"); o.Stack = x.GetAttribute("stack"); Token(o.Key); Token(o.Medic); Token(o.Stack); o.RequiresFacility = B(x.GetAttribute("facility")); o.Start = L(x.GetAttribute("start")); o.Duration = L(x.GetAttribute("duration")); o.Condition = (DelegatedHealthCondition)L(x.GetAttribute("condition")); o.Amount = M(x.GetAttribute("amount")); o.Phase = (DelegatedTreatmentPhase)L(x.GetAttribute("phase")); o.Consumed = B(x.GetAttribute("consumed")); o.EffectApplied = B(x.GetAttribute("effect")); Unit(o.Amount); if (o.Amount == 0 || o.Start < 0 || o.Start > m.Tick || o.Duration <= 0 || o.Start > Int64.MaxValue - o.Duration || (o.Condition != DelegatedHealthCondition.Injury && o.Condition != DelegatedHealthCondition.Infection) || o.Phase < DelegatedTreatmentPhase.Prepared || o.Phase > DelegatedTreatmentPhase.Cancelled || (o.EffectApplied && !o.Consumed) || (o.Phase == DelegatedTreatmentPhase.Cancelled && o.EffectApplied) || (o.Phase == DelegatedTreatmentPhase.Prepared && (o.Consumed || o.EffectApplied)) || ((o.Phase == DelegatedTreatmentPhase.Applied || o.Phase == DelegatedTreatmentPhase.Committed) && (!o.Consumed || !o.EffectApplied)) || (!m.IsAlive && (o.Phase == DelegatedTreatmentPhase.Prepared || o.Phase == DelegatedTreatmentPhase.Applied))) throw new FormatException("Invalid treatment."); m.orders.Add(o.Key, o); }
                else throw new FormatException("Unknown state child."); }
            int active = 0; foreach (Treatment o in m.orders.Values) { if (!m.medicine.ContainsKey(o.Stack) || !m.events.ContainsKey(o.Key)) throw new FormatException("Missing order evidence."); if (o.Phase != DelegatedTreatmentPhase.Committed && o.Phase != DelegatedTreatmentPhase.Cancelled) active++; } if (active > 1) throw new FormatException("Conflicting active orders."); return m;
        }
    }

    public static class DelegatedHealthAndTreatmentXmlCodec
    {
        private static string State(DelegatedHealthAndTreatmentModel model) { StringBuilder b = new StringBuilder(); XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; using (XmlWriter w = XmlWriter.Create(b, s)) model.Write(w); return b.ToString(); }
        public static string StateDigest(DelegatedHealthAndTreatmentModel model) { if (model == null) throw new ArgumentNullException("model"); using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(State(model))); StringBuilder b = new StringBuilder(); foreach (byte v in hash) b.Append(v.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); } }
        public static string Serialize(DelegatedHealthAndTreatmentModel model) { string digest = StateDigest(model); return "<delegatedHealth digest=\"" + digest + "\">" + State(model) + "</delegatedHealth>"; }
        public static DelegatedHealthAndTreatmentModel Deserialize(string xml)
        {
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "delegatedHealth" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid health document.");
            DelegatedHealthAndTreatmentModel model = DelegatedHealthAndTreatmentModel.Read((XmlElement)root.FirstChild); if (!String.Equals(root.GetAttribute("digest"), StateDigest(model), StringComparison.Ordinal)) throw new FormatException("Health state digest mismatch."); return model;
        }
    }
}
