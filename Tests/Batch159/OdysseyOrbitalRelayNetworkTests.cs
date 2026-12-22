using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class OdysseyOrbitalRelayNetworkTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL " + name); }
    }

    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (XmlException) { Check(true, name); }
        catch (NotSupportedException) { Check(true, name); }
        catch (Exception e) { failed++; Console.WriteLine("FAIL " + name + ": unexpected " + e.GetType().Name); }
    }

    private static RelayCultureConfiguration[] Cultures(int powerMask)
    {
        RelayCultureConfiguration[] result = new RelayCultureConfiguration[6];
        for (int i = 0; i < 6; i++)
            result[i] = new RelayCultureConfiguration(Names[i], true, (powerMask & (1 << (2 * i))) != 0, 100 + i,
                true, (powerMask & (1 << (2 * i + 1))) != 0, 200 + i);
        return result;
    }

    private static RelayNetworkLink[] DirectLinks()
    {
        RelayNetworkLink[] result = new RelayNetworkLink[6];
        for (int i = 0; i < 6; i++) result[i] = new RelayNetworkLink(Names[i] + "/Ground", Names[i] + "/Orbital");
        return result;
    }

    private static RelayScanRequest[] Scans()
    {
        RelayScanRequest[] result = new RelayScanRequest[6];
        for (int i = 0; i < 6; i++) result[i] = new RelayScanRequest("s" + i, Names[i], 10 + i);
        return result;
    }

    private static OdysseyOrbitalRelayNetworkModel Make(bool enabled)
    { return new OdysseyOrbitalRelayNetworkModel(enabled, Cultures(4095), DirectLinks(), Scans()); }

    private static void PowerStates()
    {
        for (int mask = 0; mask < 4096; mask++)
        {
            OdysseyOrbitalRelayNetworkModel m = new OdysseyOrbitalRelayNetworkModel(true, Cultures(mask), DirectLinks(), Scans());
            long load = 0, rewards = 0;
            for (int i = 0; i < 6; i++)
            {
                bool orbital = (mask & (1 << (2 * i))) != 0;
                bool ground = (mask & (1 << (2 * i + 1))) != 0;
                if (orbital) load += 100 + i;
                if (ground) load += 200 + i;
                bool connected = orbital && ground;
                if (connected) rewards += 10 + i;
                Check(m.Connected(Names[i]) == connected, "connect mask " + mask + " culture " + i);
                Check(m.EvaluateScans()[i].Available == connected && m.EvaluateScans()[i].Reward == (connected ? 10 + i : 0), "scan mask " + mask + " culture " + i);
            }
            Check(m.PowerLoad == load, "load mask " + mask);
            Check(m.TotalAvailableReward == rewards, "rewards mask " + mask);
        }
        OdysseyOrbitalRelayNetworkModel disabled = Make(false);
        for (int i = 0; i < 6; i++) Check(!disabled.Connected(Names[i]) && !disabled.EvaluateScans()[i].Available, "disabled " + i);
        Check(disabled.PowerLoad == 0 && disabled.TotalAvailableReward == 0, "disabled effects");
        Check(disabled.Cultures.Count == 6 && disabled.Links.Count == 6 && disabled.Scans.Count == 6, "disabled retained configuration");
    }

    private static void GraphAndBounds()
    {
        for (int orbital = 0; orbital < 3; orbital++) for (int ground = 0; ground < 3; ground++)
        {
            RelayCultureConfiguration c = new RelayCultureConfiguration("Forge", orbital != 0, orbital == 2, orbital == 0 ? 0 : 7,
                ground != 0, ground == 2, ground == 0 ? 0 : 11);
            RelayCultureConfiguration[] configs = Cultures(4095); configs[2] = c;
            List<RelayNetworkLink> one = new List<RelayNetworkLink>();
            if (orbital != 0 && ground != 0) one.Add(new RelayNetworkLink("Forge/Orbital", "Forge/Ground"));
            OdysseyOrbitalRelayNetworkModel state = new OdysseyOrbitalRelayNetworkModel(true, configs, one, Scans());
            Check(state.Connected("Forge") == (orbital == 2 && ground == 2), "presence and power " + orbital + "/" + ground);
            Check(state.EvaluateScans()[2].Reward == (orbital == 2 && ground == 2 ? 12 : 0), "presence and reward " + orbital + "/" + ground);
        }
        RelayNetworkLink[] links = { new RelayNetworkLink("Starmound/Ground", "Irontree/Ground"),
            new RelayNetworkLink("Irontree/Ground", "Forge/Orbital"), new RelayNetworkLink("Forge/Orbital", "Starmound/Orbital"),
            new RelayNetworkLink("Forge/Orbital", "Irontree/Orbital"), new RelayNetworkLink("Irontree/Orbital", "Irontree/Ground") };
        OdysseyOrbitalRelayNetworkModel m = new OdysseyOrbitalRelayNetworkModel(true, Cultures(4095), links, Scans());
        Check(m.Connected("Starmound") && m.Connected("Irontree"), "multi-hop cycle");
        Check(!m.Connected("Forge"), "no ground path");
        RelayCultureConfiguration[] broken = Cultures(4095 & ~(1 << 3));
        m = new OdysseyOrbitalRelayNetworkModel(true, broken, links, Scans());
        Check(!m.Connected("Starmound"), "unpowered intermediate");
        Check(new RelayNetworkLink("Starmound/Orbital", "Starmound/Ground").First == "Starmound/Ground", "undirected canonical order");
        Check(new RelayScanRequest(new string('x', 128), "Forge", 1000000).Reward == 1000000, "id and reward maximum");
        Check(new RelayScanRequest("a-_.0", "Forge", 0).Reward == 0, "id alphabet and reward minimum");
        RelayCultureConfiguration[] max = new RelayCultureConfiguration[6];
        for (int i = 0; i < 6; i++) max[i] = new RelayCultureConfiguration(Names[i], true, true, 1000000, true, true, 1000000);
        m = new OdysseyOrbitalRelayNetworkModel(true, max, new RelayNetworkLink[0], new RelayScanRequest[0]);
        Check(m.PowerLoad == 12000000L, "maximum load sum");
        List<RelayNetworkLink> complete = new List<RelayNetworkLink>();
        List<string> nodes = new List<string>();
        foreach (string n in Names) { nodes.Add(n + "/Ground"); nodes.Add(n + "/Orbital"); }
        for (int i = 0; i < nodes.Count; i++) for (int j = i + 1; j < nodes.Count; j++) complete.Add(new RelayNetworkLink(nodes[i], nodes[j]));
        m = new OdysseyOrbitalRelayNetworkModel(true, max, complete, new RelayScanRequest[0]);
        Check(m.Links.Count == 66, "complete graph boundary");
        foreach (string n in Names) Check(m.Connected(n), "complete graph " + n);
        List<RelayScanRequest> scans = new List<RelayScanRequest>();
        for (int i = 0; i < 10000; i++) scans.Add(new RelayScanRequest("id" + i.ToString("D5", CultureInfo.InvariantCulture), "Forge", 1000000));
        m = new OdysseyOrbitalRelayNetworkModel(true, max, complete, scans);
        Check(m.Scans.Count == 10000 && m.TotalAvailableReward == 10000000000L, "maximum scan count and long reward");
        scans.Add(new RelayScanRequest("overflow", "Forge", 0));
        Reject(delegate { new OdysseyOrbitalRelayNetworkModel(true, max, complete, scans); }, "too many scans");
        Reject(delegate { ((IList<RelayNetworkLink>)m.Links).Clear(); }, "immutable links");
        Reject(delegate { ((IList<RelayCultureConfiguration>)m.Cultures).Clear(); }, "immutable cultures");
        Reject(delegate { ((IList<RelayScanRequest>)m.Scans).Clear(); }, "immutable scans");
        Reject(delegate { ((IList<RelayScanResult>)m.EvaluateScans()).Clear(); }, "immutable results");
    }

    private static void InvalidInputs()
    {
        string forbidden = new string(new char[] { 'A', 'n', 'o', 'm', 'a', 'l', 'y' });
        string[] bad = { null, "", " ", "forge", forbidden, "Other" };
        foreach (string value in bad)
        {
            string v = value;
            Reject(delegate { new RelayCultureConfiguration(v, true, true, 0, true, true, 0); }, "bad culture");
            Reject(delegate { Make(true).Connected(v); }, "bad connected culture");
            Reject(delegate { new RelayScanRequest("id", v, 0); }, "bad scan culture");
        }
        string[] badIds = { null, "", " ", forbidden.ToLowerInvariant(), "x y", "a/b", new string('x', 129) };
        foreach (string value in badIds) { string v = value; Reject(delegate { new RelayScanRequest(v, "Forge", 0); }, "bad id"); }
        string[] endpoints = { null, "", "Forge", "/Ground", "Forge/", "Forge/ground", "Forge/Ground/x", forbidden + "/Ground" };
        foreach (string value in endpoints) { string v = value; Reject(delegate { new RelayNetworkLink(v, "Forge/Ground"); }, "bad endpoint"); }
        Reject(delegate { new RelayNetworkLink("Forge/Ground", "Forge/Ground"); }, "self link");
        foreach (int value in new int[] { -1, 1000001 })
        {
            int v = value;
            Reject(delegate { new RelayCultureConfiguration("Forge", true, true, v, true, true, 0); }, "orbital load range");
            Reject(delegate { new RelayCultureConfiguration("Forge", true, true, 0, true, true, v); }, "ground load range");
            Reject(delegate { new RelayScanRequest("id", "Forge", v); }, "reward range");
        }
        Reject(delegate { new RelayCultureConfiguration("Forge", false, true, 0, false, false, 0); }, "absent powered orbital");
        Reject(delegate { new RelayCultureConfiguration("Forge", false, false, 1, false, false, 0); }, "absent loaded orbital");
        Reject(delegate { new RelayCultureConfiguration("Forge", false, false, 0, false, true, 0); }, "absent powered ground");
        Reject(delegate { new RelayCultureConfiguration("Forge", false, false, 0, false, false, 1); }, "absent loaded ground");
        Check(!new RelayCultureConfiguration("Forge", false, false, 0, false, false, 0).GroundPresent, "absent relay accepted");
        RelayCultureConfiguration[] cc = Cultures(4095); RelayNetworkLink[] ll = DirectLinks(); RelayScanRequest[] ss = Scans();
        Reject(delegate { new OdysseyOrbitalRelayNetworkModel(true, null, ll, ss); }, "null cultures");
        Reject(delegate { new OdysseyOrbitalRelayNetworkModel(true, cc, null, ss); }, "null links");
        Reject(delegate { new OdysseyOrbitalRelayNetworkModel(true, cc, ll, null); }, "null scans");
        Reject(delegate { new OdysseyOrbitalRelayNetworkModel(true, new RelayCultureConfiguration[0], ll, ss); }, "missing cultures");
        RelayCultureConfiguration[] dup = Cultures(4095); dup[0] = dup[1];
        Reject(delegate { new OdysseyOrbitalRelayNetworkModel(true, dup, ll, ss); }, "duplicate culture");
        RelayCultureConfiguration[] nil = Cultures(4095); nil[0] = null;
        Reject(delegate { new OdysseyOrbitalRelayNetworkModel(true, nil, ll, ss); }, "null culture entry");
        Reject(delegate { new OdysseyOrbitalRelayNetworkModel(true, cc, new RelayNetworkLink[] { null }, ss); }, "null link entry");
        Reject(delegate { new OdysseyOrbitalRelayNetworkModel(true, cc, ll, new RelayScanRequest[] { null }); }, "null scan entry");
        Reject(delegate { new OdysseyOrbitalRelayNetworkModel(true, cc, new RelayNetworkLink[] { ll[0], new RelayNetworkLink(ll[0].Second, ll[0].First) }, ss); }, "duplicate undirected link");
        Reject(delegate { new OdysseyOrbitalRelayNetworkModel(true, cc, ll, new RelayScanRequest[] { ss[0], ss[0] }); }, "duplicate scan");
        RelayCultureConfiguration[] absent = Cultures(4095); absent[0] = new RelayCultureConfiguration(Names[0], false, false, 0, true, true, 0);
        Reject(delegate { new OdysseyOrbitalRelayNetworkModel(true, absent, ll, ss); }, "link to absent endpoint");
        Reject(delegate { OdysseyOrbitalRelayNetworkXml.Serialize(null); }, "null serialization");
        Reject(delegate { OdysseyOrbitalRelayNetworkXml.Digest(null); }, "null digest");
        Reject(delegate { OdysseyOrbitalRelayNetworkXml.Deserialize(null); }, "null xml");
        Reject(delegate { OdysseyOrbitalRelayNetworkXml.Deserialize(""); }, "empty xml");
    }

    private static XmlDocument Document(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
        using (System.IO.StringReader input = new System.IO.StringReader(xml))
        using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
        return doc;
    }

    private static string Rehash(XmlDocument doc)
    {
        XmlElement state = (XmlElement)doc.DocumentElement.FirstChild;
        byte[] bytes = Encoding.UTF8.GetBytes(state.OuterXml); byte[] digest;
        using (SHA256 sha = SHA256.Create()) digest = sha.ComputeHash(bytes);
        StringBuilder hex = new StringBuilder();
        foreach (byte b in digest) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        doc.DocumentElement.SetAttribute("sha256", hex.ToString());
        return doc.OuterXml;
    }

    private static void Mutation(string name, Action<XmlDocument> change)
    {
        XmlDocument doc = Document(OdysseyOrbitalRelayNetworkXml.Serialize(Make(true)));
        change(doc); string altered = Rehash(doc);
        Reject(delegate { OdysseyOrbitalRelayNetworkXml.Deserialize(altered); }, "rehashed " + name);
    }

    private static void XmlChecks()
    {
        foreach (bool enabled in new bool[] { false, true })
        {
            OdysseyOrbitalRelayNetworkModel original = Make(enabled);
            string xml = OdysseyOrbitalRelayNetworkXml.Serialize(original);
            OdysseyOrbitalRelayNetworkModel copy = OdysseyOrbitalRelayNetworkXml.Deserialize(xml);
            Check(OdysseyOrbitalRelayNetworkXml.Serialize(copy) == xml, "exact xml round trip " + enabled);
            Check(OdysseyOrbitalRelayNetworkXml.Digest(copy) == OdysseyOrbitalRelayNetworkXml.Digest(original), "digest round trip " + enabled);
            Check(copy.PowerLoad == original.PowerLoad && copy.TotalAvailableReward == original.TotalAvailableReward, "effects round trip " + enabled);
            for (int i = 0; i < 6; i++) Check(copy.Connected(Names[i]) == original.Connected(Names[i]), "connection round trip " + i);
            Check(Rehash(Document(xml)) == xml, "independent digest reproduction " + enabled);
        }
        Mutation("version", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("version", "2"); });
        Mutation("enabled boolean", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("enabled", "True"); });
        Mutation("state extra attribute", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("extra", "x"); });
        Mutation("state missing attribute", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).RemoveAttribute("enabled"); });
        Mutation("culture unknown", delegate(XmlDocument d) { ((XmlElement)d.GetElementsByTagName("Culture")[0]).SetAttribute("name", "Other"); });
        Mutation("culture duplicate", delegate(XmlDocument d) { XmlNodeList c = d.GetElementsByTagName("Culture"); ((XmlElement)c[0]).SetAttribute("name", ((XmlElement)c[1]).GetAttribute("name")); });
        Mutation("culture missing", delegate(XmlDocument d) { XmlNode n = d.GetElementsByTagName("Culture")[0]; n.ParentNode.RemoveChild(n); });
        Mutation("culture extra attribute", delegate(XmlDocument d) { ((XmlElement)d.GetElementsByTagName("Culture")[0]).SetAttribute("extra", "x"); });
        Mutation("culture missing attribute", delegate(XmlDocument d) { ((XmlElement)d.GetElementsByTagName("Culture")[0]).RemoveAttribute("groundLoad"); });
        Mutation("load overflow", delegate(XmlDocument d) { ((XmlElement)d.GetElementsByTagName("Culture")[0]).SetAttribute("orbitalLoad", "1000001"); });
        Mutation("load negative", delegate(XmlDocument d) { ((XmlElement)d.GetElementsByTagName("Culture")[0]).SetAttribute("orbitalLoad", "-1"); });
        Mutation("load noncanonical", delegate(XmlDocument d) { ((XmlElement)d.GetElementsByTagName("Culture")[0]).SetAttribute("orbitalLoad", "01"); });
        Mutation("absent powered", delegate(XmlDocument d) { ((XmlElement)d.GetElementsByTagName("Culture")[0]).SetAttribute("orbitalPresent", "false"); });
        Mutation("link unknown endpoint", delegate(XmlDocument d) { ((XmlElement)d.GetElementsByTagName("Link")[0]).SetAttribute("first", "Other/Ground"); });
        Mutation("link self", delegate(XmlDocument d) { XmlElement e = (XmlElement)d.GetElementsByTagName("Link")[0]; e.SetAttribute("second", e.GetAttribute("first")); });
        Mutation("link duplicate", delegate(XmlDocument d) { XmlNode n = d.GetElementsByTagName("Link")[0]; n.ParentNode.AppendChild(n.CloneNode(true)); });
        Mutation("scan duplicate", delegate(XmlDocument d) { XmlNode n = d.GetElementsByTagName("Scan")[0]; n.ParentNode.AppendChild(n.CloneNode(true)); });
        Mutation("scan reward overflow", delegate(XmlDocument d) { ((XmlElement)d.GetElementsByTagName("Scan")[0]).SetAttribute("reward", "1000001"); });
        Mutation("scan bad identifier", delegate(XmlDocument d) { ((XmlElement)d.GetElementsByTagName("Scan")[0]).SetAttribute("id", "a b"); });
        Mutation("excluded value", delegate(XmlDocument d) { ((XmlElement)d.GetElementsByTagName("Scan")[0]).SetAttribute("id", new string(new char[] { 'A', 'n', 'o', 'm', 'a', 'l', 'y' })); });
        Mutation("link missing attribute", delegate(XmlDocument d) { ((XmlElement)d.GetElementsByTagName("Link")[0]).RemoveAttribute("first"); });
        Mutation("scan extra attribute", delegate(XmlDocument d) { ((XmlElement)d.GetElementsByTagName("Scan")[0]).SetAttribute("extra", "x"); });
        Mutation("unknown element", delegate(XmlDocument d) { d.DocumentElement.FirstChild.AppendChild(d.CreateElement("Unknown")); });
        Mutation("nested element", delegate(XmlDocument d) { d.GetElementsByTagName("Scan")[0].AppendChild(d.CreateElement("Extra")); });
        string valid = OdysseyOrbitalRelayNetworkXml.Serialize(Make(true));
        Reject(delegate { OdysseyOrbitalRelayNetworkXml.Deserialize(valid.Replace("<RelayEnvelope ", "<RelayEnvelope extra=\"x\" ")); }, "envelope extra attribute");
        Reject(delegate { OdysseyOrbitalRelayNetworkXml.Deserialize(valid.Replace("reward=\"10\"", "reward=\"11\"")); }, "unrehashed valid change");
        Reject(delegate { OdysseyOrbitalRelayNetworkXml.Deserialize("<!DOCTYPE RelayEnvelope [<!ENTITY e SYSTEM 'file:///missing'>]>" + valid); }, "DTD external entity");
        Reject(delegate { OdysseyOrbitalRelayNetworkXml.Deserialize("<!DOCTYPE RelayEnvelope [<!ENTITY e 'x'>]>" + valid); }, "DTD internal entity");
        XmlDocument edited = Document(valid); ((XmlElement)edited.GetElementsByTagName("Scan")[0]).SetAttribute("reward", "11");
        OdysseyOrbitalRelayNetworkModel accepted = OdysseyOrbitalRelayNetworkXml.Deserialize(Rehash(edited));
        Check(accepted.Scans[0].Reward == 11, "valid rehashed edit is not authenticated");
    }

    public static int Main()
    {
        try { PowerStates(); GraphAndBounds(); InvalidInputs(); XmlChecks(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED " + e); }
        Console.WriteLine("PASS " + passed + " FAILED " + failed);
        return failed == 0 ? 0 : 1;
    }
}
