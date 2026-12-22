using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

internal static class DynamicTooltipFormattingAndOverflowModelTests
{
    private static int passed, failed;
    private static void Check(bool condition, string name)
    {
        if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        try { action(); Check(false, name); }
        catch (Exception e) { Check(e is ArgumentException || e is FormatException || e is System.Xml.XmlException || e is OverflowException || e is NotSupportedException, name + " exception " + e.GetType().Name); }
    }
    private static DynamicTooltipFormattingAndOverflowModel Make(string text, double scale, double width, double height, double padding, double half, double full, double line, IEnumerable<string> dlcs)
    { return new DynamicTooltipFormattingAndOverflowModel(text, scale, width, height, padding, half, full, line, dlcs); }
    private static DynamicTooltipFormattingAndOverflowModel Basic(string text)
    { return Make(text, 1, 4, 4, 0, 1, 2, 1, new string[0]); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<tooltip", StringComparison.Ordinal);
        int end = xml.IndexOf("</snapshot>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder b = new StringBuilder();
        foreach (byte value in hash) b.Append(value.ToString("x2"));
        return "<snapshot digest=\"" + b + "\">" + payload + "</snapshot>";
    }
    private static void MainTests()
    {
        TooltipLayout l = Basic("abcd").Calculate();
        Check(l.Lines.Count == 1 && l.Lines[0] == "abcd", "exact width");
        Check(l.AvailableWidth == 4 && l.AvailableHeight == 4 && l.RequiredHeight == 1, "dimensions");
        Check(!l.HorizontalOverflow && !l.VerticalOverflow && l.IsClipSafe, "safe");
        l = Basic("abcde").Calculate();
        Check(l.Lines.Count == 2 && l.Lines[0] == "abcd" && l.Lines[1] == "e", "wrap");
        l = Basic("a\n\nb\n").Calculate();
        Check(l.Lines.Count == 4 && l.Lines[0] == "a" && l.Lines[1] == "" && l.Lines[2] == "b" && l.Lines[3] == "", "newlines");
        Check(!l.VerticalOverflow && l.IsClipSafe, "height exact");
        l = Basic("a\n\nb\n\n").Calculate();
        Check(l.VerticalOverflow && !l.IsClipSafe, "height overflow");
        l = Make("\u661fA\uff71B", 1, 3, 5, 0, 1, 2, 1, new string[0]).Calculate();
        Check(l.Lines.Count == 2 && l.Lines[0] == "\u661fA" && l.Lines[1] == "\uff71B", "wide half width");
        l = Make("\u661f", 1, 1, 2, 0, 1, 2, 1, new string[0]).Calculate();
        Check(l.HorizontalOverflow && !l.VerticalOverflow && !l.IsClipSafe, "horizontal overflow");
        l = Make("abc", 1.5, 5, 5, 1, 1, 2, 2, new string[0]).Calculate();
        Check(l.Lines.Count == 2 && l.Lines[0] == "ab" && l.RequiredHeight == 6 && l.AvailableHeight == 3 && l.VerticalOverflow, "scale padding");
        Reject(delegate { l.Lines.Add("x"); }, "lines immutable");
        string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> names = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) names.Add(all[i]);
            DynamicTooltipFormattingAndOverflowModel m = Make("A & <\u661f>\nB", 1.75, 12, 13, 1, 1.25, 2.5, 3, names);
            string xml = m.ToXml();
            DynamicTooltipFormattingAndOverflowModel copy = DynamicTooltipFormattingAndOverflowModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Digest() == m.Digest(), "roundtrip " + mask);
            Check(copy.Text == m.Text && copy.Scale == m.Scale && copy.Width == m.Width && copy.Height == m.Height && copy.Padding == m.Padding && copy.HalfWidth == m.HalfWidth && copy.FullWidth == m.FullWidth && copy.LineHeight == m.LineHeight, "fields " + mask);
            Check(copy.Dlcs.Count == names.Count && String.Join(",", copy.Dlcs) == String.Join(",", m.Dlcs), "dlcs " + mask);
            Check(copy.Calculate().RequiredHeight == m.Calculate().RequiredHeight && String.Join("|", copy.Calculate().Lines) == String.Join("|", m.Calculate().Lines), "layout " + mask);
        }
        DynamicTooltipFormattingAndOverflowModel sorted = Make("x", 1, 4, 4, 0, 1, 1, 1, all);
        Check(String.Join(",", sorted.Dlcs) == "Biotech,Ideology,Odyssey,Royalty", "sorted");
        Reject(delegate { sorted.Dlcs.Add("Royalty"); }, "dlcs immutable");
        Check(Basic(new string('a', 100000)).Text.Length == 100000, "text maximum");
        Reject(delegate { Basic(new string('a', 100001)); }, "text too long");
        foreach (string text in new string[] { null, "", " ", "a\rb", "a\tb", "a\0b", "\ud83d\ude00" })
        { string t = text; Reject(delegate { Basic(t); }, "invalid text"); }
        Check(Make("x", 1, 0.001, 0.001, 0, 0.001, 0.001, 0.001, new string[0]).Scale == 1, "minimums");
        Check(Make("x", 1.75, 1000000, 1000000, 100000, 100000, 100000, 100000, all).Scale == 1.75, "maximums");
        for (int field = 0; field < 7; field++)
        {
            foreach (double value in new double[] { Double.NaN, Double.PositiveInfinity, Double.NegativeInfinity, -1, 1000001 })
            {
                double[] a = { 1, 10, 10, 0, 1, 1, 1 }; a[field] = value;
                Reject(delegate { Make("x", a[0], a[1], a[2], a[3], a[4], a[5], a[6], new string[0]); }, "numeric invalid " + field);
            }
        }
        Reject(delegate { Make("x", 0.999, 10, 10, 0, 1, 1, 1, all); }, "scale below");
        Reject(delegate { Make("x", 1.751, 10, 10, 0, 1, 1, 1, all); }, "scale above");
        Reject(delegate { Make("x", 1, 2, 4, 1, 1, 1, 1, all); }, "width padding equality");
        Reject(delegate { Make("x", 1, 4, 2, 1, 1, 1, 1, all); }, "height padding equality");
        Reject(delegate { Make("x", 1, 4, 4, 0, 1, 1, 1, null); }, "null dlcs");
        foreach (string name in new string[] { "Anomaly", "royalty", "", null, "Other" })
        { string n = name; Reject(delegate { Make("x", 1, 4, 4, 0, 1, 1, 1, new string[] { n }); }, "unsupported dlc"); }
        Reject(delegate { Make("x", 1, 4, 4, 0, 1, 1, 1, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        string original = Basic("abc").ToXml();
        Reject(delegate { DynamicTooltipFormattingAndOverflowModel.FromXml(null); }, "null xml");
        Reject(delegate { DynamicTooltipFormattingAndOverflowModel.FromXml(original.Replace("abc", "abd")); }, "tampered text");
        Reject(delegate { DynamicTooltipFormattingAndOverflowModel.FromXml(original.Replace("width=\"4\"", "width=\"5\"")); }, "tampered width");
        Reject(delegate { DynamicTooltipFormattingAndOverflowModel.FromXml(original.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Reject(delegate { DynamicTooltipFormattingAndOverflowModel.FromXml(Rehash(original.Replace("version=\"1\"", "version=\"2\""))); }, "rehashed invalid version");
        Reject(delegate { DynamicTooltipFormattingAndOverflowModel.FromXml(Rehash(original.Replace("<dlcs />", "<dlcs><dlc>Anomaly</dlc></dlcs>"))); }, "rehashed unsupported dlc");
        Reject(delegate { DynamicTooltipFormattingAndOverflowModel.FromXml(Rehash(original.Replace("scale=\"1\"", "scale=\"2\""))); }, "rehashed invalid scale");
        Reject(delegate { DynamicTooltipFormattingAndOverflowModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'abc'>]>" + original.Replace("abc", "&x;")); }, "DTD injection");
        Reject(delegate { DynamicTooltipFormattingAndOverflowModel.FromXml(original.Replace("<text>", "<text bad=\"1\">")); }, "unexpected attribute");
        Reject(delegate { DynamicTooltipFormattingAndOverflowModel.FromXml(original.Replace("<text>abc</text>", "<text><![CDATA[abc]]></text>")); }, "CDATA");
        string changed = Rehash(original.Replace("abc", "abd"));
        Check(DynamicTooltipFormattingAndOverflowModel.FromXml(changed).Text == "abd", "valid rehashed content accepted");
    }
    public static int Main()
    {
        try { MainTests(); } catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 && passed >= 40 ? 0 : 1;
    }
}
