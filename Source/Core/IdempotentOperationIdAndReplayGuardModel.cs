using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public enum OperationReceipt { Accepted, Unknown }

    public sealed class GuardedOperation
    {
        public long Id { get; private set; }
        public string Dlc { get; private set; }
        public OperationReceipt Receipt { get; private set; }

        public GuardedOperation(long id, string dlc, OperationReceipt receipt)
        {
            if (id <= 0) throw new ArgumentOutOfRangeException("id");
            if (dlc == null) throw new ArgumentNullException("dlc");
            if (dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey") throw new ArgumentException("Unsupported DLC.", "dlc");
            if (receipt != OperationReceipt.Accepted && receipt != OperationReceipt.Unknown) throw new ArgumentOutOfRangeException("receipt");
            Id = id; Dlc = dlc; Receipt = receipt;
        }
    }

    public sealed class IdempotentOperationIdAndReplayGuardModel
    {
        private readonly ReadOnlyCollection<GuardedOperation> operations;
        public long LastIssuedId { get; private set; }
        public IList<GuardedOperation> Operations { get { return operations; } }
        public int AutomaticRetryCount { get { return 0; } }

        public IdempotentOperationIdAndReplayGuardModel(long lastIssuedId, IEnumerable<GuardedOperation> history)
        {
            if (lastIssuedId < 0) throw new ArgumentOutOfRangeException("lastIssuedId");
            if (history == null) throw new ArgumentNullException("history");
            List<GuardedOperation> copy = new List<GuardedOperation>();
            long previous = 0;
            foreach (GuardedOperation operation in history)
            {
                if (operation == null) throw new ArgumentException("Null operation.", "history");
                if (operation.Id <= previous || operation.Id > lastIssuedId) throw new ArgumentException("Invalid operation order or duplicate ID.", "history");
                copy.Add(operation); previous = operation.Id;
            }
            LastIssuedId = lastIssuedId; operations = copy.AsReadOnly();
        }

        public static IdempotentOperationIdAndReplayGuardModel Empty()
        {
            return new IdempotentOperationIdAndReplayGuardModel(0, new GuardedOperation[0]);
        }

        public IdempotentOperationIdAndReplayGuardModel RecordNext(string dlc, OperationReceipt receipt)
        {
            if (LastIssuedId == Int64.MaxValue) throw new InvalidOperationException("Operation IDs exhausted.");
            return Record(new GuardedOperation(LastIssuedId + 1, dlc, receipt));
        }

        public IdempotentOperationIdAndReplayGuardModel Record(GuardedOperation operation)
        {
            if (operation == null) throw new ArgumentNullException("operation");
            if (LastIssuedId == Int64.MaxValue || operation.Id != LastIssuedId + 1) throw new InvalidOperationException("Operation ID must be the next unused ID.");
            List<GuardedOperation> copy = new List<GuardedOperation>(operations);
            copy.Add(operation);
            return new IdempotentOperationIdAndReplayGuardModel(operation.Id, copy);
        }

        public IdempotentOperationIdAndReplayGuardModel NotificationFailed(long operationId)
        {
            if (operationId <= 0) throw new ArgumentOutOfRangeException("operationId");
            foreach (GuardedOperation operation in operations) if (operation.Id == operationId) return this;
            throw new ArgumentException("Unknown operation ID.", "operationId");
        }

        public string ToXml()
        {
            StringBuilder output = new StringBuilder();
            XmlWriterSettings settings = new XmlWriterSettings();
            settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.None;
            using (XmlWriter writer = XmlWriter.Create(output, settings))
            {
                writer.WriteStartElement("operationGuard");
                writer.WriteAttributeString("lastIssuedId", LastIssuedId.ToString(CultureInfo.InvariantCulture));
                foreach (GuardedOperation operation in operations)
                {
                    writer.WriteStartElement("operation");
                    writer.WriteAttributeString("id", operation.Id.ToString(CultureInfo.InvariantCulture));
                    writer.WriteAttributeString("dlc", operation.Dlc);
                    writer.WriteAttributeString("receipt", operation.Receipt.ToString());
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
            }
            return output.ToString();
        }

        public string Digest()
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(new UTF8Encoding(false, true).GetBytes(ToXml()));
                StringBuilder result = new StringBuilder(64);
                foreach (byte value in hash) result.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return result.ToString();
            }
        }

        private static long ParseId(string value, bool zeroAllowed)
        {
            long number;
            if (value == null || !Int64.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out number) || number < (zeroAllowed ? 0 : 1) || number.ToString(CultureInfo.InvariantCulture) != value) throw new FormatException("Invalid ID.");
            return number;
        }

        public static IdempotentOperationIdAndReplayGuardModel FromXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
            XmlDocument document = new XmlDocument(); document.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) document.Load(reader);
            XmlElement root = document.DocumentElement;
            if (root == null || root.Name != "operationGuard" || root.NamespaceURI.Length != 0 || root.Attributes.Count != 1 || !root.HasAttribute("lastIssuedId")) throw new FormatException("Invalid root.");
            long last = ParseId(root.GetAttribute("lastIssuedId"), true);
            List<GuardedOperation> history = new List<GuardedOperation>();
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.SignificantWhitespace) continue;
                XmlElement item = node as XmlElement;
                if (item == null || item.Name != "operation" || item.NamespaceURI.Length != 0 || item.Attributes.Count != 3 || !item.HasAttribute("id") || !item.HasAttribute("dlc") || !item.HasAttribute("receipt") || item.HasChildNodes) throw new FormatException("Invalid operation.");
                string receipt = item.GetAttribute("receipt");
                if (receipt != "Accepted" && receipt != "Unknown") throw new FormatException("Invalid receipt.");
                history.Add(new GuardedOperation(ParseId(item.GetAttribute("id"), false), item.GetAttribute("dlc"), receipt == "Accepted" ? OperationReceipt.Accepted : OperationReceipt.Unknown));
            }
            return new IdempotentOperationIdAndReplayGuardModel(last, history);
        }
    }
}
