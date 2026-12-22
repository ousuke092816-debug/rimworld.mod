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
    public enum TradeCaravanSeason { Spring, Summer, Autumn, Winter }

    public sealed class TradeCaravanNation
    {
        public string Name { get; private set; }
        public int Goodwill { get; private set; }

        public TradeCaravanNation(string name, int goodwill)
        {
            TradeCaravanScheduleModel.CheckNation(name);
            if (goodwill < -100 || goodwill > 100) throw new ArgumentOutOfRangeException("goodwill");
            Name = name;
            Goodwill = goodwill;
        }
    }

    public sealed class TradeCaravanStock
    {
        public string Item { get; private set; }
        public int Quantity { get; private set; }
        internal TradeCaravanStock(string item, int quantity) { Item = item; Quantity = quantity; }
    }

    public sealed class TradeCaravanVisit
    {
        public TradeCaravanScheduleModel State { get; private set; }
        public int Size { get; private set; }
        public ReadOnlyCollection<TradeCaravanStock> Stock { get; private set; }
        internal TradeCaravanVisit(TradeCaravanScheduleModel state, int size, List<TradeCaravanStock> stock)
        {
            State = state; Size = size; Stock = stock.AsReadOnly();
        }
    }

    // Standalone planning rules, not native incident execution or native save compatibility.
    // Both cooldowns are shared by all six nations; successful actions alone advance them.
    // Size and stock rules below are provisional, deterministic integer calculations.
    public sealed class TradeCaravanScheduleModel
    {
        public const long CaravanCooldownTicks = 240000;
        public const long AidCooldownTicks = 300000;
        private static readonly string[] Names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] Goods = { "Textiles", "Food", "Medicine", "Components", "Art", "Supplies" };
        private readonly ReadOnlyCollection<TradeCaravanNation> nations;
        public ReadOnlyCollection<TradeCaravanNation> Nations { get { return nations; } }
        public long LastCaravanTick { get; private set; }
        public long LastAidTick { get; private set; }

        public TradeCaravanScheduleModel(IEnumerable<TradeCaravanNation> nations, long lastCaravanTick, long lastAidTick)
        {
            if (nations == null) throw new ArgumentNullException("nations");
            CheckStoredTick(lastCaravanTick, "lastCaravanTick");
            CheckStoredTick(lastAidTick, "lastAidTick");
            TradeCaravanNation[] ordered = new TradeCaravanNation[Names.Length];
            foreach (TradeCaravanNation nation in nations)
            {
                if (nation == null) throw new ArgumentException("A nation is null.", "nations");
                int index = CheckNation(nation.Name);
                if (ordered[index] != null) throw new ArgumentException("Duplicate nation.", "nations");
                ordered[index] = nation;
            }
            for (int i = 0; i < ordered.Length; i++)
                if (ordered[i] == null) throw new ArgumentException("Exactly six nations are required.", "nations");
            this.nations = Array.AsReadOnly(ordered);
            LastCaravanTick = lastCaravanTick; LastAidTick = lastAidTick;
        }

        internal static int CheckNation(string name)
        {
            if (name == null) throw new ArgumentNullException("name");
            for (int i = 0; i < Names.Length; i++)
                if (String.Equals(name, Names[i], StringComparison.Ordinal)) return i;
            throw new ArgumentException("Unknown or empty nation name.", "name");
        }

        private static void CheckStoredTick(long tick, string parameter)
        {
            if (tick < -1 || tick > Int64.MaxValue - AidCooldownTicks) throw new ArgumentOutOfRangeException(parameter);
        }

        private long Remaining(long now, long last, long cooldown)
        {
            if (now < 0 || now > Int64.MaxValue - AidCooldownTicks) throw new ArgumentOutOfRangeException("now");
            if ((LastCaravanTick >= 0 && now < LastCaravanTick) || (LastAidTick >= 0 && now < LastAidTick))
                throw new ArgumentException("Time cannot precede the snapshot.", "now");
            if (last == -1) return 0;
            long elapsed = now - last;
            return elapsed >= cooldown ? 0 : cooldown - elapsed;
        }

        public long CaravanTicksRemaining(long now) { return Remaining(now, LastCaravanTick, CaravanCooldownTicks); }
        public long AidTicksRemaining(long now) { return Remaining(now, LastAidTick, AidCooldownTicks); }

        public TradeCaravanScheduleModel WithGoodwill(string nation, int goodwill)
        {
            int index = CheckNation(nation);
            TradeCaravanNation[] changed = new TradeCaravanNation[Names.Length];
            nations.CopyTo(changed, 0);
            changed[index] = new TradeCaravanNation(nation, goodwill);
            return new TradeCaravanScheduleModel(changed, LastCaravanTick, LastAidTick);
        }

        public TradeCaravanVisit Visit(string nation, long now, TradeCaravanSeason season, int seed)
        {
            int index = CheckNation(nation);
            if (!Enum.IsDefined(typeof(TradeCaravanSeason), season)) throw new ArgumentOutOfRangeException("season");
            if (seed < 0) throw new ArgumentOutOfRangeException("seed");
            if (nations[index].Goodwill < 0) throw new InvalidOperationException("Hostile nations cannot trade.");
            if (CaravanTicksRemaining(now) != 0) throw new InvalidOperationException("Caravan cooldown is active.");
            // Base 6, +0..2 for goodwill, +1 in autumn or -2 in winter.
            int size = 6 + nations[index].Goodwill / 50;
            if (season == TradeCaravanSeason.Autumn) size++;
            if (season == TradeCaravanSeason.Winter) size -= 2;
            string input = nation + "|" + now.ToString(CultureInfo.InvariantCulture) + "|" + seed.ToString(CultureInfo.InvariantCulture);
            byte[] hash;
            using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
            List<int> pool = new List<int>();
            for (int i = 0; i < Goods.Length; i++) pool.Add(i);
            List<TradeCaravanStock> stock = new List<TradeCaravanStock>();
            for (int i = 0; i < 3; i++)
            {
                int selected = hash[i] % pool.Count;
                int item = pool[selected]; pool.RemoveAt(selected);
                stock.Add(new TradeCaravanStock(nation + "_" + Goods[item], size + hash[i + 3] % (size + 1)));
            }
            return new TradeCaravanVisit(new TradeCaravanScheduleModel(nations, now, LastAidTick), size, stock);
        }

        public TradeCaravanScheduleModel DispatchAid(string nation, long now, bool defending)
        {
            int index = CheckNation(nation);
            if (!defending) throw new InvalidOperationException("The base is not under defense.");
            if (nations[index].Goodwill < 50) throw new InvalidOperationException("Allied goodwill of at least 50 is required.");
            if (AidTicksRemaining(now) != 0) throw new InvalidOperationException("Aid cooldown is active.");
            return new TradeCaravanScheduleModel(nations, LastCaravanTick, now);
        }

        private string Payload()
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("TradeCaravanSchedule");
                w.WriteAttributeString("version", "1");
                w.WriteAttributeString("lastCaravanTick", LastCaravanTick.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("lastAidTick", LastAidTick.ToString(CultureInfo.InvariantCulture));
                foreach (TradeCaravanNation n in nations)
                {
                    w.WriteStartElement("Nation"); w.WriteAttributeString("name", n.Name);
                    w.WriteAttributeString("goodwill", n.Goodwill.ToString(CultureInfo.InvariantCulture)); w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }

        public string Digest()
        {
            byte[] bytes;
            using (SHA256 sha = SHA256.Create()) bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(Payload()));
            StringBuilder b = new StringBuilder(64);
            foreach (byte value in bytes) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
            return b.ToString();
        }

        public string ToXml()
        {
            string payload = Payload();
            int end = payload.IndexOf('>');
            return payload.Insert(end, " digest=\"" + Digest() + "\"");
        }

        private static void Attributes(XmlElement element, params string[] names)
        {
            if (element.Attributes.Count != names.Length) throw new FormatException("Unexpected attributes.");
            foreach (string name in names)
                if (!element.HasAttribute(name)) throw new FormatException("Missing attribute: " + name);
        }

        private static long ParseLong(string text)
        {
            long value;
            if (!Int64.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value) ||
                value.ToString(CultureInfo.InvariantCulture) != text) throw new FormatException("Noncanonical integer.");
            return value;
        }

        public static TradeCaravanScheduleModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 16384) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 16384;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader text = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(text, settings)) doc.Load(reader);
            if (doc.ChildNodes.Count != 1 || doc.DocumentElement == null) throw new FormatException("Unexpected document content.");
            XmlElement root = doc.DocumentElement;
            if (root.Name != "TradeCaravanSchedule" || root.NamespaceURI.Length != 0) throw new FormatException("Unexpected root.");
            Attributes(root, "version", "lastCaravanTick", "lastAidTick", "digest");
            if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            string digest = root.GetAttribute("digest");
            List<TradeCaravanNation> parsed = new List<TradeCaravanNation>();
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null || e.Name != "Nation" || e.NamespaceURI.Length != 0 || e.HasChildNodes) throw new FormatException("Unexpected nation content.");
                Attributes(e, "name", "goodwill");
                long goodwill = ParseLong(e.GetAttribute("goodwill"));
                if (goodwill < -100 || goodwill > 100) throw new FormatException("Goodwill out of range.");
                parsed.Add(new TradeCaravanNation(e.GetAttribute("name"), (int)goodwill));
            }
            TradeCaravanScheduleModel result = new TradeCaravanScheduleModel(parsed, ParseLong(root.GetAttribute("lastCaravanTick")), ParseLong(root.GetAttribute("lastAidTick")));
            if (!String.Equals(digest, result.Digest(), StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return result;
        }
    }
}
