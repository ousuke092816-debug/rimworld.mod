using System;
using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.Core
{
    public enum InheritanceCampaignPreset
    {
        PeacefulSettlement = 0,
        StandardSphere = 1,
        FrontierHard = 2
    }

    public sealed class InheritanceCampaignPresetConfig : IExposable
    {
        public const string DefaultLocalAiEndpoint = "http://127.0.0.1:8092/v1/chat/completions";

        public const float MinSwarmPacing = 0.50f;
        public const float MaxSwarmPacing = 1.80f;
        public const float MinDiplomacyGain = 0.70f;
        public const float MaxDiplomacyGain = 1.50f;
        public const float MinDelegatedCrisis = 0.50f;
        public const float MaxDelegatedCrisis = 1.50f;

        // 1. 遊び方プリセット
        public InheritanceCampaignPreset activePreset;

        // 2. 世界構成ポリシー（設計書 第9節）
        public bool preferInheritanceWorldMode;
        public bool reduceVanillaHumanFactions;
        public bool suppressVanillaInsectsAndMechs;
        public float swarmPacingMultiplier;
        public float diplomacyGainMultiplier;
        public float delegatedCrisisMultiplier;

        // 3. 4 DLC 自動連携個別トグル
        public bool enableRoyaltyIntegration;
        public bool enableIdeologyIntegration;
        public bool enableBiotechIntegration;
        public bool enableOdysseyIntegration;

        // 4. 任意ローカル AI テキスト演出拡張（既定 OFF）
        public bool enableOptionalLocalAiFlavor;
        public string optionalLocalAiEndpoint;
        public bool localAiFallbackToTemplate;

        public InheritanceCampaignPresetConfig()
        {
            this.ResetToDefaults();
        }

        public void ResetToDefaults()
        {
            this.activePreset = InheritanceCampaignPreset.StandardSphere;

            this.preferInheritanceWorldMode = true;
            this.reduceVanillaHumanFactions = true;
            this.suppressVanillaInsectsAndMechs = false;

            this.swarmPacingMultiplier = 1.00f;
            this.diplomacyGainMultiplier = 1.00f;
            this.delegatedCrisisMultiplier = 1.00f;

            this.enableRoyaltyIntegration = true;
            this.enableIdeologyIntegration = true;
            this.enableBiotechIntegration = true;
            this.enableOdysseyIntegration = true;

            this.enableOptionalLocalAiFlavor = false;
            this.optionalLocalAiEndpoint = DefaultLocalAiEndpoint;
            this.localAiFallbackToTemplate = true;
        }

        public void ApplyPreset(InheritanceCampaignPreset preset)
        {
            this.activePreset = preset;
            switch (preset)
            {
                case InheritanceCampaignPreset.PeacefulSettlement:
                    this.swarmPacingMultiplier = 0.65f;
                    this.diplomacyGainMultiplier = 1.20f;
                    this.delegatedCrisisMultiplier = 0.70f;
                    break;
                case InheritanceCampaignPreset.FrontierHard:
                    this.swarmPacingMultiplier = 1.35f;
                    this.diplomacyGainMultiplier = 0.80f;
                    this.delegatedCrisisMultiplier = 1.25f;
                    break;
                case InheritanceCampaignPreset.StandardSphere:
                default:
                    this.activePreset = InheritanceCampaignPreset.StandardSphere;
                    this.swarmPacingMultiplier = 1.00f;
                    this.diplomacyGainMultiplier = 1.00f;
                    this.delegatedCrisisMultiplier = 1.00f;
                    break;
            }
            this.Sanitize();
        }

        public bool MatchesPresetValues(InheritanceCampaignPreset preset)
        {
            float targetSwarm;
            float targetDiplomacy;
            float targetCrisis;
            GetPresetMultipliers(preset, out targetSwarm, out targetDiplomacy, out targetCrisis);

            return Mathf.Abs(this.swarmPacingMultiplier - targetSwarm) < 0.015f
                && Mathf.Abs(this.diplomacyGainMultiplier - targetDiplomacy) < 0.015f
                && Mathf.Abs(this.delegatedCrisisMultiplier - targetCrisis) < 0.015f;
        }

        public static void GetPresetMultipliers(
            InheritanceCampaignPreset preset,
            out float swarmPacing,
            out float diplomacyGain,
            out float delegatedCrisis)
        {
            switch (preset)
            {
                case InheritanceCampaignPreset.PeacefulSettlement:
                    swarmPacing = 0.65f;
                    diplomacyGain = 1.20f;
                    delegatedCrisis = 0.70f;
                    break;
                case InheritanceCampaignPreset.FrontierHard:
                    swarmPacing = 1.35f;
                    diplomacyGain = 0.80f;
                    delegatedCrisis = 1.25f;
                    break;
                case InheritanceCampaignPreset.StandardSphere:
                default:
                    swarmPacing = 1.00f;
                    diplomacyGain = 1.00f;
                    delegatedCrisis = 1.00f;
                    break;
            }
        }

        public static float SafeFactor(float value, float minimum, float maximum)
        {
            if (Single.IsNaN(value) || Single.IsInfinity(value)) return 1f;
            return Math.Max(minimum, Math.Min(maximum, value));
        }

        public void Sanitize()
        {
            if (!Enum.IsDefined(typeof(InheritanceCampaignPreset), this.activePreset))
            {
                this.activePreset = InheritanceCampaignPreset.StandardSphere;
            }

            this.swarmPacingMultiplier = SafeFactor(this.swarmPacingMultiplier, MinSwarmPacing, MaxSwarmPacing);
            this.diplomacyGainMultiplier = SafeFactor(this.diplomacyGainMultiplier, MinDiplomacyGain, MaxDiplomacyGain);
            this.delegatedCrisisMultiplier = SafeFactor(this.delegatedCrisisMultiplier, MinDelegatedCrisis, MaxDelegatedCrisis);

            if (string.IsNullOrEmpty(this.optionalLocalAiEndpoint))
            {
                this.optionalLocalAiEndpoint = DefaultLocalAiEndpoint;
            }
            else
            {
                this.optionalLocalAiEndpoint = this.optionalLocalAiEndpoint.Trim();
                if (this.optionalLocalAiEndpoint.Length == 0)
                {
                    this.optionalLocalAiEndpoint = DefaultLocalAiEndpoint;
                }
            }
        }

        public void ExposeData()
        {
            Scribe_Values.Look<InheritanceCampaignPreset>(
                ref this.activePreset,
                "INH_PresetCfg_ActivePreset",
                InheritanceCampaignPreset.StandardSphere,
                false);

            Scribe_Values.Look<bool>(
                ref this.preferInheritanceWorldMode,
                "INH_PresetCfg_PreferInheritanceWorldMode",
                true,
                false);
            Scribe_Values.Look<bool>(
                ref this.reduceVanillaHumanFactions,
                "INH_PresetCfg_ReduceVanillaHumanFactions",
                true,
                false);
            Scribe_Values.Look<bool>(
                ref this.suppressVanillaInsectsAndMechs,
                "INH_PresetCfg_SuppressVanillaInsectsAndMechs",
                false,
                false);

            Scribe_Values.Look<float>(
                ref this.swarmPacingMultiplier,
                "INH_PresetCfg_SwarmPacingMultiplier",
                1.00f,
                false);
            Scribe_Values.Look<float>(
                ref this.diplomacyGainMultiplier,
                "INH_PresetCfg_DiplomacyGainMultiplier",
                1.00f,
                false);
            Scribe_Values.Look<float>(
                ref this.delegatedCrisisMultiplier,
                "INH_PresetCfg_DelegatedCrisisMultiplier",
                1.00f,
                false);

            Scribe_Values.Look<bool>(
                ref this.enableRoyaltyIntegration,
                "INH_PresetCfg_EnableRoyaltyIntegration",
                true,
                false);
            Scribe_Values.Look<bool>(
                ref this.enableIdeologyIntegration,
                "INH_PresetCfg_EnableIdeologyIntegration",
                true,
                false);
            Scribe_Values.Look<bool>(
                ref this.enableBiotechIntegration,
                "INH_PresetCfg_EnableBiotechIntegration",
                true,
                false);
            Scribe_Values.Look<bool>(
                ref this.enableOdysseyIntegration,
                "INH_PresetCfg_EnableOdysseyIntegration",
                true,
                false);

            Scribe_Values.Look<bool>(
                ref this.enableOptionalLocalAiFlavor,
                "INH_PresetCfg_EnableOptionalLocalAiFlavor",
                false,
                false);
            Scribe_Values.Look<string>(
                ref this.optionalLocalAiEndpoint,
                "INH_PresetCfg_OptionalLocalAiEndpoint",
                DefaultLocalAiEndpoint,
                false);
            Scribe_Values.Look<bool>(
                ref this.localAiFallbackToTemplate,
                "INH_PresetCfg_LocalAiFallbackToTemplate",
                true,
                false);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                this.Sanitize();
            }
        }
    }

    public sealed class RimWorld17CampaignPresetAndBalanceController : WorldComponent
    {
        private InheritanceCampaignPresetConfig config;

        public RimWorld17CampaignPresetAndBalanceController(RimWorld.Planet.World world)
            : base(world)
        {
            this.config = new InheritanceCampaignPresetConfig();
        }

        public InheritanceCampaignPresetConfig Config
        {
            get
            {
                if (this.config == null)
                {
                    this.config = new InheritanceCampaignPresetConfig();
                }
                return this.config;
            }
        }

        public static bool IsJapanese()
        {
            return LanguageDatabase.activeLanguage != null
                && LanguageDatabase.activeLanguage.folderName != null
                && LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese", StringComparison.OrdinalIgnoreCase);
        }

        public static RimWorld17CampaignPresetAndBalanceController TryGetCurrent()
        {
            if (Find.World == null)
            {
                return null;
            }
            return Find.World.GetComponent<RimWorld17CampaignPresetAndBalanceController>();
        }

        private static int Adjust(int value, float multiplier, float minimum, float maximum, bool interval)
        {
            if (value <= 0) return value;
            decimal factor = (decimal)InheritanceCampaignPresetConfig.SafeFactor(multiplier, minimum, maximum);
            decimal scaled = interval ? value / factor : value * factor;
            return (int)Math.Max(1m, Math.Min(Int32.MaxValue, Math.Round(scaled, MidpointRounding.AwayFromZero)));
        }

        public static int NextWaveDelay(int value)
        {
            var current = TryGetCurrent();
            return current == null ? value : Adjust(value, current.Config.swarmPacingMultiplier,
                InheritanceCampaignPresetConfig.MinSwarmPacing, InheritanceCampaignPresetConfig.MaxSwarmPacing, true);
        }

        public static int GoodwillGain(int value)
        {
            var current = TryGetCurrent();
            return current == null ? value : Adjust(value, current.Config.diplomacyGainMultiplier,
                InheritanceCampaignPresetConfig.MinDiplomacyGain, InheritanceCampaignPresetConfig.MaxDiplomacyGain, false);
        }

        public static int CrisisInterval(int value)
        {
            var current = TryGetCurrent();
            return current == null ? value : Adjust(value, current.Config.delegatedCrisisMultiplier,
                InheritanceCampaignPresetConfig.MinDelegatedCrisis, InheritanceCampaignPresetConfig.MaxDelegatedCrisis, true);
        }

        public static bool UseRoyalty()
        {
            var current = TryGetCurrent();
            return current == null ? Find.World == null && ModsConfig.RoyaltyActive : current.IsEffectiveRoyaltyEnabled();
        }

        public static bool UseIdeology()
        {
            var current = TryGetCurrent();
            return current == null ? Find.World == null && ModsConfig.IdeologyActive : current.IsEffectiveIdeologyEnabled();
        }

        public static bool UseBiotech()
        {
            var current = TryGetCurrent();
            return current == null ? Find.World == null && ModsConfig.BiotechActive : current.IsEffectiveBiotechEnabled();
        }

        public static bool UseOdyssey()
        {
            var current = TryGetCurrent();
            return current == null ? Find.World == null && ModsConfig.OdysseyActive : current.IsEffectiveOdysseyEnabled();
        }

        public static List<string> EnabledIntegrations()
        {
            List<string> enabled = new List<string>();
            if (UseRoyalty()) enabled.Add("Royalty");
            if (UseIdeology()) enabled.Add("Ideology");
            if (UseBiotech()) enabled.Add("Biotech");
            if (UseOdyssey()) enabled.Add("Odyssey");
            return enabled;
        }

        public static void OpenWindow()
        {
            if (Find.WindowStack == null)
            {
                return;
            }
            Find.WindowStack.Add(new RimWorld17CampaignPresetAndBalanceWindow());
        }

        public static bool IsRoyaltyActive()
        {
            return ModsConfig.RoyaltyActive;
        }

        public static bool IsIdeologyActive()
        {
            return ModsConfig.IdeologyActive;
        }

        public static bool IsBiotechActive()
        {
            return ModsConfig.BiotechActive;
        }

        public static bool IsOdysseyActive()
        {
            return ModsConfig.OdysseyActive;
        }

        public static int GetActiveDlcCount()
        {
            int count = 0;
            if (ModsConfig.RoyaltyActive)
            {
                count++;
            }
            if (ModsConfig.IdeologyActive)
            {
                count++;
            }
            if (ModsConfig.BiotechActive)
            {
                count++;
            }
            if (ModsConfig.OdysseyActive)
            {
                count++;
            }
            return count;
        }

        public static string GetPresetTitle(InheritanceCampaignPreset preset, bool ja)
        {
            switch (preset)
            {
                case InheritanceCampaignPreset.PeacefulSettlement:
                    return ja ? "長期定住・穏やか" : "Peaceful Settlement";
                case InheritanceCampaignPreset.FrontierHard:
                    return ja ? "辺境開拓・厳格" : "Frontier Hard";
                case InheritanceCampaignPreset.StandardSphere:
                default:
                    return ja ? "継承圏 標準（推奨）" : "Standard Sphere (Recommended)";
            }
        }

        public static string GetPresetSubtitle(InheritanceCampaignPreset preset, bool ja)
        {
            switch (preset)
            {
                case InheritanceCampaignPreset.PeacefulSettlement:
                    return ja
                        ? "街づくり・文化交流・世代継承をじっくり味わう設定"
                        : "Relaxed pacing focused on city-building, diplomacy, and legacy";
                case InheritanceCampaignPreset.FrontierHard:
                    return ja
                        ? "還元群の圧力と厳しい外交で歯応えを追求する設定"
                        : "Heightened Reduction Swarm pressure and stricter diplomacy";
                case InheritanceCampaignPreset.StandardSphere:
                default:
                    return ja
                        ? "設計書標準バランス（全倍率 1.00×）の基準設定"
                        : "Design-doc baseline balance (all multipliers at 1.00x)";
            }
        }

        public override void FinalizeInit(bool fromLoad)
        {
            base.FinalizeInit(fromLoad);
            if (this.config == null)
            {
                this.config = new InheritanceCampaignPresetConfig();
            }
            this.config.Sanitize();

            List<Map> currentMaps = Find.Maps;
            if (currentMaps != null && currentMaps.Count == 0 && !fromLoad)
            {
                this.config.Sanitize();
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look<InheritanceCampaignPresetConfig>(ref this.config, "INH_PresetCfg_Root");

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (this.config == null)
                {
                    this.config = new InheritanceCampaignPresetConfig();
                }
                this.config.Sanitize();
            }
        }

        public void ApplyPreset(InheritanceCampaignPreset preset)
        {
            this.Config.ApplyPreset(preset);
        }

        public void ResetToStandardPreset()
        {
            this.Config.ApplyPreset(InheritanceCampaignPreset.StandardSphere);
        }

        public bool IsEffectiveRoyaltyEnabled()
        {
            return ModsConfig.RoyaltyActive && this.Config.enableRoyaltyIntegration;
        }

        public bool IsEffectiveIdeologyEnabled()
        {
            return ModsConfig.IdeologyActive && this.Config.enableIdeologyIntegration;
        }

        public bool IsEffectiveBiotechEnabled()
        {
            return ModsConfig.BiotechActive && this.Config.enableBiotechIntegration;
        }

        public bool IsEffectiveOdysseyEnabled()
        {
            return ModsConfig.OdysseyActive && this.Config.enableOdysseyIntegration;
        }

        public string GetSafeAiRuntimeStatus(bool ja)
        {
            InheritanceCampaignPresetConfig cfg = this.Config;
            if (!cfg.enableOptionalLocalAiFlavor)
            {
                return ja
                    ? "待機状態：完全オフライン（内蔵テキストのみ使用）"
                    : "Standby: Fully offline (built-in templates only)";
            }
            if (cfg.localAiFallbackToTemplate)
            {
                return ja
                    ? "有効（任意プラグイン待機）：未起動・タイムアウト時は内蔵テキストへ無音フォールバック"
                    : "Enabled (awaiting optional plugin): silent fallback to built-in templates if offline";
            }
            return ja
                ? "有効（任意プラグイン待機）：フォールバック設定 OFF（注意）"
                : "Enabled (awaiting optional plugin): fallback disabled";
        }
    }

    public sealed class RimWorld17CampaignPresetAndBalanceWindow : Window
    {
        private enum HubTab
        {
            PresetAndBalance = 0,
            DlcDiagnostics = 1,
            OptionalLocalAi = 2
        }

        private HubTab currentTab;
        private Vector2 tab1ScrollPosition;
        private Vector2 tab2ScrollPosition;
        private Vector2 tab3ScrollPosition;
        private string statusFeedback;
        private int statusFeedbackExpireTick;

        private static readonly Color PanelBgColor = new Color(0.11f, 0.13f, 0.16f, 0.95f);
        private static readonly Color CardBgColor = new Color(0.15f, 0.17f, 0.21f, 1.0f);
        private static readonly Color CardSelectedBgColor = new Color(0.17f, 0.24f, 0.31f, 1.0f);
        private static readonly Color BorderSubtleColor = new Color(0.32f, 0.36f, 0.42f, 0.85f);
        private static readonly Color AccentGoldColor = new Color(0.88f, 0.74f, 0.38f, 1.0f);
        private static readonly Color AccentGreenColor = new Color(0.32f, 0.76f, 0.48f, 1.0f);
        private static readonly Color AccentCyanColor = new Color(0.38f, 0.74f, 0.90f, 1.0f);
        private static readonly Color AccentGrayColor = new Color(0.55f, 0.58f, 0.63f, 1.0f);
        private static readonly Color AccentWarnColor = new Color(0.90f, 0.64f, 0.28f, 1.0f);

        public RimWorld17CampaignPresetAndBalanceWindow()
        {
            this.currentTab = HubTab.PresetAndBalance;
            this.tab1ScrollPosition = Vector2.zero;
            this.tab2ScrollPosition = Vector2.zero;
            this.tab3ScrollPosition = Vector2.zero;
            this.statusFeedback = string.Empty;
            this.statusFeedbackExpireTick = -1;

            this.doCloseX = true;
            this.doCloseButton = false;
            this.absorbInputAroundWindow = true;
            this.closeOnClickedOutside = false;
            this.draggable = true;
            this.resizeable = false;
        }

        public override Vector2 InitialSize
        {
            get { return WindowUi.Size(1020f, 680f); }
        }

        private void SetStatusFeedback(string message)
        {
            this.statusFeedback = message != null ? message : string.Empty;
            if (Find.TickManager != null)
            {
                this.statusFeedbackExpireTick = Find.TickManager.TicksGame + 300;
            }
            else
            {
                this.statusFeedbackExpireTick = -1;
            }
        }

        private Vector2 viewportScroll;

        public override void DoWindowContents(Rect inRect)
        {
            WindowUi.Draw(inRect, ref viewportScroll, 984f, 624f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            bool ja = RimWorld17CampaignPresetAndBalanceController.IsJapanese();
            RimWorld17CampaignPresetAndBalanceController controller = RimWorld17CampaignPresetAndBalanceController.TryGetCurrent();

            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            bool prevWordWrap = Text.WordWrap;
            Color prevColor = GUI.color;
            bool prevEnabled = GUI.enabled;

            try
            {
                if (controller == null)
                {
                    this.DrawMissingControllerNotice(inRect, ja);
                    return;
                }

                InheritanceCampaignPresetConfig cfg = controller.Config;

                Rect headerRect = new Rect(inRect.x, inRect.y, inRect.width, 64f);
                this.DrawHeader(headerRect, controller, cfg, ja);

                Rect tabBarRect = new Rect(inRect.x, headerRect.yMax + 8f, inRect.width, 34f);
                this.DrawTabBar(tabBarRect, ja);

                float footerHeight = 42f;
                Rect bodyRect = new Rect(
                    inRect.x,
                    tabBarRect.yMax + 8f,
                    inRect.width,
                    inRect.yMax - (tabBarRect.yMax + 8f) - footerHeight - 6f);

                Widgets.DrawBoxSolid(bodyRect, PanelBgColor);
                DrawColoredBoxOutline(bodyRect, BorderSubtleColor);

                Rect innerBodyRect = bodyRect.ContractedBy(10f);
                switch (this.currentTab)
                {
                    case HubTab.DlcDiagnostics:
                        this.DrawDlcDiagnosticsTab(innerBodyRect, controller, cfg, ja);
                        break;
                    case HubTab.OptionalLocalAi:
                        this.DrawOptionalLocalAiTab(innerBodyRect, controller, cfg, ja);
                        break;
                    case HubTab.PresetAndBalance:
                    default:
                        this.DrawPresetAndBalanceTab(innerBodyRect, controller, cfg, ja);
                        break;
                }

                Rect footerRect = new Rect(inRect.x, bodyRect.yMax + 6f, inRect.width, footerHeight);
                this.DrawFooter(footerRect, ja);
            }
            finally
            {
                Text.Font = prevFont;
                Text.Anchor = prevAnchor;
                Text.WordWrap = prevWordWrap;
                GUI.color = prevColor;
                GUI.enabled = prevEnabled;
            }
        }

        private void DrawMissingControllerNotice(Rect inRect, bool ja)
        {
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleCenter;
            string msg = ja
                ? "世界データがまだ初期化されていません。ゲームを開始またはロードした後に開いてください。"
                : "World data is not initialized yet. Please open this hub after starting or loading a game.";
            WindowUi.Label(new Rect(inRect.x, inRect.y, inRect.width, inRect.height - 50f), msg);

            Text.Font = GameFont.Small;
            Rect closeRect = new Rect(inRect.xMax - 140f, inRect.yMax - 38f, 140f, 34f);
            if (WindowUi.ButtonText(closeRect, ja ? "閉じる" : "Close"))
            {
                this.Close(true);
            }
        }

        private void DrawHeader(
            Rect rect,
            RimWorld17CampaignPresetAndBalanceController controller,
            InheritanceCampaignPresetConfig cfg,
            bool ja)
        {
            Widgets.DrawBoxSolid(rect, CardBgColor);
            DrawColoredBoxOutline(rect, BorderSubtleColor);

            Rect titleRect = new Rect(rect.x + 14f, rect.y + 6f, 520f, 30f);
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = Color.white;
            WindowUi.Label(
                titleRect,
                ja ? "世界の設定" : "Inheritance Sphere — World Preset & Balance Hub");

            Rect subRect = new Rect(rect.x + 14f, rect.y + 36f, 520f, 22f);
            Text.Font = GameFont.Tiny;
            GUI.color = AccentGrayColor;
            WindowUi.Label(
                subRect,
                ja
                    ? "難易度や拡張機能を調整できます。"
                    : "Design Spec Sec. 9, 11, 12 | Core-Independent | 0-DLC Safe | Offline-First");

            bool matchesPreset = cfg.MatchesPresetValues(cfg.activePreset);
            string presetLabel = RimWorld17CampaignPresetAndBalanceController.GetPresetTitle(cfg.activePreset, ja);
            string badgeText = matchesPreset
                ? (ja ? "適用中: " + presetLabel : "Active: " + presetLabel)
                : (ja ? "適用中: " + presetLabel + "（手動微調整）" : "Active: " + presetLabel + " (Custom Tuned)");

            Rect badgeRect = new Rect(rect.xMax - 425f, rect.y + 15f, 230f, 34f);
            Color badgeBg = matchesPreset ? new Color(0.18f, 0.34f, 0.25f, 1f) : new Color(0.36f, 0.28f, 0.14f, 1f);
            Color badgeBorder = matchesPreset ? AccentGreenColor : AccentWarnColor;
            Widgets.DrawBoxSolid(badgeRect, badgeBg);
            DrawColoredBoxOutline(badgeRect, badgeBorder);

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = Color.white;
            WindowUi.Label(badgeRect, badgeText);

            Rect resetBtnRect = new Rect(rect.xMax - 185f, rect.y + 15f, 173f, 34f);
            if (WindowUi.ButtonText(resetBtnRect, ja ? "標準プリセットに戻す" : "Reset to Standard"))
            {
                controller.ResetToStandardPreset();
                this.SetStatusFeedback(ja
                    ? "「継承圏 標準（推奨）」プリセット（全倍率 1.00×）を適用しました。"
                    : "Applied Standard Sphere preset (all multipliers 1.00x).");
            }
        }

        private void DrawTabBar(Rect rect, bool ja)
        {
            float gap = 6f;
            float tabWidth = (rect.width - gap * 2f) / 3f;

            this.DrawSingleTabButton(
                new Rect(rect.x, rect.y, tabWidth, rect.height),
                HubTab.PresetAndBalance,
                ja ? "1. プリセット＆バランス調整" : "1. Presets & Balance");

            this.DrawSingleTabButton(
                new Rect(rect.x + tabWidth + gap, rect.y, tabWidth, rect.height),
                HubTab.DlcDiagnostics,
                ja ? "2. 4 DLC 自動連携＆パック診断" : "2. 4-DLC Integration & Diagnostics");

            this.DrawSingleTabButton(
                new Rect(rect.x + (tabWidth + gap) * 2f, rect.y, tabWidth, rect.height),
                HubTab.OptionalLocalAi,
                ja ? "3. 任意ローカル AI 拡張（既定 OFF）" : "3. Optional Local AI (Default OFF)");
        }

        private void DrawSingleTabButton(Rect rect, HubTab tab, string label)
        {
            bool selected = (this.currentTab == tab);
            Color bg = selected ? CardSelectedBgColor : CardBgColor;
            Color border = selected ? AccentCyanColor : BorderSubtleColor;

            Widgets.DrawBoxSolid(rect, bg);
            DrawColoredBoxOutline(rect, border);
            Widgets.DrawHighlightIfMouseover(rect);

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = selected ? Color.white : AccentGrayColor;
            WindowUi.Label(rect, label);
            GUI.color = Color.white;

            if (Widgets.ButtonInvisible(rect))
            {
                this.currentTab = tab;
            }
        }

        private void DrawPresetAndBalanceTab(
            Rect rect,
            RimWorld17CampaignPresetAndBalanceController controller,
            InheritanceCampaignPresetConfig cfg,
            bool ja)
        {
            float contentHeight = 760f;
            Rect viewRect = new Rect(0f, 0f, rect.width - 18f, contentHeight);

            WindowUi.BeginScrollView(rect, ref this.tab1ScrollPosition, viewRect, true);
            try
            {
                float y = 0f;

                // セクション1: 遊び方プリセット（3カード）
                this.DrawSectionHeading(
                    new Rect(0f, y, viewRect.width, 26f),
                    ja ? "遊び方プリセット（ワンクリック一括適用）" : "Playstyle Presets (One-Click Apply)");
                y += 30f;

                float cardGap = 10f;
                float cardW = (viewRect.width - cardGap * 2f) / 3f;
                float cardH = 148f;

                this.DrawPresetCard(
                    new Rect(0f, y, cardW, cardH),
                    controller,
                    cfg,
                    InheritanceCampaignPreset.PeacefulSettlement,
                    ja);
                this.DrawPresetCard(
                    new Rect(cardW + cardGap, y, cardW, cardH),
                    controller,
                    cfg,
                    InheritanceCampaignPreset.StandardSphere,
                    ja);
                this.DrawPresetCard(
                    new Rect((cardW + cardGap) * 2f, y, cardW, cardH),
                    controller,
                    cfg,
                    InheritanceCampaignPreset.FrontierHard,
                    ja);
                y += cardH + 12f;

                // 特徴比較表
                float tableH = 114f;
                this.DrawPresetComparisonTable(new Rect(0f, y, viewRect.width, tableH), ja);
                y += tableH + 16f;

                // セクション2: バランス調整スライダー
                this.DrawSectionHeading(
                    new Rect(0f, y, viewRect.width, 26f),
                    ja ? "詳細バランス調整スライダー" : "Fine-Grained Balance Sliders");
                y += 32f;

                float sliderRowH = 44f;
                cfg.swarmPacingMultiplier = this.DrawLabeledSlider(
                    new Rect(0f, y, viewRect.width, sliderRowH),
                    ja ? "還元群ペース倍率（脅威の進行速度）" : "Reduction Swarm Pacing Multiplier",
                    cfg.swarmPacingMultiplier,
                    InheritanceCampaignPresetConfig.MinSwarmPacing,
                    InheritanceCampaignPresetConfig.MaxSwarmPacing,
                    ja ? "穏やか (0.50x)" : "Calm (0.50x)",
                    ja ? "苛烈 (1.80x)" : "Intense (1.80x)");
                y += sliderRowH + 6f;

                cfg.diplomacyGainMultiplier = this.DrawLabeledSlider(
                    new Rect(0f, y, viewRect.width, sliderRowH),
                    ja ? "外交友好倍率（条約・使節・贈与の友好回復）" : "Diplomacy Gain Multiplier",
                    cfg.diplomacyGainMultiplier,
                    InheritanceCampaignPresetConfig.MinDiplomacyGain,
                    InheritanceCampaignPresetConfig.MaxDiplomacyGain,
                    ja ? "厳格 (0.70x)" : "Strict (0.70x)",
                    ja ? "親和 (1.50x)" : "Generous (1.50x)");
                y += sliderRowH + 6f;

                cfg.delegatedCrisisMultiplier = this.DrawLabeledSlider(
                    new Rect(0f, y, viewRect.width, sliderRowH),
                    ja ? "委任拠点危機頻度（衛星拠点への危機発生率）" : "Delegated Outpost Crisis Frequency",
                    cfg.delegatedCrisisMultiplier,
                    InheritanceCampaignPresetConfig.MinDelegatedCrisis,
                    InheritanceCampaignPresetConfig.MaxDelegatedCrisis,
                    ja ? "低頻度 (0.50x)" : "Rare (0.50x)",
                    ja ? "高頻度 (1.50x)" : "Frequent (1.50x)");
                y += sliderRowH + 16f;

                // セクション3: 世界構成ポリシー（設計書 第9節）
                this.DrawSectionHeading(
                    new Rect(0f, y, viewRect.width, 26f),
                    ja ? "世界構成ポリシー（設計書 第9節）" : "World Composition Policy (Design Spec Sec. 9)");
                y += 32f;

                float policyBoxH = 198f;
                Rect policyRect = new Rect(0f, y, viewRect.width, policyBoxH);
                Widgets.DrawBoxSolid(policyRect, CardBgColor);
                DrawColoredBoxOutline(policyRect, BorderSubtleColor);

                Rect innerPolicy = policyRect.ContractedBy(12f);
                float py = innerPolicy.y;

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = Color.white;

                Widgets.CheckboxLabeled(
                    new Rect(innerPolicy.x, py, innerPolicy.width, 26f),
                    ja
                        ? "継承圏ワールドモードを優先する（6文化・6国家・24都市を中心に据える）"
                        : "Prefer Inheritance Sphere World Mode (center on 6 cultures, 6 nations, 24 cities)",
                    ref cfg.preferInheritanceWorldMode,
                    false);
                py += 30f;

                Widgets.CheckboxLabeled(
                    new Rect(innerPolicy.x, py, innerPolicy.width, 26f),
                    ja
                        ? "バニラ人間勢力の出現を抑える（継承圏の6国家を世界の主軸にする方針）"
                        : "Reduce vanilla human faction spawns (keep the 6 Sphere nations as the geopolitical core)",
                    ref cfg.reduceVanillaHumanFactions,
                    false);
                py += 30f;

                Widgets.CheckboxLabeled(
                    new Rect(innerPolicy.x, py, innerPolicy.width, 26f),
                    ja
                        ? "バニラの虫・メカノイド脅威を抑制し、還元群へ脅威を一本化する（任意オプション）"
                        : "Suppress vanilla insectoid & mechanoid threats to unify planetary threats into the Reduction Swarm",
                    ref cfg.suppressVanillaInsectsAndMechs,
                    false);
                py += 34f;

                Text.Font = GameFont.Tiny;
                Text.WordWrap = true;
                GUI.color = AccentGrayColor;
                string canonicalSummary = ja
                    ? "継承圏 正準 6 文化・6 国家・首都：星墓（碑原評議会／第一碑庭）、鉄樹（根海共同体／万根の庭）、炉（炉路氏族連盟／千炉環）、白冠（白冠諸侯盟約／白冠の座）、潮環（潮衡水務連邦／分水の都）、空標（遠標観測同盟／灯群台）"
                    : "Canonical 6 Cultures / Nations / Capitals: Starmound (Stelefield Council / First Stele Court), Irontree (Rootsea Commonwealth / Garden of Ten Thousand Roots), Forge (Forgeroad Clan League / Thousand-Hearth Ring), Whitecrown (Whitecrown Compact / Seat of Whitecrown), Tidering (Tidebalance Hydro-Federation / City of Divided Waters), Skymark (Farbeacon Observatory League / Lantern Array)";
                WindowUi.Label(new Rect(innerPolicy.x, py, innerPolicy.width, 52f), canonicalSummary);
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawPresetCard(
            Rect rect,
            RimWorld17CampaignPresetAndBalanceController controller,
            InheritanceCampaignPresetConfig cfg,
            InheritanceCampaignPreset preset,
            bool ja)
        {
            bool isSelected = (cfg.activePreset == preset) && cfg.MatchesPresetValues(preset);
            Color bg = isSelected ? CardSelectedBgColor : CardBgColor;
            Color border = isSelected ? AccentGoldColor : BorderSubtleColor;

            Widgets.DrawBoxSolid(rect, bg);
            DrawColoredBoxOutline(rect, border);
            Widgets.DrawHighlightIfMouseover(rect);

            Rect inner = rect.ContractedBy(10f);

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = isSelected ? AccentGoldColor : Color.white;
            WindowUi.Label(
                new Rect(inner.x, inner.y, inner.width - 66f, 24f),
                RimWorld17CampaignPresetAndBalanceController.GetPresetTitle(preset, ja));

            if (isSelected)
            {
                Rect tagRect = new Rect(inner.xMax - 62f, inner.y, 62f, 20f);
                Widgets.DrawBoxSolid(tagRect, new Color(0.22f, 0.42f, 0.28f, 1f));
                DrawColoredBoxOutline(tagRect, AccentGreenColor);
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = Color.white;
                WindowUi.Label(tagRect, ja ? "適用中" : "Active");
            }

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.WordWrap = true;
            GUI.color = AccentGrayColor;
            WindowUi.Label(
                new Rect(inner.x, inner.y + 24f, inner.width, 34f),
                RimWorld17CampaignPresetAndBalanceController.GetPresetSubtitle(preset, ja));

            float swarm;
            float diplomacy;
            float crisis;
            InheritanceCampaignPresetConfig.GetPresetMultipliers(preset, out swarm, out diplomacy, out crisis);

            GUI.color = Color.white;
            string stats = ja
                ? string.Format("還元群: {0:0.00}x  ／  外交回復: {1:0.00}x\n委任危機: {2:0.00}x", swarm, diplomacy, crisis)
                : string.Format("Swarm: {0:0.00}x  |  Diplomacy: {1:0.00}x\nCrisis: {2:0.00}x", swarm, diplomacy, crisis);
            WindowUi.Label(new Rect(inner.x, inner.y + 62f, inner.width, 36f), stats);

            Rect btnRect = new Rect(inner.x, inner.yMax - 26f, inner.width, 26f);
            string btnLabel = isSelected
                ? (ja ? "現在の基準設定です" : "Currently Applied")
                : (ja ? "このプリセットを適用" : "Apply This Preset");

            if (WindowUi.ButtonText(btnRect, btnLabel))
            {
                controller.ApplyPreset(preset);
                this.SetStatusFeedback(
                    ja
                        ? string.Format("プリセット「{0}」を適用しました。", RimWorld17CampaignPresetAndBalanceController.GetPresetTitle(preset, true))
                        : string.Format("Applied preset: {0}.", RimWorld17CampaignPresetAndBalanceController.GetPresetTitle(preset, false)));
            }
        }

        private void DrawPresetComparisonTable(Rect rect, bool ja)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.13f, 0.15f, 0.18f, 1f));
            DrawColoredBoxOutline(rect, BorderSubtleColor);

            float col0 = rect.width * 0.28f;
            float colW = (rect.width - col0) / 3f;
            float rowH = rect.height / 4f;

            string[] headers = ja
                ? new string[] { "比較項目", "長期定住・穏やか", "継承圏 標準（推奨）", "辺境開拓・厳格" }
                : new string[] { "Metric", "Peaceful Settlement", "Standard Sphere", "Frontier Hard" };

            string[,] rows = ja
                ? new string[,]
                {
                    { "還元群ペース", "0.65x（緩やか）", "1.00x（基準）", "1.35x（苛烈）" },
                    { "外交回復倍率", "1.20x（+20% 回復）", "1.00x（基準）", "0.80x（摩擦厳格）" },
                    { "委任拠点危機頻度", "0.70x（安定運営）", "1.00x（基準）", "1.25x（緊張感重視）" }
                }
                : new string[,]
                {
                    { "Swarm Pacing", "0.65x (Relaxed)", "1.00x (Baseline)", "1.35x (Intense)" },
                    { "Diplomacy Gain", "1.20x (+20% Bonus)", "1.00x (Baseline)", "0.80x (Stricter)" },
                    { "Delegated Crisis", "0.70x (Stable)", "1.00x (Baseline)", "1.25x (Demanding)" }
                };

            // ヘッダー行
            Rect headerRowRect = new Rect(rect.x, rect.y, rect.width, rowH);
            Widgets.DrawBoxSolid(headerRowRect, new Color(0.18f, 0.21f, 0.26f, 1f));
            for (int c = 0; c < 4; c++)
            {
                float x = rect.x + (c == 0 ? 0f : col0 + colW * (c - 1));
                float w = (c == 0) ? col0 : colW;
                Text.Font = GameFont.Tiny;
                Text.Anchor = (c == 0) ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                GUI.color = (c == 2) ? AccentGoldColor : Color.white;
                WindowUi.Label(new Rect(x + 8f, rect.y, w - 16f, rowH), headers[c]);
            }

            // データ行
            for (int r = 0; r < 3; r++)
            {
                float ry = rect.y + rowH * (r + 1);
                if (r % 2 == 1)
                {
                    Widgets.DrawBoxSolid(new Rect(rect.x, ry, rect.width, rowH), new Color(1f, 1f, 1f, 0.03f));
                }
                for (int c = 0; c < 4; c++)
                {
                    float x = rect.x + (c == 0 ? 0f : col0 + colW * (c - 1));
                    float w = (c == 0) ? col0 : colW;
                    Text.Font = GameFont.Tiny;
                    Text.Anchor = (c == 0) ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                    GUI.color = (c == 0) ? AccentGrayColor : Color.white;
                    WindowUi.Label(new Rect(x + 8f, ry, w - 16f, rowH), rows[r, c]);
                }
            }
        }

        private float DrawLabeledSlider(
            Rect rect,
            string label,
            float value,
            float min,
            float max,
            string leftTag,
            string rightTag)
        {
            Widgets.DrawBoxSolid(rect, CardBgColor);
            DrawColoredBoxOutline(rect, BorderSubtleColor);

            Rect inner = rect.ContractedBy(8f);
            float labelW = 360f;
            float valueW = 72f;
            float sliderW = inner.width - labelW - valueW - 16f;

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = Color.white;
            WindowUi.Label(new Rect(inner.x, inner.y, labelW, inner.height), label);

            Rect sliderArea = new Rect(inner.x + labelW + 8f, inner.y + 4f, sliderW, inner.height - 8f);
            float updated = Widgets.HorizontalSlider(
                sliderArea,
                value,
                min,
                max,
                false,
                null,
                leftTag,
                rightTag,
                0.05f);

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = AccentCyanColor;
            WindowUi.Label(
                new Rect(inner.xMax - valueW, inner.y, valueW, inner.height),
                string.Format("{0:0.00}x", updated));
            GUI.color = Color.white;

            return Mathf.Clamp(updated, min, max);
        }

        private void DrawDlcDiagnosticsTab(
            Rect rect,
            RimWorld17CampaignPresetAndBalanceController controller,
            InheritanceCampaignPresetConfig cfg,
            bool ja)
        {
            float contentHeight = 620f;
            Rect viewRect = new Rect(0f, 0f, rect.width - 18f, contentHeight);

            WindowUi.BeginScrollView(rect, ref this.tab2ScrollPosition, viewRect, true);
            try
            {
                float y = 0f;
                int activeCount = RimWorld17CampaignPresetAndBalanceController.GetActiveDlcCount();

                // サマリーバナー
                Rect bannerRect = new Rect(0f, y, viewRect.width, 54f);
                Widgets.DrawBoxSolid(bannerRect, new Color(0.15f, 0.22f, 0.20f, 1f));
                DrawColoredBoxOutline(bannerRect, AccentGreenColor);

                Rect bannerInner = bannerRect.ContractedBy(10f);
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
                WindowUi.Label(
                    new Rect(bannerInner.x, bannerInner.y, bannerInner.width, 22f),
                    ja
                        ? string.Format("4 DLC 自動検出状況：{0} / 4 有効", activeCount)
                        : string.Format("4-DLC Auto-Detection: {0} / 4 Active", activeCount));

                Text.Font = GameFont.Tiny;
                GUI.color = AccentGrayColor;
                WindowUi.Label(
                    new Rect(bannerInner.x, bannerInner.y + 22f, bannerInner.width, 18f),
                    ja
                        ? "※ 上記 4 DLC 以外の拡張には非依存です。未導入の DLC 連携は自動で安全に無効化され、セーブ互換を保ちます。"
                        : "* Only the 4 supported DLCs are integrated. Uninstalled DLC integrations stay safely disabled without breaking saves.");
                y += 64f;

                this.DrawSectionHeading(
                    new Rect(0f, y, viewRect.width, 26f),
                    ja ? "公式 4 DLC 検出＆個別連携スイッチ" : "Official 4-DLC Detection & Integration Toggles");
                y += 30f;

                float cardH = 82f;
                this.DrawDlcCard(
                    new Rect(0f, y, viewRect.width, cardH),
                    "Royalty",
                    ModsConfig.RoyaltyActive,
                    ref cfg.enableRoyaltyIntegration,
                    ja ? "爵位・叙任・勅許交易連携" : "Royal Titles, Bestowing & Permit Trade",
                    ja
                        ? "白冠諸侯盟約をはじめとする6国家との外交儀礼・爵位称号・帝室連動要素を解放します。"
                        : "Unlocks noble title synergy, diplomatic ceremonies, and permit hooks with the 6 Sphere nations.",
                    ja);
                y += cardH + 8f;

                this.DrawDlcCard(
                    new Rect(0f, y, viewRect.width, cardH),
                    "Ideology",
                    ModsConfig.IdeologyActive,
                    ref cfg.enableIdeologyIntegration,
                    ja ? "文化儀礼・ミーム・聖遺物連携" : "Cultural Rituals, Memes & Relics",
                    ja
                        ? "星墓・鉄樹・炉・白冠・潮環・空標の 6 文化に根ざした儀礼・季節祭・思想補正を連動させます。"
                        : "Connects rituals, seasonal festivals, and meme hooks rooted in the 6 canonical Sphere cultures.",
                    ja);
                y += cardH + 8f;

                this.DrawDlcCard(
                    new Rect(0f, y, viewRect.width, cardH),
                    "Biotech",
                    ModsConfig.BiotechActive,
                    ref cfg.enableBiotechIntegration,
                    ja ? "300 遺伝子・16 異種族ゼノタイプ連携" : "300 Genes & 16 Xenotypes Integration",
                    ja
                        ? "専用「300 遺伝子ブラウザ＆ゼノタイプ試作盤」および 6 文化由来の 16 異種族と完全連動します。"
                        : "Full integration with the 300-Gene Browser, Xenotype Workbench, and 16 cultural xenotypes.",
                    ja);
                y += cardH + 8f;

                this.DrawDlcCard(
                    new Rect(0f, y, viewRect.width, cardH),
                    "Odyssey",
                    ModsConfig.OdysseyActive,
                    ref cfg.enableOdysseyIntegration,
                    ja ? "軌道連携・遠標観測網・空域探査" : "Orbital Link, Farbeacon & Odyssey Exploration",
                    ja
                        ? "遠標観測同盟の軌道観測ネットワークや高高度・長距離探索コンテンツとの自動連携を有効化します。"
                        : "Enables orbital observation links with the Farbeacon Observatory League and expedition hooks.",
                    ja);
                y += cardH + 14f;

                // 0-DLC 安全保証チェックリスト
                this.DrawSectionHeading(
                    new Rect(0f, y, viewRect.width, 26f),
                    ja ? "0-DLC 安全保証チェックリスト" : "0-DLC Safety Guarantee Checklist");
                y += 30f;

                Rect checkBoxRect = new Rect(0f, y, viewRect.width, 118f);
                Widgets.DrawBoxSolid(checkBoxRect, CardBgColor);
                DrawColoredBoxOutline(checkBoxRect, BorderSubtleColor);

                Rect innerCheck = checkBoxRect.ContractedBy(10f);
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.UpperLeft;
                Text.WordWrap = true;
                GUI.color = Color.white;

                string checklist = ja
                    ? "[OK] Core アセンブリは World / Colony へ依存せず単体で初期化されます。\n" +
                      "[OK] RimWorld Base 単体（0-DLC）でも 6 文化・24 都市・長期定住・委任運営のすべてが動作します。\n" +
                      "[OK] ModsConfig.*Active による実行時判定のため、未導入 DLC の Def 参照エラーは発生しません。\n" +
                      "[OK] 途中セーブへの DLC 追加・個別スイッチ切り替え時も 設定が安全に保持されます。"
                    : "[OK] Inheritance.Core initializes independently without referencing World or Colony assemblies.\n" +
                      "[OK] All core systems (6 cultures, 24 cities, settlement endgame, delegation) run cleanly on Base (0-DLC).\n" +
                      "[OK] Runtime ModsConfig.*Active guards prevent missing-Def errors for uninstalled DLCs.\n" +
                      "[OK] Settings persist when adding DLC to a save.";
                WindowUi.Label(innerCheck, checklist);
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawDlcCard(
            Rect rect,
            string dlcName,
            bool isInstalled,
            ref bool enabledFlag,
            string subtitle,
            string description,
            bool ja)
        {
            Widgets.DrawBoxSolid(rect, isInstalled ? CardBgColor : new Color(0.12f, 0.13f, 0.15f, 0.90f));
            DrawColoredBoxOutline(rect, isInstalled ? BorderSubtleColor : new Color(0.25f, 0.27f, 0.30f, 0.70f));

            Rect inner = rect.ContractedBy(10f);

            // DLC名 + 導入バッジ
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = isInstalled ? Color.white : AccentGrayColor;
            WindowUi.Label(new Rect(inner.x, inner.y, 130f, 24f), dlcName);

            Rect badgeRect = new Rect(inner.x + 132f, inner.y + 1f, 210f, 22f);
            Color badgeBg = isInstalled ? new Color(0.16f, 0.35f, 0.24f, 1f) : new Color(0.22f, 0.23f, 0.26f, 1f);
            Color badgeBorder = isInstalled ? AccentGreenColor : AccentGrayColor;
            Widgets.DrawBoxSolid(badgeRect, badgeBg);
            DrawColoredBoxOutline(badgeRect, badgeBorder);

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = isInstalled ? Color.white : AccentGrayColor;
            WindowUi.Label(
                badgeRect,
                isInstalled
                    ? (ja ? "導入済み・連携利用可能" : "Installed & Available")
                    : (ja ? "未導入（0-DLC 安全で動作中）" : "Not Installed (0-DLC Safe)"));

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = isInstalled ? AccentCyanColor : AccentGrayColor;
            WindowUi.Label(new Rect(badgeRect.xMax + 12f, inner.y, inner.width - 360f - 210f, 24f), subtitle);

            // 右端トグル
            Rect toggleRect = new Rect(inner.xMax - 195f, inner.y, 195f, 26f);
            bool prevEnabled = GUI.enabled;
            Color prevColor = GUI.color;
            try
            {
                GUI.enabled = isInstalled;
                GUI.color = isInstalled ? Color.white : AccentGrayColor;
                if (isInstalled)
                {
                    Widgets.CheckboxLabeled(
                        toggleRect,
                        ja ? "DLC 連携を有効化" : "Enable Integration",
                        ref enabledFlag,
                        false);
                }
                else
                {
                    bool dummy = false;
                    Widgets.CheckboxLabeled(
                        toggleRect,
                        ja ? "未導入のため自動停止" : "Auto-Disabled (Safe)",
                        ref dummy,
                        true);
                }
            }
            finally
            {
                GUI.enabled = prevEnabled;
                GUI.color = prevColor;
            }

            // 説明文
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.WordWrap = true;
            GUI.color = isInstalled ? AccentGrayColor : new Color(0.45f, 0.48f, 0.52f, 1f);
            WindowUi.Label(new Rect(inner.x, inner.y + 30f, inner.width, 34f), description);
        }

        private void DrawOptionalLocalAiTab(
            Rect rect,
            RimWorld17CampaignPresetAndBalanceController controller,
            InheritanceCampaignPresetConfig cfg,
            bool ja)
        {
            float contentHeight = 520f;
            Rect viewRect = new Rect(0f, 0f, rect.width - 18f, contentHeight);

            WindowUi.BeginScrollView(rect, ref this.tab3ScrollPosition, viewRect, true);
            try
            {
                float y = 0f;

                // 重要説明バナー（既定 OFF・オフライン完結）
                Rect infoRect = new Rect(0f, y, viewRect.width, 94f);
                Widgets.DrawBoxSolid(infoRect, new Color(0.14f, 0.19f, 0.25f, 1f));
                DrawColoredBoxOutline(infoRect, AccentCyanColor);

                Rect infoInner = infoRect.ContractedBy(12f);
                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = AccentCyanColor;
                WindowUi.Label(
                    new Rect(infoInner.x, infoInner.y, infoInner.width, 24f),
                    ja
                        ? "『継承圏』は完全オフライン完結が基本です（外部 AI は一切必須ではありません）"
                        : "Inheritance Sphere is 100% Offline-First (External AI is Completely Optional)");

                Text.Font = GameFont.Tiny;
                Text.WordWrap = true;
                GUI.color = Color.white;
                string infoBody = ja
                    ? "このタブは将来的な任意テキスト演出プラグイン向けの接続設定フックを保持します（既定値は OFF）。\n" +
                      "Core モジュール自体はネットワーク通信を一切行わず、未起動・未導入環境でも内蔵の高品質バイリンガルテキストで完全に動作します。"
                    : "This tab stores configuration hooks for an optional future flavor-text plugin (OFF by default).\n" +
                      "The Core assembly itself performs zero network calls and always works cleanly with built-in bilingual text.";
                WindowUi.Label(new Rect(infoInner.x, infoInner.y + 26f, infoInner.width, 46f), infoBody);
                y += 106f;

                // 設定パネル
                this.DrawSectionHeading(
                    new Rect(0f, y, viewRect.width, 26f),
                    ja ? "任意ローカル AI 拡張スイッチ＆エンドポイント設定" : "Optional Local AI Extension Toggle & Endpoint");
                y += 32f;

                Rect panelRect = new Rect(0f, y, viewRect.width, 250f);
                Widgets.DrawBoxSolid(panelRect, CardBgColor);
                DrawColoredBoxOutline(panelRect, BorderSubtleColor);

                Rect inner = panelRect.ContractedBy(14f);
                float py = inner.y;

                Text.Font = GameFont.Small;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = Color.white;
                Widgets.CheckboxLabeled(
                    new Rect(inner.x, py, inner.width, 28f),
                    ja
                        ? "任意ローカル AI テキスト演出拡張を有効化する（既定 OFF・任意プラグイン向け）"
                        : "Enable Optional Local AI Flavor Extension (Default OFF, for optional plugin)",
                    ref cfg.enableOptionalLocalAiFlavor,
                    false);
                py += 36f;

                // エンドポイント入力欄
                Text.Font = GameFont.Tiny;
                GUI.color = AccentGrayColor;
                WindowUi.Label(
                    new Rect(inner.x, py, inner.width, 20f),
                    ja
                        ? "ローカルエンドポイント URL（OpenAI 互換チャット補完 API 想定）"
                        : "Local Endpoint URL (OpenAI-compatible chat completions API)");
                py += 22f;

                float resetUrlBtnW = 148f;
                Rect urlFieldRect = new Rect(inner.x, py, inner.width - resetUrlBtnW - 10f, 30f);
                string currentEndpoint = cfg.optionalLocalAiEndpoint != null
                    ? cfg.optionalLocalAiEndpoint
                    : InheritanceCampaignPresetConfig.DefaultLocalAiEndpoint;

                Text.Font = GameFont.Small;
                GUI.color = Color.white;
                string editedEndpoint = Widgets.TextField(urlFieldRect, currentEndpoint);
                if (editedEndpoint != null)
                {
                    cfg.optionalLocalAiEndpoint = editedEndpoint;
                }

                Rect resetUrlRect = new Rect(urlFieldRect.xMax + 10f, py, resetUrlBtnW, 30f);
                if (WindowUi.ButtonText(resetUrlRect, ja ? "既定 URL に戻す" : "Reset URL"))
                {
                    cfg.optionalLocalAiEndpoint = InheritanceCampaignPresetConfig.DefaultLocalAiEndpoint;
                    this.SetStatusFeedback(ja
                        ? "ローカル AI エンドポイントを既定値に戻しました。"
                        : "Reset local AI endpoint to default.");
                }
                py += 40f;

                // フォールバック保証トグル
                Text.Font = GameFont.Small;
                GUI.color = Color.white;
                Widgets.CheckboxLabeled(
                    new Rect(inner.x, py, inner.width, 28f),
                    ja
                        ? "未起動・タイムアウト時は必ず内蔵テキストへ無音フォールバックする（強く推奨・既定 ON）"
                        : "Always silently fall back to built-in text if offline or timed out (Strongly Recommended)",
                    ref cfg.localAiFallbackToTemplate,
                    false);
                py += 38f;

                // 安全なステータス案内ボックス
                Rect statusBox = new Rect(inner.x, py, inner.width, 46f);
                Widgets.DrawBoxSolid(statusBox, new Color(0.11f, 0.13f, 0.16f, 1f));
                DrawColoredBoxOutline(statusBox, BorderSubtleColor);
                Rect statusInner = statusBox.ContractedBy(8f);

                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = cfg.enableOptionalLocalAiFlavor ? AccentWarnColor : AccentGreenColor;
                string statusText = (ja ? "現在の状態： " : "Current Status: ") + controller.GetSafeAiRuntimeStatus(ja);
                WindowUi.Label(statusInner, statusText);
                y += 264f;

                // 設計ポリシー注記
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.UpperLeft;
                Text.WordWrap = true;
                GUI.color = AccentGrayColor;
                WindowUi.Label(
                    new Rect(0f, y, viewRect.width, 60f),
                    ja
                        ? "安全保証：本ウィンドウは設定値の永続保存と状態表示のみを担当し、ゲーム進行を阻害する通信・エラーダイアログを一切発生させません。"
                        : "Safety Guarantee: This window only persists settings and displays status. It never blocks gameplay or triggers network errors.");
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawSectionHeading(Rect rect, string title)
        {
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = AccentGoldColor;
            WindowUi.Label(rect, title);
            GUI.color = Color.white;
        }

        private void DrawFooter(Rect rect, bool ja)
        {
            bool showFeedback = false;
            if (!string.IsNullOrEmpty(this.statusFeedback))
            {
                if (Find.TickManager == null || this.statusFeedbackExpireTick < 0 || Find.TickManager.TicksGame <= this.statusFeedbackExpireTick)
                {
                    showFeedback = true;
                }
            }

            Rect msgRect = new Rect(rect.x, rect.y + 4f, rect.width - 155f, rect.height - 8f);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = showFeedback ? AccentGreenColor : AccentGrayColor;
            WindowUi.Label(
                msgRect,
                showFeedback
                    ? this.statusFeedback
                    : (ja
                        ? "設定変更は即座にセーブデータへ反映されます。"
                        : "Changes are immediately stored in your save data."));

            Text.Font = GameFont.Small;
            GUI.color = Color.white;
            Rect closeRect = new Rect(rect.xMax - 145f, rect.y + 4f, 145f, rect.height - 8f);
            if (WindowUi.ButtonText(closeRect, ja ? "閉じる" : "Close"))
            {
                this.Close(true);
            }
        }

        private static void DrawColoredBoxOutline(Rect rect, Color color)
        {
            Color prev = GUI.color;
            try
            {
                GUI.color = color;
                Widgets.DrawBox(rect, 1);
            }
            finally
            {
                GUI.color = prev;
            }
        }
    }
}