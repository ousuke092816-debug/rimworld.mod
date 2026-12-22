using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Inheritance.Core
{
    public sealed class RimWorld17SupplyDeliveryClock : ISupplyDeliveryClock
    {
        public bool IsTickManagerAvailable { get { try { return Find.TickManager != null; } catch { return false; } } }
        public int CurrentTick { get { try { return Find.TickManager != null ? Find.TickManager.TicksGame : 0; } catch { return 0; } } }
    }

    public static class RimWorld17DlcDetector
    {
        public static bool TryCapture(out DlcEnvironmentSnapshot snapshot)
        {
            snapshot = null;
            try {
                snapshot = DlcDetectionContract.Capture(ModsConfig.RoyaltyActive, ModsConfig.IdeologyActive, ModsConfig.BiotechActive, ModsConfig.OdysseyActive, ModsConfig.AnomalyActive, false);
                return true;
            } catch { return false; }
        }
        public static bool TryCaptureHarActive()
        {
            try { return ModsConfig.IsActive("erdelf.HumanoidAlienRaces"); }
            catch { return false; }
        }
    }

    public sealed class RimWorld17ThingMetadata
    {
        public readonly string ThingLoadId, DefName, StuffDefName;
        public readonly int StackCount, HitPoints;
        public readonly float UnitNutrition, MassKg;
        public readonly bool IsAnimal, IsDead;
        internal RimWorld17ThingMetadata(string id, string def, string stuff, int count, int hp, float nutrition, float mass, bool animal, bool dead)
        { ThingLoadId=id; DefName=def; StuffDefName=stuff; StackCount=count; HitPoints=hp; UnitNutrition=nutrition; MassKg=mass; IsAnimal=animal; IsDead=dead; }
    }

    public static class RimWorld17ThingMetadataMapper
    {
        private static bool Valid(float n) { return !Single.IsNaN(n) && !Single.IsInfinity(n) && n >= 0f; }
        public static bool TryCapture(Thing thing, out RimWorld17ThingMetadata snapshot)
        {
            snapshot = null;
            try {
                if (thing == null || thing.Destroyed || thing.def == null || thing.stackCount <= 0 || (thing.def.useHitPoints && thing.HitPoints < 0)) return false;
                string id=thing.GetUniqueLoadID(), def=thing.def.defName;
                if (String.IsNullOrWhiteSpace(id) || String.IsNullOrWhiteSpace(def)) return false;
                float mass=thing.GetStatValue(StatDefOf.Mass);
                float nutrition=thing.def.IsNutritionGivingIngestible ? thing.GetStatValue(StatDefOf.Nutrition) : 0f;
                if (!Valid(mass) || !Valid(nutrition)) return false;
                Pawn pawn=thing as Pawn;
                if (pawn != null && pawn.RaceProps == null) return false;
                snapshot=new RimWorld17ThingMetadata(id,def,thing.Stuff == null ? "" : thing.Stuff.defName,thing.stackCount,thing.HitPoints,nutrition,mass,pawn != null && pawn.RaceProps.Animal,pawn != null && pawn.Dead);
                return true;
            } catch { return false; }
        }
    }

    public static class RimWorld17ScribeTextBlobHelper
    {
        // Source and external ledger integrity must also be checked by the caller.
        public static void Look(ref string xmlBlob, string key, RimWorld17BlobCodec codec, Action<string> validateSource)
        {
            if (String.IsNullOrWhiteSpace(key)) throw new ArgumentException("A key is required.", "key");
            if (validateSource == null) throw new ArgumentNullException("validateSource");
            string digest = null;
            if (Scribe.mode == LoadSaveMode.Saving) digest = RimWorldAdapterContracts.PrepareBlobEnvelope(xmlBlob, codec, validateSource);
            string value = Scribe.mode == LoadSaveMode.Saving ? RimWorldAdapterContracts.EncodeBlobEnvelope(xmlBlob) : null;
            Scribe_Values.Look(ref value,key,null,false);
            Scribe_Values.Look(ref digest,key + "_sha256",null,false);
            if (Scribe.mode == LoadSaveMode.LoadingVars) {
                string decoded = RimWorldAdapterContracts.DecodeBlobEnvelope(value);
                RimWorldAdapterContracts.VerifyBlobEnvelope(decoded, digest, codec);
                xmlBlob = decoded;
            }
        }
    }
}
