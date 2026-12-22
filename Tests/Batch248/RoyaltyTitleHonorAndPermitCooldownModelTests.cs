using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

public static class RoyaltyTitleHonorAndPermitCooldownModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] NationsJa = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
    private static readonly string[,] English = {
        { "Stone Keeper", "Archive Warden", "High Archivist" }, { "Root Keeper", "Grove Warden", "Elder of the Grove" },
        { "Forge Keeper", "Forge Warden", "Master of the Forge" }, { "Crown Envoy", "Crown Steward", "High Steward" },
        { "Tide Keeper", "Harbor Warden", "Tide Councillor" }, { "Sky Envoy", "Sky Warden", "Sky Councillor" } };
    private static readonly string[,] Japanese = {
        { "石守", "記録守", "大記録官" }, { "根守", "森守", "森の長老" },
        { "炉守", "鍛冶守", "鍛冶の長" }, { "王冠の使者", "王冠の執政", "大執政" },
        { "潮守", "港守", "潮の評議員" }, { "空の使者", "空守", "空の評議員" } };
    private static readonly string[] Permits = { "EnvoyEscort", "EmergencyRationDrop", "TradeTariffWaiver", "GarrisonReinforcement" };
    private static readonly int[] Costs = { 3, 4, 2, 6 };
    private static readonly long[] Durations = { 60000, 60000, 60000, 120000 };

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Throws<T>(Action action, string name) where T : Exception
    {
        try { action(); failed++; Console.WriteLine("FAIL: " + name + " did not throw"); }
        catch (T) { passed++; }
        catch (Exception ex) { failed++; Console.WriteLine("FAIL: " + name + " threw " + ex.GetType().Name); }
    }
    private static RoyaltyTitleHonorAndPermitCooldownModel New(string[] dlcs)
    { return new RoyaltyTitleHonorAndPermitCooldownModel("actor-1", "Starmound", dlcs); }
    private static RoyaltyTitleHonorAndPermitCooldownModel State(int tier, int honor, int trust, int service, long tick, long[] next, string[] dlcs)
    { return new RoyaltyTitleHonorAndPermitCooldownModel("actor-1", "Starmound", dlcs, tier, honor, trust, service, tick, next); }

    private static void TestTitlesAndInputs()
    {
        Check(RoyaltyTitleHonorAndPermitCooldownModel.Titles().Count == 18, "18 titles");
        for (int i = 0; i < Nations.Length; i++) for (int tier = 1; tier <= 3; tier++)
        {
            RoyaltyTitleInfo t = RoyaltyTitleHonorAndPermitCooldownModel.Title(Nations[i], tier);
            Check(t.Nation == Nations[i] && t.NationJapanese == NationsJa[i] && t.Tier == tier && t.English == English[i, tier - 1] && t.Japanese == Japanese[i, tier - 1] && t.HonorCost == tier * 5, "title " + i + "/" + tier);
            RoyaltyTitleInfo listed = RoyaltyTitleHonorAndPermitCooldownModel.Titles()[i * 3 + tier - 1];
            Check(listed.Nation == t.Nation && listed.Tier == t.Tier && listed.English == t.English && listed.Japanese == t.Japanese, "title list order");
        }
        Throws<ArgumentNullException>(delegate { RoyaltyTitleHonorAndPermitCooldownModel.Title(null, 1); }, "null nation");
        Throws<ArgumentException>(delegate { RoyaltyTitleHonorAndPermitCooldownModel.Title("starmound", 1); }, "unknown nation");
        Throws<ArgumentOutOfRangeException>(delegate { RoyaltyTitleHonorAndPermitCooldownModel.Title("Starmound", 0); }, "tier zero");
        Throws<ArgumentOutOfRangeException>(delegate { RoyaltyTitleHonorAndPermitCooldownModel.Title("Starmound", 4); }, "tier four");
        Check(RoyaltyTitleHonorAndPermitCooldownModel.Permits().Count == 4, "four permits");
        for (int i = 0; i < Permits.Length; i++)
            Check(RoyaltyTitleHonorAndPermitCooldownModel.Permits()[i] == Permits[i] && RoyaltyTitleHonorAndPermitCooldownModel.PermitHonorCost(Permits[i]) == Costs[i] && RoyaltyTitleHonorAndPermitCooldownModel.PermitCooldownTicks(Permits[i]) == Durations[i], "permit metadata " + i);
        Throws<ArgumentNullException>(delegate { RoyaltyTitleHonorAndPermitCooldownModel.PermitHonorCost(null); }, "null permit");
        Throws<ArgumentException>(delegate { RoyaltyTitleHonorAndPermitCooldownModel.PermitCooldownTicks("unknown"); }, "unknown permit");
        string[] all = { "Odyssey", "Biotech", "Ideology", "Royalty" };
        RoyaltyTitleHonorAndPermitCooldownModel m = New(all);
        Check(String.Join(",", new List<string>(m.EnabledDlcs).ToArray()) == "Royalty,Ideology,Biotech,Odyssey" && m.RoyaltyEnabled, "DLC canonical order");
        Check(m.ActorId == "actor-1" && m.Nation == "Starmound" && m.Tier == 0 && m.Honor == 0 && m.Trust == 0 && m.Service == 0 && m.CurrentTick == 0, "initial state");
        Check(!New(new string[0]).RoyaltyEnabled, "no DLC");
        Throws<NotSupportedException>(delegate { ((IList<string>)m.EnabledDlcs).Add("Royalty"); }, "DLC readonly");
        Throws<NotSupportedException>(delegate { ((IList<string>)RoyaltyTitleHonorAndPermitCooldownModel.Permits()).Add("X"); }, "permit list readonly");
        Throws<ArgumentNullException>(delegate { New(null); }, "null DLCs");
        Throws<ArgumentNullException>(delegate { New(new string[] { null }); }, "null DLC entry");
        Throws<ArgumentException>(delegate { New(new string[] { "Anomaly" }); }, "Anomaly DLC");
        Throws<ArgumentException>(delegate { New(new string[] { "royalty" }); }, "DLC case");
        Throws<ArgumentException>(delegate { New(new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Throws<ArgumentNullException>(delegate { new RoyaltyTitleHonorAndPermitCooldownModel(null, "Forge", new string[0]); }, "null actor");
        foreach (string actor in new string[] { "", "a b", "a/b", "ä", "xxAnOmAlYxx", new string('a', 129) })
            Throws<ArgumentException>(delegate { new RoyaltyTitleHonorAndPermitCooldownModel(actor, "Forge", new string[0]); }, "invalid actor " + actor);
        Check(new RoyaltyTitleHonorAndPermitCooldownModel(new string('a', 128), "Forge", new string[0]).ActorId.Length == 128, "actor max length");
        Check(new RoyaltyTitleHonorAndPermitCooldownModel("A_z-9.x", "Forge", new string[0]).ActorId == "A_z-9.x", "actor allowed characters");
        Throws<ArgumentOutOfRangeException>(delegate { State(-1, 0, 0, 0, 0, new long[4], all); }, "negative tier");
        Throws<ArgumentOutOfRangeException>(delegate { State(4, 0, 0, 0, 0, new long[4], all); }, "too high tier");
        Throws<ArgumentOutOfRangeException>(delegate { State(0, -1, 0, 0, 0, new long[4], all); }, "negative honor");
        Throws<ArgumentOutOfRangeException>(delegate { State(0, 0, -101, 0, 0, new long[4], all); }, "trust below minimum");
        Throws<ArgumentOutOfRangeException>(delegate { State(0, 0, 101, 0, 0, new long[4], all); }, "trust above maximum");
        Throws<ArgumentOutOfRangeException>(delegate { State(0, 0, 0, -1, 0, new long[4], all); }, "negative service");
        Throws<ArgumentOutOfRangeException>(delegate { State(0, 0, 0, 0, -1, new long[4], all); }, "negative tick");
        Throws<ArgumentNullException>(delegate { State(0, 0, 0, 0, 0, null, all); }, "null cooldowns");
        Throws<ArgumentException>(delegate { State(0, 0, 0, 0, 0, new long[3], all); }, "cooldown count");
        Throws<ArgumentException>(delegate { State(1, 0, 0, 0, 0, new long[] { -1, 0, 0, 0 }, all); }, "negative cooldown");
        Throws<ArgumentException>(delegate { State(0, 0, 0, 0, 0, new long[] { 60000, 0, 0, 0 }, all); }, "cooldown needs title");
        Throws<ArgumentException>(delegate { State(1, 0, 0, 0, 0, new long[] { 60000, 0, 0, 0 }, new string[0]); }, "cooldown needs DLC");
        Throws<ArgumentException>(delegate { State(1, 0, 0, 0, 0, new long[] { 59999, 0, 0, 0 }, all); }, "cooldown shorter than duration");
        Throws<ArgumentException>(delegate { State(1, 0, 0, 0, 0, new long[] { 60001, 0, 0, 0 }, all); }, "cooldown start in future");
        long[] arr = { 60000, 0, 0, 0 }; m = State(1, 0, -100, Int32.MaxValue, 0, arr, all); arr[0] = 0;
        Check(m.NextPermitTick(Permits[0]) == 60000 && m.Trust == -100 && m.Service == Int32.MaxValue, "state clones input and accepts boundaries");
    }

    private static void TestTransitions()
    {
        string[] royalty = { "Royalty" };
        RoyaltyTitleHonorAndPermitCooldownModel original = New(royalty);
        RoyaltyTitleHonorAndPermitCooldownModel m = original.WithStanding(100, 7).GrantHonor(30);
        Check(original.Honor == 0 && original.Trust == 0 && m.Honor == 30 && m.Trust == 100 && m.Service == 7, "immutable standing and honor");
        for (int tier = 1; tier <= 3; tier++)
        {
            int before = m.Honor;
            m = m.Promote(RoyaltyTitleRoute.Royalty, -100, 0);
            Check(m.Tier == tier && m.Honor == before - 5 * tier && m.Trust == 100 && m.Service == 7, "royalty promotion " + tier);
        }
        Throws<InvalidOperationException>(delegate { m.Promote(RoyaltyTitleRoute.Royalty, 0, 0); }, "maximum tier");
        RoyaltyTitleHonorAndPermitCooldownModel alt = New(new string[0]).WithStanding(-100, 3).GrantHonor(30);
        for (int tier = 1; tier <= 3; tier++)
        { alt = alt.Promote(RoyaltyTitleRoute.NationalAlternative, -100, 3); Check(alt.Tier == tier && alt.Trust == -100 && alt.Service == 3 && alt.Honor == 30 - 5 * tier * (tier + 1) / 2, "alternative promotion " + tier); }
        Throws<ArgumentOutOfRangeException>(delegate { original.GrantHonor(0); }, "grant zero");
        Throws<ArgumentOutOfRangeException>(delegate { original.GrantHonor(-1); }, "grant negative");
        Throws<OverflowException>(delegate { original.GrantHonor(Int32.MaxValue).GrantHonor(1); }, "honor overflow");
        Throws<ArgumentOutOfRangeException>(delegate { original.WithStanding(101, 0); }, "standing trust");
        Throws<ArgumentOutOfRangeException>(delegate { original.WithStanding(0, -1); }, "standing service");
        Throws<ArgumentOutOfRangeException>(delegate { original.Promote((RoyaltyTitleRoute)2, 0, 0); }, "invalid route");
        Throws<ArgumentOutOfRangeException>(delegate { original.Promote(RoyaltyTitleRoute.Royalty, -101, 0); }, "required trust low");
        Throws<ArgumentOutOfRangeException>(delegate { original.Promote(RoyaltyTitleRoute.Royalty, 101, 0); }, "required trust high");
        Throws<ArgumentOutOfRangeException>(delegate { original.Promote(RoyaltyTitleRoute.Royalty, 0, -1); }, "required service negative");
        Throws<InvalidOperationException>(delegate { New(new string[0]).GrantHonor(5).Promote(RoyaltyTitleRoute.Royalty, 0, 0); }, "promotion requires Royalty");
        Throws<InvalidOperationException>(delegate { original.GrantHonor(4).Promote(RoyaltyTitleRoute.Royalty, 0, 0); }, "promotion insufficient honor");
        Throws<InvalidOperationException>(delegate { original.GrantHonor(5).Promote(RoyaltyTitleRoute.NationalAlternative, 1, 0); }, "trust requirement");
        Throws<InvalidOperationException>(delegate { original.GrantHonor(5).Promote(RoyaltyTitleRoute.NationalAlternative, 0, 1); }, "service requirement");
        Throws<InvalidOperationException>(delegate { New(new string[0]).RequestPermit(Permits[0], 0); }, "permit requires DLC");
        Throws<InvalidOperationException>(delegate { original.RequestPermit(Permits[0], 0); }, "permit requires title");
        for (int i = 0; i < Permits.Length; i++)
        {
            string permit = Permits[i]; int cost = Costs[i]; long duration = Durations[i];
            RoyaltyTitleHonorAndPermitCooldownModel ready = State(1, cost * 2, 0, 0, 0, new long[4], royalty);
            RoyaltyTitleHonorAndPermitCooldownModel used = ready.RequestPermit(permit, 10);
            Check(used.Honor == cost && used.CurrentTick == 10 && used.NextPermitTick(permit) == 10 + duration && ready.NextPermitTick(permit) == 0 && ready.Honor == cost * 2, "permit request " + permit);
            for (int j = 0; j < Permits.Length; j++) if (j != i) Check(used.NextPermitTick(Permits[j]) == 0, "independent permit " + permit + "/" + j);
            Throws<InvalidOperationException>(delegate { used.RequestPermit(permit, 10 + duration - 1); }, "cooldown boundary " + permit);
            RoyaltyTitleHonorAndPermitCooldownModel again = used.RequestPermit(permit, 10 + duration);
            Check(again.Honor == 0 && again.NextPermitTick(permit) == 10 + duration * 2 && again.CurrentTick == 10 + duration, "cooldown exact boundary " + permit);
            Throws<InvalidOperationException>(delegate { again.RequestPermit(permit, 10 + duration * 2); }, "permit insufficient honor " + permit);
            Throws<OverflowException>(delegate { ready.RequestPermit(permit, Int64.MaxValue); }, "permit tick overflow " + permit);
        }
        RoyaltyTitleHonorAndPermitCooldownModel past = State(1, 100, 0, 0, 10, new long[4], royalty);
        Throws<ArgumentOutOfRangeException>(delegate { past.RequestPermit(Permits[0], -1); }, "negative request tick");
        Throws<ArgumentOutOfRangeException>(delegate { past.RequestPermit(Permits[0], 9); }, "backwards request tick");
        Check(past.RequestPermit(Permits[0], 10).CurrentTick == 10, "same request tick");
        Throws<ArgumentNullException>(delegate { past.NextPermitTick(null); }, "null next permit");
        Throws<ArgumentException>(delegate { past.RequestPermit("unknown", 10); }, "unknown request permit");
    }

    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
        using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
        return doc;
    }
    private static string Hash(string value)
    {
        using (SHA256 sha = SHA256.Create())
        {
            StringBuilder b = new StringBuilder();
            foreach (byte x in sha.ComputeHash(Encoding.UTF8.GetBytes(value))) b.Append(x.ToString("x2", CultureInfo.InvariantCulture));
            return b.ToString();
        }
    }
    private static void Mutated(string xml, string name, Action<XmlDocument> mutate)
    {
        XmlDocument doc = Parse(xml); mutate(doc);
        XmlElement root = doc.DocumentElement;
        XmlElement payload = root.SelectSingleNode("royaltyTitle") as XmlElement;
        if (payload != null) root.SetAttribute("digest", Hash(payload.OuterXml));
        Throws<Exception>(delegate { RoyaltyTitleHonorAndPermitCooldownXml.Deserialize(doc.OuterXml); }, "rehashed mutation " + name);
    }
    private static void EqualState(RoyaltyTitleHonorAndPermitCooldownModel a, RoyaltyTitleHonorAndPermitCooldownModel b, string label)
    {
        Check(a.ActorId == b.ActorId && a.Nation == b.Nation && a.Tier == b.Tier && a.Honor == b.Honor && a.Trust == b.Trust && a.Service == b.Service && a.CurrentTick == b.CurrentTick && a.RoyaltyEnabled == b.RoyaltyEnabled, label + " scalar fields");
        Check(String.Join(",", new List<string>(a.EnabledDlcs).ToArray()) == String.Join(",", new List<string>(b.EnabledDlcs).ToArray()), label + " DLCs");
        foreach (string permit in Permits) Check(a.NextPermitTick(permit) == b.NextPermitTick(permit), label + " cooldown " + permit);
        Check(RoyaltyTitleHonorAndPermitCooldownXml.Serialize(a) == RoyaltyTitleHonorAndPermitCooldownXml.Serialize(b), label + " exact XML");
        Check(RoyaltyTitleHonorAndPermitCooldownXml.Digest(a) == RoyaltyTitleHonorAndPermitCooldownXml.Digest(b), label + " digest");
    }
    private static void TestXml()
    {
        for (int mask = 0; mask < 16; mask++)
        {
            string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" }; List<string> dlcs = new List<string>();
            for (int i = 0; i < names.Length; i++) if ((mask & (1 << i)) != 0) dlcs.Add(names[i]);
            RoyaltyTitleHonorAndPermitCooldownModel model = New(dlcs.ToArray()).WithStanding(mask - 8, mask).GrantHonor(mask + 1);
            string encoded = RoyaltyTitleHonorAndPermitCooldownXml.Serialize(model);
            EqualState(model, RoyaltyTitleHonorAndPermitCooldownXml.Deserialize(encoded), "DLC mask " + mask);
        }
        string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        RoyaltyTitleHonorAndPermitCooldownModel rich = State(3, Int32.MaxValue, 100, Int32.MaxValue, 42, new long[] { 60042, 60041, 60040, 120039 }, all);
        string xml = RoyaltyTitleHonorAndPermitCooldownXml.Serialize(rich);
        EqualState(rich, RoyaltyTitleHonorAndPermitCooldownXml.Deserialize(xml), "rich state");
        XmlDocument parsed = Parse(xml);
        Check(parsed.DocumentElement.GetAttribute("digest") == Hash(((XmlElement)parsed.SelectSingleNode("/snapshot/royaltyTitle")).OuterXml), "independent SHA256");
        Throws<ArgumentNullException>(delegate { RoyaltyTitleHonorAndPermitCooldownXml.Serialize(null); }, "serialize null");
        Throws<ArgumentNullException>(delegate { RoyaltyTitleHonorAndPermitCooldownXml.Digest(null); }, "digest null");
        Throws<ArgumentNullException>(delegate { RoyaltyTitleHonorAndPermitCooldownXml.Deserialize(null); }, "deserialize null");
        Throws<ArgumentException>(delegate { RoyaltyTitleHonorAndPermitCooldownXml.Deserialize(" "); }, "empty XML");
        Throws<ArgumentException>(delegate { RoyaltyTitleHonorAndPermitCooldownXml.Deserialize(new string('x', 1000001)); }, "oversized XML");
        Throws<XmlException>(delegate { RoyaltyTitleHonorAndPermitCooldownXml.Deserialize("<!DOCTYPE snapshot [<!ENTITY x 'boom'>]>" + xml); }, "DTD injection");
        Throws<XmlException>(delegate { RoyaltyTitleHonorAndPermitCooldownXml.Deserialize("<!DOCTYPE snapshot SYSTEM 'file:///C:/secret.dtd'>" + xml); }, "external DTD injection");
        Throws<FormatException>(delegate { RoyaltyTitleHonorAndPermitCooldownXml.Deserialize(xml.Replace("actor-1", "actor-2")); }, "tamper without digest");
        Mutated(xml, "version", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/royaltyTitle")).SetAttribute("version", "2"); });
        Mutated(xml, "extra attribute", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/royaltyTitle")).SetAttribute("extra", "x"); });
        Mutated(xml, "missing actor", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/royaltyTitle")).RemoveAttribute("actor"); });
        Mutated(xml, "Anomaly actor", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/royaltyTitle")).SetAttribute("actor", "Anomaly"); });
        Mutated(xml, "unknown nation", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/royaltyTitle")).SetAttribute("nation", "Other"); });
        string[,] bad = { { "tier", "4" }, { "honor", "-1" }, { "trust", "101" }, { "service", "-1" }, { "tick", "-1" }, { "tier", "01" }, { "honor", "+1" }, { "service", "2147483648" }, { "tick", "9223372036854775808" } };
        for (int i = 0; i < bad.GetLength(0); i++)
        {
            string key = bad[i, 0]; string value = bad[i, 1];
            Mutated(xml, key + "=" + value, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/royaltyTitle")).SetAttribute(key, value); });
        }
        Mutated(xml, "Anomaly DLC", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/royaltyTitle/dlcs/dlc")).SetAttribute("name", "Anomaly"); });
        Mutated(xml, "duplicate DLC", delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("/snapshot/royaltyTitle/dlcs/dlc"); n.ParentNode.AppendChild(n.CloneNode(true)); });
        Mutated(xml, "unknown permit", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/royaltyTitle/permits/permit")).SetAttribute("name", "unknown"); });
        Mutated(xml, "negative cooldown", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/royaltyTitle/permits/permit")).SetAttribute("next", "-1"); });
        Mutated(xml, "future cooldown", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/royaltyTitle/permits/permit")).SetAttribute("next", "60043"); });
        Mutated(xml, "missing permit", delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("/snapshot/royaltyTitle/permits/permit"); n.ParentNode.RemoveChild(n); });
        Mutated(xml, "duplicate permit", delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("/snapshot/royaltyTitle/permits/permit"); n.ParentNode.AppendChild(n.CloneNode(true)); });
        Mutated(xml, "extra child", delegate(XmlDocument d) { d.SelectSingleNode("/snapshot/royaltyTitle/permits").AppendChild(d.CreateElement("extra")); });
        Mutated(xml, "nested child", delegate(XmlDocument d) { d.SelectSingleNode("/snapshot/royaltyTitle/dlcs/dlc").AppendChild(d.CreateElement("extra")); });
        Mutated(xml, "text node", delegate(XmlDocument d) { d.SelectSingleNode("/snapshot/royaltyTitle/permits").AppendChild(d.CreateTextNode("x")); });
        Mutated(xml, "missing group", delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("/snapshot/royaltyTitle/dlcs"); n.ParentNode.RemoveChild(n); });
        Mutated(xml, "extra root attribute", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "x"); });
        Mutated(xml, "duplicate payload", delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("/snapshot/royaltyTitle"); n.ParentNode.AppendChild(n.CloneNode(true)); });
        Mutated(xml, "namespaced root", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("xmlns", "urn:bad"); });
        Mutated(xml, "tier zero with cooldown", delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/royaltyTitle")).SetAttribute("tier", "0"); });
        Mutated(xml, "cooldown without Royalty", delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("/snapshot/royaltyTitle/dlcs/dlc[@name='Royalty']"); n.ParentNode.RemoveChild(n); });
        // The digest is an integrity checksum, not authentication: a valid edit with a matching hash is accepted.
        XmlDocument validEdit = Parse(xml); ((XmlElement)validEdit.SelectSingleNode("/snapshot/royaltyTitle")).SetAttribute("actor", "actor-2");
        validEdit.DocumentElement.SetAttribute("digest", Hash(((XmlElement)validEdit.SelectSingleNode("/snapshot/royaltyTitle")).OuterXml));
        Check(RoyaltyTitleHonorAndPermitCooldownXml.Deserialize(validEdit.OuterXml).ActorId == "actor-2", "valid rehashed edit accepted");
    }
    public static int Main()
    {
        try { TestTitlesAndInputs(); TestTransitions(); TestXml(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
