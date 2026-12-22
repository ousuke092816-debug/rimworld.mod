using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    // Detached synthetic domain: each actor owns one signed 64-bit counter.
    // PayloadCanonical is a canonical invariant integer; Set and Add are the only operations.
    public sealed class ReplayCommand
    {
        public long CommandSeq { get; private set; }
        public int Tick { get; private set; }
        public string Actor { get; private set; }
        public string CommandType { get; private set; }
        public string PayloadCanonical { get; private set; }
        public string ExpectedPostHash { get; private set; }

        public ReplayCommand(long sequence, int tick, string actor, string type, string payload, string expectedHash)
        {
            if (sequence < 1 || tick < 0 || tick > 5000 || !ReplayFormat.ValidActor(actor) || (type != "Set" && type != "Add")) throw new ArgumentException("Invalid command identity.");
            ReplayFormat.ParseNumber(payload);
            if (!ReplayFormat.ValidHash(expectedHash)) throw new ArgumentException("Invalid expected hash.");
            CommandSeq = sequence; Tick = tick; Actor = actor; CommandType = type; PayloadCanonical = payload; ExpectedPostHash = expectedHash;
        }
    }

    public sealed class ReplayCommandInput
    {
        public int Tick { get; private set; }
        public string Actor { get; private set; }
        public string CommandType { get; private set; }
        public string PayloadCanonical { get; private set; }
        public ReplayCommandInput(int tick, string actor, string type, string payload)
        {
            // Reuse the command validator without accepting an unverified expected hash.
            new ReplayCommand(1, tick, actor, type, payload, new string('0', 64));
            Tick = tick; Actor = actor; CommandType = type; PayloadCanonical = payload;
        }
    }

    public sealed class ReplayDivergence
    {
        public int Tick { get; internal set; }
        public long CommandSeq { get; internal set; }
        public string Phase { get; internal set; }
        public string ExpectedHash { get; internal set; }
        public string ActualHash { get; internal set; }
    }

    public sealed class ReplayAuditResult
    {
        public ReplayDivergence FirstDivergence { get; internal set; }
        public int ComparedCheckpoints { get; internal set; }
        public int ReloadCount { get; internal set; }
        public bool Passed { get { return FirstDivergence == null; } }
    }

    internal static class ReplayFormat
    {
        internal static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        internal static bool ValidActor(string value)
        {
            if (String.IsNullOrEmpty(value) || value.Length > 128) return false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_')) return false;
            }
            return true;
        }
        internal static long ParseNumber(string value)
        {
            long result;
            if (value == null || !Int64.TryParse(value, NumberStyles.AllowLeadingSign, Invariant, out result) || result.ToString(Invariant) != value) throw new ArgumentException("Noncanonical integer.");
            return result;
        }
        internal static bool ValidHash(string value)
        {
            if (value == null || value.Length != 64) return false;
            foreach (char c in value) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false;
            return true;
        }
        internal static string Hash(byte[] bytes)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes);
                StringBuilder text = new StringBuilder(64);
                foreach (byte b in hash) text.Append(b.ToString("x2", Invariant));
                return text.ToString();
            }
        }
    }

    internal sealed class ReplayState
    {
        internal int Tick = -1;
        internal long Sequence;
        internal SortedDictionary<string, long> Values = new SortedDictionary<string, long>(StringComparer.Ordinal);
        internal void Apply(ReplayCommand command)
        {
            if (command.Tick != Tick || command.CommandSeq != Sequence + 1) throw new InvalidOperationException("Unexpected command order.");
            long number = ReplayFormat.ParseNumber(command.PayloadCanonical), old;
            Values.TryGetValue(command.Actor, out old);
            long next = command.CommandType == "Set" ? number : checked(old + number);
            Values[command.Actor] = next; Sequence = command.CommandSeq;
        }
        internal byte[] Save()
        {
            using (MemoryStream stream = new MemoryStream())
            using (BinaryWriter writer = new BinaryWriter(stream, new UTF8Encoding(false, true)))
            {
                writer.Write(0x31525049); writer.Write(Tick); writer.Write(Sequence); writer.Write(Values.Count);
                foreach (KeyValuePair<string, long> pair in Values) { writer.Write(pair.Key); writer.Write(pair.Value); }
                writer.Flush(); return stream.ToArray();
            }
        }
        internal static ReplayState Load(byte[] bytes)
        {
            using (MemoryStream stream = new MemoryStream(bytes, false))
            using (BinaryReader reader = new BinaryReader(stream, new UTF8Encoding(false, true)))
            {
                if (reader.ReadInt32() != 0x31525049) throw new InvalidDataException("Snapshot version.");
                ReplayState state = new ReplayState();
                state.Tick = reader.ReadInt32(); state.Sequence = reader.ReadInt64(); int count = reader.ReadInt32();
                if (state.Tick < -1 || state.Tick > 5000 || state.Sequence < 0 || count < 0 || count > 100000) throw new InvalidDataException("Snapshot bounds.");
                string previous = null;
                for (int i = 0; i < count; i++)
                {
                    string key = reader.ReadString(); long value = reader.ReadInt64();
                    if (!ReplayFormat.ValidActor(key) || (previous != null && StringComparer.Ordinal.Compare(previous, key) >= 0)) throw new InvalidDataException("Snapshot keys.");
                    state.Values.Add(key, value); previous = key;
                }
                if (stream.Position != stream.Length) throw new InvalidDataException("Snapshot trailing bytes.");
                return state;
            }
        }
        internal string Hash() { return ReplayFormat.Hash(Save()); }
    }

    public static class DeterministicReplayAndHashAuditModel
    {
        public static IList<ReplayCommand> CreateJournal(IEnumerable<ReplayCommandInput> inputs)
        {
            if (inputs == null) throw new ArgumentNullException("inputs");
            List<ReplayCommand> commands = new List<ReplayCommand>(); ReplayState state = new ReplayState();
            foreach (ReplayCommandInput input in inputs)
            {
                if (input == null || input.Tick < state.Tick || commands.Count >= 100000) throw new ArgumentException("Invalid journal order or size.");
                state.Tick = input.Tick;
                ReplayCommand provisional = new ReplayCommand(commands.Count + 1L, input.Tick, input.Actor, input.CommandType, input.PayloadCanonical, new string('0', 64));
                state.Apply(provisional);
                commands.Add(new ReplayCommand(provisional.CommandSeq, provisional.Tick, provisional.Actor, provisional.CommandType, provisional.PayloadCanonical, state.Hash()));
            }
            return commands.AsReadOnly();
        }

        private static List<ReplayCommand> Validate(IEnumerable<ReplayCommand> source)
        {
            if (source == null) throw new ArgumentNullException("source");
            List<ReplayCommand> result = new List<ReplayCommand>(); int lastTick = -1;
            foreach (ReplayCommand command in source)
            {
                if (command == null || command.CommandSeq != result.Count + 1L || command.Tick < lastTick || result.Count >= 100000) throw new ArgumentException("Invalid journal order or size.");
                result.Add(command); lastTick = command.Tick;
            }
            return result;
        }

        // Every post-command and end-of-tick state is checked. Reload occurs after the tick's commands.
        // A perturbation adds one to an isolated counter in run B after that tick's commands; -1 disables it.
        public static ReplayAuditResult Audit(IEnumerable<ReplayCommand> source, IEnumerable<int> reloadTicks, int perturbTick)
        {
            List<ReplayCommand> commands = Validate(source);
            if (reloadTicks == null) throw new ArgumentNullException("reloadTicks");
            if (perturbTick < -1 || perturbTick > 5000) throw new ArgumentOutOfRangeException("perturbTick");
            HashSet<int> reloads = new HashSet<int>();
            foreach (int tick in reloadTicks) if (tick < 0 || tick > 5000 || !reloads.Add(tick)) throw new ArgumentException("Invalid or duplicate reload tick.");
            List<string> trace = new List<string>(); ReplayState a = new ReplayState(); int index = 0;
            ReplayAuditResult result = new ReplayAuditResult();
            for (int tick = 0; tick <= 5000; tick++)
            {
                a.Tick = tick;
                while (index < commands.Count && commands[index].Tick == tick)
                {
                    ReplayCommand command = commands[index++]; a.Apply(command); string hash = a.Hash();
                    if (hash != command.ExpectedPostHash) { result.FirstDivergence = Divergence(tick, command.CommandSeq, "expected-post-hash", command.ExpectedPostHash, hash); return result; }
                    trace.Add(hash);
                }
                trace.Add(a.Hash());
            }
            ReplayState b = new ReplayState(); index = 0; int checkpoint = 0;
            for (int tick = 0; tick <= 5000; tick++)
            {
                b.Tick = tick;
                while (index < commands.Count && commands[index].Tick == tick)
                {
                    ReplayCommand command = commands[index++]; b.Apply(command);
                    if (!Compare(result, trace[checkpoint++], b.Hash(), tick, b.Sequence, "command")) return result;
                }
                if (tick == perturbTick)
                {
                    long value;
                    b.Values.TryGetValue("__audit_perturbation", out value);
                    b.Values["__audit_perturbation"] = value ^ 1L;
                }
                if (!Compare(result, trace[checkpoint++], b.Hash(), tick, b.Sequence, "tick")) return result;
                if (reloads.Contains(tick))
                {
                    string before = b.Hash(); b = ReplayState.Load(b.Save()); result.ReloadCount++;
                    if (!Compare(result, before, b.Hash(), tick, b.Sequence, "reload")) return result;
                }
            }
            return result;
        }
        private static bool Compare(ReplayAuditResult result, string expected, string actual, int tick, long sequence, string phase)
        {
            result.ComparedCheckpoints++;
            if (expected == actual) return true;
            result.FirstDivergence = Divergence(tick, sequence, phase, expected, actual); return false;
        }
        private static ReplayDivergence Divergence(int tick, long sequence, string phase, string expected, string actual)
        {
            return new ReplayDivergence { Tick = tick, CommandSeq = sequence, Phase = phase, ExpectedHash = expected, ActualHash = actual };
        }

        public static string WriteJournal(IEnumerable<ReplayCommand> source)
        {
            List<ReplayCommand> commands = Validate(source);
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("Journal"); writer.WriteAttributeString("version", "1");
                foreach (ReplayCommand command in commands)
                {
                    writer.WriteStartElement("Command");
                    writer.WriteAttributeString("seq", command.CommandSeq.ToString(ReplayFormat.Invariant)); writer.WriteAttributeString("tick", command.Tick.ToString(ReplayFormat.Invariant));
                    writer.WriteAttributeString("actor", command.Actor); writer.WriteAttributeString("type", command.CommandType);
                    writer.WriteAttributeString("payload", command.PayloadCanonical); writer.WriteAttributeString("expectedPostHash", command.ExpectedPostHash);
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return output.ToString();
        }

        public static IList<ReplayCommand> ReadJournal(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 20000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null; document.PreserveWhitespace = true;
            using (StringReader text = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(text, settings)) document.Load(reader);
            foreach (XmlNode node in document.ChildNodes) if (node.NodeType != XmlNodeType.Element && node.NodeType != XmlNodeType.XmlDeclaration && node.NodeType != XmlNodeType.Whitespace) throw new FormatException("Unexpected document node.");
            XmlElement root = document.DocumentElement;
            RequireAttributes(root, "Journal", new string[] { "version" });
            if (root.GetAttribute("version") != "1") throw new FormatException("Unknown journal version.");
            List<ReplayCommand> commands = new List<ReplayCommand>();
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace) continue;
                XmlElement element = node as XmlElement;
                RequireAttributes(element, "Command", new string[] { "seq", "tick", "actor", "type", "payload", "expectedPostHash" });
                if (element.HasChildNodes) throw new FormatException("Command must be empty.");
                long seq = ReplayFormat.ParseNumber(element.GetAttribute("seq")); long tick = ReplayFormat.ParseNumber(element.GetAttribute("tick"));
                if (tick < 0 || tick > 5000) throw new FormatException("Invalid tick.");
                commands.Add(new ReplayCommand(seq, (int)tick, element.GetAttribute("actor"), element.GetAttribute("type"), element.GetAttribute("payload"), element.GetAttribute("expectedPostHash")));
                if (commands.Count > 100000) throw new FormatException("Too many commands.");
            }
            return Validate(commands).AsReadOnly();
        }
        private static void RequireAttributes(XmlElement element, string name, string[] names)
        {
            if (element == null || element.Name != name || element.NamespaceURI.Length != 0 || element.Attributes.Count != names.Length) throw new FormatException("Unexpected XML element or attributes.");
            foreach (string attribute in names) if (!element.HasAttribute(attribute)) throw new FormatException("Missing XML attribute.");
        }
    }
}
