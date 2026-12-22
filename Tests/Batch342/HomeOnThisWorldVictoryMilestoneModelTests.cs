using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.IO;
using Inheritance.Colony;

public static class HomeOnThisWorldVictoryMilestoneModelTests
{
    static int passed, failed;
    static readonly string[] articles = { "charter_open_hearth", "charter_living_archive", "charter_mutual_shield", "charter_fair_water_trade", "charter_ethical_genes", "charter_eternal_home" };
    static readonly string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static HomeOnThisWorldPillar[] Pillars(bool complete) { HomeOnThisWorldPillar[] p = new HomeOnThisWorldPillar[6]; for (int i = 0; i < 6; i++) p[i] = new HomeOnThisWorldPillar("p" + i, complete ? 1 : 0, 1); return p; }
    static HomeOnThisWorldVictoryMilestoneModel Make(HomeOnThisWorldPillar[] p, IEnumerable<string> d, IEnumerable<string> c, HomeOnThisWorldEnding e, bool declared) { return new HomeOnThisWorldVictoryMilestoneModel(p, d, "Home & World", c, e, declared); }
    static string[] Charter(int a, int b, int c) { return new string[] { articles[a], articles[b], articles[c] }; }
    static string Rehash(XmlDocument doc) { string payload = doc.DocumentElement.FirstChild.OuterXml; byte[] hash; using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload)); StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2")); doc.DocumentElement.SetAttribute("sha256", b.ToString()); return doc.OuterXml; }
    static XmlDocument Parse(string xml) { XmlReaderSettings s = new XmlReaderSettings(); s.DtdProcessing = DtdProcessing.Prohibit; s.XmlResolver = null; XmlDocument d = new XmlDocument(); d.XmlResolver = null; using (StringReader r = new StringReader(xml)) using (XmlReader x = XmlReader.Create(r, s)) d.Load(x); return d; }
    static void Mutate(string xml, Action<XmlDocument> change, string name) { XmlDocument d = Parse(xml); change(d); string changed = Rehash(d); Reject(delegate { HomeOnThisWorldVictoryMilestoneModel.FromXml(changed); }, name); }
    public static int Main() {
        for (int mask = 0; mask < 16; mask++) for (int e = 0; e < 3; e++) for (int a = 0; a < 6; a++) for (int b = a + 1; b < 6; b++) for (int c = b + 1; c < 6; c++) {
            List<string> ds = new List<string>(); for (int j = 0; j < 4; j++) if ((mask & (1 << j)) != 0) ds.Add(dlcs[j]);
            HomeOnThisWorldVictoryMilestoneModel m = Make(Pillars(true), ds, Charter(a,b,c), (HomeOnThisWorldEnding)e, false);
            Check(m.Ready && !m.Declared && m.Dlcs.Count == ds.Count, "state");
            HomeOnThisWorldVictoryMilestoneModel n = m.Declare(); Check(n.Declared && n.GetEnding() == (HomeOnThisWorldEnding)e && !m.Declared, "declare");
            string xml = n.ToXml(); HomeOnThisWorldVictoryMilestoneModel copy = HomeOnThisWorldVictoryMilestoneModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Digest() == n.Digest(), "roundtrip");
        }
        HomeOnThisWorldVictoryMilestoneModel incomplete = Make(Pillars(false), dlcs, Charter(0,1,2), HomeOnThisWorldEnding.Federation, false);
        Check(!incomplete.Ready, "incomplete"); Reject(delegate { incomplete.Declare(); }, "premature declaration"); Reject(delegate { incomplete.GetEnding(); }, "ending before declaration");
        Reject(delegate { Make(Pillars(false), dlcs, Charter(0,1,2), 0, true); }, "declared incomplete");
        HomeOnThisWorldVictoryMilestoneModel ready = Make(Pillars(true), dlcs, Charter(0,1,2), 0, true); Reject(delegate { ready.Declare(); }, "double declaration");
        Check(new HomeOnThisWorldPillar("x", 0, int.MaxValue).Progress == 0, "min progress"); Check(new HomeOnThisWorldPillar("x", int.MaxValue, int.MaxValue).Complete, "max progress");
        Reject(delegate { new HomeOnThisWorldPillar(null, 0, 1); }, "null id"); Reject(delegate { new HomeOnThisWorldPillar("", 0, 1); }, "empty id"); Reject(delegate { new HomeOnThisWorldPillar(" x", 0, 1); }, "untrimmed id"); Reject(delegate { new HomeOnThisWorldPillar("x\u0001", 0, 1); }, "invalid XML char"); Reject(delegate { new HomeOnThisWorldPillar("x", -1, 1); }, "negative progress"); Reject(delegate { new HomeOnThisWorldPillar("x", 2, 1); }, "over progress"); Reject(delegate { new HomeOnThisWorldPillar("x", 0, 0); }, "zero target");
        Reject(delegate { Make(null, dlcs, Charter(0,1,2), 0, false); }, "null pillars"); Reject(delegate { Make(Pillars(true), null, Charter(0,1,2), 0, false); }, "null dlcs"); Reject(delegate { Make(Pillars(true), dlcs, null, 0, false); }, "null charter"); Reject(delegate { Make(new HomeOnThisWorldPillar[5], dlcs, Charter(0,1,2), 0, false); }, "pillar count");
        HomeOnThisWorldPillar[] duplicate = Pillars(true); duplicate[1] = duplicate[0]; Reject(delegate { Make(duplicate, dlcs, Charter(0,1,2), 0, false); }, "duplicate pillar");
        Reject(delegate { Make(Pillars(true), new string[] { "Anomaly" }, Charter(0,1,2), 0, false); }, "unsupported DLC"); Reject(delegate { Make(Pillars(true), new string[] { "Royalty", "Royalty" }, Charter(0,1,2), 0, false); }, "duplicate DLC"); Reject(delegate { Make(Pillars(true), dlcs, new string[] { articles[0], articles[0], articles[1] }, 0, false); }, "duplicate charter"); Reject(delegate { Make(Pillars(true), dlcs, new string[] { articles[0], articles[1], "unknown" }, 0, false); }, "unknown charter"); Reject(delegate { Make(Pillars(true), dlcs, Charter(0,1,2), (HomeOnThisWorldEnding)3, false); }, "ending range");
        string valid = ready.ToXml();
        Reject(delegate { HomeOnThisWorldVictoryMilestoneModel.FromXml(null); }, "null xml"); Reject(delegate { HomeOnThisWorldVictoryMilestoneModel.FromXml(valid.Replace("Home &amp; World", "other")); }, "digest mismatch");
        Reject(delegate { HomeOnThisWorldVictoryMilestoneModel.FromXml("<!DOCTYPE Snapshot [<!ENTITY x 'x'>]>" + valid); }, "DTD");
        Mutate(valid, delegate(XmlDocument d) { d.DocumentElement.FirstChild.Attributes["version"].Value = "2"; }, "version");
        Mutate(valid, delegate(XmlDocument d) { d.DocumentElement.FirstChild.Attributes["ending"].Value = "invalid"; }, "ending");
        Mutate(valid, delegate(XmlDocument d) { d.DocumentElement.FirstChild.Attributes["declared"].Value = "invalid"; }, "declared");
        Mutate(valid, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("extra", "x"); }, "extra attribute");
        Mutate(valid, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//Pillar")).SetAttribute("target", "0"); }, "bad target");
        Mutate(valid, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//Pillar")).SetAttribute("progress", "2"); }, "bad progress");
        Mutate(valid, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//Dlc")).SetAttribute("id", "Anomaly"); }, "unsupported XML DLC");
        Mutate(valid, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//Charter")).SetAttribute("id", "unknown"); }, "unknown XML charter");
        Mutate(valid, delegate(XmlDocument d) { XmlNode p = d.SelectSingleNode("//Pillar"); p.ParentNode.RemoveChild(p); }, "missing pillar");
        Mutate(valid, delegate(XmlDocument d) { d.DocumentElement.FirstChild.AppendChild(d.CreateElement("Unknown")); }, "unknown element");
        Mutate(valid, delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//Pillar")).SetAttribute("extra", "x"); }, "item extra attribute");
        Mutate(valid, delegate(XmlDocument d) { d.SelectSingleNode("//Pillar").AppendChild(d.CreateElement("nested")); }, "nested item");
        Console.WriteLine("passed=" + passed + " failed=" + failed); return failed == 0 ? 0 : 1;
    }
}
