using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public sealed class ArtAssetEntry
    {
        public string AssetId { get; private set; }
        public string CultureKey { get; private set; }
        public string Category { get; private set; }
        public string DefName { get; private set; }
        public string TargetTexPath { get; private set; }
        public string SafeVanillaFallbackTexPath { get; private set; }
        public int ExpectedResolutionPx { get; private set; }
        public bool IsRecolorableGrayscale { get; private set; }
        public string Status { get; private set; }

        internal ArtAssetEntry(string id, string culture, string category, string defName, string target, string fallback, int resolution, bool grayscale, string status)
        {
            AssetId = id; CultureKey = culture; Category = category; DefName = defName;
            TargetTexPath = target; SafeVanillaFallbackTexPath = fallback;
            ExpectedResolutionPx = resolution; IsRecolorableGrayscale = grayscale; Status = status;
        }
    }

    public sealed class ArtTextureResolution
    {
        public ArtAssetEntry Entry { get; private set; }
        public string ResolvedTexPath { get; private set; }
        public bool UsesCustom { get; private set; }
        internal ArtTextureResolution(ArtAssetEntry entry, string path, bool custom) { Entry = entry; ResolvedTexPath = path; UsesCustom = custom; }
    }

    public sealed class ArtTextureReadinessReport
    {
        public ReadOnlyCollection<ArtTextureResolution> Resolutions { get; private set; }
        public ReadOnlyCollection<ArtAssetEntry> MissingCustom { get; private set; }
        public ReadOnlyCollection<ArtAssetEntry> Unresolved { get; private set; }
        public ReadOnlyDictionary<string, int> CountsByCulture { get; private set; }
        public ReadOnlyDictionary<string, int> CountsByCategory { get; private set; }
        public bool AllPathsResolved { get { return Unresolved.Count == 0; } }
        internal ArtTextureReadinessReport(List<ArtTextureResolution> resolutions, List<ArtAssetEntry> missing, List<ArtAssetEntry> unresolved, Dictionary<string, int> cultures, Dictionary<string, int> categories)
        {
            Resolutions = resolutions.AsReadOnly(); MissingCustom = missing.AsReadOnly(); Unresolved = unresolved.AsReadOnly();
            CountsByCulture = new ReadOnlyDictionary<string, int>(cultures); CountsByCategory = new ReadOnlyDictionary<string, int>(categories);
        }
    }

    public static class ArtTextureManifestBridgeModel
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Suffixes = { "MBS", "MBE", "MBN", "MHS", "MHE", "MHN", "FBS", "FBE", "FBN", "FHS", "FHE", "FHN", "A01", "A02", "A03", "A04", "W01", "W02", "C01", "C02", "G01", "G02" };
        private static readonly string[] ItemNames = {
            "StarmoundSteleWall,StarmoundArchive,StarmoundRepairBench,StarmoundAnchorLamp,StarmoundHammer,StarmoundEchoGun,StarmoundArmor,StarmoundMantle,StarmoundTablet,StarmoundSalt",
            "IrontreeGreenhouse,IrontreeFence,IrontreeBed,IrontreeVat,IrontreeSpear,IrontreeBlowgun,IrontreeCoat,IrontreeHood,IrontreeSap,IrontreeFungus",
            "ForgeFurnace,ForgeShieldWall,ForgeAnvil,ForgeGenerator,ForgeMaul,ForgeShotgun,ForgeArmor,ForgeMask,ForgeIron,ForgeCeramic",
            "WhitecrownWatchtower,WhitecrownTable,WhitecrownRack,WhitecrownFloor,WhitecrownSpear,WhitecrownBow,WhitecrownCoat,WhitecrownHelm,WhitecrownTextile,WhitecrownMeat",
            "TideringPurifier,TideringSeawall,TideringBasin,TideringRack,TideringHarpoon,TideringWaterJet,TideringCoat,TideringBoots,TideringSalt,TideringMembrane",
            "SkymarkTower,SkymarkSignal,SkymarkFrame,SkymarkBench,SkymarkRifle,SkymarkSword,SkymarkCoat,SkymarkGoggles,SkymarkLens,SkymarkFrameGood" };

        public static ReadOnlyCollection<ArtAssetEntry> CreateCanonical()
        {
            List<ArtAssetEntry> result = new List<ArtAssetEntry>();
            for (int c = 0; c < Cultures.Length; c++)
            {
                string culture = Cultures[c]; string[] names = ItemNames[c].Split(',');
                for (int i = 0; i < Suffixes.Length; i++)
                {
                    string id = "M" + (c + 1).ToString(CultureInfo.InvariantCulture) + "-" + Suffixes[i];
                    string category = i < 12 ? "Species" : i < 16 ? "Arch" : i < 18 ? "Wep" : i < 20 ? "App" : "Good";
                    string defName = i < 12 ? "INH_Species_" + Char.ToUpperInvariant(culture[0]) + culture.Substring(1) : "INH_" + category + "_" + names[i - 12];
                    string target; string fallback;
                    if (i < 12)
                    {
                        string gender = i < 6 ? "Male" : "Female"; bool head = i % 6 >= 3;
                        string direction = i % 3 == 0 ? "south" : i % 3 == 1 ? "east" : "north";
                        target = "Inheritance/Species/" + culture + "/" + (head ? "Head/" + gender + "_AverageNormal_" : "Body/" + gender + "_") + direction;
                        fallback = head ? "Things/Pawn/Humanlike/Heads/" + gender + "/" + gender + "_Average_Normal_" + direction : "Things/Pawn/Humanlike/Bodies/Naked_" + gender + "_" + direction;
                    }
                    else
                    {
                        string folder = i < 16 ? "Architecture" : i < 18 ? "Weapon" : i < 20 ? "Apparel" : "TradeGood";
                        target = "Inheritance/Things/" + culture + "/" + folder + "/" + defName;
                        fallback = i < 16 ? "Things/Building/Misc/DropBeacon" : i < 18 ? "Things/Item/Equipment/WeaponMelee/Club" : i < 20 ? "Things/Pawn/Humanlike/Apparel/Duster/Duster" : "Things/Item/Resource/ComponentIndustrial";
                    }
                    result.Add(new ArtAssetEntry(id, culture, category, defName, target, fallback, 256, i < 12, i < 12 ? "SpecifiedUnverified" : "ProvisionalPath"));
                }
            }
            return result.AsReadOnly();
        }

        // Inventories are caller attestations, not file-system or game-loader probes.
        public static ArtTextureReadinessReport Evaluate(IEnumerable<ArtAssetEntry> entries, IEnumerable<string> verifiedCustomPngPaths, IEnumerable<string> verifiedVanillaPaths)
        {
            List<ArtAssetEntry> canonical = Validate(entries);
            if (verifiedCustomPngPaths == null || verifiedVanillaPaths == null) throw new ArgumentNullException("inventory");
            HashSet<string> custom = new HashSet<string>(verifiedCustomPngPaths, StringComparer.Ordinal);
            HashSet<string> vanilla = new HashSet<string>(verifiedVanillaPaths, StringComparer.Ordinal);
            List<ArtTextureResolution> resolutions = new List<ArtTextureResolution>(); List<ArtAssetEntry> missing = new List<ArtAssetEntry>(); List<ArtAssetEntry> unresolved = new List<ArtAssetEntry>();
            Dictionary<string, int> cultures = new Dictionary<string, int>(StringComparer.Ordinal); Dictionary<string, int> categories = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (ArtAssetEntry e in canonical)
            {
                Count(cultures, e.CultureKey); Count(categories, e.Category);
                bool found = custom.Contains(e.TargetTexPath); string path = found ? e.TargetTexPath : null;
                if (!found) { missing.Add(e); if (vanilla.Contains(e.SafeVanillaFallbackTexPath)) path = e.SafeVanillaFallbackTexPath; else unresolved.Add(e); }
                resolutions.Add(new ArtTextureResolution(e, path, found));
            }
            return new ArtTextureReadinessReport(resolutions, missing, unresolved, cultures, categories);
        }
        private static void Count(Dictionary<string, int> d, string key) { int n; d.TryGetValue(key, out n); d[key] = n + 1; }

        public static ReadOnlyCollection<ArtAssetEntry> ParseCsv(string csv)
        {
            List<List<string>> rows = CsvRows(csv); if (rows.Count == 0) throw new FormatException("Missing header");
            Dictionary<string, int> h = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < rows[0].Count; i++) { string key = rows[0][i].TrimStart('\uFEFF'); if (h.ContainsKey(key)) throw new FormatException("Duplicate header"); h.Add(key, i); }
            string[] required = { "ID", "区分", "文化", "DefName", "TexturePath", "Gender", "Part", "Direction", "方針" };
            foreach (string key in required) if (!h.ContainsKey(key)) throw new FormatException("Missing column: " + key);
            Dictionary<string, ArtAssetEntry> expected = new Dictionary<string, ArtAssetEntry>(StringComparer.Ordinal);
            foreach (ArtAssetEntry e in CreateCanonical()) expected.Add(e.AssetId, e);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int r = 1; r < rows.Count; r++)
            {
                List<string> row = rows[r]; if (row.Count != rows[0].Count) throw new FormatException("CSV field count");
                string id = row[h["ID"]]; ArtAssetEntry e;
                if (!expected.TryGetValue(id, out e) || !seen.Add(id)) throw new FormatException("Unknown or duplicate asset: " + id);
                string jp = e.Category == "Species" ? "種族" : e.Category == "Arch" ? "建築" : e.Category == "Wep" ? "武器" : e.Category == "App" ? "衣服" : "交易品";
                string target = e.Category == "Species" ? e.TargetTexPath : "";
                if (row[h["文化"]] != e.CultureKey || row[h["区分"]] != jp || row[h["DefName"]] != e.DefName || row[h["TexturePath"]] != target || row[h["方針"]] != (e.Category == "Species" ? "指定パス・未検証" : "代表図案・パス未定")) throw new FormatException("CSV catalog mismatch: " + id);
                if (e.Category == "Species")
                {
                    string s = id.Substring(3); string gender = s[0] == 'M' ? "Male" : "Female"; string part = s[1] == 'B' ? "Body" : "Head"; string direction = s[2] == 'S' ? "south" : s[2] == 'E' ? "east" : "north";
                    if (row[h["Gender"]] != gender || row[h["Part"]] != part || row[h["Direction"]] != direction) throw new FormatException("CSV layer mismatch: " + id);
                }
            }
            if (seen.Count != expected.Count) throw new FormatException("Incomplete catalog");
            return CreateCanonical();
        }

        private static List<List<string>> CsvRows(string csv)
        {
            if (csv == null) throw new ArgumentNullException("csv");
            List<List<string>> rows = new List<List<string>>(); List<string> row = new List<string>(); StringBuilder field = new StringBuilder(); bool quoted = false; bool closed = false; bool started = false;
            for (int i = 0; i < csv.Length; i++)
            {
                char ch = csv[i];
                if (quoted) { if (ch == '"') { if (i + 1 < csv.Length && csv[i + 1] == '"') { field.Append('"'); i++; } else { quoted = false; closed = true; } } else field.Append(ch); continue; }
                if (ch == ',') { row.Add(field.ToString()); field.Length = 0; closed = false; started = false; continue; }
                if (ch == '\r' || ch == '\n') { if (ch == '\r' && i + 1 < csv.Length && csv[i + 1] == '\n') i++; row.Add(field.ToString()); rows.Add(row); row = new List<string>(); field.Length = 0; closed = false; started = false; continue; }
                if (closed) throw new FormatException("Characters after quote");
                if (ch == '"') { if (started) throw new FormatException("Quote in unquoted field"); quoted = true; started = true; }
                else { field.Append(ch); started = true; }
            }
            if (quoted) throw new FormatException("Unclosed quoted field");
            if (row.Count != 0 || started || closed) { row.Add(field.ToString()); rows.Add(row); }
            return rows;
        }

        internal static List<ArtAssetEntry> Validate(IEnumerable<ArtAssetEntry> entries)
        {
            if (entries == null) throw new ArgumentNullException("entries");
            Dictionary<string, ArtAssetEntry> expected = new Dictionary<string, ArtAssetEntry>(StringComparer.Ordinal); foreach (ArtAssetEntry e in CreateCanonical()) expected.Add(e.AssetId, e);
            Dictionary<string, ArtAssetEntry> seen = new Dictionary<string, ArtAssetEntry>(StringComparer.Ordinal);
            foreach (ArtAssetEntry e in entries)
            {
                ArtAssetEntry x; if (e == null || !expected.TryGetValue(e.AssetId, out x) || seen.ContainsKey(e.AssetId)) throw new FormatException("Invalid asset identity");
                if (e.CultureKey != x.CultureKey || e.Category != x.Category || e.DefName != x.DefName || e.TargetTexPath != x.TargetTexPath || e.SafeVanillaFallbackTexPath != x.SafeVanillaFallbackTexPath || e.ExpectedResolutionPx != x.ExpectedResolutionPx || e.IsRecolorableGrayscale != x.IsRecolorableGrayscale || e.Status != x.Status) throw new FormatException("Asset differs from canonical catalog: " + e.AssetId);
                seen.Add(e.AssetId, x);
            }
            if (seen.Count != expected.Count) throw new FormatException("Incomplete catalog");
            return new List<ArtAssetEntry>(CreateCanonical());
        }
    }

    public static class ArtTextureManifestXmlCodec
    {
        private static readonly string[] Fields = { "id", "culture", "category", "defName", "target", "fallback", "resolution", "grayscale", "status" };
        public static string Serialize(IEnumerable<ArtAssetEntry> entries)
        {
            List<ArtAssetEntry> valid = ArtTextureManifestBridgeModel.Validate(entries); string payload = Payload(valid); string digest = Digest(payload);
            return "<ArtTextureManifest StateDigest=\"" + digest + "\">" + payload + "</ArtTextureManifest>";
        }
        public static ReadOnlyCollection<ArtAssetEntry> Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml"); XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "ArtTextureManifest" || root.Attributes.Count != 1 || !root.HasAttribute("StateDigest")) throw new FormatException("Invalid root");
            List<ArtAssetEntry> entries = new List<ArtAssetEntry>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement; if (e == null || e.Name != "Asset" || e.Attributes.Count != Fields.Length || e.HasChildNodes) throw new FormatException("Invalid asset element");
                foreach (string f in Fields) if (!e.HasAttribute(f)) throw new FormatException("Missing attribute");
                int resolution; if (!Int32.TryParse(e.GetAttribute("resolution"), NumberStyles.None, CultureInfo.InvariantCulture, out resolution)) throw new FormatException("Invalid resolution");
                string gray = e.GetAttribute("grayscale"); if (gray != "true" && gray != "false") throw new FormatException("Invalid grayscale");
                entries.Add(new ArtAssetEntry(e.GetAttribute("id"), e.GetAttribute("culture"), e.GetAttribute("category"), e.GetAttribute("defName"), e.GetAttribute("target"), e.GetAttribute("fallback"), resolution, gray == "true", e.GetAttribute("status")));
            }
            string canonical = Serialize(entries); if (!String.Equals(xml, canonical, StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch");
            return ArtTextureManifestBridgeModel.CreateCanonical();
        }
        public static string StateDigest(IEnumerable<ArtAssetEntry> entries) { return Digest(Payload(ArtTextureManifestBridgeModel.Validate(entries))); }
        private static string Digest(string s)
        {
            using (SHA256 sha = SHA256.Create()) { byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(s)); StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture)); return b.ToString(); }
        }
        private static string Payload(IEnumerable<ArtAssetEntry> entries)
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.ConformanceLevel = ConformanceLevel.Fragment;
            using (XmlWriter w = XmlWriter.Create(b, settings)) foreach (ArtAssetEntry e in entries)
            {
                w.WriteStartElement("Asset"); string[] values = { e.AssetId, e.CultureKey, e.Category, e.DefName, e.TargetTexPath, e.SafeVanillaFallbackTexPath, e.ExpectedResolutionPx.ToString(CultureInfo.InvariantCulture), e.IsRecolorableGrayscale ? "true" : "false", e.Status };
                for (int i = 0; i < Fields.Length; i++) w.WriteAttributeString(Fields[i], values[i]); w.WriteEndElement();
            }
            return b.ToString();
        }
    }
}
