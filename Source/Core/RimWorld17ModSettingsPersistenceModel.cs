using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public enum PersistenceLanguageMode { Auto, EN, JA }
    public enum PersistenceSettingsPreset { StorytellerCalm, StandardInheritance, HardcoreSwarm }

    // Input is deliberately mutable: callers can load or edit untrusted values before sanitizing.
    public sealed class RimWorld17SettingsInput
    {
        public int SchemaVersion = 2;
        public double SwarmIntensityMultiplier = 1.0;
        public int DelegatedTickStride = 250;
        public int TradeRestockDays = 5;
        public bool EnableWorldOverlay = true;
        public bool EnableAlerts = true;
        public bool EnableDiagnosticLogging = false;
        public PersistenceLanguageMode PreferredLanguageMode = PersistenceLanguageMode.Auto;
        public bool UiCompactMode = false;
        public bool AutoPauseOnCrisisLetter = false;
        public int MaxActiveConvoyRoutes = 8;
    }

    // Standalone policy model; the existing native settings window uses a different contract.
    public sealed class RimWorld17ModSettingsPersistenceModel
    {
        public const int CurrentSchemaVersion = 2;
        public int SchemaVersion { get { return CurrentSchemaVersion; } }
        public double SwarmIntensityMultiplier { get; private set; }
        public int DelegatedTickStride { get; private set; }
        public int TradeRestockDays { get; private set; }
        public bool EnableWorldOverlay { get; private set; }
        public bool EnableAlerts { get; private set; }
        public bool EnableDiagnosticLogging { get; private set; }
        public PersistenceLanguageMode PreferredLanguageMode { get; private set; }
        public bool UiCompactMode { get; private set; }
        public bool AutoPauseOnCrisisLetter { get; private set; }
        public int MaxActiveConvoyRoutes { get; private set; }

        private RimWorld17ModSettingsPersistenceModel() { }
        private static int Clamp(int value, int min, int max) { return Math.Max(min, Math.Min(max, value)); }

        public static RimWorld17ModSettingsPersistenceModel Sanitize(RimWorld17SettingsInput input)
        {
            if (input == null) throw new ArgumentNullException("input");
            if (input.SchemaVersion != 1 && input.SchemaVersion != 2) throw new ArgumentOutOfRangeException("input", "Unsupported schema version.");
            RimWorld17SettingsInput defaults = new RimWorld17SettingsInput();
            RimWorld17ModSettingsPersistenceModel s = new RimWorld17ModSettingsPersistenceModel();
            double intensity = input.SwarmIntensityMultiplier;
            if (Double.IsNaN(intensity)) intensity = defaults.SwarmIntensityMultiplier;
            s.SwarmIntensityMultiplier = Math.Max(0.25, Math.Min(3.0, intensity));
            s.DelegatedTickStride = Clamp(input.DelegatedTickStride, 60, 2500);
            s.TradeRestockDays = Clamp(input.TradeRestockDays, 2, 15);
            s.EnableWorldOverlay = input.EnableWorldOverlay;
            s.EnableAlerts = input.EnableAlerts;
            s.EnableDiagnosticLogging = input.EnableDiagnosticLogging;
            s.PreferredLanguageMode = Enum.IsDefined(typeof(PersistenceLanguageMode), input.PreferredLanguageMode) ? input.PreferredLanguageMode : defaults.PreferredLanguageMode;
            s.UiCompactMode = input.SchemaVersion == 1 ? defaults.UiCompactMode : input.UiCompactMode;
            s.AutoPauseOnCrisisLetter = input.SchemaVersion == 1 ? defaults.AutoPauseOnCrisisLetter : input.AutoPauseOnCrisisLetter;
            s.MaxActiveConvoyRoutes = input.SchemaVersion == 1 ? defaults.MaxActiveConvoyRoutes : Clamp(input.MaxActiveConvoyRoutes, 1, 24);
            return s;
        }

        public static RimWorld17ModSettingsPersistenceModel Default { get { return Sanitize(new RimWorld17SettingsInput()); } }
        public static RimWorld17ModSettingsPersistenceModel FromPreset(PersistenceSettingsPreset preset)
        {
            RimWorld17SettingsInput i = new RimWorld17SettingsInput();
            switch (preset)
            {
                case PersistenceSettingsPreset.StorytellerCalm: i.SwarmIntensityMultiplier = 0.5; i.DelegatedTickStride = 500; i.TradeRestockDays = 4; i.AutoPauseOnCrisisLetter = true; break;
                case PersistenceSettingsPreset.StandardInheritance: break;
                case PersistenceSettingsPreset.HardcoreSwarm: i.SwarmIntensityMultiplier = 2.0; i.DelegatedTickStride = 120; i.TradeRestockDays = 10; i.MaxActiveConvoyRoutes = 4; break;
                default: throw new ArgumentOutOfRangeException("preset");
            }
            return Sanitize(i);
        }

        public RimWorld17SettingsInput ToInput()
        {
            return new RimWorld17SettingsInput { SchemaVersion = 2, SwarmIntensityMultiplier = SwarmIntensityMultiplier, DelegatedTickStride = DelegatedTickStride, TradeRestockDays = TradeRestockDays, EnableWorldOverlay = EnableWorldOverlay, EnableAlerts = EnableAlerts, EnableDiagnosticLogging = EnableDiagnosticLogging, PreferredLanguageMode = PreferredLanguageMode, UiCompactMode = UiCompactMode, AutoPauseOnCrisisLetter = AutoPauseOnCrisisLetter, MaxActiveConvoyRoutes = MaxActiveConvoyRoutes };
        }

        // Stable field names, in schema order. Each entry records default -> current.
        public ReadOnlyCollection<string> DiffFromDefaults()
        {
            string[] current = RimWorld17SettingsPersistenceXmlCodec.Values(ToInput());
            string[] standard = RimWorld17SettingsPersistenceXmlCodec.Values(Default.ToInput());
            List<string> result = new List<string>();
            for (int n = 1; n < current.Length; n++)
                if (!String.Equals(current[n], standard[n], StringComparison.Ordinal))
                    result.Add(RimWorld17SettingsPersistenceXmlCodec.FieldName(n) + ": " + standard[n] + " -> " + current[n]);
            return result.AsReadOnly();
        }
    }

    // The digest covers the version and all raw fields, before migration or clamping.
    // It detects accidental changes; it is not an authentication signature.
    public static class RimWorld17SettingsPersistenceXmlCodec
    {
        private static readonly string[] Names = { "SchemaVersion", "SwarmIntensityMultiplier", "DelegatedTickStride", "TradeRestockDays", "EnableWorldOverlay", "EnableAlerts", "EnableDiagnosticLogging", "PreferredLanguageMode", "UiCompactMode", "AutoPauseOnCrisisLetter", "MaxActiveConvoyRoutes" };
        internal static string FieldName(int index) { return Names[index]; }
        private static string Bool(bool value) { return value ? "true" : "false"; }
        internal static string[] Values(RimWorld17SettingsInput i)
        {
            if (i == null) throw new ArgumentNullException("i");
            if (i.SchemaVersion != 1 && i.SchemaVersion != 2) throw new ArgumentOutOfRangeException("i", "Unsupported schema version.");
            if (Double.IsNaN(i.SwarmIntensityMultiplier) || Double.IsInfinity(i.SwarmIntensityMultiplier)) throw new ArgumentException("XML numbers must be finite.", "i");
            if (!Enum.IsDefined(typeof(PersistenceLanguageMode), i.PreferredLanguageMode)) throw new ArgumentException("Invalid language.", "i");
            string[] all = { i.SchemaVersion.ToString(CultureInfo.InvariantCulture), i.SwarmIntensityMultiplier.ToString("R", CultureInfo.InvariantCulture), i.DelegatedTickStride.ToString(CultureInfo.InvariantCulture), i.TradeRestockDays.ToString(CultureInfo.InvariantCulture), Bool(i.EnableWorldOverlay), Bool(i.EnableAlerts), Bool(i.EnableDiagnosticLogging), i.PreferredLanguageMode.ToString(), Bool(i.UiCompactMode), Bool(i.AutoPauseOnCrisisLetter), i.MaxActiveConvoyRoutes.ToString(CultureInfo.InvariantCulture) };
            if (i.SchemaVersion == 2) return all;
            string[] v1 = new string[8]; Array.Copy(all, v1, 8); return v1;
        }
        private static string Digest(string[] values)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(String.Join("|", values)));
                StringBuilder b = new StringBuilder(64);
                foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public static string StateDigest(RimWorld17ModSettingsPersistenceModel settings)
        {
            if (settings == null) throw new ArgumentNullException("settings");
            return Digest(Values(settings.ToInput()));
        }
        public static string Encode(RimWorld17ModSettingsPersistenceModel settings)
        {
            if (settings == null) throw new ArgumentNullException("settings");
            return EncodeInput(settings.ToInput());
        }
        // Exposed for importing legacy snapshots and testing clamping of digest-checked raw values.
        public static string EncodeInput(RimWorld17SettingsInput input)
        {
            string[] values = Values(input);
            StringBuilder output = new StringBuilder();
            using (XmlWriter w = XmlWriter.Create(output, new XmlWriterSettings { OmitXmlDeclaration = true }))
            {
                w.WriteStartElement("InheritanceSettings");
                for (int n = 0; n < values.Length; n++) w.WriteAttributeString(Names[n], values[n]);
                w.WriteAttributeString("digest", Digest(values));
                w.WriteEndElement();
            }
            return output.ToString();
        }
        private static int Integer(string value)
        {
            int result;
            if (!Int32.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out result) || result.ToString(CultureInfo.InvariantCulture) != value) throw new FormatException("Invalid integer.");
            return result;
        }
        private static bool Boolean(string value)
        {
            if (value == "true") return true;
            if (value == "false") return false;
            throw new FormatException("Invalid boolean.");
        }
        public static RimWorld17ModSettingsPersistenceModel Decode(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            XmlReaderSettings options = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 4096 };
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), options)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "InheritanceSettings" || root.NamespaceURI.Length != 0 || root.HasChildNodes || doc.ChildNodes.Count != 1) throw new FormatException("Invalid settings document.");
            int version = Integer(root.GetAttribute(Names[0]));
            int count = version == 1 ? 8 : version == 2 ? 11 : 0;
            if (count == 0 || root.Attributes.Count != count + 1 || !root.HasAttribute("digest")) throw new FormatException("Invalid settings schema.");
            string[] fields = new string[count];
            for (int n = 0; n < count; n++) { if (!root.HasAttribute(Names[n])) throw new FormatException("Missing setting: " + Names[n]); fields[n] = root.GetAttribute(Names[n]); }
            double intensity;
            if (!Double.TryParse(fields[1], NumberStyles.Float, CultureInfo.InvariantCulture, out intensity) || Double.IsNaN(intensity) || Double.IsInfinity(intensity) || intensity.ToString("R", CultureInfo.InvariantCulture) != fields[1]) throw new FormatException("Invalid intensity.");
            PersistenceLanguageMode language;
            if (!Enum.TryParse<PersistenceLanguageMode>(fields[7], false, out language) || !Enum.IsDefined(typeof(PersistenceLanguageMode), language) || language.ToString() != fields[7]) throw new FormatException("Invalid language.");
            RimWorld17SettingsInput input = new RimWorld17SettingsInput { SchemaVersion = version, SwarmIntensityMultiplier = intensity, DelegatedTickStride = Integer(fields[2]), TradeRestockDays = Integer(fields[3]), EnableWorldOverlay = Boolean(fields[4]), EnableAlerts = Boolean(fields[5]), EnableDiagnosticLogging = Boolean(fields[6]), PreferredLanguageMode = language };
            if (version == 2) { input.UiCompactMode = Boolean(fields[8]); input.AutoPauseOnCrisisLetter = Boolean(fields[9]); input.MaxActiveConvoyRoutes = Integer(fields[10]); }
            if (!String.Equals(root.GetAttribute("digest"), Digest(fields), StringComparison.Ordinal)) throw new FormatException("Settings digest mismatch.");
            return RimWorld17ModSettingsPersistenceModel.Sanitize(input);
        }
    }
}
