using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class SaveSchemaV10MigrationTests
    {
        private static readonly string[] Tables = { "entities", "pawns", "cities", "goodwill", "silver", "inventory" };

        private static string Fixture(int seed)
        {
            StringBuilder b = new StringBuilder("<InheritanceSnapshot schemaVersion=\"9\" marker=\"keep\">");
            for (int t = 0; t < Tables.Length; t++)
            {
                b.Append('<').Append(Tables[t]).Append(" group=\"").Append(t).Append("\">");
                for (int i = 0; i < (seed + t) % 4; i++)
                {
                    b.Append("<row id=\"").Append(t).Append('_').Append(i).Append("\"");
                    if (t == 4) b.Append(" amount=\"").Append((i + 1).ToString(CultureInfo.InvariantCulture)).Append(".25\"");
                    b.Append("><nested value=\"preserve&amp;more\"/></row>");
                }
                b.Append("<!--keep--></").Append(Tables[t]).Append('>');
            }
            b.Append("<researchIds><li>INH_Research_star-mound-").Append(seed).Append("</li><li>generic-basics</li><li>unchanged</li></researchIds>");
            b.Append("<localizationKeys><li>Key_Desc</li><li>Other</li></localizationKeys></InheritanceSnapshot>");
            return b.ToString();
        }

        private static XmlDocument Parse(string xml)
        {
            XmlDocument d = new XmlDocument();
            d.PreserveWhitespace = true;
            d.XmlResolver = null;
            d.LoadXml(xml);
            return d;
        }

        private static string Digest(string text)
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(text));
                StringBuilder b = new StringBuilder();
                foreach (byte item in bytes) b.Append(item.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }

        private static void Conservation(int seed)
        {
            string input = Fixture(seed);
            SaveSchemaV10MigrationResult result = SaveSchemaV10MigrationModel.Migrate(input, false);
            XmlDocument before = Parse(input), after = Parse(result.Xml);
            int count = 0;
            decimal silver = 0m;
            foreach (string name in Tables)
            {
                XmlElement a = before.DocumentElement[name], b = after.DocumentElement[name];
                PureAssert.AreEqual(a.OuterXml, b.OuterXml);
                foreach (XmlNode row in a.ChildNodes)
                {
                    XmlElement element = row as XmlElement;
                    if (element == null) continue;
                    count++;
                    if (name == "silver") silver += Decimal.Parse(element.GetAttribute("amount"), CultureInfo.InvariantCulture);
                }
            }
            PureAssert.AreEqual(count, result.BeforeCount);
            PureAssert.AreEqual(count, result.AfterCount);
            PureAssert.AreEqual(silver, result.BeforeSilver);
            PureAssert.AreEqual(silver, result.AfterSilver);
            PureAssert.AreEqual("10", after.DocumentElement.GetAttribute("schemaVersion"));
            PureAssert.AreEqual("keep", after.DocumentElement.GetAttribute("marker"));
            PureAssert.AreEqual("INH_Research_star_mound_" + seed, after.DocumentElement["researchIds"].FirstChild.InnerText);
            PureAssert.AreEqual("generic_basics", after.DocumentElement["researchIds"].ChildNodes[1].InnerText);
            PureAssert.AreEqual("Key_Description", after.DocumentElement["localizationKeys"].FirstChild.InnerText);
            PureAssert.AreEqual("0.4.17", after.DocumentElement["ModVersion"].InnerText);
            PureAssert.AreEqual("unknown", after.DocumentElement["DlcEnvironmentSnapshot"]["status"].InnerText);
            PureAssert.IsTrue(result.Changed);
            PureAssert.IsFalse(result.DryRun);
        }

        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string name, Action test) { runner.Add("schema-v10/" + name, test); };
            for (int i = 0; i < 30; i++)
            {
                int seed = i;
                add("conservation-" + seed, delegate { Conservation(seed); });
                add("dry-run-" + seed, delegate {
                    string source = Fixture(seed), original = source;
                    SaveSchemaV10MigrationResult dry = SaveSchemaV10MigrationModel.Migrate(source, true);
                    SaveSchemaV10MigrationResult committed = SaveSchemaV10MigrationModel.Migrate(source, false);
                    PureAssert.AreEqual(original, source);
                    PureAssert.IsTrue(dry.DryRun);
                    PureAssert.IsTrue(dry.Changed);
                    PureAssert.AreEqual(committed.Xml, dry.Xml);
                    PureAssert.AreEqual(committed.BeforeCount, dry.BeforeCount);
                    PureAssert.AreEqual(committed.AfterSilver, dry.AfterSilver);
                    PureAssert.AreEqual(String.Join("|", committed.Changes), String.Join("|", dry.Changes));
                });
                add("idempotent-" + seed, delegate {
                    string upgraded = SaveSchemaV10MigrationModel.Migrate(Fixture(seed), false).Xml;
                    SaveSchemaV10MigrationResult next = SaveSchemaV10MigrationModel.Migrate(upgraded, false);
                    PureAssert.AreEqual(upgraded, next.Xml);
                    PureAssert.IsFalse(next.Changed);
                    PureAssert.AreEqual(0, next.Changes.Count);
                    PureAssert.AreEqual(next.BeforeCount, next.AfterCount);
                    PureAssert.AreEqual(next.BeforeSilver, next.AfterSilver);
                });
                add("rollback-digest-" + seed, delegate {
                    string source = Fixture(seed);
                    string migrated = SaveSchemaV10MigrationModel.Migrate(source, false).Xml;
                    string expected = Parse(migrated).DocumentElement.GetAttribute("rollbackBackupHash");
                    PureAssert.AreEqual(Digest(source), expected);
                    PureAssert.AreNotEqual(expected, Digest(source + " "));
                    PureAssert.AreNotEqual(expected, Digest(source.Replace("schemaVersion=\"9\"", "schemaVersion=\"10\"")));
                });
            }
            foreach (string item in Tables)
            {
                string name = item;
                add("missing-" + name, delegate {
                    XmlDocument d = Parse(Fixture(1)); d.DocumentElement.RemoveChild(d.DocumentElement[name]);
                    PureAssert.Throws<FormatException>(delegate { SaveSchemaV10MigrationModel.Migrate(d.OuterXml, false); });
                });
                add("duplicate-" + name, delegate {
                    XmlDocument d = Parse(Fixture(1)); d.DocumentElement.AppendChild(d.DocumentElement[name].CloneNode(true));
                    PureAssert.Throws<FormatException>(delegate { SaveSchemaV10MigrationModel.Migrate(d.OuterXml, false); });
                });
            }
            int[] unsupported = { 0, 1, 8, 11, 12, 100, Int32.MaxValue };
            foreach (int item in unsupported)
            {
                int version = item;
                add("unsupported-" + version, delegate {
                    string xml = Fixture(1).Replace("schemaVersion=\"9\"", "schemaVersion=\"" + version.ToString(CultureInfo.InvariantCulture) + "\"");
                    PureAssert.Throws<NotSupportedException>(delegate { SaveSchemaV10MigrationModel.Migrate(xml, false); });
                });
            }
            string[] invalidVersions = { "", "-1", "+9", " 9", "9.0", "999999999999999999999999" };
            foreach (string item in invalidVersions)
            {
                string value = item;
                add("invalid-version-" + value, delegate {
                    string xml = Fixture(1).Replace("schemaVersion=\"9\"", "schemaVersion=\"" + value + "\"");
                    PureAssert.Throws<FormatException>(delegate { SaveSchemaV10MigrationModel.Migrate(xml, false); });
                });
            }
            string[] badAmounts = { "", " ", "NaN", "1,000", "1e3", "1.2.3", " 3", "3 ", "999999999999999999999999999999999999" };
            foreach (string item in badAmounts)
            {
                string value = item;
                add("invalid-silver-" + value, delegate {
                    string xml = Fixture(1).Replace("amount=\"1.25\"", "amount=\"" + value + "\"");
                    PureAssert.Throws<FormatException>(delegate { SaveSchemaV10MigrationModel.Migrate(xml, false); });
                });
            }
            add("missing-silver-amount", delegate { PureAssert.Throws<FormatException>(delegate { SaveSchemaV10MigrationModel.Migrate(Fixture(1).Replace(" amount=\"1.25\"", ""), false); }); });
            add("null", delegate { PureAssert.Throws<ArgumentNullException>(delegate { SaveSchemaV10MigrationModel.Migrate(null, false); }); });
            add("dtd-internal", delegate { PureAssert.Throws<XmlException>(delegate { SaveSchemaV10MigrationModel.Migrate("<!DOCTYPE InheritanceSnapshot [<!ENTITY x 'value'>]>" + Fixture(1), false); }); });
            add("dtd-external", delegate { PureAssert.Throws<XmlException>(delegate { SaveSchemaV10MigrationModel.Migrate("<!DOCTYPE InheritanceSnapshot SYSTEM 'file:///nonexistent'>" + Fixture(1), false); }); });
            add("wrong-root", delegate { PureAssert.Throws<FormatException>(delegate { SaveSchemaV10MigrationModel.Migrate(Fixture(1).Replace("InheritanceSnapshot", "Other"), false); }); });
            add("namespace-root", delegate { PureAssert.Throws<FormatException>(delegate { SaveSchemaV10MigrationModel.Migrate(Fixture(1).Replace("<InheritanceSnapshot ", "<InheritanceSnapshot xmlns=\"urn:other\" "), false); }); });
            add("malformed-xml", delegate { PureAssert.Throws<XmlException>(delegate { SaveSchemaV10MigrationModel.Migrate(Fixture(1) + "<", false); }); });
            add("research-collision", delegate { PureAssert.Throws<FormatException>(delegate { SaveSchemaV10MigrationModel.Migrate(Fixture(1).Replace("<li>unchanged</li>", "<li>INH_Research_star_mound_1</li>"), false); }); });
            add("localization-collision", delegate { PureAssert.Throws<FormatException>(delegate { SaveSchemaV10MigrationModel.Migrate(Fixture(1).Replace("<li>Other</li>", "<li>Key_Description</li>"), false); }); });
            add("invalid-research-defname", delegate { PureAssert.Throws<FormatException>(delegate { SaveSchemaV10MigrationModel.Migrate(Fixture(1).Replace("INH_Research_star-mound-1", "INH_Research_bad-id!"), false); }); });
            add("research-entry-attribute", delegate { PureAssert.Throws<FormatException>(delegate { SaveSchemaV10MigrationModel.Migrate(Fixture(1).Replace("<li>unchanged</li>", "<li bad=\"1\">unchanged</li>"), false); }); });
            add("research-entry-nested", delegate { PureAssert.Throws<FormatException>(delegate { SaveSchemaV10MigrationModel.Migrate(Fixture(1).Replace("<li>unchanged</li>", "<li><x/></li>"), false); }); });
            add("research-entry-wrong-name", delegate { PureAssert.Throws<FormatException>(delegate { SaveSchemaV10MigrationModel.Migrate(Fixture(1).Replace("<li>unchanged</li>", "<other>unchanged</other>"), false); }); });
            add("duplicate-research-list", delegate { PureAssert.Throws<FormatException>(delegate { SaveSchemaV10MigrationModel.Migrate(Fixture(1).Replace("</researchIds>", "</researchIds><researchIds/>"), false); }); });
            add("existing-metadata-preserved", delegate {
                string source = Fixture(1).Replace("</InheritanceSnapshot>", "<ModVersion>old</ModVersion><DlcEnvironmentSnapshot><status>known</status></DlcEnvironmentSnapshot></InheritanceSnapshot>").Replace("schemaVersion=\"9\"", "schemaVersion=\"9\" rollbackBackupHash=\"existing\"");
                XmlElement root = Parse(SaveSchemaV10MigrationModel.Migrate(source, false).Xml).DocumentElement;
                PureAssert.AreEqual("old", root["ModVersion"].InnerText);
                PureAssert.AreEqual("known", root["DlcEnvironmentSnapshot"]["status"].InnerText);
                PureAssert.AreEqual("existing", root.GetAttribute("rollbackBackupHash"));
            });
            add("v10-original-bytes", delegate {
                string xml = "<?xml version=\"1.0\"?>\n" + Fixture(2).Replace("schemaVersion=\"9\"", "schemaVersion=\"10\"");
                SaveSchemaV10MigrationResult result = SaveSchemaV10MigrationModel.Migrate(xml, true);
                PureAssert.AreEqual(xml, result.Xml); PureAssert.IsTrue(result.DryRun); PureAssert.IsFalse(result.Changed); PureAssert.AreEqual(0, result.Changes.Count);
            });
        }
    }
}
