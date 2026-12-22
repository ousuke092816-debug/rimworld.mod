using System;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

internal static class Batch106ATests
{
    private static int checks;
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static void Reject(Action action, string message) { bool failed = false; try { action(); } catch (Exception) { failed = true; } Check(failed, message); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<offer ", StringComparison.Ordinal);
        int end = xml.IndexOf("</offer>", StringComparison.Ordinal) + "</offer>".Length;
        string payload = xml.Substring(start, end - start);
        using (SHA256 sha = SHA256.Create()) {
            byte[] digest = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder hex = new StringBuilder(); foreach (byte b in digest) hex.Append(b.ToString("x2"));
            int hashStart = xml.IndexOf("sha256=\"", StringComparison.Ordinal) + 8;
            return xml.Substring(0, hashStart) + hex.ToString() + xml.Substring(hashStart + 64);
        }
    }
    private static void Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        string[] cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        string[] names = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        int[] seeds = { Int32.MinValue, -1, 0, 1, 2, 3, 17, Int32.MaxValue };
        bool[] seen = new bool[8];
        for (int c = 0; c < cultures.Length; c++) {
            Check(RimWorld17QuestRewardInjectorModel.JapaneseCultureName(cultures[c]) == names[c], "culture name");
            for (int tier = 0; tier < 4; tier++) for (int mask = 0; mask < 16; mask++) foreach (int seed in seeds) {
                QuestRewardOffer offer = RimWorld17QuestRewardInjectorModel.Generate(cultures[c], (QuestRewardTier)tier, (QuestRewardDlc)mask, seed);
                Check(offer.Count == 3, "choice count");
                Check(offer.Budget == RimWorld17QuestRewardInjectorModel.BudgetFor((QuestRewardTier)tier), "tier budget");
                for (int i = 0; i < offer.Count; i++) {
                    QuestRewardBundle bundle = offer.BundleAt(i);
                    Check(bundle.Count == 2 && bundle.TotalValue == offer.Budget, "budget and count");
                    for (int j = 0; j < bundle.Count; j++) {
                        QuestRewardItem item = bundle.ItemAt(j); seen[(int)item.Kind] = true;
                        Check(item.Value > 0 && item.Value <= offer.Budget, "item value");
                        QuestRewardDlc required = RimWorld17QuestRewardInjectorModel.RequiredDlc(item.Kind);
                        Check((offer.Dlc & required) == required, "DLC gate");
                    }
                }
                string a = QuestRewardOfferXml.Serialize(offer);
                Check(a == QuestRewardOfferXml.Serialize(RimWorld17QuestRewardInjectorModel.Generate(cultures[c], (QuestRewardTier)tier, (QuestRewardDlc)mask, seed)), "determinism");
                if (seed == 0) Check(QuestRewardOfferXml.Serialize(QuestRewardOfferXml.Deserialize(a)) == a, "round trip");
            }
        }
        foreach (bool found in seen) Check(found, "all reward categories reachable");
        QuestRewardOffer plain = RimWorld17QuestRewardInjectorModel.Generate("forge", QuestRewardTier.Early, QuestRewardDlc.None, 0);
        Check(plain.BundleAt(0).ItemAt(0).Kind != plain.BundleAt(1).ItemAt(0).Kind, "distinct base choices");
        Check(plain.BundleAt(2).ItemAt(1).Kind != plain.BundleAt(0).ItemAt(1).Kind, "distinct third base choice");
        string xml = QuestRewardOfferXml.Serialize(plain);
        Reject(delegate { QuestRewardOfferXml.Deserialize(xml.Replace("value=\"240\"", "value=\"999\"")); }, "tamper");
        Reject(delegate { QuestRewardOfferXml.Deserialize(Rehash(xml.Replace("value=\"240\"", "value=\"999\""))); }, "rehashed tamper");
        Reject(delegate { QuestRewardOfferXml.Deserialize(xml.Replace("sha256=\"", "sha256=\"0")); }, "digest");
        Reject(delegate { QuestRewardOfferXml.Deserialize(xml.Replace("<bundle>", "<bundle extra=\"x\">")); }, "unknown attribute");
        Reject(delegate { QuestRewardOfferXml.Deserialize(" " + xml); }, "noncanonical whitespace");
        Reject(delegate { QuestRewardOfferXml.Deserialize("<!DOCTYPE x [<!ENTITY e SYSTEM 'file:///nonexistent'>]>" + xml); }, "DTD");
        Reject(delegate { QuestRewardOfferXml.Deserialize(new string(' ', 16385)); }, "size bound");
        Reject(delegate { QuestRewardOfferXml.Deserialize(xml.Replace("dlc=\"0\"", "dlc=\"16\"")); }, "unknown DLC");
        Reject(delegate { RimWorld17QuestRewardInjectorModel.Generate("other", QuestRewardTier.Early, QuestRewardDlc.None, 0); }, "culture");
        Reject(delegate { RimWorld17QuestRewardInjectorModel.Generate("forge", (QuestRewardTier)4, QuestRewardDlc.None, 0); }, "tier");
        Reject(delegate { RimWorld17QuestRewardInjectorModel.Generate("forge", QuestRewardTier.Early, (QuestRewardDlc)(-1), 0); }, "mask");
        Reject(delegate { RimWorld17QuestRewardInjectorModel.RequiredDlc((QuestRewardKind)99); }, "kind");
        watch.Stop(); Console.WriteLine("Batch 106A: {0} checks passed in {1} ms", checks, watch.ElapsedMilliseconds);
        if (watch.ElapsedMilliseconds >= 400) throw new Exception("Test file exceeded 400 ms");
    }
}
