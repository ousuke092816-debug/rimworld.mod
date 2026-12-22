using System;
using System.Collections.Generic;
using System.Text;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public sealed class LegacyColonistChronicleRecord : IExposable
    {
        public string PawnThingId;
        public string DisplayName;
        public string FullName;
        public string GenerationTier;
        public string CultureId;
        public int BiologicalAge;
        public int RecordedDay;
        public int LastSeenDay;
        public string DeedNote;
        public bool IsDeceased;
        public bool IsAwayOrMissing;
        public bool MemorialDedicated;
        public string MemorialEpitaph;
        public int MemorialDay;

        public LegacyColonistChronicleRecord()
        {
            PawnThingId = string.Empty;
            DisplayName = string.Empty;
            FullName = string.Empty;
            GenerationTier = RimWorld17GenerationalLegacyArchiveController.TierFounder;
            CultureId = RimWorld17GenerationalLegacyArchiveController.CultureStarmound;
            BiologicalAge = 0;
            RecordedDay = 1;
            LastSeenDay = 1;
            DeedNote = string.Empty;
            IsDeceased = false;
            IsAwayOrMissing = false;
            MemorialDedicated = false;
            MemorialEpitaph = string.Empty;
            MemorialDay = 0;
        }

        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                SavedPlayerText.Verify(DisplayName);
                SavedPlayerText.Verify(FullName);
                SavedPlayerText.Verify(DeedNote);
                SavedPlayerText.Verify(MemorialEpitaph);
            }
            Scribe_Values.Look<string>(ref PawnThingId, "INH_Legacy_PawnThingId", string.Empty);
            Scribe_Values.Look<string>(ref DisplayName, "INH_Legacy_DisplayName", string.Empty);
            Scribe_Values.Look<string>(ref FullName, "INH_Legacy_FullName", string.Empty);
            Scribe_Values.Look<string>(ref GenerationTier, "INH_Legacy_GenerationTier", RimWorld17GenerationalLegacyArchiveController.TierFounder);
            Scribe_Values.Look<string>(ref CultureId, "INH_Legacy_CultureId", RimWorld17GenerationalLegacyArchiveController.CultureStarmound);
            Scribe_Values.Look<int>(ref BiologicalAge, "INH_Legacy_BiologicalAge", 0);
            Scribe_Values.Look<int>(ref RecordedDay, "INH_Legacy_RecordedDay", 1);
            Scribe_Values.Look<int>(ref LastSeenDay, "INH_Legacy_LastSeenDay", 1);
            Scribe_Values.Look<string>(ref DeedNote, "INH_Legacy_DeedNote", string.Empty);
            Scribe_Values.Look<bool>(ref IsDeceased, "INH_Legacy_IsDeceased", false);
            Scribe_Values.Look<bool>(ref IsAwayOrMissing, "INH_Legacy_IsAwayOrMissing", false);
            Scribe_Values.Look<bool>(ref MemorialDedicated, "INH_Legacy_MemorialDedicated", false);
            Scribe_Values.Look<string>(ref MemorialEpitaph, "INH_Legacy_MemorialEpitaph", string.Empty);
            Scribe_Values.Look<int>(ref MemorialDay, "INH_Legacy_MemorialDay", 0);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                SavedPlayerText.Verify(DisplayName);
                SavedPlayerText.Verify(FullName);
                SavedPlayerText.Verify(DeedNote);
                SavedPlayerText.Verify(MemorialEpitaph);
            }
        }
    }

    public sealed class LegacyTimelineEntryRecord : IExposable
    {
        public string EntryId;
        public int Day;
        public string Category;
        public string Title;
        public string Body;
        public bool IsCustom;
        public string MemorialPawnId = string.Empty;

        public LegacyTimelineEntryRecord()
        {
            EntryId = string.Empty;
            Day = 1;
            Category = RimWorld17GenerationalLegacyArchiveController.CategoryPioneering;
            Title = string.Empty;
            Body = string.Empty;
            IsCustom = false;
        }

        public void ExposeData()
        {
            Scribe_Values.Look<string>(ref EntryId, "INH_Legacy_EntryId", string.Empty);
            Scribe_Values.Look<int>(ref Day, "INH_Legacy_Day", 1);
            Scribe_Values.Look<string>(ref Category, "INH_Legacy_Category", RimWorld17GenerationalLegacyArchiveController.CategoryPioneering);
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                SavedPlayerText.Verify(Title);
                SavedPlayerText.Verify(Body);
            }
            Scribe_Values.Look<string>(ref Title, "INH_Legacy_Title", string.Empty);
            Scribe_Values.Look<string>(ref Body, "INH_Legacy_Body", string.Empty);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                SavedPlayerText.Verify(Title);
                SavedPlayerText.Verify(Body);
            }
            Scribe_Values.Look<bool>(ref IsCustom, "INH_Legacy_IsCustom", false);
            Scribe_Values.Look<string>(ref MemorialPawnId, "INH_Legacy_MemorialPawnId", string.Empty);
        }
    }

    public sealed class RimWorld17GenerationalLegacyArchiveController : WorldComponent
    {
        public const int MaxColonistRecords = 80;
        public const int MaxTimelineEntries = 60;

        public const string TierFounder = "founder";
        public const string TierMigrant = "migrant";
        public const string TierNextGen = "nextgen";

        public const string CategoryPioneering = "pioneering";
        public const string CategoryDiplomacy = "diplomacy";
        public const string CategoryArchitecture = "architecture";
        public const string CategoryFamily = "family";
        public const string CategoryMemorial = "memorial";

        public const string CultureStarmound = "starmound";
        public const string CultureIrontree = "irontree";
        public const string CultureForge = "forge";
        public const string CultureWhitecrown = "whitecrown";
        public const string CultureTidering = "tidering";
        public const string CultureSkymark = "skymark";

        public static readonly string[] CanonicalCultureIds = new string[]
        {
            CultureStarmound,
            CultureIrontree,
            CultureForge,
            CultureWhitecrown,
            CultureTidering,
            CultureSkymark
        };

        public static readonly string[] TimelineCategories = new string[]
        {
            CategoryPioneering,
            CategoryDiplomacy,
            CategoryArchitecture,
            CategoryFamily,
            CategoryMemorial
        };

        private string settlementMotto;
        private List<LegacyColonistChronicleRecord> colonistRecords;
        private List<LegacyTimelineEntryRecord> timelineEntries;
        private int foundedDay;
        private int generationsCount;
        private int memorialsDedicatedCount;
        private bool initialSyncCompleted;
        private int lastSyncDay;
        private int nextEntrySequence;
        private int nextManualColonistSequence;

        public RimWorld17GenerationalLegacyArchiveController(RimWorld.Planet.World world)
            : base(world)
        {
            settlementMotto = string.Empty;
            colonistRecords = new List<LegacyColonistChronicleRecord>();
            timelineEntries = new List<LegacyTimelineEntryRecord>();
            foundedDay = 1;
            generationsCount = 1;
            memorialsDedicatedCount = 0;
            initialSyncCompleted = false;
            lastSyncDay = 0;
            nextEntrySequence = 1;
            nextManualColonistSequence = 1;
        }

        public static RimWorld17GenerationalLegacyArchiveController Current
        {
            get
            {
                if (Find.World == null)
                {
                    return null;
                }
                return Find.World.GetComponent<RimWorld17GenerationalLegacyArchiveController>();
            }
        }

        public string SettlementMotto
        {
            get
            {
                if (string.IsNullOrEmpty(settlementMotto))
                {
                    return GetDefaultMotto(IsJapanese());
                }
                return settlementMotto;
            }
        }

        public List<LegacyColonistChronicleRecord> ColonistRecords
        {
            get
            {
                EnsureCollections();
                return colonistRecords;
            }
        }

        public List<LegacyTimelineEntryRecord> TimelineEntries
        {
            get
            {
                EnsureCollections();
                return timelineEntries;
            }
        }

        public int FoundedDay
        {
            get { return foundedDay > 0 ? foundedDay : 1; }
        }

        public int GenerationsCount
        {
            get { return generationsCount > 0 ? generationsCount : 1; }
        }

        public int MemorialsDedicatedCount
        {
            get { return memorialsDedicatedCount >= 0 ? memorialsDedicatedCount : 0; }
        }

        public int LastSyncDay
        {
            get { return lastSyncDay; }
        }

        public override void FinalizeInit(bool fromLoad)
        {
            base.FinalizeInit(fromLoad);
            EnsureCollections();

            // The first campaign day is zero, including after a later reload.
            if (foundedDay < 0)
            {
                foundedDay = GetCurrentCampaignDay();
            }
            if (generationsCount < 1)
            {
                generationsCount = 1;
            }
            if (memorialsDedicatedCount < 0)
            {
                memorialsDedicatedCount = 0;
            }
            if (nextEntrySequence < 1)
            {
                nextEntrySequence = timelineEntries.Count + 1;
            }
            if (nextManualColonistSequence < 1)
            {
                nextManualColonistSequence = 1;
            }

            SanitizeRecords();

            if (!fromLoad && !initialSyncCompleted)
            {
                if (HasPlayerHomeMap())
                {
                    SyncFromPlayerMaps(false);
                }
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                SavedPlayerText.Verify(settlementMotto);
            }
            Scribe_Values.Look<string>(ref settlementMotto, "INH_Legacy_SettlementMotto", string.Empty);
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                SavedPlayerText.Verify(settlementMotto);
            }
            Scribe_Collections.Look<LegacyColonistChronicleRecord>(ref colonistRecords, "INH_Legacy_ColonistRecords", LookMode.Deep);
            Scribe_Collections.Look<LegacyTimelineEntryRecord>(ref timelineEntries, "INH_Legacy_TimelineEntries", LookMode.Deep);
            Scribe_Values.Look<int>(ref foundedDay, "INH_Legacy_FoundedDay", 1);
            Scribe_Values.Look<int>(ref generationsCount, "INH_Legacy_GenerationsCount", 1);
            Scribe_Values.Look<int>(ref memorialsDedicatedCount, "INH_Legacy_MemorialsDedicatedCount", 0);
            Scribe_Values.Look<bool>(ref initialSyncCompleted, "INH_Legacy_InitialSyncCompleted", false);
            Scribe_Values.Look<int>(ref lastSyncDay, "INH_Legacy_LastSyncDay", 0);
            Scribe_Values.Look<int>(ref nextEntrySequence, "INH_Legacy_NextEntrySequence", 1);
            Scribe_Values.Look<int>(ref nextManualColonistSequence, "INH_Legacy_NextManualColonistSequence", 1);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                EnsureCollections();
                SanitizeRecords();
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
            if (!initialSyncCompleted)
            {
                if (ticks % 180 == 0 && HasPlayerHomeMap())
                {
                    SyncFromPlayerMaps(false);
                }
                return;
            }

            if (ticks % 60000 == 0 && HasPlayerHomeMap())
            {
                SyncFromPlayerMaps(false);
            }
        }

        public int GetCurrentCampaignDay()
        {
            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            if (host != null && host.IsEnabled && host.Campaign != null && host.Campaign.CurrentDay >= 0)
            {
                return host.Campaign.CurrentDay;
            }

            // A campaign created in an existing world starts at its own day zero.
            return 0;
        }

        public int GetElapsedDays()
        {
            int current = GetCurrentCampaignDay();
            int start = Math.Max(0, foundedDay);
            int elapsed = (current - start) + 1;
            return elapsed > 0 ? elapsed : 1;
        }

        public int GetFounderCount()
        {
            EnsureCollections();
            int count = 0;
            for (int i = 0; i < colonistRecords.Count; i++)
            {
                LegacyColonistChronicleRecord rec = colonistRecords[i];
                if (rec != null && rec.GenerationTier == TierFounder)
                {
                    count++;
                }
            }
            return count;
        }

        public int GetDeceasedCount()
        {
            EnsureCollections();
            int count = 0;
            for (int i = 0; i < colonistRecords.Count; i++)
            {
                LegacyColonistChronicleRecord rec = colonistRecords[i];
                if (rec != null && rec.IsDeceased)
                {
                    count++;
                }
            }
            return count;
        }

        public void SetSettlementMotto(string newMotto)
        {
            TrySetSettlementMotto(newMotto);
        }

        internal bool TrySetSettlementMotto(string newMotto)
        {
            string trimmed;
            if (!SavedPlayerText.TryRequired(newMotto, 140, out trimmed)) return false;
            settlementMotto = trimmed;
            return true;
        }

        public int SyncFromPlayerMaps(bool manualTrigger)
        {
            EnsureCollections();
            if (Find.Maps == null)
            {
                return 0;
            }

            bool ja = IsJapanese();
            int currentDay = GetCurrentCampaignDay();
            List<Map> maps = Find.Maps;
            Dictionary<string, Pawn> activeColonists = new Dictionary<string, Pawn>();
            Dictionary<string, Pawn> deadKnownPawns = new Dictionary<string, Pawn>();

            bool sawHome = false;
            for (int m = 0; m < maps.Count; m++)
            {
                Map map = maps[m];
                if (map == null) return 0;
                if (!map.IsPlayerHome) continue;
                if (map.mapPawns == null) return 0;
                sawHome = true;
                List<Pawn> freeColonists = map.mapPawns.FreeColonists;
                List<Pawn> allMapPawns = map.mapPawns.AllPawns;
                if (freeColonists == null || allMapPawns == null) return 0;
                foreach (Pawn pawn in freeColonists)
                {
                    if (pawn == null || !IsArchivePawnId(pawn.ThingID)) return 0;
                    if (!activeColonists.ContainsKey(pawn.ThingID))
                        activeColonists.Add(pawn.ThingID, pawn);
                }
                foreach (Pawn mp in allMapPawns)
                {
                    if (mp == null || !IsArchivePawnId(mp.ThingID)) return 0;
                    if (mp.Dead && !deadKnownPawns.ContainsKey(mp.ThingID))
                        deadKnownPawns.Add(mp.ThingID, mp);
                }
            }

            if (!sawHome) return 0;
            if (Find.WorldPawns != null && Find.WorldPawns.AllPawnsDead != null)
            {
                foreach (Pawn dp in Find.WorldPawns.AllPawnsDead)
                {
                    if (dp != null && !string.IsNullOrEmpty(dp.ThingID))
                    {
                        if (!deadKnownPawns.ContainsKey(dp.ThingID))
                        {
                            deadKnownPawns.Add(dp.ThingID, dp);
                        }
                    }
                }
            }

            bool isFirstSync = !HasArchivePawn();
            int newlyAddedCount = 0;
            int newlyDeceasedCount = 0;

            Dictionary<string, LegacyColonistChronicleRecord> existingById = new Dictionary<string, LegacyColonistChronicleRecord>();
            for (int i = 0; i < colonistRecords.Count; i++)
            {
                LegacyColonistChronicleRecord rec = colonistRecords[i];
                if (rec != null && !string.IsNullOrEmpty(rec.PawnThingId) && !existingById.ContainsKey(rec.PawnThingId))
                {
                    existingById.Add(rec.PawnThingId, rec);
                }
            }

            foreach (KeyValuePair<string, Pawn> kv in activeColonists)
            {
                string thingId = kv.Key;
                Pawn pawn = kv.Value;
                int age = pawn.ageTracker != null ? pawn.ageTracker.AgeBiologicalYears : 0;
                string shortName = !string.IsNullOrEmpty(pawn.LabelShortCap) ? pawn.LabelShortCap : thingId;
                string fullName = pawn.Name != null ? pawn.Name.ToStringFull : shortName;
                SavedPlayerText.Verify(shortName);
                SavedPlayerText.Verify(fullName);

                LegacyColonistChronicleRecord existing;
                if (existingById.TryGetValue(thingId, out existing))
                {
                    existing.DisplayName = shortName;
                    existing.FullName = fullName;
                    existing.BiologicalAge = age;
                    existing.LastSeenDay = currentDay;
                    existing.IsDeceased = pawn.Dead;
                    existing.IsAwayOrMissing = false;
                }
                else
                {
                    if (colonistRecords.Count >= MaxColonistRecords)
                    {
                        continue;
                    }

                    string tier;
                    if (isFirstSync)
                    {
                        tier = TierFounder;
                    }
                    else if (age < 13)
                    {
                        tier = TierNextGen;
                    }
                    else
                    {
                        tier = TierMigrant;
                    }

                    LegacyColonistChronicleRecord newRec = new LegacyColonistChronicleRecord();
                    newRec.PawnThingId = thingId;
                    newRec.DisplayName = shortName;
                    newRec.FullName = fullName;
                    newRec.GenerationTier = tier;
                    newRec.CultureId = InferInitialCultureId(thingId);
                    newRec.BiologicalAge = age;
                    newRec.RecordedDay = currentDay;
                    newRec.LastSeenDay = currentDay;
                    newRec.DeedNote = GetDefaultDeedNote(tier, ja);
                    newRec.IsDeceased = pawn.Dead;
                    newRec.IsAwayOrMissing = false;
                    newRec.MemorialDedicated = false;
                    newRec.MemorialEpitaph = string.Empty;
                    newRec.MemorialDay = 0;

                    colonistRecords.Add(newRec);
                    existingById.Add(thingId, newRec);
                    newlyAddedCount++;

                    if (!isFirstSync)
                    {
                        if (tier == TierNextGen)
                        {
                            AddTimelineInternal(
                                currentDay,
                                CategoryFamily,
                                ja ? string.Format("新世代「{0}」の誕生・合流", shortName) : string.Format("Next Generation: {0}", shortName),
                                ja ? string.Format("{0}（{1}歳／{2}系譜）が星の子として開拓世代記へ迎えられた。", fullName, age, GetCultureLabel(newRec.CultureId, true))
                                   : string.Format("{0} (age {1}, {2} lineage) entered the archive as part of the next generation.", fullName, age, GetCultureLabel(newRec.CultureId, false)),
                                false);
                        }
                        else
                        {
                            AddTimelineInternal(
                                currentDay,
                                CategoryPioneering,
                                ja ? string.Format("新たな住民「{0}」が合流", shortName) : string.Format("New Settler Joined: {0}", shortName),
                                ja ? string.Format("{0}（{1}歳／{2}系譜）が入植地の暮らしに加わった。", fullName, age, GetCultureLabel(newRec.CultureId, true))
                                   : string.Format("{0} (age {1}, {2} lineage) joined the settlement community.", fullName, age, GetCultureLabel(newRec.CultureId, false)),
                                false);
                        }
                    }
                }
            }

            for (int r = 0; r < colonistRecords.Count; r++)
            {
                LegacyColonistChronicleRecord rec = colonistRecords[r];
                if (rec == null || !IsArchivePawnId(rec.PawnThingId))
                {
                    continue;
                }

                if (activeColonists.ContainsKey(rec.PawnThingId))
                {
                    continue;
                }

                Pawn deadPawn;
                if (deadKnownPawns.TryGetValue(rec.PawnThingId, out deadPawn))
                {
                    if (!rec.IsDeceased)
                    {
                        rec.IsDeceased = true;
                        rec.IsAwayOrMissing = false;
                        if (deadPawn.ageTracker != null)
                        {
                            rec.BiologicalAge = deadPawn.ageTracker.AgeBiologicalYears;
                        }
                        newlyDeceasedCount++;

                        AddTimelineInternal(
                            currentDay,
                            CategoryMemorial,
                            ja ? string.Format("追悼記録：{0}、星へ還る", rec.DisplayName) : string.Format("In Memoriam: {0}", rec.DisplayName),
                            ja ? string.Format("{0}（{1}）の永眠を確認。開拓世代記へ追悼対象として永久保存された。", rec.FullName, GetTierLabel(rec.GenerationTier, true))
                               : string.Format("{0} ({1}) has passed away and is preserved in the legacy archive for memorial dedication.", rec.FullName, GetTierLabel(rec.GenerationTier, false)),
                            false);
                    }
                }
                else
                {
                    if (!rec.IsDeceased)
                    {
                        rec.IsAwayOrMissing = true;
                    }
                }
            }

            initialSyncCompleted = !isFirstSync || newlyAddedCount > 0;
            if (isFirstSync && newlyAddedCount > 0)
            {
                foundedDay = currentDay;
                AddTimelineInternal(
                    currentDay,
                    CategoryPioneering,
                    ja ? "開拓世代記の創設" : "Founding of the Generational Archive",
                    ja ? string.Format("第 1 世代創設者 {0} 名の名を刻み、この星に暮らしを継ぐ記録が始まった。", newlyAddedCount)
                       : string.Format("Recorded {0} Gen 1 founders as the settlement began its generational chronicle on this world.", newlyAddedCount),
                    false);
            }

            lastSyncDay = currentDay;
            RecalculateGenerationsCount();

            if (manualTrigger)
            {
                string msg = ja
                    ? string.Format("台帳同期完了：新規 {0} 名・永眠検出 {1} 名（総登録 {2} 名）", newlyAddedCount, newlyDeceasedCount, colonistRecords.Count)
                    : string.Format("Archive synced: {0} new, {1} deceased detected ({2} total).", newlyAddedCount, newlyDeceasedCount, colonistRecords.Count);
                Messages.Message(msg, MessageTypeDefOf.PositiveEvent, false);
            }

            return newlyAddedCount + newlyDeceasedCount;
        }

        public LegacyColonistChronicleRecord RegisterManualColonist(string displayName, string generationTier, string cultureId, int age, string deedNote)
        {
            EnsureCollections();
            if (colonistRecords.Count >= MaxColonistRecords)
            {
                return null;
            }

            string cleanName, cleanDeed;
            if (!SavedPlayerText.TryRequired(displayName, Int32.MaxValue, out cleanName) ||
                !SavedPlayerText.TryOptional(deedNote, String.Empty, Int32.MaxValue, out cleanDeed))
            {
                return null;
            }

            int currentDay = GetCurrentCampaignDay();
            string safeTier = NormalizeTier(generationTier);
            string safeCulture = NormalizeCultureId(cultureId);
            int safeAge = age < 0 ? 0 : age;

            LegacyColonistChronicleRecord rec = new LegacyColonistChronicleRecord();
            rec.PawnThingId = string.Format("MANUAL_{0}_{1}", currentDay, nextManualColonistSequence);
            nextManualColonistSequence++;
            rec.DisplayName = cleanName;
            rec.FullName = cleanName;
            rec.GenerationTier = safeTier;
            rec.CultureId = safeCulture;
            rec.BiologicalAge = safeAge;
            rec.RecordedDay = currentDay;
            rec.LastSeenDay = currentDay;
            rec.DeedNote = cleanDeed;
            rec.IsDeceased = false;
            rec.IsAwayOrMissing = false;
            rec.MemorialDedicated = false;
            rec.MemorialEpitaph = string.Empty;
            rec.MemorialDay = 0;

            colonistRecords.Add(rec);
            bool ja = IsJapanese();
            AddTimelineInternal(
                currentDay,
                safeTier == TierNextGen ? CategoryFamily : CategoryPioneering,
                ja ? string.Format("記念登録：{0}", cleanName) : string.Format("Commemorative Entry: {0}", cleanName),
                ja ? string.Format("{0}（{1}／{2}）を継承アーカイブへ手動登録した。", cleanName, GetTierLabel(safeTier, true), GetCultureLabel(safeCulture, true))
                   : string.Format("Manually recorded {0} ({1}, {2}) in the legacy archive.", cleanName, GetTierLabel(safeTier, false), GetCultureLabel(safeCulture, false)),
                true);

            RecalculateGenerationsCount();
            return rec;
        }

        public bool UpdateColonistDetails(string pawnThingId, string generationTier, string cultureId, string deedNote, string memorialEpitaph)
        {
            LegacyColonistChronicleRecord rec = FindColonistRecord(pawnThingId);
            if (rec == null)
            {
                return false;
            }

            string cleanDeed, cleanEpitaph;
            if (!SavedPlayerText.TryOptional(deedNote, rec.DeedNote, 360, out cleanDeed) ||
                !SavedPlayerText.TryOptional(memorialEpitaph, rec.MemorialEpitaph, 360, out cleanEpitaph)) return false;
            rec.GenerationTier = NormalizeTier(generationTier);
            rec.CultureId = NormalizeCultureId(cultureId);
            rec.DeedNote = cleanDeed;
            rec.MemorialEpitaph = cleanEpitaph;

            RecalculateGenerationsCount();
            return true;
        }

        public bool AddCustomMilestone(string category, string title, string body)
        {
            EnsureCollections();
            string cleanTitle, cleanBody;
            if (!SavedPlayerText.TryRequired(title, 90, out cleanTitle) ||
                !SavedPlayerText.TryRequired(body, 420, out cleanBody)) return false;

            string safeCategory = NormalizeCategory(category);
            int currentDay = GetCurrentCampaignDay();
            AddTimelineInternal(currentDay, safeCategory, cleanTitle, cleanBody, true);

            if (safeCategory == CategoryFamily && generationsCount < 2)
            {
                generationsCount = 2;
            }

            return true;
        }

        private static string MemorialBody(LegacyColonistChronicleRecord rec, bool ja)
        {
            return ja
                ? string.Format("「{0}」（{1}／{2}）", rec.MemorialEpitaph, GetTierLabel(rec.GenerationTier, true), GetCultureLabel(rec.CultureId, true))
                : string.Format("\"{0}\" ({1}, {2})", rec.MemorialEpitaph, GetTierLabel(rec.GenerationTier, false), GetCultureLabel(rec.CultureId, false));
        }

        private void RefreshMemorialArticle(LegacyColonistChronicleRecord rec, bool ja)
        {
            LegacyTimelineEntryRecord target = null;
            foreach (LegacyTimelineEntryRecord item in timelineEntries)
            {
                if (item == null || !item.IsCustom || item.Category != CategoryMemorial ||
                    item.MemorialPawnId != rec.PawnThingId) continue;
                if (target != null) return;
                target = item;
            }
            // No guessed links for old saves, manually written entries or evicted articles.
            if (target != null) target.Body = MemorialBody(rec, ja);
        }

        public bool DedicateMemorialFor(string pawnThingId, string epitaph)
        {
            LegacyColonistChronicleRecord rec = FindColonistRecord(pawnThingId);
            if (rec == null)
            {
                return false;
            }

            bool ja = IsJapanese();
            int currentDay = GetCurrentCampaignDay();
            string cleanEpitaph = epitaph;
            if (String.IsNullOrEmpty(cleanEpitaph))
            {
                cleanEpitaph = ja
                    ? string.Format("{0}の歩みと志を、次の世代へ確かに継ぐ。", rec.DisplayName)
                    : string.Format("May the deeds and spirit of {0} endure for generations to come.", rec.DisplayName);
            }
            if (!SavedPlayerText.TryRequired(cleanEpitaph, 360, out cleanEpitaph)) return false;

            rec.MemorialEpitaph = cleanEpitaph;
            if (rec.MemorialDedicated)
            {
                RefreshMemorialArticle(rec, ja);
                return true;
            }
            rec.MemorialDedicated = true;
            rec.MemorialDay = currentDay;
            memorialsDedicatedCount++;

            string timelineTitle = ja
                ? (rec.IsDeceased
                    ? string.Format("追悼碑への献辞：{0}", rec.DisplayName)
                    : string.Format("継承顕彰の献辞：{0}", rec.DisplayName))
                : (rec.IsDeceased
                    ? string.Format("Memorial Dedicated: {0}", rec.DisplayName)
                    : string.Format("Legacy Tribute Dedicated: {0}", rec.DisplayName));

            LegacyTimelineEntryRecord article = AddTimelineInternal(currentDay, CategoryMemorial,
                timelineTitle, MemorialBody(rec, ja), true);
            article.MemorialPawnId = rec.PawnThingId;

            if (Find.LetterStack != null)
            {
                string letterTitle = ja
                    ? (rec.IsDeceased ? string.Format("追悼式典：{0}", rec.DisplayName) : string.Format("継承式典：{0}", rec.DisplayName))
                    : (rec.IsDeceased ? string.Format("Memorial Ceremony: {0}", rec.DisplayName) : string.Format("Legacy Ceremony: {0}", rec.DisplayName));

                StringBuilder sb = new StringBuilder();
                if (ja)
                {
                    sb.AppendLine(string.Format("{0}（{1}・{2}系譜）に対し、開拓世代記の記念碑へ献辞が刻まれました。", rec.FullName, GetTierLabel(rec.GenerationTier, true), GetCultureLabel(rec.CultureId, true)));
                    sb.AppendLine();
                    sb.AppendLine(string.Format("碑文：「{0}」", cleanEpitaph));
                    if (!string.IsNullOrEmpty(rec.DeedNote))
                    {
                        sb.AppendLine(string.Format("功績：{0}", rec.DeedNote));
                    }
                    sb.AppendLine();
                    sb.AppendLine(string.Format("入植地の継承標語：{0}", SettlementMotto));
                    sb.AppendLine(string.Format("累計追悼・顕彰碑数：{0}", memorialsDedicatedCount));
                }
                else
                {
                    sb.AppendLine(string.Format("A dedication for {0} ({1}, {2} lineage) has been inscribed on the settlement legacy monument.", rec.FullName, GetTierLabel(rec.GenerationTier, false), GetCultureLabel(rec.CultureId, false)));
                    sb.AppendLine();
                    sb.AppendLine(string.Format("Inscription: \"{0}\"", cleanEpitaph));
                    if (!string.IsNullOrEmpty(rec.DeedNote))
                    {
                        sb.AppendLine(string.Format("Notable Deeds: {0}", rec.DeedNote));
                    }
                    sb.AppendLine();
                    sb.AppendLine(string.Format("Settlement Motto: {0}", SettlementMotto));
                    sb.AppendLine(string.Format("Total Dedicated Memorials: {0}", memorialsDedicatedCount));
                }

                LetterDef letterDef = rec.IsDeceased ? LetterDefOf.NeutralEvent : LetterDefOf.PositiveEvent;
                Find.LetterStack.ReceiveLetter(letterTitle, sb.ToString().TrimEnd(), letterDef);
            }

            return true;
        }

        public LegacyColonistChronicleRecord FindColonistRecord(string pawnThingId)
        {
            if (string.IsNullOrEmpty(pawnThingId))
            {
                return null;
            }
            EnsureCollections();
            LegacyColonistChronicleRecord match = null;
            for (int i = 0; i < colonistRecords.Count; i++)
            {
                LegacyColonistChronicleRecord rec = colonistRecords[i];
                if (rec != null && rec.PawnThingId == pawnThingId)
                {
                    if (match != null) return null;
                    match = rec;
                }
            }
            return match;
        }

        public static bool IsJapanese()
        {
            return RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
        }

        public static string GetDefaultMotto(bool ja)
        {
            return ja
                ? "世代を超えて、この星に暮らしを継ぐ。"
                : "Across generations, we carry life forward on this world.";
        }

        public static string GetCultureLabel(string cultureId, bool ja)
        {
            string normalized = NormalizeCultureId(cultureId);
            if (normalized == CultureStarmound)
            {
                return ja ? "星墓" : "Starmound";
            }
            if (normalized == CultureIrontree)
            {
                return ja ? "鉄樹" : "Irontree";
            }
            if (normalized == CultureForge)
            {
                return ja ? "炉" : "Forge";
            }
            if (normalized == CultureWhitecrown)
            {
                return ja ? "白冠" : "Whitecrown";
            }
            if (normalized == CultureTidering)
            {
                return ja ? "潮環" : "Tidering";
            }
            if (normalized == CultureSkymark)
            {
                return ja ? "空標" : "Skymark";
            }
            return ja ? "星墓" : "Starmound";
        }

        public static string GetTierLabel(string tier, bool ja)
        {
            if (tier == TierFounder)
            {
                return ja ? "第 1 世代・創設者" : "Gen 1 Founder";
            }
            if (tier == TierNextGen)
            {
                return ja ? "新世代・星の子" : "Next Gen / Starborn";
            }
            return ja ? "第 2 世代・後続移住者" : "Gen 2 Settler";
        }

        public static string GetCategoryLabel(string category, bool ja)
        {
            string normalized = NormalizeCategory(category);
            if (normalized == CategoryPioneering)
            {
                return ja ? "開拓" : "Pioneering";
            }
            if (normalized == CategoryDiplomacy)
            {
                return ja ? "外交" : "Diplomacy";
            }
            if (normalized == CategoryArchitecture)
            {
                return ja ? "建築" : "Architecture";
            }
            if (normalized == CategoryFamily)
            {
                return ja ? "家族・世代" : "Family / Gen";
            }
            if (normalized == CategoryMemorial)
            {
                return ja ? "追悼" : "Memorial";
            }
            return ja ? "開拓" : "Pioneering";
        }

        public static string NormalizeCultureId(string cultureId)
        {
            if (string.IsNullOrEmpty(cultureId))
            {
                return CultureStarmound;
            }
            string lower = cultureId.Trim().ToLowerInvariant();
            for (int i = 0; i < CanonicalCultureIds.Length; i++)
            {
                if (CanonicalCultureIds[i] == lower)
                {
                    return lower;
                }
            }
            return CultureStarmound;
        }

        public static string NormalizeTier(string tier)
        {
            if (tier == TierFounder || tier == TierMigrant || tier == TierNextGen)
            {
                return tier;
            }
            return TierMigrant;
        }

        public static string NormalizeCategory(string category)
        {
            for (int i = 0; i < TimelineCategories.Length; i++)
            {
                if (TimelineCategories[i] == category)
                {
                    return category;
                }
            }
            return CategoryPioneering;
        }

        private void EnsureCollections()
        {
            if (colonistRecords == null)
            {
                colonistRecords = new List<LegacyColonistChronicleRecord>();
            }
            if (timelineEntries == null)
            {
                timelineEntries = new List<LegacyTimelineEntryRecord>();
            }
        }

        private static bool IsArchivePawnId(string id)
        {
            return !String.IsNullOrWhiteSpace(id) && !id.StartsWith("MANUAL_", StringComparison.Ordinal);
        }

        private bool HasArchivePawn()
        {
            foreach (LegacyColonistChronicleRecord record in colonistRecords)
                if (record != null && IsArchivePawnId(record.PawnThingId)) return true;
            return false;
        }

        private void SanitizeRecords()
        {
            EnsureCollections();

            for (int i = colonistRecords.Count - 1; i >= 0; i--)
            {
                LegacyColonistChronicleRecord rec = colonistRecords[i];
                if (rec == null)
                {
                    colonistRecords.RemoveAt(i);
                    continue;
                }
                rec.GenerationTier = NormalizeTier(rec.GenerationTier);
                rec.CultureId = NormalizeCultureId(rec.CultureId);
                if (rec.DisplayName == null)
                {
                    rec.DisplayName = string.Empty;
                }
                if (rec.FullName == null)
                {
                    rec.FullName = rec.DisplayName;
                }
                if (rec.DeedNote == null)
                {
                    rec.DeedNote = string.Empty;
                }
                if (rec.MemorialEpitaph == null)
                {
                    rec.MemorialEpitaph = string.Empty;
                }
            }

            for (int j = timelineEntries.Count - 1; j >= 0; j--)
            {
                LegacyTimelineEntryRecord entry = timelineEntries[j];
                if (entry == null)
                {
                    timelineEntries.RemoveAt(j);
                    continue;
                }
                entry.Category = NormalizeCategory(entry.Category);
                if (entry.Title == null)
                {
                    entry.Title = string.Empty;
                }
                if (entry.Body == null)
                {
                    entry.Body = string.Empty;
                }
            }

            initialSyncCompleted = HasArchivePawn();
            RecalculateGenerationsCount();
        }

        private bool HasPlayerHomeMap()
        {
            if (Find.Maps == null)
            {
                return false;
            }
            List<Map> maps = Find.Maps;
            for (int i = 0; i < maps.Count; i++)
            {
                Map map = maps[i];
                if (map != null && map.IsPlayerHome)
                {
                    return true;
                }
            }
            return false;
        }

        private void RecalculateGenerationsCount()
        {
            EnsureCollections();
            bool hasMigrant = false;
            bool hasNextGen = false;

            for (int i = 0; i < colonistRecords.Count; i++)
            {
                LegacyColonistChronicleRecord rec = colonistRecords[i];
                if (rec == null)
                {
                    continue;
                }
                if (rec.GenerationTier == TierMigrant)
                {
                    hasMigrant = true;
                }
                else if (rec.GenerationTier == TierNextGen)
                {
                    hasNextGen = true;
                }
            }

            int computed = 1;
            if (hasMigrant)
            {
                computed = 2;
            }
            if (hasNextGen)
            {
                computed = 3;
            }

            int elapsedYears = GetElapsedDays() / 60;
            int timeBased = 1 + (elapsedYears / 3);
            if (timeBased > computed)
            {
                computed = timeBased;
            }

            if (computed > generationsCount)
            {
                generationsCount = computed;
            }
            if (generationsCount < 1)
            {
                generationsCount = 1;
            }
        }

        private LegacyTimelineEntryRecord AddTimelineInternal(int day, string category, string title, string body, bool isCustom)
        {
            SavedPlayerText.Verify(title);
            SavedPlayerText.Verify(body);
            EnsureCollections();

            LegacyTimelineEntryRecord entry = new LegacyTimelineEntryRecord();
            entry.EntryId = string.Format("TL_{0}_{1}", day, nextEntrySequence);
            nextEntrySequence++;
            entry.Day = day > 0 ? day : 1;
            entry.Category = NormalizeCategory(category);
            entry.Title = title != null ? title : string.Empty;
            entry.Body = body != null ? body : string.Empty;
            entry.IsCustom = isCustom;

            timelineEntries.Add(entry);
            TrimTimelineIfNeeded();
            return entry;
        }

        private void TrimTimelineIfNeeded()
        {
            while (timelineEntries.Count > MaxTimelineEntries)
            {
                int removeIndex = -1;
                for (int i = 0; i < timelineEntries.Count; i++)
                {
                    if (timelineEntries[i] != null && !timelineEntries[i].IsCustom)
                    {
                        removeIndex = i;
                        break;
                    }
                }
                if (removeIndex < 0)
                {
                    removeIndex = 0;
                }
                timelineEntries.RemoveAt(removeIndex);
            }
        }

        private static string InferInitialCultureId(string thingId)
        {
            if (string.IsNullOrEmpty(thingId))
            {
                return CultureStarmound;
            }
            int hash = 17;
            for (int i = 0; i < thingId.Length; i++)
            {
                hash = (hash * 31) + thingId[i];
            }
            if (hash < 0)
            {
                hash = -hash;
            }
            int index = hash % CanonicalCultureIds.Length;
            return CanonicalCultureIds[index];
        }

        private static string GetDefaultDeedNote(string tier, bool ja)
        {
            if (tier == TierFounder)
            {
                return ja ? "開拓初期の礎を築いた創設メンバー。" : "Founding pioneer who laid the first stones of the settlement.";
            }
            if (tier == TierNextGen)
            {
                return ja ? "この星で未来を担う次世代の入植者。" : "Member of the rising generation carrying the settlement forward.";
            }
            return ja ? "開拓地へ新たに加わり暮らしを支える住民。" : "Settler who joined the growing community on this world.";
        }
    }

    public sealed class RimWorld17GenerationalLegacyArchiveWindow : Window
    {
        private const int TabRoster = 0;
        private const int TabTimeline = 1;
        private const int TabMemorialPlate = 2;

        private const int FilterAll = 0;
        private const int FilterFounder = 1;
        private const int FilterMigrant = 2;
        private const int FilterNextGen = 3;
        private const int FilterMemorial = 4;

        private static readonly Color BgHeaderColor = new Color(0.11f, 0.13f, 0.16f, 0.96f);
        private static readonly Color BgPanelColor = new Color(0.13f, 0.14f, 0.17f, 0.92f);
        private static readonly Color BgCardColor = new Color(0.17f, 0.19f, 0.23f, 0.95f);
        private static readonly Color BgCardSelectedColor = new Color(0.24f, 0.30f, 0.38f, 0.98f);
        private static readonly Color BgMonumentColor = new Color(0.10f, 0.11f, 0.13f, 0.98f);
        private static readonly Color AccentGoldColor = new Color(0.86f, 0.74f, 0.44f, 1.0f);
        private static readonly Color AccentMutedColor = new Color(0.72f, 0.76f, 0.82f, 1.0f);
        private static readonly Color AccentDeceasedColor = new Color(0.78f, 0.56f, 0.56f, 1.0f);
        private static readonly Color AccentNextGenColor = new Color(0.56f, 0.84f, 0.70f, 1.0f);
        private static readonly Color BorderSubtleColor = new Color(0.34f, 0.38f, 0.44f, 0.85f);

        private int activeTab;
        private int rosterFilter;
        private string timelineCategoryFilter;

        private string selectedPawnThingId;
        private string editMottoBuffer;
        private bool mottoInitialized;

        private string editDeedBuffer;
        private string editEpitaphBuffer;
        private string editLoadedPawnId;

        private bool showManualAddForm;
        private string manualAddName;
        private string manualAddAgeText;
        private string manualAddTier;
        private string manualAddCulture;

        private string newMilestoneCategory;
        private string newMilestoneTitle;
        private string newMilestoneBody;

        private Vector2 rosterScrollPos;
        private Vector2 timelineScrollPos;
        private Vector2 monumentScrollPos;

        public RimWorld17GenerationalLegacyArchiveWindow()
        {
            doCloseX = true;
            forcePause = false;
            absorbInputAroundWindow = false;
            closeOnClickedOutside = false;
            draggable = true;
            resizeable = false;

            activeTab = TabRoster;
            rosterFilter = FilterAll;
            timelineCategoryFilter = string.Empty;

            selectedPawnThingId = string.Empty;
            editMottoBuffer = string.Empty;
            mottoInitialized = false;

            editDeedBuffer = string.Empty;
            editEpitaphBuffer = string.Empty;
            editLoadedPawnId = string.Empty;

            showManualAddForm = false;
            manualAddName = string.Empty;
            manualAddAgeText = "24";
            manualAddTier = RimWorld17GenerationalLegacyArchiveController.TierMigrant;
            manualAddCulture = RimWorld17GenerationalLegacyArchiveController.CultureStarmound;

            newMilestoneCategory = RimWorld17GenerationalLegacyArchiveController.CategoryPioneering;
            newMilestoneTitle = string.Empty;
            newMilestoneBody = string.Empty;

            rosterScrollPos = Vector2.zero;
            timelineScrollPos = Vector2.zero;
            monumentScrollPos = Vector2.zero;
        }

        public override Vector2 InitialSize
        {
            get { return WindowUi.Size(1060f, 680f); }
        }

        private Vector2 viewportScroll;

        public override void DoWindowContents(Rect inRect)
        {
            WindowUi.Draw(inRect, ref viewportScroll, 1024f, 624f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            try
            {
                bool ja = RimWorld17GenerationalLegacyArchiveController.IsJapanese();
                RimWorld17GenerationalLegacyArchiveController ctrl = RimWorld17GenerationalLegacyArchiveController.Current;

                if (ctrl == null)
                {
                    Text.Font = GameFont.Medium;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    GUI.color = AccentMutedColor;
                    WindowUi.Label(inRect, ja ? "ワールドの継承アーカイブがまだ初期化されていません。" : "World Legacy Archive controller is not initialized.");
                    return;
                }

                if (!mottoInitialized)
                {
                    editMottoBuffer = ctrl.SettlementMotto;
                    mottoInitialized = true;
                }

                Rect headerRect = new Rect(inRect.x, inRect.y, inRect.width, 112f);
                DrawHeader(headerRect, ctrl, ja);

                Rect tabBarRect = new Rect(inRect.x, headerRect.yMax + 8f, inRect.width, 32f);
                DrawTabBar(tabBarRect, ja);

                Rect contentRect = new Rect(inRect.x, tabBarRect.yMax + 8f, inRect.width, inRect.yMax - (tabBarRect.yMax + 8f));
                if (activeTab == TabRoster)
                {
                    DrawRosterTab(contentRect, ctrl, ja);
                }
                else if (activeTab == TabTimeline)
                {
                    DrawTimelineTab(contentRect, ctrl, ja);
                }
                else
                {
                    DrawMemorialPlateTab(contentRect, ctrl, ja);
                }
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                GUI.color = prevColor;
            }
        }

        private void DrawHeader(Rect rect, RimWorld17GenerationalLegacyArchiveController ctrl, bool ja)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            try
            {
                Widgets.DrawBoxSolid(rect, BgHeaderColor);
                GUI.color = BorderSubtleColor;
                Widgets.DrawBox(rect, 1);
                GUI.color = Color.white;

                Rect titleRect = new Rect(rect.x + 14f, rect.y + 8f, rect.width - 280f, 30f);
                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = AccentGoldColor;
                WindowUi.Label(titleRect, ja ? "開拓世代記 — 継承アーカイブ" : "Generational Legacy — Inheritance Archive");

                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                Rect syncBtnRect = new Rect(rect.xMax - 252f, rect.y + 8f, 238f, 30f);
                if (WindowUi.ButtonText(syncBtnRect, ja ? "現在マップの住民を台帳同期" : "Sync Colonists from Home Map"))
                {
                    ctrl.SyncFromPlayerMaps(true);
                }

                Rect kpiRow = new Rect(rect.x + 14f, rect.y + 42f, rect.width - 28f, 24f);
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = AccentMutedColor;
                string kpiText = ja
                    ? string.Format("経過日数：{0} 日（設立 Day {1}）   |   登録世代数：{2} 世代   |   創設者：{3} 名   |   登録総数：{4} 名   |   追悼・顕彰碑：{5} 基",
                        ctrl.GetElapsedDays(), ctrl.FoundedDay, ctrl.GenerationsCount, ctrl.GetFounderCount(), ctrl.ColonistRecords.Count, ctrl.MemorialsDedicatedCount)
                    : string.Format("Elapsed: {0} days (Founded Day {1})   |   Generations: {2}   |   Founders: {3}   |   Recorded: {4}   |   Memorials: {5}",
                        ctrl.GetElapsedDays(), ctrl.FoundedDay, ctrl.GenerationsCount, ctrl.GetFounderCount(), ctrl.ColonistRecords.Count, ctrl.MemorialsDedicatedCount);
                WindowUi.Label(kpiRow, kpiText);

                GUI.color = Color.white;
                float mottoY = rect.y + 72f;
                Rect mottoLabelRect = new Rect(rect.x + 14f, mottoY, 126f, 28f);
                Text.Anchor = TextAnchor.MiddleLeft;
                WindowUi.Label(mottoLabelRect, ja ? "入植地の継承標語：" : "Settlement Motto:");

                Rect mottoFieldRect = new Rect(mottoLabelRect.xMax + 6f, mottoY, rect.width - 284f, 28f);
                editMottoBuffer = SavedPlayerText.Draft(editMottoBuffer,
                    Widgets.TextField(mottoFieldRect, editMottoBuffer != null ? editMottoBuffer : string.Empty), 140);

                Rect mottoSaveRect = new Rect(mottoFieldRect.xMax + 8f, mottoY, 116f, 28f);
                if (WindowUi.ButtonText(mottoSaveRect, ja ? "標語を保存" : "Save Motto"))
                {
                    if (!ctrl.TrySetSettlementMotto(editMottoBuffer))
                    {
                        Messages.Message(ja ? "有効な標語を入力してください。" : "Enter a valid motto.", MessageTypeDefOf.RejectInput, false);
                        return;
                    }
                    editMottoBuffer = ctrl.SettlementMotto;
                    Messages.Message(ja ? "入植地の継承標語を保存しました。" : "Settlement motto saved.", MessageTypeDefOf.PositiveEvent, false);
                }
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                GUI.color = prevColor;
            }
        }

        private void DrawTabBar(Rect rect, bool ja)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            try
            {
                Text.Font = GameFont.Small;
                float gap = 8f;
                float btnWidth = (rect.width - (gap * 2f)) / 3f;

                DrawTabButton(new Rect(rect.x, rect.y, btnWidth, rect.height), TabRoster, ja ? "1. 世代名簿＆創設者プロフィール" : "1. Generational Roster & Profiles");
                DrawTabButton(new Rect(rect.x + btnWidth + gap, rect.y, btnWidth, rect.height), TabTimeline, ja ? "2. 開拓世代年表（タイムライン）" : "2. Settlement Timeline");
                DrawTabButton(new Rect(rect.x + ((btnWidth + gap) * 2f), rect.y, btnWidth, rect.height), TabMemorialPlate, ja ? "3. 追悼碑＆継承の誓いプレート" : "3. Memorial Monument & Vow Plate");
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                GUI.color = prevColor;
            }
        }

        private void DrawTabButton(Rect rect, int tabIndex, string label)
        {
            bool selected = activeTab == tabIndex;
            Color prevColor = GUI.color;
            try
            {
                if (selected)
                {
                    GUI.color = AccentGoldColor;
                }
                if (WindowUi.ButtonText(rect, label))
                {
                    activeTab = tabIndex;
                }
            }
            finally
            {
                GUI.color = prevColor;
            }
        }

        private void DrawRosterTab(Rect rect, RimWorld17GenerationalLegacyArchiveController ctrl, bool ja)
        {
            float leftWidth = 420f;
            float gap = 12f;
            Rect leftRect = new Rect(rect.x, rect.y, leftWidth, rect.height);
            Rect rightRect = new Rect(leftRect.xMax + gap, rect.y, rect.width - leftWidth - gap, rect.height);

            DrawRosterLeftPane(leftRect, ctrl, ja);
            DrawRosterRightPane(rightRect, ctrl, ja);
        }

        private void DrawRosterLeftPane(Rect rect, RimWorld17GenerationalLegacyArchiveController ctrl, bool ja)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            try
            {
                Widgets.DrawBoxSolid(rect, BgPanelColor);
                GUI.color = BorderSubtleColor;
                Widgets.DrawBox(rect, 1);
                GUI.color = Color.white;

                Rect inner = rect.ContractedBy(10f);
                Text.Font = GameFont.Tiny;

                float filterBtnW = (inner.width - 16f) / 5f;
                DrawFilterButton(new Rect(inner.x, inner.y, filterBtnW, 24f), FilterAll, ja ? "全て" : "All");
                DrawFilterButton(new Rect(inner.x + ((filterBtnW + 4f) * 1f), inner.y, filterBtnW, 24f), FilterFounder, ja ? "創設者" : "Gen 1");
                DrawFilterButton(new Rect(inner.x + ((filterBtnW + 4f) * 2f), inner.y, filterBtnW, 24f), FilterMigrant, ja ? "移住者" : "Gen 2");
                DrawFilterButton(new Rect(inner.x + ((filterBtnW + 4f) * 3f), inner.y, filterBtnW, 24f), FilterNextGen, ja ? "新世代" : "Next");
                DrawFilterButton(new Rect(inner.x + ((filterBtnW + 4f) * 4f), inner.y, filterBtnW, 24f), FilterMemorial, ja ? "追悼" : "Fallen");

                float manualAreaHeight = showManualAddForm ? 132f : 30f;
                Rect listOutRect = new Rect(inner.x, inner.y + 32f, inner.width, inner.height - 32f - manualAreaHeight - 8f);

                List<LegacyColonistChronicleRecord> filtered = GetFilteredColonists(ctrl.ColonistRecords);

                float rowHeight = 56f;
                float viewHeight = Mathf.Max(listOutRect.height - 2f, filtered.Count * (rowHeight + 4f));
                Rect viewRect = new Rect(0f, 0f, listOutRect.width - 16f, viewHeight);

                WindowUi.BeginScrollView(listOutRect, ref rosterScrollPos, viewRect);
                try
                {
                    if (filtered.Count == 0)
                    {
                        Text.Font = GameFont.Small;
                        Text.Anchor = TextAnchor.MiddleCenter;
                        GUI.color = AccentMutedColor;
                        WindowUi.Label(new Rect(0f, 12f, viewRect.width, 40f), ja ? "該当する入植者記録がありません。" : "No matching colonist records.");
                    }
                    else
                    {
                        float curY = 0f;
                        for (int i = 0; i < filtered.Count; i++)
                        {
                            LegacyColonistChronicleRecord rec = filtered[i];
                            Rect rowRect = new Rect(0f, curY, viewRect.width, rowHeight);
                            bool isSelected = rec.PawnThingId == selectedPawnThingId;

                            Widgets.DrawBoxSolid(rowRect, isSelected ? BgCardSelectedColor : BgCardColor);
                            if (isSelected)
                            {
                                GUI.color = AccentGoldColor;
                                Widgets.DrawBox(rowRect, 1);
                            }
                            GUI.color = Color.white;

                            if (Widgets.ButtonInvisible(rowRect))
                            {
                                selectedPawnThingId = rec.PawnThingId;
                            }
                            Widgets.DrawHighlightIfMouseover(rowRect);

                            Text.Font = GameFont.Small;
                            Text.Anchor = TextAnchor.UpperLeft;
                            if (rec.IsDeceased)
                            {
                                GUI.color = AccentDeceasedColor;
                            }
                            else if (rec.GenerationTier == RimWorld17GenerationalLegacyArchiveController.TierNextGen)
                            {
                                GUI.color = AccentNextGenColor;
                            }
                            else if (rec.GenerationTier == RimWorld17GenerationalLegacyArchiveController.TierFounder)
                            {
                                GUI.color = AccentGoldColor;
                            }
                            else
                            {
                                GUI.color = Color.white;
                            }

                            string statusTag = GetStatusBadge(rec, ja);
                            WindowUi.Label(new Rect(rowRect.x + 8f, rowRect.y + 5f, rowRect.width - 16f, 24f), string.Format("{0}  [{1}]", rec.DisplayName, statusTag));

                            Text.Font = GameFont.Tiny;
                            GUI.color = AccentMutedColor;
                            string subLine = ja
                                ? string.Format("{0}  ／  {1}系譜  ／  {2}歳", RimWorld17GenerationalLegacyArchiveController.GetTierLabel(rec.GenerationTier, true), RimWorld17GenerationalLegacyArchiveController.GetCultureLabel(rec.CultureId, true), rec.BiologicalAge)
                                : string.Format("{0}  /  {1}  /  Age {2}", RimWorld17GenerationalLegacyArchiveController.GetTierLabel(rec.GenerationTier, false), RimWorld17GenerationalLegacyArchiveController.GetCultureLabel(rec.CultureId, false), rec.BiologicalAge);
                            WindowUi.Label(new Rect(rowRect.x + 8f, rowRect.y + 30f, rowRect.width - 16f, 20f), subLine);

                            GUI.color = Color.white;
                            curY += rowHeight + 4f;
                        }
                    }
                }
                finally
                {
                    Widgets.EndScrollView();
                }

                Rect manualRect = new Rect(inner.x, listOutRect.yMax + 8f, inner.width, manualAreaHeight);
                DrawManualAddSection(manualRect, ctrl, ja);
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                GUI.color = prevColor;
            }
        }

        private void DrawFilterButton(Rect rect, int filterValue, string label)
        {
            Color prevColor = GUI.color;
            try
            {
                if (rosterFilter == filterValue)
                {
                    GUI.color = AccentGoldColor;
                }
                if (WindowUi.ButtonText(rect, label))
                {
                    rosterFilter = filterValue;
                }
            }
            finally
            {
                GUI.color = prevColor;
            }
        }

        private void DrawManualAddSection(Rect rect, RimWorld17GenerationalLegacyArchiveController ctrl, bool ja)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            try
            {
                Text.Font = GameFont.Small;
                if (!showManualAddForm)
                {
                    if (WindowUi.ButtonText(rect, ja ? "+ 記念入植者を手動で台帳登録" : "+ Manually Register Commemorative Colonist"))
                    {
                        showManualAddForm = true;
                    }
                    return;
                }

                Widgets.DrawBoxSolid(rect, BgCardColor);
                GUI.color = BorderSubtleColor;
                Widgets.DrawBox(rect, 1);
                GUI.color = Color.white;

                Rect inner = rect.ContractedBy(6f);
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleLeft;

                WindowUi.Label(new Rect(inner.x, inner.y, 48f, 24f), ja ? "氏名：" : "Name:");
                manualAddName = SavedPlayerText.Draft(manualAddName,
                    Widgets.TextField(new Rect(inner.x + 50f, inner.y, inner.width - 134f, 24f), manualAddName != null ? manualAddName : string.Empty), Int32.MaxValue);

                WindowUi.Label(new Rect(inner.xMax - 80f, inner.y, 34f, 24f), ja ? "年齢:" : "Age:");
                manualAddAgeText = Widgets.TextField(new Rect(inner.xMax - 44f, inner.y, 44f, 24f), manualAddAgeText != null ? manualAddAgeText : "24");

                float row2Y = inner.y + 30f;
                float tierW = (inner.width - 8f) / 3f;
                DrawManualTierBtn(new Rect(inner.x, row2Y, tierW, 24f), RimWorld17GenerationalLegacyArchiveController.TierFounder, ja ? "第 1 世代" : "Gen 1");
                DrawManualTierBtn(new Rect(inner.x + tierW + 4f, row2Y, tierW, 24f), RimWorld17GenerationalLegacyArchiveController.TierMigrant, ja ? "第 2 世代" : "Gen 2");
                DrawManualTierBtn(new Rect(inner.x + ((tierW + 4f) * 2f), row2Y, tierW, 24f), RimWorld17GenerationalLegacyArchiveController.TierNextGen, ja ? "新世代" : "Next Gen");

                float row3Y = row2Y + 30f;
                float cultW = (inner.width - 20f) / 6f;
                for (int c = 0; c < RimWorld17GenerationalLegacyArchiveController.CanonicalCultureIds.Length; c++)
                {
                    string cid = RimWorld17GenerationalLegacyArchiveController.CanonicalCultureIds[c];
                    Rect cRect = new Rect(inner.x + ((cultW + 4f) * c), row3Y, cultW, 22f);
                    GUI.color = manualAddCulture == cid ? AccentGoldColor : Color.white;
                    if (WindowUi.ButtonText(cRect, RimWorld17GenerationalLegacyArchiveController.GetCultureLabel(cid, ja)))
                    {
                        manualAddCulture = cid;
                    }
                }
                GUI.color = Color.white;

                float row4Y = row3Y + 28f;
                Rect addBtn = new Rect(inner.x, row4Y, inner.width - 84f, 24f);
                Rect cancelBtn = new Rect(addBtn.xMax + 6f, row4Y, 78f, 24f);

                if (WindowUi.ButtonText(addBtn, ja ? "台帳へ追加" : "Add Record"))
                {
                    int parsedAge;
                    if (!int.TryParse(manualAddAgeText, out parsedAge))
                    {
                        parsedAge = 24;
                    }
                    LegacyColonistChronicleRecord created = ctrl.RegisterManualColonist(manualAddName, manualAddTier, manualAddCulture, parsedAge, string.Empty);
                    if (created != null)
                    {
                        selectedPawnThingId = created.PawnThingId;
                        manualAddName = string.Empty;
                        showManualAddForm = false;
                        Messages.Message(ja ? "記念入植者を台帳へ登録しました。" : "Commemorative colonist registered.", MessageTypeDefOf.PositiveEvent, false);
                    }
                    else
                    {
                        Messages.Message(ja ? "氏名を入力するか、上限（80名）を確認してください。" : "Enter a name or check the 80-colonist limit.", MessageTypeDefOf.RejectInput, false);
                    }
                }

                if (WindowUi.ButtonText(cancelBtn, ja ? "閉じる" : "Close"))
                {
                    showManualAddForm = false;
                }
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                GUI.color = prevColor;
            }
        }

        private void DrawManualTierBtn(Rect rect, string tierId, string label)
        {
            Color prevColor = GUI.color;
            try
            {
                if (manualAddTier == tierId)
                {
                    GUI.color = AccentGoldColor;
                }
                if (WindowUi.ButtonText(rect, label))
                {
                    manualAddTier = tierId;
                }
            }
            finally
            {
                GUI.color = prevColor;
            }
        }

        private LegacyColonistChronicleRecord VisibleSelection(RimWorld17GenerationalLegacyArchiveController ctrl)
        {
            LegacyColonistChronicleRecord selected = ctrl.FindColonistRecord(selectedPawnThingId);
            if (selected != null && GetFilteredColonists(ctrl.ColonistRecords).Contains(selected))
            {
                foreach (LegacyColonistChronicleRecord other in ctrl.ColonistRecords)
                    if (other != null && other != selected && other.PawnThingId == selectedPawnThingId) return null;
                return selected;
            }
            return null;
        }

        private void DrawRosterRightPane(Rect rect, RimWorld17GenerationalLegacyArchiveController ctrl, bool ja)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            try
            {
                Widgets.DrawBoxSolid(rect, BgPanelColor);
                GUI.color = BorderSubtleColor;
                Widgets.DrawBox(rect, 1);
                GUI.color = Color.white;

                LegacyColonistChronicleRecord selected = VisibleSelection(ctrl);
                if (selected == null)
                {
                    selectedPawnThingId = string.Empty;
                    editLoadedPawnId = string.Empty;
                    editDeedBuffer = string.Empty;
                    editEpitaphBuffer = string.Empty;
                    Text.Font = GameFont.Medium;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    GUI.color = AccentMutedColor;
                    WindowUi.Label(rect, ja ? "左の台帳から入植者を選択するか、\n右上のボタンで本拠地マップを同期してください。" : "Select a colonist from the left roster or sync your home map.");
                    return;
                }

                if (editLoadedPawnId != selected.PawnThingId)
                {
                    editDeedBuffer = selected.DeedNote != null ? selected.DeedNote : string.Empty;
                    editEpitaphBuffer = selected.MemorialEpitaph != null ? selected.MemorialEpitaph : string.Empty;
                    editLoadedPawnId = selected.PawnThingId;
                }

                Rect inner = rect.ContractedBy(14f);
                float curY = inner.y;

                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = selected.IsDeceased ? AccentDeceasedColor : AccentGoldColor;
                WindowUi.Label(new Rect(inner.x, curY, inner.width, 30f), selected.FullName);
                curY += 32f;

                Text.Font = GameFont.Small;
                GUI.color = AccentMutedColor;
                string metaLine = ja
                    ? string.Format("状態：{0}   |   生物学的年齢：{1}歳   |   登録日：Day {2}   |   最終確認：Day {3}",
                        GetStatusBadge(selected, true), selected.BiologicalAge, selected.RecordedDay, selected.LastSeenDay)
                    : string.Format("Status: {0}   |   Age: {1}   |   Recorded: Day {2}   |   Last Seen: Day {3}",
                        GetStatusBadge(selected, false), selected.BiologicalAge, selected.RecordedDay, selected.LastSeenDay);
                WindowUi.Label(new Rect(inner.x, curY, inner.width, 24f), metaLine);
                curY += 28f;

                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                WindowUi.Label(new Rect(inner.x, curY, inner.width, 22f), ja ? "世代区分：" : "Generation Tier:");
                curY += 24f;

                float tierBtnW = (inner.width - 12f) / 3f;
                DrawProfileTierButton(new Rect(inner.x, curY, tierBtnW, 26f), ctrl, selected, RimWorld17GenerationalLegacyArchiveController.TierFounder, ja);
                DrawProfileTierButton(new Rect(inner.x + tierBtnW + 6f, curY, tierBtnW, 26f), ctrl, selected, RimWorld17GenerationalLegacyArchiveController.TierMigrant, ja);
                DrawProfileTierButton(new Rect(inner.x + ((tierBtnW + 6f) * 2f), curY, tierBtnW, 26f), ctrl, selected, RimWorld17GenerationalLegacyArchiveController.TierNextGen, ja);
                if (VisibleSelection(ctrl) != selected) return;
                curY += 34f;

                WindowUi.Label(new Rect(inner.x, curY, inner.width, 22f), ja ? "出身文化（正準 6 文化）：" : "Origin Culture (Canonical 6):");
                curY += 24f;

                float cultBtnW = (inner.width - 25f) / 6f;
                for (int c = 0; c < RimWorld17GenerationalLegacyArchiveController.CanonicalCultureIds.Length; c++)
                {
                    string cid = RimWorld17GenerationalLegacyArchiveController.CanonicalCultureIds[c];
                    Rect cRect = new Rect(inner.x + ((cultBtnW + 5f) * c), curY, cultBtnW, 26f);
                    GUI.color = selected.CultureId == cid ? AccentGoldColor : Color.white;
                    if (WindowUi.ButtonText(cRect, RimWorld17GenerationalLegacyArchiveController.GetCultureLabel(cid, ja)))
                    {
                        ctrl.UpdateColonistDetails(selected.PawnThingId, selected.GenerationTier, cid, editDeedBuffer, editEpitaphBuffer);
                    }
                }
                GUI.color = Color.white;
                curY += 36f;

                WindowUi.Label(new Rect(inner.x, curY, inner.width, 22f), ja ? "功績メモ・名言（開拓の記憶を記す）：" : "Deeds & Legacy Notes:");
                curY += 24f;

                Rect deedRect = new Rect(inner.x, curY, inner.width, 82f);
                editDeedBuffer = SavedPlayerText.Draft(editDeedBuffer,
                    Widgets.TextArea(deedRect, editDeedBuffer != null ? editDeedBuffer : string.Empty), 360);
                curY += 88f;

                Rect saveDeedRect = new Rect(inner.xMax - 210f, curY, 210f, 28f);
                if (WindowUi.ButtonText(saveDeedRect, ja ? "プロフィール・功績を保存" : "Save Profile & Notes"))
                {
                    if (!ctrl.UpdateColonistDetails(selected.PawnThingId, selected.GenerationTier, selected.CultureId, editDeedBuffer, editEpitaphBuffer))
                    {
                        Messages.Message(ja ? "記述を確認してください。" : "Check the notes.", MessageTypeDefOf.RejectInput, false);
                        return;
                    }
                    Messages.Message(ja ? "入植者の継承記録を保存しました。" : "Colonist legacy profile saved.", MessageTypeDefOf.PositiveEvent, false);
                }
                curY += 38f;

                GUI.color = BorderSubtleColor;
                Widgets.DrawLineHorizontal(inner.x, curY, inner.width);
                GUI.color = Color.white;
                curY += 10f;

                string memorialHeader = ja
                    ? (selected.MemorialDedicated
                        ? string.Format("追悼・継承碑への献辞（Day {0} に刻銘済）：", selected.MemorialDay)
                        : "追悼・継承式典の献辞（エピタフ）：")
                    : (selected.MemorialDedicated
                        ? string.Format("Memorial / Tribute Inscription (Dedicated Day {0}):", selected.MemorialDay)
                        : "Memorial / Legacy Ceremony Inscription:");
                WindowUi.Label(new Rect(inner.x, curY, inner.width, 22f), memorialHeader);
                curY += 24f;

                float epitaphHeight = Mathf.Max(52f, inner.yMax - curY - 40f);
                Rect epitaphRect = new Rect(inner.x, curY, inner.width, epitaphHeight);
                editEpitaphBuffer = SavedPlayerText.Draft(editEpitaphBuffer,
                    Widgets.TextArea(epitaphRect, editEpitaphBuffer != null ? editEpitaphBuffer : string.Empty), 360);
                curY += epitaphHeight + 8f;

                Rect dedicateRect = new Rect(inner.x, curY, inner.width, 30f);
                GUI.color = AccentGoldColor;
                string dedicateBtnLabel = ja
                    ? (selected.IsDeceased ? "追悼式典を挙行して記念碑へ刻む（記念レター発行）" : "継承顕彰式典を挙行して碑へ刻む（記念レター発行）")
                    : (selected.IsDeceased ? "Hold Memorial Ceremony & Inscribe (Sends Letter)" : "Hold Legacy Tribute Ceremony & Inscribe (Sends Letter)");
                bool editing = selected.MemorialDedicated;
                if (editing) dedicateBtnLabel = ja ? "碑文を更新" : "Update inscription";
                if (WindowUi.ButtonText(dedicateRect, dedicateBtnLabel))
                {
                    if (ctrl.UpdateColonistDetails(selected.PawnThingId, selected.GenerationTier, selected.CultureId, editDeedBuffer, editEpitaphBuffer) &&
                        ctrl.DedicateMemorialFor(selected.PawnThingId, editEpitaphBuffer))
                    {
                        editEpitaphBuffer = selected.MemorialEpitaph;
                        if (!editing)
                            Messages.Message(ja ? "記念碑に献辞を刻みました。" : "Inscription dedicated.", MessageTypeDefOf.PositiveEvent, false);
                    }
                }
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                GUI.color = prevColor;
            }
        }

        private void DrawProfileTierButton(Rect rect, RimWorld17GenerationalLegacyArchiveController ctrl, LegacyColonistChronicleRecord selected, string tierId, bool ja)
        {
            Color prevColor = GUI.color;
            try
            {
                if (selected.GenerationTier == tierId)
                {
                    GUI.color = AccentGoldColor;
                }
                if (WindowUi.ButtonText(rect, RimWorld17GenerationalLegacyArchiveController.GetTierLabel(tierId, ja)))
                {
                    ctrl.UpdateColonistDetails(selected.PawnThingId, tierId, selected.CultureId, editDeedBuffer, editEpitaphBuffer);
                }
            }
            finally
            {
                GUI.color = prevColor;
            }
        }

        private void DrawTimelineTab(Rect rect, RimWorld17GenerationalLegacyArchiveController ctrl, bool ja)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            try
            {
                float formHeight = 166f;
                float gap = 10f;
                Rect listContainer = new Rect(rect.x, rect.y, rect.width, rect.height - formHeight - gap);
                Rect formContainer = new Rect(rect.x, listContainer.yMax + gap, rect.width, formHeight);

                Widgets.DrawBoxSolid(listContainer, BgPanelColor);
                GUI.color = BorderSubtleColor;
                Widgets.DrawBox(listContainer, 1);
                GUI.color = Color.white;

                Rect listInner = listContainer.ContractedBy(10f);
                Text.Font = GameFont.Tiny;
                float catBtnW = 102f;
                DrawTimelineFilterBtn(new Rect(listInner.x, listInner.y, 74f, 24f), string.Empty, ja ? "すべて" : "All");
                for (int c = 0; c < RimWorld17GenerationalLegacyArchiveController.TimelineCategories.Length; c++)
                {
                    string cat = RimWorld17GenerationalLegacyArchiveController.TimelineCategories[c];
                    Rect bRect = new Rect(listInner.x + 80f + ((catBtnW + 5f) * c), listInner.y, catBtnW, 24f);
                    DrawTimelineFilterBtn(bRect, cat, RimWorld17GenerationalLegacyArchiveController.GetCategoryLabel(cat, ja));
                }

                Rect scrollOutRect = new Rect(listInner.x, listInner.y + 32f, listInner.width, listInner.height - 32f);
                List<LegacyTimelineEntryRecord> entries = GetFilteredTimeline(ctrl.TimelineEntries);

                Text.Font = GameFont.Small;
                float contentWidth = scrollOutRect.width - 18f;
                float totalHeight = 4f;
                List<float> cardHeights = new List<float>();
                for (int i = 0; i < entries.Count; i++)
                {
                    LegacyTimelineEntryRecord e = entries[i];
                    float bodyH = string.IsNullOrEmpty(e.Body) ? 0f : Text.CalcHeight(e.Body, contentWidth - 28f);
                    float cardH = 34f + bodyH + 14f;
                    cardHeights.Add(cardH);
                    totalHeight += cardH + 6f;
                }

                Rect viewRect = new Rect(0f, 0f, contentWidth, Mathf.Max(scrollOutRect.height - 2f, totalHeight));
                WindowUi.BeginScrollView(scrollOutRect, ref timelineScrollPos, viewRect);
                try
                {
                    if (entries.Count == 0)
                    {
                        Text.Font = GameFont.Small;
                        Text.Anchor = TextAnchor.MiddleCenter;
                        GUI.color = AccentMutedColor;
                        WindowUi.Label(new Rect(0f, 20f, viewRect.width, 40f), ja ? "年表の記録はまだありません。下のフォームから最初の節目を刻めます。" : "No timeline milestones yet. Record your first milestone below.");
                    }
                    else
                    {
                        float curY = 2f;
                        for (int i = 0; i < entries.Count; i++)
                        {
                            LegacyTimelineEntryRecord e = entries[i];
                            float cardH = cardHeights[i];
                            Rect cardRect = new Rect(0f, curY, viewRect.width, cardH);

                            Widgets.DrawBoxSolid(cardRect, BgCardColor);
                            Color stripeColor = GetCategoryColor(e.Category);
                            Widgets.DrawBoxSolid(new Rect(cardRect.x, cardRect.y, 5f, cardRect.height), stripeColor);

                            Text.Font = GameFont.Small;
                            Text.Anchor = TextAnchor.UpperLeft;
                            GUI.color = stripeColor;
                            string headerText = string.Format("Day {0}  [{1}]  {2}",
                                e.Day,
                                RimWorld17GenerationalLegacyArchiveController.GetCategoryLabel(e.Category, ja),
                                e.Title);
                            WindowUi.Label(new Rect(cardRect.x + 14f, cardRect.y + 7f, cardRect.width - 24f, 24f), headerText);

                            if (!string.IsNullOrEmpty(e.Body))
                            {
                                GUI.color = Color.white;
                                float bodyH = cardH - 42f;
                                WindowUi.Label(new Rect(cardRect.x + 14f, cardRect.y + 32f, cardRect.width - 24f, bodyH), e.Body);
                            }

                            GUI.color = Color.white;
                            curY += cardH + 6f;
                        }
                    }
                }
                finally
                {
                    Widgets.EndScrollView();
                }

                DrawNewMilestoneForm(formContainer, ctrl, ja);
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                GUI.color = prevColor;
            }
        }

        private void DrawTimelineFilterBtn(Rect rect, string catId, string label)
        {
            Color prevColor = GUI.color;
            try
            {
                if (timelineCategoryFilter == catId)
                {
                    GUI.color = AccentGoldColor;
                }
                if (WindowUi.ButtonText(rect, label))
                {
                    timelineCategoryFilter = catId;
                }
            }
            finally
            {
                GUI.color = prevColor;
            }
        }

        private void DrawNewMilestoneForm(Rect rect, RimWorld17GenerationalLegacyArchiveController ctrl, bool ja)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            try
            {
                Widgets.DrawBoxSolid(rect, BgHeaderColor);
                GUI.color = BorderSubtleColor;
                Widgets.DrawBox(rect, 1);
                GUI.color = Color.white;

                Rect inner = rect.ContractedBy(10f);
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = AccentGoldColor;
                WindowUi.Label(new Rect(inner.x, inner.y, 260f, 24f), ja ? "新しい節目を年表へ刻む" : "Record a New Milestone");

                GUI.color = Color.white;
                Text.Font = GameFont.Tiny;
                float catStartX = inner.x + 266f;
                float catW = (inner.width - 266f - 20f) / 5f;
                for (int c = 0; c < RimWorld17GenerationalLegacyArchiveController.TimelineCategories.Length; c++)
                {
                    string cat = RimWorld17GenerationalLegacyArchiveController.TimelineCategories[c];
                    Rect cRect = new Rect(catStartX + ((catW + 5f) * c), inner.y, catW, 24f);
                    GUI.color = newMilestoneCategory == cat ? AccentGoldColor : Color.white;
                    if (WindowUi.ButtonText(cRect, RimWorld17GenerationalLegacyArchiveController.GetCategoryLabel(cat, ja)))
                    {
                        newMilestoneCategory = cat;
                    }
                }
                GUI.color = Color.white;

                Text.Font = GameFont.Small;
                float row2Y = inner.y + 30f;
                WindowUi.Label(new Rect(inner.x, row2Y, 72f, 26f), ja ? "題名：" : "Title:");
                newMilestoneTitle = SavedPlayerText.Draft(newMilestoneTitle,
                    Widgets.TextField(new Rect(inner.x + 76f, row2Y, inner.width - 246f, 26f), newMilestoneTitle != null ? newMilestoneTitle : string.Empty), 90);

                Rect submitBtn = new Rect(inner.xMax - 160f, row2Y, 160f, 26f);
                GUI.color = AccentGoldColor;
                if (WindowUi.ButtonText(submitBtn, ja ? "年表へ記帳する" : "Add to Timeline"))
                {
                    if (ctrl.AddCustomMilestone(newMilestoneCategory, newMilestoneTitle, newMilestoneBody))
                    {
                        newMilestoneTitle = string.Empty;
                        newMilestoneBody = string.Empty;
                        Messages.Message(ja ? "開拓世代年表へ新たな節目を記帳しました。" : "Milestone recorded in the generational timeline.", MessageTypeDefOf.PositiveEvent, false);
                    }
                    else
                    {
                        Messages.Message(ja ? "題名と本文を確認してください。" : "Check the title and details.", MessageTypeDefOf.RejectInput, false);
                    }
                }
                GUI.color = Color.white;

                float row3Y = row2Y + 32f;
                WindowUi.Label(new Rect(inner.x, row3Y, 72f, 24f), ja ? "本文：" : "Details:");
                newMilestoneBody = SavedPlayerText.Draft(newMilestoneBody,
                    Widgets.TextArea(new Rect(inner.x + 76f, row3Y, inner.width - 76f, inner.yMax - row3Y), newMilestoneBody != null ? newMilestoneBody : string.Empty), 420);
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                GUI.color = prevColor;
            }
        }

        private void DrawMemorialPlateTab(Rect rect, RimWorld17GenerationalLegacyArchiveController ctrl, bool ja)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            try
            {
                Widgets.DrawBoxSolid(rect, BgMonumentColor);
                GUI.color = AccentGoldColor;
                Widgets.DrawBox(rect, 2);
                Rect innerFrame = rect.ContractedBy(8f);
                GUI.color = BorderSubtleColor;
                Widgets.DrawBox(innerFrame, 1);
                GUI.color = Color.white;

                Rect scrollOut = innerFrame.ContractedBy(14f);
                List<LegacyColonistChronicleRecord> founders = new List<LegacyColonistChronicleRecord>();
                List<LegacyColonistChronicleRecord> memorials = new List<LegacyColonistChronicleRecord>();
                Dictionary<string, int> cultureCounts = new Dictionary<string, int>();

                for (int c = 0; c < RimWorld17GenerationalLegacyArchiveController.CanonicalCultureIds.Length; c++)
                {
                    cultureCounts.Add(RimWorld17GenerationalLegacyArchiveController.CanonicalCultureIds[c], 0);
                }

                List<LegacyColonistChronicleRecord> allRecords = ctrl.ColonistRecords;
                for (int i = 0; i < allRecords.Count; i++)
                {
                    LegacyColonistChronicleRecord rec = allRecords[i];
                    if (rec == null)
                    {
                        continue;
                    }
                    if (rec.GenerationTier == RimWorld17GenerationalLegacyArchiveController.TierFounder)
                    {
                        founders.Add(rec);
                    }
                    if (rec.MemorialDedicated || rec.IsDeceased)
                    {
                        memorials.Add(rec);
                    }
                    string normCulture = RimWorld17GenerationalLegacyArchiveController.NormalizeCultureId(rec.CultureId);
                    if (cultureCounts.ContainsKey(normCulture))
                    {
                        cultureCounts[normCulture] = cultureCounts[normCulture] + 1;
                    }
                }

                float contentW = scrollOut.width - 18f;
                float estimatedH = 260f + (Mathf.Max(1, founders.Count) * 44f) + (Mathf.Max(1, memorials.Count) * 68f);
                Rect viewRect = new Rect(0f, 0f, contentW, Mathf.Max(scrollOut.height - 2f, estimatedH));

                WindowUi.BeginScrollView(scrollOut, ref monumentScrollPos, viewRect);
                try
                {
                    float curY = 8f;

                    Text.Font = GameFont.Medium;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    GUI.color = AccentGoldColor;
                    WindowUi.Label(new Rect(0f, curY, contentW, 32f), ja ? "— 継承の誓い・開拓世代記念碑 —" : "— Vow of Inheritance & Generational Monument —");
                    curY += 38f;

                    Rect mottoBox = new Rect(40f, curY, contentW - 80f, 54f);
                    Widgets.DrawBoxSolid(mottoBox, BgHeaderColor);
                    GUI.color = AccentGoldColor;
                    Widgets.DrawBox(mottoBox, 1);
                    Text.Font = GameFont.Medium;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    GUI.color = Color.white;
                    WindowUi.Label(mottoBox.ContractedBy(8f), string.Format("「{0}」", ctrl.SettlementMotto));
                    curY += 66f;

                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    GUI.color = AccentMutedColor;
                    string summaryLine = ja
                        ? string.Format("設立 Day {0}  ／  開拓 {1} 日目  ／  継がれた世代：{2} 世代  ／  刻まれた献辞：{3} 基  ／  永眠：{4} 名",
                            ctrl.FoundedDay, ctrl.GetElapsedDays(), ctrl.GenerationsCount, ctrl.MemorialsDedicatedCount, ctrl.GetDeceasedCount())
                        : string.Format("Founded Day {0}  /  Day {1} of Settlement  /  {2} Generations  /  {3} Dedicated Memorials  /  {4} Fallen",
                            ctrl.FoundedDay, ctrl.GetElapsedDays(), ctrl.GenerationsCount, ctrl.MemorialsDedicatedCount, ctrl.GetDeceasedCount());
                    WindowUi.Label(new Rect(0f, curY, contentW, 24f), summaryLine);
                    curY += 26f;

                    StringBuilder cultureSb = new StringBuilder();
                    cultureSb.Append(ja ? "六文化の系譜：" : "Six-Culture Lineage: ");
                    for (int c = 0; c < RimWorld17GenerationalLegacyArchiveController.CanonicalCultureIds.Length; c++)
                    {
                        string cid = RimWorld17GenerationalLegacyArchiveController.CanonicalCultureIds[c];
                        if (c > 0)
                        {
                            cultureSb.Append("  ・  ");
                        }
                        cultureSb.Append(string.Format("{0} {1}", RimWorld17GenerationalLegacyArchiveController.GetCultureLabel(cid, ja), cultureCounts[cid]));
                    }
                    WindowUi.Label(new Rect(0f, curY, contentW, 24f), cultureSb.ToString());
                    curY += 34f;

                    GUI.color = BorderSubtleColor;
                    Widgets.DrawLineHorizontal(20f, curY, contentW - 40f);
                    curY += 14f;

                    Text.Font = GameFont.Medium;
                    Text.Anchor = TextAnchor.MiddleLeft;
                    GUI.color = AccentGoldColor;
                    WindowUi.Label(new Rect(20f, curY, contentW - 40f, 28f), ja ? "第 1 世代・創設者プレート" : "Gen 1 Founders Plaque");
                    curY += 32f;

                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.UpperLeft;
                    if (founders.Count == 0)
                    {
                        GUI.color = AccentMutedColor;
                        WindowUi.Label(new Rect(24f, curY, contentW - 48f, 26f), ja ? "創設者はまだ登録されていません。" : "No founders recorded yet.");
                        curY += 32f;
                    }
                    else
                    {
                        for (int f = 0; f < founders.Count; f++)
                        {
                            LegacyColonistChronicleRecord fr = founders[f];
                            Rect fRect = new Rect(20f, curY, contentW - 40f, 38f);
                            Widgets.DrawBoxSolid(fRect, BgCardColor);
                            GUI.color = fr.IsDeceased ? AccentDeceasedColor : Color.white;
                            string founderLine = ja
                                ? string.Format("{0}（{1}系譜・{2}）— {3}",
                                    fr.FullName,
                                    RimWorld17GenerationalLegacyArchiveController.GetCultureLabel(fr.CultureId, true),
                                    GetStatusBadge(fr, true),
                                    string.IsNullOrEmpty(fr.DeedNote) ? "開拓の礎を築く" : fr.DeedNote)
                                : string.Format("{0} ({1}, {2}) — {3}",
                                    fr.FullName,
                                    RimWorld17GenerationalLegacyArchiveController.GetCultureLabel(fr.CultureId, false),
                                    GetStatusBadge(fr, false),
                                    string.IsNullOrEmpty(fr.DeedNote) ? "Laid the settlement foundations" : fr.DeedNote);
                            WindowUi.Label(fRect.ContractedBy(8f), founderLine);
                            curY += 42f;
                        }
                    }

                    curY += 12f;
                    GUI.color = BorderSubtleColor;
                    Widgets.DrawLineHorizontal(20f, curY, contentW - 40f);
                    curY += 14f;

                    Text.Font = GameFont.Medium;
                    Text.Anchor = TextAnchor.MiddleLeft;
                    GUI.color = AccentDeceasedColor;
                    WindowUi.Label(new Rect(20f, curY, contentW - 40f, 28f), ja ? "追悼と継承顕彰の碑" : "Memorial & Legacy Tributes");
                    curY += 32f;

                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.UpperLeft;
                    if (memorials.Count == 0)
                    {
                        GUI.color = AccentMutedColor;
                        WindowUi.Label(new Rect(24f, curY, contentW - 48f, 28f), ja ? "追悼・顕彰の献辞はまだ刻まれていません。タブ 1 から式典を挙行できます。" : "No memorials or tributes dedicated yet. Dedicate one from Tab 1.");
                        curY += 34f;
                    }
                    else
                    {
                        for (int m = 0; m < memorials.Count; m++)
                        {
                            LegacyColonistChronicleRecord mr = memorials[m];
                            string epitaphText = !string.IsNullOrEmpty(mr.MemorialEpitaph)
                                ? mr.MemorialEpitaph
                                : (ja ? "静かな敬意とともに名を刻む。" : "Remembered in quiet gratitude.");
                            float epiH = Text.CalcHeight(epitaphText, contentW - 72f);
                            float boxH = 34f + epiH + 14f;

                            Rect mRect = new Rect(20f, curY, contentW - 40f, boxH);
                            Widgets.DrawBoxSolid(mRect, BgCardColor);
                            GUI.color = mr.IsDeceased ? AccentDeceasedColor : AccentGoldColor;
                            Widgets.DrawBoxSolid(new Rect(mRect.x, mRect.y, 4f, mRect.height), GUI.color);

                            string mTitle = ja
                                ? string.Format("{0}（{1}／{2}系譜）{3}",
                                    mr.FullName,
                                    RimWorld17GenerationalLegacyArchiveController.GetTierLabel(mr.GenerationTier, true),
                                    RimWorld17GenerationalLegacyArchiveController.GetCultureLabel(mr.CultureId, true),
                                    mr.MemorialDay > 0 ? string.Format("  — 刻銘 Day {0}", mr.MemorialDay) : string.Empty)
                                : string.Format("{0} ({1}, {2}){3}",
                                    mr.FullName,
                                    RimWorld17GenerationalLegacyArchiveController.GetTierLabel(mr.GenerationTier, false),
                                    RimWorld17GenerationalLegacyArchiveController.GetCultureLabel(mr.CultureId, false),
                                    mr.MemorialDay > 0 ? string.Format("  — Inscribed Day {0}", mr.MemorialDay) : string.Empty);

                            WindowUi.Label(new Rect(mRect.x + 14f, mRect.y + 6f, mRect.width - 24f, 24f), mTitle);
                            GUI.color = Color.white;
                            WindowUi.Label(new Rect(mRect.x + 14f, mRect.y + 30f, mRect.width - 24f, epiH + 4f), string.Format("「{0}」", epitaphText));
                            curY += boxH + 8f;
                        }
                    }
                }
                finally
                {
                    Widgets.EndScrollView();
                }
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                GUI.color = prevColor;
            }
        }

        private List<LegacyColonistChronicleRecord> GetFilteredColonists(List<LegacyColonistChronicleRecord> source)
        {
            List<LegacyColonistChronicleRecord> result = new List<LegacyColonistChronicleRecord>();
            if (source == null)
            {
                return result;
            }

            for (int i = 0; i < source.Count; i++)
            {
                LegacyColonistChronicleRecord rec = source[i];
                if (rec == null)
                {
                    continue;
                }

                if (rosterFilter == FilterAll)
                {
                    result.Add(rec);
                }
                else if (rosterFilter == FilterFounder && rec.GenerationTier == RimWorld17GenerationalLegacyArchiveController.TierFounder)
                {
                    result.Add(rec);
                }
                else if (rosterFilter == FilterMigrant && rec.GenerationTier == RimWorld17GenerationalLegacyArchiveController.TierMigrant)
                {
                    result.Add(rec);
                }
                else if (rosterFilter == FilterNextGen && rec.GenerationTier == RimWorld17GenerationalLegacyArchiveController.TierNextGen)
                {
                    result.Add(rec);
                }
                else if (rosterFilter == FilterMemorial && (rec.IsDeceased || rec.IsAwayOrMissing || rec.MemorialDedicated))
                {
                    result.Add(rec);
                }
            }

            return result;
        }

        private List<LegacyTimelineEntryRecord> GetFilteredTimeline(List<LegacyTimelineEntryRecord> source)
        {
            List<LegacyTimelineEntryRecord> result = new List<LegacyTimelineEntryRecord>();
            if (source == null)
            {
                return result;
            }

            for (int i = source.Count - 1; i >= 0; i--)
            {
                LegacyTimelineEntryRecord entry = source[i];
                if (entry == null)
                {
                    continue;
                }
                if (string.IsNullOrEmpty(timelineCategoryFilter) || entry.Category == timelineCategoryFilter)
                {
                    result.Add(entry);
                }
            }

            return result;
        }

        private static string GetStatusBadge(LegacyColonistChronicleRecord rec, bool ja)
        {
            if (rec == null)
            {
                return string.Empty;
            }
            if (rec.IsDeceased)
            {
                return ja ? "永眠・追悼" : "Deceased";
            }
            if (rec.IsAwayOrMissing)
            {
                return ja ? "不在・旅立" : "Away";
            }
            if (rec.MemorialDedicated)
            {
                return ja ? "在籍・顕彰済" : "Active / Honored";
            }
            return ja ? "在籍" : "Active";
        }

        private static Color GetCategoryColor(string category)
        {
            if (category == RimWorld17GenerationalLegacyArchiveController.CategoryDiplomacy)
            {
                return new Color(0.50f, 0.76f, 0.94f, 1.0f);
            }
            if (category == RimWorld17GenerationalLegacyArchiveController.CategoryArchitecture)
            {
                return new Color(0.84f, 0.68f, 0.48f, 1.0f);
            }
            if (category == RimWorld17GenerationalLegacyArchiveController.CategoryFamily)
            {
                return AccentNextGenColor;
            }
            if (category == RimWorld17GenerationalLegacyArchiveController.CategoryMemorial)
            {
                return AccentDeceasedColor;
            }
            return AccentGoldColor;
        }
    }
}