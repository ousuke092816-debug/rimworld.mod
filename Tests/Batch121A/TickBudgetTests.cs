using System;
using System.Diagnostics;
using System.Xml;
using Inheritance.Core;

internal static class TickBudgetTests
{
    private static int checks;
    private static void Check(bool condition, string message)
    {
        checks++;
        if (!condition) throw new Exception(message);
    }
    private static void Reject(string xml)
    {
        bool rejected = false;
        try { TickBudgetTelemetryXmlCodec.Read(xml); }
        catch (FormatException) { rejected = true; }
        catch (XmlException) { rejected = true; }
        Check(rejected, "XML must be rejected");
    }
    private static void Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        ZeroAllocationTickBudgetModel m = new ZeroAllocationTickBudgetModel(120, 20, new int[] { 0, 2400, 0, 0, 0 }, 20);
        int[] seen = new int[2400];
        for (int tick = 0; tick < 20; tick++)
        {
            m.BeginTick();
            TickBudgetLayer layer; int index; int count = 0;
            while (m.TryGetWork(out layer, out index))
            {
                Check(layer == TickBudgetLayer.DelegatedColony && index % 20 == tick, "bucket selection");
                seen[index]++; count++; m.CompleteWork();
            }
            Check(count == 120 && m.PendingUnits == 0, "budget and no backlog");
            m.EndTick();
        }
        for (int i = 0; i < seen.Length; i++) Check(seen[i] == 1, "every resident served");
        TickBudgetTelemetry t = m.CaptureTelemetry();
        Check(t.Ticks == 20 && t.Overruns == 0 && t.P50 == 120 && t.P95 == 120 && t.P99 == 120, "telemetry");
        string xml = TickBudgetTelemetryXmlCodec.Write(t);
        TickBudgetTelemetry copy = TickBudgetTelemetryXmlCodec.Read(xml);
        Check(TickBudgetTelemetryXmlCodec.Write(copy) == xml && TickBudgetTelemetryXmlCodec.Digest(copy).Length == 64, "codec roundtrip");
        Reject(xml.Replace("budget=\"120\"", "budget=\"121\""));
        Reject(xml.Replace("version=\"1\"", "version=\"2\""));
        Reject(xml.Replace("<load", "<unexpected"));
        Reject("<!DOCTYPE tickTelemetry [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + xml);
        Reject(xml + " ");
        Reject(xml.Replace("ticks=\"20\"", "ticks=\"020\""));

        m = new ZeroAllocationTickBudgetModel(3, 1, new int[] { 2, 2, 2, 2, 2 }, 4);
        int[,] visits = new int[5, 2];
        for (int tick = 0; tick < 20; tick++)
        {
            m.BeginTick(); TickBudgetLayer layer; int index; int n = 0;
            while (m.TryGetWork(out layer, out index))
            {
                visits[(int)layer, index]++; n++; m.CompleteWork();
            }
            Check(n == 3, "enforce limit");
            m.EndTick();
        }
        for (int layer = 0; layer < 5; layer++)
            for (int i = 0; i < 2; i++) Check(visits[layer, i] == 6, "round robin fairness");
        t = m.CaptureTelemetry();
        Check(t.Ticks == 20 && t.Overruns == 20 && t.Pending == 140 && t.PendingAlerts == 28 && t.DeferredAlertTicks > 0, "backlog conserved");
        Check(t.SampleCount == 4 && t.P99 == 3, "bounded rolling history");
        Check(TickBudgetTelemetryXmlCodec.Write(TickBudgetTelemetryXmlCodec.Read(TickBudgetTelemetryXmlCodec.Write(t))) == TickBudgetTelemetryXmlCodec.Write(t), "backlog codec");

        m = new ZeroAllocationTickBudgetModel(1, 3, new int[] { 1, 0, 0, 0, 0 }, 3);
        m.BeginTick(); TickBudgetLayer l1, l2; int a, b;
        Check(m.TryGetWork(out l1, out a) && m.TryGetWork(out l2, out b) && l1 == l2 && a == b && m.PendingUnits == 1, "offer retains work");
        m.EndTick(); m.BeginTick();
        Check(m.TryGetWork(out l1, out a), "failed work retry");
        m.CompleteWork(); m.EndTick(); m.BeginTick(); m.EndTick();
        t = m.CaptureTelemetry();
        Check(t.P50 == 0 && t.P95 == 1 && t.P99 == 1 && t.Pending == 0, "nearest rank percentiles");
        m = new ZeroAllocationTickBudgetModel(1, int.MaxValue, new int[] { 0, 0, 0, 0, 0 }, 1);
        m.BeginTick(); Check(!m.TryGetWork(out l1, out a), "empty"); m.EndTick();
        m = new ZeroAllocationTickBudgetModel(120, 20, new int[] { 0, 2400, 0, 0, 0 }, 20);
        for (int tick = 0; tick < 40; tick++)
        {
            m.BeginTick();
            while (m.TryGetWork(out l1, out a)) m.CompleteWork();
            m.EndTick();
        }
        long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
        for (int tick = 0; tick < 200; tick++)
        {
            m.BeginTick();
            while (m.TryGetWork(out l1, out a)) m.CompleteWork();
            m.EndTick();
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
        Check(allocated == 0, "hot-path managed allocations: " + allocated);
        watch.Stop();
        Console.WriteLine("Batch121A: {0} checks passed in {1} ms", checks, watch.ElapsedMilliseconds);
    }
}
