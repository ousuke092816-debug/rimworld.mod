using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum InvasionFrontPhase { Reconnaissance, Infiltration, Encirclement, Purification }

    // Weights and phase readiness are caller-supplied planning policy, not game rules.
    public sealed class InvasionFrontForce
    {
        public string Id { get; private set; }
        public bool IsBed { get; private set; }
        public int Weight { get; private set; }

        public InvasionFrontForce(string id, bool isBed, int weight)
        {
            InvasionFrontValidation.Text(id, "id");
            if (weight < 0 || weight > 1000000) throw new ArgumentOutOfRangeException("weight");
            Id = id; IsBed = isBed; Weight = weight;
        }
    }

    public sealed class InvasionFrontAllocation
    {
        public string Id { get; private set; }
        public bool IsBed { get; private set; }
        public int Amount { get; private set; }
        internal InvasionFrontAllocation(string id, bool isBed, int amount)
        { Id = id; IsBed = isBed; Amount = amount; }
    }

    // Each proposal is a caller-confirmed adjacent edge; topology is external to this model.
    public sealed class InvasionFrontExpansion
    {
        public int SourceTile { get; private set; }
        public int TargetTile { get; private set; }
        public InvasionFrontExpansion(int sourceTile, int targetTile)
        {
            if (sourceTile < 0) throw new ArgumentOutOfRangeException("sourceTile");
            if (targetTile < 0 || targetTile == sourceTile) throw new ArgumentOutOfRangeException("targetTile");
            SourceTile = sourceTile; TargetTile = targetTile;
        }
    }

    public sealed class ReductionSwarmInvasionFrontModel
    {
        public InvasionFrontPhase Phase { get; private set; }
        public int Budget { get; private set; }
        public ReadOnlyCollection<int> Tiles { get; private set; }
        public ReadOnlyCollection<InvasionFrontForce> Forces { get; private set; }

        public ReductionSwarmInvasionFrontModel(InvasionFrontPhase phase, int budget,
            IEnumerable<int> tiles, IEnumerable<InvasionFrontForce> forces)
        {
            if (!Enum.IsDefined(typeof(InvasionFrontPhase), phase)) throw new ArgumentOutOfRangeException("phase");
            if (budget < 0 || budget > 1000000000) throw new ArgumentOutOfRangeException("budget");
            if (tiles == null) throw new ArgumentNullException("tiles");
            if (forces == null) throw new ArgumentNullException("forces");
            SortedSet<int> tileSet = new SortedSet<int>();
            foreach (int tile in tiles)
            {
                if (tile < 0) throw new ArgumentOutOfRangeException("tiles");
                if (!tileSet.Add(tile)) throw new ArgumentException("Duplicate tile.", "tiles");
                if (tileSet.Count > 4096) throw new ArgumentException("Too many tiles.", "tiles");
            }
            if (tileSet.Count == 0) throw new ArgumentException("At least one tile is required.", "tiles");
            SortedDictionary<string, InvasionFrontForce> forceSet = new SortedDictionary<string, InvasionFrontForce>(StringComparer.Ordinal);
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int beds = 0; long weightSum = 0;
            foreach (InvasionFrontForce force in forces)
            {
                if (force == null) throw new ArgumentException("Null force.", "forces");
                if (!names.Add(force.Id)) throw new ArgumentException("Duplicate force identifier.", "forces");
                forceSet.Add(force.Id, force); if (force.IsBed) beds++; weightSum += force.Weight;
                if (forceSet.Count > 8) throw new ArgumentException("Too many forces.", "forces");
            }
            if (forceSet.Count != 8 || beds != 1) throw new ArgumentException("Seven units and one bed are required.", "forces");
            if (weightSum == 0) throw new ArgumentException("At least one weight must be positive.", "forces");
            Phase = phase; Budget = budget; Tiles = new List<int>(tileSet).AsReadOnly();
            Forces = new List<InvasionFrontForce>(forceSet.Values).AsReadOnly();
        }

        // Largest remainder, with ordinal identifier order as the deterministic tie-break.
        public ReadOnlyCollection<InvasionFrontAllocation> Allocate()
        {
            long total = 0; foreach (InvasionFrontForce force in Forces) total += force.Weight;
            int[] amounts = new int[Forces.Count]; long[] remainder = new long[Forces.Count]; int assigned = 0;
            for (int i = 0; i < Forces.Count; i++)
            {
                long product = (long)Budget * Forces[i].Weight;
                amounts[i] = (int)(product / total); remainder[i] = product % total; assigned += amounts[i];
            }
            for (int left = Budget - assigned; left > 0; left--)
            {
                int best = 0;
                for (int i = 1; i < remainder.Length; i++) if (remainder[i] > remainder[best]) best = i;
                amounts[best]++; remainder[best] = -1;
            }
            List<InvasionFrontAllocation> result = new List<InvasionFrontAllocation>();
            for (int i = 0; i < Forces.Count; i++) result.Add(new InvasionFrontAllocation(Forces[i].Id, Forces[i].IsBed, amounts[i]));
            return result.AsReadOnly();
        }

        public ReductionSwarmInvasionFrontModel AdvancePhase(bool ready)
        {
            if (!ready) throw new InvalidOperationException("Phase readiness was not established.");
            if (Phase == InvasionFrontPhase.Purification) throw new InvalidOperationException("The final phase cannot advance.");
            return new ReductionSwarmInvasionFrontModel((InvasionFrontPhase)((int)Phase + 1), Budget, Tiles, Forces);
        }

        public ReductionSwarmInvasionFrontModel Expand(IEnumerable<InvasionFrontExpansion> proposals)
        {
            if (proposals == null) throw new ArgumentNullException("proposals");
            if (Phase == InvasionFrontPhase.Purification) throw new InvalidOperationException("Expansion is unavailable during purification.");
            HashSet<int> original = new HashSet<int>(Tiles); SortedSet<int> next = new SortedSet<int>(Tiles);
            int count = 0;
            foreach (InvasionFrontExpansion edge in proposals)
            {
                if (edge == null) throw new ArgumentException("Null expansion.", "proposals");
                if (!original.Contains(edge.SourceTile)) throw new ArgumentException("Source is not in the original front.", "proposals");
                if (!next.Add(edge.TargetTile)) throw new ArgumentException("Duplicate or already occupied target.", "proposals");
                if (next.Count > 4096) throw new ArgumentException("Too many tiles.", "proposals");
                count++;
            }
            if (count == 0) throw new ArgumentException("At least one expansion is required.", "proposals");
            return new ReductionSwarmInvasionFrontModel(Phase, Budget, next, Forces);
        }
    }

    internal static class InvasionFrontValidation
    {
        internal static void Text(string value, string name)
        {
            if (value == null) throw new ArgumentNullException(name);
            if (value.Length == 0 || value.Length > 128 || value.Trim() != value ||
                value.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid identifier.", name);
            try { XmlConvert.VerifyXmlChars(value); }
            catch (XmlException e) { throw new ArgumentException("Invalid XML characters.", name, e); }
        }
    }

    // Hash covers the canonical UTF-8 body and detects changes; it is not authentication.
    public static class ReductionSwarmInvasionFrontXml
    {
        private const int MaxXml = 1000000;
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Body(ReductionSwarmInvasionFrontModel model)
        {
            StringBuilder text = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("front"); writer.WriteAttributeString("phase", Number((int)model.Phase));
                writer.WriteAttributeString("budget", Number(model.Budget));
                foreach (int tile in model.Tiles) { writer.WriteStartElement("tile"); writer.WriteAttributeString("id", Number(tile)); writer.WriteEndElement(); }
                foreach (InvasionFrontForce force in model.Forces)
                {
                    writer.WriteStartElement("force"); writer.WriteAttributeString("id", force.Id);
                    writer.WriteAttributeString("bed", force.IsBed ? "1" : "0"); writer.WriteAttributeString("weight", Number(force.Weight)); writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return text.ToString();
        }
        public static string Digest(ReductionSwarmInvasionFrontModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(Body(model)))).Replace("-", "").ToLowerInvariant();
        }
        public static string Serialize(ReductionSwarmInvasionFrontModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            return "<snapshot version=\"1\" sha256=\"" + Digest(model) + "\">" + Body(model) + "</snapshot>";
        }
        private static string Attribute(XmlElement e, string name)
        { if (!e.HasAttribute(name)) throw new FormatException("Missing attribute: " + name); return e.GetAttribute(name); }
        private static int Integer(XmlElement e, string name)
        {
            int result;
            if (!Int32.TryParse(Attribute(e, name), NumberStyles.None, CultureInfo.InvariantCulture, out result)) throw new FormatException("Invalid integer: " + name);
            return result;
        }
        public static ReductionSwarmInvasionFrontModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > MaxXml) throw new FormatException("Invalid XML length.");
            if (xml.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0) throw new FormatException("Invalid XML content.");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null; settings.MaxCharactersInDocument = MaxXml;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null; document.PreserveWhitespace = true;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.ChildNodes.Count != 1 || Attribute(root, "version") != "1") throw new FormatException("Invalid snapshot.");
            XmlElement front = root.FirstChild as XmlElement;
            if (front == null || front.Name != "front") throw new FormatException("Invalid front.");
            List<int> tiles = new List<int>(); List<InvasionFrontForce> forces = new List<InvasionFrontForce>();
            foreach (XmlNode node in front.ChildNodes)
            {
                XmlElement item = node as XmlElement;
                if (item == null || item.HasChildNodes) throw new FormatException("Invalid item.");
                if (item.Name == "tile") { tiles.Add(Integer(item, "id")); if (tiles.Count > 4096) throw new FormatException("Too many tiles."); }
                else if (item.Name == "force")
                {
                    string bed = Attribute(item, "bed"); if (bed != "0" && bed != "1") throw new FormatException("Invalid bed flag.");
                    forces.Add(new InvasionFrontForce(Attribute(item, "id"), bed == "1", Integer(item, "weight")));
                    if (forces.Count > 8) throw new FormatException("Too many forces.");
                }
                else throw new FormatException("Invalid item name.");
            }
            ReductionSwarmInvasionFrontModel model = new ReductionSwarmInvasionFrontModel((InvasionFrontPhase)Integer(front, "phase"), Integer(front, "budget"), tiles, forces);
            if (!String.Equals(xml, Serialize(model), StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or integrity failure.");
            return model;
        }
    }
}
