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
    // Caller-selected policy, independent of the native storyteller's rules.
    public sealed class LiraNarrativeTensionPacingModel
    {
        private static readonly string[] Scenarios = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark", "four-fires-one-home", "six-hands-home" };
        private static readonly string[] Beats = { "archive-survey", "seed-supply", "forge-contract", "whitecrown-treaty", "tidering-relief", "skymark-signal", "four-fires-gathering", "six-hands-cooperation" };
        private readonly ReadOnlyCollection<string> dlcs;
        public string Scenario { get; private set; }
        public string ScenarioBeat { get { return Beats[Array.IndexOf(Scenarios, Scenario)]; } }
        public int Day { get; private set; }
        public int Tension { get; private set; }
        public int RisePerDay { get; private set; }
        public int MercyDays { get; private set; }
        public int CooldownRemaining { get; private set; }
        public IList<string> Dlcs { get { return dlcs; } }

        public LiraNarrativeTensionPacingModel(string scenario, int day, int tension, int risePerDay, int mercyDays, int cooldownRemaining, IEnumerable<string> dlcs)
        {
            if (scenario == null) throw new ArgumentNullException("scenario");
            if (Array.IndexOf(Scenarios, scenario) < 0) throw new ArgumentException("Unknown scenario.", "scenario");
            Check(day, 0, Int32.MaxValue, "day"); Check(tension, 0, 100, "tension");
            Check(risePerDay, 0, 100, "risePerDay"); Check(mercyDays, 1, 1000000, "mercyDays");
            Check(cooldownRemaining, 0, mercyDays, "cooldownRemaining");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string dlc in dlcs)
            {
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlcs");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC.", "dlcs");
            }
            List<string> sorted = new List<string>(seen); sorted.Sort(StringComparer.Ordinal); this.dlcs = sorted.AsReadOnly();
            Scenario = scenario; Day = day; Tension = tension; RisePerDay = risePerDay; MercyDays = mercyDays; CooldownRemaining = cooldownRemaining;
        }
        private static void Check(int n, int min, int max, string name) { if (n < min || n > max) throw new ArgumentOutOfRangeException(name); }
        public LiraNarrativeTensionPacingModel Advance(int days)
        {
            Check(days, 0, Int32.MaxValue - Day, "days");
            int elapsed = Math.Max(0, days - CooldownRemaining);
            int next = (int)Math.Min(100L, Tension + (long)elapsed * RisePerDay);
            return new LiraNarrativeTensionPacingModel(Scenario, Day + days, next, RisePerDay, MercyDays, Math.Max(0, CooldownRemaining - days), dlcs);
        }
        // A trial consumes accumulated tension and starts a period with no growth.
        public LiraNarrativeTensionPacingModel RecordTrial()
        {
            if (CooldownRemaining != 0) throw new InvalidOperationException("Mercy cooldown is active.");
            return new LiraNarrativeTensionPacingModel(Scenario, Day, 0, RisePerDay, MercyDays, MercyDays, dlcs);
        }
    }

    public static class LiraNarrativeTensionPacingXml
    {
        private static string N(int n) { return n.ToString(CultureInfo.InvariantCulture); }
        private static string Render(LiraNarrativeTensionPacingModel model, string digest)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings s = new XmlWriterSettings(); s.OmitXmlDeclaration = true;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("liraTension"); w.WriteAttributeString("version", "1");
                if (digest != null) w.WriteAttributeString("sha256", digest);
                w.WriteAttributeString("scenario", model.Scenario); w.WriteAttributeString("beat", model.ScenarioBeat);
                w.WriteAttributeString("day", N(model.Day)); w.WriteAttributeString("tension", N(model.Tension));
                w.WriteAttributeString("rise", N(model.RisePerDay)); w.WriteAttributeString("mercy", N(model.MercyDays));
                w.WriteAttributeString("cooldown", N(model.CooldownRemaining));
                foreach (string dlc in model.Dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", dlc); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Digest(LiraNarrativeTensionPacingModel model)
        {
            if (model == null) throw new ArgumentNullException("model");
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(Render(model, null))); StringBuilder b = new StringBuilder();
                foreach (byte value in hash) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
        public static string Serialize(LiraNarrativeTensionPacingModel model) { return Render(model, Digest(model)); }
        private static int Number(XmlElement e, string name)
        {
            int n; string text = e.GetAttribute(name);
            if (!Int32.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out n) || N(n) != text) throw new FormatException("Invalid " + name);
            return n;
        }
        public static LiraNarrativeTensionPacingModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.IgnoreWhitespace = true; settings.MaxCharactersInDocument = 100000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "liraTension" || root.NamespaceURI.Length != 0 || root.GetAttribute("version") != "1" || root.Attributes.Count != 9) throw new FormatException("Invalid root.");
            List<string> dlcs = new List<string>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "dlc" || e.NamespaceURI.Length != 0 || e.Attributes.Count != 1 || !e.HasAttribute("name") || e.HasChildNodes) throw new FormatException("Invalid DLC entry.");
                dlcs.Add(e.GetAttribute("name"));
            }
            LiraNarrativeTensionPacingModel model = new LiraNarrativeTensionPacingModel(root.GetAttribute("scenario"), Number(root, "day"), Number(root, "tension"), Number(root, "rise"), Number(root, "mercy"), Number(root, "cooldown"), dlcs);
            if (root.GetAttribute("beat") != model.ScenarioBeat || root.GetAttribute("sha256") != Digest(model)) throw new FormatException("Integrity mismatch.");
            if (root.OuterXml != Serialize(model)) throw new FormatException("Noncanonical XML.");
            return model;
        }
    }
}
