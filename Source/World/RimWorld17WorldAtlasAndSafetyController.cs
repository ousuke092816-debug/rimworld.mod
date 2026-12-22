using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public sealed class CityBookmarkRecord : IExposable
    {
        public string CityId;
        public bool IsFavorite;
        public string PlayerNote;
        public int UpdatedDay;

        public CityBookmarkRecord()
        {
            CityId = "";
            IsFavorite = false;
            PlayerNote = "";
            UpdatedDay = 0;
        }

        public void ExposeData()
        {
            Scribe_Values.Look<string>(ref CityId, "INH_Atlas_CityId", "");
            Scribe_Values.Look<bool>(ref IsFavorite, "INH_Atlas_IsFavorite", false);
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                SavedPlayerText.Verify(PlayerNote);
            }
            Scribe_Values.Look<string>(ref PlayerNote, "INH_Atlas_PlayerNote", "");
            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                SavedPlayerText.Verify(PlayerNote);
            }
            Scribe_Values.Look<int>(ref UpdatedDay, "INH_Atlas_UpdatedDay", 0);
        }
    }

    public sealed class AtlasCitySnapshot
    {
        public string CityId;
        public string DisplayName;
        public string LandmarkDetails;
        public string CultureKey;
        public int Tier;
        public bool IsCapital;
        public bool IsUnderSiege;
        public bool IsActiveDistrict;
        public bool IsFavorite;
        public string PlayerNote;
    }

    public sealed class NationSafetySummarySnapshot
    {
        public string CultureKey;
        public int CityCount;
        public int Goodwill;
        public int TreatyCount;
        public int ActiveSiegeCount;
        public float SafetyScore;
    }

    public sealed class RimWorld17WorldAtlasAndSafetyController : WorldComponent
    {
        public const int MaxNoteLength = 120;

        public static readonly string[] CanonicalCultureKeys = new string[]
        {
            "starmound",
            "irontree",
            "forge",
            "whitecrown",
            "tidering",
            "skymark"
        };

        private static readonly string[] FallbackTreatyKinds = new string[]
        {
            "Trade",
            "NonAggression",
            "Research",
            "Transit",
            "Defense",
            "Cultural",
            "trade",
            "non_aggression",
            "research",
            "transit",
            "defense",
            "cultural"
        };

        private List<CityBookmarkRecord> bookmarks;
        private int focusJumpCount;
        private int districtEnterCount;

        public RimWorld17WorldAtlasAndSafetyController(RimWorld.Planet.World world)
            : base(world)
        {
            bookmarks = new List<CityBookmarkRecord>();
            focusJumpCount = 0;
            districtEnterCount = 0;
        }

        public static RimWorld17WorldAtlasAndSafetyController Current
        {
            get
            {
                if (Find.World == null)
                {
                    return null;
                }
                return Find.World.GetComponent<RimWorld17WorldAtlasAndSafetyController>();
            }
        }

        public int FavoriteCount
        {
            get
            {
                EnsureCollections();
                int count = 0;
                for (int i = 0; i < bookmarks.Count; i++)
                {
                    if (bookmarks[i] != null && bookmarks[i].IsFavorite)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public int FocusJumpCount
        {
            get
            {
                return focusJumpCount;
            }
        }

        public int DistrictEnterCount
        {
            get
            {
                return districtEnterCount;
            }
        }

        public override void FinalizeInit(bool fromLoad)
        {
            base.FinalizeInit(fromLoad);
            EnsureCollections();
            SanitizeBookmarks();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            EnsureCollections();
            Scribe_Collections.Look<CityBookmarkRecord>(ref bookmarks, "INH_Atlas_Bookmarks", LookMode.Deep);
            Scribe_Values.Look<int>(ref focusJumpCount, "INH_Atlas_FocusJumpCount", 0);
            Scribe_Values.Look<int>(ref districtEnterCount, "INH_Atlas_DistrictEnterCount", 0);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                EnsureCollections();
                SanitizeBookmarks();
            }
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
            return cultureKey != null ? cultureKey : "";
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

        public CityBookmarkRecord GetBookmark(string cityId)
        {
            EnsureCollections();
            if (string.IsNullOrEmpty(cityId))
            {
                return null;
            }
            for (int i = 0; i < bookmarks.Count; i++)
            {
                if (bookmarks[i] != null && !string.IsNullOrEmpty(bookmarks[i].CityId) &&
                    bookmarks[i].CityId.Replace("_t", "-") == cityId.Replace("_t", "-"))
                {
                    return bookmarks[i];
                }
            }
            return null;
        }

        public bool ToggleFavorite(string cityId)
        {
            EnsureCollections();
            if (string.IsNullOrEmpty(cityId))
            {
                return false;
            }
            CityBookmarkRecord rec = GetBookmark(cityId);
            if (rec == null)
            {
                rec = new CityBookmarkRecord();
                rec.CityId = cityId;
                rec.IsFavorite = true;
                rec.PlayerNote = "";
                rec.UpdatedDay = GenDate.DaysPassed;
                bookmarks.Add(rec);
                return true;
            }
            rec.IsFavorite = !rec.IsFavorite;
            rec.UpdatedDay = GenDate.DaysPassed;
            PruneEmptyBookmark(rec);
            return rec.IsFavorite;
        }

        public void SaveNote(string cityId, string noteText)
        {
            TrySaveNote(cityId, noteText);
        }

        internal bool TrySaveNote(string cityId, string noteText)
        {
            string trimmed;
            if (String.IsNullOrEmpty(cityId) || !SavedPlayerText.TryRequired(noteText, MaxNoteLength, out trimmed)) return false;
            EnsureCollections();
            CityBookmarkRecord rec = GetBookmark(cityId);
            if (rec == null)
            {
                rec = new CityBookmarkRecord();
                rec.CityId = cityId;
                rec.IsFavorite = false;
                rec.PlayerNote = trimmed;
                rec.UpdatedDay = GenDate.DaysPassed;
                bookmarks.Add(rec);
                return true;
            }
            rec.PlayerNote = trimmed;
            rec.UpdatedDay = GenDate.DaysPassed;
            PruneEmptyBookmark(rec);
            return true;
        }

        public bool TryFocusCity(string cityId, bool ja, out string feedback)
        {
            RimWorld17LiveCampaignController liveCtrl = RimWorld17LiveCampaignController.Current;
            if (liveCtrl == null)
            {
                feedback = ja ? "ライブキャンペーンコントローラが見つかりません。" : "Live campaign controller is unavailable.";
                return false;
            }
            if (!liveCtrl.FocusCityOnWorldMap(cityId))
            {
                feedback = ja ? "対象都市の位置を確認できません。" : "City location unavailable.";
                return false;
            }
            focusJumpCount++;
            feedback = ja
                ? string.Format("ワールドマップで都市 [{0}] へフォーカスしました。", cityId)
                : string.Format("Focused world map on city [{0}].", cityId);
            return true;
        }

        public bool TryEnterDistrict(string cityId, bool ja, out string feedback)
        {
            if (!Prefs.DevMode) { feedback = "到着したキャラバンから入場してください。"; return false; }
            RimWorld17CityDistrictMapController districtCtrl = RimWorld17CityDistrictMapController.Current;
            if (districtCtrl == null)
            {
                feedback = ja ? "都市地区マップコントローラが見つかりません。" : "City district map controller is unavailable.";
                return false;
            }
            bool created;
            if (!districtCtrl.TryEnterCityDistrictMap(cityId, true, out created, out feedback)) return false;
            if (created) districtEnterCount++;
            return true;
        }

        public HashSet<string> CollectActiveSiegeCityIds()
        {
            HashSet<string> result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            RimWorld17CityDefenseAndLiberationController defCtrl = RimWorld17CityDefenseAndLiberationController.Current;
            if (defCtrl == null)
            {
                return result;
            }
            IEnumerable sieges = defCtrl.ActiveSieges as IEnumerable;
            if (sieges == null)
            {
                return result;
            }
            foreach (object entry in sieges)
            {
                if (entry == null)
                {
                    continue;
                }
                string cityId = entry as string;
                if (string.IsNullOrEmpty(cityId))
                {
                    cityId = ReadStringMember(entry, "CityId");
                }
                if (string.IsNullOrEmpty(cityId))
                {
                    cityId = ReadStringMember(entry, "TargetCityId");
                }
                if (string.IsNullOrEmpty(cityId))
                {
                    cityId = ReadStringMember(entry, "cityId");
                }
                if (!string.IsNullOrEmpty(cityId))
                {
                    result.Add(cityId);
                }
            }
            return result;
        }

        public static string LandmarkFor(string cityId)
        {
            if (string.IsNullOrEmpty(cityId)) return "";
            string[] parts = cityId.Replace("_t", "-").Split('-');
            if (parts.Length != 2 || Array.IndexOf(CanonicalCultureKeys, parts[0]) < 0 ||
                parts[1].Length != 1 || parts[1][0] < '1' || parts[1][0] > '4') return "";
            // The 467a files retain the original 445a key namespace.
            string prefix = "INH_445a_" + parts[0] + "_L" + parts[1];
            return (ReviewedContent.Text(prefix + "_Landmark") + "\n" +
                ReviewedContent.Text(prefix + "_Specialty") + " " + ReviewedContent.Text(prefix + "_Lore")).Trim();
        }

        public List<AtlasCitySnapshot> BuildCitySnapshots(bool ja)
        {
            EnsureCollections();
            HashSet<string> siegeIds = CollectActiveSiegeCityIds();
            string activeDistrictId = "";
            if (RimWorld17CityDistrictMapController.Current != null && RimWorld17CityDistrictMapController.Current.IsDistrictMapOpen)
            {
                string rawActive = RimWorld17CityDistrictMapController.Current.ActiveCityId;
                activeDistrictId = rawActive != null ? rawActive : "";
            }

            List<AtlasCitySnapshot> liveCities = TryCollectLiveCampaignCities(siegeIds, activeDistrictId, ja);
            if (liveCities.Count > 0)
            {
                liveCities.Sort(CompareCitySnapshots);
                return liveCities;
            }

            List<AtlasCitySnapshot> fallback = BuildCanonicalFallbackCities(siegeIds, activeDistrictId, ja);
            fallback.Sort(CompareCitySnapshots);
            return fallback;
        }

        public List<NationSafetySummarySnapshot> BuildNationSummaries(List<AtlasCitySnapshot> cities)
        {
            List<NationSafetySummarySnapshot> summaries = new List<NationSafetySummarySnapshot>();
            RimWorld17TechExchangeController techCtrl = RimWorld17TechExchangeController.Current;

            for (int c = 0; c < CanonicalCultureKeys.Length; c++)
            {
                string key = CanonicalCultureKeys[c];
                int cityCount = 0;
                int siegeCount = 0;
                if (cities != null)
                {
                    for (int i = 0; i < cities.Count; i++)
                    {
                        AtlasCitySnapshot city = cities[i];
                        if (city != null && city.CultureKey == key)
                        {
                            cityCount++;
                            if (city.IsUnderSiege)
                            {
                                siegeCount++;
                            }
                        }
                    }
                }

                int goodwill = techCtrl != null ? Mathf.RoundToInt(techCtrl.GetCultureGoodwill(key)) : 0;
                int treatyCount = CountCultureTreatiesSafe(key);

                float safeCityRatio = cityCount > 0 ? (float)(cityCount - siegeCount) / (float)cityCount : 1f;
                float goodwillFactor = Mathf.Clamp01((float)(goodwill + 100) / 200f);
                float treatyBonus = Mathf.Clamp01((float)treatyCount / 4f) * 0.15f;
                float score = Mathf.Clamp01(safeCityRatio * 0.65f + goodwillFactor * 0.25f + treatyBonus);

                NationSafetySummarySnapshot sum = new NationSafetySummarySnapshot();
                sum.CultureKey = key;
                sum.CityCount = cityCount;
                sum.Goodwill = goodwill;
                sum.TreatyCount = treatyCount;
                sum.ActiveSiegeCount = siegeCount;
                sum.SafetyScore = score;
                summaries.Add(sum);
            }
            return summaries;
        }

        private List<AtlasCitySnapshot> TryCollectLiveCampaignCities(HashSet<string> siegeIds, string activeDistrictId, bool ja)
        {
            List<AtlasCitySnapshot> result = new List<AtlasCitySnapshot>();
            var host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            if (host == null || !host.IsEnabled || host.Campaign == null || host.Campaign.World == null) return result;
            foreach (WorldBaselineCity city in host.Campaign.World.BaselineCities)
            {
                string cityId = city.CityId;
                string cultureKey = city.CultureKey;
                int tier = city.InitialLevel;
                bool isCapital = tier == 4;
                var profile = RimWorld17CityDistrictLoreTable.Get(cityId);
                string displayName = ja ? profile.NameJa : profile.NameEn;
                CityBookmarkRecord bm = GetBookmark(cityId);
                AtlasCitySnapshot snap = new AtlasCitySnapshot();
                snap.CityId = cityId;
                snap.LandmarkDetails = LandmarkFor(cityId);
                snap.DisplayName = displayName;
                snap.CultureKey = cultureKey;
                snap.Tier = tier;
                snap.IsCapital = isCapital;
                snap.IsUnderSiege = siegeIds.Contains(cityId);
                snap.IsActiveDistrict = !string.IsNullOrEmpty(activeDistrictId) && string.Equals(activeDistrictId, cityId, StringComparison.OrdinalIgnoreCase);
                snap.IsFavorite = bm != null && bm.IsFavorite;
                snap.PlayerNote = bm != null && bm.PlayerNote != null ? bm.PlayerNote : "";
                result.Add(snap);
            }
            return result;
        }

        private List<AtlasCitySnapshot> BuildCanonicalFallbackCities(HashSet<string> siegeIds, string activeDistrictId, bool ja)
        {
            List<AtlasCitySnapshot> list = new List<AtlasCitySnapshot>();
            for (int c = 0; c < CanonicalCultureKeys.Length; c++)
            {
                string key = CanonicalCultureKeys[c];
                for (int tier = 4; tier >= 1; tier--)
                {
                    bool isCapital = tier == 4;
                    string cityId = string.Format("{0}-{1}", key, tier);
                    var profile = RimWorld17CityDistrictLoreTable.Get(cityId);
                    string displayName = ja ? profile.NameJa : profile.NameEn;
                    CityBookmarkRecord bm = GetBookmark(cityId);
                    AtlasCitySnapshot snap = new AtlasCitySnapshot();
                    snap.CityId = cityId;
                    snap.LandmarkDetails = LandmarkFor(cityId);
                    snap.DisplayName = displayName;
                    snap.CultureKey = key;
                    snap.Tier = tier;
                    snap.IsCapital = isCapital;
                    snap.IsUnderSiege = siegeIds.Contains(cityId);
                    snap.IsActiveDistrict = !string.IsNullOrEmpty(activeDistrictId) && string.Equals(activeDistrictId, cityId, StringComparison.OrdinalIgnoreCase);
                    snap.IsFavorite = bm != null && bm.IsFavorite;
                    snap.PlayerNote = bm != null && bm.PlayerNote != null ? bm.PlayerNote : "";
                    list.Add(snap);
                }
            }
            return list;
        }

        private static int CountCultureTreatiesSafe(string cultureKey)
        {
            RimWorld17SixNationTreatyController treatyCtrl = RimWorld17SixNationTreatyController.Current;
            if (treatyCtrl == null)
            {
                return 0;
            }

            MethodInfo method = treatyCtrl.GetType().GetMethod("HasTreaty", BindingFlags.Instance | BindingFlags.Public);
            if (method == null)
            {
                return 0;
            }
            ParameterInfo[] parameters = method.GetParameters();
            if (parameters == null || parameters.Length != 2)
            {
                return 0;
            }

            Type kindType = parameters[1].ParameterType;
            int count = 0;
            try
            {
                if (kindType.IsEnum)
                {
                    Array values = Enum.GetValues(kindType);
                    for (int i = 0; i < values.Length; i++)
                    {
                        object res = method.Invoke(treatyCtrl, new object[] { cultureKey, values.GetValue(i) });
                        if (res is bool && (bool)res)
                        {
                            count++;
                        }
                    }
                }
                else if (kindType == typeof(string))
                {
                    HashSet<string> matchedLower = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < FallbackTreatyKinds.Length; i++)
                    {
                        string k = FallbackTreatyKinds[i];
                        if (matchedLower.Contains(k))
                        {
                            continue;
                        }
                        object res = method.Invoke(treatyCtrl, new object[] { cultureKey, k });
                        if (res is bool && (bool)res)
                        {
                            matchedLower.Add(k);
                            count++;
                        }
                    }
                }
            }
            catch
            {
                return count;
            }
            return count;
        }

        private static int CompareCitySnapshots(AtlasCitySnapshot a, AtlasCitySnapshot b)
        {
            int cCmp = GetCultureOrder(a.CultureKey).CompareTo(GetCultureOrder(b.CultureKey));
            if (cCmp != 0)
            {
                return cCmp;
            }
            int tCmp = b.Tier.CompareTo(a.Tier);
            if (tCmp != 0)
            {
                return tCmp;
            }
            return string.CompareOrdinal(a.CityId, b.CityId);
        }

        private static int GetCultureOrder(string cultureKey)
        {
            for (int i = 0; i < CanonicalCultureKeys.Length; i++)
            {
                if (CanonicalCultureKeys[i] == cultureKey)
                {
                    return i;
                }
            }
            return 99;
        }

        private static object ReadObjectMember(object target, string memberName)
        {
            if (target == null)
            {
                return null;
            }
            Type t = target.GetType();
            PropertyInfo prop = t.GetProperty(memberName, BindingFlags.Instance | BindingFlags.Public);
            if (prop != null && prop.CanRead)
            {
                try
                {
                    return prop.GetValue(target, null);
                }
                catch
                {
                    return null;
                }
            }
            FieldInfo field = t.GetField(memberName, BindingFlags.Instance | BindingFlags.Public);
            if (field != null)
            {
                try
                {
                    return field.GetValue(target);
                }
                catch
                {
                    return null;
                }
            }
            return null;
        }

        private static string ReadStringMember(object target, string memberName)
        {
            object val = ReadObjectMember(target, memberName);
            return val != null ? val.ToString() : "";
        }

        private void PruneEmptyBookmark(CityBookmarkRecord rec)
        {
            if (rec == null)
            {
                return;
            }
            if (!rec.IsFavorite && string.IsNullOrEmpty(rec.PlayerNote))
            {
                bookmarks.Remove(rec);
            }
        }

        private void EnsureCollections()
        {
            if (bookmarks == null)
            {
                bookmarks = new List<CityBookmarkRecord>();
            }
        }

        private void SanitizeBookmarks()
        {
            for (int i = bookmarks.Count - 1; i >= 0; i--)
            {
                CityBookmarkRecord rec = bookmarks[i];
                if (rec == null || string.IsNullOrEmpty(rec.CityId))
                {
                    bookmarks.RemoveAt(i);
                    continue;
                }
                if (rec.PlayerNote == null)
                {
                    rec.PlayerNote = "";
                }
            }
        }
    }

    public sealed class RimWorld17WorldAtlasAndSafetyWindow : Window
    {
        private const int TabCities = 0;
        private const int TabNations = 1;

        private int activeTab;
        private string selectedCultureFilter;
        private int selectedTierFilter;
        private bool favoritesOnlyFilter;

        private string editingCityId;
        private string editingNoteText;
        private string statusBannerText;
        private bool statusBannerIsError;

        private Vector2 cityScrollPos;
        private Vector2 nationScrollPos;

        public RimWorld17WorldAtlasAndSafetyWindow()
        {
            doCloseX = true;
            absorbInputAroundWindow = false;
            draggable = true;
            resizeable = false;
            forcePause = false;
            closeOnClickedOutside = false;

            activeTab = TabCities;
            selectedCultureFilter = "all";
            selectedTierFilter = 0;
            favoritesOnlyFilter = false;

            editingCityId = "";
            editingNoteText = "";
            statusBannerText = "";
            statusBannerIsError = false;

            cityScrollPos = Vector2.zero;
            nationScrollPos = Vector2.zero;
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
            bool prevWrap = Text.WordWrap;
            Color prevColor = GUI.color;

            try
            {
                bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
                RimWorld17WorldAtlasAndSafetyController controller = RimWorld17WorldAtlasAndSafetyController.Current;
                if (controller == null)
                {
                    Text.Font = GameFont.Medium;
                    Text.Anchor = TextAnchor.MiddleCenter;
                    WindowUi.Label(inRect, ja ? "ワールド読み込み後に利用できます。" : "Available after a world is loaded.");
                    return;
                }

                List<AtlasCitySnapshot> cities = controller.BuildCitySnapshots(ja);
                List<NationSafetySummarySnapshot> summaries = controller.BuildNationSummaries(cities);

                int activeSiegeCount = 0;
                for (int i = 0; i < cities.Count; i++)
                {
                    if (cities[i].IsUnderSiege)
                    {
                        activeSiegeCount++;
                    }
                }

                DrawHeader(new Rect(inRect.x, inRect.y, inRect.width, 46f), cities.Count, activeSiegeCount, controller.FavoriteCount, ja);
                DrawTabBar(new Rect(inRect.x, inRect.y + 52f, inRect.width, 32f), cities.Count, activeSiegeCount, ja);

                Rect contentRect = new Rect(inRect.x, inRect.y + 92f, inRect.width, inRect.height - 92f);
                if (activeTab == TabCities)
                {
                    DrawCitiesTab(contentRect, controller, cities, ja);
                }
                else
                {
                    DrawNationsTab(contentRect, summaries, ja);
                }
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                Text.WordWrap = prevWrap;
                GUI.color = prevColor;
            }
        }

        private void DrawHeader(Rect rect, int cityCount, int activeSieges, int favorites, bool ja)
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
                    ? "領土と都市の安全"
                    : "World Sphere Safety Analytics & 24-City Atlas";
                WindowUi.Label(new Rect(rect.x + 12f, rect.y + 4f, rect.width - 440f, 38f), title);

                int liberated = RimWorld17CityDefenseAndLiberationController.Current != null
                    ? RimWorld17CityDefenseAndLiberationController.Current.CitiesLiberatedCount
                    : 0;
                int synced = RimWorld17LiveCampaignController.Current != null
                    ? RimWorld17LiveCampaignController.Current.SyncedPlanetCityCount
                    : cityCount;

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleRight;
                GUI.color = new Color(0.80f, 0.89f, 0.96f);
                string stats = ja
                    ? string.Format("都市 {0} ／ 包囲警報 {1} ／ 解放 {2} ／ ★{3}", synced, activeSieges, liberated, favorites)
                    : string.Format("Cities {0} | Sieges {1} | Liberated {2} | ★{3}", synced, activeSieges, liberated, favorites);
                WindowUi.Label(new Rect(rect.xMax - 420f, rect.y + 4f, 408f, 38f), stats);
            }
            finally
            {
                Text.Font = savedFont;
                Text.Anchor = savedAnchor;
                GUI.color = savedColor;
            }
        }

        private void DrawTabBar(Rect rect, int cityCount, int activeSieges, bool ja)
        {
            float halfW = (rect.width - 8f) * 0.5f;
            Rect t1 = new Rect(rect.x, rect.y, halfW, rect.height);
            Rect t2 = new Rect(rect.x + halfW + 8f, rect.y, halfW, rect.height);

            Color savedColor = GUI.color;
            try
            {
                GUI.color = activeTab == TabCities ? new Color(0.76f, 0.90f, 1f) : Color.white;
                string label1 = ja
                    ? string.Format("1. 都市を探す（{0}都市）", cityCount)
                    : string.Format("1. 24-City Directory & Quick Travel ({0} Cities)", cityCount);
                if (WindowUi.ButtonText(t1, label1))
                {
                    activeTab = TabCities;
                }

                GUI.color = activeTab == TabNations ? new Color(0.76f, 0.90f, 1f) : Color.white;
                string label2 = ja
                    ? string.Format("2. 6国の安全度（包囲警報 {0}件）", activeSieges)
                    : string.Format("2. Six-Nation Sphere & Safety Dashboard (Alerts: {0})", activeSieges);
                if (WindowUi.ButtonText(t2, label2))
                {
                    activeTab = TabNations;
                }
            }
            finally
            {
                GUI.color = savedColor;
            }
        }

        private void DrawCitiesTab(Rect rect, RimWorld17WorldAtlasAndSafetyController controller, List<AtlasCitySnapshot> cities, bool ja)
        {
            float y = rect.y;

            if (!string.IsNullOrEmpty(statusBannerText))
            {
                DrawStatusBanner(new Rect(rect.x, y, rect.width, 28f));
                y += 34f;
            }

            DrawCultureFilterRow(new Rect(rect.x, y, rect.width, 28f), ja);
            y += 34f;
            DrawTierAndFavFilterRow(new Rect(rect.x, y, rect.width, 28f), ja);
            y += 34f;

            List<AtlasCitySnapshot> filtered = new List<AtlasCitySnapshot>();
            for (int i = 0; i < cities.Count; i++)
            {
                AtlasCitySnapshot city = cities[i];
                if (selectedCultureFilter != "all" && city.CultureKey != selectedCultureFilter)
                {
                    continue;
                }
                if (selectedTierFilter > 0 && city.Tier != selectedTierFilter)
                {
                    continue;
                }
                if (favoritesOnlyFilter && !city.IsFavorite)
                {
                    continue;
                }
                filtered.Add(city);
            }

            float noteBarH = !string.IsNullOrEmpty(editingCityId) ? 58f : 0f;
            Rect listBox = new Rect(rect.x, y, rect.width, rect.yMax - y - (noteBarH > 0f ? noteBarH + 8f : 0f));
            Widgets.DrawBoxSolid(listBox, new Color(0.11f, 0.12f, 0.14f, 0.94f));
            Widgets.DrawBox(listBox, 1);

            GameFont savedFont = Text.Font;
            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;
            try
            {
                Text.Font = GameFont.Small;
                if (filtered.Count == 0)
                {
                    Text.Anchor = TextAnchor.MiddleCenter;
                    GUI.color = new Color(0.76f, 0.80f, 0.84f);
                    WindowUi.Label(listBox, ja ? "条件に一致する都市がありません。" : "No cities match the selected filters.");
                }
                else
                {
                    Text.WordWrap = true;
                    float rowH = 44f;
                    foreach (AtlasCitySnapshot item in filtered)
                        if (!string.IsNullOrEmpty(item.LandmarkDetails))
                            rowH = Mathf.Max(rowH, 52f + Text.CalcHeight(item.LandmarkDetails, listBox.width - 50f));
                    Rect outRect = new Rect(listBox.x + 6f, listBox.y + 6f, listBox.width - 12f, listBox.height - 12f);
                    Rect viewRect = new Rect(0f, 0f, outRect.width - 18f, filtered.Count * (rowH + 4f));

                    WindowUi.BeginScrollView(outRect, ref cityScrollPos, viewRect);
                    try
                    {
                        for (int i = 0; i < filtered.Count; i++)
                        {
                            AtlasCitySnapshot city = filtered[i];
                            Rect rowRect = new Rect(0f, i * (rowH + 4f), viewRect.width, rowH);
                            Color rowBg = city.IsUnderSiege
                                ? new Color(0.30f, 0.14f, 0.14f, 0.95f)
                                : (city.IsCapital ? new Color(0.17f, 0.18f, 0.23f, 0.95f) : new Color(0.14f, 0.15f, 0.18f, 0.92f));
                            Widgets.DrawBoxSolid(rowRect, rowBg);
                            Widgets.DrawBox(rowRect, 1);

                            string cName = RimWorld17WorldAtlasAndSafetyController.GetCultureName(city.CultureKey, ja);
                            string capBadge = city.IsCapital ? (ja ? " [首都]" : " [CAPITAL]") : "";
                            string starPrefix = city.IsFavorite ? "★ " : "";

                            Text.Anchor = TextAnchor.MiddleLeft;
                            GUI.color = city.IsCapital ? new Color(0.98f, 0.91f, 0.72f) : Color.white;
                            string line1 = string.Format("{0}{1}{2}  ({3} / Tier {4})", starPrefix, city.DisplayName, capBadge, cName, city.Tier);
                            WindowUi.Label(new Rect(rowRect.x + 10f, rowRect.y + 2f, rowRect.width - 490f, 20f), line1);

                            GUI.color = city.IsUnderSiege ? new Color(1f, 0.65f, 0.58f) : new Color(0.74f, 0.88f, 0.80f);
                            string safetyText = city.IsUnderSiege
                                ? (ja ? "状態：還元群の包囲警報" : "Status: Under Reduction Swarm Siege")
                                : (city.IsActiveDistrict ? (ja ? "状態：現在入場中" : "Status: District Open") : (ja ? "状態：平穏" : "Status: Secure"));
                            if (!string.IsNullOrEmpty(city.PlayerNote))
                            {
                                safetyText = safetyText + "  |  " + (ja ? "メモ：" : "Note: ") + city.PlayerNote;
                            }
                            WindowUi.Label(new Rect(rowRect.x + 10f, rowRect.y + 22f, rowRect.width - 490f, 18f), safetyText);

                            GUI.color = Color.white;
                            if (!string.IsNullOrEmpty(city.LandmarkDetails))
                                WindowUi.Label(new Rect(10f, rowRect.y + 44f, rowRect.width - 20f, rowH - 46f), city.LandmarkDetails);

                            float btnY = rowRect.y + 7f;
                            GUI.color = new Color(0.80f, 0.91f, 1f);
                            if (WindowUi.ButtonText(new Rect(rowRect.xMax - 472f, btnY, 132f, 30f), ja ? "地図フォーカス" : "Focus Map"))
                            {
                                string feedback;
                                bool ok = controller.TryFocusCity(city.CityId, ja, out feedback);
                                statusBannerText = feedback;
                                statusBannerIsError = !ok;
                            }

                            GUI.color = new Color(0.78f, 0.95f, 0.84f);
                            if (Verse.Prefs.DevMode && WindowUi.ButtonText(new Rect(rowRect.xMax - 334f, btnY, 152f, 30f), ja ? "地区マップへ入場" : "Enter District"))
                            {
                                string feedback;
                                bool ok = controller.TryEnterDistrict(city.CityId, ja, out feedback);
                                statusBannerText = feedback;
                                statusBannerIsError = !ok;
                            }

                            GUI.color = city.IsFavorite ? new Color(1f, 0.90f, 0.55f) : Color.white;
                            if (WindowUi.ButtonText(new Rect(rowRect.xMax - 176f, btnY, 80f, 30f), city.IsFavorite ? (ja ? "★解除" : "★ Unpin") : (ja ? "★登録" : "★ Pin")))
                            {
                                controller.ToggleFavorite(city.CityId);
                            }

                            GUI.color = editingCityId == city.CityId ? new Color(0.76f, 0.90f, 1f) : Color.white;
                            if (WindowUi.ButtonText(new Rect(rowRect.xMax - 90f, btnY, 82f, 30f), ja ? "メモ" : "Note"))
                            {
                                editingCityId = city.CityId;
                                editingNoteText = city.PlayerNote != null ? city.PlayerNote : "";
                            }
                        }
                    }
                    finally
                    {
                        Widgets.EndScrollView();
                    }
                }

                if (!string.IsNullOrEmpty(editingCityId))
                {
                    Rect noteRect = new Rect(rect.x, listBox.yMax + 8f, rect.width, noteBarH);
                    DrawNoteEditorBar(noteRect, controller, ja);
                }
            }
            finally
            {
                Text.Font = savedFont;
                Text.Anchor = savedAnchor;
                GUI.color = savedColor;
            }
        }

        private void DrawNoteEditorBar(Rect rect, RimWorld17WorldAtlasAndSafetyController controller, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.14f, 0.16f, 0.21f, 0.96f));
            Widgets.DrawBox(rect, 1);

            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;
            try
            {
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.95f, 0.90f, 0.72f);
                string header = ja
                    ? string.Format("都市メモ編集 [{0}]（最大 {1} 文字）", editingCityId, RimWorld17WorldAtlasAndSafetyController.MaxNoteLength)
                    : string.Format("Edit City Note [{0}] (Max {1} chars)", editingCityId, RimWorld17WorldAtlasAndSafetyController.MaxNoteLength);
                WindowUi.Label(new Rect(rect.x + 10f, rect.y + 4f, rect.width - 20f, 20f), header);

                GUI.color = Color.white;
                editingNoteText = SavedPlayerText.Draft(editingNoteText,
                    Widgets.TextField(new Rect(rect.x + 10f, rect.y + 26f, rect.width - 210f, 26f), editingNoteText), RimWorld17WorldAtlasAndSafetyController.MaxNoteLength);

                GUI.color = new Color(0.76f, 0.95f, 0.82f);
                if (WindowUi.ButtonText(new Rect(rect.xMax - 192f, rect.y + 26f, 92f, 26f), ja ? "保存" : "Save"))
                {
                    if (!controller.TrySaveNote(editingCityId, editingNoteText))
                    {
                        statusBannerText = ja ? "有効なメモを入力してください。" : "Enter a valid note.";
                        statusBannerIsError = true;
                        return;
                    }
                    statusBannerText = ja
                        ? string.Format("都市 [{0}] のメモを保存しました。", editingCityId)
                        : string.Format("Saved note for city [{0}].", editingCityId);
                    statusBannerIsError = false;
                    editingCityId = "";
                    editingNoteText = "";
                }

                GUI.color = Color.white;
                if (WindowUi.ButtonText(new Rect(rect.xMax - 94f, rect.y + 26f, 84f, 26f), ja ? "閉じる" : "Close"))
                {
                    editingCityId = "";
                    editingNoteText = "";
                }
            }
            finally
            {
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

                for (int i = 0; i < RimWorld17WorldAtlasAndSafetyController.CanonicalCultureKeys.Length; i++)
                {
                    string key = RimWorld17WorldAtlasAndSafetyController.CanonicalCultureKeys[i];
                    GUI.color = selectedCultureFilter == key ? new Color(0.76f, 0.90f, 1f) : Color.white;
                    Rect btnRect = new Rect(rect.x + (btnW + gap) * (i + 1), rect.y, btnW, rect.height);
                    if (WindowUi.ButtonText(btnRect, RimWorld17WorldAtlasAndSafetyController.GetCultureName(key, ja)))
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

        private void DrawTierAndFavFilterRow(Rect rect, bool ja)
        {
            float favW = 190f;
            float gap = 4f;
            float btnW = (rect.width - favW - gap * 5f) / 5f;

            Color savedColor = GUI.color;
            try
            {
                for (int t = 0; t <= 4; t++)
                {
                    GUI.color = selectedTierFilter == t ? new Color(0.80f, 0.94f, 0.82f) : Color.white;
                    string label;
                    if (t == 0)
                    {
                        label = ja ? "全段階" : "All Tiers";
                    }
                    else if (t == 4)
                    {
                        label = ja ? "Tier 4（首都）" : "Tier 4 (Capital)";
                    }
                    else
                    {
                        label = "Tier " + t.ToString();
                    }
                    if (WindowUi.ButtonText(new Rect(rect.x + (btnW + gap) * t, rect.y, btnW, rect.height), label))
                    {
                        selectedTierFilter = t;
                    }
                }

                GUI.color = favoritesOnlyFilter ? new Color(1f, 0.90f, 0.55f) : Color.white;
                string favLabel = favoritesOnlyFilter
                    ? (ja ? "★お気に入りのみ：ON" : "★ Favorites Only: ON")
                    : (ja ? "★お気に入りのみ：OFF" : "★ Favorites Only: OFF");
                if (WindowUi.ButtonText(new Rect(rect.xMax - favW, rect.y, favW, rect.height), favLabel))
                {
                    favoritesOnlyFilter = !favoritesOnlyFilter;
                }
            }
            finally
            {
                GUI.color = savedColor;
            }
        }

        private void DrawNationsTab(Rect rect, List<NationSafetySummarySnapshot> summaries, bool ja)
        {
            GameFont savedFont = Text.Font;
            TextAnchor savedAnchor = Text.Anchor;
            Color savedColor = GUI.color;

            try
            {
                int totalTreaties = RimWorld17SixNationTreatyController.Current != null
                    ? RimWorld17SixNationTreatyController.Current.SignedTreatyCount
                    : 0;
                int liberated = RimWorld17CityDefenseAndLiberationController.Current != null
                    ? RimWorld17CityDefenseAndLiberationController.Current.CitiesLiberatedCount
                    : 0;

                Rect topSummaryRect = new Rect(rect.x, rect.y, rect.width, 40f);
                Widgets.DrawBoxSolid(topSummaryRect, new Color(0.13f, 0.15f, 0.19f, 0.95f));
                Widgets.DrawBox(topSummaryRect, 1);

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.92f, 0.90f, 0.78f);
                string topText = ja
                    ? string.Format("継承圏 六国家グローバル指標 — 締結条約総数：{0} ／ 解放済都市：{1}", totalTreaties, liberated)
                    : string.Format("Inheritance Sphere Global Metrics — Signed Treaties: {0} | Liberated Cities: {1}", totalTreaties, liberated);
                WindowUi.Label(new Rect(topSummaryRect.x + 12f, topSummaryRect.y, topSummaryRect.width - 24f, topSummaryRect.height), topText);

                Rect outRect = new Rect(rect.x, rect.y + 48f, rect.width, rect.height - 48f);
                float cardH = 84f;
                Rect viewRect = new Rect(0f, 0f, outRect.width - 18f, summaries.Count * (cardH + 8f));

                WindowUi.BeginScrollView(outRect, ref nationScrollPos, viewRect);
                try
                {
                    for (int i = 0; i < summaries.Count; i++)
                    {
                        NationSafetySummarySnapshot s = summaries[i];
                        Rect cardRect = new Rect(0f, i * (cardH + 8f), viewRect.width, cardH);
                        Color bg = s.ActiveSiegeCount > 0 ? new Color(0.28f, 0.14f, 0.14f, 0.94f) : new Color(0.13f, 0.15f, 0.18f, 0.94f);
                        Widgets.DrawBoxSolid(cardRect, bg);
                        Widgets.DrawBox(cardRect, 1);

                        string cName = RimWorld17WorldAtlasAndSafetyController.GetCultureName(s.CultureKey, ja);
                        string nName = RimWorld17WorldAtlasAndSafetyController.GetNationName(s.CultureKey, ja);
                        string capName = RimWorld17WorldAtlasAndSafetyController.GetCapitalName(s.CultureKey, ja);

                        Text.Anchor = TextAnchor.MiddleLeft;
                        GUI.color = new Color(0.96f, 0.91f, 0.76f);
                        string header = ja
                            ? string.Format("{0} — {1}（首都：{2}）", cName, nName, capName)
                            : string.Format("{0} — {1} (Capital: {2})", cName, nName, capName);
                        WindowUi.Label(new Rect(cardRect.x + 12f, cardRect.y + 6f, cardRect.width - 24f, 22f), header);

                        GUI.color = Color.white;
                        string metrics = ja
                            ? string.Format("都市数：{0}   ／   友好度：{1:+#;-#;0}   ／   締結条約：{2}   ／   包囲警報：{3}", s.CityCount, s.Goodwill, s.TreatyCount, s.ActiveSiegeCount)
                            : string.Format("Cities: {0}   |   Goodwill: {1:+#;-#;0}   |   Treaties: {2}   |   Active Sieges: {3}", s.CityCount, s.Goodwill, s.TreatyCount, s.ActiveSiegeCount);
                        WindowUi.Label(new Rect(cardRect.x + 12f, cardRect.y + 30f, cardRect.width - 24f, 22f), metrics);

                        Rect barRect = new Rect(cardRect.x + 12f, cardRect.y + 56f, cardRect.width - 24f, 20f);
                        Widgets.FillableBar(barRect, s.SafetyScore);
                        Text.Anchor = TextAnchor.MiddleCenter;
                        GUI.color = s.ActiveSiegeCount > 0 ? new Color(1f, 0.80f, 0.72f) : Color.white;
                        string barLabel = ja
                            ? string.Format("勢力圏 安全度指数：{0:0}%", s.SafetyScore * 100f)
                            : string.Format("Regional Safety Index: {0:0}%", s.SafetyScore * 100f);
                        WindowUi.Label(barRect, barLabel);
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