using System;
using System.Globalization;
using System.Xml;

namespace Inheritance.Core
{
    internal static class CoreSaveLayout
    {
        private static readonly string[] Keys = {
            "inheritanceHeader", "inheritanceLedger", "inheritanceWorldPayload",
            "inheritanceModulePayloadCount", "inheritanceModulePayloads", "inheritancePawnCustody",
            "inheritanceRationDebits", "inheritanceRationSupplyIntents", "inheritanceRationSupplyTransfers"
        };
        private static readonly int[] Since = { 1, 2, 3, 4, 4, 5, 7, 8, 9 };

        // Inspect only children of this component. No Scribe reads or mutations here.
        internal static int Inspect(XmlNode parent)
        {
            if (parent == null) throw new FormatException("Missing Core component node");
            XmlNode[] nodes = new XmlNode[Keys.Length];
            foreach (XmlNode child in parent.ChildNodes)
            {
                if (child.NodeType != XmlNodeType.Element) continue;
                int index = Array.IndexOf(Keys, child.LocalName);
                if (index < 0) continue;
                if (nodes[index] != null || child.NamespaceURI.Length != 0)
                    throw new FormatException("Duplicate or qualified Core key " + child.Name);
                nodes[index] = child;
            }
            int version = 0;
            if (nodes[0] != null)
            {
                version = 1;
                bool seen = false;
                foreach (XmlNode child in nodes[0].ChildNodes)
                {
                    if (child.NodeType != XmlNodeType.Element || child.LocalName != "schemaVersion") continue;
                    if (seen || child.NamespaceURI.Length != 0 || child.SelectSingleNode("*") != null ||
                        !Int32.TryParse(child.InnerText, NumberStyles.None, CultureInfo.InvariantCulture, out version) ||
                        version < 1 || version > SaveHeader.CurrentSchemaVersion)
                        throw new FormatException("Invalid or duplicate Core schemaVersion");
                    seen = true;
                }
            }
            for (int i = 1; i < nodes.Length; i++)
            {
                if (nodes[i] == null || version >= Since[i]) continue;
                if (i == 2 && version > 0 && nodes[i].InnerText.Length == 0 && nodes[i].SelectSingleNode("*") == null) continue;
                throw new FormatException("Unexpected Core key " + Keys[i] + " in schema " + version);
            }
            return version;
        }
    }
}
