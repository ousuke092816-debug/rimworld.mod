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
    // Offline snapshot interchange only. This is not the native Scribe save format.
    public sealed class SaveSchemaV10MigrationResult
    {
        public string Xml { get; internal set; }
        public bool DryRun { get; internal set; }
        public bool Changed { get; internal set; }
        public int BeforeCount { get; internal set; }
        public int AfterCount { get; internal set; }
        public decimal BeforeSilver { get; internal set; }
        public decimal AfterSilver { get; internal set; }
        public ReadOnlyCollection<string> Changes { get; internal set; }
    }

    public static class SaveSchemaV10MigrationModel
    {
        private static readonly string[] Tables = { "entities", "pawns", "cities", "goodwill", "silver", "inventory" };

        // The returned XML is a proposed result in dry-run mode; input is never modified.
        public static SaveSchemaV10MigrationResult Migrate(string xml, bool dryRun)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlDocument doc = new XmlDocument();
            doc.PreserveWhitespace = true;
            doc.XmlResolver = null;
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "InheritanceSnapshot" || root.NamespaceURI.Length != 0) throw new FormatException("Expected InheritanceSnapshot interchange document.");
            int version;
            if (!Int32.TryParse(root.GetAttribute("schemaVersion"), NumberStyles.None, CultureInfo.InvariantCulture, out version)) throw new FormatException("Missing or invalid schemaVersion.");
            if (version != 9 && version != 10) throw new NotSupportedException("Only schema 9 and 10 are supported.");
            int beforeCount = 0;
            decimal beforeSilver = 0;
            string[] tableXml = new string[Tables.Length];
            for (int i = 0; i < Tables.Length; i++)
            {
                XmlElement table = RequiredUnique(root, Tables[i]);
                tableXml[i] = table.OuterXml;
                beforeCount = checked(beforeCount + CountRecords(table));
                if (Tables[i] == "silver") beforeSilver = SilverTotal(table);
            }
            List<string> changes = new List<string>();
            if (version == 9)
            {
                root.SetAttribute("schemaVersion", "10");
                changes.Add("schemaVersion: 9 -> 10");
                if (OptionalUnique(root, "ModVersion") == null)
                {
                    AppendText(doc, root, "ModVersion", "0.4.17");
                    changes.Add("added ModVersion: 0.4.17");
                }
                if (OptionalUnique(root, "DlcEnvironmentSnapshot") == null)
                {
                    XmlElement environment = doc.CreateElement("DlcEnvironmentSnapshot");
                    AppendText(doc, environment, "status", "unknown");
                    root.AppendChild(environment);
                    changes.Add("added DlcEnvironmentSnapshot: unknown");
                }
                if (!root.HasAttribute("rollbackBackupHash"))
                {
                    root.SetAttribute("rollbackBackupHash", Hash(xml));
                    changes.Add("added rollbackBackupHash (SHA-256 of input UTF-8 text)");
                }
                MigrateValues(root, "researchIds", true, changes);
                MigrateValues(root, "localizationKeys", false, changes);
            }
            int afterCount = 0;
            decimal afterSilver = 0;
            for (int i = 0; i < Tables.Length; i++)
            {
                XmlElement table = RequiredUnique(root, Tables[i]);
                if (!String.Equals(tableXml[i], table.OuterXml, StringComparison.Ordinal)) throw new InvalidOperationException("Conservation failed for " + Tables[i]);
                afterCount = checked(afterCount + CountRecords(table));
                if (Tables[i] == "silver") afterSilver = SilverTotal(table);
            }
            if (beforeCount != afterCount || beforeSilver != afterSilver) throw new InvalidOperationException("Conservation assertion failed.");
            return new SaveSchemaV10MigrationResult { Xml = version == 10 ? xml : doc.OuterXml, DryRun = dryRun,
                Changed = version == 9, BeforeCount = beforeCount, AfterCount = afterCount,
                BeforeSilver = beforeSilver, AfterSilver = afterSilver, Changes = changes.AsReadOnly() };
        }

        private static XmlElement OptionalUnique(XmlElement parent, string name)
        {
            XmlElement found = null;
            foreach (XmlNode node in parent.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e != null && e.Name == name && e.NamespaceURI.Length == 0)
                {
                    if (found != null) throw new FormatException("Duplicate " + name);
                    found = e;
                }
            }
            return found;
        }
        private static XmlElement RequiredUnique(XmlElement parent, string name)
        {
            XmlElement result = OptionalUnique(parent, name);
            if (result == null) throw new FormatException("Missing " + name);
            return result;
        }
        private static int CountRecords(XmlElement table)
        {
            int count = 0;
            foreach (XmlNode node in table.ChildNodes) if (node is XmlElement) count = checked(count + 1);
            return count;
        }
        private static decimal SilverTotal(XmlElement table)
        {
            decimal total = 0;
            foreach (XmlNode node in table.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null) continue;
                decimal amount;
                if (!e.HasAttribute("amount") || !Decimal.TryParse(e.GetAttribute("amount"), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount))
                    throw new FormatException("Each silver entry requires an invariant decimal amount attribute.");
                total = checked(total + amount);
            }
            return total;
        }
        private static void AppendText(XmlDocument doc, XmlElement parent, string name, string value)
        {
            XmlElement e = doc.CreateElement(name); e.InnerText = value; parent.AppendChild(e);
        }
        private static void MigrateValues(XmlElement root, string name, bool research, List<string> changes)
        {
            XmlElement list = OptionalUnique(root, name);
            if (list == null) return;
            HashSet<string> targets = new HashSet<string>(StringComparer.Ordinal);
            List<XmlElement> elements = new List<XmlElement>();
            List<string> values = new List<string>();
            foreach (XmlNode node in list.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null) continue;
                if (e.Name != "li" || e.NamespaceURI.Length != 0 || e.Attributes.Count != 0 || e.ChildNodes.Count != 1 || e.FirstChild.NodeType != XmlNodeType.Text)
                    throw new FormatException("Invalid " + name + " entry.");
                string old = e.InnerText;
                string value = old;
                if (research && old.StartsWith("INH_Research_", StringComparison.Ordinal)) value = old.Replace('-', '_');
                if (research && old.EndsWith("-basics", StringComparison.Ordinal)) value = old.Substring(0, old.Length - 7) + "_basics";
                if (!research && old.EndsWith("_Desc", StringComparison.Ordinal)) value = old.Substring(0, old.Length - 5) + "_Description";
                if (research && value != old && !ValidDefName(value)) throw new FormatException("Invalid migrated research ID: " + value);
                if (!targets.Add(value)) throw new FormatException("Migration would collide in " + name + ": " + value);
                elements.Add(e); values.Add(value);
            }
            for (int i = 0; i < elements.Count; i++)
            {
                string old = elements[i].InnerText;
                if (old != values[i]) { elements[i].InnerText = values[i]; changes.Add(name + ": " + old + " -> " + values[i]); }
            }
        }
        private static bool ValidDefName(string value)
        {
            if (value.Length == 0) return false;
            foreach (char c in value)
                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_')) return false;
            return true;
        }
        private static string Hash(string text)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
                StringBuilder b = new StringBuilder(64);
                foreach (byte value in bytes) b.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }
    }
}
