using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.World
{
    public sealed class StressCheckpoint
    {
        public int Day { get; internal set; }
        public int XmlBytes { get; internal set; }
        public int EventCount { get; internal set; }
        public int RetiredWitnesses { get; internal set; }
        public int ConservationViolations { get; internal set; }
        public int AntiArbitrageViolations { get; internal set; }
        public string StateDigest { get; internal set; }
        public bool ContinuationMatches { get; internal set; }
    }

    public sealed class StressRunReport
    {
        internal readonly List<StressCheckpoint> Items = new List<StressCheckpoint>();
        public ReadOnlyCollection<StressCheckpoint> Checkpoints { get { return Items.AsReadOnly(); } }
        public string Digest { get { return StressRunReportXmlCodec.Digest(this); } }
    }

    // Deterministic synthetic scenario. The separate domain models are not a native game integration.
    public static class FullYearCampaignStressModel
    {
        private static readonly string[] Nations = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private sealed class State
        {
            internal InheritanceCampaignFacade Campaign;
            internal CulturalEventDirectorEngine Director;
            internal CultureTradeEconomyEngine Trade;
            internal SixNationTreatyAndCouncilModel Council;
            internal CitySiegeEvacuationAndRebuildModel Siege;
            internal SpentWitnessRetirementEngine Retirement;
            internal int Day, Events, Conservation, Arbitrage;
        }
        private static string Number(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static State NewState()
        {
            State s = new State();
            s.Campaign = new InheritanceCampaignFacade("full-year", "full-year-seed", InheritanceStartRoutes.CreateStandardEight()[0].Id);
            s.Campaign.World.ChangeDiplomacy("initial-ally", "starmound", "irontree", DiplomacyStance.Allied, 40, 0, 0);
            DistrictVisitSessionSnapshot visit = s.Campaign.Visits.EnterCity(s.Campaign.World, "initial-visit", "party", "starmound", "irontree-4", 0);
            s.Campaign.Visits.ExecuteEnvoyAction(s.Campaign.World, "initial-envoy", visit.Id, EnvoyActionKind.NegotiateTradeCharter, CityDistrictKind.MarketSquare, null, 1, 0);
            s.Campaign.Visits.DepartCity("initial-depart", visit.Id, 0);
            s.Campaign.World.AdvanceReductionThreat("initial-threat", 850, 0);
            if (s.Campaign.PlanSwarmWave(1000, "initial-wave").TotalUnits <= 0) throw new InvalidOperationException("Empty swarm plan");
            s.Director = new CulturalEventDirectorEngine(new CulturalEventDirectorConfig(13028, EventDirectorPacingMode.FrontierHard, 2, 10, 4, 2));
            s.Trade = new CultureTradeEconomyEngine("starmound-4", "starmound", 4, 1000000);
            s.Trade.SetMarket(DiplomacyStance.Neutral, 20, CityGovernanceStatus.Normal, false, 100);
            s.Council = new SixNationTreatyAndCouncilModel(Nations);
            s.Council.SetRelations(Nations[0], Nations[1], 80, 80, 0);
            s.Siege = new CitySiegeEvacuationAndRebuildModel();
            s.Siege.AddCity("starmound-4", Nations[0], 4, 1000);
            s.Siege.AddCity("irontree-1", Nations[1], 1, 1000);
            s.Retirement = new SpentWitnessRetirementEngine("full-year", CoreSchemaMigrationVersion.Core8Retirement, 4);
            return s;
        }
        private static void Retire(State s, int day)
        {
            string n = Number(day); List<string> ids = new List<string>();
            Dictionary<string, DestroyObservationOutcome> outcomes = new Dictionary<string, DestroyObservationOutcome>(StringComparer.Ordinal);
            for (int i = 0; i < 4; i++) {
                string id = n + "-" + Number(i), row = "row-" + id;
                s.Retirement.RegisterWitness(new SpentFoodWitnessEntry(row, "ration-" + id, "first-" + id, "second-" + id, "identity-" + id, i, "food-" + id, "thing-" + id, 1, "Meal", "", 100, 0.5f, SpentWitnessSourceStage.Committed, true, true, false));
                ids.Add(row); outcomes.Add(row, DestroyObservationOutcome.VerifiedDestroyedAndRemoved);
            }
            s.Retirement.PrepareBatch("batch-" + n, "stress", "prepare-" + n, ids, day * 3);
            s.Retirement.RecordDestroyObservationsAndAdvance("batch-" + n, "stress", "apply-" + n, outcomes, null, day * 3 + 1);
            s.Retirement.CommitBatch("batch-" + n, "stress", "commit-" + n, day * 3 + 2);
        }
        private static void Step(State s)
        {
            int day = ++s.Day; string n = Number(day);
            s.Campaign.AdvanceCampaignDays(1);
            s.Events += s.Director.EvaluateDay(new CulturalEventTriggerContext(day, Nations, 20, 85, 1, 15, 4, 4)).Count;
            if (day % 5 == 0) s.Trade.RestockAtDay(day);
            if (day % 10 == 0) {
                string item = SixCultureContentCatalogue.CreateStandard60()[(day / 10) % 60].DefName;
                CultureTradeQuote before = s.Trade.Quote(item); long reserve = s.Trade.SilverReserve; int stock = s.Trade.StockOf(item);
                long paid = s.Trade.Buy(item, 1, "buy-" + n);
                if (paid != before.PlayerBuyPrice || s.Trade.SilverReserve != reserve + paid || s.Trade.StockOf(item) != stock - 1) s.Conservation++;
                CultureTradeQuote after = s.Trade.Quote(item);
                if (after.PlayerSellPrice >= before.PlayerBuyPrice || after.PlayerSellPrice * 100 > before.PlayerBuyPrice * 85) s.Arbitrage++;
                reserve = s.Trade.SilverReserve; stock = s.Trade.StockOf(item);
                long received = s.Trade.Sell(item, 1, "sell-" + n);
                if (received != after.PlayerSellPrice || s.Trade.SilverReserve != reserve - received || s.Trade.StockOf(item) != stock + 1) s.Conservation++;
                if (!s.Trade.IsBlueprintUnlocked(item)) s.Trade.PurchaseBlueprint(item, "blueprint-" + n);
            }
            if (day % 30 == 0) {
                s.Council.SignTreaty(Nations[0], Nations[1], TreatyKind.TradePact, 20, day);
                Dictionary<string, int> occupied = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (string nation in Nations) occupied.Add(nation, nation == Nations[0] ? 1 : 0);
                s.Council.Propose(CouncilResolution.JointDefense, Nations[0], Nations[1], 850, occupied, day);
                Retire(s, day);
            }
            if (day % 90 == 0) {
                s.Siege.BeginSiege("starmound-4", SiegeAttackerKind.HostileNation, Nations[1], 30, 20, 90, 80, 10);
                s.Siege.DispatchConvoy("convoy-" + n, "starmound-4", "irontree-1", 10);
                s.Siege.ArriveConvoy("convoy-" + n); s.Siege.CaptureCity("starmound-4", 3); s.Siege.ReclaimCity("starmound-4");
                s.Siege.CreateReconstructionOrder("rebuild-" + n, "starmound-4", 4, 40, 80, 4);
                s.Siege.CompleteReconstructionOrder("rebuild-" + n, 40, 80, 4);
            }
            if (s.Siege.TotalPopulation != 2000 || !s.Retirement.AuditConservation(new string[0]).IsBalanced) s.Conservation++;
        }
        private static string[] Save(State s)
        {
            return new string[] { CampaignSnapshotXmlCodec.Serialize(s.Campaign), CulturalEventDirectorXmlCodec.ExportXml(s.Director), CultureTradeEconomyXmlCodec.Write(s.Trade), SixNationTreatyCouncilXmlCodec.Serialize(s.Council), CitySiegeRebuildXmlCodec.Serialize(s.Siege), SpentWitnessRetirementXmlCodec.ExportXml(s.Retirement) };
        }
        private static State Reload(State old, string[] x)
        {
            State s = new State(); s.Day = old.Day; s.Events = old.Events; s.Conservation = old.Conservation; s.Arbitrage = old.Arbitrage;
            s.Campaign = CampaignSnapshotXmlCodec.Deserialize(x[0]); s.Director = CulturalEventDirectorXmlCodec.ImportXml(x[1]);
            s.Trade = CultureTradeEconomyXmlCodec.Read(x[2]); s.Council = SixNationTreatyCouncilXmlCodec.Deserialize(x[3]);
            s.Siege = CitySiegeRebuildXmlCodec.Deserialize(x[4]); s.Retirement = SpentWitnessRetirementXmlCodec.ImportXml(x[5]); return s;
        }
        private static bool Same(string[] a, string[] b) { for (int i = 0; i < a.Length; i++) if (!String.Equals(a[i], b[i], StringComparison.Ordinal)) return false; return true; }
        private static string HashState(string[] x)
        {
            StringBuilder b = new StringBuilder(); foreach (string part in x) b.Append(Encoding.UTF8.GetByteCount(part).ToString(CultureInfo.InvariantCulture)).Append(':').Append(part);
            return StressRunReportXmlCodec.Hash(b.ToString());
        }
        public static StressRunReport Run()
        {
            StressRunReport report = new StressRunReport(); State uninterrupted = NewState(); State resumed = NewState(); int[] checkpoints = { 60, 180, 365 }; int lastBytes = 0;
            foreach (int day in checkpoints) {
                while (uninterrupted.Day < day) { Step(uninterrupted); Step(resumed); }
                string[] reference = Save(uninterrupted), saved = Save(resumed); bool matches = Same(reference, saved);
                resumed = Reload(resumed, saved); matches = matches && Same(saved, Save(resumed));
                int events = resumed.Events, retired = resumed.Retirement.CompactIndex.Count, conservation = resumed.Conservation, arbitrage = resumed.Arbitrage;
                // The reference stays live; only the comparison branch was restored.
                // Advance both once beyond each checkpoint, including day 365.
                Step(uninterrupted); Step(resumed);
                matches = matches && Same(Save(uninterrupted), Save(resumed)) &&
                    uninterrupted.Events == resumed.Events && uninterrupted.Conservation == resumed.Conservation &&
                    uninterrupted.Arbitrage == resumed.Arbitrage;
                int size = 0; foreach (string part in saved) size = checked(size + Encoding.UTF8.GetByteCount(part));
                if (size > 5000000 || size < lastBytes) throw new InvalidOperationException("XML size budget exceeded or unexpected shrinkage");
                lastBytes = size;
                report.Items.Add(new StressCheckpoint { Day = day, XmlBytes = size, EventCount = events, RetiredWitnesses = retired, ConservationViolations = conservation, AntiArbitrageViolations = arbitrage, StateDigest = HashState(saved), ContinuationMatches = matches });
            }
            return report;
        }
    }

    public static class StressRunReportXmlCodec
    {
        internal static string Hash(string text) { using (SHA256 sha = SHA256.Create()) { byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text)); StringBuilder b = new StringBuilder(); foreach (byte value in bytes) b.Append(value.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); } }
        private static string N(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string Payload(StressRunReport report)
        {
            if (report == null) throw new ArgumentNullException("report");
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false };
            using (XmlWriter w = XmlWriter.Create(b, settings)) {
                w.WriteStartElement("checkpoints"); w.WriteAttributeString("version", "1");
                foreach (StressCheckpoint c in report.Checkpoints) { w.WriteStartElement("checkpoint"); w.WriteAttributeString("day", N(c.Day)); w.WriteAttributeString("bytes", N(c.XmlBytes)); w.WriteAttributeString("events", N(c.EventCount)); w.WriteAttributeString("retired", N(c.RetiredWitnesses)); w.WriteAttributeString("conservation", N(c.ConservationViolations)); w.WriteAttributeString("arbitrage", N(c.AntiArbitrageViolations)); w.WriteAttributeString("state", c.StateDigest); w.WriteAttributeString("continuation", c.ContinuationMatches ? "true" : "false"); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Digest(StressRunReport report) { return Hash(Payload(report)); }
        public static string Serialize(StressRunReport report) { return "<StressRunReport digest=\"" + Digest(report) + "\">" + Payload(report) + "</StressRunReport>"; }
        private static int Int(string text) { int n; if (!Int32.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out n) || N(n) != text) throw new FormatException("Invalid number"); return n; }
        private static void Attr(XmlElement e, params string[] names) { if (e.NamespaceURI.Length != 0 || e.Attributes.Count != names.Length) throw new FormatException("Invalid attributes"); foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute"); }
        public static StressRunReport Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            XmlDocument d = new XmlDocument(); d.XmlResolver = null; using (XmlReader r = XmlReader.Create(new StringReader(xml), settings)) d.Load(r);
            if (d.ChildNodes.Count != 1) throw new FormatException("Unexpected document content");
            XmlElement root = d.DocumentElement; if (root == null || root.Name != "StressRunReport") throw new FormatException("Invalid root"); Attr(root, "digest");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid payload");
            XmlElement payload = (XmlElement)root.FirstChild; if (payload.Name != "checkpoints") throw new FormatException("Invalid payload"); Attr(payload, "version"); if (payload.GetAttribute("version") != "1") throw new FormatException("Invalid version");
            StressRunReport report = new StressRunReport(); int[] days = { 60, 180, 365 }; int i = 0, priorBytes = 0;
            foreach (XmlNode node in payload.ChildNodes) {
                XmlElement e = node as XmlElement; if (e == null || e.Name != "checkpoint" || e.HasChildNodes || i >= days.Length) throw new FormatException("Invalid checkpoint");
                Attr(e, "day", "bytes", "events", "retired", "conservation", "arbitrage", "state", "continuation");
                StressCheckpoint c = new StressCheckpoint { Day = Int(e.GetAttribute("day")), XmlBytes = Int(e.GetAttribute("bytes")), EventCount = Int(e.GetAttribute("events")), RetiredWitnesses = Int(e.GetAttribute("retired")), ConservationViolations = Int(e.GetAttribute("conservation")), AntiArbitrageViolations = Int(e.GetAttribute("arbitrage")), StateDigest = e.GetAttribute("state") };
                string flag = e.GetAttribute("continuation"); if (flag != "true" && flag != "false") throw new FormatException("Invalid flag"); c.ContinuationMatches = flag == "true";
                if (c.Day != days[i++] || c.XmlBytes < priorBytes || c.XmlBytes > 5000000 || c.StateDigest.Length != 64) throw new FormatException("Invalid checkpoint values");
                foreach (char ch in c.StateDigest) if (!((ch >= '0' && ch <= '9') || (ch >= 'a' && ch <= 'f'))) throw new FormatException("Invalid digest"); priorBytes = c.XmlBytes; report.Items.Add(c);
            }
            if (i != days.Length || root.GetAttribute("digest") != Digest(report)) throw new FormatException("Invalid report digest or checkpoint count"); return report;
        }
    }
}
