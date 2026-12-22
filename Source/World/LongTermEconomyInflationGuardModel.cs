using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    // Amounts are actual silver moving into or out of the observed stock, not
    // item values or the world's total money supply. All policy is caller supplied.
    public enum EconomyFlow195
    {
        CustomOrderExpense, TradeDividendIncome, CulturalRequestIncome,
        CulturalRequestExpense, TradeIncome, TradeExpense, OtherIncome, OtherExpense
    }

    public sealed class EconomyTransaction195
    {
        public EconomyTransaction195(string id, int day, EconomyFlow195 flow, long amount)
        {
            if (id == null) throw new ArgumentNullException("id");
            if (id.Length < 1 || id.Length > 80) throw new ArgumentException("Invalid transaction ID.", "id");
            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') ||
                      (c >= '0' && c <= '9') || c == '-' || c == '_' || c == '.'))
                    throw new ArgumentException("Invalid transaction ID.", "id");
            }
            if (id.IndexOf("Ano" + "maly", StringComparison.OrdinalIgnoreCase) >= 0)
                throw new ArgumentException("Unsupported identifier.", "id");
            if (day < 1 || day > 1800) throw new ArgumentOutOfRangeException("day");
            if (!Enum.IsDefined(typeof(EconomyFlow195), flow)) throw new ArgumentOutOfRangeException("flow");
            if (amount < 1 || amount > 1000000000000L) throw new ArgumentOutOfRangeException("amount");
            Id = id; Day = day; Flow = flow; Amount = amount;
        }
        public string Id { get; private set; }
        public int Day { get; private set; }
        public EconomyFlow195 Flow { get; private set; }
        public long Amount { get; private set; }
        internal bool IsIncome
        {
            get { return Flow == EconomyFlow195.TradeDividendIncome || Flow == EconomyFlow195.CulturalRequestIncome || Flow == EconomyFlow195.TradeIncome || Flow == EconomyFlow195.OtherIncome; }
        }
    }

    public sealed class EconomyYear195
    {
        private readonly long[] totals;
        internal EconomyYear195(int year, long opening, long closing, long[] values, int growthLimitBasisPoints, long stockLimit)
        {
            Year = year; OpeningSilver = opening; ClosingSilver = closing;
            totals = (long[])values.Clone();
            GrowthDefined = opening != 0;
            GrowthLimitExceeded = closing > opening && (opening == 0 ||
                (decimal)(closing - opening) * 10000m > (decimal)opening * growthLimitBasisPoints);
            StockLimitExceeded = closing > stockLimit;
        }
        public int Year { get; private set; }
        public long OpeningSilver { get; private set; }
        public long ClosingSilver { get; private set; }
        // Zero opening stock has no percentage growth; any positive closing stock
        // still raises the growth warning, independent of the numerical limit.
        public bool GrowthDefined { get; private set; }
        public bool GrowthLimitExceeded { get; private set; }
        public bool StockLimitExceeded { get; private set; }
        public decimal GrowthPercent { get { if (!GrowthDefined) throw new InvalidOperationException("Growth is undefined for zero opening stock."); return ((decimal)ClosingSilver - OpeningSilver) * 100m / OpeningSilver; } }
        public long Total(EconomyFlow195 flow)
        {
            if (!Enum.IsDefined(typeof(EconomyFlow195), flow)) throw new ArgumentOutOfRangeException("flow");
            return totals[(int)flow];
        }
    }

    public sealed class LongTermEconomyInflationGuardModel
    {
        private const int MaxEvents = 100000;
        private const long MaxInitial = 1000000000000L;
        private readonly EconomyTransaction195[] transactions;
        private readonly EconomyYear195[] annual;
        private readonly string[] dlcs;

        public LongTermEconomyInflationGuardModel(int years, long initialSilver, int annualGrowthLimitBasisPoints,
            long stockLimit, IEnumerable<string> enabledDlcs, IEnumerable<EconomyTransaction195> events)
        {
            if (years < 10 || years > 30) throw new ArgumentOutOfRangeException("years");
            if (initialSilver < 0 || initialSilver > MaxInitial) throw new ArgumentOutOfRangeException("initialSilver");
            if (annualGrowthLimitBasisPoints < 0 || annualGrowthLimitBasisPoints > 1000000) throw new ArgumentOutOfRangeException("annualGrowthLimitBasisPoints");
            if (stockLimit < 0 || stockLimit > 100000000000000000L) throw new ArgumentOutOfRangeException("stockLimit");
            if (enabledDlcs == null) throw new ArgumentNullException("enabledDlcs");
            if (events == null) throw new ArgumentNullException("events");
            List<string> packs = new List<string>();
            HashSet<string> uniquePacks = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string pack in enabledDlcs)
            {
                if (pack == null) throw new ArgumentNullException("enabledDlcs");
                if (pack != "Royalty" && pack != "Ideology" && pack != "Biotech" && pack != "Odyssey") throw new ArgumentException("Unsupported DLC.", "enabledDlcs");
                if (!uniquePacks.Add(pack)) throw new ArgumentException("Duplicate DLC.", "enabledDlcs");
                packs.Add(pack);
            }
            packs.Sort(StringComparer.Ordinal);
            dlcs = packs.ToArray();
            List<EconomyTransaction195> list = new List<EconomyTransaction195>();
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (EconomyTransaction195 item in events)
            {
                if (item == null) throw new ArgumentException("Null transaction.", "events");
                if (item.Day > years * 60) throw new ArgumentException("Transaction outside horizon.", "events");
                if (!ids.Add(item.Id)) throw new ArgumentException("Duplicate transaction ID.", "events");
                if (list.Count == MaxEvents) throw new ArgumentException("Too many transactions.", "events");
                list.Add(item);
            }
            list.Sort(delegate(EconomyTransaction195 a, EconomyTransaction195 b) {
                int result = a.Day.CompareTo(b.Day);
                return result != 0 ? result : StringComparer.Ordinal.Compare(a.Id, b.Id);
            });
            transactions = list.ToArray();
            Years = years; InitialSilver = initialSilver; AnnualGrowthLimitBasisPoints = annualGrowthLimitBasisPoints; StockLimit = stockLimit;
            annual = new EconomyYear195[years];
            long balance = initialSilver;
            int index = 0;
            for (int y = 1; y <= years; y++)
            {
                long opening = balance;
                long[] totals = new long[8];
                while (index < transactions.Length && transactions[index].Day <= y * 60)
                {
                    EconomyTransaction195 t = transactions[index++];
                    checked { totals[(int)t.Flow] += t.Amount; balance += t.IsIncome ? t.Amount : -t.Amount; }
                    if (balance < 0) throw new ArgumentException("Transaction would overdraw silver; same-day order is ordinal ID order.", "events");
                }
                annual[y - 1] = new EconomyYear195(y, opening, balance, totals, annualGrowthLimitBasisPoints, stockLimit);
            }
        }
        public int Years { get; private set; }
        public long InitialSilver { get; private set; }
        public int AnnualGrowthLimitBasisPoints { get; private set; }
        public long StockLimit { get; private set; }
        public IList<string> EnabledDlcs { get { return Array.AsReadOnly(dlcs); } }
        public IList<EconomyTransaction195> Transactions { get { return Array.AsReadOnly(transactions); } }
        public IList<EconomyYear195> Annual { get { return Array.AsReadOnly(annual); } }
        public long ClosingSilver { get { return annual[annual.Length - 1].ClosingSilver; } }

        private static string Num(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private void WritePayload(XmlWriter writer)
        {
            writer.WriteStartElement("economy");
            writer.WriteAttributeString("version", "1");
            writer.WriteAttributeString("years", Num(Years));
            writer.WriteAttributeString("initial", Num(InitialSilver));
            writer.WriteAttributeString("growthBps", Num(AnnualGrowthLimitBasisPoints));
            writer.WriteAttributeString("stockLimit", Num(StockLimit));
            writer.WriteStartElement("dlcs");
            foreach (string pack in dlcs) { writer.WriteStartElement("dlc"); writer.WriteAttributeString("name", pack); writer.WriteEndElement(); }
            writer.WriteEndElement();
            writer.WriteStartElement("transactions");
            foreach (EconomyTransaction195 t in transactions)
            {
                writer.WriteStartElement("transaction");
                writer.WriteAttributeString("id", t.Id); writer.WriteAttributeString("day", Num(t.Day));
                writer.WriteAttributeString("flow", t.Flow.ToString()); writer.WriteAttributeString("amount", Num(t.Amount));
                writer.WriteEndElement();
            }
            writer.WriteEndElement(); writer.WriteEndElement();
        }
        private static XmlWriterSettings WriterSettings()
        {
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.Encoding = new UTF8Encoding(false); settings.OmitXmlDeclaration = true; settings.Indent = false;
            return settings;
        }
        private byte[] PayloadBytes()
        {
            using (MemoryStream stream = new MemoryStream())
            {
                using (XmlWriter writer = XmlWriter.Create(stream, WriterSettings())) WritePayload(writer);
                return stream.ToArray();
            }
        }
        public string Digest
        {
            get { using (SHA256 sha = SHA256.Create()) { return BitConverter.ToString(sha.ComputeHash(PayloadBytes())).Replace("-", "").ToLowerInvariant(); } }
        }
        public string ToXml()
        {
            using (MemoryStream stream = new MemoryStream())
            {
                using (XmlWriter writer = XmlWriter.Create(stream, WriterSettings()))
                {
                    writer.WriteStartElement("snapshot"); writer.WriteAttributeString("sha256", Digest);
                    WritePayload(writer); writer.WriteEndElement();
                }
                return Encoding.UTF8.GetString(stream.ToArray());
            }
        }
        private static void Shape(XmlElement element, string name, params string[] attributes)
        {
            if (element == null || element.Name != name || element.NamespaceURI.Length != 0 || element.Attributes.Count != attributes.Length)
                throw new FormatException("Unexpected XML structure.");
            foreach (string attribute in attributes) if (!element.HasAttribute(attribute)) throw new FormatException("Missing XML attribute.");
        }
        private static List<XmlElement> Children(XmlElement element)
        {
            List<XmlElement> children = new List<XmlElement>();
            foreach (XmlNode child in element.ChildNodes)
            {
                XmlElement item = child as XmlElement;
                if (item == null) throw new FormatException("Unexpected XML content.");
                children.Add(item);
            }
            return children;
        }
        private static long ReadNumber(XmlElement element, string name)
        {
            long result;
            string value = element.GetAttribute(name);
            if (!Int64.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out result) || Num(result) != value)
                throw new FormatException("Invalid integer.");
            return result;
        }
        public static LongTermEconomyInflationGuardModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 30000000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 30000000;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            if (document.ChildNodes.Count != 1) throw new FormatException("Unexpected document content.");
            XmlElement root = document.DocumentElement; Shape(root, "snapshot", "sha256");
            List<XmlElement> rootChildren = Children(root);
            if (rootChildren.Count != 1) throw new FormatException("Expected one economy.");
            XmlElement data = rootChildren[0]; Shape(data, "economy", "version", "years", "initial", "growthBps", "stockLimit");
            if (data.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            List<XmlElement> sections = Children(data);
            if (sections.Count != 2) throw new FormatException("Expected two sections.");
            Shape(sections[0], "dlcs"); Shape(sections[1], "transactions");
            List<string> packs = new List<string>();
            foreach (XmlElement item in Children(sections[0])) { Shape(item, "dlc", "name"); if (Children(item).Count != 0) throw new FormatException("Unexpected DLC content."); packs.Add(item.GetAttribute("name")); }
            List<EconomyTransaction195> events = new List<EconomyTransaction195>();
            foreach (XmlElement item in Children(sections[1]))
            {
                Shape(item, "transaction", "id", "day", "flow", "amount");
                if (Children(item).Count != 0) throw new FormatException("Unexpected transaction content.");
                EconomyFlow195 flow;
                string flowText = item.GetAttribute("flow");
                if (!Enum.TryParse<EconomyFlow195>(flowText, false, out flow) || !Enum.IsDefined(typeof(EconomyFlow195), flow) || flow.ToString() != flowText) throw new FormatException("Invalid flow.");
                events.Add(new EconomyTransaction195(item.GetAttribute("id"), checked((int)ReadNumber(item, "day")), flow, ReadNumber(item, "amount")));
                if (events.Count > MaxEvents) throw new FormatException("Too many transactions.");
            }
            LongTermEconomyInflationGuardModel model = new LongTermEconomyInflationGuardModel(
                checked((int)ReadNumber(data, "years")), ReadNumber(data, "initial"), checked((int)ReadNumber(data, "growthBps")),
                ReadNumber(data, "stockLimit"), packs, events);
            if (!String.Equals(root.GetAttribute("sha256"), model.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
