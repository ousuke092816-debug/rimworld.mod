using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using Inheritance.Core;

internal static class Batch88ATests
{
    private static int checks;
    private static void Check(bool value, string message)
    { checks++; if (!value) throw new Exception(message); }
    private static XmlDocument Read(string xml)
    { XmlDocument doc = new XmlDocument(); doc.LoadXml(xml); return doc; }
    private static void Rejected(string defs, string en, string ja)
    {
        bool failed = false;
        try { CultureArtAndTaleXmlExporter.ValidateExport(defs, en, ja); }
        catch (Exception e) { if (!(e is InvalidDataException) && !(e is XmlException) && !(e is ArgumentNullException)) throw; failed = true; }
        Check(failed, "Invalid export was accepted.");
    }
    private static void Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        string defs = CultureArtAndTaleXmlExporter.ExportDefsXml();
        string en = CultureArtAndTaleXmlExporter.ExportKeyedXml(false);
        string ja = CultureArtAndTaleXmlExporter.ExportKeyedXml(true);
        CultureArtAndTaleXmlExporter.ValidateExport(defs, en, ja);
        XmlDocument doc = Read(defs); XmlDocument english = Read(en); XmlDocument japanese = Read(ja);
        Check(doc.DocumentElement.Name == "Defs", "Defs root");
        Check(doc.SelectNodes("/Defs/RulePackDef").Count == 6, "pack count");
        Check(doc.SelectNodes("/Defs/TaleDef").Count == 8, "tale count");
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (XmlNode def in doc.DocumentElement.ChildNodes)
        {
            string id = def.SelectSingleNode("defName").InnerText;
            Check(Regex.IsMatch(id, "^[A-Za-z0-9_]+$"), "identifier syntax");
            Check(ids.Add(id), "duplicate id");
            XmlNodeList rules = def.SelectNodes("rulePack/rulesStrings/li");
            Check(rules.Count >= 2, "missing rules");
            foreach (XmlNode rule in rules) Check(Regex.IsMatch(rule.InnerText, "^[a-z_]+->.+$"), "rule syntax");
            if (def.Name == "TaleDef")
            {
                Check(def.SelectSingleNode("taleClass").InnerText == "Tale_SinglePawn", "tale class");
                Check(def.SelectSingleNode("type").InnerText == "PermanentHistorical", "tale type");
                Check(rules[0].InnerText.Contains("[PAWN_nameDef]"), "pawn symbol");
                Check(rules[1].InnerText.StartsWith("image->"), "image rule");
            }
        }
        HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (XmlNode node in english.DocumentElement.ChildNodes) { Check(keys.Add(node.Name), "duplicate english key"); Check(node.InnerText.Length > 0, "empty english"); }
        Check(keys.Count == 34, "key count");
        foreach (XmlNode node in japanese.DocumentElement.ChildNodes) { Check(keys.Remove(node.Name), "missing or duplicate japanese key"); Check(node.InnerText.Length > 0, "empty japanese"); }
        Check(keys.Count == 0, "missing japanese keys");
        Check((defs + en + ja).IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) < 0, "excluded DLC");
        Check(defs == CultureArtAndTaleXmlExporter.ExportDefsXml() && en == CultureArtAndTaleXmlExporter.ExportKeyedXml(false) && ja == CultureArtAndTaleXmlExporter.ExportKeyedXml(true), "determinism");
        string digest = CultureArtAndTaleXmlExporter.ComputeDigest();
        Check(Regex.IsMatch(digest, "^[a-f0-9]{64}$"), "digest syntax");
        using (MemoryStream stream = new MemoryStream())
        {
            using (BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8, true)) { writer.Write(defs); writer.Write(en); writer.Write(ja); }
            using (SHA256 hash = SHA256.Create()) Check(BitConverter.ToString(hash.ComputeHash(stream.ToArray())).Replace("-", "").ToLowerInvariant() == digest, "digest content");
        }
        Rejected(defs.Replace("PermanentHistorical", "Volatile"), en, ja);
        Rejected(defs.Replace("Tale_SinglePawn", "Tale"), en, ja);
        Rejected(defs.Replace("image-&gt;", "imag-&gt;"), en, ja);
        Rejected(defs, en, ja.Replace("星墓", "missing"));
        Rejected(defs, en.Replace("</LanguageData>", "<Extra>value</Extra></LanguageData>"), ja);
        Rejected("<!DOCTYPE Defs [<!ENTITY x 'test'>]><Defs>&x;</Defs>", en, ja);
        Rejected(defs, "<!DOCTYPE LanguageData><LanguageData />", ja);
        Rejected(null, en, ja);
        Check(digest == CultureArtAndTaleXmlExporter.ComputeDigest(), "repeat digest");
        watch.Stop();
        Console.WriteLine("Batch 88A: " + checks + " checks passed in " + watch.ElapsedMilliseconds + " ms; SHA-256 " + digest);
    }
}
