using System;
using System.Text;
using System.Security.Cryptography;
using Inheritance.World;

public static class CulturalDiplomacyTreatyLedgerModelTests
{
    static int passed, failed;
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static string Rehash(string xml)
    {
        int start = xml.IndexOf("<ledger", StringComparison.Ordinal);
        int end = xml.IndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        using (SHA256 sha = SHA256.Create())
        {
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder b = new StringBuilder();
            foreach (byte x in hash) b.Append(x.ToString("x2"));
            return "<snapshot digest=\"" + b.ToString() + "\">" + payload + "</snapshot>";
        }
    }
    static void BadXml(string xml, string name) { Reject(delegate { CulturalDiplomacyTreatyLedgerModel.FromXml(xml); }, name); }
    public static int Main()
    {
        string[] names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        string[] packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            System.Collections.Generic.List<string> enabled = new System.Collections.Generic.List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) enabled.Add(packs[i]);
            CulturalDiplomacyTreatyLedgerModel m = new CulturalDiplomacyTreatyLedgerModel(enabled);
            Check(m.Dlc.Count == enabled.Count, "DLC count");
            Check(CulturalDiplomacyTreatyLedgerModel.FromXml(m.ToXml()).ToXml() == m.ToXml(), "empty roundtrip");
        }
        Reject(delegate { new CulturalDiplomacyTreatyLedgerModel(null); }, "null DLC list");
        Reject(delegate { new CulturalDiplomacyTreatyLedgerModel(new string[] { null }); }, "null DLC");
        Reject(delegate { new CulturalDiplomacyTreatyLedgerModel(new string[] { "Anomaly" }); }, "excluded DLC");
        Reject(delegate { new CulturalDiplomacyTreatyLedgerModel(new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject(delegate { new CulturalDiplomacyTreatyLedgerModel(new string[] { "royalty" }); }, "DLC case");
        for (int a = 0; a < names.Length; a++) for (int b = a + 1; b < names.Length; b++) for (int k = 0; k < 4; k++)
        {
            CulturalDiplomacyTreatyLedgerModel empty = new CulturalDiplomacyTreatyLedgerModel(packs);
            CulturalTreatyKind kind = (CulturalTreatyKind)k;
            CulturalDiplomacyTreatyLedgerModel signed = empty.Sign(names[b], names[a], kind, 0, 2);
            CulturalTreatyRecord t = signed.Treaties[0];
            Check(empty.Treaties.Count == 0 && signed.Day == 0, "immutable sign");
            Check(String.CompareOrdinal(t.First, t.Second) < 0 && t.Kind == kind, "canonical pair");
            Check(t.IsActiveOn(0) && t.IsActiveOn(1) && !t.IsActiveOn(2), "exclusive end");
            CulturalDiplomacyTreatyLedgerModel renewed = signed.Renew(names[a], names[b], kind, 1, 3);
            Check(renewed.Treaties[0].StartDay == 0 && renewed.Treaties[0].EndDay == 3 && signed.Treaties[0].EndDay == 2, "renew");
            CulturalDiplomacyTreatyLedgerModel breached = renewed.Breach(names[b], names[a], kind, 2, names[a], 0);
            Check(breached.Treaties[0].Status == CulturalTreatyStatus.Breached && breached.Treaties[0].Violator == names[a] && breached.Treaties[0].Penalty == 0 && !breached.Treaties[0].IsActiveOn(2), "breach");
            CulturalDiplomacyTreatyLedgerModel resolved = breached.Resolve(names[a], names[b], kind, 3);
            Check(resolved.Treaties[0].Status == CulturalTreatyStatus.Resolved && resolved.Treaties[0].Violator == names[a], "resolve");
            CulturalDiplomacyTreatyLedgerModel again = resolved.Sign(names[a], names[b], kind, 3, 4);
            Check(again.Treaties.Count == 1 && again.Treaties[0].Status == CulturalTreatyStatus.Active && again.Treaties[0].Violator == null, "resign");
            string xml = again.ToXml();
            Check(CulturalDiplomacyTreatyLedgerModel.FromXml(xml).ToXml() == xml, "full roundtrip");
        }
        CulturalDiplomacyTreatyLedgerModel baseModel = new CulturalDiplomacyTreatyLedgerModel(packs);
        CulturalDiplomacyTreatyLedgerModel active = baseModel.Sign("Forge", "Irontree", CulturalTreatyKind.Trade, 1, 3);
        CulturalDiplomacyTreatyLedgerModel breach = active.Breach("Forge", "Irontree", CulturalTreatyKind.Trade, 2, "Forge", 5);
        Reject(delegate { baseModel.Sign(null, "Forge", CulturalTreatyKind.Trade, 0, 1); }, "null nation");
        Reject(delegate { baseModel.Sign("forge", "Forge", CulturalTreatyKind.Trade, 0, 1); }, "unknown nation");
        Reject(delegate { baseModel.Sign("Forge", "Forge", CulturalTreatyKind.Trade, 0, 1); }, "same nation");
        Reject(delegate { baseModel.Sign("Forge", "Irontree", (CulturalTreatyKind)4, 0, 1); }, "kind high");
        Reject(delegate { baseModel.Sign("Forge", "Irontree", (CulturalTreatyKind)(-1), 0, 1); }, "kind low");
        Reject(delegate { baseModel.Sign("Forge", "Irontree", CulturalTreatyKind.Trade, -1, 1); }, "negative day");
        Reject(delegate { baseModel.Sign("Forge", "Irontree", CulturalTreatyKind.Trade, 0, 0); }, "zero duration");
        Reject(delegate { active.Sign("Forge", "Irontree", CulturalTreatyKind.Trade, 1, 4); }, "duplicate active");
        Reject(delegate { active.Sign("Forge", "Irontree", CulturalTreatyKind.Trade, 0, 4); }, "time reversal");
        Reject(delegate { active.Renew("Forge", "Irontree", CulturalTreatyKind.Trade, 1, 3); }, "renew same end");
        Reject(delegate { active.Renew("Forge", "Irontree", CulturalTreatyKind.Trade, 3, 4); }, "renew expired");
        Reject(delegate { baseModel.Renew("Forge", "Irontree", CulturalTreatyKind.Trade, 0, 4); }, "renew missing");
        Reject(delegate { active.Breach("Forge", "Irontree", CulturalTreatyKind.Trade, 1, "Skymark", 0); }, "nonparty");
        Reject(delegate { active.Breach("Forge", "Irontree", CulturalTreatyKind.Trade, 1, "Forge", -1); }, "negative penalty");
        Reject(delegate { active.Breach("Forge", "Irontree", CulturalTreatyKind.Trade, 3, "Forge", 0); }, "breach expired");
        Reject(delegate { active.Resolve("Forge", "Irontree", CulturalTreatyKind.Trade, 1); }, "resolve active");
        Reject(delegate { breach.Sign("Forge", "Irontree", CulturalTreatyKind.Trade, 3, 4); }, "unresolved breach");
        Reject(delegate { active.Treaties[0].IsActiveOn(-1); }, "negative query");
        Check(active.Sign("Forge", "Irontree", CulturalTreatyKind.Trade, 3, 4).Treaties[0].StartDay == 3, "sign expired");
        Check(baseModel.Sign("Forge", "Irontree", CulturalTreatyKind.Alliance, Int32.MaxValue - 1, Int32.MaxValue).Treaties[0].IsActiveOn(Int32.MaxValue - 1), "max day");
        string valid = breach.ToXml();
        BadXml(null, "null XML");
        BadXml(valid.Replace("<snapshot", "<wrong"), "root");
        BadXml(valid.Replace("digest=\"", "digest=\"0"), "digest");
        BadXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + valid, "DTD");
        string[] changes = {
            valid.Replace("version=\"1\"", "version=\"2\""),
            valid.Replace("<ledger version=", "<ledger extra=\"x\" version="),
            valid.Replace("name=\"Biotech\"", "name=\"Anomaly\""),
            valid.Replace("name=\"Biotech\"", "name=\"Royalty\""),
            valid.Replace("<dlc ", "<unknown "),
            valid.Replace("action=\"sign\"", "action=\"unknown\""),
            valid.Replace("first=\"Forge\"", "first=\"Unknown\""),
            valid.Replace("second=\"Irontree\"", "second=\"Forge\""),
            valid.Replace("kind=\"1\"", "kind=\"4\""),
            valid.Replace("day=\"1\"", "day=\"-1\""),
            valid.Replace("value=\"3\"", "value=\"1\""),
            valid.Replace("actor=\"Forge\"", "actor=\"Skymark\""),
            valid.Replace("actor=\"\"", "actor=\"Forge\""),
            valid.Replace("<event ", "<event extra=\"x\" "),
            valid.Replace("</ledger>", "<unknown /></ledger>"),
            valid.Replace("<event ", "<event><nested /></event><event ")
        };
        for (int i = 0; i < changes.Length; i++) { Check(changes[i] != valid, "mutation applied " + i); BadXml(Rehash(changes[i]), "rehash mutation " + i); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
