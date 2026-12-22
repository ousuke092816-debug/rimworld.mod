using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

public static class CampaignPresetScalingContractModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Names = { "Royalty", "Ideology", "Biotech", "Odyssey" };

    private static void Check(bool condition, string message)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + message); }
    }

    private static void Reject(Action action, string message)
    {
        try { action(); Check(false, message + " accepted"); }
        catch (ArgumentException) { Check(true, message); }
        catch (FormatException) { Check(true, message); }
        catch (XmlException) { Check(true, message); }
        catch (NotSupportedException) { Check(true, message); }
    }

    private static List<CampaignDlcState> States(int bits)
    {
        List<CampaignDlcState> states = new List<CampaignDlcState>();
        for (int i = 0; i < Names.Length; i++)
            states.Add(new CampaignDlcState(Names[i], (bits & (1 << (2 * i))) != 0, (bits & (2 << (2 * i))) != 0));
        return states;
    }

    private static CampaignPresetScalingContractModel NewModel(decimal swarm, decimal diplomacy, decimal crisis)
    {
        return new CampaignPresetScalingContractModel(CampaignScalingPreset.StandardSphere, swarm, diplomacy, crisis, States(0));
    }

    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument();
        doc.XmlResolver = null;
        using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
        return doc;
    }

    // Recalculate over the actual modified XML with its digest removed, independently of the model.
    private static string Redigest(XmlDocument doc)
    {
        XmlElement root = doc.DocumentElement;
        root.RemoveAttribute("sha256");
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(doc.OuterXml));
        StringBuilder hex = new StringBuilder();
        foreach (byte b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        root.SetAttribute("sha256", hex.ToString());
        return doc.OuterXml;
    }

    private static void Mutate(string valid, string name, Action<XmlDocument> change)
    {
        XmlDocument doc = Parse(valid);
        change(doc);
        string mutated = Redigest(doc);
        Reject(delegate { CampaignPresetScalingContractModel.FromXml(mutated); }, "redigested " + name);
    }

    private static void TestPresetsAndCombinations()
    {
        decimal[,] expected = { { 0.65m, 1.20m, 0.70m }, { 1m, 1m, 1m }, { 1.35m, 0.80m, 1.25m } };
        for (int p = 0; p < 3; p++)
        for (int bits = 0; bits < 256; bits++)
        for (int ai = 0; ai < 2; ai++)
        {
            CampaignPresetScalingContractModel m = CampaignPresetScalingContractModel.FromPreset((CampaignScalingPreset)p, States(bits), ai != 0);
            string label = p + "/" + bits + "/" + ai;
            Check(m.Preset == (CampaignScalingPreset)p && m.SwarmPacing == expected[p, 0] && m.DiplomacyGain == expected[p, 1] && m.DelegatedCrisis == expected[p, 2], "preset " + label);
            Check(m.LocalAiEnabled == (ai != 0) && m.LocalAiFallbackToTemplate, "AI state " + label);
            for (int i = 0; i < 4; i++)
            {
                CampaignDlcState d = m.GetDlc(Names[i]);
                bool detected = (bits & (1 << (2 * i))) != 0;
                bool enabled = (bits & (2 << (2 * i))) != 0;
                Check(d.Name == Names[i] && d.Detected == detected && d.Enabled == enabled && d.Active == (detected && enabled), "DLC " + label + "/" + i);
            }
            string xml = m.ToXml();
            CampaignPresetScalingContractModel copy = CampaignPresetScalingContractModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.ComputeDigest() == m.ComputeDigest(), "XML exact round trip " + label);
        }
        CampaignPresetScalingContractModel plain = CampaignPresetScalingContractModel.FromPreset(CampaignScalingPreset.StandardSphere, States(0));
        Check(!plain.LocalAiEnabled, "default AI disabled");
        for (int ai = 0; ai < 2; ai++)
        for (int conditions = 0; conditions < 8; conditions++)
        {
            CampaignPresetScalingContractModel m = CampaignPresetScalingContractModel.FromPreset(CampaignScalingPreset.StandardSphere, States(0), ai != 0);
            Check(m.MayUseLocalAiResult((conditions & 1) != 0, (conditions & 2) != 0, (conditions & 4) != 0) == (ai == 1 && conditions == 7), "AI gate " + ai + "/" + conditions);
        }
        List<CampaignDlcState> reversed = States(255);
        reversed.Reverse();
        CampaignPresetScalingContractModel ordered = CampaignPresetScalingContractModel.FromPreset(CampaignScalingPreset.StandardSphere, reversed);
        for (int i = 0; i < 4; i++) Check(ordered.Dlcs[i].Name == Names[i], "canonical DLC order " + i);
        Reject(delegate { ordered.Dlcs.Add(new CampaignDlcState("Royalty", true, true)); }, "read-only DLC list");
    }

    private static void TestBoundsAndInvalidInput()
    {
        Check(NewModel(0.50m, 0.70m, 0.50m).SwarmPacing == 0.50m, "lower bounds");
        Check(NewModel(1.80m, 1.50m, 1.50m).DelegatedCrisis == 1.50m, "upper bounds");
        decimal tiny = 0.0000000000000000000000000001m;
        Reject(delegate { NewModel(0.50m - tiny, 1m, 1m); }, "swarm below");
        Reject(delegate { NewModel(1.80m + tiny, 1m, 1m); }, "swarm above");
        Reject(delegate { NewModel(1m, 0.70m - tiny, 1m); }, "diplomacy below");
        Reject(delegate { NewModel(1m, 1.50m + tiny, 1m); }, "diplomacy above");
        Reject(delegate { NewModel(1m, 1m, 0.50m - tiny); }, "crisis below");
        Reject(delegate { NewModel(1m, 1m, 1.50m + tiny); }, "crisis above");
        CampaignPresetScalingContractModel lo = CampaignPresetScalingContractModel.CreateClamped(CampaignScalingPreset.FrontierHard, Decimal.MinValue, Decimal.MinValue, Decimal.MinValue, States(0), true);
        CampaignPresetScalingContractModel hi = CampaignPresetScalingContractModel.CreateClamped(CampaignScalingPreset.FrontierHard, Decimal.MaxValue, Decimal.MaxValue, Decimal.MaxValue, States(0), false);
        Check(lo.SwarmPacing == 0.50m && lo.DiplomacyGain == 0.70m && lo.DelegatedCrisis == 0.50m && lo.LocalAiEnabled, "clamp minima");
        Check(hi.SwarmPacing == 1.80m && hi.DiplomacyGain == 1.50m && hi.DelegatedCrisis == 1.50m && !hi.LocalAiEnabled, "clamp maxima");
        CampaignPresetScalingContractModel middle = CampaignPresetScalingContractModel.CreateClamped(CampaignScalingPreset.StandardSphere, 1.23m, 1.11m, 0.88m, States(0), false);
        Check(middle.SwarmPacing == 1.23m && middle.DiplomacyGain == 1.11m && middle.DelegatedCrisis == 0.88m, "clamp preserves interior");
        Reject(delegate { CampaignPresetScalingContractModel.FromPreset((CampaignScalingPreset)99, States(0)); }, "unknown preset factory");
        Reject(delegate { new CampaignPresetScalingContractModel((CampaignScalingPreset)(-1), 1m, 1m, 1m, States(0)); }, "unknown preset constructor");
        Reject(delegate { CampaignPresetScalingContractModel.CreateClamped((CampaignScalingPreset)99, 1m, 1m, 1m, States(0), false); }, "unknown preset clamp");
        Reject(delegate { new CampaignDlcState(null, true, true); }, "null DLC name");
        Reject(delegate { new CampaignDlcState("", true, true); }, "empty DLC name");
        Reject(delegate { new CampaignDlcState("Anomaly", true, true); }, "Anomaly DLC");
        Reject(delegate { new CampaignDlcState("royalty", true, true); }, "case sensitive DLC");
        Reject(delegate { NewModel(1m, 1m, 1m).GetDlc("Anomaly"); }, "Anomaly lookup");
        Reject(delegate { CampaignPresetScalingContractModel.FromPreset(CampaignScalingPreset.StandardSphere, null); }, "null states");
        Reject(delegate { CampaignPresetScalingContractModel.FromPreset(CampaignScalingPreset.StandardSphere, new CampaignDlcState[0]); }, "missing states");
        List<CampaignDlcState> duplicate = States(0); duplicate[3] = duplicate[0];
        Reject(delegate { CampaignPresetScalingContractModel.FromPreset(CampaignScalingPreset.StandardSphere, duplicate); }, "duplicate states");
        List<CampaignDlcState> withNull = States(0); withNull[1] = null;
        Reject(delegate { CampaignPresetScalingContractModel.FromPreset(CampaignScalingPreset.StandardSphere, withNull); }, "null state");
    }

    private static void TestXml()
    {
        string valid = CampaignPresetScalingContractModel.FromPreset(CampaignScalingPreset.FrontierHard, States(201), true).ToXml();
        Check(Redigest(Parse(valid)) == valid, "independent digest matches canonical XML");
        Reject(delegate { CampaignPresetScalingContractModel.FromXml(null); }, "null XML");
        Reject(delegate { CampaignPresetScalingContractModel.FromXml(" "); }, "empty XML");
        Reject(delegate { CampaignPresetScalingContractModel.FromXml("<x>"); }, "malformed XML");
        Reject(delegate { CampaignPresetScalingContractModel.FromXml(valid.Replace("FrontierHard", "StandardSphere")); }, "stale digest");
        Reject(delegate { CampaignPresetScalingContractModel.FromXml("<!DOCTYPE campaignPresetScaling [<!ENTITY x 'bad'>]>" + valid); }, "DTD injection");
        Reject(delegate { CampaignPresetScalingContractModel.FromXml("<!DOCTYPE campaignPresetScaling SYSTEM 'file:///nonexistent'>" + valid); }, "external DTD injection");
        Mutate(valid, "unsupported version", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("version", "2"); });
        Mutate(valid, "invalid preset", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("preset", "99"); });
        Mutate(valid, "case preset", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("preset", "frontierhard"); });
        Mutate(valid, "swarm too low", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("swarm", "0.49"); });
        Mutate(valid, "diplomacy too high", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("diplomacy", "1.51"); });
        Mutate(valid, "crisis negative", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("crisis", "-1"); });
        Mutate(valid, "invalid number", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("swarm", "NaN"); });
        Mutate(valid, "invalid local AI boolean", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("localAi", "1"); });
        Mutate(valid, "missing root attribute", delegate(XmlDocument d) { d.DocumentElement.RemoveAttribute("crisis"); });
        Mutate(valid, "extra root attribute", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "x"); });
        Mutate(valid, "empty root attribute", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("swarm", ""); });
        Mutate(valid, "Anomaly element", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("name", "Anomaly"); });
        Mutate(valid, "duplicate DLC", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("name", "Ideology"); });
        Mutate(valid, "missing DLC", delegate(XmlDocument d) { d.DocumentElement.RemoveChild(d.DocumentElement.FirstChild); });
        Mutate(valid, "extra DLC", delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.DocumentElement.FirstChild.CloneNode(true)); });
        Mutate(valid, "unknown element", delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateElement("other")); });
        Mutate(valid, "nested DLC content", delegate(XmlDocument d) { d.DocumentElement.FirstChild.AppendChild(d.CreateElement("extra")); });
        Mutate(valid, "DLC text", delegate(XmlDocument d) { d.DocumentElement.FirstChild.InnerText = "x"; });
        Mutate(valid, "comment", delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateComment("x")); });
        Mutate(valid, "missing DLC attribute", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).RemoveAttribute("enabled"); });
        Mutate(valid, "extra DLC attribute", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("extra", "x"); });
        Mutate(valid, "invalid detected", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("detected", "True"); });
        Mutate(valid, "invalid enabled", delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("enabled", "0"); });
        Mutate(valid, "namespaced extra element", delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateElement("x", "dlc", "urn:test")); });
    }

    public static int Main()
    {
        TestPresetsAndCombinations();
        TestBoundsAndInvalidInput();
        TestXml();
        Console.WriteLine("CampaignPresetScalingContractModel: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
