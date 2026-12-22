using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

internal static class ArtAndTaleRulePackGrammarModelTests
{
    private static int passed;
    private static int failed;
    private static void Check(bool value, string name)
    {
        if (value) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (System.Xml.XmlException) { Check(true, name); }
    }
    private static ArtAndTaleRulePackGrammarModel Make(string culture, string kind, string lang, string subject, int variant, IEnumerable<string> dlcs)
    {
        return new ArtAndTaleRulePackGrammarModel(culture, kind, lang, subject, variant, dlcs);
    }
    private static string Rehash(string payload)
    {
        using (SHA256 sha = SHA256.Create())
        {
            StringBuilder b = new StringBuilder();
            foreach (byte x in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) b.Append(x.ToString("x2"));
            return "<Snapshot digest=\"" + b.ToString() + "\">" + payload + "</Snapshot>";
        }
    }
    private static int Main()
    {
        string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        string[] names = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        string[] motifs = { "石に刻まれた記憶", "根を伸ばす生命", "火と槌の技", "雪を越える誓い", "巡る潮の絆", "空を目指す道" };
        string[] kinds = { "Sculpture", "MasterworkInscription", "Monument" };
        string[] enForms = { "sculpture", "masterwork inscription", "monument" };
        string[] jaForms = { "彫刻", "傑作の銘文", "記念碑" };
        string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int c = 0; c < 6; c++) for (int k = 0; k < 3; k++) for (int l = 0; l < 2; l++) for (int v = 0; v < 2; v++) for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlcs = new List<string>();
            for (int d = 3; d >= 0; d--) if ((mask & (1 << d)) != 0) dlcs.Add(all[d]);
            string subject = "A & B \"記憶\"";
            ArtAndTaleRulePackGrammarModel m = Make(cultures[c], kinds[k], l == 0 ? "en" : "ja", subject, v, dlcs);
            string expected = l == 0 ? (v == 0 ? "The " + cultures[c] + " " + enForms[k] + " remembers " + subject + "." : "In " + cultures[c] + ", this " + enForms[k] + " honors " + subject + ".") : (v == 0 ? names[c] + "の" + jaForms[k] + "は、" + subject + "と" + motifs[c] + "を伝える。" : subject + "を偲び、" + names[c] + "の" + jaForms[k] + "に" + motifs[c] + "を刻む。");
            Check(m.Generate() == expected, "generated text");
            string xml = m.ToXml();
            ArtAndTaleRulePackGrammarModel copy = ArtAndTaleRulePackGrammarModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Generate() == expected && copy.Subject == subject && copy.Culture == cultures[c] && copy.Kind == kinds[k] && copy.Language == (l == 0 ? "en" : "ja") && copy.Variant == v, "round trip");
            int pos = 0;
            for (int d = 0; d < 4; d++) if ((mask & (1 << d)) != 0) { Check(copy.Dlcs[pos] == all[d], "DLC order"); pos++; }
            Check(copy.Dlcs.Count == pos, "DLC count");
        }
        string[] none = new string[0];
        Reject(delegate { Make(null, kinds[0], "en", "x", 0, none); }, "null culture");
        Reject(delegate { Make("starmound", kinds[0], "en", "x", 0, none); }, "culture case");
        Reject(delegate { Make(cultures[0], "", "en", "x", 0, none); }, "kind");
        Reject(delegate { Make(cultures[0], kinds[0], "EN", "x", 0, none); }, "language");
        foreach (string s in new string[] { null, "", " ", " x", "x ", "[", "]", "{", "}", "<", ">", "\u0001" })
        {
            string subject = s;
            Reject(delegate { Make(cultures[0], kinds[0], "en", subject, 0, none); }, "subject");
        }
        foreach (int n in new int[] { -1, 2, Int32.MinValue, Int32.MaxValue })
        {
            int variant = n;
            Reject(delegate { Make(cultures[0], kinds[0], "en", "x", variant, none); }, "variant");
        }
        Reject(delegate { Make(cultures[0], kinds[0], "en", "x", 0, null); }, "null DLC list");
        Reject(delegate { Make(cultures[0], kinds[0], "en", "x", 0, new string[] { null }); }, "null DLC");
        Reject(delegate { Make(cultures[0], kinds[0], "en", "x", 0, new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject(delegate { Make(cultures[0], kinds[0], "en", "x", 0, new string[] { "Anomaly" }); }, "excluded DLC");
        Reject(delegate { Make(cultures[0], kinds[0], "en", "x", 0, new string[] { "royalty" }); }, "DLC case");
        Check(ArtAndTaleRulePackGrammarModel.CountUnexpandedPlaceholders("[]{}<>") == 6, "placeholder count");
        Reject(delegate { ArtAndTaleRulePackGrammarModel.CountUnexpandedPlaceholders(null); }, "null placeholder text");
        string good = Make(cultures[0], kinds[0], "en", "x", 0, none).ToXml();
        Reject(delegate { ArtAndTaleRulePackGrammarModel.FromXml(null); }, "null XML");
        Reject(delegate { ArtAndTaleRulePackGrammarModel.FromXml(good.Replace(">x</Subject>", ">y</Subject>")); }, "tamper");
        Reject(delegate { ArtAndTaleRulePackGrammarModel.FromXml(good.Replace("digest=\"", "digest=\"0")); }, "digest tamper");
        Reject(delegate { ArtAndTaleRulePackGrammarModel.FromXml("<!DOCTYPE Snapshot [<!ENTITY x 'bad'>]>" + good); }, "DTD");
        string payload = good.Substring(good.IndexOf("<ArtAndTale", StringComparison.Ordinal));
        payload = payload.Substring(0, payload.Length - "</Snapshot>".Length);
        string[] invalid = { payload.Replace("schema=\"9\"", "schema=\"8\""), payload.Replace("variant=\"0\"", "variant=\"00\""), payload.Replace("variant=\"0\"", "variant=\"2\""), payload.Replace("<Subject>x</Subject>", "<Subject>x</Subject><Dlc>Anomaly</Dlc>"), payload.Replace("<Subject>x</Subject>", "<Subject>x</Subject><Subject>x</Subject>"), payload.Replace("<Subject>x</Subject>", "<Unknown>x</Unknown>"), payload.Replace("<Subject>x</Subject>", "<Subject>[x]</Subject>"), payload.Replace("culture=\"Starmound\"", "culture=\"Unknown\"") };
        foreach (string bad in invalid) { string snapshot = Rehash(bad); Reject(delegate { ArtAndTaleRulePackGrammarModel.FromXml(snapshot); }, "rehashed invalid payload"); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
