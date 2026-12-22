using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    // Values describe the requested reward, not proof that a host delivered it.
    public sealed class TenDiplomacyOutcome
    {
        private readonly string[] cultures;
        public string EventId { get; private set; }
        public int Choice { get; private set; }
        public int GoodwillGain { get; private set; }
        public string Reward { get; private set; }
        public int RewardCount { get; private set; }
        public IList<string> Cultures { get { return Array.AsReadOnly(cultures); } }

        internal TenDiplomacyOutcome(string id, int choice, int gain, string reward, int count, string[] targets)
        {
            EventId = id; Choice = choice; GoodwillGain = gain; Reward = reward; RewardCount = count;
            cultures = (string[])targets.Clone();
        }
    }

    public sealed class TenDiplomacyLetter
    {
        public int Id { get; private set; }
        public string EventId { get; private set; }
        internal TenDiplomacyLetter(int id, string eventId) { Id = id; EventId = eventId; }
    }

    public static class TenDiplomacyEventCatalog
    {
        private static readonly string[] Names = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[,] Pairs = {
            {"starmound", "tidering"}, {"forge", "whitecrown"}, {"irontree", "skymark"},
            {"starmound", "whitecrown"}, {"whitecrown", "irontree"}, {"forge", "starmound"},
            {"tidering", "irontree"}, {"whitecrown", "skymark"}, {"starmound", "skymark"},
            {"starmound", "forge"}
        };
        private static readonly int[,] Gains = { {8,4}, {8,5}, {9,5}, {4,2}, {10,5}, {10,5}, {9,4}, {8,4}, {8,4}, {6,3} };
        private static readonly string[,] Rewards = {
            {"Silver", "Pemmican"}, {"Steel", "MedicineHerbal"}, {"ComponentIndustrial", "MedicineIndustrial"},
            {"Plasteel", "Silver"}, {"MedicineIndustrial", "Pemmican"}, {"Steel", "Silver"},
            {"MealSurvivalPack", "MedicineHerbal"}, {"Chemfuel", "Silver"}, {"Gold", "ComponentIndustrial"},
            {"Silver", "ComponentIndustrial"}
        };
        private static readonly int[,] Counts = { {260,40}, {100,10}, {3,3}, {30,150}, {5,50}, {140,180}, {12,10}, {80,160}, {35,2}, {400,3} };

        internal static int Index(string eventId)
        {
            if (eventId == null) throw new ArgumentNullException("eventId");
            for (int i = 0; i < 10; i++) if (eventId == Id(i)) return i;
            throw new ArgumentException("Unknown event ID.", "eventId");
        }
        internal static string Id(int index) { return "D" + (index + 1).ToString("00", CultureInfo.InvariantCulture); }
        public static IList<string> CultureNames { get { return Array.AsReadOnly((string[])Names.Clone()); } }
        public static TenDiplomacyOutcome GetOutcome(string eventId, int choice)
        {
            int index = Index(eventId);
            if (choice < 0 || choice > 2) throw new ArgumentOutOfRangeException("choice");
            string[] targets;
            if (choice == 2) targets = new string[0];
            else if (index == 3 || index == 9) targets = Names;
            else targets = new string[] { Pairs[index, 0], Pairs[index, 1] };
            if (choice == 2) return new TenDiplomacyOutcome(eventId, choice, 0, String.Empty, 0, targets);
            return new TenDiplomacyOutcome(eventId, choice, Gains[index, choice], Rewards[index, choice], Counts[index, choice], targets);
        }
    }

    internal sealed class TenDiplomacyCommand
    {
        internal readonly string Kind;
        internal readonly int Id;
        internal readonly string Event;
        internal readonly int Value;
        internal TenDiplomacyCommand(string kind, int id, string eventId, int value)
        { Kind = kind; Id = id; Event = eventId; Value = value; }
    }

    // Immutable journal snapshots. Rewards and goodwill are projections of resolved commands.
    // Replaying a snapshot is local reconstruction, not a second host-side application.
    public sealed class TenDiplomacyEventMatrixModel
    {
        private readonly List<TenDiplomacyCommand> commands;
        private readonly List<TenDiplomacyLetter> unread;
        private readonly Dictionary<string, int> goodwill;
        private readonly Dictionary<string, int> rewards;
        private readonly int cursor;
        private readonly int lastAutoDay;
        private readonly int issued;
        private readonly int resolved;

        public TenDiplomacyEventMatrixModel() : this(new List<TenDiplomacyCommand>()) { }

        private TenDiplomacyEventMatrixModel(List<TenDiplomacyCommand> source)
        {
            commands = new List<TenDiplomacyCommand>(source);
            unread = new List<TenDiplomacyLetter>();
            goodwill = new Dictionary<string, int>(StringComparer.Ordinal);
            rewards = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (string culture in TenDiplomacyEventCatalog.CultureNames) goodwill.Add(culture, 0);
            int nextCursor = 0, autoDay = -1, issueCount = 0, resolveCount = 0;
            foreach (TenDiplomacyCommand command in commands)
            {
                if (command == null) throw new ArgumentException("Null command.");
                if (command.Kind == "issue" || command.Kind == "auto" || command.Kind == "next")
                {
                    TenDiplomacyEventCatalog.Index(command.Event);
                    if (unread.Count >= 2) throw new InvalidOperationException("Unread limit reached.");
                    if (command.Id != checked(issueCount + 1)) throw new InvalidOperationException("Invalid or duplicate letter ID.");
                    if (command.Kind == "auto" || command.Kind == "next")
                    {
                        if (command.Event != TenDiplomacyEventCatalog.Id(nextCursor)) throw new InvalidOperationException("Invalid event cursor.");
                        nextCursor = (nextCursor + 1) % 10;
                    }
                    if (command.Kind == "auto")
                    {
                        if (command.Value <= 0 || command.Value % 5 != 0 || command.Value <= autoDay)
                            throw new InvalidOperationException("Invalid automatic event day.");
                        autoDay = command.Value;
                    }
                    else if (command.Value != -1) throw new InvalidOperationException("Invalid issue value.");
                    issueCount++;
                    unread.Add(new TenDiplomacyLetter(command.Id, command.Event));
                }
                else if (command.Kind == "resolve")
                {
                    int at = unread.FindIndex(delegate(TenDiplomacyLetter letter) { return letter.Id == command.Id; });
                    if (at < 0 || unread[at].EventId != command.Event) throw new InvalidOperationException("Unknown or already resolved letter.");
                    TenDiplomacyOutcome outcome = TenDiplomacyEventCatalog.GetOutcome(command.Event, command.Value);
                    foreach (string culture in outcome.Cultures) goodwill[culture] = checked(goodwill[culture] + outcome.GoodwillGain);
                    if (outcome.RewardCount != 0)
                    {
                        int previous;
                        rewards.TryGetValue(outcome.Reward, out previous);
                        rewards[outcome.Reward] = checked(previous + outcome.RewardCount);
                    }
                    unread.RemoveAt(at); resolveCount = checked(resolveCount + 1);
                }
                else throw new InvalidOperationException("Unknown command.");
            }
            cursor = nextCursor; lastAutoDay = autoDay; issued = issueCount; resolved = resolveCount;
        }

        public IList<TenDiplomacyLetter> Unread { get { return unread.AsReadOnly(); } }
        public int EventCursor { get { return cursor; } }
        public int LastAutoDay { get { return lastAutoDay; } }
        public int IssuedCount { get { return issued; } }
        public int ResolvedCount { get { return resolved; } }
        public int GoodwillFor(string culture)
        {
            if (culture == null) throw new ArgumentNullException("culture");
            int value;
            if (!goodwill.TryGetValue(culture, out value)) throw new ArgumentException("Unknown culture.", "culture");
            return value;
        }
        public int RewardTotal(string reward)
        {
            if (reward == null) throw new ArgumentNullException("reward");
            string[] known = { "Silver", "Pemmican", "Steel", "MedicineHerbal", "ComponentIndustrial", "MedicineIndustrial", "Plasteel", "MealSurvivalPack", "Chemfuel", "Gold" };
            if (Array.IndexOf(known, reward) < 0) throw new ArgumentException("Unknown reward.", "reward");
            int value; rewards.TryGetValue(reward, out value); return value;
        }
        private TenDiplomacyEventMatrixModel Append(TenDiplomacyCommand command)
        {
            List<TenDiplomacyCommand> copy = new List<TenDiplomacyCommand>(commands);
            copy.Add(command); return new TenDiplomacyEventMatrixModel(copy);
        }
        public TenDiplomacyEventMatrixModel Issue(string eventId)
        {
            TenDiplomacyEventCatalog.Index(eventId);
            return Append(new TenDiplomacyCommand("issue", checked(issued + 1), eventId, -1));
        }
        public TenDiplomacyEventMatrixModel IssueNext()
        { return Append(new TenDiplomacyCommand("next", checked(issued + 1), TenDiplomacyEventCatalog.Id(cursor), -1)); }
        public TenDiplomacyEventMatrixModel IssueAutomatic(int day)
        { return Append(new TenDiplomacyCommand("auto", checked(issued + 1), TenDiplomacyEventCatalog.Id(cursor), day)); }
        public TenDiplomacyEventMatrixModel Resolve(int letterId, int choice)
        {
            if (letterId <= 0) throw new ArgumentOutOfRangeException("letterId");
            if (choice < 0 || choice > 2) throw new ArgumentOutOfRangeException("choice");
            foreach (TenDiplomacyLetter letter in unread)
                if (letter.Id == letterId) return Append(new TenDiplomacyCommand("resolve", letterId, letter.EventId, choice));
            throw new InvalidOperationException("Unknown or already resolved letter.");
        }

        private static string Number(int value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string WriteXml(List<TenDiplomacyCommand> items, string hash)
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("diplomacy"); writer.WriteAttributeString("version", "1");
                if (hash != null) writer.WriteAttributeString("sha256", hash);
                foreach (TenDiplomacyCommand item in items)
                {
                    writer.WriteStartElement("command");
                    writer.WriteAttributeString("kind", item.Kind); writer.WriteAttributeString("id", Number(item.Id));
                    writer.WriteAttributeString("event", item.Event); writer.WriteAttributeString("value", Number(item.Value));
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return output.ToString();
        }
        private static string Hash(string payload)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
                StringBuilder result = new StringBuilder(64);
                foreach (byte b in bytes) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }
        public string Serialize()
        { return WriteXml(commands, Hash(WriteXml(commands, null))); }

        public static TenDiplomacyEventMatrixModel Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > 1000000) throw new ArgumentException("Snapshot is too large.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "diplomacy" || root.GetAttribute("version") != "1" || root.Attributes.Count != 2)
                throw new FormatException("Invalid snapshot root.");
            string digest = root.GetAttribute("sha256");
            List<TenDiplomacyCommand> items = new List<TenDiplomacyCommand>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement element = node as XmlElement;
                if (element == null || element.Name != "command" || element.Attributes.Count != 4 || element.HasChildNodes)
                    throw new FormatException("Invalid command element.");
                int id, value;
                if (!Int32.TryParse(element.GetAttribute("id"), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out id) ||
                    !Int32.TryParse(element.GetAttribute("value"), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value))
                    throw new FormatException("Invalid command number.");
                items.Add(new TenDiplomacyCommand(element.GetAttribute("kind"), id, element.GetAttribute("event"), value));
            }
            string expected = Hash(WriteXml(items, null));
            if (!String.Equals(digest, expected, StringComparison.Ordinal)) throw new InvalidDataException("Snapshot checksum mismatch.");
            if (!String.Equals(xml, WriteXml(items, expected), StringComparison.Ordinal)) throw new FormatException("Snapshot is not canonical.");
            return new TenDiplomacyEventMatrixModel(items);
        }
    }
}
