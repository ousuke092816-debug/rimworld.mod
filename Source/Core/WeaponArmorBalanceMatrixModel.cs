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
    public enum EquipmentBalanceKind { Melee, Ranged, Apparel }

    // Measurements and policy are supplied by the caller; neither is a game balance verdict.
    public sealed class EquipmentBalanceItem
    {
        public string Id { get; private set; }
        public string Culture { get; private set; }
        public EquipmentBalanceKind Kind { get; private set; }
        public decimal Dps { get; private set; }
        public decimal Range { get; private set; }
        public decimal Cold { get; private set; }
        public decimal Heat { get; private set; }
        public decimal Cost { get; private set; }

        public EquipmentBalanceItem(string id, string culture, EquipmentBalanceKind kind, decimal dps, decimal range, decimal cold, decimal heat, decimal cost)
        {
            WeaponArmorBalanceMatrixModel.CheckText(id, "id");
            WeaponArmorBalanceMatrixModel.CheckText(culture, "culture");
            if (!Enum.IsDefined(typeof(EquipmentBalanceKind), kind)) throw new ArgumentOutOfRangeException("kind");
            if (dps < 0 || dps > 10000 || range < 0 || range > 10000 || cold < 0 || cold > 10000 || heat < 0 || heat > 10000 || cost <= 0 || cost > 1000000) throw new ArgumentOutOfRangeException("measurements");
            if (kind == EquipmentBalanceKind.Apparel && (dps != 0 || range != 0)) throw new ArgumentException("Apparel cannot have weapon measurements.");
            if (kind != EquipmentBalanceKind.Apparel && (dps <= 0 || cold != 0 || heat != 0)) throw new ArgumentException("Invalid weapon measurements.");
            if (kind == EquipmentBalanceKind.Melee && range != 0) throw new ArgumentException("Melee range is not a ranged measurement.");
            if (kind == EquipmentBalanceKind.Ranged && range <= 0) throw new ArgumentException("Ranged range must be positive.");
            Id = id; Culture = culture; Kind = kind; Dps = dps; Range = range; Cold = cold; Heat = heat; Cost = cost;
        }
    }

    public sealed class EquipmentBalancePolicy
    {
        public decimal DpsScale { get; private set; }
        public decimal RangeScale { get; private set; }
        public decimal ColdScale { get; private set; }
        public decimal HeatScale { get; private set; }
        public decimal CostScale { get; private set; }
        public decimal BiasRatio { get; private set; }
        public EquipmentBalancePolicy(decimal dpsScale, decimal rangeScale, decimal coldScale, decimal heatScale, decimal costScale, decimal biasRatio)
        {
            decimal[] values = { dpsScale, rangeScale, coldScale, heatScale, costScale };
            foreach (decimal value in values) if (value < 0.001m || value > 1000000m) throw new ArgumentOutOfRangeException("scale");
            if (biasRatio <= 1 || biasRatio > 100) throw new ArgumentOutOfRangeException("biasRatio");
            DpsScale = dpsScale; RangeScale = rangeScale; ColdScale = coldScale; HeatScale = heatScale; CostScale = costScale; BiasRatio = biasRatio;
        }
    }

    public sealed class EquipmentBalanceScore
    {
        public EquipmentBalanceItem Item { get; private set; }
        public decimal Score { get; private set; }
        public bool AbovePeerThreshold { get; private set; }
        internal EquipmentBalanceScore(EquipmentBalanceItem item, decimal score, bool above) { Item = item; Score = score; AbovePeerThreshold = above; }
    }

    public sealed class WeaponArmorBalanceMatrix
    {
        private readonly ReadOnlyCollection<EquipmentBalanceItem> items;
        public ReadOnlyCollection<EquipmentBalanceItem> Items { get { return items; } }
        public EquipmentBalancePolicy Policy { get; private set; }
        public string Digest { get { return WeaponArmorBalanceMatrixModel.Digest(this); } }
        public WeaponArmorBalanceMatrix(IEnumerable<EquipmentBalanceItem> source, EquipmentBalancePolicy policy)
        {
            if (source == null) throw new ArgumentNullException("source");
            if (policy == null) throw new ArgumentNullException("policy");
            List<EquipmentBalanceItem> list = new List<EquipmentBalanceItem>();
            foreach (EquipmentBalanceItem item in source) { if (item == null) throw new ArgumentException("Null item."); list.Add(item); if (list.Count > 24) throw new ArgumentException("Too many items."); }
            list.Sort(delegate(EquipmentBalanceItem a, EquipmentBalanceItem b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            WeaponArmorBalanceMatrixModel.ValidateCatalogue(list);
            items = list.AsReadOnly(); Policy = policy;
        }
        public ReadOnlyCollection<EquipmentBalanceScore> Evaluate() { return WeaponArmorBalanceMatrixModel.Evaluate(this); }
        public string ToXml() { return WeaponArmorBalanceMatrixModel.Serialize(this); }
    }

    public static class WeaponArmorBalanceMatrixModel
    {
        // Each row is culture, melee, ranged, fixed ranged reach, two apparel identifiers.
        private static readonly string[,] Catalogue = {
            { "Starmound", "StarmoundHammer", "StarmoundEchoGun", "30", "StarmoundArmor", "StarmoundMantle" },
            { "Irontree", "IrontreeSpear", "IrontreeBlowgun", "22", "IrontreeCoat", "IrontreeHood" },
            { "Forge", "ForgeMaul", "ForgeShotgun", "16", "ForgeArmor", "ForgeMask" },
            { "Whitecrown", "WhitecrownSpear", "WhitecrownBow", "31", "WhitecrownCoat", "WhitecrownHelm" },
            { "Tidering", "TideringHarpoon", "TideringWaterJet", "23", "TideringCoat", "TideringBoots" },
            { "Skymark", "SkymarkSword", "SkymarkRifle", "40", "SkymarkCoat", "SkymarkGoggles" }
        };
        internal static void CheckText(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128 || value.Trim() != value || value.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0) throw new ArgumentException("Invalid text.", name);
        }
        internal static void ValidateCatalogue(List<EquipmentBalanceItem> list)
        {
            if (list.Count != 24) throw new ArgumentException("Exactly 24 catalogue items are required.");
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (EquipmentBalanceItem item in list)
            {
                if (!seen.Add(item.Id)) throw new ArgumentException("Duplicate item.");
                bool found = false;
                for (int i = 0; i < 6; i++) for (int j = 1; j <= 5; j++)
                {
                    if (j == 3 || item.Id != Catalogue[i, j]) continue;
                    EquipmentBalanceKind expected = j == 1 ? EquipmentBalanceKind.Melee : j == 2 ? EquipmentBalanceKind.Ranged : EquipmentBalanceKind.Apparel;
                    if (item.Culture != Catalogue[i, 0] || item.Kind != expected || (j == 2 && item.Range != Decimal.Parse(Catalogue[i, 3], CultureInfo.InvariantCulture))) throw new ArgumentException("Catalogue mismatch.");
                    found = true;
                }
                if (!found) throw new ArgumentException("Unknown catalogue item.");
            }
        }
        // Equal weight for relevant normalized benefits; normalized cost reduces each score.
        // Peer means are calculated separately for melee, ranged, and apparel.
        private static decimal Score(EquipmentBalanceItem item, EquipmentBalancePolicy p)
        {
            decimal benefit = item.Kind == EquipmentBalanceKind.Melee ? item.Dps / p.DpsScale :
                item.Kind == EquipmentBalanceKind.Ranged ? (item.Dps / p.DpsScale + item.Range / p.RangeScale) / 2m :
                (item.Cold / p.ColdScale + item.Heat / p.HeatScale) / 2m;
            return benefit / (1m + item.Cost / p.CostScale);
        }
        internal static ReadOnlyCollection<EquipmentBalanceScore> Evaluate(WeaponArmorBalanceMatrix matrix)
        {
            decimal[] sums = new decimal[3]; int[] counts = new int[3];
            foreach (EquipmentBalanceItem item in matrix.Items) { int k = (int)item.Kind; sums[k] += Score(item, matrix.Policy); counts[k]++; }
            List<EquipmentBalanceScore> result = new List<EquipmentBalanceScore>();
            foreach (EquipmentBalanceItem item in matrix.Items)
            {
                int k = (int)item.Kind; decimal score = Score(item, matrix.Policy);
                result.Add(new EquipmentBalanceScore(item, score, score > sums[k] / counts[k] * matrix.Policy.BiasRatio));
            }
            return result.AsReadOnly();
        }
        private static string N(decimal n) { return n.ToString("0.############################", CultureInfo.InvariantCulture); }
        private static void A(XmlWriter w, string key, decimal value) { w.WriteAttributeString(key, N(value)); }
        private static string Payload(WeaponArmorBalanceMatrix matrix, string digest)
        {
            if (matrix == null) throw new ArgumentNullException("matrix");
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false;
            using (XmlWriter w = XmlWriter.Create(text, settings))
            {
                w.WriteStartElement("equipmentBalance"); w.WriteAttributeString("version", "1");
                if (digest != null) w.WriteAttributeString("sha256", digest);
                EquipmentBalancePolicy p = matrix.Policy;
                w.WriteStartElement("policy"); A(w, "dpsScale", p.DpsScale); A(w, "rangeScale", p.RangeScale); A(w, "coldScale", p.ColdScale); A(w, "heatScale", p.HeatScale); A(w, "costScale", p.CostScale); A(w, "biasRatio", p.BiasRatio); w.WriteEndElement();
                foreach (EquipmentBalanceItem item in matrix.Items)
                {
                    w.WriteStartElement("item"); w.WriteAttributeString("id", item.Id); w.WriteAttributeString("culture", item.Culture); w.WriteAttributeString("kind", item.Kind.ToString());
                    A(w, "dps", item.Dps); A(w, "range", item.Range); A(w, "cold", item.Cold); A(w, "heat", item.Heat); A(w, "cost", item.Cost); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return text.ToString();
        }
        public static string Digest(WeaponArmorBalanceMatrix matrix)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(Payload(matrix, null));
            using (SHA256 hash = SHA256.Create()) { byte[] data = hash.ComputeHash(bytes); StringBuilder s = new StringBuilder(64); foreach (byte b in data) s.Append(b.ToString("x2", CultureInfo.InvariantCulture)); return s.ToString(); }
        }
        public static string Serialize(WeaponArmorBalanceMatrix matrix) { return Payload(matrix, Digest(matrix)); }
        private static void Attributes(XmlElement e, params string[] names)
        {
            if (e.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute.");
        }
        private static decimal ReadNumber(XmlElement e, string name)
        {
            decimal n; string value = e.GetAttribute(name);
            if (!Decimal.TryParse(value, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n) || N(n) != value) throw new FormatException("Invalid number.");
            return n;
        }
        public static WeaponArmorBalanceMatrix Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 100000) throw new ArgumentException("Invalid XML length.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 100000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            if (doc.ChildNodes.Count != 1 || doc.DocumentElement == null || doc.DocumentElement.Name != "equipmentBalance") throw new FormatException("Unexpected root.");
            XmlElement root = doc.DocumentElement; Attributes(root, "version", "sha256");
            if (root.GetAttribute("version") != "1" || root.ChildNodes.Count != 25) throw new FormatException("Unexpected document.");
            XmlElement p = root.ChildNodes[0] as XmlElement;
            if (p == null || p.Name != "policy" || p.HasChildNodes) throw new FormatException("Invalid policy.");
            Attributes(p, "dpsScale", "rangeScale", "coldScale", "heatScale", "costScale", "biasRatio");
            EquipmentBalancePolicy policy = new EquipmentBalancePolicy(ReadNumber(p, "dpsScale"), ReadNumber(p, "rangeScale"), ReadNumber(p, "coldScale"), ReadNumber(p, "heatScale"), ReadNumber(p, "costScale"), ReadNumber(p, "biasRatio"));
            List<EquipmentBalanceItem> items = new List<EquipmentBalanceItem>();
            for (int i = 1; i < root.ChildNodes.Count; i++)
            {
                XmlElement e = root.ChildNodes[i] as XmlElement;
                if (e == null || e.Name != "item" || e.HasChildNodes) throw new FormatException("Invalid item.");
                Attributes(e, "id", "culture", "kind", "dps", "range", "cold", "heat", "cost");
                string kindText = e.GetAttribute("kind"); EquipmentBalanceKind kind;
                if (!Enum.TryParse<EquipmentBalanceKind>(kindText, out kind) || kind.ToString() != kindText || !Enum.IsDefined(typeof(EquipmentBalanceKind), kind)) throw new FormatException("Invalid kind.");
                items.Add(new EquipmentBalanceItem(e.GetAttribute("id"), e.GetAttribute("culture"), kind, ReadNumber(e, "dps"), ReadNumber(e, "range"), ReadNumber(e, "cold"), ReadNumber(e, "heat"), ReadNumber(e, "cost")));
            }
            WeaponArmorBalanceMatrix matrix = new WeaponArmorBalanceMatrix(items, policy);
            if (!String.Equals(root.GetAttribute("sha256"), Digest(matrix), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return matrix;
        }
    }
}
