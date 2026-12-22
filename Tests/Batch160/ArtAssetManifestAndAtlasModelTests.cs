using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

internal static class ArtAssetManifestAndAtlasModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string HashA = new string('A', 64);
    private static readonly string HashB = new string('B', 64);

    private static void Check(bool condition, string name)
    {
        if (condition) { passed++; }
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject(Action action, string name)
    {
        try { action(); failed++; Console.WriteLine("FAIL: accepted " + name); }
        catch (ArgumentException) { passed++; }
        catch (FormatException) { passed++; }
        catch (System.Xml.XmlException) { passed++; }
        catch (NotSupportedException) { passed++; }
        catch (Exception e) { failed++; Console.WriteLine("FAIL: " + name + " unexpected " + e.GetType().FullName); }
    }

    private static ArtAtlasObservation Observation(ArtAtlasSpec spec)
    {
        return new ArtAtlasObservation(spec.Path, spec.Reference, spec.Width, spec.Height, true, spec.RequireTransparentPixel ? 1 : 0, HashA);
    }

    private static List<ArtAtlasObservation> ValidItems()
    {
        List<ArtAtlasObservation> items = new List<ArtAtlasObservation>();
        foreach (ArtAtlasSpec spec in ArtAssetManifestAndAtlasModel.CreateCatalog()) items.Add(Observation(spec));
        return items;
    }

    private static string Digest(string value)
    {
        using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "");
    }

    private static string Redigest(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</ArtAtlas>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        return "<ArtAtlas version=\"1\" sha256=\"" + Digest(payload) + "\">" + payload + "</ArtAtlas>";
    }

    private static string ChangeFirst(string value, string oldValue, string newValue)
    {
        int i = value.IndexOf(oldValue, StringComparison.Ordinal);
        if (i < 0) throw new InvalidOperationException("Mutation target missing: " + oldValue);
        return value.Substring(0, i) + newValue + value.Substring(i + oldValue.Length);
    }

    private static void MainTests()
    {
        IList<ArtAtlasSpec> specs = ArtAssetManifestAndAtlasModel.CreateCatalog();
        Dictionary<string, int> counts = new Dictionary<string, int>();
        HashSet<string> paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (ArtAtlasSpec spec in specs)
        {
            Check(paths.Add(spec.Path), "unique path " + spec.Path);
            if (!counts.ContainsKey(spec.Category)) counts.Add(spec.Category, 0);
            counts[spec.Category]++;
            Check(spec.Path.EndsWith(".png", StringComparison.Ordinal), "PNG path " + spec.Path);
            Check(spec.Width > 0 && spec.Height > 0, "positive dimensions " + spec.Path);
        }
        Check(specs.Count == 143, "catalog count");
        Check(counts.Count == 6, "category count");
        Check(counts["Item"] == 60, "items");
        Check(counts["Body"] == 36, "bodies");
        Check(counts["Head"] == 36, "heads");
        Check(counts["Icon"] == 6, "icons");
        Check(counts["Storyteller"] == 2, "storytellers");
        Check(counts["Preview"] == 3, "previews");
        IList<string> hair = ArtAssetManifestAndAtlasModel.FutureHairSheets();
        Check(hair.Count == 9, "hair count");
        for (int i = 0; i < hair.Count; i++) Check(hair[i] == "Art/HairSheets/H" + (i + 1).ToString("00", System.Globalization.CultureInfo.InvariantCulture) + ".png", "hair sequence");
        IList<string> swarm = ArtAssetManifestAndAtlasModel.FutureSwarmArtKeys();
        string[] swarmNames = { "Glider", "Ingester", "MembraneShield", "PressureShooter", "CoagulatedShell", "Carrier", "GreatReductionBed" };
        Check(swarm.Count == swarmNames.Length, "swarm count");
        for (int i = 0; i < swarmNames.Length; i++) Check(swarm[i] == "ReductionSwarm/" + swarmNames[i], "swarm key");

        List<ArtAtlasObservation> items = ValidItems();
        ArtAtlasSnapshot snapshot = new ArtAtlasSnapshot(items);
        string xml = ArtAtlasSnapshotXml.Serialize(snapshot);
        ArtAtlasSnapshot restored = ArtAtlasSnapshotXml.Deserialize(xml);
        Check(restored.Observations.Count == items.Count, "round trip count");
        Check(ArtAtlasSnapshotXml.Serialize(restored) == xml, "round trip exact XML");
        for (int i = 0; i < items.Count; i++)
        {
            ArtAtlasObservation a = items[i]; ArtAtlasObservation b = restored.Observations[i];
            Check(a.Path == b.Path && a.Reference == b.Reference && a.Width == b.Width && a.Height == b.Height && a.HasAlphaChannel == b.HasAlphaChannel && a.TransparentPixels == b.TransparentPixels && a.ContentSha256 == b.ContentSha256, "round trip fields " + i);
        }
        items.Reverse();
        Check(ArtAtlasSnapshotXml.Serialize(new ArtAtlasSnapshot(items)) == xml, "input order canonicalized");
        items.Clear();
        Check(snapshot.Observations.Count == 143, "snapshot copies input");
        Reject(delegate { ((IList<ArtAtlasObservation>)snapshot.Observations).Add(Observation(specs[0])); }, "read-only snapshot");

        Check(new ArtAtlasObservation("p", "r", 1, 1, true, 1, HashA).TransparentPixels == 1, "minimum dimension and maximum pixels");
        Check(new ArtAtlasObservation("p", "r", 16384, 16384, true, 268435456, HashA).Width == 16384, "maximum dimensions and pixels");
        Check(new ArtAtlasObservation("p", "r", 1, 1, false, 0, HashA).TransparentPixels == 0, "no alpha zero pixels");
        string forbidden = "Ano" + "maly";
        Reject(delegate { new ArtAtlasObservation(null, "r", 1, 1, true, 0, HashA); }, "null path");
        Reject(delegate { new ArtAtlasObservation("", "r", 1, 1, true, 0, HashA); }, "empty path");
        Reject(delegate { new ArtAtlasObservation(" p", "r", 1, 1, true, 0, HashA); }, "whitespace path");
        Reject(delegate { new ArtAtlasObservation("p", null, 1, 1, true, 0, HashA); }, "null reference");
        Reject(delegate { new ArtAtlasObservation("p", "", 1, 1, true, 0, HashA); }, "empty reference");
        Reject(delegate { new ArtAtlasObservation(forbidden, "r", 1, 1, true, 0, HashA); }, "excluded DLC in path");
        Reject(delegate { new ArtAtlasObservation("p", forbidden.ToLowerInvariant(), 1, 1, true, 0, HashA); }, "excluded DLC in reference");
        Reject(delegate { new ArtAtlasObservation("p", "r", 0, 1, true, 0, HashA); }, "width below range");
        Reject(delegate { new ArtAtlasObservation("p", "r", 16385, 1, true, 0, HashA); }, "width above range");
        Reject(delegate { new ArtAtlasObservation("p", "r", 1, 0, true, 0, HashA); }, "height below range");
        Reject(delegate { new ArtAtlasObservation("p", "r", 1, 16385, true, 0, HashA); }, "height above range");
        Reject(delegate { new ArtAtlasObservation("p", "r", 1, 1, true, -1, HashA); }, "negative transparent pixels");
        Reject(delegate { new ArtAtlasObservation("p", "r", 1, 1, true, 2, HashA); }, "too many transparent pixels");
        Reject(delegate { new ArtAtlasObservation("p", "r", 1, 1, false, 1, HashA); }, "pixels without alpha");
        Reject(delegate { new ArtAtlasObservation("p", "r", 1, 1, true, 0, null); }, "null hash");
        Reject(delegate { new ArtAtlasObservation("p", "r", 1, 1, true, 0, ""); }, "empty hash");
        Reject(delegate { new ArtAtlasObservation("p", "r", 1, 1, true, 0, new string('a', 64)); }, "lowercase hash");
        Reject(delegate { new ArtAtlasObservation("p", "r", 1, 1, true, 0, new string('G', 64)); }, "nonhex hash");
        Reject(delegate { new ArtAtlasObservation("p", "r", 1, 1, true, 0, new string('A', 63)); }, "short hash");
        Reject(delegate { new ArtAtlasSnapshot(null); }, "null snapshot input");
        Reject(delegate { new ArtAtlasSnapshot(new List<ArtAtlasObservation>()); }, "empty snapshot input");
        Reject(delegate { List<ArtAtlasObservation> x = ValidItems(); x.Add(null); new ArtAtlasSnapshot(x); }, "null observation");
        Reject(delegate { List<ArtAtlasObservation> x = ValidItems(); x.Add(x[0]); new ArtAtlasSnapshot(x); }, "duplicate observation");
        Reject(delegate { List<ArtAtlasObservation> x = ValidItems(); x.RemoveAt(0); new ArtAtlasSnapshot(x); }, "missing observation");
        Reject(delegate { List<ArtAtlasObservation> x = ValidItems(); x[0] = new ArtAtlasObservation("unknown.png", "r", 1, 1, true, 0, HashA); new ArtAtlasSnapshot(x); }, "unknown path");
        Reject(delegate { List<ArtAtlasObservation> x = ValidItems(); ArtAtlasSpec s = specs[0]; x[0] = new ArtAtlasObservation(s.Path, "wrong", s.Width, s.Height, true, 1, HashA); new ArtAtlasSnapshot(x); }, "wrong reference");
        Reject(delegate { List<ArtAtlasObservation> x = ValidItems(); ArtAtlasSpec s = specs[0]; x[0] = new ArtAtlasObservation(s.Path, s.Reference, s.Width - 1, s.Height, true, 1, HashA); new ArtAtlasSnapshot(x); }, "wrong dimensions");
        Reject(delegate { List<ArtAtlasObservation> x = ValidItems(); ArtAtlasSpec s = specs[0]; x[0] = new ArtAtlasObservation(s.Path, s.Reference, s.Width, s.Height, false, 0, HashA); new ArtAtlasSnapshot(x); }, "missing alpha");
        Reject(delegate { List<ArtAtlasObservation> x = ValidItems(); ArtAtlasSpec s = specs[0]; x[0] = new ArtAtlasObservation(s.Path, s.Reference, s.Width, s.Height, true, 0, HashA); new ArtAtlasSnapshot(x); }, "missing transparency");
        Reject(delegate { ArtAtlasSnapshotXml.Serialize(null); }, "null serialization");
        Reject(delegate { ArtAtlasSnapshotXml.Deserialize(null); }, "null XML");
        Reject(delegate { ArtAtlasSnapshotXml.Deserialize(""); }, "empty XML");
        Reject(delegate { ArtAtlasSnapshotXml.Deserialize("<!DOCTYPE ArtAtlas [<!ENTITY x 'x'>]>" + xml); }, "DTD injection");
        Reject(delegate { ArtAtlasSnapshotXml.Deserialize(ChangeFirst(xml, "sha256=\"", "unexpected=\"")); }, "root attribute mutation");
        Reject(delegate { ArtAtlasSnapshotXml.Deserialize(ChangeFirst(xml, "version=\"1\"", "version=\"2\"")); }, "root version mutation");
        Reject(delegate { ArtAtlasSnapshotXml.Deserialize(ChangeFirst(xml, HashA, HashB)); }, "digest mismatch");
        Reject(delegate { ArtAtlasSnapshotXml.Deserialize(Redigest(ChangeFirst(xml, "width=\"256\"", "width=\"255\""))); }, "redigested width mutation");
        Reject(delegate { ArtAtlasSnapshotXml.Deserialize(Redigest(ChangeFirst(xml, "height=\"256\"", "height=\"0256\""))); }, "redigested noncanonical number");
        Reject(delegate { ArtAtlasSnapshotXml.Deserialize(Redigest(ChangeFirst(xml, "alpha=\"true\"", "alpha=\"false\""))); }, "redigested alpha mutation");
        Reject(delegate { ArtAtlasSnapshotXml.Deserialize(Redigest(ChangeFirst(xml, "transparent=\"1\"", "transparent=\"0\""))); }, "redigested transparency mutation");
        Reject(delegate { ArtAtlasSnapshotXml.Deserialize(Redigest(ChangeFirst(xml, "reference=\"", "reference=\"wrong"))); }, "redigested reference mutation");
        Reject(delegate { ArtAtlasSnapshotXml.Deserialize(Redigest(ChangeFirst(xml, "path=\"", "path=\"wrong"))); }, "redigested path mutation");
        Reject(delegate { ArtAtlasSnapshotXml.Deserialize(Redigest(ChangeFirst(xml, "<Asset ", "<Unknown "))); }, "redigested element mutation");
        Reject(delegate { ArtAtlasSnapshotXml.Deserialize(Redigest(ChangeFirst(xml, "<Asset ", "<Asset extra=\"x\" "))); }, "redigested extra attribute");
        Reject(delegate { ArtAtlasSnapshotXml.Deserialize(Redigest(ChangeFirst(xml, "<Asset ", "<Asset><Child /></Asset><Asset "))); }, "redigested extra element");
        Reject(delegate { ArtAtlasSnapshotXml.Deserialize(Redigest(ChangeFirst(xml, "path=\"", "path=\"" + forbidden))); }, "redigested forbidden text");
    }

    public static int Main()
    {
        try { MainTests(); }
        catch (Exception e) { failed++; Console.WriteLine("FAIL: uncaught " + e); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
