using RimWorld;
using Verse;

namespace Inheritance.Core
{
    public sealed class CompProperties_CultureMedicineUse : CompProperties_UseEffect
    {
        public string hediffDefName;
        public string messageText;

        public CompProperties_CultureMedicineUse()
        {
            compClass = typeof(CompUseEffect_CultureMedicine);
        }
    }

    public sealed class CompUseEffect_CultureMedicine : CompUseEffect
    {
        public CompProperties_CultureMedicineUse Props
        {
            get { return (CompProperties_CultureMedicineUse)props; }
        }

        public override void DoEffect(Pawn usedBy)
        {
            base.DoEffect(usedBy);
            if (usedBy == null || usedBy.Dead || usedBy.health == null) return;
            if (string.IsNullOrEmpty(Props.hediffDefName)) return;

            HediffDef hd = DefDatabase<HediffDef>.GetNamedSilentFail(Props.hediffDefName);
            if (hd == null) return;

            Hediff existing = usedBy.health.hediffSet.GetFirstHediffOfDef(hd);
            if (existing != null) existing.Severity = 1.0f;
            else usedBy.health.AddHediff(hd);

            if (!string.IsNullOrEmpty(Props.messageText))
            {
                Messages.Message(usedBy.LabelShort + ": " + Props.messageText, usedBy, MessageTypeDefOf.PositiveEvent, false);
            }
        }
    }
}
