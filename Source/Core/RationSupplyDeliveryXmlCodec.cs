using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public static class RationSupplyDeliveryXmlCodec
    {
        public const int CurrentFormatVersion = 1;
        private static readonly string[] RecordFields = { "Id", "Actor", "ScopeId", "ApplyCause", "PrepareOperationId", "PrepareDigest", "CompleteCause", "CompleteOperationId", "CompleteReceiptId", "CompleteDigest", "FailureReason", "PreparedTick", "AppliedTick", "CommittedTick", "Phase" };
        private static readonly string[] ManifestFields = { "ScopeId", "Actor", "TransferId", "TransferDigest", "IntentId", "IntentDigest", "ArmOperationId", "EntityId", "NativeId", "CityId", "StoreTransferId", "CaravanId", "SourceNativeId", "SourceEntityId", "SourceKind", "FoodNativeId", "DefName", "StuffDef", "Tile", "WholeCount", "HitPoints", "UnitNutrition", "DailyDemand" };
        private static bool Optional(string name)
        {
            return name == "CompleteCause" || name == "CompleteOperationId" || name == "CompleteReceiptId" || name == "CompleteDigest" || name == "FailureReason" || name == "SourceEntityId" || name == "StuffDef";
        }
        private sealed class Utf8Writer : StringWriter
        {
            public override Encoding Encoding { get { return Encoding.UTF8; } }
        }
        private static FieldInfo Field(Type type, string name)
        {
            return type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        }
        private static string Format(object value)
        {
            if (value is float) return ((float)value).ToString("R", CultureInfo.InvariantCulture);
            if (value is int) return ((int)value).ToString(CultureInfo.InvariantCulture);
            return value.ToString();
        }
        private static void WriteFields(XmlWriter writer, object value, string[] fields)
        {
            foreach (string name in fields)
            {
                object item = Field(value.GetType(), name).GetValue(value);
                if (item == null)
                {
                    if (!Optional(name)) throw new InvalidOperationException("Missing " + name);
                    continue;
                }
                writer.WriteElementString(name, Format(item));
            }
        }
        public static string Serialize(RationSupplyDeliveryJournal journal)
        {
            if (journal == null || journal.IsFaulted) throw new InvalidOperationException("Journal is null or faulted");
            using (var output = new Utf8Writer())
            {
                using (var writer = XmlWriter.Create(output, new XmlWriterSettings { Encoding = Encoding.UTF8, Indent = true }))
                {
                    writer.WriteStartElement("RationSupplyDeliveries");
                    writer.WriteElementString("format", CurrentFormatVersion.ToString(CultureInfo.InvariantCulture));
                    writer.WriteElementString("scopeId", journal.ScopeId);
                    writer.WriteElementString("recordCount", journal.RecordCount.ToString(CultureInfo.InvariantCulture));
                    writer.WriteStartElement("records");
                    foreach (var record in journal.InternalRecords)
                    {
                        writer.WriteStartElement("record");
                        WriteFields(writer, record, RecordFields);
                        writer.WriteStartElement("manifest");
                        WriteFields(writer, record.Manifest, ManifestFields);
                        writer.WriteEndElement();
                        writer.WriteEndElement();
                    }
                    writer.WriteEndElement();
                    writer.WriteEndElement();
                }
                return output.ToString();
            }
        }
        private static Dictionary<string, XmlElement> Children(XmlElement parent, IEnumerable<string> allowed, bool repeated)
        {
            if (parent.HasAttributes || parent.NamespaceURI.Length != 0) throw new FormatException("Attributes or namespace are not allowed");
            var names = new HashSet<string>(allowed, StringComparer.Ordinal);
            var result = new Dictionary<string, XmlElement>(StringComparer.Ordinal);
            foreach (XmlNode node in parent.ChildNodes)
            {
                var element = node as XmlElement;
                if (element == null || element.NamespaceURI.Length != 0 || element.HasAttributes || !names.Contains(element.Name)) throw new FormatException("Unexpected XML content in " + parent.Name);
                if (!repeated && result.ContainsKey(element.Name)) throw new FormatException("Duplicate " + element.Name);
                result[element.Name] = element;
            }
            return result;
        }
        private static string Value(Dictionary<string, XmlElement> fields, string name, bool optional)
        {
            XmlElement element;
            if (!fields.TryGetValue(name, out element))
            {
                if (optional) return null;
                throw new FormatException("Missing " + name);
            }
            foreach (XmlNode node in element.ChildNodes)
                if (node.NodeType != XmlNodeType.Text && node.NodeType != XmlNodeType.CDATA && node.NodeType != XmlNodeType.Whitespace && node.NodeType != XmlNodeType.SignificantWhitespace) throw new FormatException("Invalid scalar " + name);
            return element.InnerText;
        }
        private static object Parse(Type type, string value)
        {
            if (type == typeof(string)) return value;
            if (type == typeof(int)) return int.Parse(value, NumberStyles.Integer, CultureInfo.InvariantCulture);
            if (type == typeof(float))
            {
                float number = float.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
                if (float.IsNaN(number) || float.IsInfinity(number)) throw new FormatException("Non-finite float");
                return number;
            }
            if (type.IsEnum)
            {
                object parsed = Enum.Parse(type, value, false);
                if (!Enum.IsDefined(type, parsed)) throw new FormatException("Invalid enum");
                return parsed;
            }
            throw new FormatException("Unsupported field type");
        }
        private static SupplyDeliverySourceManifest ReadManifest(XmlElement element)
        {
            var fields = Children(element, ManifestFields, false);
            var args = new object[ManifestFields.Length];
            for (int i = 0; i < args.Length; i++)
            {
                string name = ManifestFields[i];
                args[i] = Parse(Field(typeof(SupplyDeliverySourceManifest), name).FieldType, Value(fields, name, Optional(name)));
            }
            return (SupplyDeliverySourceManifest)Activator.CreateInstance(typeof(SupplyDeliverySourceManifest), args);
        }
        private static RationSupplyDeliveryRecord ReadRecord(XmlElement element)
        {
            var allowed = new List<string>(RecordFields); allowed.Add("manifest");
            var fields = Children(element, allowed, false);
            var record = new RationSupplyDeliveryRecord();
            foreach (string name in RecordFields)
            {
                var field = Field(typeof(RationSupplyDeliveryRecord), name);
                field.SetValue(record, Parse(field.FieldType, Value(fields, name, Optional(name))));
            }
            XmlElement manifest;
            if (!fields.TryGetValue("manifest", out manifest)) throw new FormatException("Missing manifest");
            record.Manifest = ReadManifest(manifest);
            return record;
        }
        public static RationSupplyDeliveryJournal Deserialize(string xml, string expectedScopeId = null)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, IgnoreComments = true, IgnoreWhitespace = true };
            var document = new XmlDocument { XmlResolver = null };
            using (var reader = XmlReader.Create(new StringReader(xml), settings)) document.Load(reader);
            var root = document.DocumentElement;
            if (root == null || root.Name != "RationSupplyDeliveries") throw new FormatException("Invalid root");
            var fields = Children(root, new string[] { "format", "scopeId", "recordCount", "records" }, false);
            if ((int)Parse(typeof(int), Value(fields, "format", false)) != CurrentFormatVersion) throw new FormatException("Invalid format");
            string scope = Value(fields, "scopeId", false);
            if (!RationSupplyDeliveryJournal.IsValidToken(scope, 256) || (expectedScopeId != null && expectedScopeId != scope)) throw new FormatException("Invalid scope");
            int count = (int)Parse(typeof(int), Value(fields, "recordCount", false));
            XmlElement list;
            if (!fields.TryGetValue("records", out list)) throw new FormatException("Missing records");
            Children(list, new string[] { "record" }, true);
            var records = new List<RationSupplyDeliveryRecord>();
            foreach (XmlNode node in list.ChildNodes) records.Add(ReadRecord((XmlElement)node));
            if (count != records.Count) throw new FormatException("Record count mismatch");
            return new RationSupplyDeliveryJournal(scope, records);
        }
    }
}
