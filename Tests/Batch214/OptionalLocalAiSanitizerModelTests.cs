using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

public static class OptionalLocalAiSanitizerModelTests
{
    private static int passed;
    private static int failed;

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }

    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (ArgumentException) { Check(true, name); }
        catch (FormatException) { Check(true, name); }
        catch (XmlException) { Check(true, name); }
        catch (NotSupportedException) { Check(true, name); }
    }

    private static LocalAiFallback Entry(string key)
    {
        return new LocalAiFallback(key, "\u65e5\u672c\u8a9e", "Fallback English");
    }

    private static LocalAiSanitizer Model(bool enabled, int max, int timeout)
    {
        return new LocalAiSanitizer(enabled, max, timeout, new LocalAiFallback[] { Entry("b"), Entry("a") });
    }

    private static void Result(LocalAiSanitizer model, LocalAiLanguage requested, string response, LocalAiLanguage classified, long elapsed, LocalAiRejection reason, string text, string name)
    {
        LocalAiResult result = model.Evaluate("a", requested, response, classified, elapsed);
        Check(result.Rejection == reason, name + " reason");
        Check(result.Text == text, name + " text");
        Check(result.UsedFallback == (reason != LocalAiRejection.None), name + " fallback flag");
    }

    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit;
        settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument();
        doc.XmlResolver = null;
        using (StringReader input = new StringReader(xml))
        using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
        return doc;
    }

    private static string Hash(string payload)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] digest = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            StringBuilder result = new StringBuilder();
            foreach (byte b in digest) result.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return result.ToString();
        }
    }

    private static string Mutate(string original, Action<XmlDocument> edit, bool rehash)
    {
        XmlDocument doc = Parse(original);
        edit(doc);
        if (rehash) doc.DocumentElement.SetAttribute("sha256", Hash(doc.DocumentElement.FirstChild.OuterXml));
        return doc.OuterXml;
    }

    private static void XmlReject(string xml, Action<XmlDocument> edit, string name)
    {
        string changed = Mutate(xml, edit, true);
        Check(changed != xml, name + " mutation applied");
        Reject(delegate { LocalAiSanitizer.FromXml(changed); }, name + " rejected after rehash");
    }

    private static void TestEvaluation()
    {
        LocalAiSanitizer defaults = new LocalAiSanitizer(new LocalAiFallback[] { Entry("a") });
        Check(!defaults.Enabled && defaults.MaxCharacters == 500 && defaults.TimeoutMilliseconds == 3000, "defaults");
        Result(defaults, LocalAiLanguage.English, "good", LocalAiLanguage.English, 0, LocalAiRejection.Disabled, "Fallback English", "disabled");
        LocalAiSanitizer model = Model(true, 8, 100);
        Check(model.Fallbacks[0].Key == "a" && model.Fallbacks[1].Key == "b", "ordered entries");
        Reject(delegate { model.Fallbacks.Add(Entry("c")); }, "readonly list");
        Result(model, LocalAiLanguage.English, "abcd", LocalAiLanguage.English, 0, LocalAiRejection.None, "abcd", "english accepted");
        Result(model, LocalAiLanguage.Japanese, "\u65e5\u672c", LocalAiLanguage.Japanese, 99, LocalAiRejection.None, "\u65e5\u672c", "japanese accepted");
        Result(model, LocalAiLanguage.English, "12345678", LocalAiLanguage.English, 99, LocalAiRejection.None, "12345678", "max and deadline below");
        Result(model, LocalAiLanguage.English, "ok", LocalAiLanguage.English, 100, LocalAiRejection.Timeout, "Fallback English", "deadline equality");
        Result(model, LocalAiLanguage.Japanese, "ok", LocalAiLanguage.Japanese, Int64.MaxValue, LocalAiRejection.Timeout, "\u65e5\u672c\u8a9e", "deadline exceeded");
        Result(model, LocalAiLanguage.English, null, LocalAiLanguage.English, 0, LocalAiRejection.Missing, "Fallback English", "null response");
        Result(model, LocalAiLanguage.English, " \t", LocalAiLanguage.English, 0, LocalAiRejection.Missing, "Fallback English", "blank response");
        Result(model, LocalAiLanguage.English, "123456789", LocalAiLanguage.English, 0, LocalAiRejection.TooLong, "Fallback English", "too long");
        foreach (LocalAiLanguage language in new LocalAiLanguage[] { LocalAiLanguage.Unknown, LocalAiLanguage.Japanese, LocalAiLanguage.SimplifiedChinese })
            Result(model, LocalAiLanguage.English, "ok", language, 0, LocalAiRejection.UnsupportedLanguage, "Fallback English", "classification " + language);
        Result(model, LocalAiLanguage.English, "\u00e9", LocalAiLanguage.English, 0, LocalAiRejection.UnsupportedLanguage, "Fallback English", "non-ascii english");
        Result(model, LocalAiLanguage.Japanese, "\u6c49", LocalAiLanguage.Japanese, 0, LocalAiRejection.ForbiddenContent, "\u65e5\u672c\u8a9e", "forbidden character");
        Result(model, LocalAiLanguage.English, "bad\u0001", LocalAiLanguage.English, 0, LocalAiRejection.ForbiddenContent, "Fallback English", "invalid XML character");
        Result(Model(true, 20, 100), LocalAiLanguage.English, "ano" + "maly", LocalAiLanguage.English, 0, LocalAiRejection.ForbiddenContent, "Fallback English", "excluded content");
        Result(model, LocalAiLanguage.English, "A\r\nB", LocalAiLanguage.English, 0, LocalAiRejection.None, "A\nB", "newline normalization");
        Result(model, LocalAiLanguage.English, "\uff21", LocalAiLanguage.English, 0, LocalAiRejection.None, "A", "compatibility normalization");
        Result(model, LocalAiLanguage.English, null, LocalAiLanguage.Unknown, 100, LocalAiRejection.Timeout, "Fallback English", "timeout precedence");
        Result(defaults, LocalAiLanguage.English, null, LocalAiLanguage.Unknown, 3000, LocalAiRejection.Disabled, "Fallback English", "disabled precedence");
        Reject(delegate { model.Evaluate(null, LocalAiLanguage.English, "x", LocalAiLanguage.English, 0); }, "null key");
        Reject(delegate { model.Evaluate(" ", LocalAiLanguage.English, "x", LocalAiLanguage.English, 0); }, "empty key");
        Reject(delegate { model.Evaluate("missing", LocalAiLanguage.English, "x", LocalAiLanguage.English, 0); }, "unknown key");
        foreach (LocalAiLanguage language in new LocalAiLanguage[] { LocalAiLanguage.Unknown, LocalAiLanguage.SimplifiedChinese, (LocalAiLanguage)99 })
            Reject(delegate { model.Evaluate("a", language, "x", LocalAiLanguage.English, 0); }, "invalid requested " + language);
        Reject(delegate { model.Evaluate("a", LocalAiLanguage.English, "x", (LocalAiLanguage)99, 0); }, "invalid classified");
        Reject(delegate { model.Evaluate("a", LocalAiLanguage.English, "x", LocalAiLanguage.English, -1); }, "negative elapsed");
    }

    private static void TestInputs()
    {
        Reject(delegate { new LocalAiFallback(null, "ja", "en"); }, "null key");
        Reject(delegate { new LocalAiFallback("", "ja", "en"); }, "empty key");
        Reject(delegate { new LocalAiFallback(new string('x', 129), "ja", "en"); }, "long key");
        Reject(delegate { new LocalAiFallback("k", null, "en"); }, "null japanese");
        Reject(delegate { new LocalAiFallback("k", " ", "en"); }, "blank japanese");
        Reject(delegate { new LocalAiFallback("k", "ja", null); }, "null english");
        Reject(delegate { new LocalAiFallback("k", "ja", ""); }, "empty english");
        Reject(delegate { new LocalAiFallback("k", "ja", "\u00e9"); }, "non-ascii fallback");
        Reject(delegate { new LocalAiFallback("k", new string('x', 4097), "en"); }, "long fallback");
        Reject(delegate { new LocalAiFallback("ano" + "maly", "ja", "en"); }, "excluded key");
        Reject(delegate { new LocalAiFallback("k", "ja", "ANO" + "MALY"); }, "excluded fallback");
        LocalAiFallback limit = new LocalAiFallback(new string('k', 128), new string('j', 4096), new string('e', 4096));
        Check(limit.Key.Length == 128 && limit.Japanese.Length == 4096 && limit.English.Length == 4096, "fallback exact limits");
        Reject(delegate { new LocalAiSanitizer(null); }, "null list");
        Reject(delegate { new LocalAiSanitizer(new LocalAiFallback[0]); }, "empty list");
        Reject(delegate { new LocalAiSanitizer(new LocalAiFallback[] { null }); }, "null list entry");
        Reject(delegate { new LocalAiSanitizer(new LocalAiFallback[] { Entry("a"), Entry("a") }); }, "duplicate key");
        Reject(delegate { new LocalAiSanitizer(new LocalAiFallback[] { Entry("A"), Entry("\uff21") }); }, "normalized duplicate");
        foreach (int value in new int[] { Int32.MinValue, 0, 4097, Int32.MaxValue })
            Reject(delegate { Model(true, value, 1); }, "invalid max " + value);
        foreach (int value in new int[] { Int32.MinValue, 0, 60001, Int32.MaxValue })
            Reject(delegate { Model(true, 1, value); }, "invalid timeout " + value);
        Check(Model(true, 1, 1).MaxCharacters == 1, "lower boundaries");
        Check(Model(true, 4096, 60000).TimeoutMilliseconds == 60000, "upper boundaries");
        List<LocalAiFallback> many = new List<LocalAiFallback>();
        for (int i = 0; i < 1000; i++) many.Add(Entry(i.ToString(CultureInfo.InvariantCulture)));
        Check(new LocalAiSanitizer(many).Fallbacks.Count == 1000, "1000 entries accepted");
        many.Add(Entry("extra"));
        Reject(delegate { new LocalAiSanitizer(many); }, "1001 entries rejected");
    }

    private static void TestXml()
    {
        foreach (bool enabled in new bool[] { false, true })
        foreach (int max in new int[] { 1, 4096 })
        foreach (int timeout in new int[] { 1, 60000 })
        {
            LocalAiSanitizer original = Model(enabled, max, timeout);
            string xml = original.ToXml();
            LocalAiSanitizer restored = LocalAiSanitizer.FromXml(xml);
            Check(restored.ToXml() == xml, "exact xml roundtrip");
            Check(restored.IntegrityDigest == original.IntegrityDigest, "digest roundtrip");
            Check(restored.Enabled == enabled && restored.MaxCharacters == max && restored.TimeoutMilliseconds == timeout, "policy roundtrip");
            Check(restored.Fallbacks.Count == 2 && restored.Fallbacks[0].Key == "a" && restored.Fallbacks[1].Key == "b", "all entries roundtrip");
            Check(restored.Fallbacks[0].Japanese == original.Fallbacks[0].Japanese && restored.Fallbacks[0].English == original.Fallbacks[0].English && restored.Fallbacks[1].Japanese == original.Fallbacks[1].Japanese && restored.Fallbacks[1].English == original.Fallbacks[1].English, "all texts roundtrip");
        }
        string xml0 = Model(true, 500, 3000).ToXml();
        Check(Parse(xml0).DocumentElement.GetAttribute("sha256") == Hash(Parse(xml0).DocumentElement.FirstChild.OuterXml), "independent digest");
        Reject(delegate { LocalAiSanitizer.FromXml(null); }, "null XML");
        Reject(delegate { LocalAiSanitizer.FromXml(""); }, "empty XML");
        Reject(delegate { LocalAiSanitizer.FromXml(new string('x', 10000001)); }, "oversize XML");
        Reject(delegate { LocalAiSanitizer.FromXml("<broken>"); }, "malformed XML");
        Reject(delegate { LocalAiSanitizer.FromXml("<!DOCTYPE localAiSnapshot [<!ENTITY x 'bad'>]>" + xml0); }, "DTD prohibited");
        Reject(delegate { LocalAiSanitizer.FromXml(xml0.Replace("enabled=\"true\"", "enabled=\"false\"")); }, "stale digest");
        XmlReject(xml0, delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "x"); }, "root extra attribute");
        XmlReject(xml0, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("version", "2"); }, "version");
        XmlReject(xml0, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("extra", "x"); }, "policy extra attribute");
        XmlReject(xml0, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("enabled", "yes"); }, "invalid bool");
        XmlReject(xml0, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("enabled", "TRUE"); }, "noncanonical bool");
        XmlReject(xml0, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("maxCharacters", "0"); }, "max below range");
        XmlReject(xml0, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("maxCharacters", "4097"); }, "max above range");
        XmlReject(xml0, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("maxCharacters", "0500"); }, "noncanonical number");
        XmlReject(xml0, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("timeoutMilliseconds", "60001"); }, "timeout above range");
        XmlReject(xml0, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild.FirstChild).SetAttribute("key", ""); }, "empty key XML");
        XmlReject(xml0, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild.FirstChild).SetAttribute("key", "b"); }, "duplicate key XML");
        XmlReject(xml0, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild.FirstChild).SetAttribute("key", "ano" + "maly"); }, "excluded key XML");
        XmlReject(xml0, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild.FirstChild).SetAttribute("extra", "x"); }, "fallback extra attribute");
        XmlReject(xml0, delegate(XmlDocument d) { d.DocumentElement.FirstChild.FirstChild.FirstChild.InnerText = ""; }, "empty japanese XML");
        XmlReject(xml0, delegate(XmlDocument d) { d.DocumentElement.FirstChild.FirstChild.LastChild.InnerText = "ano" + "maly"; }, "excluded text XML");
        XmlReject(xml0, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild.FirstChild.FirstChild).SetAttribute("extra", "x"); }, "text extra attribute");
        XmlReject(xml0, delegate(XmlDocument d) { XmlNode p = d.DocumentElement.FirstChild; p.AppendChild(p.FirstChild); }, "entry order");
        XmlReject(xml0, delegate(XmlDocument d) { XmlNode f = d.DocumentElement.FirstChild.FirstChild; f.AppendChild(f.FirstChild); }, "language order");
        XmlReject(xml0, delegate(XmlDocument d) { XmlNode f = d.DocumentElement.FirstChild.FirstChild; f.AppendChild(d.CreateElement("extra")); }, "extra element");
        XmlReject(xml0, delegate(XmlDocument d) { XmlNode p = d.DocumentElement.FirstChild; p.AppendChild(d.CreateComment("extra")); }, "extra comment");
        XmlReject(xml0, delegate(XmlDocument d) { XmlNode f = d.DocumentElement.FirstChild.FirstChild; f.RemoveChild(f.FirstChild); }, "missing element");
        string validEdit = Mutate(xml0, delegate(XmlDocument d) { ((XmlElement)d.DocumentElement.FirstChild).SetAttribute("enabled", "false"); }, true);
        Check(!LocalAiSanitizer.FromXml(validEdit).Enabled, "valid rehashed edit accepted: digest is not authentication");
    }

    public static int Main()
    {
        try { TestEvaluation(); TestInputs(); TestXml(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Batch 214b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
