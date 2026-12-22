using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.World
{
    public sealed class RimWorld17EmergencyAirDropRuntimeBridge : WorldComponent
    {
        private string snapshot = String.Empty;
        private List<string> dispatched = new List<string>();
        private EmergencyReliefAirDropPlannerModel model;

        public RimWorld17EmergencyAirDropRuntimeBridge(RimWorld.Planet.World world) : base(world) { }

        public static RimWorld17EmergencyAirDropRuntimeBridge Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17EmergencyAirDropRuntimeBridge>(); }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref snapshot, "INH_AirDrop_Snapshot", String.Empty);
            Scribe_Collections.Look(ref dispatched, "INH_AirDrop_Dispatched", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (snapshot == null) snapshot = String.Empty;
                if (dispatched == null) dispatched = new List<string>();
                model = snapshot.Length == 0 ? null : ValidateSnapshot(snapshot);
            }
        }

        public void SetModel(EmergencyReliefAirDropPlannerModel value)
        {
            if (value == null) throw new ArgumentNullException("value");
            string xml = value.ToXml();
            EmergencyReliefAirDropPlannerModel verified = ValidateSnapshot(xml);
            snapshot = xml;
            model = verified;
        }

        public EmergencyReliefAirDropPlannerModel GetModel() { return model; }

        public static EmergencyReliefAirDropPlannerModel CreateModel(IEnumerable<string> dlcs, IEnumerable<EmergencyReliefAirDropPlannerModel.Drop> drops)
        {
            return new EmergencyReliefAirDropPlannerModel(dlcs, drops);
        }

        public static EmergencyReliefAirDropPlannerModel ValidateSnapshot(string xml)
        {
            return EmergencyReliefAirDropPlannerModel.FromXml(xml);
        }

        public static decimal ExpectedDelivered(EmergencyReliefAirDropPlannerModel.Drop drop)
        {
            if (drop == null) throw new ArgumentNullException("drop");
            return drop.ExpectedDelivered;
        }

        public static int NextBatchSize(int remaining)
        {
            if (remaining < 0) throw new ArgumentOutOfRangeException("remaining");
            return Math.Min(remaining, 500);
        }

        // The caller resolves the destination city and the realized amount after loss and accuracy.
        internal bool HasDispatch(string id) { return dispatched.Contains(id); }
        // IDs are durable across plan replacement, so a dispatch cannot be replayed after reload.
        public bool Dispatch(string id, string city, Map destination, ThingDef cargoDef, int delivered)
        {
            if (model == null) throw new InvalidOperationException("No air drop plan has been configured.");
            if (id == null) throw new ArgumentNullException("id");
            if (city == null) throw new ArgumentNullException("city");
            EmergencyReliefAirDropPlannerModel.Drop selected = null;
            foreach (EmergencyReliefAirDropPlannerModel.Drop drop in model.Drops)
                if (String.Equals(drop.Id, id, StringComparison.Ordinal)) { selected = drop; break; }
            if (selected == null || !String.Equals(selected.City, city, StringComparison.Ordinal))
                throw new ArgumentException("Drop ID and city must match the plan.");
            if (delivered < 0 || delivered > selected.Cargo) throw new ArgumentOutOfRangeException("delivered");
            if (cargoDef != null && cargoDef.modContentPack != null &&
                String.Equals(cargoDef.modContentPack.PackageId, "ludeon.rimworld.anomaly", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Anomaly content is unsupported.", "cargoDef");
            if (dispatched.Contains(id)) return false;
            if (destination == null || cargoDef == null || cargoDef.stackLimit <= 0 || cargoDef.MadeFromStuff) return false;
            IntVec3 spot = DropCellFinder.TradeDropSpot(destination);
            if (!spot.IsValid) spot = destination.Center;
            if (!spot.IsValid) return false;

            // Mark before side effects: an interrupted multi-pod dispatch must not duplicate cargo.
            dispatched.Add(id);
            int remaining = delivered;
            while (remaining > 0)
            {
                int batch = NextBatchSize(remaining);
                int pending = batch;
                List<Thing> things = new List<Thing>();
                while (pending > 0)
                {
                    int count = Math.Min(pending, cargoDef.stackLimit);
                    Thing thing = ThingMaker.MakeThing(cargoDef);
                    thing.stackCount = count;
                    things.Add(thing);
                    pending -= count;
                }
                DropPodUtility.DropThingsNear(spot, destination, things, 110, false, false, true, false);
                remaining -= batch;
            }
            return true;
        }
    }
}
