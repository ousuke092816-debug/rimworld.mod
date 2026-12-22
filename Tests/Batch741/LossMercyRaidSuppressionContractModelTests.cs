using System;
using System.Collections.Generic;
using Inheritance.World;

internal static class LossMercyRaidSuppressionContractModelTests
{
    private static int count, failed;
    private static void Check(bool value, string label)
    {
        count++;
        if (!value) { failed++; Console.WriteLine("FAIL: " + label); }
    }
    private static void Throws<T>(Action action, string label) where T : Exception
    {
        bool ok = false;
        try { action(); } catch (T) { ok = true; } catch (Exception) { }
        Check(ok, label);
    }
    private static LossMercyRaidSuppressionContractModel Make(long tick, LossMercyLoss[] losses, string[] dlcs)
    { return new LossMercyRaidSuppressionContractModel(tick, losses, dlcs); }
    private static LossMercyLoss L(string id, long tick) { return new LossMercyLoss(id, tick); }
    private static void Main()
    {
        string[] none = new string[0];
        LossMercyLoss[] empty = new LossMercyLoss[0];
        Check(LossMercyRaidSuppressionContractModel.LossWindowTicks == 60000, "window constant");
        Check(LossMercyRaidSuppressionContractModel.SuppressionTicks == 180000, "suppression constant");
        Throws<ArgumentNullException>(delegate { L(null, 0); }, "null person");
        Throws<ArgumentException>(delegate { L("", 0); }, "empty person");
        Throws<ArgumentException>(delegate { L(" x", 0); }, "leading space");
        Throws<ArgumentException>(delegate { L("x ", 0); }, "trailing space");
        Throws<System.Xml.XmlException>(delegate { L("x\u0001", 0); }, "invalid xml char");
        Throws<ArgumentOutOfRangeException>(delegate { L("x", -1); }, "negative loss tick");
        Throws<ArgumentOutOfRangeException>(delegate { Make(-1, empty, none); }, "negative current tick");
        Throws<ArgumentNullException>(delegate { Make(0, null, none); }, "null losses");
        Throws<ArgumentNullException>(delegate { Make(0, empty, null); }, "null dlcs");
        Throws<ArgumentException>(delegate { Make(0, new LossMercyLoss[] { null }, none); }, "null entry");
        Throws<ArgumentException>(delegate { Make(0, new LossMercyLoss[] { L("a", 1) }, none); }, "future loss");
        Throws<ArgumentException>(delegate { Make(1, new LossMercyLoss[] { L("a", 0), L("a", 1) }, none); }, "duplicate person");
        Throws<ArgumentException>(delegate { Make(0, empty, new string[] { null }); }, "null dlc");
        Throws<ArgumentException>(delegate { Make(0, empty, new string[] { "Anomaly" }); }, "unsupported dlc");
        Throws<ArgumentException>(delegate { Make(0, empty, new string[] { "royalty" }); }, "case sensitive dlc");
        Throws<ArgumentException>(delegate { Make(0, empty, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc");
        LossMercyRaidSuppressionContractModel zero = Make(0, empty, none);
        Check(!zero.IsSuppressed && !zero.LastTriggerTick.HasValue, "empty state");
        Check(zero.ToXml() == "<lossMercy tick=\"0\" />", "empty xml");
        Check(!Make(0, new LossMercyLoss[] { L("a", 0) }, none).IsSuppressed, "single loss");
        Check(Make(60000, new LossMercyLoss[] { L("a", 0), L("b", 60000) }, none).IsSuppressed, "inclusive window");
        Check(!Make(60001, new LossMercyLoss[] { L("a", 0), L("b", 60001) }, none).IsSuppressed, "outside window");
        Check(Make(180009, new LossMercyLoss[] { L("a", 0), L("b", 10) }, none).IsSuppressed, "before expiry");
        Check(!Make(180010, new LossMercyLoss[] { L("a", 0), L("b", 10) }, none).IsSuppressed, "at expiry");
        Check(!Make(180011, new LossMercyLoss[] { L("a", 0), L("b", 10) }, none).IsSuppressed, "after expiry");
        LossMercyLoss[] source = new LossMercyLoss[] { L("z", 3), L("b", 1), L("a", 1), L("c", 4) };
        string[] editions = new string[] { "Royalty", "Odyssey", "Ideology", "Biotech" };
        LossMercyRaidSuppressionContractModel model = Make(4, source, editions);
        Check(model.LastTriggerTick == 4, "latest trigger");
        Check(model.Losses.Count == 4, "loss count");
        Check(model.Losses[0].PersonId == "a" && model.Losses[1].PersonId == "b", "tie order");
        Check(model.Losses[2].PersonId == "z" && model.Losses[3].PersonId == "c", "tick order");
        Check(model.Dlcs.Count == 4 && model.Dlcs[0] == "Biotech" && model.Dlcs[3] == "Royalty", "dlc order");
        source[0] = L("changed", 0); editions[0] = "changed";
        Check(model.Losses[2].PersonId == "z" && model.Dlcs[3] == "Royalty", "input isolation");
        Throws<NotSupportedException>(delegate { model.Losses.Add(L("x", 0)); }, "losses read only");
        Throws<NotSupportedException>(delegate { model.Dlcs.Add("Royalty"); }, "dlcs read only");
        string xml = model.ToXml();
        LossMercyRaidSuppressionContractModel round = LossMercyRaidSuppressionContractModel.FromXml(xml);
        Check(round.ToXml() == xml, "xml round trip");
        Check(round.Sha256Digest() == model.Sha256Digest(), "digest round trip");
        Check(model.Sha256Digest().Length == 64, "digest length");
        Check(model.Sha256Digest() != zero.Sha256Digest(), "digest changes");
        LossMercyRaidSuppressionContractModel escaped = Make(0, new LossMercyLoss[] { L("a&\"<", 0) }, none);
        Check(LossMercyRaidSuppressionContractModel.FromXml(escaped.ToXml()).Losses[0].PersonId == "a&\"<", "xml escaping");
        Throws<ArgumentNullException>(delegate { LossMercyRaidSuppressionContractModel.FromXml(null); }, "null xml");
        string[] invalid = new string[] { "<wrong tick='0'/>", "<lossMercy/>", "<lossMercy tick='0' extra='x'/>", "<lossMercy tick='-1'/>", "<lossMercy tick='+1'/>", "<lossMercy tick=' 1'/>", "<lossMercy tick='9223372036854775808'/>", "<lossMercy tick='0'><x/></lossMercy>", "<lossMercy tick='0'><dlc/></lossMercy>", "<lossMercy tick='0'><loss person='a'/></lossMercy>", "<lossMercy tick='0'><loss person='a' tick='0'>x</loss></lossMercy>", "<lossMercy tick='0'><!--x--></lossMercy>" };
        foreach (string item in invalid) Throws<FormatException>(delegate { LossMercyRaidSuppressionContractModel.FromXml(item); }, "invalid xml contract: " + item);
        Throws<System.Xml.XmlException>(delegate { LossMercyRaidSuppressionContractModel.FromXml("<!DOCTYPE lossMercy [<!ENTITY x 'x'>]><lossMercy tick='0'>&x;</lossMercy>"); }, "DTD prohibited");
        Throws<ArgumentException>(delegate { LossMercyRaidSuppressionContractModel.FromXml("<lossMercy tick='0'><loss person='a' tick='1'/></lossMercy>"); }, "xml future loss");
        Check(LossMercyRaidSuppressionContractModel.FromXml("<lossMercy tick='0'>  <dlc name='Royalty'/> </lossMercy>").Dlcs.Count == 1, "xml whitespace");
        Console.WriteLine("Assertions: " + count + ", failed: " + failed);
        if (failed != 0) Environment.ExitCode = 1;
    }
}
