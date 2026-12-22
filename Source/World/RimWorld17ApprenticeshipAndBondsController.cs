using System;
using System.Collections.Generic;
using Inheritance.Core;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Inheritance.World
{
    public sealed class ApprenticeshipPairRecord : IExposable
    {
        public Pawn master;
        public Pawn apprentice;
        public string masterName = "";
        public string apprenticeName = "";
        public int field;
        public int progress;
        public bool completed;
        public string apprenticeId = "";

        public void ExposeData()
        {
            Scribe_References.Look(ref master, "INH_Apprentice_Master");
            Scribe_References.Look(ref apprentice, "INH_Apprentice_Apprentice");
            Scribe_Values.Look(ref masterName, "INH_Apprentice_MasterName", "");
            Scribe_Values.Look(ref apprenticeName, "INH_Apprentice_ApprenticeName", "");
            Scribe_Values.Look(ref field, "INH_Apprentice_Field", 0);
            Scribe_Values.Look(ref progress, "INH_Apprentice_Progress", 0);
            Scribe_Values.Look(ref completed, "INH_Apprentice_Completed", false);
            if (Scribe.mode == LoadSaveMode.Saving && apprentice != null && String.IsNullOrEmpty(apprenticeId))
                apprenticeId = apprentice.GetUniqueLoadID();
            Scribe_Values.Look(ref apprenticeId, "INH_Apprentice_LoadId", "");
            if (Scribe.mode == LoadSaveMode.LoadingVars && String.IsNullOrEmpty(apprenticeId))
            {
                // Keep the original reference even if the pawn no longer resolves.
                System.Xml.XmlNode node = Scribe.loader.curXmlParent["INH_Apprentice_Apprentice"];
                if (node != null && node.InnerText != "null") apprenticeId = node.InnerText;
            }
            if (Scribe.mode == LoadSaveMode.PostLoadInit && apprentice != null && String.IsNullOrEmpty(apprenticeId))
                apprenticeId = apprentice.GetUniqueLoadID();
        }
    }

    public sealed class RimWorld17ApprenticeshipAndBondsController : WorldComponent
    {
        private List<ApprenticeshipPairRecord> pairs = new List<ApprenticeshipPairRecord>();
        public RimWorld17ApprenticeshipAndBondsController(RimWorld.Planet.World world) : base(world) { }
        public static RimWorld17ApprenticeshipAndBondsController Current
        { get { return Find.World == null ? null : Find.World.GetComponent<RimWorld17ApprenticeshipAndBondsController>(); } }
        public List<ApprenticeshipPairRecord> Pairs
        { get { if (pairs == null) pairs = new List<ApprenticeshipPairRecord>(); return pairs; } }
        public static int AdvanceProgress(int value) { return Math.Min(100, Math.Max  (0, value) + 25); }
        public static bool ValidField(int field) { return field >= 0 && field < 6; }
        public int CompletedCount
        { get { int n = 0; foreach (ApprenticeshipPairRecord p in Pairs) if (p != null && p.completed) n++; return n; } }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref pairs, "INH_Apprentice_Pairs", LookMode.Deep);
            if (pairs == null) pairs = new List<ApprenticeshipPairRecord>();
        }
        private static bool IsHomeColonist(Pawn pawn)
        {
            Map map = Find.AnyPlayerHomeMap;
            return !Expired(pawn) && map != null && map.mapPawns != null && map.mapPawns.FreeColonists != null && map.mapPawns.FreeColonists.Contains(pawn);
        }
        private static bool Expired(Pawn pawn)
        {
            return pawn == null || pawn.Destroyed || pawn.Dead;
        }
        private bool AlreadyCompleted(Pawn apprentice, int field)
        {
            string id = apprentice.GetUniqueLoadID();
            if (String.IsNullOrEmpty(id)) return true;
            foreach (ApprenticeshipPairRecord row in Pairs)
            {
                if (row == null || !row.completed || row.field != field) continue;
                if (row.apprenticeId == id || (row.apprentice != null && row.apprentice.GetUniqueLoadID() == id)) return true;
            }
            return false;
        }
        private bool CanTrain(ApprenticeshipPairRecord p)
        {
            return this == Current && p != null && Pairs.Contains(p) && !p.completed && ValidField(p.field)
                && p.master != p.apprentice && IsHomeColonist(p.master) && IsHomeColonist(p.apprentice)
                && (String.IsNullOrEmpty(p.apprenticeId) || p.apprenticeId == p.apprentice.GetUniqueLoadID())
                && !AlreadyCompleted(p.apprentice, p.field);
        }
        public bool CanRelease(ApprenticeshipPairRecord p)
        {
            if (this != Current || p == null || p.completed || !Pairs.Contains(p)) return false;
            if (Expired(p.master) || Expired(p.apprentice) || p.master == p.apprentice || !ValidField(p.field)) return true;
            if (!String.IsNullOrEmpty(p.apprenticeId) && p.apprenticeId != p.apprentice.GetUniqueLoadID()) return true;
            if (AlreadyCompleted(p.apprentice, p.field)) return true;
            if (p.apprentice.skills == null) return false;
            SkillRecord skill = FieldSkill(p);
            return skill != null && skill.TotallyDisabled;
        }
        public bool ReleaseExpired(ApprenticeshipPairRecord p)
        {
            return CanRelease(p) && Pairs.Remove(p);
        }
        private static SkillRecord FieldSkill(ApprenticeshipPairRecord p)
        {
            SkillDef[] skills = { SkillDefOf.Crafting, SkillDefOf.Medicine, SkillDefOf.Construction, SkillDefOf.Intellectual, SkillDefOf.Plants, SkillDefOf.Social };
            return p.apprentice.skills.GetSkill(skills[p.field]);
        }
        public bool Register(Pawn master, Pawn apprentice, int field)
        {
            if (!ValidField(field) || master == apprentice || !IsHomeColonist(master) || !IsHomeColonist(apprentice)) return false;
            if (this != Current || AlreadyCompleted(apprentice, field)) return false;
            foreach (ApprenticeshipPairRecord p in Pairs)
                if (p != null && !p.completed && (p.master == master || p.apprentice == master || p.master == apprentice || p.apprentice == apprentice)) return false;
            ApprenticeshipPairRecord record = new ApprenticeshipPairRecord();
            record.master = master; record.apprentice = apprentice; record.field = field;
            record.apprenticeId = apprentice.GetUniqueLoadID();
            record.masterName = master.LabelShortCap.ToString(); record.apprenticeName = apprentice.LabelShortCap.ToString();
            Pairs.Add(record); return true;
        }
        public bool Practice(ApprenticeshipPairRecord p)
        {
            if (!CanTrain(p) || p.progress >= 100) return false;
            string status11 = RimWorld17ExchangeWorld11.Prepare("practice/" + p.apprenticeId + "/" + p.field, 12); if (status11 != null) { Messages.Message(status11, MessageTypeDefOf.NeutralEvent, false); return false; }
            p.progress = AdvanceProgress(p.progress); return true;
        }
        public bool Complete(ApprenticeshipPairRecord p, bool ja)
        {
            if (!CanTrain(p) || p.progress < 100 || p.apprentice.skills == null) return false;
            SkillRecord skill = FieldSkill(p);
            if (skill == null || skill.TotallyDisabled) return false;
            p.apprenticeId = p.apprentice.GetUniqueLoadID();
            p.completed = true;
            skill.Learn(4000f);
            if (Find.LetterStack != null)
                Find.LetterStack.ReceiveLetter(ja ? "免許皆伝式典" : "Mastery ceremony", ja ? p.masterName + "から" + p.apprenticeName + "へ技が受け継がれました。" : p.apprenticeName + " completed an apprenticeship under " + p.masterName + ".", LetterDefOf.PositiveEvent);
            return true;
        }
    }

    public sealed class RimWorld17ApprenticeshipAndBondsWindow : Window
    {
        private int tab;
        private int field;
        private Pawn master;
        private Pawn apprentice;
        private Vector2 scroll;
        public override Vector2 InitialSize { get { return WindowUi.Size(1040f, 680f); } }
        public RimWorld17ApprenticeshipAndBondsWindow() { doCloseX = true; }
        private static bool Japanese { get { return RimWorld17WorldLanguageResolver.Resolve() == UiLanguage.Japanese; } }
        private static string T(string en, string ja) { return Japanese ? ja : en; }
        private static string FieldName(int value)
        {
            string[] en = { "Crafting", "Medicine", "Construction", "Research", "Plants", "Social" };
            string[] ja = { "工芸", "医療", "建築", "研究", "農林", "外交" };
            return RimWorld17ApprenticeshipAndBondsController.ValidField(value) ? (Japanese ? ja[value] : en[value]) : "?";
        }
        private void ChoosePawn(bool choosingMaster)
        {
            Map map = Find.AnyPlayerHomeMap;
            if (map == null || map.mapPawns == null || map.mapPawns.FreeColonists == null) return;
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            foreach (Pawn pawn in map.mapPawns.FreeColonists)
            {
                Pawn selected = pawn;
                if (selected != null) options.Add(new FloatMenuOption(selected.LabelShortCap.ToString(), delegate { if (choosingMaster) master = selected; else apprentice = selected; }));
            }
            if (options.Count > 0) Find.WindowStack.Add(new FloatMenu(options));
        }
        private Vector2 viewportScroll;

        public override void DoWindowContents(Rect rect)
        {
            WindowUi.Draw(rect, ref viewportScroll, 755f, 320f, doCloseButton, DrawContents);
        }

        private void DrawContents(Rect rect)
        {
            try
            {
                float w = rect.width;
                if (WindowUi.ButtonText(new Rect(0, 0, w / 2, 32), T("Apprenticeships", "師弟"))) { tab = 0; scroll = Vector2.zero; }
                if (WindowUi.ButtonText(new Rect(w / 2, 0, w / 2, 32), T("Archive", "絆アーカイブ"))) { tab = 1; scroll = Vector2.zero; }
                RimWorld17ApprenticeshipAndBondsController ctrl = RimWorld17ApprenticeshipAndBondsController.Current;
                if (ctrl == null) { WindowUi.Label(new Rect(0, 40, w, 30), T("World unavailable", "世界を利用できません")); return; }
                float top = 40f;
                float slot = (w - 15f) / 4f;
                if (tab == 0)
                {
                    if (WindowUi.ButtonText(new Rect(0f * (slot + 5f), top, slot, 32), T("Master: ", "師匠：") + (master == null ? "--" : master.LabelShortCap.ToString()))) ChoosePawn(true);
                    if (WindowUi.ButtonText(new Rect(1f * (slot + 5f), top, slot, 32), T("Apprentice: ", "弟子：") + (apprentice == null ? "--" : apprentice.LabelShortCap.ToString()))) ChoosePawn(false);
                    if (WindowUi.ButtonText(new Rect(2f * (slot + 5f), top, slot, 32), FieldName(field))) field = (field + 1) % 6;
                    if (WindowUi.ButtonText(new Rect(3f * (slot + 5f), top, slot, 32), T("Register", "ペア登録")))
                        if (!ctrl.Register(master, apprentice, field)) Messages.Message(T("Choose two available colonists and a field the apprentice has not completed.", "登録可能な二人と、弟子が未修了の分野を選んでください。"), MessageTypeDefOf.RejectInput, false);
                    top += 40;
                }
                else { WindowUi.Label(new Rect(0, top, w, 30), T("Total completed: ", "累計免許皆伝数：") + ctrl.CompletedCount); top += 34; }
                float h = Math.Max(1f, rect.height - top);
                Rect area = new Rect(0, top, w, h);
                float viewHeight = Math.Max(h, ctrl.Pairs.Count * (tab == 1 ? 76f : 44f) + 70f);
                WindowUi.BeginScrollView(area, ref scroll, new Rect(0, 0, w - 20, viewHeight));
                try
                {
                    float y = 0;
                    if (tab == 1)
                    {
                        WindowUi.Label(new Rect(0, y, w - 30, 30), T("Completed lineages", "修了系譜"));
                        y += 32;
                    }
                    foreach (ApprenticeshipPairRecord p in ctrl.Pairs)
                    {
                        if (p == null || p.completed != (tab == 1)) continue;
                        WindowUi.Label(new Rect(0, y, w - 430, 34), p.masterName + " → " + p.apprenticeName + "  /  " + FieldName(p.field) + (p.completed ? "" : "  " + p.progress + "%"));
                        if (!p.completed)
                        {
                            if (ctrl.CanRelease(p))
                            {
                                if (WindowUi.ButtonText(new Rect(w - 230, y, 200, 32), T("Release expired pair", "失効した組を解除")))
                                {
                                    ctrl.ReleaseExpired(p);
                                    break;
                                }
                                y += 44;
                                continue;
                            }
                            if (p.progress < 100 && WindowUi.ButtonText(new Rect(w - 420, y, 180, 32), T("Practice (+25%)", "稽古を進める (+25%)"))) ctrl.Practice(p);
                            if (p.progress >= 100 && WindowUi.ButtonText(new Rect(w - 230, y, 200, 32), T("Mastery ceremony", "免許皆伝式典")))
                                if (!ctrl.Complete(p, Japanese)) Messages.Message(T("Both colonists and an enabled skill are required.", "本拠地の二人と使用可能なスキルが必要です。"), MessageTypeDefOf.RejectInput, false);
                        }
                        y += 44;
                    }
                    if (tab == 1)
                    {
                        WindowUi.Label(new Rect(0, y, w - 30, 30), T("Master artisans", "名匠録"));
                        y += 32;
                        Dictionary<string, int> masters = new Dictionary<string, int>();
                        foreach (ApprenticeshipPairRecord p in ctrl.Pairs)
                        {
                            if (p == null || !p.completed) continue;
                            string name = String.IsNullOrEmpty(p.masterName) ? "?" : p.masterName;
                            int count;
                            masters.TryGetValue(name, out count);
                            masters[name] = count + 1;
                        }
                        foreach (KeyValuePair<string, int> entry in masters)
                        {
                            WindowUi.Label(new Rect(0, y, w - 30, 30), entry.Key + " / " + entry.Value);
                            y += 32;
                        }
                    }
                }
                finally { Widgets.EndScrollView(); }
            }
            finally { GUI.color = Color.white; Text.Font = GameFont.Small; }
        }
    }
}
