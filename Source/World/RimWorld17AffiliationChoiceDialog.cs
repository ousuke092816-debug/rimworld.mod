using Inheritance.Core;
using UnityEngine;
using Verse;
using Gov = Inheritance.World.RimWorld17TerritoryGovernanceAndIndependenceController;
using Rules = Inheritance.World.TerritoryGovernanceState;

namespace Inheritance.World
{
    public sealed class RimWorld17AffiliationChoiceDialog : Window
    {
        private readonly Gov controller;
        private readonly Rules state;
        private Vector2 scroll;
        private string notice = "";
        private bool confirmWar, confirmDeparture;
        public RimWorld17AffiliationChoiceDialog(Gov source)
        {
            controller = source; state = source.State;
            forcePause = true; absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            closeOnCancel = state.Chosen; closeOnAccept = false;
            doCloseX = state.Chosen; doCloseButton = state.Chosen;
        }
        public override Vector2 InitialSize { get { return WindowUi.Size(710f, 540f); } }
        public override void DoWindowContents(Rect rect)
        {
            WindowUi.Draw(rect, ref scroll, 620, state.Chosen ? 545 : 372, doCloseButton, Draw);
        }
        private void Draw(Rect r)
        {
            Text.Font = GameFont.Small;
            string nation = Gov.Label(state.Offer);
            string site = state.Founded ? "独立領" : state.Owner == "" ? "緩衝帯・辺境　最寄りの国は" + nation : "統治国は" + nation;
            WindowUi.Label(new Rect(0, 0, r.width, 32), "所属と自治　｜　" + site);
            if (!state.Chosen)
            {
                WindowUi.Label(new Rect(0, 38, r.width, 35), "今は無位・無所属の開拓団です。これからの暮らし方を選んでください。");
                if (WindowUi.ButtonText(new Rect(0, 82, r.width, 42), nation + "の庇護下に入る（領内開拓団）"))
                {
                    if (controller.Commit(state.Offer, false)) { Close(); return; }
                    notice = "現在、この国から庇護を受けられません。";
                }
                WindowUi.Label(new Rect(6, 130, r.width - 12, 76),
                    "近くの商隊や防衛援軍の支援を受けられます。15日ごとにシルバー100と鉄鋼60を交互に納めます。後から加盟や自治交渉、独立宣言もできます。");
                if (WindowUi.ButtonText(new Rect(0, 211, r.width, 42), "無所属（独立開拓団）として進む"))
                {
                    if (controller.Commit("", false)) { Close(); return; }
                    notice = "領土情報を確認しています。";
                }
                WindowUi.Label(new Rect(6, 260, r.width - 12, 76),
                    "納税や物資の義務はありません。緩衝帯や辺境では自由に暮らせます。他国の領内では国境摩擦が起こります。後から加盟したり、自治権購入や独立戦争で第7の勢力を築いたりできます。");
                WindowUi.Label(new Rect(0, 338, r.width, 32), notice);
                return;
            }
            int day = Gov.Day;
            string role = state.Founded ? "独立国家" : state.Status == Affiliation.Member ? Gov.Label(state.Patron) + "に加盟" :
                state.Bound ? Gov.Label(state.Patron) + "の庇護下" : "無所属の開拓団";
            string bill = state.Bound ? (state.Supply ? "鉄鋼60" : "シルバー100") + "　期限 " + (state.Due + 1) + "日目" :
                "納税なし　国境摩擦 " + state.Pressure + " / 3";
            WindowUi.Label(new Rect(0, 36, r.width, 36), role + "　｜　" + bill);
            if (state.Phase == Sovereignty.War)
                WindowUi.Label(new Rect(0, 80, r.width, 56), Gov.Label(state.Opponent) + "との独立戦争中です。開拓地を守り、攻め込んできた部隊を退けてください。");
            else if (!state.Founded)
            {
                if (state.Owes(day) && WindowUi.ButtonText(new Rect(0, 78, r.width, 34), "拠点の備蓄から納める"))
                    notice = controller.Pay() ? "納付しました。" : "使用できる備蓄が足りません。";
                if (state.Phase == Sovereignty.Open)
                {
                    for (int i = 0; i < Rules.Nations.Length; i++)
                    {
                        string id = Rules.Nations[i];
                        if (state.Status == Affiliation.Member || (state.Bound && id != state.Patron)) continue;
                        float w = r.width / 3;
                        if (WindowUi.ButtonText(new Rect(i % 3 * w, 120 + 40 * (i / 3), w - 6, 34), Gov.Label(id) + "に加盟"))
                        {
                            notice = controller.Commit(id, true) ? "加盟しました。納付で功績を積み、官位を申請できます。" : "現在、この国には加盟できません。";
                            break;
                        }
                    }
                    if (WindowUi.ButtonText(new Rect(0, 205, r.width, 34), Gov.Label(state.Counterparty) + "と自治権を交渉する")) state.Negotiate();
                    WindowUi.Label(new Rect(0, 248, r.width, 50), "加盟すると庇護と同じ納付義務が生じます。未納の間は支援と昇任が停止します。");
                }
                else
                {
                    if (WindowUi.ButtonText(new Rect(0, 120, r.width, 36), "自治権を購入して独立建国する（シルバー2,000）"))
                        notice = controller.Purchase() ? "独立を承認されました。" : "納付期限やシルバーの備蓄を確認してください。";
                    if (WindowUi.ButtonText(new Rect(0, 164, r.width, 36), confirmWar ? "独立を宣言し、戦争を始める" : "独立宣言を検討する"))
                    {
                        if (confirmWar) notice = controller.Declare() ? "独立を宣言しました。" : "相手国が見つかりません。";
                        else confirmWar = true;
                    }
                    if (WindowUi.ButtonText(new Rect(0, 208, r.width, 34), "交渉を保留する")) { state.Resume(); confirmWar = false; }
                    if (confirmWar) WindowUi.Label(new Rect(0, 248, r.width, 44), "宣言すると庇護を失い、相手国から攻撃を受けます。");
                }
            }
            WindowUi.Label(new Rect(0, 291, r.width, 40), notice);
            WindowUi.Label(new Rect(0, 334, r.width, 42), "主な結末　　《この星の家》" + Mark(SphereEnding.Home) + "　　独立建国" + Mark(SphereEnding.Independence) + "　　6国連合" + (state.Union ? "達成" : "未達成"));
            if (controller.Ready(SphereEnding.Union) && !state.Union)
            {
                if (WindowUi.ButtonText(new Rect(0, 378, r.width, 36), "6国連合を結成する")) controller.Conclude(SphereEnding.Union);
            }
            else WindowUi.Label(new Rect(0, 378, r.width, 36), "連合には6国すべてとの相互防衛条約と評議会の開催が必要です。");
            WindowUi.Label(new Rect(0, 425, r.width, 36), "星を去る別の結末　　宇宙船" + (controller.Ready(SphereEnding.Orbit) ? "　／　軌道脱出" : ""));
            if (controller.Ready(SphereEnding.CouncilDeparture))
            {
                if (WindowUi.ButtonText(new Rect(0, 471, r.width, 40), confirmDeparture ? "旅立ってゲームを終了する（先に保存してください）" : "評議会代表として星を去る"))
                {
                    if (confirmDeparture) { if (controller.Conclude(SphereEnding.CouncilDeparture)) Close(); }
                    else confirmDeparture = true;
                }
            }
            else if (RimWorld17CampaignPresetAndBalanceController.UseRoyalty())
                WindowUi.Label(new Rect(0, 471, r.width, 40), "加盟国の最高位「評議会代表」に就くと、代表として旅立てます。");
        }
        private string Mark(SphereEnding path) { return controller.Ready(path) ? "達成" : "未達成"; }
    }
}
