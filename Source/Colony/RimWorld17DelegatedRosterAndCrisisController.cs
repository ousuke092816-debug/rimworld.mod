using Inheritance.Core;
using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.Colony
{
    public sealed class DelegatedRosterEntryRecord : IExposable
    {
        public string pawnThingId;
        public string pawnLabel;
        public bool isAnimal;
        public bool isPackAnimal;
        public string siteId;
        public string siteName;
        public int relevantSkillLevel;
        public string aptitudeBadge;
        public int assignedTick;

        public DelegatedRosterEntryRecord()
        {
            pawnThingId = string.Empty;
            pawnLabel = string.Empty;
            siteId = string.Empty;
            siteName = string.Empty;
            aptitudeBadge = string.Empty;
        }

        public void ExposeData()
        {
            Scribe_Values.Look<string>(ref pawnThingId, "INH_DelRoster_PawnThingId", string.Empty, false);
            Scribe_Values.Look<string>(ref pawnLabel, "INH_DelRoster_PawnLabel", string.Empty, false);
            Scribe_Values.Look<bool>(ref isAnimal, "INH_DelRoster_IsAnimal", false, false);
            Scribe_Values.Look<bool>(ref isPackAnimal, "INH_DelRoster_IsPackAnimal", false, false);
            Scribe_Values.Look<string>(ref siteId, "INH_DelRoster_SiteId", string.Empty, false);
            Scribe_Values.Look<string>(ref siteName, "INH_DelRoster_SiteName", string.Empty, false);
            Scribe_Values.Look<int>(ref relevantSkillLevel, "INH_DelRoster_SkillLevel", 0, false);
            Scribe_Values.Look<string>(ref aptitudeBadge, "INH_DelRoster_AptitudeBadge", string.Empty, false);
            Scribe_Values.Look<int>(ref assignedTick, "INH_DelRoster_AssignedTick", 0, false);
        }
    }

    public sealed class DelegatedCrisisEventRecord : IExposable
    {
        public string crisisId;
        public string siteId;
        public string siteName;
        public int crisisType;
        public int createdTick;
        public int resolvedTick;
        public bool isResolved;
        public int chosenOption;
        public bool wasSuccess;
        public string outcomeSummary;

        public DelegatedCrisisEventRecord()
        {
            crisisId = string.Empty;
            siteId = string.Empty;
            siteName = string.Empty;
            chosenOption = -1;
            outcomeSummary = string.Empty;
        }

        public void ExposeData()
        {
            Scribe_Values.Look<string>(ref crisisId, "INH_DelRoster_CrisisId", string.Empty, false);
            Scribe_Values.Look<string>(ref siteId, "INH_DelRoster_CrisisSiteId", string.Empty, false);
            Scribe_Values.Look<string>(ref siteName, "INH_DelRoster_CrisisSiteName", string.Empty, false);
            Scribe_Values.Look<int>(ref crisisType, "INH_DelRoster_CrisisType", 0, false);
            Scribe_Values.Look<int>(ref createdTick, "INH_DelRoster_CreatedTick", 0, false);
            Scribe_Values.Look<int>(ref resolvedTick, "INH_DelRoster_ResolvedTick", 0, false);
            Scribe_Values.Look<bool>(ref isResolved, "INH_DelRoster_IsResolved", false, false);
            Scribe_Values.Look<int>(ref chosenOption, "INH_DelRoster_ChosenOption", -1, false);
            Scribe_Values.Look<bool>(ref wasSuccess, "INH_DelRoster_WasSuccess", false, false);
            Scribe_Values.Look<string>(ref outcomeSummary, "INH_DelRoster_OutcomeSummary", string.Empty, false);
        }
    }

    internal sealed class DelegatedSiteDefinition
    {
        public string siteId;
        public string labelJa;
        public string labelEn;
        public string specialtyJa;
        public string specialtyEn;
        public SkillDef primarySkill;

        public DelegatedSiteDefinition(
            string id,
            string ja,
            string en,
            string specJa,
            string specEn,
            SkillDef skill)
        {
            siteId = id;
            labelJa = ja;
            labelEn = en;
            specialtyJa = specJa;
            specialtyEn = specEn;
            primarySkill = skill;
        }
    }

    public sealed class RimWorld17DelegatedRosterAndCrisisController : WorldComponent
    {
        private const int CrisisEvalIntervalTicks = 420000;
        private const int MaxResolvedHistoryCount = 20;

        private List<DelegatedRosterEntryRecord> rosterEntries;
        private List<DelegatedCrisisEventRecord> activeCrises;
        private List<PaidFlowOrder> crisisOrders = new List<PaidFlowOrder>();
        private List<DelegatedCrisisEventRecord> resolvedHistory;
        private List<string> suspendedSiteIds;
        private int totalDefenseSuccessCount;
        private int lastCrisisEvalTick;
        private int nextCrisisSeq;

        private static readonly DelegatedSiteDefinition[] DefaultSites = new DelegatedSiteDefinition[]
        {
            new DelegatedSiteDefinition("site_frontier_agri", "辺境開拓農場", "Frontier Agri-Outpost", "農業", "Agriculture", SkillDefOf.Plants),
            new DelegatedSiteDefinition("site_ridge_mine", "稜線採掘拠点", "Ridge Mining Outpost", "採掘", "Mining", SkillDefOf.Mining),
            new DelegatedSiteDefinition("site_anvil_forge", "鉄床鍛造工房", "Anvil Forge Outpost", "鍛造", "Forging", SkillDefOf.Crafting),
            new DelegatedSiteDefinition("site_crossroad_trade", "街道交易中継所", "Crossroad Trade Post", "交易", "Trade", SkillDefOf.Social),
            new DelegatedSiteDefinition("site_sanctuary_med", "救護医薬拠点", "Sanctuary Medical Post", "医薬", "Medicine", SkillDefOf.Medicine)
        };

        public static RimWorld17DelegatedRosterAndCrisisController Current
        {
            get
            {
                if (Find.World == null)
                {
                    return null;
                }
                return Find.World.GetComponent<RimWorld17DelegatedRosterAndCrisisController>();
            }
        }

        public RimWorld17DelegatedRosterAndCrisisController(RimWorld.Planet.World world) : base(world)
        {
            rosterEntries = new List<DelegatedRosterEntryRecord>();
            activeCrises = new List<DelegatedCrisisEventRecord>();
            resolvedHistory = new List<DelegatedCrisisEventRecord>();
            suspendedSiteIds = new List<string>();
            totalDefenseSuccessCount = 0;
            lastCrisisEvalTick = 0;
            nextCrisisSeq = 1;
        }

        public override void FinalizeInit(bool fromLoad)
        {
            base.FinalizeInit(fromLoad);
            EnsureCollectionsInitialized();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            EnsureCollectionsInitialized();
            Scribe_Collections.Look<DelegatedRosterEntryRecord>(ref rosterEntries, "INH_DelRoster_Entries", LookMode.Deep);
            Scribe_Collections.Look<DelegatedCrisisEventRecord>(ref activeCrises, "INH_DelRoster_ActiveCrises", LookMode.Deep);
            Scribe_Collections.Look(ref crisisOrders, "inhCrisisOrders", LookMode.Deep);
            if (crisisOrders == null) crisisOrders = new List<PaidFlowOrder>();
            Scribe_Collections.Look<DelegatedCrisisEventRecord>(ref resolvedHistory, "INH_DelRoster_ResolvedHistory", LookMode.Deep);
            Scribe_Collections.Look<string>(ref suspendedSiteIds, "INH_DelRoster_SuspendedSites", LookMode.Value);
            Scribe_Values.Look<int>(ref totalDefenseSuccessCount, "INH_DelRoster_TotalDefenseSuccess", 0, false);
            Scribe_Values.Look<int>(ref lastCrisisEvalTick, "INH_DelRoster_LastEvalTick", 0, false);
            Scribe_Values.Look<int>(ref nextCrisisSeq, "INH_DelRoster_NextCrisisSeq", 1, false);
            EnsureCollectionsInitialized();
        }

        private void EnsureCollectionsInitialized()
        {
            if (rosterEntries == null)
            {
                rosterEntries = new List<DelegatedRosterEntryRecord>();
            }
            if (activeCrises == null)
            {
                activeCrises = new List<DelegatedCrisisEventRecord>();
            }
            if (resolvedHistory == null)
            {
                resolvedHistory = new List<DelegatedCrisisEventRecord>();
            }
            if (suspendedSiteIds == null)
            {
                suspendedSiteIds = new List<string>();
            }
            if (nextCrisisSeq < 1)
            {
                nextCrisisSeq = 1;
            }
        }

        public override void WorldComponentTick()
        {
            base.WorldComponentTick();
            if (Find.TickManager == null)
            {
                return;
            }

            int ticks = Find.TickManager.TicksGame;
            if (ticks % 2500 == 0)
                foreach (var order in crisisOrders)
                    if (order != null && order.State == "ready") SendAward(order);
            if (lastCrisisEvalTick <= 0)
            {
                lastCrisisEvalTick = ticks;
                return;
            }

            if (ticks % 250 != 0) return;
            if ((long)ticks - lastCrisisEvalTick >= RimWorld17CampaignPresetAndBalanceController.CrisisInterval(CrisisEvalIntervalTicks))
            {
                lastCrisisEvalTick = ticks;
                EvaluatePeriodicCrisis();
            }
        }

        public static bool IsJapanese()
        {
            return LanguageDatabase.activeLanguage != null
                && LanguageDatabase.activeLanguage.folderName != null
                && LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese", StringComparison.OrdinalIgnoreCase);
        }

        public bool IsLogisticsRuntimeLinked()
        {
            RimWorld17DelegatedLogisticsRuntime logi = RimWorld17DelegatedLogisticsRuntime.Current;
            return logi != null;
        }

        internal DelegatedSiteDefinition[] GetSites()
        {
            return DefaultSites;
        }

        internal DelegatedSiteDefinition FindSite(string siteId)
        {
            if (string.IsNullOrEmpty(siteId))
            {
                return null;
            }
            for (int i = 0; i < DefaultSites.Length; i++)
            {
                if (string.Equals(DefaultSites[i].siteId, siteId, StringComparison.Ordinal))
                {
                    return DefaultSites[i];
                }
            }
            return null;
        }

        public string GetSiteDisplayName(string siteId)
        {
            DelegatedSiteDefinition def = FindSite(siteId);
            if (def == null)
            {
                return siteId != null ? siteId : string.Empty;
            }
            return IsJapanese() ? def.labelJa : def.labelEn;
        }

        public string GetSiteSpecialtyName(string siteId)
        {
            DelegatedSiteDefinition def = FindSite(siteId);
            if (def == null)
            {
                return string.Empty;
            }
            return IsJapanese() ? def.specialtyJa : def.specialtyEn;
        }

        public List<DelegatedRosterEntryRecord> GetAllRosterEntries()
        {
            EnsureCollectionsInitialized();
            return rosterEntries;
        }

        public List<DelegatedRosterEntryRecord> GetRosterEntriesForSite(string siteId)
        {
            EnsureCollectionsInitialized();
            List<DelegatedRosterEntryRecord> result = new List<DelegatedRosterEntryRecord>();
            for (int i = 0; i < rosterEntries.Count; i++)
            {
                DelegatedRosterEntryRecord item = rosterEntries[i];
                if (item != null && string.Equals(item.siteId, siteId, StringComparison.Ordinal))
                {
                    result.Add(item);
                }
            }
            return result;
        }

        public List<DelegatedCrisisEventRecord> GetActiveCrises()
        {
            EnsureCollectionsInitialized();
            return activeCrises;
        }

        public List<DelegatedCrisisEventRecord> GetResolvedHistory()
        {
            EnsureCollectionsInitialized();
            return resolvedHistory;
        }

        public int TotalDefenseSuccessCount
        {
            get { return totalDefenseSuccessCount; }
        }

        public bool IsSiteSuspended(string siteId)
        {
            EnsureCollectionsInitialized();
            if (string.IsNullOrEmpty(siteId))
            {
                return false;
            }
            return suspendedSiteIds.Contains(siteId);
        }

        public void ResumeSuspendedSite(string siteId)
        {
            EnsureCollectionsInitialized();
            if (string.IsNullOrEmpty(siteId))
            {
                return;
            }
            suspendedSiteIds.Remove(siteId);
        }

        public bool IsPawnAssignedAnywhere(string pawnThingId)
        {
            return !string.IsNullOrEmpty(GetAssignedSiteId(pawnThingId));
        }

        public string GetAssignedSiteId(string pawnThingId)
        {
            EnsureCollectionsInitialized();
            if (string.IsNullOrEmpty(pawnThingId))
            {
                return null;
            }
            for (int i = 0; i < rosterEntries.Count; i++)
            {
                DelegatedRosterEntryRecord item = rosterEntries[i];
                if (item != null && string.Equals(item.pawnThingId, pawnThingId, StringComparison.Ordinal))
                {
                    return item.siteId;
                }
            }
            return null;
        }

        public string ComputeAptitudeBadge(Pawn pawn, string siteId, out int skillLevel)
        {
            skillLevel = 0;
            if (pawn == null)
            {
                return string.Empty;
            }
            bool isAnimal = pawn.RaceProps != null && !pawn.RaceProps.Humanlike;
            if (isAnimal)
            {
                bool isPack = pawn.RaceProps != null && pawn.RaceProps.packAnimal;
                if (isPack)
                {
                    return IsJapanese() ? "[運搬]" : "[Pack]";
                }
                return string.Empty;
            }

            DelegatedSiteDefinition site = FindSite(siteId);
            if (site == null || site.primarySkill == null || pawn.skills == null)
            {
                return string.Empty;
            }

            SkillRecord rec = pawn.skills.GetSkill(site.primarySkill);
            if (rec == null)
            {
                return string.Empty;
            }

            skillLevel = rec.Level;
            if (rec.Level >= 8 || (rec.Level >= 5 && rec.passion == Passion.Major))
            {
                return "[適性◎]";
            }
            if (rec.Level >= 4 || rec.passion != Passion.None)
            {
                return "[適性○]";
            }
            return string.Empty;
        }

        public bool AssignPawnToSite(Pawn pawn, string siteId, out string statusMessage)
        {
            EnsureCollectionsInitialized();
            bool ja = IsJapanese();
            if (pawn == null || string.IsNullOrEmpty(pawn.ThingID))
            {
                statusMessage = ja ? "対象が見つかりません。" : "Target pawn not found.";
                return false;
            }

            DelegatedSiteDefinition site = FindSite(siteId);
            if (site == null)
            {
                statusMessage = ja ? "委任拠点が不正です。" : "Invalid delegated site.";
                return false;
            }

            string existingSiteId = GetAssignedSiteId(pawn.ThingID);
            if (!string.IsNullOrEmpty(existingSiteId))
            {
                string existingName = GetSiteDisplayName(existingSiteId);
                statusMessage = ja
                    ? string.Format("{0} は既に「{1}」へ登録済みです（二重登録禁止）。", pawn.LabelShortCap, existingName)
                    : string.Format("{0} is already assigned to {1} (duplicate registration blocked).", pawn.LabelShortCap, existingName);
                return false;
            }

            if (IsSiteSuspended(siteId))
            {
                ResumeSuspendedSite(siteId);
            }

            int skillLevel;
            string badge = ComputeAptitudeBadge(pawn, siteId, out skillLevel);
            bool isAnimal = pawn.RaceProps != null && !pawn.RaceProps.Humanlike;
            bool isPack = pawn.RaceProps != null && pawn.RaceProps.packAnimal;

            DelegatedRosterEntryRecord entry = new DelegatedRosterEntryRecord();
            entry.pawnThingId = pawn.ThingID;
            entry.pawnLabel = pawn.LabelShortCap;
            entry.isAnimal = isAnimal;
            entry.isPackAnimal = isPack;
            entry.siteId = site.siteId;
            entry.siteName = ja ? site.labelJa : site.labelEn;
            entry.relevantSkillLevel = skillLevel;
            entry.aptitudeBadge = badge;
            entry.assignedTick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;

            rosterEntries.Add(entry);
            statusMessage = ja
                ? string.Format("{0} を「{1}」へ派遣登録しました。", pawn.LabelShortCap, entry.siteName)
                : string.Format("Assigned {0} to {1}.", pawn.LabelShortCap, entry.siteName);
            return true;
        }

        public bool UnassignPawn(string pawnThingId, out string statusMessage)
        {
            EnsureCollectionsInitialized();
            bool ja = IsJapanese();
            if (string.IsNullOrEmpty(pawnThingId))
            {
                statusMessage = ja ? "対象 ID が空です。" : "Empty pawn ID.";
                return false;
            }

            int removed = 0;
            string lastLabel = pawnThingId;
            for (int i = rosterEntries.Count - 1; i >= 0; i--)
            {
                DelegatedRosterEntryRecord item = rosterEntries[i];
                if (item != null && string.Equals(item.pawnThingId, pawnThingId, StringComparison.Ordinal))
                {
                    lastLabel = item.pawnLabel;
                    rosterEntries.RemoveAt(i);
                    removed++;
                }
            }

            if (removed > 0)
            {
                statusMessage = ja
                    ? string.Format("{0} を本拠地名簿へ帰還解除しました。", lastLabel)
                    : string.Format("Returned {0} to home roster.", lastLabel);
                return true;
            }

            statusMessage = ja ? "該当する登録が見つかりません。" : "No matching assignment found.";
            return false;
        }

        public string GetCrisisTypeLabel(int crisisType)
        {
            bool ja = IsJapanese();
            if (crisisType == 0)
            {
                return ja ? "敵襲接近" : "Raid Approaching";
            }
            if (crisisType == 1)
            {
                return ja ? "冬季補給途絶" : "Winter Supply Cutoff";
            }
            return ja ? "疫病・衛生危機" : "Plague & Hygiene Crisis";
        }

        public int CalculateOptionASuccessPercent(string siteId)
        {
            List<DelegatedRosterEntryRecord> entries = GetRosterEntriesForSite(siteId);
            int colonists = 0;
            int animals = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].isAnimal)
                {
                    animals++;
                }
                else
                {
                    colonists++;
                }
            }
            int pct = 45 + (colonists * 15) + (animals * 5);
            if (pct > 95)
            {
                pct = 95;
            }
            if (pct < 45)
            {
                pct = 45;
            }
            return pct;
        }

        private void EvaluatePeriodicCrisis()
        {
            CreateRandomCrisis();
        }

        public DelegatedCrisisEventRecord TriggerTestCrisis()
        {
            if (!Prefs.DevMode) return null;
            return CreateRandomCrisis();
        }

        private DelegatedCrisisEventRecord CreateRandomCrisis()
        {
            EnsureCollectionsInitialized();
            List<string> candidates = new List<string>();
            for (int i = 0; i < DefaultSites.Length; i++)
            {
                string sid = DefaultSites[i].siteId;
                if (!IsSiteSuspended(sid) && !HasActiveCrisisForSite(sid))
                {
                    candidates.Add(sid);
                }
            }
            if (candidates.Count == 0)
            {
                return null;
            }
            int idx = Rand.Range(0, candidates.Count);
            int crisisType = Rand.Range(0, 3);
            return CreateCrisis(candidates[idx], crisisType);
        }

        private bool HasActiveCrisisForSite(string siteId)
        {
            for (int i = 0; i < activeCrises.Count; i++)
            {
                if (activeCrises[i] != null && string.Equals(activeCrises[i].siteId, siteId, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        public DelegatedCrisisEventRecord TriggerCrisis(string siteId, int crisisType, bool isManualTest)
        {
            // The caller's flag never grants access to the periodic path.
            if (!Prefs.DevMode) return null;
            return CreateCrisis(siteId, crisisType);
        }

        private DelegatedCrisisEventRecord CreateCrisis(string siteId, int crisisType)
        {
            if (string.IsNullOrEmpty(siteId) || crisisType < 0 || crisisType > 2) return null;
            EnsureCollectionsInitialized();
            DelegatedSiteDefinition site = FindSite(siteId);
            if (site == null || IsSiteSuspended(siteId) || HasActiveCrisisForSite(siteId)) return null;

            DelegatedCrisisEventRecord rec = new DelegatedCrisisEventRecord();
            rec.crisisId = string.Format("CRISIS_{0}", nextCrisisSeq);
            nextCrisisSeq++;
            rec.siteId = site.siteId;
            rec.siteName = IsJapanese() ? site.labelJa : site.labelEn;
            rec.crisisType = crisisType;
            rec.createdTick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            rec.isResolved = false;
            rec.chosenOption = -1;

            activeCrises.Add(rec);

            if (Find.LetterStack != null)
            {
                bool ja = IsJapanese();
                string cLabel = GetCrisisTypeLabel(crisisType);
                string title = ja
                    ? string.Format("委任拠点危機：{0}（{1}）", rec.siteName, cLabel)
                    : string.Format("Delegated Site Crisis: {0} ({1})", rec.siteName, cLabel);
                string body = ja
                    ? string.Format(
                        "委任拠点「{0}」で「{1}」が発生しました。拠点連絡局を開き、現地防衛・緊急空輸救援・安全退避の3択から対応を決定してください。",
                        rec.siteName,
                        cLabel)
                    : string.Format(
                        "A crisis ({1}) has occurred at delegated site {0}. Open the Delegated Roster & Crisis window to choose between Local Defense, Emergency Airlift, or Safe Evacuation.",
                        rec.siteName,
                        cLabel);
                Find.LetterStack.ReceiveLetter(title, body, LetterDefOf.ThreatSmall);
            }

            return rec;
        }

        private DelegatedCrisisEventRecord FindActiveCrisis(string crisisId)
        {
            if (String.IsNullOrEmpty(crisisId) || PaidFlowOrder.Exists(crisisOrders, crisisId)) return null;
            foreach (var done in resolvedHistory) if (done != null && done.crisisId == crisisId) return null;
            DelegatedCrisisEventRecord match = null;
            foreach (var row in activeCrises)
            {
                if (row == null || row.crisisId != crisisId) continue;
                if (match != null || row.isResolved || row.chosenOption != -1 || row.crisisType < 0 ||
                    row.crisisType > 2 || String.IsNullOrEmpty(row.siteId)) return null;
                match = row;
            }
            return match;
        }

        internal bool Selectable(DelegatedCrisisEventRecord rec)
        {
            return rec != null && FindActiveCrisis(rec.crisisId) == rec;
        }

        private bool SendAward(PaidFlowOrder order)
        {
            if (order.State != "ready" || String.IsNullOrEmpty(order.Id) || String.IsNullOrEmpty(order.Subject)) return false;
            if (!order.Matches(order.Id, order.Subject, "A0", "Steel", 25, 0) &&
                !order.Matches(order.Id, order.Subject, "A1", "Silver", 45, 0) &&
                !order.Matches(order.Id, order.Subject, "A2", "MedicineHerbal", 4, 0)) return false;
            foreach (var row in crisisOrders)
                if (row != order && (row == null || row.Id == order.Id)) return false;
            if (!order.Send(true)) return false;
            order.State = "done";
            foreach (var record in resolvedHistory)
                if (record != null && record.crisisId == order.Id && record.siteId == order.Subject &&
                    record.chosenOption == 0 && record.wasSuccess)
                    record.outcomeSummary = IsJapanese() ? "案Aで防衛に成功し、報酬を発送しました。" : "Defense succeeded. Reward dispatched.";
            return true;
        }
        private void ArchiveResolvedCrisis(DelegatedCrisisEventRecord rec)
        {
            rec.isResolved = true;
            rec.resolvedTick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            activeCrises.Remove(rec);
            resolvedHistory.Insert(0, rec);
            while (resolvedHistory.Count > MaxResolvedHistoryCount)
            {
                resolvedHistory.RemoveAt(resolvedHistory.Count - 1);
            }
        }

        public bool ResolveCrisisOptionA(string crisisId, out string resultMessage)
        {
            EnsureCollectionsInitialized();
            bool ja = IsJapanese();
            DelegatedCrisisEventRecord rec = FindActiveCrisis(crisisId);
            if (rec == null)
            {
                resultMessage = ja ? "対象の危機が見つかりません。" : "Crisis not found.";
                return false;
            }

            int successPct = CalculateOptionASuccessPercent(rec.siteId);
            bool success = (Rand.Value * 100f) <= successPct;
            string item = rec.crisisType == 0 ? "Steel" : rec.crisisType == 1 ? "Silver" : "MedicineHerbal";
            int amount = rec.crisisType == 0 ? 25 : rec.crisisType == 1 ? 45 : 4;
            var award = PaidFlowOrder.Create(crisisId, rec.siteId, success ? "A" + rec.crisisType : "failed",
                GetPrimaryHomeMap(), success ? item : null, success ? amount : 0);
            award.State = success ? "ready" : "done";
            crisisOrders.Add(award);
            rec.chosenOption = 0;
            rec.wasSuccess = success;

            if (success)
            {
                totalDefenseSuccessCount++;
                rec.outcomeSummary = ja ? "案Aで防衛に成功しました。報酬は発送待ちです。" : "Defense succeeded. Reward pending.";
            }
            else
            {
                List<DelegatedRosterEntryRecord> assigned = GetRosterEntriesForSite(rec.siteId);
                if (assigned.Count > 0)
                {
                    rosterEntries.Remove(assigned[assigned.Count - 1]);
                    rec.outcomeSummary = ja
                        ? string.Format("案A（現地防衛）苦戦（成功率 {0}%）。拠点は維持しましたが、1名が軽微損耗で帰還しました。", successPct)
                        : string.Format("Option A (Local Defense) struggled ({0}%). Site held, 1 assignee returned with minor attrition.", successPct);
                }
                else
                {
                    if (!suspendedSiteIds.Contains(rec.siteId))
                    {
                        suspendedSiteIds.Add(rec.siteId);
                    }
                    rec.outcomeSummary = ja
                        ? string.Format("案A（現地防衛）失敗（成功率 {0}%）。現地人員不在のため拠点は一時休止となりました。", successPct)
                        : string.Format("Option A (Local Defense) failed ({0}%). Unstaffed site temporarily suspended.", successPct);
                }
            }

            ArchiveResolvedCrisis(rec);
            if (success)
            {
                SendAward(award);
                try
                {
                    if (Find.LetterStack != null)
                        Find.LetterStack.ReceiveLetter(rec.siteName, rec.outcomeSummary, LetterDefOf.PositiveEvent);
                }
                catch (Exception ex) { Log.Warning(ex.Message); }
            }
            resultMessage = rec.outcomeSummary;
            return true;
        }

        public void GetOptionBCost(int crisisType, out ThingDef primaryDef, out ThingDef fallbackDef, out int requiredCount, out string costLabel)
        {
            bool ja = IsJapanese();
            if (crisisType == 0)
            {
                primaryDef = ThingDefOf.Steel;
                fallbackDef = null;
                requiredCount = 35;
                costLabel = ja ? "スチール x35" : "Steel x35";
                return;
            }
            if (crisisType == 1)
            {
                primaryDef = ThingDefOf.MealSurvivalPack;
                fallbackDef = null;
                requiredCount = 10;
                costLabel = ja ? "非常用保存食 x10" : "Survival Meal x10";
                return;
            }
            primaryDef = ThingDefOf.MedicineIndustrial;
            fallbackDef = ThingDefOf.MedicineHerbal;
            requiredCount = 4;
            costLabel = ja ? "医薬品（標準/薬草）x4" : "Medicine (Ind./Herbal) x4";
        }

        public int CountHomeColonyItem(ThingDef def)
        {
            return HomePayment.Current.Count(def);
        }

        public bool ResolveCrisisOptionB(string crisisId, out string resultMessage)
        {
            EnsureCollectionsInitialized();
            bool ja = IsJapanese();
            DelegatedCrisisEventRecord rec = FindActiveCrisis(crisisId);
            if (rec == null)
            {
                resultMessage = ja ? "対象の危機が見つかりません。" : "Crisis not found.";
                return false;
            }

            ThingDef primaryDef;
            ThingDef fallbackDef;
            int requiredCount;
            string costLabel;
            GetOptionBCost(rec.crisisType, out primaryDef, out fallbackDef, out requiredCount, out costLabel);

            var order = PaidFlowOrder.Create(crisisId, rec.siteId, "B" + rec.crisisType, null, null, 0);
            if (!order.Pay(crisisOrders, Find.Maps, primaryDef, fallbackDef, requiredCount))
            {
                if (order.State == "debit")
                {
                    resultMessage = ja ? "支払記録を確認してください。" : "Payment requires review.";
                    return false;
                }
                resultMessage = ja
                    ? string.Format("本拠地の物資が不足しています（必要：{0}）。", costLabel)
                    : string.Format("Insufficient home colony supplies (Required: {0}).", costLabel);
                return false;
            }

            ResumeSuspendedSite(rec.siteId);
            totalDefenseSuccessCount++;
            rec.chosenOption = 1;
            rec.wasSuccess = true;
            rec.outcomeSummary = ja
                ? string.Format("案B（緊急空輸救援）成功。{0} を消費し、100% 確実に防衛・信頼回復しました。", costLabel)
                : string.Format("Option B (Emergency Airlift) succeeded. Consumed {0} for 100% defense and trust recovery.", costLabel);

            order.State = "done";
            ArchiveResolvedCrisis(rec);
            try
            {
            if (Find.LetterStack != null)
            {
                string title = ja
                    ? string.Format("緊急空輸救援完了：{0}", rec.siteName)
                    : string.Format("Emergency Airlift Complete: {0}", rec.siteName);
                Find.LetterStack.ReceiveLetter(title, rec.outcomeSummary, LetterDefOf.PositiveEvent);
            }
            }
            catch (Exception ex) { Log.Warning(ex.Message); }

            resultMessage = rec.outcomeSummary;
            return true;
        }

        public bool ResolveCrisisOptionC(string crisisId, out string resultMessage)
        {
            EnsureCollectionsInitialized();
            bool ja = IsJapanese();
            DelegatedCrisisEventRecord rec = FindActiveCrisis(crisisId);
            if (rec == null)
            {
                resultMessage = ja ? "対象の危機が見つかりません。" : "Crisis not found.";
                return false;
            }

            var order = PaidFlowOrder.Create(crisisId, rec.siteId, "C", null, null, 0);
            order.State = "done";
            crisisOrders.Add(order);
            int evacuatedCount = 0;
            for (int i = rosterEntries.Count - 1; i >= 0; i--)
            {
                DelegatedRosterEntryRecord entry = rosterEntries[i];
                if (entry != null && string.Equals(entry.siteId, rec.siteId, StringComparison.Ordinal))
                {
                    rosterEntries.RemoveAt(i);
                    evacuatedCount++;
                }
            }

            if (!suspendedSiteIds.Contains(rec.siteId))
            {
                suspendedSiteIds.Add(rec.siteId);
            }

            rec.chosenOption = 2;
            rec.wasSuccess = true;
            rec.outcomeSummary = ja
                ? string.Format("案C（安全退避）完了。人員・動物 {0} 体を無傷で本拠地名簿へ帰還させ、施設を一時休止しました。", evacuatedCount)
                : string.Format("Option C (Safe Evacuation) complete. Returned {0} assignees safely; site temporarily suspended.", evacuatedCount);

            ArchiveResolvedCrisis(rec);
            try
            {
            if (Find.LetterStack != null)
            {
                string title = ja
                    ? string.Format("安全退避完了：{0}", rec.siteName)
                    : string.Format("Safe Evacuation Complete: {0}", rec.siteName);
                Find.LetterStack.ReceiveLetter(title, rec.outcomeSummary, LetterDefOf.NeutralEvent);
            }
            }
            catch (Exception ex) { Log.Warning(ex.Message); }

            resultMessage = rec.outcomeSummary;
            return true;
        }

        public Map GetPrimaryHomeMap()
        {
            if (Find.Maps == null)
            {
                return null;
            }
            List<Map> maps = Find.Maps;
            for (int i = 0; i < maps.Count; i++)
            {
                if (maps[i] != null && maps[i].IsPlayerHome)
                {
                    return maps[i];
                }
            }
            return null;
        }

        public List<Pawn> GetHomeColonistsAndAnimals()
        {
            List<Pawn> result = new List<Pawn>();
            if (Find.Maps == null)
            {
                return result;
            }
            List<Map> maps = Find.Maps;
            for (int i = 0; i < maps.Count; i++)
            {
                Map map = maps[i];
                if (map == null || !map.IsPlayerHome || map.mapPawns == null)
                {
                    continue;
                }
                foreach (Pawn p in map.mapPawns.FreeColonists)
                {
                    if (p != null && !p.Dead)
                    {
                        result.Add(p);
                    }
                }
                foreach (Pawn a in map.mapPawns.SpawnedColonyAnimals)
                {
                    if (a != null && !a.Dead)
                    {
                        result.Add(a);
                    }
                }
            }
            return result;
        }
    }

    public sealed class RimWorld17DelegatedRosterAndCrisisWindow : Window
    {
        private int activeTabIndex;
        private string selectedSiteId;
        private string selectedCrisisId;
        private string lastFeedbackMessage;

        private Vector2 siteListScrollPos;
        private Vector2 siteRosterScrollPos;
        private Vector2 homePawnsScrollPos;
        private Vector2 crisisListScrollPos;
        private Vector2 historyScrollPos;

        public override Vector2 InitialSize
        {
            get { return WindowUi.Size(1040f, 680f); }
        }

        public RimWorld17DelegatedRosterAndCrisisWindow()
        {
            doCloseButton = false;
            doCloseX = true;
            forcePause = false;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            activeTabIndex = 0;
            selectedSiteId = "site_frontier_agri";
            selectedCrisisId = string.Empty;
            lastFeedbackMessage = string.Empty;
        }

        private Vector2 viewportScroll;

        private HomePayment paymentHome;
        public override void DoWindowContents(Rect inRect)
        {
            if (paymentHome == null) paymentHome = HomePayment.Capture();
            using (paymentHome.Bind())
                WindowUi.Draw(inRect, ref viewportScroll, 1004f, 624f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            try
            {
                RimWorld17DelegatedRosterAndCrisisController ctrl = RimWorld17DelegatedRosterAndCrisisController.Current;
                bool ja = RimWorld17DelegatedRosterAndCrisisController.IsJapanese();

                if (ctrl == null)
                {
                    Text.Font = GameFont.Medium;
                    WindowUi.Label(inRect, ja ? "ワールドが読み込まれていません。" : "No active world loaded.");
                    return;
                }

                // Header
                Rect headerRect = new Rect(inRect.x, inRect.y, inRect.width, 34f);
                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleLeft;
                string titleText = ja
                    ? "拠点の異動と危機対応"
                    : "Inheritance Sphere: Delegated Roster & Crisis Control";
                WindowUi.Label(new Rect(headerRect.x, headerRect.y, 560f, 34f), titleText);

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleRight;
                string linkBadge = ctrl.IsLogisticsRuntimeLinked()
                    ? (ja ? "物流連携: 接続" : "Logistics: Linked")
                    : (ja ? "物流連携: 既定拠点" : "Logistics: Fallback");
                string statsText = ja
                    ? string.Format("{0}  |  累計防衛成功: {1}回", linkBadge, ctrl.TotalDefenseSuccessCount)
                    : string.Format("{0}  |  Total Defenses: {1}", linkBadge, ctrl.TotalDefenseSuccessCount);
                GUI.color = new Color(0.8f, 0.9f, 1f);
                WindowUi.Label(new Rect(headerRect.x + 560f, headerRect.y, headerRect.width - 560f - 30f, 34f), statsText);
                GUI.color = prevColor;

                // Tab bar
                int activeCrisisCount = ctrl.GetActiveCrises().Count;
                float tabY = headerRect.yMax + 6f;
                float tabW = 300f;
                Rect tab0Rect = new Rect(inRect.x, tabY, tabW, 30f);
                Rect tab1Rect = new Rect(inRect.x + tabW + 8f, tabY, tabW + 40f, 30f);

                string tab0Label = ja ? "住民と動物の異動" : "Delegated Roster & Transfers";
                string tab1Label;
                if (activeCrisisCount > 0)
                {
                    tab1Label = ja
                        ? string.Format("委任拠点 危機対応（3択） (警報 {0} 件)", activeCrisisCount)
                        : string.Format("Site Crisis Response (3 Choices) (Alerts: {0})", activeCrisisCount);
                }
                else
                {
                    tab1Label = ja ? "委任拠点 危機対応（3択）" : "Site Crisis Response (3 Choices)";
                }

                DrawTabButton(tab0Rect, tab0Label, activeTabIndex == 0, false, delegate
                {
                    activeTabIndex = 0;
                });
                DrawTabButton(tab1Rect, tab1Label, activeTabIndex == 1, activeCrisisCount > 0, delegate
                {
                    activeTabIndex = 1;
                });

                // Feedback bar
                float contentY = tabY + 38f;
                float footerH = 26f;
                Rect contentRect = new Rect(inRect.x, contentY, inRect.width, inRect.height - contentY - footerH - 4f);

                if (activeTabIndex == 0)
                {
                    DrawRosterTab(contentRect, ctrl, ja);
                }
                else
                {
                    DrawCrisisTab(contentRect, ctrl, ja);
                }

                // Bottom feedback
                Rect footerRect = new Rect(inRect.x, inRect.yMax - footerH, inRect.width, footerH);
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.95f, 0.9f, 0.65f);
                WindowUi.Label(footerRect, lastFeedbackMessage);
                GUI.color = prevColor;
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                GUI.color = prevColor;
            }
        }

        private void DrawTabButton(Rect rect, string label, bool selected, bool alertHighlight, Action onClick)
        {
            Color prev = GUI.color;
            if (selected)
            {
                GUI.color = new Color(0.45f, 0.72f, 0.95f);
            }
            else if (alertHighlight)
            {
                GUI.color = new Color(0.95f, 0.45f, 0.4f);
            }
            if (WindowUi.ButtonText(rect, label))
            {
                if (onClick != null)
                {
                    onClick();
                }
            }
            GUI.color = prev;
        }

        private static string BadgeText(string badge, bool ja)
        {
            if (ja || String.IsNullOrEmpty(badge)) return badge;
            return badge == "[適性◎]" ? "[Excellent fit]" : badge == "[適性○]" ? "[Good fit]" : badge;
        }

        private void DrawRosterTab(Rect rect, RimWorld17DelegatedRosterAndCrisisController ctrl, bool ja)
        {
            float leftW = Mathf.Floor(rect.width * 0.48f);
            float gap = 12f;
            Rect leftPane = new Rect(rect.x, rect.y, leftW, rect.height);
            Rect rightPane = new Rect(leftPane.xMax + gap, rect.y, rect.width - leftW - gap, rect.height);

            Widgets.DrawMenuSection(leftPane);
            Widgets.DrawMenuSection(rightPane);

            Rect leftInner = leftPane.ContractedBy(8f);
            Rect rightInner = rightPane.ContractedBy(8f);

            // Left Top: Site selector
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            WindowUi.Label(new Rect(leftInner.x, leftInner.y, leftInner.width, 24f),
                ja ? "委任拠点一覧（5専門）" : "Delegated Sites (5 Specialties)");

            DelegatedSiteDefinition[] sites = ctrl.GetSites();
            Rect siteListOuter = new Rect(leftInner.x, leftInner.y + 26f, leftInner.width, 190f);
            Rect siteListView = new Rect(0f, 0f, siteListOuter.width - 16f, Math.Max(36f, sites.Length * 36f));

            WindowUi.BeginScrollView(siteListOuter, ref siteListScrollPos, siteListView, true);
            try
            {
                float y = 0f;
                for (int i = 0; i < sites.Length; i++)
                {
                    DelegatedSiteDefinition site = sites[i];
                    Rect rowRect = new Rect(0f, y, siteListView.width, 32f);
                    bool isSelected = string.Equals(selectedSiteId, site.siteId, StringComparison.Ordinal);
                    if (isSelected)
                    {
                        Widgets.DrawHighlightSelected(rowRect);
                    }
                    else
                    {
                        Widgets.DrawHighlightIfMouseover(rowRect);
                    }

                    int count = ctrl.GetRosterEntriesForSite(site.siteId).Count;
                    bool suspended = ctrl.IsSiteSuspended(site.siteId);
                    string sName = ja ? site.labelJa : site.labelEn;
                    string sSpec = ja ? site.specialtyJa : site.specialtyEn;
                    string statusTag = suspended ? (ja ? " [休止中]" : " [Suspended]") : string.Empty;
                    string rowText = ja
                        ? string.Format("{0} ({1}) - 配属 {2}{3}", sName, sSpec, count, statusTag)
                        : string.Format("{0} ({1}) - Assigned {2}{3}", sName, sSpec, count, statusTag);

                    if (suspended)
                    {
                        Rect resumeBtn = new Rect(rowRect.xMax - 64f, rowRect.y + 3f, 60f, 26f);
                        if (WindowUi.ButtonText(resumeBtn, ja ? "再開" : "Resume"))
                        {
                            ctrl.ResumeSuspendedSite(site.siteId);
                            lastFeedbackMessage = ja
                                ? string.Format("「{0}」の運用を再開しました。", sName)
                                : string.Format("Resumed operations at {0}.", sName);
                        }
                        WindowUi.Label(new Rect(rowRect.x + 6f, rowRect.y, rowRect.width - 74f, rowRect.height), rowText);
                    }
                    else
                    {
                        WindowUi.Label(new Rect(rowRect.x + 6f, rowRect.y, rowRect.width - 10f, rowRect.height), rowText);
                    }

                    if (Widgets.ButtonInvisible(new Rect(rowRect.x, rowRect.y, rowRect.width - (suspended ? 66f : 0f), rowRect.height)))
                    {
                        selectedSiteId = site.siteId;
                    }

                    y += 36f;
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }

            // Left Bottom: Assigned roster for selected site
            float rosterHeaderY = siteListOuter.yMax + 10f;
            string selName = ctrl.GetSiteDisplayName(selectedSiteId);
            WindowUi.Label(new Rect(leftInner.x, rosterHeaderY, leftInner.width, 24f),
                ja ? string.Format("配属名簿：{0}", selName) : string.Format("Assigned Roster: {0}", selName));

            List<DelegatedRosterEntryRecord> siteEntries = ctrl.GetRosterEntriesForSite(selectedSiteId);
            Rect rosterOuter = new Rect(leftInner.x, rosterHeaderY + 26f, leftInner.width, leftInner.yMax - (rosterHeaderY + 26f));
            Rect rosterView = new Rect(0f, 0f, rosterOuter.width - 16f, Math.Max(36f, siteEntries.Count * 34f));

            WindowUi.BeginScrollView(rosterOuter, ref siteRosterScrollPos, rosterView, true);
            try
            {
                if (siteEntries.Count == 0)
                {
                    WindowUi.Label(new Rect(4f, 4f, rosterView.width - 8f, 28f),
                        ja ? "この拠点にはまだ誰も配属されていません。" : "No colonists or animals assigned to this site yet.");
                }
                else
                {
                    float y = 0f;
                    for (int i = 0; i < siteEntries.Count; i++)
                    {
                        DelegatedRosterEntryRecord entry = siteEntries[i];
                        Rect row = new Rect(0f, y, rosterView.width, 30f);
                        Widgets.DrawHighlightIfMouseover(row);
                        string kind = entry.isAnimal ? (ja ? "動物" : "Animal") : (ja ? "入植者" : "Colonist");
                        string badge = !string.IsNullOrEmpty(entry.aptitudeBadge) ? (" " + BadgeText(entry.aptitudeBadge, ja)) : string.Empty;
                        string line = string.Format("[{0}] {1}{2}", kind, entry.pawnLabel, badge);
                        WindowUi.Label(new Rect(row.x + 4f, row.y, row.width - 96f, row.height), line);

                        Rect btnRect = new Rect(row.xMax - 90f, row.y + 2f, 86f, 26f);
                        if (WindowUi.ButtonText(btnRect, ja ? "帰還解除" : "Unassign"))
                        {
                            string msg;
                            ctrl.UnassignPawn(entry.pawnThingId, out msg);
                            lastFeedbackMessage = msg;
                        }
                        y += 34f;
                    }
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }

            // Right Pane: Home colonists & animals
            string specName = ctrl.GetSiteSpecialtyName(selectedSiteId);
            WindowUi.Label(new Rect(rightInner.x, rightInner.y, rightInner.width, 24f),
                ja
                    ? string.Format("本拠地の入植者・運搬動物（選択先専門：{0}）", specName)
                    : string.Format("Home Colonists & Animals (Target Specialty: {0})", specName));

            List<Pawn> homePawns = ctrl.GetHomeColonistsAndAnimals();
            Rect homeOuter = new Rect(rightInner.x, rightInner.y + 28f, rightInner.width, rightInner.height - 28f);
            Rect homeView = new Rect(0f, 0f, homeOuter.width - 16f, Math.Max(36f, homePawns.Count * 36f));

            WindowUi.BeginScrollView(homeOuter, ref homePawnsScrollPos, homeView, true);
            try
            {
                if (homePawns.Count == 0)
                {
                    WindowUi.Label(new Rect(4f, 4f, homeView.width - 8f, 28f),
                        ja ? "本拠地マップに入植者・動物が見つかりません。" : "No colonists or animals found on home map.");
                }
                else
                {
                    float y = 0f;
                    for (int i = 0; i < homePawns.Count; i++)
                    {
                        Pawn p = homePawns[i];
                        Rect row = new Rect(0f, y, homeView.width, 32f);
                        Widgets.DrawHighlightIfMouseover(row);

                        int skillLv;
                        string badge = BadgeText(ctrl.ComputeAptitudeBadge(p, selectedSiteId, out skillLv), ja);
                        string assignedSite = ctrl.GetAssignedSiteId(p.ThingID);
                        bool isAssigned = !string.IsNullOrEmpty(assignedSite);
                        bool isAnimal = p.RaceProps != null && !p.RaceProps.Humanlike;

                        string infoText;
                        if (isAnimal)
                        {
                            infoText = string.Format("{0} {1}", p.LabelShortCap, badge);
                        }
                        else
                        {
                            infoText = ja
                                ? string.Format("{0} (Lv.{1}) {2}", p.LabelShortCap, skillLv, badge)
                                : string.Format("{0} (Lv.{1}) {2}", p.LabelShortCap, skillLv, badge);
                        }

                        if (isAssigned)
                        {
                            string assignedName = ctrl.GetSiteDisplayName(assignedSite);
                            WindowUi.Label(new Rect(row.x + 4f, row.y, row.width - 166f, row.height), infoText);
                            Color prevC = GUI.color;
                            GUI.color = new Color(0.65f, 0.65f, 0.65f);
                            WindowUi.Label(new Rect(row.xMax - 160f, row.y, 156f, row.height),
                                ja ? string.Format("配属済: {0}", assignedName) : string.Format("Assigned: {0}", assignedName));
                            GUI.color = prevC;
                        }
                        else
                        {
                            WindowUi.Label(new Rect(row.x + 4f, row.y, row.width - 110f, row.height), infoText);
                            Rect assignBtn = new Rect(row.xMax - 104f, row.y + 3f, 100f, 26f);
                            if (WindowUi.ButtonText(assignBtn, ja ? "派遣登録" : "Assign"))
                            {
                                string msg;
                                ctrl.AssignPawnToSite(p, selectedSiteId, out msg);
                                lastFeedbackMessage = msg;
                            }
                        }

                        y += 36f;
                    }
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawCrisisTab(Rect rect, RimWorld17DelegatedRosterAndCrisisController ctrl, bool ja)
        {
            float leftW = Mathf.Floor(rect.width * 0.45f);
            float gap = 12f;
            Rect leftPane = new Rect(rect.x, rect.y, leftW, rect.height);
            Rect rightPane = new Rect(leftPane.xMax + gap, rect.y, rect.width - leftW - gap, rect.height);

            Widgets.DrawMenuSection(leftPane);
            Widgets.DrawMenuSection(rightPane);

            Rect leftInner = leftPane.ContractedBy(8f);
            Rect rightInner = rightPane.ContractedBy(8f);

            // Top test scan button
            Rect scanBtnRect = new Rect(leftInner.x, leftInner.y, leftInner.width, 30f);
            if (Prefs.DevMode && WindowUi.ButtonText(scanBtnRect, ja ? "辺境警戒スキャン（危機テスト発生）" : "Frontier Alert Scan (Trigger Test Crisis)"))
            {
                DelegatedCrisisEventRecord created = ctrl.TriggerTestCrisis();
                if (created == null)
                {
                    lastFeedbackMessage = ja ? "対象となる拠点がありません。" : "No eligible site.";
                }
                else
                {
                    selectedCrisisId = created.crisisId;
                    lastFeedbackMessage = ja
                        ? string.Format("危機テスト発生：{0}（{1}）", created.siteName, ctrl.GetCrisisTypeLabel(created.crisisType))
                        : string.Format("Test crisis triggered: {0} ({1})", created.siteName, ctrl.GetCrisisTypeLabel(created.crisisType));
                }
            }

            List<DelegatedCrisisEventRecord> activeList = ctrl.GetActiveCrises();
            if (string.IsNullOrEmpty(selectedCrisisId) && activeList.Count > 0)
            {
                selectedCrisisId = activeList[0].crisisId;
            }

            // Active crises list
            float activeHdrY = Prefs.DevMode ? scanBtnRect.yMax + 8f : leftInner.y;
            Text.Anchor = TextAnchor.MiddleLeft;
            WindowUi.Label(new Rect(leftInner.x, activeHdrY, leftInner.width, 24f),
                ja ? string.Format("発生中の危機 ({0})", activeList.Count) : string.Format("Active Crises ({0})", activeList.Count));

            Rect activeOuter = new Rect(leftInner.x, activeHdrY + 26f, leftInner.width, 190f);
            Rect activeView = new Rect(0f, 0f, activeOuter.width - 16f, Math.Max(36f, activeList.Count * 36f));

            WindowUi.BeginScrollView(activeOuter, ref crisisListScrollPos, activeView, true);
            try
            {
                if (activeList.Count == 0)
                {
                    WindowUi.Label(new Rect(4f, 4f, activeView.width - 8f, 28f),
                        ja ? "現在発生中の危機はありません。" : "No active crises at this time.");
                }
                else
                {
                    float y = 0f;
                    for (int i = 0; i < activeList.Count; i++)
                    {
                        DelegatedCrisisEventRecord c = activeList[i];
                        Rect row = new Rect(0f, y, activeView.width, 32f);
                        bool sel = string.Equals(selectedCrisisId, c.crisisId, StringComparison.Ordinal);
                        if (sel)
                        {
                            Widgets.DrawHighlightSelected(row);
                        }
                        else
                        {
                            Widgets.DrawHighlightIfMouseover(row);
                        }

                        string label = string.Format("[{0}] {1}", ctrl.GetCrisisTypeLabel(c.crisisType), c.siteName);
                        WindowUi.Label(new Rect(row.x + 6f, row.y, row.width - 12f, row.height), label);
                        if (Widgets.ButtonInvisible(row))
                        {
                            selectedCrisisId = c.crisisId;
                        }
                        y += 36f;
                    }
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }

            // Resolved history (latest 20)
            List<DelegatedCrisisEventRecord> history = ctrl.GetResolvedHistory();
            float histHdrY = activeOuter.yMax + 10f;
            WindowUi.Label(new Rect(leftInner.x, histHdrY, leftInner.width, 24f),
                ja ? string.Format("解決履歴（最新 {0} 件）", history.Count) : string.Format("Resolved History (Latest {0})", history.Count));

            Rect histOuter = new Rect(leftInner.x, histHdrY + 26f, leftInner.width, leftInner.yMax - (histHdrY + 26f));
            Rect histView = new Rect(0f, 0f, histOuter.width - 16f, Math.Max(36f, history.Count * 46f));

            WindowUi.BeginScrollView(histOuter, ref historyScrollPos, histView, true);
            try
            {
                if (history.Count == 0)
                {
                    WindowUi.Label(new Rect(4f, 4f, histView.width - 8f, 28f),
                        ja ? "解決済みの危機履歴はまだありません。" : "No resolved crisis history yet.");
                }
                else
                {
                    float y = 0f;
                    for (int i = 0; i < history.Count; i++)
                    {
                        DelegatedCrisisEventRecord h = history[i];
                        Rect row = new Rect(0f, y, histView.width, 42f);
                        string line = string.Format("{0} ({1}): {2}", h.siteName, ctrl.GetCrisisTypeLabel(h.crisisType), h.outcomeSummary);
                        WindowUi.Label(row, line);
                        y += 46f;
                    }
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }

            // Right Pane: Selected crisis 3-choice action panel
            DelegatedCrisisEventRecord selectedCrisis = null;
            for (int i = 0; i < activeList.Count; i++)
            {
                if (string.Equals(activeList[i].crisisId, selectedCrisisId, StringComparison.Ordinal))
                {
                    selectedCrisis = activeList[i];
                    break;
                }
            }

            if (selectedCrisis == null)
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                WindowUi.Label(rightInner,
                    ja ? "左の一覧から対応する危機を選択してください。" : "Select an active crisis from the list on the left.");
                return;
            }

            if (!ctrl.Selectable(selectedCrisis))
            {
                WindowUi.Label(rightInner, ja ? "危機の記録を確認してください。" : "Crisis requires review.");
                return;
            }
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Medium;
            WindowUi.Label(new Rect(rightInner.x, rightInner.y, rightInner.width, 32f),
                string.Format("{0} — {1}", selectedCrisis.siteName, ctrl.GetCrisisTypeLabel(selectedCrisis.crisisType)));

            Text.Font = GameFont.Small;
            List<DelegatedRosterEntryRecord> assigned = ctrl.GetRosterEntriesForSite(selectedCrisis.siteId);
            int optAPct = ctrl.CalculateOptionASuccessPercent(selectedCrisis.siteId);

            string infoBlock = ja
                ? string.Format("現地配属：{0} 名/頭  |  案A 予測成功率：{1}%", assigned.Count, optAPct)
                : string.Format("Local Assignees: {0}  |  Option A Est. Success: {1}%", assigned.Count, optAPct);
            WindowUi.Label(new Rect(rightInner.x, rightInner.y + 38f, rightInner.width, 26f), infoBlock);

            // Option A
            float yPos = rightInner.y + 78f;
            Rect optABox = new Rect(rightInner.x, yPos, rightInner.width, 104f);
            Widgets.DrawBoxSolid(optABox, new Color(0.16f, 0.2f, 0.24f, 0.6f));
            Rect optAInner = optABox.ContractedBy(8f);
            WindowUi.Label(new Rect(optAInner.x, optAInner.y, optAInner.width, 48f),
                ja
                    ? string.Format("案 A：現地防衛・現地対応（本拠地コスト 0・成功率 {0}%）\n成功時はボーナス物資をポッド回収。失敗時は軽微損耗リスクあり。", optAPct)
                    : string.Format("Option A: Local Defense (Home cost 0, {0}% success)\nDrops bonus supplies on success; minor attrition risk on failure.", optAPct));
            if (WindowUi.ButtonText(new Rect(optAInner.x, optAInner.y + 54f, 220f, 30f),
                ja ? "案 A を実行" : "Execute Option A"))
            {
                string msg;
                ctrl.ResolveCrisisOptionA(selectedCrisis.crisisId, out msg);
                lastFeedbackMessage = msg;
                selectedCrisisId = string.Empty;
            }

            // Option B
            yPos = optABox.yMax + 12f;
            ThingDef pDef;
            ThingDef fDef;
            int reqCount;
            string costLabel;
            ctrl.GetOptionBCost(selectedCrisis.crisisType, out pDef, out fDef, out reqCount, out costLabel);
            int currentStock = (int)Math.Min(Int32.MaxValue, (long)ctrl.CountHomeColonyItem(pDef) + ctrl.CountHomeColonyItem(fDef));

            Rect optBBox = new Rect(rightInner.x, yPos, rightInner.width, 114f);
            Widgets.DrawBoxSolid(optBBox, new Color(0.16f, 0.22f, 0.18f, 0.6f));
            Rect optBInner = optBBox.ContractedBy(8f);
            WindowUi.Label(new Rect(optBInner.x, optBInner.y, optBInner.width, 54f),
                ja
                    ? string.Format("案 B：本拠地から緊急空輸救援（必要：{0} / 所持：{1}）\n本拠地の実資材を消費して 100% 確実に拠点防衛＆信頼回復。", costLabel, currentStock)
                    : string.Format("Option B: Emergency Airlift (Cost: {0} / Stock: {1})\nConsumes home supplies for 100% guaranteed defense and trust recovery.", costLabel, currentStock));
            if (currentStock < reqCount)
                WindowUi.Label(new Rect(optBInner.x, optBInner.y + 60f, 220f, 30f), ja ? "物資不足" : "Insufficient supplies");
            if (currentStock >= reqCount && WindowUi.ButtonText(new Rect(optBInner.x, optBInner.y + 60f, 220f, 30f),
                ja ? "案 B を実行" : "Execute Option B"))
            {
                string msg;
                if (ctrl.ResolveCrisisOptionB(selectedCrisis.crisisId, out msg))
                {
                    selectedCrisisId = string.Empty;
                }
                lastFeedbackMessage = msg;
            }

            // Option C
            yPos = optBBox.yMax + 12f;
            Rect optCBox = new Rect(rightInner.x, yPos, rightInner.width, 104f);
            Widgets.DrawBoxSolid(optCBox, new Color(0.22f, 0.19f, 0.16f, 0.6f));
            Rect optCInner = optCBox.ContractedBy(8f);
            WindowUi.Label(new Rect(optCInner.x, optCInner.y, optCInner.width, 48f),
                ja
                    ? string.Format("案 C：安全退避・一時引揚げ（現地配属 {0} 名/頭を無傷で帰還）\n人員・動物を本拠地名簿へ帰還させ、施設のみ一時休止にする安全策。", assigned.Count)
                    : string.Format("Option C: Safe Evacuation (Return {0} assignees unharmed)\nReturns all personnel/animals to home roster and suspends the site.", assigned.Count));
            if (WindowUi.ButtonText(new Rect(optCInner.x, optCInner.y + 54f, 220f, 30f),
                ja ? "案 C を実行" : "Execute Option C"))
            {
                string msg;
                ctrl.ResolveCrisisOptionC(selectedCrisis.crisisId, out msg);
                lastFeedbackMessage = msg;
                selectedCrisisId = string.Empty;
            }
        }
    }
}