using System;
using System.Globalization;
using System.Xml;
using Inheritance.Core;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class ModSettingsContractTests
    {
        private static ModSettingsContractModel Make(bool starts, int cooldown, int cap, SettingsLanguage language, EventPacingMode pacing, bool pause)
        { return new ModSettingsContractModel(starts, cooldown, cap, language, pacing, pause); }
        private static string Edit(string xml, string name, string value)
        {
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.LoadXml(xml);
            if (value == null) doc.DocumentElement.RemoveAttribute(name); else doc.DocumentElement.SetAttribute(name, value);
            return doc.OuterXml;
        }
        private static void EqualState(ModSettingsContractModel a, ModSettingsContractModel b)
        {
            PureAssert.AreEqual(a.EnableNewDelegatedLifeStarts, b.EnableNewDelegatedLifeStarts);
            PureAssert.AreEqual(a.AlertAggregationCooldownTicks, b.AlertAggregationCooldownTicks);
            PureAssert.AreEqual(a.SpentWitnessRetirementBatchCap, b.SpentWitnessRetirementBatchCap);
            PureAssert.AreEqual(a.LanguageOverride, b.LanguageOverride);
            PureAssert.AreEqual(a.EventPacing, b.EventPacing);
            PureAssert.AreEqual(a.PauseOnStarvationDanger, b.PauseOnStarvationDanger);
            PureAssert.AreEqual(a.StateDigest, b.StateDigest);
        }
        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("45B defaults", delegate {
                var s = ModSettingsContractModel.Default;
                PureAssert.IsTrue(s.EnableNewDelegatedLifeStarts); PureAssert.IsTrue(s.CanStartNewDelegatedLife);
                PureAssert.AreEqual(2500, s.AlertAggregationCooldownTicks); PureAssert.AreEqual(32, s.SpentWitnessRetirementBatchCap);
                PureAssert.AreEqual(SettingsLanguage.Auto, s.LanguageOverride); PureAssert.AreEqual(EventPacingMode.Normal, s.EventPacing);
                PureAssert.IsFalse(s.PauseOnStarvationDanger);
                PureAssert.IsFalse(Object.ReferenceEquals(s, ModSettingsContractModel.Default));
            });
            int[] cooldowns = { 0, 1, 2499, 2500, 599999, 600000 };
            foreach (int value in cooldowns) { int v = value; runner.Add("45B valid cooldown " + v, delegate { PureAssert.AreEqual(v, Make(true, v, 32, SettingsLanguage.Auto, EventPacingMode.Normal, false).AlertAggregationCooldownTicks); }); }
            int[] caps = { 1, 2, 31, 32, 127, 128 };
            foreach (int value in caps) { int v = value; runner.Add("45B valid cap " + v, delegate { PureAssert.AreEqual(v, Make(true, 0, v, SettingsLanguage.Auto, EventPacingMode.Normal, false).SpentWitnessRetirementBatchCap); }); }
            int[] badCooldowns = { Int32.MinValue, -1, 600001, Int32.MaxValue };
            foreach (int value in badCooldowns) { int v = value; runner.Add("45B reject cooldown " + v, delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Make(true, v, 1, SettingsLanguage.Auto, EventPacingMode.Normal, false); }); }); }
            int[] badCaps = { Int32.MinValue, -1, 0, 129, Int32.MaxValue };
            foreach (int value in badCaps) { int v = value; runner.Add("45B reject cap " + v, delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Make(true, 0, v, SettingsLanguage.Auto, EventPacingMode.Normal, false); }); }); }
            int[] badEnums = { -1, 3, Int32.MinValue, Int32.MaxValue };
            foreach (int value in badEnums) { int v = value; runner.Add("45B reject language " + v, delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Make(true, 0, 1, (SettingsLanguage)v, EventPacingMode.Normal, false); }); }); runner.Add("45B reject pacing " + v, delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Make(true, 0, 1, SettingsLanguage.Auto, (EventPacingMode)v, false); }); }); }
            runner.Add("45B P04 disabled starts preserves existing engine operations", delegate {
                var engine = new DelegatedLifeEngine("scope", "city");
                engine.RegisterResident(new DelegatedResidentSpec("resident", "native", "Resident", "city", "store", 1f, 5f, true, null));
                var reservation = engine.ScheduleLifeStartNextDay("start", "resident", "policy", 0);
                engine.ActivateScheduledLife("resident", reservation.ScheduledStartTick);
                var disabled = Make(false, 2500, 32, SettingsLanguage.Auto, EventPacingMode.Normal, false);
                PureAssert.IsFalse(disabled.CanStartNewDelegatedLife);
                PureAssert.AreEqual(LifeResponsibilityMode.DelegatedLife, engine.GetResponsibilityMode("resident"));
                var interval = engine.EvaluateAndPlanInterval("interval", "resident", reservation.ScheduledStartTick + DelegatedLifeEngine.StandardIntervalTicks, null);
                PureAssert.AreEqual(LifeIntervalPhase.Committed, engine.CommitPlannedInterval(interval.Id).Phase);
                engine.CreditSuppliedNutrition("recovery", "resident", 1f);
                engine.TransferResponsibilityToNative("resident");
                PureAssert.AreEqual(LifeResponsibilityMode.NativeActive, engine.GetResponsibilityMode("resident"));
            });
            runner.Add("45B P04 explanation in both languages", delegate {
                string en = ModSettingsLabels.Tooltip("starts", false); string ja = ModSettingsLabels.Tooltip("starts", true);
                foreach (string word in new string[] { "new starts", "Active lives", "recovery", "rescue", "return" }) PureAssert.IsTrue(en.Contains(word));
                foreach (string word in new string[] { "新規開始", "生活", "復旧", "救助", "帰還" }) PureAssert.IsTrue(ja.Contains(word));
            });
            string[] keys = { "starts", "cooldown", "cap", "language", "pacing", "pause", "Auto", "Japanese", "English", "Slow", "Normal", "Fast" };
            foreach (string key in keys) { string k = key; foreach (bool ja in new bool[] { false, true }) { bool j = ja;
                runner.Add("45B label " + k + " " + j, delegate { PureAssert.IsFalse(String.IsNullOrWhiteSpace(ModSettingsLabels.Label(k, j))); });
                runner.Add("45B tooltip " + k + " " + j, delegate { PureAssert.IsFalse(String.IsNullOrWhiteSpace(ModSettingsLabels.Tooltip(k, j))); });
            } }
            runner.Add("45B unknown label rejected", delegate { PureAssert.Throws<ArgumentException>(delegate { ModSettingsLabels.Label("unknown", false); }); PureAssert.Throws<ArgumentException>(delegate { ModSettingsLabels.Tooltip(null, true); }); });
            for (int language = 0; language < 3; language++) for (int pacing = 0; pacing < 3; pacing++) for (int bits = 0; bits < 4; bits++) for (int boundary = 0; boundary < 2; boundary++)
            {
                int l = language, p = pacing, b = bits, edge = boundary;
                runner.Add("45B XML round trip " + l + "/" + p + "/" + b + "/" + edge, delegate {
                    var s = Make((b & 1) != 0, edge == 0 ? 0 : 600000, edge == 0 ? 1 : 128, (SettingsLanguage)l, (EventPacingMode)p, (b & 2) != 0);
                    string xml = ModSettingsXmlCodec.Encode(s); var copy = ModSettingsXmlCodec.Decode(xml);
                    EqualState(s, copy); PureAssert.AreEqual(xml, ModSettingsXmlCodec.Encode(copy));
                    PureAssert.AreEqual(s.EnableNewDelegatedLifeStarts, copy.CanStartNewDelegatedLife);
                });
            }
            string original = ModSettingsXmlCodec.Encode(ModSettingsContractModel.Default);
            string[,] changes = { {"version", null}, {"version", "2"}, {"starts", null}, {"starts", "false"}, {"starts", "True"}, {"starts", "1"}, {"starts", ""}, {"cooldown", null}, {"cooldown", "2501"}, {"cooldown", "02500"}, {"cooldown", "+2500"}, {"cooldown", " 2500"}, {"cooldown", "-1"}, {"cooldown", "2147483648"}, {"cooldown", "x"}, {"cap", null}, {"cap", "33"}, {"cap", "032"}, {"cap", "+32"}, {"cap", "-1"}, {"cap", "2147483648"}, {"language", null}, {"language", "English"}, {"language", "auto"}, {"language", "1"}, {"language", "unknown"}, {"pacing", null}, {"pacing", "Fast"}, {"pacing", "normal"}, {"pacing", "1"}, {"pacing", "unknown"}, {"pause", null}, {"pause", "true"}, {"pause", "False"}, {"pause", "0"}, {"digest", null}, {"digest", ""}, {"digest", "bad"}, {"extra", "x"} };
            for (int i = 0; i < changes.GetLength(0); i++) { int n = i; runner.Add("45B XML tamper " + changes[n, 0] + " " + n, delegate { PureAssert.Throws<FormatException>(delegate { ModSettingsXmlCodec.Decode(Edit(original, changes[n, 0], changes[n, 1])); }); }); }
            string[,] ranges = { {"cooldown", "600001"}, {"cooldown", "2147483647"}, {"cap", "0"}, {"cap", "129"}, {"language", "3"}, {"pacing", "3"} };
            for (int i = 0; i < ranges.GetLength(0); i++) { int n = i; runner.Add("45B XML range " + n, delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { ModSettingsXmlCodec.Decode(Edit(original, ranges[n, 0], ranges[n, 1])); }); }); }
            runner.Add("45B XML rejects child", delegate { PureAssert.Throws<FormatException>(delegate { ModSettingsXmlCodec.Decode(original.Replace(" />", "><child /></ModSettings>")); }); });
            runner.Add("45B XML rejects text", delegate { PureAssert.Throws<FormatException>(delegate { ModSettingsXmlCodec.Decode(original.Replace(" />", ">text</ModSettings>")); }); });
            runner.Add("45B XML rejects wrong root", delegate { PureAssert.Throws<FormatException>(delegate { ModSettingsXmlCodec.Decode(original.Replace("ModSettings", "Other")); }); });
            runner.Add("45B XML rejects namespace", delegate { PureAssert.Throws<FormatException>(delegate { ModSettingsXmlCodec.Decode(original.Replace("<ModSettings", "<ModSettings xmlns=\"urn:test\"")); }); });
            runner.Add("45B XML rejects DTD", delegate { PureAssert.Throws<XmlException>(delegate { ModSettingsXmlCodec.Decode("<!DOCTYPE ModSettings [<!ENTITY x 'x'>]>" + original); }); });
            runner.Add("45B XML rejects malformed", delegate { PureAssert.Throws<XmlException>(delegate { ModSettingsXmlCodec.Decode("<ModSettings>"); }); });
            runner.Add("45B XML rejects null", delegate { PureAssert.Throws<ArgumentNullException>(delegate { ModSettingsXmlCodec.Decode(null); }); PureAssert.Throws<ArgumentNullException>(delegate { ModSettingsXmlCodec.Encode(null); }); PureAssert.Throws<ArgumentNullException>(delegate { ModSettingsXmlCodec.StateDigest(null); }); });
            runner.Add("45B XML digest culture independent", delegate { var before = System.Threading.Thread.CurrentThread.CurrentCulture; try { System.Threading.Thread.CurrentThread.CurrentCulture = new CultureInfo("ja-JP"); string digest = ModSettingsContractModel.Default.StateDigest; System.Threading.Thread.CurrentThread.CurrentCulture = new CultureInfo("en-US"); PureAssert.AreEqual(digest, ModSettingsContractModel.Default.StateDigest); PureAssert.AreEqual(64, digest.Length); } finally { System.Threading.Thread.CurrentThread.CurrentCulture = before; } });
        }
    }
}
