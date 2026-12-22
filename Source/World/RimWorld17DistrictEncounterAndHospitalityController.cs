using System;
using System.Collections.Generic;
using System.Globalization;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public sealed class CityMarketMemoRecord : IExposable
    {
        public string CultureKey;
        public string CityNameJa;
        public string CityNameEn;
        public string SpecialtyJa;
        public string SpecialtyEn;
        public int FoodTrend;
        public int SteelTrend;
        public int MedicineTrend;
        public int CraftTrend;
        public int LastVisitedDay;
        public int LastUpdatedDay;
        public string BuyHintJa;
        public string BuyHintEn;
        public string SellHintJa;
        public string SellHintEn;

        public CityMarketMemoRecord()
        {
            this.CultureKey = string.Empty;
            this.CityNameJa = string.Empty;
            this.CityNameEn = string.Empty;
            this.SpecialtyJa = string.Empty;
            this.SpecialtyEn = string.Empty;
            this.FoodTrend = 0;
            this.SteelTrend = 0;
            this.MedicineTrend = 0;
            this.CraftTrend = 0;
            this.LastVisitedDay = 0;
            this.LastUpdatedDay = 0;
            this.BuyHintJa = string.Empty;
            this.BuyHintEn = string.Empty;
            this.SellHintJa = string.Empty;
            this.SellHintEn = string.Empty;
        }

        public void ExposeData()
        {
            Scribe_Values.Look<string>(ref this.CultureKey, "INH_DistrictEnc_MemoCultureKey", string.Empty, false);
            Scribe_Values.Look<string>(ref this.CityNameJa, "INH_DistrictEnc_MemoCityNameJa", string.Empty, false);
            Scribe_Values.Look<string>(ref this.CityNameEn, "INH_DistrictEnc_MemoCityNameEn", string.Empty, false);
            Scribe_Values.Look<string>(ref this.SpecialtyJa, "INH_DistrictEnc_MemoSpecialtyJa", string.Empty, false);
            Scribe_Values.Look<string>(ref this.SpecialtyEn, "INH_DistrictEnc_MemoSpecialtyEn", string.Empty, false);
            Scribe_Values.Look<int>(ref this.FoodTrend, "INH_DistrictEnc_MemoFoodTrend", 0, false);
            Scribe_Values.Look<int>(ref this.SteelTrend, "INH_DistrictEnc_MemoSteelTrend", 0, false);
            Scribe_Values.Look<int>(ref this.MedicineTrend, "INH_DistrictEnc_MemoMedicineTrend", 0, false);
            Scribe_Values.Look<int>(ref this.CraftTrend, "INH_DistrictEnc_MemoCraftTrend", 0, false);
            Scribe_Values.Look<int>(ref this.LastVisitedDay, "INH_DistrictEnc_MemoLastVisitedDay", 0, false);
            Scribe_Values.Look<int>(ref this.LastUpdatedDay, "INH_DistrictEnc_MemoLastUpdatedDay", 0, false);
            Scribe_Values.Look<string>(ref this.BuyHintJa, "INH_DistrictEnc_MemoBuyHintJa", string.Empty, false);
            Scribe_Values.Look<string>(ref this.BuyHintEn, "INH_DistrictEnc_MemoBuyHintEn", string.Empty, false);
            Scribe_Values.Look<string>(ref this.SellHintJa, "INH_DistrictEnc_MemoSellHintJa", string.Empty, false);
            Scribe_Values.Look<string>(ref this.SellHintEn, "INH_DistrictEnc_MemoSellHintEn", string.Empty, false);
        }
    }

    public sealed class CulturalGuestSpecialistRecord : IExposable
    {
        public string GuestId;
        public string CultureKey;
        public string RoleTitleJa;
        public string RoleTitleEn;
        public string GuestNameJa;
        public string GuestNameEn;
        public string BenefitSummaryJa;
        public string BenefitSummaryEn;
        public int InvitedDay;
        public int RemainingDays;
        public int TotalDurationDays;
        public int PaymentHomeId = -1;
        public bool MidtermGiftDelivered;
        public string GiftThingDefName;
        public int GiftCount;

        public CulturalGuestSpecialistRecord()
        {
            this.GuestId = string.Empty;
            this.CultureKey = string.Empty;
            this.RoleTitleJa = string.Empty;
            this.RoleTitleEn = string.Empty;
            this.GuestNameJa = string.Empty;
            this.GuestNameEn = string.Empty;
            this.BenefitSummaryJa = string.Empty;
            this.BenefitSummaryEn = string.Empty;
            this.InvitedDay = 0;
            this.RemainingDays = 0;
            this.TotalDurationDays = 10;
            this.MidtermGiftDelivered = false;
            this.GiftThingDefName = string.Empty;
            this.GiftCount = 0;
        }

        public void ExposeData()
        {
            Scribe_Values.Look<string>(ref this.GuestId, "INH_DistrictEnc_GuestId", string.Empty, false);
            Scribe_Values.Look<string>(ref this.CultureKey, "INH_DistrictEnc_GuestCultureKey", string.Empty, false);
            Scribe_Values.Look<string>(ref this.RoleTitleJa, "INH_DistrictEnc_GuestRoleTitleJa", string.Empty, false);
            Scribe_Values.Look<string>(ref this.RoleTitleEn, "INH_DistrictEnc_GuestRoleTitleEn", string.Empty, false);
            Scribe_Values.Look<string>(ref this.GuestNameJa, "INH_DistrictEnc_GuestNameJa", string.Empty, false);
            Scribe_Values.Look<string>(ref this.GuestNameEn, "INH_DistrictEnc_GuestNameEn", string.Empty, false);
            Scribe_Values.Look<string>(ref this.BenefitSummaryJa, "INH_DistrictEnc_GuestBenefitJa", string.Empty, false);
            Scribe_Values.Look<string>(ref this.BenefitSummaryEn, "INH_DistrictEnc_GuestBenefitEn", string.Empty, false);
            Scribe_Values.Look<int>(ref this.InvitedDay, "INH_DistrictEnc_GuestInvitedDay", 0, false);
            Scribe_Values.Look<int>(ref this.RemainingDays, "INH_DistrictEnc_GuestRemainingDays", 0, false);
            Scribe_Values.Look<int>(ref this.TotalDurationDays, "INH_DistrictEnc_GuestTotalDays", 10, false);
            Scribe_Values.Look(ref PaymentHomeId, "INH_DistrictEnc_GuestHomeId", -1);
            Scribe_Values.Look<bool>(ref this.MidtermGiftDelivered, "INH_DistrictEnc_GuestGiftDelivered", false, false);
            Scribe_Values.Look<string>(ref this.GiftThingDefName, "INH_DistrictEnc_GuestGiftDefName", string.Empty, false);
            Scribe_Values.Look<int>(ref this.GiftCount, "INH_DistrictEnc_GuestGiftCount", 0, false);
        }
    }

    public sealed class DistrictEncounterEventRecord : IExposable
    {
        public string EncounterId;
        public string CultureKey;
        public int VariantIndex;
        public string TitleJa;
        public string TitleEn;
        public string BodyJa;
        public string BodyEn;
        public string Option1LabelJa;
        public string Option1LabelEn;
        public string Option1PreviewJa;
        public string Option1PreviewEn;
        public string Option2LabelJa;
        public string Option2LabelEn;
        public string Option2PreviewJa;
        public string Option2PreviewEn;
        public string Option3LabelJa;
        public string Option3LabelEn;
        public string Option3PreviewJa;
        public string Option3PreviewEn;
        public int Option1SilverCost;
        public string Option1RewardDefName;
        public int Option1RewardCount;
        public int CreatedDay;
        public bool Resolved;
        public int ResolvedDay = -1;
        public int ChosenOptionIndex;
        public string OutcomeNoteJa;
        public string OutcomeNoteEn;

        public DistrictEncounterEventRecord()
        {
            this.EncounterId = string.Empty;
            this.CultureKey = string.Empty;
            this.VariantIndex = 0;
            this.TitleJa = string.Empty;
            this.TitleEn = string.Empty;
            this.BodyJa = string.Empty;
            this.BodyEn = string.Empty;
            this.Option1LabelJa = string.Empty;
            this.Option1LabelEn = string.Empty;
            this.Option1PreviewJa = string.Empty;
            this.Option1PreviewEn = string.Empty;
            this.Option2LabelJa = string.Empty;
            this.Option2LabelEn = string.Empty;
            this.Option2PreviewJa = string.Empty;
            this.Option2PreviewEn = string.Empty;
            this.Option3LabelJa = string.Empty;
            this.Option3LabelEn = string.Empty;
            this.Option3PreviewJa = string.Empty;
            this.Option3PreviewEn = string.Empty;
            this.Option1SilverCost = 40;
            this.Option1RewardDefName = string.Empty;
            this.Option1RewardCount = 0;
            this.CreatedDay = 0;
            this.Resolved = false;
            this.ChosenOptionIndex = 0;
            this.OutcomeNoteJa = string.Empty;
            this.OutcomeNoteEn = string.Empty;
        }

        public void ExposeData()
        {
            Scribe_Values.Look<string>(ref this.EncounterId, "INH_DistrictEnc_EvId", string.Empty, false);
            Scribe_Values.Look<string>(ref this.CultureKey, "INH_DistrictEnc_EvCultureKey", string.Empty, false);
            Scribe_Values.Look<int>(ref this.VariantIndex, "INH_DistrictEnc_EvVariantIndex", 0, false);
            Scribe_Values.Look<string>(ref this.TitleJa, "INH_DistrictEnc_EvTitleJa", string.Empty, false);
            Scribe_Values.Look<string>(ref this.TitleEn, "INH_DistrictEnc_EvTitleEn", string.Empty, false);
            Scribe_Values.Look<string>(ref this.BodyJa, "INH_DistrictEnc_EvBodyJa", string.Empty, false);
            Scribe_Values.Look<string>(ref this.BodyEn, "INH_DistrictEnc_EvBodyEn", string.Empty, false);
            Scribe_Values.Look<string>(ref this.Option1LabelJa, "INH_DistrictEnc_EvOpt1LabelJa", string.Empty, false);
            Scribe_Values.Look<string>(ref this.Option1LabelEn, "INH_DistrictEnc_EvOpt1LabelEn", string.Empty, false);
            Scribe_Values.Look<string>(ref this.Option1PreviewJa, "INH_DistrictEnc_EvOpt1PrevJa", string.Empty, false);
            Scribe_Values.Look<string>(ref this.Option1PreviewEn, "INH_DistrictEnc_EvOpt1PrevEn", string.Empty, false);
            Scribe_Values.Look<string>(ref this.Option2LabelJa, "INH_DistrictEnc_EvOpt2LabelJa", string.Empty, false);
            Scribe_Values.Look<string>(ref this.Option2LabelEn, "INH_DistrictEnc_EvOpt2LabelEn", string.Empty, false);
            Scribe_Values.Look<string>(ref this.Option2PreviewJa, "INH_DistrictEnc_EvOpt2PrevJa", string.Empty, false);
            Scribe_Values.Look<string>(ref this.Option2PreviewEn, "INH_DistrictEnc_EvOpt2PrevEn", string.Empty, false);
            Scribe_Values.Look<string>(ref this.Option3LabelJa, "INH_DistrictEnc_EvOpt3LabelJa", string.Empty, false);
            Scribe_Values.Look<string>(ref this.Option3LabelEn, "INH_DistrictEnc_EvOpt3LabelEn", string.Empty, false);
            Scribe_Values.Look<string>(ref this.Option3PreviewJa, "INH_DistrictEnc_EvOpt3PrevJa", string.Empty, false);
            Scribe_Values.Look<string>(ref this.Option3PreviewEn, "INH_DistrictEnc_EvOpt3PrevEn", string.Empty, false);
            Scribe_Values.Look<int>(ref this.Option1SilverCost, "INH_DistrictEnc_EvOpt1SilverCost", 40, false);
            Scribe_Values.Look<string>(ref this.Option1RewardDefName, "INH_DistrictEnc_EvOpt1RewardDef", string.Empty, false);
            Scribe_Values.Look<int>(ref this.Option1RewardCount, "INH_DistrictEnc_EvOpt1RewardCount", 0, false);
            Scribe_Values.Look<int>(ref this.CreatedDay, "INH_DistrictEnc_EvCreatedDay", 0, false);
            Scribe_Values.Look<bool>(ref this.Resolved, "INH_DistrictEnc_EvResolved", false, false);
            Scribe_Values.Look<int>(ref this.ResolvedDay, "INH_DistrictEnc_EvResolvedDay", -1, false);
            Scribe_Values.Look<int>(ref this.ChosenOptionIndex, "INH_DistrictEnc_EvChosenOption", 0, false);
            Scribe_Values.Look<string>(ref this.OutcomeNoteJa, "INH_DistrictEnc_EvOutcomeJa", string.Empty, false);
            Scribe_Values.Look<string>(ref this.OutcomeNoteEn, "INH_DistrictEnc_EvOutcomeEn", string.Empty, false);
        }
    }

    public sealed class RimWorld17DistrictEncounterAndHospitalityController : WorldComponent
    {
        public const int MaxActiveGuests = 2;
        public const int GuestInviteSilverCost = 120;
        public const int GuestContractDays = 10;
        public const int GuestMidtermGiftDay = 5;
        public const int GuestCompletionGoodwillGain = 5;
        public const int MarketCycleIntervalDays = 5;
        public const int MaxJournalEntries = 25;
        public const int MaxDropPodBatchItems = 500;
        private const int TickCheckInterval = 250;

        public static readonly string[] CanonicalCultureKeys = new string[]
        {
            "starmound",
            "irontree",
            "forge",
            "whitecrown",
            "tidering",
            "skymark"
        };

        private List<CityMarketMemoRecord> marketMemos;
        private List<CulturalGuestSpecialistRecord> activeGuests;
        private List<PaidFlowOrder> districtOrders = new List<PaidFlowOrder>();
        private DistrictEncounterEventRecord currentEncounter;
        private bool resolvingEncounter;
        private List<string> travelJournal;
        private int totalEncountersResolved;
        private int totalGuestsHosted;
        private int lastProcessedDay;
        private int lastMarketCycleDay;
        private int encounterSequence;
        private int guestSequence;
        private int tickAccumulator;

        public RimWorld17DistrictEncounterAndHospitalityController(RimWorld.Planet.World world)
            : base(world)
        {
            this.marketMemos = new List<CityMarketMemoRecord>();
            this.activeGuests = new List<CulturalGuestSpecialistRecord>();
            this.currentEncounter = null;
            this.travelJournal = new List<string>();
            this.totalEncountersResolved = 0;
            this.totalGuestsHosted = 0;
            this.lastProcessedDay = 0;
            this.lastMarketCycleDay = 0;
            this.encounterSequence = 0;
            this.guestSequence = 0;
            this.tickAccumulator = 0;
        }

        public static RimWorld17DistrictEncounterAndHospitalityController Current
        {
            get
            {
                if (Find.World == null)
                {
                    return null;
                }
                return Find.World.GetComponent<RimWorld17DistrictEncounterAndHospitalityController>();
            }
        }

        public List<CityMarketMemoRecord> MarketMemos
        {
            get
            {
                this.EnsureInitialized();
                return this.marketMemos;
            }
        }

        public List<CulturalGuestSpecialistRecord> ActiveGuests
        {
            get
            {
                this.EnsureInitialized();
                return this.activeGuests;
            }
        }

        public DistrictEncounterEventRecord CurrentEncounter
        {
            get
            {
                this.EnsureInitialized();
                return this.currentEncounter;
            }
        }

        public static string TravelNote(int day, bool ja)
        {
            return ReviewedContent.Lore("City", day - 1, ja ? "【見聞録・滞在客の噂】" : "[Tales from visiting travelers]");
        }

        public List<string> TravelJournal
        {
            get
            {
                this.EnsureInitialized();
                return this.travelJournal;
            }
        }

        public int TotalEncountersResolved
        {
            get { return this.totalEncountersResolved; }
        }

        public int TotalGuestsHosted
        {
            get { return this.totalGuestsHosted; }
        }

        public int LastMarketCycleDay
        {
            get { return this.lastMarketCycleDay; }
        }

        public override void FinalizeInit(bool fromLoad)
        {
            base.FinalizeInit(fromLoad);
            this.EnsureInitialized();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look<CityMarketMemoRecord>(ref this.marketMemos, "INH_DistrictEnc_MarketMemos", LookMode.Deep);
            Scribe_Collections.Look<CulturalGuestSpecialistRecord>(ref this.activeGuests, "INH_DistrictEnc_ActiveGuests", LookMode.Deep);
            Scribe_Collections.Look(ref districtOrders, "inhDistrictOrders", LookMode.Deep);
            if (districtOrders == null) districtOrders = new List<PaidFlowOrder>();
            Scribe_Deep.Look<DistrictEncounterEventRecord>(ref this.currentEncounter, "INH_DistrictEnc_CurrentEncounter");
            Scribe_Collections.Look<string>(ref this.travelJournal, "INH_DistrictEnc_TravelJournal", LookMode.Value);
            Scribe_Values.Look<int>(ref this.totalEncountersResolved, "INH_DistrictEnc_TotalEncountersResolved", 0, false);
            Scribe_Values.Look<int>(ref this.totalGuestsHosted, "INH_DistrictEnc_TotalGuestsHosted", 0, false);
            Scribe_Values.Look<int>(ref this.lastProcessedDay, "INH_DistrictEnc_LastProcessedDay", 0, false);
            Scribe_Values.Look<int>(ref this.lastMarketCycleDay, "INH_DistrictEnc_LastMarketCycleDay", 0, false);
            Scribe_Values.Look<int>(ref this.encounterSequence, "INH_DistrictEnc_EncounterSequence", 0, false);
            Scribe_Values.Look<int>(ref this.guestSequence, "INH_DistrictEnc_GuestSequence", 0, false);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                this.EnsureInitialized();
            }
        }

        public override void WorldComponentTick()
        {
            base.WorldComponentTick();
            this.tickAccumulator++;
            if (this.tickAccumulator < TickCheckInterval)
            {
                return;
            }
            this.tickAccumulator = 0;

            this.EnsureInitialized();
            foreach (var gift in districtOrders)
                if (gift != null && gift.Choice == "gift" && gift.State == "ready") SendGift(gift);
            int currentDay = this.GetCurrentCampaignDay();
            if (this.lastProcessedDay <= 0)
            {
                this.lastProcessedDay = currentDay;
                return;
            }

            if (currentDay <= this.lastProcessedDay)
            {
                return;
            }

            int elapsedDays = currentDay - this.lastProcessedDay;
            this.lastProcessedDay = currentDay;
            this.AdvanceActiveGuests(elapsedDays, currentDay);

            if (currentDay - this.lastMarketCycleDay >= MarketCycleIntervalDays)
            {
                this.RefreshMarketMemos(false);
            }
        }

        public int GetCurrentCampaignDay()
        {
            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            if (host != null && host.IsEnabled && host.Campaign != null)
            {
                int day = host.Campaign.CurrentDay;
                return day > 0 ? day : 1;
            }

            if (Find.TickManager != null)
            {
                return (Find.TickManager.TicksGame / 60000) + 1;
            }

            return 1;
        }

        public int GetAvailableColonySilver()
        {
            return HomePayment.Current.Count(ThingDefOf.Silver);
        }

        private int EncounterDay()
        {
            var host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            if (host != null && host.IsEnabled && host.Campaign != null)
                return Math.Max(0, host.Campaign.CurrentDay);
            return this.GetCurrentCampaignDay();
        }

        public string DrawNextCityEncounter(string cultureKey)
        {
            if (!Prefs.DevMode && !RimWorld17ExchangeWorld11.OnSite(cultureKey)) return "現地の地区に入ってください。";
            this.EnsureInitialized();
            string normalizedKey = NormalizeCultureKey(cultureKey);
            bool ja = IsJapanese();
            int currentDay = EncounterDay();
            if (resolvingEncounter || (currentEncounter != null && !currentEncounter.Resolved))
                return ja ? "先に現在の交流を解決してください。" : "Resolve the current encounter first.";
            if (currentEncounter != null &&
                currentDay <= Math.Max(currentEncounter.CreatedDay, currentEncounter.ResolvedDay))
                return ja ? "次の交流は翌日以降です。" : "The next encounter is available tomorrow.";
            if (encounterSequence < 0 || encounterSequence == int.MaxValue)
                return ja ? "交流の連番を確認してください。" : "Encounter sequence unavailable.";

            if (currentEncounter != null && !currentEncounter.Resolved && PaidFlowOrder.Exists(districtOrders, currentEncounter.EncounterId))
                return ja ? "支払済みの交流を先に確認してください。" : "Check the paid encounter first.";
            if (encounterSequence < 0 || encounterSequence == Int32.MaxValue) return ja ? "交流番号を確認してください。" : "Check encounter sequence.";
            this.encounterSequence++;
            int variant = this.encounterSequence % 2;
            DistrictEncounterEventRecord ev = this.BuildEncounterRecord(normalizedKey, variant, currentDay, this.encounterSequence);
            this.currentEncounter = ev;

            CityMarketMemoRecord memo = this.FindMarketMemo(normalizedKey);
            if (memo != null)
            {
                memo.LastVisitedDay = currentDay;
            }

            if (ja)
            {
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}（{1}）の都市地区交流イベント「{2}」が発生しました。",
                    GetCultureName(normalizedKey, true),
                    GetCapitalName(normalizedKey, true),
                    ev.TitleJa);
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "District encounter drawn in {0} ({1}): {2}.",
                GetCultureName(normalizedKey, false),
                GetCapitalName(normalizedKey, false),
                ev.TitleEn);
        }

        private PaidFlowOrder OrderFor(string id)
        {
            PaidFlowOrder result = null;
            foreach (var order in districtOrders)
            {
                if (order == null || String.IsNullOrEmpty(order.Id)) return null;
                if (order.Id != id) continue;
                if (result != null) return null;
                result = order;
            }
            return result;
        }

        internal bool CanChoose(DistrictEncounterEventRecord ev, int choice)
        {
            if (ev == null || ev != currentEncounter || ev.Resolved || choice < 1 || choice > 3 ||
                encounterSequence <= 0 || Array.IndexOf(CanonicalCultureKeys, ev.CultureKey) < 0) return false;
            var expected = BuildEncounterRecord(ev.CultureKey, encounterSequence % 2, ev.CreatedDay, encounterSequence);
            if (expected.EncounterId != ev.EncounterId || ev.VariantIndex != expected.VariantIndex) return false;
            bool recorded = PaidFlowOrder.Exists(districtOrders, ev.EncounterId);
            if (choice != 1) return !recorded && ev.ChosenOptionIndex == 0;
            if (expected.Option1SilverCost != ev.Option1SilverCost || expected.Option1RewardDefName != ev.Option1RewardDefName ||
                expected.Option1RewardCount != ev.Option1RewardCount) return false;
            if (!recorded) return ev.ChosenOptionIndex == 0 && GetAvailableColonySilver() >= expected.Option1SilverCost &&
                PaidFlowOrder.CanSend(ev.Option1RewardDefName, ev.Option1RewardCount);
            var order = OrderFor(ev.EncounterId);
            return order != null && ev.ChosenOptionIndex == 1 && order.State == "ready" && order.Target >= 0 &&
                order.Matches(ev.EncounterId, ev.CultureKey, "participate", expected.Option1RewardDefName,
                    expected.Option1RewardCount, expected.Option1SilverCost);
        }
        public string ResolveCurrentEncounter(int optionIndex)
        {
            if (resolvingEncounter) return IsJapanese() ? "交流を処理中です。" : "Encounter in progress.";
            resolvingEncounter = true;
            try { return ResolveEncounterCore(optionIndex); }
            finally { resolvingEncounter = false; }
        }

        private string ResolveEncounterCore(int optionIndex)
        {
            this.EnsureInitialized();
            bool ja = IsJapanese();

            if (this.currentEncounter == null)
            {
                return ja
                    ? "現在発生中の都市交流イベントはありません。"
                    : "There is no active district encounter to resolve.";
            }

            if (this.currentEncounter.Resolved)
            {
                return ja
                    ? "この交流イベントはすでに解決済みです。新しいイベントを引いてください。"
                    : "This encounter has already been resolved. Draw a new encounter first.";
            }

            if (optionIndex < 1 || optionIndex > 3)
            {
                return ja ? "無効な選択肢です。" : "Invalid encounter option.";
            }

            if (!Prefs.DevMode && !RimWorld17ExchangeWorld11.OnSite(currentEncounter.CultureKey)) return "現地の地区に入ってください。";
            if (!CanChoose(currentEncounter, optionIndex))
                return ja ? "交流の注文と使用可能な銀を確認してください。" : "Check encounter order and available silver.";
            int currentDay = this.GetCurrentCampaignDay();
            string cultureKey = NormalizeCultureKey(this.currentEncounter.CultureKey);
            string cultureJa = GetCultureName(cultureKey, true);
            string cultureEn = GetCultureName(cultureKey, false);
            string capitalJa = GetCapitalName(cultureKey, true);
            string capitalEn = GetCapitalName(cultureKey, false);

            if (optionIndex == 1)
            {
                int silverCost = this.currentEncounter.Option1SilverCost;
                var ev = currentEncounter;
                var order = OrderFor(ev.EncounterId);
                if (order == null)
                {
                    Map home = FindHomeMap();
                    if (!PaidFlowOrder.ValidDestination(home)) return ja ? "本拠地がありません。" : "Home unavailable.";
                    order = PaidFlowOrder.Create(ev.EncounterId, cultureKey, "participate", home, ev.Option1RewardDefName, ev.Option1RewardCount);
                    if (!order.Pay(districtOrders, new Map[] { home }, ThingDefOf.Silver, null, silverCost))
                        return ja ? "支払記録を確認してください。" : "Check payment.";
                    ev.ChosenOptionIndex = 1;
                }
                if (!order.Send(false))
                    return ja ? "支払済みです。発送記録を確認してください。" : "Paid. Check dispatch status.";
                order.State = "done";
                ev.ResolvedDay = currentDay;
                ev.Resolved = true;
                this.totalEncountersResolved++;
                string relationMsg = this.TryImproveNationRelation(cultureKey, 6);
                string rewardLabelJa = this.GetThingDisplayLabel(order.Item, true);
                string rewardLabelEn = this.GetThingDisplayLabel(order.Item, false);
                this.currentEncounter.OutcomeNoteJa = string.Format(
                    CultureInfo.InvariantCulture,
                    "銀 {0} を拠出して参加。{1}の記念物資「{2} x{3}」を本拠地へ発送しました。",
                    silverCost,
                    GetNationName(cultureKey, true),
                    rewardLabelJa,
                    order.Total);
                this.currentEncounter.OutcomeNoteEn = string.Format(
                    CultureInfo.InvariantCulture,
                    "Contributed {0} silver. Dispatched {2} x{3} from {1}.",
                    silverCost,
                    GetNationName(cultureKey, false),
                    rewardLabelEn,
                    order.Total);

                string journalJa = string.Format(
                    CultureInfo.InvariantCulture,
                    "[第{0}日] {1}・{2}「{3}」へ深く参加（銀-{4}／{5} x{6}）。",
                    currentDay,
                    cultureJa,
                    capitalJa,
                    this.currentEncounter.TitleJa,
                    silverCost,
                    rewardLabelJa,
                    this.currentEncounter.Option1RewardCount);
                string journalEn = string.Format(
                    CultureInfo.InvariantCulture,
                    "[Day {0}] Joined {1} ({2}) '{3}' (-{4} silver, {5} x{6}).",
                    currentDay,
                    cultureEn,
                    capitalEn,
                    this.currentEncounter.TitleEn,
                    silverCost,
                    rewardLabelEn,
                    this.currentEncounter.Option1RewardCount);
                this.AppendJournal(ja ? journalJa : journalEn);

                string letterTitle = ja
                    ? string.Format(CultureInfo.InvariantCulture, "都市交流：{0}", this.currentEncounter.TitleJa)
                    : string.Format(CultureInfo.InvariantCulture, "District Encounter: {0}", this.currentEncounter.TitleEn);
                string letterBody = ja
                    ? this.currentEncounter.OutcomeNoteJa + (string.IsNullOrEmpty(relationMsg) ? string.Empty : "\n" + relationMsg)
                    : this.currentEncounter.OutcomeNoteEn + (string.IsNullOrEmpty(relationMsg) ? string.Empty : "\n" + relationMsg);
                this.SendSafeLetter(letterTitle, letterBody, LetterDefOf.PositiveEvent);

                return ja ? this.currentEncounter.OutcomeNoteJa : this.currentEncounter.OutcomeNoteEn;
            }

            if (optionIndex == 2)
            {
                this.currentEncounter.ResolvedDay = currentDay;
                this.currentEncounter.Resolved = true;
                this.currentEncounter.ChosenOptionIndex = 2;
                string relationMsg = String.Empty;
                this.RefreshSingleCultureMemo(cultureKey, currentDay, true);

                this.currentEncounter.OutcomeNoteJa = string.Format(
                    CultureInfo.InvariantCulture,
                    "現地の技術と噂を丁寧に聞き取った。{0}の市況メモを更新しました。",
                    capitalJa,
                    GetNationName(cultureKey, true));
                this.currentEncounter.OutcomeNoteEn = string.Format(
                    CultureInfo.InvariantCulture,
                    "Gathered local techniques and trade rumors. Updated {0} market memo.",
                    capitalEn,
                    GetNationName(cultureKey, false));

                this.totalEncountersResolved++;

                string journalJa = string.Format(
                    CultureInfo.InvariantCulture,
                    "[第{0}日] {1}・{2}「{3}」で市況と噂を収集（市況メモ更新）。",
                    currentDay,
                    cultureJa,
                    capitalJa,
                    this.currentEncounter.TitleJa);
                string journalEn = string.Format(
                    CultureInfo.InvariantCulture,
                    "[Day {0}] Gathered market rumors at {1} ({2}) '{3}' (memo updated).",
                    currentDay,
                    cultureEn,
                    capitalEn,
                    this.currentEncounter.TitleEn);
                this.AppendJournal(ja ? journalJa : journalEn);

                string letterTitle = ja
                    ? string.Format(CultureInfo.InvariantCulture, "市況聞取：{0}", this.currentEncounter.TitleJa)
                    : string.Format(CultureInfo.InvariantCulture, "Market Inquiry: {0}", this.currentEncounter.TitleEn);
                string letterBody = ja
                    ? this.currentEncounter.OutcomeNoteJa + (string.IsNullOrEmpty(relationMsg) ? string.Empty : "\n" + relationMsg)
                    : this.currentEncounter.OutcomeNoteEn + (string.IsNullOrEmpty(relationMsg) ? string.Empty : "\n" + relationMsg);
                this.SendSafeLetter(letterTitle, letterBody, LetterDefOf.NeutralEvent);

                return ja ? this.currentEncounter.OutcomeNoteJa : this.currentEncounter.OutcomeNoteEn;
            }

            this.currentEncounter.ResolvedDay = currentDay;
            this.currentEncounter.Resolved = true;
            this.currentEncounter.ChosenOptionIndex = 3;
            this.currentEncounter.OutcomeNoteJa = string.Format(
                CultureInfo.InvariantCulture,
                "{0}の街角の風景を静かに見送り、旅日記へ書き留めた。",
                capitalJa);
            this.currentEncounter.OutcomeNoteEn = string.Format(
                CultureInfo.InvariantCulture,
                "Quietly observed the scene in {0} and recorded the memory in the travel journal.",
                capitalEn);

            this.totalEncountersResolved++;

            string journal3Ja = string.Format(
                CultureInfo.InvariantCulture,
                "[第{0}日] {1}・{2}「{3}」を静かに見送り、旅日記へ記録した。",
                currentDay,
                cultureJa,
                capitalJa,
                this.currentEncounter.TitleJa);
            string journal3En = string.Format(
                CultureInfo.InvariantCulture,
                "[Day {0}] Quietly observed {1} ({2}) '{3}' and noted it in the journal.",
                currentDay,
                cultureEn,
                capitalEn,
                this.currentEncounter.TitleEn);
            this.AppendJournal(ja ? journal3Ja : journal3En);

            return ja ? this.currentEncounter.OutcomeNoteJa : this.currentEncounter.OutcomeNoteEn;
        }

        public string InviteCulturalGuest(string cultureKey)
        {
            if (!Prefs.DevMode && !RimWorld17ExchangeWorld11.OnSite(cultureKey)) return "現地の地区に入ってください。";
            this.EnsureInitialized();
            bool ja = IsJapanese();
            string normalizedKey = NormalizeCultureKey(cultureKey);

            if (this.activeGuests.Count >= MaxActiveGuests)
            {
                return ja
                    ? string.Format(CultureInfo.InvariantCulture, "短期客員協力者は同時に最大 {0} 名まで招聘できます。", MaxActiveGuests)
                    : string.Format(CultureInfo.InvariantCulture, "You can host at most {0} cultural guest specialists at once.", MaxActiveGuests);
            }

            for (int i = 0; i < this.activeGuests.Count; i++)
            {
                CulturalGuestSpecialistRecord existing = this.activeGuests[i];
                if (existing != null && string.Equals(existing.CultureKey, normalizedKey, StringComparison.OrdinalIgnoreCase))
                {
                    return ja
                        ? string.Format(CultureInfo.InvariantCulture, "{0}の客員協力者はすでに滞在中です。", GetCultureName(normalizedKey, true))
                        : string.Format(CultureInfo.InvariantCulture, "A specialist from {0} is already staying with you.", GetCultureName(normalizedKey, false));
                }
            }

            if (guestSequence < 0 || guestSequence == Int32.MaxValue || Array.IndexOf(CanonicalCultureKeys, cultureKey) < 0)
                return ja ? "招聘記録を確認してください。" : "Invalid invitation.";
            int currentDay = this.GetCurrentCampaignDay();
            var guest = BuildGuestRecord(normalizedKey, currentDay, guestSequence + 1);
            var order = PaidFlowOrder.Create(guest.GuestId, normalizedKey, "gift", null, guest.GiftThingDefName, guest.GiftCount);
            Map home = FindHomeMap();
            if (home == null || !PaidFlowOrder.CanSend(order.Item, order.Total) ||
                !order.Pay(districtOrders, new Map[] { home }, ThingDefOf.Silver, null, GuestInviteSilverCost))
                return ja ? "使用可能な銀と招聘記録を確認してください。" : "Check spendable silver and invitation.";
            order.State = "waiting";
            guestSequence++;
            activeGuests.Add(guest);

            string journalEntry = ja
                ? string.Format(
                    CultureInfo.InvariantCulture,
                    "[第{0}日] {1}の客員「{2}（{3}）」を {4} 日間の短期協力者として招聘（銀-{5}）。",
                    currentDay,
                    GetCultureName(normalizedKey, true),
                    guest.RoleTitleJa,
                    guest.GuestNameJa,
                    guest.TotalDurationDays,
                    GuestInviteSilverCost)
                : string.Format(
                    CultureInfo.InvariantCulture,
                    "[Day {0}] Invited {1} specialist '{2} ({3})' for {4} days (-{5} silver).",
                    currentDay,
                    GetCultureName(normalizedKey, false),
                    guest.RoleTitleEn,
                    guest.GuestNameEn,
                    guest.TotalDurationDays,
                    GuestInviteSilverCost);
            this.AppendJournal(journalEntry);

            string letterTitle = ja
                ? string.Format(CultureInfo.InvariantCulture, "客員招聘：{0}", guest.RoleTitleJa)
                : string.Format(CultureInfo.InvariantCulture, "Guest Invited: {0}", guest.RoleTitleEn);
            string letterBody = ja
                ? string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}（{1}）より短期客員協力者「{2}（{3}）」を {4} 日間招聘しました。\n5 日目に支援物資のドロップポッドが届き、10 日目の契約満了時に{5}との友好度が +{6} 上昇します。",
                    GetCultureName(normalizedKey, true),
                    GetCapitalName(normalizedKey, true),
                    guest.RoleTitleJa,
                    guest.GuestNameJa,
                    guest.TotalDurationDays,
                    GetNationName(normalizedKey, true),
                    GuestCompletionGoodwillGain)
                : string.Format(
                    CultureInfo.InvariantCulture,
                    "Invited {0} ({1}) specialist '{2} ({3})' for {4} days.\nA supply drop pod arrives on day 5, and completing the 10-day stay grants +{6} relation with {5}.",
                    GetCultureName(normalizedKey, false),
                    GetCapitalName(normalizedKey, false),
                    guest.RoleTitleEn,
                    guest.GuestNameEn,
                    guest.TotalDurationDays,
                    GetNationName(normalizedKey, false),
                    GuestCompletionGoodwillGain);
            this.SendSafeLetter(letterTitle, letterBody, LetterDefOf.PositiveEvent);

            return ja
                ? string.Format(CultureInfo.InvariantCulture, "{0}「{1}」を招聘しました（残り {2} 日）。", guest.RoleTitleJa, guest.GuestNameJa, guest.RemainingDays)
                : string.Format(CultureInfo.InvariantCulture, "Invited {0} '{1}' ({2} days remaining).", guest.RoleTitleEn, guest.GuestNameEn, guest.RemainingDays);
        }

        public string RefreshMarketMemos(bool manualInquiry)
        {
            this.EnsureInitialized();
            bool ja = IsJapanese();
            int currentDay = this.GetCurrentCampaignDay();
            if (!manualInquiry) this.lastMarketCycleDay = currentDay - currentDay % MarketCycleIntervalDays;

            for (int i = 0; i < CanonicalCultureKeys.Length; i++)
            {
                this.RefreshSingleCultureMemo(CanonicalCultureKeys[i], currentDay, false);
            }

            return ja
                ? string.Format(CultureInfo.InvariantCulture, "第 {0} 日時点の六文化・市況メモを最新化しました。", currentDay)
                : string.Format(CultureInfo.InvariantCulture, "Updated six-culture market memos as of Day {0}.", currentDay);
        }

        public static string NormalizeCultureKey(string cultureKey)
        {
            if (string.IsNullOrEmpty(cultureKey))
            {
                return "starmound";
            }

            string lower = cultureKey.Trim().ToLowerInvariant();
            for (int i = 0; i < CanonicalCultureKeys.Length; i++)
            {
                if (lower == CanonicalCultureKeys[i] || lower.IndexOf(CanonicalCultureKeys[i], StringComparison.Ordinal) >= 0)
                {
                    return CanonicalCultureKeys[i];
                }
            }

            if (lower.IndexOf("星墓", StringComparison.Ordinal) >= 0 || lower.IndexOf("第一碑庭", StringComparison.Ordinal) >= 0)
            {
                return "starmound";
            }
            if (lower.IndexOf("鉄樹", StringComparison.Ordinal) >= 0 || lower.IndexOf("万根", StringComparison.Ordinal) >= 0)
            {
                return "irontree";
            }
            if (lower.IndexOf("炉", StringComparison.Ordinal) >= 0 || lower.IndexOf("千炉環", StringComparison.Ordinal) >= 0)
            {
                return "forge";
            }
            if (lower.IndexOf("白冠", StringComparison.Ordinal) >= 0)
            {
                return "whitecrown";
            }
            if (lower.IndexOf("潮環", StringComparison.Ordinal) >= 0 || lower.IndexOf("分水", StringComparison.Ordinal) >= 0)
            {
                return "tidering";
            }
            if (lower.IndexOf("空標", StringComparison.Ordinal) >= 0 || lower.IndexOf("灯群台", StringComparison.Ordinal) >= 0)
            {
                return "skymark";
            }

            return "starmound";
        }

        public static string GetCultureName(string cultureKey, bool ja)
        {
            string key = NormalizeCultureKey(cultureKey);
            if (key == "starmound") return ja ? "星墓" : "Starmound";
            if (key == "irontree") return ja ? "鉄樹" : "Irontree";
            if (key == "forge") return ja ? "炉" : "Forge";
            if (key == "whitecrown") return ja ? "白冠" : "Whitecrown";
            if (key == "tidering") return ja ? "潮環" : "Tidering";
            return ja ? "空標" : "Skymark";
        }

        public static string GetNationName(string cultureKey, bool ja)
        {
            string key = NormalizeCultureKey(cultureKey);
            if (key == "starmound") return ja ? "碑原評議会" : "Stelefield Council";
            if (key == "irontree") return ja ? "根海共同体" : "Rootsea Commonwealth";
            if (key == "forge") return ja ? "炉路氏族連盟" : "Forgeroad Clan League";
            if (key == "whitecrown") return ja ? "白冠諸侯盟約" : "Whitecrown Compact";
            if (key == "tidering") return ja ? "潮衡水務連邦" : "Tidebalance Hydro-Federation";
            return ja ? "遠標観測同盟" : "Farbeacon Observatory League";
        }

        public static string GetCapitalName(string cultureKey, bool ja)
        {
            string key = NormalizeCultureKey(cultureKey);
            if (key == "starmound") return ja ? "第一碑庭" : "First Stele Court";
            if (key == "irontree") return ja ? "万根の庭" : "Garden of Ten Thousand Roots";
            if (key == "forge") return ja ? "千炉環" : "Thousand-Hearth Ring";
            if (key == "whitecrown") return ja ? "白冠の座" : "Seat of Whitecrown";
            if (key == "tidering") return ja ? "分水の都" : "City of Divided Waters";
            return ja ? "灯群台" : "Lantern Array";
        }

        public static string GetGuestRoleTitle(string cultureKey, bool ja)
        {
            string key = NormalizeCultureKey(cultureKey);
            if (key == "starmound") return ja ? "星墓の記録官" : "Starmound Archivist";
            if (key == "irontree") return ja ? "鉄樹の農林技師" : "Irontree Agro-Forester";
            if (key == "forge") return ja ? "炉の鍛造師範" : "Forge Master Smith";
            if (key == "whitecrown") return ja ? "白冠の巡回医師" : "Whitecrown Circuit Physician";
            if (key == "tidering") return ja ? "潮環の水利商" : "Tidering Hydraulic Merchant";
            return ja ? "空標の気象測量士" : "Skymark Weather Surveyor";
        }

        public static string GetGuestBenefitDescription(string cultureKey, bool ja)
        {
            string key = NormalizeCultureKey(cultureKey);
            if (key == "starmound")
            {
                return ja
                    ? "5日目：工業コンポーネント x3 進呈／10日目満了：碑原評議会 友好 +5"
                    : "Day 5: Components x3 drop pod / Day 10: Stelefield Council relation +5";
            }
            if (key == "irontree")
            {
                return ja
                    ? "5日目：薬草 x12 進呈／10日目満了：根海共同体 友好 +5"
                    : "Day 5: Herbal Medicine x12 drop pod / Day 10: Rootsea Commonwealth relation +5";
            }
            if (key == "forge")
            {
                return ja
                    ? "5日目：スチール x90 進呈／10日目満了：炉路氏族連盟 友好 +5"
                    : "Day 5: Steel x90 drop pod / Day 10: Forgeroad Clan League relation +5";
            }
            if (key == "whitecrown")
            {
                return ja
                    ? "5日目：医薬品 x6 進呈／10日目満了：白冠諸侯盟約 友好 +5"
                    : "Day 5: Industrial Medicine x6 drop pod / Day 10: Whitecrown Compact relation +5";
            }
            if (key == "tidering")
            {
                return ja
                    ? "5日目：非常用保存食 x10 進呈／10日目満了：潮衡水務連邦 友好 +5"
                    : "Day 5: Survival Meals x10 drop pod / Day 10: Tidebalance Hydro-Federation relation +5";
            }
            return ja
                ? "5日目：工業コンポーネント x3 進呈／10日目満了：遠標観測同盟 友好 +5"
                : "Day 5: Components x3 drop pod / Day 10: Farbeacon Observatory League relation +5";
        }

        private void EnsureInitialized()
        {
            if (this.marketMemos == null)
            {
                this.marketMemos = new List<CityMarketMemoRecord>();
            }
            if (this.activeGuests == null)
            {
                this.activeGuests = new List<CulturalGuestSpecialistRecord>();
            }
            if (this.travelJournal == null)
            {
                this.travelJournal = new List<string>();
            }

            for (int i = this.marketMemos.Count - 1; i >= 0; i--)
            {
                if (this.marketMemos[i] == null)
                {
                    this.marketMemos.RemoveAt(i);
                }
            }
            for (int i = this.activeGuests.Count - 1; i >= 0; i--)
            {
                if (this.activeGuests[i] == null)
                {
                    this.activeGuests.RemoveAt(i);
                }
            }

            int currentDay = this.GetCurrentCampaignDay();
            if (this.lastProcessedDay <= 0)
            {
                this.lastProcessedDay = currentDay;
            }
            if (this.lastMarketCycleDay < 0 || this.lastMarketCycleDay > currentDay)
            {
                this.lastMarketCycleDay = currentDay - currentDay % MarketCycleIntervalDays;
            }

            for (int i = 0; i < CanonicalCultureKeys.Length; i++)
            {
                string key = CanonicalCultureKeys[i];
                if (this.FindMarketMemo(key) == null)
                {
                    CityMarketMemoRecord created = new CityMarketMemoRecord();
                    created.CultureKey = key;
                    created.CityNameJa = GetCapitalName(key, true);
                    created.CityNameEn = GetCapitalName(key, false);
                    this.marketMemos.Add(created);
                    this.RefreshSingleCultureMemo(key, currentDay, false);
                }
            }
        }

        private void SendGift(PaidFlowOrder order)
        {
            if (order == null || order.State != "ready" || order.Choice != "gift" || order != OrderFor(order.Id) ||
                Array.IndexOf(CanonicalCultureKeys, order.Subject) < 0 || !order.Id.StartsWith("GUEST_" + order.Subject + "_", StringComparison.Ordinal)) return;
            var canonical = BuildGuestRecord(order.Subject, 0, 1);
            if (!order.Matches(order.Id, order.Subject, "gift", canonical.GiftThingDefName, canonical.GiftCount,
                order.Sources == "legacy-contract" ? 0 : GuestInviteSilverCost)) return;
            if (order.Left == order.Total && order.Destination(false) == null) order.Target = -1;
            if (!order.Send(true)) return;
            order.State = "done";
            foreach (var guest in activeGuests)
                if (guest != null && guest.GuestId == order.Id) guest.MidtermGiftDelivered = true;
            string note = (IsJapanese() ? "客員の支援物資を発送しました。" : "Guest supplies dispatched. ") + order.Item + " x" + order.Total;
            AppendJournal(note);
            SendSafeLetter(IsJapanese() ? "客員支援物資" : "Guest supplies", note, LetterDefOf.PositiveEvent);
        }
        private void AdvanceActiveGuests(int elapsedDays, int currentDay)
        {
            bool ja = IsJapanese();
            for (int i = this.activeGuests.Count - 1; i >= 0; i--)
            {
                CulturalGuestSpecialistRecord guest = this.activeGuests[i];
                if (guest == null)
                {
                    this.activeGuests.RemoveAt(i);
                    continue;
                }

                guest.RemainingDays -= elapsedDays;
                if (guest.RemainingDays < 0)
                {
                    guest.RemainingDays = 0;
                }

                int stayedDays = guest.TotalDurationDays - guest.RemainingDays;
                if (!guest.MidtermGiftDelivered && stayedDays >= GuestMidtermGiftDay)
                {
                    var order = OrderFor(guest.GuestId);
                    if (order == null && !String.IsNullOrEmpty(guest.GuestId) && !PaidFlowOrder.Exists(districtOrders, guest.GuestId) &&
                        Array.IndexOf(CanonicalCultureKeys, guest.CultureKey) >= 0)
                    {
                        // Existing contracts predate the payment log. Never debit an existing guest.
                        var gift = BuildGuestRecord(guest.CultureKey, currentDay, 1);
                        order = PaidFlowOrder.Create(guest.GuestId, guest.CultureKey, "gift", null, gift.GiftThingDefName, gift.GiftCount);
                        order.Sources = "legacy-contract";
                        order.State = "waiting";
                        districtOrders.Add(order);
                    }
                    if (order != null && order.Subject == guest.CultureKey && order.State == "waiting")
                    {
                        order.State = "ready";
                        SendGift(order);
                    }
                }

                if (guest.RemainingDays <= 0)
                {
                    var paid11 = OrderFor(guest.GuestId); int award11 = paid11 != null && paid11.Subject == guest.CultureKey && paid11.Paid == GuestInviteSilverCost && paid11.Cost == GuestInviteSilverCost ? GuestCompletionGoodwillGain : 0;
                    string relationMsg = award11 == 0 ? String.Empty : this.TryImproveNationRelation(guest.CultureKey, award11);
                    this.totalGuestsHosted++;

                    string finishJournal = ja
                        ? string.Format(
                            CultureInfo.InvariantCulture,
                            "[第{0}日] 客員「{1}（{2}）」が 10 日間の滞在を満了し帰路へ（{3} 友好+{4}）。",
                            currentDay,
                            guest.RoleTitleJa,
                            guest.GuestNameJa,
                            GetNationName(guest.CultureKey, true),
                            award11)
                        : string.Format(
                            CultureInfo.InvariantCulture,
                            "[Day {0}] Guest '{1} ({2})' completed their 10-day stay (+{4} relation with {3}).",
                            currentDay,
                            guest.RoleTitleEn,
                            guest.GuestNameEn,
                            GetNationName(guest.CultureKey, false),
                            award11);
                    this.AppendJournal(finishJournal);

                    string letterTitle = ja
                        ? string.Format(CultureInfo.InvariantCulture, "客員満了：{0}", guest.RoleTitleJa)
                        : string.Format(CultureInfo.InvariantCulture, "Guest Stay Completed: {0}", guest.RoleTitleEn);
                    string letterBody = ja
                        ? string.Format(
                            CultureInfo.InvariantCulture,
                            "{0}の短期客員協力者「{1}（{2}）」が 10 日間の契約を無事に終え、{3}へ帰還しました。感謝の証として{4}との友好度が +{5} 上昇しました。",
                            GetCultureName(guest.CultureKey, true),
                            guest.RoleTitleJa,
                            guest.GuestNameJa,
                            GetCapitalName(guest.CultureKey, true),
                            GetNationName(guest.CultureKey, true),
                            GuestCompletionGoodwillGain)
                        : string.Format(
                            CultureInfo.InvariantCulture,
                            "{0} guest specialist '{1} ({2})' completed the 10-day contract and departed for {3}. Relation with {4} increased by +{5}.",
                            GetCultureName(guest.CultureKey, false),
                            guest.RoleTitleEn,
                            guest.GuestNameEn,
                            GetCapitalName(guest.CultureKey, false),
                            GetNationName(guest.CultureKey, false),
                            GuestCompletionGoodwillGain);
                    if (!string.IsNullOrEmpty(relationMsg))
                    {
                        letterBody = letterBody + "\n" + relationMsg;
                    }
                    this.SendSafeLetter(letterTitle, letterBody, LetterDefOf.PositiveEvent);

                    this.activeGuests.RemoveAt(i);
                }
            }
        }

        private CityMarketMemoRecord FindMarketMemo(string cultureKey)
        {
            string key = NormalizeCultureKey(cultureKey);
            for (int i = 0; i < this.marketMemos.Count; i++)
            {
                CityMarketMemoRecord memo = this.marketMemos[i];
                if (memo != null && string.Equals(memo.CultureKey, key, StringComparison.OrdinalIgnoreCase))
                {
                    return memo;
                }
            }
            return null;
        }

        private void RefreshSingleCultureMemo(string cultureKey, int currentDay, bool markVisited)
        {
            string key = NormalizeCultureKey(cultureKey);
            CityMarketMemoRecord memo = this.FindMarketMemo(key);
            if (memo == null)
            {
                memo = new CityMarketMemoRecord();
                memo.CultureKey = key;
                this.marketMemos.Add(memo);
            }

            memo.CityNameJa = GetCapitalName(key, true);
            memo.CityNameEn = GetCapitalName(key, false);
            memo.LastUpdatedDay = currentDay;
            if (markVisited)
            {
                memo.LastVisitedDay = currentDay;
            }

            int cycle = (currentDay / MarketCycleIntervalDays);
            int cultureOffset = GetCultureIndex(key);
            int phase = (cycle + cultureOffset) % 3;

            int foodBase;
            int steelBase;
            int medBase;
            int craftBase;

            if (key == "starmound")
            {
                memo.SpecialtyJa = "碑文拓本・星暦精密儀";
                memo.SpecialtyEn = "Stele Rubbings & Star Astrolabes";
                foodBase = 1;
                steelBase = 0;
                medBase = 0;
                craftBase = -1;
            }
            else if (key == "irontree")
            {
                memo.SpecialtyJa = "鉄樹樹液・林冠薬草束";
                memo.SpecialtyEn = "Irontree Resin & Canopy Herbs";
                foodBase = -1;
                steelBase = 1;
                medBase = -1;
                craftBase = 0;
            }
            else if (key == "forge")
            {
                memo.SpecialtyJa = "千炉鍛造鋼・耐熱部品";
                memo.SpecialtyEn = "Kiln-Forged Steel & Alloy Parts";
                foodBase = 1;
                steelBase = -1;
                medBase = 1;
                craftBase = -1;
            }
            else if (key == "whitecrown")
            {
                memo.SpecialtyJa = "白冠聖堂薬箱・上質織布";
                memo.SpecialtyEn = "Sanctuary Medkits & Fine Cloth";
                foodBase = 0;
                steelBase = 1;
                medBase = -1;
                craftBase = 0;
            }
            else if (key == "tidering")
            {
                memo.SpecialtyJa = "分水塩蔵糧食・水門真鍮具";
                memo.SpecialtyEn = "Salted Rations & Sluice Brassware";
                foodBase = -1;
                steelBase = 0;
                medBase = 1;
                craftBase = 0;
            }
            else
            {
                memo.SpecialtyJa = "灯群観測鏡・気流記録盤";
                memo.SpecialtyEn = "Beacon Lenses & Wind Charts";
                foodBase = 1;
                steelBase = 0;
                medBase = 0;
                craftBase = -1;
            }

            memo.FoodTrend = ShiftMarketTrend(foodBase, phase == 0 ? 0 : (phase == 1 ? 1 : -1));
            memo.SteelTrend = ShiftMarketTrend(steelBase, phase == 1 ? 0 : (phase == 2 ? 1 : -1));
            memo.MedicineTrend = ShiftMarketTrend(medBase, phase == 2 ? 0 : (phase == 0 ? 1 : -1));
            memo.CraftTrend = ShiftMarketTrend(craftBase, phase == 0 ? -1 : (phase == 1 ? 0 : 1));

            memo.BuyHintJa = BuildTrendHint(memo, -1, true);
            memo.BuyHintEn = BuildTrendHint(memo, -1, false);
            memo.SellHintJa = BuildTrendHint(memo, 1, true);
            memo.SellHintEn = BuildTrendHint(memo, 1, false);
        }

        private static int ShiftMarketTrend(int baseTrend, int delta)
        {
            int combined = baseTrend + delta;
            if (combined > 1)
            {
                return 1;
            }
            if (combined < -1)
            {
                return -1;
            }
            return combined;
        }

        private static string BuildTrendHint(CityMarketMemoRecord memo, int targetTrend, bool ja)
        {
            List<string> labels = new List<string>();
            if (memo.FoodTrend == targetTrend)
            {
                labels.Add(ja ? "食料" : "Food");
            }
            if (memo.SteelTrend == targetTrend)
            {
                labels.Add(ja ? "スチール" : "Steel");
            }
            if (memo.MedicineTrend == targetTrend)
            {
                labels.Add(ja ? "医薬品" : "Medicine");
            }
            if (memo.CraftTrend == targetTrend)
            {
                labels.Add(ja ? "工芸品" : "Crafts");
            }

            if (labels.Count == 0)
            {
                return ja ? "平穏（標準相場）" : "Balanced";
            }

            return string.Join(ja ? "・" : ", ", labels.ToArray());
        }

        private static int GetCultureIndex(string cultureKey)
        {
            string key = NormalizeCultureKey(cultureKey);
            for (int i = 0; i < CanonicalCultureKeys.Length; i++)
            {
                if (CanonicalCultureKeys[i] == key)
                {
                    return i;
                }
            }
            return 0;
        }

        private DistrictEncounterEventRecord BuildEncounterRecord(string cultureKey, int variant, int currentDay, int sequence)
        {
            DistrictEncounterEventRecord ev = new DistrictEncounterEventRecord();
            ev.EncounterId = string.Format(CultureInfo.InvariantCulture, "ENC_{0}_{1}", cultureKey, sequence);
            ev.CultureKey = cultureKey;
            ev.VariantIndex = variant;
            ev.CreatedDay = currentDay;
            ev.Resolved = false;
            ev.ChosenOptionIndex = 0;

            if (cultureKey == "starmound")
            {
                ev.Option1SilverCost = 40;
                ev.Option1RewardDefName = "ComponentIndustrial";
                ev.Option1RewardCount = 2;
                if (variant == 0)
                {
                    ev.TitleJa = "星墓の碑文解読会";
                    ev.TitleEn = "Starmound Stele Decipherment Gathering";
                    ev.BodyJa = "第一碑庭の回廊で、碑原評議会の記録官たちが古碑の星図拓本を広げている。旅人の視点から欠損箇所の照合を手伝ってほしいと声をかけられた。";
                    ev.BodyEn = "Along the colonnade of First Stele Court, archivists of the Stelefield Council spread ancient star-chart rubbings and invite your travelers to compare weathered glyphs.";
                }
                else
                {
                    ev.TitleJa = "第一碑庭の星暦朗読会";
                    ev.TitleEn = "First Stele Court Almanac Reading";
                    ev.BodyJa = "夕暮れの碑庭に灯籠が並び、古き季節の記録を声に出して読み継ぐ集いが開かれている。寄進を添えれば、精密な部品と厚い歓待を受けられそうだ。";
                    ev.BodyEn = "Lanterns line First Stele Court at dusk for a public reading of seasonal chronicles. Offering a modest stipend promises warm hospitality and fine components.";
                }
                ev.Option1LabelJa = "① 碑文照合へ深く参加する";
                ev.Option1LabelEn = "1. Join the decipherment deeply";
                ev.Option1PreviewJa = "費用：銀 40 ／ 効果：碑原評議会 友好 +6、工業コンポーネント x2 ドロップ";
                ev.Option1PreviewEn = "Cost: 40 silver / Effect: Stelefield Council +6 relation, Components x2 drop";
            }
            else if (cultureKey == "irontree")
            {
                ev.Option1SilverCost = 35;
                ev.Option1RewardDefName = "MedicineHerbal";
                ev.Option1RewardCount = 10;
                if (variant == 0)
                {
                    ev.TitleJa = "鉄樹の林冠茶会";
                    ev.TitleEn = "Irontree Canopy Tea Gathering";
                    ev.BodyJa = "万根の庭の大樹の枝間に吊るされた茶席で、根海共同体の世話役が香ばしい樹皮茶を振る舞っている。茶礼に連なれば貴重な薬草束を分けてもらえるという。";
                    ev.BodyEn = "On a suspended tea deck among the boughs of the Garden of Ten Thousand Roots, Rootsea Commonwealth elders pour fragrant bark tea and offer bundled herbs to honored guests.";
                }
                else
                {
                    ev.TitleJa = "万根の庭の樹液採取市";
                    ev.TitleEn = "Myriad Roots Resin Harvest Fair";
                    ev.BodyJa = "朝霧の立ち込める根廊下で、新鮮な鉄樹樹液と薬草が並べられている。共同体の採取作業へ支援金を寄せれば、良質な薬草を譲り受けられそうだ。";
                    ev.BodyEn = "In the misty root galleries, harvesters display fresh resin and medicinal leaves. Contributing a small sum to the harvest yields generous bundles of herbal medicine.";
                }
                ev.Option1LabelJa = "① 茶席・採取の輪へ深く参加する";
                ev.Option1LabelEn = "1. Join the canopy gathering";
                ev.Option1PreviewJa = "費用：銀 35 ／ 効果：根海共同体 友好 +6、薬草 x10 ドロップ";
                ev.Option1PreviewEn = "Cost: 35 silver / Effect: Rootsea Commonwealth +6 relation, Herbal Medicine x10 drop";
            }
            else if (cultureKey == "forge")
            {
                ev.Option1SilverCost = 45;
                ev.Option1RewardDefName = "Steel";
                ev.Option1RewardCount = 75;
                if (variant == 0)
                {
                    ev.TitleJa = "炉の夜間鍛造市";
                    ev.TitleEn = "Forge Night Smithing Market";
                    ev.BodyJa = "千炉環の夜空を焦がす炉火の下、炉路氏族連盟の鍛冶師たちが出来立ての鋼材を競り落とす夜市が開かれている。燃料代を少し差し入れれば良鋼を分けてくれるという。";
                    ev.BodyEn = "Under glowing furnace stacks in the Thousand-Hearth Ring, Forgeroad Clan League smiths hold a night market. Pitching in for coke fuel secures a load of fine steel.";
                }
                else
                {
                    ev.TitleJa = "千炉環の炉火点検祭";
                    ev.TitleEn = "Thousand Furnaces Hearth Inspection";
                    ev.BodyJa = "氏族ごとに炉の火勢を競い合う恒例の点検日だ。祝儀の銀を贈れば、氏族の誇りを込めて鍛えたスチールを本拠地へ送ってくれるだろう。";
                    ev.BodyEn = "Clans gather to test the roar of their hearths. Offering a traditional silver gift earns clan respect and a shipment of forged steel.";
                }
                ev.Option1LabelJa = "① 鍛造市の祝儀を贈り参加する";
                ev.Option1LabelEn = "1. Contribute to the smithing market";
                ev.Option1PreviewJa = "費用：銀 45 ／ 効果：炉路氏族連盟 友好 +6、スチール x75 ドロップ";
                ev.Option1PreviewEn = "Cost: 45 silver / Effect: Forgeroad Clan League +6 relation, Steel x75 drop";
            }
            else if (cultureKey == "whitecrown")
            {
                ev.Option1SilverCost = 45;
                ev.Option1RewardDefName = "MedicineIndustrial";
                ev.Option1RewardCount = 5;
                if (variant == 0)
                {
                    ev.TitleJa = "白冠の聖堂診療奉仕";
                    ev.TitleEn = "Whitecrown Sanctuary Medical Service";
                    ev.BodyJa = "白冠の座の白亜の聖堂前庭で、白冠諸侯盟約の巡回医師たちが旅人へ無償の診療を行っている。薬材基金へ寄付すれば、予備の医療箱を感謝として託される。";
                    ev.BodyEn = "In the chalk-white courtyard of the Seat of Whitecrown, circuit physicians treat weary travelers. Donating to the dispensary fund earns gratitude and surplus medkits.";
                }
                else
                {
                    ev.TitleJa = "白冠の座の巡礼施薬会";
                    ev.TitleEn = "White Crown Pilgrim Dispensary";
                    ev.BodyJa = "鐘の音に合わせて巡礼者へ清潔な包帯と薬瓶が配られている。奉仕の輪に加わり資金を添えれば、諸侯盟約からの厚い信頼と医薬品を得られる。";
                    ev.BodyEn = "As bells chime, clean bandages and tonics are distributed to pilgrims. Supporting the dispensary deepens trust with the Compact and secures industrial medicine.";
                }
                ev.Option1LabelJa = "① 診療奉仕と薬材基金へ参加する";
                ev.Option1LabelEn = "1. Support the sanctuary medical service";
                ev.Option1PreviewJa = "費用：銀 45 ／ 効果：白冠諸侯盟約 友好 +6、医薬品 x5 ドロップ";
                ev.Option1PreviewEn = "Cost: 45 silver / Effect: Whitecrown Compact +6 relation, Medicine x5 drop";
            }
            else if (cultureKey == "tidering")
            {
                ev.Option1SilverCost = 35;
                ev.Option1RewardDefName = "MealSurvivalPack";
                ev.Option1RewardCount = 8;
                if (variant == 0)
                {
                    ev.TitleJa = "潮環の潮見競漕";
                    ev.TitleEn = "Tidering Tide-Watch Regatta";
                    ev.BodyJa = "分水の都の運河に満ち潮が差し込み、潮衡水務連邦の舟人たちが華やかな競漕を繰り広げている。協賛金を贈れば、航海用の保存食を気前よく振る舞ってくれる。";
                    ev.BodyEn = "Rising tides fill the canals of the City of Divided Waters as boatmen of the Tidebalance Hydro-Federation race skiffs. Sponsoring a crew brings cheers and travel rations.";
                }
                else
                {
                    ev.TitleJa = "分水の都の水門開放市";
                    ev.TitleEn = "Divided Waters Sluice Opening Fair";
                    ev.BodyJa = "大水門が開く合図とともに、川船に積まれた塩蔵食料や日用品が岸辺へ並ぶ。市の共催へ銀を寄せれば、良質な非常用保存食を分けてもらえる。";
                    ev.BodyEn = "As the grand sluices open, river barges line the quay with preserved provisions. Contributing to the dockside fair secures a crate of survival meals.";
                }
                ev.Option1LabelJa = "① 競漕・水門市へ協賛して参加する";
                ev.Option1LabelEn = "1. Sponsor and join the canal festival";
                ev.Option1PreviewJa = "費用：銀 35 ／ 効果：潮衡水務連邦 友好 +6、非常用保存食 x8 ドロップ";
                ev.Option1PreviewEn = "Cost: 35 silver / Effect: Tidebalance Hydro-Federation +6 relation, Survival Meals x8 drop";
            }
            else
            {
                ev.Option1SilverCost = 40;
                ev.Option1RewardDefName = "ComponentIndustrial";
                ev.Option1RewardCount = 2;
                if (variant == 0)
                {
                    ev.TitleJa = "空標の灯台星見会";
                    ev.TitleEn = "Skymark Beacon Stargazing Assembly";
                    ev.BodyJa = "灯群台の高みで、遠標観測同盟の観測士たちが澄んだ夜空へ望遠鏡を向けている。観測灯油の費用を分かち合えば、精密な予備部品を譲り受けられそうだ。";
                    ev.BodyEn = "Atop Lantern Array, observers of the Farbeacon Observatory League aim brass lenses at the clear night sky. Sharing lamp-oil costs earns camaraderie and spare components.";
                }
                else
                {
                    ev.TitleJa = "灯群台の気流観測会";
                    ev.TitleEn = "Lantern Array Wind-Chart Assembly";
                    ev.BodyJa = "色とりどりの風見幟が鳴る展望台で、季節風の進路を測る観測会が開かれている。機材の保守費を寄進すれば、同盟から信頼とコンポーネントが贈られる。";
                    ev.BodyEn = "Colorful wind pennants snap above Lantern Array during a seasonal airflow survey. Donating toward instrument upkeep brings goodwill and industrial components.";
                }
                ev.Option1LabelJa = "① 星見・観測会へ深く参加する";
                ev.Option1LabelEn = "1. Join the observatory assembly";
                ev.Option1PreviewJa = "費用：銀 40 ／ 効果：遠標観測同盟 友好 +6、工業コンポーネント x2 ドロップ";
                ev.Option1PreviewEn = "Cost: 40 silver / Effect: Farbeacon Observatory League +6 relation, Components x2 drop";
            }

            ev.Option2LabelJa = "② 技術・市況の噂を聞き取る";
            ev.Option2LabelEn = "2. Gather local craft & trade rumors";
            ev.Option2PreviewJa = string.Format(
                CultureInfo.InvariantCulture,
                "費用：無料 ／ 効果：{0}の市況メモを更新",
                GetCapitalName(cultureKey, true),
                GetNationName(cultureKey, true));
            ev.Option2PreviewEn = string.Format(
                CultureInfo.InvariantCulture,
                "Cost: Free / Effect: Update {0} market memo",
                GetCapitalName(cultureKey, false),
                GetNationName(cultureKey, false));

            ev.Option3LabelJa = "③ 静かに見送り旅日記へ残す";
            ev.Option3LabelEn = "3. Observe quietly and record in journal";
            ev.Option3PreviewJa = "費用：無料 ／ 効果：旅日記へ記録を残す（無消費・リスクなし）";
            ev.Option3PreviewEn = "Cost: Free / Effect: Record the moment in the travel journal (no cost)";

            return ev;
        }

        private CulturalGuestSpecialistRecord BuildGuestRecord(string cultureKey, int currentDay, int sequence)
        {
            CulturalGuestSpecialistRecord guest = new CulturalGuestSpecialistRecord();
            guest.GuestId = string.Format(CultureInfo.InvariantCulture, "GUEST_{0}_{1}", cultureKey, sequence);
            guest.CultureKey = cultureKey;
            guest.RoleTitleJa = GetGuestRoleTitle(cultureKey, true);
            guest.RoleTitleEn = GetGuestRoleTitle(cultureKey, false);
            guest.BenefitSummaryJa = GetGuestBenefitDescription(cultureKey, true);
            guest.BenefitSummaryEn = GetGuestBenefitDescription(cultureKey, false);
            guest.InvitedDay = currentDay;
            guest.TotalDurationDays = GuestContractDays;
            guest.RemainingDays = GuestContractDays;
            guest.MidtermGiftDelivered = false;

            int nameSlot = sequence % 2;
            if (cultureKey == "starmound")
            {
                guest.GuestNameJa = nameSlot == 0 ? "碑守セレン" : "記録士カイル";
                guest.GuestNameEn = nameSlot == 0 ? "Seren the Stele-Keeper" : "Archivist Kael";
                guest.GiftThingDefName = "ComponentIndustrial";
                guest.GiftCount = 3;
            }
            else if (cultureKey == "irontree")
            {
                guest.GuestNameJa = nameSlot == 0 ? "林冠師ミオ" : "根守トオル";
                guest.GuestNameEn = nameSlot == 0 ? "Mio of the Canopy" : "Root-Tender Toru";
                guest.GiftThingDefName = "MedicineHerbal";
                guest.GiftCount = 12;
            }
            else if (cultureKey == "forge")
            {
                guest.GuestNameJa = nameSlot == 0 ? "火床師ガレン" : "鍛冶頭レン";
                guest.GuestNameEn = nameSlot == 0 ? "Hearth-Master Galen" : "Forge-Lead Ren";
                guest.GiftThingDefName = "Steel";
                guest.GiftCount = 90;
            }
            else if (cultureKey == "whitecrown")
            {
                guest.GuestNameJa = nameSlot == 0 ? "巡回医クレア" : "施薬師ユリ";
                guest.GuestNameEn = nameSlot == 0 ? "Physician Claire" : "Dispenser Yuri";
                guest.GiftThingDefName = "MedicineIndustrial";
                guest.GiftCount = 6;
            }
            else if (cultureKey == "tidering")
            {
                guest.GuestNameJa = nameSlot == 0 ? "水門商ハルト" : "運河長ミナ";
                guest.GuestNameEn = nameSlot == 0 ? "Sluice-Trader Haruto" : "Canal-Factor Mina";
                guest.GiftThingDefName = "MealSurvivalPack";
                guest.GiftCount = 10;
            }
            else
            {
                guest.GuestNameJa = nameSlot == 0 ? "測候士ノア" : "灯台守アキラ";
                guest.GuestNameEn = nameSlot == 0 ? "Surveyor Noa" : "Beacon-Keeper Akira";
                guest.GiftThingDefName = "ComponentIndustrial";
                guest.GiftCount = 3;
            }

            return guest;
        }

        private string TryImproveNationRelation(string cultureKey, int goodwillGain)
        {
            RimWorld17LiveCampaignController liveCtrl = RimWorld17LiveCampaignController.Current;
            if (liveCtrl == null)
            {
                return string.Empty;
            }

            string result = liveCtrl.ApplyPaidRelation11(NormalizeCultureKey(cultureKey), goodwillGain);
            return result != null ? result : string.Empty;
        }

        private Map FindHomeMap()
        {
            List<Map> maps = Find.Maps;
            if (maps == null || maps.Count == 0)
            {
                return null;
            }

            if (Find.CurrentMap != null && Find.CurrentMap.IsPlayerHome)
            {
                return Find.CurrentMap;
            }

            for (int i = 0; i < maps.Count; i++)
            {
                Map candidate = maps[i];
                if (candidate != null && candidate.IsPlayerHome)
                {
                    return candidate;
                }
            }

            return null;
        }

        private int CountMapSilver(Map map)
        {
            if (map == null || map.listerThings == null)
            {
                return 0;
            }

            List<Thing> silverThings = map.listerThings.ThingsOfDef(ThingDefOf.Silver);
            if (silverThings == null)
            {
                return 0;
            }

            int total = 0;
            for (int i = 0; i < silverThings.Count; i++)
            {
                Thing thing = silverThings[i];
                if (PaidFlowOrder.Usable(thing, map))
                {
                    total += thing.stackCount;
                }
            }
            return total;
        }

        private static ThingDef ResolveThingDef(string defName, ThingDef fallback)
        {
            if (!string.IsNullOrEmpty(defName))
            {
                ThingDef resolved = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
                if (resolved != null)
                {
                    return resolved;
                }
            }
            return fallback;
        }

        private string GetThingDisplayLabel(string defName, bool ja)
        {
            ThingDef def = ResolveThingDef(defName, ThingDefOf.Steel);
            if (def != null && !string.IsNullOrEmpty(def.label))
            {
                return def.label;
            }

            if (defName == "ComponentIndustrial") return ja ? "工業コンポーネント" : "Component";
            if (defName == "MedicineHerbal") return ja ? "薬草" : "Herbal Medicine";
            if (defName == "MedicineIndustrial") return ja ? "医薬品" : "Medicine";
            if (defName == "MealSurvivalPack") return ja ? "非常用保存食" : "Survival Meal";
            return ja ? "スチール" : "Steel";
        }

        private void AppendJournal(string entry)
        {
            if (string.IsNullOrEmpty(entry))
            {
                return;
            }

            this.travelJournal.Insert(0, entry);
            while (this.travelJournal.Count > MaxJournalEntries)
            {
                this.travelJournal.RemoveAt(this.travelJournal.Count - 1);
            }
        }

        private void SendSafeLetter(string title, string body, LetterDef def)
        {
            if (Find.LetterStack == null)
            {
                return;
            }

            LetterDef safeDef = def != null ? def : LetterDefOf.NeutralEvent;
            try { Find.LetterStack.ReceiveLetter(title, body, safeDef); }
            catch (Exception ex) { Log.Warning(ex.Message); }
        }

        private static bool IsJapanese()
        {
            return RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
        }
    }

    public sealed class RimWorld17DistrictEncounterAndHospitalityWindow : Window
    {
        private int activeTab;
        private string selectedCultureKey;
        private string statusBanner;
        private Vector2 journalScrollPos;
        private Vector2 guestListScrollPos;
        private Vector2 marketScrollPos;

        public RimWorld17DistrictEncounterAndHospitalityWindow()
        {
            this.doCloseX = true;
            this.doCloseButton = false;
            this.forcePause = false;
            this.absorbInputAroundWindow = false;
            this.closeOnClickedOutside = false;
            this.draggable = true;
            this.resizeable = false;
            this.activeTab = 0;
            this.selectedCultureKey = "starmound";
            this.statusBanner = string.Empty;
            this.journalScrollPos = Vector2.zero;
            this.guestListScrollPos = Vector2.zero;
            this.marketScrollPos = Vector2.zero;
            this.SyncCultureFromOpenDistrict();
        }

        public override Vector2 InitialSize
        {
            get { return WindowUi.Size(1060f, 680f); }
        }

        private Vector2 viewportScroll;

        private HomePayment paymentHome;
        public override void DoWindowContents(Rect inRect)
        {
            if (paymentHome == null) paymentHome = HomePayment.Capture();
            using (paymentHome.Bind())
                WindowUi.Draw(inRect, ref viewportScroll, 1024f, 624f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            bool prevWordWrap = Text.WordWrap;
            Color prevColor = GUI.color;
            Color prevBgColor = GUI.backgroundColor;
            Color prevContentColor = GUI.contentColor;

            try
            {
                bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
                RimWorld17DistrictEncounterAndHospitalityController ctrl = RimWorld17DistrictEncounterAndHospitalityController.Current;

                if (ctrl == null)
                {
                    Text.Font = GameFont.Medium;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    WindowUi.Label(inRect, ja ? "まだ情報が届いていません。" : "World controller is not initialized.");
                    return;
                }

                this.DrawHeader(inRect, ctrl, ja);

                Rect tabRow = new Rect(inRect.x, inRect.y + 54f, inRect.width, 34f);
                this.DrawTabButtons(tabRow, ja);

                float contentTop = tabRow.yMax + 8f;
                float footerHeight = string.IsNullOrEmpty(this.statusBanner) ? 0f : 30f;
                Rect bodyRect = new Rect(inRect.x, contentTop, inRect.width, inRect.yMax - contentTop - footerHeight - 4f);

                if (this.activeTab == 0)
                {
                    this.DrawEncounterTab(bodyRect, ctrl, ja);
                }
                else if (this.activeTab == 1)
                {
                    this.DrawGuestTab(bodyRect, ctrl, ja);
                }
                else
                {
                    this.DrawMarketMemoTab(bodyRect, ctrl, ja);
                }

                if (!string.IsNullOrEmpty(this.statusBanner))
                {
                    Rect bannerRect = new Rect(inRect.x, inRect.yMax - 28f, inRect.width, 26f);
                    Widgets.DrawBoxSolid(bannerRect, new Color(0.14f, 0.22f, 0.28f, 0.90f));
                    Widgets.DrawBox(bannerRect, 1);
                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.MiddleLeft;
                    GUI.color = new Color(0.92f, 0.97f, 1.0f, 1.0f);
                    WindowUi.Label(new Rect(bannerRect.x + 10f, bannerRect.y, bannerRect.width - 20f, bannerRect.height), this.statusBanner);
                    GUI.color = prevColor;
                }
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                Text.WordWrap = prevWordWrap;
                GUI.color = prevColor;
                GUI.backgroundColor = prevBgColor;
                GUI.contentColor = prevContentColor;
            }
        }

        private void SyncCultureFromOpenDistrict()
        {
            RimWorld17CityDistrictMapController distCtrl = RimWorld17CityDistrictMapController.Current;
            if (distCtrl != null && distCtrl.IsDistrictMapOpen && !string.IsNullOrEmpty(distCtrl.ActiveCityId))
            {
                this.selectedCultureKey = RimWorld17DistrictEncounterAndHospitalityController.NormalizeCultureKey(distCtrl.ActiveCityId);
            }
        }

        private void DrawHeader(Rect inRect, RimWorld17DistrictEncounterAndHospitalityController ctrl, bool ja)
        {
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.UpperLeft;
            string title = ja
                ? "都市の客人と市況"
                : "Inheritance Sphere: District Encounters, Guests & Market Memo";
            WindowUi.Label(new Rect(inRect.x, inRect.y, inRect.width - 340f, 28f), title);

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = new Color(0.80f, 0.86f, 0.92f, 1.0f);

            RimWorld17CityDistrictMapController distCtrl = RimWorld17CityDistrictMapController.Current;
            string districtInfo;
            if (distCtrl != null && distCtrl.IsDistrictMapOpen && !string.IsNullOrEmpty(distCtrl.ActiveCityId))
            {
                string openKey = RimWorld17DistrictEncounterAndHospitalityController.NormalizeCultureKey(distCtrl.ActiveCityId);
                districtInfo = ja
                    ? string.Format(
                        CultureInfo.InvariantCulture,
                        "滞在地区：{0}（{1}）",
                        RimWorld17DistrictEncounterAndHospitalityController.GetCultureName(openKey, true),
                        RimWorld17DistrictEncounterAndHospitalityController.GetCapitalName(openKey, true))
                    : string.Format(
                        CultureInfo.InvariantCulture,
                        "Open District: {0} ({1})",
                        RimWorld17DistrictEncounterAndHospitalityController.GetCultureName(openKey, false),
                        RimWorld17DistrictEncounterAndHospitalityController.GetCapitalName(openKey, false));
            }
            else
            {
                districtInfo = ja ? "広域連絡モード（全 6 文化圏へ接続中）" : "World Liaison Mode (All 6 Cultures)";
            }

            WindowUi.Label(new Rect(inRect.x, inRect.y + 28f, inRect.width - 340f, 22f), districtInfo);

            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = new Color(0.95f, 0.90f, 0.65f, 1.0f);
            string statsLine = ja
                ? string.Format(
                    CultureInfo.InvariantCulture,
                    "第 {0} 日 ｜ 本拠地銀：{1} ｜ 客員：{2}/{3}",
                    ctrl.GetCurrentCampaignDay(),
                    ctrl.GetAvailableColonySilver(),
                    ctrl.ActiveGuests.Count,
                    RimWorld17DistrictEncounterAndHospitalityController.MaxActiveGuests)
                : string.Format(
                    CultureInfo.InvariantCulture,
                    "Day {0} | Silver: {1} | Guests: {2}/{3}",
                    ctrl.GetCurrentCampaignDay(),
                    ctrl.GetAvailableColonySilver(),
                    ctrl.ActiveGuests.Count,
                    RimWorld17DistrictEncounterAndHospitalityController.MaxActiveGuests);
            WindowUi.Label(new Rect(inRect.xMax - 335f, inRect.y + 4f, 300f, 40f), statsLine);
            GUI.color = Color.white;
        }

        private void DrawTabButtons(Rect tabRow, bool ja)
        {
            string[] labels = new string[]
            {
                ja ? "1. 都市交流イベント（3択）" : "1. City Encounters (3 Choices)",
                ja ? "2. 文化客員・短期協力者（最大2名）" : "2. Cultural Guests (Max 2)",
                ja ? "3. 六文化・名物＆市況メモ帳" : "3. Six-Culture Market Memo"
            };

            float gap = 8f;
            float buttonWidth = (tabRow.width - (gap * 2f)) / 3f;
            Text.Font = GameFont.Small;

            for (int i = 0; i < 3; i++)
            {
                Rect btnRect = new Rect(tabRow.x + (i * (buttonWidth + gap)), tabRow.y, buttonWidth, tabRow.height);
                Color savedBg = GUI.backgroundColor;
                GUI.backgroundColor = this.activeTab == i
                    ? new Color(0.35f, 0.56f, 0.78f, 1.0f)
                    : new Color(0.24f, 0.27f, 0.31f, 1.0f);

                if (WindowUi.ButtonText(btnRect, labels[i]))
                {
                    this.activeTab = i;
                }
                GUI.backgroundColor = savedBg;
            }
        }

        private void DrawEncounterTab(Rect area, RimWorld17DistrictEncounterAndHospitalityController ctrl, bool ja)
        {
            Rect cultureBar = new Rect(area.x, area.y, area.width, 36f);
            this.DrawCultureSelectorBar(cultureBar, ctrl, ja);

            float splitTop = cultureBar.yMax + 8f;
            float splitHeight = area.yMax - splitTop;
            float leftWidth = area.width * 0.63f;
            float rightWidth = area.width - leftWidth - 10f;

            Rect leftRect = new Rect(area.x, splitTop, leftWidth, splitHeight);
            Rect rightRect = new Rect(leftRect.xMax + 10f, splitTop, rightWidth, splitHeight);

            this.DrawEncounterCard(leftRect, ctrl, ja);
            this.DrawTravelJournalPanel(rightRect, ctrl, ja);
        }

        private void DrawCultureSelectorBar(Rect bar, RimWorld17DistrictEncounterAndHospitalityController ctrl, bool ja)
        {
            float drawBtnWidth = 175f;
            float selectorTotalWidth = bar.width - drawBtnWidth - 10f;
            float gap = 5f;
            int count = RimWorld17DistrictEncounterAndHospitalityController.CanonicalCultureKeys.Length;
            float btnWidth = (selectorTotalWidth - (gap * (count - 1))) / count;

            Text.Font = GameFont.Small;
            for (int i = 0; i < count; i++)
            {
                string key = RimWorld17DistrictEncounterAndHospitalityController.CanonicalCultureKeys[i];
                Rect btnRect = new Rect(bar.x + (i * (btnWidth + gap)), bar.y, btnWidth, bar.height);
                bool selected = string.Equals(this.selectedCultureKey, key, StringComparison.OrdinalIgnoreCase);

                Color savedBg = GUI.backgroundColor;
                GUI.backgroundColor = selected
                    ? new Color(0.32f, 0.58f, 0.46f, 1.0f)
                    : new Color(0.22f, 0.25f, 0.29f, 1.0f);

                string label = RimWorld17DistrictEncounterAndHospitalityController.GetCultureName(key, ja);
                if (WindowUi.ButtonText(btnRect, label))
                {
                    this.selectedCultureKey = key;
                }
                GUI.backgroundColor = savedBg;
            }

            Rect drawBtnRect = new Rect(bar.xMax - drawBtnWidth, bar.y, drawBtnWidth, bar.height);
            Color savedDrawBg = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.28f, 0.48f, 0.68f, 1.0f);
            string drawLabel = ja ? "都市交流イベントを引く" : "Draw City Encounter";
            if (WindowUi.ButtonText(drawBtnRect, drawLabel))
            {
                this.statusBanner = ctrl.DrawNextCityEncounter(this.selectedCultureKey);
            }
            GUI.backgroundColor = savedDrawBg;
        }

        private void DrawEncounterCard(Rect rect, RimWorld17DistrictEncounterAndHospitalityController ctrl, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.11f, 0.13f, 0.16f, 0.92f));
            Widgets.DrawBox(rect, 1);

            Rect inner = rect.ContractedBy(12f);
            DistrictEncounterEventRecord ev = ctrl.CurrentEncounter;

            if (ev == null)
            {
                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = new Color(0.75f, 0.80f, 0.86f, 1.0f);
                string emptyMsg = ja
                    ? "上の 6 文化ボタンから訪問先を選び、\n「都市交流イベントを引く」を押してください。"
                    : "Select one of the six cultures above\nand click 'Draw City Encounter'.";
                WindowUi.Label(inner, emptyMsg);
                GUI.color = Color.white;
                return;
            }

            string cultureLabel = RimWorld17DistrictEncounterAndHospitalityController.GetCultureName(ev.CultureKey, ja);
            string nationLabel = RimWorld17DistrictEncounterAndHospitalityController.GetNationName(ev.CultureKey, ja);
            string capitalLabel = RimWorld17DistrictEncounterAndHospitalityController.GetCapitalName(ev.CultureKey, ja);

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = new Color(0.72f, 0.86f, 0.95f, 1.0f);
            string badge = ja
                ? string.Format(CultureInfo.InvariantCulture, "文化：{0}（{1}／首都：{2}）｜ 発生：第 {3} 日", cultureLabel, nationLabel, capitalLabel, ev.CreatedDay)
                : string.Format(CultureInfo.InvariantCulture, "Culture: {0} ({1} / Capital: {2}) | Day {3}", cultureLabel, nationLabel, capitalLabel, ev.CreatedDay);
            WindowUi.Label(new Rect(inner.x, inner.y, inner.width, 20f), badge);

            Text.Font = GameFont.Medium;
            GUI.color = Color.white;
            WindowUi.Label(new Rect(inner.x, inner.y + 22f, inner.width, 32f), ja ? ev.TitleJa : ev.TitleEn);

            Rect bodyBox = new Rect(inner.x, inner.y + 58f, inner.width, 108f);
            Widgets.DrawBoxSolid(bodyBox, new Color(0.15f, 0.18f, 0.22f, 0.90f));
            Widgets.DrawBox(bodyBox, 1);

            Text.Font = GameFont.Small;
            Text.WordWrap = true;
            Text.Anchor = TextAnchor.UpperLeft;
            WindowUi.Label(bodyBox.ContractedBy(10f), ja ? ev.BodyJa : ev.BodyEn);

            float choiceTop = bodyBox.yMax + 12f;
            float choiceHeight = 68f;
            float choiceGap = 8f;

            this.DrawEncounterOptionRow(
                new Rect(inner.x, choiceTop, inner.width, choiceHeight),
                1,
                ja ? ev.Option1LabelJa : ev.Option1LabelEn,
                ja ? ev.Option1PreviewJa : ev.Option1PreviewEn,
                ev,
                ctrl,
                ja);

            this.DrawEncounterOptionRow(
                new Rect(inner.x, choiceTop + choiceHeight + choiceGap, inner.width, choiceHeight),
                2,
                ja ? ev.Option2LabelJa : ev.Option2LabelEn,
                ja ? ev.Option2PreviewJa : ev.Option2PreviewEn,
                ev,
                ctrl,
                ja);

            this.DrawEncounterOptionRow(
                new Rect(inner.x, choiceTop + ((choiceHeight + choiceGap) * 2f), inner.width, choiceHeight),
                3,
                ja ? ev.Option3LabelJa : ev.Option3LabelEn,
                ja ? ev.Option3PreviewJa : ev.Option3PreviewEn,
                ev,
                ctrl,
                ja);

            if (ev.Resolved)
            {
                Rect outcomeRect = new Rect(inner.x, inner.yMax - 54f, inner.width, 52f);
                Widgets.DrawBoxSolid(outcomeRect, new Color(0.14f, 0.27f, 0.20f, 0.92f));
                Widgets.DrawBox(outcomeRect, 1);
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.84f, 0.98f, 0.88f, 1.0f);
                string outcomeText = ja ? ("結果：" + ev.OutcomeNoteJa) : ("Result: " + ev.OutcomeNoteEn);
                WindowUi.Label(outcomeRect.ContractedBy(8f), outcomeText);
                GUI.color = Color.white;
            }
        }

        private void DrawEncounterOptionRow(
            Rect rowRect,
            int optionIndex,
            string buttonLabel,
            string previewText,
            DistrictEncounterEventRecord ev,
            RimWorld17DistrictEncounterAndHospitalityController ctrl,
            bool ja)
        {
            bool chosen = ev.Resolved && ev.ChosenOptionIndex == optionIndex;
            Color boxBg = chosen
                ? new Color(0.16f, 0.28f, 0.22f, 0.95f)
                : new Color(0.14f, 0.16f, 0.20f, 0.90f);
            Widgets.DrawBoxSolid(rowRect, boxBg);
            Widgets.DrawBox(rowRect, 1);

            Rect btnRect = new Rect(rowRect.x + 8f, rowRect.y + 8f, rowRect.width - 16f, 28f);
            Color savedBg = GUI.backgroundColor;
            if (ev.Resolved)
            {
                GUI.backgroundColor = chosen
                    ? new Color(0.30f, 0.56f, 0.42f, 1.0f)
                    : new Color(0.20f, 0.22f, 0.25f, 0.85f);
            }
            else if (optionIndex == 1)
            {
                GUI.backgroundColor = new Color(0.32f, 0.50f, 0.72f, 1.0f);
            }
            else if (optionIndex == 2)
            {
                GUI.backgroundColor = new Color(0.30f, 0.52f, 0.46f, 1.0f);
            }
            else
            {
                GUI.backgroundColor = new Color(0.36f, 0.38f, 0.42f, 1.0f);
            }

            Text.Font = GameFont.Small;
            bool available = ctrl.CanChoose(ev, optionIndex);
            if (!available) WindowUi.Label(btnRect, buttonLabel);
            if (available && WindowUi.ButtonText(btnRect, optionIndex == 1 && ev.ChosenOptionIndex == 1
                ? (ja ? "支払済み・発送再開" : "Paid / resume delivery") : buttonLabel))
            {
                this.statusBanner = ctrl.ResolveCurrentEncounter(optionIndex);
            }
            GUI.backgroundColor = savedBg;

            Rect previewRect = new Rect(rowRect.x + 10f, btnRect.yMax + 3f, rowRect.width - 20f, rowRect.yMax - btnRect.yMax - 5f);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = new Color(0.82f, 0.88f, 0.94f, 1.0f);
            WindowUi.Label(previewRect, previewText);
            GUI.color = Color.white;
        }

        private void DrawTravelJournalPanel(Rect rect, RimWorld17DistrictEncounterAndHospitalityController ctrl, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.10f, 0.12f, 0.15f, 0.92f));
            Widgets.DrawBox(rect, 1);

            Rect inner = rect.ContractedBy(10f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = new Color(0.92f, 0.90f, 0.75f, 1.0f);
            string header = ja
                ? string.Format(
                    CultureInfo.InvariantCulture,
                    "旅日記フィード（最新 {0} 件）",
                    RimWorld17DistrictEncounterAndHospitalityController.MaxJournalEntries)
                : string.Format(
                    CultureInfo.InvariantCulture,
                    "Travel Journal (Latest {0})",
                    RimWorld17DistrictEncounterAndHospitalityController.MaxJournalEntries);
            WindowUi.Label(new Rect(inner.x, inner.y, inner.width, 24f), header);

            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.74f, 0.80f, 0.86f, 1.0f);
            string summary = ja
                ? string.Format(
                    CultureInfo.InvariantCulture,
                    "交流解決：{0} 回 ／ 客員満了：{1} 名",
                    ctrl.TotalEncountersResolved,
                    ctrl.TotalGuestsHosted)
                : string.Format(
                    CultureInfo.InvariantCulture,
                    "Encounters Resolved: {0} | Guests Completed: {1}",
                    ctrl.TotalEncountersResolved,
                    ctrl.TotalGuestsHosted);
            WindowUi.Label(new Rect(inner.x, inner.y + 24f, inner.width, 20f), summary);
            GUI.color = Color.white;

            string note = RimWorld17DistrictEncounterAndHospitalityController.TravelNote(
                RimWorld17LiraStoryTheaterController.ResolveCurrentCampaignDay(), ja);
            Text.WordWrap = true;
            float noteHeight = note.Length == 0 ? 0f : Text.CalcHeight(note, inner.width) + 8f;
            if (noteHeight > 0f) WindowUi.Label(new Rect(inner.x, inner.y + 48f, inner.width, noteHeight), note);
            Rect outRect = new Rect(inner.x, inner.y + 48f + noteHeight, inner.width, inner.height - 48f - noteHeight);
            List<string> entries = ctrl.TravelJournal;
            if (entries.Count == 0)
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = new Color(0.68f, 0.72f, 0.78f, 1.0f);
                WindowUi.Label(outRect, ja ? "まだ旅日記の記録はありません。" : "No journal entries yet.");
                GUI.color = Color.white;
                return;
            }

            float viewWidth = outRect.width - 18f;
            float totalHeight = 0f;
            Text.Font = GameFont.Tiny;
            Text.WordWrap = true;
            for (int i = 0; i < entries.Count; i++)
            {
                float h = Text.CalcHeight(entries[i], viewWidth - 12f) + 14f;
                totalHeight += (h < 34f ? 34f : h) + 6f;
            }

            Rect viewRect = new Rect(0f, 0f, viewWidth, totalHeight > outRect.height ? totalHeight : outRect.height);
            WindowUi.BeginScrollView(outRect, ref this.journalScrollPos, viewRect);
            try
            {
                float curY = 0f;
                for (int i = 0; i < entries.Count; i++)
                {
                    string line = entries[i];
                    float itemHeight = Text.CalcHeight(line, viewWidth - 12f) + 14f;
                    if (itemHeight < 34f)
                    {
                        itemHeight = 34f;
                    }

                    Rect itemRect = new Rect(0f, curY, viewWidth, itemHeight);
                    Widgets.DrawBoxSolid(itemRect, i % 2 == 0
                        ? new Color(0.15f, 0.17f, 0.21f, 0.85f)
                        : new Color(0.13f, 0.15f, 0.18f, 0.85f));
                    Text.Anchor = TextAnchor.UpperLeft;
                    GUI.color = new Color(0.90f, 0.93f, 0.96f, 1.0f);
                    WindowUi.Label(itemRect.ContractedBy(6f), line);
                    curY += itemHeight + 6f;
                }
            }
            finally
            {
                Widgets.EndScrollView();
                GUI.color = Color.white;
            }
        }

        private void DrawGuestTab(Rect area, RimWorld17DistrictEncounterAndHospitalityController ctrl, bool ja)
        {
            Rect activeBox = new Rect(area.x, area.y, area.width, 132f);
            Widgets.DrawBoxSolid(activeBox, new Color(0.11f, 0.14f, 0.18f, 0.92f));
            Widgets.DrawBox(activeBox, 1);

            Rect activeInner = activeBox.ContractedBy(10f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = new Color(0.92f, 0.90f, 0.72f, 1.0f);
            string activeTitle = ja
                ? string.Format(
                    CultureInfo.InvariantCulture,
                    "現在滞在中の短期客員協力者（{0} / {1} 名）",
                    ctrl.ActiveGuests.Count,
                    RimWorld17DistrictEncounterAndHospitalityController.MaxActiveGuests)
                : string.Format(
                    CultureInfo.InvariantCulture,
                    "Currently Hosted Cultural Guests ({0} / {1})",
                    ctrl.ActiveGuests.Count,
                    RimWorld17DistrictEncounterAndHospitalityController.MaxActiveGuests);
            WindowUi.Label(new Rect(activeInner.x, activeInner.y, activeInner.width, 24f), activeTitle);
            GUI.color = Color.white;

            float slotWidth = (activeInner.width - 10f) / 2f;
            for (int slot = 0; slot < RimWorld17DistrictEncounterAndHospitalityController.MaxActiveGuests; slot++)
            {
                Rect slotRect = new Rect(activeInner.x + (slot * (slotWidth + 10f)), activeInner.y + 28f, slotWidth, activeInner.height - 28f);
                Widgets.DrawBoxSolid(slotRect, new Color(0.15f, 0.18f, 0.23f, 0.90f));
                Widgets.DrawBox(slotRect, 1);

                if (slot < ctrl.ActiveGuests.Count)
                {
                    CulturalGuestSpecialistRecord guest = ctrl.ActiveGuests[slot];
                    Rect slotInner = slotRect.ContractedBy(8f);
                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.UpperLeft;
                    GUI.color = Color.white;
                    string nameLine = ja
                        ? string.Format(
                            CultureInfo.InvariantCulture,
                            "{0}：{1}（{2}）",
                            RimWorld17DistrictEncounterAndHospitalityController.GetCultureName(guest.CultureKey, true),
                            guest.RoleTitleJa,
                            guest.GuestNameJa)
                        : string.Format(
                            CultureInfo.InvariantCulture,
                            "{0}: {1} ({2})",
                            RimWorld17DistrictEncounterAndHospitalityController.GetCultureName(guest.CultureKey, false),
                            guest.RoleTitleEn,
                            guest.GuestNameEn);
                    WindowUi.Label(new Rect(slotInner.x, slotInner.y, slotInner.width, 22f), nameLine);

                    Text.Font = GameFont.Tiny;
                    GUI.color = new Color(0.76f, 0.90f, 0.84f, 1.0f);
                    string progressLine = ja
                        ? string.Format(
                            CultureInfo.InvariantCulture,
                            "残り {0} / {1} 日 ｜ 5日目物資：{2}",
                            guest.RemainingDays,
                            guest.TotalDurationDays,
                            guest.MidtermGiftDelivered ? "受領済み" : "配送待ち")
                        : string.Format(
                            CultureInfo.InvariantCulture,
                            "Remaining: {0}/{1} days | Day 5 Drop: {2}",
                            guest.RemainingDays,
                            guest.TotalDurationDays,
                            guest.MidtermGiftDelivered ? "Delivered" : "Pending");
                    WindowUi.Label(new Rect(slotInner.x, slotInner.y + 24f, slotInner.width, 20f), progressLine);

                    GUI.color = new Color(0.84f, 0.88f, 0.92f, 1.0f);
                    WindowUi.Label(new Rect(slotInner.x, slotInner.y + 44f, slotInner.width, 24f), ja ? guest.BenefitSummaryJa : guest.BenefitSummaryEn);
                    GUI.color = Color.white;
                }
                else
                {
                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    GUI.color = new Color(0.62f, 0.68f, 0.74f, 1.0f);
                    WindowUi.Label(slotRect, ja ? "空き客員枠（下の一覧から招聘可能）" : "Open Guest Slot (Invite below)");
                    GUI.color = Color.white;
                }
            }

            Rect catalogOutRect = new Rect(area.x, activeBox.yMax + 10f, area.width, area.yMax - activeBox.yMax - 10f);
            float cardGap = 10f;
            float viewWidth = catalogOutRect.width - 18f;
            float cardWidth = (viewWidth - cardGap) / 2f;
            float cardHeight = 122f;
            int rows = 3;
            float totalHeight = (rows * cardHeight) + ((rows - 1) * cardGap);
            Rect viewRect = new Rect(0f, 0f, viewWidth, totalHeight > catalogOutRect.height ? totalHeight : catalogOutRect.height);

            WindowUi.BeginScrollView(catalogOutRect, ref this.guestListScrollPos, viewRect);
            try
            {
                int cultureCount = RimWorld17DistrictEncounterAndHospitalityController.CanonicalCultureKeys.Length;
                for (int i = 0; i < cultureCount; i++)
                {
                    string key = RimWorld17DistrictEncounterAndHospitalityController.CanonicalCultureKeys[i];
                    int col = i % 2;
                    int row = i / 2;
                    Rect cardRect = new Rect(col * (cardWidth + cardGap), row * (cardHeight + cardGap), cardWidth, cardHeight);
                    this.DrawGuestCatalogCard(cardRect, key, ctrl, ja);
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawGuestCatalogCard(Rect cardRect, string cultureKey, RimWorld17DistrictEncounterAndHospitalityController ctrl, bool ja)
        {
            Widgets.DrawBoxSolid(cardRect, new Color(0.12f, 0.14f, 0.18f, 0.94f));
            Widgets.DrawBox(cardRect, 1);

            Rect inner = cardRect.ContractedBy(10f);
            string cultureName = RimWorld17DistrictEncounterAndHospitalityController.GetCultureName(cultureKey, ja);
            string nationName = RimWorld17DistrictEncounterAndHospitalityController.GetNationName(cultureKey, ja);
            string capitalName = RimWorld17DistrictEncounterAndHospitalityController.GetCapitalName(cultureKey, ja);
            string roleTitle = RimWorld17DistrictEncounterAndHospitalityController.GetGuestRoleTitle(cultureKey, ja);
            string benefitText = RimWorld17DistrictEncounterAndHospitalityController.GetGuestBenefitDescription(cultureKey, ja);

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            WindowUi.Label(new Rect(inner.x, inner.y, inner.width - 130f, 24f), roleTitle);

            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.75f, 0.85f, 0.94f, 1.0f);
            string originLine = ja
                ? string.Format(CultureInfo.InvariantCulture, "{0}（{1}／首都：{2}）", cultureName, nationName, capitalName)
                : string.Format(CultureInfo.InvariantCulture, "{0} ({1} / {2})", cultureName, nationName, capitalName);
            WindowUi.Label(new Rect(inner.x, inner.y + 24f, inner.width, 20f), originLine);

            GUI.color = new Color(0.92f, 0.88f, 0.68f, 1.0f);
            string termsLine = ja
                ? string.Format(
                    CultureInfo.InvariantCulture,
                    "費用：銀 {0} ／ 滞在：{1} 日間",
                    RimWorld17DistrictEncounterAndHospitalityController.GuestInviteSilverCost,
                    RimWorld17DistrictEncounterAndHospitalityController.GuestContractDays)
                : string.Format(
                    CultureInfo.InvariantCulture,
                    "Cost: {0} Silver / Duration: {1} Days",
                    RimWorld17DistrictEncounterAndHospitalityController.GuestInviteSilverCost,
                    RimWorld17DistrictEncounterAndHospitalityController.GuestContractDays);
            WindowUi.Label(new Rect(inner.x, inner.y + 44f, inner.width, 20f), termsLine);

            GUI.color = new Color(0.84f, 0.92f, 0.86f, 1.0f);
            Text.WordWrap = true;
            WindowUi.Label(new Rect(inner.x, inner.y + 64f, inner.width - 135f, 38f), benefitText);
            GUI.color = Color.white;

            bool alreadyHosted = false;
            for (int i = 0; i < ctrl.ActiveGuests.Count; i++)
            {
                if (ctrl.ActiveGuests[i] != null && string.Equals(ctrl.ActiveGuests[i].CultureKey, cultureKey, StringComparison.OrdinalIgnoreCase))
                {
                    alreadyHosted = true;
                    break;
                }
            }

            Rect inviteBtn = new Rect(inner.xMax - 126f, inner.yMax - 34f, 126f, 32f);
            Color savedBg = GUI.backgroundColor;
            GUI.backgroundColor = alreadyHosted
                ? new Color(0.24f, 0.34f, 0.28f, 0.90f)
                : new Color(0.28f, 0.50f, 0.68f, 1.0f);

            string btnLabel;
            if (alreadyHosted)
            {
                btnLabel = ja ? "滞在済み" : "Hosting";
            }
            else
            {
                btnLabel = ja ? "招聘（銀120）" : "Invite (120)";
            }

            Text.Font = GameFont.Small;
            bool canInvite = !alreadyHosted && ctrl.ActiveGuests.Count < RimWorld17DistrictEncounterAndHospitalityController.MaxActiveGuests &&
                ctrl.GetAvailableColonySilver() >= RimWorld17DistrictEncounterAndHospitalityController.GuestInviteSilverCost;
            if (!canInvite) WindowUi.Label(inviteBtn, btnLabel);
            if (canInvite && WindowUi.ButtonText(inviteBtn, btnLabel))
            {
                this.statusBanner = ctrl.InviteCulturalGuest(cultureKey);
            }
            GUI.backgroundColor = savedBg;
        }

        private void DrawMarketMemoTab(Rect area, RimWorld17DistrictEncounterAndHospitalityController ctrl, bool ja)
        {
            Rect topBar = new Rect(area.x, area.y, area.width, 34f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = new Color(0.84f, 0.90f, 0.95f, 1.0f);
            string cycleInfo = ja
                ? string.Format(
                    CultureInfo.InvariantCulture,
                    "六文化・主要都市の名物と 5 日周期市況（最終更新：第 {0} 日）",
                    ctrl.LastMarketCycleDay)
                : string.Format(
                    CultureInfo.InvariantCulture,
                    "Six-Culture Specialties & 5-Day Market Cycle (Updated Day {0})",
                    ctrl.LastMarketCycleDay);
            WindowUi.Label(new Rect(topBar.x, topBar.y, topBar.width - 190f, topBar.height), cycleInfo);
            GUI.color = Color.white;

            Rect refreshBtn = new Rect(topBar.xMax - 180f, topBar.y, 180f, topBar.height);
            Color savedBg = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.28f, 0.52f, 0.66f, 1.0f);
            if (WindowUi.ButtonText(refreshBtn, ja ? "最新市況を照会" : "Refresh Market Memo"))
            {
                this.statusBanner = ctrl.RefreshMarketMemos(true);
            }
            GUI.backgroundColor = savedBg;

            Rect headerRect = new Rect(area.x, topBar.yMax + 8f, area.width, 28f);
            Widgets.DrawBoxSolid(headerRect, new Color(0.18f, 0.22f, 0.28f, 0.95f));
            Widgets.DrawBox(headerRect, 1);

            float col1 = 175f;
            float col2 = 185f;
            float colTrend = 84f;
            float colHints = headerRect.width - col1 - col2 - (colTrend * 4f) - 18f;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = new Color(0.95f, 0.92f, 0.78f, 1.0f);
            float x = headerRect.x;
            WindowUi.Label(new Rect(x, headerRect.y, col1, headerRect.height), ja ? "文化・首都" : "Culture / Capital");
            x += col1;
            WindowUi.Label(new Rect(x, headerRect.y, col2, headerRect.height), ja ? "都市名物" : "City Specialty");
            x += col2;
            WindowUi.Label(new Rect(x, headerRect.y, colTrend, headerRect.height), ja ? "食料" : "Food");
            x += colTrend;
            WindowUi.Label(new Rect(x, headerRect.y, colTrend, headerRect.height), ja ? "スチール" : "Steel");
            x += colTrend;
            WindowUi.Label(new Rect(x, headerRect.y, colTrend, headerRect.height), ja ? "医薬品" : "Medicine");
            x += colTrend;
            WindowUi.Label(new Rect(x, headerRect.y, colTrend, headerRect.height), ja ? "工芸品" : "Crafts");
            x += colTrend;
            WindowUi.Label(new Rect(x, headerRect.y, colHints, headerRect.height), ja ? "買い時・売り時メモ／訪問日" : "Trade Hints / Visited");
            GUI.color = Color.white;

            Rect outRect = new Rect(area.x, headerRect.yMax + 4f, area.width, area.yMax - headerRect.yMax - 4f);
            List<CityMarketMemoRecord> memos = ctrl.MarketMemos;
            float rowHeight = 68f;
            float totalHeight = memos.Count * (rowHeight + 4f);
            Rect viewRect = new Rect(0f, 0f, outRect.width - 18f, totalHeight > outRect.height ? totalHeight : outRect.height);

            WindowUi.BeginScrollView(outRect, ref this.marketScrollPos, viewRect);
            try
            {
                for (int i = 0; i < memos.Count; i++)
                {
                    CityMarketMemoRecord memo = memos[i];
                    if (memo == null)
                    {
                        continue;
                    }

                    Rect rowRect = new Rect(0f, i * (rowHeight + 4f), viewRect.width, rowHeight);
                    Widgets.DrawBoxSolid(rowRect, i % 2 == 0
                        ? new Color(0.12f, 0.14f, 0.18f, 0.92f)
                        : new Color(0.14f, 0.16f, 0.20f, 0.92f));
                    Widgets.DrawBox(rowRect, 1);

                    float rx = rowRect.x;

                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.UpperLeft;
                    GUI.color = Color.white;
                    string cultTitle = string.Format(
                        CultureInfo.InvariantCulture,
                        "{0}\n{1}",
                        RimWorld17DistrictEncounterAndHospitalityController.GetCultureName(memo.CultureKey, ja),
                        ja ? memo.CityNameJa : memo.CityNameEn);
                    WindowUi.Label(new Rect(rx + 8f, rowRect.y + 8f, col1 - 12f, rowRect.height - 12f), cultTitle);
                    rx += col1;

                    Text.Font = GameFont.Tiny;
                    Text.Anchor = TextAnchor.MiddleLeft;
                    GUI.color = new Color(0.86f, 0.90f, 0.95f, 1.0f);
                    WindowUi.Label(new Rect(rx + 6f, rowRect.y + 4f, col2 - 10f, rowRect.height - 8f), ja ? memo.SpecialtyJa : memo.SpecialtyEn);
                    rx += col2;

                    this.DrawTrendBadge(new Rect(rx + 4f, rowRect.y + 18f, colTrend - 8f, 32f), memo.FoodTrend, ja);
                    rx += colTrend;
                    this.DrawTrendBadge(new Rect(rx + 4f, rowRect.y + 18f, colTrend - 8f, 32f), memo.SteelTrend, ja);
                    rx += colTrend;
                    this.DrawTrendBadge(new Rect(rx + 4f, rowRect.y + 18f, colTrend - 8f, 32f), memo.MedicineTrend, ja);
                    rx += colTrend;
                    this.DrawTrendBadge(new Rect(rx + 4f, rowRect.y + 18f, colTrend - 8f, 32f), memo.CraftTrend, ja);
                    rx += colTrend;

                    string visitedStr = memo.LastVisitedDay > 0
                        ? (ja ? string.Format(CultureInfo.InvariantCulture, "第{0}日", memo.LastVisitedDay) : string.Format(CultureInfo.InvariantCulture, "Day {0}", memo.LastVisitedDay))
                        : (ja ? "未訪問" : "Unvisited");
                    string hintBlock = ja
                        ? string.Format(
                            CultureInfo.InvariantCulture,
                            "買時：{0} ／ 売時：{1}\n最終訪問：{2}",
                            memo.BuyHintJa,
                            memo.SellHintJa,
                            visitedStr)
                        : string.Format(
                            CultureInfo.InvariantCulture,
                            "Buy: {0} | Sell: {1}\nVisited: {2}",
                            memo.BuyHintEn,
                            memo.SellHintEn,
                            visitedStr);
                    Text.Font = GameFont.Tiny;
                    Text.Anchor = TextAnchor.MiddleLeft;
                    GUI.color = new Color(0.88f, 0.92f, 0.96f, 1.0f);
                    WindowUi.Label(new Rect(rx + 6f, rowRect.y + 4f, colHints - 10f, rowRect.height - 8f), hintBlock);
                    GUI.color = Color.white;
                }
            }
            finally
            {
                Widgets.EndScrollView();
                GUI.color = Color.white;
            }
        }

        private void DrawTrendBadge(Rect rect, int trend, bool ja)
        {
            Color bg;
            Color fg;
            string label;

            if (trend > 0)
            {
                bg = new Color(0.45f, 0.20f, 0.18f, 0.92f);
                fg = new Color(1.0f, 0.84f, 0.80f, 1.0f);
                label = ja ? "需要高" : "High";
            }
            else if (trend < 0)
            {
                bg = new Color(0.16f, 0.38f, 0.28f, 0.92f);
                fg = new Color(0.80f, 1.0f, 0.88f, 1.0f);
                label = ja ? "供給豊" : "Surplus";
            }
            else
            {
                bg = new Color(0.22f, 0.25f, 0.30f, 0.90f);
                fg = new Color(0.84f, 0.88f, 0.92f, 1.0f);
                label = ja ? "安定" : "Steady";
            }

            Widgets.DrawBoxSolid(rect, bg);
            Widgets.DrawBox(rect, 1);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = fg;
            WindowUi.Label(rect, label);
            GUI.color = Color.white;
        }
    }
}