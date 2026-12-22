using System;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

internal static class DiplomaticGiftTests
{
    private static int checks;
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static void Reject(Action action, string message) { bool rejected = false; try { action(); } catch (Exception) { rejected = true; } Check(rejected, message); }
    private static DiplomaticGiftAndFavorModel Create(GiftNation nation, int relation, bool war)
    { return new DiplomaticGiftAndFavorModel(nation, 1000000, 2000, new int[] { 100, 100, 100, 100, 100, 100 }, relation, war, war ? 10 : 0); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1, end = xml.LastIndexOf("</diplomaticGift>", StringComparison.Ordinal);
        byte[] bytes = Encoding.UTF8.GetBytes(xml.Substring(start, end - start));
        using (SHA256 h = SHA256.Create()) return "<diplomaticGift digest=\"" + BitConverter.ToString(h.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant() + "\">" + xml.Substring(start);
    }
    private static void Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        for (int n = 0; n < 6; n++)
        {
            DiplomaticGiftAndFavorModel m = Create((GiftNation)n, -100, false);
            for (int c = 1; c <= 6; c++) Check(m.PreferencePercent((GiftCategory)c) == (c - 1 == n ? 150 : c - 1 == (n + 1) % 6 ? 0 : 100), "preference matrix");
            GiftCategory preferred = (GiftCategory)(n + 1), forbidden = (GiftCategory)((n + 1) % 6 + 1);
            string before = m.StateDigest;
            Reject(delegate { m.Give("bad", 0, forbidden, 1); }, "forbidden"); Check(before == m.StateDigest, "rejection is atomic");
            DiplomaticGiftReceipt r = m.Give("gift", 0, preferred, 10);
            Check(r.WeightedValue == 1500 && r.RelationChange == 12, "preference valuation and first tier");
            Check(m.PlayerItems(preferred) == 90 && m.NationItems(preferred) == 10, "item conservation");
            Check(Object.ReferenceEquals(r, m.Give("gift", 0, preferred, 10)), "idempotent gift");
            Reject(delegate { m.Give("gift", 0, preferred, 11); }, "cause conflict");
            string xml = DiplomaticGiftFavorXmlCodec.Serialize(m);
            DiplomaticGiftAndFavorModel restored = DiplomaticGiftFavorXmlCodec.Deserialize(xml);
            Check(restored.StateDigest == m.StateDigest && DiplomaticGiftFavorXmlCodec.Serialize(restored) == xml, "replay roundtrip");
            restored.Give("next", 15, GiftCategory.Silver, 100);
            m.Give("next", 15, GiftCategory.Silver, 100);
            Check(restored.StateDigest == m.StateDigest, "replay continuation");
        }
        DiplomaticGiftAndFavorModel whole = Create(GiftNation.Forge, -100, false), split = Create(GiftNation.Forge, -100, false);
        whole.Give("whole", 0, GiftCategory.Silver, 10000);
        for (int i = 0; i < 100; i++) split.Give("s" + i, 0, GiftCategory.Silver, 100);
        Check(whole.Relation == -80 && split.Relation == whole.Relation, "per quadrum cap and split resistance");
        Check(whole.PlayerSilver + whole.NationSilver == 1002000, "silver conservation");
        whole.Give("reset", 15, GiftCategory.Silver, 100); Check(whole.Relation == -79, "quadrum reset");
        Reject(delegate { whole.Give("past", 14, GiftCategory.Silver, 1); }, "day regression");
        DiplomaticGiftAndFavorModel clamped = Create(GiftNation.Forge, 99, false);
        Check(clamped.Give("clamp", 0, GiftCategory.Silver, 1000).RelationChange == 1 && clamped.Relation == 100, "relation clamp");
        DiplomaticGiftAndFavorModel war = Create(GiftNation.Starmound, -50, true);
        Check(war.QuoteReparation(20, 2) == 1800, "reparation formula");
        Check(war.QuoteReparation(21, 2) > war.QuoteReparation(20, 2), "duration scaling");
        Check(war.QuoteReparation(20, 3) > war.QuoteReparation(20, 2), "occupation scaling");
        Check(Create(GiftNation.Starmound, -51, true).QuoteReparation(20, 2) > war.QuoteReparation(20, 2), "deficit scaling");
        Reject(delegate { war.Give("warGift", 20, GiftCategory.Silver, 100); }, "war gift blocked");
        DiplomaticGiftReceipt rep = war.PayReparation("peace", 20, 2);
        Check(rep.SilverTransferred == 1800 && war.State == GiftDiplomaticState.Ceasefire && war.PlayerSilver == 998200 && war.NationSilver == 3800, "peace and conservation");
        Check(Object.ReferenceEquals(rep, war.PayReparation("peace", 20, 2)), "reparation retry");
        Reject(delegate { war.PayReparation("peace", 20, 3); }, "reparation conflict");
        Reject(delegate { war.PayReparation("other", 20, 2); }, "double reparation");
        DiplomaticGiftAndFavorModel poor = new DiplomaticGiftAndFavorModel(GiftNation.Forge, 0, 0, new int[6], -100, true, 0);
        string poorBefore = poor.StateDigest; Reject(delegate { poor.PayReparation("no", 1, 0); }, "insufficient reparation"); Check(poor.StateDigest == poorBefore, "insufficient atomic");
        string saved = DiplomaticGiftFavorXmlCodec.Serialize(war);
        Check(DiplomaticGiftFavorXmlCodec.Deserialize(saved).StateDigest == war.StateDigest, "war replay");
        Reject(delegate { DiplomaticGiftFavorXmlCodec.Deserialize(saved.Replace("silver=\"1800\"", "silver=\"1801\"")); }, "digest tamper");
        Reject(delegate { DiplomaticGiftFavorXmlCodec.Deserialize(Rehash(saved.Replace("silver=\"1800\"", "silver=\"1801\""))); }, "rehashed semantic tamper");
        Reject(delegate { DiplomaticGiftFavorXmlCodec.Deserialize("<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///x'>]>" + saved); }, "DTD prohibited");
        Reject(delegate { DiplomaticGiftFavorXmlCodec.Deserialize(saved.Replace("<current ", "<current extra=\"1\" ")); }, "unknown attribute");
        Reject(delegate { DiplomaticGiftFavorXmlCodec.Deserialize(saved.Replace("<ledger>", "<ledger><!--x-->")); }, "unknown node");
        Reject(delegate { new DiplomaticGiftAndFavorModel((GiftNation)6, 0, 0, new int[6], 0, false, 0); }, "invalid nation");
        Reject(delegate { mInvalid(); }, "invalid category");
        timer.Stop(); Console.WriteLine("Batch 75A: " + checks + " checks passed in " + timer.ElapsedMilliseconds + " ms");
    }
    private static void mInvalid() { Create(GiftNation.Forge, 0, false).Give("bad", 0, (GiftCategory)99, 1); }
}
