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
    [Flags]
    public enum RegressionDlc { None = 0, Royalty = 1, Ideology = 2, Biotech = 4, Odyssey = 8 }

    public sealed class RegressionFuzzCase
    {
        public int Seed { get; internal set; }
        public int Route { get; internal set; }
        public RegressionDlc Dlcs { get; internal set; }
        public int Years { get; internal set; }
        public int Violations { get; internal set; }
        public bool ContinuationMatches { get; internal set; }
        public string FinalDigest { get; internal set; }
    }

    public sealed class RegressionFuzzReport
    {
        internal readonly List<RegressionFuzzCase> CasesInternal = new List<RegressionFuzzCase>();
        public ReadOnlyCollection<RegressionFuzzCase> Cases { get { return CasesInternal.AsReadOnly(); } }
        public string StateDigest { get { return RegressionFuzzReportXmlCodec.Digest(this); } }
        public bool Passed { get { if (CasesInternal.Count == 0) return false; foreach (RegressionFuzzCase c in CasesInternal) if (c.Violations != 0 || !c.ContinuationMatches) return false; return true; } }
    }

    // Offline synthetic inputs exercise independent pure models, not native game integration.
    public static class MultiYearRegressionFuzzModel
    {
        private static readonly string[] Nations = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly ReadOnlyCollection<StartRouteDefinition> Routes = InheritanceStartRoutes.CreateStandardEight();
        private static readonly ReadOnlyCollection<CultureContentItem> Items = SixCultureContentCatalogue.CreateStandard60();
        private sealed class State
        {
            internal int Seed, Route, Mask, Years, Step, Errors, Casualties;
            internal uint Random;
            internal CultureTradeEconomyEngine Trade;
            internal NationMilitaryAndReinforcementModel Military;
            internal CitySiegeEvacuationAndRebuildModel Siege;
            internal ReductionSwarmFrontlineModel Swarm;
            internal SixNationTreatyAndCouncilModel Council;
            internal SpentWitnessRetirementEngine Witness;
            internal DlcProgressionEngine Progression;
        }
        private static string N(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static uint Next(State s) { unchecked { s.Random = s.Random * 1664525u + 1013904223u; return s.Random; } }
        private static int Pick(State s, int n) { return (int)(Next(s) % (uint)n); }
        private static void Check(State s, bool ok) { if (!ok) s.Errors++; }
        private static State Create(int seed, int route, int mask, int years)
        {
            State s = new State(); s.Seed = seed; s.Route = route; s.Mask = mask; s.Years = years;
            unchecked { s.Random = (uint)seed ^ ((uint)route * 2654435761u) ^ ((uint)mask * 2246822519u); }
            s.Trade = new CultureTradeEconomyEngine("city", Nations[route % 6], 4, 1000000);
            s.Military = new NationMilitaryAndReinforcementModel(); s.Military.AddCity("city", MilitaryDoctrine.Forge, 4, 0);
            int roster = Routes[route].TotalColonists;
            s.Siege = new CitySiegeEvacuationAndRebuildModel(); s.Siege.AddCity("city", Nations[0], 4, 1000 + roster); s.Siege.AddCity("refuge", Nations[1], 1, 1000);
            s.Siege.BeginSiege("city", SiegeAttackerKind.HostileNation, Nations[1], 30, 20, 90, 80, 10);
            s.Swarm = new ReductionSwarmFrontlineModel(); for (int i = 0; i < years * 2; i++) s.Swarm.AddNode(i, 100, 100, 100);
            s.Council = new SixNationTreatyAndCouncilModel(Nations); s.Council.SetRelations(Nations[0], Nations[1], 80, 80, 0);
            for (int i = 2; i < Nations.Length; i++) s.Council.SetRelations(Nations[i], Nations[1], Pick(s, 201) - 100, Pick(s, 201) - 100, 0);
            s.Progression = new DlcProgressionEngine("fuzz");
            s.Witness = new SpentWitnessRetirementEngine("fuzz", CoreSchemaMigrationVersion.Core8Retirement, 4);
            for (int i = 0; i < 4; i++) {
                string x = N(i); s.Witness.RegisterWitness(new SpentFoodWitnessEntry("row" + x, "ration" + x, "first" + x, "second" + x, "identity" + x, i, "food" + x, "thing" + x, 1, "Meal", "", 100, 0.5f, SpentWitnessSourceStage.Committed, true, true, false));
            }
            for (int i = 1; i < 4; i++) {
                string x = N(i), batch = "batch" + x, row = "row" + x;
                s.Witness.PrepareBatch(batch, "actor", "prepare" + x, new string[] { row }, i * 3);
                Dictionary<string, DestroyObservationOutcome> outcomes = new Dictionary<string, DestroyObservationOutcome>();
                outcomes.Add(row, i == 3 ? DestroyObservationOutcome.MissingAfterCallbackException : DestroyObservationOutcome.VerifiedDestroyedAndRemoved);
                Dictionary<string, string> details = new Dictionary<string, string>(); if (i == 3) details.Add(row, "missing");
                s.Witness.RecordDestroyObservationsAndAdvance(batch, "actor", "apply" + x, outcomes, details, i * 3 + 1);
                if (i == 2) s.Witness.CommitBatch(batch, "actor", "commit" + x, i * 3 + 2);
            }
            return s;
        }
        private static void Advance(State s)
        {
            int step = s.Step++, day = step * 183 + 1; string id = N(step);
            List<SupportedDlcKind> active = new List<SupportedDlcKind>(); for (int i = 0; i < 4; i++) if ((s.Mask & (1 << i)) != 0) active.Add((SupportedDlcKind)i);
            foreach (DlcMilestoneDefinition milestone in s.Progression.GetAvailableMilestones(active)) Check(s, active.Contains(milestone.Dlc));
            if (step == 0) foreach (SupportedDlcKind dlc in active) s.Progression.CompleteMilestone("dlc" + N((int)dlc), "INH_DLC_" + dlc.ToString() + "_1", "actor", active, day);
            Check(s, s.Progression.ReadCompletions().Count == active.Count);
            int scarcity = 100 + Pick(s, 201); s.Trade.SetMarket(DiplomacyStance.Neutral, 80, CityGovernanceStatus.Normal, false, scarcity);
            string item = Items[Pick(s, Items.Count)].DefName;
            CultureTradeQuote quote = s.Trade.Quote(item); Check(s, quote.PlayerSellPrice < quote.PlayerBuyPrice);
            long paid = s.Trade.Buy(item, 1, "buy" + id); CultureTradeQuote after = s.Trade.Quote(item); long received = s.Trade.Sell(item, 1, "sell" + id);
            Check(s, paid == quote.PlayerBuyPrice && received == after.PlayerSellPrice && received < paid);
            int initial = s.Military.City("city").Garrison.Total; int sent = 1 + Pick(s, 2);
            s.Military.Prepare("d" + id, "city", MilitaryDoctrine.Starmound, new MilitaryForce(sent, 0, 0, 0, 0), true, s.Council.Relation(Nations[0], Nations[1]), s.Council.AtWar(Nations[0], Nations[1]), day);
            ReinforcementDispatch d = s.Military.Dispatch("d" + id); Check(s, initial == s.Military.City("city").Garrison.Total + d.Survivors.Total);
            s.Military.Advance(d.Id, ReinforcementPhase.EnRoute, day); s.Military.Advance(d.Id, ReinforcementPhase.Deployed, day);
            if (sent > 1 && Pick(s, 2) == 0) { s.Military.BattleCasualties(d.Id, new MilitaryForce(1, 0, 0, 0, 0), day); s.Casualties++; }
            Check(s, initial == s.Military.City("city").Garrison.Total + d.Survivors.Total + d.Casualties.Total);
            s.Military.Advance(d.Id, ReinforcementPhase.Returned, day); Check(s, s.Military.City("city").Garrison.Total + d.Casualties.Total == initial);
            if (d.Casualties.Total > 0) s.Military.Replenish("city", d.Casualties, day);
            Check(s, s.Military.City("city").Garrison.Total == s.Military.City("city").Capacity.Total);
            int population = 2000 + Routes[s.Route].TotalColonists;
            s.Siege.DispatchConvoy("v" + id, "city", "refuge", 1 + Pick(s, 5)); Check(s, s.Siege.TotalPopulation == population); s.Siege.ArriveConvoy("v" + id); Check(s, s.Siege.TotalPopulation == population);
            s.Swarm.PreparePurification("p" + id, step, PurificationForce.Player, "repeated", 1); PurificationOperation operation = s.Swarm.Execute("p" + id);
            Check(s, operation.AppliedResistancePercent >= 0 && operation.AppliedResistancePercent <= 35 && operation.AppliedResistancePercent == Math.Min(step * 5, 35));
            s.Council.SignTreaty(Nations[0], Nations[1], TreatyKind.TradePact, 30, day);
            int activeTreaties = 0; foreach (TreatyRecord treaty in s.Council.Treaties) if (treaty.IsActive(day)) { activeTreaties++; Check(s, !s.Council.AtWar(treaty.NationA, treaty.NationB)); } Check(s, activeTreaties == 1);
            bool blocked = false; try { s.Council.SetWar(Nations[0], Nations[1], true, day); } catch (InvalidOperationException) { blocked = true; } Check(s, blocked && !s.Council.AtWar(Nations[0], Nations[1]));
            Dictionary<string, int> occupied = new Dictionary<string, int>(); foreach (string nation in Nations) occupied.Add(nation, Pick(s, 3));
            CouncilResult result = s.Council.Propose(CouncilResolution.JointDefense, Nations[0], Nations[1], Pick(s, 1001), occupied, day);
            int yes = 0, no = 0, abstain = 0; foreach (string nation in Nations) { CouncilVote v = result.VoteOf(nation); if (v == CouncilVote.Yes) yes++; else if (v == CouncilVote.No) no++; else if (v == CouncilVote.Abstain) abstain++; else Check(s, false); }
            Check(s, yes == result.Yes && no == result.No && abstain == result.Abstain && yes + no + abstain == 6 && result.Passed == (yes + no >= 4 && yes > no));
            SpentWitnessConservationReport audit = s.Witness.AuditConservation(new string[] { "thing0" });
            Check(s, audit.IsBalanced && audit.TotalCommittedCount == audit.LiveCount + audit.AppliedPendingCommitCount + audit.CertifiedDisposedCount + audit.UnresolvedCount && audit.LiveCount == 1 && audit.AppliedPendingCommitCount == 1 && audit.CertifiedDisposedCount == 1 && audit.UnresolvedCount == 1);
        }
        private static string[] SaveParts(State s)
        {
            return new string[] { N(s.Seed), N(s.Route), N(s.Mask), N(s.Years), N(s.Step), N(s.Errors), N(s.Casualties), s.Random.ToString(CultureInfo.InvariantCulture), CultureTradeEconomyXmlCodec.Write(s.Trade), NationMilitaryXmlCodec.Serialize(s.Military), CitySiegeRebuildXmlCodec.Serialize(s.Siege), ReductionSwarmFrontlineXmlCodec.Write(s.Swarm), SixNationTreatyCouncilXmlCodec.Serialize(s.Council), SpentWitnessRetirementXmlCodec.ExportXml(s.Witness), DlcProgressionXmlCodec.Serialize(s.Progression) };
        }
        private static string HashParts(string[] parts)
        {
            StringBuilder b = new StringBuilder(); foreach (string p in parts) b.Append(Encoding.UTF8.GetByteCount(p).ToString(CultureInfo.InvariantCulture)).Append(':').Append(p); return RegressionFuzzReportXmlCodec.Hash(b.ToString());
        }
        private static string SaveXml(State state)
        {
            StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true })) {
                w.WriteStartElement("snapshot"); w.WriteAttributeString("version", "1");
                foreach (string part in SaveParts(state)) w.WriteElementString("part", part);
                w.WriteEndElement();
            }
            return b.ToString();
        }
        private static State Reload(State old)
        {
            // The wrapper carries the counters, PRNG state, and all domain XML through a real XML round-trip.
            string xml = SaveXml(old); XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null })) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "snapshot" || root.GetAttribute("version") != "1" || root.ChildNodes.Count != 15) throw new FormatException("Invalid snapshot");
            string[] p = new string[15]; for (int i = 0; i < p.Length; i++) { XmlElement part = root.ChildNodes[i] as XmlElement; if (part == null || part.Name != "part") throw new FormatException("Invalid snapshot part"); p[i] = part.InnerText; }
            State s = new State();
            s.Seed = Int32.Parse(p[0], CultureInfo.InvariantCulture); s.Route = Int32.Parse(p[1], CultureInfo.InvariantCulture); s.Mask = Int32.Parse(p[2], CultureInfo.InvariantCulture); s.Years = Int32.Parse(p[3], CultureInfo.InvariantCulture); s.Step = Int32.Parse(p[4], CultureInfo.InvariantCulture); s.Errors = Int32.Parse(p[5], CultureInfo.InvariantCulture); s.Casualties = Int32.Parse(p[6], CultureInfo.InvariantCulture); s.Random = UInt32.Parse(p[7], CultureInfo.InvariantCulture);
            s.Trade = CultureTradeEconomyXmlCodec.Read(p[8]); s.Military = NationMilitaryXmlCodec.Deserialize(p[9]); s.Siege = CitySiegeRebuildXmlCodec.Deserialize(p[10]); s.Swarm = ReductionSwarmFrontlineXmlCodec.Read(p[11]); s.Council = SixNationTreatyCouncilXmlCodec.Deserialize(p[12]); s.Witness = SpentWitnessRetirementXmlCodec.ImportXml(p[13]); s.Progression = DlcProgressionXmlCodec.Deserialize(p[14], "fuzz"); return s;
        }
        public static RegressionFuzzReport Run(int[] seeds, int[] routes, RegressionDlc[] dlcs, int years)
        {
            if (seeds == null || routes == null || dlcs == null) throw new ArgumentNullException("inputs");
            if (seeds.Length == 0 || routes.Length == 0 || dlcs.Length == 0 || (long)seeds.Length * routes.Length * dlcs.Length > 1024 || years < 2 || years > 10) throw new ArgumentOutOfRangeException("inputs");
            foreach (int route in routes) if (route < 0 || route >= Routes.Count) throw new ArgumentOutOfRangeException("routes");
            foreach (RegressionDlc mask in dlcs) if (((int)mask & ~15) != 0) throw new ArgumentOutOfRangeException("dlcs");
            RegressionFuzzReport report = new RegressionFuzzReport();
            foreach (int seed in seeds) foreach (int route in routes) foreach (RegressionDlc mask in dlcs) {
                State original = Create(seed, route, (int)mask, years); while (original.Step < years) Advance(original);
                string before = HashParts(SaveParts(original)); State resumed = Reload(original); bool same = before == HashParts(SaveParts(resumed));
                while (original.Step < years * 2) { Advance(original); Advance(resumed); }
                string final = HashParts(SaveParts(original)); same = same && final == HashParts(SaveParts(resumed));
                report.CasesInternal.Add(new RegressionFuzzCase { Seed = seed, Route = route, Dlcs = mask, Years = years, Violations = Math.Max(original.Errors, resumed.Errors), ContinuationMatches = same, FinalDigest = final });
            }
            return report;
        }
    }

    public static class RegressionFuzzReportXmlCodec
    {
        internal static string Hash(string text) { using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant(); }
        private static string N(int x) { return x.ToString(CultureInfo.InvariantCulture); }
        private static string Body(RegressionFuzzReport report)
        {
            if (report == null) throw new ArgumentNullException("report"); StringBuilder b = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(b, new XmlWriterSettings { OmitXmlDeclaration = true })) {
                w.WriteStartElement("cases"); w.WriteAttributeString("version", "1");
                foreach (RegressionFuzzCase c in report.Cases) { w.WriteStartElement("case"); w.WriteAttributeString("seed", N(c.Seed)); w.WriteAttributeString("route", N(c.Route)); w.WriteAttributeString("dlcs", N((int)c.Dlcs)); w.WriteAttributeString("years", N(c.Years)); w.WriteAttributeString("violations", N(c.Violations)); w.WriteAttributeString("continuation", c.ContinuationMatches ? "true" : "false"); w.WriteAttributeString("final", c.FinalDigest); w.WriteEndElement(); }
                w.WriteEndElement();
            } return b.ToString();
        }
        public static string Digest(RegressionFuzzReport report) { return Hash(Body(report)); }
        public static string Serialize(RegressionFuzzReport report) { return "<RegressionFuzzReport digest=\"" + Digest(report) + "\">" + Body(report) + "</RegressionFuzzReport>"; }
        private static int Int(string s) { int n; if (!Int32.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n) || N(n) != s) throw new FormatException("Invalid integer"); return n; }
        private static bool Hex(string s) { if (s.Length != 64) return false; foreach (char c in s) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false; return true; }
        private static void Attr(XmlElement e, params string[] names) { if (e.NamespaceURI.Length != 0 || e.Attributes.Count != names.Length) throw new FormatException("Invalid attributes"); foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute"); }
        public static RegressionFuzzReport Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml"); if (xml.Length > 1000000) throw new FormatException("Report too large");
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (XmlReader r = XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 1000000 })) doc.Load(r);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "RegressionFuzzReport" || doc.ChildNodes.Count != 1) throw new FormatException("Invalid root"); Attr(root, "digest");
            if (root.ChildNodes.Count != 1 || !(root.FirstChild is XmlElement)) throw new FormatException("Invalid body"); XmlElement body = (XmlElement)root.FirstChild;
            if (body.Name != "cases") throw new FormatException("Invalid body"); Attr(body, "version"); if (body.GetAttribute("version") != "1") throw new FormatException("Invalid version");
            RegressionFuzzReport report = new RegressionFuzzReport();
            foreach (XmlNode node in body.ChildNodes) {
                XmlElement e = node as XmlElement; if (e == null || e.Name != "case" || e.HasChildNodes || report.CasesInternal.Count >= 1024) throw new FormatException("Invalid case"); Attr(e, "seed", "route", "dlcs", "years", "violations", "continuation", "final");
                int seed = Int(e.GetAttribute("seed")), route = Int(e.GetAttribute("route")), mask = Int(e.GetAttribute("dlcs")), years = Int(e.GetAttribute("years")), errors = Int(e.GetAttribute("violations")); string flag = e.GetAttribute("continuation"), final = e.GetAttribute("final");
                if (route < 0 || route >= 8 || mask < 0 || mask > 15 || years < 2 || years > 10 || errors < 0 || (flag != "true" && flag != "false") || !Hex(final)) throw new FormatException("Invalid case values");
                report.CasesInternal.Add(new RegressionFuzzCase { Seed = seed, Route = route, Dlcs = (RegressionDlc)mask, Years = years, Violations = errors, ContinuationMatches = flag == "true", FinalDigest = final });
            }
            if (report.CasesInternal.Count == 0 || !Hex(root.GetAttribute("digest")) || root.GetAttribute("digest") != Digest(report) || xml != Serialize(report)) throw new FormatException("Invalid digest or noncanonical report"); return report;
        }
    }
}
