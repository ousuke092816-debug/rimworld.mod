using System;
using System.Diagnostics;
using Inheritance.Colony;

internal static class BeginnerTutorialTests
{
    private static int checks;
    private static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    private static void Reject(Action action, string message)
    {
        bool rejected = false;
        try { action(); } catch (Exception) { rejected = true; }
        Check(rejected, message);
    }
    public static int Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        BeginnerTutorialProgressModel p = new BeginnerTutorialProgressModel();
        Check(p.Enabled && p.CompletedCount == 0 && p.CurrentStep == BeginnerTutorialStep.InspectFrozenCustody, "initial state");
        string initial = BeginnerTutorialXmlCodec.Serialize(p);
        Check(initial == BeginnerTutorialXmlCodec.Serialize(BeginnerTutorialXmlCodec.Deserialize(initial)), "empty round trip");
        Reject(delegate { p.CompleteStep(BeginnerTutorialStep.ObserveRationShortage, "future"); }, "future step");
        Reject(delegate { p.CompleteStep((BeginnerTutorialStep)99, "x"); }, "invalid enum");
        Reject(delegate { p.CompleteStep(BeginnerTutorialStep.InspectFrozenCustody, " x "); }, "invalid key");
        Reject(delegate { p.CompleteStep(BeginnerTutorialStep.InspectFrozenCustody, "bad\nkey"); }, "control key");
        Reject(delegate { p.GetCurrentCard("fr"); }, "invalid language");
        for (int i = 0; i < 7; i++)
        {
            BeginnerTutorialStep step = (BeginnerTutorialStep)i;
            foreach (string language in new string[] { "en", "ja" })
            {
                BeginnerTutorialCard card = p.GetCurrentCard(language);
                Check(card != null && card.Step == step && card.CurrentMode.Length > 0 && card.WhyItMatters.Length > 0 && card.NextClick.Length > 0, "card " + i + language);
            }
            if (i == 2) { p.Dismiss(); Check(p.GetCurrentCard("en") == null, "dismiss"); }
            string key = "cause-" + i + (i == 3 ? " & <雪>" : "");
            Check(p.CompleteStep(step, key), "complete " + i);
            Check(!p.CompleteStep(step, key), "idempotent " + i);
            Reject(delegate { p.CompleteStep(step, "other"); }, "completed step new key");
            if (i == 2) { Check(!p.Enabled, "completion keeps dismissal"); p.Reenable(); }
            string xml = BeginnerTutorialXmlCodec.Serialize(p);
            BeginnerTutorialProgressModel restored = BeginnerTutorialXmlCodec.Deserialize(xml);
            Check(BeginnerTutorialXmlCodec.Serialize(restored) == xml, "round trip " + i);
            Check(restored.CompletionCauseKeys[i] == key, "key round trip " + i);
            p = restored;
        }
        Check(p.IsComplete && p.CurrentStep == null && p.GetCurrentCard("ja") == null, "finished");
        Check(!p.CompleteStep(BeginnerTutorialStep.InspectFrozenCustody, "cause-0"), "old retry");
        Reject(delegate { p.CompleteStep(BeginnerTutorialStep.ObserveRationShortage, "cause-0"); }, "cross-step key reuse");
        p.Dismiss(); string dismissed = BeginnerTutorialXmlCodec.Serialize(p);
        Check(!BeginnerTutorialXmlCodec.Deserialize(dismissed).Enabled, "dismiss persisted");
        p.Reenable(); Check(BeginnerTutorialXmlCodec.StateDigest(p) != BeginnerTutorialXmlCodec.StateDigest(BeginnerTutorialXmlCodec.Deserialize(dismissed)), "enabled digest");
        string full = BeginnerTutorialXmlCodec.Serialize(p);
        Reject(delegate { BeginnerTutorialXmlCodec.Deserialize(full.Replace("cause-0", "cause-X")); }, "digest mismatch");
        Reject(delegate { BeginnerTutorialXmlCodec.Deserialize(full.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Reject(delegate { BeginnerTutorialXmlCodec.Deserialize(full.Replace("enabled=\"true\"", "enabled=\"True\"")); }, "boolean");
        Reject(delegate { BeginnerTutorialXmlCodec.Deserialize(full.Replace("cause-1", "cause-0")); }, "duplicate cause");
        Reject(delegate { BeginnerTutorialXmlCodec.Deserialize(full.Replace("ObserveRationShortage", "InspectFrozenCustody")); }, "step order");
        Reject(delegate { BeginnerTutorialXmlCodec.Deserialize(full.Replace("<Completion", "<Completion extra=\"1\"")); }, "extra attribute");
        Reject(delegate { BeginnerTutorialXmlCodec.Deserialize(full.Replace("<Completion", "<!--comment--><Completion")); }, "comment");
        Reject(delegate { BeginnerTutorialXmlCodec.Deserialize("<!DOCTYPE BeginnerTutorial [<!ENTITY e SYSTEM 'file:///C:/secret'>]>" + initial); }, "DTD");
        Reject(delegate { BeginnerTutorialXmlCodec.Deserialize(initial.Replace("<BeginnerTutorial", "<BeginnerTutorial xmlns=\"urn:unexpected\"")); }, "namespace");
        Reject(delegate { BeginnerTutorialXmlCodec.Deserialize(new string(' ', 65537)); }, "size");
        Reject(delegate { BeginnerTutorialXmlCodec.Deserialize(initial + "<extra/>"); }, "trailing root");
        timer.Stop();
        Console.WriteLine("Batch 74A: {0} checks passed in {1} ms", checks, timer.ElapsedMilliseconds);
        return 0;
    }
}
