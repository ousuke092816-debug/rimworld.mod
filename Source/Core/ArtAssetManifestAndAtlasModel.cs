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
    // These records describe paths in the staged package, not proof that files were decoded
    // or that the game actually loaded the corresponding references.
    public sealed class ArtAtlasSpec
    {
        public string Path { get; private set; }
        public string Reference { get; private set; }
        public string Category { get; private set; }
        public int Width { get; private set; }
        public int Height { get; private set; }
        public bool RequireTransparentPixel { get; private set; }
        internal ArtAtlasSpec(string path, string reference, string category, int width, int height, bool transparent)
        { Path = path; Reference = reference; Category = category; Width = width; Height = height; RequireTransparentPixel = transparent; }
    }

    // Measurements and content hashes must come from a caller's PNG decoder and inventory.
    public sealed class ArtAtlasObservation
    {
        public string Path { get; private set; }
        public string Reference { get; private set; }
        public int Width { get; private set; }
        public int Height { get; private set; }
        public bool HasAlphaChannel { get; private set; }
        public long TransparentPixels { get; private set; }
        public string ContentSha256 { get; private set; }
        public ArtAtlasObservation(string path, string reference, int width, int height, bool hasAlphaChannel, long transparentPixels, string contentSha256)
        {
            ArtAtlasChecks.Text(path, "path"); ArtAtlasChecks.Text(reference, "reference");
            ArtAtlasChecks.Text(contentSha256, "contentSha256");
            if (width < 1 || width > 16384 || height < 1 || height > 16384) throw new ArgumentOutOfRangeException("width");
            if (transparentPixels < 0 || transparentPixels > (long)width * height || (!hasAlphaChannel && transparentPixels != 0)) throw new ArgumentOutOfRangeException("transparentPixels");
            if (!ArtAtlasChecks.HashValid(contentSha256)) throw new ArgumentException("Expected uppercase SHA-256.", "contentSha256");
            Path = path; Reference = reference; Width = width; Height = height; HasAlphaChannel = hasAlphaChannel;
            TransparentPixels = transparentPixels; ContentSha256 = contentSha256;
        }
    }

    public sealed class ArtAtlasSnapshot
    {
        public ReadOnlyCollection<ArtAtlasObservation> Observations { get; private set; }
        public ArtAtlasSnapshot(IEnumerable<ArtAtlasObservation> observations)
        {
            if (observations == null) throw new ArgumentNullException("observations");
            Dictionary<string, ArtAtlasSpec> expected = new Dictionary<string, ArtAtlasSpec>(StringComparer.Ordinal);
            foreach (ArtAtlasSpec spec in ArtAssetManifestAndAtlasModel.CreateCatalog()) expected.Add(spec.Path, spec);
            Dictionary<string, ArtAtlasObservation> seen = new Dictionary<string, ArtAtlasObservation>(StringComparer.OrdinalIgnoreCase);
            foreach (ArtAtlasObservation item in observations)
            {
                if (item == null) throw new ArgumentException("Null observation.", "observations");
                ArtAtlasSpec spec;
                if (!expected.TryGetValue(item.Path, out spec) || !seen.TryAddCompat(item.Path, item)) throw new ArgumentException("Unknown or duplicate path.", "observations");
                if (item.Reference != spec.Reference || item.Width != spec.Width || item.Height != spec.Height || !item.HasAlphaChannel || (spec.RequireTransparentPixel && item.TransparentPixels == 0))
                    throw new ArgumentException("Observation differs from the required specification: " + item.Path, "observations");
            }
            if (seen.Count != expected.Count) throw new ArgumentException("Incomplete staged catalog.", "observations");
            List<ArtAtlasObservation> ordered = new List<ArtAtlasObservation>();
            foreach (ArtAtlasSpec spec in ArtAssetManifestAndAtlasModel.CreateCatalog()) ordered.Add(seen[spec.Path]);
            Observations = ordered.AsReadOnly();
        }
    }

    public static class ArtAssetManifestAndAtlasModel
    {
        private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Names = {
            "StarmoundSteleWall,StarmoundArchive,StarmoundRepairBench,StarmoundAnchorLamp,StarmoundHammer,StarmoundEchoGun,StarmoundArmor,StarmoundMantle,StarmoundTablet,StarmoundSalt",
            "IrontreeGreenhouse,IrontreeFence,IrontreeBed,IrontreeVat,IrontreeSpear,IrontreeBlowgun,IrontreeCoat,IrontreeHood,IrontreeSap,IrontreeFungus",
            "ForgeFurnace,ForgeShieldWall,ForgeAnvil,ForgeGenerator,ForgeMaul,ForgeShotgun,ForgeArmor,ForgeMask,ForgeIron,ForgeCeramic",
            "WhitecrownWatchtower,WhitecrownTable,WhitecrownRack,WhitecrownFloor,WhitecrownSpear,WhitecrownBow,WhitecrownCoat,WhitecrownHelm,WhitecrownTextile,WhitecrownMeat",
            "TideringPurifier,TideringSeawall,TideringBasin,TideringRack,TideringHarpoon,TideringWaterJet,TideringCoat,TideringBoots,TideringSalt,TideringMembrane",
            "SkymarkTower,SkymarkSignal,SkymarkFrame,SkymarkBench,SkymarkRifle,SkymarkSword,SkymarkCoat,SkymarkGoggles,SkymarkLens,SkymarkFrameGood" };
        private static readonly string[] SwarmKeys = { "ReductionSwarm/Glider", "ReductionSwarm/Ingester", "ReductionSwarm/MembraneShield", "ReductionSwarm/PressureShooter", "ReductionSwarm/CoagulatedShell", "ReductionSwarm/Carrier", "ReductionSwarm/GreatReductionBed" };
        public static ReadOnlyCollection<string> FutureHairSheets()
        {
            List<string> paths = new List<string>();
            for (int i = 1; i <= 9; i++) paths.Add("Art/HairSheets/H" + i.ToString("00", CultureInfo.InvariantCulture) + ".png");
            return paths.AsReadOnly();
        }
        // Design keys, not final texture paths; dimensions and transparency are undecided.
        public static ReadOnlyCollection<string> FutureSwarmArtKeys() { return new List<string>(SwarmKeys).AsReadOnly(); }
        public static ReadOnlyCollection<ArtAtlasSpec> CreateCatalog()
        {
            List<ArtAtlasSpec> list = new List<ArtAtlasSpec>();
            for (int c = 0; c < Cultures.Length; c++)
            {
                string culture = Cultures[c].ToLowerInvariant();
                string[] names = Names[c].Split(',');
                for (int i = 0; i < names.Length; i++)
                {
                    string folder = i < 4 ? "Architecture" : i < 6 ? "Weapon" : i < 8 ? "Apparel" : "TradeGood";
                    string prefix = i < 4 ? "Arch" : i < 6 ? "Wep" : i < 8 ? "App" : "Good";
                    AddTexture(list, "Inheritance/Things/" + culture + "/" + folder + "/INH_" + prefix + "_" + names[i], "Item", 256, 256, true);
                }
                string[] genders = { "Male", "Female" }; string[] directions = { "south", "east", "north" };
                foreach (string gender in genders) foreach (string direction in directions)
                {
                    AddDirectional(list, "Inheritance/Species/" + culture + "/Body/" + gender, direction, "Body");
                    AddDirectional(list, "Inheritance/Species/" + culture + "/Head/" + gender + "_AverageNormal", direction, "Head");
                }
                AddTexture(list, "Inheritance/UI/Xenotypes/INH_Xeno_" + Cultures[c], "Icon", 128, 128, true);
            }
            AddTexture(list, "Inheritance/UI/Storytellers/LiraLarge", "Storyteller", 512, 512, true);
            AddTexture(list, "Inheritance/UI/Storytellers/LiraTiny", "Storyteller", 128, 128, true);
            string[] packs = { "Core", "World", "Colony" };
            foreach (string pack in packs)
            {
                string path = "Inheritance." + pack + "/About/Preview.png";
                list.Add(new ArtAtlasSpec(path, path, "Preview", 640, 360, false));
            }
            return list.AsReadOnly();
        }
        private static void AddTexture(List<ArtAtlasSpec> list, string reference, string category, int width, int height, bool transparent)
        { list.Add(new ArtAtlasSpec("Inheritance.Core/Textures/" + reference + ".png", reference, category, width, height, transparent)); }
        private static void AddDirectional(List<ArtAtlasSpec> list, string reference, string direction, string category)
        { list.Add(new ArtAtlasSpec("Inheritance.Core/Textures/" + reference + "_" + direction + ".png", reference, category, 256, 256, true)); }
    }

    public static class ArtAtlasSnapshotXml
    {
        public static string Serialize(ArtAtlasSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException("snapshot");
            string payload = Payload(snapshot);
            return "<ArtAtlas version=\"1\" sha256=\"" + ArtAtlasChecks.Hash(payload) + "\">" + payload + "</ArtAtlas>";
        }
        public static ArtAtlasSnapshot Deserialize(string xml)
        {
            ArtAtlasChecks.Text(xml, "xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            settings.MaxCharactersInDocument = 1000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (XmlReader r = XmlReader.Create(new StringReader(xml), settings)) doc.Load(r);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "ArtAtlas" || root.NamespaceURI.Length != 0 || root.Attributes.Count != 2 || root.GetAttribute("version") != "1" || !root.HasAttribute("sha256")) throw new FormatException("Invalid root.");
            string digest = root.GetAttribute("sha256"); if (!ArtAtlasChecks.HashValid(digest)) throw new FormatException("Invalid digest.");
            List<ArtAtlasObservation> items = new List<ArtAtlasObservation>();
            string[] fields = { "path", "reference", "width", "height", "alpha", "transparent", "sha256" };
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "Asset" || e.NamespaceURI.Length != 0 || e.Attributes.Count != fields.Length || e.HasChildNodes) throw new FormatException("Invalid asset.");
                foreach (string field in fields) if (!e.HasAttribute(field)) throw new FormatException("Missing asset field.");
                int width = ArtAtlasChecks.Int(e.GetAttribute("width")); int height = ArtAtlasChecks.Int(e.GetAttribute("height"));
                long transparent = ArtAtlasChecks.Long(e.GetAttribute("transparent")); string alpha = e.GetAttribute("alpha");
                if (alpha != "true" && alpha != "false") throw new FormatException("Invalid alpha.");
                items.Add(new ArtAtlasObservation(e.GetAttribute("path"), e.GetAttribute("reference"), width, height, alpha == "true", transparent, e.GetAttribute("sha256")));
            }
            ArtAtlasSnapshot snapshot = new ArtAtlasSnapshot(items);
            if (ArtAtlasChecks.Hash(Payload(snapshot)) != digest) throw new FormatException("Digest mismatch.");
            return snapshot;
        }
        private static string Payload(ArtAtlasSnapshot snapshot)
        {
            StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.ConformanceLevel = ConformanceLevel.Fragment;
            using (XmlWriter w = XmlWriter.Create(b, settings)) foreach (ArtAtlasObservation item in snapshot.Observations)
            {
                w.WriteStartElement("Asset"); w.WriteAttributeString("path", item.Path); w.WriteAttributeString("reference", item.Reference);
                w.WriteAttributeString("width", item.Width.ToString(CultureInfo.InvariantCulture)); w.WriteAttributeString("height", item.Height.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("alpha", item.HasAlphaChannel ? "true" : "false"); w.WriteAttributeString("transparent", item.TransparentPixels.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("sha256", item.ContentSha256); w.WriteEndElement();
            }
            return b.ToString();
        }
    }
    internal static class ArtAtlasChecks
    {
        internal static bool TryAddCompat<T>(this Dictionary<string, T> map, string key, T value) { if (map.ContainsKey(key)) return false; map.Add(key, value); return true; }
        internal static void Text(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 1000000 || value.Trim() != value || value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Invalid text.", name);
            XmlConvert.VerifyXmlChars(value);
        }
        internal static bool HashValid(string value)
        {
            if (value == null || value.Length != 64) return false;
            foreach (char c in value) if (!((c >= '0' && c <= '9') || (c >= 'A' && c <= 'F'))) return false;
            return true;
        }
        internal static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "");
        }
        internal static int Int(string value) { int n; if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) || n.ToString(CultureInfo.InvariantCulture) != value) throw new FormatException("Invalid integer."); return n; }
        internal static long Long(string value) { long n; if (!long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) || n.ToString(CultureInfo.InvariantCulture) != value) throw new FormatException("Invalid integer."); return n; }
    }
}
