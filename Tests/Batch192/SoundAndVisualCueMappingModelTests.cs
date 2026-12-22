using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.IO;
using Inheritance.Core;

public static class SoundAndVisualCueMappingModelTests
{
    private static int passed;
    private static int failed;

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
        catch (InvalidOperationException) { Check(true, name); }
        catch (NotSupportedException) { Check(true, name); }
    }

    private static List<CueMapping> Mappings()
    {
        List<CueMapping> result = new List<CueMapping>();
        for (int i = 4; i >= 0; i--)
            result.Add(new CueMapping((CueEvent)i, "sound/main", "sound/base", "icon/main", "icon/base"));
        return result;
    }

    private static List<CueAsset> Inventory(CuePack pack, bool available, bool includePrimary)
    {
        List<CueAsset> result = new List<CueAsset>();
        result.Add(new CueAsset(CueAssetKind.Icon, "icon/base", CuePack.Core, true));
        result.Add(new CueAsset(CueAssetKind.Sound, "sound/base", CuePack.Core, true));
        if (includePrimary)
        {
            result.Add(new CueAsset(CueAssetKind.Icon, "icon/main", pack, available));
            result.Add(new CueAsset(CueAssetKind.Sound, "sound/main", pack, available));
        }
        return result;
    }

    private static List<CuePack> Packs(int mask)
    {
        List<CuePack> result = new List<CuePack>();
        for (int i = 4; i >= 1; i--) if ((mask & (1 << (i - 1))) != 0) result.Add((CuePack)i);
        return result;
    }

    private static SoundAndVisualCueMappingModel Model(int mask, CuePack pack, bool available, bool includePrimary)
    { return new SoundAndVisualCueMappingModel(Packs(mask), Inventory(pack, available, includePrimary), Mappings()); }

    private static string Hash(string input)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
            StringBuilder text = new StringBuilder();
            foreach (byte b in hash) text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return text.ToString();
        }
    }

    private static XmlDocument Load(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument();
        doc.XmlResolver = null;
        doc.PreserveWhitespace = true;
        using (StringReader input = new StringReader(xml))
        using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
        return doc;
    }

    private static string Rehash(XmlDocument doc)
    {
        doc.DocumentElement.RemoveAttribute("sha256");
        string digest = Hash(doc.OuterXml);
        doc.DocumentElement.SetAttribute("sha256", digest);
        return doc.OuterXml;
    }

    private static void Mutation(string original, string name, Action<XmlDocument> mutate)
    {
        XmlDocument doc = Load(original);
        mutate(doc);
        string changed = Rehash(doc);
        Check(changed != original, name + " changed");
        Reject(delegate { CueMappingXmlCodec.Deserialize(changed); }, name + " rejected");
    }

    private static void NormalCases()
    {
        for (int mask = 0; mask < 16; mask++)
        for (int packNumber = 0; packNumber <= 4; packNumber++)
        for (int state = 0; state < 3; state++)
        {
            CuePack pack = (CuePack)packNumber;
            SoundAndVisualCueMappingModel model = Model(mask, pack, state == 2, state != 0);
            bool usePrimary = state == 2 && (packNumber == 0 || (mask & (1 << (packNumber - 1))) != 0);
            for (int e = 0; e < 5; e++)
            for (int k = 0; k < 2; k++)
            {
                CueResolution resolution = model.Resolve((CueEvent)e, (CueAssetKind)k);
                string prefix = k == 0 ? "sound/" : "icon/";
                Check(resolution.Id == prefix + (usePrimary ? "main" : "base") && resolution.UsedFallback == !usePrimary,
                    "resolution " + mask + "/" + packNumber + "/" + state + "/" + e + "/" + k);
            }
            string xml = CueMappingXmlCodec.Serialize(model);
            SoundAndVisualCueMappingModel restored = CueMappingXmlCodec.Deserialize(xml);
            Check(CueMappingXmlCodec.Serialize(restored) == xml, "exact round trip");
            Check(restored.StateDigest == model.StateDigest && model.StateDigest.Length == 64, "digest round trip");
            Check(restored.Mappings.Count == 5 && restored.Assets.Count == (state == 0 ? 2 : 4), "round trip counts");
            for (int i = 0; i < 5; i++)
                Check(restored.Mappings[i].Event == (CueEvent)i && restored.Mappings[i].Sound == "sound/main" && restored.Mappings[i].IconFallback == "icon/base", "mapping fields");
            for (int i = 0; i < restored.Assets.Count; i++)
            {
                CueAsset a = model.Assets[i]; CueAsset b = restored.Assets[i];
                Check(a.Kind == b.Kind && a.Id == b.Id && a.Pack == b.Pack && a.Available == b.Available, "asset fields");
            }
            for (int i = 0; i < model.EnabledPacks.Count; i++) Check(model.EnabledPacks[i] == restored.EnabledPacks[i], "pack fields");
        }
    }

    private static void ValidationCases()
    {
        string excluded = "\u0041nomaly";
        Reject(delegate { new CueAsset(CueAssetKind.Sound, null, CuePack.Core, true); }, "null id");
        Reject(delegate { new CueAsset(CueAssetKind.Sound, "", CuePack.Core, true); }, "empty id");
        Reject(delegate { new CueAsset(CueAssetKind.Sound, new string('a', 257), CuePack.Core, true); }, "long id");
        Check(new CueAsset(CueAssetKind.Sound, new string('a', 256), CuePack.Core, true).Id.Length == 256, "max id");
        string[] bad = { "/a", "a/", "a//b", ".", "..", "a/../b", "a b", "a\\b", excluded, "x/" + excluded.ToLowerInvariant() };
        foreach (string id in bad) Reject(delegate { new CueAsset(CueAssetKind.Sound, id, CuePack.Core, true); }, "bad id " + id);
        Check(new CueAsset(CueAssetKind.Icon, "a-_.1/b", CuePack.Core, false).Id == "a-_.1/b", "valid identifier punctuation");
        Reject(delegate { new CueAsset((CueAssetKind)(-1), "x", CuePack.Core, true); }, "negative kind");
        Reject(delegate { new CueAsset(CueAssetKind.Sound, "x", (CuePack)5, true); }, "excluded pack number");
        Reject(delegate { new CueMapping((CueEvent)5, "s", "s", "i", "i"); }, "event out of range");
        Reject(delegate { new CueMapping(CueEvent.WeaponFire, null, "s", "i", "i"); }, "mapping null");
        Reject(delegate { new CueMapping(CueEvent.WeaponFire, "s", "", "i", "i"); }, "mapping empty");
        Reject(delegate { new SoundAndVisualCueMappingModel(null, Inventory(CuePack.Core, true, true), Mappings()); }, "null packs");
        Reject(delegate { new SoundAndVisualCueMappingModel(Packs(0), null, Mappings()); }, "null inventory");
        Reject(delegate { new SoundAndVisualCueMappingModel(Packs(0), Inventory(CuePack.Core, true, true), null); }, "null mappings");
        Reject(delegate { new SoundAndVisualCueMappingModel(new CuePack[] { CuePack.Core }, Inventory(CuePack.Core, true, true), Mappings()); }, "core enabled");
        Reject(delegate { new SoundAndVisualCueMappingModel(new CuePack[] { CuePack.Royalty, CuePack.Royalty }, Inventory(CuePack.Core, true, true), Mappings()); }, "duplicate pack");
        Reject(delegate { new SoundAndVisualCueMappingModel(new CuePack[] { (CuePack)5 }, Inventory(CuePack.Core, true, true), Mappings()); }, "invalid pack");
        List<CueAsset> duplicate = Inventory(CuePack.Core, true, true); duplicate.Add(duplicate[0]);
        Reject(delegate { new SoundAndVisualCueMappingModel(Packs(0), duplicate, Mappings()); }, "duplicate asset");
        List<CueAsset> nullAsset = Inventory(CuePack.Core, true, true); nullAsset.Add(null);
        Reject(delegate { new SoundAndVisualCueMappingModel(Packs(0), nullAsset, Mappings()); }, "null asset");
        List<CueMapping> duplicateMap = Mappings(); duplicateMap.Add(duplicateMap[0]);
        Reject(delegate { new SoundAndVisualCueMappingModel(Packs(0), Inventory(CuePack.Core, true, true), duplicateMap); }, "duplicate event");
        List<CueMapping> missingMap = Mappings(); missingMap.RemoveAt(0);
        Reject(delegate { new SoundAndVisualCueMappingModel(Packs(0), Inventory(CuePack.Core, true, true), missingMap); }, "missing event");
        List<CueMapping> nullMap = Mappings(); nullMap.Add(null);
        Reject(delegate { new SoundAndVisualCueMappingModel(Packs(0), Inventory(CuePack.Core, true, true), nullMap); }, "null mapping");
        Reject(delegate { new SoundAndVisualCueMappingModel(Packs(0), new CueAsset[0], Mappings()); }, "missing fallback");
        List<CueAsset> unavailable = Inventory(CuePack.Core, true, true); unavailable[1] = new CueAsset(CueAssetKind.Sound, "sound/base", CuePack.Core, false);
        Reject(delegate { new SoundAndVisualCueMappingModel(Packs(0), unavailable, Mappings()); }, "unavailable fallback");
        List<CueAsset> dlcFallback = Inventory(CuePack.Core, true, true); dlcFallback[1] = new CueAsset(CueAssetKind.Sound, "sound/base", CuePack.Royalty, true);
        Reject(delegate { new SoundAndVisualCueMappingModel(Packs(1), dlcFallback, Mappings()); }, "non-core fallback");
        SoundAndVisualCueMappingModel model = Model(15, CuePack.Core, true, true);
        Reject(delegate { model.Resolve((CueEvent)(-1), CueAssetKind.Sound); }, "resolve event");
        Reject(delegate { model.Resolve(CueEvent.WeaponFire, (CueAssetKind)2); }, "resolve kind");
        Reject(delegate { model.EnabledPacks.Add(CuePack.Royalty); }, "packs immutable");
        Reject(delegate { model.Assets.Clear(); }, "assets immutable");
        Reject(delegate { model.Mappings.Clear(); }, "mappings immutable");
        Reject(delegate { CueMappingXmlCodec.Deserialize(null); }, "null xml");
        Reject(delegate { CueMappingXmlCodec.Deserialize(""); }, "empty xml");
        Reject(delegate { CueMappingXmlCodec.Serialize(null); }, "null serialization");
        List<CueAsset> large = Inventory(CuePack.Core, true, false);
        for (int i = 2; i < 10000; i++) large.Add(new CueAsset(CueAssetKind.Sound, "extra/" + i.ToString(CultureInfo.InvariantCulture), CuePack.Core, true));
        Check(new SoundAndVisualCueMappingModel(Packs(0), large, Mappings()).Assets.Count == 10000, "inventory maximum");
        large.Add(new CueAsset(CueAssetKind.Sound, "overflow", CuePack.Core, true));
        Reject(delegate { new SoundAndVisualCueMappingModel(Packs(0), large, Mappings()); }, "inventory overflow");
    }

    private static void XmlCases()
    {
        string xml = CueMappingXmlCodec.Serialize(Model(15, CuePack.Royalty, true, true));
        Mutation(xml, "version", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("version", "2"); });
        Mutation(xml, "root attribute", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "x"); });
        Mutation(xml, "missing pack name", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/CueMapping/Packs/Pack")).RemoveAttribute("name"); });
        Mutation(xml, "duplicate pack", delegate(XmlDocument d) { XmlNode p = d.SelectSingleNode("/CueMapping/Packs"); p.AppendChild(p.FirstChild.CloneNode(true)); });
        Mutation(xml, "excluded pack", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/CueMapping/Packs/Pack")).SetAttribute("name", "\u0041nomaly"); });
        Mutation(xml, "unknown pack", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/CueMapping/Packs/Pack")).SetAttribute("name", "5"); });
        Mutation(xml, "asset kind", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/CueMapping/Assets/Asset")).SetAttribute("kind", "Bogus"); });
        Mutation(xml, "asset availability", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/CueMapping/Assets/Asset")).SetAttribute("available", "True"); });
        Mutation(xml, "asset id", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/CueMapping/Assets/Asset")).SetAttribute("id", "../bad"); });
        Mutation(xml, "asset excluded id", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/CueMapping/Assets/Asset")).SetAttribute("id", "\u0041nomaly"); });
        Mutation(xml, "asset extra attribute", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/CueMapping/Assets/Asset")).SetAttribute("extra", "x"); });
        Mutation(xml, "duplicate asset", delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("/CueMapping/Assets"); n.AppendChild(n.FirstChild.CloneNode(true)); });
        Mutation(xml, "missing event", delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("/CueMapping/Mappings"); n.RemoveChild(n.FirstChild); });
        Mutation(xml, "duplicate event", delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("/CueMapping/Mappings"); n.AppendChild(n.FirstChild.CloneNode(true)); });
        Mutation(xml, "invalid event", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/CueMapping/Mappings/Mapping")).SetAttribute("event", "5"); });
        Mutation(xml, "missing fallback", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/CueMapping/Mappings/Mapping")).SetAttribute("soundFallback", "missing"); });
        Mutation(xml, "missing mapping attribute", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/CueMapping/Mappings/Mapping")).RemoveAttribute("icon"); });
        Mutation(xml, "mapping child", delegate(XmlDocument d) { d.SelectSingleNode("/CueMapping/Mappings/Mapping").AppendChild(d.CreateElement("Unexpected")); });
        Mutation(xml, "extra section", delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateElement("Unexpected")); });
        Mutation(xml, "unknown element", delegate(XmlDocument d) { d.SelectSingleNode("/CueMapping/Assets").AppendChild(d.CreateElement("Unexpected")); });
        Reject(delegate { CueMappingXmlCodec.Deserialize(xml.Replace("version=\"1\"", "version=\"2\"")); }, "bad digest");
        Reject(delegate { CueMappingXmlCodec.Deserialize("<!DOCTYPE CueMapping [<!ENTITY x SYSTEM 'file:///nonexistent'>]>" + xml); }, "DTD prohibited");
        XmlDocument valid = Load(xml);
        ((XmlElement)valid.SelectSingleNode("/CueMapping/Mappings/Mapping")).SetAttribute("sound", "alternate");
        string rehashed = Rehash(valid);
        Check(CueMappingXmlCodec.Serialize(CueMappingXmlCodec.Deserialize(rehashed)) == rehashed, "valid rehashed edit accepted");
    }

    public static int Main()
    {
        try { NormalCases(); ValidationCases(); XmlCases(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
