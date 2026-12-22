using System;
using UnityEngine;
using Verse;

namespace Inheritance.Core
{
    // The host Mod must explicitly acquire these settings and call Draw.
    public sealed class RimWorld17ModSettingsWindow : ModSettings
    {
        private ModSettingsContractModel snapshot = ModSettingsContractModel.Default;
        public ModSettingsContractModel Snapshot { get { return snapshot; } }
        public void SetSnapshot(ModSettingsContractModel value)
        {
            if (value == null) throw new ArgumentNullException("value");
            snapshot = value;
        }
        public override void ExposeData()
        {
            base.ExposeData();
            string xml = ModSettingsXmlCodec.Encode(snapshot);
            Scribe_Values.Look(ref xml, "inheritanceSettingsContract", null);
            if (Scribe.mode == LoadSaveMode.LoadingVars && xml != null)
            {
                try { snapshot = ModSettingsXmlCodec.Decode(xml); }
                catch (Exception ex) { Log.Error("[Inheritance] Invalid settings contract; defaults retained: " + ex.Message); }
            }
        }
        public void Draw(Rect rect)
        {
            bool ja = snapshot.LanguageOverride == SettingsLanguage.Japanese || (snapshot.LanguageOverride == SettingsLanguage.Auto && LanguageDatabase.activeLanguage != null && LanguageDatabase.activeLanguage.folderName != null && LanguageDatabase.activeLanguage.folderName.StartsWith("Japanese", StringComparison.OrdinalIgnoreCase));
            bool starts = snapshot.EnableNewDelegatedLifeStarts, pause = snapshot.PauseOnStarvationDanger;
            int cooldown = snapshot.AlertAggregationCooldownTicks, cap = snapshot.SpentWitnessRetirementBatchCap;
            SettingsLanguage language = snapshot.LanguageOverride; EventPacingMode pacing = snapshot.EventPacing;
            Listing_Standard list = new Listing_Standard(); list.Begin(rect);
            list.CheckboxLabeled(ModSettingsLabels.Label("starts", ja), ref starts, ModSettingsLabels.Tooltip("starts", ja));
            list.Label((TaggedString)(ModSettingsLabels.Label("cooldown", ja) + ": " + cooldown), -1f, ModSettingsLabels.Tooltip("cooldown", ja));
            cooldown = (int)list.Slider(cooldown, 0, ModSettingsContractModel.MaxCooldownTicks);
            list.Label((TaggedString)(ModSettingsLabels.Label("cap", ja) + ": " + cap), -1f, ModSettingsLabels.Tooltip("cap", ja));
            cap = (int)list.Slider(cap, 1, 128);
            list.Label(ModSettingsLabels.Tooltip("language", ja));
            if (list.ButtonText(ModSettingsLabels.Label("language", ja) + ": " + ModSettingsLabels.Label(language.ToString(), ja))) language = (SettingsLanguage)(((int)language + 1) % 3);
            list.Label(ModSettingsLabels.Tooltip("pacing", ja));
            if (list.ButtonText(ModSettingsLabels.Label("pacing", ja) + ": " + ModSettingsLabels.Label(pacing.ToString(), ja))) pacing = (EventPacingMode)(((int)pacing + 1) % 3);
            list.CheckboxLabeled(ModSettingsLabels.Label("pause", ja), ref pause, ModSettingsLabels.Tooltip("pause", ja));
            list.End();
            snapshot = new ModSettingsContractModel(starts, cooldown, cap, language, pacing, pause);
        }
    }
}

