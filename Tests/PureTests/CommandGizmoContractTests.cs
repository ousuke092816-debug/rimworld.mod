using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class CommandGizmoContractTests
    {
        private static readonly GizmoActionKind[] Kinds = {
            GizmoActionKind.OpenDelegatedDashboard, GizmoActionKind.PreparePersonalResupply,
            GizmoActionKind.InitiateRescueHandover, GizmoActionKind.RetireSpentWitnessBatch,
            GizmoActionKind.OpenWorldDiplomacy
        };
        private static readonly string[] LabelsEn = {
            "Delegated settlements", "Prepare personal resupply", "Start rescue handover",
            "Retire spent food witnesses", "World diplomacy"
        };
        private static readonly string[] LabelsJa = {
            "委任拠点", "個人補給を準備", "救援引き渡しを開始", "消費済み食料の証拠を退役", "世界外交"
        };
        private static readonly string[] TipsEn = {
            "Open the dashboard for your delegated settlements.",
            "Prepare supplies for a resident. Preparing does not deliver them.",
            "Hand over the selected people or animals to a rescue caravan.",
            "Retire the selected batch of spent food witnesses after checking its records.",
            "Open the world diplomacy screen."
        };
        private static readonly string[] TipsJa = {
            "委任拠点の管理画面を開きます。", "住民への補給を準備します。準備だけでは配送されません。",
            "選択した人や動物を救援キャラバンへ引き渡します。",
            "記録を確認したうえで、選択した消費済み食料の証拠をまとめて退役します。", "世界外交の画面を開きます。"
        };
        private static readonly string[] DialogsEn = {
            "", "",
            "Start this rescue handover? The transfer cannot be undone automatically. Check the people or animals and the rescue caravan before continuing.",
            "Retire this batch of spent food witnesses? The selected spent objects will be destroyed and cannot be restored automatically. Check the batch and its records before continuing.", ""
        };
        private static readonly string[] DialogsJa = {
            "", "",
            "救援の引き渡しを開始しますか？ 引き渡しは自動では取り消せません。続行前に対象の人や動物と救援キャラバンを確認してください。",
            "消費済み食料の証拠をこの一括分だけ退役しますか？ 選択された消費済みオブジェクトは破棄され、自動では元に戻せません。続行前に対象と記録を確認してください。", ""
        };

        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("command-gizmo/exact-kind-catalog", delegate {
                GizmoActionKind[] actual = (GizmoActionKind[])Enum.GetValues(typeof(GizmoActionKind));
                PureAssert.AreEqual(Kinds.Length, actual.Length);
                for (int i = 0; i < Kinds.Length; i++) PureAssert.AreEqual(Kinds[i], actual[i]);
            });
            for (int i = 0; i < Kinds.Length; i++)
            {
                int index = i;
                string prefix = "command-gizmo/" + Kinds[index] + "/";
                for (int state = 0; state < 2; state++)
                {
                    bool enabled = state == 0;
                    string stateName = enabled ? "enabled/" : "disabled/";
                    for (int field = 0; field < 14; field++)
                    {
                        int fieldIndex = field;
                        runner.Add(prefix + stateName + "field-" + fieldIndex, delegate {
                            GizmoActionDescriptor d = GizmoActionDescriptor.Create(Kinds[index], enabled, "  Not available  ", "  利用できません  ");
                            CheckField(d, index, enabled, fieldIndex);
                        });
                    }
                }
                string[] missing = { null, "", " ", "\t", "\r\n", "\u3000" };
                for (int n = 0; n < missing.Length; n++)
                {
                    string value = missing[n];
                    int caseIndex = n;
                    runner.Add(prefix + "reject-missing-en-" + caseIndex, delegate {
                        PureAssert.Throws<ArgumentException>(delegate { GizmoActionDescriptor.Create(Kinds[index], false, value, "理由"); });
                    });
                    runner.Add(prefix + "reject-missing-ja-" + caseIndex, delegate {
                        PureAssert.Throws<ArgumentException>(delegate { GizmoActionDescriptor.Create(Kinds[index], false, "Reason", value); });
                    });
                    runner.Add(prefix + "enabled-ignores-reason-" + caseIndex, delegate {
                        GizmoActionDescriptor d = GizmoActionDescriptor.Create(Kinds[index], true, value, value);
                        PureAssert.AreEqual("", d.DisabledReason(false));
                        PureAssert.AreEqual("", d.DisabledReason(true));
                    });
                }
                runner.Add(prefix + "independent-snapshots", delegate {
                    GizmoActionDescriptor first = GizmoActionDescriptor.Create(Kinds[index], false, "First", "最初");
                    GizmoActionDescriptor second = GizmoActionDescriptor.Create(Kinds[index], false, "Second", "次");
                    PureAssert.AreEqual("First", first.DisabledReason(false));
                    PureAssert.AreEqual("最初", first.DisabledReason(true));
                    PureAssert.AreEqual("Second", second.DisabledReason(false));
                    PureAssert.AreEqual("次", second.DisabledReason(true));
                });
                runner.Add(prefix + "digest-repeatable", delegate {
                    GizmoActionDescriptor a = GizmoActionDescriptor.Create(Kinds[index], false, "Reason", "理由");
                    GizmoActionDescriptor b = GizmoActionDescriptor.Create(Kinds[index], false, "Reason", "理由");
                    PureAssert.AreEqual(Digest(a), Digest(b));
                    PureAssert.AreEqual(64, Digest(a).Length);
                    PureAssert.AreNotEqual(Digest(a), Digest(GizmoActionDescriptor.Create(Kinds[index], false, "Other", "理由")));
                    PureAssert.AreNotEqual(Digest(a), Digest(GizmoActionDescriptor.Create(Kinds[index], false, "Reason", "別の理由")));
                    PureAssert.AreNotEqual(Digest(a), Digest(GizmoActionDescriptor.Create(Kinds[index], true, null, null)));
                });
            }
            runner.Add("command-gizmo/invalid-kind-negative", delegate {
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { GizmoActionDescriptor.Create((GizmoActionKind)(-1), true, null, null); });
            });
            runner.Add("command-gizmo/invalid-kind-high", delegate {
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { GizmoActionDescriptor.Create((GizmoActionKind)Int32.MaxValue, false, "Reason", "理由"); });
            });
            runner.Add("command-gizmo/digest-culture-independent", delegate {
                CultureInfo original = Thread.CurrentThread.CurrentCulture;
                try {
                    GizmoActionDescriptor d = GizmoActionDescriptor.Create(GizmoActionKind.RetireSpentWitnessBatch, false, "Reason", "理由");
                    Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
                    string en = Digest(d);
                    Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("ja-JP");
                    PureAssert.AreEqual(en, Digest(d));
                    Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
                    PureAssert.AreEqual(en, Digest(d));
                } finally { Thread.CurrentThread.CurrentCulture = original; }
            });
        }

        private static void CheckField(GizmoActionDescriptor d, int i, bool enabled, int field)
        {
            switch (field)
            {
                case 0: PureAssert.AreEqual(Kinds[i], d.Kind); break;
                case 1: PureAssert.AreEqual(enabled, d.Enabled); break;
                case 2: PureAssert.AreEqual(LabelsEn[i], d.Label(false)); PureAssert.AreEqual(d.LabelEn, d.Label(false)); break;
                case 3: PureAssert.AreEqual(LabelsJa[i], d.Label(true)); PureAssert.AreEqual(d.LabelJa, d.Label(true)); break;
                case 4: PureAssert.AreEqual(TipsEn[i], d.Tooltip(false)); PureAssert.AreEqual(d.TooltipEn, d.Tooltip(false)); break;
                case 5: PureAssert.AreEqual(TipsJa[i], d.Tooltip(true)); PureAssert.AreEqual(d.TooltipJa, d.Tooltip(true)); break;
                case 6: PureAssert.AreEqual(enabled ? "" : "Not available", d.DisabledReason(false)); PureAssert.AreEqual(d.DisabledReasonEn, d.DisabledReason(false)); break;
                case 7: PureAssert.AreEqual(enabled ? "" : "利用できません", d.DisabledReason(true)); PureAssert.AreEqual(d.DisabledReasonJa, d.DisabledReason(true)); break;
                case 8: PureAssert.AreEqual(i == 2 || i == 3, d.RequiresConfirmation); break;
                case 9: PureAssert.AreEqual(DialogsEn[i], d.Confirmation(false)); PureAssert.AreEqual(d.ConfirmationEn, d.Confirmation(false)); break;
                case 10: PureAssert.AreEqual(DialogsJa[i], d.Confirmation(true)); PureAssert.AreEqual(d.ConfirmationJa, d.Confirmation(true)); break;
                case 11: PureAssert.IsFalse(String.IsNullOrWhiteSpace(d.Label(false))); PureAssert.IsFalse(String.IsNullOrWhiteSpace(d.Label(true))); break;
                case 12: PureAssert.IsFalse(String.IsNullOrWhiteSpace(d.Tooltip(false))); PureAssert.IsFalse(String.IsNullOrWhiteSpace(d.Tooltip(true))); break;
                case 13:
                    PureAssert.AreEqual(d.RequiresConfirmation, !String.IsNullOrWhiteSpace(d.Confirmation(false)));
                    PureAssert.AreEqual(d.RequiresConfirmation, !String.IsNullOrWhiteSpace(d.Confirmation(true)));
                    break;
                default: throw new ArgumentOutOfRangeException("field");
            }
        }

        // This is a test fingerprint, not a serialization or digest API of the model.
        private static string Digest(GizmoActionDescriptor d)
        {
            string[] fields = { ((int)d.Kind).ToString(CultureInfo.InvariantCulture), d.Enabled ? "1" : "0",
                d.LabelEn, d.LabelJa, d.TooltipEn, d.TooltipJa, d.DisabledReasonEn, d.DisabledReasonJa,
                d.RequiresConfirmation ? "1" : "0", d.ConfirmationEn, d.ConfirmationJa };
            StringBuilder canonical = new StringBuilder();
            foreach (string field in fields)
                canonical.Append(field.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(field);
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(canonical.ToString()));
                StringBuilder hex = new StringBuilder(64);
                foreach (byte b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return hex.ToString();
            }
        }
    }
}
