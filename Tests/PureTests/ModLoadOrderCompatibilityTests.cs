using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class ModLoadOrderCompatibilityTests
    {
        private const string Game = "ludeon.rimworld";
        private const string Core = "inheritance.core";
        private const string Har = "erdelf.humanoidalienraces";
        private const string Biotech = "ludeon.rimworld.biotech";
        private const string Excluded = "ludeon.rimworld.anomaly";
        private static readonly string[] Dlcs = { "ludeon.rimworld.royalty", "ludeon.rimworld.ideology", Biotech, "ludeon.rimworld.odyssey" };

        private static ModLoadOrderReport Eval(params string[] ids)
        { return ModLoadOrderCompatibilityModel.Evaluate(ids); }

        private static ModLoadOrderIssue Find(ModLoadOrderReport report, string code, string id, string related, int index)
        {
            foreach (ModLoadOrderIssue issue in report.Issues)
                if (issue.Code == code && issue.PackageId == id && issue.RelatedPackageId == related && issue.Index == index) return issue;
            throw new Exception("Missing issue " + code + " " + id + " " + related + " " + index);
        }

        private static string ReplaceOnce(string value, string before, string after)
        {
            int index = value.IndexOf(before, StringComparison.Ordinal);
            if (index < 0) throw new Exception("Missing XML mutation target: " + before);
            return value.Substring(0, index) + after + value.Substring(index + before.Length);
        }

        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("Load order Core only", delegate { PureAssert.IsTrue(Eval(Game, Core).IsCompatible); });
            runner.Add("Load order Core and Colony", delegate { PureAssert.IsTrue(Eval(Game, Core, "inheritance.colony").IsCompatible); });
            runner.Add("Load order full supported DLC and HAR", delegate {
                PureAssert.IsTrue(Eval("brrainz.harmony", Game, Dlcs[0], Dlcs[1], Dlcs[2], Dlcs[3], Har, Core, "inheritance.species.one", "inheritance.settlement", "inheritance.starts").IsCompatible);
            });
            runner.Add("Load order empty requires game", delegate { Find(Eval(), "MissingDependency", Game, "", -1); });
            runner.Add("Load order missing game is reported once", delegate {
                ModLoadOrderReport r = Eval(Core, "inheritance.colony");
                PureAssert.AreEqual(1, r.Issues.Count); Find(r, "MissingDependency", Game, "", -1);
            });
            runner.Add("Load order normalizes IDs", delegate {
                ModLoadOrderReport r = Eval("  LUDEON.RIMWORLD ", " Inheritance.Core ");
                PureAssert.IsTrue(r.IsCompatible); PureAssert.AreEqual(Game, r.Entries[0].PackageId); PureAssert.AreEqual(Core, r.Entries[1].PackageId);
            });
            runner.Add("Load order snapshots input", delegate {
                List<string> ids = new List<string> { Game, Core }; ModLoadOrderReport r = ModLoadOrderCompatibilityModel.Evaluate(ids);
                ids[1] = Excluded; PureAssert.AreEqual(Core, r.Entries[1].PackageId); PureAssert.IsTrue(r.IsCompatible);
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<ModLoadOrderEntry>)r.Entries).Add(new ModLoadOrderEntry(Core)); });
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<ModLoadOrderIssue>)r.Issues).Clear(); });
            });

            string[] modules = { "inheritance.world", "inheritance.colony", "inheritance.settlement", "inheritance.exchange", "inheritance.genes", "inheritance.starts", "inheritance.species.one", "inheritance.architecture.one", "inheritance.arsenal.one", "inheritance.culture.one" };
            foreach (string value in modules)
            {
                string id = value;
                runner.Add("Load order missing Core " + id, delegate { Find(Eval(Game, id), "MissingDependency", id, Core, 1); });
                runner.Add("Load order inverted Core " + id, delegate { Find(Eval(Game, id, Core), "WrongOrder", id, Core, 1); });
                runner.Add("Load order Core before module " + id, delegate {
                    ModLoadOrderReport r = Eval(Game, Biotech, Har, Core, "inheritance.settlement", id);
                    foreach (ModLoadOrderIssue issue in r.Issues) PureAssert.IsFalse(issue.Code == "WrongOrder" && issue.PackageId == id && issue.RelatedPackageId == Core);
                });
            }
            string[] biotechModules = { "inheritance.genes", "inheritance.starts", "inheritance.species.one" };
            foreach (string value in biotechModules)
            {
                string id = value;
                runner.Add("Load order missing Biotech " + id, delegate { Find(Eval(Game, Core, id), "MissingDependency", id, Biotech, 2); });
                runner.Add("Load order inverted Biotech " + id, delegate { Find(Eval(Game, Core, id, Biotech), "WrongOrder", id, Biotech, 2); });
            }
            runner.Add("Load order missing HAR", delegate { Find(Eval(Game, Biotech, Core, "inheritance.species.one"), "MissingDependency", "inheritance.species.one", Har, 3); });
            runner.Add("Load order inverted HAR", delegate { Find(Eval(Game, Biotech, Core, "inheritance.species.one", Har), "WrongOrder", "inheritance.species.one", Har, 3); });
            runner.Add("Load order missing Settlement", delegate { Find(Eval(Game, Biotech, Core, "inheritance.starts"), "MissingDependency", "inheritance.starts", "inheritance.settlement", 3); });
            runner.Add("Load order inverted Settlement", delegate { Find(Eval(Game, Biotech, Core, "inheritance.starts", "inheritance.settlement"), "WrongOrder", "inheritance.starts", "inheritance.settlement", 3); });
            runner.Add("Load order Harmony before game", delegate { PureAssert.IsTrue(Eval("brrainz.harmony", Game).IsCompatible); });
            runner.Add("Load order Harmony after game", delegate { Find(Eval(Game, "brrainz.harmony"), "WrongOrder", Game, "brrainz.harmony", 0); });
            runner.Add("Load order game after mod", delegate { Find(Eval(Core, Game), "WrongOrder", Core, Game, 0); });

            for (int i = 0; i < Dlcs.Length; i++)
            {
                string dlc = Dlcs[i];
                runner.Add("Load order supported DLC " + dlc, delegate { PureAssert.IsTrue(Eval(Game, dlc, Core).IsCompatible); });
                runner.Add("Load order DLC after mod " + dlc, delegate { Find(Eval(Game, Core, dlc), "WrongOrder", Core, dlc, 1); });
                for (int j = i + 1; j < Dlcs.Length; j++)
                {
                    string earlier = Dlcs[i]; string later = Dlcs[j];
                    runner.Add("Load order DLC pair " + earlier + " " + later, delegate { PureAssert.IsTrue(Eval(Game, earlier, later).IsCompatible); });
                    runner.Add("Load order inverted DLC pair " + earlier + " " + later, delegate { Find(Eval(Game, later, earlier), "WrongOrder", later, earlier, 1); });
                }
            }
            foreach (string value in new string[] { Game, Core, Har, Dlcs[0], Dlcs[1], Dlcs[2], Dlcs[3], "some.other" })
            {
                string id = value;
                runner.Add("Load order duplicate " + id, delegate {
                    ModLoadOrderReport r = Eval(Game, id, id.ToUpperInvariant());
                    int index = id == Game ? 1 : 2; Find(r, "DuplicatePackage", id, id, index); PureAssert.IsFalse(r.IsCompatible);
                });
            }
            runner.Add("Load order excluded DLC", delegate { Find(Eval(Game, Excluded), "ExcludedDlc", Excluded, "", 1); });
            runner.Add("Load order excluded DLC normalized", delegate { Find(Eval(Game, " LUDEON.RIMWORLD.ANOMALY "), "ExcludedDlc", Excluded, "", 1); });
            runner.Add("Load order excluded DLC duplicated", delegate {
                ModLoadOrderReport r = Eval(Game, Excluded, Excluded); Find(r, "ExcludedDlc", Excluded, "", 1); Find(r, "ExcludedDlc", Excluded, "", 2); Find(r, "DuplicatePackage", Excluded, Excluded, 2);
            });
            runner.Add("Load order legacy conflict", delegate {
                ModLoadOrderReport r = ModLoadOrderCompatibilityModel.EvaluateEntries(new ModLoadOrderEntry[] { new ModLoadOrderEntry(Game), new ModLoadOrderEntry("old.pack", "1.6", Core), new ModLoadOrderEntry(Core, "1.7", null) });
                Find(r, "LegacyVersion", "old.pack", Core, 1); Find(r, "LegacyDuplicate", "old.pack", Core, 1);
            });
            runner.Add("Load order legacy metadata validation", delegate {
                PureAssert.Throws<ArgumentException>(delegate { new ModLoadOrderEntry(Core, "1.7", "old.pack"); });
                PureAssert.Throws<ArgumentException>(delegate { new ModLoadOrderEntry(Core, "1.8", null); });
                PureAssert.AreEqual("1.7", new ModLoadOrderEntry(Core, " 1.7 ", null).TargetVersion);
            });
            runner.Add("Load order null arguments", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { ModLoadOrderCompatibilityModel.Evaluate(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { ModLoadOrderCompatibilityModel.EvaluateEntries(null); });
                PureAssert.Throws<ArgumentException>(delegate { ModLoadOrderCompatibilityModel.EvaluateEntries(new ModLoadOrderEntry[] { null }); });
                PureAssert.Throws<ArgumentNullException>(delegate { new ModLoadOrderEntry(null); });
            });
            foreach (string value in new string[] { "", " ", "single", ".a", "a.", "a..b", "a b.c", "a/b.c", "a.é", new string('a', 256) + ".b" })
            {
                string id = value;
                runner.Add("Load order rejects invalid ID " + id, delegate { PureAssert.Throws<ArgumentException>(delegate { new ModLoadOrderEntry(id); }); });
            }
            runner.Add("Load order ID length boundary", delegate { PureAssert.AreEqual(256, new ModLoadOrderEntry(new string('a', 254) + ".b").PackageId.Length); });

            ModLoadOrderReport[] languageReports = {
                Eval(), Eval(Game, "inheritance.colony"), Eval(Game, "inheritance.colony", Core), Eval(Game, Core, Core), Eval(Game, Excluded),
                ModLoadOrderCompatibilityModel.EvaluateEntries(new ModLoadOrderEntry[] { new ModLoadOrderEntry(Game), new ModLoadOrderEntry("old.pack", "1.6", Core), new ModLoadOrderEntry(Core) })
            };
            string[] codes = { "MissingDependency", "MissingDependency", "WrongOrder", "DuplicatePackage", "ExcludedDlc", "LegacyVersion", "LegacyDuplicate" };
            for (int i = 0; i < codes.Length; i++)
            {
                string code = codes[i]; ModLoadOrderReport report = languageReports[Math.Min(i, languageReports.Length - 1)];
                runner.Add("Load order bilingual repair " + i + " " + code, delegate {
                    ModLoadOrderIssue found = null;
                    foreach (ModLoadOrderIssue issue in report.Issues) if (issue.Code == code) { found = issue; break; }
                    PureAssert.IsNotNull(found); PureAssert.IsFalse(String.IsNullOrWhiteSpace(found.SuggestionEn)); PureAssert.IsFalse(String.IsNullOrWhiteSpace(found.SuggestionJa));
                    if (found.PackageId != Game || found.Index >= 0) { PureAssert.IsTrue(found.SuggestionEn.Contains(found.PackageId) || code == "ExcludedDlc"); PureAssert.IsTrue(found.SuggestionJa.Contains(found.PackageId) || code == "ExcludedDlc"); }
                    if (found.RelatedPackageId.Length > 0 && code != "LegacyVersion") { PureAssert.IsTrue(found.SuggestionEn.Contains(found.RelatedPackageId)); PureAssert.IsTrue(found.SuggestionJa.Contains(found.RelatedPackageId)); }
                });
            }

            for (int mask = 0; mask < 16; mask++)
            {
                int selected = mask;
                runner.Add("Load order XML supported DLC round trip " + selected, delegate {
                    List<string> ids = new List<string>(); ids.Add(Game);
                    for (int k = 0; k < Dlcs.Length; k++) if ((selected & (1 << k)) != 0) ids.Add(Dlcs[k]);
                    ids.Add(Core); ModLoadOrderReport original = ModLoadOrderCompatibilityModel.Evaluate(ids);
                    string xml = ModLoadOrderXmlCodec.Write(original); ModLoadOrderReport decoded = ModLoadOrderXmlCodec.Read(xml);
                    PureAssert.IsTrue(decoded.IsCompatible); PureAssert.AreEqual(ids.Count, decoded.Entries.Count); PureAssert.AreEqual(xml, ModLoadOrderXmlCodec.Write(decoded));
                    for (int k = 0; k < ids.Count; k++) PureAssert.AreEqual(ids[k], decoded.Entries[k].PackageId);
                });
            }
            for (int i = 0; i < languageReports.Length; i++)
            {
                int index = i;
                runner.Add("Load order XML issue round trip " + index, delegate {
                    ModLoadOrderReport original = languageReports[index]; string xml = ModLoadOrderXmlCodec.Write(original);
                    ModLoadOrderReport decoded = ModLoadOrderXmlCodec.Read(xml); PureAssert.AreEqual(xml, ModLoadOrderXmlCodec.Write(decoded));
                    PureAssert.AreEqual(original.Issues.Count, decoded.Issues.Count); PureAssert.AreEqual(original.IsCompatible, decoded.IsCompatible);
                    for (int j = 0; j < original.Issues.Count; j++) {
                        ModLoadOrderIssue a = original.Issues[j]; ModLoadOrderIssue b = decoded.Issues[j];
                        PureAssert.AreEqual(a.Code, b.Code); PureAssert.AreEqual(a.PackageId, b.PackageId); PureAssert.AreEqual(a.RelatedPackageId, b.RelatedPackageId);
                        PureAssert.AreEqual(a.Index, b.Index); PureAssert.AreEqual(a.SuggestionEn, b.SuggestionEn); PureAssert.AreEqual(a.SuggestionJa, b.SuggestionJa);
                    }
                });
            }
            string canonical = ModLoadOrderXmlCodec.Write(Eval(Game, "inheritance.colony"));
            runner.Add("Load order XML accepts consistent changed entries", delegate {
                string changed = ReplaceOnce(canonical, "target=\"\"", "target=\"1.7\"");
                ModLoadOrderReport decoded = ModLoadOrderXmlCodec.Read(changed);
                PureAssert.AreEqual("1.7", decoded.Entries[0].TargetVersion);
                PureAssert.AreEqual(changed, ModLoadOrderXmlCodec.Write(decoded));
            });
            string[][] mutations = {
                new string[] { "version=\"1\"", "version=\"2\"" },
                new string[] { "version=\"1\"", "version=\"1\" extra=\"x\"" },
                new string[] { "<Entries>", "<Entries extra=\"x\">" },
                new string[] { "<Issues>", "<Issues extra=\"x\">" },
                new string[] { "<Entry ", "<Entry extra=\"x\" " },
                new string[] { "<Issue ", "<Issue extra=\"x\" " },
                new string[] { "id=\"inheritance.colony\"", "id=\"inheritance.world\"" },
                new string[] { "id=\"ludeon.rimworld\"", "id=\"LUDEON.RIMWORLD\"" },
                new string[] { "target=\"\"", "target=\"1.6\"" },
                new string[] { "code=\"MissingDependency\"", "code=\"WrongOrder\"" },
                new string[] { "related=\"inheritance.core\"", "related=\"inheritance.world\"" },
                new string[] { "index=\"1\"", "index=\"0\"" },
                new string[] { "<En>", "<En extra=\"x\">" },
                new string[] { "<Ja>", "<Ja extra=\"x\">" },
                new string[] { "Enable inheritance.core", "Disable inheritance.core" },
                new string[] { "を有効にし", "を無効にし" },
                new string[] { "<Entries>", "<Entries><!--added-->" },
                new string[] { "<Issues>", "<Issues><!--added-->" },
                new string[] { "<Entries>", "<Entries> " },
                new string[] { "<Issues>", "<Issues> " },
                new string[] { "</Entries>", "<Entry id=\"inheritance.world\" target=\"\" legacyOf=\"\" /></Entries>" },
                new string[] { "</Issues>", "<Issue code=\"x\" /></Issues>" },
                new string[] { "<Entries>", "<Entries><Unexpected />" },
                new string[] { "</Issues>", "</Issues><Issues />" },
                new string[] { "</Entries>", "</Entries><Entries />" },
                new string[] { "<ModLoadOrderReport", "<ModLoadOrderReport xmlns=\"urn:other\"" },
                new string[] { "<En>", "<En><![CDATA[" },
                new string[] { "<Ja>", "<Ja>changed" },
                new string[] { "<ModLoadOrderReport", "<?xml version=\"1.0\"?><ModLoadOrderReport" },
                new string[] { "</ModLoadOrderReport>", "</ModLoadOrderReport> " }
            };
            for (int i = 0; i < mutations.Length; i++)
            {
                int index = i; string[] mutation = mutations[i];
                runner.Add("Load order XML rejects tamper " + index, delegate {
                    string changed = ReplaceOnce(canonical, mutation[0], mutation[1]);
                    if (index == 26) PureAssert.Throws<XmlException>(delegate { ModLoadOrderXmlCodec.Read(changed); });
                    else PureAssert.Throws<FormatException>(delegate { ModLoadOrderXmlCodec.Read(changed); });
                });
            }
            runner.Add("Load order XML rejects DTD", delegate { PureAssert.Throws<XmlException>(delegate { ModLoadOrderXmlCodec.Read("<!DOCTYPE ModLoadOrderReport [<!ENTITY x SYSTEM 'file:///secret'>]>" + canonical); }); });
            runner.Add("Load order XML null inputs", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { ModLoadOrderXmlCodec.Read(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { ModLoadOrderXmlCodec.Write(null); });
            });
        }
    }
}
