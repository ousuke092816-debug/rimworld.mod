using System;
using Verse;

namespace Inheritance.Core
{
    public class HediffCompProperties_CulturalAssimilation : HediffCompProperties
    {
        public int contact = 50;
        public int support = 50;

        public HediffCompProperties_CulturalAssimilation()
        {
            compClass = typeof(HediffComp_CulturalAssimilation);
        }
    }

    public class HediffComp_CulturalAssimilation : HediffComp
    {
        private const int TicksPerDay = 60000;
        private string localCulture;
        public string LocalCulture { get { return localCulture; } }
        public void SetLocalCulture(string culture)
        {
            if (culture != null) SpeciesSocialAffinityModel.ValidateSpecies(culture);
            localCulture = culture;
        }
        private int residenceTicks;
        private int days;
        private int assimilation;
        private int homesickness = 100;
        private int loyalty = 50;

        public int Days { get { return days; } }
        public int Assimilation { get { return assimilation; } }
        public int Homesickness { get { return homesickness; } }
        public int Loyalty { get { return loyalty; } }
        public int HomesicknessMood { get { return -(homesickness / 10); } }

        public static void ValidateScore(int value, string parameter)
        {
            if (value < 0 || value > 100) throw new ArgumentOutOfRangeException(parameter);
        }

        public static int ClampScore(int value)
        {
            return Math.Max(0, Math.Min(100, value));
        }

        public static int DailyAssimilation(int current, int contact, int support, bool prisoner)
        {
            ValidateScore(current, "current"); ValidateScore(contact, "contact"); ValidateScore(support, "support");
            int gain = (contact + support) / 40;
            if (prisoner) gain /= 2;
            return ClampScore(current + gain);
        }

        public static int DailyHomesickness(int current, int contact, int support)
        {
            ValidateScore(current, "current"); ValidateScore(contact, "contact"); ValidateScore(support, "support");
            return ClampScore(current - support / 20 + (100 - contact) / 50);
        }

        public static int RitualAssimilation(int current, int quality)
        {
            ValidateScore(current, "current"); ValidateScore(quality, "quality");
            return ClampScore(current + quality / 25);
        }

        public static int RitualHomesickness(int current, int quality)
        {
            ValidateScore(current, "current"); ValidateScore(quality, "quality");
            return ClampScore(current - quality / 20);
        }

        public static int RitualLoyalty(int current, int quality)
        {
            ValidateScore(current, "current"); ValidateScore(quality, "quality");
            return ClampScore(current + (quality - 50) / 10);
        }

        public void Notify_RitualParticipated(int quality)
        {
            assimilation = RitualAssimilation(assimilation, quality);
            homesickness = RitualHomesickness(homesickness, quality);
            loyalty = RitualLoyalty(loyalty, quality);
            SyncSeverity();
        }

        public void Notify_RitualParticipated(IdeologyRitualQualityAndMemeSynergyModel ritual)
        {
            if (ritual == null) throw new ArgumentNullException("ritual");
            Notify_RitualParticipated(ritual.RitualQuality);
        }

        private void SyncSeverity()
        {
            if (parent != null) parent.Severity = Math.Max(0.001f, homesickness / 100f);
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);
            if (Pawn == null || Pawn.Dead || !Pawn.Spawned || Pawn.Map == null || !Pawn.Map.IsPlayerHome) return;
            residenceTicks++;
            if (residenceTicks < TicksPerDay) return;
            residenceTicks = 0;
            if (days < Int32.MaxValue) days++;
            HediffCompProperties_CulturalAssimilation settings = props as HediffCompProperties_CulturalAssimilation;
            int contact = settings == null ? 50 : ClampScore(settings.contact);
            int support = settings == null ? 50 : ClampScore(settings.support);
            assimilation = DailyAssimilation(assimilation, contact, support, Pawn.IsPrisoner);
            homesickness = DailyHomesickness(homesickness, contact, support);
            SyncSeverity();
        }

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look(ref localCulture, "INH_Assimilation_LocalCulture", null);
            Scribe_Values.Look(ref residenceTicks, "inheritance_culturalAssimilation_residenceTicks", 0);
            Scribe_Values.Look(ref days, "inheritance_culturalAssimilation_days", 0);
            Scribe_Values.Look(ref assimilation, "inheritance_culturalAssimilation_assimilation", 0);
            Scribe_Values.Look(ref homesickness, "inheritance_culturalAssimilation_homesickness", 100);
            Scribe_Values.Look(ref loyalty, "inheritance_culturalAssimilation_loyalty", 50);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                residenceTicks = Math.Max(0, Math.Min(TicksPerDay - 1, residenceTicks));
                days = Math.Max(0, days);
                assimilation = ClampScore(assimilation);
                homesickness = ClampScore(homesickness);
                loyalty = ClampScore(loyalty);
                SyncSeverity();
            }
        }
    }
}
