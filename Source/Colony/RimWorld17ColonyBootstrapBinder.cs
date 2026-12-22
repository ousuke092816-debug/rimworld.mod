using System;
using System.Collections.Generic;
using Inheritance.Core;

namespace Inheritance.Colony
{
    // The future native bootstrap supplies live state and World callbacks; no
    // Core, World or Colony legacy entry point is changed by this opt-in binder.
    // Set OpenDashboard to RimWorld17MainTabBridge.Open and supply a validator
    // calling WorldDiplomacyXmlCodec.Deserialize before InitializeAll().
    public static class RimWorld17ColonyBootstrapBinder
    {
        public static Func<IEnumerable<RoutingAlert>> AlertProvider;
        public static Func<RoutingDashboard, bool> OpenDashboard;
        public static Action<string> ValidateWorldDiplomacy;

        public static void InitializeAll()
        {
            if (AlertProvider == null || OpenDashboard == null || ValidateWorldDiplomacy == null)
                throw new InvalidOperationException("Native alert, dashboard and World codec callbacks are required.");
            RimWorldAdapterContracts.RegisterCodecValidator(RimWorld17BlobCodec.RationSupplyDelivery, delegate(string xml) { RationSupplyDeliveryXmlCodec.Deserialize(xml); });
            RimWorldAdapterContracts.RegisterCodecValidator(RimWorld17BlobCodec.SpentWitnessRetirement, delegate(string xml) { SpentWitnessRetirementXmlCodec.ImportXml(xml); });
            RimWorldAdapterContracts.RegisterCodecValidator(RimWorld17BlobCodec.DelegatedLife, delegate(string xml) { DelegatedLifeXmlCodec.Deserialize(xml, null); });
            RimWorldAdapterContracts.RegisterCodecValidator(RimWorld17BlobCodec.DelegatedRescueHandover, delegate(string xml) { DelegatedRescueHandoverXmlCodec.ImportXml(xml); });
            RimWorldAdapterContracts.RegisterCodecValidator(RimWorld17BlobCodec.WorldDiplomacy, ValidateWorldDiplomacy);
            RimWorld17ColonyAlertsBridge.AlertProvider = AlertProvider;
            RimWorld17ColonyAlertsBridge.OpenDashboard = OpenDashboard;
        }
    }
}
