using System;
using Inheritance.Core;
using RimWorld.Planet;
using Verse;

namespace Inheritance.World
{
    // Opt-in: callers supply the campaign, director, scheduler and live adapters.
    // The independent campaign is not the legacy WorldStateComponent ledger.
    public sealed class RimWorld17InheritanceRuntimeHost : WorldComponent
    {
        private bool enabled;
        private bool exposing;
        private string schedulerXml;
        private string campaignXml;
        private string directorXml;
        private string faultDiagnostic;
        private bool ambiguousSnapshot;

        private static bool AmbiguousSnapshot(System.Xml.XmlNode parent)
        {
            if (parent == null) return true;
            var keys = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
            foreach (System.Xml.XmlNode child in parent.ChildNodes)
            {
                if (child.NodeType != System.Xml.XmlNodeType.Element ||
                    !child.LocalName.StartsWith("inheritanceRuntime", StringComparison.Ordinal)) continue;
                if (child.NamespaceURI.Length != 0 || !keys.Add(child.Name) || child.SelectSingleNode("*") != null) return true;
                switch (child.Name)
                {
                    case "inheritanceRuntimeEnabled":
                        bool flag;
                        if (!Boolean.TryParse(child.InnerText, out flag)) return true;
                        break;
                    case "inheritanceRuntimeScheduler":
                    case "inheritanceRuntimeCampaign":
                    case "inheritanceRuntimeDirector":
                    case "inheritanceRuntimeFault":
                        break;
                    default: return true;
                }
                System.Xml.XmlAttribute nil = child.Attributes["IsNull"];
                if (nil != null)
                {
                    bool isNull;
                    if (!Boolean.TryParse(nil.Value, out isNull) || (isNull && child.InnerText.Length != 0)) return true;
                }
            }
            return false;
        }
        private readonly Action<long>[] handlers = new Action<long>[5];
        // Set by the bootstrap before loading a world. The callback must bind to the
        // newly restored campaign and director, not to objects from an old world.
        public static Action<RuntimeTickSchedulerEngine, InheritanceCampaignFacade, CulturalEventDirectorEngine> RestoreHandlers { get; set; }
        public RuntimeTickSchedulerEngine Scheduler { get; private set; }
        public InheritanceCampaignFacade Campaign { get; private set; }
        public CulturalEventDirectorEngine Director { get; private set; }
        public string LoadError { get; private set; }
        public bool IsFaulted { get { return LoadError != null; } }
        public bool IsEnabled { get { return enabled && !IsFaulted; } }

        public RimWorld17InheritanceRuntimeHost(RimWorld.Planet.World world) : base(world) { }
        private static void VerifyCampaign(InheritanceCampaignFacade campaign)
        {
            if (RimWorld17CrossModBridgeHub.HasDlcSnapshotProvider)
                campaign.VerifyCampaignConsistency(RimWorld17CrossModBridgeHub.GetCurrentDlcSnapshot(), RimWorld17CrossModBridgeHub.IsHarActive());
            else
                campaign.VerifyCampaignConsistency();
        }
        public void Initialize(RuntimeTickSchedulerEngine scheduler, InheritanceCampaignFacade campaign, CulturalEventDirectorEngine director)
        {
            if (enabled || IsFaulted || exposing || Scribe.mode != LoadSaveMode.Inactive) throw new InvalidOperationException("Runtime host cannot be initialized now.");
            if (scheduler == null || campaign == null || director == null) throw new ArgumentNullException("runtime");
            if (scheduler.IsTickInProgress || scheduler.IsSavingInProgress || !director.VerifyIntegrity()) throw new InvalidOperationException("Invalid runtime state.");
            VerifyCampaign(campaign); Scheduler = scheduler; Campaign = campaign; Director = director; enabled = true;
            RememberHandlers(scheduler);
        }
        private void RememberHandlers(RuntimeTickSchedulerEngine scheduler)
        { for (int i = 0; i < handlers.Length; i++) handlers[i] = scheduler.GetHandler((RuntimeTickSubsystem)i); }
        public override void WorldComponentTick()
        {
            if (!IsEnabled || exposing || Scribe.mode != LoadSaveMode.Inactive || Scheduler == null || Find.TickManager == null) return;
            try { Scheduler.Tick(Find.TickManager.TicksGame); }
            catch (Exception ex) { LoadError = "Runtime scheduler failed: " + ex.Message; Log.Error("[Inheritance] " + LoadError); }
        }
        public override void ExposeData()
        {
            if (exposing) throw new InvalidOperationException("Reentrant runtime persistence.");
            exposing = true; RuntimeTickSchedulerEngine locked = null;
            try {
                if (Scheduler != null && !IsFaulted) { Scheduler.BeginSaving(); locked = Scheduler; }
                base.ExposeData();
                if (Scribe.mode == LoadSaveMode.LoadingVars)
                {
                    ambiguousSnapshot = AmbiguousSnapshot(Scribe.loader == null ? null : Scribe.loader.curXmlParent);
                    if (ambiguousSnapshot)
                    {
                        Scheduler = null; Campaign = null; Director = null;
                        LoadError = "Ambiguous runtime snapshot. Keep the original save.";
                        Log.Error("[Inheritance] " + LoadError);
                    }
                }
                if (ambiguousSnapshot)
                {
                    if (Scribe.mode == LoadSaveMode.Saving) throw new InvalidOperationException(LoadError);
                    return;
                }
                if (Scribe.mode == LoadSaveMode.Saving) {
                    if (IsFaulted) {
                        // The exception text may contain characters illegal in save XML.
                        if (faultDiagnostic == null) faultDiagnostic = "Runtime host faulted; see the game log.";
                        Log.Error("[Inheritance] Saving faulted runtime host with its last snapshot: " + LoadError);
                    } else if (enabled) {
                        if (Scheduler == null || Campaign == null || Director == null || !Director.VerifyIntegrity()) throw new InvalidOperationException("Runtime state is inconsistent.");
                        VerifyCampaign(Campaign);
                        string nextSchedulerXml = RuntimeTickSchedulerXmlCodec.Serialize(Scheduler);
                        string nextCampaignXml = RimWorld17CrossModBridgeHub.HasDlcSnapshotProvider
                            ? CampaignSnapshotXmlCodec.Serialize(Campaign, RimWorld17CrossModBridgeHub.GetCurrentDlcSnapshot(), RimWorld17CrossModBridgeHub.IsHarActive())
                            : CampaignSnapshotXmlCodec.Serialize(Campaign);
                        string nextDirectorXml = CulturalEventDirectorXmlCodec.ExportXml(Director);
                        schedulerXml = nextSchedulerXml; campaignXml = nextCampaignXml; directorXml = nextDirectorXml; faultDiagnostic = null;
                    }
                }
                Scribe_Values.Look(ref enabled, "inheritanceRuntimeEnabled", false, true);
                Scribe_Values.Look(ref schedulerXml, "inheritanceRuntimeScheduler", null, true);
                Scribe_Values.Look(ref campaignXml, "inheritanceRuntimeCampaign", null, true);
                Scribe_Values.Look(ref directorXml, "inheritanceRuntimeDirector", null, true);
                Scribe_Values.Look(ref faultDiagnostic, "inheritanceRuntimeFault", null, true);
                if (Scribe.mode == LoadSaveMode.LoadingVars) {
                    if (Scheduler != null) RememberHandlers(Scheduler);
                    Scheduler = null; Campaign = null; Director = null; LoadError = null;
                    if (!enabled && (schedulerXml != null || campaignXml != null || directorXml != null || faultDiagnostic != null))
                    {
                        LoadError = "Disabled runtime contains a snapshot or a saved fault.";
                        Log.Error("[Inheritance] " + LoadError);
                        return;
                    }
                    if (enabled) {
                        try {
                            if (faultDiagnostic != null) throw new InvalidOperationException("Saved runtime fault: " + faultDiagnostic);
                            RuntimeTickSchedulerEngine scheduler = RuntimeTickSchedulerXmlCodec.Deserialize(schedulerXml);
                            InheritanceCampaignFacade campaign = RimWorld17CrossModBridgeHub.HasDlcSnapshotProvider
                                ? CampaignSnapshotXmlCodec.Deserialize(campaignXml, RimWorld17CrossModBridgeHub.GetCurrentDlcSnapshot(), RimWorld17CrossModBridgeHub.IsHarActive())
                                : CampaignSnapshotXmlCodec.Deserialize(campaignXml);
                            CulturalEventDirectorEngine director = CulturalEventDirectorXmlCodec.ImportXml(directorXml);
                            VerifyCampaign(campaign);
                            if (!director.VerifyIntegrity()) throw new FormatException("Invalid director state.");
                            if (RestoreHandlers != null) RestoreHandlers(scheduler, campaign, director);
                            else {
                                for (int i = 0; i < handlers.Length; i++) {
                                    scheduler.SetHandler((RuntimeTickSubsystem)i, handlers[i]);
                                }
                            }
                            bool found = false;
                            for (int i = 0; i < handlers.Length; i++) found = found || scheduler.GetHandler((RuntimeTickSubsystem)i) != null;
                            if (!found) throw new InvalidOperationException("Runtime scheduler handler bootstrap is unavailable.");
                            RememberHandlers(scheduler);
                            Scheduler = scheduler; Campaign = campaign; Director = director;
                        } catch (Exception ex) {
                            LoadError = "Runtime snapshot could not be restored: " + ex.Message;
                            Log.Error("[Inheritance] " + LoadError);
                        }
                    }
                }
            } finally { if (locked != null) locked.EndSaving(); exposing = false; }
        }
    }
}
