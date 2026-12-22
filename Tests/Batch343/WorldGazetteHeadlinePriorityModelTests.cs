using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

public static class WorldGazetteHeadlinePriorityModelTests
{
    static int passed, failed;
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static WorldGazetteArticle A(string id, string key, string culture, int day, int impact, int urgency, int reach) { return new WorldGazetteArticle(id, key, culture, day, impact, urgency, reach); }
    static WorldGazetteHeadlinePriorityModel M(string[] dlcs, WorldGazetteArticle[] items, int window) { return new WorldGazetteHeadlinePriorityModel(dlcs, items, window); }
    static string Rehash(string payload) { using (SHA256 h = SHA256.Create()) { StringBuilder b = new StringBuilder(); foreach (byte x in h.ComputeHash(Encoding.UTF8.GetBytes(payload))) b.Append(x.ToString("x2")); return "<snapshot digest=\"" + b + "\">" + payload + "</snapshot>"; } }
    public static int Main()
    {
        string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        string[] templates = { "Starmound: Remember the event: {0}", "Irontree: The community faces {0}", "Forge: Respond to {0}", "Whitecrown: A formal account of {0}", "Tidering: Connections shaped by {0}", "Skymark: New horizons after {0}" };
        for (int i = 0; i < cultures.Length; i++) { Check(WorldGazetteHeadlinePriorityModel.TemplateFor(cultures[i]) == templates[i], "template " + i); Check(A("a", "e", cultures[i], 0, 0, 0, 0).Template == templates[i], "article template " + i); }
        for (int mask = 0; mask < 16; mask++) { List<string> d = new List<string>(); string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" }; for (int j = 0; j < 4; j++) if ((mask & (1 << j)) != 0) d.Add(all[j]); WorldGazetteHeadlinePriorityModel x = M(d.ToArray(), new WorldGazetteArticle[0], 0); Check(x.Dlcs.Count == d.Count, "dlc count " + mask); Check(WorldGazetteHeadlinePriorityModel.FromXml(x.ToXml()).ToXml() == x.ToXml(), "empty roundtrip " + mask); }
        Check(A("a", "e", cultures[0], 0, 10, 10, 10).Score == 100, "max score");
        Check(A("a", "e", cultures[0], Int32.MaxValue, 1, 2, 3).Score == 17, "weighted score");
        WorldGazetteArticle[] items = { A("z", "e", cultures[0], 10, 10, 0, 0), A("a", "e", cultures[0], 8, 9, 0, 0), A("b", "e", cultures[0], 7, 8, 0, 0), A("c", "e", cultures[1], 10, 7, 0, 0), A("d", "other", cultures[0], 10, 6, 0, 0) };
        WorldGazetteHeadlinePriorityModel m = M(new string[] { "Royalty", "Biotech" }, items, 2);
        Check(m.Dlcs[0] == "Biotech" && m.Dlcs[1] == "Royalty", "sorted dlc");
        Check(m.SelectHeadlines().Count == 4, "inclusive window");
        Check(m.SelectHeadlines()[0].Id == "z" && m.SelectHeadlines()[1].Id == "b", "selection order");
        WorldGazetteHeadlinePriorityModel tie = M(new string[0], new WorldGazetteArticle[] { A("b", "b", cultures[0], 1, 1, 1, 1), A("a", "a", cultures[0], 1, 1, 1, 1), A("c", "c", cultures[0], 2, 1, 1, 1) }, 0);
        Check(tie.Articles[0].Id == "c" && tie.Articles[1].Id == "a" && tie.Articles[2].Id == "b", "tie sorting");
        Check(M(new string[0], new WorldGazetteArticle[] { A("a", "e", cultures[0], 0, 1, 0, 0), A("b", "e", cultures[0], Int32.MaxValue, 0, 0, 0) }, 3650).SelectHeadlines().Count == 2, "day overflow");
        string xml = m.ToXml(); Check(WorldGazetteHeadlinePriorityModel.FromXml(xml).ToXml() == xml, "full xml roundtrip"); Check(WorldGazetteHeadlinePriorityModel.FromXml(xml).Digest() == m.Digest(), "digest roundtrip");
        Reject(delegate { M(null, items, 0); }, "null dlcs"); Reject(delegate { M(new string[0], null, 0); }, "null items");
        Reject(delegate { M(new string[0], items, -1); }, "window negative"); Reject(delegate { M(new string[0], items, 3651); }, "window high"); Check(M(new string[0], items, 3650).DuplicateWindowDays == 3650, "window max");
        Reject(delegate { M(new string[] { "Anomaly" }, items, 0); }, "excluded dlc"); Reject(delegate { M(new string[] { "royalty" }, items, 0); }, "unknown dlc"); Reject(delegate { M(new string[] { "Royalty", "Royalty" }, items, 0); }, "duplicate dlc"); Reject(delegate { M(new string[0], new WorldGazetteArticle[] { null }, 0); }, "null article"); Reject(delegate { M(new string[0], new WorldGazetteArticle[] { items[0], items[0] }, 0); }, "duplicate id");
        string[] bad = { "", " a", "a ", "a/b", "a b", new string('x', 129) }; foreach (string s in bad) { string v = s; Reject(delegate { A(v, "e", cultures[0], 0, 0, 0, 0); }, "bad id"); Reject(delegate { A("a", v, cultures[0], 0, 0, 0, 0); }, "bad event"); }
        Check(A(new string('x', 128), "a-_.0", cultures[0], 0, 0, 0, 0).Id.Length == 128, "token max");
        Reject(delegate { A(null, "e", cultures[0], 0, 0, 0, 0); }, "null id"); Reject(delegate { A("a", null, cultures[0], 0, 0, 0, 0); }, "null event"); Reject(delegate { A("a", "e", null, 0, 0, 0, 0); }, "null culture"); Reject(delegate { A("a", "e", "Unknown", 0, 0, 0, 0); }, "bad culture");
        Reject(delegate { A("a", "e", cultures[0], -1, 0, 0, 0); }, "negative day");
        for (int i = 0; i < 3; i++) { int field = i; foreach (int n in new int[] { -1, 11 }) { int value = n; Reject(delegate { A("a", "e", cultures[0], 0, field == 0 ? value : 0, field == 1 ? value : 0, field == 2 ? value : 0); }, "range " + field + ":" + value); } }
        Reject(delegate { WorldGazetteHeadlinePriorityModel.FromXml(null); }, "null xml"); Reject(delegate { WorldGazetteHeadlinePriorityModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'bad'>]>" + xml); }, "DTD"); Reject(delegate { WorldGazetteHeadlinePriorityModel.FromXml(xml.Replace("digest=\"", "digest=\"0")); }, "digest");
        string payload = xml.Substring(xml.IndexOf("<gazette")); payload = payload.Substring(0, payload.Length - "</snapshot>".Length);
        string[] mutations = { payload.Replace("window=\"2\"", "window=\"-1\""), payload.Replace("window=\"2\"", "window=\"02\""), payload.Replace("window=\"2\"", "window=\"3651\""), payload.Replace("name=\"Biotech\"", "name=\"Anomaly\""), payload.Replace("culture=\"Starmound\"", "culture=\"Unknown\""), payload.Replace("impact=\"10\"", "impact=\"11\""), payload.Replace("day=\"10\"", "day=\"-1\""), payload.Replace("<gazette ", "<gazette extra=\"1\" "), payload.Replace("<article ", "<article extra=\"1\" "), payload.Replace("<dlc ", "<unknown "), payload.Replace("<article ", "<unknown "), payload.Replace("</gazette>", "<unexpected /></gazette>"), payload.Replace("event=\"e\"", "event=\"bad value\"") };
        for (int i = 0; i < mutations.Length; i++) { string changed = mutations[i]; Check(changed != payload, "mutation applied " + i); Reject(delegate { WorldGazetteHeadlinePriorityModel.FromXml(Rehash(changed)); }, "rehashed mutation " + i); }
        Console.WriteLine("passed=" + passed + " failed=" + failed); return failed == 0 ? 0 : 1;
    }
}
