using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class ReleaseDocsGeneratorTests
    {
        private static readonly string[,] documents = new string[3, 2];
        private static long ticks;

        private static void Add(TestSuiteRunner runner, string name, Action action)
        {
            runner.Add("release docs " + name, delegate {
                long start = Stopwatch.GetTimestamp();
                try { action(); }
                finally { ticks += Stopwatch.GetTimestamp() - start; }
            });
        }

        private static string Doc(ReleaseDocKind kind, ReleaseDocLanguage language)
        {
            int k = (int)kind, l = (int)language;
            if (documents[k, l] == null) documents[k, l] = ReleaseDocsGeneratorModel.Generate(kind, language);
            return documents[k, l];
        }

        private static string Digest(string value)
        {
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant();
        }

        private static int Occurrences(string text, string value)
        {
            int count = 0, position = 0;
            while ((position = text.IndexOf(value, position, StringComparison.Ordinal)) >= 0)
            { count++; position += value.Length; }
            return count;
        }

        private static string ModuleLine(ModuleContractDefinition module, bool japanese)
        {
            string deps = module.RequiredDependencies.Count == 0 ? (japanese ? "なし" : "none") :
                String.Join(", ", new List<string>(module.RequiredDependencies).ToArray());
            return "- " + module.PackageId + (japanese ? " — 必須: " : " — requires: ") + deps + "\n";
        }

        public static void Register(TestSuiteRunner runner)
        {
            string[] labelsEn = { "Genes", "Xenotypes", "Culture items", "Species", "Start routes" };
            string[] labelsJa = { "遺伝子", "異種族", "文化アイテム", "種族", "開始ルート" };
            int[] counts = { InheritanceGeneExpansion300.CreateCombined300().Count,
                InheritanceGeneExpansion300.CreateStandardSixteenXenotypes().Count,
                SixCultureContentCatalogue.CreateStandard60().Count,
                InheritanceSixSpeciesCatalog.CreateStandardSix().Count,
                InheritanceStartRoutes.CreateStandardEight().Count };
            ReadOnlyCollection<ModuleContractDefinition> modules = InheritanceModuleGraph.CreateStandardManifest();

            for (int ki = 0; ki < 3; ki++)
            for (int li = 0; li < 2; li++)
            {
                ReleaseDocKind kind = (ReleaseDocKind)ki;
                ReleaseDocLanguage language = (ReleaseDocLanguage)li;
                string tag = kind + " " + language;
                bool ja = language == ReleaseDocLanguage.Japanese;
                string[] labels = ja ? labelsJa : labelsEn;
                for (int ci = 0; ci < counts.Length; ci++)
                {
                    string label = labels[ci];
                    int count = counts[ci];
                    Add(runner, tag + " live count " + label, delegate {
                        string line = label + ": " + count.ToString(CultureInfo.InvariantCulture) + "\n";
                        PureAssert.AreEqual(1, Occurrences(Doc(kind, language), line));
                    });
                }
                Add(runner, tag + " versions", delegate {
                    string doc = Doc(kind, language);
                    PureAssert.IsTrue(doc.Contains(ReleaseDocsGeneratorModel.ReleaseVersion));
                    PureAssert.IsTrue(doc.Contains(ReleaseDocsGeneratorModel.TargetGameVersion));
                    PureAssert.AreEqual("0.4.17", ReleaseDocsGeneratorModel.ReleaseVersion);
                    PureAssert.AreEqual("1.7.5033", ReleaseDocsGeneratorModel.TargetGameVersion);
                });
                Add(runner, tag + " supported DLC", delegate {
                    string line = ja ? "対象 DLC: 4 (Royalty, Ideology, Biotech, Odyssey)\n" :
                        "Supported DLCs: 4 (Royalty, Ideology, Biotech, Odyssey)\n";
                    PureAssert.AreEqual(1, Occurrences(Doc(kind, language), line));
                    PureAssert.AreEqual(4, Enum.GetValues(typeof(SupportedDlcKind)).Length);
                });
                Add(runner, tag + " limitations", delegate {
                    string doc = Doc(kind, language);
                    PureAssert.IsTrue(doc.Contains(ja ? "Anomaly は対象外です。" : "Anomaly is excluded."));
                    PureAssert.IsTrue(doc.Contains(ja ? "HAR は種族パックでのみ必須です。" : "HAR is required only for Species packs."));
                    PureAssert.IsTrue(doc.Contains(ja ? "検証は未了です。" : "verification remain pending."));
                    PureAssert.IsTrue(doc.Contains(ja ? "保証するものではありません。" : "do not guarantee implementation or operation in game."));
                });
                Add(runner, tag + " self validation", delegate {
                    PureAssert.IsTrue(ReleaseDocsGeneratorModel.Validate(Doc(kind, language), kind, language));
                    PureAssert.IsFalse(ReleaseDocsGeneratorModel.Validate(null, kind, language));
                });
                Add(runner, tag + " reject exaggerated claim", delegate {
                    string altered = Doc(kind, language) + (ja ? "完全対応、検証済み。" : "Fully compatible and verified.");
                    PureAssert.IsFalse(ReleaseDocsGeneratorModel.Validate(altered, kind, language));
                });
                Add(runner, tag + " reject altered count", delegate {
                    string doc = Doc(kind, language);
                    string line = labels[0] + ": " + counts[0].ToString(CultureInfo.InvariantCulture);
                    PureAssert.IsFalse(ReleaseDocsGeneratorModel.Validate(doc.Replace(line, labels[0] + ": 999999"), kind, language));
                });
                Add(runner, tag + " reject removed caveat", delegate {
                    string doc = Doc(kind, language);
                    string caveat = ja ? "Anomaly は対象外です。\n" : "Anomaly is excluded.\n";
                    PureAssert.IsFalse(ReleaseDocsGeneratorModel.Validate(doc.Replace(caveat, ""), kind, language));
                });
                Add(runner, tag + " reject whitespace changes", delegate {
                    PureAssert.IsFalse(ReleaseDocsGeneratorModel.Validate(Doc(kind, language) + " ", kind, language));
                });
                Add(runner, tag + " deterministic UTF-8 SHA-256", delegate {
                    string doc = Doc(kind, language);
                    string fresh = ReleaseDocsGeneratorModel.Generate(kind, language);
                    string digest = Digest(doc);
                    PureAssert.AreEqual(doc, fresh);
                    PureAssert.AreEqual(digest, Digest(fresh));
                    PureAssert.AreEqual(64, digest.Length);
                    PureAssert.AreNotEqual(digest, Digest(doc + "!"));
                });
                Add(runner, tag + " reject other language", delegate {
                    ReleaseDocLanguage other = ja ? ReleaseDocLanguage.English : ReleaseDocLanguage.Japanese;
                    PureAssert.IsFalse(ReleaseDocsGeneratorModel.Validate(Doc(kind, language), kind, other));
                });
                Add(runner, tag + " reject other document kind", delegate {
                    ReleaseDocKind other = (ReleaseDocKind)(((int)kind + 1) % 3);
                    PureAssert.IsFalse(ReleaseDocsGeneratorModel.Validate(Doc(kind, language), other, language));
                });
            }

            foreach (ModuleContractDefinition item in modules)
            {
                ModuleContractDefinition module = item;
                foreach (ReleaseDocLanguage itemLanguage in new ReleaseDocLanguage[] { ReleaseDocLanguage.English, ReleaseDocLanguage.Japanese })
                {
                    ReleaseDocLanguage language = itemLanguage;
                    Add(runner, "module " + module.PackageId + " " + language, delegate {
                        bool ja = language == ReleaseDocLanguage.Japanese;
                        string doc = Doc(ReleaseDocKind.ModuleGuide, language);
                        PureAssert.AreEqual(1, Occurrences(doc, ModuleLine(module, ja)));
                        PureAssert.AreEqual(module.IsSpeciesPack, module.RequiredDependencies.Contains(InheritanceModuleGraph.HarPackageId));
                        PureAssert.IsFalse(module.RequiredDependencies.Contains(InheritanceModuleGraph.AnomalyPackageId));
                        PureAssert.IsFalse(module.OptionalDependencies.Contains(InheritanceModuleGraph.AnomalyPackageId));
                        PureAssert.IsFalse(module.LoadAfter.Contains(InheritanceModuleGraph.AnomalyPackageId));
                    });
                }
            }

            for (int ki = 0; ki < 3; ki++)
            {
                ReleaseDocKind kind = (ReleaseDocKind)ki;
                Add(runner, kind + " EN JA section parity", delegate {
                    string en = Doc(kind, ReleaseDocLanguage.English);
                    string ja = Doc(kind, ReleaseDocLanguage.Japanese);
                    PureAssert.AreEqual(Occurrences(en, "\n## "), Occurrences(ja, "\n## "));
                    PureAssert.AreEqual(Occurrences(en, "\n- "), Occurrences(ja, "\n- "));
                    PureAssert.AreEqual(kind == ReleaseDocKind.ModuleGuide ? modules.Count : 0, Occurrences(en, "\n- "));
                    PureAssert.IsTrue(en.Contains("## Verification status"));
                    PureAssert.IsTrue(ja.Contains("## 検証状況"));
                });
            }
            Add(runner, "kind-specific sections", delegate {
                PureAssert.IsTrue(Doc(ReleaseDocKind.ModuleGuide, ReleaseDocLanguage.English).Contains("## Module contracts (catalog)"));
                PureAssert.IsTrue(Doc(ReleaseDocKind.ModuleGuide, ReleaseDocLanguage.Japanese).Contains("## モジュール契約（カタログ）"));
                PureAssert.IsTrue(Doc(ReleaseDocKind.ReleaseNotes, ReleaseDocLanguage.English).Contains("not a changelog or a completion announcement"));
                PureAssert.IsTrue(Doc(ReleaseDocKind.ReleaseNotes, ReleaseDocLanguage.Japanese).Contains("変更履歴や完成宣言ではありません"));
                PureAssert.IsFalse(Doc(ReleaseDocKind.WorkshopDescription, ReleaseDocLanguage.English).Contains("## Module contracts"));
            });
            Add(runner, "invalid enum values", delegate {
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { ReleaseDocsGeneratorModel.Generate((ReleaseDocKind)(-1), ReleaseDocLanguage.English); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { ReleaseDocsGeneratorModel.Generate(ReleaseDocKind.ModuleGuide, (ReleaseDocLanguage)42); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { ReleaseDocsGeneratorModel.Validate("x", (ReleaseDocKind)42, ReleaseDocLanguage.English); });
                PureAssert.IsFalse(ReleaseDocsGeneratorModel.Validate(null, (ReleaseDocKind)42, (ReleaseDocLanguage)42));
            });
            Add(runner, "culture independent output", delegate {
                CultureInfo previous = Thread.CurrentThread.CurrentCulture;
                try {
                    Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
                    PureAssert.AreEqual(Doc(ReleaseDocKind.ModuleGuide, ReleaseDocLanguage.English), ReleaseDocsGeneratorModel.Generate(ReleaseDocKind.ModuleGuide, ReleaseDocLanguage.English));
                    Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("ja-JP");
                    PureAssert.AreEqual(Doc(ReleaseDocKind.ReleaseNotes, ReleaseDocLanguage.Japanese), ReleaseDocsGeneratorModel.Generate(ReleaseDocKind.ReleaseNotes, ReleaseDocLanguage.Japanese));
                } finally { Thread.CurrentThread.CurrentCulture = previous; }
            });
            runner.Add("release docs test action time", delegate {
                double milliseconds = ticks * 1000.0 / Stopwatch.Frequency;
                Console.WriteLine("Release docs test action time: {0:F1} ms", milliseconds);
                PureAssert.IsTrue(milliseconds < 400.0);
            });
        }
    }
}
