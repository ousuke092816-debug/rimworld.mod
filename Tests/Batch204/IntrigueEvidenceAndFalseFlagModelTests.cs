using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class IntrigueEvidenceAndFalseFlagModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Nations = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };

    private static void Check(bool condition, string label)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }
    private static void Reject<T>(Action action, string label) where T : Exception
    {
        try { action(); failed++; Console.WriteLine("FAIL: accepted " + label); }
        catch (T) { passed++; }
        catch (Exception ex) { failed++; Console.WriteLine("FAIL: " + label + " threw " + ex.GetType().Name); }
    }
    private static IntrigueEvidenceCase NewCase(string id, string accuser, string target, EvidenceBetrayalMethod method, EvidenceSign sign, IEnumerable<string> observers, int day)
    { return new IntrigueEvidenceCase(id, accuser, target, method, sign, observers, day); }
    private static IntrigueEvidenceCase BaseCase(string id)
    { return NewCase(id, "starmound", "forge", EvidenceBetrayalMethod.SecretPact, EvidenceSign.MissingEnvoy, new string[] { "skymark", "irontree" }, 5); }
    private static void Same(IntrigueEvidenceCase a, IntrigueEvidenceCase b, string label)
    {
        Check(a.Id == b.Id && a.Accuser == b.Accuser && a.Target == b.Target && a.Method == b.Method && a.Sign == b.Sign &&
            a.Stage == b.Stage && a.Investigation == b.Investigation && a.Resolution == b.Resolution &&
            a.CreatedDay == b.CreatedDay && a.RequestedDay == b.RequestedDay && a.FindingsDay == b.FindingsDay && a.ClosedDay == b.ClosedDay &&
            a.SilverCost == b.SilverCost && a.TargetGoodwillDelta == b.TargetGoodwillDelta && a.ThirdPartiesAlerted == b.ThirdPartiesAlerted &&
            a.ThirdPartyGoodwillDelta == b.ThirdPartyGoodwillDelta && a.CompensationSteel == b.CompensationSteel && a.CompensationSilver == b.CompensationSilver &&
            String.Join(",", new List<string>(a.Observers).ToArray()) == String.Join(",", new List<string>(b.Observers).ToArray()), label);
    }
    private static void RoundTrip(IntrigueEvidenceCase c)
    {
        IntrigueEvidenceSnapshot snapshot = new IntrigueEvidenceSnapshot(new IntrigueEvidenceCase[] { c });
        string xml = snapshot.ToXml();
        IntrigueEvidenceSnapshot restored = IntrigueEvidenceSnapshot.FromXml(xml);
        Check(xml == restored.ToXml() && snapshot.Digest == restored.Digest && snapshot.Digest.Length == 64, "canonical XML and digest");
        Check(restored.Cases.Count == 1, "case count");
        Same(c, restored.Cases[0], "all fields and projections round trip");
    }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf('>') + 1;
        int end = xml.LastIndexOf("</intrigueEvidence>", StringComparison.Ordinal);
        string payload = "<cases>" + xml.Substring(start, end - start) + "</cases>";
        string hash;
        using (SHA256 sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant();
        int digestStart = xml.IndexOf("sha256=\"", StringComparison.Ordinal) + 8;
        return xml.Substring(0, digestStart) + hash + xml.Substring(digestStart + 64);
    }
    private static void MutateReject(string xml, string from, string to, string label)
    {
        Check(xml.Contains(from), "mutation fixture " + label);
        string changed = Rehash(xml.Replace(from, to));
        Reject<Exception>(delegate { IntrigueEvidenceSnapshot.FromXml(changed); }, "rehashed " + label);
    }
    private static void PositiveCases()
    {
        for (int method = 0; method < 5; method++)
        for (int sign = 0; sign < 3; sign++)
        for (int investigation = 1; investigation <= 2; investigation++)
        {
            IntrigueEvidenceCase c = NewCase("case<&\"", "starmound", "forge", (EvidenceBetrayalMethod)method, (EvidenceSign)sign, new string[] { "skymark", "irontree" }, 5);
            Check(c.Stage == EvidenceCaseStage.Suspected && c.RequestedDay == -1 && c.FindingsDay == -1 && c.ClosedDay == -1 && c.SilverCost == 0 && c.TargetGoodwillDelta == 0 && !c.ThirdPartiesAlerted, "initial state");
            Check(c.Observers[0] == "irontree" && c.Observers[1] == "skymark", "observer sorting");
            RoundTrip(c);
            IntrigueEvidenceCase requested = c.RequestInvestigation((EvidenceInvestigation)investigation, 5, investigation == 1 ? 0 : 80);
            int initialDelta = investigation == 1 ? -2 : 0;
            Check(requested.Stage == EvidenceCaseStage.Requested && requested.RequestedDay == 5 && requested.SilverCost == (investigation == 1 ? 0 : 80) && requested.TargetGoodwillDelta == initialDelta && c.Stage == EvidenceCaseStage.Suspected, "request and immutability");
            RoundTrip(requested);
            IntrigueEvidenceCase falseCase = requested.RecordFindings(false, 5);
            Check(falseCase.Stage == EvidenceCaseStage.Misinformation && !falseCase.ThirdPartiesAlerted, "misinformation");
            RoundTrip(falseCase);
            IntrigueEvidenceCase corrected = falseCase.CorrectMisinformation(5);
            Check(corrected.Stage == EvidenceCaseStage.Corrected && corrected.ClosedDay == 5 && corrected.TargetGoodwillDelta == initialDelta + 8 && !corrected.ThirdPartiesAlerted, "correction");
            RoundTrip(corrected);
            IntrigueEvidenceCase confirmed = requested.RecordFindings(true, 5);
            Check(confirmed.Stage == EvidenceCaseStage.Confirmed && confirmed.ThirdPartiesAlerted && confirmed.TargetGoodwillDelta == initialDelta, "confirmed");
            RoundTrip(confirmed);
            for (int resolution = 1; resolution <= 3; resolution++)
            {
                IntrigueEvidenceCase resolved = confirmed.Resolve((EvidenceResolution)resolution, 5);
                int target = resolution == 1 ? -8 : resolution == 2 ? -18 : 4;
                int third = resolution == 1 ? 3 : resolution == 2 ? 6 : 0;
                Check(resolved.Stage == EvidenceCaseStage.Resolved && resolved.Resolution == (EvidenceResolution)resolution && resolved.ClosedDay == 5 && resolved.ThirdPartiesAlerted && resolved.TargetGoodwillDelta == initialDelta + target && resolved.ThirdPartyGoodwillDelta == third && resolved.CompensationSteel == (resolution == 1 ? 45 : 0) && resolved.CompensationSilver == (resolution == 2 ? 180 : resolution == 3 ? 240 : 0), "resolution effects");
                RoundTrip(resolved);
            }
        }
        for (int a = 0; a < Nations.Length; a++) for (int t = 0; t < Nations.Length; t++) if (a != t)
        {
            List<string> others = new List<string>();
            for (int i = 0; i < Nations.Length; i++) if (i != a && i != t) others.Add(Nations[i]);
            for (int mask = 0; mask < 16; mask++)
            {
                List<string> observers = new List<string>();
                for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) observers.Add(others[i]);
                IntrigueEvidenceCase c = NewCase("n", Nations[a], Nations[t], 0, 0, observers, 0);
                Check(c.Observers.Count == observers.Count, "nation and observer subset");
                RoundTrip(c);
            }
        }
        IntrigueEvidenceCase maxDay = NewCase(new string('x', 128), "forge", "skymark", 0, 0, new string[0], Int32.MaxValue).RequestInvestigation(EvidenceInvestigation.Envoy, Int32.MaxValue, Int32.MaxValue).RecordFindings(true, Int32.MaxValue).Resolve(EvidenceResolution.Protest, Int32.MaxValue);
        Check(maxDay.ClosedDay == Int32.MaxValue && maxDay.Id.Length == 128, "maximum day and ID");
        RoundTrip(maxDay);
        IntrigueEvidenceSnapshot empty = new IntrigueEvidenceSnapshot(new IntrigueEvidenceCase[0]);
        Check(IntrigueEvidenceSnapshot.FromXml(empty.ToXml()).ToXml() == empty.ToXml(), "empty snapshot round trip");
        IntrigueEvidenceSnapshot ordered = new IntrigueEvidenceSnapshot(new IntrigueEvidenceCase[] { BaseCase("z"), BaseCase("a") });
        Check(ordered.Cases[0].Id == "a" && ordered.ToXml() == new IntrigueEvidenceSnapshot(new IntrigueEvidenceCase[] { BaseCase("a"), BaseCase("z") }).ToXml(), "snapshot order");
        string[] copied = { "irontree" };
        IntrigueEvidenceCase defensive = NewCase("x", "forge", "starmound", 0, 0, copied, 0);
        copied[0] = "skymark";
        Check(defensive.Observers[0] == "irontree", "defensive observer copy");
        Reject<NotSupportedException>(delegate { ((IList<string>)defensive.Observers).Add("skymark"); }, "observer read only");
        Reject<NotSupportedException>(delegate { ((IList<IntrigueEvidenceCase>)ordered.Cases).Clear(); }, "cases read only");
    }
    private static void InvalidInputs()
    {
        string excluded = String.Concat("Ano", "maly");
        foreach (string id in new string[] { null, "", " ", " x", "x ", new string('x', 129), "x\u0001", excluded, "a" + excluded.ToUpperInvariant() + "b" })
        {
            string captured = id;
            Reject<ArgumentException>(delegate { BaseCase(captured); }, "invalid ID");
        }
        foreach (string nation in new string[] { null, "", "Forge", "unknown", excluded })
        {
            string captured = nation;
            Reject<ArgumentException>(delegate { NewCase("x", captured, "forge", 0, 0, new string[0], 0); }, "invalid accuser");
            Reject<ArgumentException>(delegate { NewCase("x", "forge", captured, 0, 0, new string[0], 0); }, "invalid target");
            Reject<ArgumentException>(delegate { NewCase("x", "forge", "starmound", 0, 0, new string[] { captured }, 0); }, "invalid observer");
        }
        Reject<ArgumentException>(delegate { NewCase("x", "forge", "forge", 0, 0, new string[0], 0); }, "same parties");
        Reject<ArgumentException>(delegate { NewCase("x", "forge", "starmound", 0, 0, null, 0); }, "null observers");
        Reject<ArgumentException>(delegate { NewCase("x", "forge", "starmound", 0, 0, new string[] { "irontree", "irontree" }, 0); }, "duplicate observers");
        Reject<ArgumentException>(delegate { NewCase("x", "forge", "starmound", 0, 0, new string[] { "forge" }, 0); }, "party observer");
        Reject<ArgumentException>(delegate { NewCase("x", "forge", "starmound", (EvidenceBetrayalMethod)(-1), 0, new string[0], 0); }, "negative method");
        Reject<ArgumentException>(delegate { NewCase("x", "forge", "starmound", (EvidenceBetrayalMethod)5, 0, new string[0], 0); }, "method overflow");
        Reject<ArgumentException>(delegate { NewCase("x", "forge", "starmound", 0, (EvidenceSign)3, new string[0], 0); }, "invalid sign");
        Reject<ArgumentException>(delegate { NewCase("x", "forge", "starmound", 0, 0, new string[0], -1); }, "negative day");
        Reject<ArgumentException>(delegate { new IntrigueEvidenceSnapshot(null); }, "null snapshot");
        Reject<ArgumentException>(delegate { new IntrigueEvidenceSnapshot(new IntrigueEvidenceCase[] { null }); }, "null case");
        Reject<ArgumentException>(delegate { new IntrigueEvidenceSnapshot(new IntrigueEvidenceCase[] { BaseCase("x"), BaseCase("x") }); }, "duplicate IDs");
        IntrigueEvidenceCase c = BaseCase("x");
        Reject<ArgumentOutOfRangeException>(delegate { c.RequestInvestigation(EvidenceInvestigation.None, 5, 0); }, "no investigation");
        Reject<ArgumentOutOfRangeException>(delegate { c.RequestInvestigation((EvidenceInvestigation)3, 5, 0); }, "invalid investigation");
        Reject<ArgumentOutOfRangeException>(delegate { c.RequestInvestigation(EvidenceInvestigation.Envoy, 4, 0); }, "request date");
        Reject<ArgumentOutOfRangeException>(delegate { c.RequestInvestigation(EvidenceInvestigation.Envoy, 5, -1); }, "negative silver");
        Reject<InvalidOperationException>(delegate { c.RequestInvestigation(EvidenceInvestigation.SpecialistNetwork, 5, 79); }, "insufficient silver");
        IntrigueEvidenceCase req = c.RequestInvestigation(EvidenceInvestigation.Envoy, 6, 0);
        IntrigueEvidenceCase confirmed = req.RecordFindings(true, 7);
        IntrigueEvidenceCase misinformation = req.RecordFindings(false, 7);
        IntrigueEvidenceCase corrected = misinformation.CorrectMisinformation(8);
        IntrigueEvidenceCase resolved = confirmed.Resolve(EvidenceResolution.Protest, 8);
        foreach (IntrigueEvidenceCase state in new IntrigueEvidenceCase[] { req, confirmed, misinformation, corrected, resolved })
        {
            IntrigueEvidenceCase captured = state;
            Reject<InvalidOperationException>(delegate { captured.RequestInvestigation(EvidenceInvestigation.Envoy, 9, 0); }, "repeated request");
        }
        foreach (IntrigueEvidenceCase state in new IntrigueEvidenceCase[] { c, confirmed, misinformation, corrected, resolved })
        {
            IntrigueEvidenceCase captured = state;
            Reject<InvalidOperationException>(delegate { captured.RecordFindings(true, 9); }, "findings stage");
        }
        foreach (IntrigueEvidenceCase state in new IntrigueEvidenceCase[] { c, req, confirmed, corrected, resolved })
        {
            IntrigueEvidenceCase captured = state;
            Reject<InvalidOperationException>(delegate { captured.CorrectMisinformation(9); }, "correction stage");
        }
        foreach (IntrigueEvidenceCase state in new IntrigueEvidenceCase[] { c, req, misinformation, corrected, resolved })
        {
            IntrigueEvidenceCase captured = state;
            Reject<InvalidOperationException>(delegate { captured.Resolve(EvidenceResolution.Protest, 9); }, "resolution stage");
        }
        Reject<ArgumentOutOfRangeException>(delegate { req.RecordFindings(true, 5); }, "findings date");
        Reject<ArgumentOutOfRangeException>(delegate { misinformation.CorrectMisinformation(6); }, "correction date");
        Reject<ArgumentOutOfRangeException>(delegate { confirmed.Resolve(EvidenceResolution.Protest, 6); }, "resolution date");
        Reject<ArgumentOutOfRangeException>(delegate { confirmed.Resolve(EvidenceResolution.None, 7); }, "no resolution");
        Reject<ArgumentOutOfRangeException>(delegate { confirmed.Resolve((EvidenceResolution)4, 7); }, "invalid resolution");
    }
    private static void XmlRejections()
    {
        Reject<ArgumentNullException>(delegate { IntrigueEvidenceSnapshot.FromXml(null); }, "null XML");
        Reject<ArgumentException>(delegate { IntrigueEvidenceSnapshot.FromXml(""); }, "empty XML");
        Reject<ArgumentException>(delegate { IntrigueEvidenceSnapshot.FromXml(new string('x', 4000001)); }, "oversized XML");
        string xml = new IntrigueEvidenceSnapshot(new IntrigueEvidenceCase[] { BaseCase("case") }).ToXml();
        Check(Rehash(xml) == xml, "independent digest baseline");
        Reject<FormatException>(delegate { IntrigueEvidenceSnapshot.FromXml(xml.Replace("id=\"case\"", "id=\"other\"")); }, "unrehashed valid edit");
        string changed = Rehash(xml.Replace("id=\"case\"", "id=\"other\""));
        Check(IntrigueEvidenceSnapshot.FromXml(changed).Cases[0].Id == "other", "valid rehashed changes are not authenticated");
        MutateReject(xml, "method=\"1\"", "method=\"5\"", "method out of range");
        MutateReject(xml, "sign=\"1\"", "sign=\"-1\"", "sign out of range");
        MutateReject(xml, "stage=\"0\"", "stage=\"6\"", "stage out of range");
        MutateReject(xml, "investigation=\"0\"", "investigation=\"3\"", "investigation out of range");
        MutateReject(xml, "resolution=\"0\"", "resolution=\"4\"", "resolution out of range");
        MutateReject(xml, "created=\"5\"", "created=\"-1\"", "negative created");
        MutateReject(xml, "requested=\"-1\"", "requested=\"5\"", "inconsistent requested");
        MutateReject(xml, "findings=\"-1\"", "findings=\"5\"", "inconsistent findings");
        MutateReject(xml, "closed=\"-1\"", "closed=\"5\"", "inconsistent closed");
        MutateReject(xml, "stage=\"0\"", "stage=\"2\"", "inconsistent stage");
        MutateReject(xml, "accuser=\"starmound\"", "accuser=\"forge\"", "same parties");
        MutateReject(xml, "target=\"forge\"", "target=\"" + String.Concat("Ano", "maly") + "\"", "excluded content");
        MutateReject(xml, "id=\"case\"", "id=\"\"", "empty ID");
        MutateReject(xml, "id=\"case\"", "id=\"case\" extra=\"x\"", "extra case attribute");
        MutateReject(xml, "id=\"case\"", "extra=\"x\"", "missing ID");
        MutateReject(xml, "method=\"1\"", "method=\"01\"", "noncanonical integer");
        MutateReject(xml, "nation=\"irontree\"", "nation=\"skymark\"", "duplicate observer");
        MutateReject(xml, "nation=\"irontree\"", "nation=\"forge\"", "party observer");
        MutateReject(xml, "<observer nation=\"irontree\" />", "<observer nation=\"irontree\" extra=\"x\" />", "extra observer attribute");
        MutateReject(xml, "<observer nation=\"irontree\" />", "<observer nation=\"irontree\">x</observer>", "observer content");
        MutateReject(xml, "<observer nation=\"irontree\" />", "<other nation=\"irontree\" />", "unknown element");
        MutateReject(xml, "</case>", "<other /></case>", "injected element");
        MutateReject(xml, "</case>", "</case><case id=\"case\" />", "duplicate or malformed case");
        Reject<FormatException>(delegate { IntrigueEvidenceSnapshot.FromXml(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Reject<FormatException>(delegate { IntrigueEvidenceSnapshot.FromXml(xml.Replace("version=\"1\"", "version=\"1\" extra=\"x\"")); }, "extra root attribute");
        Reject<XmlException>(delegate { IntrigueEvidenceSnapshot.FromXml("<!DOCTYPE intrigueEvidence [<!ENTITY x SYSTEM 'file:///C:/no-such-file'>]>" + xml); }, "DTD external entity");
        Reject<XmlException>(delegate { IntrigueEvidenceSnapshot.FromXml("<!DOCTYPE intrigueEvidence [<!ENTITY x 'injected'>]>" + xml); }, "DTD internal entity");
    }
    public static int Main()
    {
        try { PositiveCases(); InvalidInputs(); XmlRejections(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Batch 204b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
