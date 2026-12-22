using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class OdysseyGravshipAndOrbitalRelayContractModelTests
{
    private static int passed, failed;
    private static void Check(bool value, string name)
    {
        if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (System.Xml.XmlException) { Check(true, name); }
    }
    private static string Sign(string xml)
    {
        int start = xml.IndexOf(" digest=\"", StringComparison.Ordinal);
        int end = xml.IndexOf('"', start + 9);
        string unsigned = xml.Remove(start, end - start + 1);
        using (SHA256 hash = SHA256.Create())
        {
            byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(unsigned));
            StringBuilder b = new StringBuilder();
            foreach (byte x in bytes) b.Append(x.ToString("x2"));
            return unsigned.Insert(start, " digest=\"" + b.ToString() + "\"");
        }
    }
    private static void BadXml(string xml, string name)
    {
        Reject(delegate { OdysseyGravshipAndOrbitalRelayContractModel.FromXml(xml); }, name);
    }
    public static int Main()
    {
        string[] packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> enabled = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) enabled.Add(packs[i]);
            List<GravshipDiscovery> entries = new List<GravshipDiscovery>();
            entries.Add(new GravshipDiscovery("z", GravshipDiscoveryKind.AncientRuin, 0));
            entries.Add(new GravshipDiscovery("a", GravshipDiscoveryKind.AlternativeTechnology, Int32.MaxValue));
            if ((mask & 8) != 0) entries.Add(new GravshipDiscovery("m", GravshipDiscoveryKind.RelayScan, 1));
            OdysseyGravshipAndOrbitalRelayContractModel model = new OdysseyGravshipAndOrbitalRelayContractModel(enabled, entries);
            Check(model.OrbitalRelayAvailable == ((mask & 8) != 0), "relay " + mask);
            Check(model.SurveyMethod == (((mask & 8) != 0) ? "Orbital" : "Ground"), "survey " + mask);
            Check(model.AlternativeTechnologyAvailable, "alternative " + mask);
            Check(model.Dlcs.Count == enabled.Count, "DLC count " + mask);
            Check(model.Discoveries[0].Id == "a", "sorted " + mask);
            string xml = model.ToXml();
            OdysseyGravshipAndOrbitalRelayContractModel copy = OdysseyGravshipAndOrbitalRelayContractModel.FromXml(xml);
            Check(copy.ToXml() == xml, "XML round trip " + mask);
            Check(copy.Digest == model.Digest && copy.Digest.Length == 64, "digest " + mask);
            Check(copy.Discoveries.Count == entries.Count, "entry count " + mask);
            for (int i = 0; i < model.Discoveries.Count; i++)
                Check(copy.Discoveries[i].Id == model.Discoveries[i].Id && copy.Discoveries[i].Kind == model.Discoveries[i].Kind && copy.Discoveries[i].Tick == model.Discoveries[i].Tick, "entry fields " + mask);
            for (int i = 0; i < model.Dlcs.Count; i++) Check(copy.Dlcs[i] == model.Dlcs[i], "DLC fields " + mask);
        }
        GravshipDiscovery good = new GravshipDiscovery("A-z_09.", GravshipDiscoveryKind.RelayScan, 0);
        Check(new GravshipDiscovery(new string('x', 128), GravshipDiscoveryKind.AncientRuin, Int32.MaxValue).Id.Length == 128, "id boundary");
        Reject(delegate { new GravshipDiscovery(null, GravshipDiscoveryKind.RelayScan, 0); }, "null id");
        foreach (string id in new string[] { "", new string('x', 129), "a b", "a/", "é" })
            Reject(delegate { new GravshipDiscovery(id, GravshipDiscoveryKind.RelayScan, 0); }, "invalid id");
        Reject(delegate { new GravshipDiscovery("a", (GravshipDiscoveryKind)99, 0); }, "invalid kind");
        Reject(delegate { new GravshipDiscovery("a", GravshipDiscoveryKind.RelayScan, -1); }, "negative tick");
        Reject(delegate { new OdysseyGravshipAndOrbitalRelayContractModel(null, new GravshipDiscovery[0]); }, "null packs");
        Reject(delegate { new OdysseyGravshipAndOrbitalRelayContractModel(packs, null); }, "null entries");
        foreach (string pack in new string[] { null, "Anomaly", "odyssey", "", "Other" })
            Reject(delegate { new OdysseyGravshipAndOrbitalRelayContractModel(new string[] { pack }, new GravshipDiscovery[0]); }, "invalid DLC");
        Reject(delegate { new OdysseyGravshipAndOrbitalRelayContractModel(new string[] { "Odyssey", "Odyssey" }, new GravshipDiscovery[0]); }, "duplicate DLC");
        Reject(delegate { new OdysseyGravshipAndOrbitalRelayContractModel(packs, new GravshipDiscovery[] { null }); }, "null entry");
        Reject(delegate { new OdysseyGravshipAndOrbitalRelayContractModel(packs, new GravshipDiscovery[] { good, good }); }, "duplicate id");
        Reject(delegate { new OdysseyGravshipAndOrbitalRelayContractModel(new string[0], new GravshipDiscovery[] { good }); }, "relay without Odyssey");
        OdysseyGravshipAndOrbitalRelayContractModel original = new OdysseyGravshipAndOrbitalRelayContractModel(packs, new GravshipDiscovery[0]);
        OdysseyGravshipAndOrbitalRelayContractModel added = original.RecordDiscovery(good);
        Check(original.Discoveries.Count == 0 && added.Discoveries.Count == 1, "immutable record");
        Reject(delegate { original.RecordDiscovery(null); }, "null record");
        Reject(delegate { added.RecordDiscovery(good); }, "duplicate record");
        string valid = added.ToXml();
        BadXml(null, "null XML");
        BadXml(valid.Replace("tick=\"0\"", "tick=\"1\""), "stale digest");
        BadXml(valid.Replace("digest=\"", "digest=\"0"), "invalid digest");
        BadXml(Sign(valid.Replace("name=\"Odyssey\"", "name=\"Anomaly\"")), "signed unsupported DLC");
        BadXml(Sign(valid.Replace("tick=\"0\"", "tick=\"-1\"")), "signed negative tick");
        BadXml(Sign(valid.Replace("tick=\"0\"", "tick=\"00\"")), "signed noncanonical tick");
        BadXml(Sign(valid.Replace("kind=\"RelayScan\"", "kind=\"99\"")), "signed invalid kind");
        BadXml(Sign(valid.Replace("version=\"9\"", "version=\"8\"")), "signed version");
        BadXml(Sign(valid.Replace("<discovery ", "<discovery extra=\"x\" ")), "signed extra attribute");
        BadXml(Sign(valid.Replace("name=\"Odyssey\"", "name=\"Royalty\"")), "signed duplicate DLC");
        BadXml("<!DOCTYPE gravshipContract [<!ENTITY x 'x'>]>" + valid, "DTD");
        BadXml("<!DOCTYPE gravshipContract SYSTEM 'file:///missing'>" + valid, "external DTD");
        Check(OdysseyGravshipAndOrbitalRelayContractModel.FromXml(Sign(valid.Replace("tick=\"0\"", "tick=\"1\""))).Discoveries[0].Tick == 1, "recomputed valid content accepted");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
