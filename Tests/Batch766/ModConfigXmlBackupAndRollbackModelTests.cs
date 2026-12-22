using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.Core;

internal static class ModConfigXmlBackupAndRollbackModelTests
{
    private static int passed;
    private static int failed;
    private const string Mods = "<Mods><li>core</li></Mods>";
    private const string Prefs = "<Prefs><volume>1</volume></Prefs>";

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Throws<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name); }
        catch (T) { Check(true, name); }
        catch (Exception ex) { failed++; Console.WriteLine("FAIL: " + name + " threw " + ex.GetType().Name); }
    }

    private static ModConfigXmlBackupAndRollbackModel Capture(IEnumerable<string> dlcs)
    {
        return ModConfigXmlBackupAndRollbackModel.Capture(Mods, Prefs, dlcs);
    }

    private static void MainTests()
    {
        List<string> input = new List<string>(new string[] { "odyssey", "ROYALTY", "biotech", "Ideology" });
        ModConfigXmlBackupAndRollbackModel model = Capture(input);
        Check(model.Dlcs.Count == 4, "DLC count");
        string[] expected = { "Biotech", "Ideology", "Odyssey", "Royalty" };
        for (int i = 0; i < expected.Length; i++) Check(model.Dlcs[i] == expected[i], "canonical DLC " + i);
        input.Clear();
        Check(model.Dlcs.Count == 4, "DLC input copied");
        Throws<NotSupportedException>(delegate { ((IList<string>)model.Dlcs).Add("Royalty"); }, "DLC list read only");
        Check(Capture(new string[0]).Dlcs.Count == 0, "no DLC");
        Throws<ArgumentNullException>(delegate { Capture(null); }, "null DLC list");
        string[] invalid = { null, "", " ", " Royalty", "Royalty ", "unknown", "Anomaly" };
        foreach (string value in invalid)
            Throws<ArgumentException>(delegate { Capture(new string[] { value }); }, "invalid DLC " + value);
        Throws<ArgumentException>(delegate { Capture(new string[] { "Biotech", "BIOTECH" }); }, "duplicate DLC");

        Check(model.ModsConfigXml == Mods, "mods normalized");
        Check(model.PrefsXml == Prefs, "prefs normalized");
        Check(model.ModsConfigSha256.Length == 64, "mods digest length");
        Check(model.PrefsSha256.Length == 64, "prefs digest length");
        Check(model.ModsConfigSha256 != model.PrefsSha256, "different digests");
        Check(model.Verify(Mods, Prefs), "verify original");
        Check(model.Verify("<?xml version=\"1.0\"?>" + Mods, Prefs), "declaration ignored");
        Check(!model.Verify("<Mods />", Prefs), "modified mods");
        Check(!model.Verify(Mods, "<Prefs />"), "modified prefs");
        Check(!model.Verify(Mods, "<Prefs> <volume>1</volume></Prefs>"), "whitespace retained");
        Throws<ArgumentNullException>(delegate { ModConfigXmlBackupAndRollbackModel.NormalizeXml(null); }, "null XML");
        Throws<ArgumentException>(delegate { ModConfigXmlBackupAndRollbackModel.NormalizeXml(" "); }, "empty XML");
        Throws<XmlException>(delegate { ModConfigXmlBackupAndRollbackModel.NormalizeXml("<broken>"); }, "malformed XML");
        Throws<XmlException>(delegate { ModConfigXmlBackupAndRollbackModel.NormalizeXml("<!DOCTYPE x [<!ENTITY e 'x'>]><x>&e;</x>"); }, "DTD rejected");
        Throws<XmlException>(delegate { model.Verify(Mods, "<broken>"); }, "verify malformed XML");
        Throws<InvalidOperationException>(delegate { model.CreateRollbackPlan(false, Mods, Prefs); }, "rollback requires failure");
        Throws<InvalidOperationException>(delegate { model.CreateRollbackPlan(true, "<Mods />", Prefs); }, "rollback mods mismatch");
        Throws<InvalidOperationException>(delegate { model.CreateRollbackPlan(true, Mods, "<Prefs />"); }, "rollback prefs mismatch");
        ModConfigXmlRollbackPlan plan = model.CreateRollbackPlan(true, Mods, Prefs);
        Check(plan.ModsConfigXml == model.ModsConfigXml, "plan mods");
        Check(plan.PrefsXml == model.PrefsXml, "plan prefs");
        Check(plan.ModsConfigSha256 == model.ModsConfigSha256, "plan mods digest");
        Check(plan.PrefsSha256 == model.PrefsSha256, "plan prefs digest");

        string xml = model.ToXml();
        ModConfigXmlBackupAndRollbackModel restored = ModConfigXmlBackupAndRollbackModel.FromXml(xml);
        Check(restored.Verify(Mods, Prefs), "roundtrip verification");
        Check(restored.ToXml() == xml, "roundtrip serialization");
        Check(restored.Dlcs.Count == 4, "roundtrip DLC count");
        for (int i = 0; i < expected.Length; i++) Check(restored.Dlcs[i] == expected[i], "roundtrip DLC " + i);
        Check(restored.ModsConfigSha256 == model.ModsConfigSha256, "roundtrip mods digest");
        Check(restored.PrefsSha256 == model.PrefsSha256, "roundtrip prefs digest");
        Throws<ArgumentNullException>(delegate { ModConfigXmlBackupAndRollbackModel.FromXml(null); }, "null backup");
        Throws<ArgumentException>(delegate { ModConfigXmlBackupAndRollbackModel.FromXml(""); }, "empty backup");
        Throws<XmlException>(delegate { ModConfigXmlBackupAndRollbackModel.FromXml("<!DOCTYPE x><x/>"); }, "backup DTD rejected");
        string[] corrupt = {
            xml.Replace("version=\"1\"", "version=\"2\""),
            xml.Replace("version=\"1\"", "version=\"1\" extra=\"x\""),
            xml.Replace("ModConfigBackup", "Wrong"),
            xml.Replace("<Dlcs>", "<Dlcs extra=\"x\">"),
            xml.Replace("<Dlc>Biotech</Dlc>", "<Bad>Biotech</Bad>"),
            xml.Replace("<Dlc>Biotech</Dlc>", "<Dlc extra=\"x\">Biotech</Dlc>"),
            xml.Replace("<Dlc>Biotech</Dlc>", "<Dlc><nested /></Dlc>"),
            xml.Replace("<Dlcs>", "<Dlcs>text"),
            xml.Replace("<ModsConfig ", "<Other ").Replace("</ModsConfig>", "</Other>"),
            xml.Replace("sha256=\"" + model.ModsConfigSha256, "sha256=\"short"),
            xml.Replace(model.ModsConfigSha256, model.ModsConfigSha256.ToUpperInvariant()),
            xml.Replace(model.ModsConfigSha256, new string('0', 64)),
            xml.Replace("&lt;li&gt;core", "&lt;li&gt;changed"),
            xml.Replace("</Prefs>", "<nested /></Prefs>"),
            xml.Replace("</ModConfigBackup>", "<Extra /></ModConfigBackup>")
        };
        for (int i = 0; i < corrupt.Length; i++)
        {
            string bad = corrupt[i];
            Check(bad != xml, "corruption applied " + i);
            Throws<FormatException>(delegate { ModConfigXmlBackupAndRollbackModel.FromXml(bad); }, "corrupt backup " + i);
        }
        Throws<ArgumentException>(delegate { ModConfigXmlBackupAndRollbackModel.FromXml(xml.Replace("<Dlc>Biotech</Dlc>", "<Dlc>unknown</Dlc>")); }, "unsupported backup DLC");
        Throws<ArgumentException>(delegate { ModConfigXmlBackupAndRollbackModel.FromXml(xml.Replace("<Dlc>Biotech</Dlc>", "<Dlc>Royalty</Dlc>")); }, "duplicate backup DLC");
    }

    private static int Main()
    {
        try { MainTests(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
