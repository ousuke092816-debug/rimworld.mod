using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class ZeroAllocationTickBudgetTests
    {
        private sealed class Scenario
        {
            public readonly int[][] Updates = { new int[12], new int[200] };
            public int Peak;
            public TickBudgetTelemetry Telemetry;
        }

        private static Scenario scenario;

        private static Scenario RunScenario()
        {
            if (scenario != null) return scenario;
            Scenario result = new Scenario();
            ZeroAllocationTickBudgetModel model = new ZeroAllocationTickBudgetModel(22, 10, new int[] { 12, 200, 0, 0, 0 }, 20);
            for (int tick = 0; tick < 10000; tick++)
            {
                model.BeginTick();
                TickBudgetLayer layer;
                int index;
                while (model.TryGetWork(out layer, out index))
                {
                    int kind = (int)layer;
                    PureAssert.IsTrue(kind >= 0 && kind < 2);
                    PureAssert.IsTrue(index >= 0 && index < result.Updates[kind].Length);
                    PureAssert.AreEqual(tick % 10, index % 10);
                    result.Updates[kind][index]++;
                    model.CompleteWork();
                }
                PureAssert.IsTrue(model.UsedUnits <= model.Budget);
                PureAssert.AreEqual(0L, model.PendingUnits);
                if (model.UsedUnits > result.Peak) result.Peak = model.UsedUnits;
                model.EndTick();
            }
            result.Telemetry = model.CaptureTelemetry();
            scenario = result;
            return result;
        }

        private static void Drain(ZeroAllocationTickBudgetModel model)
        {
            TickBudgetLayer layer;
            int index;
            while (model.TryGetWork(out layer, out index)) model.CompleteWork();
        }

        private static string Signed(string body)
        {
            StringBuilder digest = new StringBuilder();
            using (SHA256 sha = SHA256.Create())
                foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(body)))
                    digest.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            int end = body.IndexOf('>');
            // Empty roots are written as " />" by XmlWriter.
            int insertion = body[end - 1] == '/' ? end - 2 : end;
            return body.Insert(insertion, " sha256=\"" + digest + "\"");
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int layer = 0; layer < 2; layer++)
            {
                int count = layer == 0 ? 12 : 200;
                for (int entity = 0; entity < count; entity++)
                {
                    int capturedLayer = layer, capturedEntity = entity;
                    runner.Add("121B exact updates layer " + layer + " entity " + entity, delegate {
                        PureAssert.AreEqual(1000, RunScenario().Updates[capturedLayer][capturedEntity]);
                    });
                }
            }
            runner.Add("121B 10000 tick peak and telemetry", delegate {
                Scenario s = RunScenario();
                PureAssert.AreEqual(22, s.Peak);
                PureAssert.AreEqual(10000L, s.Telemetry.Ticks);
                PureAssert.AreEqual(0L, s.Telemetry.Overruns);
                PureAssert.AreEqual(0L, s.Telemetry.Pending);
                PureAssert.AreEqual(0L, s.Telemetry.PendingAlerts);
                PureAssert.AreEqual(20, s.Telemetry.SampleCount);
                PureAssert.AreEqual(22, s.Telemetry.P99);
            });
            runner.Add("121B overload retains every due unit and rotates fairly", delegate {
                ZeroAllocationTickBudgetModel model = new ZeroAllocationTickBudgetModel(2, 1, new int[] { 2, 1, 0, 0, 1 }, 8);
                int[] seen = new int[4];
                for (int tick = 0; tick < 40; tick++)
                {
                    model.BeginTick();
                    TickBudgetLayer layer; int index;
                    while (model.TryGetWork(out layer, out index))
                    {
                        int slot = layer == TickBudgetLayer.World ? index : layer == TickBudgetLayer.DelegatedColony ? 2 : 3;
                        seen[slot]++;
                        model.CompleteWork();
                    }
                    PureAssert.AreEqual(2, model.UsedUnits);
                    PureAssert.AreEqual((long)(2 * (tick + 1)), model.PendingUnits);
                    PureAssert.AreEqual((long)((tick + 2) / 2), model.PendingAlertUnits);
                    model.EndTick();
                }
                foreach (int value in seen) PureAssert.AreEqual(20, value);
                TickBudgetTelemetry t = model.CaptureTelemetry();
                PureAssert.AreEqual(40L, t.Overruns);
                PureAssert.AreEqual(40L, t.DeferredAlertTicks);
                PureAssert.AreEqual(80L, t.Pending);
                PureAssert.AreEqual(20L, t.PendingAlerts);
            });
            runner.Add("121B temporary overload drains without lost work", delegate {
                ZeroAllocationTickBudgetModel m = new ZeroAllocationTickBudgetModel(2, 10, new int[] { 1, 1, 1, 0, 1 }, 2);
                m.BeginTick(); Drain(m); PureAssert.AreEqual(2L, m.PendingUnits); PureAssert.AreEqual(1L, m.PendingAlertUnits); m.EndTick();
                m.BeginTick(); Drain(m); PureAssert.AreEqual(0L, m.PendingUnits); PureAssert.AreEqual(0L, m.PendingAlertUnits); m.EndTick();
                TickBudgetTelemetry t = m.CaptureTelemetry();
                PureAssert.AreEqual(1L, t.Overruns); PureAssert.AreEqual(1L, t.DeferredAlertTicks);
                PureAssert.AreEqual(2, t.GetSample(0)); PureAssert.AreEqual(2, t.GetSample(1));
            });
            runner.Add("121B failed offer can retry across ticks", delegate {
                ZeroAllocationTickBudgetModel model = new ZeroAllocationTickBudgetModel(1, 10, new int[] { 1, 0, 0, 0, 0 }, 2);
                TickBudgetLayer first, again; int i, j;
                model.BeginTick();
                PureAssert.IsTrue(model.TryGetWork(out first, out i));
                PureAssert.IsTrue(model.TryGetWork(out again, out j));
                PureAssert.AreEqual(first, again); PureAssert.AreEqual(i, j);
                PureAssert.AreEqual(1L, model.PendingUnits);
                model.EndTick(); model.BeginTick();
                PureAssert.IsTrue(model.TryGetWork(out again, out j));
                PureAssert.AreEqual(first, again); PureAssert.AreEqual(i, j);
                model.CompleteWork(); PureAssert.AreEqual(0L, model.PendingUnits);
                PureAssert.IsFalse(model.TryGetWork(out again, out j));
                model.EndTick();
            });
            runner.Add("121B lifecycle rejects invalid operations", delegate {
                ZeroAllocationTickBudgetModel m = new ZeroAllocationTickBudgetModel(1, 1, new int[5], 1);
                TickBudgetLayer l; int i;
                PureAssert.Throws<InvalidOperationException>(delegate { m.TryGetWork(out l, out i); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.EndTick(); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.CompleteWork(); });
                m.BeginTick();
                PureAssert.Throws<InvalidOperationException>(delegate { m.BeginTick(); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.CaptureTelemetry(); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.CompleteWork(); });
                m.EndTick();
            });
            runner.Add("121B configuration validation and copied counts", delegate {
                PureAssert.Throws<ArgumentException>(delegate { new ZeroAllocationTickBudgetModel(0, 1, new int[5], 1); });
                PureAssert.Throws<ArgumentException>(delegate { new ZeroAllocationTickBudgetModel(1, 0, new int[5], 1); });
                PureAssert.Throws<ArgumentException>(delegate { new ZeroAllocationTickBudgetModel(1, 1, null, 1); });
                PureAssert.Throws<ArgumentException>(delegate { new ZeroAllocationTickBudgetModel(1, 1, new int[4], 1); });
                PureAssert.Throws<ArgumentException>(delegate { new ZeroAllocationTickBudgetModel(1, 1, new int[] { -1, 0, 0, 0, 0 }, 1); });
                PureAssert.Throws<ArgumentException>(delegate { new ZeroAllocationTickBudgetModel(1, 1, new int[] { 100000, 1, 0, 0, 0 }, 1); });
                PureAssert.Throws<ArgumentException>(delegate { new ZeroAllocationTickBudgetModel(1, 1, new int[5], 0); });
                PureAssert.Throws<ArgumentException>(delegate { new ZeroAllocationTickBudgetModel(1, 1, new int[5], 100001); });
                int[] counts = { 1, 0, 0, 0, 0 };
                ZeroAllocationTickBudgetModel m = new ZeroAllocationTickBudgetModel(1, int.MaxValue, counts, 1);
                counts[0] = 0; m.BeginTick(); PureAssert.AreEqual(1L, m.PendingUnits); Drain(m); m.EndTick();
            });
            runner.Add("121B bounded history and percentile", delegate {
                ZeroAllocationTickBudgetModel m = new ZeroAllocationTickBudgetModel(3, 3, new int[] { 3, 1, 0, 0, 0 }, 3);
                TickBudgetTelemetry empty = m.CaptureTelemetry();
                PureAssert.AreEqual(0, empty.P50);
                for (int i = 0; i < 4; i++) { m.BeginTick(); Drain(m); m.EndTick(); }
                TickBudgetTelemetry t = m.CaptureTelemetry();
                PureAssert.AreEqual(3, t.SampleCount);
                PureAssert.AreEqual(1, t.GetSample(0)); PureAssert.AreEqual(1, t.GetSample(1)); PureAssert.AreEqual(2, t.GetSample(2));
                PureAssert.AreEqual(1, t.P50); PureAssert.AreEqual(2, t.P95); PureAssert.AreEqual(2, t.P99);
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { t.Percentile(0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { t.Percentile(101); });
                PureAssert.AreEqual(0, empty.SampleCount);
            });
            runner.Add("121B XML round trip all fields and canonical form", delegate {
                TickBudgetTelemetry source = RunScenario().Telemetry;
                string xml = TickBudgetTelemetryXmlCodec.Write(source);
                TickBudgetTelemetry read = TickBudgetTelemetryXmlCodec.Read(xml);
                PureAssert.AreEqual(xml, TickBudgetTelemetryXmlCodec.Write(read));
                PureAssert.AreEqual(TickBudgetTelemetryXmlCodec.Digest(source), TickBudgetTelemetryXmlCodec.Digest(read));
                PureAssert.AreEqual(source.Budget, read.Budget); PureAssert.AreEqual(source.Ticks, read.Ticks);
                PureAssert.AreEqual(source.Overruns, read.Overruns); PureAssert.AreEqual(source.DeferredAlertTicks, read.DeferredAlertTicks);
                PureAssert.AreEqual(source.Pending, read.Pending); PureAssert.AreEqual(source.PendingAlerts, read.PendingAlerts);
                PureAssert.AreEqual(source.SampleCount, read.SampleCount);
                for (int i = 0; i < source.SampleCount; i++) PureAssert.AreEqual(source.GetSample(i), read.GetSample(i));
            });
            string[] tamper = { "version=\"2\"", "budget=\"23\"", "ticks=\"9999\"", "overruns=\"1\"", "deferred=\"1\"", "pending=\"1\"", "alerts=\"1\"", "value=\"0\"" };
            string[] original = { "version=\"1\"", "budget=\"22\"", "ticks=\"10000\"", "overruns=\"0\"", "deferred=\"0\"", "pending=\"0\"", "alerts=\"0\"", "value=\"22\"" };
            for (int i = 0; i < tamper.Length; i++)
            {
                string before = original[i], after = tamper[i];
                runner.Add("121B XML rejects tampered " + i, delegate {
                    string xml = TickBudgetTelemetryXmlCodec.Write(RunScenario().Telemetry);
                    PureAssert.IsTrue(xml.Contains(before));
                    PureAssert.Throws<FormatException>(delegate { TickBudgetTelemetryXmlCodec.Read(xml.Replace(before, after)); });
                });
            }
            runner.Add("121B XML rejects invalid counters with valid independent digest", delegate {
                string prefix = "<tickTelemetry version=\"1\" budget=\"2\" ticks=\"1\" overruns=\"0\" deferred=\"0\" pending=\"0\" alerts=\"0\"";
                string valid = Signed(prefix + "><load value=\"1\" /></tickTelemetry>");
                PureAssert.AreEqual(valid, TickBudgetTelemetryXmlCodec.Write(TickBudgetTelemetryXmlCodec.Read(valid)));
                string[] bodies = {
                    prefix.Replace("budget=\"2\"", "budget=\"0\"") + " />",
                    prefix.Replace("ticks=\"1\"", "ticks=\"0\"") + "><load value=\"1\" /></tickTelemetry>",
                    prefix.Replace("overruns=\"0\"", "overruns=\"2\"") + " />",
                    prefix.Replace("deferred=\"0\"", "deferred=\"2\"") + " />",
                    prefix.Replace("alerts=\"0\"", "alerts=\"1\"") + " />",
                    prefix + "><load value=\"3\" /></tickTelemetry>"
                };
                foreach (string body in bodies)
                {
                    string signed = Signed(body);
                    PureAssert.Throws<FormatException>(delegate { TickBudgetTelemetryXmlCodec.Read(signed); });
                }
            });
            runner.Add("121B XML rejects malformed and noncanonical inputs", delegate {
                string xml = TickBudgetTelemetryXmlCodec.Write(new ZeroAllocationTickBudgetModel(1, 1, new int[5], 1).CaptureTelemetry());
                PureAssert.Throws<ArgumentNullException>(delegate { TickBudgetTelemetryXmlCodec.Read(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { TickBudgetTelemetryXmlCodec.Digest(null); });
                PureAssert.Throws<FormatException>(delegate { TickBudgetTelemetryXmlCodec.Read(xml.Replace("budget=\"1\"", "budget=\"01\"")); });
                PureAssert.Throws<FormatException>(delegate { TickBudgetTelemetryXmlCodec.Read(xml.Replace("version=\"1\"", "version=\"1\" extra=\"x\"")); });
                PureAssert.Throws<FormatException>(delegate { TickBudgetTelemetryXmlCodec.Read(xml.Replace("sha256=\"", "sha256=\"0")); });
                PureAssert.Throws<FormatException>(delegate { TickBudgetTelemetryXmlCodec.Read(" " + xml); });
                PureAssert.Throws<XmlException>(delegate { TickBudgetTelemetryXmlCodec.Read("<!DOCTYPE tickTelemetry [<!ENTITY x '1'>]>" + xml); });
                PureAssert.Throws<FormatException>(delegate { TickBudgetTelemetryXmlCodec.Read(new string('x', 3000001)); });
            });
        }
    }
}
