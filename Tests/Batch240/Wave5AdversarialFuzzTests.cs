using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;
using Inheritance.World;
using Inheritance.Colony;

// Offline tests of the seven independent XML codecs, not RimWorld's Scribe runtime.
public static class Wave5AdversarialFuzzTests
{
    private static int passed, failed;
    private static readonly string[] Dlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    private static readonly string[] Order = { "inheritance.core", "inheritance.world", "inheritance.colony" };

    private static string[] Fixtures()
    {
        List<CampaignDlcState> states = new List<CampaignDlcState>();
        foreach (string d in Dlc) states.Add(new CampaignDlcState(d, true, true));
        WorkshopContractPack[] packs = new WorkshopContractPack[3];
        for (int i = 0; i < 3; i++) packs[i] = new WorkshopContractPack(Order[i], "0.4.17", "1.7.5037", new string[0]);
        WorkshopContractDocument[] docs = new WorkshopContractDocument[4];
        docs[0] = new WorkshopContractDocument("ja", "faq", "text", "0.4.17", "1.7.5037", true, Order, Dlc);
        docs[1] = new WorkshopContractDocument("en", "faq", "text", "0.4.17", "1.7.5037", true, Order, Dlc);
        docs[2] = new WorkshopContractDocument("ja", "description", "text", "0.4.17", "1.7.5037", true, Order, Dlc);
        docs[3] = new WorkshopContractDocument("en", "description", "text", "0.4.17", "1.7.5037", true, Order, Dlc);
        return new string[] {
            new SwarmFourStageMembraneModel(500, 50, 50, new string[] { "Starmound" }, Dlc).ToXml(),
            new GenerationalLineageContinuityModel(Dlc).Register(0, "e1", "p1", "Founder", "starmound", LineageRole.Founder, null).ToXml(),
            new CityHospitalityAndMarketCycleModel(0, Dlc).Invite("guest", "starmound", 120).ToXml(),
            CampaignPresetScalingContractModel.FromPreset(CampaignScalingPreset.StandardSphere, states).ToXml(),
            new SixSpeciesHairManifestModel(Dlc).SerializeXml(),
            WorkshopReleaseMetadataContractModel.Serialize(new WorkshopReleaseMetadataSnapshot(packs, docs)),
            new DelegatedCrisisLogisticsTimingModel(0, 35, 10, 2, 2, Dlc, new CrisisLogisticsAssignment[0], new CrisisLogisticsEvent[0], new CrisisLogisticsSpecialty[0]).Assign(new CrisisLogisticsAssignment("pawn", 0, false, false, 5, CrisisLogisticsPassion.Major, 0)).Serialize()
        };
    }

    private static string RoundTrip(int model, string xml)
    {
        switch (model) {
            case 0: return SwarmFourStageMembraneModel.FromXml(xml).ToXml();
            case 1: return GenerationalLineageContinuityModel.FromXml(xml).ToXml();
            case 2: return CityHospitalityAndMarketCycleModel.FromXml(xml).ToXml();
            case 3: return CampaignPresetScalingContractModel.FromXml(xml).ToXml();
            case 4: return SixSpeciesHairManifestModel.DeserializeXml(xml).SerializeXml();
            case 5: return WorkshopReleaseMetadataContractModel.Serialize(WorkshopReleaseMetadataContractModel.Deserialize(xml));
            case 6: return DelegatedCrisisLogisticsTimingModel.Deserialize(xml).Serialize();
            default: throw new ArgumentOutOfRangeException("model");
        }
    }

    private static void Reject(int model, string xml, string label)
    {
        try { RoundTrip(model, xml); failed++; Console.WriteLine("FAIL accepted model={0} {1}", model + 227, label); }
        catch (Exception e) {
            if (e is ArgumentException || e is XmlException || e is InvalidOperationException || e is FormatException || e is NotSupportedException || e is OverflowException || e is InvalidDataException) passed++;
            else { failed++; Console.WriteLine("FAIL unexpected model={0} {1}: {2}", model + 227, label, e); }
        }
    }

    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
        using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
        return doc;
    }
    private static string Hash(string text)
    {
        StringBuilder result = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(text))) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return result.ToString();
    }
    private sealed class Utf8Writer : StringWriter { public override Encoding Encoding { get { return new UTF8Encoding(false); } } }
    private static string Render(XmlDocument doc)
    {
        XmlWriterSettings s = new XmlWriterSettings(); s.Indent = true; s.NewLineChars = "\n"; s.NewLineHandling = NewLineHandling.None;
        using (Utf8Writer w = new Utf8Writer()) { using (XmlWriter x = XmlWriter.Create(w, s)) doc.WriteTo(x); return w.ToString(); }
    }
    private static string Rehash(int model, XmlDocument doc)
    {
        XmlElement root = doc.DocumentElement;
        if (model == 4) {
            XmlNode digest = root.SelectSingleNode("sha256"); root.RemoveChild(digest); digest.InnerText = Hash(Render(doc)); root.AppendChild(digest); return Render(doc);
        }
        if (model == 2 || model == 5 || model == 6) {
            string payload = model == 2 ? root.FirstChild.OuterXml : model == 5 ? root.SelectSingleNode("contract").OuterXml : root.InnerXml;
            root.SetAttribute(model == 6 ? "digest" : "sha256", Hash(payload)); return doc.OuterXml;
        }
        string attr = model == 1 ? "digest" : "sha256"; root.RemoveAttribute(attr); string hash = Hash(doc.OuterXml); root.SetAttribute(attr, hash); return doc.OuterXml;
    }
    private static void Set(XmlDocument d, string path, string attr, string value)
    {
        XmlElement node = d.SelectSingleNode(path) as XmlElement;
        if (node == null) throw new InvalidOperationException("Missing fixture " + path);
        node.SetAttribute(attr, value);
    }
    private static void Text(XmlDocument d, string path, string value)
    {
        XmlNode node = d.SelectSingleNode(path); if (node == null) throw new InvalidOperationException("Missing fixture " + path); node.InnerText = value;
    }
    private static void Duplicate(XmlDocument d, string path)
    {
        XmlNode node = d.SelectSingleNode(path); if (node == null) throw new InvalidOperationException("Missing fixture " + path); node.ParentNode.AppendChild(node.CloneNode(true));
    }
    private static void Mutate(int m, string xml, string label, Action<XmlDocument> action)
    {
        XmlDocument doc = Parse(xml); action(doc); Reject(m, Rehash(m, doc), "rehashed " + label);
    }
    private static string InsertDtd(string xml, string dtd)
    {
        int end = xml.StartsWith("<?xml", StringComparison.Ordinal) ? xml.IndexOf("?>", StringComparison.Ordinal) + 2 : 0;
        return xml.Insert(end, dtd);
    }
    private static void Common(int m, string valid)
    {
        string root = Parse(valid).DocumentElement.Name;
        string[] dtd = {
            "<!DOCTYPE " + root + " [<!ENTITY a 'expanded'>]>",
            "<!DOCTYPE " + root + " [<!ENTITY a 'x'><!ENTITY b '&a;&a;&a;'>]>",
            "<!DOCTYPE " + root + " SYSTEM 'file:///nonexistent-240b.dtd'>",
            "<!DOCTYPE " + root + " [<!ENTITY a SYSTEM 'file:///nonexistent-240b.txt'>]>"
        };
        for (int i = 0; i < dtd.Length; i++) {
            string attack = valid;
            if (i == 1 || i == 3) {
                int end = attack.LastIndexOf("</" + root + ">", StringComparison.Ordinal);
                if (end < 0) throw new InvalidOperationException("Missing root closing tag");
                attack = attack.Insert(end, i == 1 ? "&b;" : "&a;");
            }
            Reject(m, InsertDtd(attack, dtd[i]), "DTD " + i);
        }
        string[] malformed = { null, "", " ", "<", "<x>", "</x>", "<x></y>", "<x><y></x>", "<x a=1/>", "<x a=\"1\" a=\"2\"/>", "<x>&unknown;</x>", "<x>&#0;</x>", "<x><!--", "<x><![CDATA[", "<x><?bad", "<x/>\u0001", "<x/><y/>", "<x a='unterminated />", "<x>&#x110000;</x>", "<x xmlns:p=''><p:y/></x>" };
        for (int i = 0; i < malformed.Length; i++) Reject(m, malformed[i], "malformed " + i);
    }
    private static void Targeted(string[] f)
    {
        Mutate(0,f[0],"threat minimum",delegate(XmlDocument d){ Set(d,"/*","threat","-2147483648"); });
        Mutate(0,f[0],"threat overflow",delegate(XmlDocument d){ Set(d,"/*","threat","2147483648"); });
        Mutate(0,f[0],"empty research",delegate(XmlDocument d){ Set(d,"/*","research",""); });
        Mutate(0,f[0],"Anomaly",delegate(XmlDocument d){ Set(d,"//Dlc","name","Anomaly"); });
        Mutate(0,f[0],"duplicate pact",delegate(XmlDocument d){ Duplicate(d,"//Pact"); });
        Mutate(1,f[1],"negative tick",delegate(XmlDocument d){ Set(d,"//event","tick","-1"); });
        Mutate(1,f[1],"tick overflow",delegate(XmlDocument d){ Set(d,"//event","tick","9223372036854775808"); });
        Mutate(1,f[1],"noncanonical culture",delegate(XmlDocument d){ Set(d,"//event","v2","Starmound"); });
        Mutate(1,f[1],"Anomaly",delegate(XmlDocument d){ Set(d,"//dlc","name","Anomaly"); });
        Mutate(1,f[1],"duplicate event",delegate(XmlDocument d){ Duplicate(d,"//event"); });
        Mutate(2,f[2],"negative day",delegate(XmlDocument d){ Set(d,"//hospitality","day","-1"); });
        Mutate(2,f[2],"day overflow",delegate(XmlDocument d){ Set(d,"//hospitality","day","2147483648"); });
        Mutate(2,f[2],"noncanonical culture",delegate(XmlDocument d){ Set(d,"//guest","culture","Starmound"); });
        Mutate(2,f[2],"Anomaly",delegate(XmlDocument d){ Set(d,"//item","name","Anomaly"); });
        Mutate(2,f[2],"duplicate guest",delegate(XmlDocument d){ Duplicate(d,"//guest"); });
        Mutate(3,f[3],"negative scaling",delegate(XmlDocument d){ Set(d,"/*","swarm","-1"); });
        Mutate(3,f[3],"numeric overflow",delegate(XmlDocument d){ Set(d,"/*","swarm","99999999999999999999999999999999999999"); });
        Mutate(3,f[3],"empty scaling",delegate(XmlDocument d){ Set(d,"/*","swarm",""); });
        Mutate(3,f[3],"Anomaly",delegate(XmlDocument d){ Set(d,"/*/*[1]","name","Anomaly"); });
        Mutate(3,f[3],"duplicate DLC",delegate(XmlDocument d){ Duplicate(d,"/*/*[1]"); });
        Mutate(4,f[4],"Anomaly",delegate(XmlDocument d){ Text(d,"//dlc/pack[1]","Anomaly"); });
        Mutate(4,f[4],"empty label",delegate(XmlDocument d){ Text(d,"//styles/style[1]/label",""); });
        Mutate(4,f[4],"noncanonical culture",delegate(XmlDocument d){ Text(d,"//styles/style[1]/cultures/culture[1]","starmound"); });
        Mutate(4,f[4],"duplicate style ID",delegate(XmlDocument d){ Set(d,"//styles/style[2]","id",((XmlElement)d.SelectSingleNode("//styles/style[1]")).GetAttribute("id")); });
        Mutate(5,f[5],"Anomaly",delegate(XmlDocument d){ Text(d,"//documents/document[1]//item[text()='Biotech']","Anomaly"); });
        Mutate(5,f[5],"empty pack ID",delegate(XmlDocument d){ Text(d,"//packs/pack[1]/id",""); });
        Mutate(5,f[5],"duplicate pack ID",delegate(XmlDocument d){ Text(d,"//packs/pack[2]/id",d.SelectSingleNode("//packs/pack[1]/id").InnerText); });
        Mutate(5,f[5],"invalid boolean",delegate(XmlDocument d){ Text(d,"//zeroDlc[1]","TRUE"); });
        Mutate(6,f[6],"Anomaly",delegate(XmlDocument d){ Set(d,"//dlc[1]","name","Anomaly"); });
        Mutate(6,f[6],"negative stock",delegate(XmlDocument d){ Set(d,"//*[@steel]","steel","-1"); });
        Mutate(6,f[6],"stock overflow",delegate(XmlDocument d){ Set(d,"//*[@steel]","steel","2147483648"); });
        Mutate(6,f[6],"duplicate assignment",delegate(XmlDocument d){ Duplicate(d,"//assignment"); });
    }
    public static int Main()
    {
        try {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            string[] fixtures = Fixtures();
            for (int i = 0; i < fixtures.Length; i++) {
                if (RoundTrip(i, fixtures[i]) != fixtures[i] || Rehash(i, Parse(fixtures[i])) != fixtures[i]) throw new InvalidOperationException("Baseline/digest mismatch model " + (i + 227));
                Common(i, fixtures[i]);
            }
            Targeted(fixtures);
        } catch (Exception e) { failed++; Console.WriteLine("HARNESS ERROR: " + e); }
        Console.WriteLine("Batch 240b: passed={0} failed={1} total={2} expected=200", passed, failed, passed + failed);
        return failed == 0 && passed == 200 ? 0 : 1;
    }
}
