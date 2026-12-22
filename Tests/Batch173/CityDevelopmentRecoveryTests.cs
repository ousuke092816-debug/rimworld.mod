using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class CityDevelopmentRecoveryTests
{
    private static int passed;
    private static int failed;
    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name + " accepted"); }
        catch (T) { Check(true, name); }
        catch (Exception e) { Check(false, name + " wrong exception " + e.GetType().Name); }
    }
    private static CityDevelopmentSnapshot City(string id, int tier, int pop, int sec, int food, int infra,
        CityRecoveryPhase phase, int gp, int gs, int gf, int gi)
    {
        return new CityDevelopmentSnapshot(id, tier, pop, sec, food, infra, phase, gp, gs, gf, gi);
    }
    private static CityDevelopmentSnapshot Healthy(string id)
    {
        return City(id, 1, 1000, 81, 79, 70, CityRecoveryPhase.Healthy, 0, 0, 0, 0);
    }
    private static List<CityDevelopmentSnapshot> Cities()
    {
        List<CityDevelopmentSnapshot> result = new List<CityDevelopmentSnapshot>();
        for (int i = 23; i >= 0; i--) result.Add(Healthy("city" + i.ToString("00", CultureInfo.InvariantCulture)));
        return result;
    }
    private static string Hash(string value)
    {
        using (SHA256 hash = SHA256.Create())
        {
            StringBuilder output = new StringBuilder();
            foreach (byte b in hash.ComputeHash(Encoding.UTF8.GetBytes(value))) output.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return output.ToString();
        }
    }
    private static XmlDocument Load(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
        using (StringReader input = new StringReader(xml))
        using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
        return doc;
    }
    private static void InvalidXml(string name, string xml, string originalHash)
    {
        string digest = Hash(xml);
        Check(digest.Length == 64 && digest != originalHash, name + " independent digest");
        Reject<Exception>(delegate { CityDevelopmentRecoveryModel.FromXml(xml); }, name + " rejected after rehash");
    }
    private static void RoundTrip(CityDevelopmentRecoveryModel model, string name)
    {
        string xml = model.ToXml();
        CityDevelopmentRecoveryModel decoded = CityDevelopmentRecoveryModel.FromXml(xml);
        Check(decoded.ToXml() == xml, name + " exact XML");
        Check(decoded.Sha256Digest() == Hash(xml), name + " independent digest");
        Check(decoded.VerifyDigest(model.Sha256Digest()), name + " digest verification");
        for (int i = 0; i < 24; i++)
        {
            CityDevelopmentSnapshot a = model.Cities[i], b = decoded.Cities[i];
            Check(a.Id == b.Id && a.Tier == b.Tier && a.Population == b.Population && a.Security == b.Security &&
                a.Food == b.Food && a.Infrastructure == b.Infrastructure && a.Phase == b.Phase &&
                a.GoalPopulation == b.GoalPopulation && a.GoalSecurity == b.GoalSecurity &&
                a.GoalFood == b.GoalFood && a.GoalInfrastructure == b.GoalInfrastructure, name + " all fields " + i);
        }
    }
    private static void TestConstructors()
    {
        Check(City("min", 1, 0, 0, 0, 0, CityRecoveryPhase.Healthy, 0, 0, 0, 0).Population == 0, "min snapshot");
        Check(City("max", 4, 100000000, 100, 100, 100, CityRecoveryPhase.Healthy, 0, 0, 0, 0).Population == 100000000, "max snapshot");
        for (int tier = 2; tier <= 4; tier++) Check(new CityDevelopmentThreshold(tier, 100000000, 100, 100, 100).Tier == tier, "threshold tier " + tier);
        Reject<ArgumentException>(delegate { Healthy(null); }, "null id");
        Reject<ArgumentException>(delegate { Healthy(""); }, "empty id");
        Reject<ArgumentException>(delegate { Healthy("  "); }, "blank id");
        Reject<ArgumentException>(delegate { Healthy(" x"); }, "untrimmed id");
        Reject<ArgumentException>(delegate { Healthy("x\u0001"); }, "invalid XML id");
        Reject<ArgumentException>(delegate { Healthy("An" + "omaly"); }, "excluded DLC id");
        Reject<ArgumentOutOfRangeException>(delegate { new CityDevelopmentThreshold(1, 0, 0, 0, 0); }, "threshold tier low");
        Reject<ArgumentOutOfRangeException>(delegate { new CityDevelopmentThreshold(5, 0, 0, 0, 0); }, "threshold tier high");
        Reject<ArgumentOutOfRangeException>(delegate { new CityDevelopmentThreshold(2, -1, 0, 0, 0); }, "threshold population low");
        Reject<ArgumentOutOfRangeException>(delegate { new CityDevelopmentThreshold(2, 100000001, 0, 0, 0); }, "threshold population high");
        Reject<ArgumentOutOfRangeException>(delegate { new CityDevelopmentThreshold(2, 0, -1, 0, 0); }, "threshold security low");
        Reject<ArgumentOutOfRangeException>(delegate { new CityDevelopmentThreshold(2, 0, 0, 101, 0); }, "threshold food high");
        Reject<ArgumentOutOfRangeException>(delegate { new CityDevelopmentThreshold(2, 0, 0, 0, 101); }, "threshold infrastructure high");
        Reject<ArgumentOutOfRangeException>(delegate { City("x", 0, 0, 0, 0, 0, CityRecoveryPhase.Healthy, 0, 0, 0, 0); }, "tier low");
        Reject<ArgumentOutOfRangeException>(delegate { City("x", 5, 0, 0, 0, 0, CityRecoveryPhase.Healthy, 0, 0, 0, 0); }, "tier high");
        Reject<ArgumentOutOfRangeException>(delegate { City("x", 1, -1, 0, 0, 0, CityRecoveryPhase.Healthy, 0, 0, 0, 0); }, "population low");
        Reject<ArgumentOutOfRangeException>(delegate { City("x", 1, 100000001, 0, 0, 0, CityRecoveryPhase.Healthy, 0, 0, 0, 0); }, "population high");
        Reject<ArgumentOutOfRangeException>(delegate { City("x", 1, 0, -1, 0, 0, CityRecoveryPhase.Healthy, 0, 0, 0, 0); }, "security low");
        Reject<ArgumentOutOfRangeException>(delegate { City("x", 1, 0, 0, 101, 0, CityRecoveryPhase.Healthy, 0, 0, 0, 0); }, "food high");
        Reject<ArgumentOutOfRangeException>(delegate { City("x", 1, 0, 0, 0, 101, CityRecoveryPhase.Healthy, 0, 0, 0, 0); }, "infrastructure high");
        Reject<ArgumentOutOfRangeException>(delegate { City("x", 1, 0, 0, 0, 0, (CityRecoveryPhase)4, 0, 0, 0, 0); }, "phase high");
        Reject<ArgumentOutOfRangeException>(delegate { City("x", 1, 0, 0, 0, 0, (CityRecoveryPhase)(-1), 0, 0, 0, 0); }, "phase low");
        Reject<ArgumentOutOfRangeException>(delegate { City("x", 1, 0, 0, 0, 0, CityRecoveryPhase.Relief, 100000001, 0, 0, 0); }, "goal population");
        Reject<ArgumentOutOfRangeException>(delegate { City("x", 1, 0, 0, 0, 0, CityRecoveryPhase.Relief, 0, 101, 0, 0); }, "goal security");
        Reject<ArgumentOutOfRangeException>(delegate { City("x", 1, 0, 0, 0, 0, CityRecoveryPhase.Relief, 0, 0, -1, 0); }, "goal food");
        Reject<ArgumentOutOfRangeException>(delegate { City("x", 1, 0, 0, 0, 0, CityRecoveryPhase.Relief, 0, 0, 0, 101); }, "goal infrastructure");
        Reject<ArgumentException>(delegate { City("x", 1, 0, 0, 0, 0, CityRecoveryPhase.Healthy, 1, 0, 0, 0); }, "healthy with goal");
        Reject<ArgumentException>(delegate { City("x", 1, 0, 40, 40, 0, CityRecoveryPhase.Stabilization, 0, 81, 80, 0); }, "stabilization below half");
        Reject<ArgumentException>(delegate { City("x", 1, 0, 80, 79, 0, CityRecoveryPhase.Reconstruction, 0, 81, 79, 0); }, "reconstruction below goal");
        Check(City("x", 1, 0, 41, 40, 0, CityRecoveryPhase.Stabilization, 0, 81, 80, 0).Security == 41, "odd half rounds up");
        Reject<ArgumentNullException>(delegate { new CityDevelopmentRecoveryModel(null); }, "null list");
        List<CityDevelopmentSnapshot> list = Cities();
        Reject<ArgumentException>(delegate { new CityDevelopmentRecoveryModel(new CityDevelopmentSnapshot[0]); }, "empty list");
        Reject<ArgumentException>(delegate { new CityDevelopmentRecoveryModel(list.GetRange(0, 23)); }, "23 cities");
        list.Add(Healthy("extra"));
        Reject<ArgumentException>(delegate { new CityDevelopmentRecoveryModel(list); }, "25 cities");
        list = Cities(); list[0] = null;
        Reject<ArgumentException>(delegate { new CityDevelopmentRecoveryModel(list); }, "null member");
        list = Cities(); list[0] = Healthy("CITY00");
        Reject<ArgumentException>(delegate { new CityDevelopmentRecoveryModel(list); }, "case insensitive duplicate");
    }
    private static void TestOperations()
    {
        CityDevelopmentRecoveryModel original = new CityDevelopmentRecoveryModel(Cities());
        Check(original.Cities.Count == 24 && original.Cities[0].Id == "city00" && original.Cities[23].Id == "city23", "sorted cities");
        Reject<NotSupportedException>(delegate { original.Cities.Add(Healthy("extra")); }, "readonly list");
        Reject<ArgumentNullException>(delegate { original.Develop("city00", null); }, "null threshold");
        Reject<ArgumentException>(delegate { original.Develop("missing", new CityDevelopmentThreshold(2, 0, 0, 0, 0)); }, "unknown id");
        Reject<ArgumentException>(delegate { original.ApplySiege("CITY00", 1, 0, 0, 0); }, "case sensitive lookup");
        Reject<InvalidOperationException>(delegate { original.Develop("city00", new CityDevelopmentThreshold(3, 0, 0, 0, 0)); }, "skip tier");
        Reject<InvalidOperationException>(delegate { original.Develop("city00", new CityDevelopmentThreshold(2, 1001, 0, 0, 0)); }, "population short");
        Reject<InvalidOperationException>(delegate { original.Develop("city00", new CityDevelopmentThreshold(2, 0, 82, 0, 0)); }, "security short");
        Reject<InvalidOperationException>(delegate { original.Develop("city00", new CityDevelopmentThreshold(2, 0, 0, 80, 0)); }, "food short");
        Reject<InvalidOperationException>(delegate { original.Develop("city00", new CityDevelopmentThreshold(2, 0, 0, 0, 71)); }, "infrastructure short");
        CityDevelopmentRecoveryModel grown = original;
        for (int tier = 2; tier <= 4; tier++)
        {
            grown = grown.Develop("city00", new CityDevelopmentThreshold(tier, 1000, 81, 79, 70));
            Check(grown.Cities[0].Tier == tier, "development tier " + tier);
        }
        Check(original.Cities[0].Tier == 1 && grown.Cities[1].Tier == 1, "development immutable and isolated");
        Reject<ArgumentException>(delegate { grown.ApplySiege("city00", 0, 0, 0, 0); }, "zero siege");
        Reject<ArgumentOutOfRangeException>(delegate { grown.ApplySiege("city00", -1, 0, 0, 0); }, "negative casualty");
        Reject<ArgumentOutOfRangeException>(delegate { grown.ApplySiege("city00", 0, 101, 0, 0); }, "damage index high");
        Reject<ArgumentException>(delegate { grown.ApplySiege("city00", 1001, 0, 0, 0); }, "casualties exceed");
        Reject<ArgumentException>(delegate { grown.ApplySiege("city00", 0, 82, 0, 0); }, "security damage exceeds");
        Reject<ArgumentException>(delegate { grown.ApplySiege("city00", 0, 0, 80, 0); }, "food damage exceeds");
        Reject<ArgumentException>(delegate { grown.ApplySiege("city00", 0, 0, 0, 71); }, "infrastructure damage exceeds");
        Reject<InvalidOperationException>(delegate { original.Recover("city00", 0, 0, 0, 0); }, "healthy recovery");
        Reject<InvalidOperationException>(delegate { original.AdvanceRecovery("city00"); }, "healthy advance");
        CityDevelopmentRecoveryModel damaged = grown.ApplySiege("city00", 300, 61, 59, 50);
        CityDevelopmentSnapshot d = damaged.Cities[0];
        Check(d.Phase == CityRecoveryPhase.Relief && d.Population == 700 && d.Security == 20 && d.Food == 20 && d.Infrastructure == 20, "siege values");
        Check(d.GoalPopulation == 1000 && d.GoalSecurity == 81 && d.GoalFood == 79 && d.GoalInfrastructure == 70, "siege goals");
        Check(grown.Cities[0].Population == 1000 && damaged.Cities[1].Population == 1000, "siege immutable and isolated");
        Reject<InvalidOperationException>(delegate { damaged.ApplySiege("city00", 1, 0, 0, 0); }, "repeat siege");
        Reject<InvalidOperationException>(delegate { damaged.Develop("city00", new CityDevelopmentThreshold(2, 0, 0, 0, 0)); }, "development while recovering");
        Reject<ArgumentOutOfRangeException>(delegate { damaged.Recover("city00", -1, 0, 0, 0); }, "negative recovery");
        Reject<ArgumentOutOfRangeException>(delegate { damaged.Recover("city00", 0, 81, 0, 0); }, "recovery exceeds security");
        Reject<ArgumentOutOfRangeException>(delegate { damaged.Recover("city00", 0, 0, 81, 0); }, "recovery exceeds food");
        Reject<ArgumentOutOfRangeException>(delegate { damaged.Recover("city00", 0, 0, 0, 81); }, "recovery exceeds infrastructure");
        Reject<ArgumentOutOfRangeException>(delegate { damaged.Recover("city00", 100000000, 0, 0, 0); }, "recovery exceeds population");
        Reject<InvalidOperationException>(delegate { damaged.AdvanceRecovery("city00"); }, "relief premature");
        Reject<InvalidOperationException>(delegate { damaged.Recover("city00", 0, 21, 19, 0).AdvanceRecovery("city00"); }, "food half below");
        CityDevelopmentRecoveryModel almost = damaged.Recover("city00", 0, 20, 20, 0);
        Reject<InvalidOperationException>(delegate { almost.AdvanceRecovery("city00"); }, "odd security half below");
        CityDevelopmentRecoveryModel relief = almost.Recover("city00", 0, 1, 0, 0).AdvanceRecovery("city00");
        Check(relief.Cities[0].Phase == CityRecoveryPhase.Stabilization, "half threshold advance");
        Reject<InvalidOperationException>(delegate { relief.AdvanceRecovery("city00"); }, "stabilization premature");
        Reject<InvalidOperationException>(delegate { relief.Recover("city00", 0, 40, 38, 0).AdvanceRecovery("city00"); }, "stabilization food short");
        Reject<InvalidOperationException>(delegate { relief.Recover("city00", 0, 39, 39, 0).AdvanceRecovery("city00"); }, "stabilization security short");
        CityDevelopmentRecoveryModel stable = relief.Recover("city00", 0, 40, 39, 0).AdvanceRecovery("city00");
        Check(stable.Cities[0].Phase == CityRecoveryPhase.Reconstruction, "full threshold advance");
        Reject<InvalidOperationException>(delegate { stable.AdvanceRecovery("city00"); }, "reconstruction premature");
        Reject<InvalidOperationException>(delegate { stable.Recover("city00", 299, 0, 0, 50).AdvanceRecovery("city00"); }, "reconstruction population short");
        Reject<InvalidOperationException>(delegate { stable.Recover("city00", 300, 0, 0, 49).AdvanceRecovery("city00"); }, "reconstruction infrastructure short");
        CityDevelopmentRecoveryModel restored = stable.Recover("city00", 300, 0, 0, 50).AdvanceRecovery("city00");
        CityDevelopmentSnapshot done = restored.Cities[0];
        Check(done.Phase == CityRecoveryPhase.Healthy && done.GoalPopulation == 0 && done.GoalSecurity == 0 && done.GoalFood == 0 && done.GoalInfrastructure == 0, "restored goals cleared");
        Check(done.Tier == 4 && done.Population == 1000 && done.Security == 81 && done.Food == 79 && done.Infrastructure == 70, "restored values");
        for (int component = 0; component < 4; component++)
        {
            CityDevelopmentRecoveryModel single = original.ApplySiege("city00", component == 0 ? 1 : 0, component == 1 ? 1 : 0,
                component == 2 ? 1 : 0, component == 3 ? 1 : 0);
            Check(single.Cities[0].Phase == CityRecoveryPhase.Relief, "single damage component " + component);
        }
        CityDevelopmentRecoveryModel depleted = original.ApplySiege("city00", 1000, 81, 79, 70);
        Check(depleted.Cities[0].Population == 0 && depleted.Cities[0].Security == 0 && depleted.Cities[0].Food == 0 && depleted.Cities[0].Infrastructure == 0, "maximum damage");
        CityDevelopmentRecoveryModel bounded = depleted.Recover("city00", 100000000, 100, 100, 100);
        Check(bounded.Cities[0].Population == 100000000 && bounded.Cities[0].Security == 100 && bounded.Cities[0].Food == 100 && bounded.Cities[0].Infrastructure == 100, "maximum recovery");
        RoundTrip(original, "healthy"); RoundTrip(damaged, "relief"); RoundTrip(relief, "stabilization"); RoundTrip(stable, "reconstruction"); RoundTrip(restored, "restored");
    }
    private static void TestXml()
    {
        CityDevelopmentRecoveryModel model = new CityDevelopmentRecoveryModel(Cities());
        string xml = model.ToXml(), originalHash = Hash(xml);
        Check(model.VerifyDigest(originalHash), "independent digest matches");
        Check(!model.VerifyDigest(new string('0', 64)), "wrong digest");
        Reject<ArgumentNullException>(delegate { model.VerifyDigest(null); }, "null digest");
        Reject<ArgumentException>(delegate { model.VerifyDigest(""); }, "empty digest");
        Reject<ArgumentException>(delegate { model.VerifyDigest(new string('A', 64)); }, "uppercase digest");
        Reject<ArgumentException>(delegate { model.VerifyDigest(new string('g', 64)); }, "invalid digest character");
        Reject<ArgumentNullException>(delegate { CityDevelopmentRecoveryModel.FromXml(null); }, "null xml");
        Reject<ArgumentException>(delegate { CityDevelopmentRecoveryModel.FromXml(""); }, "empty xml");
        Reject<ArgumentException>(delegate { CityDevelopmentRecoveryModel.FromXml("  "); }, "blank xml");
        string[] names = { "tier", "population", "security", "food", "infrastructure", "phase", "goalPopulation", "goalSecurity", "goalFood", "goalInfrastructure" };
        string[] values = { "5", "100000001", "101", "101", "101", "4", "1", "1", "1", "1" };
        for (int i = 0; i < names.Length; i++)
        {
            XmlDocument doc = Load(xml); ((XmlElement)doc.DocumentElement.FirstChild).SetAttribute(names[i], values[i]);
            InvalidXml("invalid " + names[i], doc.OuterXml, originalHash);
        }
        foreach (string name in names)
        {
            XmlDocument doc = Load(xml); ((XmlElement)doc.DocumentElement.FirstChild).RemoveAttribute(name);
            InvalidXml("missing " + name, doc.OuterXml, originalHash);
        }
        XmlDocument change = Load(xml); change.DocumentElement.SetAttribute("version", "2"); InvalidXml("version", change.OuterXml, originalHash);
        change = Load(xml); change.DocumentElement.SetAttribute("extra", "x"); InvalidXml("extra root attribute", change.OuterXml, originalHash);
        change = Load(xml); ((XmlElement)change.DocumentElement.FirstChild).SetAttribute("extra", "x"); InvalidXml("extra city attribute", change.OuterXml, originalHash);
        change = Load(xml); ((XmlElement)change.DocumentElement.FirstChild).SetAttribute("id", "city01"); InvalidXml("duplicate id", change.OuterXml, originalHash);
        change = Load(xml); ((XmlElement)change.DocumentElement.FirstChild).SetAttribute("id", "An" + "omaly"); InvalidXml("excluded DLC", change.OuterXml, originalHash);
        InvalidXml("escaped excluded DLC", xml.Replace("city00", "An&#111;maly"), originalHash);
        change = Load(xml); ((XmlElement)change.DocumentElement.FirstChild).SetAttribute("tier", "+1"); InvalidXml("noncanonical number", change.OuterXml, originalHash);
        change = Load(xml); change.DocumentElement.RemoveChild(change.DocumentElement.FirstChild); InvalidXml("missing city", change.OuterXml, originalHash);
        change = Load(xml); change.DocumentElement.AppendChild(change.DocumentElement.FirstChild.CloneNode(true)); InvalidXml("extra city", change.OuterXml, originalHash);
        change = Load(xml); change.DocumentElement.FirstChild.AppendChild(change.CreateElement("nested")); InvalidXml("nested element", change.OuterXml, originalHash);
        change = Load(xml); change.DocumentElement.AppendChild(change.CreateElement("unknown")); InvalidXml("unknown element", change.OuterXml, originalHash);
        change = Load(xml); change.DocumentElement.AppendChild(change.CreateComment("unexpected")); InvalidXml("comment", change.OuterXml, originalHash);
        InvalidXml("wrong root", xml.Replace("cityDevelopment", "other"), originalHash);
        InvalidXml("DTD injection", "<!DOCTYPE cityDevelopment [<!ENTITY injected SYSTEM 'file:///C:/does-not-exist'>]>" + xml, originalHash);
        change = Load(xml); ((XmlElement)change.DocumentElement.FirstChild).SetAttribute("population", "999");
        CityDevelopmentRecoveryModel validEdit = CityDevelopmentRecoveryModel.FromXml(change.OuterXml);
        Check(validEdit.Cities[0].Population == 999 && validEdit.VerifyDigest(Hash(change.OuterXml)), "valid edit and recomputed hash accepted");
        Check(!validEdit.VerifyDigest(originalHash), "old hash rejects changed valid data");
    }
    public static int Main()
    {
        try { TestConstructors(); TestOperations(); TestXml(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
