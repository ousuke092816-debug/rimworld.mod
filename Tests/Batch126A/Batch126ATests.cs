using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

public static class Batch126ATests
{
    private static int checks;
    private static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    private static void Rejected(string xml)
    {
        bool rejected = false;
        try { WorkshopReleaseXmlCodec.Read(xml); }
        catch (XmlException) { rejected = true; }
        catch (FormatException) { rejected = true; }
        Check(rejected, "XML should be rejected");
    }
    private static string Hash(string value)
    {
        byte[] data;
        using (SHA256 sha = SHA256.Create()) data = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
        StringBuilder b = new StringBuilder();
        foreach (byte x in data) b.Append(x.ToString("x2", CultureInfo.InvariantCulture));
        return b.ToString();
    }
    public static void Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        ReadOnlyCollection<WorkshopReleaseSpec> specs = SteamWorkshopPublishingPackModel.CreateStandard();
        string[] ids = { "inheritance.core", "inheritance.world", "inheritance.colony" };
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        Check(specs.Count == 3, "module count");
        for (int i = 0; i < specs.Count; i++)
        {
            WorkshopReleaseSpec s = specs[i];
            Check(s.PackageId == ids[i] && s.SupportedVersion == "1.7" && s.ModVersion == "0.4.17", "identity and versions");
            Check(s.TargetGameVersion == "1.7.5033 rev1153" && s.PreviewWidth == 640 && s.PreviewHeight == 360, "target and preview");
            Check(s.AnomalyExcluded && !s.AnomalyRequired, "excluded DLC notice");
            Check(s.RequiredDependencies.Count == (i == 0 ? 0 : 1), "dependencies");
            if (i != 0) Check(s.RequiredDependencies[0] == ids[0] && s.LoadAfter.Contains(ids[0]), "core dependency order");
            Check(s.LoadAfter.Contains("ludeon.rimworld"), "game order");
            Check(!s.LoadAfter.Contains("inheritance.world") && !s.LoadAfter.Contains("inheritance.colony"), "world and colony independent");
            Check(s.OptionalDlcCompatibility.Count == 4, "four DLCs");
            for (int j = 0; j < dlcs.Length; j++)
            {
                WorkshopDlcCompatibility d = s.OptionalDlcCompatibility[j];
                Check(d.Name == dlcs[j] && d.PackageId == "ludeon.rimworld." + dlcs[j].ToLowerInvariant(), "DLC identity");
                Check(!d.Required && !d.InGameVerified && s.LoadAfter.Contains(d.PackageId), "DLC status");
            }
            foreach (WorkshopLanguage lang in new WorkshopLanguage[] { WorkshopLanguage.English, WorkshopLanguage.Japanese })
            {
                string description = SteamWorkshopPublishingPackModel.RenderDescription(s, lang);
                Check(SteamWorkshopPublishingPackModel.HasBalancedTags(description), "balanced generated description");
                Check(SteamWorkshopPublishingPackModel.ValidateDescription(s, lang, description), "generated description accepted");
                Check(!SteamWorkshopPublishingPackModel.ValidateDescription(s, lang, description + " 9999 downloads"), "fabricated claim rejected");
                Check(description.Contains("Anomaly") && description.Contains("Royalty") && description.Contains("Odyssey"), "notice and matrix");
                Check(description == SteamWorkshopPublishingPackModel.RenderDescription(s, lang), "deterministic description");
            }
            string xml = WorkshopReleaseXmlCodec.Write(s);
            Check(xml == WorkshopReleaseXmlCodec.Write(s), "deterministic XML");
            Check(WorkshopReleaseXmlCodec.Read(xml).PackageId == s.PackageId, "round trip");
            string digest = WorkshopReleaseXmlCodec.Sha256(s);
            Check(digest.Length == 64 && xml.Contains("sha256=\"" + digest + "\""), "digest included");
            Check(Hash(xml.Replace(" sha256=\"" + digest + "\"", "")) == digest, "independent payload hash");
            Rejected(xml.Replace(digest, new string('0', 64)));
            Rejected(xml.Replace("0.4.17", "0.4.18"));
            Rejected(xml.Replace("<Module>", "<Unknown/><Module>"));
            Rejected(xml.Replace("schema=\"1\"", "schema=\"2\""));
            Rejected(xml + " ");
            Rejected("<!DOCTYPE WorkshopRelease [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + xml);
        }
        string[] malformed = { "[h1]x", "[/b]", "[b][h1]x[/b][/h1]", "[*]x", "[list][/list]", "[list][*]x", "[url]x[/url]", "hello]", "[b" };
        foreach (string text in malformed) Check(!SteamWorkshopPublishingPackModel.HasBalancedTags(text), "malformed BBCode: " + text);
        Check(SteamWorkshopPublishingPackModel.HasBalancedTags("[list][*]x\n[*][b]y[/b][/list]"), "valid list");
        Check(!SteamWorkshopPublishingPackModel.HasBalancedTags(null), "null BBCode");
        CultureInfo previous = System.Threading.Thread.CurrentThread.CurrentCulture;
        try
        {
            string before = WorkshopReleaseXmlCodec.Write(specs[0]);
            System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            Check(before == WorkshopReleaseXmlCodec.Write(SteamWorkshopPublishingPackModel.CreateStandard()[0]), "culture independence");
        }
        finally { System.Threading.Thread.CurrentThread.CurrentCulture = previous; }
        timer.Stop();
        Console.WriteLine("Batch126A: {0} checks passed in {1} ms", checks, timer.ElapsedMilliseconds);
    }
}
