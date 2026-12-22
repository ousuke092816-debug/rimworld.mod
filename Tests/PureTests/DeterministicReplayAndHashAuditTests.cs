using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class DeterministicReplayAndHashAuditTests
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static IList<ReplayCommand> journal;
        private static string xml;

        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("122B continuous and multiple reloads", Parity);
            runner.Add("122B single bit fault identifies last command", Perturbation);
            runner.Add("122B altered expected hash identifies exact command", HashTamper);
            runner.Add("122B XML round trip and replay", RoundTrip);
            runner.Add("122B empty journal and read-only result", Empty);
            runner.Add("122B creation rejects decreasing ticks", InputOrder);
            runner.Add("122B rejects sequence gaps duplicates and reordering", SequenceOrder);
            runner.Add("122B rejects replay tick reordering", TickOrder);
            runner.Add("122B reload validation", ReloadValidation);
            runner.Add("122B null validation", NullValidation);
            runner.Add("122B checked arithmetic boundaries", Arithmetic);
            runner.Add("122B canonical snapshot known hash", KnownHash);
            runner.Add("122B XML DTD prohibited", Dtd);
            runner.Add("122B XML structural tampering", XmlStructure);
            runner.Add("122B XML command tampering", XmlTampering);
            for (int i = 0; i < 64; i++)
            {
                int n = i;
                runner.Add("122B hash bit " + n.ToString(Inv), delegate { HashBit(n); });
            }
            for (int i = 0; i < 32; i++)
            {
                int n = i;
                runner.Add("122B canonical number " + n.ToString(Inv), delegate { NumberCase(n); });
            }
            for (int i = 0; i < 16; i++)
            {
                int n = i;
                runner.Add("122B actor validation " + n.ToString(Inv), delegate { ActorCase(n); });
            }
        }

        private static void EnsureJournal()
        {
            if (journal != null) return;
            List<ReplayCommandInput> inputs = new List<ReplayCommandInput>();
            for (int i = 0; i < 600; i++)
                inputs.Add(new ReplayCommandInput(i / 2, "actor_" + (i % 7).ToString(Inv), i % 11 == 0 ? "Set" : "Add", ((i % 19) - 9).ToString(Inv)));
            journal = DeterministicReplayAndHashAuditModel.CreateJournal(inputs);
            xml = DeterministicReplayAndHashAuditModel.WriteJournal(journal);
        }

        private static void Parity()
        {
            EnsureJournal();
            ReplayAuditResult result = DeterministicReplayAndHashAuditModel.Audit(journal, new int[] { 0, 1, 50, 149, 299, 300, 2500, 5000 }, -1);
            PureAssert.IsTrue(result.Passed);
            PureAssert.IsNull(result.FirstDivergence);
            PureAssert.AreEqual(8, result.ReloadCount);
            PureAssert.AreEqual(5001 + 600 + 8, result.ComparedCheckpoints);
            List<ReplayCommandInput> inputs = new List<ReplayCommandInput>();
            foreach (ReplayCommand c in journal) inputs.Add(new ReplayCommandInput(c.Tick, c.Actor, c.CommandType, c.PayloadCanonical));
            IList<ReplayCommand> repeated = DeterministicReplayAndHashAuditModel.CreateJournal(inputs);
            for (int i = 0; i < journal.Count; i++) PureAssert.AreEqual(journal[i].ExpectedPostHash, repeated[i].ExpectedPostHash);
        }

        private static void Perturbation()
        {
            EnsureJournal();
            ReplayAuditResult result = DeterministicReplayAndHashAuditModel.Audit(journal, new int[] { 0, 100, 200, 250 }, 250);
            PureAssert.IsFalse(result.Passed);
            PureAssert.AreEqual(250, result.FirstDivergence.Tick);
            PureAssert.AreEqual(502L, result.FirstDivergence.CommandSeq);
            PureAssert.AreEqual("tick", result.FirstDivergence.Phase);
            PureAssert.AreNotEqual(result.FirstDivergence.ExpectedHash, result.FirstDivergence.ActualHash);
            PureAssert.AreEqual(3, result.ReloadCount);
        }

        private static ReplayCommand ChangedHash(ReplayCommand c, int bit)
        {
            char[] chars = c.ExpectedPostHash.ToCharArray();
            int nibble = bit / 4;
            int value = Int32.Parse(chars[nibble].ToString(), NumberStyles.HexNumber, Inv) ^ (1 << (bit % 4));
            chars[nibble] = value.ToString("x", Inv)[0];
            return new ReplayCommand(c.CommandSeq, c.Tick, c.Actor, c.CommandType, c.PayloadCanonical, new string(chars));
        }

        private static void HashTamper()
        {
            EnsureJournal();
            List<ReplayCommand> changed = new List<ReplayCommand>(journal);
            changed[332] = ChangedHash(changed[332], 0);
            changed[500] = ChangedHash(changed[500], 1);
            ReplayAuditResult result = DeterministicReplayAndHashAuditModel.Audit(changed, new int[] { 0, 5 }, -1);
            PureAssert.IsFalse(result.Passed);
            PureAssert.AreEqual(333L, result.FirstDivergence.CommandSeq);
            PureAssert.AreEqual(166, result.FirstDivergence.Tick);
            PureAssert.AreEqual("expected-post-hash", result.FirstDivergence.Phase);
            PureAssert.AreEqual(changed[332].ExpectedPostHash, result.FirstDivergence.ExpectedHash);
            PureAssert.AreEqual(journal[332].ExpectedPostHash, result.FirstDivergence.ActualHash);
            PureAssert.AreEqual(0, result.ReloadCount);
        }

        private static void HashBit(int bit)
        {
            EnsureJournal();
            ReplayCommand original = journal[0];
            ReplayCommand changed = ChangedHash(original, bit);
            ReplayAuditResult result = DeterministicReplayAndHashAuditModel.Audit(new ReplayCommand[] { changed }, new int[0], -1);
            PureAssert.IsFalse(result.Passed);
            PureAssert.AreEqual(1L, result.FirstDivergence.CommandSeq);
            PureAssert.AreEqual("expected-post-hash", result.FirstDivergence.Phase);
            PureAssert.AreEqual(original.ExpectedPostHash, result.FirstDivergence.ActualHash);
            PureAssert.AreEqual(changed.ExpectedPostHash, result.FirstDivergence.ExpectedHash);
        }

        private static void RoundTrip()
        {
            EnsureJournal();
            IList<ReplayCommand> decoded = DeterministicReplayAndHashAuditModel.ReadJournal(xml);
            PureAssert.AreEqual(600, decoded.Count);
            PureAssert.AreEqual(xml, DeterministicReplayAndHashAuditModel.WriteJournal(decoded));
            for (int i = 0; i < decoded.Count; i++)
            {
                PureAssert.AreEqual(journal[i].CommandSeq, decoded[i].CommandSeq);
                PureAssert.AreEqual(journal[i].Tick, decoded[i].Tick);
                PureAssert.AreEqual(journal[i].Actor, decoded[i].Actor);
                PureAssert.AreEqual(journal[i].CommandType, decoded[i].CommandType);
                PureAssert.AreEqual(journal[i].PayloadCanonical, decoded[i].PayloadCanonical);
                PureAssert.AreEqual(journal[i].ExpectedPostHash, decoded[i].ExpectedPostHash);
            }
        }

        private static void Empty()
        {
            IList<ReplayCommand> empty = DeterministicReplayAndHashAuditModel.CreateJournal(new ReplayCommandInput[0]);
            PureAssert.AreEqual(0, DeterministicReplayAndHashAuditModel.ReadJournal(DeterministicReplayAndHashAuditModel.WriteJournal(empty)).Count);
            PureAssert.Throws<NotSupportedException>(delegate { empty.Add(null); });
            EnsureJournal();
            PureAssert.Throws<NotSupportedException>(delegate { DeterministicReplayAndHashAuditModel.ReadJournal(xml).Add(null); });
        }

        private static void InputOrder()
        {
            PureAssert.Throws<ArgumentException>(delegate { DeterministicReplayAndHashAuditModel.CreateJournal(new ReplayCommandInput[] { new ReplayCommandInput(1, "a", "Set", "0"), new ReplayCommandInput(0, "a", "Add", "1") }); });
        }

        private static void SequenceOrder()
        {
            EnsureJournal();
            PureAssert.Throws<ArgumentException>(delegate { DeterministicReplayAndHashAuditModel.WriteJournal(new ReplayCommand[] { journal[1] }); });
            PureAssert.Throws<ArgumentException>(delegate { DeterministicReplayAndHashAuditModel.Audit(new ReplayCommand[] { journal[0], journal[0] }, new int[0], -1); });
            PureAssert.Throws<ArgumentException>(delegate { DeterministicReplayAndHashAuditModel.ReadJournal(xml.Replace("seq=\"2\"", "seq=\"3\"")); });
        }

        private static void TickOrder()
        {
            EnsureJournal();
            ReplayCommand c = journal[2];
            ReplayCommand later = new ReplayCommand(2, 2, c.Actor, c.CommandType, c.PayloadCanonical, c.ExpectedPostHash);
            ReplayCommand earlier = new ReplayCommand(3, 1, c.Actor, c.CommandType, c.PayloadCanonical, c.ExpectedPostHash);
            PureAssert.Throws<ArgumentException>(delegate { DeterministicReplayAndHashAuditModel.Audit(new ReplayCommand[] { journal[0], later, earlier }, new int[0], -1); });
        }

        private static void ReloadValidation()
        {
            EnsureJournal();
            PureAssert.Throws<ArgumentException>(delegate { DeterministicReplayAndHashAuditModel.Audit(journal, new int[] { 4, 4 }, -1); });
            PureAssert.Throws<ArgumentException>(delegate { DeterministicReplayAndHashAuditModel.Audit(journal, new int[] { -1 }, -1); });
            PureAssert.Throws<ArgumentException>(delegate { DeterministicReplayAndHashAuditModel.Audit(journal, new int[] { 5001 }, -1); });
            PureAssert.Throws<ArgumentOutOfRangeException>(delegate { DeterministicReplayAndHashAuditModel.Audit(journal, new int[0], -2); });
            PureAssert.Throws<ArgumentOutOfRangeException>(delegate { DeterministicReplayAndHashAuditModel.Audit(journal, new int[0], 5001); });
        }

        private static void NullValidation()
        {
            PureAssert.Throws<ArgumentNullException>(delegate { DeterministicReplayAndHashAuditModel.CreateJournal(null); });
            PureAssert.Throws<ArgumentNullException>(delegate { DeterministicReplayAndHashAuditModel.WriteJournal(null); });
            PureAssert.Throws<ArgumentNullException>(delegate { DeterministicReplayAndHashAuditModel.ReadJournal(null); });
            PureAssert.Throws<ArgumentNullException>(delegate { DeterministicReplayAndHashAuditModel.Audit(new ReplayCommand[0], null, -1); });
            PureAssert.Throws<ArgumentException>(delegate { DeterministicReplayAndHashAuditModel.CreateJournal(new ReplayCommandInput[] { null }); });
        }

        private static void Arithmetic()
        {
            PureAssert.Throws<OverflowException>(delegate { DeterministicReplayAndHashAuditModel.CreateJournal(new ReplayCommandInput[] { new ReplayCommandInput(0, "a", "Set", "9223372036854775807"), new ReplayCommandInput(0, "a", "Add", "1") }); });
            PureAssert.Throws<OverflowException>(delegate { DeterministicReplayAndHashAuditModel.CreateJournal(new ReplayCommandInput[] { new ReplayCommandInput(0, "a", "Set", "-9223372036854775808"), new ReplayCommandInput(0, "a", "Add", "-1") }); });
        }

        private static void KnownHash()
        {
            IList<ReplayCommand> one = DeterministicReplayAndHashAuditModel.CreateJournal(new ReplayCommandInput[] { new ReplayCommandInput(0, "a", "Set", "1") });
            PureAssert.AreEqual("7f3c2dcfc929a008f8c1c19baa8284cb539b064a55aabda6b9bd3f0d27ea6809", one[0].ExpectedPostHash);
        }

        private static void Dtd()
        {
            PureAssert.Throws<XmlException>(delegate { DeterministicReplayAndHashAuditModel.ReadJournal("<!DOCTYPE Journal [<!ENTITY x '1'>]><Journal version='&x;'/>"); });
        }

        private static void XmlStructure()
        {
            EnsureJournal();
            string[] bad = new string[] { xml.Replace("version=\"1\"", "version=\"2\""), xml.Replace("<Journal", "<Journal extra=\"1\""), xml.Replace("<Command ", "<Command extra=\"1\" "), xml.Replace("<Journal version=\"1\">", "<Journal version=\"1\"><Other />"), xml.Replace("<Journal version=\"1\">", "<Journal version=\"1\"><!-- injected -->"), xml.Replace("<Journal version=\"1\">", "<Journal xmlns=\"urn:test\" version=\"1\">") };
            foreach (string s in bad) PureAssert.Throws<FormatException>(delegate { DeterministicReplayAndHashAuditModel.ReadJournal(s); });
        }

        private static void XmlTampering()
        {
            EnsureJournal();
            string altered = xml.Replace("payload=\"-9\"", "payload=\"-8\"");
            IList<ReplayCommand> decoded = DeterministicReplayAndHashAuditModel.ReadJournal(altered);
            ReplayAuditResult result = DeterministicReplayAndHashAuditModel.Audit(decoded, new int[0], -1);
            PureAssert.AreEqual(1L, result.FirstDivergence.CommandSeq);
            PureAssert.AreEqual("expected-post-hash", result.FirstDivergence.Phase);
            PureAssert.Throws<ArgumentException>(delegate { DeterministicReplayAndHashAuditModel.ReadJournal(xml.Replace("payload=\"-9\"", "payload=\"-09\"")); });
            PureAssert.Throws<ArgumentException>(delegate { DeterministicReplayAndHashAuditModel.ReadJournal(xml.Replace("type=\"Set\"", "type=\"Bad\"")); });
        }

        private static void NumberCase(int n)
        {
            string value = (n - 16).ToString(Inv);
            ReplayCommandInput input = new ReplayCommandInput(n, "actor", "Add", value);
            IList<ReplayCommand> result = DeterministicReplayAndHashAuditModel.CreateJournal(new ReplayCommandInput[] { input });
            PureAssert.AreEqual(value, result[0].PayloadCanonical);
            PureAssert.Throws<ArgumentException>(delegate { new ReplayCommandInput(n, "actor", "Add", "+" + value); });
            PureAssert.Throws<ArgumentException>(delegate { new ReplayCommandInput(n, "actor", "Add", " " + value); });
        }

        private static void ActorCase(int n)
        {
            string actor = "Actor_" + n.ToString(Inv);
            ReplayCommandInput input = new ReplayCommandInput(n, actor, "Set", "0");
            PureAssert.AreEqual(actor, input.Actor);
            PureAssert.Throws<ArgumentException>(delegate { new ReplayCommandInput(n, actor + "-", "Set", "0"); });
            PureAssert.Throws<ArgumentException>(delegate { new ReplayCommandInput(n, actor + " ", "Set", "0"); });
            PureAssert.Throws<ArgumentException>(delegate { new ReplayCommandInput(n, new string('a', 129), "Set", "0"); });
        }
    }
}

