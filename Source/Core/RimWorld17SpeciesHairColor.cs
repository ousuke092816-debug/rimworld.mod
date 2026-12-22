using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Inheritance.Core
{
    // Each specialist preset uses the same palette as its parent species.
    public sealed class SpeciesHairPalette : DefModExtension
    {
        public GeneDef pigment;
        public List<Color> tones;
        public GeneDef femalePigment;
        public List<Color> femaleTones;
    }

    public sealed class RimWorld17SpeciesAppearanceGene : Gene
    {
        public override void PostAdd()
        {
            base.PostAdd();
            if (pawn == null || pawn.genes == null || pawn.story == null || !Active ||
                !PawnGenerator.IsBeingGenerated(pawn)) return;

            // Only provide a default for our built-in presets. Leave custom
            // xenotypes, explicit pigment genes and later styling alone.
            var preset = pawn.genes.Xenotype;
            if (preset == null || preset.genes == null || !preset.genes.Contains(def) ||
                !preset.defName.StartsWith("INH_Xeno_", System.StringComparison.Ordinal) ||
                pawn.genes.GetHairColorGene() != null) return;
            foreach (GeneDef gene in preset.genes)
                if (gene.hairColorOverride.HasValue) return;

            var palette = def.GetModExtension<SpeciesHairPalette>();
            if (palette == null) return;
            bool female = pawn.gender == Gender.Female && palette.femalePigment != null;
            var pigment = female ? palette.femalePigment : palette.pigment;
            var tones = female ? palette.femaleTones : palette.tones;
            if (pigment == null || tones == null || tones.Count == 0) return;

            // Supply the same natural hair-color slot PawnGenerator would
            // otherwise fill from the global pool. The shade lives in story,
            // so native forced colors, greying, dye and saves still work.
            var added = pawn.genes.AddGene(pigment, false);
            if (added != null && added.Active && pawn.genes.GetHairColorGene() == pigment)
                pawn.story.HairColor = tones[Rand.Range(0, tones.Count)];
        }
    }
}
