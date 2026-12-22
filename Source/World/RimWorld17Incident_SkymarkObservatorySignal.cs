using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.World
{
    public sealed class RimWorld17Incident_SkymarkObservatorySignal : IncidentWorker
    {
        // The model validates the complete DLC input, including rejecting unsupported packs.
        public static OdysseyOrbitalRelaySurveyModel CreateSurvey(IEnumerable<string> dlcs)
        {
            return new OdysseyOrbitalRelaySurveyModel(dlcs, new OrbitalSurveyRecovery[0]);
        }

        public static string SurveyMethod(IEnumerable<string> dlcs)
        {
            return CreateSurvey(dlcs).SurveyMethod;
        }

        private static bool TryGetDestination(out int tile)
        {
            tile = -1;
            RimWorld17LiveCampaignController campaign = RimWorld17LiveCampaignController.Current;
            return campaign != null && campaign.TryGetCityTile("skymark-3", out tile) && tile >= 0;
        }

        protected override bool CanFireNowSub(IncidentParms parms)
        {
            int tile;
            return parms != null && def != null && Find.LetterStack != null && TryGetDestination(out tile) && base.CanFireNowSub(parms);
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            int tile;
            if (parms == null || def == null || Find.LetterStack == null || !TryGetDestination(out tile)) return false;
            List<string> dlcs = new List<string>();
            if (Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseRoyalty()) dlcs.Add("Royalty");
            if (Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseIdeology()) dlcs.Add("Ideology");
            if (Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseBiotech()) dlcs.Add("Biotech");
            if (Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseOdyssey()) dlcs.Add("Odyssey");
            bool orbital = CreateSurvey(dlcs).UsesOrbitalSurvey;
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            string title = ja ? "空標の観測信号" : "Skymark observatory signal";
            string body = ja
                ? (orbital ? "空標の高空観測網が座標を知らせました。観測市への遠征を計画できます。" : "空標の地上観測網が座標を知らせました。観測市への遠征を計画できます。")
                : (orbital ? "Skymark's high-altitude observation network has revealed the coordinates of Observatory City. You can plan an expedition there." : "Skymark's ground observation network has revealed the coordinates of Observatory City. You can plan an expedition there.");
            LookTargets target = new LookTargets(new GlobalTargetInfo(new PlanetTile(tile, 0)));
            Find.LetterStack.ReceiveLetter(new TaggedString(title), new TaggedString(body), LetterDefOf.NeutralEvent, target);
            return true;
        }
    }
}
