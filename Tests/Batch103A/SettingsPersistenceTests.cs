using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using Inheritance.Core;

internal static class SettingsPersistenceTests
{
    private static int checks;
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static void Reject(string xml)
    {
        bool rejected = false;
        try { RimWorld17SettingsPersistenceXmlCodec.Decode(xml); }
        catch (System.Xml.XmlException) { rejected = true; }
        catch (FormatException) { rejected = true; }
        Check(rejected, "Expected invalid XML to be rejected: " + xml);
    }
    private static void Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        RimWorld17ModSettingsPersistenceModel d = RimWorld17ModSettingsPersistenceModel.Default;
        Check(d.SchemaVersion == 2 && d.DiffFromDefaults().Count == 0, "defaults");
        Check(RimWorld17ModSettingsPersistenceModel.FromPreset(PersistenceSettingsPreset.StandardInheritance).DiffFromDefaults().Count == 0, "standard preset");
        Check(RimWorld17ModSettingsPersistenceModel.FromPreset(PersistenceSettingsPreset.StorytellerCalm).SwarmIntensityMultiplier < d.SwarmIntensityMultiplier, "calm preset");
        Check(RimWorld17ModSettingsPersistenceModel.FromPreset(PersistenceSettingsPreset.HardcoreSwarm).SwarmIntensityMultiplier > d.SwarmIntensityMultiplier, "hardcore preset");
        bool badPreset = false; try { RimWorld17ModSettingsPersistenceModel.FromPreset((PersistenceSettingsPreset)999); } catch (ArgumentOutOfRangeException) { badPreset = true; } Check(badPreset, "invalid preset");
        RimWorld17SettingsInput raw = new RimWorld17SettingsInput { SwarmIntensityMultiplier = -5, DelegatedTickStride = -1, TradeRestockDays = Int32.MinValue, MaxActiveConvoyRoutes = -3, PreferredLanguageMode = (PersistenceLanguageMode)42 };
        RimWorld17ModSettingsPersistenceModel low = RimWorld17ModSettingsPersistenceModel.Sanitize(raw);
        Check(low.SwarmIntensityMultiplier == .25 && low.DelegatedTickStride == 60 && low.TradeRestockDays == 2 && low.MaxActiveConvoyRoutes == 1 && low.PreferredLanguageMode == PersistenceLanguageMode.Auto, "lower clamps and enum");
        raw.SwarmIntensityMultiplier = Double.PositiveInfinity; raw.DelegatedTickStride = Int32.MaxValue; raw.TradeRestockDays = Int32.MaxValue; raw.MaxActiveConvoyRoutes = Int32.MaxValue;
        RimWorld17ModSettingsPersistenceModel high = RimWorld17ModSettingsPersistenceModel.Sanitize(raw);
        Check(high.SwarmIntensityMultiplier == 3 && high.DelegatedTickStride == 2500 && high.TradeRestockDays == 15 && high.MaxActiveConvoyRoutes == 24, "upper clamps");
        raw.SwarmIntensityMultiplier = Double.NaN; Check(RimWorld17ModSettingsPersistenceModel.Sanitize(raw).SwarmIntensityMultiplier == 1, "NaN defaults");
        raw.SwarmIntensityMultiplier = Double.NegativeInfinity; Check(RimWorld17ModSettingsPersistenceModel.Sanitize(raw).SwarmIntensityMultiplier == .25, "negative infinity");
        raw.SchemaVersion = 3; bool badVersion = false; try { RimWorld17ModSettingsPersistenceModel.Sanitize(raw); } catch (ArgumentOutOfRangeException) { badVersion = true; } Check(badVersion, "future version");
        raw = new RimWorld17SettingsInput { SchemaVersion = 1, SwarmIntensityMultiplier = 2.5, DelegatedTickStride = 400, TradeRestockDays = 12, EnableWorldOverlay = false, EnableAlerts = false, EnableDiagnosticLogging = true, PreferredLanguageMode = PersistenceLanguageMode.JA, UiCompactMode = true, AutoPauseOnCrisisLetter = true, MaxActiveConvoyRoutes = 24 };
        string oldXml = RimWorld17SettingsPersistenceXmlCodec.EncodeInput(raw);
        RimWorld17ModSettingsPersistenceModel migrated = RimWorld17SettingsPersistenceXmlCodec.Decode(oldXml);
        Check(migrated.SchemaVersion == 2 && migrated.SwarmIntensityMultiplier == 2.5 && migrated.DelegatedTickStride == 400 && migrated.TradeRestockDays == 12, "v1 numeric migration");
        Check(!migrated.EnableWorldOverlay && !migrated.EnableAlerts && migrated.EnableDiagnosticLogging && migrated.PreferredLanguageMode == PersistenceLanguageMode.JA, "v1 choices");
        Check(!migrated.UiCompactMode && !migrated.AutoPauseOnCrisisLetter && migrated.MaxActiveConvoyRoutes == 8, "v2 default additions");
        raw.SchemaVersion = 2; raw.SwarmIntensityMultiplier = 100; raw.DelegatedTickStride = -10; raw.TradeRestockDays = 30; raw.MaxActiveConvoyRoutes = 50;
        RimWorld17ModSettingsPersistenceModel clamped = RimWorld17SettingsPersistenceXmlCodec.Decode(RimWorld17SettingsPersistenceXmlCodec.EncodeInput(raw));
        Check(clamped.SwarmIntensityMultiplier == 3 && clamped.DelegatedTickStride == 60 && clamped.TradeRestockDays == 15 && clamped.MaxActiveConvoyRoutes == 24, "verified raw clamping");
        Check(clamped.UiCompactMode && clamped.AutoPauseOnCrisisLetter && clamped.PreferredLanguageMode == PersistenceLanguageMode.JA, "v2 choices");
        Check(clamped.DiffFromDefaults().Count == 10, "all field diffs");
        string xml = RimWorld17SettingsPersistenceXmlCodec.Encode(clamped);
        Check(RimWorld17SettingsPersistenceXmlCodec.Encode(RimWorld17SettingsPersistenceXmlCodec.Decode(xml)) == xml, "roundtrip");
        Check(RimWorld17SettingsPersistenceXmlCodec.StateDigest(clamped).Length == 64, "sha256 length");
        Reject(xml.Replace("TradeRestockDays=\"15\"", "TradeRestockDays=\"14\""));
        Reject(xml.Replace("EnableAlerts=\"false\"", "EnableAlerts=\"False\""));
        Reject(xml.Replace("PreferredLanguageMode=\"JA\"", "PreferredLanguageMode=\"2\""));
        Reject(xml.Replace("TradeRestockDays=\"15\"", "TradeRestockDays=\"015\""));
        Reject(xml.Replace("SwarmIntensityMultiplier=\"3\"", "SwarmIntensityMultiplier=\"NaN\""));
        Reject(xml.Replace("SchemaVersion=\"2\"", "SchemaVersion=\"3\""));
        Reject(xml.Replace("<InheritanceSettings ", "<InheritanceSettings extra=\"x\" "));
        Reject(xml.Replace(" />", "><child /></InheritanceSettings>"));
        Reject("<!DOCTYPE InheritanceSettings [<!ENTITY x SYSTEM 'file:///nonexistent'>]>" + xml);
        Reject("<!--comment-->" + xml);
        Reject(oldXml.Replace("SchemaVersion=\"1\"", "SchemaVersion=\"2\""));
        CultureInfo previous = Thread.CurrentThread.CurrentCulture;
        try { Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR"); Check(RimWorld17SettingsPersistenceXmlCodec.Encode(migrated).Contains("2.5"), "invariant encoding"); Check(RimWorld17SettingsPersistenceXmlCodec.Decode(RimWorld17SettingsPersistenceXmlCodec.Encode(migrated)).SwarmIntensityMultiplier == 2.5, "invariant decoding"); }
        finally { Thread.CurrentThread.CurrentCulture = previous; }
        Check(RimWorld17SettingsPersistenceXmlCodec.EncodeInput(new RimWorld17SettingsInput { SchemaVersion = 1 }) == RimWorld17SettingsPersistenceXmlCodec.EncodeInput(new RimWorld17SettingsInput { SchemaVersion = 1, UiCompactMode = true, MaxActiveConvoyRoutes = 24 }), "v1 omits new fields");
        foreach (PersistenceLanguageMode mode in new PersistenceLanguageMode[] { PersistenceLanguageMode.Auto, PersistenceLanguageMode.EN, PersistenceLanguageMode.JA })
        {
            RimWorld17SettingsInput boundary = new RimWorld17SettingsInput { SwarmIntensityMultiplier = .25, DelegatedTickStride = 60, TradeRestockDays = 2, MaxActiveConvoyRoutes = 1, PreferredLanguageMode = mode };
            RimWorld17ModSettingsPersistenceModel round = RimWorld17SettingsPersistenceXmlCodec.Decode(RimWorld17SettingsPersistenceXmlCodec.EncodeInput(boundary));
            Check(round.SwarmIntensityMultiplier == .25 && round.DelegatedTickStride == 60 && round.TradeRestockDays == 2 && round.MaxActiveConvoyRoutes == 1 && round.PreferredLanguageMode == mode, "lower boundaries and language");
            boundary.SwarmIntensityMultiplier = 3; boundary.DelegatedTickStride = 2500; boundary.TradeRestockDays = 15; boundary.MaxActiveConvoyRoutes = 24;
            round = RimWorld17SettingsPersistenceXmlCodec.Decode(RimWorld17SettingsPersistenceXmlCodec.EncodeInput(boundary));
            Check(round.SwarmIntensityMultiplier == 3 && round.DelegatedTickStride == 2500 && round.TradeRestockDays == 15 && round.MaxActiveConvoyRoutes == 24 && round.PreferredLanguageMode == mode, "upper boundaries and language");
        }
        timer.Stop();
        Console.WriteLine("Batch 103A: " + checks + " checks passed in " + timer.ElapsedMilliseconds + " ms.");
    }
}
