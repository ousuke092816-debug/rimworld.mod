using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class WorkshopReleaseMetadataContractModelTests
{
    private static int passed, failed;
    private static readonly string[] Order = { "inheritance.core", "inheritance.world", "inheritance.colony" };
    private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    private static readonly string[] Empty = new string[0];

    private static void Check(bool condition, string label)
    {
        if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + label); }
    }
    private static void Reject(Action action, string label)
    {
        try { action(); Check(false, label); }
        catch (ArgumentException) { Check(true, label); }
        catch (FormatException) { Check(true, label); }
        catch (System.Xml.XmlException) { Check(true, label); }
    }
    private static WorkshopContractPack Pack(string id, string version, string game, IEnumerable<string> dlc)
    { return new WorkshopContractPack(id, version, game, dlc); }
    private static WorkshopContractDocument Doc(string lang, string kind, string text, string version, string game, bool zero, IEnumerable<string> order, IEnumerable<string> dlc)
    { return new WorkshopContractDocument(lang, kind, text, version, game, zero, order, dlc); }
    private static WorkshopContractDocument Doc(string lang, string kind)
    { return Doc(lang, kind, "継承圏 & <test>\r\n星墓", "0.4.17", "1.7.5037", true, Order, Dlcs); }
    private static WorkshopReleaseMetadataSnapshot Snapshot(WorkshopContractPack[] packs, WorkshopContractDocument[] docs)
    { return new WorkshopReleaseMetadataSnapshot(packs, docs); }
    private static WorkshopContractPack[] Packs()
    { return new WorkshopContractPack[] { Pack(Order[0], "0.4.17", "1.7.5037", Empty), Pack(Order[1], "0.4.17", "1.7.5037", Empty), Pack(Order[2], "0.4.17", "1.7.5037", Empty) }; }
    private static WorkshopContractDocument[] Docs()
    { return new WorkshopContractDocument[] { Doc("ja", "faq"), Doc("en", "faq"), Doc("ja", "description"), Doc("en", "description") }; }
    private static WorkshopReleaseMetadataSnapshot Good() { return Snapshot(Packs(), Docs()); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<contract", StringComparison.Ordinal);
        int end = xml.IndexOf("</contract>", StringComparison.Ordinal) + "</contract>".Length;
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(xml.Substring(start, end - start)));
        StringBuilder hex = new StringBuilder();
        foreach (byte b in hash) hex.Append(b.ToString("x2"));
        int pos = xml.IndexOf("sha256=\"", StringComparison.Ordinal) + 8;
        return xml.Substring(0, pos) + hex.ToString() + xml.Substring(pos + 64);
    }
    private static void Mutate(string xml, string oldValue, string newValue, string label)
    {
        Check(xml.Contains(oldValue), "fixture " + label);
        string changed = Rehash(xml.Replace(oldValue, newValue));
        Reject(delegate { WorkshopReleaseMetadataContractModel.Deserialize(changed); }, label);
    }
    public static int Main()
    {
        WorkshopReleaseMetadataSnapshot good = Good();
        Check(WorkshopReleaseMetadataContractModel.Validate(good).Count == 0, "valid snapshot");
        Check(good.Documents[0].Language == "en" && good.Documents[0].Kind == "description" && good.Documents[3].Language == "ja" && good.Documents[3].Kind == "faq", "document sort");
        string xml = WorkshopReleaseMetadataContractModel.Serialize(good);
        WorkshopReleaseMetadataSnapshot copy = WorkshopReleaseMetadataContractModel.Deserialize(xml);
        Check(xml == WorkshopReleaseMetadataContractModel.Serialize(copy), "exact XML roundtrip");
        Check(WorkshopReleaseMetadataContractModel.Digest(good).Length == 64 && WorkshopReleaseMetadataContractModel.Digest(good) == WorkshopReleaseMetadataContractModel.Digest(copy), "digest roundtrip");
        for (int i = 0; i < 3; i++)
        {
            Check(copy.Packs[i].Id == good.Packs[i].Id && copy.Packs[i].ModVersion == good.Packs[i].ModVersion && copy.Packs[i].GameVersion == good.Packs[i].GameVersion && copy.Packs[i].RequiredDlc.Count == 0, "pack fields " + i);
        }
        for (int i = 0; i < 4; i++)
        {
            WorkshopContractDocument a = good.Documents[i], b = copy.Documents[i];
            Check(a.Language == b.Language && a.Kind == b.Kind && a.Text == b.Text && a.ModVersion == b.ModVersion && a.GameVersion == b.GameVersion && a.ZeroDlc == b.ZeroDlc, "document fields " + i);
            Check(String.Join("|", a.PackOrder) == String.Join("|", b.PackOrder) && String.Join("|", a.OptionalDlc) == String.Join("|", b.OptionalDlc), "document lists " + i);
        }
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> subset = new List<string>();
            for (int j = 0; j < 4; j++) if ((mask & (1 << j)) != 0) subset.Add(Dlcs[j]);
            WorkshopContractPack p = Pack(Order[0], "0.0", "2147483647.0.1.2", subset);
            Check(p.RequiredDlc.Count == subset.Count, "DLC subset " + mask);
            WorkshopContractDocument d = Doc("en", "faq", "x", "0.0", "1.2", true, Order, subset);
            Check(d.OptionalDlc.Count == subset.Count, "optional subset " + mask);
        }
        for (int a = 0; a < 3; a++) for (int b = 0; b < 3; b++) for (int c = 0; c < 3; c++)
        {
            if (a == b || a == c || b == c) continue;
            string[] permutation = { Order[a], Order[b], Order[c] };
            WorkshopContractDocument d = Doc("en", "faq", "x", "0.4.17", "1.7.5037", true, permutation, Dlcs);
            WorkshopContractDocument[] documents = Docs(); documents[1] = d;
            WorkshopReleaseMetadataSnapshot candidate = Snapshot(Packs(), documents);
            Check(WorkshopReleaseMetadataContractModel.Validate(candidate).Count == (a == 0 && b == 1 ? 0 : 1), "document permutation " + a + b + c);
            string candidateXml = WorkshopReleaseMetadataContractModel.Serialize(candidate);
            Check(WorkshopReleaseMetadataContractModel.Serialize(WorkshopReleaseMetadataContractModel.Deserialize(candidateXml)) == candidateXml, "permutation roundtrip " + a + b + c);
            WorkshopContractPack[] packs = Packs();
            WorkshopContractPack[] permutedPacks = { packs[a], packs[b], packs[c] };
            int misplaced = (a == 0 ? 0 : 1) + (b == 1 ? 0 : 1) + (c == 2 ? 0 : 1);
            Check(WorkshopReleaseMetadataContractModel.Validate(Snapshot(permutedPacks, Docs())).Count == misplaced, "pack permutation " + a + b + c);
        }
        Check(Rehash(xml) == xml, "independent SHA-256 computation");
        string[] versions = { "0.0", "1.2.3", "2147483647.0.1.2" };
        foreach (string v in versions) Check(Pack(Order[0], v, v, Empty).ModVersion == v, "version " + v);
        string[] badVersions = { "1", "1.2.3.4.5", "01.2", "1.02", "1.-1", "1.+1", "1.2147483648", "1.", " 1.2", "" };
        foreach (string v in badVersions) { string value = v; Reject(delegate { Pack(Order[0], value, "1.2", Empty); }, "bad version " + value); }
        Check(Doc("ja", "faq", new string('x', 200000), "1.2", "1.2", true, Order, Empty).Text.Length == 200000, "max text");
        Reject(delegate { Doc("ja", "faq", new string('x', 200001), "1.2", "1.2", true, Order, Empty); }, "oversize text");
        string[] invalidText = { null, " ", "\u0001", "contains aNoMaLy" };
        foreach (string s in invalidText) { string value = s; Reject(delegate { Doc("ja", "faq", value, "1.2", "1.2", true, Order, Empty); }, "invalid text"); }
        Reject(delegate { Pack(null, "1.2", "1.2", Empty); }, "null pack id");
        Reject(delegate { Pack("inheritance.other", "1.2", "1.2", Empty); }, "unknown pack");
        Reject(delegate { Pack(Order[0], null, "1.2", Empty); }, "null version");
        Reject(delegate { Pack(Order[0], "1.2", "1.2", null); }, "null required DLC");
        Reject(delegate { Pack(Order[0], "1.2", "1.2", new string[] { "Anomaly" }); }, "excluded required DLC");
        Reject(delegate { Pack(Order[0], "1.2", "1.2", new string[] { null }); }, "null DLC item");
        Reject(delegate { Pack(Order[0], "1.2", "1.2", new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject(delegate { Pack(Order[0], "1.2", "1.2", new string[] { "royalty" }); }, "DLC case");
        Reject(delegate { Doc(null, "faq"); }, "null language");
        Reject(delegate { Doc("EN", "faq"); }, "invalid language");
        Reject(delegate { Doc("en", null); }, "null kind");
        Reject(delegate { Doc("en", "FAQ"); }, "invalid kind");
        Reject(delegate { Doc("en", "faq", "x", "1.2", "1.2", true, null, Empty); }, "null order");
        Reject(delegate { Doc("en", "faq", "x", "1.2", "1.2", true, new string[] { Order[0], Order[0], Order[2] }, Empty); }, "duplicate order");
        Reject(delegate { Doc("en", "faq", "x", "1.2", "1.2", true, new string[] { Order[0] }, Empty); }, "short order");
        Reject(delegate { Doc("en", "faq", "x", "1.2", "1.2", true, Order, null); }, "null optional");
        Reject(delegate { Doc("en", "faq", "x", "1.2", "1.2", true, Order, new string[] { "Anomaly" }); }, "excluded optional");
        Reject(delegate { Snapshot(null, Docs()); }, "null packs");
        Reject(delegate { Snapshot(Packs(), null); }, "null docs");
        Reject(delegate { Snapshot(new WorkshopContractPack[] { Packs()[0] }, Docs()); }, "few packs");
        Reject(delegate { Snapshot(new WorkshopContractPack[] { Packs()[0], Packs()[0], Packs()[2] }, Docs()); }, "duplicate packs");
        Reject(delegate { Snapshot(new WorkshopContractPack[] { null, Packs()[1], Packs()[2] }, Docs()); }, "null pack");
        Reject(delegate { Snapshot(Packs(), new WorkshopContractDocument[] { Docs()[0] }); }, "few documents");
        Reject(delegate { Snapshot(Packs(), new WorkshopContractDocument[] { Docs()[0], Docs()[0], Docs()[2], Docs()[3] }); }, "duplicate documents");
        Reject(delegate { Snapshot(Packs(), new WorkshopContractDocument[] { null, Docs()[1], Docs()[2], Docs()[3] }); }, "null document");
        Reject(delegate { WorkshopReleaseMetadataContractModel.Validate(null); }, "null validate");
        Reject(delegate { WorkshopReleaseMetadataContractModel.Digest(null); }, "null digest");
        Reject(delegate { WorkshopReleaseMetadataContractModel.Serialize(null); }, "null serialize");
        Reject(delegate { WorkshopReleaseMetadataContractModel.Deserialize(null); }, "null deserialize");
        WorkshopContractPack[] alteredPacks = Packs();
        alteredPacks[1] = Pack(Order[1], "9.0", "1.2", new string[] { "Royalty" });
        Check(WorkshopReleaseMetadataContractModel.Validate(Snapshot(alteredPacks, Docs())).Count == 2, "pack issues");
        WorkshopContractDocument[] alteredDocs = Docs();
        alteredDocs[0] = Doc("ja", "faq", "x", "9.0", "1.2", false, new string[] { Order[1], Order[0], Order[2] }, Empty);
        Check(WorkshopReleaseMetadataContractModel.Validate(Snapshot(Packs(), alteredDocs)).Count == 4, "document issues");
        string changedCanonical = WorkshopReleaseMetadataContractModel.Serialize(Snapshot(Packs(), alteredDocs));
        Check(WorkshopReleaseMetadataContractModel.Validate(WorkshopReleaseMetadataContractModel.Deserialize(changedCanonical)).Count == 4, "digest is not authentication");
        Mutate(xml, "<contract>", "<contract extra=\"1\">", "contract attribute");
        Mutate(xml, "<packs>", "<packs extra=\"1\">", "packs attribute");
        Mutate(xml, "<pack>", "<pack extra=\"1\">", "pack attribute");
        Mutate(xml, "<id>", "<id extra=\"1\">", "field attribute");
        Mutate(xml, "<documents>", "<documents><unexpected />", "unexpected element");
        Mutate(xml, "<pack>", "<pack><unexpected />", "unexpected pack child");
        Mutate(xml, "<id>inheritance.core</id>", "<id>inheritance.core</id><id>inheritance.core</id>", "duplicate id");
        Mutate(xml, "<zeroDlc>true</zeroDlc>", "<zeroDlc>TRUE</zeroDlc>", "invalid boolean");
        Mutate(xml, "<item>Biotech</item>", "<item>Anomaly</item>", "excluded XML DLC");
        Mutate(xml, "<id>inheritance.core</id>", "<id>other</id>", "invalid XML pack");
        Reject(delegate { WorkshopReleaseMetadataContractModel.Deserialize(xml.Replace("<workshopRelease ", "<workshopRelease extra=\"1\" ")); }, "envelope attribute");
        Reject(delegate { WorkshopReleaseMetadataContractModel.Deserialize(xml.Replace("sha256=\"", "sha256=\"0")); }, "digest corruption");
        Reject(delegate { WorkshopReleaseMetadataContractModel.Deserialize("<!DOCTYPE workshopRelease [<!ENTITY x 'evil'>]>" + xml); }, "DTD injection");
        Reject(delegate { WorkshopReleaseMetadataContractModel.Deserialize("<!DOCTYPE workshopRelease SYSTEM 'file:///nonexistent'>" + xml); }, "external DTD");
        Console.WriteLine("Batch 232b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
