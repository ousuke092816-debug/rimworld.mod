using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;

namespace Inheritance.Core
{
    public enum ReleaseDocKind { WorkshopDescription, ModuleGuide, ReleaseNotes }
    public enum ReleaseDocLanguage { English, Japanese }

    // Validation is deliberately closed-world: only the complete current generated
    // document is accepted. This is not a natural-language fact checker.
    public static class ReleaseDocsGeneratorModel
    {
        public const string ReleaseVersion = "0.4.17";
        public const string TargetGameVersion = "1.7.5033";

        public static string Generate(ReleaseDocKind kind, ReleaseDocLanguage language)
        {
            if (!Enum.IsDefined(typeof(ReleaseDocKind), kind)) throw new ArgumentOutOfRangeException("kind");
            if (!Enum.IsDefined(typeof(ReleaseDocLanguage), language)) throw new ArgumentOutOfRangeException("language");
            bool ja = language == ReleaseDocLanguage.Japanese;
            ReadOnlyCollection<ModuleContractDefinition> modules = InheritanceModuleGraph.CreateStandardManifest();
            CheckManifest(modules);
            Array dlcs = Enum.GetValues(typeof(SupportedDlcKind));
            StringBuilder b = new StringBuilder();
            string title = kind == ReleaseDocKind.WorkshopDescription ? (ja ? "ワークショップ紹介" : "Workshop description") :
                kind == ReleaseDocKind.ModuleGuide ? (ja ? "モジュールガイド" : "Module guide") : (ja ? "リリースノート" : "Release notes");
            b.Append("# ").Append(title).Append('\n');
            b.Append(ja ? "継承圏 — バージョン " : "Inheritance Sphere — version ").Append(ReleaseVersion)
                .Append(ja ? " / 対象 RimWorld " : " / target RimWorld ").Append(TargetGameVersion).Append('\n');
            b.Append(ja ? "以下は設計カタログ上の項目です。ゲーム内での実装・動作を保証するものではありません。\n" :
                "The following are design-catalog entries; they do not guarantee implementation or operation in game.\n");
            Count(b, ja ? "遺伝子" : "Genes", InheritanceGeneExpansion300.CreateCombined300().Count);
            Count(b, ja ? "異種族" : "Xenotypes", InheritanceGeneExpansion300.CreateStandardSixteenXenotypes().Count);
            Count(b, ja ? "文化アイテム" : "Culture items", SixCultureContentCatalogue.CreateStandard60().Count);
            Count(b, ja ? "種族" : "Species", InheritanceSixSpeciesCatalog.CreateStandardSix().Count);
            Count(b, ja ? "開始ルート" : "Start routes", InheritanceStartRoutes.CreateStandardEight().Count);
            b.Append(ja ? "対象 DLC: " : "Supported DLCs: ").Append(dlcs.Length.ToString(CultureInfo.InvariantCulture)).Append(" (");
            for (int i = 0; i < dlcs.Length; i++) { if (i != 0) b.Append(", "); b.Append(dlcs.GetValue(i).ToString()); }
            b.Append(")\n");
            b.Append(ja ? "Anomaly は対象外です。\nHAR は種族パックでのみ必須です。\n" :
                "Anomaly is excluded.\nHAR is required only for Species packs.\n");
            if (kind == ReleaseDocKind.ModuleGuide)
            {
                b.Append(ja ? "\n## モジュール契約（カタログ）\n" : "\n## Module contracts (catalog)\n");
                foreach (ModuleContractDefinition module in modules)
                {
                    b.Append("- ").Append(module.PackageId).Append(ja ? " — 必須: " : " — requires: ");
                    if (module.RequiredDependencies.Count == 0) b.Append(ja ? "なし" : "none");
                    else for (int i = 0; i < module.RequiredDependencies.Count; i++)
                    { if (i != 0) b.Append(", "); b.Append(module.RequiredDependencies[i]); }
                    b.Append('\n');
                }
            }
            else if (kind == ReleaseDocKind.ReleaseNotes)
                b.Append(ja ? "\nカタログの現状を記載しています。変更履歴や完成宣言ではありません。\n" :
                    "\nThis records the current catalog, not a changelog or a completion announcement.\n");
            b.Append(ja ? "\n## 検証状況\nオフラインの純粋モデル試験と実機検証は別です。\nRimWorld 1.7.5033 のゲーム内動作、DLC、HAR、セーブ互換性の検証は未了です。\n" :
                "\n## Verification status\nOffline pure-model tests are separate from native in-game verification.\nNative RimWorld 1.7.5033 gameplay, DLC, HAR and save compatibility verification remain pending.\n");
            return b.ToString();
        }

        public static bool Validate(string document, ReleaseDocKind kind, ReleaseDocLanguage language)
        {
            if (document == null) return false;
            return String.Equals(document, Generate(kind, language), StringComparison.Ordinal);
        }

        private static void Count(StringBuilder b, string label, int value)
        { b.Append(label).Append(": ").Append(value.ToString(CultureInfo.InvariantCulture)).Append('\n'); }

        private static void CheckManifest(IEnumerable<ModuleContractDefinition> modules)
        {
            bool foundSpecies = false;
            foreach (ModuleContractDefinition module in modules)
            {
                bool har = false;
                foreach (string dep in module.RequiredDependencies)
                {
                    if (String.Equals(dep, InheritanceModuleGraph.HarPackageId, StringComparison.OrdinalIgnoreCase)) har = true;
                    if (String.Equals(dep, InheritanceModuleGraph.AnomalyPackageId, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Anomaly dependency in module catalog.");
                }
                foreach (string dep in module.OptionalDependencies)
                    if (String.Equals(dep, InheritanceModuleGraph.AnomalyPackageId, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Anomaly dependency in module catalog.");
                foreach (string dep in module.LoadAfter)
                    if (String.Equals(dep, InheritanceModuleGraph.AnomalyPackageId, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Anomaly dependency in module catalog.");
                if (har != module.IsSpeciesPack) throw new InvalidOperationException("HAR requirement does not match species-pack contract.");
                if (module.IsSpeciesPack) foundSpecies = true;
            }
            if (!foundSpecies) throw new InvalidOperationException("No species packs in module catalog.");
            HashSet<string> allowed = new HashSet<string>(StringComparer.Ordinal) { "Royalty", "Ideology", "Biotech", "Odyssey" };
            foreach (SupportedDlcKind dlc in Enum.GetValues(typeof(SupportedDlcKind)))
                if (!allowed.Remove(dlc.ToString())) throw new InvalidOperationException("Unexpected supported DLC in catalog.");
            if (allowed.Count != 0) throw new InvalidOperationException("A supported DLC is missing from the catalog.");
        }
    }
}
