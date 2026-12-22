using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public enum RuntimeTickSubsystem { WorldDaily, AiUpdate, CulturalEvent, SwarmPressure, DelegatedLife }

    public sealed class WorldDayFailure : Exception
    {
        internal const string Prefix = "WorldDaily/v1/";
        public WorldDayFailure(int day, Exception cause)
            : base(Prefix + day.ToString(CultureInfo.InvariantCulture), cause) { }
    }
    // Callbacks must complete atomically; faults require explicit recovery before resuming.
    public sealed class RuntimeTickSchedulerEngine
    {
        private readonly long[] intervals = new long[5];
        private readonly long[] cursors = new long[5];
        private readonly string[] faults = new string[5];
        private readonly Action<long>[] handlers = new Action<long>[5];
        public int MaxCatchUpStepsPerTick { get; private set; }
        public bool IsTickInProgress { get; private set; }
        public bool IsSavingInProgress { get; private set; }
        public long LastObservedTick { get; private set; }
        public string StateDigest { get { return RuntimeTickSchedulerXmlCodec.Digest(this); } }
        public RuntimeTickSchedulerEngine(long startTick, int cap, long world, long ai, long cultural, long swarm, long life)
        {
            if (startTick < 0 || cap < 1) throw new ArgumentOutOfRangeException("startTick");
            long[] input = { world, ai, cultural, swarm, life };
            for (int i = 0; i < 5; i++) { if (input[i] <= 0) throw new ArgumentOutOfRangeException("interval"); intervals[i] = input[i]; cursors[i] = startTick; }
            LastObservedTick = startTick; MaxCatchUpStepsPerTick = cap;
        }
        private static int Index(RuntimeTickSubsystem subsystem) { int i = (int)subsystem; if (i < 0 || i >= 5) throw new ArgumentOutOfRangeException("subsystem"); return i; }
        public long GetInterval(RuntimeTickSubsystem subsystem) { return intervals[Index(subsystem)]; }
        public long GetCursor(RuntimeTickSubsystem subsystem) { return cursors[Index(subsystem)]; }
        public string GetFault(RuntimeTickSubsystem subsystem) { return faults[Index(subsystem)]; }
        public Action<long> GetHandler(RuntimeTickSubsystem subsystem) { return handlers[Index(subsystem)]; }
        public void SetHandler(RuntimeTickSubsystem subsystem, Action<long> handler)
        { if (IsTickInProgress || IsSavingInProgress) throw new InvalidOperationException("Scheduler is busy."); handlers[Index(subsystem)] = handler; }
        public void Resume(RuntimeTickSubsystem subsystem)
        {
            if (IsTickInProgress || IsSavingInProgress) throw new InvalidOperationException("Scheduler is busy.");
            int i = Index(subsystem);
            if (subsystem == RuntimeTickSubsystem.WorldDaily && faults[i] != null &&
                faults[i].StartsWith(WorldDayFailure.Prefix, StringComparison.Ordinal))
                throw new InvalidOperationException("Reconcile the campaign day first.");
            faults[i] = null;
        }

        public void ReconcileWorldDay(int before, int verifiedDay)
        {
            int i = Index(RuntimeTickSubsystem.WorldDaily);
            if (IsTickInProgress || IsSavingInProgress || before < 0 ||
                faults[i] != WorldDayFailure.Prefix + before.ToString(CultureInfo.InvariantCulture) ||
                cursors[i] > LastObservedTick - intervals[i])
                throw new InvalidOperationException("No matching failed world day.");
            if (verifiedDay != before)
            {
                if ((long)verifiedDay != (long)before + 1) throw new InvalidOperationException("Unexpected campaign day.");
                cursors[i] += intervals[i];
            }
            faults[i] = null;
        }
        public void BeginSaving()
        { if (IsSavingInProgress || IsTickInProgress) throw new InvalidOperationException("Scheduler is busy."); IsSavingInProgress = true; }
        public void EndSaving() { if (!IsSavingInProgress) throw new InvalidOperationException("Scheduler is not saving."); IsSavingInProgress = false; }
        public int Tick(long tick)
        {
            if (IsTickInProgress || IsSavingInProgress) return 0;
            if (tick < LastObservedTick) throw new ArgumentOutOfRangeException("tick");
            LastObservedTick = tick; IsTickInProgress = true; int steps = 0;
            try {
                while (steps < MaxCatchUpStepsPerTick) {
                    int selected = -1; long earliest = Int64.MaxValue;
                    for (int i = 0; i < 5; i++) {
                        if (handlers[i] == null || faults[i] != null || cursors[i] > Int64.MaxValue - intervals[i]) continue;
                        long due = cursors[i] + intervals[i];
                        if (due <= tick && (selected < 0 || due < earliest)) { selected = i; earliest = due; }
                    }
                    if (selected < 0) break;
                    steps++;
                    try { handlers[selected](earliest); cursors[selected] = earliest; }
                    catch (WorldDayFailure ex) { faults[selected] = ex.Message; }
                    catch (Exception ex) { string message = ex.GetType().FullName + ": " + ex.Message; faults[selected] = message.Length > 1024 ? message.Substring(0, 1024) : message; }
                }
            } finally { IsTickInProgress = false; }
            return steps;
        }
        internal void Restore(int index, long cursor, string fault)
        { if (cursor < 0 || cursor > LastObservedTick || fault != null && (fault.Length == 0 || fault.Length > 1024)) throw new FormatException("Invalid scheduler state."); cursors[index] = cursor; faults[index] = fault; }
        internal void RestoreObserved(long tick) { if (tick < 0) throw new FormatException("Invalid scheduler clock."); LastObservedTick = tick; }
    }

    public static class RuntimeTickSchedulerXmlCodec
    {
        private static string Hash(string text) { using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant(); }
        private static string Payload(RuntimeTickSchedulerEngine engine)
        {
            StringBuilder b = new StringBuilder(); b.Append(engine.LastObservedTick.ToString(CultureInfo.InvariantCulture)).Append('|').Append(engine.MaxCatchUpStepsPerTick.ToString(CultureInfo.InvariantCulture));
            for (int i = 0; i < 5; i++) { RuntimeTickSubsystem s = (RuntimeTickSubsystem)i; string fault = engine.GetFault(s); b.Append('|').Append(engine.GetInterval(s).ToString(CultureInfo.InvariantCulture)).Append('|').Append(engine.GetCursor(s).ToString(CultureInfo.InvariantCulture)).Append('|').Append(fault == null ? "-" : Convert.ToBase64String(Encoding.UTF8.GetBytes(fault))); }
            return b.ToString();
        }
        public static string Digest(RuntimeTickSchedulerEngine engine) { if (engine == null) throw new ArgumentNullException("engine"); if (engine.IsTickInProgress) throw new InvalidOperationException("Tick is in progress."); return Hash(Payload(engine)); }
        public static string Serialize(RuntimeTickSchedulerEngine engine)
        { string digest = Digest(engine); return "<RuntimeTickScheduler Version=\"1\" StateDigest=\"" + digest + "\">" + Payload(engine) + "</RuntimeTickScheduler>"; }
        private static long Number(string s) { long n; if (!Int64.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out n) || n < 0 || n.ToString(CultureInfo.InvariantCulture) != s) throw new FormatException("Invalid scheduler number."); return n; }
        public static RuntimeTickSchedulerEngine Deserialize(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 24576;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
            using (StringReader input = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (doc.ChildNodes.Count != 1 || root == null || root.Name != "RuntimeTickScheduler" || root.Attributes.Count != 2 || root.GetAttribute("Version") != "1" || root.ChildNodes.Count != 1 || root.FirstChild.NodeType != XmlNodeType.Text) throw new FormatException("Invalid scheduler XML.");
            string payload = root.InnerText; if (root.GetAttribute("StateDigest") != Hash(payload)) throw new FormatException("Scheduler digest mismatch.");
            string[] fields = payload.Split('|'); if (fields.Length != 17) throw new FormatException("Invalid scheduler fields.");
            long observed = Number(fields[0]); long cap = Number(fields[1]); if (cap < 1 || cap > Int32.MaxValue) throw new FormatException("Invalid catch-up cap.");
            long[] interval = new long[5]; for (int i = 0; i < 5; i++) interval[i] = Number(fields[2 + i * 3]);
            RuntimeTickSchedulerEngine engine = new RuntimeTickSchedulerEngine(0, (int)cap, interval[0], interval[1], interval[2], interval[3], interval[4]); engine.RestoreObserved(observed);
            for (int i = 0; i < 5; i++) { string encoded = fields[4 + i * 3]; string fault = encoded == "-" ? null : new UTF8Encoding(false, true).GetString(Convert.FromBase64String(encoded)); engine.Restore(i, Number(fields[3 + i * 3]), fault); }
            if (Payload(engine) != payload) throw new FormatException("Noncanonical scheduler state."); return engine;
        }
    }
}
