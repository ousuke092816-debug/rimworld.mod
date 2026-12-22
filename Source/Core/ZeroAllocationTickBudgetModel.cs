using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public enum TickBudgetLayer { World, DelegatedColony, Logistics, Diplomacy, Alert }

    // Each item is one indivisible unit. The caller commits it only after successful work.
    public sealed class ZeroAllocationTickBudgetModel
    {
        private readonly int budget, stride;
        private readonly int[] starts, counts, loads;
        private readonly long[] pending;
        private int cursor, used, sampleCount, sampleNext, offered = -1;
        private long tick, backlog, alertBacklog, overruns, deferredAlertTicks;
        private bool active;

        public ZeroAllocationTickBudgetModel(int budget, int stride, int[] layerEntityCounts, int historyCapacity)
        {
            if (budget < 1 || stride < 1 || layerEntityCounts == null || layerEntityCounts.Length != 5 || historyCapacity < 1 || historyCapacity > 100000)
                throw new ArgumentException("Invalid tick budget configuration.");
            this.budget = budget;
            this.stride = stride;
            counts = (int[])layerEntityCounts.Clone();
            starts = new int[5];
            int total = 0;
            for (int i = 0; i < 5; i++)
            {
                if (counts[i] < 0 || counts[i] > 100000 - total) throw new ArgumentException("Too many entities.");
                starts[i] = total;
                total += counts[i];
            }
            pending = new long[total];
            loads = new int[historyCapacity];
        }

        public long CompletedTicks { get { return tick; } }
        public long PendingUnits { get { return backlog; } }
        public long PendingAlertUnits { get { return alertBacklog; } }
        public int UsedUnits { get { return used; } }
        public int Budget { get { return budget; } }

        // Tick zero starts with bucket zero. All due occurrences are retained, even under overload.
        public void BeginTick()
        {
            if (active) throw new InvalidOperationException("Tick already active.");
            if (tick == long.MaxValue || overruns == long.MaxValue || deferredAlertTicks == long.MaxValue)
                throw new InvalidOperationException("Telemetry counter exhausted.");
            int bucket = (int)(tick % stride);
            long add = 0, alerts = 0;
            for (int layer = 0; layer < 5; layer++)
            {
                for (int entity = bucket; entity < counts[layer]; )
                {
                    if (pending[starts[layer] + entity] == long.MaxValue) throw new InvalidOperationException("Pending counter exhausted.");
                    add++;
                    if (layer == 4) alerts++;
                    if (stride > counts[layer] - 1 - entity) break;
                    entity += stride;
                }
            }
            if (backlog > long.MaxValue - add || alertBacklog > long.MaxValue - alerts) throw new InvalidOperationException("Backlog exhausted.");
            for (int layer = 0; layer < 5; layer++)
                for (int entity = bucket; entity < counts[layer]; )
                {
                    pending[starts[layer] + entity]++;
                    if (stride > counts[layer] - 1 - entity) break;
                    entity += stride;
                }
            backlog += add;
            alertBacklog += alerts;
            used = 0;
            active = true;
            if (backlog > budget) overruns++;
        }

        // A returned item remains pending until CompleteWork; retrying after failure is safe.
        public bool TryGetWork(out TickBudgetLayer layer, out int entityIndex)
        {
            if (!active) throw new InvalidOperationException("No active tick.");
            layer = TickBudgetLayer.World;
            entityIndex = 0;
            if (offered < 0 && used < budget && backlog != 0)
            {
                int index = cursor;
                for (int visited = 0; visited < pending.Length; visited++)
                {
                    if (pending[index] != 0) { offered = index; break; }
                    index++;
                    if (index == pending.Length) index = 0;
                }
            }
            if (offered < 0) return false;
            int which = 4;
            while (offered < starts[which]) which--;
            layer = (TickBudgetLayer)which;
            entityIndex = offered - starts[which];
            return true;
        }

        public void CompleteWork()
        {
            if (!active || offered < 0) throw new InvalidOperationException("No offered work.");
            pending[offered]--;
            backlog--;
            if (offered >= starts[4]) alertBacklog--;
            cursor = offered + 1;
            if (cursor == pending.Length) cursor = 0;
            offered = -1;
            used++;
        }

        // Outstanding work may be retried next tick, including a failed offer.
        public void EndTick()
        {
            if (!active) throw new InvalidOperationException("No active tick.");
            offered = -1;
            if (alertBacklog != 0) deferredAlertTicks++;
            loads[sampleNext] = used;
            sampleNext = (sampleNext + 1) % loads.Length;
            if (sampleCount < loads.Length) sampleCount++;
            tick++;
            active = false;
        }

        public TickBudgetTelemetry CaptureTelemetry()
        {
            if (active) throw new InvalidOperationException("Finish tick before capture.");
            int[] samples = new int[sampleCount];
            int first = sampleCount == loads.Length ? sampleNext : 0;
            for (int i = 0; i < sampleCount; i++) samples[i] = loads[(first + i) % loads.Length];
            return new TickBudgetTelemetry(budget, tick, overruns, deferredAlertTicks, backlog, alertBacklog, samples);
        }
    }

    public sealed class TickBudgetTelemetry
    {
        private readonly int[] samples;
        public int Budget { get; private set; }
        public long Ticks { get; private set; }
        public long Overruns { get; private set; }
        public long DeferredAlertTicks { get; private set; }
        public long Pending { get; private set; }
        public long PendingAlerts { get; private set; }
        public int SampleCount { get { return samples.Length; } }
        public int GetSample(int index) { return samples[index]; }

        internal TickBudgetTelemetry(int budget, long ticks, long overruns, long deferred, long pending, long alerts, int[] samples)
        {
            if (budget < 1 || ticks < 0 || overruns < 0 || overruns > ticks || deferred < 0 || deferred > ticks || pending < 0 || alerts < 0 || alerts > pending || samples.Length > 100000 || samples.Length > ticks)
                throw new FormatException("Invalid telemetry counters.");
            for (int i = 0; i < samples.Length; i++) if (samples[i] < 0 || samples[i] > budget) throw new FormatException("Invalid load.");
            Budget = budget; Ticks = ticks; Overruns = overruns; DeferredAlertTicks = deferred; Pending = pending; PendingAlerts = alerts;
            this.samples = (int[])samples.Clone();
        }
        public int Percentile(int percentile)
        {
            if (percentile < 1 || percentile > 100) throw new ArgumentOutOfRangeException("percentile");
            if (samples.Length == 0) return 0;
            int[] sorted = (int[])samples.Clone();
            Array.Sort(sorted);
            return sorted[(int)(((long)percentile * sorted.Length + 99) / 100) - 1];
        }
        public int P50 { get { return Percentile(50); } }
        public int P95 { get { return Percentile(95); } }
        public int P99 { get { return Percentile(99); } }
    }

    public static class TickBudgetTelemetryXmlCodec
    {
        private static string Number(long value) { return value.ToString(CultureInfo.InvariantCulture); }
        private static string Payload(TickBudgetTelemetry t, string digest)
        {
            StringBuilder b = new StringBuilder();
            XmlWriterSettings s = new XmlWriterSettings();
            s.OmitXmlDeclaration = true;
            using (XmlWriter w = XmlWriter.Create(b, s))
            {
                w.WriteStartElement("tickTelemetry");
                w.WriteAttributeString("version", "1");
                w.WriteAttributeString("budget", Number(t.Budget));
                w.WriteAttributeString("ticks", Number(t.Ticks));
                w.WriteAttributeString("overruns", Number(t.Overruns));
                w.WriteAttributeString("deferred", Number(t.DeferredAlertTicks));
                w.WriteAttributeString("pending", Number(t.Pending));
                w.WriteAttributeString("alerts", Number(t.PendingAlerts));
                if (digest != null) w.WriteAttributeString("sha256", digest);
                for (int i = 0; i < t.SampleCount; i++)
                {
                    w.WriteStartElement("load");
                    w.WriteAttributeString("value", Number(t.GetSample(i)));
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        public static string Digest(TickBudgetTelemetry telemetry)
        {
            if (telemetry == null) throw new ArgumentNullException("telemetry");
            byte[] bytes = Encoding.UTF8.GetBytes(Payload(telemetry, null));
            byte[] hash;
            using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(bytes);
            StringBuilder b = new StringBuilder(64);
            for (int i = 0; i < hash.Length; i++) b.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
            return b.ToString();
        }
        public static string Write(TickBudgetTelemetry telemetry)
        {
            return Payload(telemetry, Digest(telemetry));
        }
        private static long Parse(string text)
        {
            long n;
            if (!long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out n) || Number(n) != text) throw new FormatException("Invalid integer.");
            return n;
        }
        public static TickBudgetTelemetry Read(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            if (xml.Length > 3000000) throw new FormatException("Telemetry too large.");
            XmlReaderSettings s = new XmlReaderSettings();
            s.DtdProcessing = DtdProcessing.Prohibit;
            s.XmlResolver = null;
            s.MaxCharactersInDocument = 3000000;
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            using (StringReader sr = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(sr, s)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "tickTelemetry" || root.Attributes.Count != 8 || root.GetAttribute("version") != "1") throw new FormatException("Invalid telemetry root.");
            long budget = Parse(root.GetAttribute("budget"));
            if (budget > int.MaxValue) throw new FormatException("Invalid budget.");
            int[] samples = new int[root.ChildNodes.Count];
            if (samples.Length > 100000) throw new FormatException("Too many samples.");
            for (int i = 0; i < samples.Length; i++)
            {
                XmlElement e = root.ChildNodes[i] as XmlElement;
                if (e == null || e.Name != "load" || e.Attributes.Count != 1 || e.HasChildNodes) throw new FormatException("Invalid sample.");
                long n = Parse(e.GetAttribute("value"));
                if (n > int.MaxValue) throw new FormatException("Invalid load.");
                samples[i] = (int)n;
            }
            TickBudgetTelemetry result = new TickBudgetTelemetry((int)budget, Parse(root.GetAttribute("ticks")), Parse(root.GetAttribute("overruns")), Parse(root.GetAttribute("deferred")), Parse(root.GetAttribute("pending")), Parse(root.GetAttribute("alerts")), samples);
            if (Write(result) != xml) throw new FormatException("Invalid digest or noncanonical telemetry.");
            return result;
        }
    }
}
