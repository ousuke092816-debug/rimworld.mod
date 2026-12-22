using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class AssetPathFallbackRegistryTests
    {
        private static readonly string Fallback = AssetPathFallbackRegistryModel.CoreFallback;
        private static readonly string[] Tags = { "iconPath", "texPath", "factionIconPath", "expandingIconTexture", "texture" };

        private static AssetPathFallbackRegistryModel Scan(string xml, params string[] inventory)
        { return AssetPathFallbackRegistryModel.Scan(new string[] { xml }, inventory); }

        private static string Element(string tag, string path)
        { return "<Defs><" + tag + ">" + path + "</" + tag + "></Defs>"; }

        private static XmlDocument Parse(string xml)
        {
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            doc.LoadXml(xml);
            return doc;
        }

        // Compute the integrity field independently so semantic validation is tested
        // even when the modified document has a matching digest.
        private static string SignBody(string body)
        {
            string input = "AssetFallbackRegistry:1\n" + Fallback + "\n" + body;
            StringBuilder digest = new StringBuilder();
            using (SHA256 sha = SHA256.Create())
                foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(input)))
                    digest.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return "<assetFallbackRegistry version=\"1\" stateDigest=\"" + digest + "\">" + body + "</assetFallbackRegistry>";
        }

        private static string Entry(string tag, string path, string count, string available)
        { return "<entry tag=\"" + tag + "\" path=\"" + path + "\" count=\"" + count + "\" available=\"" + available + "\" />"; }

        private static void CheckExporter(string xml, string name)
        {
            XmlDocument original = Parse(xml);
            XmlNodeList paths = original.SelectNodes("//iconPath | //texPath | //factionIconPath | //expandingIconTexture | //texture | //siteTexture");
            PureAssert.IsTrue(paths.Count > 0);
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
            HashSet<string> inventory = new HashSet<string>(StringComparer.Ordinal);
            inventory.Add(Fallback);
            foreach (XmlNode path in paths)
            {
                string value = path.InnerText;
                PureAssert.IsTrue(AssetPathFallbackRegistryModel.IsSafePath(value));
                PureAssert.IsFalse(value.EndsWith(".png", StringComparison.OrdinalIgnoreCase));
                PureAssert.IsFalse(value.Contains("\\"));
                PureAssert.IsFalse(value.Contains(".."));
                PureAssert.IsFalse(value.ToLowerInvariant().Contains("anomaly"));
                // siteTexture is inspected for syntax but is not supported by this registry.
                if (path.Name == "siteTexture") continue;
                string key = path.Name + "\n" + value;
                int count;
                counts.TryGetValue(key, out count);
                counts[key] = count + 1;
                inventory.Add(value);
            }
            PureAssert.IsTrue(counts.Count > 0);
            // The inventory is a test fixture, not proof that assets are mounted in game.
            AssetPathFallbackRegistryModel present = AssetPathFallbackRegistryModel.Scan(new string[] { xml }, inventory);
            PureAssert.AreEqual(counts.Count, present.Entries.Count);
            foreach (AssetPathFallbackEntry entry in present.Entries)
            {
                PureAssert.AreEqual(counts[entry.Tag + "\n" + entry.Path], entry.Count);
                PureAssert.IsTrue(entry.Available);
            }
            PureAssert.AreEqual(original.OuterXml, Parse(present.Rewrite(xml, false)).OuterXml);
            AssetPathFallbackRegistryModel missing = Scan(xml, Fallback);
            XmlDocument rewritten = Parse(missing.Rewrite(xml, true));
            XmlNodeList rewrittenPaths = rewritten.SelectNodes("//iconPath | //texPath | //factionIconPath | //expandingIconTexture | //texture | //siteTexture");
            PureAssert.AreEqual(paths.Count, rewrittenPaths.Count);
            bool hasMissing = false;
            for (int i = 0; i < paths.Count; i++)
            {
                string expected = paths[i].Name == "siteTexture" ? paths[i].InnerText : Fallback;
                PureAssert.AreEqual(expected, rewrittenPaths[i].InnerText);
                if (paths[i].Name != "siteTexture" && paths[i].InnerText != Fallback) hasMissing = true;
            }
            if (hasMissing) PureAssert.Throws<InvalidOperationException>(delegate { missing.Rewrite(xml, false); });
            PureAssert.AreEqual(AssetFallbackRegistryXmlCodec.Serialize(missing), AssetFallbackRegistryXmlCodec.Serialize(AssetFallbackRegistryXmlCodec.Deserialize(AssetFallbackRegistryXmlCodec.Serialize(missing))));
            PureAssert.IsFalse(xml.ToLowerInvariant().Contains("anomaly"));
            PureAssert.IsTrue(name.Length > 0);
        }

        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("93B exporter gene XML", delegate { CheckExporter(GeneDefXmlExporter.ExportGeneDefsXml(InheritanceGeneCatalog.CreateInitial48()), "gene"); });
            runner.Add("93B exporter faction XML", delegate { CheckExporter(FactionAndIncidentXmlExporter.ExportDefsXml(), "faction"); });
            runner.Add("93B exporter world XML", delegate { CheckExporter(WorldObjectAndSiteXmlExporter.ExportDefsXml(), "world"); });
            runner.Add("93B exporter culture XML", delegate { CheckExporter(CultureContentXmlExporter.ExportThingDefsXml(SixCultureContentCatalogue.CreateStandard60()), "culture"); });
            runner.Add("93B exporter ideology culture XML", delegate { CheckExporter(CultureIdeologyXmlExporter.ExportDefsXml(), "ideology"); });

            // Each pair exercises the individual tag and path through scan, inventory,
            // normal resolution, placeholder resolution, and codec round trip.
            string[] paths = { "UI/Icons/A", "Things/Item/Steel", "World/Sites/Outpost", "A", "A_B/C-9", "World/WorldObjects/Expanding/Town", "UI/Icons/Gene_1", "Things/Pawn/Animal/A", "X/y/Z", "Resource/Steel", "Folder/123", "a/b_c-d", "Upper/Lower", "One/Two/Three", "0/1", "World/City", "Texture/Thing", "Icons/Faction", "Art/Stone", "Items/Wood", "Long/Asset/Name", "UI/Quest/Icon", "Buildings/Wall", "Pawns/Animal/Body" };
            foreach (string tagValue in Tags) foreach (string pathValue in paths)
            {
                string tag = tagValue, path = pathValue;
                runner.Add("93B resolve " + tag + " " + path, delegate {
                    string xml = Element(tag, path);
                    string[] inventory = path == Fallback ? new string[] { Fallback } : new string[] { Fallback, path };
                    AssetPathFallbackRegistryModel present = Scan(xml, inventory);
                    PureAssert.AreEqual(1, present.Entries.Count);
                    PureAssert.AreEqual(tag, present.Entries[0].Tag);
                    PureAssert.AreEqual(path, present.Entries[0].Path);
                    PureAssert.AreEqual(1, present.Entries[0].Count);
                    PureAssert.IsTrue(present.Entries[0].Available);
                    PureAssert.AreEqual(xml, present.Rewrite(xml, false));
                    AssetPathFallbackRegistryModel missing = Scan(xml, Fallback);
                    PureAssert.AreEqual(Element(tag, Fallback), missing.Rewrite(xml, true));
                    if (path != Fallback) PureAssert.Throws<InvalidOperationException>(delegate { missing.Rewrite(xml, false); });
                    string encoded = AssetFallbackRegistryXmlCodec.Serialize(missing);
                    PureAssert.AreEqual(encoded, AssetFallbackRegistryXmlCodec.Serialize(AssetFallbackRegistryXmlCodec.Deserialize(encoded)));
                });
            }
            runner.Add("93B duplicate counts and tag isolation", delegate {
                string xml = "<Defs><iconPath>A</iconPath><iconPath>A</iconPath><texPath>A</texPath></Defs>";
                AssetPathFallbackRegistryModel model = Scan(xml, Fallback, "A");
                PureAssert.AreEqual(2, model.Entries.Count);
                PureAssert.AreEqual(2, model.Entries[0].Count);
                PureAssert.AreEqual(1, model.Entries[1].Count);
                PureAssert.Throws<InvalidOperationException>(delegate { model.Rewrite(Element("texture", "A"), true); });
            });
            runner.Add("93B sorting and inventory order deterministic", delegate {
                string a = "<Defs><texPath>Z</texPath><iconPath>A</iconPath></Defs>";
                string b = "<Defs><iconPath>A</iconPath><texPath>Z</texPath></Defs>";
                PureAssert.AreEqual(Scan(a, Fallback, "Z", "A").StateDigest, Scan(b, "A", Fallback, "Z").StateDigest);
            });
            runner.Add("93B multiple documents combine counts", delegate {
                AssetPathFallbackRegistryModel model = AssetPathFallbackRegistryModel.Scan(new string[] { Element("iconPath", "A"), Element("iconPath", "A") }, new string[] { Fallback });
                PureAssert.AreEqual(2, model.Entries[0].Count);
            });
            runner.Add("93B read-only entries", delegate {
                AssetPathFallbackRegistryModel model = Scan(Element("iconPath", "A"), Fallback);
                PureAssert.Throws<NotSupportedException>(delegate { model.Entries.Clear(); });
            });
            runner.Add("93B empty documents", delegate {
                AssetPathFallbackRegistryModel model = AssetPathFallbackRegistryModel.Scan(new string[0], new string[] { Fallback });
                PureAssert.AreEqual(0, model.Entries.Count);
                PureAssert.AreEqual("<Defs />", model.Rewrite("<Defs />", false));
                string xml = AssetFallbackRegistryXmlCodec.Serialize(model);
                PureAssert.AreEqual(xml, AssetFallbackRegistryXmlCodec.Serialize(AssetFallbackRegistryXmlCodec.Deserialize(xml)));
            });

            string[] badPaths = { "", ".", "..", "A/../B", "A..B", "A.png", "A.PNG", "A\\B", "/A", "A/", "A//B", " A", "A ", "A B", "A\tB", "A\nB", "A:B", "A?B", "A#B", "A%B", "A*B", "A|B", "A<B", "A\"B" };
            for (int i = 0; i < badPaths.Length; i++)
            {
                string path = badPaths[i]; int index = i;
                runner.Add("93B unsafe path " + index, delegate {
                    PureAssert.IsFalse(AssetPathFallbackRegistryModel.IsSafePath(path));
                    string escaped = System.Security.SecurityElement.Escape(path);
                    PureAssert.Throws<FormatException>(delegate { Scan(Element("iconPath", escaped), Fallback); });
                });
            }
            runner.Add("93B null path", delegate { PureAssert.IsFalse(AssetPathFallbackRegistryModel.IsSafePath(null)); });
            runner.Add("93B null XML collection", delegate { PureAssert.Throws<ArgumentNullException>(delegate { AssetPathFallbackRegistryModel.Scan(null, new string[] { Fallback }); }); });
            runner.Add("93B null inventory", delegate { PureAssert.Throws<ArgumentNullException>(delegate { AssetPathFallbackRegistryModel.Scan(new string[0], null); }); });
            runner.Add("93B missing fallback", delegate { PureAssert.Throws<ArgumentException>(delegate { Scan("<Defs />", "A"); }); });
            runner.Add("93B duplicate inventory", delegate { PureAssert.Throws<ArgumentException>(delegate { Scan("<Defs />", Fallback, Fallback); }); });
            runner.Add("93B unsafe inventory", delegate { PureAssert.Throws<ArgumentException>(delegate { Scan("<Defs />", Fallback, "A.png"); }); });
            runner.Add("93B null document", delegate { PureAssert.Throws<ArgumentNullException>(delegate { Scan(null, Fallback); }); });
            runner.Add("93B malformed XML", delegate { PureAssert.Throws<XmlException>(delegate { Scan("<Defs>", Fallback); }); });
            runner.Add("93B prohibited DTD", delegate { PureAssert.Throws<XmlException>(delegate { Scan("<!DOCTYPE Defs [<!ENTITY x 'A'>]><Defs><iconPath>&x;</iconPath></Defs>", Fallback); }); });
            runner.Add("93B attribute rejected", delegate { PureAssert.Throws<FormatException>(delegate { Scan("<Defs><iconPath bad='x'>A</iconPath></Defs>", Fallback); }); });
            runner.Add("93B namespace rejected", delegate { PureAssert.Throws<FormatException>(delegate { Scan("<Defs xmlns:x='urn:x'><x:iconPath>A</x:iconPath></Defs>", Fallback); }); });
            runner.Add("93B nested path rejected", delegate { PureAssert.Throws<FormatException>(delegate { Scan("<Defs><iconPath><x>A</x></iconPath></Defs>", Fallback); }); });
            runner.Add("93B CDATA rejected", delegate { PureAssert.Throws<FormatException>(delegate { Scan("<Defs><iconPath><![CDATA[A]]></iconPath></Defs>", Fallback); }); });
            runner.Add("93B comment in path rejected", delegate { PureAssert.Throws<FormatException>(delegate { Scan("<Defs><iconPath>A<!--x--></iconPath></Defs>", Fallback); }); });
            runner.Add("93B unregistered path rejected in placeholder mode", delegate { PureAssert.Throws<InvalidOperationException>(delegate { Scan(Element("iconPath", "A"), Fallback).Rewrite(Element("iconPath", "B"), true); }); });
            runner.Add("93B unavailable fallback not inferred from case", delegate { PureAssert.Throws<ArgumentException>(delegate { Scan("<Defs />", Fallback.ToLowerInvariant()); }); });

            string valid = Entry("iconPath", "A", "1", "true");
            string[] badEntries = {
                Entry("unknown", "A", "1", "true"), Entry("iconPath", "A.png", "1", "true"),
                Entry("iconPath", "A", "0", "true"), Entry("iconPath", "A", "-1", "true"),
                Entry("iconPath", "A", "01", "true"), Entry("iconPath", "A", "+1", "true"),
                Entry("iconPath", "A", "2147483648", "true"), Entry("iconPath", "A", "1", "TRUE"),
                Entry("iconPath", "A", "1", "1"), Entry("texture", Fallback, "1", "false"),
                valid + valid, Entry("texPath", "A", "1", "true") + valid,
                valid + Entry("texPath", "A", "1", "false"),
                "<entry tag=\"iconPath\" path=\"A\" count=\"1\" available=\"true\" extra=\"x\" />",
                "<entry tag=\"iconPath\" path=\"A\" count=\"1\" />",
                "<entry tag=\"iconPath\" path=\"A\" count=\"1\" available=\"true\">x</entry>",
                "<other />", "<!--comment-->" + valid
            };
            for (int i = 0; i < badEntries.Length; i++)
            {
                string body = "<entries>" + badEntries[i] + "</entries>"; int index = i;
                runner.Add("93B signed semantic tamper " + index, delegate { PureAssert.Throws<FormatException>(delegate { AssetFallbackRegistryXmlCodec.Deserialize(SignBody(body)); }); });
            }
            runner.Add("93B codec rejects wrong digest", delegate {
                string xml = AssetFallbackRegistryXmlCodec.Serialize(Scan(Element("iconPath", "A"), Fallback));
                PureAssert.Throws<FormatException>(delegate { AssetFallbackRegistryXmlCodec.Deserialize(xml.Replace("path=\"A\"", "path=\"B\"")); });
            });
            runner.Add("93B codec rejects noncanonical whitespace", delegate {
                string xml = AssetFallbackRegistryXmlCodec.Serialize(Scan(Element("iconPath", "A"), Fallback));
                PureAssert.Throws<FormatException>(delegate { AssetFallbackRegistryXmlCodec.Deserialize(xml.Replace("<entries>", "<entries> ")); });
            });
            runner.Add("93B codec rejects version", delegate {
                string xml = AssetFallbackRegistryXmlCodec.Serialize(Scan(Element("iconPath", "A"), Fallback));
                PureAssert.Throws<FormatException>(delegate { AssetFallbackRegistryXmlCodec.Deserialize(xml.Replace("version=\"1\"", "version=\"2\"")); });
            });
            runner.Add("93B codec rejects DTD", delegate { PureAssert.Throws<XmlException>(delegate { AssetFallbackRegistryXmlCodec.Deserialize("<!DOCTYPE assetFallbackRegistry><assetFallbackRegistry />"); }); });
            runner.Add("93B codec null", delegate { PureAssert.Throws<ArgumentNullException>(delegate { AssetFallbackRegistryXmlCodec.Deserialize(null); }); });
            runner.Add("93B codec serialize null", delegate { PureAssert.Throws<ArgumentNullException>(delegate { AssetFallbackRegistryXmlCodec.Serialize(null); }); });
        }
    }
}
