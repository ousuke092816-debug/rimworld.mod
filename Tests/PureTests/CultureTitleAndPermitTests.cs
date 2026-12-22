using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class CultureTitleAndPermitTests
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[,] Names = {
            { "Stone Keeper", "Archive Warden", "High Archivist" }, { "Root Keeper", "Grove Warden", "Elder of the Grove" },
            { "Forge Keeper", "Forge Warden", "Master of the Forge" }, { "Crown Envoy", "Crown Steward", "High Steward" },
            { "Tide Keeper", "Harbor Warden", "Tide Councillor" }, { "Sky Envoy", "Sky Warden", "Sky Councillor" } };
        private static XmlDocument Parse(string xml) { XmlDocument d = new XmlDocument(); d.XmlResolver = null; d.LoadXml(xml); return d; }
        private static CultureTitleAndPermitModel Fixture()
        {
            CultureTitleAndPermitModel m = new CultureTitleAndPermitModel("actor", "forge");
            m.GrantFavor("grant", 100, 1); m.EarnNextTitle("title", true, 2);
            m.RequestPermit("permit", CulturalPermit.EnvoyEscort, true, 3); return m;
        }
        private static string Mutate(string xml, string path, string attribute, string value)
        { XmlDocument d = Parse(xml); XmlElement e = (XmlElement)d.SelectSingleNode(path); if (value == null) e.RemoveAttribute(attribute); else e.SetAttribute(attribute, value); return d.OuterXml; }
        private static void Reject(string xml)
        { PureAssert.Throws<Exception>(delegate { CultureTitleAndPermitXmlCodec.Deserialize(xml, "actor", "forge"); }); }
        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("FIX02 titles bind their own faction and require Royalty", delegate {
                XmlDocument titles = Parse(CultureTitleXmlExporter.ExportRoyalTitleDefs()); XmlDocument factions = Parse(Inheritance.World.FactionAndIncidentXmlExporter.ExportDefsXml());
                PureAssert.AreEqual(18, titles.SelectNodes("/Defs/RoyalTitleDef").Count);
                foreach (CulturalTitle title in CulturalTitleCatalogue.Create()) { XmlNode n = titles.SelectSingleNode("/Defs/RoyalTitleDef[defName='" + title.DefName + "']"); string tag = "INH_Title_" + title.Culture; PureAssert.AreEqual("Ludeon.RimWorld.Royalty", n.Attributes["MayRequire"].Value); PureAssert.AreEqual(tag, n.SelectSingleNode("tags/li").InnerText); XmlNodeList matches = factions.SelectNodes("/Defs/FactionDef[royalTitleTags/li='" + tag + "']"); PureAssert.AreEqual(1, matches.Count); PureAssert.AreEqual("Ludeon.RimWorld.Royalty", matches[0].SelectSingleNode("royalTitleTags").Attributes["MayRequire"].Value); }
            });
            runner.Add("Title catalogue count", delegate { PureAssert.AreEqual(18, CulturalTitleCatalogue.Create().Count); });
            for (int c = 0; c < Cultures.Length; c++) for (int t = 1; t <= 3; t++)
            {
                string culture = Cultures[c], name = Names[c, t - 1]; int tier = t;
                runner.Add("Title identity " + culture + tier, delegate { CulturalTitle title = CulturalTitleCatalogue.Find(culture, tier); PureAssert.AreEqual(culture, title.Culture); PureAssert.AreEqual(tier, title.Tier); PureAssert.AreEqual("INH_Title_" + culture + "_" + tier, title.DefName); PureAssert.AreEqual(name, title.English); PureAssert.IsFalse(String.IsNullOrWhiteSpace(title.Japanese)); });
                runner.Add("Title draft " + culture + tier, delegate { XmlDocument d = Parse(CultureTitleXmlExporter.ExportRoyalTitleDefs()); string id = "INH_Title_" + culture + "_" + tier; XmlNodeList nodes = d.SelectNodes("/Defs/RoyalTitleDef[defName='" + id + "']"); PureAssert.AreEqual(1, nodes.Count); XmlNode n = nodes[0]; PureAssert.AreEqual(name, n.SelectSingleNode("label").InnerText); PureAssert.AreEqual((tier * 100).ToString(), n.SelectSingleNode("seniority").InnerText); PureAssert.AreEqual((tier * 5).ToString(), n.SelectSingleNode("favorCost").InnerText); PureAssert.AreEqual("RoyalTitleAwardWorker_Instant", n.SelectSingleNode("awardWorkerClass").InnerText); PureAssert.IsFalse(String.IsNullOrWhiteSpace(n.SelectSingleNode("description").InnerText)); });
                runner.Add("Title language keys " + culture + tier, delegate { CulturalTitle title = CulturalTitleCatalogue.Find(culture, tier); PureAssert.AreEqual(title.English, Parse(CultureTitleXmlExporter.ExportKeyed(false)).SelectSingleNode("/LanguageData/" + title.DefName).InnerText); PureAssert.AreEqual(title.Japanese, Parse(CultureTitleXmlExporter.ExportKeyed(true)).SelectSingleNode("/LanguageData/" + title.DefName).InnerText); });
                runner.Add("Title threshold below " + culture + tier, delegate { CultureTitleAndPermitModel m = new CultureTitleAndPermitModel("actor", culture); for (int i = 1; i < tier; i++) { m.GrantFavor("g" + i, i * 5, i * 2); m.EarnNextTitle("t" + i, true, i * 2 + 1); } m.GrantFavor("last", tier * 5 - 1, 20); string before = m.StateDigest; PureAssert.Throws<InvalidOperationException>(delegate { m.EarnNextTitle("denied", true, 21); }, "InsufficientFavor"); PureAssert.AreEqual(before, m.StateDigest); PureAssert.AreEqual(tier - 1, m.Tier); });
                runner.Add("Title threshold exact " + culture + tier, delegate { CultureTitleAndPermitModel m = new CultureTitleAndPermitModel("actor", culture); for (int i = 1; i <= tier; i++) { m.GrantFavor("g" + i, i * 5, i * 2); m.EarnNextTitle("t" + i, true, i * 2 + 1); } PureAssert.AreEqual(tier, m.Tier); PureAssert.AreEqual(0, m.Favor); });
            }
            runner.Add("Draft and keyed parity", delegate { XmlDocument d = Parse(CultureTitleXmlExporter.ExportRoyalTitleDefs()), a = Parse(CultureTitleXmlExporter.ExportKeyed(false)), b = Parse(CultureTitleXmlExporter.ExportKeyed(true)); PureAssert.AreEqual(18, d.SelectNodes("/Defs/RoyalTitleDef").Count); PureAssert.AreEqual(22, a.DocumentElement.ChildNodes.Count); PureAssert.AreEqual(22, b.DocumentElement.ChildNodes.Count); HashSet<string> names = new HashSet<string>(); foreach (XmlNode n in a.DocumentElement.ChildNodes) { PureAssert.IsTrue(names.Add(n.Name)); XmlNode other = b.SelectSingleNode("/LanguageData/" + n.Name); PureAssert.IsNotNull(other); PureAssert.IsFalse(String.IsNullOrWhiteSpace(n.InnerText)); PureAssert.IsFalse(String.IsNullOrWhiteSpace(other.InnerText)); } });
            runner.Add("Exports exclude excluded DLC", delegate { string[] all = { CultureTitleXmlExporter.ExportRoyalTitleDefs(), CultureTitleXmlExporter.ExportKeyed(false), CultureTitleXmlExporter.ExportKeyed(true), CultureTitleAndPermitXmlCodec.Serialize(Fixture()) }; foreach (string s in all) PureAssert.AreEqual(-1, s.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase)); });
            int[] costs = { 3, 4, 2, 6 }; long[] cooldowns = { 60000, 60000, 60000, 120000 };
            for (int i = 0; i < 4; i++)
            {
                CulturalPermit p = (CulturalPermit)i; int cost = costs[i]; long cooldown = cooldowns[i];
                runner.Add("Permit policy " + p, delegate { PureAssert.AreEqual(cost, CultureTitleAndPermitModel.PermitCost(p)); PureAssert.AreEqual(cooldown, CultureTitleAndPermitModel.PermitCooldown(p)); });
                runner.Add("Permit requires title " + p, delegate { CultureTitleAndPermitModel m = new CultureTitleAndPermitModel("actor", "forge"); m.GrantFavor("g", 100, 0); PureAssert.Throws<InvalidOperationException>(delegate { m.RequestPermit("p", p, true, 1); }, "TitleRequired"); });
                runner.Add("Permit cost and cooldown " + p, delegate { CultureTitleAndPermitModel m = new CultureTitleAndPermitModel("actor", "forge"); m.GrantFavor("g", 100, 0); m.EarnNextTitle("t", true, 1); m.RequestPermit("p", p, true, 2); PureAssert.AreEqual(95 - cost, m.Favor); PureAssert.AreEqual(2L + cooldown, m.NextPermitTick(p)); string before = m.StateDigest; PureAssert.Throws<InvalidOperationException>(delegate { m.RequestPermit("early", p, true, cooldown + 1); }, "Cooldown"); PureAssert.AreEqual(before, m.StateDigest); m.RequestPermit("again", p, true, cooldown + 2); PureAssert.AreEqual(95 - 2 * cost, m.Favor); });
                runner.Add("Permit insufficient favor " + p, delegate { CultureTitleAndPermitModel m = new CultureTitleAndPermitModel("actor", "forge"); m.GrantFavor("g", 5 + cost - 1, 0); m.EarnNextTitle("t", true, 1); PureAssert.Throws<InvalidOperationException>(delegate { m.RequestPermit("p", p, true, 2); }, "InsufficientFavor"); PureAssert.AreEqual(0L, m.NextPermitTick(p)); });
            }
            runner.Add("Royalty off preserves history and resumes", delegate { CultureTitleAndPermitModel m = Fixture(); string before = CultureTitleAndPermitXmlCodec.Serialize(m); PureAssert.Throws<InvalidOperationException>(delegate { m.EarnNextTitle("offtitle", false, 4); }, "RoyaltyInactive"); PureAssert.Throws<InvalidOperationException>(delegate { m.RequestPermit("offpermit", CulturalPermit.TradeTariffWaiver, false, 4); }, "RoyaltyInactive"); PureAssert.AreEqual(before, CultureTitleAndPermitXmlCodec.Serialize(m)); CultureTitleAndPermitModel copy = CultureTitleAndPermitXmlCodec.Deserialize(before, "actor", "forge"); copy.EarnNextTitle("on", true, 4); PureAssert.AreEqual(2, copy.Tier); PureAssert.AreEqual(4, copy.History.Count); for (int i = 0; i < 3; i++) { PureAssert.AreEqual(m.History[i].Kind, copy.History[i].Kind); PureAssert.AreEqual(m.History[i].Cause, copy.History[i].Cause); PureAssert.AreEqual(m.History[i].Value, copy.History[i].Value); PureAssert.AreEqual(m.History[i].Tick, copy.History[i].Tick); } });
            runner.Add("State round trip", delegate { CultureTitleAndPermitModel m = Fixture(); string xml = CultureTitleAndPermitXmlCodec.Serialize(m); CultureTitleAndPermitModel n = CultureTitleAndPermitXmlCodec.Deserialize(xml, "actor", "forge"); PureAssert.AreEqual(xml, CultureTitleAndPermitXmlCodec.Serialize(n)); PureAssert.AreEqual(m.StateDigest, n.StateDigest); PureAssert.AreEqual(m.Favor, n.Favor); PureAssert.AreEqual(m.Tier, n.Tier); PureAssert.AreEqual(m.NextPermitTick(CulturalPermit.EnvoyEscort), n.NextPermitTick(CulturalPermit.EnvoyEscort)); PureAssert.AreEqual(m.History.Count, n.History.Count); });
            runner.Add("Empty state round trip", delegate { CultureTitleAndPermitModel m = new CultureTitleAndPermitModel("actor", "forge"); string xml = CultureTitleAndPermitXmlCodec.Serialize(m); PureAssert.AreEqual(xml, CultureTitleAndPermitXmlCodec.Serialize(CultureTitleAndPermitXmlCodec.Deserialize(xml, "actor", "forge"))); });
            runner.Add("Idempotent retries", delegate { CultureTitleAndPermitModel m = Fixture(); string hash = m.StateDigest; m.GrantFavor("grant", 100, 1); m.EarnNextTitle("title", true, 2); m.RequestPermit("permit", CulturalPermit.EnvoyEscort, true, 3); PureAssert.AreEqual(hash, m.StateDigest); });
            runner.Add("Conflicting cause rejected", delegate { CultureTitleAndPermitModel m = Fixture(); PureAssert.Throws<InvalidOperationException>(delegate { m.GrantFavor("grant", 101, 1); }, "CauseConflict"); });
            runner.Add("Tick regression rejected", delegate { CultureTitleAndPermitModel m = Fixture(); PureAssert.Throws<InvalidOperationException>(delegate { m.GrantFavor("late", 1, 2); }, "TickRegression"); });
            runner.Add("Invalid permit rejected", delegate { PureAssert.Throws<ArgumentOutOfRangeException>(delegate { CultureTitleAndPermitModel.PermitCost((CulturalPermit)4); }); });
            string original = CultureTitleAndPermitXmlCodec.Serialize(Fixture());
            string[,] changes = {
                { "/CultureTitleState", "format", "2" }, { "/CultureTitleState", "actor", "other" }, { "/CultureTitleState", "culture", "skymark" },
                { "/CultureTitleState", "count", "2" }, { "/CultureTitleState", "count", "03" }, { "/CultureTitleState", "count", "-1" },
                { "/CultureTitleState", "digest", "bad" }, { "/CultureTitleState", "extra", "x" }, { "/CultureTitleState", "format", null },
                { "/CultureTitleState", "actor", null }, { "/CultureTitleState", "culture", null }, { "/CultureTitleState", "count", null }, { "/CultureTitleState", "digest", null },
                { "/CultureTitleState/Event[1]", "kind", "Other" }, { "/CultureTitleState/Event[1]", "cause", "bad cause" },
                { "/CultureTitleState/Event[1]", "value", "101" }, { "/CultureTitleState/Event[1]", "value", "0" }, { "/CultureTitleState/Event[1]", "value", "0100" },
                { "/CultureTitleState/Event[1]", "tick", "-1" }, { "/CultureTitleState/Event[1]", "tick", "01" }, { "/CultureTitleState/Event[1]", "tick", "x" },
                { "/CultureTitleState/Event[1]", "extra", "x" }, { "/CultureTitleState/Event[1]", "kind", null }, { "/CultureTitleState/Event[1]", "cause", null },
                { "/CultureTitleState/Event[1]", "value", null }, { "/CultureTitleState/Event[1]", "tick", null },
                { "/CultureTitleState/Event[2]", "value", "2" }, { "/CultureTitleState/Event[2]", "cause", "grant" },
                { "/CultureTitleState/Event[2]", "tick", "0" }, { "/CultureTitleState/Event[3]", "value", "4" },
                { "/CultureTitleState/Event[3]", "value", "TradeTariffWaiver" }, { "/CultureTitleState/Event[3]", "cause", "title" }
            };
            for (int i = 0; i < changes.GetLength(0); i++) { int index = i; runner.Add("State tamper " + i, delegate { Reject(Mutate(original, changes[index, 0], changes[index, 1], changes[index, 2])); }); }
            runner.Add("State rejects DTD", delegate { Reject("<!DOCTYPE CultureTitleState [<!ENTITY x 'x'>]>" + original); });
            runner.Add("State rejects unexpected child", delegate { Reject(original.Replace("</CultureTitleState>", "<Unexpected /></CultureTitleState>")); });
            runner.Add("State rejects nested event", delegate { Reject(original.Replace(" />", "><bad /></Event>")); });
            runner.Add("State rejects malformed XML", delegate { Reject("<CultureTitleState>"); });
            runner.Add("State rejects wrong expected actor", delegate { PureAssert.Throws<FormatException>(delegate { CultureTitleAndPermitXmlCodec.Deserialize(original, "wrong", "forge"); }); });
            runner.Add("State rejects wrong expected culture", delegate { PureAssert.Throws<FormatException>(delegate { CultureTitleAndPermitXmlCodec.Deserialize(original, "actor", "wrong"); }); });
        }
    }
}

