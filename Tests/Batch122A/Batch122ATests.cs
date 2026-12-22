using System;
using System.Collections.Generic;
using System.Diagnostics;
using Inheritance.Core;

internal static class Batch122ATests
{
    private static int checks;
    private static void Check(bool condition, string message)
    {
        checks++;
        if (!condition) throw new Exception(message);
    }
    private static void Reject(Action action, string message)
    {
        bool rejected = false;
        try { action(); } catch (Exception) { rejected = true; }
        Check(rejected, message);
    }
    public static void Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        List<ReplayCommandInput> inputs = new List<ReplayCommandInput>();
        inputs.Add(new ReplayCommandInput(0, "starmound", "Set", "12"));
        inputs.Add(new ReplayCommandInput(0, "starmound", "Add", "-2"));
        inputs.Add(new ReplayCommandInput(17, "forge", "Set", "-9"));
        inputs.Add(new ReplayCommandInput(4999, "tidering", "Add", "25"));
        inputs.Add(new ReplayCommandInput(5000, "forge", "Add", "9"));
        IList<ReplayCommand> journal = DeterministicReplayAndHashAuditModel.CreateJournal(inputs);
        string xml = DeterministicReplayAndHashAuditModel.WriteJournal(journal);
        IList<ReplayCommand> loaded = DeterministicReplayAndHashAuditModel.ReadJournal(xml);
        Check(loaded.Count == 5 && DeterministicReplayAndHashAuditModel.WriteJournal(loaded) == xml, "XML round trip");
        // SHA-256 of the documented little-endian snapshot bytes, calculated independently.
        Check(journal[0].ExpectedPostHash == "0a8758eab5bdb260bdd22d91d7205abfc9fd3e80c788b31863b28f446890c704", "known snapshot hash");
        Check(journal[0].ExpectedPostHash != journal[1].ExpectedPostHash, "post-command hashes");
        ReplayAuditResult clean = DeterministicReplayAndHashAuditModel.Audit(loaded, new int[] { 0, 1, 17, 18, 2501, 4999, 5000 }, -1);
        Check(clean.Passed && clean.ReloadCount == 7 && clean.ComparedCheckpoints == 5013, "full run and checkpoints");
        ReplayAuditResult divergent = DeterministicReplayAndHashAuditModel.Audit(loaded, new int[] { 0, 16, 17 }, 17);
        Check(!divergent.Passed && divergent.FirstDivergence.Tick == 17 && divergent.FirstDivergence.CommandSeq == 3 && divergent.FirstDivergence.Phase == "tick", "precise first divergence");
        Check(divergent.FirstDivergence.ExpectedHash.Length == 64 && divergent.FirstDivergence.ActualHash.Length == 64 && divergent.FirstDivergence.ExpectedHash != divergent.FirstDivergence.ActualHash, "divergent hashes");
        ReplayAuditResult repeat = DeterministicReplayAndHashAuditModel.Audit(loaded, new int[] { 0, 16, 17 }, 17);
        Check(repeat.FirstDivergence.ExpectedHash == divergent.FirstDivergence.ExpectedHash && repeat.FirstDivergence.ActualHash == divergent.FirstDivergence.ActualHash, "repeatability");
        ReplayAuditResult atEnd = DeterministicReplayAndHashAuditModel.Audit(loaded, new int[] { 0, 4999, 5000 }, 5000);
        Check(!atEnd.Passed && atEnd.FirstDivergence.Tick == 5000 && atEnd.FirstDivergence.CommandSeq == 5 && atEnd.ReloadCount == 2, "final tick divergence");
        IList<ReplayCommand> collision = DeterministicReplayAndHashAuditModel.CreateJournal(new ReplayCommandInput[] { new ReplayCommandInput(0, "__audit_perturbation", "Set", "1") });
        Check(!DeterministicReplayAndHashAuditModel.Audit(collision, new int[0], 0).Passed, "perturbation changes existing value");
        List<ReplayCommand> tampered = new List<ReplayCommand>(loaded);
        ReplayCommand c = tampered[2];
        tampered[2] = new ReplayCommand(c.CommandSeq, c.Tick, c.Actor, c.CommandType, c.PayloadCanonical, new string('0', 64));
        ReplayAuditResult bad = DeterministicReplayAndHashAuditModel.Audit(tampered, new int[0], -1);
        Check(!bad.Passed && bad.FirstDivergence.Tick == 17 && bad.FirstDivergence.CommandSeq == 3 && bad.FirstDivergence.Phase == "expected-post-hash" && bad.FirstDivergence.ActualHash == c.ExpectedPostHash, "expected hash enforcement");
        Check(DeterministicReplayAndHashAuditModel.Audit(new ReplayCommand[0], new int[] { 0, 5000 }, -1).Passed, "empty journal");
        Reject(delegate { DeterministicReplayAndHashAuditModel.ReadJournal("<!DOCTYPE Journal [<!ENTITY x SYSTEM 'file:///c:/secret'>]><Journal version='1'>&x;</Journal>"); }, "DTD");
        Reject(delegate { DeterministicReplayAndHashAuditModel.ReadJournal(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Reject(delegate { DeterministicReplayAndHashAuditModel.ReadJournal(xml.Replace("<Journal", "<Journal extra=\"x\"")); }, "extra attribute");
        Reject(delegate { DeterministicReplayAndHashAuditModel.ReadJournal(xml.Replace("<Command", "<!--x--><Command")); }, "comments");
        Reject(delegate { DeterministicReplayAndHashAuditModel.ReadJournal(xml.Replace("seq=\"1\"", "seq=\"01\"")); }, "noncanonical sequence");
        Reject(delegate { DeterministicReplayAndHashAuditModel.ReadJournal(xml.Replace("seq=\"2\"", "seq=\"3\"")); }, "sequence gap");
        Reject(delegate { DeterministicReplayAndHashAuditModel.ReadJournal(xml.Replace("tick=\"17\"", "tick=\"5001\"")); }, "tick bounds");
        Reject(delegate { DeterministicReplayAndHashAuditModel.ReadJournal(xml.Replace("payload=\"12\"", "payload=\"+12\"")); }, "noncanonical payload");
        Reject(delegate { DeterministicReplayAndHashAuditModel.ReadJournal(xml.Replace("actor=\"forge\"", "actor=\"not-valid\"")); }, "actor syntax");
        Reject(delegate { DeterministicReplayAndHashAuditModel.ReadJournal(xml.Replace("type=\"Add\"", "type=\"Unknown\"")); }, "operation");
        Reject(delegate { DeterministicReplayAndHashAuditModel.ReadJournal(xml.Replace("<Journal", "<Journal xmlns=\"urn:bad\"")); }, "namespace");
        Reject(delegate { DeterministicReplayAndHashAuditModel.Audit(journal, new int[] { 1, 1 }, -1); }, "duplicate reload");
        Reject(delegate { DeterministicReplayAndHashAuditModel.CreateJournal(new ReplayCommandInput[] { new ReplayCommandInput(2, "a", "Set", "0"), new ReplayCommandInput(1, "a", "Set", "0") }); }, "order");
        Reject(delegate { DeterministicReplayAndHashAuditModel.CreateJournal(new ReplayCommandInput[] { new ReplayCommandInput(0, "a", "Set", "9223372036854775807"), new ReplayCommandInput(0, "a", "Add", "1") }); }, "overflow");
        timer.Stop();
        Console.WriteLine("Batch 122A: {0} checks passed in {1} ms", checks, timer.ElapsedMilliseconds);
    }
}
