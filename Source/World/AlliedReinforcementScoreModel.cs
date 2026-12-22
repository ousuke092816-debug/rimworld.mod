using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum AlliedReinforcementCulture { Starmound, Irontree, Forge, Whitecrown, Tidering, Skymark }

    public sealed class AlliedReinforcementAllocation
    {
        public string Role { get; private set; }
        public int Points { get; private set; }
        internal AlliedReinforcementAllocation(string role, int points) { Role = role; Points = points; }
    }

    // A self-contained planning snapshot. Percentages and costs are provisional model policy.
    // They do not spend goodwill or dispatch pawns in the game.
    public sealed class AlliedReinforcementScoreModel
    {
        private static readonly string[] PrimaryRoles = { "HeavyInfantry", "Medic", "Engineer", "HonorGuard", "Amphibious", "Sniper" };
        private readonly List<string> dlcs;
        private readonly List<AlliedReinforcementAllocation> allocations;

        public string RequestId { get; private set; }
        public AlliedReinforcementCulture Culture { get; private set; }
        public int BasePoints { get; private set; }
        public int ThreatPercent { get; private set; }
        public int GoodwillBefore { get; private set; }
        public int TotalPoints { get; private set; }
        public int GoodwillCost { get; private set; }
        public int GoodwillAfter { get { return GoodwillBefore - GoodwillCost; } }
        public IList<string> Dlcs { get { return dlcs.AsReadOnly(); } }
        public IList<AlliedReinforcementAllocation> Allocations { get { return allocations.AsReadOnly(); } }
        public string Digest { get { return ComputeDigest(Payload()); } }

        // Threat adds 0..300 percent to base points; cost is one goodwill per 500
        // points, rounded up. An unaffordable request is rejected without mutation.
        public AlliedReinforcementScoreModel(string requestId, AlliedReinforcementCulture culture,
            int basePoints, int threatPercent, int goodwillBefore, IEnumerable<string> enabledDlcs)
        {
            CheckId(requestId);
            if (!Enum.IsDefined(typeof(AlliedReinforcementCulture), culture)) throw new ArgumentOutOfRangeException("culture");
            if (basePoints < 1 || basePoints > 10000) throw new ArgumentOutOfRangeException("basePoints");
            if (threatPercent < 0 || threatPercent > 300) throw new ArgumentOutOfRangeException("threatPercent");
            if (goodwillBefore < 0 || goodwillBefore > 100) throw new ArgumentOutOfRangeException("goodwillBefore");
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            dlcs = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string dlc in enabledDlcs)
            {
                if (dlc == null) throw new ArgumentNullException("enabledDlcs");
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")
                    throw new ArgumentException("Unsupported DLC", "enabledDlcs");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC", "enabledDlcs");
                dlcs.Add(dlc);
            }
            dlcs.Sort(StringComparer.Ordinal);
            RequestId = requestId; Culture = culture; BasePoints = basePoints;
            ThreatPercent = threatPercent; GoodwillBefore = goodwillBefore;
            TotalPoints = (basePoints * (100 + threatPercent) + 99) / 100;
            GoodwillCost = (TotalPoints + 499) / 500;
            if (GoodwillCost > goodwillBefore) throw new InvalidOperationException("Insufficient goodwill");

            // Largest remainder allocation gives an exact sum, with stable role-order ties.
            int[] weights = { 60, 25, 15 };
            int[] points = new int[3]; int[] remainders = new int[3]; int assigned = 0;
            for (int i = 0; i < 3; i++)
            {
                int product = TotalPoints * weights[i];
                points[i] = product / 100; remainders[i] = product % 100; assigned += points[i];
            }
            while (assigned < TotalPoints)
            {
                int best = 0;
                for (int i = 1; i < 3; i++) if (remainders[i] > remainders[best]) best = i;
                points[best]++; remainders[best] = -1; assigned++;
            }
            allocations = new List<AlliedReinforcementAllocation>();
            allocations.Add(new AlliedReinforcementAllocation(PrimaryRoles[(int)culture], points[0]));
            allocations.Add(new AlliedReinforcementAllocation("LineInfantry", points[1]));
            allocations.Add(new AlliedReinforcementAllocation("Support", points[2]));
        }

        private static void CheckId(string id)
        {
            if (id == null) throw new ArgumentNullException("requestId");
            if (id.Length == 0 || id.Length > 128 || id.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Invalid request identifier", "requestId");
            foreach (char c in id)
                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') ||
                    (c >= '0' && c <= '9') || c == '_' || c == '-' || c == '.'))
                    throw new ArgumentException("Invalid request identifier", "requestId");
        }

        private static string N(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private string WriteXml(bool includeDigest)
        {
            StringBuilder result = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(result, settings))
            {
                writer.WriteStartElement("AlliedReinforcement");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("id", RequestId);
                writer.WriteAttributeString("culture", Culture.ToString());
                writer.WriteAttributeString("basePoints", N(BasePoints));
                writer.WriteAttributeString("threatPercent", N(ThreatPercent));
                writer.WriteAttributeString("goodwill", N(GoodwillBefore));
                if (includeDigest) writer.WriteAttributeString("sha256", Digest);
                foreach (string dlc in dlcs) { writer.WriteStartElement("Dlc"); writer.WriteAttributeString("name", dlc); writer.WriteEndElement(); }
                writer.WriteEndElement();
            }
            return result.ToString();
        }
        private string Payload() { return WriteXml(false); }
        public string ToXml() { return WriteXml(true); }
        private static string ComputeDigest(string payload)
        {
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(payload));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        private static string Attribute(XmlElement element, string name)
        {
            if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
            return element.GetAttribute(name);
        }
        private static int Number(string value)
        {
            int n;
            if (!Int32.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out n) || N(n) != value)
                throw new FormatException("Invalid number");
            return n;
        }

        public static AlliedReinforcementScoreModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 16384) throw new ArgumentException("Invalid XML length", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "AlliedReinforcement" || root.NamespaceURI.Length != 0 ||
                root.Attributes.Count != 7 || document.ChildNodes.Count != 1 || Attribute(root, "version") != "1")
                throw new FormatException("Invalid root");
            string cultureText = Attribute(root, "culture");
            AlliedReinforcementCulture culture;
            if (!Enum.TryParse<AlliedReinforcementCulture>(cultureText, false, out culture) ||
                !Enum.IsDefined(typeof(AlliedReinforcementCulture), culture) || culture.ToString() != cultureText)
                throw new FormatException("Invalid culture");
            List<string> enabled = new List<string>();
            foreach (XmlNode child in root.ChildNodes)
            {
                XmlElement element = child as XmlElement;
                if (element == null || element.Name != "Dlc" || element.NamespaceURI.Length != 0 ||
                    element.Attributes.Count != 1 || element.ChildNodes.Count != 0)
                    throw new FormatException("Invalid DLC element");
                enabled.Add(Attribute(element, "name"));
            }
            AlliedReinforcementScoreModel model = new AlliedReinforcementScoreModel(Attribute(root, "id"), culture,
                Number(Attribute(root, "basePoints")), Number(Attribute(root, "threatPercent")),
                Number(Attribute(root, "goodwill")), enabled);
            if (!String.Equals(Attribute(root, "sha256"), model.Digest, StringComparison.Ordinal))
                throw new FormatException("Digest mismatch");
            return model;
        }
    }
}
