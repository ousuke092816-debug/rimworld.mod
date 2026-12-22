using System;
using Verse;

namespace Inheritance.World
{
    public static class RimWorld17WorldLanguageResolver
    {
        public static UiLanguage Resolve()
        {
            return LanguageDatabase.activeLanguage != null && LanguageDatabase.activeLanguage.folderName != null && LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese", StringComparison.OrdinalIgnoreCase) ? UiLanguage.Japanese : UiLanguage.English;
        }
    }

    // The host owns this bridge and calls ExposeData from its own IExposable lifecycle.
    public sealed class RimWorld17WorldCampaignScribeBridge : IExposable
    {
        private string snapshotXml;
        public InheritanceCampaignFacade Campaign { get; private set; }
        public bool IsFaulted { get; private set; }
        public string LoadError { get; private set; }
        public RimWorld17WorldCampaignScribeBridge(InheritanceCampaignFacade campaign) { Campaign = campaign; }
        private static void VerifyCampaign(InheritanceCampaignFacade campaign)
        {
            if (Inheritance.Core.RimWorld17CrossModBridgeHub.HasDlcSnapshotProvider)
                campaign.VerifyCampaignConsistency(Inheritance.Core.RimWorld17CrossModBridgeHub.GetCurrentDlcSnapshot(), Inheritance.Core.RimWorld17CrossModBridgeHub.IsHarActive());
            else
                campaign.VerifyCampaignConsistency();
        }
        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                if (IsFaulted || Campaign == null)
                {
                    Log.Error("[Inheritance] Campaign bridge is faulted or unavailable during save; retaining last known snapshot.");
                }
                else
                {
                    try
                    {
                        VerifyCampaign(Campaign);
                        snapshotXml = Inheritance.Core.RimWorld17CrossModBridgeHub.HasDlcSnapshotProvider
                            ? CampaignSnapshotXmlCodec.Serialize(Campaign, Inheritance.Core.RimWorld17CrossModBridgeHub.GetCurrentDlcSnapshot(), Inheritance.Core.RimWorld17CrossModBridgeHub.IsHarActive())
                            : CampaignSnapshotXmlCodec.Serialize(Campaign);
                    }
                    catch (Exception ex)
                    {
                        IsFaulted = true;
                        LoadError = "Campaign snapshot could not be serialized: " + ex.Message;
                        Log.Error("[Inheritance] " + LoadError);
                    }
                }
            }
            Scribe_Values.Look(ref snapshotXml, "inheritanceCampaignSnapshot", null, true);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                Campaign = null;
                try
                {
                    if (String.IsNullOrEmpty(snapshotXml)) throw new FormatException("Missing campaign snapshot.");
                    InheritanceCampaignFacade restored = Inheritance.Core.RimWorld17CrossModBridgeHub.HasDlcSnapshotProvider
                        ? CampaignSnapshotXmlCodec.Deserialize(snapshotXml, Inheritance.Core.RimWorld17CrossModBridgeHub.GetCurrentDlcSnapshot(), Inheritance.Core.RimWorld17CrossModBridgeHub.IsHarActive())
                        : CampaignSnapshotXmlCodec.Deserialize(snapshotXml);
                    VerifyCampaign(restored); Campaign = restored; IsFaulted = false; LoadError = null;
                }
                catch (Exception)
                {
                    IsFaulted = true; LoadError = "Campaign snapshot could not be restored.";
                    Log.Error("[Inheritance] Campaign snapshot could not be restored; campaign remains unavailable.");
                }
            }
        }
    }
    public static class RimWorld17WorldDashboardBridge
    {
        public static WorldUiDashboardProjection ProjectDashboard(InheritanceCampaignFacade facade)
        {
            UiLanguage lang = RimWorld17WorldLanguageResolver.Resolve();
            if (Inheritance.Core.RimWorld17CrossModBridgeHub.HasDlcSnapshotProvider)
                return WorldUiViewModelProjector.ProjectDashboard(facade, lang, Inheritance.Core.RimWorld17CrossModBridgeHub.GetCurrentDlcSnapshot(), Inheritance.Core.RimWorld17CrossModBridgeHub.IsHarActive());
            return WorldUiViewModelProjector.ProjectDashboard(facade, lang);
        }
    }
}

