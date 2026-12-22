using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class CultureContentCatalogueTests
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly CultureContentKind[] Kinds = { CultureContentKind.Architecture, CultureContentKind.Weapon, CultureContentKind.Apparel, CultureContentKind.TradeGood };
        private static readonly string[] Prefixes = { "INH_Arch_", "INH_Wep_", "INH_App_", "INH_Good_" };
        private static IList<CultureContentItem> Items() { return SixCultureContentCatalogue.CreateStandard60(); }
        private static CultureContentCatalogueEngine Engine() { return new CultureContentCatalogueEngine(Items()); }
        private static int Verify(string xml, string root) { return CultureContentXmlExporter.VerifyExportedXmlWellFormed(xml, root); }
        private static XmlDocument Parse(string xml) { XmlDocument doc = new XmlDocument(); doc.LoadXml(xml); return doc; }

        private sealed class Fixture
        {
            public string Def = "INH_Arch_Test", Culture = "starmound", Pack = "inheritance.architecture.starmound";
            public CultureContentKind Kind = CultureContentKind.Architecture;
            public TechTierLevel Tier = TechTierLevel.Early;
            public string Ja = "ja", En = "en", DescJa = "desc ja", DescEn = "desc en";
            public int Value = 1, Work = 1, Hp = 1;
            public float Mass = 1;
            public string Research = "Research", Bench = "Bench", Strength = "strong", Tradeoff = "slow";
            public bool Tradable = true;
            public MaterialCostEntry[] Costs = { new MaterialCostEntry("Steel", 1) };
            public CultureContentItem Make()
            {
                return new CultureContentItem(Def, Culture, Pack, Kind, Tier, Ja, En, DescJa, DescEn, "INH_Item_" + Def,
                    Value, Work, Hp, Mass, Research, Bench, Costs, Strength, Tradeoff, Tradable);
            }
        }
        private static void Reject(Action<Fixture> mutate)
        {
            Fixture fixture = new Fixture(); mutate(fixture);
            PureAssert.Throws<ArgumentException>(delegate { new CultureContentCatalogueEngine(new CultureContentItem[] { fixture.Make() }); });
        }
        private static void AddReject(TestSuiteRunner runner, string name, Action<Fixture> mutate)
        { runner.Add("Catalogue reject " + name, delegate { Reject(mutate); }); }
        private static void AddXmlReject(TestSuiteRunner runner, string name, string xml, string root)
        { runner.Add("Catalogue XML reject " + name, delegate { PureAssert.Throws<XmlException>(delegate { Verify(xml, root); }); }); }
        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("Catalogue total", delegate { PureAssert.AreEqual(60, Items().Count); });
            foreach (string cultureValue in Cultures)
            {
                string culture = cultureValue;
                runner.Add("Catalogue structure " + culture, delegate {
                    var items = Engine().GetByCulture(culture); PureAssert.AreEqual(10, items.Count);
                    for (int i = 0; i < Kinds.Length; i++) PureAssert.AreEqual(i == 0 ? 4 : 2, items.Count(x => x.Kind == Kinds[i]));
                });
                runner.Add("Catalogue culture query " + culture, delegate { PureAssert.IsTrue(Engine().GetByCulture(culture).All(x => x.CultureKey == culture)); PureAssert.AreEqual(10, Engine().GetByCulture(culture).Count); });
                runner.Add("Catalogue XML culture " + culture, delegate { PureAssert.AreEqual(10, Verify(CultureContentXmlExporter.ExportThingDefsXml(Items(), culture), "Defs")); });
                foreach (string familyValue in new string[] { "architecture", "arsenal" })
                {
                    string family = familyValue; string pack = "inheritance." + family + "." + culture;
                    runner.Add("Catalogue pack " + pack, delegate { var found = Engine().GetByPack(pack); PureAssert.AreEqual(family == "architecture" ? 4 : 6, found.Count); PureAssert.IsTrue(found.All(x => x.PackId == pack)); });
                }
            }
            runner.Add("Catalogue pack consistency", delegate { foreach (var item in Items()) PureAssert.AreEqual("inheritance." + (item.Kind == CultureContentKind.Architecture ? "architecture." : "arsenal.") + item.CultureKey, item.PackId); });
            runner.Add("Catalogue names and uniqueness", delegate { var names = new HashSet<string>(StringComparer.Ordinal); foreach (var item in Items()) { PureAssert.IsTrue(item.DefName.StartsWith(Prefixes[(int)item.Kind], StringComparison.Ordinal)); PureAssert.IsTrue(names.Add(item.DefName)); } });
            runner.Add("Catalogue no species requirement", delegate { PureAssert.IsTrue(Items().All(x => !x.RequiresHarOrSpecies)); });
            runner.Add("Catalogue Japanese labels", delegate { PureAssert.IsTrue(Items().All(x => !String.IsNullOrWhiteSpace(x.LabelJa))); });
            runner.Add("Catalogue English labels", delegate { PureAssert.IsTrue(Items().All(x => !String.IsNullOrWhiteSpace(x.LabelEn))); });
            runner.Add("Catalogue Japanese descriptions", delegate { PureAssert.IsTrue(Items().All(x => !String.IsNullOrWhiteSpace(x.DescriptionJa))); });
            runner.Add("Catalogue English descriptions", delegate { PureAssert.IsTrue(Items().All(x => !String.IsNullOrWhiteSpace(x.DescriptionEn))); });
            runner.Add("Catalogue strength and tradeoff", delegate { PureAssert.IsTrue(Items().All(x => !String.IsNullOrWhiteSpace(x.StrengthTag) && !String.IsNullOrWhiteSpace(x.TradeoffTag))); });
            runner.Add("Catalogue costs unique and positive", delegate { foreach (var item in Items()) { PureAssert.IsTrue(item.Costs.Count > 0); var names = new HashSet<string>(StringComparer.Ordinal); foreach (var cost in item.Costs) { PureAssert.IsTrue(cost.Count > 0); PureAssert.IsTrue(names.Add(cost.MaterialDefName)); } } });
            runner.Add("Catalogue numeric values positive finite", delegate { PureAssert.IsTrue(Items().All(x => x.MarketValueSilver > 0 && x.WorkToMake > 0 && x.HitPoints > 0 && x.MassKg > 0 && !Single.IsNaN(x.MassKg) && !Single.IsInfinity(x.MassKg))); });
            runner.Add("Catalogue def lookup present", delegate { var item = Items()[0]; PureAssert.AreEqual(item.DefName, Engine().GetByDefName(item.DefName).DefName); });
            runner.Add("Catalogue def lookup missing", delegate { PureAssert.IsNull(Engine().GetByDefName("missing")); });
            runner.Add("Catalogue culture missing", delegate { PureAssert.AreEqual(0, Engine().GetByCulture("missing").Count); });
            runner.Add("Catalogue pack missing", delegate { PureAssert.AreEqual(0, Engine().GetByPack("missing").Count); });
            for (int i = 0; i < Kinds.Length; i++)
            {
                CultureContentKind kind = Kinds[i]; int expected = i == 0 ? 24 : 12;
                runner.Add("Catalogue kind " + kind, delegate { var found = Engine().GetByKind(kind); PureAssert.AreEqual(expected, found.Count); PureAssert.IsTrue(found.All(x => x.Kind == kind)); });
                runner.Add("Catalogue XML kind " + kind, delegate { PureAssert.AreEqual(expected, Verify(CultureContentXmlExporter.ExportThingDefsXml(Items(), null, kind), "Defs")); });
                string wrong = Prefixes[(i + 1) % 4] + "Test"; CultureContentKind selected = kind;
                AddReject(runner, "wrong prefix " + kind, delegate(Fixture f) { f.Kind = selected; f.Pack = selected == CultureContentKind.Architecture ? "inheritance.architecture.starmound" : "inheritance.arsenal.starmound"; f.Def = wrong; });
            }
            runner.Add("Catalogue tradable single pack", delegate { var e = Engine(); string p = "inheritance.architecture.starmound"; var got = e.GetTradableItems(new string[] { p }); PureAssert.AreEqual(4, got.Count); PureAssert.IsTrue(got.All(x => x.AllowTradePurchase && x.PackId == p)); });
            runner.Add("Catalogue tradable multiple packs", delegate { var got = Engine().GetTradableItems(new string[] { "inheritance.architecture.starmound", "inheritance.arsenal.forge" }); PureAssert.AreEqual(10, got.Count); });
            runner.Add("Catalogue tradable empty packs", delegate { PureAssert.AreEqual(0, Engine().GetTradableItems(new string[0]).Count); });
            runner.Add("Catalogue tradable case sensitive", delegate { PureAssert.AreEqual(0, Engine().GetTradableItems(new string[] { "INHERITANCE.ARCHITECTURE.STARMOUND" }).Count); });
            runner.Add("Catalogue tradable excludes prohibited", delegate { Fixture f = new Fixture(); f.Tradable = false; var e = new CultureContentCatalogueEngine(new CultureContentItem[] { f.Make() }); PureAssert.AreEqual(0, e.GetTradableItems(new string[] { f.Pack }).Count); });
            runner.Add("Catalogue tradable null packs", delegate { PureAssert.Throws<ArgumentNullException>(delegate { Engine().GetTradableItems(null); }); });

            runner.Add("Catalogue reject null collection", delegate { PureAssert.Throws<ArgumentNullException>(delegate { new CultureContentCatalogueEngine(null); }); });
            runner.Add("Catalogue reject empty collection", delegate { PureAssert.Throws<ArgumentException>(delegate { new CultureContentCatalogueEngine(new CultureContentItem[0]); }); });
            runner.Add("Catalogue reject null item", delegate { PureAssert.Throws<ArgumentException>(delegate { new CultureContentCatalogueEngine(new CultureContentItem[] { null }); }); });
            runner.Add("Catalogue reject duplicate def", delegate { var item = new Fixture().Make(); PureAssert.Throws<ArgumentException>(delegate { new CultureContentCatalogueEngine(new CultureContentItem[] { item, item }); }); });
            AddReject(runner, "unknown culture", delegate(Fixture f) { f.Culture = "unknown"; });
            AddReject(runner, "pack kind mismatch", delegate(Fixture f) { f.Pack = "inheritance.arsenal.starmound"; });
            AddReject(runner, "pack culture mismatch", delegate(Fixture f) { f.Pack = "inheritance.architecture.forge"; });
            foreach (string invalidValue in new string[] { "", " ", "bad\u0001value" })
            {
                string value = invalidValue; string label = value.Length == 0 ? "empty" : value == " " ? "whitespace" : "control";
                AddReject(runner, "def " + label, delegate(Fixture f) { f.Def = value; });
                AddReject(runner, "research " + label, delegate(Fixture f) { f.Research = value; });
                AddReject(runner, "bench " + label, delegate(Fixture f) { f.Bench = value; });
                AddReject(runner, "strength " + label, delegate(Fixture f) { f.Strength = value; });
                AddReject(runner, "tradeoff " + label, delegate(Fixture f) { f.Tradeoff = value; });
            }
            AddReject(runner, "Japanese label", delegate(Fixture f) { f.Ja = ""; });
            AddReject(runner, "English label", delegate(Fixture f) { f.En = " "; });
            AddReject(runner, "Japanese description", delegate(Fixture f) { f.DescJa = ""; });
            AddReject(runner, "English description", delegate(Fixture f) { f.DescEn = " "; });
            foreach (int badValue in new int[] { 0, -1 })
            {
                int bad = badValue;
                AddReject(runner, "value " + bad, delegate(Fixture f) { f.Value = bad; });
                AddReject(runner, "work " + bad, delegate(Fixture f) { f.Work = bad; });
                AddReject(runner, "hit points " + bad, delegate(Fixture f) { f.Hp = bad; });
                AddReject(runner, "cost count " + bad, delegate(Fixture f) { f.Costs = new MaterialCostEntry[] { new MaterialCostEntry("Steel", bad) }; });
            }
            foreach (float badValue in new float[] { 0, -1, Single.NaN, Single.PositiveInfinity, Single.NegativeInfinity })
            { float bad = badValue; AddReject(runner, "mass " + bad, delegate(Fixture f) { f.Mass = bad; }); }
            AddReject(runner, "empty costs", delegate(Fixture f) { f.Costs = new MaterialCostEntry[0]; });
            AddReject(runner, "null costs", delegate(Fixture f) { f.Costs = null; });
            AddReject(runner, "duplicate material", delegate(Fixture f) { f.Costs = new MaterialCostEntry[] { new MaterialCostEntry("Steel", 1), new MaterialCostEntry("Steel", 2) }; });
            AddReject(runner, "invalid tier", delegate(Fixture f) { f.Tier = (TechTierLevel)99; });
            AddReject(runner, "invalid kind", delegate(Fixture f) { f.Kind = (CultureContentKind)99; });

            runner.Add("Catalogue XML all 60", delegate { PureAssert.AreEqual(60, Verify(CultureContentXmlExporter.ExportThingDefsXml(Items()), "Defs")); });
            runner.Add("Catalogue XML culture and kind", delegate { PureAssert.AreEqual(4, Verify(CultureContentXmlExporter.ExportThingDefsXml(Items(), "starmound", CultureContentKind.Architecture), "Defs")); });
            runner.Add("Catalogue XML empty filter", delegate { PureAssert.Throws<InvalidOperationException>(delegate { CultureContentXmlExporter.ExportThingDefsXml(Items(), "unknown"); }); });
            runner.Add("Catalogue XML deterministic sorted", delegate { var items = Items().ToList(); string expected = CultureContentXmlExporter.ExportThingDefsXml(items); var random = new Random(12345); for (int i = items.Count - 1; i > 0; i--) { int j = random.Next(i + 1); var tmp = items[i]; items[i] = items[j]; items[j] = tmp; } PureAssert.AreEqual(expected, CultureContentXmlExporter.ExportThingDefsXml(items)); var doc = Parse(expected); var names = doc.SelectNodes("/Defs/ThingDef/defName").Cast<XmlNode>().Select(x => x.InnerText).ToArray(); PureAssert.IsTrue(names.SequenceEqual(names.OrderBy(x => x, StringComparer.Ordinal))); });
            runner.Add("Catalogue XML fields and values", delegate { var items = Items().ToDictionary(x => x.DefName); var doc = Parse(CultureContentXmlExporter.ExportThingDefsXml(items.Values)); foreach (XmlElement element in doc.SelectNodes("/Defs/ThingDef")) { var item = items[element["defName"].InnerText]; PureAssert.AreEqual(item.LabelEn, element["label"].InnerText); PureAssert.AreEqual(item.DescriptionEn, element["description"].InnerText); var stats = element["statBases"]; PureAssert.AreEqual(item.HitPoints.ToString(), stats["MaxHitPoints"].InnerText); PureAssert.AreEqual(item.WorkToMake.ToString(), stats["WorkToMake"].InnerText); PureAssert.AreEqual(item.MarketValueSilver.ToString(), stats["MarketValue"].InnerText); PureAssert.AreEqual(item.MassKg.ToString("R", System.Globalization.CultureInfo.InvariantCulture), stats["Mass"].InnerText); var costs = element["costList"]; PureAssert.AreEqual(item.Costs.Count, costs.ChildNodes.Count); foreach (var cost in item.Costs) PureAssert.AreEqual(cost.Count.ToString(), costs[cost.MaterialDefName].InnerText); } });
            runner.Add("Catalogue XML special characters", delegate { Fixture f = new Fixture(); f.En = "A & <B> \"C\""; f.DescEn = "D > E & F"; string xml = CultureContentXmlExporter.ExportThingDefsXml(new CultureContentItem[] { f.Make() }); PureAssert.IsTrue(xml.Contains("&amp;") && xml.Contains("&lt;")); var doc = Parse(xml); PureAssert.AreEqual(f.En, doc.SelectSingleNode("/Defs/ThingDef/label").InnerText); PureAssert.AreEqual(f.DescEn, doc.SelectSingleNode("/Defs/ThingDef/description").InnerText); });
            foreach (bool languageValue in new bool[] { true, false })
            {
                bool japanese = languageValue; string lang = japanese ? "ja" : "en";
                runner.Add("Catalogue keyed XML count " + lang, delegate { PureAssert.AreEqual(120, Verify(CultureContentXmlExporter.ExportKeyedTranslationsXml(Items(), japanese), "LanguageData")); });
                runner.Add("Catalogue keyed XML content " + lang, delegate { var ordered = Items().OrderBy(x => x.DefName, StringComparer.Ordinal).ToArray(); var doc = Parse(CultureContentXmlExporter.ExportKeyedTranslationsXml(Items(), japanese)); var nodes = doc.DocumentElement.ChildNodes.Cast<XmlNode>().ToArray(); PureAssert.AreEqual(120, nodes.Length); for (int i = 0; i < ordered.Length; i++) { var item = ordered[i]; PureAssert.AreEqual(item.TranslationKeyPrefix + "_Label", nodes[i * 2].Name); PureAssert.AreEqual(item.TranslationKeyPrefix + "_Description", nodes[i * 2 + 1].Name); PureAssert.AreEqual(japanese ? item.LabelJa : item.LabelEn, nodes[i * 2].InnerText); PureAssert.AreEqual(japanese ? item.DescriptionJa : item.DescriptionEn, nodes[i * 2 + 1].InnerText); PureAssert.IsFalse(String.IsNullOrWhiteSpace(nodes[i * 2].InnerText)); PureAssert.IsFalse(String.IsNullOrWhiteSpace(nodes[i * 2 + 1].InnerText)); } });
            }
            runner.Add("Catalogue keyed identical key order", delegate { var ja = Parse(CultureContentXmlExporter.ExportKeyedTranslationsXml(Items(), true)); var en = Parse(CultureContentXmlExporter.ExportKeyedTranslationsXml(Items(), false)); PureAssert.IsTrue(ja.DocumentElement.ChildNodes.Cast<XmlNode>().Select(x => x.Name).SequenceEqual(en.DocumentElement.ChildNodes.Cast<XmlNode>().Select(x => x.Name))); });
            runner.Add("Catalogue keyed deterministic shuffled", delegate { var reversed = Items().Reverse().ToArray(); PureAssert.AreEqual(CultureContentXmlExporter.ExportKeyedTranslationsXml(Items(), true), CultureContentXmlExporter.ExportKeyedTranslationsXml(reversed, true)); PureAssert.AreEqual(CultureContentXmlExporter.ExportKeyedTranslationsXml(Items(), false), CultureContentXmlExporter.ExportKeyedTranslationsXml(reversed, false)); });
            AddXmlReject(runner, "DTD", "<!DOCTYPE Defs [<!ENTITY x 'x'>]><Defs>&x;</Defs>", "Defs");
            AddXmlReject(runner, "wrong root", "<Wrong />", "Defs");
            AddXmlReject(runner, "duplicate defName", "<Defs><ThingDef><defName>A</defName></ThingDef><ThingDef><defName>A</defName></ThingDef></Defs>", "Defs");
            AddXmlReject(runner, "duplicate defName field", "<Defs><ThingDef><defName>A</defName><defName>B</defName></ThingDef></Defs>", "Defs");
            AddXmlReject(runner, "duplicate key", "<LanguageData><Key>a</Key><Key>b</Key></LanguageData>", "LanguageData");
            AddXmlReject(runner, "malformed", "<Defs><ThingDef></Defs>", "Defs");
        }
    }
}
