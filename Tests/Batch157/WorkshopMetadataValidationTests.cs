using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

internal static class WorkshopMetadataValidationTests
{
    private static int passed;
    private static int failed;
    private static byte[] png;
    private const string RootFolder = "<loadFolders><v1.7><li>/</li></v1.7></loadFolders>";
    private static readonly string[] Ids = { "inheritance.core", "inheritance.world", "inheritance.colony" };

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (XmlException) { Check(true, name); }
    }
    private static string About(string id)
    {
        string dep = id == Ids[0] ? "" : "<modDependencies><li><packageId>inheritance.core</packageId></li></modDependencies><loadAfter><li>inheritance.core</li></loadAfter>";
        return "<ModMetaData><name>Name</name><author>Author</author><packageId>" + id + "</packageId><modVersion>0.4.17</modVersion><supportedVersions><li>1.7</li></supportedVersions><description>Text</description>" + dep + "</ModMetaData>";
    }
    private static WorkshopMetadataInput Input(string id, string about, string folders, byte[] image, string en, string ja)
    {
        return new WorkshopMetadataInput(id, about, folders, image, en, ja);
    }
    private static WorkshopMetadataInput Good(string id)
    {
        return Input(id, About(id), RootFolder, png, "English", "Japanese");
    }
    private static WorkshopMetadataSnapshot Snapshot(WorkshopMetadataInput item)
    {
        WorkshopMetadataInput[] inputs = { Good(Ids[0]), Good(Ids[1]), Good(Ids[2]) };
        for (int i = 0; i < inputs.Length; i++) if (inputs[i].PackageId == item.PackageId) inputs[i] = item;
        return new WorkshopMetadataSnapshot(inputs, 1, 30);
    }
    private static void Inspection(string id, string about, string folders, byte[] image, string en, string ja, bool expected, string label)
    {
        WorkshopMetadataResult result = WorkshopMetadataValidator.Inspect(Snapshot(Input(id, about, folders, image, en, ja)));
        Check(result.Passed == expected, label);
        Check((result.Issues.Count == 0) == expected, label + " issues");
    }
    private static uint Crc(byte[] bytes)
    {
        uint crc = 0xffffffff;
        foreach (byte b in bytes) { crc ^= b; for (int j = 0; j < 8; j++) crc = (crc >> 1) ^ ((crc & 1) == 0 ? 0u : 0xedb88320u); }
        return crc ^ 0xffffffff;
    }
    private static void Number(Stream stream, uint value)
    {
        stream.WriteByte((byte)(value >> 24)); stream.WriteByte((byte)(value >> 16)); stream.WriteByte((byte)(value >> 8)); stream.WriteByte((byte)value);
    }
    private static void Chunk(Stream stream, string name, byte[] data)
    {
        byte[] type = Encoding.ASCII.GetBytes(name);
        byte[] check = new byte[type.Length + data.Length];
        Buffer.BlockCopy(type, 0, check, 0, 4); Buffer.BlockCopy(data, 0, check, 4, data.Length);
        Number(stream, (uint)data.Length); stream.Write(check, 0, check.Length); Number(stream, Crc(check));
    }
    private static byte[] Image(int width, int height)
    {
        byte[] raw = new byte[(width * 3 + 1) * height];
        byte[] compressed;
        using (MemoryStream output = new MemoryStream())
        {
            output.WriteByte(0x78); output.WriteByte(0x9c);
            using (DeflateStream deflate = new DeflateStream(output, CompressionMode.Compress, true)) deflate.Write(raw, 0, raw.Length);
            uint a = 1, b = 0;
            foreach (byte value in raw) { a = (a + value) % 65521; b = (b + a) % 65521; }
            Number(output, (b << 16) | a); compressed = output.ToArray();
        }
        using (MemoryStream output = new MemoryStream())
        using (MemoryStream header = new MemoryStream())
        {
            byte[] signature = { 137, 80, 78, 71, 13, 10, 26, 10 }; output.Write(signature, 0, signature.Length);
            Number(header, (uint)width); Number(header, (uint)height); header.WriteByte(8); header.WriteByte(2); header.WriteByte(0); header.WriteByte(0); header.WriteByte(0);
            Chunk(output, "IHDR", header.ToArray()); Chunk(output, "IDAT", compressed); Chunk(output, "IEND", new byte[0]);
            return output.ToArray();
        }
    }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf(" sha256=\"", StringComparison.Ordinal);
        int end = xml.IndexOf('"', start + 9);
        string unsigned = xml.Remove(start, end - start + 1);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(unsigned));
        StringBuilder digest = new StringBuilder();
        foreach (byte value in hash) digest.Append(value.ToString("x2", CultureInfo.InvariantCulture));
        return unsigned.Insert(start, " sha256=\"" + digest + "\"");
    }
    private static string B64(string text) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(text)); }
    private static void MainTests()
    {
        png = Image(640, 360);
        WorkshopMetadataInput[] good = { Good(Ids[0]), Good(Ids[1]), Good(Ids[2]) };
        WorkshopMetadataSnapshot baseline = new WorkshopMetadataSnapshot(good, 1, 30);
        Check(WorkshopMetadataValidator.Inspect(baseline).Passed, "baseline");
        string[] gates = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            string folders = "<loadFolders><v1.7><li>/</li>";
            for (int i = 0; i < gates.Length; i++) if ((mask & (1 << i)) != 0) folders += "<li IfModActive=\"Ludeon.RimWorld." + gates[i] + "\">Compat/" + gates[i] + "</li>";
            folders += "</v1.7></loadFolders>";
            foreach (string id in Ids) Inspection(id, About(id), folders, png, "English", "Japanese", true, "gate subset " + mask + " " + id);
        }
        foreach (string id in Ids)
        {
            string a = About(id);
            string[] badAbout = { a.Replace("<ModMetaData>", "<Other>").Replace("</ModMetaData>", "</Other>"), a.Replace("0.4.17", "0.4.18"), a.Replace("<name>Name</name>", "<name> </name>"), a.Replace("<author>Author</author>", ""), a.Replace("<li>1.7</li>", "<li>1.6</li>"), a.Replace("<description>Text</description>", ""), a.Replace("<packageId>" + id + "</packageId>", "<packageId>wrong</packageId>"), a.Replace("<supportedVersions>", "<supportedVersions><li>1.7</li>") };
            foreach (string bad in badAbout) Inspection(id, bad, RootFolder, png, "English", "Japanese", false, "about " + id);
            string badDep = id == Ids[0] ? a.Replace("</ModMetaData>", "<loadAfter><li>inheritance.core</li></loadAfter></ModMetaData>") : a.Replace("<loadAfter><li>inheritance.core</li></loadAfter>", "");
            Inspection(id, badDep, RootFolder, png, "English", "Japanese", false, "dependency " + id);
        }
        string[] badFolders = { "<bad/>", "<loadFolders/>", "<loadFolders><v1.6><li>/</li></v1.6></loadFolders>", "<loadFolders><v1.7><li>/</li><li>/</li></v1.7></loadFolders>", "<loadFolders><v1.7><li>Compat/Odyssey</li></v1.7></loadFolders>", "<loadFolders><v1.7><li>/</li><li IfModActive=\"Ludeon.RimWorld.Biotech\">Compat/Odyssey</li></v1.7></loadFolders>", "<loadFolders><v1.7><x>/</x></v1.7></loadFolders>", "<loadFolders><v1.7><li>/</li></v1.7><v1.7><li>/</li></v1.7></loadFolders>" };
        foreach (string folder in badFolders) Inspection(Ids[0], About(Ids[0]), folder, png, "English", "Japanese", false, "folder " + folder);
        byte[] corrupt = (byte[])png.Clone(); corrupt[corrupt.Length - 1] ^= 1;
        byte[][] badImages = { new byte[] { 1 }, corrupt, Image(639, 360), Image(640, 359) };
        foreach (byte[] image in badImages) Inspection(Ids[0], About(Ids[0]), RootFolder, image, "English", "Japanese", false, "preview");
        WorkshopMetadataInput scalar = Input(Ids[0], About(Ids[0]), RootFolder, png, "A\ud83d\ude00", "\u65e5\u672c");
        Check(scalar.EnglishDescriptionLength == 2 && scalar.JapaneseDescriptionLength == 2, "Unicode scalar counts");
        Check(WorkshopMetadataValidator.Inspect(new WorkshopMetadataSnapshot(new WorkshopMetadataInput[] { scalar, Good(Ids[1]), Good(Ids[2]) }, 2, 8)).Passed, "inclusive limits");
        Check(!WorkshopMetadataValidator.Inspect(new WorkshopMetadataSnapshot(good, 8, 8)).Passed, "below min");
        Check(!WorkshopMetadataValidator.Inspect(new WorkshopMetadataSnapshot(good, 1, 7)).Passed, "above max");
        byte[] original = (byte[])png.Clone(); WorkshopMetadataInput immutable = Input(Ids[0], About(Ids[0]), RootFolder, original, "a", "b");
        original[0] = 0; byte[] returned = immutable.Preview; returned[1] = 0;
        Check(immutable.Preview[0] == 137 && immutable.Preview[1] == 80, "defensive copies");
        Reject(delegate { Input(null, About(Ids[0]), RootFolder, png, "a", "b"); }, "null id");
        Reject(delegate { Input("", About(Ids[0]), RootFolder, png, "a", "b"); }, "empty id");
        Reject(delegate { Input("unknown", About(Ids[0]), RootFolder, png, "a", "b"); }, "unknown id");
        Reject(delegate { Input(Ids[0], null, RootFolder, png, "a", "b"); }, "null about");
        Reject(delegate { Input(Ids[0], " ", RootFolder, png, "a", "b"); }, "empty about");
        Reject(delegate { Input(Ids[0], About(Ids[0]), null, png, "a", "b"); }, "null folders");
        Reject(delegate { Input(Ids[0], About(Ids[0]), "", png, "a", "b"); }, "empty folders");
        Reject(delegate { Input(Ids[0], About(Ids[0]), RootFolder, null, "a", "b"); }, "null preview");
        Reject(delegate { Input(Ids[0], About(Ids[0]), RootFolder, new byte[0], "a", "b"); }, "empty preview");
        Reject(delegate { Input(Ids[0], About(Ids[0]), RootFolder, new byte[16 * 1024 * 1024 + 1], "a", "b"); }, "oversize preview");
        Reject(delegate { Input(Ids[0], About(Ids[0]), RootFolder, png, null, "b"); }, "null English");
        Reject(delegate { Input(Ids[0], About(Ids[0]), RootFolder, png, "a", ""); }, "empty Japanese");
        Reject(delegate { Input(Ids[0], About(Ids[0]), RootFolder, png, new string('a', 1000001), "b"); }, "oversize text");
        Reject(delegate { Input(Ids[0], About(Ids[0]), RootFolder, png, "\ud800", "b"); }, "invalid Unicode");
        string excluded = "Anom" + "aly";
        Reject(delegate { Input(Ids[0], About(Ids[0]), RootFolder, png, excluded, "b"); }, "excluded description");
        Reject(delegate { Input(Ids[0], About(Ids[0]).Replace("Name", "Anom&#97;ly"), RootFolder, png, "a", "b"); }, "excluded escaped XML");
        Reject(delegate { Input(Ids[0], About(Ids[0]), RootFolder.Replace("/</li>", "Anom<![CDATA[aly]]></li>"), png, "a", "b"); }, "excluded split XML");
        Reject(delegate { new WorkshopMetadataSnapshot(null, 1, 2); }, "null inputs");
        Reject(delegate { new WorkshopMetadataSnapshot(new WorkshopMetadataInput[] { good[0], null, good[2] }, 1, 2); }, "null item");
        Reject(delegate { new WorkshopMetadataSnapshot(new WorkshopMetadataInput[] { good[0], good[0], good[2] }, 1, 2); }, "duplicate");
        Reject(delegate { new WorkshopMetadataSnapshot(new WorkshopMetadataInput[] { good[0], good[1] }, 1, 2); }, "missing package");
        Reject(delegate { new WorkshopMetadataSnapshot(good, 0, 2); }, "minimum zero");
        Reject(delegate { new WorkshopMetadataSnapshot(good, 3, 2); }, "reversed limits");
        Reject(delegate { new WorkshopMetadataSnapshot(good, 1, 1000001); }, "maximum too large");
        Reject(delegate { WorkshopMetadataValidator.Inspect(null); }, "null inspect");
        Reject(delegate { WorkshopMetadataXml.Write(null); }, "null write");
        Reject(delegate { WorkshopMetadataXml.Read(null); }, "null read");
        Reject(delegate { WorkshopMetadataXml.Read(""); }, "empty read");
        string xml = WorkshopMetadataXml.Write(baseline);
        WorkshopMetadataSnapshot round = WorkshopMetadataXml.Read(xml);
        Check(WorkshopMetadataXml.Write(round) == xml, "exact XML round trip");
        Check(round.Packages.Count == 3 && round.Packages[0].PackageId == Ids[2] && round.Packages[1].PackageId == Ids[0] && round.Packages[2].PackageId == Ids[1], "canonical sorting");
        foreach (WorkshopMetadataInput item in round.Packages)
        {
            Check(item.AboutXml == About(item.PackageId) && item.LoadFoldersXml == RootFolder && item.EnglishDescription == "English" && item.JapaneseDescription == "Japanese", "round trip fields " + item.PackageId);
            Check(Convert.ToBase64String(item.Preview) == Convert.ToBase64String(png), "round trip preview " + item.PackageId);
        }
        Reject(delegate { WorkshopMetadataXml.Read(xml.Replace("min=\"1\"", "min=\"2\"")); }, "digest mismatch");
        Reject(delegate { WorkshopMetadataXml.Read("<!DOCTYPE workshopMetadata [<!ENTITY x 'x'>]>" + xml); }, "snapshot DTD");
        Reject(delegate { Input(Ids[0], "<!DOCTYPE x [<!ENTITY x 'x'>]><ModMetaData>&x;</ModMetaData>", RootFolder, png, "a", "b"); }, "about DTD");
        Reject(delegate { Input(Ids[0], About(Ids[0]), "<!DOCTYPE loadFolders><loadFolders/>", png, "a", "b"); }, "folders DTD");
        string[] mutations = {
            xml.Replace("min=\"1\"", "min=\"0\""), xml.Replace("max=\"30\"", "max=\"0\""),
            xml.Replace("min=\"1\"", "min=\"01\""), xml.Replace("<workshopMetadata ", "<workshopMetadata extra=\"x\" "),
            xml.Replace("id=\"inheritance.colony\"", "id=\"unknown\""), xml.Replace("id=\"inheritance.colony\"", "id=\"inheritance.core\""),
            xml.Replace("<about>", "<about extra=\"x\">"), xml.Replace("<english>", "<unexpected>").Replace("</english>", "</unexpected>"),
            xml.Replace("<english>", "<english><nested/>").Replace("<japanese>", "<japanese extra=\"x\">"),
            xml.Replace(B64("English"), B64(excluded)), xml.Replace(B64(RootFolder), B64("<!DOCTYPE loadFolders><loadFolders/>")),
            xml.Replace("<preview>", "<preview>!")
        };
        for (int i = 0; i < mutations.Length; i++)
        {
            string altered = Rehash(mutations[i]);
            Check(altered != xml, "mutation differs " + i);
            Reject(delegate { WorkshopMetadataXml.Read(altered); }, "rehashed invalid mutation " + i);
        }
        string validEdit = Rehash(xml.Replace(B64("English"), B64("Changed")));
        Check(WorkshopMetadataXml.Write(WorkshopMetadataXml.Read(validEdit)) == validEdit, "valid rehashed edit accepted");
    }
    public static int Main()
    {
        try { MainTests(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
