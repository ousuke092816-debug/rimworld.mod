using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Inheritance.World
{
    public enum Milestone { Promotion, Founding, Festival, Siege, Liberation }

    public static class Milestones
    {
        public static void Play(Milestone moment)
        {
            if (GenCommandLine.CommandLineArgPassed("headless") || Scribe.mode != LoadSaveMode.Inactive) return;
            SoundDef cue = moment == Milestone.Siege || moment == Milestone.Festival
                ? SoundDefOf.LetterArrive : SoundDefOf.Quest_Succeded;
            if (cue != null) cue.PlayOneShotOnCamera();
        }
    }

    public sealed class FirstStepsWindow : Window
    {
        public static string[] Lines(bool ja)
        {
            return ja ? new[] {
                "① 右上で領土色を切り替え、表示中に右クリックでスタイル変更。",
                "② 下部の「継承圏」タブで所属・6国・目標を確認。",
                "③ 隣国の都市へキャラバンを送り、交易・訪問してみよう。"
            } : new[] {
                "1. Toggle territory colors at top right. Right-click when on to change style.",
                "2. Open Inheritance Sphere below for affiliation, six nations and goals.",
                "3. Send a caravan to a neighboring city to trade or visit."
            };
        }
        public FirstStepsWindow()
        {
            forcePause = false;
            doCloseButton = true;
            closeOnClickedOutside = true;
            soundAppear = null;
            soundClose = null;
        }
        public override Vector2 InitialSize { get { return new Vector2(650f, 195f); } }
        public override void DoWindowContents(Rect rect)
        {
            var lines = Lines(LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese"));
            for (int i = 0; i < lines.Length; i++)
                Widgets.Label(new Rect(4f, 4f + 36f*i, rect.width - 8f, 36f), lines[i]);
        }
    }
}
