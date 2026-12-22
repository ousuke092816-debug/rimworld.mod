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
    public enum DelegatedSiteSpecialization { AgriculturalVillage, MiningOutpost, TradingPost, Waystation }

    // Quantities are integral physical units. One model owns one site's inventory and facility.
    public sealed class DelegatedSiteProductionReceipt
    {
        public string CauseKey { get; internal set; }
        public string OutputId { get; internal set; }
        public string ItemId { get; internal set; }
        public int Quantity { get; internal set; }
        public string HolderId { get; internal set; }
    }

    internal sealed class SpecializationEvent
    {
        internal string Kind, Cause, Item;
        internal int Amount, Extra;
        internal long Period;
    }

    public sealed class DelegatedSiteSpecializationModel
    {
        public const string Seeds = "Seeds", Ore = "Ore", Crops = "Crops", Rations = "Rations", RepairMaterials = "RepairMaterials", Tariff = "Tariff";
        internal readonly List<SpecializationEvent> Events = new List<SpecializationEvent>();
        internal readonly Dictionary<string, SpecializationEvent> Causes = new Dictionary<string, SpecializationEvent>(StringComparer.Ordinal);
        internal readonly SortedDictionary<string, int> Stock = new SortedDictionary<string, int>(StringComparer.Ordinal);
        internal readonly SortedDictionary<string, int> Outputs = new SortedDictionary<string, int>(StringComparer.Ordinal);
        internal readonly Dictionary<string, DelegatedSiteProductionReceipt> Receipts = new Dictionary<string, DelegatedSiteProductionReceipt>(StringComparer.Ordinal);
        internal readonly Dictionary<long, int> PeriodUse = new Dictionary<long, int>();
        public string SiteId { get; private set; }
        public string FacilityId { get; private set; }
        public string RequiredResearchId { get; private set; }
        public DelegatedSiteSpecialization Specialization { get; private set; }
        public int OperationalThreshold { get; private set; }
        public int FacilityHealth { get; private set; }
        public int Workers { get; private set; }
        public int FertilityPercent { get; private set; }
        public int GrowingSeasonStart { get; private set; }
        public int GrowingSeasonEnd { get; private set; }
        public int InitialDeposit { get; private set; }
        public int DepositRemaining { get; private set; }
        public int InitialSoilCapacity { get; private set; }
        public int SoilRemaining { get; private set; }
        public int PeriodCapacity { get; private set; }
        public bool FacilityNeedsRepair { get; private set; }

        // Health and fertility use integer percentages; season day is 0..59 inclusive.
        // PeriodCapacity is the maximum routed units or occupied bunks per caller-defined period.
        public DelegatedSiteSpecializationModel(string siteId, DelegatedSiteSpecialization specialization,
            string facilityId, int facilityHealth, int operationalThreshold, int workers, string requiredResearchId,
            int fertilityPercent, int growingSeasonStart, int growingSeasonEnd, int soilCapacity, int oreDeposit, int periodCapacity)
        {
            Name(siteId); Name(facilityId); Name(requiredResearchId);
            if (!Enum.IsDefined(typeof(DelegatedSiteSpecialization), specialization) || facilityHealth < 0 || facilityHealth > 100 || operationalThreshold < 1 || operationalThreshold > 100 || workers < 0 || fertilityPercent < 0 || fertilityPercent > 100 || growingSeasonStart < 0 || growingSeasonStart > 59 || growingSeasonEnd < 0 || growingSeasonEnd > 59 || soilCapacity < 0 || oreDeposit < 0 || periodCapacity < 0) throw new ArgumentOutOfRangeException("configuration");
            SiteId = siteId; Specialization = specialization; FacilityId = facilityId; FacilityHealth = facilityHealth; OperationalThreshold = operationalThreshold; Workers = workers; RequiredResearchId = requiredResearchId;
            FertilityPercent = fertilityPercent; GrowingSeasonStart = growingSeasonStart; GrowingSeasonEnd = growingSeasonEnd; InitialSoilCapacity = SoilRemaining = soilCapacity; InitialDeposit = DepositRemaining = oreDeposit; PeriodCapacity = periodCapacity;
            InitialHealth = facilityHealth; InitialWorkers = workers;
        }
        internal int InitialHealth, InitialWorkers;
        internal static void Name(string s) { if (String.IsNullOrWhiteSpace(s)) throw new ArgumentException("A nonempty identifier is required."); XmlConvert.VerifyXmlChars(s); }
        public int StockQuantity(string itemId) { Name(itemId); int value; return Stock.TryGetValue(itemId, out value) ? value : 0; }
        public int ProducedQuantity(string itemId) { Name(itemId); int value; return Outputs.TryGetValue(itemId, out value) ? value : 0; }
        public ReadOnlyCollection<DelegatedSiteProductionReceipt> ReadReceipts() { List<DelegatedSiteProductionReceipt> r = new List<DelegatedSiteProductionReceipt>(Receipts.Values); r.Sort(delegate(DelegatedSiteProductionReceipt a, DelegatedSiteProductionReceipt b) { return StringComparer.Ordinal.Compare(a.CauseKey, b.CauseKey); }); return r.AsReadOnly(); }
        public string StateDigest { get { return DelegatedSiteSpecializationXmlCodec.StateDigest(this); } }
        private bool Seen(SpecializationEvent e)
        {
            Name(e.Cause); SpecializationEvent old;
            if (!Causes.TryGetValue(e.Cause, out old)) return false;
            if (old.Kind != e.Kind || old.Item != e.Item || old.Amount != e.Amount || old.Extra != e.Extra || old.Period != e.Period) throw new InvalidOperationException("Cause key already used for a different operation.");
            return true;
        }
        private void Record(SpecializationEvent e) { Causes.Add(e.Cause, e); Events.Add(e); }
        public void AddPhysicalStock(string causeKey, string itemId, int quantity)
        {
            Name(itemId); if (quantity <= 0) throw new ArgumentOutOfRangeException("quantity");
            SpecializationEvent e = new SpecializationEvent { Kind = "stock", Cause = causeKey, Item = itemId, Amount = quantity };
            if (Seen(e)) return; int next = checked(StockQuantity(itemId) + quantity); Stock[itemId] = next; Record(e);
        }
        public void AssignWorkers(string causeKey, int workers)
        {
            if (workers < 0) throw new ArgumentOutOfRangeException("workers");
            SpecializationEvent e = new SpecializationEvent { Kind = "workers", Cause = causeKey, Item = "", Amount = workers };
            if (Seen(e)) return; Workers = workers; Record(e);
        }
        public void ApplyFacilityDamage(string causeKey, int damage)
        {
            if (damage <= 0) throw new ArgumentOutOfRangeException("damage");
            SpecializationEvent e = new SpecializationEvent { Kind = "damage", Cause = causeKey, Item = "", Amount = damage };
            if (Seen(e)) return; FacilityHealth = Math.Max(0, FacilityHealth - damage); FacilityNeedsRepair = true; Record(e);
        }
        // One physical repair-material unit restores one health point; no material is consumed at full health.
        public void RepairFacility(string causeKey, int amount)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException("amount");
            SpecializationEvent e = new SpecializationEvent { Kind = "repair", Cause = causeKey, Item = "", Amount = amount };
            if (Seen(e)) return; if (amount > 100 - FacilityHealth || StockQuantity(RepairMaterials) < amount) throw new InvalidOperationException("Insufficient damage or repair materials.");
            Stock[RepairMaterials] -= amount; FacilityHealth += amount; if (FacilityHealth >= OperationalThreshold) FacilityNeedsRepair = false; Record(e);
        }
        // quantity is input units; output is fixed by the specialization. Research is always supplied by the caller's shared player set.
        // Agricultural work consumes seeds and soil; mining consumes deposit; trade consumes stock and tariff;
        // rest consumes rations. The receipt represents physical output transferred out of local stock.
        public DelegatedSiteProductionReceipt CompleteJob(string causeKey, string itemId, int quantity, int seasonDay, long period, ISet<string> sharedPlayerResearch)
        {
            return Complete(causeKey, itemId, quantity, seasonDay, period, sharedPlayerResearch, false);
        }
        internal DelegatedSiteProductionReceipt Complete(string causeKey, string itemId, int quantity, int seasonDay, long period, ISet<string> research, bool replay)
        {
            Name(itemId); if (quantity <= 0 || seasonDay < 0 || seasonDay > 59 || period < 0) throw new ArgumentOutOfRangeException("job");
            SpecializationEvent e = new SpecializationEvent { Kind = "job", Cause = causeKey, Item = itemId, Amount = quantity, Extra = seasonDay, Period = period };
            if (Seen(e)) return Receipts[causeKey];
            if (!replay && (research == null || !research.Contains(RequiredResearchId))) throw new InvalidOperationException("Shared player research is missing.");
            if (FacilityNeedsRepair || FacilityHealth < OperationalThreshold || Workers <= 0 || quantity > Workers) throw new InvalidOperationException("Facility or assigned workers cannot perform this job.");
            string output; int outputQuantity = quantity; int used = 0;
            if (Specialization == DelegatedSiteSpecialization.AgriculturalVillage)
            {
                if (itemId != Seeds || StockQuantity(Seeds) < quantity || SoilRemaining < quantity || FertilityPercent == 0 || !(GrowingSeasonStart <= GrowingSeasonEnd ? seasonDay >= GrowingSeasonStart && seasonDay <= GrowingSeasonEnd : seasonDay >= GrowingSeasonStart || seasonDay <= GrowingSeasonEnd)) throw new InvalidOperationException("Crop prerequisites are missing.");
                outputQuantity = checked((int)((long)quantity * FertilityPercent / 100)); if (outputQuantity == 0) throw new InvalidOperationException("Insufficient fertility for an output unit."); output = Crops;
            }
            else if (Specialization == DelegatedSiteSpecialization.MiningOutpost)
            {
                if (itemId != Ore || DepositRemaining < quantity) throw new InvalidOperationException("Ore deposit exhausted or item invalid."); output = Ore;
            }
            else
            {
                PeriodUse.TryGetValue(period, out used); if (quantity > PeriodCapacity - used) throw new InvalidOperationException("Period throughput or bunk capacity exceeded.");
                if (StockQuantity(itemId) < quantity) throw new InvalidOperationException("Insufficient local physical stock.");
                if (Specialization == DelegatedSiteSpecialization.TradingPost) { if (itemId == Tariff || StockQuantity(Tariff) < quantity) throw new InvalidOperationException("Insufficient physical tariff."); output = itemId; }
                else { if (itemId != Rations) throw new InvalidOperationException("Waystations require rations."); output = Rations; }
            }
            int outputTotal = checked(ProducedQuantity(output) + outputQuantity);
            DelegatedSiteProductionReceipt receipt = new DelegatedSiteProductionReceipt { CauseKey = causeKey, OutputId = "output-" + DelegatedSiteSpecializationXmlCodec.Hash(SiteId.Length.ToString(CultureInfo.InvariantCulture) + ":" + SiteId + causeKey), ItemId = output, Quantity = outputQuantity, HolderId = SiteId };
            if (Specialization == DelegatedSiteSpecialization.AgriculturalVillage) { Stock[Seeds] -= quantity; SoilRemaining -= quantity; }
            else if (Specialization == DelegatedSiteSpecialization.MiningOutpost) DepositRemaining -= quantity;
            else { Stock[itemId] -= quantity; if (Specialization == DelegatedSiteSpecialization.TradingPost) Stock[Tariff] -= quantity; PeriodUse[period] = checked(used + quantity); }
            Outputs[output] = outputTotal; Receipts.Add(causeKey, receipt); Record(e); return receipt;
        }
        // Reconstruct every debit and receipt from the immutable event history and compare
        // all live balances. This verifies the model ledger, not external game inventory.
        public bool VerifyConservation()
        {
            try
            {
                DelegatedSiteSpecializationModel other = DelegatedSiteSpecializationXmlCodec.Deserialize(DelegatedSiteSpecializationXmlCodec.Serialize(this));
                if (FacilityHealth != other.FacilityHealth || FacilityNeedsRepair != other.FacilityNeedsRepair || Workers != other.Workers || SoilRemaining != other.SoilRemaining || DepositRemaining != other.DepositRemaining || Stock.Count != other.Stock.Count || Outputs.Count != other.Outputs.Count || Receipts.Count != other.Receipts.Count || PeriodUse.Count != other.PeriodUse.Count) return false;
                foreach (KeyValuePair<string, int> pair in Stock) { int v; if (!other.Stock.TryGetValue(pair.Key, out v) || v != pair.Value) return false; }
                foreach (KeyValuePair<string, int> pair in Outputs) { int v; if (!other.Outputs.TryGetValue(pair.Key, out v) || v != pair.Value) return false; }
                foreach (KeyValuePair<long, int> pair in PeriodUse) { int v; if (!other.PeriodUse.TryGetValue(pair.Key, out v) || v != pair.Value) return false; }
                foreach (KeyValuePair<string, DelegatedSiteProductionReceipt> pair in Receipts) { DelegatedSiteProductionReceipt r; if (!other.Receipts.TryGetValue(pair.Key, out r) || r.CauseKey != pair.Value.CauseKey || r.OutputId != pair.Value.OutputId || r.ItemId != pair.Value.ItemId || r.Quantity != pair.Value.Quantity || r.HolderId != pair.Value.HolderId) return false; }
                return true;
            }
            catch (Exception) { return false; }
        }
    }

    public static class DelegatedSiteSpecializationXmlCodec
    {
        private static readonly CultureInfo C = CultureInfo.InvariantCulture;
        internal static string Hash(string text) { using (SHA256 sha = SHA256.Create()) { byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text)); StringBuilder b = new StringBuilder(); foreach (byte x in bytes) b.Append(x.ToString("x2", C)); return b.ToString(); } }
        private static string N(long n) { return n.ToString(C); }
        private static void A(XmlWriter w, string name, string value) { w.WriteAttributeString(name, value); }
        private static string Payload(DelegatedSiteSpecializationModel m)
        {
            if (m == null) throw new ArgumentNullException("model"); StringBuilder b = new StringBuilder();
            XmlWriterSettings s = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.Entitize };
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("site"); A(w,"version","1"); A(w,"id",m.SiteId); A(w,"specialization",N((int)m.Specialization)); A(w,"facility",m.FacilityId); A(w,"health",N(m.InitialHealth)); A(w,"threshold",N(m.OperationalThreshold)); A(w,"workers",N(m.InitialWorkers)); A(w,"research",m.RequiredResearchId); A(w,"fertility",N(m.FertilityPercent)); A(w,"seasonStart",N(m.GrowingSeasonStart)); A(w,"seasonEnd",N(m.GrowingSeasonEnd)); A(w,"soil",N(m.InitialSoilCapacity)); A(w,"deposit",N(m.InitialDeposit)); A(w,"capacity",N(m.PeriodCapacity));
                foreach (SpecializationEvent e in m.Events) { w.WriteStartElement("event"); A(w,"kind",e.Kind); A(w,"cause",e.Cause); A(w,"item",e.Item); A(w,"amount",N(e.Amount)); A(w,"extra",N(e.Extra)); A(w,"period",N(e.Period)); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string StateDigest(DelegatedSiteSpecializationModel model) { return Hash(Payload(model)); }
        public static string Serialize(DelegatedSiteSpecializationModel model) { string p = Payload(model); return "<specializationState digest=\"" + Hash(p) + "\">" + p + "</specializationState>"; }
        private static string Attr(XmlElement e, string n) { if (!e.HasAttribute(n)) throw new FormatException("Missing attribute " + n); return e.GetAttribute(n); }
        private static int I(XmlElement e, string n) { return Int32.Parse(Attr(e,n), NumberStyles.None, C); }
        private static long L(XmlElement e, string n) { return Int64.Parse(Attr(e,n), NumberStyles.None, C); }
        public static DelegatedSiteSpecializationModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 10000000 };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "specializationState" || root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid state root.");
            XmlElement site = (XmlElement)root.FirstChild; if (site.Name != "site" || Attr(site,"version") != "1") throw new FormatException("Unsupported state.");
            DelegatedSiteSpecializationModel m = new DelegatedSiteSpecializationModel(Attr(site,"id"), (DelegatedSiteSpecialization)I(site,"specialization"), Attr(site,"facility"), I(site,"health"), I(site,"threshold"), I(site,"workers"), Attr(site,"research"), I(site,"fertility"), I(site,"seasonStart"), I(site,"seasonEnd"), I(site,"soil"), I(site,"deposit"), I(site,"capacity"));
            foreach (XmlNode node in site.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.Name != "event" || e.HasChildNodes) throw new FormatException("Invalid event.");
                string kind = Attr(e,"kind"), cause = Attr(e,"cause"), item = Attr(e,"item"); int amount = I(e,"amount"), extra = I(e,"extra"); long period = L(e,"period");
                if (m.Causes.ContainsKey(cause)) throw new FormatException("Duplicate cause.");
                if (kind == "stock") m.AddPhysicalStock(cause,item,amount);
                else if (kind == "workers") m.AssignWorkers(cause,amount);
                else if (kind == "damage") m.ApplyFacilityDamage(cause,amount);
                else if (kind == "repair") m.RepairFacility(cause,amount);
                else if (kind == "job") m.Complete(cause,item,amount,extra,period,null,true);
                else throw new FormatException("Unknown event.");
            }
            if (!String.Equals(Serialize(m), xml, StringComparison.Ordinal)) throw new FormatException("Noncanonical, inconsistent, or tampered state.");
            return m;
        }
    }
}
