using System;
using System.Collections.Generic;
using System.Globalization;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Inheritance.World
{
    // Interactive 3-choice RimWorld 1.7 ChoiceLetter for the 10 Major Six-Nation Diplomacy & World Events
    // (Design Doc Sec. 6 & Sec. 9). Fully Scribe-persistent so unread letters survive save/reload cleanly.
    public sealed class RimWorld17DiplomacyChoiceLetter : ChoiceLetter
    {
        public int eventIndex;
        public string eventId = "D01";
        public string primaryCulture = "starmound";
        public string secondaryCulture = "tidering";
        public bool resolved;

        public override bool CanDismissWithRightClick
        {
            get { return resolved; }
        }

        public override IEnumerable<DiaOption> Choices
        {
            get
            {
                bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
                RimWorld17DiplomacyWorldEventController.DiplomacyEventSpec spec =
                    RimWorld17DiplomacyWorldEventController.GetSpec(eventIndex);

                if (resolved)
                {
                    yield return Option_Close;
                    yield break;
                }

                DiaOption opt1 = new DiaOption(ja ? "開催費 銀450　" + spec.Choice1Ja : "450 silver / " + spec.Choice1En);
                opt1.action = delegate { ApplyChoice(0); };
                opt1.resolveTree = true;
                yield return opt1;

                DiaOption opt2 = new DiaOption(ja ? "開催費 銀450　" + spec.Choice2Ja : "450 silver / " + spec.Choice2En);
                opt2.action = delegate { ApplyChoice(1); };
                opt2.resolveTree = true;
                yield return opt2;

                DiaOption opt3 = new DiaOption(ja ? spec.Choice3Ja : spec.Choice3En);
                opt3.action = delegate { ApplyChoice(2); };
                opt3.resolveTree = true;
                yield return opt3;

                yield return Option_Postpone;
            }
        }

        public string ApplyChoice(int optionIndex)
        {
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            if (resolved) return ja ? "この外交案件はすでに解決済みです。" : "This diplomatic event is already resolved.";
            RimWorld17DiplomacyWorldEventController ctrl = RimWorld17DiplomacyWorldEventController.Current;
            if (ctrl == null || optionIndex < 0 || optionIndex > 2 || Find.LetterStack == null ||
                Find.LetterStack.LettersListForReading == null || !Find.LetterStack.LettersListForReading.Contains(this))
                return ja ? "有効な案件を選んでください。" : "Select a pending event.";
            string resultMsg = ctrl.ResolveDiplomacyEventChoice(this, optionIndex);
            if (!resolved) { Messages.Message(resultMsg, MessageTypeDefOf.RejectInput, false); return resultMsg; }

            try
            {
                Messages.Message(resultMsg, optionIndex == 2 ? MessageTypeDefOf.NeutralEvent : MessageTypeDefOf.PositiveEvent, false);
            }
            catch { }

            try
            {
                if (Find.LetterStack != null) Find.LetterStack.RemoveLetter(this);
            }
            catch { }

            return resultMsg;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref eventIndex, "inhDipEventIndex", 0);
            Scribe_Values.Look(ref eventId, "inhDipEventId", "D01");
            Scribe_Values.Look(ref primaryCulture, "inhDipPrimary", "starmound");
            Scribe_Values.Look(ref secondaryCulture, "inhDipSecondary", "tidering");
            Scribe_Values.Look(ref resolved, "inhDipResolved", false);
        }
    }

    // WorldComponent orchestrating the 10 Major Six-Nation Diplomacy & World Events (D01..D10).
    // Scheduled issuance. The dashboard opens an existing letter.
    public sealed class RimWorld17DiplomacyWorldEventController : WorldComponent
    {
        public sealed class DiplomacyEventSpec
        {
            public readonly string Id;
            public readonly string PrimaryCulture;
            public readonly string SecondaryCulture;
            public readonly bool AllSixNations;
            public readonly string TitleJa;
            public readonly string TitleEn;
            public readonly string BodyJa;
            public readonly string BodyEn;
            public readonly string Choice1Ja;
            public readonly string Choice1En;
            public readonly string Choice2Ja;
            public readonly string Choice2En;
            public readonly string Choice3Ja;
            public readonly string Choice3En;
            public readonly int GainOpt1;
            public readonly int GainOpt2;
            public readonly string RewardDefOpt1;
            public readonly int RewardCountOpt1;
            public readonly string RewardDefOpt2;
            public readonly int RewardCountOpt2;

            public DiplomacyEventSpec(
                string id, string primary, string secondary, bool allSix,
                string titleJa, string titleEn, string bodyJa, string bodyEn,
                string c1Ja, string c1En, string c2Ja, string c2En, string c3Ja, string c3En,
                int gain1, int gain2, string rew1, int cnt1, string rew2, int cnt2)
            {
                Id = id;
                PrimaryCulture = primary;
                SecondaryCulture = secondary;
                AllSixNations = allSix;
                TitleJa = titleJa;
                TitleEn = titleEn;
                BodyJa = bodyJa;
                BodyEn = bodyEn;
                Choice1Ja = c1Ja;
                Choice1En = c1En;
                Choice2Ja = c2Ja;
                Choice2En = c2En;
                Choice3Ja = c3Ja;
                Choice3En = c3En;
                GainOpt1 = gain1;
                GainOpt2 = gain2;
                RewardDefOpt1 = rew1;
                RewardCountOpt1 = cnt1;
                RewardDefOpt2 = rew2;
                RewardCountOpt2 = cnt2;
            }
        }

        private static readonly string[] CultureKeys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] PascalNames = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };

        private static readonly DiplomacyEventSpec[] EventCatalog = new DiplomacyEventSpec[]
        {
            new DiplomacyEventSpec(
                "D01", "starmound", "tidering", false,
                "外交案件 D01：二国間通商協定の仲介（星墓×潮環）",
                "Diplomacy D01: Bilateral Trade Charter (Starmound & Tidering)",
                "碑原評議会（星墓）と潮衡水務連邦（潮環）が石材・浄水資材の定期交易路を巡り、中立拠点であるあなたの仲介を求めています。",
                "Starmound and Tidering requested your neutral settlement to mediate a regular trade corridor between stone archives and coastal waterways.",
                "全面仲介を引き受ける（両国友好+8・謝礼シルバー260）", "Mediate full charter (+8 goodwill both, 260 silver)",
                "記録保証のみ提供する（両国友好+4・保存食40）", "Provide transit registry (+4 goodwill both, 40 pemmican)",
                "今回は静観する（変動なし）", "Decline to intervene (no change)",
                8, 4, "Silver", 260, "Pemmican", 40),
            new DiplomacyEventSpec(
                "D02", "forge", "whitecrown", false,
                "外交案件 D02：国境関税紛争の調停（炉×白冠）",
                "Diplomacy D02: Border Tariff Dispute (Forge & Whitecrown)",
                "炉路氏族連盟（炉）の輸送隊と白冠諸侯盟約（白冠）の街道関所の間で通行税を巡る緊張が高まっています。",
                "Tensions rose between Forge transport convoys and Whitecrown highway checkpoints over winter transit tariffs.",
                "公平な共通税率案を提示する（両国友好+8・スチール100）", "Propose fair tariff accord (+8 both, 100 steel)",
                "白冠の街道整備に協力する（両国友好+5・薬草10）", "Support road upkeep (+5 both, 10 herbal medicine)",
                "内政干渉を避けて辞退する", "Stay neutral and decline",
                8, 5, "Steel", 100, "MedicineHerbal", 10),
            new DiplomacyEventSpec(
                "D03", "irontree", "skymark", false,
                "外交案件 D03：文化技術交換会の招待（鉄樹×空標）",
                "Diplomacy D03: Cultural Tech Exchange Fair (Irontree & Skymark)",
                "根海共同体（鉄樹）と遠標観測同盟（空標）が温室気象観測の共同研究発表会へあなたの拠点代表を招待しました。",
                "Irontree and Skymark invited your settlement to co-sign a joint climate-greenhouse research exchange.",
                "代表を送り共同発表する（両国友好+9・コンポーネント3）", "Send delegates & co-present (+9 both, 3 components)",
                "観測データのみ寄贈する（両国友好+5・医薬品3）", "Donate survey logs (+5 both, 3 medicine)",
                "人手不足のため見送る", "Pass due to workload",
                9, 5, "ComponentIndustrial", 3, "MedicineIndustrial", 3),
            new DiplomacyEventSpec(
                "D04", "starmound", "whitecrown", true,
                "外交案件 D04：六国評議会・還元群共同防衛決議",
                "Diplomacy D04: Six-Nation Joint Swarm Defense Resolution",
                "辺境での還元群の活動増加を受け、六国家の代表が情報共有と緊急救援協定の採択を呼びかけています。",
                "With Reduction Swarm pressure rising along the frontier, all six nations propose a shared warning and defense pact.",
                "共同防衛決議に賛成署名する（全6国家友好+4・プラスチール30）", "Sign joint defense pact (+4 all 6 nations, 30 plasteel)",
                "物資備蓄枠のみ参加する（全6国家友好+2・シルバー150）", "Join reserve stockpile only (+2 all 6, 150 silver)",
                "独自防衛を維持し棄権する", "Abstain and maintain autonomy",
                4, 2, "Plasteel", 30, "Silver", 150),
            new DiplomacyEventSpec(
                "D05", "whitecrown", "irontree", false,
                "外交案件 D05：辺境戦災難民の保護要請（白冠×鉄樹）",
                "Diplomacy D05: Frontier Refugee Relief Request (Whitecrown & Irontree)",
                "境界帯の避難民キャンプで食料と医薬品が不足しており、白冠と鉄樹の救援隊があなたの拠点へ後方支援を要請しました。",
                "Refugee camps in the borderlands face shortages; Whitecrown and Irontree relief convoys seek logistics backing.",
                "救援物資の優先中継を引き受ける（両国友好+10・医薬品5）", "Host priority relief relay (+10 both, 5 medicine)",
                "薬草と非常食の融通を仲介する（両国友好+5・保存食50）", "Coordinate ration aid (+5 both, 50 pemmican)",
                "余裕がないため辞退する", "Decline politely",
                10, 5, "MedicineIndustrial", 5, "Pemmican", 50),
            new DiplomacyEventSpec(
                "D06", "forge", "starmound", false,
                "外交案件 D06：都市包囲・補給線防衛の緊急依頼（炉×星墓）",
                "Diplomacy D06: Besieged Supply Line Relief (Forge & Starmound)",
                "還元群の偵察群が鉱炉街道を脅かしており、炉と星墓が予備物資の転送網確保へ協力を求めています。",
                "Swarm scouts threaten the furnace highway; Forge and Starmound ask for emergency logistics coordination.",
                "防衛補給路を共同確保する（両国友好+10・スチール140）", "Secure joint supply route (+10 both, 140 steel)",
                "偵察情報と連絡網を提供する（両国友好+5・シルバー180）", "Share recon telemetry (+5 both, 180 silver)",
                "拠点防衛を優先して見送る", "Prioritize home defense",
                10, 5, "Steel", 140, "Silver", 180),
            new DiplomacyEventSpec(
                "D07", "tidering", "irontree", false,
                "外交案件 D07：合同継承祭・水と森の祝典（潮環×鉄樹）",
                "Diplomacy D07: Joint Water & Forest Festival (Tidering & Irontree)",
                "潮環と鉄樹が豊穣と治水を祝う合同祭典を開催し、あなたの拠点にも祝賀使節の派遣を打診してきました。",
                "Tidering and Irontree are hosting a joint harvest and waterway festival and invited your envoy.",
                "盛大に協賛し使節を送る（両国友好+9・保存食パック12）", "Co-sponsor festival (+9 both, 12 survival meals)",
                "祝電とささやかな贈り物を送る（両国友好+4・薬草10）", "Send modest greeting (+4 both, 10 herbal medicine)",
                "今回は参加を見送る", "Decline invitation",
                9, 4, "MealSurvivalPack", 12, "MedicineHerbal", 10),
            new DiplomacyEventSpec(
                "D08", "whitecrown", "skymark", false,
                "外交案件 D08：街道密輸団の合同掃討作戦（白冠×空標）",
                "Diplomacy D08: Joint Highway Security Patrol (Whitecrown & Skymark)",
                "空標の観測網が国境街道の違法密輸団を捕捉し、白冠の哨戒隊との合同監視網へ参加要請が届きました。",
                "Skymark beacons tracked smugglers along the border road; Whitecrown patrols request joint coordination.",
                "合同哨戒と通信中継に協力する（両国友好+8・化学燃料80）", "Join patrol & relay (+8 both, 80 chemfuel)",
                "通過記録の共有のみ行う（両国友好+4・シルバー160）", "Share passage logs (+4 both, 160 silver)",
                "関与を控える", "Do not intervene",
                8, 4, "Chemfuel", 80, "Silver", 160),
            new DiplomacyEventSpec(
                "D09", "starmound", "skymark", false,
                "外交案件 D09：旧時代記録遺跡の共同発掘（星墓×空標）",
                "Diplomacy D09: Joint Pre-Collapse Archive Excavation (Starmound & Skymark)",
                "星墓と空標が旧時代の衛星記録庫を発見し、修復技術と安全な保管地としてあなたの拠点に共同調査を提案しました。",
                "Starmound and Skymark discovered a pre-collapse data vault and proposed a joint excavation partnership.",
                "共同調査団へ正式参加する（両国友好+8・ゴールド35）", "Join full excavation (+8 both, 35 gold)",
                "複写記録の分与のみ受ける（両国友好+4・コンポーネント2）", "Request archive copies (+4 both, 2 components)",
                "辞退する", "Decline",
                8, 4, "Gold", 35, "ComponentIndustrial", 2),
            new DiplomacyEventSpec(
                "D10", "starmound", "forge", true,
                "外交案件 D10：六国家大憲章・恒久平和条約",
                "Diplomacy D10: Grand Charter of the Six Nations",
                "六国家すべての首都代表が集い、文明の継承と相互不可侵を誓う『継承圏大憲章』への署名をあなたの拠点にも呼びかけています。",
                "Envoys from all six capitals gathered to invite your settlement to sign the Grand Charter of the Inheritance Sphere.",
                "大憲章へ正式署名する（全6国家友好+6・シルバー400）", "Sign the Grand Charter (+6 all 6 nations, 400 silver)",
                "オブザーバーとして賛同する（全6国家友好+3・コンポーネント3）", "Endorse as observer (+3 all 6, 3 components)",
                "完全独立を維持して辞退する", "Remain independent",
                6, 3, "Silver", 400, "ComponentIndustrial", 3)
        };

        private int eventCursor;
        private int lastAutoEventDay = -1;
        private bool issuingDiplomacy;
        public int EventsIssuedCount { get; private set; }
        public int EventsResolvedCount { get; private set; }
        public string LastEventId { get; private set; }
        public int LastResolvedChoice { get; private set; }

        public RimWorld17DiplomacyWorldEventController(RimWorld.Planet.World world) : base(world)
        {
            LastResolvedChoice = -1;
        }

        public static RimWorld17DiplomacyWorldEventController Current
        {
            get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17DiplomacyWorldEventController>(); }
        }

        public static DiplomacyEventSpec GetSpec(int index)
        {
            int safe = Math.Abs(index) % EventCatalog.Length;
            return EventCatalog[safe];
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref eventCursor, "inhDipEventCursor", 0);
            Scribe_Values.Look(ref lastAutoEventDay, "inhDipLastAutoDay", -1);
            int issued = EventsIssuedCount;
            int resolvedCnt = EventsResolvedCount;
            Scribe_Values.Look(ref issued, "inhDipIssuedCount", 0);
            Scribe_Values.Look(ref resolvedCnt, "inhDipResolvedCount", 0);
            EventsIssuedCount = issued;
            EventsResolvedCount = resolvedCnt;
        }

        public void OnCampaignDayAdvanced(int currentDay)
        {
            if (currentDay == CampaignDay()) IssueNextDiplomacyEvent();
        }

        private static int CampaignDay()
        {
            RimWorld17InheritanceRuntimeHost host = RimWorld17LiveCampaignController.CurrentRuntimeHost;
            return host != null && host.IsEnabled && host.Campaign != null ? host.Campaign.CurrentDay : -1;
        }

        public bool OpenPendingDiplomacy()
        {
            if (Find.WindowStack == null || Find.LetterStack == null ||
                Find.LetterStack.LettersListForReading == null) return false;
            foreach (Letter entry in Find.LetterStack.LettersListForReading)
            {
                RimWorld17DiplomacyChoiceLetter pending = entry as RimWorld17DiplomacyChoiceLetter;
                if (pending == null || pending.resolved) continue;
                pending.OpenLetter();
                return true;
            }
            return false;
        }

        public RimWorld17DiplomacyChoiceLetter IssueNextDiplomacyEvent()
        {
            return IssueDiplomacyEventByIndex(Math.Abs(eventCursor % EventCatalog.Length));
        }

        public RimWorld17DiplomacyChoiceLetter IssueDiplomacyEventByIndex(int index)
        {
            int day = CampaignDay();
            if (issuingDiplomacy || Current != this || Scribe.mode != LoadSaveMode.Inactive ||
                day <= 0 || day % 5 != 0 || day <= lastAutoEventDay ||
                index < 0 || index >= EventCatalog.Length || Find.LetterStack == null ||
                Find.LetterStack.LettersListForReading == null || CountUnreadDiplomacyLetters() >= 2) return null;
            issuingDiplomacy = true;
            try { return DeliverDiplomacy(index, day); }
            finally { issuingDiplomacy = false; }
        }

        private RimWorld17DiplomacyChoiceLetter DeliverDiplomacy(int index, int day)
        {
            if (index < 0 || index >= EventCatalog.Length) return null;
            DiplomacyEventSpec spec = GetSpec(index);
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;

            LetterDef letterDef = DefDatabase<LetterDef>.GetNamedSilentFail("INH_DiplomacyChoiceLetter");
            RimWorld17DiplomacyChoiceLetter letter = null;
            if (letterDef != null)
            {
                letter = LetterMaker.MakeLetter(
                    new TaggedString(ja ? spec.TitleJa : spec.TitleEn),
                    new TaggedString(ja ? spec.BodyJa : spec.BodyEn),
                    letterDef) as RimWorld17DiplomacyChoiceLetter;
            }
            if (letter == null)
            {
                letter = new RimWorld17DiplomacyChoiceLetter();
                letter.def = letterDef ?? LetterDefOf.NeutralEvent;
                letter.Label = new TaggedString(ja ? spec.TitleJa : spec.TitleEn);
                letter.Text = new TaggedString(ja ? spec.BodyJa : spec.BodyEn);
            }

            letter.eventIndex = Math.Abs(index) % EventCatalog.Length;
            letter.eventId = spec.Id;
            letter.primaryCulture = spec.PrimaryCulture;
            letter.secondaryCulture = spec.SecondaryCulture;
            letter.resolved = false;

            var stack = Find.LetterStack;
            try { stack.ReceiveLetter(letter); }
            catch (Exception ex)
            {
                Log.Warning("[Inheritance-World] Diplomacy delivery: " + ex.Message);
            }
            if (stack != Find.LetterStack || stack.LettersListForReading == null ||
                !stack.LettersListForReading.Contains(letter)) return null;
            lastAutoEventDay = day;
            eventCursor = (index + 1) % EventCatalog.Length;
            EventsIssuedCount++;
            LastEventId = spec.Id;
            Log.Message("[Inheritance-World] Issued 3-choice Diplomacy Event: " + spec.Id + " (" + spec.PrimaryCulture + "/" + spec.SecondaryCulture + ")");
            return letter;
        }

        internal string ResolveDiplomacyEventChoice(RimWorld17DiplomacyChoiceLetter letter, int optionIndex)
        {
            if (letter == null || letter.resolved || optionIndex < 0 || optionIndex > 2 ||
                Find.LetterStack == null || Find.LetterStack.LettersListForReading == null ||
                !Find.LetterStack.LettersListForReading.Contains(letter)) return String.Empty;

            int index = letter.eventIndex;
            if (index < 0 || index >= EventCatalog.Length) return String.Empty;
            DiplomacyEventSpec spec = GetSpec(index);
            bool ja = RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese;
            if (index < 0 || index >= EventCatalog.Length || spec.Id != letter.eventId ||
                spec.PrimaryCulture != letter.primaryCulture || spec.SecondaryCulture != letter.secondaryCulture)
                return ja ? "案件を照合できません。" : "Event mismatch.";
            int delivered = 0;
            if (optionIndex != 2)
            {
                string item = optionIndex == 0 ? spec.RewardDefOpt1 : spec.RewardDefOpt2;
                int count = optionIndex == 0 ? spec.RewardCountOpt1 : spec.RewardCountOpt2;
                var plan = new Receipt707("diplomacy/" + letter.GetUniqueLoadID(), spec.Id + "/" + optionIndex, "Silver", 450);
                if (count <= 0 || !PaymentBook707.Dispatch(Inheritance.Core.HomePayment.Current.Home, plan.Add(item, count, false, null)))
                    return ja ? "開催費のシルバー450と発送記録を確認してください。" : "Reward dispatch unconfirmed.";
                delivered = count;
            }
            letter.resolved = true;
            EventsResolvedCount++;
            LastResolvedChoice = optionIndex;

            if (optionIndex == 2)
            {
                return ja
                    ? ("外交案件「" + spec.Id + "」を静観しました（関係値変動なし）。")
                    : ("Declined diplomatic event " + spec.Id + " (no goodwill change).");
            }

            int gain = optionIndex == 0 ? spec.GainOpt1 : spec.GainOpt2;
            RimWorld17LiveCampaignController ctrl = RimWorld17LiveCampaignController.Current;
            if (spec.AllSixNations)
            {
                for (int i = 0; i < CultureKeys.Length; i++)
                {
                    ApplyGoodwillToCulture(ctrl, CultureKeys[i], PascalNames[i], gain);
                }
            }
            else
            {
                ApplyGoodwillToCulture(ctrl, spec.PrimaryCulture, ToPascal(spec.PrimaryCulture), gain);
                if (!String.Equals(spec.SecondaryCulture, spec.PrimaryCulture, StringComparison.Ordinal))
                    ApplyGoodwillToCulture(ctrl, spec.SecondaryCulture, ToPascal(spec.SecondaryCulture), gain);
            }

            // Refresh 3D territory & safety overlay in case stance/safety shifted
            if (ctrl != null)
            {
                try { ctrl.RefreshTerritoryOverlay(); } catch { }
            }

            Log.Message("[Inheritance-World] Resolved Diplomacy Event " + spec.Id + " option=" + optionIndex + " gain=+" + gain + " reward=" + delivered);
            return ja
                ? ("外交案件「" + spec.Id + "」を決議しました（友好度 +" + gain + (delivered > 0 ? ("／謝礼物資 " + delivered + " 個が到着") : "") + "）。")
                : ("Resolved diplomacy event " + spec.Id + " (goodwill +" + gain + (delivered > 0 ? (", delivered " + delivered + " reward item(s)") : "") + ").");
        }

        private static void ApplyGoodwillToCulture(RimWorld17LiveCampaignController ctrl, string cultureKey, string pascal, int gain)
        {
            if (ctrl != null)
            {
                try { ctrl.ApplyPaidRelation11(cultureKey, gain); } catch { }
            }
            if (RimWorld17ExchangeWorld11.Independent) return;
            FactionDef fDef = DefDatabase<FactionDef>.GetNamedSilentFail("INH_Faction_" + pascal);
            if (fDef != null && Find.FactionManager != null && Faction.OfPlayer != null)
            {
                Faction f = Find.FactionManager.FirstFactionOfDef(fDef);
                if (f != null && !f.IsPlayer)
                {
                    try { f.TryAffectGoodwillWith(Faction.OfPlayer, gain, false, false, null, null); } catch { }
                }
            }
        }

        private static int CountUnreadDiplomacyLetters()
        {
            if (Find.LetterStack == null || Find.LetterStack.LettersListForReading == null) return 0;
            int cnt = 0;
            foreach (Letter l in Find.LetterStack.LettersListForReading)
            {
                RimWorld17DiplomacyChoiceLetter pending = l as RimWorld17DiplomacyChoiceLetter;
                if (pending != null && !pending.resolved) cnt++;
            }
            return cnt;
        }

        private static string ToPascal(string cultureKey)
        {
            int idx = Array.IndexOf(CultureKeys, cultureKey);
            return idx >= 0 ? PascalNames[idx] : "Starmound";
        }
    }
}
