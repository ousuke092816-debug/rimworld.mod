using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.Colony
{
    public enum DelegatedOutpostSpecialty
    {
        Farming = 0,
        Mining = 1,
        Forging = 2,
        Trading = 3,
        Medical = 4
    }

    public sealed class DelegatedSiteLogisticsState : IExposable
    {
        public string siteId = "";
        public int specialtyIndex;
        public int lastShipmentTick = -180000;
        public int totalShipments;
        public int totalFoodDispatched;
        public string shipmentId;
        public int destinationId = -1;
        public string shipmentPhase;
        public int shippedSpecialty = -1;

        public void ExposeData()
        {
            Scribe_Values.Look(ref siteId, "siteId", "");
            Scribe_Values.Look(ref specialtyIndex, "specialtyIndex", 0);
            Scribe_Values.Look(ref lastShipmentTick, "lastShipmentTick", -180000);
            Scribe_Values.Look(ref totalShipments, "totalShipments", 0);
            Scribe_Values.Look(ref totalFoodDispatched, "totalFoodDispatched", 0);
            Scribe_Values.Look(ref shipmentId, "inhShipmentOperation");
            Scribe_Values.Look(ref shipmentPhase, "inhShipmentPhase");
            Scribe_Values.Look(ref destinationId, "inhShipmentMap", -1);
            Scribe_Values.Look(ref shippedSpecialty, "inhShippedSpecialty", -1);
        }
    }

    // Live RimWorld 1.7 multi-colony delegated logistics runtime:
    // - Dispatches real physical food from player home map into delegated base ration stock.
    // - Produces specialty goods per delegated base and delivers real drop pods to home map.
    // - Fully Scribe-persistent without modifying legacy Schema-9 Core headers.
    public sealed partial class RimWorld17DelegatedLogisticsRuntime : WorldComponent
    {
        private const int ShipmentCooldownTicks = 180000; // 3 in-game days
        private static readonly string[] FoodDefCandidates =
        {
            "Pemmican", "MealSurvivalPack", "MealSimple", "MealFine", "RawRice", "RawCorn", "RawPotatoes", "RawBerries"
        };

        private List<DelegatedSiteLogisticsState> states = new List<DelegatedSiteLogisticsState>();
        private int dispatchSequence;
        private HomeDeliveryPayment foodPayment = new HomeDeliveryPayment();

        public int TotalShipmentsDelivered { get; private set; }
        public int TotalFoodUnitsSent { get; private set; }

        public RimWorld17DelegatedLogisticsRuntime(RimWorld.Planet.World world) : base(world) { }

        public static RimWorld17DelegatedLogisticsRuntime Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17DelegatedLogisticsRuntime>(); }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref states, "inhDelegatedLogisticsStates", LookMode.Deep);
            if (states == null) states = new List<DelegatedSiteLogisticsState>();
            Scribe_Values.Look(ref dispatchSequence, "inhDelegatedDispatchSeq", 0);
            Scribe_Deep.Look(ref foodPayment, "inh_foodPayment");
            if (foodPayment == null) foodPayment = new HomeDeliveryPayment();
            int ship = TotalShipmentsDelivered;
            int food = TotalFoodUnitsSent;
            Scribe_Values.Look(ref ship, "inhDelegatedTotalShipments", 0);
            Scribe_Values.Look(ref lastReviewDay, "INH_Logistics_ReviewDay", -1);
            Scribe_Values.Look(ref food, "inhDelegatedTotalFoodSent", 0);
            TotalShipmentsDelivered = ship;
            TotalFoodUnitsSent = food;
        }

        private static bool IsJapanese()
        {
            return LanguageDatabase.activeLanguage != null &&
                LanguageDatabase.activeLanguage.folderName != null &&
                LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese", StringComparison.OrdinalIgnoreCase);
        }

        public static string SpecialtyLabel(DelegatedOutpostSpecialty spec, bool ja)
        {
            switch (spec)
            {
                case DelegatedOutpostSpecialty.Farming: return ja ? "農業拠点（穀物・保存食）" : "Farming (Rice & Pemmican)";
                case DelegatedOutpostSpecialty.Mining:  return ja ? "採掘拠点（スチール・部品）" : "Mining (Steel & Components)";
                case DelegatedOutpostSpecialty.Forging: return ja ? "鍛造拠点（鋼材・プラスチール）" : "Forging (Steel & Plasteel)";
                case DelegatedOutpostSpecialty.Trading: return ja ? "交易拠点（シルバー・金）" : "Trading (Silver & Gold)";
                case DelegatedOutpostSpecialty.Medical: return ja ? "医薬拠点（薬草・医薬品）" : "Medical (Herbal & Industrial Meds)";
                default: return spec.ToString();
            }
        }

        public DelegatedSiteLogisticsState GetOrCreateState(string siteId)
        {
            if (String.IsNullOrEmpty(siteId)) return null;
            for (int i = 0; i < states.Count; i++)
            {
                if (states[i] != null && String.Equals(states[i].siteId, siteId, StringComparison.Ordinal))
                    return states[i];
            }
            DelegatedSiteLogisticsState s = new DelegatedSiteLogisticsState();
            s.siteId = siteId;
            s.specialtyIndex = Math.Abs(states.Count) % 5;
            s.lastShipmentTick = -ShipmentCooldownTicks;
            states.Add(s);
            return s;
        }

        public BaseSnapshot FindFirstDelegatedBase()
        {
            ColonyService service = ColonyMod.Current;
            if (service == null) return null;
            foreach (BaseSnapshot b in service.Bases)
            {
                if (b != null && b.Mode == BaseMode.Delegated) return b;
            }
            return null;
        }

        public string CycleFirstDelegatedSpecialty()
        {
            bool ja = IsJapanese();
            BaseSnapshot target = FindFirstDelegatedBase();
            if (target == null)
                return ja ? "先に「委任拠点を新設」してください。" : "Create a delegated base first.";

            DelegatedSiteLogisticsState st = GetOrCreateState(target.Id);
            st.specialtyIndex = (st.specialtyIndex + 1) % 5;
            DelegatedOutpostSpecialty spec = (DelegatedOutpostSpecialty)st.specialtyIndex;
            return ja
                ? ("委任拠点「" + target.Name + "」の専門を「" + SpecialtyLabel(spec, true) + "」へ変更しました。")
                : ("Changed specialty of '" + target.Name + "' to " + SpecialtyLabel(spec, false) + ".");
        }

        public string DispatchRealFoodToFirstDelegatedBase(int desiredUnits)
        {
            bool ja = IsJapanese();
            BaseSnapshot target = FindFirstDelegatedBase();
            if (target == null)
                return ja ? "補給先の委任拠点がありません。先に新設してください。" : "No delegated base exists. Create one first.";

            Map homeMap = HomePayment.Current.Home;
            if (homeMap == null)
                return ja ? "発送元のプレイヤー拠点マップが見つかりません。" : "No player home map available.";

            if (foodPayment.Blocked) return foodPayment.Status(ja);
            if (desiredUnits <= 0 || dispatchSequence < 0 || dispatchSequence == Int32.MaxValue ||
                Find.TickManager == null || !HomeDeliveryPayment.IsHome(homeMap))
                return foodPayment.Status(ja);
            int need = Math.Min(50, desiredUnits);
            for (int i = 0; i < FoodDefCandidates.Length; i++)
            {
                ThingDef td = DefDatabase<ThingDef>.GetNamedSilentFail(FoodDefCandidates[i]);
                int units = Math.Min(need, HomeDeliveryPayment.Available(homeMap, td));
                if (units == 0) continue;
                ColonyService service = ColonyMod.Current;
                string site = target.Id;
                string item = "ludeon.rimworld:" + td.defName;
                string cause = "live-food-dispatch-" + Find.TickManager.TicksGame.ToString(CultureInfo.InvariantCulture)
                    + "-" + (++dispatchSequence).ToString(CultureInfo.InvariantCulture);
                string key = "supply-arrival/" + cause;
                try
                {
                    if (service == null || !service.CanCreditFood(key, site)) return foodPayment.Status(ja);
                    DelegatedSiteLogisticsState st = GetOrCreateState(site);
                    if (st == null || st.totalFoodDispatched > Int32.MaxValue - units || TotalFoodUnitsSent > Int32.MaxValue - units)
                        return foodPayment.Status(ja);
                    if (!foodPayment.Execute(homeMap, td, units, "food", site, key,
                        delegate { return service == ColonyMod.Current && service.CreditNewFood(key, site, item, units); },
                        delegate
                        {
                            st.totalFoodDispatched += units;
                            TotalFoodUnitsSent += units;
                            UpdateFoodQuota(site, units);
                        })) return foodPayment.Status(ja);
                }
                catch (InvalidOperationException) { return foodPayment.Status(ja); }
                return (ja ? "食料を入庫しました " : "Food credited ") + target.Name + " " + td.defName + " x" + units;
            }
            return ja ? "発送可能な食料がありません。" : "No eligible food at home.";
        }

        public string CollectShipmentFromFirstDelegatedBase()
        {
            bool ja = IsJapanese();
            BaseSnapshot target = FindFirstDelegatedBase();
            if (target == null)
                return ja ? "産出便を受け取れる委任拠点がありません。先に新設してください。" : "No delegated base exists.";

            Map homeMap = Find.AnyPlayerHomeMap;
            if (homeMap == null)
                return ja ? "受取先のホーム拠点マップが見つかりません。" : "No player home map available.";

            DelegatedSiteLogisticsState st = GetOrCreateState(target.Id);
            int index = st.specialtyIndex;
            string site = RimWorld17DelegatedFacilityUpgradeController.SiteId(index);
            var roster = RimWorld17DelegatedRosterAndCrisisController.Current;
            if (site == null || (roster != null && (roster.FindSite(site) == null || roster.IsSiteSuspended(site))))
                return ja ? "委任は休止中です。名簿で再開してください。" : "Resume this site from the roster.";
            var ledger = RimWorld17DelegatedFacilityUpgradeController.Current;
            int tier = ledger == null ? 1 : ledger.Tier(index);
            int nowTick = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            if (Find.TickManager == null || !homeMap.IsPlayerHome || st.totalShipments < 0 || st.totalShipments == Int32.MaxValue ||
                TotalShipmentsDelivered == Int32.MaxValue || st.specialtyIndex < 0 || st.specialtyIndex >= 5 ||
                (st.shipmentPhase != null && st.shipmentPhase != "accepted") ||
                (st.shipmentId != null && (st.shipmentPhase != "accepted" ||
                    st.shipmentId != st.siteId + "/" + st.totalShipments.ToString(CultureInfo.InvariantCulture))) ||
                (st.shipmentPhase != null && st.shipmentId == null))
                return ja ? "定期便の照合が必要です。" : "Shipment requires review.";
            long elapsed = (long)nowTick - st.lastShipmentTick;
            if (elapsed < ShipmentCooldownTicks)
            {
                float remainDays = (ShipmentCooldownTicks - elapsed) / 60000f;
                return ja
                    ? ("次の定期産出便まであと約 " + remainDays.ToString("0.0", CultureInfo.InvariantCulture) + " 日お待ちください。")
                    : ("Next specialty shipment ready in ~" + remainDays.ToString("0.0", CultureInfo.InvariantCulture) + " days.");
            }

            DelegatedOutpostSpecialty spec = (DelegatedOutpostSpecialty)index;
            List<Thing> cargo = BuildSpecialtyCargo(spec,tier);
            if (cargo.Count == 0)
                return ja ? "産出物資の生成に失敗しました。" : "Failed to generate specialty shipment cargo.";

            IntVec3 dropSpot = DropCellFinder.TradeDropSpot(homeMap);
            if (!dropSpot.IsValid || !dropSpot.InBounds(homeMap)) dropSpot = homeMap.Center;
            if (!dropSpot.IsValid || !dropSpot.InBounds(homeMap)) return ja ? "発送先がありません。" : "Invalid destination.";
            st.shipmentId = st.siteId + "/" + (st.totalShipments + 1).ToString(CultureInfo.InvariantCulture);
            st.shippedSpecialty = (int)spec;
            st.destinationId = homeMap.uniqueID;
            st.shipmentPhase = "sending";
            try { DropPodUtility.DropThingsNear(dropSpot, homeMap, cargo, 110, false, false, true, false); }
            catch (Exception ex)
            {
                Log.Warning(st.shipmentId + " " + ex.Message);
                return ja ? "発送結果を確認中です。" : "Shipment requires review.";
            }

            st.lastShipmentTick = nowTick;
            st.totalShipments++;
            TotalShipmentsDelivered++;
            st.shipmentPhase = "accepted";

            try
            {
            if (Find.LetterStack != null)
            {
                string title = ja ? ("委任拠点の定期便発送：" + target.Name) : ("Delegated Outpost Shipment: " + target.Name);
                string body = ja
                    ? ("委任拠点「" + target.Name + "」（" + SpecialtyLabel(spec, true) + "）から定期産出便がドロップポッドで発送されました。")
                    : ("A specialty supply shipment from '" + target.Name + "' (" + SpecialtyLabel(spec, false) + ") has been dispatched by drop pod.");
                Find.LetterStack.ReceiveLetter(new TaggedString(title), new TaggedString(body), LetterDefOf.PositiveEvent, new LookTargets(dropSpot, homeMap));
            }
            }
            catch (Exception ex) { Log.Warning(ex.Message); }

            Log.Message("[Inheritance-Colony] Delivered delegated specialty shipment from " + target.Id + " (" + spec + ", stacks=" + cargo.Count + ")");
            return ja
                ? ("委任拠点「" + target.Name + "」の定期産出便（" + SpecialtyLabel(spec, true) + "）がドロップポッドで発送されました！")
                : ("Dispatched specialty drop-pod shipment from '" + target.Name + "' (" + SpecialtyLabel(spec, false) + ")!");
        }

        public string BuildLogisticsSummaryLine(bool ja)
        {
            BaseSnapshot target = FindFirstDelegatedBase();
            if (target == null)
                return ja ? "委任拠点ロジスティクス：委任拠点を新設すると専門産出便と実食料補給が利用できます。" : "Delegated Logistics: Create a delegated base to enable specialty drop-pod shipments & real food dispatch.";

            DelegatedSiteLogisticsState st = GetOrCreateState(target.Id);
            DelegatedOutpostSpecialty spec = (DelegatedOutpostSpecialty)(Math.Abs(st.specialtyIndex) % 5);
            return ja
                ? ("稼働中拠点：" + target.Name + "｜専門：" + SpecialtyLabel(spec, true) + "｜産出便累計：" + st.totalShipments + " 回｜補給済食料：" + st.totalFoodDispatched)
                : ("Active outpost: " + target.Name + " | Specialty: " + SpecialtyLabel(spec, false) + " | Shipments: " + st.totalShipments + " | Food sent: " + st.totalFoodDispatched);
        }

        private static List<Thing> BuildSpecialtyCargo(DelegatedOutpostSpecialty spec, int tier)
        {
            var list = new List<Thing>();
            switch (spec)
            {
                case DelegatedOutpostSpecialty.Farming:
                    if (!AddStack(list, "RawRice", Inheritance.Core.Balance722.Cargo(75,tier))) return new List<Thing>();
                    if (!AddStack(list, "Pemmican", Inheritance.Core.Balance722.Cargo(35,tier))) return new List<Thing>();
                    break;
                case DelegatedOutpostSpecialty.Mining:
                    if (!AddStack(list, "Steel", Inheritance.Core.Balance722.Cargo(90,tier))) return new List<Thing>();
                    if (!AddStack(list, "ComponentIndustrial", Inheritance.Core.Balance722.Cargo(2,tier))) return new List<Thing>();
                    break;
                case DelegatedOutpostSpecialty.Forging:
                    if (!AddStack(list, "Steel", Inheritance.Core.Balance722.Cargo(60,tier))) return new List<Thing>();
                    if (!AddStack(list, "Plasteel", Inheritance.Core.Balance722.Cargo(20,tier))) return new List<Thing>();
                    break;
                case DelegatedOutpostSpecialty.Trading:
                    if (!AddStack(list, "Silver", Inheritance.Core.Balance722.Cargo(320,tier))) return new List<Thing>();
                    if (!AddStack(list, "Gold", Inheritance.Core.Balance722.Cargo(10,tier))) return new List<Thing>();
                    break;
                case DelegatedOutpostSpecialty.Medical:
                    if (!AddStack(list, "MedicineHerbal", Inheritance.Core.Balance722.Cargo(12,tier))) return new List<Thing>();
                    if (!AddStack(list, "MedicineIndustrial", Inheritance.Core.Balance722.Cargo(3,tier))) return new List<Thing>();
                    break;
            }
            return list;
        }

        private static bool AddStack(List<Thing> list, string defName, int count)
        {
            ThingDef td = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            if (td == null || count <= 0 || td.stackLimit <= 0) return false;
            try
            {
                int rem = count;
                int lim = Math.Max(1, td.stackLimit);
                while (rem > 0)
                {
                    int take = Math.Min(lim, rem);
                    ThingDef stuff = td.MadeFromStuff ? GenStuff.DefaultStuffFor(td) : null;
                    Thing t = ThingMaker.MakeThing(td, stuff);
                    if (t == null) return false;
                    t.stackCount = take;
                    list.Add(t);
                    rem -= take;
                }
                return true;
            }
            catch (Exception ex) { Log.Warning(ex.Message); return false; }
        }
    }
}
