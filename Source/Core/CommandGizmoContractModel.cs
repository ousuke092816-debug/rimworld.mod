using System;

namespace Inheritance.Core
{
    public enum GizmoActionKind
    {
        OpenDelegatedDashboard,
        PreparePersonalResupply,
        InitiateRescueHandover,
        RetireSpentWitnessBatch,
        OpenWorldDiplomacy
    }

    // A snapshot of presentation and availability. The action owner must recheck
    // eligibility when executing, including after a confirmation is accepted.
    public sealed class GizmoActionDescriptor
    {
        public GizmoActionKind Kind { get; private set; }
        public string LabelEn { get; private set; }
        public string LabelJa { get; private set; }
        public string TooltipEn { get; private set; }
        public string TooltipJa { get; private set; }
        public bool Enabled { get; private set; }
        public string DisabledReasonEn { get; private set; }
        public string DisabledReasonJa { get; private set; }
        public bool RequiresConfirmation { get; private set; }
        public string ConfirmationEn { get; private set; }
        public string ConfirmationJa { get; private set; }

        private GizmoActionDescriptor() { }

        public string Label(bool japanese) { return japanese ? LabelJa : LabelEn; }
        public string Tooltip(bool japanese) { return japanese ? TooltipJa : TooltipEn; }
        public string DisabledReason(bool japanese) { return japanese ? DisabledReasonJa : DisabledReasonEn; }
        public string Confirmation(bool japanese) { return japanese ? ConfirmationJa : ConfirmationEn; }

        // Disabled reasons are supplied by the owner because only it knows the
        // current situation. Requiring both languages avoids an unexplained button.
        public static GizmoActionDescriptor Create(GizmoActionKind kind, bool enabled,
            string disabledReasonEn, string disabledReasonJa)
        {
            if (!enabled && (String.IsNullOrWhiteSpace(disabledReasonEn) || String.IsNullOrWhiteSpace(disabledReasonJa)))
                throw new ArgumentException("A disabled action requires an English and Japanese reason.");
            GizmoActionDescriptor result = new GizmoActionDescriptor();
            result.Kind = kind;
            result.Enabled = enabled;
            result.DisabledReasonEn = enabled ? String.Empty : disabledReasonEn.Trim();
            result.DisabledReasonJa = enabled ? String.Empty : disabledReasonJa.Trim();
            result.ConfirmationEn = String.Empty;
            result.ConfirmationJa = String.Empty;
            switch (kind)
            {
                case GizmoActionKind.OpenDelegatedDashboard:
                    result.LabelEn = "Delegated settlements"; result.LabelJa = "委任拠点";
                    result.TooltipEn = "Open the dashboard for your delegated settlements.";
                    result.TooltipJa = "委任拠点の管理画面を開きます。";
                    break;
                case GizmoActionKind.PreparePersonalResupply:
                    result.LabelEn = "Prepare personal resupply"; result.LabelJa = "個人補給を準備";
                    result.TooltipEn = "Prepare supplies for a resident. Preparing does not deliver them.";
                    result.TooltipJa = "住民への補給を準備します。準備だけでは配送されません。";
                    break;
                case GizmoActionKind.InitiateRescueHandover:
                    result.LabelEn = "Start rescue handover"; result.LabelJa = "救援引き渡しを開始";
                    result.TooltipEn = "Hand over the selected people or animals to a rescue caravan.";
                    result.TooltipJa = "選択した人や動物を救援キャラバンへ引き渡します。";
                    result.RequiresConfirmation = true;
                    result.ConfirmationEn = "Start this rescue handover? The transfer cannot be undone automatically. Check the people or animals and the rescue caravan before continuing.";
                    result.ConfirmationJa = "救援の引き渡しを開始しますか？ 引き渡しは自動では取り消せません。続行前に対象の人や動物と救援キャラバンを確認してください。";
                    break;
                case GizmoActionKind.RetireSpentWitnessBatch:
                    result.LabelEn = "Retire spent food witnesses"; result.LabelJa = "消費済み食料の証拠を退役";
                    result.TooltipEn = "Retire the selected batch of spent food witnesses after checking its records.";
                    result.TooltipJa = "記録を確認したうえで、選択した消費済み食料の証拠をまとめて退役します。";
                    result.RequiresConfirmation = true;
                    result.ConfirmationEn = "Retire this batch of spent food witnesses? The selected spent objects will be destroyed and cannot be restored automatically. Check the batch and its records before continuing.";
                    result.ConfirmationJa = "消費済み食料の証拠をこの一括分だけ退役しますか？ 選択された消費済みオブジェクトは破棄され、自動では元に戻せません。続行前に対象と記録を確認してください。";
                    break;
                case GizmoActionKind.OpenWorldDiplomacy:
                    result.LabelEn = "World diplomacy"; result.LabelJa = "世界外交";
                    result.TooltipEn = "Open the world diplomacy screen.";
                    result.TooltipJa = "世界外交の画面を開きます。";
                    break;
                default:
                    throw new ArgumentOutOfRangeException("kind");
            }
            return result;
        }
    }
}
