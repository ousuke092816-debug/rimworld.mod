using System;
using System.Collections.Generic;
using System.Xml;
using System.IO;
using Inheritance.World;

public static class LiraNarrativeTensionPacingModelTests
{
    static int passed, failed;
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static LiraNarrativeTensionPacingModel Make(string s, int d, int t, int r, int m, int c, IEnumerable<string> dlc) { return new LiraNarrativeTensionPacingModel(s,d,t,r,m,c,dlc); }
    static XmlDocument Parse(string xml) { XmlReaderSettings s = new XmlReaderSettings(); s.DtdProcessing = DtdProcessing.Prohibit; s.XmlResolver = null; XmlDocument d = new XmlDocument(); d.XmlResolver = null; using (XmlReader r = XmlReader.Create(new StringReader(xml), s)) d.Load(r); return d; }
    public static int Main()
    {
        string[] scenarios = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark", "four-fires-one-home", "six-hands-home" };
        string[] beats = { "archive-survey", "seed-supply", "forge-contract", "whitecrown-treaty", "tidering-relief", "skymark-signal", "four-fires-gathering", "six-hands-cooperation" };
        string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int i = 0; i < scenarios.Length; i++) for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlc = new List<string>(); for (int j = 0; j < 4; j++) if ((mask & (1 << j)) != 0) dlc.Add(all[j]);
            LiraNarrativeTensionPacingModel x = Make(scenarios[i], 7, 20, 3, 5, 2, dlc);
            Check(x.ScenarioBeat == beats[i], "beat");
            LiraNarrativeTensionPacingModel a = x.Advance(4);
            Check(a.Day == 11 && a.Tension == 26 && a.CooldownRemaining == 0 && x.Day == 7, "advance");
            string xml = LiraNarrativeTensionPacingXml.Serialize(x);
            LiraNarrativeTensionPacingModel y = LiraNarrativeTensionPacingXml.Deserialize(xml);
            Check(xml == LiraNarrativeTensionPacingXml.Serialize(y) && y.Scenario == x.Scenario && y.Day == 7 && y.Tension == 20 && y.RisePerDay == 3 && y.MercyDays == 5 && y.CooldownRemaining == 2 && String.Join(",", new List<string>(x.Dlcs).ToArray()) == String.Join(",", new List<string>(y.Dlcs).ToArray()), "roundtrip");
        }
        LiraNarrativeTensionPacingModel b = Make("forge", 0, 99, 100, 1, 0, all);
        Check(b.Advance(1).Tension == 100, "cap");
        Check(b.Advance(0).Tension == 99, "zero advance");
        LiraNarrativeTensionPacingModel trial = b.RecordTrial();
        Check(trial.Tension == 0 && trial.CooldownRemaining == 1 && trial.Day == 0, "trial");
        Check(trial.Advance(1).Tension == 0 && trial.Advance(2).Tension == 100, "cooldown boundary");
        Reject(delegate { trial.RecordTrial(); }, "trial in cooldown");
        Check(Make("forge", Int32.MaxValue, 0, 0, 1000000, 1000000, new string[0]).Advance(0).Day == Int32.MaxValue, "max boundaries");
        Reject(delegate { Make(null,0,0,0,1,0,all); }, "null scenario");
        Reject(delegate { Make("Forge",0,0,0,1,0,all); }, "unknown scenario");
        Reject(delegate { Make("forge",-1,0,0,1,0,all); }, "negative day");
        Reject(delegate { Make("forge",0,-1,0,1,0,all); }, "negative tension");
        Reject(delegate { Make("forge",0,101,0,1,0,all); }, "high tension");
        Reject(delegate { Make("forge",0,0,-1,1,0,all); }, "negative rise");
        Reject(delegate { Make("forge",0,0,101,1,0,all); }, "high rise");
        Reject(delegate { Make("forge",0,0,0,0,0,all); }, "low mercy");
        Reject(delegate { Make("forge",0,0,0,1000001,0,all); }, "high mercy");
        Reject(delegate { Make("forge",0,0,0,1,-1,all); }, "negative cooldown");
        Reject(delegate { Make("forge",0,0,0,1,2,all); }, "high cooldown");
        Reject(delegate { Make("forge",0,0,0,1,0,null); }, "null dlcs");
        Reject(delegate { Make("forge",0,0,0,1,0,new string[] { "Anomaly" }); }, "excluded dlc");
        Reject(delegate { Make("forge",0,0,0,1,0,new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        Reject(delegate { Make("forge",0,0,0,1,0,new string[] { null }); }, "null dlc");
        Reject(delegate { b.Advance(-1); }, "negative advance");
        Reject(delegate { Make("forge",Int32.MaxValue,0,0,1,0,all).Advance(1); }, "day overflow");
        Reject(delegate { b.Dlcs.Add("Royalty"); }, "immutable dlcs");
        Reject(delegate { LiraNarrativeTensionPacingXml.Deserialize(null); }, "null xml");
        Reject(delegate { LiraNarrativeTensionPacingXml.Serialize(null); }, "null model");
        string good = LiraNarrativeTensionPacingXml.Serialize(b);
        string otherDigest = LiraNarrativeTensionPacingXml.Digest(Make("forge", 1, 99, 100, 1, 0, all));
        XmlDocument doc = Parse(good); doc.DocumentElement.SetAttribute("day", "01"); doc.DocumentElement.SetAttribute("sha256", otherDigest); string changed = doc.OuterXml;
        Reject(delegate { LiraNarrativeTensionPacingXml.Deserialize(changed); }, "rehashed noncanonical number");
        doc = Parse(good); doc.DocumentElement.SetAttribute("extra", "x"); doc.DocumentElement.SetAttribute("sha256", LiraNarrativeTensionPacingXml.Digest(b)); changed = doc.OuterXml;
        Reject(delegate { LiraNarrativeTensionPacingXml.Deserialize(changed); }, "rehashed extra attribute");
        doc = Parse(good); XmlElement extra = doc.CreateElement("extra"); doc.DocumentElement.AppendChild(extra); doc.DocumentElement.SetAttribute("sha256", LiraNarrativeTensionPacingXml.Digest(b)); changed = doc.OuterXml;
        Reject(delegate { LiraNarrativeTensionPacingXml.Deserialize(changed); }, "rehashed extra element");
        doc = Parse(good); doc.DocumentElement.SetAttribute("beat", "wrong"); doc.DocumentElement.SetAttribute("sha256", LiraNarrativeTensionPacingXml.Digest(b)); changed = doc.OuterXml;
        Reject(delegate { LiraNarrativeTensionPacingXml.Deserialize(changed); }, "rehashed beat");
        doc = Parse(good); ((XmlElement)doc.DocumentElement.FirstChild).SetAttribute("name", "Anomaly"); changed = doc.OuterXml;
        Reject(delegate { LiraNarrativeTensionPacingXml.Deserialize(changed); }, "xml excluded dlc");
        Reject(delegate { LiraNarrativeTensionPacingXml.Deserialize("<!DOCTYPE liraTension [<!ENTITY x 'x'>]>" + good); }, "DTD");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
