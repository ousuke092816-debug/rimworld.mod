using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class RimWorld17ModSettingsPersistenceTests
    {
        private static readonly string[] Names = { "SchemaVersion", "SwarmIntensityMultiplier", "DelegatedTickStride", "TradeRestockDays", "EnableWorldOverlay", "EnableAlerts", "EnableDiagnosticLogging", "PreferredLanguageMode", "UiCompactMode", "AutoPauseOnCrisisLetter", "MaxActiveConvoyRoutes" };

        private static void EqualState(RimWorld17ModSettingsPersistenceModel a, RimWorld17ModSettingsPersistenceModel b)
        {
            PureAssert.AreEqual(a.SchemaVersion, b.SchemaVersion);
            PureAssert.AreEqual(a.SwarmIntensityMultiplier, b.SwarmIntensityMultiplier);
            PureAssert.AreEqual(a.DelegatedTickStride, b.DelegatedTickStride);
            PureAssert.AreEqual(a.TradeRestockDays, b.TradeRestockDays);
            PureAssert.AreEqual(a.EnableWorldOverlay, b.EnableWorldOverlay);
            PureAssert.AreEqual(a.EnableAlerts, b.EnableAlerts);
            PureAssert.AreEqual(a.EnableDiagnosticLogging, b.EnableDiagnosticLogging);
            PureAssert.AreEqual(a.PreferredLanguageMode, b.PreferredLanguageMode);
            PureAssert.AreEqual(a.UiCompactMode, b.UiCompactMode);
            PureAssert.AreEqual(a.AutoPauseOnCrisisLetter, b.AutoPauseOnCrisisLetter);
            PureAssert.AreEqual(a.MaxActiveConvoyRoutes, b.MaxActiveConvoyRoutes);
        }

        private static string Edit(string xml, string name, string value, bool resign)
        {
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.LoadXml(xml);
            XmlElement root = doc.DocumentElement;
            if (value == null) root.RemoveAttribute(name); else root.SetAttribute(name, value);
            if (resign)
            {
                int count = root.GetAttribute("SchemaVersion") == "1" ? 8 : 11;
                string[] values = new string[count];
                for (int i = 0; i < count; i++) values[i] = root.GetAttribute(Names[i]);
                StringBuilder hex = new StringBuilder();
                using (SHA256 sha = SHA256.Create())
                    foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(String.Join("|", values)))) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                root.SetAttribute("digest", hex.ToString());
            }
            return doc.OuterXml;
        }

        private static void SetField(RimWorld17SettingsInput input, int field)
        {
            switch (field)
            {
                case 0: input.SwarmIntensityMultiplier = 2.0; break;
                case 1: input.DelegatedTickStride = 120; break;
                case 2: input.TradeRestockDays = 10; break;
                case 3: input.EnableWorldOverlay = false; break;
                case 4: input.EnableAlerts = false; break;
                case 5: input.EnableDiagnosticLogging = true; break;
                case 6: input.PreferredLanguageMode = PersistenceLanguageMode.JA; break;
                case 7: input.UiCompactMode = true; break;
                case 8: input.AutoPauseOnCrisisLetter = true; break;
                case 9: input.MaxActiveConvoyRoutes = 4; break;
                default: throw new ArgumentOutOfRangeException("field");
            }
        }

        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("103B explicit defaults and reset", delegate {
                RimWorld17ModSettingsPersistenceModel d = RimWorld17ModSettingsPersistenceModel.Default;
                PureAssert.AreEqual(2, d.SchemaVersion); PureAssert.AreEqual(1.0, d.SwarmIntensityMultiplier);
                PureAssert.AreEqual(250, d.DelegatedTickStride); PureAssert.AreEqual(5, d.TradeRestockDays);
                PureAssert.IsTrue(d.EnableWorldOverlay); PureAssert.IsTrue(d.EnableAlerts); PureAssert.IsFalse(d.EnableDiagnosticLogging);
                PureAssert.AreEqual(PersistenceLanguageMode.Auto, d.PreferredLanguageMode); PureAssert.IsFalse(d.UiCompactMode);
                PureAssert.IsFalse(d.AutoPauseOnCrisisLetter); PureAssert.AreEqual(8, d.MaxActiveConvoyRoutes);
                PureAssert.AreEqual(0, d.DiffFromDefaults().Count);
                RimWorld17ModSettingsPersistenceModel changed = RimWorld17ModSettingsPersistenceModel.FromPreset(PersistenceSettingsPreset.HardcoreSwarm);
                PureAssert.IsTrue(changed.DiffFromDefaults().Count > 0);
                EqualState(d, RimWorld17ModSettingsPersistenceModel.Default);
                PureAssert.IsFalse(Object.ReferenceEquals(d, RimWorld17ModSettingsPersistenceModel.Default));
            });
            PersistenceSettingsPreset[] presets = { PersistenceSettingsPreset.StorytellerCalm, PersistenceSettingsPreset.StandardInheritance, PersistenceSettingsPreset.HardcoreSwarm };
            double[] intensities = { 0.5, 1.0, 2.0 }; int[] strides = { 500, 250, 120 }; int[] days = { 4, 5, 10 }; int[] routes = { 8, 8, 4 };
            for (int p = 0; p < presets.Length; p++)
            {
                int n = p;
                runner.Add("103B preset " + presets[n], delegate {
                    RimWorld17ModSettingsPersistenceModel s = RimWorld17ModSettingsPersistenceModel.FromPreset(presets[n]);
                    PureAssert.AreEqual(intensities[n], s.SwarmIntensityMultiplier); PureAssert.AreEqual(strides[n], s.DelegatedTickStride);
                    PureAssert.AreEqual(days[n], s.TradeRestockDays); PureAssert.AreEqual(routes[n], s.MaxActiveConvoyRoutes);
                    PureAssert.AreEqual(n == 0, s.AutoPauseOnCrisisLetter); PureAssert.IsTrue(s.EnableWorldOverlay); PureAssert.IsTrue(s.EnableAlerts);
                    PureAssert.IsFalse(s.EnableDiagnosticLogging); PureAssert.IsFalse(s.UiCompactMode); PureAssert.AreEqual(PersistenceLanguageMode.Auto, s.PreferredLanguageMode);
                    EqualState(s, RimWorld17SettingsPersistenceXmlCodec.Decode(RimWorld17SettingsPersistenceXmlCodec.Encode(s)));
                });
            }
            foreach (int invalid in new int[] { -1, 3, Int32.MinValue, Int32.MaxValue })
            {
                int n = invalid;
                runner.Add("103B invalid preset " + n, delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { RimWorld17ModSettingsPersistenceModel.FromPreset((PersistenceSettingsPreset)n); }); });
                runner.Add("103B invalid language sanitizes " + n, delegate { RimWorld17SettingsInput i = new RimWorld17SettingsInput(); i.PreferredLanguageMode = (PersistenceLanguageMode)n; PureAssert.AreEqual(PersistenceLanguageMode.Auto, RimWorld17ModSettingsPersistenceModel.Sanitize(i).PreferredLanguageMode); PureAssert.Throws<ArgumentException>(delegate { RimWorld17SettingsPersistenceXmlCodec.EncodeInput(i); }); });
            }
            double[] values = { Double.NaN, Double.NegativeInfinity, -Double.MaxValue, -1.0, 0.0, 0.249, 0.25, 0.5, 1.0, 2.999, 3.0, 3.001, Double.MaxValue, Double.PositiveInfinity };
            double[] expected = { 1.0, 0.25, 0.25, 0.25, 0.25, 0.25, 0.25, 0.5, 1.0, 2.999, 3.0, 3.0, 3.0, 3.0 };
            for (int v = 0; v < values.Length; v++)
            {
                int n = v;
                runner.Add("103B intensity clamp " + n, delegate { RimWorld17SettingsInput i = new RimWorld17SettingsInput(); i.SwarmIntensityMultiplier = values[n]; PureAssert.AreEqual(expected[n], RimWorld17ModSettingsPersistenceModel.Sanitize(i).SwarmIntensityMultiplier); });
            }
            int[] numbers = { Int32.MinValue, -1, 0, 1, 2, 15, 24, 59, 60, 250, 2500, 2501, Int32.MaxValue };
            for (int x = 0; x < numbers.Length; x++) for (int f = 0; f < 3; f++)
            {
                int v = numbers[x], field = f;
                runner.Add("103B integer clamp " + field + " " + v, delegate {
                    RimWorld17SettingsInput i = new RimWorld17SettingsInput(); i.DelegatedTickStride = v; i.TradeRestockDays = v; i.MaxActiveConvoyRoutes = v;
                    RimWorld17ModSettingsPersistenceModel s = RimWorld17ModSettingsPersistenceModel.Sanitize(i);
                    int actual = field == 0 ? s.DelegatedTickStride : field == 1 ? s.TradeRestockDays : s.MaxActiveConvoyRoutes;
                    int min = field == 0 ? 60 : field == 1 ? 2 : 1; int max = field == 0 ? 2500 : field == 1 ? 15 : 24;
                    PureAssert.AreEqual(v < min ? min : v > max ? max : v, actual);
                });
            }
            for (int f = 0; f < 10; f++)
            {
                int field = f;
                runner.Add("103B diff single field " + Names[field + 1], delegate {
                    RimWorld17SettingsInput i = new RimWorld17SettingsInput(); SetField(i, field);
                    RimWorld17ModSettingsPersistenceModel s = RimWorld17ModSettingsPersistenceModel.Sanitize(i);
                    PureAssert.AreEqual(1, s.DiffFromDefaults().Count);
                    PureAssert.IsTrue(s.DiffFromDefaults()[0].StartsWith(Names[field + 1] + ": ", StringComparison.Ordinal));
                    PureAssert.IsTrue(s.DiffFromDefaults()[0].Contains(" -> "));
                    PureAssert.AreEqual(0, RimWorld17ModSettingsPersistenceModel.Default.DiffFromDefaults().Count);
                });
            }
            runner.Add("103B diff order and immutable input copy", delegate {
                RimWorld17SettingsInput i = new RimWorld17SettingsInput(); for (int f = 0; f < 10; f++) SetField(i, f);
                RimWorld17ModSettingsPersistenceModel s = RimWorld17ModSettingsPersistenceModel.Sanitize(i); PureAssert.AreEqual(10, s.DiffFromDefaults().Count);
                for (int f = 0; f < 10; f++) PureAssert.IsTrue(s.DiffFromDefaults()[f].StartsWith(Names[f + 1] + ": ", StringComparison.Ordinal));
                i.SwarmIntensityMultiplier = 0.25; s.ToInput().DelegatedTickStride = 60;
                PureAssert.AreEqual(2.0, s.SwarmIntensityMultiplier); PureAssert.AreEqual(120, s.DelegatedTickStride);
                PureAssert.Throws<NotSupportedException>(delegate { ((System.Collections.Generic.IList<string>)s.DiffFromDefaults()).Add("bad"); });
            });
            runner.Add("103B migration preserves v1 and defaults v2 fields", delegate {
                RimWorld17SettingsInput i = new RimWorld17SettingsInput(); i.SchemaVersion = 1;
                for (int f = 0; f < 10; f++) SetField(i, f);
                RimWorld17ModSettingsPersistenceModel s = RimWorld17ModSettingsPersistenceModel.Sanitize(i);
                PureAssert.AreEqual(2, s.SchemaVersion); PureAssert.AreEqual(2.0, s.SwarmIntensityMultiplier); PureAssert.AreEqual(120, s.DelegatedTickStride); PureAssert.AreEqual(10, s.TradeRestockDays);
                PureAssert.IsFalse(s.EnableWorldOverlay); PureAssert.IsFalse(s.EnableAlerts); PureAssert.IsTrue(s.EnableDiagnosticLogging); PureAssert.AreEqual(PersistenceLanguageMode.JA, s.PreferredLanguageMode);
                PureAssert.IsFalse(s.UiCompactMode); PureAssert.IsFalse(s.AutoPauseOnCrisisLetter); PureAssert.AreEqual(8, s.MaxActiveConvoyRoutes);
                string xml = RimWorld17SettingsPersistenceXmlCodec.EncodeInput(i); PureAssert.IsFalse(xml.Contains("UiCompactMode"));
                EqualState(s, RimWorld17SettingsPersistenceXmlCodec.Decode(xml));
                PureAssert.IsTrue(RimWorld17SettingsPersistenceXmlCodec.Encode(s).Contains("SchemaVersion=\"2\""));
            });
            foreach (int versionValue in new int[] { Int32.MinValue, -1, 0, 3, Int32.MaxValue })
            {
                int version = versionValue;
                runner.Add("103B unsupported schema " + version, delegate { RimWorld17SettingsInput i = new RimWorld17SettingsInput(); i.SchemaVersion = version; PureAssert.Throws<ArgumentOutOfRangeException>(delegate { RimWorld17ModSettingsPersistenceModel.Sanitize(i); }); PureAssert.Throws<ArgumentOutOfRangeException>(delegate { RimWorld17SettingsPersistenceXmlCodec.EncodeInput(i); }); });
            }
            for (int language = 0; language < 3; language++) for (int bits = 0; bits < 16; bits++) for (int edge = 0; edge < 2; edge++)
            {
                int l = language, b = bits, e = edge;
                runner.Add("103B XML round trip " + l + " " + b + " " + e, delegate {
                    RimWorld17SettingsInput i = new RimWorld17SettingsInput(); i.PreferredLanguageMode = (PersistenceLanguageMode)l;
                    i.EnableWorldOverlay = (b & 1) != 0; i.EnableAlerts = (b & 2) != 0; i.EnableDiagnosticLogging = (b & 4) != 0; i.UiCompactMode = (b & 8) != 0; i.AutoPauseOnCrisisLetter = e != 0;
                    i.SwarmIntensityMultiplier = e == 0 ? 0.25 : 3.0; i.DelegatedTickStride = e == 0 ? 60 : 2500; i.TradeRestockDays = e == 0 ? 2 : 15; i.MaxActiveConvoyRoutes = e == 0 ? 1 : 24;
                    RimWorld17ModSettingsPersistenceModel s = RimWorld17ModSettingsPersistenceModel.Sanitize(i); string xml = RimWorld17SettingsPersistenceXmlCodec.Encode(s);
                    RimWorld17ModSettingsPersistenceModel copy = RimWorld17SettingsPersistenceXmlCodec.Decode(xml); EqualState(s, copy);
                    PureAssert.AreEqual(xml, RimWorld17SettingsPersistenceXmlCodec.Encode(copy)); PureAssert.AreEqual(RimWorld17SettingsPersistenceXmlCodec.StateDigest(s), RimWorld17SettingsPersistenceXmlCodec.StateDigest(copy));
                });
            }
            for (int version = 1; version <= 2; version++) for (int boundary = 0; boundary < 2; boundary++)
            {
                int v = version, b = boundary;
                runner.Add("103B signed raw XML clamped v" + v + " edge " + b, delegate {
                    RimWorld17SettingsInput i = new RimWorld17SettingsInput(); i.SchemaVersion = v; i.SwarmIntensityMultiplier = b == 0 ? -100.0 : 100.0;
                    i.DelegatedTickStride = b == 0 ? Int32.MinValue : Int32.MaxValue; i.TradeRestockDays = i.DelegatedTickStride; i.MaxActiveConvoyRoutes = i.DelegatedTickStride;
                    RimWorld17ModSettingsPersistenceModel copy = RimWorld17SettingsPersistenceXmlCodec.Decode(RimWorld17SettingsPersistenceXmlCodec.EncodeInput(i));
                    PureAssert.AreEqual(b == 0 ? 0.25 : 3.0, copy.SwarmIntensityMultiplier); PureAssert.AreEqual(b == 0 ? 60 : 2500, copy.DelegatedTickStride);
                    PureAssert.AreEqual(b == 0 ? 2 : 15, copy.TradeRestockDays); PureAssert.AreEqual(v == 1 ? 8 : b == 0 ? 1 : 24, copy.MaxActiveConvoyRoutes);
                });
            }
            string original = RimWorld17SettingsPersistenceXmlCodec.Encode(RimWorld17ModSettingsPersistenceModel.Default);
            for (int f = 0; f < Names.Length; f++)
            {
                int field = f;
                runner.Add("103B XML missing " + Names[field], delegate { PureAssert.Throws<FormatException>(delegate { RimWorld17SettingsPersistenceXmlCodec.Decode(Edit(original, Names[field], null, false)); }); });
            }
            string[,] invalidFields = {
                {"SchemaVersion", "0"}, {"SchemaVersion", "3"}, {"SchemaVersion", "02"}, {"SchemaVersion", "+2"},
                {"SwarmIntensityMultiplier", "NaN"}, {"SwarmIntensityMultiplier", "Infinity"}, {"SwarmIntensityMultiplier", "1.0"}, {"SwarmIntensityMultiplier", "1e999"}, {"SwarmIntensityMultiplier", "x"},
                {"DelegatedTickStride", "0250"}, {"DelegatedTickStride", "+250"}, {"DelegatedTickStride", " 250"}, {"DelegatedTickStride", "2147483648"}, {"TradeRestockDays", "x"}, {"MaxActiveConvoyRoutes", "-0"},
                {"EnableWorldOverlay", "True"}, {"EnableAlerts", "1"}, {"EnableDiagnosticLogging", "FALSE"}, {"UiCompactMode", "0"}, {"AutoPauseOnCrisisLetter", "yes"},
                {"PreferredLanguageMode", "ja"}, {"PreferredLanguageMode", "1"}, {"PreferredLanguageMode", "Unknown"}
            };
            for (int j = 0; j < invalidFields.GetLength(0); j++)
            {
                int n = j;
                runner.Add("103B XML signed invalid " + invalidFields[n, 0] + " " + n, delegate { PureAssert.Throws<FormatException>(delegate { RimWorld17SettingsPersistenceXmlCodec.Decode(Edit(original, invalidFields[n, 0], invalidFields[n, 1], true)); }); });
            }
            string[,] tamper = { { "SwarmIntensityMultiplier", "2" }, { "DelegatedTickStride", "251" }, { "TradeRestockDays", "6" }, { "EnableWorldOverlay", "false" }, { "EnableAlerts", "false" }, { "EnableDiagnosticLogging", "true" }, { "PreferredLanguageMode", "JA" }, { "UiCompactMode", "true" }, { "AutoPauseOnCrisisLetter", "true" }, { "MaxActiveConvoyRoutes", "9" }, { "digest", "" }, { "digest", "bad" }, { "digest", null }, { "extra", "value" } };
            for (int j = 0; j < tamper.GetLength(0); j++)
            {
                int n = j;
                runner.Add("103B XML tamper " + n, delegate { PureAssert.Throws<FormatException>(delegate { RimWorld17SettingsPersistenceXmlCodec.Decode(Edit(original, tamper[n, 0], tamper[n, 1], false)); }); });
            }
            string[] structural = { original.Replace("InheritanceSettings", "Other"), original.Replace("<InheritanceSettings", "<InheritanceSettings xmlns=\"urn:test\""), original.Replace(" />", ">text</InheritanceSettings>"), original.Replace(" />", "><child /></InheritanceSettings>"), "<!--comment-->" + original, "<?xml version=\"1.0\"?>" + original };
            for (int j = 0; j < structural.Length; j++) { int n = j; runner.Add("103B XML structure " + n, delegate { PureAssert.Throws<FormatException>(delegate { RimWorld17SettingsPersistenceXmlCodec.Decode(structural[n]); }); }); }
            string[] malformed = { "", "<InheritanceSettings>", "<InheritanceSettings /> trailing", "<InheritanceSettings a=\"1\" a=\"2\" />", "<InheritanceSettings><x></InheritanceSettings>" };
            for (int j = 0; j < malformed.Length; j++) { int n = j; runner.Add("103B XML malformed " + n, delegate { PureAssert.Throws<XmlException>(delegate { RimWorld17SettingsPersistenceXmlCodec.Decode(malformed[n]); }); }); }
            string[] dtds = { "<!DOCTYPE InheritanceSettings>" + original, "<!DOCTYPE InheritanceSettings [<!ENTITY x 'hello'>]>" + original, "<!DOCTYPE InheritanceSettings SYSTEM 'file:///missing'>" + original, "<!DOCTYPE InheritanceSettings [<!ENTITY x SYSTEM 'file:///missing'>]><InheritanceSettings>&x;</InheritanceSettings>" };
            for (int j = 0; j < dtds.Length; j++) { int n = j; runner.Add("103B XML DTD prohibited " + n, delegate { PureAssert.Throws<XmlException>(delegate { RimWorld17SettingsPersistenceXmlCodec.Decode(dtds[n]); }); }); }
            runner.Add("103B XML size limit", delegate { PureAssert.Throws<XmlException>(delegate { RimWorld17SettingsPersistenceXmlCodec.Decode("<InheritanceSettings x=\"" + new string('x', 5000) + "\" />"); }); });
            runner.Add("103B null arguments", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { RimWorld17ModSettingsPersistenceModel.Sanitize(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { RimWorld17SettingsPersistenceXmlCodec.EncodeInput(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { RimWorld17SettingsPersistenceXmlCodec.Encode(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { RimWorld17SettingsPersistenceXmlCodec.Decode(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { RimWorld17SettingsPersistenceXmlCodec.StateDigest(null); });
            });
            foreach (double value in new double[] { Double.NaN, Double.NegativeInfinity, Double.PositiveInfinity })
            {
                double v = value; runner.Add("103B XML rejects nonfinite " + v.ToString(CultureInfo.InvariantCulture), delegate { RimWorld17SettingsInput i = new RimWorld17SettingsInput(); i.SwarmIntensityMultiplier = v; PureAssert.Throws<ArgumentException>(delegate { RimWorld17SettingsPersistenceXmlCodec.EncodeInput(i); }); });
            }
            runner.Add("103B XML invariant culture and digest", delegate {
                CultureInfo before = Thread.CurrentThread.CurrentCulture;
                try {
                    RimWorld17SettingsInput i = new RimWorld17SettingsInput(); i.SwarmIntensityMultiplier = 1.25;
                    Thread.CurrentThread.CurrentCulture = new CultureInfo("fr-FR"); string a = RimWorld17SettingsPersistenceXmlCodec.EncodeInput(i);
                    string digest = RimWorld17SettingsPersistenceXmlCodec.StateDigest(RimWorld17ModSettingsPersistenceModel.Sanitize(i));
                    Thread.CurrentThread.CurrentCulture = new CultureInfo("ja-JP"); string b = RimWorld17SettingsPersistenceXmlCodec.EncodeInput(i);
                    PureAssert.AreEqual(a, b); PureAssert.IsTrue(a.Contains("1.25")); PureAssert.AreEqual(64, digest.Length);
                    PureAssert.AreEqual(digest, RimWorld17SettingsPersistenceXmlCodec.StateDigest(RimWorld17SettingsPersistenceXmlCodec.Decode(a)));
                } finally { Thread.CurrentThread.CurrentCulture = before; }
            });
        }
    }
}
