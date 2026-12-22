using System;
using System.Collections.Generic;
using System.Text;
using RimWorld;
using UnityEngine;
using Verse;

namespace Inheritance.Core
{
    /// <summary>
    /// RimWorld 1.7 (WaylithCLR) Inheritance Sphere 300-Gene Browser and Xenotype Prototype Bench.
    /// Strict C# 5 syntax, zero external dependencies, 0-DLC safe via Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseBiotech() guard.
    /// </summary>
    public sealed class RimWorld17GeneBrowserWindow : Window
    {
        private enum CultureFilter
        {
            All = 0,
            Starmound = 1,
            Irontree = 2,
            Forge = 3,
            Whitecrown = 4,
            Tidering = 5,
            Skymark = 6,
            Other = 7
        }

        private enum CategoryFilter
        {
            All = 0,
            BodyFrame = 1,
            Metabolism = 2,
            Sensory = 3,
            LaborAndCombat = 4,
            Other = 5
        }

        private enum TierFilter
        {
            All = 0,
            Base = 1,
            ImprovedOrSpecialized = 2,
            AppearanceOrOther = 3
        }

        private enum SortMode
        {
            Culture = 0,
            Name = 1,
            Metabolism = 2,
            Complexity = 3
        }

        private sealed class GeneEntry
        {
            public GeneDef Def;
            public string DefName;
            public string Label;
            public string Description;
            public CultureFilter Culture;
            public CategoryFilter Category;
            public TierFilter Tier;
            public bool IsInheritanceGene;
            public bool IsOwnedInColony;
            public string SearchBlob;
            public readonly List<GeneEntry> Dependents = new List<GeneEntry>();
        }

        private sealed class ConflictPair
        {
            public GeneEntry First;
            public GeneEntry Second;
            public string Tag;
        }

        private sealed class StatAggregate
        {
            public StatDef Stat;
            public float Value;
            public bool IsFactor;
        }

        private const float RowHeight = 46f;
        private const float HeaderHeight = 118f;
        private const float PaneGap = 10f;

        private static readonly Color BgPanel = new Color(0.11f, 0.12f, 0.15f, 0.96f);
        private static readonly Color BgCard = new Color(0.15f, 0.17f, 0.21f, 0.96f);
        private static readonly Color BgRowEven = new Color(0.14f, 0.15f, 0.19f, 0.65f);
        private static readonly Color BgRowOdd = new Color(0.12f, 0.13f, 0.16f, 0.65f);
        private static readonly Color BgRowSelected = new Color(0.22f, 0.30f, 0.42f, 0.95f);
        private static readonly Color BgButtonActive = new Color(0.25f, 0.38f, 0.56f, 0.98f);
        private static readonly Color BgButtonNormal = new Color(0.18f, 0.20f, 0.25f, 0.92f);
        private static readonly Color BorderSubtle = new Color(0.32f, 0.36f, 0.44f, 0.85f);
        private static readonly Color TextMuted = new Color(0.68f, 0.72f, 0.78f, 1f);
        private static readonly Color ColorGood = new Color(0.42f, 0.88f, 0.54f, 1f);
        private static readonly Color ColorWarn = new Color(0.95f, 0.76f, 0.30f, 1f);
        private static readonly Color ColorBad = new Color(0.95f, 0.46f, 0.38f, 1f);
        private static readonly Color ColorInfo = new Color(0.46f, 0.80f, 0.96f, 1f);

        private static readonly Color ColorStarmound = new Color(0.90f, 0.76f, 0.35f, 1f);
        private static readonly Color ColorIrontree = new Color(0.36f, 0.75f, 0.45f, 1f);
        private static readonly Color ColorForge = new Color(0.91f, 0.51f, 0.23f, 1f);
        private static readonly Color ColorWhitecrown = new Color(0.49f, 0.78f, 0.95f, 1f);
        private static readonly Color ColorTidering = new Color(0.24f, 0.76f, 0.72f, 1f);
        private static readonly Color ColorSkymark = new Color(0.49f, 0.55f, 0.94f, 1f);
        private static readonly Color ColorOtherCulture = new Color(0.62f, 0.66f, 0.71f, 1f);

        private static readonly string[] LowerIsBetterStatDefNames = new string[]
        {
            "ComfyTemperatureMin",
            "Flammability",
            "MentalBreakThreshold",
            "IncomingDamageFactor",
            "AimingDelayFactor",
            "RangedCooldownFactor",
            "RestFallRateFactor",
            "HungerRateMultiplier",
            "FoodPoisonChance",
            "FilthRate",
            "PainFactor",
            "ToxicSensitivity"
        };

        private static readonly string[] BaseXenotypeOrder = new string[]
        {
            "INH_Xeno_Starmound",
            "INH_Xeno_Irontree",
            "INH_Xeno_Forge",
            "INH_Xeno_Whitecrown",
            "INH_Xeno_Tidering",
            "INH_Xeno_Skymark"
        };

        private bool initialized;
        private bool filterDirty;
        private bool basketDirty;

        private readonly List<GeneEntry> allEntries = new List<GeneEntry>();
        private readonly Dictionary<GeneDef, GeneEntry> entryByDef = new Dictionary<GeneDef, GeneEntry>();
        private readonly Dictionary<string, List<GeneEntry>> entriesByExclusionTag = new Dictionary<string, List<GeneEntry>>(StringComparer.OrdinalIgnoreCase);
        private readonly List<GeneEntry> filteredEntries = new List<GeneEntry>();
        private readonly List<XenotypeDef> inhXenotypes = new List<XenotypeDef>();
        private List<GeneEntry> basketEntries = new List<GeneEntry>();
        private HashSet<GeneDef> basketDefSet = new HashSet<GeneDef>();
        private readonly List<ConflictPair> cachedConflicts = new List<ConflictPair>();
        private readonly List<GeneEntry> cachedMissingPrereqs = new List<GeneEntry>();
        private readonly List<StatAggregate> cachedStatAggregates = new List<StatAggregate>();

        private int totalOwnedCount;
        private int totalBasketMet;
        private int totalBasketCpx;
        private int totalBasketArc;
        private int totalFoodPercent = 100;

        private CultureFilter activeCulture = CultureFilter.All;
        private CategoryFilter activeCategory = CategoryFilter.All;
        private TierFilter activeTier = TierFilter.All;
        private SortMode activeSort = SortMode.Culture;
        private bool onlyOwnedInColony;
        private bool onlyInheritanceGenes = true;
        private string searchQuery = string.Empty;

        private GeneEntry selectedEntry;

        private Vector2 listScrollPos = Vector2.zero;
        private Vector2 detailScrollPos = Vector2.zero;
        private Vector2 basketScrollPos = Vector2.zero;
        private float detailContentHeight = 660f;
        private float basketContentHeight = 400f;

        public override void PostOpen()
        {
            base.PostOpen();
            windowRect = WindowUi.ClearLearningHelper(windowRect);
        }

        public override Vector2 InitialSize
        {
            get { return WindowUi.Size(1120f, 720f); }
        }

        public RimWorld17GeneBrowserWindow()
        {
            doCloseX = true;
            resizeable = true;
            draggable = true;
            absorbInputAroundWindow = false;
            forcePause = false;
            closeOnClickedOutside = false;
            filterDirty = true;
            basketDirty = true;
        }

        private static bool IsJapanese()
        {
            return LanguageDatabase.activeLanguage != null
                && LanguageDatabase.activeLanguage.folderName != null
                && LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese", StringComparison.OrdinalIgnoreCase);
        }

        private static string T(string ja, string en)
        {
            return IsJapanese() ? ja : en;
        }

        private Vector2 viewportScroll;

        public override void DoWindowContents(Rect inRect)
        {
            WindowUi.Draw(inRect, ref viewportScroll, 1084f, 664f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            try
            {
                if (!Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseBiotech())
                {
                    DrawBiotechDisabledNotice(inRect);
                    return;
                }

                EnsureInitialized();

                if (filterDirty)
                {
                    RebuildFilteredList();
                    filterDirty = false;
                }

                if (basketDirty)
                {
                    RebuildBasketDiagnostics();
                    basketDirty = false;
                }

                Rect headerRect = new Rect(inRect.x, inRect.y, inRect.width, HeaderHeight);
                DrawHeaderAndFilters(headerRect);

                float bodyTop = headerRect.yMax + 8f;
                float bodyHeight = Mathf.Max(120f, inRect.yMax - bodyTop);
                float usableWidth = Mathf.Max(600f, inRect.width - (PaneGap * 2f));

                float leftWidth = Mathf.Clamp(Mathf.Floor(usableWidth * 0.33f), 260f, 380f);
                float rightWidth = Mathf.Clamp(Mathf.Floor(usableWidth * 0.31f), 260f, 360f);
                float centerWidth = Mathf.Max(260f, usableWidth - leftWidth - rightWidth);

                Rect leftRect = new Rect(inRect.x, bodyTop, leftWidth, bodyHeight);
                Rect centerRect = new Rect(leftRect.xMax + PaneGap, bodyTop, centerWidth, bodyHeight);
                Rect rightRect = new Rect(centerRect.xMax + PaneGap, bodyTop, rightWidth, bodyHeight);

                DrawGeneListPane(leftRect);
                DrawGeneDetailPane(centerRect);
                DrawXenotypePrototypePane(rightRect);
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                GUI.color = prevColor;
            }
        }

        private void DrawBiotechDisabledNotice(Rect inRect)
        {
            Widgets.DrawBoxSolid(inRect, BgPanel);
            DrawBorder(inRect, BorderSubtle);

            float cardWidth = Mathf.Min(640f, inRect.width - 48f);
            float cardHeight = 230f;
            Rect cardRect = new Rect(
                inRect.x + (inRect.width - cardWidth) * 0.5f,
                inRect.y + (inRect.height - cardHeight) * 0.5f,
                cardWidth,
                cardHeight);

            Widgets.DrawBoxSolid(cardRect, BgCard);
            DrawBorder(cardRect, ColorStarmound);

            Rect inner = cardRect.ContractedBy(22f);

            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = ColorStarmound;
            WindowUi.Label(
                new Rect(inner.x, inner.y, inner.width, 34f),
                T("遺伝子図鑑", "Inheritance gene guide"));

            Text.Font = GameFont.Small;
            GUI.color = Color.white;
            WindowUi.Label(
                new Rect(inner.x, inner.y + 46f, inner.width, 54f),
                T(
                    "Biotech の導入とキャンペーン設定の個別連携を確認してください。",
                    "Check that Biotech is installed and its campaign integration is enabled."));

            GUI.color = TextMuted;
            WindowUi.Label(
                new Rect(inner.x, inner.y + 104f, inner.width, 36f),
                T(
                    "連携が無効な間は遺伝子定義を読み込みません。",
                    "Gene definitions are unavailable while integration is off."));

            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;

            float btnWidth = 140f;
            Rect closeBtn = new Rect(
                inner.x + (inner.width - btnWidth) * 0.5f,
                inner.yMax - 34f,
                btnWidth,
                32f);
            if (WindowUi.ButtonText(closeBtn, T("閉じる", "Close")))
            {
                Close(true);
            }
        }

        private void EnsureInitialized()
        {
            if (initialized)
            {
                return;
            }

            initialized = true;
            allEntries.Clear();
            entryByDef.Clear();
            entriesByExclusionTag.Clear();
            inhXenotypes.Clear();
            totalOwnedCount = 0;

            if (!Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseBiotech())
            {
                return;
            }

            HashSet<GeneDef> ownedSet = CollectColonyOwnedGenes();

            List<GeneDef> allDefs = DefDatabase<GeneDef>.AllDefsListForReading;
            if (allDefs != null)
            {
                for (int i = 0; i < allDefs.Count; i++)
                {
                    GeneDef def = allDefs[i];
                    if (def == null || string.IsNullOrEmpty(def.defName))
                    {
                        continue;
                    }

                    GeneEntry entry = BuildGeneEntry(def, ownedSet);
                    allEntries.Add(entry);
                    if (!entryByDef.ContainsKey(def))
                    {
                        entryByDef.Add(def, entry);
                    }

                    if (entry.IsOwnedInColony)
                    {
                        totalOwnedCount++;
                    }

                    if (def.exclusionTags != null)
                    {
                        for (int t = 0; t < def.exclusionTags.Count; t++)
                        {
                            string tag = def.exclusionTags[t];
                            if (string.IsNullOrEmpty(tag))
                            {
                                continue;
                            }

                            List<GeneEntry> list;
                            if (!entriesByExclusionTag.TryGetValue(tag, out list))
                            {
                                list = new List<GeneEntry>();
                                entriesByExclusionTag.Add(tag, list);
                            }

                            if (!list.Contains(entry))
                            {
                                list.Add(entry);
                            }
                        }
                    }
                }
            }

            for (int i = 0; i < allEntries.Count; i++)
            {
                GeneEntry entry = allEntries[i];
                if (entry.Def != null && entry.Def.prerequisite != null)
                {
                    GeneEntry prereqEntry;
                    if (entryByDef.TryGetValue(entry.Def.prerequisite, out prereqEntry))
                    {
                        prereqEntry.Dependents.Add(entry);
                    }
                }
            }

            for (int i = 0; i < allEntries.Count; i++)
            {
                if (allEntries[i].Dependents.Count > 1)
                {
                    allEntries[i].Dependents.Sort(CompareByName);
                }
            }

            LoadInheritanceXenotypes();
            filterDirty = true;
            basketDirty = true;
        }

        private static HashSet<GeneDef> CollectColonyOwnedGenes()
        {
            HashSet<GeneDef> owned = new HashSet<GeneDef>();
            if (!Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseBiotech())
            {
                return owned;
            }

            if (Current.ProgramState != ProgramState.Playing)
            {
                return owned;
            }

            List<Map> maps = Find.Maps;
            if (maps == null)
            {
                return owned;
            }

            for (int m = 0; m < maps.Count; m++)
            {
                Map map = maps[m];
                if (map == null || !map.IsPlayerHome)
                {
                    continue;
                }

                if (map.mapPawns != null)
                {
                    List<Pawn> colonists = map.mapPawns.FreeColonists;
                    if (colonists != null)
                    {
                        for (int p = 0; p < colonists.Count; p++)
                        {
                            Pawn pawn = colonists[p];
                            if (pawn == null || pawn.genes == null)
                            {
                                continue;
                            }

                            List<Gene> pawnGenes = pawn.genes.GenesListForReading;
                            if (pawnGenes == null)
                            {
                                continue;
                            }

                            for (int g = 0; g < pawnGenes.Count; g++)
                            {
                                Gene gene = pawnGenes[g];
                                if (gene != null && gene.def != null)
                                {
                                    owned.Add(gene.def);
                                }
                            }
                        }
                    }
                }

                if (map.listerThings != null && map.listerThings.AllThings != null)
                {
                    List<Thing> things = map.listerThings.AllThings;
                    for (int i = 0; i < things.Count; i++)
                    {
                        Thing thing = things[i];
                        if (thing == null)
                        {
                            continue;
                        }

                        CollectGenepackIfApplicable(thing, owned);

                        IThingHolder directHolder = thing as IThingHolder;
                        if (directHolder != null)
                        {
                            CollectGenepacksFromHolder(directHolder, owned);
                        }

                        ThingWithComps twc = thing as ThingWithComps;
                        if (twc != null && twc.AllComps != null)
                        {
                            List<ThingComp> comps = twc.AllComps;
                            for (int c = 0; c < comps.Count; c++)
                            {
                                IThingHolder compHolder = comps[c] as IThingHolder;
                                if (compHolder != null)
                                {
                                    CollectGenepacksFromHolder(compHolder, owned);
                                }
                            }
                        }
                    }
                }
            }

            return owned;
        }

        private static void CollectGenepacksFromHolder(IThingHolder holder, HashSet<GeneDef> owned)
        {
            if (holder == null)
            {
                return;
            }

            ThingOwner container = holder.GetDirectlyHeldThings();
            if (container == null)
            {
                return;
            }

            for (int i = 0; i < container.Count; i++)
            {
                Thing innerThing = container[i];
                if (innerThing != null)
                {
                    CollectGenepackIfApplicable(innerThing, owned);
                }
            }
        }

        private static void CollectGenepackIfApplicable(Thing thing, HashSet<GeneDef> owned)
        {
            Genepack gp = thing as Genepack;
            if (gp == null || gp.GeneSet == null)
            {
                return;
            }

            List<GeneDef> packGenes = gp.GeneSet.GenesListForReading;
            if (packGenes == null)
            {
                return;
            }

            for (int i = 0; i < packGenes.Count; i++)
            {
                GeneDef gd = packGenes[i];
                if (gd != null)
                {
                    owned.Add(gd);
                }
            }
        }

        private void LoadInheritanceXenotypes()
        {
            List<XenotypeDef> allXenos = DefDatabase<XenotypeDef>.AllDefsListForReading;
            if (allXenos == null)
            {
                return;
            }

            for (int i = 0; i < allXenos.Count; i++)
            {
                XenotypeDef xeno = allXenos[i];
                if (xeno != null && !string.IsNullOrEmpty(xeno.defName)
                    && xeno.defName.StartsWith("INH_Xeno_", StringComparison.OrdinalIgnoreCase))
                {
                    inhXenotypes.Add(xeno);
                }
            }

            inhXenotypes.Sort(CompareXenotypes);
        }

        private static int CompareXenotypes(XenotypeDef a, XenotypeDef b)
        {
            if (a == null && b == null) return 0;
            if (a == null) return 1;
            if (b == null) return -1;

            int orderA = GetBaseXenotypeRank(a.defName);
            int orderB = GetBaseXenotypeRank(b.defName);
            if (orderA != orderB)
            {
                return orderA.CompareTo(orderB);
            }

            string labelA = SafeXenotypeLabel(a);
            string labelB = SafeXenotypeLabel(b);
            return string.Compare(labelA, labelB, StringComparison.OrdinalIgnoreCase);
        }

        private static int GetBaseXenotypeRank(string defName)
        {
            if (string.IsNullOrEmpty(defName))
            {
                return 999;
            }

            for (int i = 0; i < BaseXenotypeOrder.Length; i++)
            {
                if (string.Equals(defName, BaseXenotypeOrder[i], StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return 100;
        }

        private static string SafeXenotypeLabel(XenotypeDef xeno)
        {
            if (xeno == null)
            {
                return string.Empty;
            }

            string cap = xeno.LabelCap.ToString();
            if (!string.IsNullOrEmpty(cap))
            {
                return cap;
            }

            return xeno.defName != null ? xeno.defName : string.Empty;
        }

        private static GeneEntry BuildGeneEntry(GeneDef def, HashSet<GeneDef> ownedSet)
        {
            GeneEntry entry = new GeneEntry();
            entry.Def = def;
            entry.DefName = def.defName != null ? def.defName : string.Empty;

            string labelCap = def.LabelCap.ToString();
            if (string.IsNullOrEmpty(labelCap))
            {
                labelCap = !string.IsNullOrEmpty(def.label) ? def.label : entry.DefName;
            }
            entry.Label = labelCap;
            entry.Description = def.description != null ? def.description : string.Empty;
            entry.IsInheritanceGene = entry.DefName.StartsWith("INH_", StringComparison.OrdinalIgnoreCase);
            entry.Culture = DetectCulture(entry.DefName);
            entry.Category = DetectCategory(def);
            entry.Tier = DetectTier(def, entry.DefName);
            entry.IsOwnedInColony = ownedSet != null && ownedSet.Contains(def);
            entry.SearchBlob = BuildSearchBlob(entry);
            return entry;
        }

        private static CultureFilter DetectCulture(string defName)
        {
            if (string.IsNullOrEmpty(defName))
            {
                return CultureFilter.Other;
            }

            if (defName.IndexOf("Starmound", StringComparison.OrdinalIgnoreCase) >= 0) return CultureFilter.Starmound;
            if (defName.IndexOf("Irontree", StringComparison.OrdinalIgnoreCase) >= 0) return CultureFilter.Irontree;
            if (defName.IndexOf("Forge", StringComparison.OrdinalIgnoreCase) >= 0) return CultureFilter.Forge;
            if (defName.IndexOf("Whitecrown", StringComparison.OrdinalIgnoreCase) >= 0) return CultureFilter.Whitecrown;
            if (defName.IndexOf("Tidering", StringComparison.OrdinalIgnoreCase) >= 0) return CultureFilter.Tidering;
            if (defName.IndexOf("Skymark", StringComparison.OrdinalIgnoreCase) >= 0) return CultureFilter.Skymark;
            return CultureFilter.Other;
        }

        private static CategoryFilter DetectCategory(GeneDef def)
        {
            if (def == null || def.displayCategory == null || string.IsNullOrEmpty(def.displayCategory.defName))
            {
                return CategoryFilter.Other;
            }

            string catDef = def.displayCategory.defName;
            if (string.Equals(catDef, "INH_BodyFrame", StringComparison.OrdinalIgnoreCase)) return CategoryFilter.BodyFrame;
            if (string.Equals(catDef, "INH_Metabolism", StringComparison.OrdinalIgnoreCase)) return CategoryFilter.Metabolism;
            if (string.Equals(catDef, "INH_Sensory", StringComparison.OrdinalIgnoreCase)) return CategoryFilter.Sensory;
            if (string.Equals(catDef, "INH_LaborAndCombat", StringComparison.OrdinalIgnoreCase)) return CategoryFilter.LaborAndCombat;
            return CategoryFilter.Other;
        }

        private static TierFilter DetectTier(GeneDef def, string defName)
        {
            if (!string.IsNullOrEmpty(defName))
            {
                if (defName.StartsWith("INH_Appearance_", StringComparison.OrdinalIgnoreCase)
                    || defName.StartsWith("INH_HairColor_", StringComparison.OrdinalIgnoreCase))
                {
                    return TierFilter.AppearanceOrOther;
                }

                if (defName.EndsWith("_Base", StringComparison.OrdinalIgnoreCase))
                {
                    return TierFilter.Base;
                }

                if (defName.EndsWith("_Improved", StringComparison.OrdinalIgnoreCase)
                    || defName.EndsWith("_Advanced", StringComparison.OrdinalIgnoreCase)
                    || defName.EndsWith("_Specialized", StringComparison.OrdinalIgnoreCase))
                {
                    return TierFilter.ImprovedOrSpecialized;
                }
            }

            if (def != null)
            {
                if (def.biostatMet == 0)
                {
                    return TierFilter.Base;
                }

                if (def.biostatMet < 0)
                {
                    return TierFilter.ImprovedOrSpecialized;
                }
            }

            return TierFilter.AppearanceOrOther;
        }

        private static string BuildSearchBlob(GeneEntry entry)
        {
            StringBuilder sb = new StringBuilder(256);
            sb.Append(entry.Label).Append(' ');
            sb.Append(entry.DefName).Append(' ');
            sb.Append(entry.Description).Append(' ');
            sb.Append(GetCultureLabel(entry.Culture, true)).Append(' ');
            sb.Append(GetCultureLabel(entry.Culture, false)).Append(' ');
            sb.Append(GetCategoryLabel(entry.Category, true)).Append(' ');
            sb.Append(GetCategoryLabel(entry.Category, false)).Append(' ');

            if (entry.Def != null)
            {
                if (entry.Def.displayCategory != null)
                {
                    sb.Append(entry.Def.displayCategory.LabelCap.ToString()).Append(' ');
                    sb.Append(entry.Def.displayCategory.defName).Append(' ');
                }

                if (entry.Def.statOffsets != null)
                {
                    for (int i = 0; i < entry.Def.statOffsets.Count; i++)
                    {
                        StatModifier sm = entry.Def.statOffsets[i];
                        if (sm != null && sm.stat != null)
                        {
                            sb.Append(sm.stat.LabelCap.ToString()).Append(' ');
                            sb.Append(sm.stat.defName).Append(' ');
                        }
                    }
                }

                if (entry.Def.statFactors != null)
                {
                    for (int i = 0; i < entry.Def.statFactors.Count; i++)
                    {
                        StatModifier sm = entry.Def.statFactors[i];
                        if (sm != null && sm.stat != null)
                        {
                            sb.Append(sm.stat.LabelCap.ToString()).Append(' ');
                            sb.Append(sm.stat.defName).Append(' ');
                        }
                    }
                }

                if (entry.Def.exclusionTags != null)
                {
                    for (int i = 0; i < entry.Def.exclusionTags.Count; i++)
                    {
                        if (!string.IsNullOrEmpty(entry.Def.exclusionTags[i]))
                        {
                            sb.Append(entry.Def.exclusionTags[i]).Append(' ');
                        }
                    }
                }
            }

            return sb.ToString().ToLowerInvariant();
        }

        private void RebuildFilteredList()
        {
            var owned = CollectColonyOwnedGenes();
            totalOwnedCount = 0;
            foreach (var gene in allEntries)
            {
                gene.IsOwnedInColony = owned.Contains(gene.Def);
                if (gene.IsOwnedInColony) totalOwnedCount++;
            }
            filteredEntries.Clear();
            string queryLower = string.IsNullOrEmpty(searchQuery) ? string.Empty : searchQuery.Trim().ToLowerInvariant();

            for (int i = 0; i < allEntries.Count; i++)
            {
                GeneEntry entry = allEntries[i];
                if (onlyInheritanceGenes && !entry.IsInheritanceGene)
                {
                    continue;
                }

                if (onlyOwnedInColony && !entry.IsOwnedInColony)
                {
                    continue;
                }

                if (activeCulture != CultureFilter.All && entry.Culture != activeCulture)
                {
                    continue;
                }

                if (activeCategory != CategoryFilter.All && entry.Category != activeCategory)
                {
                    continue;
                }

                if (activeTier != TierFilter.All && entry.Tier != activeTier)
                {
                    continue;
                }

                if (queryLower.Length > 0 && entry.SearchBlob.IndexOf(queryLower, StringComparison.Ordinal) < 0)
                {
                    continue;
                }

                filteredEntries.Add(entry);
            }

            if (activeSort == SortMode.Culture)
            {
                filteredEntries.Sort(CompareByCulture);
            }
            else if (activeSort == SortMode.Name)
            {
                filteredEntries.Sort(CompareByName);
            }
            else if (activeSort == SortMode.Metabolism)
            {
                filteredEntries.Sort(CompareByMetabolism);
            }
            else
            {
                filteredEntries.Sort(CompareByComplexity);
            }

            if (!filteredEntries.Contains(selectedEntry)) selectedEntry = null;
            if (selectedEntry == null && filteredEntries.Count > 0)
            {
                selectedEntry = filteredEntries[0];
            }
        }

        private static int CompareByCulture(GeneEntry a, GeneEntry b)
        {
            int c = ((int)a.Culture).CompareTo((int)b.Culture);
            if (c != 0) return c;
            int cat = ((int)a.Category).CompareTo((int)b.Category);
            if (cat != 0) return cat;
            int tier = ((int)a.Tier).CompareTo((int)b.Tier);
            if (tier != 0) return tier;
            return string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase);
        }

        private static int CompareByName(GeneEntry a, GeneEntry b)
        {
            return string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase);
        }

        private static int CompareByMetabolism(GeneEntry a, GeneEntry b)
        {
            int metA = a.Def != null ? a.Def.biostatMet : 0;
            int metB = b.Def != null ? b.Def.biostatMet : 0;
            int cmp = metA.CompareTo(metB);
            if (cmp != 0) return cmp;
            return string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase);
        }

        private static int CompareByComplexity(GeneEntry a, GeneEntry b)
        {
            int cpxA = a.Def != null ? a.Def.biostatCpx : 0;
            int cpxB = b.Def != null ? b.Def.biostatCpx : 0;
            int cmp = cpxB.CompareTo(cpxA);
            if (cmp != 0) return cmp;
            return string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase);
        }

        private void RebuildBasketDiagnostics()
        {
            cachedConflicts.Clear();
            cachedMissingPrereqs.Clear();
            cachedStatAggregates.Clear();

            totalBasketMet = 0;
            totalBasketCpx = 0;
            totalBasketArc = 0;

            Dictionary<StatDef, float> offsetSums = new Dictionary<StatDef, float>();
            Dictionary<StatDef, float> factorProducts = new Dictionary<StatDef, float>();
            HashSet<GeneDef> missingPrereqSet = new HashSet<GeneDef>();

            for (int i = 0; i < basketEntries.Count; i++)
            {
                GeneEntry entry = basketEntries[i];
                if (entry == null || entry.Def == null)
                {
                    continue;
                }

                totalBasketMet += entry.Def.biostatMet;
                totalBasketCpx += entry.Def.biostatCpx;
                totalBasketArc += entry.Def.biostatArc;

                if (entry.Def.prerequisite != null && !basketDefSet.Contains(entry.Def.prerequisite))
                {
                    if (!missingPrereqSet.Contains(entry.Def.prerequisite))
                    {
                        missingPrereqSet.Add(entry.Def.prerequisite);
                        GeneEntry prereqEntry;
                        if (entryByDef.TryGetValue(entry.Def.prerequisite, out prereqEntry))
                        {
                            cachedMissingPrereqs.Add(prereqEntry);
                        }
                    }
                }

                if (entry.Def.statOffsets != null)
                {
                    for (int s = 0; s < entry.Def.statOffsets.Count; s++)
                    {
                        StatModifier sm = entry.Def.statOffsets[s];
                        if (sm == null || sm.stat == null)
                        {
                            continue;
                        }

                        float cur;
                        if (offsetSums.TryGetValue(sm.stat, out cur))
                        {
                            offsetSums[sm.stat] = cur + sm.value;
                        }
                        else
                        {
                            offsetSums.Add(sm.stat, sm.value);
                        }
                    }
                }

                if (entry.Def.statFactors != null)
                {
                    for (int s = 0; s < entry.Def.statFactors.Count; s++)
                    {
                        StatModifier sm = entry.Def.statFactors[s];
                        if (sm == null || sm.stat == null)
                        {
                            continue;
                        }

                        float cur;
                        if (factorProducts.TryGetValue(sm.stat, out cur))
                        {
                            factorProducts[sm.stat] = cur * sm.value;
                        }
                        else
                        {
                            factorProducts.Add(sm.stat, sm.value);
                        }
                    }
                }
            }

            // Detect exclusion tag conflicts between pairs in basket
            for (int i = 0; i < basketEntries.Count; i++)
            {
                GeneEntry a = basketEntries[i];
                if (a == null || a.Def == null || a.Def.exclusionTags == null || a.Def.exclusionTags.Count == 0)
                {
                    continue;
                }

                for (int j = i + 1; j < basketEntries.Count; j++)
                {
                    GeneEntry b = basketEntries[j];
                    if (b == null || b.Def == null || b.Def.exclusionTags == null || b.Def.exclusionTags.Count == 0)
                    {
                        continue;
                    }

                    for (int ti = 0; ti < a.Def.exclusionTags.Count; ti++)
                    {
                        string tag = a.Def.exclusionTags[ti];
                        if (string.IsNullOrEmpty(tag))
                        {
                            continue;
                        }

                        bool found = false;
                        for (int tj = 0; tj < b.Def.exclusionTags.Count; tj++)
                        {
                            if (string.Equals(tag, b.Def.exclusionTags[tj], StringComparison.OrdinalIgnoreCase))
                            {
                                found = true;
                                break;
                            }
                        }

                        if (found)
                        {
                            ConflictPair pair = new ConflictPair();
                            pair.First = a;
                            pair.Second = b;
                            pair.Tag = tag;
                            cachedConflicts.Add(pair);
                            break;
                        }
                    }
                }
            }

            foreach (KeyValuePair<StatDef, float> kvp in offsetSums)
            {
                if (Mathf.Abs(kvp.Value) >= 0.0001f)
                {
                    StatAggregate agg = new StatAggregate();
                    agg.Stat = kvp.Key;
                    agg.Value = kvp.Value;
                    agg.IsFactor = false;
                    cachedStatAggregates.Add(agg);
                }
            }

            foreach (KeyValuePair<StatDef, float> kvp in factorProducts)
            {
                if (Mathf.Abs(kvp.Value - 1f) >= 0.0001f)
                {
                    StatAggregate agg = new StatAggregate();
                    agg.Stat = kvp.Key;
                    agg.Value = kvp.Value;
                    agg.IsFactor = true;
                    cachedStatAggregates.Add(agg);
                }
            }

            cachedStatAggregates.Sort(CompareStatAggregates);
            totalFoodPercent = CalculateFoodConsumptionPercent(totalBasketMet);
        }

        private static int CompareStatAggregates(StatAggregate a, StatAggregate b)
        {
            float magA = a.IsFactor ? Mathf.Abs(a.Value - 1f) : Mathf.Abs(a.Value);
            float magB = b.IsFactor ? Mathf.Abs(b.Value - 1f) : Mathf.Abs(b.Value);
            int cmp = magB.CompareTo(magA);
            if (cmp != 0) return cmp;
            string nameA = a.Stat != null ? a.Stat.LabelCap.ToString() : string.Empty;
            string nameB = b.Stat != null ? b.Stat.LabelCap.ToString() : string.Empty;
            return string.Compare(nameA, nameB, StringComparison.OrdinalIgnoreCase);
        }

        private static int CalculateFoodConsumptionPercent(int metabolism)
        {
            int pct;
            if (metabolism < 0)
            {
                pct = 100 + ((-metabolism) * 25);
            }
            else if (metabolism > 0)
            {
                pct = 100 - (metabolism * 10);
            }
            else
            {
                pct = 100;
            }

            if (pct < 50) pct = 50;
            if (pct > 225) pct = 225;
            return pct;
        }

        private void DrawHeaderAndFilters(Rect rect)
        {
            Widgets.DrawBoxSolid(rect, BgPanel);
            DrawBorder(rect, BorderSubtle);

            Rect inner = rect.ContractedBy(8f);
            float y = inner.y;

            // Row 0: Title + Statistics Summary
            Rect titleRow = new Rect(inner.x, y, inner.width, 28f);
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = ColorStarmound;
            WindowUi.Label(
                new Rect(titleRow.x, titleRow.y, titleRow.width * 0.52f - 6f, titleRow.height),
                T("遺伝子とゼノタイプ", "Inheritance gene guide & Xenotype Bench"));

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = TextMuted;
            string summaryText = T(
                string.Format("表示中 {0} / 全 {1} 件 ｜ 拠点取得済み {2} 件", filteredEntries.Count, allEntries.Count, totalOwnedCount),
                string.Format("Showing {0} / {1} Total | Colony Owned {2}", filteredEntries.Count, allEntries.Count, totalOwnedCount));
            WindowUi.Label(
                new Rect(titleRow.x + titleRow.width * 0.52f, titleRow.y, titleRow.width * 0.48f, titleRow.height),
                summaryText);
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            y += 30f;

            // Row 1: 7 Culture Tabs + Search Field + Clear Button
            float searchAreaWidth = Mathf.Clamp(inner.width * 0.30f, 220f, 330f);
            float cultureAreaWidth = inner.width - searchAreaWidth - 10f;
            float cultureBtnW = Mathf.Floor((cultureAreaWidth - (6f * 4f)) / 7f);

            CultureFilter[] cultureTabs = new CultureFilter[]
            {
                CultureFilter.All,
                CultureFilter.Starmound,
                CultureFilter.Irontree,
                CultureFilter.Forge,
                CultureFilter.Whitecrown,
                CultureFilter.Tidering,
                CultureFilter.Skymark
            };

            float cx = inner.x;
            for (int i = 0; i < cultureTabs.Length; i++)
            {
                CultureFilter cf = cultureTabs[i];
                Rect btnRect = new Rect(cx, y, cultureBtnW, 26f);
                bool selected = activeCulture == cf;
                Color accent = cf == CultureFilter.All ? ColorInfo : GetCultureColor(cf);
                if (DrawTabButton(btnRect, GetCultureLabel(cf, IsJapanese()), selected, accent))
                {
                    activeCulture = cf;
                    listScrollPos = Vector2.zero;
                    filterDirty = true;
                }
                cx += cultureBtnW + 4f;
            }

            float searchX = inner.xMax - searchAreaWidth;
            Rect searchRect = new Rect(searchX, y, searchAreaWidth - 30f, 26f);
            string newQuery = Widgets.TextField(searchRect, searchQuery);
            if (!string.Equals(newQuery, searchQuery, StringComparison.Ordinal))
            {
                searchQuery = newQuery;
                listScrollPos = Vector2.zero;
                filterDirty = true;
            }

            if (string.IsNullOrEmpty(searchQuery))
            {
                GUI.color = new Color(0.65f, 0.68f, 0.74f, 0.65f);
                Text.Anchor = TextAnchor.MiddleLeft;
                WindowUi.Label(
                    new Rect(searchRect.x + 6f, searchRect.y, searchRect.width - 10f, searchRect.height),
                    T("検索 (名前・能力・説明)...", "Search (name, stat, desc)..."));
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }

            Rect clearBtnRect = new Rect(searchRect.xMax + 4f, y, 26f, 26f);
            if (DrawFlatButton(clearBtnRect, "×", false, ColorBad))
            {
                if (!string.IsNullOrEmpty(searchQuery))
                {
                    searchQuery = string.Empty;
                    listScrollPos = Vector2.zero;
                    filterDirty = true;
                }
            }

            y += 30f;

            // Row 2: Category Filters + Tier Filters
            float catX = inner.x;
            CategoryFilter[] catTabs = new CategoryFilter[]
            {
                CategoryFilter.All,
                CategoryFilter.BodyFrame,
                CategoryFilter.Metabolism,
                CategoryFilter.Sensory,
                CategoryFilter.LaborAndCombat
            };

            float catWidth = 82f;
            for (int i = 0; i < catTabs.Length; i++)
            {
                CategoryFilter cat = catTabs[i];
                float w = cat == CategoryFilter.LaborAndCombat ? 104f : catWidth;
                Rect btnRect = new Rect(catX, y, w, 24f);
                string label = cat == CategoryFilter.All
                    ? T("全分野", "All Cats")
                    : GetCategoryShortLabel(cat, IsJapanese());
                if (DrawTabButton(btnRect, label, activeCategory == cat, ColorInfo))
                {
                    activeCategory = cat;
                    listScrollPos = Vector2.zero;
                    filterDirty = true;
                }
                catX += w + 4f;
            }

            catX += 10f;
            TierFilter[] tierTabs = new TierFilter[]
            {
                TierFilter.All,
                TierFilter.Base,
                TierFilter.ImprovedOrSpecialized,
                TierFilter.AppearanceOrOther
            };

            for (int i = 0; i < tierTabs.Length; i++)
            {
                TierFilter tf = tierTabs[i];
                float w = tf == TierFilter.ImprovedOrSpecialized ? 132f : (tf == TierFilter.Base ? 98f : (tf == TierFilter.AppearanceOrOther ? 104f : 76f));
                if (catX + w > inner.xMax)
                {
                    w = Mathf.Max(60f, inner.xMax - catX);
                }
                Rect btnRect = new Rect(catX, y, w, 24f);
                if (DrawTabButton(btnRect, GetTierLabel(tf, IsJapanese()), activeTier == tf, ColorStarmound))
                {
                    activeTier = tf;
                    listScrollPos = Vector2.zero;
                    filterDirty = true;
                }
                catX += w + 4f;
            }

            y += 27f;

            // Row 3: Ownership / INH_ Checkboxes + Sort Buttons
            bool prevOwned = onlyOwnedInColony;
            Rect ownedCheckRect = new Rect(inner.x, y, 185f, 22f);
            Widgets.CheckboxLabeled(ownedCheckRect, T("拠点で取得済みのみ", "Colony Owned Only"), ref onlyOwnedInColony);
            if (onlyOwnedInColony != prevOwned)
            {
                listScrollPos = Vector2.zero;
                filterDirty = true;
            }

            bool prevInh = onlyInheritanceGenes;
            Rect inhCheckRect = new Rect(ownedCheckRect.xMax + 14f, y, 195f, 22f);
            Widgets.CheckboxLabeled(inhCheckRect, T("継承圏のみ", "Inheritance (INH_) Only"), ref onlyInheritanceGenes);
            if (onlyInheritanceGenes != prevInh)
            {
                listScrollPos = Vector2.zero;
                filterDirty = true;
            }

            SortMode[] sortModes = new SortMode[]
            {
                SortMode.Culture,
                SortMode.Name,
                SortMode.Metabolism,
                SortMode.Complexity
            };

            float sortBtnW = 76f;
            float totalSortW = (sortBtnW * sortModes.Length) + (4f * (sortModes.Length - 1));
            float sx = inner.xMax - totalSortW;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = TextMuted;
            WindowUi.Label(new Rect(sx - 68f, y, 62f, 22f), T("並び順:", "Sort:"));
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;

            for (int i = 0; i < sortModes.Length; i++)
            {
                SortMode sm = sortModes[i];
                Rect sbRect = new Rect(sx, y, sortBtnW, 22f);
                if (DrawTabButton(sbRect, GetSortLabel(sm, IsJapanese()), activeSort == sm, ColorInfo))
                {
                    activeSort = sm;
                    listScrollPos = Vector2.zero;
                    filterDirty = true;
                }
                sx += sortBtnW + 4f;
            }

            Text.Font = GameFont.Small;
        }

        private void DrawGeneListPane(Rect rect)
        {
            Widgets.DrawBoxSolid(rect, BgPanel);
            DrawBorder(rect, BorderSubtle);

            Rect inner = rect.ContractedBy(6f);

            if (filteredEntries.Count == 0)
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = TextMuted;
                WindowUi.Label(inner, T("条件に一致する遺伝子がありません。", "No genes match the current filters."));
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
                return;
            }

            float contentHeight = filteredEntries.Count * RowHeight;
            Rect viewRect = new Rect(0f, 0f, Mathf.Max(100f, inner.width - 16f), Mathf.Max(inner.height, contentHeight));

            WindowUi.BeginScrollView(inner, ref listScrollPos, viewRect, true);
            try
            {
                int firstIndex = Mathf.Max(0, Mathf.FloorToInt(listScrollPos.y / RowHeight) - 1);
                int lastIndex = Mathf.Min(
                    filteredEntries.Count - 1,
                    Mathf.CeilToInt((listScrollPos.y + inner.height) / RowHeight) + 1);

                for (int i = firstIndex; i <= lastIndex; i++)
                {
                    GeneEntry entry = filteredEntries[i];
                    Rect rowRect = new Rect(0f, i * RowHeight, viewRect.width, RowHeight - 2f);
                    DrawGeneListRow(rowRect, entry, i);
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawGeneListRow(Rect rowRect, GeneEntry entry, int index)
        {
            bool isSelected = selectedEntry == entry;
            bool isInBasket = entry.Def != null && basketDefSet.Contains(entry.Def);
            Color cultureColor = GetCultureColor(entry.Culture);

            if (isSelected)
            {
                Widgets.DrawBoxSolid(rowRect, BgRowSelected);
            }
            else
            {
                Widgets.DrawBoxSolid(rowRect, (index % 2 == 0) ? BgRowEven : BgRowOdd);
            }

            Widgets.DrawHighlightIfMouseover(rowRect);

            // Left culture accent strip
            Widgets.DrawBoxSolid(new Rect(rowRect.x, rowRect.y, 3f, rowRect.height), cultureColor);

            // Right basket toggle button (processed before row click)
            Rect toggleBtnRect = new Rect(rowRect.xMax - 32f, rowRect.y + 8f, 28f, 28f);
            bool toggleClicked = DrawFlatButton(
                toggleBtnRect,
                isInBasket ? "✓" : "+",
                isInBasket,
                isInBasket ? ColorGood : ColorInfo);
            if (toggleClicked)
            {
                ToggleBasket(entry);
            }

            // Metabolism badge
            int met = entry.Def != null ? entry.Def.biostatMet : 0;
            Rect metRect = new Rect(toggleBtnRect.x - 42f, rowRect.y + 10f, 38f, 24f);
            DrawMetBadge(metRect, met);

            // Clickable main row area (excludes right toggle button)
            Rect clickRect = new Rect(rowRect.x, rowRect.y, toggleBtnRect.x - rowRect.x - 2f, rowRect.height);
            if (Widgets.ButtonInvisible(clickRect, true))
            {
                selectedEntry = entry;
                detailScrollPos = Vector2.zero;
            }

            // Gene Icon (34x34)
            Rect iconBg = new Rect(rowRect.x + 8f, rowRect.y + 5f, 34f, 34f);
            DrawGeneIcon(iconBg, entry.Def);

            // Middle text column
            float textX = iconBg.xMax + 8f;
            float textW = Mathf.Max(40f, metRect.x - textX - 6f);

            // Top line: Gene Name + Owned Badge
            float ownedBadgeW = entry.IsOwnedInColony ? 54f : 0f;
            Rect nameRect = new Rect(textX, rowRect.y + 3f, Mathf.Max(30f, textW - ownedBadgeW), 20f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = isSelected ? Color.white : new Color(0.93f, 0.95f, 0.98f, 1f);
            WindowUi.Label(nameRect, entry.Label);

            if (entry.IsOwnedInColony)
            {
                Rect ownedRect = new Rect(textX + textW - 52f, rowRect.y + 4f, 52f, 17f);
                DrawPill(ownedRect, T("取得済", "Owned"), new Color(0.14f, 0.34f, 0.20f, 0.95f), ColorGood);
            }

            // Bottom line: Culture + Category
            Rect subRect = new Rect(textX, rowRect.y + 23f, textW, 18f);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;

            string cultureText = GetCultureLabel(entry.Culture, IsJapanese());
            string catText = GetCategoryLabel(entry.Category, IsJapanese());
            float cultureW = Mathf.Min(70f, Text.CalcSize(cultureText).x + 4f);

            GUI.color = cultureColor;
            WindowUi.Label(new Rect(subRect.x, subRect.y, cultureW, subRect.height), cultureText);

            GUI.color = TextMuted;
            WindowUi.Label(
                new Rect(subRect.x + cultureW, subRect.y, Mathf.Max(10f, subRect.width - cultureW), subRect.height),
                " ・ " + catText);

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
        }

        private void DrawGeneDetailPane(Rect rect)
        {
            Widgets.DrawBoxSolid(rect, BgPanel);
            DrawBorder(rect, BorderSubtle);

            Rect inner = rect.ContractedBy(10f);

            if (selectedEntry == null || selectedEntry.Def == null)
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = TextMuted;
                WindowUi.Label(inner, T("左のリストから遺伝子を選択してください。", "Select a gene from the list on the left."));
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
                return;
            }

            float footerH = 36f;
            Rect scrollOuter = new Rect(inner.x, inner.y, inner.width, Mathf.Max(80f, inner.height - footerH - 8f));
            Rect footerRect = new Rect(inner.x, scrollOuter.yMax + 8f, inner.width, footerH);

            float viewW = Mathf.Max(120f, scrollOuter.width - 16f);
            Rect viewRect = new Rect(0f, 0f, viewW, Mathf.Max(scrollOuter.height, detailContentHeight));

            WindowUi.BeginScrollView(scrollOuter, ref detailScrollPos, viewRect, true);
            try
            {
                float y = 0f;
                GeneEntry entry = selectedEntry;
                GeneDef def = entry.Def;

                // 1. Header Card
                float headerCardH = 88f;
                Rect headerCard = new Rect(0f, y, viewW, headerCardH);
                Widgets.DrawBoxSolid(headerCard, BgCard);
                DrawBorder(headerCard, GetCultureColor(entry.Culture));

                Rect bigIconRect = new Rect(headerCard.x + 12f, headerCard.y + 16f, 56f, 56f);
                DrawGeneIcon(bigIconRect, def);

                float infoX = bigIconRect.xMax + 12f;
                float infoW = Mathf.Max(60f, headerCard.xMax - infoX - 10f);

                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
                WindowUi.Label(new Rect(infoX, headerCard.y + 8f, infoW, 28f), entry.Label);

                Text.Font = GameFont.Tiny;
                GUI.color = TextMuted;
                WindowUi.Label(new Rect(infoX, headerCard.y + 37f, infoW, 18f), GetTierLabel(entry.Tier, IsJapanese()));

                // Culture / Category / Ownership pills
                float pillX = infoX;
                float pillY = headerCard.y + 58f;
                string cLabel = GetCultureLabel(entry.Culture, IsJapanese());
                float cW = Mathf.Min(90f, Text.CalcSize(cLabel).x + 14f);
                DrawPill(new Rect(pillX, pillY, cW, 20f), cLabel, new Color(0.18f, 0.20f, 0.26f, 0.95f), GetCultureColor(entry.Culture));
                pillX += cW + 5f;

                string catLabel = GetCategoryLabel(entry.Category, IsJapanese());
                float catW = Mathf.Min(110f, Text.CalcSize(catLabel).x + 14f);
                DrawPill(new Rect(pillX, pillY, catW, 20f), catLabel, new Color(0.18f, 0.20f, 0.26f, 0.95f), ColorInfo);
                pillX += catW + 5f;

                if (entry.IsOwnedInColony)
                {
                    string ownTxt = T("✓ 拠点取得済", "✓ Owned");
                    float ownW = Mathf.Min(92f, Text.CalcSize(ownTxt).x + 12f);
                    if (pillX + ownW <= headerCard.xMax - 6f)
                    {
                        DrawPill(new Rect(pillX, pillY, ownW, 20f), ownTxt, new Color(0.14f, 0.34f, 0.20f, 0.95f), ColorGood);
                    }
                }

                y += headerCardH + 8f;

                // Biostats Row
                Rect bioRow = new Rect(0f, y, viewW, 26f);
                Widgets.DrawBoxSolid(bioRow, BgCard);
                DrawBorder(bioRow, BorderSubtle);

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                float bx = bioRow.x + 10f;

                GUI.color = GetMetColor(def.biostatMet);
                string metStr = T("代謝: ", "Met: ") + FormatSignedInt(def.biostatMet);
                WindowUi.Label(new Rect(bx, bioRow.y, 92f, bioRow.height), metStr);
                bx += 96f;

                GUI.color = ColorInfo;
                string cpxStr = T("複雑度: ", "Cpx: ") + def.biostatCpx.ToString();
                WindowUi.Label(new Rect(bx, bioRow.y, 96f, bioRow.height), cpxStr);
                bx += 100f;

                if (def.biostatArc > 0)
                {
                    GUI.color = ColorStarmound;
                    string arcStr = T("アーキテクト: ", "Arc: ") + def.biostatArc.ToString();
                    WindowUi.Label(new Rect(bx, bioRow.y, 110f, bioRow.height), arcStr);
                }

                GUI.color = Color.white;
                Text.Anchor = TextAnchor.UpperLeft;
                y += 34f;

                // 2. Description Box
                y = DrawSectionHeader(0f, y, viewW, T("説明", "Description"));
                Text.Font = GameFont.Small;
                string desc = string.IsNullOrEmpty(entry.Description)
                    ? T("（説明文なし）", "(No description)")
                    : entry.Description;
                float descTextH = Text.CalcHeight(desc, viewW - 18f);
                Rect descBox = new Rect(0f, y, viewW, descTextH + 16f);
                Widgets.DrawBoxSolid(descBox, BgCard);
                DrawBorder(descBox, BorderSubtle);
                GUI.color = new Color(0.90f, 0.92f, 0.96f, 1f);
                WindowUi.Label(new Rect(descBox.x + 9f, descBox.y + 8f, viewW - 18f, descTextH + 4f), desc);
                GUI.color = Color.white;
                y += descBox.height + 10f;

                // 3. Strengths vs Trade-offs
                y = DrawSectionHeader(0f, y, viewW, T("強み vs 運用上の代償", "Strengths vs Operational Trade-offs"));
                y = DrawStatBreakdown(0f, y, viewW, def);
                y += 10f;

                // 4. Prerequisite & Upgrade Chain
                y = DrawSectionHeader(0f, y, viewW, T("前提遺伝子＆上位系統チェーン", "Prerequisites & Upgrade Chain"));
                y = DrawPrerequisiteChain(0f, y, viewW, entry);
                y += 10f;

                // 5. Exclusion Tags & Incompatible Genes
                y = DrawSectionHeader(0f, y, viewW, Prefs.DevMode
                ? T("排他タグと併用できない遺伝子", "Exclusion Tags & Incompatible Genes")
                : T("併用できない遺伝子", "Incompatible Genes"));
                y = DrawExclusionSection(0f, y, viewW, entry);
                y += 12f;

                detailContentHeight = y;
            }
            finally
            {
                Widgets.EndScrollView();
            }

            // Pinned Bottom Action Button
            bool inBasket = basketDefSet.Contains(selectedEntry.Def);
            string actionLabel = inBasket
                ? T("試作バスケットから削除", "Remove from Prototype Basket")
                : T("試作バスケットに追加", "Add to Prototype Basket");
            if (DrawFlatButton(footerRect, actionLabel, inBasket, inBasket ? ColorBad : ColorGood))
            {
                ToggleBasket(selectedEntry);
            }
        }

        private float DrawStatBreakdown(float x, float y, float width, GeneDef def)
        {
            List<StatModifier> offsets = def.statOffsets;
            List<StatModifier> factors = def.statFactors;

            int count = (offsets != null ? offsets.Count : 0) + (factors != null ? factors.Count : 0);
            if (count == 0)
            {
                Text.Font = GameFont.Small;
                GUI.color = TextMuted;
                WindowUi.Label(new Rect(x + 4f, y, width - 8f, 22f), T("能力値の直接補正はありません。", "No direct stat modifiers."));
                GUI.color = Color.white;
                return y + 24f;
            }

            float startY = y;
            float innerY = y + 6f;
            float rowH = 22f;
            float boxH = (count * rowH) + 12f;
            Rect boxRect = new Rect(x, startY, width, boxH);
            Widgets.DrawBoxSolid(boxRect, BgCard);
            DrawBorder(boxRect, BorderSubtle);

            Text.Font = GameFont.Small;

            if (offsets != null)
            {
                for (int i = 0; i < offsets.Count; i++)
                {
                    StatModifier sm = offsets[i];
                    if (sm == null || sm.stat == null)
                    {
                        continue;
                    }

                    bool favorable = IsStatChangeFavorable(sm.stat, sm.value, false);
                    string valText = sm.stat.ValueToString(sm.value, ToStringNumberSense.Offset);
                    DrawStatRow(new Rect(x + 8f, innerY, width - 16f, rowH), sm.stat.LabelCap.ToString(), valText, favorable);
                    innerY += rowH;
                }
            }

            if (factors != null)
            {
                for (int i = 0; i < factors.Count; i++)
                {
                    StatModifier sm = factors[i];
                    if (sm == null || sm.stat == null)
                    {
                        continue;
                    }

                    bool favorable = IsStatChangeFavorable(sm.stat, sm.value, true);
                    string valText = sm.stat.ValueToString(sm.value, ToStringNumberSense.Factor);
                    DrawStatRow(new Rect(x + 8f, innerY, width - 16f, rowH), sm.stat.LabelCap.ToString(), valText, favorable);
                    innerY += rowH;
                }
            }

            return startY + boxH;
        }

        private static void DrawStatRow(Rect rect, string statLabel, string valueLabel, bool favorable)
        {
            Color c = favorable ? ColorGood : ColorBad;
            string prefix = favorable ? T("▲ 強み  ", "▲ Pro   ") : T("▼ 代償  ", "▼ Con   ");

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = c;
            WindowUi.Label(new Rect(rect.x, rect.y, 58f, rect.height), prefix);

            Text.Font = GameFont.Small;
            GUI.color = new Color(0.92f, 0.94f, 0.97f, 1f);
            float labelW = Mathf.Max(40f, rect.width - 144f);
            WindowUi.Label(new Rect(rect.x + 60f, rect.y, labelW, rect.height), statLabel);

            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = c;
            WindowUi.Label(new Rect(rect.xMax - 82f, rect.y, 82f, rect.height), valueLabel);

            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
        }

        private float DrawPrerequisiteChain(float x, float y, float width, GeneEntry entry)
        {
            bool hasPrereq = entry.Def != null && entry.Def.prerequisite != null;
            bool hasDependents = entry.Dependents.Count > 0;

            if (!hasPrereq && !hasDependents)
            {
                Text.Font = GameFont.Small;
                GUI.color = TextMuted;
                WindowUi.Label(new Rect(x + 4f, y, width - 8f, 22f), T("前提・上位系統の依存関係はありません。", "No prerequisite or upgrade chain links."));
                GUI.color = Color.white;
                return y + 24f;
            }

            if (hasPrereq)
            {
                GeneEntry prereqEntry;
                string prereqName = entry.Def.prerequisite.LabelCap.ToString();
                if (string.IsNullOrEmpty(prereqName))
                {
                    prereqName = entry.Def.prerequisite.defName;
                }

                Rect btnRect = new Rect(x, y, width, 26f);
                string btnText = T("前提遺伝子へ移動: ", "Go to Prerequisite: ") + prereqName + " →";
                if (DrawFlatButton(btnRect, btnText, false, ColorWarn))
                {
                    if (entryByDef.TryGetValue(entry.Def.prerequisite, out prereqEntry))
                    {
                        JumpToGene(prereqEntry);
                    }
                }
                y += 30f;
            }

            if (hasDependents)
            {
                Text.Font = GameFont.Tiny;
                GUI.color = TextMuted;
                WindowUi.Label(new Rect(x + 2f, y, width - 4f, 18f), T("この遺伝子を前提とする上位遺伝子:", "Upgrades requiring this gene:"));
                GUI.color = Color.white;
                y += 20f;

                for (int i = 0; i < entry.Dependents.Count; i++)
                {
                    GeneEntry dep = entry.Dependents[i];
                    Rect btnRect = new Rect(x, y, width, 24f);
                    if (DrawFlatButton(btnRect, "↳ " + dep.Label + " →", false, ColorInfo))
                    {
                        JumpToGene(dep);
                    }
                    y += 27f;
                }
            }

            return y;
        }

        private static string ConflictMessage(ConflictPair pair)
        {
            string text = string.Format(T("「{0}」と「{1}」は併用できません。どちらかを外してください。",
                "{0} and {1} cannot be combined. Remove one of them."), pair.First.Label, pair.Second.Label);
            return Prefs.DevMode ? text + " [" + pair.Tag + "]" : text;
        }

        private float DrawExclusionSection(float x, float y, float width, GeneEntry entry)
        {
            List<string> tags = entry.Def != null ? entry.Def.exclusionTags : null;
            if (tags == null || tags.Count == 0)
            {
                Text.Font = GameFont.Small;
                GUI.color = TextMuted;
                WindowUi.Label(new Rect(x + 4f, y, width - 8f, 22f), T("ほかの遺伝子と併用できます。", "No incompatible genes."));
                GUI.color = Color.white;
                return y + 24f;
            }

            if (Prefs.DevMode)
                y = DrawDebugTags(x, y, width, tags);

            return DrawIncompatibleGenes(x, y, width, entry, tags);
        }

        private static float DrawDebugTags(float x, float y, float width, List<string> tags)
        {
            Text.Font = GameFont.Tiny;
            float px = x;
            float py = y;
            for (int i = 0; i < tags.Count; i++)
            {
                string tag = tags[i];
                if (string.IsNullOrEmpty(tag))
                {
                    continue;
                }

                float pw = Mathf.Min(width, Text.CalcSize(tag).x + 16f);
                if (px + pw > x + width && px > x)
                {
                    px = x;
                    py += 23f;
                }

                DrawPill(new Rect(px, py, pw, 20f), tag, new Color(0.32f, 0.18f, 0.18f, 0.95f), ColorBad);
                px += pw + 5f;
            }

            return py + 26f;
        }

        private float DrawIncompatibleGenes(float x, float y, float width, GeneEntry entry, List<string> tags)
        {
            // Collect incompatible genes sharing any tag (max 10 displayed)
            List<GeneEntry> incompatible = new List<GeneEntry>();
            for (int i = 0; i < tags.Count; i++)
            {
                string tag = tags[i];
                List<GeneEntry> shared;
                if (!string.IsNullOrEmpty(tag) && entriesByExclusionTag.TryGetValue(tag, out shared))
                {
                    for (int j = 0; j < shared.Count; j++)
                    {
                        GeneEntry other = shared[j];
                        if (other != entry && !incompatible.Contains(other))
                        {
                            incompatible.Add(other);
                        }
                    }
                }
            }

            if (incompatible.Count == 0)
            {
                Text.Font = GameFont.Small;
                GUI.color = TextMuted;
                WindowUi.Label(new Rect(x + 4f, y, width - 8f, 22f), T("該当する遺伝子はありません。", "No incompatible genes found."));
                GUI.color = Color.white;
                return y + 24f;
            }

            incompatible.Sort(CompareByName);
            int displayCount = Mathf.Min(10, incompatible.Count);

            Text.Font = GameFont.Tiny;
            GUI.color = TextMuted;
            WindowUi.Label(
                new Rect(x + 2f, y, width - 4f, 18f),
                T(
                    string.Format("同時発現不可の遺伝子（{0} 件中 {1} 件表示）:", incompatible.Count, displayCount),
                    string.Format("Incompatible genes (showing {1} of {0}):", incompatible.Count, displayCount)));
            GUI.color = Color.white;
            y += 20f;

            for (int i = 0; i < displayCount; i++)
            {
                GeneEntry other = incompatible[i];
                Rect btnRect = new Rect(x, y, width, 24f);
                string btnLabel = other.Label + " (" + GetCultureLabel(other.Culture, IsJapanese()) + ") →";
                if (DrawFlatButton(btnRect, btnLabel, false, ColorBad))
                {
                    JumpToGene(other);
                }
                y += 27f;
            }

            if (incompatible.Count > displayCount)
            {
                Text.Font = GameFont.Tiny;
                GUI.color = TextMuted;
                WindowUi.Label(
                    new Rect(x + 4f, y, width - 8f, 18f),
                    T(
                        string.Format("ほか {0} 件の排他遺伝子があります。", incompatible.Count - displayCount),
                        string.Format("+{0} more incompatible genes.", incompatible.Count - displayCount)));
                GUI.color = Color.white;
                y += 20f;
            }

            Text.Font = GameFont.Small;
            return y;
        }

        private void DrawXenotypePrototypePane(Rect rect)
        {
            Widgets.DrawBoxSolid(rect, BgPanel);
            DrawBorder(rect, BorderSubtle);

            Rect inner = rect.ContractedBy(10f);
            float y = inner.y;

            // 1. Header + Preset Dropdown Button
            Rect topRow = new Rect(inner.x, y, inner.width, 28f);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = ColorStarmound;
            WindowUi.Label(
                new Rect(topRow.x, topRow.y, topRow.width - 134f, topRow.height),
                T(
                    string.Format("ゼノタイプ試作 ({0})", basketEntries.Count),
                    string.Format("Xenotype Bench ({0})", basketEntries.Count)));
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;

            Rect presetBtn = new Rect(topRow.xMax - 130f, topRow.y, 130f, 26f);
            if (DrawFlatButton(presetBtn, T("プリセット読込 ▼", "Load Preset ▼"), false, ColorStarmound))
            {
                OpenXenotypePresetMenu();
            }

            y += 34f;

            // 2. Real-time Metabolism & Food Multiplier Gauge Card
            float gaugeH = 74f;
            Rect gaugeCard = new Rect(inner.x, y, inner.width, gaugeH);
            DrawMetabolismGauge(gaugeCard);
            y += gaugeH + 8f;

            // 3. Scrollable Diagnostics + Aggregated Stats + Basket List
            float footerH = 34f;
            Rect scrollOuter = new Rect(inner.x, y, inner.width, Mathf.Max(80f, inner.yMax - y - footerH - 8f));
            Rect footerRect = new Rect(inner.x, scrollOuter.yMax + 8f, inner.width, footerH);

            float viewW = Mathf.Max(120f, scrollOuter.width - 16f);
            Rect viewRect = new Rect(0f, 0f, viewW, Mathf.Max(scrollOuter.height, basketContentHeight));

            WindowUi.BeginScrollView(scrollOuter, ref basketScrollPos, viewRect, true);
            try
            {
                float sy = 0f;

                // Diagnostics Panel
                sy = DrawSectionHeader(0f, sy, viewW, T("矛盾・前提診断", "Conflict & Prerequisite Check"));
                sy = DrawBasketDiagnostics(0f, sy, viewW);
                sy += 10f;

                // Aggregated Stat Summary
                sy = DrawSectionHeader(0f, sy, viewW, T("合算ステータス変化", "Aggregated Stat Changes"));
                sy = DrawAggregatedStats(0f, sy, viewW);
                sy += 10f;

                // Basket Gene List
                sy = DrawSectionHeader(0f, sy, viewW, T("試作バスケット内遺伝子", "Genes in Prototype Basket"));
                sy = DrawBasketGeneList(0f, sy, viewW);
                sy += 10f;

                basketContentHeight = sy;
            }
            finally
            {
                Widgets.EndScrollView();
            }

            // 4. Footer Actions: Clear All + Copy Memo
            float clearW = Mathf.Floor((footerRect.width - 8f) * 0.40f);
            Rect clearBtn = new Rect(footerRect.x, footerRect.y, clearW, footerRect.height);
            Rect copyBtn = new Rect(clearBtn.xMax + 8f, footerRect.y, footerRect.width - clearW - 8f, footerRect.height);

            if (DrawFlatButton(clearBtn, T("全クリア", "Clear All"), false, ColorBad))
            {
                ClearBasket();
            }

            if (DrawFlatButton(copyBtn, T("構成メモをコピー", "Copy Build Memo"), false, ColorInfo))
            {
                CopyBasketMemoToClipboard();
            }
        }

        private void DrawMetabolismGauge(Rect cardRect)
        {
            Widgets.DrawBoxSolid(cardRect, BgCard);
            DrawBorder(cardRect, BorderSubtle);

            Rect inner = cardRect.ContractedBy(8f);
            Color statusColor = GetMetStatusColor(totalBasketMet);
            string statusLabel = GetMetStatusLabel(totalBasketMet, IsJapanese());

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = statusColor;
            string line1 = T(
                string.Format("代謝合計: {0} ｜ 食料消費: {1}%（{2}）", FormatSignedInt(totalBasketMet), totalFoodPercent, statusLabel),
                string.Format("Met: {0} | Food: {1}% ({2})", FormatSignedInt(totalBasketMet), totalFoodPercent, statusLabel));
            WindowUi.Label(new Rect(inner.x, inner.y, inner.width, 20f), line1);

            Text.Font = GameFont.Tiny;
            GUI.color = TextMuted;
            string line2 = T(
                string.Format("複雑度合計: {0}{1}", totalBasketCpx, totalBasketArc > 0 ? (" ｜ アーキテクト: " + totalBasketArc.ToString()) : string.Empty),
                string.Format("Total Complexity: {0}{1}", totalBasketCpx, totalBasketArc > 0 ? (" | Archites: " + totalBasketArc.ToString()) : string.Empty));
            WindowUi.Label(new Rect(inner.x, inner.y + 21f, inner.width, 16f), line2);

            // Custom bar (50% .. 225% mapped to 0.0 .. 1.0)
            Rect barBg = new Rect(inner.x, inner.y + 41f, inner.width, 14f);
            Widgets.DrawBoxSolid(barBg, new Color(0.08f, 0.09f, 0.11f, 1f));
            float fillRatio = Mathf.Clamp01((totalFoodPercent - 50f) / 175f);
            Rect barFill = new Rect(barBg.x + 1f, barBg.y + 1f, Mathf.Max(2f, (barBg.width - 2f) * fillRatio), barBg.height - 2f);
            Widgets.DrawBoxSolid(barFill, statusColor);

            // 100% baseline marker
            float baseMarkerX = barBg.x + (barBg.width * ((100f - 50f) / 175f));
            Widgets.DrawBoxSolid(new Rect(baseMarkerX, barBg.y, 2f, barBg.height), Color.white);
            DrawBorder(barBg, BorderSubtle);

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
        }

        private float DrawBasketDiagnostics(float x, float y, float width)
        {
            if (basketEntries.Count == 0)
            {
                Rect emptyBox = new Rect(x, y, width, 34f);
                Widgets.DrawBoxSolid(emptyBox, BgCard);
                DrawBorder(emptyBox, BorderSubtle);
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = TextMuted;
                WindowUi.Label(
                    emptyBox.ContractedBy(8f, 4f),
                    T("左の[+]またはプリセットから遺伝子を追加すると自動診断します。", "Add genes with [+] or Load Preset to run live diagnostics."));
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                return y + 38f;
            }

            if (totalBasketMet < -5)
            {
                WindowUi.Label(new Rect(x, y, width, 34f), T("代謝が低すぎます。設計には−5以上が必要です。", "Design requires metabolism of at least -5."));
                y += 38f;
            }
            else if (cachedConflicts.Count == 0 && cachedMissingPrereqs.Count == 0)
            {
                Rect okBox = new Rect(x, y, width, 34f);
                Widgets.DrawBoxSolid(okBox, new Color(0.11f, 0.25f, 0.16f, 0.95f));
                DrawBorder(okBox, ColorGood);
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = ColorGood;
                WindowUi.Label(
                    okBox.ContractedBy(8f, 4f),
                    T("✓ 矛盾なし・このままゼノタイプ設計可能です", "✓ No conflicts — ready for xenotype design"));
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
                return y + 38f;
            }

            // Red Warning: Exclusion Tag Conflicts
            for (int i = 0; i < cachedConflicts.Count; i++)
            {
                ConflictPair pair = cachedConflicts[i];
                string msg = ConflictMessage(pair);

                Text.Font = GameFont.Tiny;
                float textH = Text.CalcHeight(msg, width - 16f);
                float boxH = textH + 38f;
                Rect warnBox = new Rect(x, y, width, boxH);
                Widgets.DrawBoxSolid(warnBox, new Color(0.30f, 0.12f, 0.12f, 0.95f));
                DrawBorder(warnBox, ColorBad);

                GUI.color = new Color(1f, 0.80f, 0.76f, 1f);
                WindowUi.Label(new Rect(warnBox.x + 8f, warnBox.y + 6f, width - 16f, textH + 4f), msg);
                GUI.color = Color.white;

                float halfW = Mathf.Floor((width - 22f) * 0.5f);
                Rect removeA = new Rect(warnBox.x + 8f, warnBox.yMax - 28f, halfW, 22f);
                Rect removeB = new Rect(removeA.xMax + 6f, warnBox.yMax - 28f, halfW, 22f);

                if (DrawFlatButton(removeA, TruncateText(T(pair.First.Label + " を外す", "Remove " + pair.First.Label), halfW - 6f), false, ColorBad))
                {
                    RemoveFromBasket(pair.First);
                    return y + boxH + 4f;
                }

                if (DrawFlatButton(removeB, TruncateText(T(pair.Second.Label + " を外す", "Remove " + pair.Second.Label), halfW - 6f), false, ColorBad))
                {
                    RemoveFromBasket(pair.Second);
                    return y + boxH + 4f;
                }

                y += boxH + 6f;
            }

            // Yellow Warning: Missing Prerequisites
            if (cachedMissingPrereqs.Count > 0)
            {
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < cachedMissingPrereqs.Count; i++)
                {
                    if (i > 0) sb.Append("、");
                    sb.Append(cachedMissingPrereqs[i].Label);
                }

                string msg = T("前提不足：", "Missing prerequisites: ") + sb.ToString();
                Text.Font = GameFont.Tiny;
                float textH = Text.CalcHeight(msg, width - 16f);
                float boxH = textH + 38f;
                Rect prereqBox = new Rect(x, y, width, boxH);
                Widgets.DrawBoxSolid(prereqBox, new Color(0.28f, 0.23f, 0.10f, 0.95f));
                DrawBorder(prereqBox, ColorWarn);

                GUI.color = new Color(1f, 0.92f, 0.65f, 1f);
                WindowUi.Label(new Rect(prereqBox.x + 8f, prereqBox.y + 6f, width - 16f, textH + 4f), msg);
                GUI.color = Color.white;

                Rect autoAddBtn = new Rect(prereqBox.x + 8f, prereqBox.yMax - 28f, width - 16f, 22f);
                if (DrawFlatButton(autoAddBtn, T("不足分を自動追加", "Auto-Add Missing Prerequisites"), false, ColorWarn))
                {
                    AutoAddMissingPrerequisites();
                }

                y += boxH + 6f;
            }

            Text.Font = GameFont.Small;
            return y;
        }

        private float DrawAggregatedStats(float x, float y, float width)
        {
            if (cachedStatAggregates.Count == 0)
            {
                Text.Font = GameFont.Tiny;
                GUI.color = TextMuted;
                WindowUi.Label(new Rect(x + 4f, y, width - 8f, 20f), T("合算ステータス変化なし", "No aggregated stat changes"));
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                return y + 22f;
            }

            int showCount = Mathf.Min(12, cachedStatAggregates.Count);
            float rowH = 20f;
            float boxH = (showCount * rowH) + 10f;
            Rect boxRect = new Rect(x, y, width, boxH);
            Widgets.DrawBoxSolid(boxRect, BgCard);
            DrawBorder(boxRect, BorderSubtle);

            float ry = y + 5f;
            for (int i = 0; i < showCount; i++)
            {
                StatAggregate agg = cachedStatAggregates[i];
                if (agg.Stat == null)
                {
                    continue;
                }

                bool favorable = IsStatChangeFavorable(agg.Stat, agg.Value, agg.IsFactor);
                ToStringNumberSense sense = agg.IsFactor ? ToStringNumberSense.Factor : ToStringNumberSense.Offset;
                string valStr = agg.Stat.ValueToString(agg.Value, sense);

                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.90f, 0.92f, 0.96f, 1f);
                float labelW = Mathf.Max(40f, width - 88f);
                WindowUi.Label(new Rect(x + 8f, ry, labelW, rowH), TruncateText(agg.Stat.LabelCap.ToString(), labelW));

                Text.Anchor = TextAnchor.MiddleRight;
                GUI.color = favorable ? ColorGood : ColorBad;
                WindowUi.Label(new Rect(x + width - 78f, ry, 70f, rowH), valStr);

                ry += rowH;
            }

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            return y + boxH;
        }

        private float DrawBasketGeneList(float x, float y, float width)
        {
            if (basketEntries.Count == 0)
            {
                Text.Font = GameFont.Tiny;
                GUI.color = TextMuted;
                WindowUi.Label(new Rect(x + 4f, y, width - 8f, 20f), T("バスケットは空です。", "Basket is empty."));
                GUI.color = Color.white;
                Text.Font = GameFont.Small;
                return y + 22f;
            }

            float itemH = 28f;
            for (int i = 0; i < basketEntries.Count; i++)
            {
                GeneEntry entry = basketEntries[i];
                Rect rowRect = new Rect(x, y, width, itemH - 2f);
                Widgets.DrawBoxSolid(rowRect, (selectedEntry == entry) ? BgRowSelected : ((i % 2 == 0) ? BgRowEven : BgRowOdd));
                Widgets.DrawHighlightIfMouseover(rowRect);

                Rect removeBtn = new Rect(rowRect.xMax - 24f, rowRect.y + 2f, 22f, 22f);
                if (DrawFlatButton(removeBtn, "×", false, ColorBad))
                {
                    RemoveFromBasket(entry);
                    break;
                }

                int met = entry.Def != null ? entry.Def.biostatMet : 0;
                Rect metRect = new Rect(removeBtn.x - 34f, rowRect.y + 3f, 30f, 20f);
                DrawMetBadge(metRect, met);

                Rect clickRect = new Rect(rowRect.x, rowRect.y, removeBtn.x - rowRect.x - 2f, rowRect.height);
                if (Widgets.ButtonInvisible(clickRect, true))
                {
                    selectedEntry = entry;
                    detailScrollPos = Vector2.zero;
                }

                Rect iconRect = new Rect(rowRect.x + 4f, rowRect.y + 3f, 20f, 20f);
                DrawGeneIcon(iconRect, entry.Def);

                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = Color.white;
                float nameW = Mathf.Max(30f, metRect.x - (iconRect.xMax + 6f) - 4f);
                WindowUi.Label(
                    new Rect(iconRect.xMax + 6f, rowRect.y, nameW, rowRect.height),
                    TruncateText(entry.Label, nameW));

                y += itemH;
            }

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            return y;
        }

        private void OpenXenotypePresetMenu()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();

            if (inhXenotypes.Count == 0)
            {
                options.Add(new FloatMenuOption(
                    T("継承圏の異種族定義が見つかりません", "No Inheritance Sphere xenotypes found"),
                    null));
            }
            else
            {
                for (int i = 0; i < inhXenotypes.Count; i++)
                {
                    XenotypeDef xeno = inhXenotypes[i];
                    XenotypeDef captured = xeno;
                    int geneCount = (captured.genes != null) ? captured.genes.Count : 0;
                    string optLabel = SafeXenotypeLabel(captured) + " (" + geneCount.ToString() + ")";
                    options.Add(new FloatMenuOption(optLabel, delegate()
                    {
                        LoadXenotypeIntoBasket(captured);
                    }));
                }
            }

            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void LoadXenotypeIntoBasket(XenotypeDef xeno)
        {
            if (!Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseBiotech()) return;
            if (xeno == null || xeno.genes == null || xeno.genes.Count == 0) return;
            List<GeneEntry> nextEntries = new List<GeneEntry>();
            HashSet<GeneDef> nextDefs = new HashSet<GeneDef>();
            for (int i = 0; i < xeno.genes.Count; i++)
            {
                GeneDef gd = xeno.genes[i];
                GeneEntry entry;
                if (gd == null || !entryByDef.TryGetValue(gd, out entry) || entry == null ||
                    entry.Def != gd || !nextDefs.Add(gd)) return;
                nextEntries.Add(entry);
            }

            basketEntries = nextEntries;
            basketDefSet = nextDefs;
            selectedEntry = nextEntries[0];
            detailScrollPos = Vector2.zero;
            basketDirty = true;
            Messages.Message(
                T(
                    string.Format("プリセット「{0}」（{1} 遺伝子）を読み込みました。", SafeXenotypeLabel(xeno), basketEntries.Count),
                    string.Format("Loaded preset \"{0}\" ({1} genes).", SafeXenotypeLabel(xeno), basketEntries.Count)),
                MessageTypeDefOf.TaskCompletion,
                false);
        }

        private void ToggleBasket(GeneEntry entry)
        {
            if (entry == null || entry.Def == null)
            {
                return;
            }

            if (basketDefSet.Contains(entry.Def))
            {
                RemoveFromBasket(entry);
            }
            else
            {
                basketEntries.Add(entry);
                basketDefSet.Add(entry.Def);
                basketDirty = true;
            }
        }

        private void RemoveFromBasket(GeneEntry entry)
        {
            if (entry == null || entry.Def == null)
            {
                return;
            }

            basketDefSet.Remove(entry.Def);
            basketEntries.Remove(entry);
            basketDirty = true;
        }

        private void ClearBasket()
        {
            basketEntries.Clear();
            basketDefSet.Clear();
            basketDirty = true;
        }

        private void AutoAddMissingPrerequisites()
        {
            bool addedAny = false;
            int safetyGuard = 0;

            while (safetyGuard < 16)
            {
                safetyGuard++;
                bool addedPass = false;

                for (int i = 0; i < basketEntries.Count; i++)
                {
                    GeneEntry entry = basketEntries[i];
                    if (entry != null && entry.Def != null && entry.Def.prerequisite != null)
                    {
                        GeneDef prereq = entry.Def.prerequisite;
                        if (!basketDefSet.Contains(prereq))
                        {
                            GeneEntry prereqEntry;
                            if (entryByDef.TryGetValue(prereq, out prereqEntry))
                            {
                                basketEntries.Add(prereqEntry);
                                basketDefSet.Add(prereq);
                                addedPass = true;
                                addedAny = true;
                            }
                        }
                    }
                }

                if (!addedPass)
                {
                    break;
                }
            }

            if (addedAny)
            {
                basketDirty = true;
            }
        }

        private void JumpToGene(GeneEntry target)
        {
            if (target == null)
            {
                return;
            }

            selectedEntry = target;
            detailScrollPos = Vector2.zero;

            int idx = filteredEntries.IndexOf(target);
            if (idx >= 0)
            {
                listScrollPos.y = Mathf.Max(0f, (idx * RowHeight) - 60f);
            }
        }

        private void CopyBasketMemoToClipboard()
        {
            StringBuilder sb = new StringBuilder(512);
            bool ja = IsJapanese();

            sb.AppendLine(ja ? "=== 継承圏 ゼノタイプ試作メモ ===" : "=== Inheritance Sphere Xenotype Prototype Memo ===");
            sb.AppendLine(ja
                ? string.Format("遺伝子数: {0} ｜ 代謝合計: {1} ｜ 食料消費: {2}% ｜ 複雑度合計: {3}",
                    basketEntries.Count, FormatSignedInt(totalBasketMet), totalFoodPercent, totalBasketCpx)
                : string.Format("Genes: {0} | Total Met: {1} | Food: {2}% | Total Cpx: {3}",
                    basketEntries.Count, FormatSignedInt(totalBasketMet), totalFoodPercent, totalBasketCpx));

            if (cachedConflicts.Count > 0)
            {
                sb.AppendLine(ja ? "[警告: 排他衝突あり]" : "[Warning: Exclusion Conflicts]");
                for (int i = 0; i < cachedConflicts.Count; i++)
                {
                    ConflictPair p = cachedConflicts[i];
                    sb.AppendLine(" - " + ConflictMessage(p));
                }
            }

            if (cachedMissingPrereqs.Count > 0)
            {
                sb.AppendLine(ja ? "[警告: 前提遺伝子不足]" : "[Warning: Missing Prerequisites]");
                for (int i = 0; i < cachedMissingPrereqs.Count; i++)
                {
                    GeneEntry missing = cachedMissingPrereqs[i];
                    sb.AppendLine(" - " + missing.Label + (Prefs.DevMode ? " (" + missing.DefName + ")" : ""));
                }
            }

            sb.AppendLine(ja ? "[構成遺伝子]" : "[Genes]");
            for (int i = 0; i < basketEntries.Count; i++)
            {
                GeneEntry e = basketEntries[i];
                int met = e.Def != null ? e.Def.biostatMet : 0;
                int cpx = e.Def != null ? e.Def.biostatCpx : 0;
                string name = e.Label + (Prefs.DevMode ? " [" + e.DefName + "]" : "");
                sb.AppendLine(string.Format(" - {0} (Met {1}, Cpx {2})", name, FormatSignedInt(met), cpx));
            }

            if (cachedStatAggregates.Count > 0)
            {
                sb.AppendLine(ja ? "[合算ステータス変化]" : "[Aggregated Stat Changes]");
                for (int i = 0; i < cachedStatAggregates.Count; i++)
                {
                    StatAggregate agg = cachedStatAggregates[i];
                    if (agg.Stat != null)
                    {
                        ToStringNumberSense sense = agg.IsFactor ? ToStringNumberSense.Factor : ToStringNumberSense.Offset;
                        sb.AppendLine(string.Format(" - {0}: {1}", agg.Stat.LabelCap.ToString(), agg.Stat.ValueToString(agg.Value, sense)));
                    }
                }
            }

            GUIUtility.systemCopyBuffer = sb.ToString();
            Messages.Message(
                ja ? "ゼノタイプ構成メモをクリップボードにコピーしました。" : "Copied xenotype prototype memo to clipboard.",
                MessageTypeDefOf.TaskCompletion,
                false);
        }

        private static bool IsStatChangeFavorable(StatDef stat, float value, bool isFactor)
        {
            bool lowerIsBetter = false;
            if (stat != null && !string.IsNullOrEmpty(stat.defName))
            {
                for (int i = 0; i < LowerIsBetterStatDefNames.Length; i++)
                {
                    if (string.Equals(stat.defName, LowerIsBetterStatDefNames[i], StringComparison.OrdinalIgnoreCase))
                    {
                        lowerIsBetter = true;
                        break;
                    }
                }
            }

            if (isFactor)
            {
                return lowerIsBetter ? (value < 1f) : (value > 1f);
            }

            return lowerIsBetter ? (value < 0f) : (value > 0f);
        }

        private static float DrawSectionHeader(float x, float y, float width, string title)
        {
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = ColorStarmound;
            WindowUi.Label(new Rect(x + 2f, y, width - 4f, 20f), title);
            Widgets.DrawBoxSolid(new Rect(x, y + 20f, width, 1f), new Color(0.90f, 0.76f, 0.35f, 0.35f));
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            return y + 25f;
        }

        private static void DrawGeneIcon(Rect rect, GeneDef def)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.08f, 0.09f, 0.12f, 0.95f));
            DrawBorder(rect, new Color(0.30f, 0.34f, 0.42f, 0.75f));

            if (def != null && def.Icon != null)
            {
                Color prev = GUI.color;
                GUI.color = def.IconColor;
                GUI.DrawTexture(rect.ContractedBy(3f), def.Icon, ScaleMode.ScaleToFit);
                GUI.color = prev;
                if (def.defName.StartsWith("INH_Gene_", StringComparison.Ordinal))
                {
                    // Pip count remains legible for players who cannot distinguish the hues.
                    bool specialized = def.defName.EndsWith("_Specialized", StringComparison.Ordinal)
                        || def.defName.EndsWith("_Advanced", StringComparison.Ordinal);
                    int count = specialized ? 3 : DetectTier(def, def.defName) == TierFilter.Base ? 1 : 2;
                    Color pip = specialized ? new Color(1f, 0.77f, 0.35f) : new Color(0.62f, 0.94f, 0.92f);
                    Widgets.DrawBoxSolid(new Rect(rect.xMax - 8f, rect.y + 1f, 7f, 2f + 5f * count), BgPanel);
                    for (int i = 0; i < count; ++i)
                        Widgets.DrawBoxSolid(new Rect(rect.xMax - 6f, rect.y + 3f + 5f * i, 3f, 3f), pip);
                }
            }
        }

        private static void DrawMetBadge(Rect rect, int met)
        {
            Color c = GetMetColor(met);
            Color bg = new Color(c.r * 0.22f, c.g * 0.22f, c.b * 0.22f, 0.95f);
            Widgets.DrawBoxSolid(rect, bg);
            DrawBorder(rect, c);

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = c;
            WindowUi.Label(rect, FormatSignedInt(met));
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
        }

        private static void DrawPill(Rect rect, string text, Color bg, Color fg)
        {
            Widgets.DrawBoxSolid(rect, bg);
            DrawBorder(rect, new Color(fg.r, fg.g, fg.b, 0.65f));

            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = fg;
            WindowUi.Label(rect, text);

            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
            GUI.color = prevColor;
        }

        private static bool DrawTabButton(Rect rect, string label, bool active, Color accent)
        {
            Color bg = active ? BgButtonActive : BgButtonNormal;
            Widgets.DrawBoxSolid(rect, bg);
            DrawBorder(rect, active ? accent : BorderSubtle);
            if (active)
            {
                Widgets.DrawBoxSolid(new Rect(rect.x, rect.yMax - 2f, rect.width, 2f), accent);
            }

            Widgets.DrawHighlightIfMouseover(rect);

            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = active ? Color.white : new Color(0.84f, 0.87f, 0.92f, 1f);
            WindowUi.Label(rect, label);

            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
            GUI.color = prevColor;

            return Widgets.ButtonInvisible(rect, true);
        }

        private static bool DrawFlatButton(Rect rect, string label, bool highlighted, Color accent)
        {
            Color bg = highlighted
                ? new Color(accent.r * 0.28f, accent.g * 0.28f, accent.b * 0.28f, 0.96f)
                : BgButtonNormal;
            Widgets.DrawBoxSolid(rect, bg);
            DrawBorder(rect, highlighted ? accent : new Color(accent.r, accent.g, accent.b, 0.55f));
            Widgets.DrawHighlightIfMouseover(rect);

            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = highlighted ? accent : Color.white;
            WindowUi.Label(rect, label);

            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
            GUI.color = prevColor;

            return Widgets.ButtonInvisible(rect, true);
        }

        private static void DrawBorder(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            Widgets.DrawBox(rect, 1);
            GUI.color = prev;
        }

        private static string FormatSignedInt(int val)
        {
            if (val > 0) return "+" + val.ToString();
            return val.ToString();
        }

        private static string TruncateText(string text, float maxWidth)
        {
            if (string.IsNullOrEmpty(text) || maxWidth <= 12f)
            {
                return string.Empty;
            }

            if (Text.CalcSize(text).x <= maxWidth)
            {
                return text;
            }

            int len = text.Length;
            while (len > 1)
            {
                len--;
                string candidate = text.Substring(0, len) + "…";
                if (Text.CalcSize(candidate).x <= maxWidth)
                {
                    return candidate;
                }
            }

            return "…";
        }

        private static Color GetMetColor(int met)
        {
            if (met == 0) return ColorGood;
            if (met < 0) return ColorBad;
            return ColorInfo;
        }

        private static Color GetMetStatusColor(int met)
        {
            if (met >= -2) return ColorGood;
            if (met >= -4) return ColorWarn;
            return ColorBad;
        }

        private static string GetMetStatusLabel(int met, bool ja)
        {
            if (met > 0) return ja ? "省食" : "Low Food";
            if (met >= -2) return ja ? "良好" : "Good";
            if (met >= -4) return ja ? "注意：負荷増" : "Caution";
            return ja ? "警告：高負荷" : "Warning: Heavy";
        }

        private static Color GetCultureColor(CultureFilter culture)
        {
            if (culture == CultureFilter.Starmound) return ColorStarmound;
            if (culture == CultureFilter.Irontree) return ColorIrontree;
            if (culture == CultureFilter.Forge) return ColorForge;
            if (culture == CultureFilter.Whitecrown) return ColorWhitecrown;
            if (culture == CultureFilter.Tidering) return ColorTidering;
            if (culture == CultureFilter.Skymark) return ColorSkymark;
            return ColorOtherCulture;
        }

        private static string GetCultureLabel(CultureFilter culture, bool ja)
        {
            if (culture == CultureFilter.All) return ja ? "すべて" : "All";
            if (culture == CultureFilter.Starmound) return ja ? "星墓" : "Starmound";
            if (culture == CultureFilter.Irontree) return ja ? "鉄樹" : "Irontree";
            if (culture == CultureFilter.Forge) return ja ? "炉" : "Forge";
            if (culture == CultureFilter.Whitecrown) return ja ? "白冠" : "Whitecrown";
            if (culture == CultureFilter.Tidering) return ja ? "潮環" : "Tidering";
            if (culture == CultureFilter.Skymark) return ja ? "空標" : "Skymark";
            return ja ? "その他" : "Other";
        }

        private static string GetCategoryLabel(CategoryFilter category, bool ja)
        {
            if (category == CategoryFilter.All) return ja ? "全分野" : "All Categories";
            if (category == CategoryFilter.BodyFrame) return ja ? "体格" : "Body Frame";
            if (category == CategoryFilter.Metabolism) return ja ? "代謝" : "Metabolism";
            if (category == CategoryFilter.Sensory) return ja ? "感覚" : "Sensory";
            if (category == CategoryFilter.LaborAndCombat) return ja ? "労働と戦闘" : "Labor & Combat";
            return ja ? "その他" : "Other";
        }

        private static string GetCategoryShortLabel(CategoryFilter category, bool ja)
        {
            if (category == CategoryFilter.BodyFrame) return ja ? "体格" : "Body";
            if (category == CategoryFilter.Metabolism) return ja ? "代謝" : "Metab.";
            if (category == CategoryFilter.Sensory) return ja ? "感覚" : "Sensory";
            if (category == CategoryFilter.LaborAndCombat) return ja ? "労働・戦闘" : "Labor/Combat";
            return ja ? "全分野" : "All";
        }

        private static string GetTierLabel(TierFilter tier, bool ja)
        {
            if (tier == TierFilter.All) return ja ? "全段階" : "All Tiers";
            if (tier == TierFilter.Base) return ja ? "基本(代謝0)" : "Base (0)";
            if (tier == TierFilter.ImprovedOrSpecialized) return ja ? "改良・特化(代謝-1)" : "Impr./Spec. (-1)";
            return ja ? "容姿・その他" : "Appear./Other";
        }

        private static string GetSortLabel(SortMode mode, bool ja)
        {
            if (mode == SortMode.Culture) return ja ? "文化順" : "Culture";
            if (mode == SortMode.Name) return ja ? "名前順" : "Name";
            if (mode == SortMode.Metabolism) return ja ? "代謝順" : "Metab.";
            return ja ? "複雑度順" : "Cpx";
        }
    }
}