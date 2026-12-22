using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class ArtTextureManifestBridgeTests
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Suffixes = { "MBS", "MBE", "MBN", "MHS", "MHE", "MHN", "FBS", "FBE", "FBN", "FHS", "FHE", "FHN", "A01", "A02", "A03", "A04", "W01", "W02", "C01", "C02", "G01", "G02" };
        private static readonly string[] Names = {
            "StarmoundSteleWall,StarmoundArchive,StarmoundRepairBench,StarmoundAnchorLamp,StarmoundHammer,StarmoundEchoGun,StarmoundArmor,StarmoundMantle,StarmoundTablet,StarmoundSalt",
            "IrontreeGreenhouse,IrontreeFence,IrontreeBed,IrontreeVat,IrontreeSpear,IrontreeBlowgun,IrontreeCoat,IrontreeHood,IrontreeSap,IrontreeFungus",
            "ForgeFurnace,ForgeShieldWall,ForgeAnvil,ForgeGenerator,ForgeMaul,ForgeShotgun,ForgeArmor,ForgeMask,ForgeIron,ForgeCeramic",
            "WhitecrownWatchtower,WhitecrownTable,WhitecrownRack,WhitecrownFloor,WhitecrownSpear,WhitecrownBow,WhitecrownCoat,WhitecrownHelm,WhitecrownTextile,WhitecrownMeat",
            "TideringPurifier,TideringSeawall,TideringBasin,TideringRack,TideringHarpoon,TideringWaterJet,TideringCoat,TideringBoots,TideringSalt,TideringMembrane",
            "SkymarkTower,SkymarkSignal,SkymarkFrame,SkymarkBench,SkymarkRifle,SkymarkSword,SkymarkCoat,SkymarkGoggles,SkymarkLens,SkymarkFrameGood" };

        private static bool SafePath(string path)
        {
            return path != null && Regex.IsMatch(path, @"\A[A-Za-z0-9_]+(?:/[A-Za-z0-9_]+)*\z");
        }

        private static string Csv(ReadOnlyCollection<ArtAssetEntry> entries, string newline, bool quoted)
        {
            StringBuilder b = new StringBuilder();
            b.Append("ID,区分,文化,DefName,TexturePath,Gender,Part,Direction,方針,Extra").Append(newline);
            foreach (ArtAssetEntry e in entries)
            {
                bool species = e.Category == "Species";
                string category = species ? "種族" : e.Category == "Arch" ? "建築" : e.Category == "Wep" ? "武器" : e.Category == "App" ? "衣服" : "交易品";
                string suffix = e.AssetId.Substring(3);
                string[] fields = { e.AssetId, category, e.CultureKey, e.DefName, species ? e.TargetTexPath : "", species ? (suffix[0] == 'M' ? "Male" : "Female") : "", species ? (suffix[1] == 'B' ? "Body" : "Head") : "", species ? (suffix[2] == 'S' ? "south" : suffix[2] == 'E' ? "east" : "north") : "", species ? "指定パス・未検証" : "代表図案・パス未定", quoted ? "comma, quote \" and\nnewline" : "" };
                for (int i = 0; i < fields.Length; i++)
                {
                    if (i > 0) b.Append(',');
                    if (quoted) b.Append('"').Append(fields[i].Replace("\"", "\"\"")).Append('"');
                    else b.Append(fields[i]);
                }
                b.Append(newline);
            }
            return b.ToString();
        }

        private static string Sign(string xml)
        {
            int start = xml.IndexOf('>') + 1;
            int end = xml.LastIndexOf("</ArtTextureManifest>", StringComparison.Ordinal);
            string payload = xml.Substring(start, end - start);
            StringBuilder digest = new StringBuilder();
            using (SHA256 sha = SHA256.Create())
                foreach (byte value in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) digest.Append(value.ToString("x2", CultureInfo.InvariantCulture));
            return "<ArtTextureManifest StateDigest=\"" + digest + "\">" + payload + "</ArtTextureManifest>";
        }

        private static string ReplaceFirst(string source, string oldValue, string newValue)
        {
            int index = source.IndexOf(oldValue, StringComparison.Ordinal);
            if (index < 0) throw new Exception("Fixture text not found: " + oldValue);
            return source.Substring(0, index) + newValue + source.Substring(index + oldValue.Length);
        }

        public static void Register(TestSuiteRunner runner)
        {
            ReadOnlyCollection<ArtAssetEntry> entries = ArtTextureManifestBridgeModel.CreateCanonical();
            HashSet<string> fallback = new HashSet<string>(StringComparer.Ordinal);
            foreach (ArtAssetEntry entry in entries) fallback.Add(entry.SafeVanillaFallbackTexPath);
            ArtTextureReadinessReport fallbackReport = ArtTextureManifestBridgeModel.Evaluate(entries, new string[0], fallback);
            string csv = Csv(entries, "\r\n", false);
            string xml = ArtTextureManifestXmlCodec.Serialize(entries);

            for (int c = 0; c < Cultures.Length; c++) for (int s = 0; s < Suffixes.Length; s++)
            {
                int cultureIndex = c, suffixIndex = s, index = c * 22 + s;
                runner.Add("100B canonical " + (c + 1) + " " + Suffixes[s], delegate {
                    ArtAssetEntry e = entries[index];
                    string culture = Cultures[cultureIndex];
                    string category = suffixIndex < 12 ? "Species" : suffixIndex < 16 ? "Arch" : suffixIndex < 18 ? "Wep" : suffixIndex < 20 ? "App" : "Good";
                    string defName = suffixIndex < 12 ? "INH_Species_" + Char.ToUpperInvariant(culture[0]) + culture.Substring(1) : "INH_" + category + "_" + Names[cultureIndex].Split(',')[suffixIndex - 12];
                    PureAssert.AreEqual("M" + (cultureIndex + 1).ToString(CultureInfo.InvariantCulture) + "-" + Suffixes[suffixIndex], e.AssetId);
                    PureAssert.AreEqual(culture, e.CultureKey);
                    PureAssert.AreEqual(category, e.Category);
                    PureAssert.AreEqual(defName, e.DefName);
                    PureAssert.IsTrue(Regex.IsMatch(e.DefName, @"\A[A-Za-z0-9_]+\z"));
                    PureAssert.IsTrue(SafePath(e.TargetTexPath));
                    PureAssert.IsTrue(SafePath(e.SafeVanillaFallbackTexPath));
                    PureAssert.AreEqual(256, e.ExpectedResolutionPx);
                    PureAssert.AreEqual(suffixIndex < 12, e.IsRecolorableGrayscale);
                    PureAssert.AreEqual(suffixIndex < 12 ? "SpecifiedUnverified" : "ProvisionalPath", e.Status);
                    PureAssert.AreEqual(e.SafeVanillaFallbackTexPath, fallbackReport.Resolutions[index].ResolvedTexPath);
                    PureAssert.IsFalse(fallbackReport.Resolutions[index].UsesCustom);
                });
            }

            runner.Add("100B catalog totals and unique identities", delegate {
                PureAssert.AreEqual(132, entries.Count);
                HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
                HashSet<string> targets = new HashSet<string>(StringComparer.Ordinal);
                foreach (ArtAssetEntry e in entries) { PureAssert.IsTrue(ids.Add(e.AssetId)); PureAssert.IsTrue(targets.Add(e.TargetTexPath)); }
                PureAssert.AreEqual(72, fallbackReport.CountsByCategory["Species"]);
                PureAssert.AreEqual(24, fallbackReport.CountsByCategory["Arch"]);
                PureAssert.AreEqual(12, fallbackReport.CountsByCategory["Wep"]);
                PureAssert.AreEqual(12, fallbackReport.CountsByCategory["App"]);
                PureAssert.AreEqual(12, fallbackReport.CountsByCategory["Good"]);
                PureAssert.IsTrue(fallbackReport.AllPathsResolved);
                PureAssert.AreEqual(132, fallbackReport.MissingCustom.Count);
            });
            foreach (string cultureValue in Cultures)
            {
                string culture = cultureValue;
                runner.Add("100B culture count " + culture, delegate { PureAssert.AreEqual(22, fallbackReport.CountsByCulture[culture]); });
            }
            foreach (int countValue in new int[] { 0, 1, 33, 66, 99, 131, 132 })
            {
                int count = countValue;
                runner.Add("100B readiness custom " + count, delegate {
                    List<string> custom = new List<string>();
                    for (int i = 0; i < count; i++) custom.Add(entries[i].TargetTexPath);
                    ArtTextureReadinessReport report = ArtTextureManifestBridgeModel.Evaluate(entries, custom, fallback);
                    PureAssert.IsTrue(report.AllPathsResolved);
                    PureAssert.AreEqual(132 - count, report.MissingCustom.Count);
                    PureAssert.AreEqual(count * 100.0 / 132.0, (132 - report.MissingCustom.Count) * 100.0 / report.Resolutions.Count);
                    for (int i = 0; i < entries.Count; i++) {
                        PureAssert.AreEqual(i < count, report.Resolutions[i].UsesCustom);
                        PureAssert.AreEqual(i < count ? entries[i].TargetTexPath : entries[i].SafeVanillaFallbackTexPath, report.Resolutions[i].ResolvedTexPath);
                        PureAssert.IsTrue(SafePath(report.Resolutions[i].ResolvedTexPath));
                    }
                });
            }
            runner.Add("100B unavailable assets remain unresolved", delegate {
                ArtTextureReadinessReport report = ArtTextureManifestBridgeModel.Evaluate(entries, new string[0], new string[0]);
                PureAssert.IsFalse(report.AllPathsResolved);
                PureAssert.AreEqual(132, report.Unresolved.Count);
                foreach (ArtTextureResolution r in report.Resolutions) { PureAssert.IsNull(r.ResolvedTexPath); PureAssert.IsFalse(r.UsesCustom); }
            });
            runner.Add("100B inventories are ordinal and custom takes precedence", delegate {
                ArtAssetEntry first = entries[0];
                ArtTextureReadinessReport report = ArtTextureManifestBridgeModel.Evaluate(entries, new string[] { first.TargetTexPath.ToUpperInvariant(), first.TargetTexPath }, fallback);
                PureAssert.IsTrue(report.Resolutions[0].UsesCustom);
                PureAssert.AreEqual(first.TargetTexPath, report.Resolutions[0].ResolvedTexPath);
                report = ArtTextureManifestBridgeModel.Evaluate(entries, new string[] { first.TargetTexPath.ToUpperInvariant() }, new string[0]);
                PureAssert.IsNull(report.Resolutions[0].ResolvedTexPath);
            });
            runner.Add("100B null inventory rejected", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { ArtTextureManifestBridgeModel.Evaluate(entries, null, fallback); });
                PureAssert.Throws<ArgumentNullException>(delegate { ArtTextureManifestBridgeModel.Evaluate(entries, fallback, null); });
            });
            runner.Add("100B CSV normal and BOM", delegate {
                PureAssert.AreEqual(132, ArtTextureManifestBridgeModel.ParseCsv(csv).Count);
                PureAssert.AreEqual(132, ArtTextureManifestBridgeModel.ParseCsv("\uFEFF" + csv).Count);
            });
            runner.Add("100B CSV quoted commas quotes and newlines", delegate { PureAssert.AreEqual(132, ArtTextureManifestBridgeModel.ParseCsv(Csv(entries, "\n", true)).Count); });
            runner.Add("100B CSV final line without newline", delegate { PureAssert.AreEqual(132, ArtTextureManifestBridgeModel.ParseCsv(csv.Substring(0, csv.Length - 2)).Count); });
            runner.Add("100B CSV CR newlines", delegate { PureAssert.AreEqual(132, ArtTextureManifestBridgeModel.ParseCsv(csv.Replace("\r\n", "\r")).Count); });
            runner.Add("100B CSV null empty and missing header", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { ArtTextureManifestBridgeModel.ParseCsv(null); });
                PureAssert.Throws<FormatException>(delegate { ArtTextureManifestBridgeModel.ParseCsv(""); });
                PureAssert.Throws<FormatException>(delegate { ArtTextureManifestBridgeModel.ParseCsv("ID\n"); });
            });
            string[] csvBad = {
                ReplaceFirst(csv, "ID,区分", "ID,ID"),
                ReplaceFirst(csv, "M1-MBS", "M9-MBS"),
                ReplaceFirst(csv, "M1-MBE", "M1-MBS"),
                ReplaceFirst(csv, "starmound", "other"),
                ReplaceFirst(csv, "種族", "建築"),
                ReplaceFirst(csv, "INH_Species_Starmound", "INH_Bad"),
                ReplaceFirst(csv, "指定パス・未検証", "wrong"),
                ReplaceFirst(csv, ",Male,Body,south,", ",Female,Body,south,"),
                ReplaceFirst(csv, ",Male,Body,south,", ",Male,Head,south,"),
                ReplaceFirst(csv, ",Male,Body,south,", ",Male,Body,north,"),
                ReplaceFirst(csv, "M1-MBS,", "\"M1-MBS\"x,"),
                ReplaceFirst(csv, "M1-MBS,", "M1-\"MBS,"),
                csv + "\"unterminated",
                csv + "\r\n",
                csv.Substring(0, csv.IndexOf("M6-G02", StringComparison.Ordinal))
            };
            for (int i = 0; i < csvBad.Length; i++)
            {
                int n = i;
                runner.Add("100B CSV reject " + n, delegate { PureAssert.Throws<FormatException>(delegate { ArtTextureManifestBridgeModel.ParseCsv(csvBad[n]); }); });
            }

            runner.Add("100B XML canonical round trip and digest", delegate {
                ReadOnlyCollection<ArtAssetEntry> decoded = ArtTextureManifestXmlCodec.Deserialize(xml);
                PureAssert.AreEqual(132, decoded.Count);
                PureAssert.AreEqual(xml, ArtTextureManifestXmlCodec.Serialize(decoded));
                PureAssert.IsTrue(xml.Contains("StateDigest=\"" + ArtTextureManifestXmlCodec.StateDigest(entries) + "\""));
            });
            runner.Add("100B XML reordered input canonicalizes", delegate {
                List<ArtAssetEntry> reversed = new List<ArtAssetEntry>(entries); reversed.Reverse();
                PureAssert.AreEqual(xml, ArtTextureManifestXmlCodec.Serialize(reversed));
                PureAssert.AreEqual(ArtTextureManifestXmlCodec.StateDigest(entries), ArtTextureManifestXmlCodec.StateDigest(reversed));
            });
            runner.Add("100B XML rejects DTD", delegate { PureAssert.Throws<XmlException>(delegate { ArtTextureManifestXmlCodec.Deserialize("<!DOCTYPE ArtTextureManifest [<!ENTITY x SYSTEM 'file:///x'>]>" + xml); }); });
            string[] oldAttributes = { "id=\"M1-MBS\"", "culture=\"starmound\"", "category=\"Species\"", "defName=\"INH_Species_Starmound\"", "target=\"" + entries[0].TargetTexPath + "\"", "fallback=\"" + entries[0].SafeVanillaFallbackTexPath + "\"", "resolution=\"256\"", "grayscale=\"true\"", "status=\"SpecifiedUnverified\"" };
            string[] newAttributes = { "id=\"M9-MBS\"", "culture=\"other\"", "category=\"Arch\"", "defName=\"Bad\"", "target=\"Bad/Path\"", "fallback=\"Bad/Path\"", "resolution=\"128\"", "grayscale=\"false\"", "status=\"other\"" };
            for (int i = 0; i < oldAttributes.Length; i++)
            {
                int n = i;
                runner.Add("100B XML signed field tamper " + n, delegate {
                    string tampered = Sign(ReplaceFirst(xml, oldAttributes[n], newAttributes[n]));
                    PureAssert.Throws<FormatException>(delegate { ArtTextureManifestXmlCodec.Deserialize(tampered); });
                });
                runner.Add("100B XML missing attribute " + n, delegate {
                    string tampered = Sign(ReplaceFirst(xml, " " + oldAttributes[n], ""));
                    PureAssert.Throws<FormatException>(delegate { ArtTextureManifestXmlCodec.Deserialize(tampered); });
                });
            }
            string[] xmlBad = {
                ReplaceFirst(xml, "StateDigest=\"", "StateDigest=\"0"),
                ReplaceFirst(xml, "ArtTextureManifest", "Other"),
                ReplaceFirst(xml, "<Asset ", "<Other "),
                ReplaceFirst(xml, "<Asset ", "<Asset extra=\"x\" "),
                ReplaceFirst(xml, " />", ">text</Asset>"),
                ReplaceFirst(xml, "resolution=\"256\"", "resolution=\"-1\""),
                ReplaceFirst(xml, "grayscale=\"true\"", "grayscale=\"True\""),
                ReplaceFirst(xml, "id=\"M1-MBE\"", "id=\"M1-MBS\""),
                ReplaceFirst(xml, "<Asset ", "<!--x--><Asset "),
                " " + xml,
                xml.Replace("<ArtTextureManifest ", "<ArtTextureManifest extra=\"x\" ")
            };
            for (int i = 0; i < xmlBad.Length; i++)
            {
                int n = i;
                runner.Add("100B XML structural tamper " + n, delegate {
                    if (n == 1) PureAssert.Throws<XmlException>(delegate { ArtTextureManifestXmlCodec.Deserialize(xmlBad[n]); });
                    else PureAssert.Throws<FormatException>(delegate { ArtTextureManifestXmlCodec.Deserialize(xmlBad[n]); });
                });
            }
            runner.Add("100B XML null and incomplete catalog", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { ArtTextureManifestXmlCodec.Deserialize(null); });
                PureAssert.Throws<FormatException>(delegate { ArtTextureManifestXmlCodec.Serialize(new ArtAssetEntry[0]); });
            });
        }
    }
}
