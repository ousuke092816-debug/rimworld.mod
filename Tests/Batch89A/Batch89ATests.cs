using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using Inheritance.World;

public static class Batch89ATests
{
    private static int checks;
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static void Reject(Action action) { bool rejected = false; try { action(); } catch (Exception) { rejected = true; } Check(rejected, "Expected rejection"); }
    private static XmlDocument Parse(string xml) { XmlDocument doc = new XmlDocument(); doc.LoadXml(xml); return doc; }
    private static string Redigest(string xml)
    {
        int start = xml.IndexOf("<Events", StringComparison.Ordinal);
        int end = xml.IndexOf("</CulturalQuestState>", StringComparison.Ordinal);
        string body = xml.Substring(start, end - start), digest;
        using (SHA256 sha = SHA256.Create()) digest = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes("CulturalQuestState-v1:" + body))).Replace("-", "").ToLowerInvariant();
        int pos = xml.IndexOf("digest=\"", StringComparison.Ordinal) + 8;
        return xml.Substring(0, pos) + digest + xml.Substring(pos + 64);
    }
    public static void Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        IList<CulturalQuestDefinition> defs = CulturalQuestCatalogExporter.Definitions;
        Check(defs.Count == 12, "quest count");
        int culture = 0, coalition = 0, swarm = 0;
        HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
        XmlDocument exported = Parse(CulturalQuestCatalogExporter.ExportQuestScriptDefs());
        XmlNodeList nodes = exported.SelectNodes("/Defs/QuestScriptDef");
        Check(nodes.Count == 12, "export count");
        XmlDocument en = Parse(CulturalQuestCatalogExporter.ExportKeyedXml("en"));
        XmlDocument ja = Parse(CulturalQuestCatalogExporter.ExportKeyedXml("ja"));
        Check(en.DocumentElement.ChildNodes.Count == 24 && ja.DocumentElement.ChildNodes.Count == 24, "translation count");
        HashSet<string> keys = new HashSet<string>();
        foreach (XmlNode n in en.DocumentElement.ChildNodes) { Check(keys.Add(n.Name), "duplicate key"); Check(ja.DocumentElement.SelectSingleNode(n.Name) != null && n.InnerText.Length > 0 && ja.DocumentElement.SelectSingleNode(n.Name).InnerText.Length > 0, "parity"); }
        CulturalQuestLifecycle m = new CulturalQuestLifecycle();
        for (int i = 0; i < defs.Count; i++) {
            CulturalQuestDefinition d = defs[i];
            if (d.Category == CulturalQuestCategory.Culture) culture++; else if (d.Category == CulturalQuestCategory.Coalition) coalition++; else if (d.Category == CulturalQuestCategory.Purification) swarm++;
            Check(Regex.IsMatch(d.DefName, "^[A-Za-z0-9_]+$") && names.Add(d.DefName), "name");
            Check(nodes[i].SelectSingleNode("defName").InnerText == d.DefName, "definition order");
            Check(nodes[i].SelectSingleNode("rootSelectionWeight").InnerText == "0" && nodes[i].SelectSingleNode("expireDaysRange").InnerText == "4~8", "draft fields");
            Check(nodes[i].SelectSingleNode("root").Attributes["Class"].Value == "QuestNode_Sequence", "root");
            string id = "quest_" + i, cause = "payout_" + i;
            CulturalQuestInstance q = m.Offer(id, d.DefName, 0, 8);
            Check(q.Status == CulturalQuestStatus.Offered, "offered");
            m.Accept(id, 0); Check(q.Status == CulturalQuestStatus.Accepted, "accepted");
            Check(m.Complete(id, cause, 0), "payout");
            Check(!m.Complete(id, cause, 0), "idempotent payout");
            Check(q.Status == CulturalQuestStatus.Completed && q.PayoutCauseKey == cause, "completed");
            Reject(delegate { m.Complete(id, cause + "other", 0); });
            Reject(delegate { m.Fail(id, 0); });
        }
        Check(culture == 6 && coalition == 3 && swarm == 3, "categories");
        Check(m.TotalReward == 2100, "total reward");
        string xml = CulturalQuestStateXmlCodec.Encode(m);
        CulturalQuestLifecycle restored = CulturalQuestStateXmlCodec.Decode(xml);
        Check(restored.StateDigest == m.StateDigest && restored.TotalReward == m.TotalReward, "round trip");
        Check(!restored.Complete("quest_0", "payout_0", 2) && restored.TotalReward == 2100, "replay idempotency");
        m.Offer("failure", defs[0].DefName, 2, 8); m.Accept("failure", 3); m.Fail("failure", 4);
        Check(m.Get("failure").Status == CulturalQuestStatus.Failed, "failed");
        m.Offer("expiry", defs[1].DefName, 4, 8); Reject(delegate { m.Expire("expiry", 7); }); m.Expire("expiry", 8);
        Check(m.Get("expiry").Status == CulturalQuestStatus.Expired, "expired offer");
        m.Offer("active_expiry", defs[2].DefName, 8, 12); m.Accept("active_expiry", 9); Reject(delegate { m.Complete("active_expiry", "late", 12); }); m.Expire("active_expiry", 12);
        Check(m.Get("active_expiry").Status == CulturalQuestStatus.Expired, "expired active");
        m.Offer("other", defs[0].DefName, 12, 20); m.Accept("other", 13);
        Reject(delegate { m.Complete("other", "payout_0", 13); });
        Check(m.Get("other").Status == CulturalQuestStatus.Accepted && m.TotalReward == 2100, "collision atomicity");
        Check(CulturalQuestStateXmlCodec.Encode(CulturalQuestStateXmlCodec.Decode(CulturalQuestStateXmlCodec.Encode(m))) == CulturalQuestStateXmlCodec.Encode(m), "mixed roundtrip");
        Reject(delegate { CulturalQuestStateXmlCodec.Decode("<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///secret'>]><x>&e;</x>"); });
        Reject(delegate { CulturalQuestCatalogExporter.ExportKeyedXml("fr"); });
        Reject(delegate { m.Offer("bad id", defs[0].DefName, 13, 20); });
        Reject(delegate { m.Offer("unknown", "NotKnown", 13, 20); });
        Reject(delegate { m.Offer("backwards", defs[0].DefName, 1, 20); });
        for (int i = 0; i < 24; i++) {
            int p = xml.IndexOf("payout_" + (i % 12), StringComparison.Ordinal);
            string bad = xml.Substring(0, p) + (i % 2 == 0 ? "x" : "z") + xml.Substring(p + 1);
            Reject(delegate { CulturalQuestStateXmlCodec.Decode(bad); });
        }
        Reject(delegate { CulturalQuestStateXmlCodec.Decode(xml.Replace("version=\"1\"", "version=\"2\"")); });
        Reject(delegate { CulturalQuestStateXmlCodec.Decode(xml.Replace("<Events>", "<Events extra=\"x\">")); });
        Reject(delegate { CulturalQuestStateXmlCodec.Decode(xml.Replace("kind=\"accept\"", "kind=\"fail\"")); });
        Reject(delegate { CulturalQuestStateXmlCodec.Decode(Redigest(xml.Replace("kind=\"accept\"", "kind=\"fail\""))); });
        Reject(delegate { CulturalQuestStateXmlCodec.Decode(Redigest(xml.Replace("cause=\"payout_1\"", "cause=\"payout_0\""))); });
        Reject(delegate { CulturalQuestStateXmlCodec.Decode(xml.Replace("day=\"0\"", "day=\"00\"")); });
        Reject(delegate { CulturalQuestStateXmlCodec.Decode(xml.Replace("<Events>", "<Events> ")); });
        Check((CulturalQuestCatalogExporter.ExportQuestScriptDefs() + CulturalQuestCatalogExporter.ExportKeyedXml("en") + CulturalQuestCatalogExporter.ExportKeyedXml("ja")).IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) < 0, "excluded content");
        watch.Stop(); Console.WriteLine("Batch 89A: " + checks + " checks passed in " + watch.ElapsedMilliseconds + " ms.");
    }
}
