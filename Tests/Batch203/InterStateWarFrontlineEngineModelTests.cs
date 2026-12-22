using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class InterStateWarFrontlineEngineModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };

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
    private static InterStateWarPair Pair(string first, string second, int p1, int p2, int s1, int s2,
        InterStateWarPhase phase, int age, int front, int f1, int f2, int claimant)
    {
        return new InterStateWarPair(first, second, p1, p2, s1, s2, phase, age, front, f1, f2, claimant);
    }
    private static InterStateWarPair P(int p1, int p2, int s1, int s2, InterStateWarPhase phase,
        int age, int front, int f1, int f2, int claimant)
    {
        return Pair(Nations[0], Nations[1], p1, p2, s1, s2, phase, age, front, f1, f2, claimant);
    }
    private static List<InterStateWarPair> Entries(InterStateWarPair first)
    {
        List<InterStateWarPair> result = new List<InterStateWarPair>();
        for (int i = 0; i < Nations.Length; i++)
            for (int j = i + 1; j < Nations.Length; j++)
                result.Add(i == 0 && j == 1 ? first : Pair(Nations[i], Nations[j], 0, 0, 100, 100, InterStateWarPhase.Peace, 0, 0, 0, 0, 0));
        return result;
    }
    private static InterStateWarFrontlineEngineModel Model(int day, InterStateWarPair first)
    {
        return new InterStateWarFrontlineEngineModel(day, Entries(first));
    }
    private static InterStateWarPair Step(InterStateWarPair pair)
    {
        return Model(100, pair).AdvanceOneDay().Pairs[0];
    }
    private static XmlDocument Load(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument();
        doc.XmlResolver = null;
        using (StringReader text = new StringReader(xml))
        using (XmlReader reader = XmlReader.Create(text, settings)) doc.Load(reader);
        return doc;
    }
    private static string Rehash(XmlDocument doc)
    {
        string snapshot = doc.DocumentElement.FirstChild.OuterXml;
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(snapshot));
        StringBuilder hex = new StringBuilder();
        foreach (byte b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        doc.DocumentElement.SetAttribute("digest", hex.ToString());
        return doc.OuterXml;
    }
    private static void InvalidAttribute(string xml, string attribute, string value)
    {
        XmlDocument doc = Load(xml);
        ((XmlElement)doc.DocumentElement.FirstChild.FirstChild).SetAttribute(attribute, value);
        string changed = Rehash(doc);
        Reject(delegate { InterStateWarFrontlineEngineModel.FromXml(changed); }, "rehashed attribute " + attribute + "=" + value);
    }
    private static void TransitionTests()
    {
        InterStateWarPair q = Step(P(59, 59, 100, 100, InterStateWarPhase.Peace, 0, 0, 0, 0, 0));
        Check(q.Phase == InterStateWarPhase.Peace && q.PhaseDays == 1, "peace below threshold");
        q = Step(P(60, 60, 100, 100, InterStateWarPhase.Peace, 0, 0, 41, 41, 0));
        Check(q.Phase == InterStateWarPhase.Claim && q.Claimant == 1 && q.PhaseDays == 0 && q.FirstFatigue == 39, "tie and recovery threshold");
        q = Step(P(60, 61, 100, 100, InterStateWarPhase.Peace, 0, 0, 42, 0, 0));
        Check(q.Phase == InterStateWarPhase.Peace && q.FirstFatigue == 40, "fatigue blocks claim");
        q = Step(P(0, 60, 100, 100, InterStateWarPhase.Peace, 0, 0, 0, 0, 0));
        Check(q.Phase == InterStateWarPhase.Claim && q.Claimant == -1, "second claimant");
        InterStateWarPhase[] phases = { InterStateWarPhase.Claim, InterStateWarPhase.Blockade, InterStateWarPhase.Ceasefire, InterStateWarPhase.Returned };
        InterStateWarPhase[] next = { InterStateWarPhase.Blockade, InterStateWarPhase.War, InterStateWarPhase.Returned, InterStateWarPhase.Peace };
        for (int i = 0; i < phases.Length; i++)
        {
            int claim = phases[i] == InterStateWarPhase.Returned ? 0 : 1;
            int front = phases[i] == InterStateWarPhase.Ceasefire ? 50 : 0;
            q = Step(P(0, 0, 0, 0, phases[i], 1, front, 0, 0, claim));
            Check(q.Phase == phases[i] && q.PhaseDays == 2, "phase stays " + phases[i]);
            q = Step(P(0, 0, 0, 0, phases[i], 2, front, 0, 0, claim));
            Check(q.Phase == next[i] && q.PhaseDays == 0, "phase transition " + phases[i]);
            if (phases[i] == InterStateWarPhase.Ceasefire) Check(q.Front == 0 && q.Claimant == 0, "return clears occupation");
        }
        q = Step(P(100, 0, 100, 0, InterStateWarPhase.War, 0, 95, 0, 0, 1));
        Check(q.Front == 100 && q.FirstFatigue == 2 && q.SecondFatigue == 6, "positive clamp and fatigue");
        q = Step(P(0, 100, 0, 100, InterStateWarPhase.War, 0, -95, 0, 0, -1));
        Check(q.Front == -100 && q.FirstFatigue == 6 && q.SecondFatigue == 2, "negative clamp and fatigue");
        q = Step(P(50, 50, 100, 100, InterStateWarPhase.War, 0, 0, 0, 0, 1));
        Check(q.Front == 2 && q.SecondFatigue == 2, "first claimant blockade");
        q = Step(P(50, 50, 100, 100, InterStateWarPhase.War, 0, 0, 0, 0, -1));
        Check(q.Front == -2 && q.FirstFatigue == 2, "second claimant blockade");
        q = Step(P(0, 0, 100, 100, InterStateWarPhase.War, 0, 0, 78, 0, 1));
        Check(q.Phase == InterStateWarPhase.Ceasefire && q.FirstFatigue == 80, "fatigue ceasefire threshold");
        q = Step(P(0, 0, 100, 100, InterStateWarPhase.War, 59, 0, 0, 0, 1));
        Check(q.Phase == InterStateWarPhase.Ceasefire && q.PhaseDays == 0, "war duration threshold");
        q = Step(P(0, 0, 0, 0, InterStateWarPhase.War, 0, 0, 99, 99, 1));
        Check(q.FirstFatigue == 100 && q.SecondFatigue == 100, "fatigue clamp");
    }
    private static void ConstructorTests()
    {
        for (int i = 0; i < Nations.Length; i++) Check(InterStateWarFrontlineEngineModel.NationIndex(Nations[i]) == i, "nation " + i);
        Reject(delegate { InterStateWarFrontlineEngineModel.NationIndex(null); }, "null nation");
        Reject(delegate { InterStateWarFrontlineEngineModel.NationIndex(""); }, "empty nation");
        Reject(delegate { InterStateWarFrontlineEngineModel.NationIndex("starmound"); }, "nation case");
        Reject(delegate { InterStateWarFrontlineEngineModel.NationIndex("Anom" + "aly"); }, "unsupported nation");
        Reject(delegate { Pair(Nations[0], Nations[0], 0, 0, 0, 0, InterStateWarPhase.Peace, 0, 0, 0, 0, 0); }, "same nation");
        Reject(delegate { Pair(Nations[1], Nations[0], 0, 0, 0, 0, InterStateWarPhase.Peace, 0, 0, 0, 0, 0); }, "reversed pair");
        int[] invalid = { -1, 101 };
        foreach (int x in invalid)
        {
            int v = x;
            Reject(delegate { P(v, 0, 0, 0, InterStateWarPhase.Peace, 0, 0, 0, 0, 0); }, "pressure1 " + v);
            Reject(delegate { P(0, v, 0, 0, InterStateWarPhase.Peace, 0, 0, 0, 0, 0); }, "pressure2 " + v);
            Reject(delegate { P(0, 0, v, 0, InterStateWarPhase.Peace, 0, 0, 0, 0, 0); }, "supply1 " + v);
            Reject(delegate { P(0, 0, 0, v, InterStateWarPhase.Peace, 0, 0, 0, 0, 0); }, "supply2 " + v);
            Reject(delegate { P(0, 0, 0, 0, InterStateWarPhase.Peace, 0, 0, v, 0, 0); }, "fatigue1 " + v);
            Reject(delegate { P(0, 0, 0, 0, InterStateWarPhase.Peace, 0, 0, 0, v, 0); }, "fatigue2 " + v);
        }
        foreach (int x in new int[] { -101, 101 }) { int v = x; Reject(delegate { P(0, 0, 0, 0, InterStateWarPhase.War, 0, v, 0, 0, 1); }, "front " + v); }
        foreach (int x in new int[] { -2, 2 }) { int v = x; Reject(delegate { P(0, 0, 0, 0, InterStateWarPhase.War, 0, 0, 0, 0, v); }, "claimant " + v); }
        foreach (int x in new int[] { -1, 1000001 }) { int v = x; Reject(delegate { P(0, 0, 0, 0, InterStateWarPhase.Peace, v, 0, 0, 0, 0); }, "phase age " + v); }
        Reject(delegate { P(0, 0, 0, 0, (InterStateWarPhase)6, 0, 0, 0, 0, 0); }, "invalid enum");
        foreach (InterStateWarPhase phase in new InterStateWarPhase[] { InterStateWarPhase.Peace, InterStateWarPhase.Returned })
        {
            InterStateWarPhase p = phase;
            Reject(delegate { P(0, 0, 0, 0, p, 0, 1, 0, 0, 0); }, "front in " + p);
            Reject(delegate { P(0, 0, 0, 0, p, 0, 0, 0, 0, 1); }, "claim in " + p);
        }
        foreach (InterStateWarPhase phase in new InterStateWarPhase[] { InterStateWarPhase.Claim, InterStateWarPhase.Blockade })
        {
            InterStateWarPhase p = phase;
            Reject(delegate { P(0, 0, 0, 0, p, 0, 0, 0, 0, 0); }, "missing claim " + p);
            Reject(delegate { P(0, 0, 0, 0, p, 0, 1, 0, 0, 1); }, "early occupation " + p);
        }
        foreach (InterStateWarPhase phase in new InterStateWarPhase[] { InterStateWarPhase.War, InterStateWarPhase.Ceasefire })
        { InterStateWarPhase p = phase; Reject(delegate { P(0, 0, 0, 0, p, 0, 0, 0, 0, 0); }, "missing claim " + p); }
        InterStateWarPair valid = P(0, 100, 0, 100, InterStateWarPhase.War, 1000000, -100, 0, 100, -1);
        Check(valid.PhaseDays == 1000000 && valid.Front == -100 && valid.SecondFatigue == 100, "inclusive pair boundaries");
        Reject(delegate { new InterStateWarFrontlineEngineModel(-1, Entries(valid)); }, "negative day");
        Reject(delegate { new InterStateWarFrontlineEngineModel(1000001, Entries(valid)); }, "day too large");
        Reject(delegate { new InterStateWarFrontlineEngineModel(0, null); }, "null entries");
        Reject(delegate { new InterStateWarFrontlineEngineModel(0, new List<InterStateWarPair>()); }, "empty entries");
        List<InterStateWarPair> entries = Entries(P(0, 0, 0, 0, InterStateWarPhase.Peace, 0, 0, 0, 0, 0));
        List<InterStateWarPair> duplicate = new List<InterStateWarPair>(entries); duplicate[14] = duplicate[0];
        Reject(delegate { new InterStateWarFrontlineEngineModel(0, duplicate); }, "duplicate pair");
        List<InterStateWarPair> missing = new List<InterStateWarPair>(entries); missing.RemoveAt(14);
        Reject(delegate { new InterStateWarFrontlineEngineModel(0, missing); }, "missing pair");
        List<InterStateWarPair> hasNull = new List<InterStateWarPair>(entries); hasNull[0] = null;
        Reject(delegate { new InterStateWarFrontlineEngineModel(0, hasNull); }, "null pair");
        Reject(delegate { Model(0, P(0, 0, 0, 0, InterStateWarPhase.Peace, 1, 0, 0, 0, 0)); }, "age exceeds day");
        InterStateWarFrontlineEngineModel maximum = Model(1000000, valid);
        Reject(delegate { maximum.AdvanceOneDay(); }, "maximum day");
        entries.Reverse();
        InterStateWarFrontlineEngineModel sorted = new InterStateWarFrontlineEngineModel(0, entries);
        Check(sorted.Pairs.Count == 15 && sorted.Pairs[0].First == Nations[0] && sorted.Pairs[0].Second == Nations[1] && sorted.Pairs[14].Second == Nations[5], "all pairs sorted");
        Reject(delegate { sorted.Pairs.Clear(); }, "read only entries");
        int index = 0;
        for (int i = 0; i < Nations.Length; i++)
            for (int j = i + 1; j < Nations.Length; j++)
            {
                Check(sorted.Pairs[index].First == Nations[i] && sorted.Pairs[index].Second == Nations[j], "canonical pair " + index);
                List<InterStateWarPair> active = Entries(P(0, 0, 100, 100, InterStateWarPhase.Peace, 0, 0, 0, 0, 0));
                active[index] = Pair(Nations[i], Nations[j], 60, 0, 100, 100, InterStateWarPhase.Peace, 0, 0, 0, 0, 0);
                InterStateWarFrontlineEngineModel before = new InterStateWarFrontlineEngineModel(0, active);
                InterStateWarFrontlineEngineModel after = before.AdvanceOneDay();
                Check(after.Pairs[index].Phase == InterStateWarPhase.Claim && after.Pairs[index].Claimant == 1, "independent transition " + index);
                Check(before.Pairs[index].Phase == InterStateWarPhase.Peace && after.Day == 1, "immutable snapshot " + index);
                Check(InterStateWarFrontlineEngineModel.FromXml(after.ToXml()).ToXml() == after.ToXml(), "pair round trip " + index);
                index++;
            }
    }
    private static void XmlTests()
    {
        for (int state = 0; state < 6; state++)
        {
            InterStateWarPhase phase = (InterStateWarPhase)state;
            for (int claim = -1; claim <= 1; claim++)
            {
                if ((phase == InterStateWarPhase.Peace || phase == InterStateWarPhase.Returned) != (claim == 0)) continue;
                int front = phase == InterStateWarPhase.War || phase == InterStateWarPhase.Ceasefire ? claim * 100 : 0;
                InterStateWarFrontlineEngineModel model = Model(100, P(0, 100, 100, 0, phase, 3, front, 0, 100, claim));
                string xml = model.ToXml();
                InterStateWarFrontlineEngineModel copy = InterStateWarFrontlineEngineModel.FromXml(xml);
                Check(copy.ToXml() == xml && copy.Digest() == model.Digest(), "exact round trip " + phase + " " + claim);
                Check(copy.AdvanceOneDay().ToXml() == model.AdvanceOneDay().ToXml(), "round trip deterministic step " + phase + " " + claim);
            }
        }
        string good = Model(100, P(50, 50, 100, 100, InterStateWarPhase.War, 3, 0, 0, 0, 1)).ToXml();
        Reject(delegate { InterStateWarFrontlineEngineModel.FromXml(null); }, "null xml");
        Reject(delegate { InterStateWarFrontlineEngineModel.FromXml(""); }, "empty xml");
        Reject(delegate { InterStateWarFrontlineEngineModel.FromXml(new string('x', 100001)); }, "oversized xml");
        Reject(delegate { InterStateWarFrontlineEngineModel.FromXml("<!DOCTYPE warModel [<!ENTITY x 'x'>]>" + good); }, "DTD injection");
        Reject(delegate { InterStateWarFrontlineEngineModel.FromXml(good.Replace("<snapshot", "<!--Anom" + "aly--><snapshot")); }, "excluded content in markup");
        Reject(delegate { InterStateWarFrontlineEngineModel.FromXml(good.Replace("firstPressure=\"50\"", "firstPressure=\"51\"")); }, "stale digest");
        string[,] changes = { { "first", "" }, { "first", "Anom" + "aly" }, { "second", Nations[0] }, { "firstPressure", "101" }, { "secondPressure", "-1" }, { "firstSupply", "101" }, { "secondSupply", "-1" }, { "phase", "war" }, { "phase", "3" }, { "phaseDays", "101" }, { "front", "101" }, { "firstFatigue", "-1" }, { "secondFatigue", "101" }, { "claimant", "0" }, { "claimant", "2" }, { "front", "garbage" } };
        for (int i = 0; i < changes.GetLength(0); i++) InvalidAttribute(good, changes[i, 0], changes[i, 1]);
        XmlDocument doc = Load(good); XmlElement snapshot = (XmlElement)doc.DocumentElement.FirstChild;
        snapshot.SetAttribute("day", "-1"); string modified = Rehash(doc);
        Reject(delegate { InterStateWarFrontlineEngineModel.FromXml(modified); }, "rehashed invalid day");
        doc = Load(good); snapshot = (XmlElement)doc.DocumentElement.FirstChild; snapshot.SetAttribute("version", "2"); modified = Rehash(doc);
        Reject(delegate { InterStateWarFrontlineEngineModel.FromXml(modified); }, "rehashed version");
        doc = Load(good); snapshot = (XmlElement)doc.DocumentElement.FirstChild; snapshot.RemoveChild(snapshot.LastChild); modified = Rehash(doc);
        Reject(delegate { InterStateWarFrontlineEngineModel.FromXml(modified); }, "rehashed missing pair");
        doc = Load(good); snapshot = (XmlElement)doc.DocumentElement.FirstChild; snapshot.ReplaceChild(snapshot.FirstChild.CloneNode(true), snapshot.LastChild); modified = Rehash(doc);
        Reject(delegate { InterStateWarFrontlineEngineModel.FromXml(modified); }, "rehashed duplicate pair");
        doc = Load(good); snapshot = (XmlElement)doc.DocumentElement.FirstChild; snapshot.AppendChild(doc.CreateElement("other")); modified = Rehash(doc);
        Reject(delegate { InterStateWarFrontlineEngineModel.FromXml(modified); }, "rehashed unexpected element");
        doc = Load(good); snapshot = (XmlElement)doc.DocumentElement.FirstChild; ((XmlElement)snapshot.FirstChild).SetAttribute("extra", "1"); modified = Rehash(doc);
        Reject(delegate { InterStateWarFrontlineEngineModel.FromXml(modified); }, "rehashed extra attribute");
        doc = Load(good); snapshot = (XmlElement)doc.DocumentElement.FirstChild; ((XmlElement)snapshot.FirstChild).RemoveAttribute("front"); modified = Rehash(doc);
        Reject(delegate { InterStateWarFrontlineEngineModel.FromXml(modified); }, "rehashed missing attribute");
        doc = Load(good); snapshot = (XmlElement)doc.DocumentElement.FirstChild; snapshot.FirstChild.AppendChild(doc.CreateElement("extra")); modified = Rehash(doc);
        Reject(delegate { InterStateWarFrontlineEngineModel.FromXml(modified); }, "rehashed nested element");
        doc = Load(good); snapshot = (XmlElement)doc.DocumentElement.FirstChild; ((XmlElement)snapshot.FirstChild).SetAttribute("firstPressure", "51"); modified = Rehash(doc);
        Check(InterStateWarFrontlineEngineModel.FromXml(modified).Pairs[0].FirstPressure == 51, "valid rehashed edit is accepted");
    }
    public static int Main()
    {
        ConstructorTests(); TransitionTests(); XmlTests();
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
