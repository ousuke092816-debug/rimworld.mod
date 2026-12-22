using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class FourDlcLiveHubContractTests
    {
        private static int passed;
        private static int failed;
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] Dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };

        private static void Check(bool condition, string label)
        {
            if (condition) passed++;
            else { failed++; Console.WriteLine("FAIL: " + label); }
        }

        private static void Reject<T>(Action action, string label) where T : Exception
        {
            try { action(); failed++; Console.WriteLine("FAIL: accepted " + label); }
            catch (T) { passed++; }
            catch (Exception e) { failed++; Console.WriteLine("FAIL: " + label + " threw " + e.GetType().Name); }
        }

        private static HubRecord Record(string id, HubAction action, string culture, int tier, params int[] genes)
        { return new HubRecord(id, action, culture, tier, genes); }

        private static void CheckFields(HubSnapshot actual, HubSnapshot expected, string label)
        {
            Check(actual.Mask == expected.Mask, label + " mask");
            Check(actual.History.Count == expected.History.Count, label + " count");
            if (actual.History.Count != expected.History.Count) return;
            for (int i = 0; i < expected.History.Count; i++)
            {
                HubRecord a = actual.History[i]; HubRecord e = expected.History[i];
                Check(a.Id == e.Id && a.Action == e.Action && a.Culture == e.Culture && a.TitleTier == e.TitleTier, label + " record " + i);
                Check(a.Genes.Count == e.Genes.Count, label + " gene count " + i);
                if (a.Genes.Count == e.Genes.Count)
                    for (int j = 0; j < e.Genes.Count; j++) Check(a.Genes[j] == e.Genes[j], label + " gene " + i + "/" + j);
            }
        }

        private static string Rehash(string xml)
        {
            int start = xml.IndexOf("<hub", StringComparison.Ordinal);
            int end = xml.LastIndexOf("</snapshot>", StringComparison.Ordinal);
            string payload = xml.Substring(start, end - start);
            byte[] hash;
            using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder digest = new StringBuilder();
            foreach (byte b in hash) digest.Append(b.ToString("x2"));
            return "<snapshot sha256=\"" + digest.ToString() + "\">" + payload + "</snapshot>";
        }

        public static int Main()
        {
            HubAction[] actions = { HubAction.Title, HubAction.Permit, HubAction.Genepack, HubAction.Ceremony, HubAction.OrbitalScan };
            int[] bits = { 1, 1, 4, 2, 8 };
            HubRecord[] records = {
                Record("title", HubAction.Title, "starmound", 1),
                Record("permit", HubAction.Permit, "irontree", 0),
                Record("pack", HubAction.Genepack, "forge", 0, 300, 1),
                Record("ceremony", HubAction.Ceremony, "whitecrown", 0),
                Record("scan", HubAction.OrbitalScan, "", 0)
            };
            HubSnapshot all = new HubSnapshot(15, records);
            Check(records[2].Genes[0] == 1 && records[2].Genes[1] == 300, "sorted boundary genes");
            int[] sourceGenes = { 4, 2 };
            HubRecord copied = Record("copy", HubAction.Genepack, "forge", 0, sourceGenes);
            sourceGenes[0] = 9;
            Check(copied.Genes[0] == 2 && copied.Genes[1] == 4, "gene input copied");
            HubRecord first = records[0]; records[0] = null;
            Check(all.History[0] == first, "history input copied");
            Reject<NotSupportedException>(delegate { ((IList<HubRecord>)all.History).Add(first); }, "read-only history");
            Reject<NotSupportedException>(delegate { ((IList<int>)copied.Genes).Add(5); }, "read-only genes");

            Check(FourDlcLiveHubContractModel.TitleIds().Count == 18, "18 titles");
            for (int c = 0; c < Cultures.Length; c++)
            {
                Check(Record("p", HubAction.Permit, Cultures[c], 0).Culture == Cultures[c], "permit culture " + c);
                Check(Record("g", HubAction.Genepack, Cultures[c], 0, 1).Genes[0] == 1, "single gene and culture " + c);
                Check(Record("c", HubAction.Ceremony, Cultures[c], 0).Culture == Cultures[c], "ceremony culture " + c);
                for (int tier = 1; tier <= 3; tier++)
                {
                    string expected = "INH_Title_" + Cultures[c] + "_" + tier;
                    Check(FourDlcLiveHubContractModel.TitleIds()[c * 3 + tier - 1] == expected, "title identifier " + expected);
                    Check(Record("t", HubAction.Title, Cultures[c], tier).TitleTier == tier, "title construction " + expected);
                }
            }

            for (int mask = 0; mask < 16; mask++)
            {
                List<string> selected = new List<string>();
                for (int b = 0; b < Dlcs.Length; b++) if ((mask & (1 << b)) != 0) selected.Add(Dlcs[b]);
                Check(FourDlcLiveHubContractModel.MaskFromDlcs(selected) == mask, "DLC mask " + mask);
                HubSnapshot state = all.WithMask(mask);
                int count = 0;
                for (int i = 0; i < actions.Length; i++)
                {
                    bool enabled = (mask & bits[i]) != 0;
                    Check(state.IsAvailable(actions[i]) == enabled, "availability " + mask + "/" + i);
                    HubRecord item = all.History[i];
                    HubSnapshot empty = new HubSnapshot(mask, new HubRecord[0]);
                    if (enabled)
                    {
                        count++;
                        HubSnapshot appended = empty.Append(item);
                        Check(appended.History.Count == 1 && appended.History[0] == item && empty.History.Count == 0, "append " + mask + "/" + i);
                    }
                    else Reject<InvalidOperationException>(delegate { empty.Append(item); }, "disabled append " + mask + "/" + i);
                }
                Check(state.History.Count == 5 && state.AvailableHistory().Count == count, "history retention " + mask);
                int visibleIndex = 0;
                for (int i = 0; i < actions.Length; i++)
                    if ((mask & bits[i]) != 0) Check(state.AvailableHistory()[visibleIndex++] == all.History[i], "visible order " + mask + "/" + i);
                string xml = FourDlcLiveHubXml.Serialize(state);
                HubSnapshot restored = FourDlcLiveHubXml.Deserialize(xml);
                CheckFields(restored, state, "roundtrip " + mask);
                Check(FourDlcLiveHubXml.Serialize(restored) == xml, "exact XML roundtrip " + mask);
                Check(restored.WithMask(15).AvailableHistory().Count == 5, "restored disabled history " + mask);
            }

            string excluded = "\u0041\u006e\u006f\u006d\u0061\u006c\u0079";
            Reject<ArgumentNullException>(delegate { FourDlcLiveHubContractModel.MaskFromDlcs(null); }, "null DLC list");
            Reject<ArgumentException>(delegate { FourDlcLiveHubContractModel.MaskFromDlcs(new string[] { null }); }, "null DLC");
            Reject<ArgumentException>(delegate { FourDlcLiveHubContractModel.MaskFromDlcs(new string[] { "" }); }, "empty DLC");
            Reject<ArgumentException>(delegate { FourDlcLiveHubContractModel.MaskFromDlcs(new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
            Reject<ArgumentException>(delegate { FourDlcLiveHubContractModel.MaskFromDlcs(new string[] { excluded }); }, "excluded DLC");
            Reject<ArgumentException>(delegate { Record("prefix" + excluded.ToLowerInvariant(), HubAction.Permit, "forge", 0); }, "excluded identifier");
            Reject<ArgumentNullException>(delegate { Record(null, HubAction.Permit, "forge", 0); }, "null id");
            Reject<ArgumentException>(delegate { Record("", HubAction.Permit, "forge", 0); }, "empty id");
            Check(Record(new string('x', 96), HubAction.Permit, "forge", 0).Id.Length == 96, "maximum id length");
            Reject<ArgumentException>(delegate { Record(new string('x', 97), HubAction.Permit, "forge", 0); }, "id too long");
            Reject<ArgumentException>(delegate { Record("bad id", HubAction.Permit, "forge", 0); }, "id characters");
            Reject<ArgumentOutOfRangeException>(delegate { Record("x", (HubAction)0, "forge", 0); }, "action below range");
            Reject<ArgumentOutOfRangeException>(delegate { Record("x", (HubAction)6, "forge", 0); }, "action above range");
            Reject<ArgumentNullException>(delegate { new HubRecord("x", HubAction.Permit, "forge", 0, null); }, "null genes");
            Reject<ArgumentNullException>(delegate { Record("x", HubAction.Permit, null, 0); }, "null culture");
            Reject<ArgumentException>(delegate { Record("x", HubAction.Permit, "", 0); }, "empty culture");
            Reject<ArgumentException>(delegate { Record("x", HubAction.Permit, "unknown", 0); }, "unknown culture");
            Reject<ArgumentException>(delegate { Record("x", HubAction.OrbitalScan, "forge", 0); }, "scan culture");
            Reject<ArgumentOutOfRangeException>(delegate { Record("x", HubAction.Title, "forge", 0); }, "title tier below range");
            Reject<ArgumentOutOfRangeException>(delegate { Record("x", HubAction.Title, "forge", 4); }, "title tier above range");
            Reject<ArgumentOutOfRangeException>(delegate { Record("x", HubAction.Permit, "forge", 1); }, "non-title tier");
            Reject<ArgumentOutOfRangeException>(delegate { Record("x", HubAction.Genepack, "forge", 0, 0); }, "gene below range");
            Reject<ArgumentOutOfRangeException>(delegate { Record("x", HubAction.Genepack, "forge", 0, 301); }, "gene above range");
            Reject<ArgumentException>(delegate { Record("x", HubAction.Genepack, "forge", 0, 1, 1); }, "duplicate gene");
            Reject<ArgumentException>(delegate { Record("x", HubAction.Genepack, "forge", 0, 1, 2, 3); }, "too many genes");
            Reject<ArgumentException>(delegate { Record("x", HubAction.Genepack, "forge", 0); }, "empty genepack");
            Reject<ArgumentException>(delegate { Record("x", HubAction.Permit, "forge", 0, 1); }, "gene on other action");
            Reject<ArgumentOutOfRangeException>(delegate { new HubSnapshot(-1, all.History); }, "negative mask");
            Reject<ArgumentOutOfRangeException>(delegate { new HubSnapshot(16, all.History); }, "mask above range");
            Reject<ArgumentNullException>(delegate { new HubSnapshot(0, null); }, "null history");
            Reject<ArgumentException>(delegate { new HubSnapshot(0, new HubRecord[] { null }); }, "null record");
            Reject<ArgumentException>(delegate { new HubSnapshot(15, new HubRecord[] { first, first }); }, "duplicate record");
            List<HubRecord> maximumHistory = new List<HubRecord>();
            for (int i = 0; i < 10000; i++) maximumHistory.Add(Record("id" + i, HubAction.Permit, "forge", 0));
            Check(new HubSnapshot(0, maximumHistory).History.Count == 10000, "maximum history size");
            maximumHistory.Add(Record("overflow", HubAction.Permit, "forge", 0));
            Reject<ArgumentException>(delegate { new HubSnapshot(0, maximumHistory); }, "history size above range");
            Reject<ArgumentException>(delegate { all.Append(first); }, "duplicate append");
            Reject<ArgumentNullException>(delegate { all.Append(null); }, "null append");
            Reject<ArgumentOutOfRangeException>(delegate { all.IsAvailable((HubAction)6); }, "invalid availability action");
            Reject<ArgumentNullException>(delegate { FourDlcLiveHubXml.Serialize(null); }, "serialize null");
            Reject<ArgumentNullException>(delegate { FourDlcLiveHubXml.Deserialize(null); }, "deserialize null");
            Reject<XmlException>(delegate { FourDlcLiveHubXml.Deserialize(""); }, "empty XML");

            string good = FourDlcLiveHubXml.Serialize(all);
            Reject<FormatException>(delegate { FourDlcLiveHubXml.Deserialize(good.Replace("id=\"title\"", "id=\"changed\"")); }, "changed data");
            Reject<FormatException>(delegate { FourDlcLiveHubXml.Deserialize(good.Replace("sha256=\"", "sha256=\"0")); }, "changed digest");
            Reject<FormatException>(delegate { FourDlcLiveHubXml.Deserialize(good + " "); }, "noncanonical whitespace");
            Reject<FormatException>(delegate { FourDlcLiveHubXml.Deserialize(Rehash(good.Replace("version=\"1\"", "version=\"1\" extra=\"x\""))); }, "extra attribute with valid digest");
            Reject<FormatException>(delegate { FourDlcLiveHubXml.Deserialize(Rehash(good.Replace("version=\"1\"", "version=\"2\""))); }, "version with valid digest");
            Reject<XmlException>(delegate { FourDlcLiveHubXml.Deserialize("<!DOCTYPE snapshot [<!ENTITY x 'injected'>]>" + good); }, "internal DTD");
            Reject<XmlException>(delegate { FourDlcLiveHubXml.Deserialize("<!DOCTYPE snapshot SYSTEM 'file:///nonexistent'>" + good); }, "external DTD");
            Check(FourDlcLiveHubXml.Deserialize(FourDlcLiveHubXml.Serialize(new HubSnapshot(0, new HubRecord[0]))).History.Count == 0, "empty history roundtrip");

            Console.WriteLine("{0} passed, {1} failed", passed, failed);
            return failed == 0 ? 0 : 1;
        }
    }
}
