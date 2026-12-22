using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    // Live 4-DLC Gameplay Hub (Royalty / Ideology / Biotech / Odyssey; Anomaly strictly excluded).
    // 100% Base (0-DLC) safe via runtime ModsConfig.* guards and full Scribe persistence.
    public sealed class RimWorld17FourDlcHubController : WorldComponent
    {
        private static readonly string[] CultureKeys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] PascalNames = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };

        private const int PermitCooldownTicks = 300000;   // 5 days
        private const int GenepackCooldownTicks = 180000; // 3 days
        private const int CeremonyCooldownTicks = 240000; // 4 days
        private const int OrbitalCooldownTicks = 240000;  // 4 days

        private int lastPermitTick = -300000;
        private int lastGenepackTick = -180000;
        private int lastCeremonyTick = -240000;
        private int lastOrbitalTick = -240000;
        private int genepackRotation;
        private HomeDeliveryPayment genePayment = new HomeDeliveryPayment();

        public int TitlesGrantedCount { get; private set; }
        public int PermitCallsCount { get; private set; }
        public int GenepacksSynthesizedCount { get; private set; }
        public int CeremoniesHostedCount { get; private set; }
        public int OrbitalScansCount { get; private set; }

        public RimWorld17FourDlcHubController(RimWorld.Planet.World world) : base(world) { }

        public static RimWorld17FourDlcHubController Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17FourDlcHubController>(); }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref lastPermitTick, "inh4DlcLastPermitTick", -300000);
            Scribe_Values.Look(ref lastGenepackTick, "inh4DlcLastGenepackTick", -180000);
            Scribe_Values.Look(ref lastCeremonyTick, "inh4DlcLastCeremonyTick", -240000);
            Scribe_Values.Look(ref lastOrbitalTick, "inh4DlcLastOrbitalTick", -240000);
            Scribe_Values.Look(ref genepackRotation, "inh4DlcGenepackRot", 0);
            Scribe_Deep.Look(ref genePayment, "inh_genePayment");
            if (genePayment == null) genePayment = new HomeDeliveryPayment();
            int t = TitlesGrantedCount, p = PermitCallsCount, g = GenepacksSynthesizedCount, c = CeremoniesHostedCount, o = OrbitalScansCount;
            Scribe_Values.Look(ref t, "inh4DlcTitlesCount", 0);
            Scribe_Values.Look(ref p, "inh4DlcPermitCount", 0);
            Scribe_Values.Look(ref g, "inh4DlcGenepackCount", 0);
            Scribe_Values.Look(ref c, "inh4DlcCeremonyCount", 0);
            Scribe_Values.Look(ref o, "inh4DlcOrbitalCount", 0);
            TitlesGrantedCount = t;
            PermitCallsCount = p;
            GenepacksSynthesizedCount = g;
            CeremoniesHostedCount = c;
            OrbitalScansCount = o;
        }

        // =====================================================================
        // 1. ROYALTY: Grant Cultural Royal Title (1..3) + Call Permit Drop Pod
        // =====================================================================
        public string GrantNextCulturalTitle(string cultureKey)
        {
            if (!Verse.Prefs.DevMode) return "この即時操作は開発者モード専用です。";
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            if (!Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseRoyalty())
                return ja ? "Royalty 連携が有効でないため爵位叙任は利用できません。" : "Royalty integration is off.";

            string ck = NormalizeCulture(cultureKey);
            string pascal = ToPascal(ck);
            Pawn recipient = FindPrimaryColonist();
            if (recipient == null || recipient.royalty == null)
                return ja ? "叙任可能な入植者がホーム拠点に見つかりません。" : "No eligible colonist found on home map.";

            Faction faction = FindCultureFaction(pascal);
            if (faction == null)
                return ja ? "対象国家の勢力が見つかりません。" : "Target nation faction not found.";

            RoyalTitleDef current = recipient.royalty.GetCurrentTitle(faction);
            int nextRank = 1;
            if (current != null && current.defName != null)
            {
                if (current.defName.EndsWith("_1", StringComparison.Ordinal)) nextRank = 2;
                else if (current.defName.EndsWith("_2", StringComparison.Ordinal)) nextRank = 3;
                else if (current.defName.EndsWith("_3", StringComparison.Ordinal))
                    return ja ? (recipient.LabelShort + " はすでに最高位爵位を保有しています。") : (recipient.LabelShort + " already holds the highest title.");
            }

            if (RimWorld17TerritoryGovernanceAndIndependenceController.Active && RimWorld17TerritoryGovernanceAndIndependenceController.Office(recipient, ck) < nextRank) return "加盟国で対応する官位への昇任が必要です。";
            int reqGw = nextRank == 1 ? 15 : (nextRank == 2 ? 45 : 75);
            int curGw = GetCultureGoodwill(ck);
            if (curGw < reqGw)
            {
                string cName = CanonicalCultureNames.Get(ck, ja);
                return ja
                    ? ("叙任条件未達：" + cName + " の友好度 " + reqGw + " 以上が必要です（現在 " + curGw + "）。")
                    : ("Requires " + cName + " goodwill >= " + reqGw + " (current: " + curGw + ").");
            }

            string titleDefName = "INH_Title_" + ck + "_" + nextRank.ToString(CultureInfo.InvariantCulture);
            RoyalTitleDef titleDef = DefDatabase<RoyalTitleDef>.GetNamedSilentFail(titleDefName);
            if (titleDef == null)
                return ja ? ("爵位定義が見つかりません：" + titleDefName) : ("RoyalTitleDef not found: " + titleDefName);

            recipient.royalty.SetTitle(faction, titleDef, false, false, false);
            TitlesGrantedCount++;

            if (Find.LetterStack != null)
            {
                string nationName = CanonicalCultureNames.Get(ck, ja);
                Find.LetterStack.ReceiveLetter(
                    new TaggedString(ja ? ("叙任式完了：" + titleDef.label) : ("Royal Title Bestowed: " + titleDef.label)),
                    new TaggedString(ja
                        ? (recipient.LabelShort + " が " + nationName + " より爵位「" + titleDef.label + "」を授与されました！今後、この国家から勅許支援ポッドを要請できます。")
                        : (recipient.LabelShort + " has been granted the title of " + titleDef.label + " by " + nationName + "! Royal permit supply drops are now unlocked.")),
                    LetterDefOf.PositiveEvent,
                    new LookTargets(recipient));
            }

            Log.Message("[Inheritance-4DLC] Granted Royalty title " + titleDefName + " to " + recipient.LabelShort);
            return ja
                ? (recipient.LabelShort + " に爵位「" + titleDef.label + "」を授与しました！")
                : ("Granted title '" + titleDef.label + "' to " + recipient.LabelShort + "!");
        }

        public string CallRoyalPermitSupply(string cultureKey)
        {
            if (!Verse.Prefs.DevMode) return "この即時操作は開発者モード専用です。";
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            if (!Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseRoyalty())
                return ja ? "Royalty 連携が有効ではありません。" : "Royalty integration is off.";

            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            if (now - lastPermitTick < PermitCooldownTicks)
            {
                float rem = (PermitCooldownTicks - (now - lastPermitTick)) / 60000f;
                return ja ? ("勅許支援は次の要請まであと " + rem.ToString("0.0", CultureInfo.InvariantCulture) + " 日必要です。") : ("Permit supply ready in " + rem.ToString("0.0", CultureInfo.InvariantCulture) + " days.");
            }

            string ck = NormalizeCulture(cultureKey);
            Faction faction = FindCultureFaction(ToPascal(ck));
            if (!RimWorld17TerritoryGovernanceAndIndependenceController.MayServe(ck)) return "加盟国での現役の官位が必要です。";
            if (faction == null || !HasAnyTitleWith(faction))
                return ja ? "この国家の爵位を持つ入植者がいません。先に叙任を行ってください。" : "No colonist holds a title with this nation yet.";

            Map home = Find.AnyPlayerHomeMap;
            if (home == null) return ja ? "ホーム拠点が見つかりません。" : "No home map found.";

            var shipment = new Receipt707("permit/" + lastPermitTick, ck, null, 0).Add("Silver", 250, false, null);
            if (ck == "starmound") shipment.Add("Gold", 20, false, null);
            else if (ck == "irontree") shipment.Add("MedicineIndustrial", 6, false, null);
            else if (ck == "forge") shipment.Add("Steel", 120, false, null);
            else if (ck == "whitecrown") shipment.Add("Pemmican", 60, false, null);
            else if (ck == "tidering") shipment.Add("Chemfuel", 75, false, null);
            else shipment.Add("Plasteel", 30, false, null);
            if (!PaymentBook707.Dispatch(home, shipment)) return ja ? "勅許支援の発送を確認できません。" : "Permit shipment unconfirmed.";
            lastPermitTick = now;
            PermitCallsCount++;
            Log.Message("[Inheritance-4DLC] Royal permit supply drop delivered for " + ck);
            return ja
                ? (CanonicalCultureNames.Get(ck, true) + " の勅許支援ドロップポッドが拠点へ到着しました！")
                : (CanonicalCultureNames.Get(ck, false) + " royal permit supply drop arrived!");
        }

        // =====================================================================
        // 2. BIOTECH: Synthesize Real Cultural Genepack from the 300-Gene Library
        // =====================================================================
        public string SynthesizeCulturalGenepack(string cultureKey)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            if (!Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseBiotech())
                return ja ? "Biotech 連携が有効でないためゼノパック合成は利用できません。" : "Biotech integration is off.";

            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            if (genePayment.Blocked || genepackRotation < 0 || genepackRotation == Int32.MaxValue ||
                GenepacksSynthesizedCount == Int32.MaxValue) return genePayment.Status(ja);
            if ((long)now - lastGenepackTick < GenepackCooldownTicks)
            {
                float rem = (GenepackCooldownTicks - (now - lastGenepackTick)) / 60000f;
                return ja ? ("次のゼノパック合成まであと " + rem.ToString("0.0", CultureInfo.InvariantCulture) + " 日お待ちください。") : ("Next genepack synthesis ready in " + rem.ToString("0.0", CultureInfo.InvariantCulture) + " days.");
            }

            Map home = HomePayment.Current.Home;
            if (home == null) return ja ? "ホーム拠点が見つかりません。" : "No home map found.";

            string ck = NormalizeCulture(cultureKey);
            string pascal = ToPascal(ck);
            int gw;
            if (!RimWorld17TechExchangeController.TryGetCultureGoodwill(ck, out gw))
                return ja ? "友好度を確認できないため決済を中止しました。" : "Goodwill unavailable. No payment made.";
            int price = gw < 15 ? 180 : 0;
            if ((price > 0 && !RimWorld17LiveCampaignController.CanIssue(1)) ||
                !HomeDeliveryPayment.IsHome(home) || HomeDeliveryPayment.Available(home, ThingDefOf.Silver) < price)
                return ja ? "友好度15以上または銀180が必要です。" : "Requires goodwill 15 or 180 silver.";

            string prefix = "INH_Gene_" + pascal + "_";
            List<GeneDef> pool = DefDatabase<GeneDef>.AllDefsListForReading
                .Where(g => g != null && g.defName != null && g.defName.StartsWith(prefix, StringComparison.Ordinal))
                .OrderBy(g => g.defName, StringComparer.Ordinal)
                .ToList();
            if (pool.Count == 0)
                return ja ? ("対象文化の遺伝子定義が見つかりません：" + prefix) : ("No cultural GeneDefs found for " + prefix);

            var picked = new List<GeneDef>();
            int idx1 = (int)(genepackRotation * 2L % pool.Count);
            int idx2 = (idx1 + 1) % pool.Count;
            picked.Add(pool[idx1]);
            if (idx2 != idx1) picked.Add(pool[idx2]);

            ThingDef gpDef = DefDatabase<ThingDef>.GetNamedSilentFail("Genepack");
            if (gpDef == null)
                return ja ? "Genepack 定義が見つかりません。" : "Genepack ThingDef unavailable.";

            try
            {
                Genepack pack = ThingMaker.MakeThing(gpDef) as Genepack;
                if (pack == null) return genePayment.Status(ja);
                pack.Initialize(picked);
                if (!genePayment.Ship(home, price, "gene", ck, pack, delegate
                {
                    lastGenepackTick = now;
                    genepackRotation++;
                    GenepacksSynthesizedCount++;
                })) return genePayment.Status(ja);
            }
            catch (Exception) { return genePayment.Status(ja); }

            string geneNames = String.Join("・", picked.Select(g => g.label).ToArray());
            Log.Message("[Inheritance-4DLC] Synthesized Biotech Genepack (" + ck + "): " + geneNames);
            return (ja ? "ゼノパックの発送を受け付けました " : "Genepack shipment accepted ") + geneNames;
        }

        // =====================================================================
        // 3. IDEOLOGY: Host Intercultural Ceremony -> Real Cultural Thought Boost
        // =====================================================================
        public string HostInterculturalCeremony(string cultureKey)
        {
            if (!Verse.Prefs.DevMode) return "この即時操作は開発者モード専用です。";
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            if (!Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseIdeology())
                return ja ? "Ideology 連携が有効でないため合同儀礼は利用できません。" : "Ideology integration is off.";

            if (Find.TickManager == null) return ja ? "時刻を確認できません。" : "Clock unavailable.";
            int now = Find.TickManager.TicksGame;
            if (now - lastCeremonyTick < CeremonyCooldownTicks)
            {
                float rem = (CeremonyCooldownTicks - (now - lastCeremonyTick)) / 60000f;
                return ja ? ("次の合同儀礼まであと " + rem.ToString("0.0", CultureInfo.InvariantCulture) + " 日必要です。") : ("Next ceremony available in " + rem.ToString("0.0", CultureInfo.InvariantCulture) + " days.");
            }

            Map home = Find.AnyPlayerHomeMap;
            if (home == null) return ja ? "ホーム拠点が見つかりません。" : "No home map found.";

            string ck = NormalizeCulture(cultureKey);
            string pascal = ToPascal(ck);
            ThoughtDef td = DefDatabase<ThoughtDef>.GetNamedSilentFail("INH_Thought_" + pascal + "_FestivalJoy");
            if (td == null || home.mapPawns == null || home.mapPawns.FreeColonistsSpawned == null)
                return ja ? "儀礼の記憶または参加者を確認できません。" : "Ceremony memory or participants unavailable.";

            int inspired = 0;
            foreach (Pawn p in home.mapPawns.FreeColonistsSpawned)
            {
                if (p == null || p.Dead || p.needs == null || p.needs.mood == null || p.needs.mood.thoughts == null || p.needs.mood.thoughts.memories == null)
                    continue;
                try { p.needs.mood.thoughts.memories.TryGainMemory(td); inspired++; }
                catch (Exception ex) { Log.Warning("[Inheritance-World] Ceremony memory: " + ex.Message); }
            }

            if (inspired == 0)
                return ja ? "記憶を付与できる参加者がいません。" : "No participant received a memory request.";

            lastCeremonyTick = now;
            CeremoniesHostedCount++;
            string relation = ja ? "外交結果は未確認です。" : "Diplomatic result unavailable.";
            RimWorld17LiveCampaignController live = RimWorld17LiveCampaignController.Current;
            if (live != null)
            {
                try { relation = live.ImproveNationRelation(ck, 6); }
                catch (Exception ex) { Log.Warning("[Inheritance-World] Ceremony diplomacy: " + ex.Message); }
            }
            return ja
                ? (CanonicalCultureNames.Get(ck, true) + " との合同儀礼を開催しました（入植者 " + inspired + " 名の心情上昇・友好度 +" + RimWorld17CampaignPresetAndBalanceController.GoodwillGain(6) + "）！")
                : ("Hosted intercultural ceremony with " + CanonicalCultureNames.Get(ck, false) + " (" + inspired + " colonists uplifted, +" + RimWorld17CampaignPresetAndBalanceController.GoodwillGain(6) + " goodwill)!");
        }

        // =====================================================================
        // 4. ODYSSEY: Orbital Relay Scan -> High-Altitude Supply Drop + 6-Nation Recon
        // =====================================================================
        public string ExecuteOrbitalRelayScan()
        {
            if (!Verse.Prefs.DevMode) return "この即時操作は開発者モード専用です。";
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            if (!Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseOdyssey())
                return ja ? "Odyssey 連携が有効でないため軌道中継スキャンは利用できません。" : "Odyssey integration is off.";

            int now = Find.TickManager == null ? 0 : Find.TickManager.TicksGame;
            if (now - lastOrbitalTick < OrbitalCooldownTicks)
            {
                float rem = (OrbitalCooldownTicks - (now - lastOrbitalTick)) / 60000f;
                return ja ? ("次の軌道スキャンまであと " + rem.ToString("0.0", CultureInfo.InvariantCulture) + " 日お待ちください。") : ("Next orbital scan ready in " + rem.ToString("0.0", CultureInfo.InvariantCulture) + " days.");
            }

            Map home = Find.AnyPlayerHomeMap;
            if (home == null) return ja ? "ホーム拠点が見つかりません。" : "No home map found.";

            var shipment = new Receipt707("orbital/" + lastOrbitalTick, "relay", null, 0)
                .Add("Plasteel", 30, false, null).Add("ComponentIndustrial", 3, false, null).Add("Gold", 15, false, null);
            if (!PaymentBook707.Dispatch(home, shipment)) return ja ? "軌道支援の発送を確認できません。" : "Orbital shipment unconfirmed.";
            lastOrbitalTick = now;
            RimWorld17LiveCampaignController live = RimWorld17LiveCampaignController.Current;
            if (live != null)
            {
                for (int i = 0; i < CultureKeys.Length; i++)
                {
                    try { live.ImproveNationRelation(CultureKeys[i], 3); } catch { }
                }
                try { live.RefreshTerritoryOverlay(); } catch { }
            }


            OrbitalScansCount++;
            Log.Message("[Inheritance-4DLC] Executed Odyssey orbital relay scan (count=" + OrbitalScansCount + ")");
            return ja
                ? "空標・軌道中継スキャンを完了！軌道資材ポッド（プラスチール/部品/ゴールド）が到着し、全6国家との偵察共有で友好度 +" + RimWorld17CampaignPresetAndBalanceController.GoodwillGain(3) + "！"
                : "Odyssey orbital relay scan complete! Orbital salvage pod arrived and shared recon boosted all 6 nations (+" + RimWorld17CampaignPresetAndBalanceController.GoodwillGain(3) + " goodwill)!";
        }

        // Helpers
        private static Pawn FindPrimaryColonist()
        {
            Map home = Find.AnyPlayerHomeMap;
            if (home == null) return null;
            foreach (Pawn p in home.mapPawns.FreeColonistsSpawned)
            {
                if (p != null && !p.Dead) return p;
            }
            return null;
        }

        private static bool HasAnyTitleWith(Faction faction)
        {
            Map home = Find.AnyPlayerHomeMap;
            if (home == null || faction == null) return false;
            foreach (Pawn p in home.mapPawns.FreeColonistsSpawned)
            {
                if (p != null && !p.Dead && p.royalty != null && p.royalty.GetCurrentTitle(faction) != null)
                    return true;
            }
            return false;
        }

        private static Faction FindCultureFaction(string pascal)
        {
            FactionDef fd = DefDatabase<FactionDef>.GetNamedSilentFail("INH_Faction_" + pascal);
            return fd == null || Find.FactionManager == null ? null : Find.FactionManager.FirstFactionOfDef(fd);
        }

        private static int GetCultureGoodwill(string cultureKey)
        {
            RimWorld17TechExchangeController tc = RimWorld17TechExchangeController.Current;
            return tc == null ? 0 : tc.GetCultureGoodwill(cultureKey);
        }

        private static string NormalizeCulture(string c)
        {
            if (!String.IsNullOrEmpty(c))
            {
                string l = c.Trim().ToLowerInvariant();
                if (Array.IndexOf(CultureKeys, l) >= 0) return l;
            }
            return "starmound";
        }

        private static string ToPascal(string c)
        {
            int i = Array.IndexOf(CultureKeys, c);
            return i >= 0 ? PascalNames[i] : "Starmound";
        }
    }

    // Unified 4-DLC Live Operations Hub UI Window
    public sealed class CulturalHubHint : DefModExtension
    {
        public string key;
    }

    public sealed class RimWorld17FourDlcHubWindow : Window
    {
        private static readonly string[] CultureKeys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private int selectedCultureIdx;
        private string feedback;
        public override Vector2 InitialSize { get { return WindowUi.Size(840f, 560f); } }

        public RimWorld17FourDlcHubWindow()
        {
            doCloseX = true;
            absorbInputAroundWindow = false;
        }

        private static void ShowHint(Def def, float y, float width)
        {
            CulturalHubHint hint = def == null ? null : def.GetModExtension<CulturalHubHint>();
            if (hint != null && !String.IsNullOrEmpty(hint.key))
                TooltipHandler.TipRegion(new Rect(0, y, width, 30f), hint.key.Translate().ToString());
        }

        private Vector2 viewportScroll;

        private HomePayment paymentHome;
        public override void DoWindowContents(Rect inRect)
        {
            if (paymentHome == null) paymentHome = HomePayment.Capture();
            using (paymentHome.Bind())
                WindowUi.Draw(inRect, ref viewportScroll, 746f, 485f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect inRect)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            RimWorld17FourDlcHubController ctrl = RimWorld17FourDlcHubController.Current;

            float y = 0f;
            Text.Font = GameFont.Medium;
            WindowUi.Label(new Rect(0, y, inRect.width, 32f), ja ? "拡張要素" : "Inheritance Sphere — 4-DLC Live Hub");
            Text.Font = GameFont.Small;
            y += 38f;

            if (ctrl == null) return;

            // Culture selector bar
            float cw = (inRect.width - 30f) / 6f;
            for (int i = 0; i < CultureKeys.Length; i++)
            {
                string lbl = CanonicalCultureNames.Get(CultureKeys[i], ja);
                if (WindowUi.ButtonText(new Rect(i * (cw + 5f), y, cw, 28f), selectedCultureIdx == i ? ("[" + lbl + "]") : lbl))
                    selectedCultureIdx = i;
            }
            y += 36f;

            string ck = CultureKeys[selectedCultureIdx];
            string suffix = Char.ToUpperInvariant(ck[0]) + ck.Substring(1);
            string cName = CanonicalCultureNames.Get(ck, ja);

            if (!String.IsNullOrEmpty(feedback))
            {
                WindowUi.Label(new Rect(0, y, inRect.width, 26f), feedback);
                y += 28f;
            }

            // 1. Royalty Section
            WindowUi.Label(new Rect(0, y, inRect.width, 24f),
                "■ Royalty: " + (!ModsConfig.RoyaltyActive ? (ja ? "未導入" : "Not installed") : Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseRoyalty() ? (ja ? "有効（叙任済：" + ctrl.TitlesGrantedCount + "／勅許支援：" + ctrl.PermitCallsCount + "）" : "Active (Titles=" + ctrl.TitlesGrantedCount + ", Permits=" + ctrl.PermitCallsCount + ")") : (ja ? "連携無効" : "Integration off")));
            y += 26f;
            if (Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseRoyalty())
            {
                ShowHint(DefDatabase<RoyalTitleDef>.GetNamedSilentFail("INH_Title_" + ck + "_1"), y, inRect.width);
                if (Verse.Prefs.DevMode && WindowUi.ButtonText(new Rect(0, y, 270f, 30f), ja ? (cName + " の爵位を叙任する") : ("Bestow " + cName + " Royal Title")))
                    feedback = ctrl.GrantNextCulturalTitle(ck);
                if (Verse.Prefs.DevMode && WindowUi.ButtonText(new Rect(280f, y, 270f, 30f), ja ? (cName + " の勅許支援を要請") : ("Call " + cName + " Permit Drop")))
                    feedback = ctrl.CallRoyalPermitSupply(ck);
            }
            y += 42f;

            // 2. Biotech Section
            WindowUi.Label(new Rect(0, y, inRect.width, 24f),
                "■ Biotech: " + (!ModsConfig.BiotechActive ? (ja ? "未導入" : "Not installed") : Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseBiotech() ? (ja ? "有効（合成済ゼノパック：" + ctrl.GenepacksSynthesizedCount + "）" : "Active (Genepacks=" + ctrl.GenepacksSynthesizedCount + ")") : (ja ? "連携無効" : "Integration off")));
            y += 26f;
            if (Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseBiotech())
            {
                ShowHint(DefDatabase<XenotypeDef>.GetNamedSilentFail("INH_Xeno_" + suffix), y, inRect.width);
                if (WindowUi.ButtonText(new Rect(0, y, 360f, 30f), ja ? (cName + " の文化ゼノパックを合成・配送") : ("Synthesize " + cName + " Cultural Genepack")))
                    feedback = ctrl.SynthesizeCulturalGenepack(ck);
            }
            y += 42f;

            // 3. Ideology Section
            WindowUi.Label(new Rect(0, y, inRect.width, 24f),
                "■ Ideology: " + (!ModsConfig.IdeologyActive ? (ja ? "未導入" : "Not installed") : Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseIdeology() ? (ja ? "有効（合同儀礼開催：" + ctrl.CeremoniesHostedCount + "回）" : "Active (Ceremonies=" + ctrl.CeremoniesHostedCount + ")") : (ja ? "連携無効" : "Integration off")));
            y += 26f;
            if (Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseIdeology())
            {
                ShowHint(DefDatabase<MemeDef>.GetNamedSilentFail("INH_Meme_" + suffix), y, inRect.width);
                if (Verse.Prefs.DevMode && WindowUi.ButtonText(new Rect(0, y, 360f, 30f), ja ? (cName + " との合同儀礼を開催") : ("Host " + cName + " Ceremony")))
                    feedback = ctrl.HostInterculturalCeremony(ck);
            }
            y += 42f;

            // 4. Odyssey Section
            WindowUi.Label(new Rect(0, y, inRect.width, 24f),
                "■ Odyssey: " + (!ModsConfig.OdysseyActive ? (ja ? "未導入" : "Not installed") : Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseOdyssey() ? (ja ? "有効（軌道中継スキャン：" + ctrl.OrbitalScansCount + "回）" : "Active (Orbital Scans=" + ctrl.OrbitalScansCount + ")") : (ja ? "連携無効" : "Integration off")));
            y += 26f;
            if (Inheritance.Core.RimWorld17CampaignPresetAndBalanceController.UseOdyssey())
            {
                ShowHint(DefDatabase<WorldObjectDef>.GetNamedSilentFail("INH_OrbitalRelay_" + ck), y, inRect.width);
                if (Verse.Prefs.DevMode && WindowUi.ButtonText(new Rect(0, y, 360f, 30f), ja ? "空標・軌道中継スキャンを実行（資材＋全6国友好+" + RimWorld17CampaignPresetAndBalanceController.GoodwillGain(3) + "）" : "Execute Orbital Relay Scan (Salvage + All 6 Goodwill)"))
                    feedback = ctrl.ExecuteOrbitalRelayScan();
            }
        }
    }
}
