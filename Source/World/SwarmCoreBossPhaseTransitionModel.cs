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
    // Standalone policy: one destroyed part advances each phase; rebuilding restores it
    // after the configured delay. Four destructions defeat the core.
    public sealed class SwarmCoreBossPhaseTransitionModel
    {
        private static readonly string[] Catalog = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        private readonly ReadOnlyCollection<string> dlcs;
        public int Phase { get; private set; }
        public int DestroyedParts { get; private set; }
        public int ReconstructionTicks { get; private set; }
        public int ReconstructionDelay { get; private set; }
        public bool Victory { get { return Phase == 4 && DestroyedParts == 4; } }
        internal static int VictoryReward(int packCount) { return 1000 + 250 * packCount; }
        public int Reward { get { return Victory ? VictoryReward(dlcs.Count) : 0; } }
        public ReadOnlyCollection<string> EnabledDlcs { get { return dlcs; } }

        public SwarmCoreBossPhaseTransitionModel(int phase, int destroyedParts, int reconstructionTicks, int reconstructionDelay, IEnumerable<string> enabledDlcs)
        {
            if (phase < 1 || phase > 4) throw new ArgumentOutOfRangeException("phase");
            if (destroyedParts < 0 || destroyedParts > 4 || destroyedParts > phase || (destroyedParts == 4 && phase != 4)) throw new ArgumentOutOfRangeException("destroyedParts");
            if (reconstructionDelay < 1 || reconstructionDelay > 10000000) throw new ArgumentOutOfRangeException("reconstructionDelay");
            if (reconstructionTicks < 0 || reconstructionTicks >= reconstructionDelay || (destroyedParts == 0 && reconstructionTicks != 0) || (destroyedParts == 4 && reconstructionTicks != 0)) throw new ArgumentOutOfRangeException("reconstructionTicks");
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            HashSet<string> set = new HashSet<string>(StringComparer.Ordinal);
            foreach (string item in enabledDlcs)
            {
                if (String.IsNullOrWhiteSpace(item) || Array.IndexOf(Catalog, item) < 0 || !set.Add(item)) throw new ArgumentException("Invalid or duplicate DLC.", "enabledDlcs");
            }
            List<string> ordered = new List<string>();
            foreach (string item in Catalog) if (set.Contains(item)) ordered.Add(item);
            dlcs = ordered.AsReadOnly();
            Phase = phase; DestroyedParts = destroyedParts; ReconstructionTicks = reconstructionTicks; ReconstructionDelay = reconstructionDelay;
        }

        public SwarmCoreBossPhaseTransitionModel DestroyPart()
        {
            if (Victory) throw new InvalidOperationException("The core is already defeated.");
            int count = DestroyedParts + 1;
            return new SwarmCoreBossPhaseTransitionModel(Math.Min(4, Math.Max(Phase, count + 1)), count, 0, ReconstructionDelay, dlcs);
        }

        public SwarmCoreBossPhaseTransitionModel AdvanceTicks(int ticks)
        {
            if (ticks < 0) throw new ArgumentOutOfRangeException("ticks");
            if (Victory || DestroyedParts == 0 || ticks == 0) return this;
            long elapsed = (long)ReconstructionTicks + ticks;
            int rebuilt = (int)Math.Min((long)DestroyedParts, elapsed / ReconstructionDelay);
            int remaining = DestroyedParts - rebuilt;
            int remainder = remaining == 0 ? 0 : (int)(elapsed % ReconstructionDelay);
            return new SwarmCoreBossPhaseTransitionModel(Phase, remaining, remainder, ReconstructionDelay, dlcs);
        }

        public string IntegrityDigest { get { return Hash(WriteXml(null)); } }
        public string ToXml() { return WriteXml(IntegrityDigest); }
        private string WriteXml(string digest)
        {
            StringBuilder builder = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false, NewLineHandling = NewLineHandling.None };
            using (XmlWriter writer = XmlWriter.Create(builder, settings))
            {
                writer.WriteStartElement("SwarmCoreBoss");
                writer.WriteAttributeString("version", "1");
                writer.WriteAttributeString("phase", Phase.ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("destroyed", DestroyedParts.ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("ticks", ReconstructionTicks.ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("delay", ReconstructionDelay.ToString(CultureInfo.InvariantCulture));
                if (digest != null) writer.WriteAttributeString("digest", digest);
                foreach (string dlc in dlcs) writer.WriteElementString("Dlc", dlc);
                writer.WriteEndElement();
            }
            return builder.ToString();
        }
        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder b = new StringBuilder(64);
                foreach (byte item in bytes) b.Append(item.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public static SwarmCoreBossPhaseTransitionModel FromXml(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is required.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 100000 };
            XmlDocument document = new XmlDocument();
            document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "SwarmCoreBoss" || root.GetAttribute("version") != "1") throw new FormatException("Invalid root or version.");
            int phase, destroyed, ticks, delay;
            if (!Int32.TryParse(root.GetAttribute("phase"), NumberStyles.None, CultureInfo.InvariantCulture, out phase) ||
                !Int32.TryParse(root.GetAttribute("destroyed"), NumberStyles.None, CultureInfo.InvariantCulture, out destroyed) ||
                !Int32.TryParse(root.GetAttribute("ticks"), NumberStyles.None, CultureInfo.InvariantCulture, out ticks) ||
                !Int32.TryParse(root.GetAttribute("delay"), NumberStyles.None, CultureInfo.InvariantCulture, out delay)) throw new FormatException("Invalid number.");
            List<string> enabled = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "Dlc" || element.HasAttributes || element.ChildNodes.Count != 1 || element.FirstChild.NodeType != XmlNodeType.Text) throw new FormatException("Invalid DLC element.");
                enabled.Add(element.InnerText);
            }
            SwarmCoreBossPhaseTransitionModel result = new SwarmCoreBossPhaseTransitionModel(phase, destroyed, ticks, delay, enabled);
            if (!String.Equals(xml, result.ToXml(), StringComparison.Ordinal)) throw new FormatException("Noncanonical or corrupted XML.");
            return result;
        }
    }
}
