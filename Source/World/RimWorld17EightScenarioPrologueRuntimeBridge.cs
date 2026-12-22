using System;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.World
{
    // A caller supplies the authored snapshot; no synthetic cities or relations are invented.
    public sealed class RimWorld17EightScenarioPrologueRuntimeBridge : WorldComponent
    {
        private string snapshotXml;
        private int appliedRelations;
        private bool letterSent;
        private bool invalidState;

        public RimWorld17EightScenarioPrologueRuntimeBridge(RimWorld.Planet.World world) : base(world) { }

        public static int GoodwillDelta(int current, int target)
        {
            if (current < -100 || current > 100) throw new ArgumentOutOfRangeException("current");
            if (target < -100 || target > 100) throw new ArgumentOutOfRangeException("target");
            return target - current;
        }

        public static PrologueSnapshot ValidateSnapshot(string xml)
        {
            return EightScenarioPrologueStateBuilderModel.Deserialize(xml);
        }

        public bool Prepared { get { return snapshotXml != null && !invalidState; } }

        // The campaign theater already owns the introduction and initial diplomacy.
        public void CaptureOpenedScenario(PrologueSnapshot snapshot)
        {
            if (Prepared || !Prepare(snapshot)) return;
            letterSent = true;
            appliedRelations = 63;
        }

        public bool Prepare(PrologueSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            string xml = EightScenarioPrologueStateBuilderModel.Serialize(snapshot);
            ValidateSnapshot(xml);
            if (invalidState || Find.TickManager == null || Find.TickManager.TicksGame >= 60000) return false;
            if (snapshotXml != null) return String.Equals(snapshotXml, xml, StringComparison.Ordinal);
            snapshotXml = xml;
            return true;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref snapshotXml, "INH_ScenProl_snapshot", null);
            Scribe_Values.Look(ref appliedRelations, "INH_ScenProl_relations", 0);
            Scribe_Values.Look(ref letterSent, "INH_ScenProl_letter", false);
            Scribe_Values.Look(ref invalidState, "INH_ScenProl_invalid", false);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && snapshotXml != null)
            {
                try { ValidateSnapshot(snapshotXml); }
                catch (Exception e) { invalidState = true; Log.Error("[Inheritance] Invalid prologue state: " + e.Message); }
                if (appliedRelations < 0 || appliedRelations > 63) invalidState = true;
            }
        }

        public override void WorldComponentTick()
        {
            base.WorldComponentTick();
            if (invalidState || snapshotXml == null || Find.TickManager == null || Find.TickManager.TicksGame % 2500 != 0 || Find.AnyPlayerHomeMap == null) return;
            if (letterSent && appliedRelations == 63) return;
            PrologueSnapshot snapshot;
            try { snapshot = ValidateSnapshot(snapshotXml); }
            catch (Exception e) { invalidState = true; Log.Error("[Inheritance] Invalid prologue state: " + e.Message); return; }
            if (Find.FactionManager != null && Faction.OfPlayer != null)
            {
                for (int i = 0; i < snapshot.Relations.Count; i++)
                {
                    int bit = 1 << i;
                    if ((appliedRelations & bit) != 0) continue;
                    PrologueRelation relation = snapshot.Relations[i];
                    FactionDef def = DefDatabase<FactionDef>.GetNamedSilentFail("INH_Faction_" + relation.Nation);
                    Faction faction = def == null ? null : Find.FactionManager.FirstFactionOfDef(def);
                    if (faction == null || faction.IsPlayer) continue;
                    int delta = GoodwillDelta(faction.GoodwillWith(Faction.OfPlayer), relation.Value);
                    if (delta != 0) faction.TryAffectGoodwillWith(Faction.OfPlayer, delta, false, false, null, null);
                    if (faction.GoodwillWith(Faction.OfPlayer) == relation.Value) appliedRelations |= bit;
                }
            }
            if (!letterSent && Find.LetterStack != null && LetterDefOf.NeutralEvent != null)
            {
                bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
                Find.LetterStack.ReceiveLetter(ja ? "継承圏の幕開け" : "Inheritance Sphere: " + snapshot.Scenario,
                    ja ? "継承圏の新たな物語が始まります。この星に、あなたたちの家を築きましょう。" : "A new chapter begins in the Inheritance Sphere. Build a home on this world.", LetterDefOf.NeutralEvent);
                letterSent = true;
            }
        }
    }
}
