using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class ArtSpriteAtlasPivotValidationModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static ArtSpriteAtlasPivotEntry E(string id, string group, string category, string dlc, int w, int h, int l, int r, int b, int t, decimal x, decimal y)
    { return new ArtSpriteAtlasPivotEntry(id, group, category, dlc, w, h, l, r, b, t, x, y); }
    static ArtSpriteAtlasPivotEntry Basic(string id) { return E(id, "g", "Head", "Royalty", 10, 12, 1, 2, 3, 4, 5, 6); }
    static string Hash(string s) { using (SHA256 h = SHA256.Create()) { byte[] bytes = h.ComputeHash(Encoding.UTF8.GetBytes(s)); StringBuilder b = new StringBuilder(); foreach (byte x in bytes) b.Append(x.ToString("x2")); return b.ToString(); } }
    static void Main()
    {
        string[] cats = { "Head", "Body", "Hair", "Apparel", "Reduction Swarm" };
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        foreach (string c in cats) foreach (string d in dlcs) { ArtSpriteAtlasPivotEntry e = E("x", "g", c, d, 1, 1, 0, 0, 0, 0, 0, 1); Check(e.Category == c && e.Dlc == d && e.PivotY == 1, c + d); }
        ArtSpriteAtlasPivotEntry edge = E("edge", "g", "Head", "Royalty", int.MaxValue, int.MaxValue, int.MaxValue - 1, 0, 0, int.MaxValue - 1, int.MaxValue, 0);
        Check(edge.Width == int.MaxValue && edge.PivotX == int.MaxValue, "maximum boundary");
        Reject(delegate { E(null, "g", "Head", "Royalty", 1,1,0,0,0,0,0,0); }, "null id");
        Reject(delegate { E("", "g", "Head", "Royalty", 1,1,0,0,0,0,0,0); }, "empty id");
        Reject(delegate { E("x", " g", "Head", "Royalty", 1,1,0,0,0,0,0,0); }, "untrimmed group");
        Reject(delegate { E("x\u0001", "g", "Head", "Royalty", 1,1,0,0,0,0,0,0); }, "invalid XML character");
        Reject(delegate { E("x", "g", "head", "Royalty", 1,1,0,0,0,0,0,0); }, "category");
        foreach (string d in new string[] { "Anomaly", "Core", "", "royalty" }) Reject(delegate { E("x", "g", "Head", d, 1,1,0,0,0,0,0,0); }, "unsupported DLC " + d);
        int[][] bad = { new int[]{0,1,0,0,0,0}, new int[]{1,0,0,0,0,0}, new int[]{1,1,-1,0,0,0}, new int[]{1,1,0,-1,0,0}, new int[]{1,1,0,0,-1,0}, new int[]{1,1,0,0,0,-1}, new int[]{2,1,1,1,0,0}, new int[]{1,2,0,0,1,1}, new int[]{int.MaxValue,1,int.MaxValue,int.MaxValue,0,0} };
        foreach (int[] a in bad) Reject(delegate { E("x","g","Head","Royalty",a[0],a[1],a[2],a[3],a[4],a[5],0,0); }, "dimensions");
        Reject(delegate { E("x","g","Head","Royalty",1,1,0,0,0,0,-1,0); }, "negative pivot x");
        Reject(delegate { E("x","g","Head","Royalty",1,1,0,0,0,0,0,2); }, "pivot y over");
        Reject(delegate { E("x","g","Head","Royalty",1,1,0,0,0,0,2,0); }, "pivot x over");
        Reject(delegate { E("x","g","Head","Royalty",1,1,0,0,0,0,0,-1); }, "negative pivot y");
        Reject(delegate { new ArtSpriteAtlasPivotValidationModel(null); }, "null source");
        Reject(delegate { new ArtSpriteAtlasPivotValidationModel(new ArtSpriteAtlasPivotEntry[0]); }, "empty source");
        Reject(delegate { new ArtSpriteAtlasPivotValidationModel(new ArtSpriteAtlasPivotEntry[] { null }); }, "null entry");
        Reject(delegate { new ArtSpriteAtlasPivotValidationModel(new ArtSpriteAtlasPivotEntry[] { Basic("x"), Basic("x") }); }, "duplicate");
        ArtSpriteAtlasPivotValidationModel model = new ArtSpriteAtlasPivotValidationModel(new ArtSpriteAtlasPivotEntry[] { Basic("z"), Basic("a"), E("other","other","Hair","Odyssey",1,1,0,0,0,0,1,1) });
        Check(model.Entries[0].Id == "a" && model.Entries[2].Id == "z", "ordinal sorting");
        Check(model.Validate().Count == 0, "matching groups");
        ArtSpriteAtlasPivotValidationModel mismatch = new ArtSpriteAtlasPivotValidationModel(new ArtSpriteAtlasPivotEntry[] { Basic("a"), E("b","g","Body","Biotech",11,12,2,2,3,4,6,6) });
        Check(mismatch.Validate().Count == 3, "three mismatch types");
        string xml = model.ToXml(); string digest = model.Digest();
        ArtSpriteAtlasPivotValidationModel round = ArtSpriteAtlasPivotValidationModel.FromXml(xml, digest);
        Check(round.ToXml() == xml && round.Digest() == digest, "exact XML round trip");
        for (int i = 0; i < model.Entries.Count; i++) { ArtSpriteAtlasPivotEntry a = model.Entries[i], b = round.Entries[i]; Check(a.Id == b.Id && a.Group == b.Group && a.Category == b.Category && a.Dlc == b.Dlc && a.Width == b.Width && a.Height == b.Height && a.Left == b.Left && a.Right == b.Right && a.Bottom == b.Bottom && a.Top == b.Top && a.PivotX == b.PivotX && a.PivotY == b.PivotY, "all fields " + i); }
        Reject(delegate { ArtSpriteAtlasPivotValidationModel.FromXml(xml, new string('0', 64)); }, "wrong digest");
        Reject(delegate { ArtSpriteAtlasPivotValidationModel.FromXml(null, digest); }, "null xml");
        Reject(delegate { ArtSpriteAtlasPivotValidationModel.FromXml(xml, null); }, "null digest");
        Reject(delegate { ArtSpriteAtlasPivotValidationModel.FromXml(xml, "bad"); }, "short digest");
        string[] mutants = { xml.Replace("version=\"1\"", "version=\"2\""), xml.Replace("<spriteAtlas ", "<spriteAtlas extra=\"x\" "), xml.Replace("category=\"Head\"", "category=\"Invalid\""), xml.Replace("dlc=\"Royalty\"", "dlc=\"Anomaly\""), xml.Replace("width=\"10\"", "width=\"0\""), xml.Replace("left=\"1\"", "left=\"-1\""), xml.Replace("pivotX=\"5\"", "pivotX=\"11\""), xml.Replace("id=\"a\"", "unknown=\"a\""), xml.Replace("<sprite ", "<sprite extra=\"x\" "), xml.Replace("<sprite ", "<wrong "), xml.Replace(" />", "><child /></sprite>"), xml.Replace("</spriteAtlas>", "<extra /></spriteAtlas>"), xml.Replace("id=\"z\"", "id=\"a\"") };
        foreach (string mutant in mutants) { Check(mutant != xml, "mutation applied"); Reject(delegate { ArtSpriteAtlasPivotValidationModel.FromXml(mutant, Hash(mutant)); }, "rehashed invalid mutation"); }
        string dtd = "<!DOCTYPE spriteAtlas [<!ENTITY x 'evil'>]>" + xml;
        Reject(delegate { ArtSpriteAtlasPivotValidationModel.FromXml(dtd, Hash(dtd)); }, "DTD");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        if (failed != 0) throw new Exception("Tests failed");
    }
}
