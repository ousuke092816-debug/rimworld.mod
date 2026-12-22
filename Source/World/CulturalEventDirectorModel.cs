using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum CulturalEventCategory { SeasonalFestival, TechExchangeFair, DiplomaticEnvoy, TradeCaravanBoom, SupplyDisruption, SwarmOmen, SwarmRaidPressure, RecoveryRelief }
    public enum EventSeverityTier { Beneficial, Neutral, MinorCrisis, MajorCrisis }
    public enum EventDirectorPacingMode { Standard, FrontierHard, PeacefulBuilder }

    public sealed class CulturalEventTriggerContext
    {
        public int CurrentDay { get; private set; }
        public ReadOnlyCollection<string> ActiveCultureKeys { get; private set; }
        public int AverageRelationScore { get; private set; }
        public int SwarmThreatIndex { get; private set; }
        public int OccupiedCityCount { get; private set; }
        public int ActiveDlcMask { get; private set; }
        public int DirectCityCount { get; private set; }
        public int DelegatedSiteCount { get; private set; }
        public CulturalEventTriggerContext(int currentDay, IEnumerable<string> activeCultureKeys, int averageRelationScore, int swarmThreatIndex, int occupiedCityCount, int activeDlcMask, int directCityCount, int delegatedSiteCount)
        {
            if (currentDay < 0 || occupiedCityCount < 0 || directCityCount < 0 || delegatedSiteCount < 0 || swarmThreatIndex < 0 || swarmThreatIndex > 100 || averageRelationScore < -100 || averageRelationScore > 100 || activeDlcMask < 0 || (activeDlcMask & ~15) != 0) throw new ArgumentOutOfRangeException("context");
            if (activeCultureKeys == null) throw new ArgumentNullException("activeCultureKeys");
            List<string> keys = new List<string>();
            foreach (string key in activeCultureKeys) { if (String.IsNullOrEmpty(key) || key.Length > 128) throw new ArgumentException("Invalid culture key."); foreach (char c in key) if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9') && c != '_' && c != '-' && c != '.') throw new ArgumentException("Invalid culture key."); keys.Add(key); }
            keys.Sort(StringComparer.Ordinal); for (int i = 1; i < keys.Count; i++) if (keys[i] == keys[i - 1]) throw new ArgumentException("Duplicate culture key.");
            CurrentDay = currentDay; ActiveCultureKeys = keys.AsReadOnly(); AverageRelationScore = averageRelationScore; SwarmThreatIndex = swarmThreatIndex; OccupiedCityCount = occupiedCityCount; ActiveDlcMask = activeDlcMask; DirectCityCount = directCityCount; DelegatedSiteCount = delegatedSiteCount;
        }
    }
    public sealed class ScheduledCulturalEvent
    {
        public string EventId { get; private set; }
        public int Day { get; private set; }
        public CulturalEventCategory Category { get; private set; }
        public EventSeverityTier Severity { get; private set; }
        public string CultureKey { get; private set; }
        public string TitleKey { get; private set; }
        public string DescriptionKey { get; private set; }
        public int DurationDays { get; private set; }
        public int EffectMagnitude { get; private set; }
        public string CauseSeedHash { get; private set; }
        internal ScheduledCulturalEvent(int day, CulturalEventCategory category, EventSeverityTier severity, string culture, int magnitude, string hash)
        { Day = day; Category = category; Severity = severity; CultureKey = culture; TitleKey = "INH_Event_" + category + "_Title"; DescriptionKey = "INH_Event_" + category + "_Description"; DurationDays = category == CulturalEventCategory.SeasonalFestival ? 3 : category == CulturalEventCategory.SupplyDisruption ? 5 : 2; EffectMagnitude = magnitude; CauseSeedHash = hash; EventId = "event_" + hash; }
    }
    public sealed class CulturalEventDirectorConfig
    {
        public int Seed { get; private set; }
        public EventDirectorPacingMode PacingMode { get; private set; }
        public int GlobalMinCooldownDays { get; private set; }
        public int MajorCrisisCooldownDays { get; private set; }
        public int MaxEventsPerQuadrum { get; private set; }
        public int PityReliefAfterConsecutiveCrises { get; private set; }
        public CulturalEventDirectorConfig(int seed, EventDirectorPacingMode pacingMode, int globalMinCooldownDays, int majorCrisisCooldownDays, int maxEventsPerQuadrum, int pityReliefAfterConsecutiveCrises)
        {
            if (!Enum.IsDefined(typeof(EventDirectorPacingMode), pacingMode) || globalMinCooldownDays < 0 || majorCrisisCooldownDays < 0 || maxEventsPerQuadrum < 1 || pityReliefAfterConsecutiveCrises < 1) throw new ArgumentOutOfRangeException("config");
            Seed = seed; PacingMode = pacingMode; GlobalMinCooldownDays = globalMinCooldownDays; MajorCrisisCooldownDays = majorCrisisCooldownDays; MaxEventsPerQuadrum = maxEventsPerQuadrum; PityReliefAfterConsecutiveCrises = pityReliefAfterConsecutiveCrises;
        }
    }
    internal sealed class CulturalDayRecord
    {
        internal CulturalEventTriggerContext Context;
        internal ScheduledCulturalEvent Event;
        internal string Digest;
    }
    internal static class CulturalDirectorUtil
    {
        internal static string Pack(params object[] values) { StringBuilder b = new StringBuilder(); foreach (object value in values) { string s = Convert.ToString(value, CultureInfo.InvariantCulture); b.Append(s.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(s); } return b.ToString(); }
        internal static string Hash(string text) { using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant(); }
        internal static string Context(CulturalEventTriggerContext c) { StringBuilder b = new StringBuilder(Pack(c.CurrentDay, c.AverageRelationScore, c.SwarmThreatIndex, c.OccupiedCityCount, c.ActiveDlcMask, c.DirectCityCount, c.DelegatedSiteCount, c.ActiveCultureKeys.Count)); foreach (string s in c.ActiveCultureKeys) b.Append(Pack(s)); return b.ToString(); }
        internal static string Event(ScheduledCulturalEvent e) { return e == null ? Pack("none") : Pack(e.EventId, e.Day, (int)e.Category, (int)e.Severity, e.CultureKey, e.TitleKey, e.DescriptionKey, e.DurationDays, e.EffectMagnitude, e.CauseSeedHash); }
        internal static int Number(string hash, int offset) { return Int32.Parse(hash.Substring(offset, 7), NumberStyles.HexNumber, CultureInfo.InvariantCulture); }
    }
    public sealed class CulturalEventDirectorEngine
    {
        private readonly List<CulturalDayRecord> records = new List<CulturalDayRecord>();
        private readonly List<ScheduledCulturalEvent> events = new List<ScheduledCulturalEvent>();
        public CulturalEventDirectorConfig Config { get; private set; }
        internal IList<CulturalDayRecord> Records { get { return records.AsReadOnly(); } }
        internal string InitialDigest { get { return CulturalDirectorUtil.Hash(CulturalDirectorUtil.Pack("CulturalDirector-v1", Config.Seed, (int)Config.PacingMode, Config.GlobalMinCooldownDays, Config.MajorCrisisCooldownDays, Config.MaxEventsPerQuadrum, Config.PityReliefAfterConsecutiveCrises)); } }
        internal string Digest { get { return records.Count == 0 ? InitialDigest : records[records.Count - 1].Digest; } }
        public CulturalEventDirectorEngine(CulturalEventDirectorConfig config) { if (config == null) throw new ArgumentNullException("config"); Config = config; }
        // Category cooldowns are in days; relief is prioritized but never bypasses the cap or cooldowns.
        public static int GetCategoryCooldownDays(CulturalEventCategory category)
        { switch (category) { case CulturalEventCategory.SeasonalFestival: return 15; case CulturalEventCategory.TechExchangeFair: return 10; case CulturalEventCategory.DiplomaticEnvoy: return 5; case CulturalEventCategory.TradeCaravanBoom: return 5; case CulturalEventCategory.SupplyDisruption: return 8; case CulturalEventCategory.SwarmOmen: return 6; case CulturalEventCategory.SwarmRaidPressure: return 10; case CulturalEventCategory.RecoveryRelief: return 1; default: throw new ArgumentOutOfRangeException("category"); } }
        public ReadOnlyCollection<ScheduledCulturalEvent> EvaluateDay(CulturalEventTriggerContext context)
        {
            if (context == null) throw new ArgumentNullException("context");
            if (records.Count > 0 && context.CurrentDay <= records[records.Count - 1].Context.CurrentDay) {
                CulturalDayRecord last = records[records.Count - 1]; if (context.CurrentDay != last.Context.CurrentDay || CulturalDirectorUtil.Context(context) != CulturalDirectorUtil.Context(last.Context)) throw new InvalidOperationException("Day moved backwards or context changed for an evaluated day.");
                return Result(last.Event);
            }
            string previous = Digest; string hash = CulturalDirectorUtil.Hash(CulturalDirectorUtil.Pack("roll-v1", Config.Seed, previous, CulturalDirectorUtil.Context(context)));
            ScheduledCulturalEvent chosen = Choose(context, hash);
            CulturalDayRecord record = new CulturalDayRecord(); record.Context = context; record.Event = chosen; record.Digest = CulturalDirectorUtil.Hash(CulturalDirectorUtil.Pack(previous, CulturalDirectorUtil.Context(context), CulturalDirectorUtil.Event(chosen)));
            records.Add(record); if (chosen != null) events.Add(chosen); return Result(chosen);
        }
        private static ReadOnlyCollection<ScheduledCulturalEvent> Result(ScheduledCulturalEvent e) { List<ScheduledCulturalEvent> result = new List<ScheduledCulturalEvent>(); if (e != null) result.Add(e); return result.AsReadOnly(); }
        private ScheduledCulturalEvent Choose(CulturalEventTriggerContext c, string hash)
        {
            int day = c.CurrentDay; int count = 0, crises = 0; ScheduledCulturalEvent last = events.Count == 0 ? null : events[events.Count - 1];
            if (last != null && (long)day - last.Day < Config.GlobalMinCooldownDays) return null;
            foreach (ScheduledCulturalEvent e in events) if (e.Day / 15 == day / 15) count++;
            if (count >= Config.MaxEventsPerQuadrum) return null;
            for (int i = events.Count - 1; i >= 0 && (events[i].Severity == EventSeverityTier.MinorCrisis || events[i].Severity == EventSeverityTier.MajorCrisis); i--) crises++;
            bool pity = crises >= Config.PityReliefAfterConsecutiveCrises;
            int roll = CulturalDirectorUtil.Number(hash, 0) % 100;
            if (!pity && roll >= (Config.PacingMode == EventDirectorPacingMode.FrontierHard ? 65 : Config.PacingMode == EventDirectorPacingMode.PeacefulBuilder ? 40 : 50)) return null;
            List<CulturalEventCategory> options = new List<CulturalEventCategory>();
            if (pity) options.Add(CulturalEventCategory.RecoveryRelief);
            else {
                if (c.ActiveCultureKeys.Count > 0) { if (day % 15 < 5) options.Add(CulturalEventCategory.SeasonalFestival); if (c.AverageRelationScore >= 0 && c.DirectCityCount > 0) options.Add(CulturalEventCategory.TechExchangeFair); if (c.AverageRelationScore > -50) options.Add(CulturalEventCategory.DiplomaticEnvoy); }
                if (c.AverageRelationScore >= 0 && (c.DirectCityCount > 0 || c.DelegatedSiteCount > 0)) options.Add(CulturalEventCategory.TradeCaravanBoom);
                if (c.OccupiedCityCount > 0 || c.DelegatedSiteCount > 0) options.Add(CulturalEventCategory.SupplyDisruption);
                if (c.SwarmThreatIndex >= 20) options.Add(CulturalEventCategory.SwarmOmen);
                if (c.SwarmThreatIndex >= 50) options.Add(CulturalEventCategory.SwarmRaidPressure);
                if (last != null && (last.Category == CulturalEventCategory.SupplyDisruption || last.Category == CulturalEventCategory.SwarmRaidPressure)) options.Add(CulturalEventCategory.RecoveryRelief);
            }
            if (options.Count == 0) return null;
            int start = CulturalDirectorUtil.Number(hash, 7) % options.Count;
            for (int n = 0; n < options.Count; n++) {
                CulturalEventCategory category = options[(start + n) % options.Count]; bool allowed = true;
                for (int i = events.Count - 1; i >= 0; i--) if (events[i].Category == category) { if ((long)day - events[i].Day < GetCategoryCooldownDays(category)) allowed = false; break; }
                EventSeverityTier severity = category == CulturalEventCategory.SwarmRaidPressure && c.SwarmThreatIndex >= 75 ? EventSeverityTier.MajorCrisis : category == CulturalEventCategory.SwarmRaidPressure || category == CulturalEventCategory.SupplyDisruption ? EventSeverityTier.MinorCrisis : category == CulturalEventCategory.SwarmOmen || category == CulturalEventCategory.DiplomaticEnvoy ? EventSeverityTier.Neutral : EventSeverityTier.Beneficial;
                if (severity == EventSeverityTier.MajorCrisis) { if (last != null && last.Severity == EventSeverityTier.MajorCrisis) allowed = false; for (int i = events.Count - 1; i >= 0; i--) if (events[i].Severity == EventSeverityTier.MajorCrisis) { if ((long)day - events[i].Day < Config.MajorCrisisCooldownDays) allowed = false; break; } }
                if (!allowed) continue;
                string culture = c.ActiveCultureKeys.Count == 0 ? "" : c.ActiveCultureKeys[CulturalDirectorUtil.Number(hash, 14) % c.ActiveCultureKeys.Count];
                int magnitude = 1 + CulturalDirectorUtil.Number(hash, 21) % 5;
                return new ScheduledCulturalEvent(day, category, severity, culture, magnitude, hash);
            }
            return null;
        }
        public ReadOnlyCollection<ScheduledCulturalEvent> ResolveActiveEventsAtDay(int day)
        { if (day < 0) throw new ArgumentOutOfRangeException("day"); List<ScheduledCulturalEvent> result = new List<ScheduledCulturalEvent>(); foreach (ScheduledCulturalEvent e in events) if (e.Day <= day && (long)day < (long)e.Day + e.DurationDays) result.Add(e); return result.AsReadOnly(); }
        public bool VerifyIntegrity()
        {
            try { CulturalEventDirectorEngine replay = new CulturalEventDirectorEngine(Config); foreach (CulturalDayRecord r in records) { replay.EvaluateDay(r.Context); CulturalDayRecord actual = replay.records[replay.records.Count - 1]; if (actual.Digest != r.Digest || CulturalDirectorUtil.Event(actual.Event) != CulturalDirectorUtil.Event(r.Event)) return false; } if (replay.events.Count != events.Count) return false; for (int i = 0; i < events.Count; i++) if (CulturalDirectorUtil.Event(replay.events[i]) != CulturalDirectorUtil.Event(events[i])) return false; return true; } catch (Exception) { return false; }
        }
    }
    public static class CulturalEventDirectorXmlCodec
    {
        private static void Attribute(XmlWriter writer, string name, object value) { writer.WriteAttributeString(name, Convert.ToString(value, CultureInfo.InvariantCulture)); }
        public static string ExportXml(CulturalEventDirectorEngine engine)
        {
            if (engine == null) throw new ArgumentNullException("engine"); if (!engine.VerifyIntegrity()) throw new InvalidOperationException("Invalid director state.");
            StringBuilder buffer = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings(); settings.OmitXmlDeclaration = true; settings.Indent = false; settings.NewLineHandling = NewLineHandling.Entitize;
            using (XmlWriter w = XmlWriter.Create(buffer, settings)) {
                CulturalEventDirectorConfig c = engine.Config; w.WriteStartElement("CulturalEventDirector"); Attribute(w, "Version", 1); Attribute(w, "Seed", c.Seed); Attribute(w, "PacingMode", (int)c.PacingMode); Attribute(w, "GlobalMinCooldownDays", c.GlobalMinCooldownDays); Attribute(w, "MajorCrisisCooldownDays", c.MajorCrisisCooldownDays); Attribute(w, "MaxEventsPerQuadrum", c.MaxEventsPerQuadrum); Attribute(w, "PityReliefAfterConsecutiveCrises", c.PityReliefAfterConsecutiveCrises); Attribute(w, "StateDigest", engine.Digest);
                foreach (CulturalDayRecord r in engine.Records) {
                    CulturalEventTriggerContext x = r.Context; w.WriteStartElement("Day"); Attribute(w, "Value", x.CurrentDay); Attribute(w, "AverageRelationScore", x.AverageRelationScore); Attribute(w, "SwarmThreatIndex", x.SwarmThreatIndex); Attribute(w, "OccupiedCityCount", x.OccupiedCityCount); Attribute(w, "ActiveDlcMask", x.ActiveDlcMask); Attribute(w, "DirectCityCount", x.DirectCityCount); Attribute(w, "DelegatedSiteCount", x.DelegatedSiteCount); Attribute(w, "Digest", r.Digest);
                    foreach (string key in x.ActiveCultureKeys) { w.WriteStartElement("Culture"); Attribute(w, "Key", key); w.WriteEndElement(); }
                    if (r.Event != null) { ScheduledCulturalEvent e = r.Event; w.WriteStartElement("Event"); Attribute(w, "EventId", e.EventId); Attribute(w, "Day", e.Day); Attribute(w, "Category", (int)e.Category); Attribute(w, "Severity", (int)e.Severity); Attribute(w, "CultureKey", e.CultureKey); Attribute(w, "TitleKey", e.TitleKey); Attribute(w, "DescriptionKey", e.DescriptionKey); Attribute(w, "DurationDays", e.DurationDays); Attribute(w, "EffectMagnitude", e.EffectMagnitude); Attribute(w, "CauseSeedHash", e.CauseSeedHash); w.WriteEndElement(); }
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            return buffer.ToString();
        }
        private static int IntAttribute(XmlElement element, string name) { int value; if (!element.HasAttribute(name) || !Int32.TryParse(element.GetAttribute(name), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value)) throw new FormatException("Invalid " + name); return value; }
        public static CulturalEventDirectorEngine ImportXml(string xml)
        {
            if (xml == null) throw new ArgumentNullException("xml");
            XmlReaderSettings settings = new XmlReaderSettings(); settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null; settings.MaxCharactersInDocument = 10000000;
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
            using (StringReader sr = new StringReader(xml)) using (XmlReader reader = XmlReader.Create(sr, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "CulturalEventDirector" || root.NamespaceURI.Length != 0 || IntAttribute(root, "Version") != 1) throw new FormatException("Invalid director root.");
            CulturalEventDirectorConfig config = new CulturalEventDirectorConfig(IntAttribute(root, "Seed"), (EventDirectorPacingMode)IntAttribute(root, "PacingMode"), IntAttribute(root, "GlobalMinCooldownDays"), IntAttribute(root, "MajorCrisisCooldownDays"), IntAttribute(root, "MaxEventsPerQuadrum"), IntAttribute(root, "PityReliefAfterConsecutiveCrises"));
            CulturalEventDirectorEngine engine = new CulturalEventDirectorEngine(config);
            foreach (XmlNode node in root.ChildNodes) {
                XmlElement day = node as XmlElement; if (day == null || day.Name != "Day" || day.NamespaceURI.Length != 0) throw new FormatException("Unexpected node.");
                List<string> keys = new List<string>(); foreach (XmlNode child in day.ChildNodes) { XmlElement item = child as XmlElement; if (item == null || item.NamespaceURI.Length != 0 || (item.Name != "Culture" && item.Name != "Event")) throw new FormatException("Unexpected day content."); if (item.Name == "Culture") keys.Add(item.GetAttribute("Key")); }
                CulturalEventTriggerContext context = new CulturalEventTriggerContext(IntAttribute(day, "Value"), keys, IntAttribute(day, "AverageRelationScore"), IntAttribute(day, "SwarmThreatIndex"), IntAttribute(day, "OccupiedCityCount"), IntAttribute(day, "ActiveDlcMask"), IntAttribute(day, "DirectCityCount"), IntAttribute(day, "DelegatedSiteCount")); engine.EvaluateDay(context);
            }
            // Canonical comparison validates every field, ordering, all chained digests and state digest.
            if (!engine.VerifyIntegrity() || !String.Equals(ExportXml(engine), xml, StringComparison.Ordinal)) throw new FormatException("Invalid or noncanonical director state.");
            return engine;
        }
    }
}
