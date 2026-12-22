using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public sealed class RimWorld17FactionSituationWindow : Window
    {
        private enum SituationTab
        {
            Nations = 0,
            Matrix = 1,
            Fronts = 2
        }

        private enum IntelAccuracyTier
        {
            Measured = 0,
            Envoy = 1,
            TradeNetwork = 2,
            PublicEstimate = 3
        }

        private enum TrendDirection
        {
            Improving = 0,
            Steady = 1,
            Strained = 2
        }

        private enum FrontAdvantage
        {
            AdvantageA = 0,
            Stalemate = 1,
            AdvantageB = 2
        }

        private sealed class NationMeta
        {
            public readonly string CultureKey;
            public readonly string CultureNameJa;
            public readonly string CultureNameEn;
            public readonly string NationNameJa;
            public readonly string NationNameEn;
            public readonly string ShortNameJa;
            public readonly string ShortNameEn;
            public readonly string CapitalNameJa;
            public readonly string CapitalNameEn;
            public readonly Color AccentColor;

            public NationMeta(
                string cultureKey,
                string cultureNameJa,
                string cultureNameEn,
                string nationNameJa,
                string nationNameEn,
                string shortNameJa,
                string shortNameEn,
                string capitalNameJa,
                string capitalNameEn,
                Color accentColor)
            {
                this.CultureKey = cultureKey;
                this.CultureNameJa = cultureNameJa;
                this.CultureNameEn = cultureNameEn;
                this.NationNameJa = nationNameJa;
                this.NationNameEn = nationNameEn;
                this.ShortNameJa = shortNameJa;
                this.ShortNameEn = shortNameEn;
                this.CapitalNameJa = capitalNameJa;
                this.CapitalNameEn = capitalNameEn;
                this.AccentColor = accentColor;
            }
        }

        private sealed class RelationCell
        {
            public bool Valid;
            public DiplomacyStance Stance;
            public int Goodwill;
            public string LastCause;
            public bool CoalitionCeasefire;

            public RelationCell()
            {
                this.Valid = false;
                this.Stance = DiplomacyStance.Neutral;
                this.Goodwill = 0;
                this.LastCause = string.Empty;
                this.CoalitionCeasefire = false;
            }
        }

        private sealed class FrontEntry
        {
            public int IndexA;
            public int IndexB;
            public DiplomacyStance Stance;
            public int Goodwill;
            public bool CoalitionCeasefire;
            public string LastCause;
            public FrontAdvantage Advantage;
            public string ReasonJa;
            public string ReasonEn;
        }

        private enum Measure { Population, Wealth, Sites, Fighters, Cohesion, Diplomacy }

        private abstract class Metrics
        {
            public readonly double[] Values = new double[6];
        }

        private sealed class NationSnapshot : Metrics
        {
            public int Index;
            public NationMeta Meta;
            public string ResolvedNationId;
            public string CapitalCityId;
            public string OriginalCapitalCityId;
            public bool TemporaryCapital;
            public bool IsExiled;

            public int Level4Count;
            public int Level3Count;
            public int Level2Count;
            public int Level1Count;
            public int TotalCities;
            public int TotalEffectiveLevel;
            public int OccupiedCount;
            public int EvacuatedCount;
            public int SiegedCount;

            public bool HasTradeCompact;
            public bool HasCulturalFellowship;
            public bool HasMutualDefensePact;
            public int TreatyCount;

            public int AlliedCount;
            public int NonAggressionCount;
            public int TenseCount;
            public int HostileCount;
            public int WarCount;
            public int AverageGoodwill;

            public int StableSites;
            public int SupplyLines;
            public long ReconstructionAid;

            public IntelAccuracyTier AccuracyTier;
            public TrendDirection Trend;
            public string StatusTagJa;
            public string StatusTagEn;
            public Color StatusTagColor;

            public List<string> ReasonsJa;
            public List<string> ReasonsEn;
            public List<FrontEntry> ActiveWars;

            public NationSnapshot()
            {
                this.ResolvedNationId = string.Empty;
                this.CapitalCityId = string.Empty;
                this.OriginalCapitalCityId = string.Empty;
                this.StatusTagJa = string.Empty;
                this.StatusTagEn = string.Empty;
                this.StatusTagColor = Color.white;
                this.ReasonsJa = new List<string>();
                this.ReasonsEn = new List<string>();
                this.ActiveWars = new List<FrontEntry>();
            }
        }

        private sealed class PlayerSnapshot : Metrics
        {
            public int HomeMapsCount;
            public int ColonistCount;
            public long SilverCount;
            public double Wealth, FoodNutritionCount, DailyFood, MoodSum;
            public int MoodSamples, Fighters, Armed, Turrets, CaravanCrew, Delegated, Friendly;
            public int SignedTreatyCount;
            public int CouncilSessionsCount;
            public int CitiesLiberatedCount;
            public int ActiveSiegeCount;

            public TrendDirection Trend;
            public string StatusTagJa;
            public string StatusTagEn;
            public Color StatusTagColor;
            public List<string> NotesJa;
            public List<string> NotesEn;

            public PlayerSnapshot()
            {
                this.StatusTagJa = string.Empty;
                this.StatusTagEn = string.Empty;
                this.StatusTagColor = Color.white;
                this.NotesJa = new List<string>();
                this.NotesEn = new List<string>();
            }
        }

        private sealed class SiegeItem
        {
            public string CityId;
            public string CultureKey;
            public string DisplayName;
            public int StartedDay;
            public string SeverityText;
        }

        private sealed class SituationSnapshot
        {
            public bool CampaignActive;
            public int CurrentDay;
            public long CurrentTick;
            public int ThreatPoints;
            public string ThreatPhaseName;
            public bool CoalitionActive;
            public int SignedTreatyCount;
            public int CouncilSessionsHeld;
            public int CitiesLiberatedCount;

            public readonly double[] Maxima = new double[6];
            public PlayerSnapshot Player;
            public NationSnapshot[] Nations;
            public RelationCell[,] Matrix;
            public List<FrontEntry> AllFronts;
            public List<FrontEntry> WarFronts;
            public List<SiegeItem> ActiveSieges;

            public SituationSnapshot()
            {
                this.ThreatPhaseName = "Dormant";
                this.Player = new PlayerSnapshot();
                this.Nations = new NationSnapshot[NationCount];
                this.Matrix = new RelationCell[NationCount, NationCount];
                this.AllFronts = new List<FrontEntry>();
                this.WarFronts = new List<FrontEntry>();
                this.ActiveSieges = new List<SiegeItem>();
            }
        }

        private const int NationCount = 6;
        private const int PlayerSelectionIndex = -1;

        private static readonly NationMeta[] CanonicalNations = new NationMeta[]
        {
            new NationMeta(
                "starmound",
                "星墓", "Starmound",
                "碑原評議会", "Stelefield Council",
                "星墓", "STM",
                "第一碑庭", "First Stele Court",
                new Color(0.36f, 0.58f, 0.88f)),
            new NationMeta(
                "irontree",
                "鉄樹", "Irontree",
                "根海共同体", "Rootsea Commonwealth",
                "鉄樹", "IRT",
                "万根の庭", "Garden of Ten Thousand Roots",
                new Color(0.34f, 0.72f, 0.48f)),
            new NationMeta(
                "forge",
                "炉", "Forge",
                "炉路氏族連盟", "Forgeroad Clan League",
                "炉", "FRG",
                "千炉環", "Thousand-Hearth Ring",
                new Color(0.88f, 0.48f, 0.24f)),
            new NationMeta(
                "whitecrown",
                "白冠", "Whitecrown",
                "白冠諸侯盟約", "Whitecrown Compact",
                "白冠", "WCR",
                "白冠の座", "Seat of Whitecrown",
                new Color(0.82f, 0.85f, 0.92f)),
            new NationMeta(
                "tidering",
                "潮環", "Tidering",
                "潮衡水務連邦", "Tidebalance Hydro-Federation",
                "潮環", "TDR",
                "分水の都", "City of Divided Waters",
                new Color(0.24f, 0.74f, 0.82f)),
            new NationMeta(
                "skymark",
                "空標", "Skymark",
                "遠標観測同盟", "Farbeacon Observatory League",
                "空標", "SKY",
                "灯群台", "Lantern Array",
                new Color(0.76f, 0.52f, 0.90f))
        };

        private static readonly Color PanelBgColor = new Color(0.11f, 0.13f, 0.16f, 0.96f);
        private static readonly Color CardBgColor = new Color(0.15f, 0.18f, 0.22f, 0.95f);
        private static readonly Color CardSelectedBgColor = new Color(0.21f, 0.26f, 0.33f, 0.98f);
        private static readonly Color BorderColor = new Color(0.32f, 0.37f, 0.44f, 0.90f);
        private static readonly Color MutedTextColor = new Color(0.72f, 0.76f, 0.82f, 1f);
        private static readonly Color BarTrackColor = new Color(0.08f, 0.10f, 0.12f, 0.95f);

        private SituationTab activeTab;
        private bool fullDisclosureMode;
        private int selectedNationIndex;
        private int selectedMatrixRow;
        private int selectedMatrixCol;

        private Vector2 leftListScrollPos;
        private Vector2 rightDetailScrollPos;
        private Vector2 frontsLeftScrollPos;
        private Vector2 frontsRightScrollPos;
        private Vector2 changeLogScrollPos;

        public override void PostOpen()
        {
            base.PostOpen();
            windowRect = WindowUi.ClearLearningHelper(windowRect);
        }

        public override Vector2 InitialSize
        {
            get { return WindowUi.Size(1140f, 720f); }
        }

        public RimWorld17FactionSituationWindow()
        {
            this.doCloseX = true;
            this.resizeable = true;
            this.draggable = true;
            this.absorbInputAroundWindow = false;
            this.activeTab = SituationTab.Nations;
            this.fullDisclosureMode = false;
            this.selectedNationIndex = PlayerSelectionIndex;
            this.selectedMatrixRow = 0;
            this.selectedMatrixCol = 1;
            this.leftListScrollPos = Vector2.zero;
            this.rightDetailScrollPos = Vector2.zero;
            this.frontsLeftScrollPos = Vector2.zero;
            this.frontsRightScrollPos = Vector2.zero;
            this.changeLogScrollPos = Vector2.zero;
        }

        private Vector2 viewportScroll;

        public override void DoWindowContents(Rect inRect)
        {
            WindowUi.Draw(inRect, ref viewportScroll, activeTab == SituationTab.Nations && !detailsOpen ? 780f : 1104f,
                activeTab == SituationTab.Nations && !detailsOpen ? 428f : 664f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            try
            {
                bool ja = ResolveJapanese();
                SituationSnapshot snap = BuildSnapshot();

                DrawHeader(new Rect(inRect.x, inRect.y, inRect.width, 64f), snap, ja);

                Rect bodyRect = new Rect(inRect.x, inRect.y + 70f, inRect.width, Mathf.Max(120f, inRect.height - 70f));
                if (!snap.CampaignActive)
                {
                    DrawInactiveCampaignPanel(bodyRect, ja);
                    return;
                }

                if (this.activeTab == SituationTab.Nations)
                {
                    DrawNationsTab(bodyRect, snap, ja);
                }
                else if (this.activeTab == SituationTab.Matrix)
                {
                    DrawMatrixTab(bodyRect, snap, ja);
                }
                else
                {
                    DrawFrontsTab(bodyRect, snap, ja);
                }
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                GUI.color = prevColor;
            }
        }

        private static bool ResolveJapanese()
        {
            try
            {
                return RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            }
            catch
            {
                return true;
            }
        }

        private static SituationSnapshot BuildSnapshot()
        {
            SituationSnapshot snap = new SituationSnapshot();
            RimWorld17InheritanceRuntimeHost host = null;
            try
            {
                host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            }
            catch
            {
                host = null;
            }

            if (host == null || !host.IsEnabled || host.Campaign == null || host.Campaign.World == null)
            {
                snap.CampaignActive = false;
                return snap;
            }

            snap.CampaignActive = true;
            snap.CurrentDay = host.Campaign.CurrentDay;
            snap.CurrentTick = host.Campaign.CurrentTick;
            WorldDiplomacyAndGrowthEngine world = host.Campaign.World;

            RimWorld17SixNationTreatyController treatyCtrl = null;
            try
            {
                treatyCtrl = RimWorld17SixNationTreatyController.Current;
            }
            catch
            {
                treatyCtrl = null;
            }

            RimWorld17CityDefenseAndLiberationController defCtrl = null;
            try
            {
                defCtrl = RimWorld17CityDefenseAndLiberationController.Current;
            }
            catch
            {
                defCtrl = null;
            }

            if (treatyCtrl != null)
            {
                snap.SignedTreatyCount = treatyCtrl.SignedTreatyCount;
                snap.CouncilSessionsHeld = treatyCtrl.TotalCouncilSessionsHeld;
            }

            if (defCtrl != null)
            {
                snap.CitiesLiberatedCount = defCtrl.CitiesLiberatedCount;
            }

            try
            {
                ReductionThreatSnapshot threat = world.Threat;
                if (!object.ReferenceEquals(threat, null))
                {
                    snap.ThreatPoints = Convert.ToInt32(threat.ThreatPoints);
                    snap.ThreatPhaseName = threat.Phase.ToString();
                    snap.CoalitionActive = threat.CoalitionActive;
                }
            }
            catch
            {
                snap.ThreatPoints = 0;
                snap.ThreatPhaseName = "Dormant";
                snap.CoalitionActive = false;
            }

            Dictionary<string, int> keyToIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < NationCount; i++)
            {
                NationSnapshot ns = new NationSnapshot();
                ns.Index = i;
                ns.Meta = CanonicalNations[i];
                ns.ResolvedNationId = CanonicalNations[i].CultureKey;
                snap.Nations[i] = ns;
                keyToIndex[CanonicalNations[i].CultureKey] = i;
            }

            try
            {
                if (world.BaselineNations != null)
                {
                    foreach (WorldBaselineNation bn in world.BaselineNations)
                    {
                        if (object.ReferenceEquals(bn, null))
                        {
                            continue;
                        }

                        int idx = ResolveNationIndex(bn.CultureKey, bn.NationId, keyToIndex);
                        if (idx < 0 || idx >= NationCount)
                        {
                            continue;
                        }

                        NationSnapshot ns = snap.Nations[idx];
                        if (!string.IsNullOrEmpty(bn.NationId))
                        {
                            ns.ResolvedNationId = bn.NationId;
                            keyToIndex[bn.NationId] = idx;
                        }
                        if (!string.IsNullOrEmpty(bn.CultureKey))
                        {
                            keyToIndex[bn.CultureKey] = idx;
                        }
                        if (!string.IsNullOrEmpty(bn.OriginalCapitalCityId))
                        {
                            ns.OriginalCapitalCityId = bn.OriginalCapitalCityId;
                            ns.CapitalCityId = string.Empty;
                        }
                    }
                }
            }
            catch
            {
            }

            for (int i = 0; i < NationCount; i++)
            {
                NationSnapshot ns = snap.Nations[i];
                try
                {
                    CapitalStatusSnapshot cap = world.GetCapitalStatus(ns.ResolvedNationId);
                    if (object.ReferenceEquals(cap, null)
                        && !string.Equals(ns.ResolvedNationId, ns.Meta.CultureKey, StringComparison.OrdinalIgnoreCase))
                    {
                        cap = world.GetCapitalStatus(ns.Meta.CultureKey);
                    }
                    if (!object.ReferenceEquals(cap, null))
                    {
                        if (!string.IsNullOrEmpty(cap.CapitalCityId))
                        {
                            ns.CapitalCityId = cap.CapitalCityId;
                        }
                        if (!string.IsNullOrEmpty(cap.OriginalCapitalCityId))
                        {
                            ns.OriginalCapitalCityId = cap.OriginalCapitalCityId;
                        }
                        ns.TemporaryCapital = cap.TemporaryCapital;
                        ns.IsExiled = cap.IsExiled;
                    }
                }
                catch
                {
                }
            }

            if (defCtrl != null)
            {
                try
                {
                    IList<ActiveCitySiegeAlert> sieges = defCtrl.ActiveSieges;
                    if (sieges != null)
                    {
                        for (int i = 0; i < sieges.Count; i++)
                        {
                            ActiveCitySiegeAlert alert = sieges[i];
                            if (object.ReferenceEquals(alert, null))
                            {
                                continue;
                            }

                            SiegeItem item = new SiegeItem();
                            item.CityId = alert.cityId != null ? alert.cityId : string.Empty;
                            item.CultureKey = alert.cultureKey != null ? alert.cultureKey : string.Empty;
                            item.DisplayName = !string.IsNullOrEmpty(alert.cityDisplayName) ? alert.cityDisplayName : item.CityId;
                            item.StartedDay = alert.startedDay;
                            item.SeverityText = alert.severity.ToString();
                            snap.ActiveSieges.Add(item);

                        }
                    }
                }
                catch
                {
                }
            }

            // Count live settlements once, including the regional and frontier sites added in 11D.
            var live = RimWorld17LiveCampaignController.Current;
            bool dense = live != null && live.HasLocalSettlements;
            foreach (WorldObject obj in Find.WorldObjects.AllWorldObjects)
            {
                Settlement city = obj as Settlement;
                TerritorySite site;
                string id;
                if (city == null || city.def == null || !city.Tile.Valid ||
                    !RimWorld17WorldTerritoryOverlay.TryNationSite(city, host.Campaign, dense, out site, out id)
                    || site.Owner >= NationCount) continue;
                NationSnapshot owner = snap.Nations[site.Owner];
                owner.TotalCities++;
                owner.TotalEffectiveLevel += site.Tier;
                if (site.Tier == 4) owner.Level4Count++;
                else if (site.Tier == 3) owner.Level3Count++;
                else if (site.Tier == 2) owner.Level2Count++;
                else owner.Level1Count++;
                bool evacuated = id != null && world.GetCityGovernanceStatus(id, snap.CurrentTick) == CityGovernanceStatus.Evacuated;
                bool sieged = id != null && defCtrl != null && defCtrl.IsCityUnderSiege(id);
                if (site.Occupied) owner.OccupiedCount++;
                if (evacuated) owner.EvacuatedCount++;
                if (sieged) owner.SiegedCount++;
                if (!site.Occupied && !evacuated && !sieged) owner.StableSites++;
                if (!evacuated) owner.Values[(int)Measure.Population] += ResidentsByTier[site.Tier];
            }

            var border = RimWorld17BorderFrictionRuntimeBridge.Current;
            var model = border == null ? null : border.GetModel();
            if (model != null)
            foreach (SphereCorridor route in model.Corridors)
            {
                if (route.IsCut) continue;
                int n;
                if (keyToIndex.TryGetValue(route.From, out n)) snap.Nations[n].SupplyLines++;
                if (keyToIndex.TryGetValue(route.To, out n)) snap.Nations[n].SupplyLines++;
            }
            var occupation = RimWorld17OccupationAndEvacuationController.Current;
            if (occupation != null)
            foreach (OccupiedCityRecord record in occupation.OccupiedCities)
            {
                if (record == null) continue;
                int n = ResolveNationIndex(record.originalCultureKey, record.originalNationId, keyToIndex);
                if (n >= 0) snap.Nations[n].ReconstructionAid += record.reconstructionAidCount;
            }

            if (treatyCtrl != null)
            {
                for (int i = 0; i < NationCount; i++)
                {
                    NationSnapshot ns = snap.Nations[i];
                    ns.HasTradeCompact = SafeHasTreaty(treatyCtrl, ns.Meta.CultureKey, SixNationTreatyKind.TradeCompact);
                    ns.HasCulturalFellowship = SafeHasTreaty(treatyCtrl, ns.Meta.CultureKey, SixNationTreatyKind.CulturalFellowship);
                    ns.HasMutualDefensePact = SafeHasTreaty(treatyCtrl, ns.Meta.CultureKey, SixNationTreatyKind.MutualDefensePact);
                    ns.TreatyCount = (ns.HasTradeCompact ? 1 : 0)
                        + (ns.HasCulturalFellowship ? 1 : 0)
                        + (ns.HasMutualDefensePact ? 1 : 0);
                }
            }

            for (int r = 0; r < NationCount; r++)
            {
                for (int c = 0; c < NationCount; c++)
                {
                    RelationCell cell = new RelationCell();
                    if (r == c)
                    {
                        cell.Valid = false;
                        snap.Matrix[r, c] = cell;
                        continue;
                    }

                    DiplomacyRelationSnapshot rel;
                    if (TryGetRelation(world, snap.Nations[r], snap.Nations[c], out rel))
                    {
                        cell.Valid = true;
                        cell.Stance = rel.Stance;
                        cell.Goodwill = rel.Goodwill;
                        cell.LastCause = rel.LastCause != null ? rel.LastCause : string.Empty;
                        cell.CoalitionCeasefire = rel.CoalitionCeasefire;
                    }
                    else
                    {
                        cell.Valid = true;
                        cell.Stance = DiplomacyStance.Neutral;
                        cell.Goodwill = 0;
                        cell.LastCause = string.Empty;
                        cell.CoalitionCeasefire = false;
                    }

                    snap.Matrix[r, c] = cell;
                }
            }

            for (int i = 0; i < NationCount; i++)
            {
                NationSnapshot ns = snap.Nations[i];
                int gwSum = 0;
                int gwCount = 0;
                for (int j = 0; j < NationCount; j++)
                {
                    if (i == j)
                    {
                        continue;
                    }
                    RelationCell cell = snap.Matrix[i, j];
                    if (cell == null || !cell.Valid)
                    {
                        continue;
                    }

                    gwSum += cell.Goodwill;
                    gwCount++;
                    if (cell.Stance == DiplomacyStance.Allied)
                    {
                        ns.AlliedCount++;
                    }
                    else if (cell.Stance == DiplomacyStance.NonAggression)
                    {
                        ns.NonAggressionCount++;
                    }
                    else if (cell.Stance == DiplomacyStance.Tense)
                    {
                        ns.TenseCount++;
                    }
                    else if (cell.Stance == DiplomacyStance.Hostile)
                    {
                        ns.HostileCount++;
                        ns.WarCount++;
                    }
                }

                ns.AverageGoodwill = gwCount > 0 ? Mathf.RoundToInt((float)gwSum / (float)gwCount) : 0;
                ComputeNationMetrics(ns);
            }

            BuildFrontEntries(snap);
            for (int i = 0; i < NationCount; i++)
            {
                FinalizeNationStatusAndReasons(snap.Nations[i], snap);
            }

            BuildPlayerSnapshot(snap);
            Compare(snap);
            return snap;
        }

        private static int ResolveNationIndex(string cultureKey, string nationId, Dictionary<string, int> keyToIndex)
        {
            int idx;
            if (!string.IsNullOrEmpty(nationId))
            {
                string trimmedId = nationId.Trim();
                if (keyToIndex.TryGetValue(trimmedId, out idx))
                {
                    return idx;
                }
            }
            if (!string.IsNullOrEmpty(cultureKey))
            {
                string trimmedCulture = cultureKey.Trim();
                if (keyToIndex.TryGetValue(trimmedCulture, out idx))
                {
                    return idx;
                }
            }
            return -1;
        }

        private static bool SafeHasTreaty(RimWorld17SixNationTreatyController treatyCtrl, string cultureKey, SixNationTreatyKind kind)
        {
            if (treatyCtrl == null || string.IsNullOrEmpty(cultureKey))
            {
                return false;
            }
            try
            {
                return treatyCtrl.HasTreaty(cultureKey, kind);
            }
            catch
            {
                return false;
            }
        }

        private static bool TryGetRelation(
            WorldDiplomacyAndGrowthEngine world,
            NationSnapshot nationA,
            NationSnapshot nationB,
            out DiplomacyRelationSnapshot result)
        {
            result = default(DiplomacyRelationSnapshot);
            if (world == null || nationA == null || nationB == null)
            {
                return false;
            }

            try
            {
                DiplomacyRelationSnapshot rel = world.GetRelation(nationA.ResolvedNationId, nationB.ResolvedNationId);
                if (!object.ReferenceEquals(rel, null))
                {
                    result = rel;
                    return true;
                }
            }
            catch
            {
            }

            try
            {
                DiplomacyRelationSnapshot rel = world.GetRelation(nationA.Meta.CultureKey, nationB.Meta.CultureKey);
                if (!object.ReferenceEquals(rel, null))
                {
                    result = rel;
                    return true;
                }
            }
            catch
            {
            }

            return false;
        }

        // Estimates only. No census exists for NPC settlements. Evacuated sites have no residents.
        private static readonly int[] ResidentsByTier = { 0, 8, 16, 32, 64 };
        private const int SilverPerResident = 1000;
        private const int ResidentsPerFighter = 5;

        private static void ComputeNationMetrics(NationSnapshot ns)
        {
            double people = ns.Values[(int)Measure.Population];
            ns.Values[(int)Measure.Wealth] = people * SilverPerResident;
            ns.Values[(int)Measure.Sites] = ns.TotalCities;
            ns.Values[(int)Measure.Fighters] = Math.Round(people / ResidentsPerFighter);
            ns.Values[(int)Measure.Cohesion] = ns.TotalCities == 0 ? 0 : 100.0 * ns.StableSites / ns.TotalCities;
            ns.Values[(int)Measure.Diplomacy] = ns.TreatyCount + ns.ReconstructionAid;

            if (ns.HasMutualDefensePact || ns.TreatyCount >= 2 || ns.AverageGoodwill >= 60 || ns.AlliedCount >= 2)
            {
                ns.AccuracyTier = IntelAccuracyTier.Envoy;
            }
            else if (ns.HasTradeCompact || ns.HasCulturalFellowship || ns.AverageGoodwill >= 20)
            {
                ns.AccuracyTier = IntelAccuracyTier.TradeNetwork;
            }
            else
            {
                ns.AccuracyTier = IntelAccuracyTier.PublicEstimate;
            }

            int strain = ns.WarCount * 2 + ns.SiegedCount * 3 + ns.OccupiedCount * 2 + ns.EvacuatedCount * 2
                + (ns.IsExiled ? 4 : 0) + (ns.TemporaryCapital ? 2 : 0);
            int growth = ns.TreatyCount + ns.AlliedCount + ns.Level4Count + (ns.WarCount == 0 && ns.SiegedCount == 0 ? 1 : 0);

            if (strain >= 3)
            {
                ns.Trend = TrendDirection.Strained;
            }
            else if (growth >= 4 && strain == 0)
            {
                ns.Trend = TrendDirection.Improving;
            }
            else
            {
                ns.Trend = TrendDirection.Steady;
            }
        }

        private static void BuildFrontEntries(SituationSnapshot snap)
        {
            for (int i = 0; i < NationCount; i++)
            {
                for (int j = i + 1; j < NationCount; j++)
                {
                    RelationCell cell = snap.Matrix[i, j];
                    if (cell == null || !cell.Valid)
                    {
                        continue;
                    }

                    if (cell.Stance != DiplomacyStance.Hostile
                        && cell.Stance != DiplomacyStance.Tense)
                    {
                        continue;
                    }

                    NationSnapshot a = snap.Nations[i];
                    NationSnapshot b = snap.Nations[j];

                    // Compare the available manpower of stable settlements in the front summary.
                    double delta = a.Values[(int)Measure.Fighters] * a.Values[(int)Measure.Cohesion] / 100
                                 - b.Values[(int)Measure.Fighters] * b.Values[(int)Measure.Cohesion] / 100;

                    FrontEntry entry = new FrontEntry();
                    entry.IndexA = i;
                    entry.IndexB = j;
                    entry.Stance = cell.Stance;
                    entry.Goodwill = cell.Goodwill;
                    entry.CoalitionCeasefire = cell.CoalitionCeasefire;
                    entry.LastCause = cell.LastCause;

                    if (delta >= 12)
                    {
                        entry.Advantage = FrontAdvantage.AdvantageA;
                    }
                    else if (delta <= -12)
                    {
                        entry.Advantage = FrontAdvantage.AdvantageB;
                    }
                    else
                    {
                        entry.Advantage = FrontAdvantage.Stalemate;
                    }

                    entry.ReasonJa = BuildFrontReason(a, b, entry, true);
                    entry.ReasonEn = BuildFrontReason(a, b, entry, false);

                    snap.AllFronts.Add(entry);
                    if (cell.Stance == DiplomacyStance.Hostile)
                    {
                        snap.WarFronts.Add(entry);
                        a.ActiveWars.Add(entry);
                        b.ActiveWars.Add(entry);
                    }
                }
            }
        }

        private static string BuildFrontReason(NationSnapshot a, NationSnapshot b, FrontEntry entry, bool ja)
        {
            if (entry.CoalitionCeasefire)
            {
                return ja
                    ? "還元群への連合停戦が発動中。直接戦闘は抑制されています。"
                    : "Coalition ceasefire against the Reduction Swarm is active; direct hostilities are restrained.";
            }

            if (entry.Advantage == FrontAdvantage.AdvantageA)
            {
                return ja
                    ? string.Format("{0}が兵站・都市規模で優位（都市 {1} vs {2}、包囲被害 {3} vs {4}）。",
                        a.Meta.NationNameJa, a.TotalCities, b.TotalCities, a.SiegedCount, b.SiegedCount)
                    : string.Format("{0} holds superior logistics and urban capacity (cities {1} vs {2}, sieges {3} vs {4}).",
                        a.Meta.NationNameEn, a.TotalCities, b.TotalCities, a.SiegedCount, b.SiegedCount);
            }
            if (entry.Advantage == FrontAdvantage.AdvantageB)
            {
                return ja
                    ? string.Format("{0}が兵站・都市規模で優位（都市 {1} vs {2}、包囲被害 {3} vs {4}）。",
                        b.Meta.NationNameJa, b.TotalCities, a.TotalCities, b.SiegedCount, a.SiegedCount)
                    : string.Format("{0} holds superior logistics and urban capacity (cities {1} vs {2}, sieges {3} vs {4}).",
                        b.Meta.NationNameEn, b.TotalCities, a.TotalCities, b.SiegedCount, a.SiegedCount);
            }

            return ja
                ? string.Format("両国の戦力・補給線が拮抗（都市 {0} vs {1}）。", a.TotalCities, b.TotalCities)
                : string.Format("Forces and supply lines are evenly matched (cities {0} vs {1}).", a.TotalCities, b.TotalCities);
        }

        private static void FinalizeNationStatusAndReasons(NationSnapshot ns, SituationSnapshot snap)
        {
            if (ns.ActiveWars.Count > 0)
            {
                FrontEntry primary = ns.ActiveWars[0];
                int oppIdx = primary.IndexA == ns.Index ? primary.IndexB : primary.IndexA;
                NationMeta opp = CanonicalNations[oppIdx];
                bool isAdvantage = (primary.IndexA == ns.Index && primary.Advantage == FrontAdvantage.AdvantageA)
                    || (primary.IndexB == ns.Index && primary.Advantage == FrontAdvantage.AdvantageB);
                bool isDisadvantage = (primary.IndexA == ns.Index && primary.Advantage == FrontAdvantage.AdvantageB)
                    || (primary.IndexB == ns.Index && primary.Advantage == FrontAdvantage.AdvantageA);

                if (isAdvantage)
                {
                    ns.StatusTagJa = string.Format("対{0} 優勢", opp.ShortNameJa);
                    ns.StatusTagEn = string.Format("Adv vs {0}", opp.ShortNameEn);
                    ns.StatusTagColor = new Color(0.32f, 0.78f, 0.56f);
                }
                else if (isDisadvantage)
                {
                    ns.StatusTagJa = string.Format("対{0} 劣勢", opp.ShortNameJa);
                    ns.StatusTagEn = string.Format("Disadv vs {0}", opp.ShortNameEn);
                    ns.StatusTagColor = new Color(0.90f, 0.36f, 0.32f);
                }
                else
                {
                    ns.StatusTagJa = string.Format("対{0} 膠着", opp.ShortNameJa);
                    ns.StatusTagEn = string.Format("Stalemate vs {0}", opp.ShortNameEn);
                    ns.StatusTagColor = new Color(0.90f, 0.72f, 0.28f);
                }
            }
            else if (ns.IsExiled || ns.TemporaryCapital || ns.OccupiedCount > 0 || ns.SiegedCount > 0)
            {
                ns.StatusTagJa = "復旧中";
                ns.StatusTagEn = "Recovering";
                ns.StatusTagColor = new Color(0.90f, 0.62f, 0.28f);
            }
            else if (ns.HostileCount > 0 || ns.TenseCount > 0 || IsThreatElevated(snap.ThreatPhaseName))
            {
                ns.StatusTagJa = "警戒";
                ns.StatusTagEn = "Alert";
                ns.StatusTagColor = new Color(0.86f, 0.78f, 0.34f);
            }
            else
            {
                ns.StatusTagJa = "安定";
                ns.StatusTagEn = "Stable";
                ns.StatusTagColor = new Color(0.38f, 0.74f, 0.66f);
            }

            ns.ReasonsJa.Add("推計人口は辺境8・地方16・主要32・首都64名。避難中の都市は除外。");
            ns.ReasonsEn.Add("Residents by rank (excluding evacuated sites): 8 / 16 / 32 / 64.");
            ns.ReasonsJa.Add("推計は1名あたり銀1,000、5名に兵士1名。統治安定度は平常拠点の割合。");
            ns.ReasonsEn.Add("Estimates use 1,000 silver per resident and one fighter per five residents.");
            ns.ReasonsJa.Add("対外関係は自勢力との条約と元の領内での復興支援の合計。");
            ns.ReasonsEn.Add("Diplomacy counts player treaties and reconstruction aid to original cities.");
            if (ns.IsExiled)
            {
                ns.ReasonsJa.Add("首都を喪失し亡命政権状態。兵站と結束が大きく低下しています。");
                ns.ReasonsEn.Add("Capital lost and operating in exile; logistics and cohesion are severely reduced.");
            }
            else if (ns.TemporaryCapital)
            {
                ns.ReasonsJa.Add("本来の首都を離れ臨時首都で統治中。行政・兵站効率に負荷がかかっています。");
                ns.ReasonsEn.Add("Governing from a temporary capital; administration and logistics remain strained.");
            }
            else
            {
                ns.ReasonsJa.Add(string.Format("首都「{0}」は正常に機能しています。", ns.Meta.CapitalNameJa));
                ns.ReasonsEn.Add(string.Format("Capital {0} is operating normally.", ns.Meta.CapitalNameEn));
            }

            if (ns.SiegedCount > 0)
            {
                ns.ReasonsJa.Add(string.Format("現在 {0} 都市が還元群の包囲下にあり、復旧力・兵站が圧迫されています。", ns.SiegedCount));
                ns.ReasonsEn.Add(string.Format("{0} city(s) currently under Reduction Swarm siege, pressuring recovery and logistics.", ns.SiegedCount));
            }

            if (ns.OccupiedCount > 0 || ns.EvacuatedCount > 0)
            {
                ns.ReasonsJa.Add(string.Format("統治異常：占領 {0} / 避難 {1}。人口基盤と経済産出に影響が出ています。", ns.OccupiedCount, ns.EvacuatedCount));
                ns.ReasonsEn.Add(string.Format("Governance disruption: {0} occupied / {1} evacuated, affecting population and output.", ns.OccupiedCount, ns.EvacuatedCount));
            }

            if (ns.ActiveWars.Count > 0)
            {
                for (int i = 0; i < ns.ActiveWars.Count; i++)
                {
                    FrontEntry fe = ns.ActiveWars[i];
                    ns.ReasonsJa.Add("戦線：" + fe.ReasonJa);
                    ns.ReasonsEn.Add("Front: " + fe.ReasonEn);
                }
            }
            else
            {
                ns.ReasonsJa.Add("六国家間の全面戦争は発生しておらず、平時の建設・交易基調を維持しています。");
                ns.ReasonsEn.Add("No full-scale war with other nations; maintaining peacetime construction and trade.");
            }

            if (ns.AlliedCount > 0 || ns.TreatyCount > 0)
            {
                ns.ReasonsJa.Add(string.Format("同盟 {0} カ国・対プレイヤー条約 {1} 件が対外支援と情報確度を支えています。", ns.AlliedCount, ns.TreatyCount));
                ns.ReasonsEn.Add(string.Format("{0} ally(s) and {1} player treaty(s) bolster external support and intel accuracy.", ns.AlliedCount, ns.TreatyCount));
            }
            else
            {
                ns.ReasonsJa.Add("主要条約・同盟網が薄く、外部からの正確な戦力把握には限りがあります。");
                ns.ReasonsEn.Add("Limited treaties and alliances restrict external support and detailed intelligence.");
            }
        }

        private static void MeasurePlayer(PlayerSnapshot ps)
        {
            ps.Values[(int)Measure.Population] = ps.ColonistCount;
            ps.Values[(int)Measure.Wealth] = ps.Wealth;
            ps.Values[(int)Measure.Sites] = ps.HomeMapsCount + ps.Delegated;
            ps.Values[(int)Measure.Fighters] = ps.Fighters;
            ps.Values[(int)Measure.Cohesion] = ps.MoodSamples == 0 ? 0 : 100 * ps.MoodSum / ps.MoodSamples;
            ps.Values[(int)Measure.Diplomacy] = (double)ps.SignedTreatyCount + ps.CitiesLiberatedCount;
        }

        private static void Compare(SituationSnapshot snap)
        {
            for (int i = 0; i < snap.Maxima.Length; i++)
            {
                double max = snap.Player.Values[i];
                foreach (NationSnapshot nation in snap.Nations) max = Math.Max(max, nation.Values[i]);
                snap.Maxima[i] = i == (int)Measure.Cohesion ? 100 : max;
            }
        }

        private static void BuildPlayerSnapshot(SituationSnapshot snap)
        {
            PlayerSnapshot ps = snap.Player;
            ps.SignedTreatyCount = snap.SignedTreatyCount;
            ps.CouncilSessionsCount = snap.CouncilSessionsHeld;
            ps.CitiesLiberatedCount = snap.CitiesLiberatedCount;
            ps.ActiveSiegeCount = snap.ActiveSieges.Count;

            foreach (Map map in Find.Maps)
            {
                if (!map.IsPlayerHome) continue;
                ps.HomeMapsCount++;
                ps.Wealth += map.wealthWatcher.WealthTotal;
                ps.SilverCount += map.resourceCounter.Silver;
                ps.FoodNutritionCount += map.resourceCounter.TotalHumanEdibleNutrition;
                foreach (Building b in map.listerBuildings.allBuildingsColonist)
                    if (b is Building_Turret) ps.Turrets++;
            }
            var tiles = new List<int>();
            if (RimWorld17TerritoryBridge.CollectDelegatedTiles != null)
                RimWorld17TerritoryBridge.CollectDelegatedTiles(tiles);
            ps.Delegated = new HashSet<int>(tiles).Count;
            foreach (Pawn pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists)
            {
                ps.ColonistCount++;
                if (pawn.IsCaravanMember()) ps.CaravanCrew++;
                if (pawn.needs != null && pawn.needs.mood != null)
                {
                    ps.MoodSum += pawn.needs.mood.CurLevelPercentage;
                    ps.MoodSamples++;
                }
                if (pawn.needs != null && pawn.needs.food != null)
                    ps.DailyFood += pawn.needs.food.FoodFallPerTick * GenDate.TicksPerDay;
                if (pawn.Suspended || pawn.Downed || pawn.InMentalState || pawn.DevelopmentalStage.Baby() ||
                    pawn.WorkTagIsDisabled(WorkTags.Violent)) continue;
                ps.Fighters++;
                if (pawn.equipment != null && pawn.equipment.Primary != null) ps.Armed++;
            }
            foreach (NationMeta nation in CanonicalNations)
            {
                int goodwill;
                if (RimWorld17TechExchangeController.TryGetCultureGoodwill(nation.CultureKey, out goodwill)
                    && goodwill >= 75) ps.Friendly++;
            }
            MeasurePlayer(ps);

            if (ps.ActiveSiegeCount > 0)
            {
                ps.StatusTagJa = "防衛対応中";
                ps.StatusTagEn = "Defending";
                ps.StatusTagColor = new Color(0.90f, 0.56f, 0.26f);
                ps.Trend = TrendDirection.Strained;
            }
            else if (ps.SignedTreatyCount >= 3 || ps.CitiesLiberatedCount > 0)
            {
                ps.StatusTagJa = "拡張・連携";
                ps.StatusTagEn = "Expanding";
                ps.StatusTagColor = new Color(0.32f, 0.78f, 0.56f);
                ps.Trend = TrendDirection.Improving;
            }
            else
            {
                ps.StatusTagJa = "安定運用";
                ps.StatusTagEn = "Steady";
                ps.StatusTagColor = new Color(0.38f, 0.74f, 0.66f);
                ps.Trend = TrendDirection.Steady;
            }

            ps.NotesJa.Add("資産と備蓄は全本拠地の合計。食料日数は入植者の現在の消費量から推計。");
            ps.NotesEn.Add("Home wealth and stockpiles. Food days use current colonist needs.");
            ps.NotesJa.Add("友好は友好度75以上。対外関係のバーは条約と都市解放の合計。");
            ps.NotesEn.Add("Friendly means 75+ goodwill. Diplomacy counts treaties and liberations.");

            ps.NotesJa.Add(string.Format("外交実績：締結条約 {0} 件・合同評議会 {1} 回・解放都市 {2} 箇所。",
                ps.SignedTreatyCount, ps.CouncilSessionsCount, ps.CitiesLiberatedCount));
            ps.NotesEn.Add(string.Format("Diplomatic record: {0} treaty(s) signed, {1} council session(s), {2} city(s) liberated.",
                ps.SignedTreatyCount, ps.CouncilSessionsCount, ps.CitiesLiberatedCount));

            if (ps.ActiveSiegeCount > 0)
            {
                ps.NotesJa.Add(string.Format("現在 {0} 件の都市包囲警報が発令中です。都市防衛画面から援軍を検討してください。", ps.ActiveSiegeCount));
                ps.NotesEn.Add(string.Format("{0} active city siege alert(s). Open the City Defense window to review relief options.", ps.ActiveSiegeCount));
            }
            else
            {
                ps.NotesJa.Add("現在、緊急の都市包囲は発生していません。条約締結と備蓄拡充の好機です。");
                ps.NotesEn.Add("No active city sieges. Good opportunity to expand treaties and stockpiles.");
            }
        }

        private static bool IsThreatElevated(string phaseName)
        {
            return string.Equals(phaseName, "Raiding", StringComparison.OrdinalIgnoreCase)
                || string.Equals(phaseName, "Siege", StringComparison.OrdinalIgnoreCase)
                || string.Equals(phaseName, "Cataclysm", StringComparison.OrdinalIgnoreCase);
        }

        private void DrawHeader(Rect rect, SituationSnapshot snap, bool ja)
        {
            Widgets.DrawBoxSolid(rect, PanelBgColor);
            DrawBorder(rect, BorderColor);

            Rect topRow = new Rect(rect.x + 12f, rect.y + 4f, rect.width - 24f, 28f);
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = Color.white;
            string title = ja
                ? "6国の情勢と外交"
                : "Six nations";
            WindowUi.Label(new Rect(topRow.x, topRow.y, topRow.width - 360f, topRow.height), title);

            Text.Font = GameFont.Small;
            if (snap.CampaignActive && (detailsOpen || activeTab != SituationTab.Nations))
            {
                float rightX = topRow.xMax;

                string siegeText = ja
                    ? string.Format("包囲中: {0}", snap.ActiveSieges.Count)
                    : string.Format("Sieges: {0}", snap.ActiveSieges.Count);
                Color siegeColor = snap.ActiveSieges.Count > 0
                    ? new Color(0.86f, 0.30f, 0.26f)
                    : new Color(0.24f, 0.30f, 0.36f);
                Rect siegeRect = new Rect(rightX - 96f, topRow.y + 2f, 96f, 24f);
                DrawBadge(siegeRect, siegeText, siegeColor);
                rightX = siegeRect.x - 8f;

                string phaseLabel = GetThreatPhaseLabel(snap.ThreatPhaseName, ja);
                string threatText = ja
                    ? string.Format("還元群: {0}", phaseLabel)
                    : string.Format("Swarm: {0}", phaseLabel);
                Color threatColor = GetThreatPhaseColor(snap.ThreatPhaseName);
                Rect threatRect = new Rect(rightX - 134f, topRow.y + 2f, 134f, 24f);
                DrawBadge(threatRect, threatText, threatColor);
                rightX = threatRect.x - 8f;

                string dayText = string.Format("Day {0}", snap.CurrentDay);
                Rect dayRect = new Rect(rightX - 88f, topRow.y + 2f, 88f, 24f);
                DrawBadge(dayRect, dayText, new Color(0.22f, 0.32f, 0.44f));
            }

            Rect bottomRow = new Rect(rect.x + 12f, rect.y + 34f, rect.width - 24f, 26f);
            float tabW = Mathf.Min(210f, (bottomRow.width - 288f) / 3f);
            DrawTabButton(
                new Rect(bottomRow.x, bottomRow.y, tabW, 24f),
                ja ? "6指標" : "Six metrics",
                SituationTab.Nations);
            DrawTabButton(
                new Rect(bottomRow.x + tabW + 8f, bottomRow.y, tabW, 24f),
                ja ? "外交関係" : "Diplomacy",
                SituationTab.Matrix);
            DrawTabButton(
                new Rect(bottomRow.x + (tabW + 8f) * 2f, bottomRow.y, tabW + 10f, 24f),
                ja ? "前線と記録" : "Fronts & log",
                SituationTab.Fronts);

            string modeLabel = this.fullDisclosureMode
                ? (ja ? "情報モード：推計の中心値" : "Intel Mode: Central Estimates")
                : (ja ? "情報モード：推定帯・確度重視" : "Intel Mode: Estimated Ranges");

            Rect modeRect = new Rect(bottomRow.xMax - 250f, bottomRow.y, 250f, 24f);
            GUI.color = this.fullDisclosureMode ? new Color(0.86f, 0.94f, 1f) : new Color(0.95f, 0.90f, 0.72f);
            if (WindowUi.ButtonText(modeRect, modeLabel))
            {
                this.fullDisclosureMode = !this.fullDisclosureMode;
            }
            GUI.color = Color.white;
        }

        private void DrawTabButton(Rect rect, string label, SituationTab tab)
        {
            bool selected = this.activeTab == tab;
            Color bg = selected ? new Color(0.26f, 0.40f, 0.56f, 0.98f) : new Color(0.16f, 0.19f, 0.24f, 0.95f);
            Widgets.DrawBoxSolid(rect, bg);
            DrawBorder(rect, selected ? new Color(0.56f, 0.78f, 0.98f) : BorderColor);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = selected ? Color.white : MutedTextColor;
            WindowUi.Label(rect, label);
            GUI.color = Color.white;
            if (Widgets.ButtonInvisible(rect))
            {
                this.activeTab = tab;
            }
        }

        private void DrawInactiveCampaignPanel(Rect rect, bool ja)
        {
            Widgets.DrawBoxSolid(rect, PanelBgColor);
            DrawBorder(rect, BorderColor);

            Rect center = new Rect(rect.x + 120f, rect.y + 120f, rect.width - 240f, 260f);
            Widgets.DrawBoxSolid(center, CardBgColor);
            DrawBorder(center, BorderColor);

            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = Color.white;
            WindowUi.Label(
                new Rect(center.x + 20f, center.y + 28f, center.width - 40f, 36f),
                ja ? "継承圏キャンペーンはまだ開始されていません" : "Inheritance Sphere Campaign Not Started");

            Text.Font = GameFont.Small;
            GUI.color = MutedTextColor;
            WindowUi.Label(
                new Rect(center.x + 30f, center.y + 74f, center.width - 60f, 64f),
                ja
                    ? "キャンペーンが始まると、6国家の情勢・国力・外交関係を確認できます。"
                    : "Nation status, power and relations appear when the campaign starts.");

            GUI.color = Color.white;
            Rect startBtn = new Rect(center.center.x - 160f, center.y + 162f, 320f, 40f);
            if (Prefs.DevMode && WindowUi.ButtonText(startBtn, ja ? "継承圏キャンペーンを開始する（星墓ルート）" : "Activate Campaign (Starmound Route)"))
            {
                TryActivateCampaign("starmound", ja);
            }
        }

        private static void TryActivateCampaign(string routeId, bool ja)
        {
            try
            {
                RimWorld17LiveCampaignController liveCtrl = RimWorld17LiveCampaignController.Current;
                if (liveCtrl == null)
                {
                    Messages.Message(
                        ja ? "キャンペーン制御コントローラが見つかりません。" : "Campaign controller is unavailable.",
                        MessageTypeDefOf.RejectInput,
                        false);
                    return;
                }

                bool ok = liveCtrl.ActivateCampaign(routeId);
                Messages.Message(
                    ok
                        ? (ja ? "継承圏キャンペーンを開始しました。" : "Inheritance Sphere campaign activated.")
                        : (ja ? "キャンペーンの開始に失敗しました。" : "Failed to activate campaign."),
                    ok ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput,
                    false);
            }
            catch
            {
                Messages.Message(
                    ja ? "キャンペーン開始処理中にエラーが発生しました。" : "Error while activating campaign.",
                    MessageTypeDefOf.RejectInput,
                    false);
            }
        }

        private void DrawNationsTab(Rect rect, SituationSnapshot snap, bool ja)
        {
            float leftWidth = Mathf.Min(320f, rect.width * 0.32f);
            Rect leftRect = new Rect(rect.x, rect.y, leftWidth, rect.height);
            Rect rightRect = new Rect(leftRect.xMax + 10f, rect.y, rect.width - leftWidth - 10f, rect.height);

            DrawNationListPane(leftRect, snap, ja);
            DrawNationDetailPane(rightRect, snap, ja);
        }

        private void DrawNationListPane(Rect rect, SituationSnapshot snap, bool ja)
        {
            Widgets.DrawBoxSolid(rect, PanelBgColor);
            DrawBorder(rect, BorderColor);

            Rect inner = rect.ContractedBy(8f);
            float cardHeight = 40f;
            float playerCardHeight = 40f;
            float spacing = 8f;
            float viewHeight = playerCardHeight + spacing + NationCount * (cardHeight + spacing);
            Rect viewRect = new Rect(0f, 0f, inner.width - 20f, Mathf.Max(inner.height, viewHeight));

            WindowUi.BeginScrollView(inner, ref this.leftListScrollPos, viewRect, true);
            try
            {
                float curY = 0f;
                DrawPlayerCard(new Rect(0f, curY, viewRect.width, playerCardHeight), snap.Player, ja);
                curY += playerCardHeight + spacing;

                for (int i = 0; i < NationCount; i++)
                {
                    DrawNationCard(new Rect(0f, curY, viewRect.width, cardHeight), snap.Nations[i], ja);
                    curY += cardHeight + spacing;
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawPlayerCard(Rect rect, PlayerSnapshot player, bool ja)
        {
            DrawParty(rect, PlayerSelectionIndex, new Color(.95f,.78f,.28f),
                Faction.OfPlayer.Name ?? (ja ? "自勢力" : "Colony"), ja ? "自勢力" : "Player");
        }

        private void DrawNationCard(Rect rect, NationSnapshot ns, bool ja)
        {
            var nation = RimWorld17TerritoryGovernanceAndIndependenceController.NationFaction(ns.Meta.CultureKey);
            string stance = nation != null && nation.PlayerRelationKind == FactionRelationKind.Ally ? (ja ? "友好" : "Friendly") :
                nation != null && nation.PlayerRelationKind == FactionRelationKind.Hostile ? (ja ? "敵対" : "Hostile") :
                (ja ? "中立" : "Neutral");
            DrawParty(rect, ns.Index, ns.Meta.AccentColor, ja ? ns.Meta.NationNameJa : ns.Meta.NationNameEn, stance);
        }

        private void DrawParty(Rect rect, int index, Color accent, string name, string stance)
        {
            Widgets.DrawBoxSolid(rect, selectedNationIndex == index ? CardSelectedBgColor : CardBgColor);
            Widgets.DrawHighlightIfMouseover(rect);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            Text.WordWrap = false;
            GUI.color = accent;
            WindowUi.Label(new Rect(8, rect.y, 24, rect.height), "●");
            GUI.color = Color.white;
            WindowUi.Label(new Rect(32, rect.y, rect.width - 112, rect.height), name);
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = MutedTextColor;
            WindowUi.Label(new Rect(rect.xMax - 80, rect.y, 74, rect.height), stance);
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.WordWrap = true;
            if (Widgets.ButtonInvisible(rect))
            {
                selectedNationIndex = index;
                detailsOpen = false;
                rightDetailScrollPos = Vector2.zero;
            }
        }

        private void DrawNationDetailPane(Rect rect, SituationSnapshot snap, bool ja)
        {
            Widgets.DrawBoxSolid(rect, PanelBgColor);
            DrawBorder(rect, BorderColor);

            if (!detailsOpen)
            {
                var party = selectedNationIndex == PlayerSelectionIndex ? (Metrics)snap.Player : snap.Nations[selectedNationIndex];
                Color accent = party is PlayerSnapshot ? new Color(.92f,.76f,.28f) : ((NationSnapshot)party).Meta.AccentColor;
                DrawMetrics(new Rect(rect.x + 12, rect.y + 12, rect.width - 24, rect.height - 68), snap, party, ja, accent);
                Text.Anchor = TextAnchor.UpperLeft;
                var button = new Rect(rect.x + 12, rect.yMax - 46, rect.width - 24, 34);
                TooltipHandler.TipRegion(button, ja ? "根拠・条約・外交操作" : "Sources, treaties and actions");
                if (WindowUi.ButtonText(button, ja ? "詳細メモ ▾" : "Details & actions ▾")) detailsOpen = true;
                return;
            }

            if (this.selectedNationIndex == PlayerSelectionIndex)
            {
                DrawPlayerDetailPane(rect, snap, ja);
                return;
            }

            int idx = Mathf.Clamp(this.selectedNationIndex, 0, NationCount - 1);
            NationSnapshot ns = snap.Nations[idx];

            Rect actionBar = new Rect(rect.x + 12f, rect.yMax - 46f, rect.width - 24f, 34f);
            Rect scrollOuter = new Rect(rect.x + 12f, rect.y + 10f, rect.width - 24f, rect.height - 64f);

            Text.Font = GameFont.Small;
            var lines = ja ? ns.ReasonsJa : ns.ReasonsEn;
            float contentHeight = 476f + NotesHeight(lines, scrollOuter.width - 16f);
            rightDetailScrollPos.y = Mathf.Clamp(rightDetailScrollPos.y, 0f, Mathf.Max(0f, contentHeight - scrollOuter.height));
            Rect viewRect = new Rect(0f, 0f, scrollOuter.width - 16f, Mathf.Max(scrollOuter.height, contentHeight));

            WindowUi.BeginScrollView(scrollOuter, ref this.rightDetailScrollPos, viewRect, true);
            try
            {
                float curY = 0f;

                Rect headerCard = new Rect(0f, curY, viewRect.width, 82f);
                Widgets.DrawBoxSolid(headerCard, CardBgColor);
                Widgets.DrawBoxSolid(new Rect(headerCard.x, headerCard.y, 8f, headerCard.height), ns.Meta.AccentColor);
                DrawBorder(headerCard, BorderColor);

                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = Color.white;
                string title = ja
                    ? string.Format("{0}  —  {1}文化", ns.Meta.NationNameJa, ns.Meta.CultureNameJa)
                    : string.Format("{0}  —  {1} Culture", ns.Meta.NationNameEn, ns.Meta.CultureNameEn);
                WindowUi.Label(new Rect(headerCard.x + 18f, headerCard.y + 8f, headerCard.width - 220f, 28f), title);

                DrawBadge(
                    new Rect(headerCard.xMax - 196f, headerCard.y + 10f, 184f, 24f),
                    ja ? ns.StatusTagJa : ns.StatusTagEn,
                    ns.StatusTagColor);

                Text.Font = GameFont.Small;
                GUI.color = MutedTextColor;
                string capDetail = string.Format(ja
                    ? "拠点 {0} 箇所　首都 {1}・主要 {2}・地方 {3}・辺境 {4}"
                    : "{0} sites   Capital {1}   Major {2}   Regional {3}   Frontier {4}",
                    ns.TotalCities, ns.Level4Count, ns.Level3Count, ns.Level2Count, ns.Level1Count);
                WindowUi.Label(new Rect(headerCard.x + 18f, headerCard.y + 42f, headerCard.width - 260f, 24f), capDetail);

                string accBadge = this.fullDisclosureMode
                    ? (ja ? string.Format("情報：推計の中心値（Day {0}）", snap.CurrentDay) : string.Format("Intel: Central estimate (Day {0})", snap.CurrentDay))
                    : string.Format("{0}（Day {1}）", GetAccuracyBadgeText(ns.AccuracyTier, ja), snap.CurrentDay);
                DrawBadge(
                    new Rect(headerCard.xMax - 236f, headerCard.y + 44f, 224f, 24f),
                    accBadge,
                    GetAccuracyColor(ns.AccuracyTier, this.fullDisclosureMode));

                curY += 92f;

                DrawSectionHeader(new Rect(0f, curY, viewRect.width, 24f),
                    ja ? "勢力別の比較" : "Faction comparison",
                    ja ? "割合は実測値" : "Actual percentages");
                curY += 28f;
                DrawMetrics(new Rect(0f, curY, viewRect.width, 212f), snap, ns, ja, ns.Meta.AccentColor);
                curY += 222f;

                DrawSectionHeader(new Rect(0f, curY, viewRect.width, 24f),
                    ja ? "対プレイヤー条約・協定状況" : "Signed Treaties with Player",
                    string.Empty);
                curY += 28f;

                Rect treatyBox = new Rect(0f, curY, viewRect.width, 46f);
                Widgets.DrawBoxSolid(treatyBox, CardBgColor);
                DrawBorder(treatyBox, BorderColor);
                float pillW = (treatyBox.width - 40f) / 3f;
                DrawTreatyPill(new Rect(treatyBox.x + 10f, treatyBox.y + 9f, pillW, 28f),
                    ja ? "通商条約" : "Trade Compact", ns.HasTradeCompact, ja);
                DrawTreatyPill(new Rect(treatyBox.x + 20f + pillW, treatyBox.y + 9f, pillW, 28f),
                    ja ? "文化交流協定" : "Cultural Fellowship", ns.HasCulturalFellowship, ja);
                DrawTreatyPill(new Rect(treatyBox.x + 30f + pillW * 2f, treatyBox.y + 9f, pillW, 28f),
                    ja ? "相互防衛条約" : "Mutual Defense Pact", ns.HasMutualDefensePact, ja);

                curY += 56f;

                Notes(curY, viewRect.width, lines, ja);
            }
            finally
            {
                Widgets.EndScrollView();
            }

            DrawNationActionBar(actionBar, ns, ja);
        }

        private bool detailsOpen;

        private float NotesHeight(List<string> lines, float width)
        {
            float height = 0;
            if (detailsOpen)
                foreach (string line in lines) height += Text.CalcHeight(line, width - 24f) + 8f;
            return height;
        }

        private void Notes(float y, float width, List<string> lines, bool ja)
        {
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
            var button = new Rect(0, y, width, 34f);
            TooltipHandler.TipRegion(button, ja ? "数値の根拠と最近の変化" : "Estimates and recent changes");
            if (WindowUi.ButtonText(button, detailsOpen ? (ja ? "詳細を閉じる ▴" : "Hide details ▴") :
                (ja ? "詳細を開く ▾" : "Show details ▾")))
            { detailsOpen = !detailsOpen; return; }
            if (!detailsOpen) return;
            y += 44f;
            foreach (string line in lines)
            {
                float h = Text.CalcHeight(line, width - 24f);
                WindowUi.Label(new Rect(12f, y, width - 24f, h), line);
                y += h + 8f;
            }
        }

        private void DrawPlayerDetailPane(Rect rect, SituationSnapshot snap, bool ja)
        {
            PlayerSnapshot ps = snap.Player;
            Rect actionBar = new Rect(rect.x + 12f, rect.yMax - 46f, rect.width - 24f, 34f);
            Rect scrollOuter = new Rect(rect.x + 12f, rect.y + 10f, rect.width - 24f, rect.height - 64f);

            Text.Font = GameFont.Small;
            var lines = ja ? ps.NotesJa : ps.NotesEn;
            float contentHeight = 396f + NotesHeight(lines, scrollOuter.width - 16f);
            rightDetailScrollPos.y = Mathf.Clamp(rightDetailScrollPos.y, 0f, Mathf.Max(0f, contentHeight - scrollOuter.height));
            Rect viewRect = new Rect(0f, 0f, scrollOuter.width - 16f, Mathf.Max(scrollOuter.height, contentHeight));

            WindowUi.BeginScrollView(scrollOuter, ref this.rightDetailScrollPos, viewRect, true);
            try
            {
                float curY = 0f;

                Rect headerCard = new Rect(0f, curY, viewRect.width, 82f);
                Widgets.DrawBoxSolid(headerCard, CardBgColor);
                Widgets.DrawBoxSolid(new Rect(headerCard.x, headerCard.y, 8f, headerCard.height), new Color(0.95f, 0.78f, 0.28f));
                DrawBorder(headerCard, BorderColor);

                Text.Font = GameFont.Medium;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = Color.white;
                WindowUi.Label(
                    new Rect(headerCard.x + 18f, headerCard.y + 8f, headerCard.width - 210f, 28f),
                    ja ? "自勢力（プレイヤー共同体） — 実測データ" : "Player colony — Measured Data");

                DrawBadge(
                    new Rect(headerCard.xMax - 170f, headerCard.y + 10f, 158f, 24f),
                    ja ? ps.StatusTagJa : ps.StatusTagEn,
                    ps.StatusTagColor);

                Text.Font = GameFont.Small;
                GUI.color = MutedTextColor;
                string summary = ja
                    ? string.Format("本拠地 {0} 箇所　入植者 {1} 名　備蓄の銀 {2:N0}　食料 {3:N1} 栄養",
                        ps.HomeMapsCount, ps.ColonistCount, ps.SilverCount, ps.FoodNutritionCount)
                    : string.Format("Homes {0}   Colonists {1}   Silver {2:N0}   Nutrition {3:N1}",
                        ps.HomeMapsCount, ps.ColonistCount, ps.SilverCount, ps.FoodNutritionCount);
                var summaryRect = new Rect(headerCard.x + 18f, headerCard.y + 44f, headerCard.width - 36f, 24f);
                WindowUi.Label(summaryRect, (ja ? "包囲：" : "Sieges: ") + (ps.ActiveSiegeCount == 0 ?
                    (ja ? "なし" : "None") : ps.ActiveSiegeCount.ToString()));
                TooltipHandler.TipRegion(summaryRect, summary);

                curY += 92f;

                DrawSectionHeader(new Rect(0f, curY, viewRect.width, 24f),
                    ja ? "勢力別の比較" : "Faction comparison",
                    ja ? "割合は実測値" : "Actual percentages");
                curY += 28f;
                DrawMetrics(new Rect(0f, curY, viewRect.width, 212f), snap, ps, ja, new Color(0.92f, 0.76f, 0.28f));
                curY += 222f;

                Notes(curY, viewRect.width, lines, ja);
            }
            finally
            {
                Widgets.EndScrollView();
            }

            float btnW = (actionBar.width - 12f) / 2f;
            if (WindowUi.ButtonText(new Rect(actionBar.x, actionBar.y, btnW, actionBar.height),
                ja ? "六国家条約" : "Open Six-Nation Treaties"))
            {
                OpenTreatyWindow();
            }
            if (WindowUi.ButtonText(new Rect(actionBar.x + btnW + 12f, actionBar.y, btnW, actionBar.height),
                ja ? "都市防衛" : "Open City Defense"))
            {
                OpenCityDefenseWindow();
            }
        }

        private static readonly string[] NamesJa = { "人口", "経済・備蓄", "兵站", "軍事", "結束", "対外関係" };
        private static readonly string[] NamesEn = { "Population", "Economy", "Logistics", "Military", "Cohesion", "Diplomacy" };

        private static string PlayerValue(PlayerSnapshot p, Measure measure, bool ja)
        {
            switch (measure)
            {
                case Measure.Population:
                    return p.ColonistCount.ToString("N0") + (ja ? " 名" : p.ColonistCount == 1 ? " colonist" : " colonists");
                case Measure.Wealth:
                    string days = p.DailyFood > 0 ? string.Format(ja ? "約{0:N1}日分" : "~{0:N1} days", p.FoodNutritionCount / p.DailyFood) : "—";
                    return string.Format(ja ? "資産 {0:N0}（銀 {1:N0} / 食料 {2}）"
                        : "Wealth {0:N0}   Silver {1:N0}   Food {2}", p.Wealth, p.SilverCount, days);
                case Measure.Sites:
                    return string.Format(ja ? "拠点 {0} 箇所（委任 {1}）・キャラバン {2} 名"
                        : "Sites {0} ({1} delegated)   Caravan crew {2}", p.HomeMapsCount + p.Delegated, p.Delegated, p.CaravanCrew);
                case Measure.Fighters:
                    return string.Format(ja ? "戦闘可能 {0} 名（武装 {1} 名）・タレット {2} 基"
                        : "Fighters {0} ({1} armed)   Turrets {2}", p.Fighters, p.Armed, p.Turrets);
                case Measure.Cohesion:
                    return string.Format(ja ? "平均ムード {0}（包囲 {1} 件）" : "Mean mood {0}   Sieges {1}",
                        p.MoodSamples == 0 ? "—" : p.Values[(int)measure].ToString("0.#") + "%", p.ActiveSiegeCount);
                default:
                    return string.Format(ja ? "友好 {0} / 6・条約 {1} 件・解放 {2} 都市"
                        : "Friendly {0} / 6   Treaties {1}   Liberated {2}", p.Friendly, p.SignedTreatyCount, p.CitiesLiberatedCount);
            }
        }

        private string NationValue(NationSnapshot n, Measure measure, bool ja)
        {
            double value = n.Values[(int)measure];
            switch (measure)
            {
                case Measure.Sites:
                    return string.Format(ja ? "拠点 {0} 箇所・稼働中の補給線 {1} 本"
                        : "{0} sites   {1} open supply lines", n.TotalCities, n.SupplyLines);
                case Measure.Cohesion:
                    return string.Format(ja ? "統治安定度 {0}（平常 {1} / {2}）"
                        : "Stability {0}   Stable sites {1} / {2}", n.TotalCities == 0 ? "—" : value.ToString("0.#") + "%", n.StableSites, n.TotalCities);
                case Measure.Diplomacy:
                    return string.Format(ja ? "同盟 {0} 国・条約 {1} 件・復興支援 {2} 件"
                        : "Allies {0}   Treaties {1}   Reconstruction aid {2}", n.AlliedCount, n.TreatyCount, n.ReconstructionAid);
            }
            string units = measure == Measure.Wealth ? (ja ? " 銀換算" : " silver")
                : measure == Measure.Fighters ? (ja ? " 名" : " fighters") : (ja ? " 名" : " people");
            string prefix = ja ? (n.AccuracyTier == IntelAccuracyTier.PublicEstimate ? "概算 " : "推計 ") : "Est. ";
            decimal error = fullDisclosureMode ? 0 : GetErrorRate(n.AccuracyTier);
            string range = error == 0 || value == 0 ? "" :
                string.Format("  ({0:N0} - {1:N0})", Math.Floor((decimal)value * (1 - error)), Math.Ceiling((decimal)value * (1 + error)));
            return prefix + value.ToString("N0") + units + range;
        }

        private static float Fraction(SituationSnapshot snap, Metrics data, int index)
        {
            return snap.Maxima[index] > 0 ? (float)(data.Values[index] / snap.Maxima[index]) : 0f;
        }

        private readonly Rect[] metricRows = new Rect[6];
        private Rect metricPanel;
        private void DrawMetrics(Rect box, SituationSnapshot snap, Metrics data, bool ja, Color accent)
        {
            Widgets.DrawBoxSolid(box, CardBgColor);
            DrawBorder(box, BorderColor);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = Color.white;
            var player = data as PlayerSnapshot;
            metricPanel = box;
            for (int i = 0; i < data.Values.Length; i++)
            {
                var measure = (Measure)i;
                string label = (ja ? NamesJa : NamesEn)[i];
                string value = player != null ? PlayerValue(player, measure, ja) : NationValue((NationSnapshot)data, measure, ja);
                float pitch = (metricPanel.height - 12f) / data.Values.Length;
                float y = box.y + 6f + i * pitch;
                Rect name = new Rect(box.x + 12f, y, 116f, 26f);
                Rect detail = new Rect(name.xMax, y, box.width - 140f, 26f);
                Rect track = new Rect(detail.x, y + 26f, detail.width, 4f);
                metricRows[i] = new Rect(name.x, y, track.xMax-name.x, 30);
                float ratio = Fraction(snap, data, i);
                WindowUi.Label(name, label);
                WindowUi.Label(detail, value);
                if (Text.CalcSize(value).x > detail.width - 2f) TooltipHandler.TipRegion(detail, value);
                Widgets.DrawBoxSolid(track, BarTrackColor);
                if (ratio > 0) Widgets.DrawBoxSolid(new Rect(track.x, track.y, track.width * ratio, track.height), accent);
            }
        }
        private void DrawNationActionBar(Rect rect, NationSnapshot ns, bool ja)
        {
            float gap = 8f;
            float btnW = (rect.width - gap * 3f) / 4f;

            if (WindowUi.ButtonText(new Rect(rect.x, rect.y, btnW, rect.height),
                ja ? "首都を表示" : "Show capital"))
            {
                TryFocusCapital(ns, ja);
            }

            if (WindowUi.ButtonText(new Rect(rect.x + (btnW + gap), rect.y, btnW, rect.height),
                ja ? "贈り物と協定" : "Gifts and terms"))
            {
                TrySendGoodwillEnvoy(ns, ja);
            }

            if (WindowUi.ButtonText(new Rect(rect.x + (btnW + gap) * 2f, rect.y, btnW, rect.height),
                ja ? "六国家条約" : "Six-Nation Treaties"))
            {
                OpenTreatyWindow();
            }

            if (WindowUi.ButtonText(new Rect(rect.x + (btnW + gap) * 3f, rect.y, btnW, rect.height),
                ja ? "都市防衛" : "City Defense"))
            {
                OpenCityDefenseWindow();
            }
        }

        private static void TryFocusCapital(NationSnapshot ns, bool ja)
        {
            try
            {
                RimWorld17LiveCampaignController liveCtrl = RimWorld17LiveCampaignController.Current;
                if (liveCtrl == null)
                {
                    return;
                }

                string targetCity = ns.IsExiled ? null : ns.CapitalCityId;
                bool ok = !string.IsNullOrEmpty(targetCity) && liveCtrl.FocusCityOnWorldMap(targetCity);
                if (!ok)
                {
                    Messages.Message(
                        ja ? "対象首都を世界地図上で特定できませんでした。" : "Could not focus the capital city on the world map.",
                        MessageTypeDefOf.NeutralEvent,
                        false);
                }
            }
            catch
            {
                Messages.Message(
                    ja ? "世界地図への移動に失敗しました。" : "Failed to focus city on world map.",
                    MessageTypeDefOf.RejectInput,
                    false);
            }
        }

        private static void TrySendGoodwillEnvoy(NationSnapshot ns, bool ja)
        {
            try
            {
                RimWorld17LiveCampaignController liveCtrl = RimWorld17LiveCampaignController.Current;
                if (liveCtrl == null)
                {
                    return;
                }

                string targetId = !string.IsNullOrEmpty(ns.ResolvedNationId) ? ns.ResolvedNationId : ns.Meta.CultureKey;
                RimWorld17ExchangeWorld11.Menu(targetId);
            }
            catch
            {
                Messages.Message(
                    ja ? "親善使節の派遣に失敗しました。" : "Failed to send goodwill envoy.",
                    MessageTypeDefOf.RejectInput,
                    false);
            }
        }

        private static void OpenTreatyWindow()
        {
            try
            {
                Find.WindowStack.Add(new RimWorld17SixNationTreatyWindow());
            }
            catch
            {
            }
        }

        private static void OpenCityDefenseWindow()
        {
            try
            {
                Find.WindowStack.Add(new RimWorld17CityDefenseWindow());
            }
            catch
            {
            }
        }

        private void DrawMatrixTab(Rect rect, SituationSnapshot snap, bool ja)
        {
            Widgets.DrawBoxSolid(rect, PanelBgColor);
            DrawBorder(rect, BorderColor);

            float padding = 12f;
            float legendH = 26f;
            float detailH = 166f;
            float gridTop = rect.y + padding + legendH + 6f;
            float gridH = Mathf.Max(260f, rect.height - padding * 2f - legendH - detailH - 18f);
            Rect legendRect = new Rect(rect.x + padding, rect.y + padding, rect.width - padding * 2f, legendH);
            Rect gridRect = new Rect(rect.x + padding, gridTop, rect.width - padding * 2f, gridH);
            Rect detailRect = new Rect(rect.x + padding, gridRect.yMax + 10f, rect.width - padding * 2f, detailH);

            DrawMatrixLegend(legendRect, ja);
            DrawMatrixGrid(gridRect, snap, ja);
            DrawMatrixDetailBox(detailRect, snap, ja);
        }

        private static void DrawMatrixLegend(Rect rect, bool ja)
        {
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = Color.white;
            WindowUi.Label(new Rect(rect.x, rect.y, 260f, rect.height),
                ja ? "六国家 外交関係（セルをクリックで詳細）" : "Six-Nation Diplomacy (Click any cell)");

            DiplomacyStance[] stances = new DiplomacyStance[]
            {
                DiplomacyStance.Allied,
                DiplomacyStance.NonAggression,
                DiplomacyStance.Neutral,
                DiplomacyStance.Tense,
                DiplomacyStance.Hostile,
                DiplomacyStance.Truce
            };

            float badgeW = 92f;
            float x = rect.xMax - stances.Length * (badgeW + 6f) + 6f;
            for (int i = 0; i < stances.Length; i++)
            {
                DrawBadge(
                    new Rect(x + i * (badgeW + 6f), rect.y + 2f, badgeW, 22f),
                    GetStanceLabel(stances[i], ja),
                    GetStanceColor(stances[i]));
            }
        }

        private void DrawMatrixGrid(Rect rect, SituationSnapshot snap, bool ja)
        {
            float rowHeaderW = 168f;
            float colHeaderH = 34f;
            float cellW = (rect.width - rowHeaderW) / NationCount;
            float cellH = (rect.height - colHeaderH) / NationCount;

            Rect corner = new Rect(rect.x, rect.y, rowHeaderW, colHeaderH);
            Widgets.DrawBoxSolid(corner, CardBgColor);
            DrawBorder(corner, BorderColor);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = MutedTextColor;
            WindowUi.Label(corner, ja ? "国家 A ＼ 国家 B" : "Nation A \\ Nation B");

            for (int c = 0; c < NationCount; c++)
            {
                NationMeta meta = CanonicalNations[c];
                Rect hRect = new Rect(rect.x + rowHeaderW + c * cellW, rect.y, cellW, colHeaderH);
                Widgets.DrawBoxSolid(hRect, CardBgColor);
                Widgets.DrawBoxSolid(new Rect(hRect.x, hRect.y, hRect.width, 4f), meta.AccentColor);
                DrawBorder(hRect, BorderColor);
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = Color.white;
                WindowUi.Label(hRect, ja ? meta.ShortNameJa : meta.ShortNameEn);
            }

            for (int r = 0; r < NationCount; r++)
            {
                NationMeta rowMeta = CanonicalNations[r];
                float ry = rect.y + colHeaderH + r * cellH;
                Rect rhRect = new Rect(rect.x, ry, rowHeaderW, cellH);
                Widgets.DrawBoxSolid(rhRect, CardBgColor);
                Widgets.DrawBoxSolid(new Rect(rhRect.x, rhRect.y, 5f, rhRect.height), rowMeta.AccentColor);
                DrawBorder(rhRect, BorderColor);
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = Color.white;
                WindowUi.Label(new Rect(rhRect.x + 10f, rhRect.y, rhRect.width - 14f, rhRect.height),
                    ja ? rowMeta.NationNameJa : rowMeta.NationNameEn);

                for (int c = 0; c < NationCount; c++)
                {
                    Rect cellRect = new Rect(rect.x + rowHeaderW + c * cellW, ry, cellW, cellH);
                    if (r == c)
                    {
                        Color diagBg = new Color(rowMeta.AccentColor.r * 0.38f, rowMeta.AccentColor.g * 0.38f, rowMeta.AccentColor.b * 0.38f, 0.95f);
                        Widgets.DrawBoxSolid(cellRect, diagBg);
                        DrawBorder(cellRect, BorderColor);
                        Text.Font = GameFont.Small;
                        Text.Anchor = TextAnchor.MiddleCenter;
                        GUI.color = Color.white;
                        WindowUi.Label(cellRect, ja ? rowMeta.ShortNameJa : rowMeta.ShortNameEn);
                        continue;
                    }

                    RelationCell cell = snap.Matrix[r, c];
                    Color bg = GetStanceColor(cell.Stance);
                    Widgets.DrawBoxSolid(cellRect, new Color(bg.r, bg.g, bg.b, 0.72f));
                    Widgets.DrawHighlightIfMouseover(cellRect);

                    bool isSelected = (this.selectedMatrixRow == r && this.selectedMatrixCol == c)
                        || (this.selectedMatrixRow == c && this.selectedMatrixCol == r);
                    DrawBorder(cellRect, isSelected ? Color.white : BorderColor);

                    string sign = cell.Goodwill > 0 ? "+" : string.Empty;
                    string cellText = string.Format("{0} {1}{2}", GetStanceLabel(cell.Stance, ja), sign, cell.Goodwill);
                    if (cell.CoalitionCeasefire)
                    {
                        cellText = cellText + (ja ? " [停戦]" : " [Truce]");
                    }

                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    GUI.color = Color.white;
                    WindowUi.Label(cellRect, cellText);

                    if (Widgets.ButtonInvisible(cellRect))
                    {
                        this.selectedMatrixRow = r;
                        this.selectedMatrixCol = c;
                    }
                }
            }
            GUI.color = Color.white;
        }

        private void DrawMatrixDetailBox(Rect rect, SituationSnapshot snap, bool ja)
        {
            Widgets.DrawBoxSolid(rect, CardBgColor);
            DrawBorder(rect, BorderColor);

            int r = Mathf.Clamp(this.selectedMatrixRow, 0, NationCount - 1);
            int c = Mathf.Clamp(this.selectedMatrixCol, 0, NationCount - 1);
            if (r == c)
            {
                c = (r + 1) % NationCount;
            }

            NationSnapshot a = snap.Nations[r];
            NationSnapshot b = snap.Nations[c];
            RelationCell cell = snap.Matrix[r, c];

            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = Color.white;
            string pairTitle = ja
                ? string.Format("{0}（{1}）  ⇔  {2}（{3}）", a.Meta.NationNameJa, a.Meta.CultureNameJa, b.Meta.NationNameJa, b.Meta.CultureNameJa)
                : string.Format("{0} ({1})  <->  {2} ({3})", a.Meta.NationNameEn, a.Meta.CultureNameEn, b.Meta.NationNameEn, b.Meta.CultureNameEn);
            WindowUi.Label(new Rect(rect.x + 14f, rect.y + 8f, rect.width - 280f, 28f), pairTitle);

            string sign = cell.Goodwill > 0 ? "+" : string.Empty;
            string stanceText = string.Format("{0} ({1}{2})", GetStanceLabel(cell.Stance, ja), sign, cell.Goodwill);
            DrawBadge(new Rect(rect.xMax - 190f, rect.y + 10f, 176f, 24f), stanceText, GetStanceColor(cell.Stance));

            Text.Font = GameFont.Small;
            GUI.color = Color.white;
            string causeText = !string.IsNullOrEmpty(cell.LastCause)
                ? cell.LastCause
                : (ja ? "特筆すべき直近変動なし" : "No recent diplomatic shift recorded");
            WindowUi.Label(new Rect(rect.x + 14f, rect.y + 42f, rect.width - 28f, 24f),
                (ja ? "直近の変化要因：" : "Last Cause: ") + causeText);

            string ceasefireText = cell.CoalitionCeasefire
                ? (ja ? "連合停戦：発動中（還元群に対する一時休戦）" : "Coalition Ceasefire: Active (truce against Reduction Swarm)")
                : (ja ? "連合停戦：なし" : "Coalition Ceasefire: None");
            GUI.color = cell.CoalitionCeasefire ? new Color(0.45f, 0.88f, 0.72f) : MutedTextColor;
            WindowUi.Label(new Rect(rect.x + 14f, rect.y + 68f, rect.width - 28f, 22f), ceasefireText);

            GUI.color = Color.white;
            string compareText = ja
                ? string.Format("都市比較：{0} {1}都市（総Lv {2}・包囲 {3}）  vs  {4} {5}都市（総Lv {6}・包囲 {7}）",
                    a.Meta.ShortNameJa, a.TotalCities, a.TotalEffectiveLevel, a.SiegedCount,
                    b.Meta.ShortNameJa, b.TotalCities, b.TotalEffectiveLevel, b.SiegedCount)
                : string.Format("Urban Comparison: {0} {1} cities (Lv {2}, siege {3})  vs  {4} {5} cities (Lv {6}, siege {7})",
                    a.Meta.ShortNameEn, a.TotalCities, a.TotalEffectiveLevel, a.SiegedCount,
                    b.Meta.ShortNameEn, b.TotalCities, b.TotalEffectiveLevel, b.SiegedCount);
            WindowUi.Label(new Rect(rect.x + 14f, rect.y + 94f, rect.width - 28f, 24f), compareText);

            float btnW = 240f;
            if (WindowUi.ButtonText(new Rect(rect.x + 14f, rect.yMax - 38f, btnW, 28f),
                ja ? string.Format("{0}の詳細を表示", a.Meta.NationNameJa) : string.Format("Inspect {0}", a.Meta.NationNameEn)))
            {
                this.selectedNationIndex = r;
                this.activeTab = SituationTab.Nations;
            }
            if (WindowUi.ButtonText(new Rect(rect.x + 26f + btnW, rect.yMax - 38f, btnW, 28f),
                ja ? string.Format("{0}の詳細を表示", b.Meta.NationNameJa) : string.Format("Inspect {0}", b.Meta.NationNameEn)))
            {
                this.selectedNationIndex = c;
                this.activeTab = SituationTab.Nations;
            }
        }

        private void DrawFrontsTab(Rect rect, SituationSnapshot snap, bool ja)
        {
            float topH = Mathf.Floor(rect.height * 0.58f);
            float bottomH = rect.height - topH - 10f;
            float leftW = Mathf.Floor((rect.width - 10f) * 0.56f);
            float rightW = rect.width - leftW - 10f;

            Rect frontsRect = new Rect(rect.x, rect.y, leftW, topH);
            Rect swarmRect = new Rect(frontsRect.xMax + 10f, rect.y, rightW, topH);
            Rect logRect = new Rect(rect.x, frontsRect.yMax + 10f, rect.width, bottomH);

            DrawActiveFrontsPanel(frontsRect, snap, ja);
            DrawSwarmAndSiegePanel(swarmRect, snap, ja);
            DrawChangeSummaryPanel(logRect, snap, ja);
        }

        private void DrawActiveFrontsPanel(Rect rect, SituationSnapshot snap, bool ja)
        {
            Widgets.DrawBoxSolid(rect, PanelBgColor);
            DrawBorder(rect, BorderColor);

            DrawSectionHeader(new Rect(rect.x + 12f, rect.y + 8f, rect.width - 24f, 24f),
                ja ? "活動中の戦線・対立ペア" : "Active War & Tension Fronts",
                ja ? string.Format("戦争 {0} / 対立計 {1}", snap.WarFronts.Count, snap.AllFronts.Count)
                   : string.Format("Wars {0} / Total {1}", snap.WarFronts.Count, snap.AllFronts.Count));

            Rect inner = new Rect(rect.x + 12f, rect.y + 38f, rect.width - 24f, rect.height - 48f);
            float itemH = 74f;
            float bannerH = snap.WarFronts.Count == 0 ? 44f : 0f;
            float viewH = bannerH + snap.AllFronts.Count * (itemH + 8f) + 12f;
            Rect viewRect = new Rect(0f, 0f, inner.width - 16f, Mathf.Max(inner.height, viewH));

            WindowUi.BeginScrollView(inner, ref this.frontsLeftScrollPos, viewRect, true);
            try
            {
                float curY = 0f;
                if (snap.WarFronts.Count == 0)
                {
                    Rect peaceBox = new Rect(0f, curY, viewRect.width, 38f);
                    Widgets.DrawBoxSolid(peaceBox, new Color(0.16f, 0.34f, 0.28f, 0.92f));
                    DrawBorder(peaceBox, new Color(0.34f, 0.72f, 0.56f));
                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.MiddleLeft;
                    GUI.color = Color.white;
                    WindowUi.Label(new Rect(peaceBox.x + 10f, peaceBox.y, peaceBox.width - 20f, peaceBox.height),
                        ja
                            ? "現在、六国家間で大規模な全面戦争は発生していません（建設・交易・復興の好機です）。"
                            : "No full-scale war is currently active among the Six Nations (favorable window for growth and trade).");
                    curY += 46f;
                }

                for (int i = 0; i < snap.AllFronts.Count; i++)
                {
                    FrontEntry fe = snap.AllFronts[i];
                    NationMeta a = CanonicalNations[fe.IndexA];
                    NationMeta b = CanonicalNations[fe.IndexB];
                    Rect card = new Rect(0f, curY, viewRect.width, itemH);
                    Widgets.DrawBoxSolid(card, CardBgColor);
                    DrawBorder(card, GetStanceColor(fe.Stance));

                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.MiddleLeft;
                    GUI.color = Color.white;
                    string vsTitle = ja
                        ? string.Format("{0}  vs  {1}", a.NationNameJa, b.NationNameJa)
                        : string.Format("{0}  vs  {1}", a.NationNameEn, b.NationNameEn);
                    WindowUi.Label(new Rect(card.x + 10f, card.y + 6f, card.width - 210f, 22f), vsTitle);

                    string advLabel;
                    if (fe.Stance != DiplomacyStance.Hostile)
                    {
                        advLabel = GetStanceLabel(fe.Stance, ja);
                    }
                    else if (fe.Advantage == FrontAdvantage.AdvantageA)
                    {
                        advLabel = ja ? (a.ShortNameJa + " 優勢") : (a.ShortNameEn + " Adv");
                    }
                    else if (fe.Advantage == FrontAdvantage.AdvantageB)
                    {
                        advLabel = ja ? (b.ShortNameJa + " 優勢") : (b.ShortNameEn + " Adv");
                    }
                    else
                    {
                        advLabel = ja ? "膠着" : "Stalemate";
                    }

                    DrawBadge(new Rect(card.xMax - 124f, card.y + 6f, 114f, 22f), advLabel, GetStanceColor(fe.Stance));

                    Text.Font = GameFont.Tiny;
                    GUI.color = MutedTextColor;
                    WindowUi.Label(new Rect(card.x + 10f, card.y + 30f, card.width - 20f, 38f),
                        ja ? fe.ReasonJa : fe.ReasonEn);
                    GUI.color = Color.white;

                    curY += itemH + 8f;
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawSwarmAndSiegePanel(Rect rect, SituationSnapshot snap, bool ja)
        {
            Widgets.DrawBoxSolid(rect, PanelBgColor);
            DrawBorder(rect, BorderColor);

            DrawSectionHeader(new Rect(rect.x + 12f, rect.y + 8f, rect.width - 24f, 24f),
                ja ? "還元群の脅威・包囲中都市" : "Reduction Swarm Threat & Sieges",
                string.Empty);

            Rect summaryCard = new Rect(rect.x + 12f, rect.y + 38f, rect.width - 24f, 84f);
            Widgets.DrawBoxSolid(summaryCard, CardBgColor);
            DrawBorder(summaryCard, GetThreatPhaseColor(snap.ThreatPhaseName));

            DrawBadge(
                new Rect(summaryCard.x + 10f, summaryCard.y + 10f, 152f, 24f),
                (ja ? "脅威段階：" : "Phase: ") + GetThreatPhaseLabel(snap.ThreatPhaseName, ja),
                GetThreatPhaseColor(snap.ThreatPhaseName));

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = Color.white;
            WindowUi.Label(
                new Rect(summaryCard.x + 172f, summaryCard.y + 10f, summaryCard.width - 182f, 24f),
                ja
                    ? string.Format("脅威指数：{0}  /  解放都市：{1}", snap.ThreatPoints, snap.CitiesLiberatedCount)
                    : string.Format("Threat Points: {0}  /  Liberated: {1}", snap.ThreatPoints, snap.CitiesLiberatedCount));

            GUI.color = snap.CoalitionActive ? new Color(0.42f, 0.86f, 0.72f) : MutedTextColor;
            WindowUi.Label(
                new Rect(summaryCard.x + 10f, summaryCard.y + 44f, summaryCard.width - 20f, 26f),
                snap.CoalitionActive
                    ? (ja ? "六国家連合防衛：稼働中（還元群への協調対応）" : "Six-Nation Coalition Defense: Active")
                    : (ja ? "六国家連合防衛：未発動" : "Six-Nation Coalition Defense: Inactive"));
            GUI.color = Color.white;

            Rect listOuter = new Rect(rect.x + 12f, summaryCard.yMax + 10f, rect.width - 24f, rect.height - 142f);
            float rowH = 44f;
            float viewH = Mathf.Max(listOuter.height, 12f + snap.ActiveSieges.Count * (rowH + 6f));
            Rect viewRect = new Rect(0f, 0f, listOuter.width - 16f, viewH);

            WindowUi.BeginScrollView(listOuter, ref this.frontsRightScrollPos, viewRect, true);
            try
            {
                if (snap.ActiveSieges.Count == 0)
                {
                    Text.Font = GameFont.Small;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    GUI.color = MutedTextColor;
                    WindowUi.Label(new Rect(0f, 10f, viewRect.width, 40f),
                        ja ? "現在、還元群に包囲されている都市はありません。" : "No cities are currently under siege.");
                    GUI.color = Color.white;
                }
                else
                {
                    float curY = 0f;
                    for (int i = 0; i < snap.ActiveSieges.Count; i++)
                    {
                        SiegeItem siege = snap.ActiveSieges[i];
                        Rect row = new Rect(0f, curY, viewRect.width, rowH);
                        Widgets.DrawBoxSolid(row, new Color(0.28f, 0.14f, 0.14f, 0.92f));
                        Widgets.DrawHighlightIfMouseover(row);
                        DrawBorder(row, new Color(0.86f, 0.34f, 0.28f));

                        Text.Font = GameFont.Small;
                        Text.Anchor = TextAnchor.MiddleLeft;
                        GUI.color = Color.white;
                        WindowUi.Label(new Rect(row.x + 10f, row.y + 3f, row.width - 120f, 20f),
                            string.Format("{0} ({1})", siege.DisplayName, siege.CultureKey));

                        Text.Font = GameFont.Tiny;
                        GUI.color = new Color(0.95f, 0.78f, 0.72f);
                        WindowUi.Label(new Rect(row.x + 10f, row.y + 23f, row.width - 120f, 18f),
                            ja
                                ? string.Format("開始 Day {0} / 深刻度：{1}（クリックで防衛画面）", siege.StartedDay, siege.SeverityText)
                                : string.Format("Started Day {0} / Severity: {1} (Click to open Defense)", siege.StartedDay, siege.SeverityText));

                        DrawBadge(new Rect(row.xMax - 98f, row.y + 10f, 88f, 22f),
                            ja ? "防衛画面" : "Defense",
                            new Color(0.76f, 0.28f, 0.24f));

                        if (Widgets.ButtonInvisible(row))
                        {
                            OpenCityDefenseWindow();
                        }

                        curY += rowH + 6f;
                    }
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawChangeSummaryPanel(Rect rect, SituationSnapshot snap, bool ja)
        {
            Widgets.DrawBoxSolid(rect, PanelBgColor);
            DrawBorder(rect, BorderColor);

            DrawSectionHeader(new Rect(rect.x + 12f, rect.y + 8f, rect.width - 24f, 24f),
                ja ? "六国家の直近変化・情勢要因サマリー" : "Six-Nation Recent Changes & Drivers",
                string.Empty);

            List<string> lines = new List<string>();
            for (int i = 0; i < NationCount; i++)
            {
                NationSnapshot ns = snap.Nations[i];
                string cause = FindMostRecentCause(snap, i);
                if (ja)
                {
                    lines.Add(string.Format("[{0}] {1}（{2}） — 都市 {3} / 同盟 {4} / 戦争 {5}{6}",
                        ns.Meta.NationNameJa,
                        ns.StatusTagJa,
                        GetTrendLabel(ns.Trend, true),
                        ns.TotalCities,
                        ns.AlliedCount,
                        ns.WarCount,
                        !string.IsNullOrEmpty(cause) ? (" / 直近外交：" + cause) : string.Empty));
                }
                else
                {
                    lines.Add(string.Format("[{0}] {1} ({2}) — Cities {3} / Allies {4} / Wars {5}{6}",
                        ns.Meta.NationNameEn,
                        ns.StatusTagEn,
                        GetTrendLabel(ns.Trend, false),
                        ns.TotalCities,
                        ns.AlliedCount,
                        ns.WarCount,
                        !string.IsNullOrEmpty(cause) ? (" / Last diplomacy: " + cause) : string.Empty));
                }
            }

            Rect inner = new Rect(rect.x + 12f, rect.y + 36f, rect.width - 24f, rect.height - 44f);
            float rowH = 24f;
            Rect viewRect = new Rect(0f, 0f, inner.width - 16f, Mathf.Max(inner.height, lines.Count * rowH + 6f));

            WindowUi.BeginScrollView(inner, ref this.changeLogScrollPos, viewRect, true);
            try
            {
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = Color.white;
                for (int i = 0; i < lines.Count; i++)
                {
                    WindowUi.Label(new Rect(4f, i * rowH, viewRect.width - 8f, rowH), lines[i]);
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private static string FindMostRecentCause(SituationSnapshot snap, int nationIdx)
        {
            for (int j = 0; j < NationCount; j++)
            {
                if (j == nationIdx)
                {
                    continue;
                }
                RelationCell cell = snap.Matrix[nationIdx, j];
                if (cell != null && cell.Valid && !string.IsNullOrEmpty(cell.LastCause))
                {
                    return cell.LastCause;
                }
            }
            return string.Empty;
        }

        private static void DrawSectionHeader(Rect rect, string title, string subtitle)
        {
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = new Color(0.84f, 0.90f, 0.98f);
            WindowUi.Label(new Rect(rect.x, rect.y, rect.width * 0.55f - 4f, rect.height), title);

            if (!string.IsNullOrEmpty(subtitle))
            {
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleRight;
                GUI.color = MutedTextColor;
                WindowUi.Label(new Rect(rect.x + rect.width * 0.55f, rect.y, rect.width * 0.45f, rect.height), subtitle);
            }
            GUI.color = Color.white;
        }

        private static void DrawTreatyPill(Rect rect, string name, bool active, bool ja)
        {
            Color bg = active ? new Color(0.20f, 0.48f, 0.38f, 0.95f) : new Color(0.18f, 0.20f, 0.24f, 0.92f);
            Widgets.DrawBoxSolid(rect, bg);
            DrawBorder(rect, active ? new Color(0.42f, 0.84f, 0.68f) : BorderColor);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = active ? Color.white : MutedTextColor;
            string status = active ? (ja ? "締結済" : "Active") : (ja ? "未締結" : "None");
            WindowUi.Label(rect, string.Format("{0}：{1}", name, status));
            GUI.color = Color.white;
        }

        private static void DrawBadge(Rect rect, string text, Color bgColor)
        {
            Widgets.DrawBoxSolid(rect, bgColor);
            DrawBorder(rect, new Color(1f, 1f, 1f, 0.22f));
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = Color.white;
            WindowUi.Label(rect, text);
            GUI.color = Color.white;
        }

        private static void DrawBorder(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            Widgets.DrawBox(rect, 1);
            GUI.color = prev;
        }

        private static decimal GetErrorRate(IntelAccuracyTier tier)
        {
            if (tier == IntelAccuracyTier.Measured)
            {
                return 0m;
            }
            if (tier == IntelAccuracyTier.Envoy)
            {
                return 0.08m;
            }
            if (tier == IntelAccuracyTier.TradeNetwork)
            {
                return 0.18m;
            }
            return 0.30m;
        }

        private static string GetAccuracyShortLabel(IntelAccuracyTier tier, bool ja)
        {
            if (tier == IntelAccuracyTier.Measured)
            {
                return ja ? "実測" : "Exact";
            }
            if (tier == IntelAccuracyTier.Envoy)
            {
                return ja ? "使節" : "Envoy";
            }
            if (tier == IntelAccuracyTier.TradeNetwork)
            {
                return ja ? "交易網" : "Trade";
            }
            return ja ? "公的推定" : "Public";
        }

        private static string GetAccuracyBadgeText(IntelAccuracyTier tier, bool ja)
        {
            if (tier == IntelAccuracyTier.Envoy)
            {
                return ja ? "確度：使節（±8%）" : "Intel: Envoy (±8%)";
            }
            if (tier == IntelAccuracyTier.TradeNetwork)
            {
                return ja ? "確度：交易網（±18%）" : "Intel: Trade (±18%)";
            }
            return ja ? "確度：公的推定（±30%）" : "Intel: Public (±30%)";
        }

        private static Color GetAccuracyColor(IntelAccuracyTier tier, bool fullDisclosure)
        {
            if (fullDisclosure)
            {
                return new Color(0.24f, 0.44f, 0.64f);
            }
            if (tier == IntelAccuracyTier.Envoy)
            {
                return new Color(0.22f, 0.52f, 0.44f);
            }
            if (tier == IntelAccuracyTier.TradeNetwork)
            {
                return new Color(0.52f, 0.46f, 0.22f);
            }
            return new Color(0.42f, 0.34f, 0.30f);
        }

        private static string GetTrendLabel(TrendDirection trend, bool ja)
        {
            if (trend == TrendDirection.Improving)
            {
                return ja ? "↗ 改善" : "↗ Improving";
            }
            if (trend == TrendDirection.Strained)
            {
                return ja ? "↘ 消耗" : "↘ Strained";
            }
            return ja ? "→ 横ばい" : "→ Steady";
        }

        private static Color GetTrendColor(TrendDirection trend)
        {
            if (trend == TrendDirection.Improving)
            {
                return new Color(0.42f, 0.86f, 0.58f);
            }
            if (trend == TrendDirection.Strained)
            {
                return new Color(0.94f, 0.46f, 0.38f);
            }
            return MutedTextColor;
        }

        private static string GetStanceLabel(DiplomacyStance stance, bool ja)
        {
            if (stance == DiplomacyStance.Allied)
            {
                return ja ? "同盟" : "Allied";
            }
            if (stance == DiplomacyStance.NonAggression)
            {
                return ja ? "協調" : "Pact";
            }
            if (stance == DiplomacyStance.Neutral)
            {
                return ja ? "中立" : "Neutral";
            }
            if (stance == DiplomacyStance.Tense)
            {
                return ja ? "緊張" : "Tense";
            }
            if (stance == DiplomacyStance.Hostile)
            {
                return ja ? "交戦/敵対" : "Hostile/War";
            }
            return ja ? "停戦" : "Truce";
        }

        private static Color GetStanceColor(DiplomacyStance stance)
        {
            if (stance == DiplomacyStance.Allied)
            {
                return new Color(0.18f, 0.58f, 0.58f);
            }
            if (stance == DiplomacyStance.NonAggression)
            {
                return new Color(0.24f, 0.56f, 0.34f);
            }
            if (stance == DiplomacyStance.Neutral)
            {
                return new Color(0.32f, 0.36f, 0.42f);
            }
            if (stance == DiplomacyStance.Tense)
            {
                return new Color(0.68f, 0.56f, 0.18f);
            }
            if (stance == DiplomacyStance.Hostile)
            {
                return new Color(0.74f, 0.20f, 0.20f);
            }
            return new Color(0.42f, 0.48f, 0.62f);
        }

        private static string GetThreatPhaseLabel(string phaseName, bool ja)
        {
            if (string.Equals(phaseName, "Scouting", StringComparison.OrdinalIgnoreCase))
            {
                return ja ? "偵察" : "Scouting";
            }
            if (string.Equals(phaseName, "Raiding", StringComparison.OrdinalIgnoreCase))
            {
                return ja ? "襲撃" : "Raiding";
            }
            if (string.Equals(phaseName, "Siege", StringComparison.OrdinalIgnoreCase))
            {
                return ja ? "包囲" : "Siege";
            }
            if (string.Equals(phaseName, "Cataclysm", StringComparison.OrdinalIgnoreCase))
            {
                return ja ? "災厄" : "Cataclysm";
            }
            return ja ? "平穏" : "Dormant";
        }

        private static Color GetThreatPhaseColor(string phaseName)
        {
            if (string.Equals(phaseName, "Scouting", StringComparison.OrdinalIgnoreCase))
            {
                return new Color(0.32f, 0.52f, 0.68f);
            }
            if (string.Equals(phaseName, "Raiding", StringComparison.OrdinalIgnoreCase))
            {
                return new Color(0.72f, 0.54f, 0.18f);
            }
            if (string.Equals(phaseName, "Siege", StringComparison.OrdinalIgnoreCase))
            {
                return new Color(0.78f, 0.34f, 0.18f);
            }
            if (string.Equals(phaseName, "Cataclysm", StringComparison.OrdinalIgnoreCase))
            {
                return new Color(0.72f, 0.16f, 0.24f);
            }
            return new Color(0.24f, 0.46f, 0.40f);
        }
    }
}