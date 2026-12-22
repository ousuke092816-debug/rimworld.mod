using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum BalanceScenario { Field, Defense, Siege, Blockade, LongWar }

    // All inputs are abstract, dimensionless values, not game statistics.
    public sealed class BalanceFaction
    {
        public string Name { get; private set; }
        public int Field { get; private set; }
        public int Defense { get; private set; }
        public int Siege { get; private set; }
        public int Supply { get; private set; }
        public int Endurance { get; private set; }

        public BalanceFaction(string name, int field, int defense, int siege, int supply, int endurance)
        {
            if (name == null) throw new ArgumentNullException("name");
            if (Array.IndexOf(SixNation15PairMonteCarloModel.CanonicalNames, name) < 0)
                throw new ArgumentException("Unknown faction name", "name");
            Check(field, "field"); Check(defense, "defense"); Check(siege, "siege");
            Check(supply, "supply"); Check(endurance, "endurance");
            Name = name; Field = field; Defense = defense; Siege = siege; Supply = supply; Endurance = endurance;
        }

        private static void Check(int value, string name)
        {
            if (value < 1 || value > 1000) throw new ArgumentOutOfRangeException(name);
        }
    }

    public sealed class BalanceTrial
    {
        public BalanceScenario Scenario { get; private set; }
        public string Attacker { get; private set; }
        public string Defender { get; private set; }
        public int Trial { get; private set; }
        public long AttackerPower { get; private set; }
        public long DefenderPower { get; private set; }
        // -1 = defender wins, 0 = draw, 1 = attacker wins.
        public int Outcome { get; private set; }
        public bool ImmediateDefeat { get; private set; }
        internal BalanceTrial(BalanceScenario scenario, string attacker, string defender, int trial, long attack, long defend)
        {
            Scenario = scenario; Attacker = attacker; Defender = defender; Trial = trial;
            AttackerPower = attack; DefenderPower = defend;
            // A difference of at most five percent of the larger power is a draw.
            long tolerance = Math.Max(attack, defend) / 20;
            Outcome = attack > defend + tolerance ? 1 : (defend > attack + tolerance ? -1 : 0);
            ImmediateDefeat = scenario == BalanceScenario.Siege && attack >= defend * 2;
        }
    }

    public sealed class BalancePairResult
    {
        private readonly List<BalanceTrial> trials;
        public string First { get; private set; }
        public string Second { get; private set; }
        public IList<BalanceTrial> Trials { get { return trials.AsReadOnly(); } }
        // Baseline equilibrium warning, not a proof about an infinite game.
        public bool PersistentStalemate { get; private set; }
        internal BalancePairResult(string first, string second, List<BalanceTrial> values, bool stalemate)
        {
            First = first; Second = second; trials = values;
            PersistentStalemate = stalemate;
        }
    }

    public sealed class BalanceFactionResult
    {
        public string Name { get; private set; }
        public int Wins { get; private set; }
        public int Losses { get; private set; }
        public int Draws { get; private set; }
        public int ImmediateDefeats { get; private set; }
        // All 1,000 trials against the other five factions must be wins.
        public bool AlwaysWins { get { return Wins == 1000; } }
        // A warning if at least one attacking siege trial reaches the 2:1 threshold.
        public bool ImmediateEliminationRisk { get { return ImmediateDefeats > 0; } }
        internal BalanceFactionResult(string name, int wins, int losses, int draws, int immediate)
        { Name = name; Wins = wins; Losses = losses; Draws = draws; ImmediateDefeats = immediate; }
    }

    public sealed class SixNation15PairMonteCarloModel
    {
        // A fresh array avoids exposing mutable global state.
        internal static string[] CanonicalNames { get { return new string[] { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" }; } }
        private readonly List<BalanceFaction> factions;
        private readonly List<string> dlcs;
        public IList<BalanceFaction> Factions { get { return factions.AsReadOnly(); } }
        public IList<string> Dlcs { get { return dlcs.AsReadOnly(); } }

        public SixNation15PairMonteCarloModel(IEnumerable<BalanceFaction> factions, IEnumerable<string> dlcs)
        {
            if (factions == null) throw new ArgumentNullException("factions");
            if (dlcs == null) throw new ArgumentNullException("dlcs");
            this.factions = new List<BalanceFaction>(); this.dlcs = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (BalanceFaction f in factions)
            {
                if (f == null) throw new ArgumentException("Null faction", "factions");
                if (!seen.Add(f.Name)) throw new ArgumentException("Duplicate faction", "factions");
                this.factions.Add(f);
            }
            if (this.factions.Count != 6) throw new ArgumentException("Exactly six factions required", "factions");
            this.factions.Sort(delegate(BalanceFaction a, BalanceFaction b) { return StringComparer.Ordinal.Compare(a.Name, b.Name); });
            seen.Clear();
            foreach (string dlc in dlcs)
            {
                if (dlc == null) throw new ArgumentException("Null DLC", "dlcs");
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")
                    throw new ArgumentException("Unsupported DLC", "dlcs");
                if (!seen.Add(dlc)) throw new ArgumentException("Duplicate DLC", "dlcs");
                this.dlcs.Add(dlc);
            }
            this.dlcs.Sort(StringComparer.Ordinal);
        }

        private static long Attack(BalanceFaction a, BalanceScenario s)
        {
            switch (s)
            {
                case BalanceScenario.Field: return 4L * a.Field + a.Supply;
                case BalanceScenario.Defense: return 4L * a.Field + a.Supply;
                case BalanceScenario.Siege: return 3L * a.Siege + a.Field + a.Supply;
                case BalanceScenario.Blockade: return 3L * a.Supply + a.Field + a.Siege;
                case BalanceScenario.LongWar: return 2L * a.Endurance + 2L * a.Supply + a.Field;
                default: throw new ArgumentOutOfRangeException("s");
            }
        }
        private static long Defend(BalanceFaction d, BalanceScenario s)
        {
            switch (s)
            {
                case BalanceScenario.Field: return 4L * d.Field + d.Supply;
                case BalanceScenario.Defense: return 3L * d.Defense + d.Field + d.Supply;
                case BalanceScenario.Siege: return 3L * d.Defense + d.Field + d.Supply;
                case BalanceScenario.Blockade: return 3L * d.Supply + d.Defense + d.Endurance;
                case BalanceScenario.LongWar: return 2L * d.Endurance + 2L * d.Supply + d.Field;
                default: throw new ArgumentOutOfRangeException("s");
            }
        }
        public IList<BalancePairResult> EvaluatePairs()
        {
            List<BalancePairResult> result = new List<BalancePairResult>();
            for (int i = 0; i < 6; i++) for (int j = i + 1; j < 6; j++)
            {
                List<BalanceTrial> trials = new List<BalanceTrial>();
                for (int s = 0; s < 5; s++) for (int direction = 0; direction < 2; direction++) for (int k = 0; k < 20; k++)
                {
                    BalanceFaction a = direction == 0 ? factions[i] : factions[j];
                    BalanceFaction d = direction == 0 ? factions[j] : factions[i];
                    // Matched perturbations swap across trials, avoiding a fixed role advantage.
                    int factor = 90 + k;
                    long attack = Attack(a, (BalanceScenario)s) * factor;
                    long defend = Defend(d, (BalanceScenario)s) * (199 - factor);
                    trials.Add(new BalanceTrial((BalanceScenario)s, a.Name, d.Name, k, attack, defend));
                }
                long firstLong = Attack(factions[i], BalanceScenario.LongWar);
                long secondLong = Attack(factions[j], BalanceScenario.LongWar);
                // Close long-war baselines and adequate supply/endurance indicate an equilibrium risk.
                bool stalemate = Math.Abs(firstLong - secondLong) * 20 <= Math.Max(firstLong, secondLong)
                    && factions[i].Supply + factions[i].Endurance >= factions[i].Field
                    && factions[j].Supply + factions[j].Endurance >= factions[j].Field;
                result.Add(new BalancePairResult(factions[i].Name, factions[j].Name, trials, stalemate));
            }
            return result.AsReadOnly();
        }
        public IList<BalanceFactionResult> EvaluateFactions()
        {
            IList<BalancePairResult> pairs = EvaluatePairs();
            List<BalanceFactionResult> result = new List<BalanceFactionResult>();
            foreach (BalanceFaction f in factions)
            {
                int wins = 0, losses = 0, draws = 0, immediate = 0;
                foreach (BalancePairResult pair in pairs) foreach (BalanceTrial t in pair.Trials)
                {
                    bool attacker = t.Attacker == f.Name;
                    if (!attacker && t.Defender != f.Name) continue;
                    int outcome = attacker ? t.Outcome : -t.Outcome;
                    if (outcome > 0) wins++; else if (outcome < 0) losses++; else draws++;
                    if (!attacker && t.ImmediateDefeat) immediate++;
                }
                result.Add(new BalanceFactionResult(f.Name, wins, losses, draws, immediate));
            }
            return result.AsReadOnly();
        }

        private string Payload()
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(text, settings))
            {
                w.WriteStartElement("balance"); w.WriteAttributeString("version", "1");
                w.WriteStartElement("dlcs");
                foreach (string dlc in dlcs) { w.WriteStartElement("dlc"); w.WriteAttributeString("name", dlc); w.WriteEndElement(); }
                w.WriteEndElement(); w.WriteStartElement("factions");
                foreach (BalanceFaction f in factions)
                {
                    w.WriteStartElement("faction"); w.WriteAttributeString("name", f.Name);
                    w.WriteAttributeString("field", Number(f.Field)); w.WriteAttributeString("defense", Number(f.Defense));
                    w.WriteAttributeString("siege", Number(f.Siege)); w.WriteAttributeString("supply", Number(f.Supply));
                    w.WriteAttributeString("endurance", Number(f.Endurance)); w.WriteEndElement();
                }
                w.WriteEndElement(); w.WriteEndElement();
            }
            return text.ToString();
        }
        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Digest(string value)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder output = new StringBuilder(64);
                foreach (byte b in bytes) output.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return output.ToString();
            }
        }
        public string ToXml()
        {
            string payload = Payload();
            return "<snapshot sha256=\"" + Digest(payload) + "\">" + payload + "</snapshot>";
        }
        public static SixNation15PairMonteCarloModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 65536) throw new ArgumentException("Invalid XML length", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 65536;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "snapshot" || root.Attributes.Count != 1 || !root.HasAttribute("sha256") || root.ChildNodes.Count != 1)
                throw new FormatException("Invalid snapshot");
            XmlElement balance = root.FirstChild as XmlElement;
            if (balance == null || balance.Name != "balance" || balance.Attributes.Count != 1 || balance.GetAttribute("version") != "1" || balance.ChildNodes.Count != 2)
                throw new FormatException("Invalid balance");
            XmlElement ds = balance.ChildNodes[0] as XmlElement; XmlElement fs = balance.ChildNodes[1] as XmlElement;
            if (ds == null || ds.Name != "dlcs" || ds.Attributes.Count != 0 || fs == null || fs.Name != "factions" || fs.Attributes.Count != 0)
                throw new FormatException("Invalid collections");
            List<string> dlcs = new List<string>(); List<BalanceFaction> factions = new List<BalanceFaction>();
            foreach (XmlNode node in ds.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "dlc" || e.Attributes.Count != 1 || !e.HasAttribute("name") || e.HasChildNodes) throw new FormatException("Invalid DLC");
                dlcs.Add(e.GetAttribute("name"));
            }
            foreach (XmlNode node in fs.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "faction" || e.Attributes.Count != 6 || e.HasChildNodes) throw new FormatException("Invalid faction");
                factions.Add(new BalanceFaction(e.GetAttribute("name"), Parse(e, "field"), Parse(e, "defense"), Parse(e, "siege"), Parse(e, "supply"), Parse(e, "endurance")));
            }
            SixNation15PairMonteCarloModel model = new SixNation15PairMonteCarloModel(factions, dlcs);
            // Exact canonical encoding rejects unknown fields, alternative order and document extras.
            if (!String.Equals(model.ToXml(), xml, StringComparison.Ordinal)) throw new FormatException("Noncanonical XML or digest mismatch");
            return model;
        }
        private static int Parse(XmlElement element, string name)
        {
            int value;
            if (!element.HasAttribute(name) || !Int32.TryParse(element.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture, out value))
                throw new FormatException("Invalid number: " + name);
            return value;
        }
    }
}
