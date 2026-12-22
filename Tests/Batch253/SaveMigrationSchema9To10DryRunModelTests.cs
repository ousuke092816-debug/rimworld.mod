using System;
using System.Reflection;
using System.Xml;
using Inheritance.Core;

public static class SaveMigrationSchema9To10DryRunModelTests
{
    private static int passed;
    private static int failed;

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name); }
        catch (T) { Check(true, name); }
        catch (Exception e) { Check(false, name + " (" + e.GetType().Name + ")"); }
    }

    private static string Save(string version, string dlc, string content)
    {
        return "<save schemaVersion=\"" + version + "\" dlc=\"" + dlc + "\">" + content + "</save>";
    }

    private static void ParseReject<T>(string xml, string name) where T : Exception
    {
        Reject<T>(delegate { SaveMigrationSchema9To10DryRunModel.Parse(xml); }, name);
    }

    public static int Main()
    {
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        string[] bodies = { "", "<entry key=\"a\" value=\"1\"/>", "\n <entry key=\"A\" value=\" &amp; &#xA; \"/><entry key=\"a\" value=\"x\"/><unknown flag=\"v\"><entry/></unknown><!--keep--><![CDATA[text]]>\n" };
        foreach (string dlc in dlcs)
        foreach (string body in bodies)
        {
            string xml = Save("9", dlc, body);
            SaveMigrationSchema9To10Snapshot source = SaveMigrationSchema9To10DryRunModel.Parse(xml);
            SaveMigrationSchema9To10Snapshot result = SaveMigrationSchema9To10DryRunModel.DryRun(source);
            Check(source.SchemaVersion == 9 && source.Dlc == dlc, "source metadata " + dlc);
            Check(result.SchemaVersion == 10 && result.Dlc == dlc, "result metadata " + dlc);
            Check(result.Xml == source.Xml.Replace("schemaVersion=\"9\"", "schemaVersion=\"10\""), "exact migration " + dlc);
            Check(SaveMigrationSchema9To10DryRunModel.Parse(result.Xml).Xml == result.Xml, "round trip " + dlc);
            Check(source.Digest.Length == 64 && source.Digest != result.Digest, "digest " + dlc);
            Check(SaveMigrationSchema9To10DryRunModel.Parse(source.Xml).Digest == source.Digest, "stable digest " + dlc);
            Reject<ArgumentOutOfRangeException>(delegate { SaveMigrationSchema9To10DryRunModel.DryRun(result); }, "schema 10 rejection");
        }
        Reject<ArgumentNullException>(delegate { SaveMigrationSchema9To10DryRunModel.Parse(null); }, "null XML");
        Reject<ArgumentNullException>(delegate { SaveMigrationSchema9To10DryRunModel.DryRun(null); }, "null snapshot");
        ParseReject<ArgumentException>("", "empty XML");
        ParseReject<ArgumentException>(" \t\r\n", "blank XML");
        ParseReject<XmlException>("<save>", "malformed XML");
        ParseReject<FormatException>("<other/>", "root");
        ParseReject<FormatException>("<save xmlns=\"urn:test\" schemaVersion=\"9\" dlc=\"Royalty\"/>", "root namespace");
        string[] versions = { "", "8", "11", "09", "+9", " 9", "9 ", "2147483648", "-1", "x" };
        foreach (string version in versions) ParseReject<FormatException>(Save(version, "Royalty", ""), "version " + version);
        string[] unsupported = { "", "Anomaly", "anomaly", "royalty", "Royalty,Ideology", " Odyssey ", "Core" };
        foreach (string dlc in unsupported) ParseReject<FormatException>(Save("9", dlc, ""), "unsupported DLC " + dlc);
        string[] invalidEntries = { "<entry value=\"v\"/>", "<entry key=\"\" value=\"v\"/>", "<entry key=\" \" value=\"v\"/>", "<entry key=\" a\" value=\"v\"/>", "<entry key=\"a \" value=\"v\"/>", "<entry key=\"a\"/>", "<entry key=\"a\" value=\"\"/>", "<entry key=\"a\" value=\" &#x9; \"/>", "<entry key=\"a\" value=\"1\"/><entry key=\"a\" value=\"2\"/>" };
        foreach (string entry in invalidEntries) ParseReject<FormatException>(Save("9", "Royalty", entry), "invalid entry " + entry);
        ParseReject<XmlException>("<!DOCTYPE save [<!ENTITY x 'bad'>]>" + Save("9", "Royalty", "&x;"), "internal DTD");
        ParseReject<XmlException>("<!DOCTYPE save SYSTEM 'file:///nonexistent'>" + Save("9", "Royalty", ""), "external DTD");
        SaveMigrationSchema9To10Snapshot tampered = SaveMigrationSchema9To10DryRunModel.Parse(Save("9", "Royalty", "<entry key=\"a\" value=\"1\"/>"));
        FieldInfo xmlField = typeof(SaveMigrationSchema9To10Snapshot).GetField("xml", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo digestField = typeof(SaveMigrationSchema9To10Snapshot).GetField("digest", BindingFlags.Instance | BindingFlags.NonPublic);
        string modified = tampered.Xml.Replace("value=\"1\"", "value=\"2\"");
        xmlField.SetValue(tampered, modified);
        Reject<InvalidOperationException>(delegate { SaveMigrationSchema9To10DryRunModel.DryRun(tampered); }, "tampered XML with original digest");
        digestField.SetValue(tampered, SaveMigrationSchema9To10DryRunModel.Parse(modified).Digest);
        Reject<InvalidOperationException>(delegate { SaveMigrationSchema9To10DryRunModel.DryRun(tampered); }, "tampered XML with recalculated digest");
        Console.WriteLine("Passed: " + passed + ", failed: " + failed + ", assertions: " + (passed + failed));
        return failed == 0 ? 0 : 1;
    }
}
