using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

public static class RulePackGrammarPlaceholderAuditModelTests
{
    static int passed, failed;
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static RulePackGrammarRule R(string token, string text) { return new RulePackGrammarRule(token, text); }
    static RulePackGrammarPlaceholderAuditModel M(RulePackGrammarRule[] rules, string[] dlcs) { return new RulePackGrammarPlaceholderAuditModel(rules, dlcs); }
    static string Hash(string value) { using (SHA256 sha = SHA256.Create()) { byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value)); StringBuilder b = new StringBuilder(); foreach (byte item in bytes) b.Append(item.ToString("x2")); return b.ToString(); } }
    static void BadXml(string xml, string name) { string digest = Hash(xml); Check(digest.Length == 64, name + " rehashed"); Reject(delegate { RulePackGrammarPlaceholderAuditModel.FromXml(xml); }, name); }
    public static int Main()
    {
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++) {
            List<string> dlcs = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) dlcs.Add(names[i]);
            RulePackGrammarPlaceholderAuditModel m = M(new RulePackGrammarRule[] { R("root", "Hi [who]! & <world>"), R("who", "Lira") }, dlcs.ToArray());
            Check(m.Audit().Count == 0, "audit " + mask); Check(m.Resolve("root", 100) == "Hi Lira! & <world>", "resolve " + mask);
            string xml = m.ToXml(); RulePackGrammarPlaceholderAuditModel copy = RulePackGrammarPlaceholderAuditModel.FromXml(xml);
            Check(copy.ToXml() == xml, "xml exact " + mask); Check(copy.Digest() == m.Digest() && m.Digest() == Hash(xml), "digest " + mask); Check(copy.Dlcs.Count == dlcs.Count, "dlc count " + mask);
        }
        RulePackGrammarPlaceholderAuditModel chain = M(new RulePackGrammarRule[] { R("z", "[a][a]"), R("a", "x") }, new string[0]);
        Check(chain.Rules[0].Token == "a", "sorted rules"); Check(chain.Resolve("z", 2) == "xx", "limit exact");
        Reject(delegate { chain.Resolve("z", 1); }, "limit exceeded"); Reject(delegate { chain.Resolve("z", 0); }, "zero limit"); Reject(delegate { chain.Resolve("z", 1000001); }, "max limit"); Check(chain.Resolve("z", 1000000) == "xx", "max allowed");
        Reject(delegate { chain.Resolve("missing", 10); }, "unknown");
        RulePackGrammarPlaceholderAuditModel undefined = M(new RulePackGrammarRule[] { R("a", "[x][x][y]") }, new string[0]);
        Check(undefined.Audit().Count == 2 && undefined.Audit()[0] == "undefined:x" && undefined.Audit()[1] == "undefined:y", "undefined sorted deduplicated"); Reject(delegate { undefined.Resolve("a", 10); }, "undefined resolve");
        RulePackGrammarPlaceholderAuditModel cycle = M(new RulePackGrammarRule[] { R("a", "[b]"), R("b", "[a]") }, new string[0]);
        Check(cycle.Audit().Count == 1 && cycle.Audit()[0] == "cycle:a", "cycle"); Reject(delegate { cycle.Resolve("a", 10); }, "cycle resolve");
        Check(M(new RulePackGrammarRule[] { R("_A9", "x") }, new string[0]).Resolve("_A9", 1) == "x", "valid token");
        Check(R(new string('a', 128), new string('x', 65536)).Text.Length == 65536, "length boundaries");
        Reject(delegate { R(new string('a', 129), "x"); }, "long token"); Reject(delegate { R("a", new string('x', 65537)); }, "long text");
        string[] invalidTokens = { "", "1a", "a-b", "a b", "a.b", "é" }; foreach (string t in invalidTokens) Reject(delegate { R(t, "x"); }, "invalid token " + t);
        Reject(delegate { R(null, "x"); }, "null token"); Reject(delegate { R("a", null); }, "null text"); Reject(delegate { R("a", " "); }, "blank text"); Reject(delegate { R("a", "\u0001"); }, "invalid XML char");
        string[] malformed = { "[", "]", "[]", "[1]", "[a[b]", "[a]]" }; foreach (string s in malformed) Reject(delegate { M(new RulePackGrammarRule[] { R("a", s) }, new string[0]); }, "brackets " + s);
        Reject(delegate { M(null, new string[0]); }, "null rules"); Reject(delegate { M(new RulePackGrammarRule[] { R("a", "x") }, null); }, "null dlcs"); Reject(delegate { M(new RulePackGrammarRule[0], new string[0]); }, "empty rules"); Reject(delegate { M(new RulePackGrammarRule[] { null }, new string[0]); }, "null rule"); Reject(delegate { M(new RulePackGrammarRule[] { R("a", "x"), R("a", "y") }, new string[0]); }, "duplicate rule");
        Reject(delegate { M(new RulePackGrammarRule[] { R("a", "x") }, new string[] { "Anomaly" }); }, "Anomaly"); Reject(delegate { M(new RulePackGrammarRule[] { R("a", "x") }, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc"); Reject(delegate { M(new RulePackGrammarRule[] { R("a", "x") }, new string[] { null }); }, "null dlc");
        List<RulePackGrammarRule> many = new List<RulePackGrammarRule>(); for (int i = 0; i < 1024; i++) many.Add(R("r" + i, "x")); Check(M(many.ToArray(), new string[0]).Rules.Count == 1024, "1024 rules"); many.Add(R("extra", "x")); Reject(delegate { M(many.ToArray(), new string[0]); }, "1025 rules");
        string good = M(new RulePackGrammarRule[] { R("a", "text") }, new string[] { "Royalty" }).ToXml();
        BadXml(good.Replace("version=\"1\"", "version=\"2\""), "version"); BadXml(good.Replace("<grammar ", "<grammar extra=\"x\" "), "root attribute"); BadXml(good.Replace("name=\"Royalty\"", "name=\"Anomaly\""), "xml anomaly"); BadXml(good.Replace("name=\"Royalty\"", "name=\"Royalty\" extra=\"x\""), "dlc attribute"); BadXml(good.Replace("token=\"a\"", "token=\"1bad\""), "rule token"); BadXml(good.Replace("token=\"a\"", "token=\"a\" extra=\"x\""), "rule attribute"); BadXml(good.Replace("text</rule>", "<child /></rule>"), "nested element"); BadXml(good.Replace("</grammar>", "<unexpected /></grammar>"), "unknown element"); BadXml(good.Replace("</grammar>", "<!--comment--></grammar>"), "comment"); BadXml(good.Replace("text</rule>", "[missing</rule>"), "malformed reference");
        BadXml("<!DOCTYPE grammar [<!ENTITY x 'bad'>]>" + good, "DTD"); Reject(delegate { RulePackGrammarPlaceholderAuditModel.FromXml(null); }, "null xml"); Reject(delegate { RulePackGrammarPlaceholderAuditModel.FromXml(new string(' ', 2000001) + "x"); }, "oversized xml");
        Console.WriteLine("Passed: " + passed + "; failed: " + failed); return failed == 0 ? 0 : 1;
    }
}
