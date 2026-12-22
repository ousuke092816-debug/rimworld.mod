using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    [Flags]
    public enum DisasterCondition { None = 0, Raid = 1, ToxicFallout = 2, SolarFlare = 4, ColdSnap = 8, MedicineDepletion = 16 }
    public enum RecoveryResource { Food, Medicine, Fuel }
    public enum RecoveryOrderState { HeldUnresolved, Committed, Cancelled }

    public sealed class RecoveryOrder
    {
        public string Id { get; private set; }
        public RecoveryResource Resource { get; private set; }
        public int Quantity { get; private set; }
        public long Deadline { get; private set; }
        public RecoveryOrderState State { get; private set; }
        public string Evidence { get; private set; }
        internal RecoveryOrder(string id, RecoveryResource resource, int quantity, long deadline, RecoveryOrderState state, string evidence)
        { Id = id; Resource = resource; Quantity = quantity; Deadline = deadline; State = state; Evidence = evidence; }
    }

    public sealed class RationRequest
    {
        public string Id { get; private set; }
        public bool Injured { get; private set; }
        public bool Child { get; private set; }
        public int Requested { get; private set; }
        public RationRequest(string id, bool injured, bool child, int requested)
        {
            DelegatedDisasterRecoveryModel.CheckId(id);
            if (requested <= 0) throw new ArgumentOutOfRangeException("requested");
            Id = id; Injured = injured; Child = child; Requested = requested;
        }
    }

    public sealed class RationGrant
    {
        public string Id { get; private set; }
        public int Quantity { get; private set; }
        internal RationGrant(string id, int quantity) { Id = id; Quantity = quantity; }
    }

    // Detached ledger. The host serializes operations and verifies real-world evidence.
    public sealed class DelegatedDisasterRecoveryModel
    {
        public const long MaximumHoldTicks = 1000000;
        public const int MaximumOrders = 10000;
        private readonly int[] stocks = new int[3];
        private readonly SortedDictionary<string, RecoveryOrder> orders = new SortedDictionary<string, RecoveryOrder>(StringComparer.Ordinal);
        public long Tick { get; private set; }
        public DisasterCondition Conditions { get; private set; }
        public bool Reconciled { get; private set; }
        public ReadOnlyCollection<RecoveryOrder> Orders { get { return new List<RecoveryOrder>(orders.Values).AsReadOnly(); } }

        public DelegatedDisasterRecoveryModel(int food, int medicine, int fuel, DisasterCondition conditions)
        {
            if (food < 0 || medicine < 0 || fuel < 0) throw new ArgumentOutOfRangeException("stock");
            CheckConditions(conditions); stocks[0] = food; stocks[1] = medicine; stocks[2] = fuel; Conditions = conditions;
        }
        internal static void CheckId(string value)
        {
            if (String.IsNullOrEmpty(value) || value.Length > 64) throw new ArgumentException("Invalid identifier.");
            foreach (char c in value) if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_')) throw new ArgumentException("Invalid identifier.");
        }
        private static int ResourceIndex(RecoveryResource resource)
        { int n = (int)resource; if (n < 0 || n >= 3) throw new ArgumentOutOfRangeException("resource"); return n; }
        private static void CheckConditions(DisasterCondition conditions)
        { if (((int)conditions & ~31) != 0) throw new ArgumentOutOfRangeException("conditions"); }
        private void CheckOpen() { if (Reconciled) throw new InvalidOperationException("Recovery already reconciled."); }
        public int OnHand(RecoveryResource resource) { return stocks[ResourceIndex(resource)]; }
        public int Reserved(RecoveryResource resource)
        {
            ResourceIndex(resource); long total = 0;
            foreach (RecoveryOrder order in orders.Values) if (order.State == RecoveryOrderState.HeldUnresolved && order.Resource == resource) total += order.Quantity;
            if (total > Int32.MaxValue) throw new InvalidOperationException("Reservation overflow.");
            return (int)total;
        }
        public int Available(RecoveryResource resource) { return OnHand(resource) - Reserved(resource); }
        public void SetConditions(DisasterCondition conditions) { CheckOpen(); CheckConditions(conditions); Conditions = conditions; }
        public void AddStock(RecoveryResource resource, int quantity)
        {
            CheckOpen(); int i = ResourceIndex(resource);
            if (quantity <= 0 || quantity > Int32.MaxValue - stocks[i]) throw new ArgumentOutOfRangeException("quantity");
            stocks[i] += quantity;
        }
        public void Hold(string id, RecoveryResource resource, int quantity, long deadline)
        {
            CheckOpen(); CheckId(id); ResourceIndex(resource);
            if (orders.ContainsKey(id) || orders.Count >= MaximumOrders) throw new ArgumentException("Duplicate or excessive orders.");
            if (quantity <= 0 || quantity > Available(resource)) throw new ArgumentOutOfRangeException("quantity");
            if (deadline <= Tick || deadline - Tick > MaximumHoldTicks) throw new ArgumentOutOfRangeException("deadline");
            orders.Add(id, new RecoveryOrder(id, resource, quantity, deadline, RecoveryOrderState.HeldUnresolved, null));
        }
        private RecoveryOrder Held(string id)
        {
            CheckOpen(); RecoveryOrder order;
            if (id == null || !orders.TryGetValue(id, out order) || order.State != RecoveryOrderState.HeldUnresolved) throw new InvalidOperationException("Order is not held.");
            return order;
        }
        public void CommitWithEvidence(string id, string evidence)
        {
            RecoveryOrder order = Held(id); CheckId(evidence);
            int i = ResourceIndex(order.Resource); stocks[i] -= order.Quantity;
            orders[id] = new RecoveryOrder(id, order.Resource, order.Quantity, order.Deadline, RecoveryOrderState.Committed, evidence);
        }
        public void CancelAndReleaseReservation(string id)
        {
            RecoveryOrder order = Held(id);
            orders[id] = new RecoveryOrder(id, order.Resource, order.Quantity, order.Deadline, RecoveryOrderState.Cancelled, null);
        }
        // At the deadline the host must advance the clock; expired holds are cancelled atomically.
        public void AdvanceTo(long tick)
        {
            CheckOpen(); if (tick < Tick) throw new ArgumentOutOfRangeException("tick");
            List<string> expired = new List<string>();
            foreach (RecoveryOrder order in orders.Values) if (order.State == RecoveryOrderState.HeldUnresolved && order.Deadline <= tick) expired.Add(order.Id);
            foreach (string id in expired) CancelAndReleaseReservation(id);
            Tick = tick;
        }
        private static int Priority(RationRequest request) { return request.Injured && request.Child ? 0 : request.Injured || request.Child ? 1 : 2; }
        public ReadOnlyCollection<RationGrant> Ration(IEnumerable<RationRequest> requests)
        {
            CheckOpen(); if (Conditions == DisasterCondition.None) throw new InvalidOperationException("Rationing requires a crisis.");
            if (requests == null) throw new ArgumentNullException("requests");
            List<RationRequest> items = new List<RationRequest>(); HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (RationRequest item in requests)
            { if (item == null || items.Count >= 10000 || !ids.Add(item.Id)) throw new ArgumentException("Invalid ration requests."); items.Add(item); }
            items.Sort(delegate(RationRequest a, RationRequest b) { int c = Priority(a).CompareTo(Priority(b)); return c != 0 ? c : StringComparer.Ordinal.Compare(a.Id, b.Id); });
            int available = Available(RecoveryResource.Food); List<RationGrant> grants = new List<RationGrant>();
            foreach (RationRequest item in items) { int n = Math.Min(item.Requested, available); grants.Add(new RationGrant(item.Id, n)); available -= n; }
            stocks[0] = Reserved(RecoveryResource.Food) + available;
            return grants.AsReadOnly();
        }
        // The audit reports actual remaining holds; reconciliation deliberately releases them first.
        public int AuditLeakedLocks()
        { int count = 0; foreach (RecoveryOrder o in orders.Values) if (o.State == RecoveryOrderState.HeldUnresolved) count++; return count; }
        public void Reconcile()
        {
            CheckOpen(); if (Conditions != DisasterCondition.None) throw new InvalidOperationException("Crisis remains active.");
            List<string> held = new List<string>(); foreach (RecoveryOrder o in orders.Values) if (o.State == RecoveryOrderState.HeldUnresolved) held.Add(o.Id);
            foreach (string id in held) CancelAndReleaseReservation(id);
            if (AuditLeakedLocks() != 0 || Reserved(RecoveryResource.Food) != 0 || Reserved(RecoveryResource.Medicine) != 0 || Reserved(RecoveryResource.Fuel) != 0) throw new InvalidOperationException("Leaked reservation.");
            Reconciled = true;
        }
        internal static DelegatedDisasterRecoveryModel Restore(int food, int medicine, int fuel, DisasterCondition conditions, long tick, bool reconciled, IList<RecoveryOrder> imported)
        {
            if (tick < 0 || imported.Count > MaximumOrders) throw new ArgumentException("Invalid snapshot.");
            DelegatedDisasterRecoveryModel m = new DelegatedDisasterRecoveryModel(food, medicine, fuel, conditions); m.Tick = tick;
            foreach (RecoveryOrder o in imported)
            {
                CheckId(o.Id); ResourceIndex(o.Resource);
                if (o.Quantity <= 0 || o.Deadline <= 0 || (o.State != RecoveryOrderState.HeldUnresolved && o.State != RecoveryOrderState.Committed && o.State != RecoveryOrderState.Cancelled)) throw new ArgumentException("Invalid order.");
                if (o.State == RecoveryOrderState.Committed) CheckId(o.Evidence); else if (o.Evidence != null) throw new ArgumentException("Unexpected evidence.");
                if (o.State == RecoveryOrderState.HeldUnresolved && (o.Deadline <= tick || o.Deadline - tick > MaximumHoldTicks)) throw new ArgumentException("Invalid hold deadline.");
                m.orders.Add(o.Id, o);
            }
            foreach (RecoveryResource resource in new RecoveryResource[] { RecoveryResource.Food, RecoveryResource.Medicine, RecoveryResource.Fuel }) if (m.Reserved(resource) > m.OnHand(resource)) throw new ArgumentException("Over-reserved stock.");
            if (reconciled && (conditions != DisasterCondition.None || m.AuditLeakedLocks() != 0)) throw new ArgumentException("Invalid reconciliation.");
            m.Reconciled = reconciled; return m;
        }
    }

    // Canonical XML and an integrity checksum, not an authentication signature.
    public static class DisasterRecoveryXmlCodec
    {
        private static string Number(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string StateXml(DelegatedDisasterRecoveryModel model)
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true; s.Indent = false;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("State"); w.WriteAttributeString("version", "1"); w.WriteAttributeString("tick", Number(model.Tick)); w.WriteAttributeString("conditions", Number((int)model.Conditions)); w.WriteAttributeString("reconciled", model.Reconciled ? "1" : "0");
                w.WriteAttributeString("food", Number(model.OnHand(RecoveryResource.Food))); w.WriteAttributeString("medicine", Number(model.OnHand(RecoveryResource.Medicine))); w.WriteAttributeString("fuel", Number(model.OnHand(RecoveryResource.Fuel)));
                foreach (RecoveryOrder o in model.Orders)
                {
                    w.WriteStartElement("Order"); w.WriteAttributeString("id", o.Id); w.WriteAttributeString("resource", Number((int)o.Resource)); w.WriteAttributeString("quantity", Number(o.Quantity)); w.WriteAttributeString("deadline", Number(o.Deadline)); w.WriteAttributeString("state", Number((int)o.State));
                    if (o.Evidence != null) w.WriteAttributeString("evidence", o.Evidence); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        private static string Digest(string value)
        {
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(value)); StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        public static string Encode(DelegatedDisasterRecoveryModel model)
        {
            if (model == null) throw new ArgumentNullException("model"); string state = StateXml(model);
            return "<Recovery digest=\"" + Digest(state) + "\">" + state + "</Recovery>";
        }
        private static long LongAttribute(XmlElement e, string name)
        { long value; if (!e.HasAttribute(name) || !Int64.TryParse(e.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture, out value)) throw new FormatException("Invalid " + name); return value; }
        private static int IntAttribute(XmlElement e, string name)
        { long n = LongAttribute(e, name); if (n > Int32.MaxValue) throw new FormatException("Invalid " + name); return (int)n; }
        public static DelegatedDisasterRecoveryModel Decode(string xml)
        {
            if (xml == null || xml.Length > 4000000) throw new ArgumentException("Invalid XML size.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 4000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null; document.PreserveWhitespace = true;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "Recovery" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid root.");
            XmlElement state = (XmlElement)root.FirstChild; if (state.Name != "State" || state.GetAttribute("version") != "1") throw new FormatException("Invalid state.");
            int reconciled = IntAttribute(state, "reconciled"); if (reconciled > 1) throw new FormatException("Invalid reconciliation.");
            List<RecoveryOrder> orders = new List<RecoveryOrder>();
            foreach (XmlNode node in state.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.Name != "Order" || e.HasChildNodes || orders.Count >= DelegatedDisasterRecoveryModel.MaximumOrders) throw new FormatException("Invalid order element.");
                orders.Add(new RecoveryOrder(e.GetAttribute("id"), (RecoveryResource)IntAttribute(e, "resource"), IntAttribute(e, "quantity"), LongAttribute(e, "deadline"), (RecoveryOrderState)IntAttribute(e, "state"), e.HasAttribute("evidence") ? e.GetAttribute("evidence") : null));
            }
            DelegatedDisasterRecoveryModel result = DelegatedDisasterRecoveryModel.Restore(IntAttribute(state, "food"), IntAttribute(state, "medicine"), IntAttribute(state, "fuel"), (DisasterCondition)IntAttribute(state, "conditions"), LongAttribute(state, "tick"), reconciled == 1, orders);
            if (!String.Equals(Encode(result), xml, StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupted recovery XML.");
            return result;
        }
    }
}
