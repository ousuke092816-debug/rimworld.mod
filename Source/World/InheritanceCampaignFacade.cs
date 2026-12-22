using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.World
{
    public sealed class CampaignDaySummary
    {
        public int Day { get; private set; }
        public long Tick { get; private set; }
        public TurnSimulationSnapshot StrategicTurn { get; private set; }
        internal CampaignDaySummary(TurnSimulationSnapshot turn)
        { Day = turn.TurnIndex; Tick = turn.Tick; StrategicTurn = turn; }
    }

    public sealed class InheritanceCampaignFacade
    {
        private static readonly string[] Packages = { "ludeon.rimworld.royalty", "ludeon.rimworld.ideology", "ludeon.rimworld.biotech", "ludeon.rimworld.odyssey", "erdelf.humanoidalienraces" };
        private static readonly SupportedDlcKind[] Dlcs = { SupportedDlcKind.Royalty, SupportedDlcKind.Ideology, SupportedDlcKind.Biotech, SupportedDlcKind.Odyssey };
        public string ScopeId { get; private set; }
        public string Seed { get; private set; }
        public StartRouteDefinition StartRoute { get; private set; }
        public ModuleResolutionReport ModuleValidation { get; private set; }
        public WorldDiplomacyAndGrowthEngine World { get; private set; }
        public WorldAiStrategicSimulator Simulator { get; private set; }
        public DlcProgressionEngine Progression { get; private set; }
        public DistrictVisitAndEnvoyEngine Visits { get; private set; }
        public ReadOnlyCollection<SupportedDlcKind> ActiveDlcs { get { return Array.AsReadOnly((SupportedDlcKind[])Dlcs.Clone()); } }
        public ReadOnlyCollection<FactionReplacementRule> ReplacementMatrix { get { return InheritanceFactionReplacementTable.CreateStandardFullMatrix(); } }
        public int CurrentDay { get { return Simulator.CompletedTurns; } }
        public long CurrentTick { get { return Simulator.LastProcessedTick; } }
        public string CampaignDigest { get { return CampaignSnapshotXmlCodec.Digest(this); } }

        public InheritanceCampaignFacade(string scopeId, string seed, string startRouteId)
        {
            WorldDiplomacyAndGrowthEngine.ValidateToken(scopeId, "scopeId");
            WorldDiplomacyAndGrowthEngine.ValidateToken(seed, "seed");
            ScopeId = scopeId; Seed = seed;
            ModuleValidation = InheritanceModuleGraph.Evaluate(InheritanceModuleGraph.CreateStandardManifest(), Packages);
            List<string> active = InheritanceModuleGraph.CreateStandardManifest().Select(x => x.PackageId).Concat(Packages).ToList();
            StartRouteAvailability route = InheritanceStartRoutes.Resolve(InheritanceStartRoutes.CreateStandardEight(), active).FirstOrDefault(x => x.Route.Id == startRouteId);
            if (route == null || !route.IsAvailable) throw new ArgumentException("Unknown or unavailable start route", "startRouteId");
            StartRoute = route.Route;
            List<WorldBaselineNation> nations = new List<WorldBaselineNation>();
            List<WorldBaselineCity> cities = new List<WorldBaselineCity>();
            foreach (NationDoctrineProfile profile in NationDoctrineProfile.CreateDefaultSix())
            {
                string id = profile.CultureKey;
                nations.Add(new WorldBaselineNation(id, id, id, id, id + "-4"));
                for (int level = 1; level <= 4; level++)
                { string city = id + "-" + level.ToString(CultureInfo.InvariantCulture); cities.Add(new WorldBaselineCity(city, city, id, id, level)); }
            }
            World = new WorldDiplomacyAndGrowthEngine(scopeId, 0, nations, cities);
            Simulator = new WorldAiStrategicSimulator(World, seed);
            Progression = new DlcProgressionEngine(scopeId);
            Visits = new DistrictVisitAndEnvoyEngine(scopeId);
            VerifyCampaignConsistency();
        }
        public ReadOnlyCollection<CampaignDaySummary> AdvanceCampaignDays(int days)
        {
            if (days < 0) throw new ArgumentOutOfRangeException("days");
            VerifyCampaignConsistency();
            List<CampaignDaySummary> result = new List<CampaignDaySummary>();
            for (int i = 0; i < days; i++) result.Add(new CampaignDaySummary(Simulator.StepTurn()));
            VerifyCampaignConsistency();
            return result.AsReadOnly();
        }
        public FactionReplacementRule ResolveFaction(string faction, EncounterChannel channel)
        { return InheritanceFactionReplacementTable.Resolve(ReplacementMatrix, faction, channel, new string[] { "royalty", "ideology", "biotech", "odyssey" }); }
        public FactionReplacementRule ResolveFaction(string faction, EncounterChannel channel, DlcEnvironmentSnapshot environment)
        {
            if (environment == null) return ResolveFaction(faction, channel);
            List<string> active = new List<string>();
            foreach (SupportedDlcKind dlc in environment.ActiveSupportedDlcs) active.Add(dlc.ToString().ToLowerInvariant());
            return InheritanceFactionReplacementTable.Resolve(ReplacementMatrix, faction, channel, active);
        }
        public SwarmEncounterPlan PlanSwarmWave(int budgetPoints, string seed)
        { return ReductionSwarmPlanner.BuildEncounter(World.Threat.Phase, budgetPoints, seed); }
        public void VerifyCampaignConsistency()
        { VerifyCampaignConsistency(null, true); }

        // Null preserves the historical full-feature offline model. Callers with
        // runtime information must supply both the DLC snapshot and HAR state.
        public void VerifyCampaignConsistency(DlcEnvironmentSnapshot environment, bool harAvailable = false)
        {
            World.Validate(); Progression.Validate(); Visits.Validate();
            if (World.ScopeId != ScopeId || Progression.ScopeId != ScopeId || Visits.ScopeId != ScopeId || Simulator.Engine != World || Simulator.SimulationSeed != Seed)
                throw new InvalidOperationException("Campaign scope or simulator mismatch");
            ModuleResolutionReport validation = environment == null ? ModuleValidation : ResolveActiveModules(environment, harAvailable);
            if (validation.MissingRequiredByModule.Count != 0 || validation.HasCycle || validation.BoundaryViolations.Count != 0)
                throw new InvalidOperationException("Invalid module dependency graph");
            if (!InheritanceFactionReplacementTable.AuditCoverage(ReplacementMatrix, InheritanceFactionReplacementTable.StandardVanillaFactions).IsComplete)
                throw new InvalidOperationException("Invalid faction replacement matrix");
            if (World.Journal.Any(x => x.Tick > CurrentTick) || Progression.ReadCompletions().Any(x => x.Tick > CurrentTick) || Visits.Journal.Any(x => x.Tick > CurrentTick))
                throw new InvalidOperationException("Subsystem event is ahead of campaign time");
            HashSet<string> nationIds = new HashSet<string>(World.BaselineNations.Select(x => x.NationId), StringComparer.Ordinal);
            HashSet<string> cityIds = new HashSet<string>(World.BaselineCities.Select(x => x.CityId), StringComparer.Ordinal);
            Dictionary<string, VisitOperation> entries = new Dictionary<string, VisitOperation>(StringComparer.Ordinal);
            foreach (VisitOperation visit in Visits.Journal)
            {
                if (visit.Kind == "enter")
                {
                    if (!nationIds.Contains(visit.B) || !nationIds.Contains(visit.C) || !cityIds.Contains(visit.D))
                        throw new InvalidOperationException("Visit refers to an unknown nation or city");
                    entries.Add(visit.Id, visit);
                }
                else if (visit.Kind == "action" && visit.Number >= 2)
                {
                    VisitOperation entry;
                    if (!entries.TryGetValue(visit.A, out entry)) throw new InvalidOperationException("Unknown visit session");
                    int delta = visit.Number == 2 ? 12 : visit.Number == 3 ? 20 : 15;
                    WorldGrowthOperation change = World.Journal.FirstOrDefault(x => x.Cause == "envoy-dip:" + visit.Cause);
                    if (change == null || change.Kind != "diplomacy" || change.Tick != visit.Tick || change.Extra != delta ||
                        !((change.A == entry.B && change.B == entry.C) || (change.A == entry.C && change.B == entry.B)))
                        throw new InvalidOperationException("Envoy action has no matching diplomacy operation");
                }
            }
            if (CurrentTick != checked(World.StartTick + (long)CurrentDay * WorldAiStrategicSimulator.DefaultTurnLengthTicks))
                throw new InvalidOperationException("Campaign time mismatch");
        }
        public static ModuleResolutionReport ResolveActiveModules(DlcEnvironmentSnapshot environment, bool harAvailable)
        {
            if (environment == null) throw new ArgumentNullException("environment");
            HashSet<string> external = new HashSet<string>(StringComparer.Ordinal);
            foreach (SupportedDlcKind dlc in environment.ActiveSupportedDlcs)
                external.Add("ludeon.rimworld." + dlc.ToString().ToLowerInvariant());
            if (harAvailable) external.Add(InheritanceModuleGraph.HarPackageId);
            List<ModuleContractDefinition> enabled = new List<ModuleContractDefinition>();
            foreach (ModuleContractDefinition module in InheritanceModuleGraph.CreateStandardManifest())
            {
                bool available = true;
                foreach (string dependency in module.RequiredDependencies)
                    if ((dependency.StartsWith("ludeon.rimworld.", StringComparison.Ordinal) || dependency == InheritanceModuleGraph.HarPackageId) && !external.Contains(dependency)) available = false;
                if (available) enabled.Add(module);
            }
            return InheritanceModuleGraph.Evaluate(enabled, external);
        }
        internal void RestoreSubsystems(DlcProgressionEngine progression, DistrictVisitAndEnvoyEngine visits)
        { Progression = progression; Visits = visits; }
        internal void ApplyExternal(WorldGrowthOperation o)
        {
            switch (o.Kind)
            {
                case "diplomacy": World.ChangeDiplomacy(o.Cause, o.A, o.B, (DiplomacyStance)o.Number, o.Extra, o.Duration, o.Tick); break;
                case "expire": World.ExpireTruces(o.Cause, o.Tick); break;
                case "level": World.ChangeCityLevel(o.Cause, o.A, o.Number, o.Tick); break;
                case "capture": World.RecordCityCapture(o.Cause, o.A, o.B, o.Tick); break;
                case "evacuate": World.EvacuateCity(o.Cause, o.A, o.Tick); break;
                case "reclaim": World.ReclaimCity(o.Cause, o.A, o.Tick); break;
                case "threat": World.AdvanceReductionThreat(o.Cause, o.Number, o.Tick); break;
                default: throw new FormatException("Unknown world operation");
            }
        }
        internal static InheritanceCampaignFacade Replay(string scope, string seed, string route, int days, WorldDiplomacyAndGrowthEngine saved, bool renew722)
        {
            InheritanceCampaignFacade campaign = new InheritanceCampaignFacade(scope, seed, route);
            campaign.Simulator.Renew722 = renew722;
            List<WorldGrowthOperation> ops = saved.Journal.ToList(); int cursor = 0;
            for (int day = 1; day <= days; day++)
            {
                string marker = "ai:t" + day.ToString(CultureInfo.InvariantCulture) + ":expire";
                while (cursor < ops.Count && ops[cursor].Cause != marker) campaign.ApplyExternal(ops[cursor++]);
                if (cursor == ops.Count) throw new FormatException("Missing AI turn");
                int before = campaign.World.Journal.Count();
                campaign.Simulator.StepTurn();
                List<WorldGrowthOperation> generated = campaign.World.Journal.Skip(before).ToList();
                foreach (WorldGrowthOperation op in generated)
                { if (cursor >= ops.Count || ops[cursor].Digest != op.Digest || ops[cursor].Result != op.Result) throw new FormatException("AI replay mismatch"); cursor++; }
            }
            while (cursor < ops.Count) campaign.ApplyExternal(ops[cursor++]);
            if (WorldDiplomacyXmlCodec.Serialize(campaign.World) != WorldDiplomacyXmlCodec.Serialize(saved)) throw new FormatException("World replay mismatch");
            return campaign;
        }
    }

    public static class CampaignSnapshotXmlCodec
    {
        private static string Encode(string value) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(value)); }
        private static string Decode(string value) { return new UTF8Encoding(false, true).GetString(Convert.FromBase64String(value)); }
        private static string Hash(string value)
        { using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant(); }
        private static string Payload(InheritanceCampaignFacade c, DlcEnvironmentSnapshot environment, bool harAvailable)
        {
            if (environment == null) c.VerifyCampaignConsistency(); else c.VerifyCampaignConsistency(environment, harAvailable);
            string[] fields = { c.ScopeId, c.Seed, c.StartRoute.Id, c.CurrentDay.ToString(CultureInfo.InvariantCulture), WorldDiplomacyXmlCodec.Serialize(c.World), DlcProgressionXmlCodec.Serialize(c.Progression), DistrictVisitXmlCodec.Serialize(c.Visits) };
            if (c.Simulator.Renew722) { Array.Resize(ref fields,8); fields[7] = "renew60"; }
            StringBuilder b = new StringBuilder();
            foreach (string field in fields) { string encoded = Encode(field); b.Append(encoded.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(encoded); }
            return b.ToString();
        }
        public static string Digest(InheritanceCampaignFacade campaign)
        { if (campaign == null) throw new ArgumentNullException("campaign"); return Hash(Payload(campaign, null, true)); }
        public static string Serialize(InheritanceCampaignFacade campaign)
        { return Serialize(campaign, null, true); }
        public static string Serialize(InheritanceCampaignFacade campaign, DlcEnvironmentSnapshot environment, bool harAvailable)
        {
            if (campaign == null) throw new ArgumentNullException("campaign");
            InheritanceCampaignFacade.Replay(campaign.ScopeId, campaign.Seed, campaign.StartRoute.Id, campaign.CurrentDay, campaign.World, campaign.Simulator.Renew722);
            string payload = Payload(campaign, environment, harAvailable);
            return "<CampaignSnapshot version=\"" + (campaign.Simulator.Renew722 ? "2" : "1") + "\" digest=\"" + Hash(payload) + "\">" + Encode(payload) + "</CampaignSnapshot>";
        }
        public static InheritanceCampaignFacade Deserialize(string xml)
        { return Deserialize(xml, null, true); }
        public static InheritanceCampaignFacade Deserialize(string xml, DlcEnvironmentSnapshot environment, bool harAvailable)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "CampaignSnapshot" || root.Attributes.Count != 2 || (root.GetAttribute("version") != "1" && root.GetAttribute("version") != "2") || root.ChildNodes.Count != 1 || root.FirstChild.NodeType != XmlNodeType.Text) throw new FormatException("Invalid campaign snapshot");
            string payload = Decode(root.InnerText);
            if (root.GetAttribute("digest") != Hash(payload)) throw new FormatException("Campaign digest mismatch");
            List<string> fields = new List<string>(); int pos = 0;
            while (pos < payload.Length)
            {
                int colon = payload.IndexOf(':', pos); int length;
                if (colon < 0 || !Int32.TryParse(payload.Substring(pos, colon - pos), NumberStyles.None, CultureInfo.InvariantCulture, out length) || length < 0 || length > payload.Length - colon - 1) throw new FormatException("Invalid campaign field");
                fields.Add(Decode(payload.Substring(colon + 1, length))); pos = colon + 1 + length;
            }
            int days;
            bool renew722 = root.GetAttribute("version") == "2";
            if (fields.Count != (renew722 ? 8 : 7) || (renew722 && fields[7] != "renew60") || !Int32.TryParse(fields[3], NumberStyles.None, CultureInfo.InvariantCulture, out days) || days < 0) throw new FormatException("Invalid campaign data");
            WorldDiplomacyAndGrowthEngine saved = WorldDiplomacyXmlCodec.Deserialize(fields[4], fields[0]);
            InheritanceCampaignFacade campaign = InheritanceCampaignFacade.Replay(fields[0], fields[1], fields[2], days, saved, renew722);
            campaign.RestoreSubsystems(DlcProgressionXmlCodec.Deserialize(fields[5], fields[0]), DistrictVisitXmlCodec.Deserialize(fields[6], fields[0]));
            if (environment == null) campaign.VerifyCampaignConsistency(); else campaign.VerifyCampaignConsistency(environment, harAvailable);
            if (Payload(campaign, environment, harAvailable) != payload) throw new FormatException("Noncanonical campaign snapshot");
            return campaign;
        }
    }
}
