using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

namespace Inheritance.World
{
    public enum UiLanguage { Japanese, English }
    public enum SwarmWarningLevel { Calm, Alert, Critical }
    public sealed class NationOverviewRow
    {
        public string NationId { get; internal set; } public string CultureKey { get; internal set; }
        public string DisplayName { get; internal set; } public string StanceLabel { get; internal set; }
        public int RelationScore { get; internal set; } public int ActiveCityCount { get; internal set; }
        public string CapitalCityName { get; internal set; } public bool IsTemporaryCapital { get; internal set; }
        public string WarningBadge { get; internal set; } public string NextRecommendedActionText { get; internal set; }
    }
    public sealed class EnvoyActionViewModel
    {
        public EnvoyActionKind ActionKind { get; internal set; } public string Label { get; internal set; }
        public long CooldownTicksRemaining { get; internal set; } public bool Enabled { get; internal set; }
        public string DisabledReason { get; internal set; }
    }
    public sealed class CityDetailCard
    {
        public string CityId { get; internal set; } public string CityName { get; internal set; }
        public string OwnerNationId { get; internal set; } public string TierLabel { get; internal set; }
        // -1 means no population data is recorded by the world model.
        public int PopulationEstimate { get; internal set; } public bool IsCapital { get; internal set; }
        public bool IsOccupied { get; internal set; } public bool CanVisitDistrict { get; internal set; }
        public string VisitBlockedReason { get; internal set; } public ReadOnlyCollection<EnvoyActionViewModel> AvailableEnvoyActions { get; internal set; }
    }
    public sealed class SwarmThreatBanner
    {
        public string PhaseLabel { get; internal set; } public int ThreatIndex { get; internal set; }
        public string ActivePressureSummary { get; internal set; } public SwarmWarningLevel WarningLevel { get; internal set; }
        public string RecommendedPrepText { get; internal set; }
    }
    public sealed class StartRouteCard
    {
        public string RouteId { get; internal set; } public string Title { get; internal set; } public string Summary { get; internal set; }
        public string RequiredPacksSummary { get; internal set; } public bool IsAvailableUnderCurrentDlc { get; internal set; }
        public string UnavailableReason { get; internal set; }
    }
    public sealed class WorldUiDashboardProjection
    {
        public ReadOnlyCollection<NationOverviewRow> Nations { get; internal set; }
        public ReadOnlyCollection<CityDetailCard> Cities { get; internal set; } public SwarmThreatBanner SwarmBanner { get; internal set; }
        public ReadOnlyCollection<string> ActiveDlcBadges { get; internal set; } public int CampaignDay { get; internal set; }
        public bool IsFaulted { get; internal set; } public string FaultBanner { get; internal set; } public string ProjectionDigest { get; internal set; }
    }
    public static class WorldUiViewModelProjector
    {
        private static string T(UiLanguage l, string ja, string en) { return l == UiLanguage.Japanese ? ja : en; }
        private static string NationName(string key, UiLanguage l)
        {
            string[] keys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
            int i = Array.IndexOf(keys, key); return l == UiLanguage.Japanese && i >= 0 ? CanonicalCultureNames.Get(key, true) : key;
        }
        private static string CityName(WorldBaselineCity c, UiLanguage l) { return NationName(c.CultureKey, l) + " " + c.InitialLevel.ToString(CultureInfo.InvariantCulture); }
        private static string Phase(ReductionThreatPhase p, UiLanguage l)
        {
            string[] ja = { "潜伏", "偵察", "襲撃", "包囲", "大災厄" }; string[] en = { "Dormant", "Scouting", "Raiding", "Siege", "Cataclysm" };
            return l == UiLanguage.Japanese ? ja[(int)p] : en[(int)p];
        }
        private static string ActionName(int i, UiLanguage l)
        {
            string[] ja = { "設計図を購入", "緊急援助を要請", "通商協定を交渉", "文化祭を開催", "貢物を納める" };
            string[] en = { "Purchase blueprint", "Request emergency aid", "Negotiate trade charter", "Host cultural festival", "Submit tribute" };
            return l == UiLanguage.Japanese ? ja[i] : en[i];
        }
        private static SwarmThreatBanner Banner(ReductionThreatSnapshot threat, UiLanguage l)
        {
            ReductionThreatPhase phase = threat == null ? ReductionThreatPhase.Dormant : threat.Phase;
            return new SwarmThreatBanner { PhaseLabel = Phase(phase, l), ThreatIndex = threat == null ? 0 : threat.ThreatPoints,
                WarningLevel = phase >= ReductionThreatPhase.Siege ? SwarmWarningLevel.Critical : phase >= ReductionThreatPhase.Scouting ? SwarmWarningLevel.Alert : SwarmWarningLevel.Calm,
                ActivePressureSummary = threat == null ? T(l,"脅威情報なし","Threat data unavailable") : threat.CoalitionActive ? T(l,"国家連合が活動中","Coalition active") : T(l,"国家連合は未結成","No active coalition"),
                RecommendedPrepText = phase >= ReductionThreatPhase.Raiding ? T(l,"防衛と備蓄を強化しましょう。","Strengthen defenses and stockpiles.") : T(l,"物資を備え、情勢を見守りましょう。","Stock supplies and monitor the situation.") };
        }
        public static WorldUiDashboardProjection ProjectDashboard(InheritanceCampaignFacade facade, UiLanguage lang)
        {
            return ProjectDashboard(facade, lang, null, true);
        }
        public static WorldUiDashboardProjection ProjectDashboard(InheritanceCampaignFacade facade, UiLanguage lang, DlcEnvironmentSnapshot liveDlc, bool harAvailable)
        {
            List<NationOverviewRow> nations = new List<NationOverviewRow>(); List<CityDetailCard> cities = new List<CityDetailCard>(); List<string> badges = new List<string>();
            WorldUiDashboardProjection result = new WorldUiDashboardProjection { Nations = nations.AsReadOnly(), Cities = cities.AsReadOnly(), ActiveDlcBadges = badges.AsReadOnly(), SwarmBanner = Banner(null, lang), FaultBanner = T(lang,"問題なし","No problem") };
            try
            {
                if (facade == null) throw new ArgumentNullException("facade");
                if (liveDlc != null) facade.VerifyCampaignConsistency(liveDlc, harAvailable);
                else facade.VerifyCampaignConsistency();
                var world = facade.World; long tick = facade.CurrentTick;
                result.CampaignDay = facade.CurrentDay; result.SwarmBanner = Banner(world.Threat, lang);
                IEnumerable<SupportedDlcKind> dlcSource = liveDlc != null ? (IEnumerable<SupportedDlcKind>)liveDlc.ActiveSupportedDlcs : (IEnumerable<SupportedDlcKind>)facade.ActiveDlcs;
                foreach (SupportedDlcKind dlc in dlcSource.OrderBy(x => x.ToString(), StringComparer.Ordinal)) badges.Add(dlc.ToString());
                List<WorldBaselineCity> sourceCities = world.BaselineCities.OrderBy(x => x.CityId, StringComparer.Ordinal).ToList();
                foreach (WorldBaselineNation n in world.BaselineNations.OrderBy(x => x.NationId, StringComparer.Ordinal))
                {
                    CapitalStatusSnapshot capital = world.GetCapitalStatus(n.NationId);
                    List<DiplomacyRelationSnapshot> rels = world.ReadAllRelations().Where(x => x.NationA == n.NationId || x.NationB == n.NationId).ToList();
                    bool hostile = rels.Any(x => x.Stance == DiplomacyStance.Hostile && !x.CoalitionCeasefire);
                    bool evacuated = sourceCities.Any(x => world.GetCityController(x.CityId, tick) == n.NationId && world.GetCityGovernanceStatus(x.CityId, tick) == CityGovernanceStatus.Evacuated);
                    WorldBaselineCity cap = sourceCities.FirstOrDefault(x => x.CityId == capital.CapitalCityId);
                    nations.Add(new NationOverviewRow { NationId = n.NationId, CultureKey = n.CultureKey, DisplayName = NationName(n.CultureKey, lang),
                        StanceLabel = hostile ? T(lang,"敵対関係あり","Has hostile relations") : T(lang,"国家間の関係","Relations with other nations"),
                        RelationScore = rels.Count == 0 ? 0 : (int)(rels.Sum(x => (long)x.Goodwill) / rels.Count),
                        ActiveCityCount = sourceCities.Count(x => world.GetCityController(x.CityId, tick) == n.NationId && world.GetCityGovernanceStatus(x.CityId, tick) != CityGovernanceStatus.Evacuated),
                        CapitalCityName = cap == null ? T(lang,"首都なし","No capital") : CityName(cap, lang), IsTemporaryCapital = capital.TemporaryCapital,
                        WarningBadge = evacuated ? T(lang,"避難中の都市あり","City evacuated") : hostile ? T(lang,"敵対関係","Hostile relations") : world.Threat.Phase >= ReductionThreatPhase.Raiding ? T(lang,"群体の脅威","Swarm threat") : T(lang,"警告なし","No warning"),
                        NextRecommendedActionText = evacuated ? T(lang,"都市の奪還を検討しましょう。","Consider reclaiming the city.") : hostile ? T(lang,"外交関係を確認しましょう。","Review diplomatic relations.") : T(lang,"都市と外交を確認しましょう。","Review cities and diplomacy.") });
                }
                foreach (WorldBaselineCity c in sourceCities)
                {
                    string owner = world.GetCityController(c.CityId, tick); CityGovernanceStatus status = world.GetCityGovernanceStatus(c.CityId, tick);
                    int level = world.GetCityEffectiveLevel(c.CityId, tick); List<EnvoyActionViewModel> actions = new List<EnvoyActionViewModel>();
                    string reason = status == CityGovernanceStatus.Evacuated ? T(lang,"都市は避難中です。","The city is evacuated.") : T(lang,"訪問する国家と一行を選択してください。","Choose a visiting nation and party first.");
                                        // A city can have multiple visitors; only a unique active session supplies
                    // an unambiguous visitor context for this dashboard.
                    List<VisitOperation> journal = facade.Visits.Journal.ToList();
                    List<VisitOperation> sessions = journal.Where(x => x.Kind == "enter" && x.D == c.CityId && !journal.Any(y => (y.Kind == "depart" || y.Kind == "expel") && y.A == x.Id)).ToList();
                    DistrictAccessReport access = sessions.Count == 1 ? facade.Visits.EvaluateAccess(world, sessions[0].B, c.CityId, tick) : null;
                    bool canVisit = access != null && access.EntryAllowed && access.HostNationId == sessions[0].C;
                    if (canVisit) reason = T(lang,"訪問可能です。","Visit available.");
                    else if (access != null && access.DenialReason == "HostileNation") reason = T(lang,"敵対中のため訪問できません。","The host nation is hostile.");
                    else if (access != null && access.HostNationId != sessions[0].C) reason = T(lang,"都市の支配者が変わりました。再度訪問してください。","The city's controller changed. Start a new visit.");
                    for (int i = 0; i < 5; i++)
                    {
                        // -1 means the visitor-specific cooldown cannot be determined.
                        long remaining = sessions.Count == 1 ? 0 : -1;
                        if (sessions.Count == 1 && (i == 2 || i == 3))
                        {
                            long cooldown = i == 2 ? DistrictVisitAndEnvoyEngine.TradeCharterCooldownTicks : DistrictVisitAndEnvoyEngine.CulturalFestivalCooldownTicks;
                            foreach (VisitOperation op in journal.Where(x => x.Kind == "action" && x.Number == i))
                            {
                                VisitOperation entry = journal.FirstOrDefault(x => x.Kind == "enter" && x.Id == op.A);
                                if (entry != null && entry.B == sessions[0].B && entry.C == owner && tick >= op.Tick)
                                    remaining = Math.Max(remaining, Math.Max(0L, cooldown - (tick - op.Tick)));
                            }
                        }
                        bool aid = canVisit && i == 1 && sessions[0].B != owner && (access.RelationStance == DiplomacyStance.Allied || access.CoalitionCeasefire) && (access.AccessibleDistricts.Contains(CityDistrictKind.SanctuaryWard) || access.AccessibleDistricts.Contains(CityDistrictKind.GarrisonWard));
                        string actionReason = aid ? T(lang,"利用可能です。","Available.") : remaining > 0 ? T(lang,"再使用までお待ちください。","Wait for the cooldown to finish.") : canVisit ? T(lang,"地区や必要な条件を確認してください。","Check the district and action requirements.") : reason;
                        actions.Add(new EnvoyActionViewModel { ActionKind = (EnvoyActionKind)i, Label = ActionName(i, lang), CooldownTicksRemaining = remaining, Enabled = aid, DisabledReason = actionReason });
                    }
                    cities.Add(new CityDetailCard { CityId = c.CityId, CityName = CityName(c, lang), OwnerNationId = owner,
                        TierLabel = T(lang,"都市段階 ","City tier ") + level.ToString(CultureInfo.InvariantCulture), PopulationEstimate = -1,
                        IsCapital = world.GetCapitalStatus(owner).CapitalCityId == c.CityId, IsOccupied = status == CityGovernanceStatus.Occupied,
                        CanVisitDistrict = canVisit, VisitBlockedReason = reason, AvailableEnvoyActions = actions.AsReadOnly() });
                }
            }
            catch (Exception) { nations.Clear(); cities.Clear(); badges.Clear(); result.IsFaulted = true; result.FaultBanner = T(lang,"世界の情報を表示できません。セーブデータを確認してください。","World information is unavailable. Please check the save data."); result.SwarmBanner = Banner(null, lang); }
            result.ProjectionDigest = Digest(result); return result;
        }
        public static ReadOnlyCollection<StartRouteCard> ProjectStartRoutes(DlcEnvironmentSnapshot dlc, UiLanguage lang)
        {
            if (dlc == null) throw new ArgumentNullException("dlc"); bool biotech = dlc.ActiveSupportedDlcs.Contains(SupportedDlcKind.Biotech); List<StartRouteCard> cards = new List<StartRouteCard>();
            foreach (StartRouteDefinition route in InheritanceStartRoutes.CreateStandardEight().OrderBy(x => x.Id, StringComparer.Ordinal))
            {
                bool available = biotech && !dlc.AnomalyActive;
                cards.Add(new StartRouteCard { RouteId = route.Id, Title = T(lang,route.NameJa,route.NameEn),
                    Summary = T(lang,"開始人数: ","Starting colonists: ") + route.TotalColonists.ToString(CultureInfo.InvariantCulture),
                    RequiredPacksSummary = T(lang,"Biotech、Humanoid Alien Races、必要な継承圏モジュール","Biotech, Humanoid Alien Races, and required Inheritance modules"),
                    IsAvailableUnderCurrentDlc = available, UnavailableReason = dlc.AnomalyActive ? T(lang,"Anomalyは対象外です。無効にしてください。","Anomaly is excluded; disable it to continue.") : !biotech ? T(lang,"Biotechが必要です。","Biotech is required.") : T(lang,"DLC条件を満たしています。","DLC requirements met.") });
            }
            return cards.AsReadOnly();
        }
        private static void AppendCanonical(StringBuilder b, object value)
        {
            if (value == null) { b.Append("-1:"); return; }
            string s = value as string;
            if (s != null) { b.Append(s.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(s); return; }
            if (value is IEnumerable) { b.Append('['); foreach (object item in (IEnumerable)value) AppendCanonical(b, item); b.Append(']'); return; }
            Type type = value.GetType();
            if (type.IsPrimitive || type.IsEnum) { AppendCanonical(b, Convert.ToString(value, CultureInfo.InvariantCulture)); return; }
            b.Append('{'); foreach (PropertyInfo p in type.GetProperties().OrderBy(x => x.Name, StringComparer.Ordinal)) { if (p.Name == "ProjectionDigest") continue; AppendCanonical(b, p.Name); AppendCanonical(b, p.GetValue(value, null)); } b.Append('}');
        }
        private static string Digest(WorldUiDashboardProjection projection)
        { StringBuilder b = new StringBuilder(); AppendCanonical(b, projection); using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(b.ToString()))).Replace("-", "").ToLowerInvariant(); }
    }
}


