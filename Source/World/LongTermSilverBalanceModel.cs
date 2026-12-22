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
    // Annual amounts are caller-supplied silver flows, not game rules or price inflation.
    public sealed class SilverYear
    {
        public int Year { get; private set; }
        public long TerminalCost { get; private set; }
        public long DividendIncome { get; private set; }
        public long CultureIncome { get; private set; }
        public long CultureCost { get; private set; }
        public long TradeSales { get; private set; }
        public long TradePurchases { get; private set; }
        public long OtherIncome { get; private set; }
        public long OtherCost { get; private set; }

        public SilverYear(int year, long terminalCost, long dividendIncome, long cultureIncome,
            long cultureCost, long tradeSales, long tradePurchases, long otherIncome, long otherCost)
        {
            if (year < 1 || year > 30) throw new ArgumentOutOfRangeException("year");
            long[] amounts = { terminalCost, dividendIncome, cultureIncome, cultureCost, tradeSales, tradePurchases, otherIncome, otherCost };
            foreach (long amount in amounts)
                if (amount < 0 || amount > LongTermSilverBalanceModel.MaximumAmount)
                    throw new ArgumentOutOfRangeException("amounts");
            Year = year; TerminalCost = terminalCost; DividendIncome = dividendIncome;
            CultureIncome = cultureIncome; CultureCost = cultureCost; TradeSales = tradeSales;
            TradePurchases = tradePurchases; OtherIncome = otherIncome; OtherCost = otherCost;
        }

        public long Income { get { return checked(DividendIncome + CultureIncome + TradeSales + OtherIncome); } }
        public long Expense { get { return checked(TerminalCost + CultureCost + TradePurchases + OtherCost); } }
    }

    public sealed class SilverYearDiagnostic
    {
        public int Year { get; private set; }
        public long OpeningBalance { get; private set; }
        public long ClosingBalance { get; private set; }
        public long NetFlow { get; private set; }
        public bool GrowthRateDefined { get { return OpeningBalance != 0; } }
        public decimal GrowthPercent { get; private set; }
        public bool GrowthLimitExceeded { get; private set; }
        public bool BalanceLimitExceeded { get; private set; }
        internal SilverYearDiagnostic(int year, long opening, long closing, decimal growthLimit, long balanceLimit)
        {
            Year = year; OpeningBalance = opening; ClosingBalance = closing; NetFlow = closing - opening;
            GrowthPercent = opening == 0 ? 0 : (decimal)NetFlow * 100 / opening;
            // Starting from zero and acquiring silver is unbounded growth, not zero percent.
            GrowthLimitExceeded = opening == 0 ? closing > 0 : GrowthPercent > growthLimit;
            BalanceLimitExceeded = closing > balanceLimit;
        }
    }

    // A closed ledger: flows are annual totals and may include external sources and sinks.
    // The growth signal describes silver stock, not a measured price index.
    public sealed class LongTermSilverBalanceModel
    {
        public const long MaximumAmount = 1000000000000L;
        private readonly ReadOnlyCollection<string> expansions;
        private readonly ReadOnlyCollection<SilverYear> years;
        private readonly ReadOnlyCollection<SilverYearDiagnostic> diagnostics;
        public long InitialBalance { get; private set; }
        public decimal AnnualGrowthLimitPercent { get; private set; }
        public long BalanceLimit { get; private set; }
        public ReadOnlyCollection<string> Expansions { get { return expansions; } }
        public ReadOnlyCollection<SilverYear> Years { get { return years; } }
        public ReadOnlyCollection<SilverYearDiagnostic> Diagnostics { get { return diagnostics; } }
        public long FinalBalance { get { return diagnostics[diagnostics.Count - 1].ClosingBalance; } }
        public long TotalIncome { get; private set; }
        public long TotalExpense { get; private set; }

        public LongTermSilverBalanceModel(long initialBalance, decimal annualGrowthLimitPercent, long balanceLimit,
            IEnumerable<string> expansions, IEnumerable<SilverYear> years)
        {
            if (initialBalance < 0 || initialBalance > MaximumAmount) throw new ArgumentOutOfRangeException("initialBalance");
            if (balanceLimit < 0 || balanceLimit > MaximumAmount) throw new ArgumentOutOfRangeException("balanceLimit");
            if (annualGrowthLimitPercent < 0 || annualGrowthLimitPercent > 10000) throw new ArgumentOutOfRangeException("annualGrowthLimitPercent");
            if (expansions == null) throw new ArgumentNullException("expansions");
            if (years == null) throw new ArgumentNullException("years");
            List<string> dlcs = new List<string>();
            foreach (string dlc in expansions)
            {
                if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey")
                    throw new ArgumentException("Unsupported expansion.", "expansions");
                if (dlcs.Contains(dlc)) throw new ArgumentException("Duplicate expansion.", "expansions");
                dlcs.Add(dlc);
            }
            dlcs.Sort(StringComparer.Ordinal);
            List<SilverYear> ledger = new List<SilverYear>();
            List<SilverYearDiagnostic> results = new List<SilverYearDiagnostic>();
            long balance = initialBalance, income = 0, expense = 0;
            foreach (SilverYear year in years)
            {
                if (year == null) throw new ArgumentException("Null annual record.", "years");
                if (ledger.Count >= 30 || year.Year != ledger.Count + 1)
                    throw new ArgumentException("Years must be consecutive from 1 and unique.", "years");
                income = checked(income + year.Income); expense = checked(expense + year.Expense);
                long next = checked(balance + year.Income - year.Expense);
                if (next < 0 || next > MaximumAmount) throw new ArgumentException("Annual closing balance is outside the allowed range.", "years");
                results.Add(new SilverYearDiagnostic(year.Year, balance, next, annualGrowthLimitPercent, balanceLimit));
                ledger.Add(year); balance = next;
            }
            if (ledger.Count < 10) throw new ArgumentException("At least 10 annual records are required.", "years");
            InitialBalance = initialBalance; AnnualGrowthLimitPercent = annualGrowthLimitPercent; BalanceLimit = balanceLimit;
            TotalIncome = income; TotalExpense = expense;
            this.expansions = dlcs.AsReadOnly(); this.years = ledger.AsReadOnly(); diagnostics = results.AsReadOnly();
        }

        private static string Number(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Number(decimal value) { return value.ToString("0.############################", CultureInfo.InvariantCulture); }
        private static void Attr(XmlWriter writer, string name, long value) { writer.WriteAttributeString(name, Number(value)); }

        private string WriteXml(string digest)
        {
            StringBuilder text = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(text, settings))
            {
                writer.WriteStartElement("silverLedger");
                writer.WriteAttributeString("version", "1");
                Attr(writer, "initial", InitialBalance); writer.WriteAttributeString("growthLimit", Number(AnnualGrowthLimitPercent));
                Attr(writer, "balanceLimit", BalanceLimit);
                if (digest != null) writer.WriteAttributeString("sha256", digest);
                writer.WriteStartElement("expansions");
                foreach (string dlc in expansions) { writer.WriteStartElement("expansion"); writer.WriteAttributeString("name", dlc); writer.WriteEndElement(); }
                writer.WriteEndElement();
                writer.WriteStartElement("years");
                foreach (SilverYear year in years)
                {
                    writer.WriteStartElement("year"); Attr(writer, "number", year.Year); Attr(writer, "terminalCost", year.TerminalCost);
                    Attr(writer, "dividendIncome", year.DividendIncome); Attr(writer, "cultureIncome", year.CultureIncome);
                    Attr(writer, "cultureCost", year.CultureCost); Attr(writer, "tradeSales", year.TradeSales);
                    Attr(writer, "tradePurchases", year.TradePurchases); Attr(writer, "otherIncome", year.OtherIncome);
                    Attr(writer, "otherCost", year.OtherCost); writer.WriteEndElement();
                }
                writer.WriteEndElement(); writer.WriteEndElement();
            }
            return text.ToString();
        }

        public string Digest
        {
            get
            {
                using (SHA256 hash = SHA256.Create())
                {
                    byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(WriteXml(null)));
                    StringBuilder text = new StringBuilder(64);
                    foreach (byte b in bytes) text.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                    return text.ToString();
                }
            }
        }
        public string ToXml() { return WriteXml(Digest); }

        private static void Attributes(XmlElement node, params string[] names)
        {
            if (node.NamespaceURI.Length != 0 || node.Attributes.Count != names.Length) throw new FormatException("Unexpected XML attributes or namespace.");
            foreach (string name in names) if (!node.HasAttribute(name)) throw new FormatException("Missing XML attribute: " + name);
        }
        private static long ReadLong(XmlElement node, string name)
        {
            long value;
            if (!long.TryParse(node.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture, out value)) throw new FormatException("Invalid integer: " + name);
            return value;
        }
        private static List<XmlElement> Children(XmlElement node, string expected)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode child in node.ChildNodes)
            {
                XmlElement element = child as XmlElement;
                if (element == null || element.Name != expected || element.NamespaceURI.Length != 0) throw new FormatException("Unexpected XML content.");
                result.Add(element);
            }
            return result;
        }
        public static LongTermSilverBalanceModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length == 0 || xml.Length > 100000) throw new ArgumentException("Invalid XML length.", "xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) { doc.Load(reader); }
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "silverLedger" || doc.ChildNodes.Count != 1) throw new FormatException("Invalid root.");
            Attributes(root, "version", "initial", "growthLimit", "balanceLimit", "sha256");
            if (root.GetAttribute("version") != "1") throw new FormatException("Unsupported version.");
            decimal growth;
            if (!decimal.TryParse(root.GetAttribute("growthLimit"), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out growth)) throw new FormatException("Invalid growth limit.");
            if (root.ChildNodes.Count != 2) throw new FormatException("Invalid ledger sections.");
            XmlElement dlcNode = root.ChildNodes[0] as XmlElement, yearNode = root.ChildNodes[1] as XmlElement;
            if (dlcNode == null || dlcNode.Name != "expansions" || yearNode == null || yearNode.Name != "years") throw new FormatException("Invalid ledger sections.");
            Attributes(dlcNode); Attributes(yearNode);
            List<string> dlcs = new List<string>();
            foreach (XmlElement entry in Children(dlcNode, "expansion"))
            { Attributes(entry, "name"); if (entry.HasChildNodes) throw new FormatException("Unexpected content."); dlcs.Add(entry.GetAttribute("name")); }
            List<SilverYear> ledger = new List<SilverYear>();
            foreach (XmlElement entry in Children(yearNode, "year"))
            {
                Attributes(entry, "number", "terminalCost", "dividendIncome", "cultureIncome", "cultureCost", "tradeSales", "tradePurchases", "otherIncome", "otherCost");
                if (entry.HasChildNodes) throw new FormatException("Unexpected content.");
                long number = ReadLong(entry, "number"); if (number > 30) throw new FormatException("Invalid year.");
                ledger.Add(new SilverYear((int)number, ReadLong(entry, "terminalCost"), ReadLong(entry, "dividendIncome"), ReadLong(entry, "cultureIncome"), ReadLong(entry, "cultureCost"), ReadLong(entry, "tradeSales"), ReadLong(entry, "tradePurchases"), ReadLong(entry, "otherIncome"), ReadLong(entry, "otherCost")));
            }
            LongTermSilverBalanceModel model = new LongTermSilverBalanceModel(ReadLong(root, "initial"), growth, ReadLong(root, "balanceLimit"), dlcs, ledger);
            if (!String.Equals(root.GetAttribute("sha256"), model.Digest, StringComparison.Ordinal)) throw new FormatException("Digest mismatch.");
            return model;
        }
    }
}
