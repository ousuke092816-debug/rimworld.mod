using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public sealed class MasterworkCollectionNoteRecord : IExposable
    {
        public string NoteId;
        public string CultureKey;
        public string NoteText;
        public bool Completed;
        public int UpdatedDay;

        public MasterworkCollectionNoteRecord()
        {
            NoteId = "";
            CultureKey = "starmound";
            NoteText = "";
            Completed = false;
            UpdatedDay = 0;
        }

        public void ExposeData()
        {
            Scribe_Values.Look<string>(ref NoteId, "INH_TechBoard_NoteId", "");
            Scribe_Values.Look<string>(ref CultureKey, "INH_TechBoard_CultureKey", "starmound");
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                SavedPlayerText.Verify(NoteText);
            }
            Scribe_Values.Look<string>(ref NoteText, "INH_TechBoard_NoteText", "");
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                SavedPlayerText.Verify(NoteText);
            }
            Scribe_Values.Look<bool>(ref Completed, "INH_TechBoard_Completed", false);
            Scribe_Values.Look<int>(ref UpdatedDay, "INH_TechBoard_UpdatedDay", 0);
        }
    }

    public sealed class ExchangeTechCatalogEntry
    {
        public string ResearchDefName;
        public string CultureKey;
        public string TitleJa;
        public string TitleEn;
        public string SummaryJa;
        public string SummaryEn;
    }

    public sealed class CatalogItemStatusEntry
    {
        public ThingDef Def;
        public string DefName;
        public string Label;
        public string CultureKey;
        public string CategoryCode;
        public int OwnedCount;
        public bool IsOwned;
    }

    public sealed class CultureCollectionProgress
    {
        public string CultureKey;
        public int TotalItems;
        public int OwnedItems;
        public float CompletionRatio;
    }

    public sealed class RimWorld17TechAndMasterworkBoardController : WorldComponent
    {
        public const int MaxNotes = 24;

        public const string CategoryAll = "all";
        public const string CategoryWeapon = "wep";
        public const string CategoryApparel = "app";
        public const string CategoryGoods = "good";
        public const string CategoryArchitecture = "arch";
        public const string CategoryExchange = "exch";

        public static readonly string[] CanonicalCultureKeys = new string[]
        {
            "starmound",
            "irontree",
            "forge",
            "whitecrown",
            "tidering",
            "skymark"
        };


        private List<MasterworkCollectionNoteRecord> notes;
        private int nextNoteNumber;
        private int pactClicksLogged;

        public RimWorld17TechAndMasterworkBoardController(RimWorld.Planet.World world)
            : base(world)
        {
            notes = new List<MasterworkCollectionNoteRecord>();
            nextNoteNumber = 1;
            pactClicksLogged = 0;
        }

        public static RimWorld17TechAndMasterworkBoardController Current
        {
            get
            {
                if (Find.World == null)
                {
                    return null;
                }
                return Find.World.GetComponent<RimWorld17TechAndMasterworkBoardController>();
            }
        }

        public int NoteCount
        {
            get
            {
                EnsureCollections();
                return notes.Count;
            }
        }

        public int PactClicksLogged
        {
            get
            {
                return pactClicksLogged;
            }
        }

        public override void FinalizeInit(bool fromLoad)
        {
            base.FinalizeInit(fromLoad);
            EnsureCollections();
            SanitizeNotes();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            EnsureCollections();
            Scribe_Collections.Look<MasterworkCollectionNoteRecord>(ref notes, "INH_TechBoard_Notes", LookMode.Deep);
            Scribe_Values.Look<int>(ref nextNoteNumber, "INH_TechBoard_NextNoteNumber", 1);
            Scribe_Values.Look<int>(ref pactClicksLogged, "INH_TechBoard_PactClicksLogged", 0);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                EnsureCollections();
                SanitizeNotes();
            }
        }

        public static ExchangeTechCatalogEntry[] GetExchangeCatalog()
        {
            List<ExchangeTechCatalogEntry> result = new List<ExchangeTechCatalogEntry>();
            foreach (RimWorld17TechExchangeController.ExchangePactSpec p in RimWorld17TechExchangeController.AllPacts)
                result.Add(new ExchangeTechCatalogEntry { ResearchDefName = p.ResearchDefName,
                    CultureKey = p.CultureA, TitleJa = p.TitleJa, TitleEn = p.TitleEn,
                    SummaryJa = p.SummaryJa, SummaryEn = p.SummaryEn });
            return result.ToArray();
        }

        public static string GetCultureName(string cultureKey, bool ja)
        {
            if (cultureKey == "starmound")
            {
                return ja ? "星墓" : "Starmound";
            }
            if (cultureKey == "irontree")
            {
                return ja ? "鉄樹" : "Irontree";
            }
            if (cultureKey == "forge")
            {
                return ja ? "炉" : "Forge";
            }
            if (cultureKey == "whitecrown")
            {
                return ja ? "白冠" : "Whitecrown";
            }
            if (cultureKey == "tidering")
            {
                return ja ? "潮環" : "Tidering";
            }
            if (cultureKey == "skymark")
            {
                return ja ? "空標" : "Skymark";
            }
            return ja ? "共通" : "Shared";
        }

        public static string GetNationName(string cultureKey, bool ja)
        {
            if (cultureKey == "starmound")
            {
                return ja ? "碑原評議会" : "Stelefield Council";
            }
            if (cultureKey == "irontree")
            {
                return ja ? "根海共同体" : "Rootsea Commonwealth";
            }
            if (cultureKey == "forge")
            {
                return ja ? "炉路氏族連盟" : "Forgeroad Clan League";
            }
            if (cultureKey == "whitecrown")
            {
                return ja ? "白冠諸侯盟約" : "Whitecrown Compact";
            }
            if (cultureKey == "tidering")
            {
                return ja ? "潮衡水務連邦" : "Tidebalance Hydro-Federation";
            }
            if (cultureKey == "skymark")
            {
                return ja ? "遠標観測同盟" : "Farbeacon Observatory League";
            }
            return ja ? "継承圏" : "Inheritance Sphere";
        }

        public static string GetCapitalName(string cultureKey, bool ja)
        {
            if (cultureKey == "starmound")
            {
                return ja ? "第一碑庭" : "First Stele Court";
            }
            if (cultureKey == "irontree")
            {
                return ja ? "万根の庭" : "Garden of Ten Thousand Roots";
            }
            if (cultureKey == "forge")
            {
                return ja ? "千炉環" : "Thousand-Hearth Ring";
            }
            if (cultureKey == "whitecrown")
            {
                return ja ? "白冠の座" : "Seat of Whitecrown";
            }
            if (cultureKey == "tidering")
            {
                return ja ? "分水の都" : "City of Divided Waters";
            }
            if (cultureKey == "skymark")
            {
                return ja ? "灯群台" : "Lantern Array";
            }
            return "";
        }

        public static string GetCategoryLabel(string categoryCode, bool ja)
        {
            if (categoryCode == CategoryWeapon)
            {
                return ja ? "武器" : "Weapons";
            }
            if (categoryCode == CategoryApparel)
            {
                return ja ? "衣服" : "Apparel";
            }
            if (categoryCode == CategoryGoods)
            {
                return ja ? "工芸・物資" : "Goods";
            }
            if (categoryCode == CategoryArchitecture)
            {
                return ja ? "建築" : "Architecture";
            }
            if (categoryCode == CategoryExchange)
            {
                return ja ? "交流品" : "Exchange";
            }
            return ja ? "すべて" : "All";
        }

        public bool TrySignExchangePact(string researchDefName, bool ja, out string feedbackMessage)
        {
            RimWorld17TechExchangeController techCtrl = RimWorld17TechExchangeController.Current;
            if (techCtrl == null)
            {
                feedbackMessage = ja
                    ? "技術交流コントローラが初期化されていません。"
                    : "Tech exchange controller is not initialized.";
                return false;
            }

            feedbackMessage = techCtrl.SignExchangePact(researchDefName, false);
            return techCtrl.IsPactSigned(researchDefName);
        }

        internal bool ConfirmPact(string id, int fee, int homeId, bool ja, out string message)
        {
            RimWorld17TechExchangeController tech = RimWorld17TechExchangeController.Current;
            if (tech == null) { message = ja ? "未接続" : "Unavailable"; return false; }
            bool before = tech.IsPactSigned(id);
            message = tech.Confirm(id, fee, homeId, ja);
            if (!before && tech.IsPactSigned(id)) pactClicksLogged++;
            return tech.IsPactSigned(id);
        }

        public List<CatalogItemStatusEntry> BuildCatalogItemsSnapshot()
        {
            Dictionary<string, int> ownedCounts = BuildOwnedDefCountsOnPlayerHomeMaps();
            List<CatalogItemStatusEntry> result = new List<CatalogItemStatusEntry>();
            List<ThingDef> allDefs = DefDatabase<ThingDef>.AllDefsListForReading;
            if (allDefs == null)
            {
                return result;
            }

            for (int i = 0; i < allDefs.Count; i++)
            {
                ThingDef def = allDefs[i];
                if (def == null || string.IsNullOrEmpty(def.defName))
                {
                    continue;
                }
                string categoryCode = ResolveCategoryCode(def.defName);
                if (string.IsNullOrEmpty(categoryCode))
                {
                    continue;
                }

                CatalogItemStatusEntry entry = new CatalogItemStatusEntry();
                entry.Def = def;
                entry.DefName = def.defName;
                entry.Label = !string.IsNullOrEmpty(def.LabelCap) ? (string)def.LabelCap : def.defName;
                entry.CultureKey = InferCultureKeyFromDefName(def.defName);
                entry.CategoryCode = categoryCode;

                int count;
                if (ownedCounts.TryGetValue(def.defName, out count) && count > 0)
                {
                    entry.OwnedCount = count;
                    entry.IsOwned = true;
                }
                else
                {
                    entry.OwnedCount = 0;
                    entry.IsOwned = false;
                }
                result.Add(entry);
            }

            result.Sort(CompareCatalogEntries);
            return result;
        }

        public List<CultureCollectionProgress> BuildCultureProgressList(List<CatalogItemStatusEntry> catalogItems)
        {
            List<CultureCollectionProgress> list = new List<CultureCollectionProgress>();
            for (int c = 0; c < CanonicalCultureKeys.Length; c++)
            {
                string key = CanonicalCultureKeys[c];
                int total = 0;
                int owned = 0;
                if (catalogItems != null)
                {
                    for (int i = 0; i < catalogItems.Count; i++)
                    {
                        CatalogItemStatusEntry item = catalogItems[i];
                        if (item != null && item.CultureKey == key)
                        {
                            total++;
                            if (item.IsOwned)
                            {
                                owned++;
                            }
                        }
                    }
                }
                CultureCollectionProgress prog = new CultureCollectionProgress();
                prog.CultureKey = key;
                prog.TotalItems = total;
                prog.OwnedItems = owned;
                prog.CompletionRatio = total > 0 ? (float)owned / (float)total : 0f;
                list.Add(prog);
            }
            return list;
        }

        public List<MasterworkCollectionNoteRecord> GetNotesSnapshot()
        {
            EnsureCollections();
            List<MasterworkCollectionNoteRecord> copy = new List<MasterworkCollectionNoteRecord>();
            for (int i = 0; i < notes.Count; i++)
            {
                if (notes[i] != null)
                {
                    copy.Add(notes[i]);
                }
            }
            return copy;
        }

        public bool TryAddNote(string cultureKey, string noteText, bool ja, out string feedbackMessage)
        {
            EnsureCollections();
            if (notes.Count >= MaxNotes)
            {
                feedbackMessage = ja
                    ? string.Format("進捗メモは最大 {0} 件まで登録できます。", MaxNotes)
                    : string.Format("Up to {0} progress notes can be saved.", MaxNotes);
                return false;
            }

            string trimmed;
            if (!SavedPlayerText.TryRequired(noteText, 120, out trimmed))
            {
                feedbackMessage = ja ? "メモ内容を入力してください。" : "Please enter note text.";
                return false;
            }

            MasterworkCollectionNoteRecord rec = new MasterworkCollectionNoteRecord();
            rec.NoteId = string.Format("MW-{0:00}", nextNoteNumber);
            nextNoteNumber++;
            rec.CultureKey = NormalizeCultureKey(cultureKey);
            rec.NoteText = trimmed;
            rec.Completed = false;
            rec.UpdatedDay = GenDate.DaysPassed;

            notes.Insert(0, rec);
            feedbackMessage = ja
                ? string.Format("進捗メモ {0} を保存しました。", rec.NoteId)
                : string.Format("Saved progress note {0}.", rec.NoteId);
            return true;
        }

        public bool ToggleNoteCompleted(string noteId)
        {
            EnsureCollections();
            for (int i = 0; i < notes.Count; i++)
            {
                if (notes[i] != null && notes[i].NoteId == noteId)
                {
                    notes[i].Completed = !notes[i].Completed;
                    notes[i].UpdatedDay = GenDate.DaysPassed;
                    return true;
                }
            }
            return false;
        }

        public bool DeleteNote(string noteId)
        {
            EnsureCollections();
            for (int i = 0; i < notes.Count; i++)
            {
                if (notes[i] != null && notes[i].NoteId == noteId)
                {
                    notes.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        private static Dictionary<string, int> BuildOwnedDefCountsOnPlayerHomeMaps()
        {
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
            List<Map> maps = Find.Maps;
            if (maps == null)
            {
                return counts;
            }

            for (int m = 0; m < maps.Count; m++)
            {
                Map map = maps[m];
                if (map == null || !map.IsPlayerHome)
                {
                    continue;
                }

                if (map.listerThings != null && map.listerThings.AllThings != null)
                {
                    List<Thing> allThings = map.listerThings.AllThings;
                    for (int i = 0; i < allThings.Count; i++)
                    {
                        Thing t = allThings[i];
                        if (t == null || t.def == null || t.Destroyed || !t.Spawned)
                        {
                            continue;
                        }
                        string defName = t.def.defName;
                        if (string.IsNullOrEmpty(defName) || !defName.StartsWith("INH_", StringComparison.Ordinal))
                        {
                            continue;
                        }
                        if (t.Faction != null && t.Faction != Faction.OfPlayer)
                        {
                            continue;
                        }
                        AddDefCount(counts, defName, t.stackCount > 0 ? t.stackCount : 1);
                    }
                }

                if (map.mapPawns != null && map.mapPawns.FreeColonistsSpawned != null)
                {
                    List<Pawn> colonists = map.mapPawns.FreeColonistsSpawned;
                    for (int p = 0; p < colonists.Count; p++)
                    {
                        Pawn pawn = colonists[p];
                        if (pawn == null || pawn.Dead)
                        {
                            continue;
                        }

                        if (pawn.equipment != null && pawn.equipment.AllEquipmentListForReading != null)
                        {
                            List<ThingWithComps> equips = pawn.equipment.AllEquipmentListForReading;
                            for (int e = 0; e < equips.Count; e++)
                            {
                                ThingWithComps eq = equips[e];
                                if (eq != null && eq.def != null && !string.IsNullOrEmpty(eq.def.defName) && eq.def.defName.StartsWith("INH_", StringComparison.Ordinal))
                                {
                                    AddDefCount(counts, eq.def.defName, 1);
                                }
                            }
                        }

                        if (pawn.apparel != null && pawn.apparel.WornApparel != null)
                        {
                            List<Apparel> worn = pawn.apparel.WornApparel;
                            for (int a = 0; a < worn.Count; a++)
                            {
                                Apparel ap = worn[a];
                                if (ap != null && ap.def != null && !string.IsNullOrEmpty(ap.def.defName) && ap.def.defName.StartsWith("INH_", StringComparison.Ordinal))
                                {
                                    AddDefCount(counts, ap.def.defName, 1);
                                }
                            }
                        }

                        if (pawn.inventory != null && pawn.inventory.innerContainer != null)
                        {
                            ThingOwner<Thing> inv = pawn.inventory.innerContainer;
                            for (int k = 0; k < inv.Count; k++)
                            {
                                Thing item = inv[k];
                                if (item != null && item.def != null && !string.IsNullOrEmpty(item.def.defName) && item.def.defName.StartsWith("INH_", StringComparison.Ordinal))
                                {
                                    AddDefCount(counts, item.def.defName, item.stackCount > 0 ? item.stackCount : 1);
                                }
                            }
                        }
                    }
                }
            }
            return counts;
        }

        private static void AddDefCount(Dictionary<string, int> counts, string defName, int delta)
        {
            int existing;
            if (counts.TryGetValue(defName, out existing))
            {
                counts[defName] = existing + delta;
            }
            else
            {
                counts[defName] = delta;
            }
        }

        private static string ResolveCategoryCode(string defName)
        {
            if (defName.StartsWith("INH_Wep_", StringComparison.Ordinal))
            {
                return CategoryWeapon;
            }
            if (defName.StartsWith("INH_App_", StringComparison.Ordinal))
            {
                return CategoryApparel;
            }
            if (defName.StartsWith("INH_Good_", StringComparison.Ordinal))
            {
                return CategoryGoods;
            }
            if (defName.StartsWith("INH_Arch_", StringComparison.Ordinal))
            {
                return CategoryArchitecture;
            }
            if (defName.StartsWith("INH_Exch_", StringComparison.Ordinal))
            {
                return CategoryExchange;
            }
            return "";
        }

        private static string InferCultureKeyFromDefName(string defName)
        {
            string lower = defName.ToLowerInvariant();
            if (lower.IndexOf("starmound", StringComparison.Ordinal) >= 0 || lower.IndexOf("stele", StringComparison.Ordinal) >= 0 || lower.IndexOf("repair_barricade", StringComparison.Ordinal) >= 0)
            {
                return "starmound";
            }
            if (lower.IndexOf("irontree", StringComparison.Ordinal) >= 0 || lower.IndexOf("rootsea", StringComparison.Ordinal) >= 0 || lower.IndexOf("purifying_cultivation", StringComparison.Ordinal) >= 0)
            {
                return "irontree";
            }
            if (lower.IndexOf("forge", StringComparison.Ordinal) >= 0 || lower.IndexOf("hearth", StringComparison.Ordinal) >= 0 || lower.IndexOf("fortress_door", StringComparison.Ordinal) >= 0)
            {
                return "forge";
            }
            if (lower.IndexOf("whitecrown", StringComparison.Ordinal) >= 0 || lower.IndexOf("firing_emplacement", StringComparison.Ordinal) >= 0)
            {
                return "whitecrown";
            }
            if (lower.IndexOf("tidering", StringComparison.Ordinal) >= 0 || lower.IndexOf("tide", StringComparison.Ordinal) >= 0 || lower.IndexOf("coastal_scout", StringComparison.Ordinal) >= 0)
            {
                return "tidering";
            }
            if (lower.IndexOf("skymark", StringComparison.Ordinal) >= 0 || lower.IndexOf("beacon", StringComparison.Ordinal) >= 0 || lower.IndexOf("observation_patrol", StringComparison.Ordinal) >= 0)
            {
                return "skymark";
            }
            return "shared";
        }

        private static int CompareCatalogEntries(CatalogItemStatusEntry a, CatalogItemStatusEntry b)
        {
            int cCmp = string.CompareOrdinal(a.CultureKey, b.CultureKey);
            if (cCmp != 0)
            {
                return cCmp;
            }
            int catCmp = string.CompareOrdinal(a.CategoryCode, b.CategoryCode);
            if (catCmp != 0)
            {
                return catCmp;
            }
            return string.CompareOrdinal(a.DefName, b.DefName);
        }

        private static string NormalizeCultureKey(string key)
        {
            for (int i = 0; i < CanonicalCultureKeys.Length; i++)
            {
                if (CanonicalCultureKeys[i] == key)
                {
                    return key;
                }
            }
            return "starmound";
        }

        private void EnsureCollections()
        {
            if (notes == null)
            {
                notes = new List<MasterworkCollectionNoteRecord>();
            }
            if (nextNoteNumber < 1)
            {
                nextNoteNumber = 1;
            }
        }

        private void SanitizeNotes()
        {
            for (int i = notes.Count - 1; i >= 0; i--)
            {
                MasterworkCollectionNoteRecord rec = notes[i];
                if (rec == null)
                {
                    notes.RemoveAt(i);
                    continue;
                }
                if (string.IsNullOrEmpty(rec.NoteId))
                {
                    rec.NoteId = string.Format("MW-{0:00}", nextNoteNumber);
                    nextNoteNumber++;
                }
                rec.CultureKey = NormalizeCultureKey(rec.CultureKey);
                if (rec.NoteText == null)
                {
                    rec.NoteText = "";
                }
            }
            while (notes.Count > MaxNotes)
            {
                notes.RemoveAt(notes.Count - 1);
            }
        }
    }

    public sealed class RimWorld17TechAndMasterworkBoardWindow : Window
    {
        private const int TabExchange = 0;
        private const int TabCatalog = 1;
        private const int TabSummary = 2;

        private int activeTab;
        private string selectedCultureFilter;
        private string selectedCategoryFilter;
        private bool missingOnlyFilter;

        private int draftNoteCultureIndex;
        private string draftNoteText;
        private string statusBannerText;
        private string pendingQuote;
        private bool statusBannerIsError;

        private Vector2 exchangeScrollPos;
        private Vector2 catalogScrollPos;
        private Vector2 notesScrollPos;

        public RimWorld17TechAndMasterworkBoardWindow()
        {
            doCloseX = true;
            absorbInputAroundWindow = false;
            draggable = true;
            resizeable = false;
            forcePause = false;
            closeOnClickedOutside = false;

            activeTab = TabExchange;
            selectedCultureFilter = "all";
            selectedCategoryFilter = RimWorld17TechAndMasterworkBoardController.CategoryAll;
            missingOnlyFilter = false;

            draftNoteCultureIndex = 0;
            draftNoteText = "";
            statusBannerText = "";
            statusBannerIsError = false;

            exchangeScrollPos = Vector2.zero;
            catalogScrollPos = Vector2.zero;
            notesScrollPos = Vector2.zero;
        }

        public override Vector2 InitialSize
        {
            get
            {
                return WindowUi.Size(1080f, 680f);
            }
        }

        private Vector2 viewportScroll;

        public override void DoWindowContents(Rect inRect)
        {
            WindowUi.Draw(inRect, ref viewportScroll, 1044f, 624f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            try
            {
                bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
                RimWorld17TechAndMasterworkBoardController controller = RimWorld17TechAndMasterworkBoardController.Current;
                if (controller == null)
                {
                    Text.Font = GameFont.Medium;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    WindowUi.Label(inRect, ja ? "ワールド読み込み後に利用できます。" : "Available after a world is loaded.");
                    return;
                }

                List<CatalogItemStatusEntry> catalog = controller.BuildCatalogItemsSnapshot();
                int totalOwned = 0;
                for (int i = 0; i < catalog.Count; i++)
                {
                    if (catalog[i].IsOwned)
                    {
                        totalOwned++;
                    }
                }

                DrawHeader(new Rect(inRect.x, inRect.y, inRect.width, 46f), catalog.Count, totalOwned, ja);
                DrawTabBar(new Rect(inRect.x, inRect.y + 52f, inRect.width, 32f), catalog.Count, totalOwned, ja);

                Rect contentRect = new Rect(inRect.x, inRect.y + 92f, inRect.width, inRect.height - 92f);
                if (activeTab == TabExchange)
                {
                    DrawExchangeTab(contentRect, controller, ja);
                }
                else if (activeTab == TabCatalog)
                {
                    DrawCatalogTab(contentRect, catalog, ja);
                }
                else
                {
                    DrawSummaryTab(contentRect, controller, catalog, totalOwned, ja);
                }
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                GUI.color = prevColor;
            }
        }

        private void DrawHeader(Rect rect, int totalCatalog, int totalOwned, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.11f, 0.14f, 0.19f, 0.96f));
            Widgets.DrawBox(rect, 1);

            GameFont savedFont = Text.Font;
            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;
            try
            {
                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.95f, 0.91f, 0.78f);
                string title = ja
                    ? "共同研究と傑作"
                    : "Six-Culture Tech Exchange & Masterwork Progress Board";
                WindowUi.Label(new Rect(rect.x + 12f, rect.y + 4f, rect.width - 380f, 38f), title);

                int pacts = RimWorld17TechExchangeController.Current != null
                    ? RimWorld17TechExchangeController.Current.SignedPactCount
                    : 0;
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleRight;
                GUI.color = new Color(0.80f, 0.89f, 0.96f);
                string summary = ja
                    ? string.Format("締結協定：{0}/6 ／ 図鑑所持：{1}/{2}", pacts, totalOwned, totalCatalog)
                    : string.Format("Signed Pacts: {0}/6 | Catalog Owned: {1}/{2}", pacts, totalOwned, totalCatalog);
                WindowUi.Label(new Rect(rect.xMax - 360f, rect.y + 4f, 348f, 38f), summary);
            }
            finally
            {
                Text.Font = savedFont;
                Text.Anchor = savedAnchor;
                GUI.color = savedColor;
            }
        }

        private void DrawTabBar(Rect rect, int totalCatalog, int totalOwned, bool ja)
        {
            float tabW = (rect.width - 16f) / 3f;
            Rect t1 = new Rect(rect.x, rect.y, tabW, rect.height);
            Rect t2 = new Rect(rect.x + tabW + 8f, rect.y, tabW, rect.height);
            Rect t3 = new Rect(rect.x + (tabW + 8f) * 2f, rect.y, tabW, rect.height);

            Color savedColor = GUI.color;
            try
            {
                GUI.color = activeTab == TabExchange ? new Color(0.76f, 0.90f, 1f) : Color.white;
                if (WindowUi.ButtonText(t1, ja ? "1. 6 大協働技術交流ボード" : "1. 6 Collaborative Tech Exchanges"))
                {
                    activeTab = TabExchange;
                }

                GUI.color = activeTab == TabCatalog ? new Color(0.76f, 0.90f, 1f) : Color.white;
                string tab2Label = ja
                    ? string.Format("2. 6 文化アイテム図鑑＆所持チェッカー（{0}/{1}）", totalOwned, totalCatalog)
                    : string.Format("2. 6-Culture Item Catalog ({0}/{1})", totalOwned, totalCatalog);
                if (WindowUi.ButtonText(t2, tab2Label))
                {
                    activeTab = TabCatalog;
                }

                GUI.color = activeTab == TabSummary ? new Color(0.76f, 0.90f, 1f) : Color.white;
                if (WindowUi.ButtonText(t3, ja ? "3. 傑作目標＆達成進捗サマリ" : "3. Masterwork Goals & Progress"))
                {
                    activeTab = TabSummary;
                }
            }
            finally
            {
                GUI.color = savedColor;
            }
        }

        private void DrawExchangeTab(Rect rect, RimWorld17TechAndMasterworkBoardController controller, bool ja)
        {
            float y = rect.y;
            if (!string.IsNullOrEmpty(statusBannerText))
            {
                DrawStatusBanner(new Rect(rect.x, y, rect.width, 30f));
                y += 36f;
            }

            ExchangeTechCatalogEntry[] entries = RimWorld17TechAndMasterworkBoardController.GetExchangeCatalog();
            RimWorld17TechExchangeController techCtrl = RimWorld17TechExchangeController.Current;

            Rect outRect = new Rect(rect.x, y, rect.width, rect.yMax - y);
            float cardH = 82f;
            Rect viewRect = new Rect(0f, 0f, outRect.width - 18f, entries.Length * (cardH + 8f));

            GameFont savedFont = Text.Font;
            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;

            WindowUi.BeginScrollView(outRect, ref exchangeScrollPos, viewRect);
            try
            {
                for (int i = 0; i < entries.Length; i++)
                {
                    ExchangeTechCatalogEntry entry = entries[i];
                    ResearchProjectDef researchDef = DefDatabase<ResearchProjectDef>.GetNamedSilentFail(entry.ResearchDefName);
                    bool defFound = researchDef != null && Find.ResearchManager != null;
                    bool isFinished = defFound && researchDef.IsFinished;
                    float progress = defFound ? Mathf.Clamp01(researchDef.ProgressPercent) : 0f;
                    RimWorld17TechExchangeController.ExchangePactSpec pact = RimWorld17TechExchangeController.FindSpec(entry.ResearchDefName);
                    if (pact == null || techCtrl == null) continue;
                    int gwA, gwB;
                    int fee = techCtrl.Quote(entry.ResearchDefName, out gwA, out gwB);
                    Map home = Find.AnyPlayerHomeMap;
                    bool signed = techCtrl.IsPactSigned(entry.ResearchDefName);

                    Rect cardRect = new Rect(0f, i * (cardH + 8f), viewRect.width, cardH);
                    Widgets.DrawBoxSolid(cardRect, isFinished ? new Color(0.14f, 0.22f, 0.17f, 0.95f) : new Color(0.13f, 0.15f, 0.18f, 0.95f));
                    Widgets.DrawBox(cardRect, 1);

                    string cultureName = CanonicalCultureNames.Get(pact.CultureA, ja);
                    string nationName = CanonicalCultureNames.Get(pact.CultureB, ja);
                    string techTitle = defFound && !string.IsNullOrEmpty(researchDef.LabelCap)
                        ? (string)researchDef.LabelCap
                        : (ja ? entry.TitleJa : entry.TitleEn);

                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.MiddleLeft;
                    GUI.color = new Color(0.95f, 0.91f, 0.76f);
                    string line1 = string.Format("[{0} / {1}]  {2}", cultureName, nationName, techTitle);
                    WindowUi.Label(new Rect(cardRect.x + 12f, cardRect.y + 6f, cardRect.width - 300f, 22f), line1);

                    GUI.color = new Color(0.82f, 0.86f, 0.90f);
                    WindowUi.Label(new Rect(cardRect.x + 12f, cardRect.y + 28f, cardRect.width - 300f, 22f), ja ? entry.SummaryJa : entry.SummaryEn);

                    Rect progRect = new Rect(cardRect.x + 12f, cardRect.y + 54f, cardRect.width - 430f, 20f);
                    Widgets.FillableBar(progRect, progress);
                    Text.Anchor = TextAnchor.MiddleCenter;
                    GUI.color = Color.white;
                    string statusText;
                    if (!defFound)
                    {
                        statusText = ja ? "研究が見つかりません" : "ResearchDef not loaded";
                    }
                    else if (isFinished)
                    {
                        statusText = ja ? "研究完了（100%）" : "Completed (100%)";
                    }
                    else
                    {
                        statusText = ja
                            ? string.Format("研究進捗 {0:0}%", progress * 100f)
                            : string.Format("Research {0:0}%", progress * 100f);
                    }
                    WindowUi.Label(progRect, statusText);

                    Text.Anchor = TextAnchor.MiddleRight;
                    GUI.color = Color.white;
                    string gwText = fee < 0 ? "?" : gwA + " / " + gwB;
                    WindowUi.Label(new Rect(cardRect.xMax - 410f, cardRect.y + 52f, 120f, 22f), gwText);

                    GUI.color = isFinished ? new Color(0.72f, 0.92f, 0.76f) : new Color(0.78f, 0.90f, 1f);
                    Rect pactBtnRect = new Rect(cardRect.xMax - 270f, cardRect.y + 22f, 256f, 36f);
                    string btnLabel = signed ? (ja ? "締結済み・再確認" : "Signed / verify") :
                        (ja ? "新規締結・再開　銀 " : "Sign / resume, silver ") + (fee < 0 ? "?" : fee.ToString());
                    if (WindowUi.ButtonText(pactBtnRect, btnLabel))
                    {
                        string feedback;
                        string quote = entry.ResearchDefName + "/" + fee + "/" + (home == null ? -1 : home.uniqueID);
                        if (!signed && quote != pendingQuote)
                        {
                            pendingQuote = quote;
                            statusBannerText = (ja ? "確認後、もう一度押してください。銀 " : "Press again to confirm. Silver ") + fee;
                            statusBannerIsError = false;
                            continue;
                        }
                        pendingQuote = null;
                        bool ok = controller.ConfirmPact(entry.ResearchDefName, fee,
                            home == null ? -1 : home.uniqueID, ja, out feedback);
                        statusBannerText = feedback;
                        statusBannerIsError = !ok;
                    }
                }
            }
            finally
            {
                Widgets.EndScrollView();
                Text.Font = savedFont;
                Text.Anchor = savedAnchor;
                GUI.color = savedColor;
            }
        }

        private void DrawCatalogTab(Rect rect, List<CatalogItemStatusEntry> catalog, bool ja)
        {
            GameFont savedFont = Text.Font;
            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;

            try
            {
                float y = rect.y;
                DrawCultureFilterRow(new Rect(rect.x, y, rect.width, 28f), ja);
                y += 34f;
                DrawCategoryFilterRow(new Rect(rect.x, y, rect.width, 28f), ja);
                y += 34f;

                List<CatalogItemStatusEntry> filtered = new List<CatalogItemStatusEntry>();
                for (int i = 0; i < catalog.Count; i++)
                {
                    CatalogItemStatusEntry item = catalog[i];
                    if (selectedCultureFilter != "all" && item.CultureKey != selectedCultureFilter)
                    {
                        continue;
                    }
                    if (selectedCategoryFilter != RimWorld17TechAndMasterworkBoardController.CategoryAll && item.CategoryCode != selectedCategoryFilter)
                    {
                        continue;
                    }
                    if (missingOnlyFilter && item.IsOwned)
                    {
                        continue;
                    }
                    filtered.Add(item);
                }

                Rect listBox = new Rect(rect.x, y, rect.width, rect.yMax - y);
                Widgets.DrawBoxSolid(listBox, new Color(0.11f, 0.12f, 0.14f, 0.94f));
                Widgets.DrawBox(listBox, 1);

                Text.Font = GameFont.Small;
                if (filtered.Count == 0)
                {
                    Text.Anchor = TextAnchor.MiddleCenter;
                    GUI.color = new Color(0.78f, 0.82f, 0.86f);
                    WindowUi.Label(listBox, ja ? "条件に一致する継承圏アイテムがありません。" : "No Inheritance Sphere items match the current filter.");
                    return;
                }

                float rowH = 34f;
                Rect outRect = new Rect(listBox.x + 6f, listBox.y + 6f, listBox.width - 12f, listBox.height - 12f);
                Rect viewRect = new Rect(0f, 0f, outRect.width - 18f, filtered.Count * (rowH + 3f));

                WindowUi.BeginScrollView(outRect, ref catalogScrollPos, viewRect);
                try
                {
                    for (int i = 0; i < filtered.Count; i++)
                    {
                        CatalogItemStatusEntry item = filtered[i];
                        Rect rowRect = new Rect(0f, i * (rowH + 3f), viewRect.width, rowH);
                        Color bg = item.IsOwned ? new Color(0.14f, 0.21f, 0.17f, 0.92f) : new Color(0.15f, 0.15f, 0.17f, 0.88f);
                        Widgets.DrawBoxSolid(rowRect, bg);
                        Widgets.DrawBox(rowRect, 1);

                        Text.Anchor = TextAnchor.MiddleLeft;
                        GUI.color = new Color(0.86f, 0.90f, 0.95f);
                        string cultureLabel = RimWorld17TechAndMasterworkBoardController.GetCultureName(item.CultureKey, ja);
                        string catLabel = RimWorld17TechAndMasterworkBoardController.GetCategoryLabel(item.CategoryCode, ja);
                        WindowUi.Label(new Rect(rowRect.x + 8f, rowRect.y, 220f, rowH), string.Format("[{0} / {1}]", cultureLabel, catLabel));

                        GUI.color = Color.white;
                        WindowUi.Label(new Rect(rowRect.x + 234f, rowRect.y, rowRect.width - 350f, rowH), item.Label);

                        Rect badgeRect = new Rect(rowRect.xMax - 110f, rowRect.y + 4f, 102f, rowH - 8f);
                        Widgets.DrawBoxSolid(badgeRect, item.IsOwned ? new Color(0.18f, 0.44f, 0.26f, 0.95f) : new Color(0.32f, 0.22f, 0.18f, 0.90f));
                        Text.Anchor = TextAnchor.MiddleCenter;
                        GUI.color = Color.white;
                        string badgeText = item.IsOwned
                            ? (ja ? string.Format("実在 ×{0}", item.OwnedCount) : string.Format("Owned x{0}", item.OwnedCount))
                            : (ja ? "未所持" : "Missing");
                        WindowUi.Label(badgeRect, badgeText);
                    }
                }
                finally
                {
                    Widgets.EndScrollView();
                }
            }
            finally
            {
                Text.Font = savedFont;
                Text.Anchor = savedAnchor;
                GUI.color = savedColor;
            }
        }

        private void DrawCultureFilterRow(Rect rect, bool ja)
        {
            int btnCount = 7;
            float gap = 4f;
            float btnW = (rect.width - gap * (btnCount - 1)) / (float)btnCount;

            Color savedColor = GUI.color;
            try
            {
                GUI.color = selectedCultureFilter == "all" ? new Color(0.76f, 0.90f, 1f) : Color.white;
                if (WindowUi.ButtonText(new Rect(rect.x, rect.y, btnW, rect.height), ja ? "全文化" : "All Cultures"))
                {
                    selectedCultureFilter = "all";
                }

                for (int i = 0; i < RimWorld17TechAndMasterworkBoardController.CanonicalCultureKeys.Length; i++)
                {
                    string key = RimWorld17TechAndMasterworkBoardController.CanonicalCultureKeys[i];
                    GUI.color = selectedCultureFilter == key ? new Color(0.76f, 0.90f, 1f) : Color.white;
                    Rect btnRect = new Rect(rect.x + (btnW + gap) * (i + 1), rect.y, btnW, rect.height);
                    if (WindowUi.ButtonText(btnRect, RimWorld17TechAndMasterworkBoardController.GetCultureName(key, ja)))
                    {
                        selectedCultureFilter = key;
                    }
                }
            }
            finally
            {
                GUI.color = savedColor;
            }
        }

        private void DrawCategoryFilterRow(Rect rect, bool ja)
        {
            string[] cats = new string[]
            {
                RimWorld17TechAndMasterworkBoardController.CategoryAll,
                RimWorld17TechAndMasterworkBoardController.CategoryWeapon,
                RimWorld17TechAndMasterworkBoardController.CategoryApparel,
                RimWorld17TechAndMasterworkBoardController.CategoryGoods,
                RimWorld17TechAndMasterworkBoardController.CategoryArchitecture,
                RimWorld17TechAndMasterworkBoardController.CategoryExchange
            };

            float toggleW = 156f;
            float gap = 4f;
            float btnW = (rect.width - toggleW - gap * cats.Length) / (float)cats.Length;

            Color savedColor = GUI.color;
            try
            {
                for (int i = 0; i < cats.Length; i++)
                {
                    string cat = cats[i];
                    GUI.color = selectedCategoryFilter == cat ? new Color(0.80f, 0.94f, 0.82f) : Color.white;
                    Rect r = new Rect(rect.x + (btnW + gap) * i, rect.y, btnW, rect.height);
                    if (WindowUi.ButtonText(r, RimWorld17TechAndMasterworkBoardController.GetCategoryLabel(cat, ja)))
                    {
                        selectedCategoryFilter = cat;
                    }
                }

                GUI.color = missingOnlyFilter ? new Color(1f, 0.84f, 0.62f) : Color.white;
                Rect missRect = new Rect(rect.xMax - toggleW, rect.y, toggleW, rect.height);
                string missLabel = missingOnlyFilter
                    ? (ja ? "未所持のみ：ON" : "Missing Only: ON")
                    : (ja ? "未所持のみ：OFF" : "Missing Only: OFF");
                if (WindowUi.ButtonText(missRect, missLabel))
                {
                    missingOnlyFilter = !missingOnlyFilter;
                }
            }
            finally
            {
                GUI.color = savedColor;
            }
        }

        private void DrawSummaryTab(Rect rect, RimWorld17TechAndMasterworkBoardController controller, List<CatalogItemStatusEntry> catalog, int totalOwned, bool ja)
        {
            float leftW = 500f;
            Rect leftRect = new Rect(rect.x, rect.y, leftW, rect.height);
            Rect rightRect = new Rect(rect.x + leftW + 12f, rect.y, rect.width - leftW - 12f, rect.height);

            DrawCultureProgressPanel(leftRect, controller, catalog, totalOwned, ja);
            DrawMasterworkNotesPanel(rightRect, controller, ja);
        }

        private void DrawCultureProgressPanel(Rect rect, RimWorld17TechAndMasterworkBoardController controller, List<CatalogItemStatusEntry> catalog, int totalOwned, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.13f, 0.14f, 0.16f, 0.94f));
            Widgets.DrawBox(rect, 1);

            GameFont savedFont = Text.Font;
            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;
            try
            {
                float x = rect.x + 12f;
                float y = rect.y + 10f;
                float w = rect.width - 24f;

                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.95f, 0.90f, 0.72f);
                WindowUi.Label(new Rect(x, y, w, 28f), ja ? "文化別 収集率＆傑作達成進捗" : "Collection Progress by Culture");
                y += 36f;

                Text.Font = GameFont.Small;
                float overallRatio = catalog.Count > 0 ? (float)totalOwned / (float)catalog.Count : 0f;
                GUI.color = new Color(0.84f, 0.92f, 1f);
                WindowUi.Label(new Rect(x, y, w, 22f), ja ? "継承圏 全体収集率" : "Overall Inheritance Sphere Collection");
                y += 24f;
                Widgets.FillableBar(new Rect(x, y, w, 26f), overallRatio);
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = Color.white;
                WindowUi.Label(new Rect(x, y, w, 26f), string.Format("{0} / {1}  ({2:0.0}%)", totalOwned, catalog.Count, overallRatio * 100f));
                y += 38f;

                List<CultureCollectionProgress> progressList = controller.BuildCultureProgressList(catalog);
                for (int i = 0; i < progressList.Count; i++)
                {
                    CultureCollectionProgress prog = progressList[i];
                    string cName = RimWorld17TechAndMasterworkBoardController.GetCultureName(prog.CultureKey, ja);
                    string nName = RimWorld17TechAndMasterworkBoardController.GetNationName(prog.CultureKey, ja);
                    string capName = RimWorld17TechAndMasterworkBoardController.GetCapitalName(prog.CultureKey, ja);

                    Text.Anchor = TextAnchor.MiddleLeft;
                    GUI.color = new Color(0.92f, 0.90f, 0.82f);
                    WindowUi.Label(new Rect(x, y, w, 20f), string.Format("{0} — {1}（{2}）", cName, nName, capName));
                    y += 22f;

                    Widgets.FillableBar(new Rect(x, y, w, 22f), prog.CompletionRatio);
                    Text.Anchor = TextAnchor.MiddleCenter;
                    GUI.color = Color.white;
                    WindowUi.Label(new Rect(x, y, w, 22f), string.Format("{0} / {1}  ({2:0.0}%)", prog.OwnedItems, prog.TotalItems, prog.CompletionRatio * 100f));
                    y += 32f;
                }
            }
            finally
            {
                Text.Font = savedFont;
                Text.Anchor = savedAnchor;
                GUI.color = savedColor;
            }
        }

        private void DrawMasterworkNotesPanel(Rect rect, RimWorld17TechAndMasterworkBoardController controller, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.13f, 0.14f, 0.16f, 0.94f));
            Widgets.DrawBox(rect, 1);

            GameFont savedFont = Text.Font;
            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;
            try
            {
                float x = rect.x + 12f;
                float y = rect.y + 10f;
                float w = rect.width - 24f;

                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.95f, 0.90f, 0.72f);
                WindowUi.Label(new Rect(x, y, w, 28f), ja ? "傑作クラフト目標＆進捗メモ" : "Masterwork Goals & Progress Notes");
                y += 34f;

                if (!string.IsNullOrEmpty(statusBannerText))
                {
                    DrawStatusBanner(new Rect(x, y, w, 26f));
                    y += 32f;
                }

                Text.Font = GameFont.Small;
                string selectedKey = RimWorld17TechAndMasterworkBoardController.CanonicalCultureKeys[draftNoteCultureIndex];
                GUI.color = Color.white;
                if (WindowUi.ButtonText(new Rect(x, y, 130f, 28f), RimWorld17TechAndMasterworkBoardController.GetCultureName(selectedKey, ja)))
                {
                    draftNoteCultureIndex = (draftNoteCultureIndex + 1) % RimWorld17TechAndMasterworkBoardController.CanonicalCultureKeys.Length;
                }

                draftNoteText = SavedPlayerText.Draft(draftNoteText,
                    Widgets.TextField(new Rect(x + 136f, y, w - 236f, 28f), draftNoteText), 120);
                GUI.color = new Color(0.76f, 0.95f, 0.82f);
                if (WindowUi.ButtonText(new Rect(x + w - 94f, y, 94f, 28f), ja ? "記録する" : "Add Note"))
                {
                    string feedback;
                    bool ok = controller.TryAddNote(selectedKey, draftNoteText, ja, out feedback);
                    statusBannerText = feedback;
                    statusBannerIsError = !ok;
                    if (ok)
                    {
                        draftNoteText = "";
                    }
                }
                y += 36f;

                List<MasterworkCollectionNoteRecord> noteList = controller.GetNotesSnapshot();
                Rect outRect = new Rect(x, y, w, rect.yMax - y - 10f);
                if (noteList.Count == 0)
                {
                    Text.Anchor = TextAnchor.MiddleCenter;
                    GUI.color = new Color(0.74f, 0.78f, 0.82f);
                    WindowUi.Label(outRect, ja ? "進捗メモはまだありません。製作目標や収集メモを記録できます。" : "No progress notes yet. Record your crafting or collection goals above.");
                    return;
                }

                float rowH = 38f;
                Rect viewRect = new Rect(0f, 0f, outRect.width - 18f, noteList.Count * (rowH + 4f));
                WindowUi.BeginScrollView(outRect, ref notesScrollPos, viewRect);
                try
                {
                    for (int i = 0; i < noteList.Count; i++)
                    {
                        MasterworkCollectionNoteRecord rec = noteList[i];
                        Rect rowRect = new Rect(0f, i * (rowH + 4f), viewRect.width, rowH);
                        Widgets.DrawBoxSolid(rowRect, rec.Completed ? new Color(0.14f, 0.22f, 0.17f, 0.92f) : new Color(0.16f, 0.17f, 0.20f, 0.92f));
                        Widgets.DrawBox(rowRect, 1);

                        Text.Anchor = TextAnchor.MiddleLeft;
                        GUI.color = rec.Completed ? new Color(0.72f, 0.94f, 0.78f) : Color.white;
                        string cLabel = RimWorld17TechAndMasterworkBoardController.GetCultureName(rec.CultureKey, ja);
                        string line = string.Format("[{0} / Day {1}] {2}", cLabel, rec.UpdatedDay, rec.NoteText);
                        WindowUi.Label(new Rect(rowRect.x + 8f, rowRect.y, rowRect.width - 156f, rowH), line);

                        GUI.color = rec.Completed ? new Color(0.75f, 0.95f, 0.80f) : Color.white;
                        if (WindowUi.ButtonText(new Rect(rowRect.xMax - 144f, rowRect.y + 5f, 76f, 28f), rec.Completed ? (ja ? "達成済" : "Done") : (ja ? "進行中" : "Active")))
                        {
                            controller.ToggleNoteCompleted(rec.NoteId);
                        }

                        GUI.color = new Color(1f, 0.72f, 0.72f);
                        if (WindowUi.ButtonText(new Rect(rowRect.xMax - 62f, rowRect.y + 5f, 56f, 28f), ja ? "削除" : "Del"))
                        {
                            controller.DeleteNote(rec.NoteId);
                            break;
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
                Text.Font = savedFont;
                Text.Anchor = savedAnchor;
                GUI.color = savedColor;
            }
        }

        private void DrawStatusBanner(Rect rect)
        {
            Color bg = statusBannerIsError ? new Color(0.38f, 0.15f, 0.15f, 0.95f) : new Color(0.14f, 0.30f, 0.20f, 0.95f);
            Widgets.DrawBoxSolid(rect, bg);
            Widgets.DrawBox(rect, 1);

            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;
            try
            {
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = Color.white;
                WindowUi.Label(new Rect(rect.x + 8f, rect.y, rect.width - 16f, rect.height), statusBannerText);
            }
            finally
            {
                Text.Anchor = savedAnchor;
                GUI.color = savedColor;
            }
        }
    }
}