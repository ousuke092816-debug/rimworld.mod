using System;
using System.Collections.Generic;
using Verse;

namespace Inheritance.World
{
    internal sealed class Preparation11 : IExposable
    {
        internal string Key;
        internal long Due;
        public Preparation11() { }
        public void ExposeData()
        {
            Scribe_Values.Look(ref Key, "key");
            Scribe_Values.Look(ref Due, "due", -1L);
        }
    }

    public sealed partial class RimWorld17ExchangeWorld11
    {
        private List<Preparation11> preparations = new List<Preparation11>();

        // A quote is neither payment nor authority. Re-check and debit in the original controller on confirmation.
        internal static string Prepare(string key, int hours)
        {
            var w = Current;
            if (w == null || Scribe.mode != LoadSaveMode.Inactive || Find.TickManager == null ||
                String.IsNullOrEmpty(key) || hours <= 0) return "準備状況を確認できません。";
            long now = Find.TickManager.TicksGame;
            for (int i = w.preparations.Count - 1; i >= 0; i--)
            {
                var row = w.preparations[i];
                if (row == null || row.Due < 0 || row.Due + 60000L < now) { w.preparations.RemoveAt(i); continue; }
                if (row.Key != key) continue;
                if (now < row.Due) return "準備中です。あと約" + ((row.Due - now + 2499) / 2500) + "時間で手続きできます。";
                w.preparations.RemoveAt(i);
                return null;
            }
            w.preparations.Add(new Preparation11 { Key = key, Due = now + hours * 2500L });
            return "準備を開始しました。" + hours + "時間後から1日以内にもう一度選んで確定してください。";
        }
    }
}
