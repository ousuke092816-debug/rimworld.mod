using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Inheritance.World
{
    public enum DiplomacyStance { Allied = 0, NonAggression = 1, Neutral = 2, Tense = 3, Hostile = 4, Truce = 5 }
    public enum CityGovernanceStatus { Normal = 0, Occupied = 1, Evacuated = 2 }
    public enum ReductionThreatPhase { Dormant = 0, Scouting = 1, Raiding = 2, Siege = 3, Cataclysm = 4 }
    public sealed class WorldBaselineNation
    {
        public string NationId { get; private set; }
        public string GenerationKey { get; private set; }
        public string CultureKey { get; private set; }
        public string Name { get; private set; }
        public string OriginalCapitalCityId { get; private set; }
        public WorldBaselineNation(string nationId, string generationKey, string cultureKey, string name, string originalCapitalCityId)
        {
            NationId = nationId;
            GenerationKey = generationKey;
            CultureKey = cultureKey;
            Name = name;
            OriginalCapitalCityId = originalCapitalCityId;
        }
    }
    public sealed class WorldBaselineCity
    {
        public string CityId { get; private set; }
        public string GenerationKey { get; private set; }
        public string CultureKey { get; private set; }
        public string InitialOwnerNationId { get; private set; }
        public int InitialLevel { get; private set; }
        public WorldBaselineCity(string cityId, string generationKey, string cultureKey, string initialOwnerNationId, int initialLevel)
        {
            CityId = cityId;
            GenerationKey = generationKey;
            CultureKey = cultureKey;
            InitialOwnerNationId = initialOwnerNationId;
            InitialLevel = initialLevel;
        }
    }
    public sealed class DiplomacyRelationSnapshot
    {
        public string NationA { get; private set; }
        public string NationB { get; private set; }
        public DiplomacyStance Stance { get; private set; }
        public int Goodwill { get; private set; }
        public long TruceUntilTick { get; private set; }
        public long LastChangedTick { get; private set; }
        public string LastCause { get; private set; }
        public bool CoalitionCeasefire { get; private set; }
        internal DiplomacyRelationSnapshot(string nationA, string nationB, DiplomacyStance stance, int goodwill, long truceUntilTick, long lastChangedTick, string lastCause, bool coalitionCeasefire)
        {
            NationA = nationA;
            NationB = nationB;
            Stance = stance;
            Goodwill = goodwill;
            TruceUntilTick = truceUntilTick;
            LastChangedTick = lastChangedTick;
            LastCause = lastCause;
            CoalitionCeasefire = coalitionCeasefire;
        }
    }
    public sealed class DiplomacyTransitionRecord
    {
        public string Cause { get; private set; }
        public string NationA { get; private set; }
        public string NationB { get; private set; }
        public DiplomacyStance OldStance { get; private set; }
        public DiplomacyStance NewStance { get; private set; }
        public int OldGoodwill { get; private set; }
        public int NewGoodwill { get; private set; }
        public long TruceUntilTick { get; private set; }
        public long Tick { get; private set; }
        public string Digest { get; private set; }
        internal DiplomacyTransitionRecord(string cause, string nationA, string nationB, DiplomacyStance oldStance, DiplomacyStance newStance, int oldGoodwill, int newGoodwill, long truceUntilTick, long tick, string digest)
        {
            Cause = cause;
            NationA = nationA;
            NationB = nationB;
            OldStance = oldStance;
            NewStance = newStance;
            OldGoodwill = oldGoodwill;
            NewGoodwill = newGoodwill;
            TruceUntilTick = truceUntilTick;
            Tick = tick;
            Digest = digest;
        }
    }
    public sealed class CityLevelTransitionRecord
    {
        public string Cause { get; private set; }
        public string CityId { get; private set; }
        public int FromLevel { get; private set; }
        public int ToLevel { get; private set; }
        public long Tick { get; private set; }
        public string Digest { get; private set; }
        internal CityLevelTransitionRecord(string cause, string cityId, int fromLevel, int toLevel, long tick, string digest)
        {
            Cause = cause;
            CityId = cityId;
            FromLevel = fromLevel;
            ToLevel = toLevel;
            Tick = tick;
            Digest = digest;
        }
    }
    public sealed class CityGovernanceTransitionRecord
    {
        public string Cause { get; private set; }
        public string CityId { get; private set; }
        public string OldControllerId { get; private set; }
        public string NewControllerId { get; private set; }
        public CityGovernanceStatus OldStatus { get; private set; }
        public CityGovernanceStatus NewStatus { get; private set; }
        public long Tick { get; private set; }
        public string Digest { get; private set; }
        internal CityGovernanceTransitionRecord(string cause, string cityId, string oldControllerId, string newControllerId, CityGovernanceStatus oldStatus, CityGovernanceStatus newStatus, long tick, string digest)
        {
            Cause = cause;
            CityId = cityId;
            OldControllerId = oldControllerId;
            NewControllerId = newControllerId;
            OldStatus = oldStatus;
            NewStatus = newStatus;
            Tick = tick;
            Digest = digest;
        }
    }
    public sealed class EffectiveIncomeInterval
    {
        public string Key { get; private set; }
        public string CityId { get; private set; }
        public string ControllerId { get; private set; }
        public int EffectiveLevel { get; private set; }
        public CityGovernanceStatus GovernanceStatus { get; private set; }
        public long StartTick { get; private set; }
        public long EndTick { get; private set; }
        public long AmountTicks { get; private set; }
        internal EffectiveIncomeInterval(string key, string cityId, string controllerId, int effectiveLevel, CityGovernanceStatus governanceStatus, long startTick, long endTick, long amountTicks)
        {
            Key = key;
            CityId = cityId;
            ControllerId = controllerId;
            EffectiveLevel = effectiveLevel;
            GovernanceStatus = governanceStatus;
            StartTick = startTick;
            EndTick = endTick;
            AmountTicks = amountTicks;
        }
    }
    public sealed class CapitalStatusSnapshot
    {
        public string NationId { get; private set; }
        public string CapitalCityId { get; private set; }
        public string OriginalCapitalCityId { get; private set; }
        public bool TemporaryCapital { get; private set; }
        public bool IsExiled { get; private set; }
        internal CapitalStatusSnapshot(string nationId, string capitalCityId, string originalCapitalCityId, bool temporaryCapital, bool isExiled)
        {
            NationId = nationId;
            CapitalCityId = capitalCityId;
            OriginalCapitalCityId = originalCapitalCityId;
            TemporaryCapital = temporaryCapital;
            IsExiled = isExiled;
        }
    }
    public sealed class ReductionThreatSnapshot
    {
        public int ThreatPoints { get; private set; }
        public ReductionThreatPhase Phase { get; private set; }
        public long LastUpdateTick { get; private set; }
        public bool CoalitionActive { get; private set; }
        public string CoalitionCause { get; private set; }
        internal ReductionThreatSnapshot(int threatPoints, ReductionThreatPhase phase, long lastUpdateTick, bool coalitionActive, string coalitionCause)
        {
            ThreatPoints = threatPoints;
            Phase = phase;
            LastUpdateTick = lastUpdateTick;
            CoalitionActive = coalitionActive;
            CoalitionCause = coalitionCause;
        }
    }
    public sealed class ReductionThreatTransitionRecord
    {
        public string Cause { get; private set; }
        public int DeltaPoints { get; private set; }
        public int NewThreatPoints { get; private set; }
        public ReductionThreatPhase OldPhase { get; private set; }
        public ReductionThreatPhase NewPhase { get; private set; }
        public long Tick { get; private set; }
        public string Digest { get; private set; }
        internal ReductionThreatTransitionRecord(string cause, int deltaPoints, int newThreatPoints, ReductionThreatPhase oldPhase, ReductionThreatPhase newPhase, long tick, string digest)
        {
            Cause = cause;
            DeltaPoints = deltaPoints;
            NewThreatPoints = newThreatPoints;
            OldPhase = oldPhase;
            NewPhase = newPhase;
            Tick = tick;
            Digest = digest;
        }
    }
    // A single ordered operation stream preserves ordering between different journals.
    internal sealed class WorldGrowthOperation
    {
        internal string Kind, Cause, A, B, Digest;
        internal int Number, Extra, Result;
        internal long Duration, Tick;
        internal WorldGrowthOperation(string kind, string cause, string a, string b, int number, int extra, long duration, long tick, int result, string digest)
        { Kind = kind; Cause = cause; A = a; B = b; Number = number; Extra = extra; Duration = duration; Tick = tick; Result = result; Digest = digest; }
    }

    public sealed class WorldDiplomacyAndGrowthEngine
    {
        private readonly Dictionary<string, WorldBaselineNation> nations = new Dictionary<string, WorldBaselineNation>(StringComparer.Ordinal);
        private readonly Dictionary<string, WorldBaselineCity> cities = new Dictionary<string, WorldBaselineCity>(StringComparer.Ordinal);
        private readonly Dictionary<string, DiplomacyRelationSnapshot> relations = new Dictionary<string, DiplomacyRelationSnapshot>(StringComparer.Ordinal);
        private readonly Dictionary<string, WorldGrowthOperation> causes = new Dictionary<string, WorldGrowthOperation>(StringComparer.Ordinal);
        private readonly List<WorldGrowthOperation> operations = new List<WorldGrowthOperation>();
        private readonly List<DiplomacyTransitionRecord> diplomacy = new List<DiplomacyTransitionRecord>();
        private readonly List<CityLevelTransitionRecord> levels = new List<CityLevelTransitionRecord>();
        private readonly List<CityGovernanceTransitionRecord> governance = new List<CityGovernanceTransitionRecord>();
        private readonly List<ReductionThreatTransitionRecord> threats = new List<ReductionThreatTransitionRecord>();
        private long lastTick;
        private ReductionThreatSnapshot threat;
        public string ScopeId { get; private set; }
        public long StartTick { get; private set; }
        public bool IsFaulted { get; private set; }
        public string FaultReason { get; private set; }
        public ReductionThreatSnapshot Threat { get { return threat; } }
        internal IEnumerable<WorldBaselineNation> BaselineNations { get { return nations.Values.OrderBy(x => x.NationId, StringComparer.Ordinal).ToArray(); } }
        internal IEnumerable<WorldBaselineCity> BaselineCities { get { return cities.Values.OrderBy(x => x.CityId, StringComparer.Ordinal).ToArray(); } }
        internal IEnumerable<WorldGrowthOperation> Journal { get { return operations.ToArray(); } }
        internal IEnumerable<DiplomacyTransitionRecord> DiplomacyJournal { get { return diplomacy.ToArray(); } }
        internal IEnumerable<CityLevelTransitionRecord> LevelJournal { get { return levels.ToArray(); } }
        internal IEnumerable<CityGovernanceTransitionRecord> GovernanceJournal { get { return governance.ToArray(); } }
        internal IEnumerable<ReductionThreatTransitionRecord> ThreatJournal { get { return threats.ToArray(); } }

        internal static void ValidateToken(string value, string name)
        {
            if (String.IsNullOrWhiteSpace(value) || value != value.Trim() || value.Any(c => Char.IsControl(c)))
                throw new ArgumentException("Invalid token", name);
        }
        internal static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant();
        }
        // Length-prefix every field to make hashes unambiguous and culture independent.
        private static string Pack(params object[] fields)
        {
            StringBuilder b = new StringBuilder();
            foreach (object field in fields)
            {
                string s = field == null ? null : Convert.ToString(field, CultureInfo.InvariantCulture);
                if (s == null) b.Append("-1:");
                else b.Append(s.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(s);
            }
            return b.ToString();
        }
        private static string Pair(string a, string b) { return Pack(a, b); }
        private static int Clamp(long value, int min, int max) { return (int)Math.Max(min, Math.Min(max, value)); }
        private static ReductionThreatPhase Phase(int points)
        { return points < 200 ? ReductionThreatPhase.Dormant : points < 400 ? ReductionThreatPhase.Scouting : points < 650 ? ReductionThreatPhase.Raiding : points < 850 ? ReductionThreatPhase.Siege : ReductionThreatPhase.Cataclysm; }
        private void RequireNation(string id) { ValidateToken(id, "nationId"); if (!nations.ContainsKey(id)) throw new ArgumentException("Unknown nation", "nationId"); }
        private void RequireCity(string id) { ValidateToken(id, "cityId"); if (!cities.ContainsKey(id)) throw new ArgumentException("Unknown city", "cityId"); }
        private void Normalize(ref string a, ref string b)
        {
            RequireNation(a); RequireNation(b);
            int c = StringComparer.Ordinal.Compare(a, b);
            if (c == 0) throw new ArgumentException("A relation needs two different nations");
            if (c > 0) { string t = a; a = b; b = t; }
        }
        public WorldDiplomacyAndGrowthEngine(string scopeId, long startTick, IEnumerable<WorldBaselineNation> nations, IEnumerable<WorldBaselineCity> cities)
        {
            ValidateToken(scopeId, "scopeId");
            if (startTick < 0) throw new ArgumentOutOfRangeException("startTick");
            if (nations == null || cities == null) throw new ArgumentNullException(nations == null ? "nations" : "cities");
            ScopeId = scopeId; StartTick = startTick; lastTick = startTick;
            HashSet<string> culture = new HashSet<string>(StringComparer.Ordinal);
            foreach (WorldBaselineNation n in nations)
            {
                if (n == null) throw new ArgumentException("Null nation");
                ValidateToken(n.NationId, "NationId"); ValidateToken(n.GenerationKey, "GenerationKey"); ValidateToken(n.CultureKey, "CultureKey"); ValidateToken(n.Name, "Name"); ValidateToken(n.OriginalCapitalCityId, "OriginalCapitalCityId");
                if (this.nations.ContainsKey(n.NationId) || !culture.Add(n.CultureKey)) throw new ArgumentException("Duplicate nation identity");
                this.nations.Add(n.NationId, new WorldBaselineNation(n.NationId, n.GenerationKey, n.CultureKey, n.Name, n.OriginalCapitalCityId));
            }
            if (this.nations.Count != 6) throw new ArgumentException("Exactly six nations are required");
            foreach (WorldBaselineCity c in cities)
            {
                if (c == null) throw new ArgumentException("Null city");
                ValidateToken(c.CityId, "CityId"); ValidateToken(c.GenerationKey, "GenerationKey"); ValidateToken(c.CultureKey, "CultureKey"); ValidateToken(c.InitialOwnerNationId, "InitialOwnerNationId");
                if (c.InitialLevel < 1 || c.InitialLevel > 4 || !this.nations.ContainsKey(c.InitialOwnerNationId) || this.cities.ContainsKey(c.CityId)) throw new ArgumentException("Invalid city baseline");
                this.cities.Add(c.CityId, new WorldBaselineCity(c.CityId, c.GenerationKey, c.CultureKey, c.InitialOwnerNationId, c.InitialLevel));
            }
            if (this.cities.Count != 24) throw new ArgumentException("Exactly 24 cities are required");
            foreach (WorldBaselineNation n in this.nations.Values)
            {
                WorldBaselineCity[] owned = this.cities.Values.Where(c => c.InitialOwnerNationId == n.NationId).ToArray();
                if (owned.Length != 4 || owned.Select(c => c.InitialLevel).Distinct().Count() != 4 || !owned.Any(c => c.InitialLevel == 4 && c.CityId == n.OriginalCapitalCityId)) throw new ArgumentException("Invalid original capital or city levels");
            }
            string[] ids = this.nations.Keys.OrderBy(x => x, StringComparer.Ordinal).ToArray();
            for (int i = 0; i < ids.Length; i++) for (int j = i + 1; j < ids.Length; j++)
                relations.Add(Pair(ids[i], ids[j]), new DiplomacyRelationSnapshot(ids[i], ids[j], DiplomacyStance.Neutral, 0, -1, startTick, null, false));
            threat = new ReductionThreatSnapshot(0, ReductionThreatPhase.Dormant, startTick, false, null);
        }
        // Restore by replaying input operations, checking each stored digest and result.
        internal WorldDiplomacyAndGrowthEngine(string scopeId, long startTick, IEnumerable<WorldBaselineNation> nations, IEnumerable<WorldBaselineCity> cities, IEnumerable<WorldGrowthOperation> journal)
            : this(scopeId, startTick, nations, cities)
        {
            if (journal == null) throw new ArgumentNullException("journal");
            foreach (WorldGrowthOperation op in journal)
            {
                if (op == null) throw new InvalidOperationException("Null operation");
                int before = operations.Count;
                ApplyRestored(op);
                if (operations.Count != before + 1 || operations[before].Digest != op.Digest || operations[before].Result != op.Result) throw new InvalidOperationException("Invalid journal operation");
            }
        }
        private void ApplyRestored(WorldGrowthOperation op)
        {
            switch (op.Kind)
            {
                case "diplomacy": ChangeDiplomacy(op.Cause, op.A, op.B, (DiplomacyStance)op.Number, op.Extra, op.Duration, op.Tick); break;
                case "expire": ExpireTruces(op.Cause, op.Tick); break;
                case "level": ChangeCityLevel(op.Cause, op.A, op.Number, op.Tick); break;
                case "capture": RecordCityCapture(op.Cause, op.A, op.B, op.Tick); break;
                case "evacuate": EvacuateCity(op.Cause, op.A, op.Tick); break;
                case "reclaim": ReclaimCity(op.Cause, op.A, op.Tick); break;
                case "threat": AdvanceReductionThreat(op.Cause, op.Number, op.Tick); break;
                default: throw new InvalidOperationException("Unknown journal operation");
            }
        }
        private bool Begin(string kind, string cause, string a, string b, int number, int extra, long duration, long tick, out WorldGrowthOperation prior)
        {
            if (IsFaulted) throw new InvalidOperationException("Engine is faulted: " + FaultReason);
            ValidateToken(cause, "cause");
            if (causes.TryGetValue(cause, out prior))
            {
                if (prior.Kind != kind || prior.A != a || prior.B != b || prior.Number != number || prior.Extra != extra || prior.Duration != duration || prior.Tick != tick) throw new InvalidOperationException("Cause reused with different input");
                return false;
            }
            if (tick < lastTick) throw new ArgumentOutOfRangeException("tick", "Ticks must be monotonic");
            return true;
        }
        private void Commit(string kind, string cause, string a, string b, int number, int extra, long duration, long tick, int result)
        {
            string digest = Hash(Pack(ScopeId, kind, cause, a, b, number, extra, duration, tick, result));
            WorldGrowthOperation op = new WorldGrowthOperation(kind, cause, a, b, number, extra, duration, tick, result, digest);
            operations.Add(op); causes.Add(cause, op); lastTick = tick;
        }
        public DiplomacyRelationSnapshot GetRelation(string nationId1, string nationId2)
        { Normalize(ref nationId1, ref nationId2); return relations[Pair(nationId1, nationId2)]; }
        public IList<DiplomacyRelationSnapshot> ReadAllRelations()
        { return new ReadOnlyCollection<DiplomacyRelationSnapshot>(relations.Values.OrderBy(x => x.NationA, StringComparer.Ordinal).ThenBy(x => x.NationB, StringComparer.Ordinal).ToList()); }
        private void CheckTime(long tick) { if (tick < StartTick) throw new ArgumentOutOfRangeException("atTick"); }
        public int GetCityEffectiveLevel(string cityId, long atTick)
        {
            RequireCity(cityId); CheckTime(atTick); int level = cities[cityId].InitialLevel;
            foreach (CityLevelTransitionRecord r in levels) if (r.CityId == cityId && r.Tick <= atTick) level = r.ToLevel;
            return level;
        }
        private CityGovernanceTransitionRecord GovernanceAt(string cityId, long atTick)
        {
            CityGovernanceTransitionRecord found = null;
            foreach (CityGovernanceTransitionRecord r in governance) if (r.CityId == cityId && r.Tick <= atTick) found = r;
            return found;
        }
        public string GetCityController(string cityId, long atTick)
        { RequireCity(cityId); CheckTime(atTick); CityGovernanceTransitionRecord r = GovernanceAt(cityId, atTick); return r == null ? cities[cityId].InitialOwnerNationId : r.NewControllerId; }
        public CityGovernanceStatus GetCityGovernanceStatus(string cityId, long atTick)
        { RequireCity(cityId); CheckTime(atTick); CityGovernanceTransitionRecord r = GovernanceAt(cityId, atTick); return r == null ? CityGovernanceStatus.Normal : r.NewStatus; }
        public CapitalStatusSnapshot GetCapitalStatus(string nationId)
        {
            RequireNation(nationId); WorldBaselineNation n = nations[nationId];
            Dictionary<string, string> controllers = cities.Values.ToDictionary(c => c.CityId, c => c.InitialOwnerNationId, StringComparer.Ordinal);
            Dictionary<string, CityGovernanceStatus> statuses = cities.Values.ToDictionary(c => c.CityId, c => CityGovernanceStatus.Normal, StringComparer.Ordinal);
            Dictionary<string, int> currentLevels = cities.Values.ToDictionary(c => c.CityId, c => c.InitialLevel, StringComparer.Ordinal);
            string capital = n.OriginalCapitalCityId;
            foreach (WorldGrowthOperation op in operations)
            {
                if (op.Kind == "level") { currentLevels[op.A] = op.Number; continue; }
                if (op.Kind == "capture") { controllers[op.A] = op.B; statuses[op.A] = cities[op.A].InitialOwnerNationId == op.B ? CityGovernanceStatus.Normal : CityGovernanceStatus.Occupied; }
                else if (op.Kind == "evacuate") statuses[op.A] = CityGovernanceStatus.Evacuated;
                else if (op.Kind == "reclaim") statuses[op.A] = controllers[op.A] == cities[op.A].InitialOwnerNationId ? CityGovernanceStatus.Normal : CityGovernanceStatus.Occupied;
                else continue;
                if (controllers[n.OriginalCapitalCityId] == nationId && statuses[n.OriginalCapitalCityId] != CityGovernanceStatus.Evacuated) { capital = n.OriginalCapitalCityId; continue; }
                WorldBaselineCity[] owned = cities.Values.Where(c => controllers[c.CityId] == nationId).ToArray();
                if (owned.Length == 0) { capital = null; continue; }
                bool hasAvailable = owned.Any(c => statuses[c.CityId] != CityGovernanceStatus.Evacuated);
                if (capital != null && controllers[capital] == nationId && (!hasAvailable || statuses[capital] != CityGovernanceStatus.Evacuated)) continue;
                capital = owned.OrderBy(c => statuses[c.CityId] == CityGovernanceStatus.Evacuated ? 1 : 0).ThenByDescending(c => currentLevels[c.CityId]).ThenBy(c => c.GenerationKey, StringComparer.Ordinal).ThenBy(c => c.CityId, StringComparer.Ordinal).First().CityId;
            }
            return new CapitalStatusSnapshot(nationId, capital, n.OriginalCapitalCityId, capital != n.OriginalCapitalCityId, capital == null);
        }
        public IList<CapitalStatusSnapshot> ReadAllCapitalStatuses()
        { return new ReadOnlyCollection<CapitalStatusSnapshot>(nations.Keys.OrderBy(x => x, StringComparer.Ordinal).Select(GetCapitalStatus).ToList()); }
        public IList<EffectiveIncomeInterval> ComputeIncomeIntervals(string cityId, long startTick, long endTick)
        {
            RequireCity(cityId); CheckTime(startTick); if (endTick < startTick) throw new ArgumentOutOfRangeException("endTick");
            SortedSet<long> points = new SortedSet<long>(); points.Add(startTick); points.Add(endTick);
            foreach (CityLevelTransitionRecord r in levels) if (r.CityId == cityId && r.Tick > startTick && r.Tick < endTick) points.Add(r.Tick);
            foreach (CityGovernanceTransitionRecord r in governance) if (r.CityId == cityId && r.Tick > startTick && r.Tick < endTick) points.Add(r.Tick);
            long[] ticks = points.ToArray(); List<EffectiveIncomeInterval> result = new List<EffectiveIncomeInterval>();
            for (int i = 0; i + 1 < ticks.Length; i++)
            {
                long start = ticks[i], end = ticks[i + 1]; int level = GetCityEffectiveLevel(cityId, start); string controller = GetCityController(cityId, start); CityGovernanceStatus status = GetCityGovernanceStatus(cityId, start);
                long amount = status == CityGovernanceStatus.Evacuated ? 0L : checked(checked(checked((end - start) * level) * level) / (status == CityGovernanceStatus.Occupied ? 2 : 1));
                result.Add(new EffectiveIncomeInterval(Hash(Pack(ScopeId, cityId, start, end, controller, level, (int)status)), cityId, controller, level, status, start, end, amount));
            }
            return new ReadOnlyCollection<EffectiveIncomeInterval>(result);
        }
        public IDictionary<string, long> ComputeAllNationIncomes(long startTick, long endTick)
        {
            CheckTime(startTick); if (endTick < startTick) throw new ArgumentOutOfRangeException("endTick");
            Dictionary<string, long> result = nations.Keys.ToDictionary(x => x, x => 0L, StringComparer.Ordinal);
            foreach (string id in cities.Keys) foreach (EffectiveIncomeInterval interval in ComputeIncomeIntervals(id, startTick, endTick)) result[interval.ControllerId] = checked(result[interval.ControllerId] + interval.AmountTicks);
            return new ReadOnlyDictionary<string, long>(result);
        }
        private void SetRelation(string cause, DiplomacyRelationSnapshot old, DiplomacyStance stance, int goodwill, long until, long tick, bool coalition)
        {
            string digest = Hash(Pack(ScopeId, "diplomacy-record", cause, old.NationA, old.NationB, (int)old.Stance, (int)stance, old.Goodwill, goodwill, until, tick));
            diplomacy.Add(new DiplomacyTransitionRecord(cause, old.NationA, old.NationB, old.Stance, stance, old.Goodwill, goodwill, until, tick, digest));
            relations[Pair(old.NationA, old.NationB)] = new DiplomacyRelationSnapshot(old.NationA, old.NationB, stance, goodwill, until, tick, cause, coalition);
        }
        public void ChangeDiplomacy(string cause, string nation1, string nation2, DiplomacyStance newStance, int goodwillDelta, long truceDurationTicks, long tick)
        {
            Normalize(ref nation1, ref nation2); WorldGrowthOperation prior;
            if (!Begin("diplomacy", cause, nation1, nation2, (int)newStance, goodwillDelta, truceDurationTicks, tick, out prior)) return;
            if (!Enum.IsDefined(typeof(DiplomacyStance), newStance)) throw new ArgumentOutOfRangeException("newStance");
            DiplomacyRelationSnapshot old = relations[Pair(nation1, nation2)];
            if (newStance == DiplomacyStance.Hostile && old.Stance != DiplomacyStance.Hostile && old.CoalitionCeasefire) throw new InvalidOperationException("Coalition ceasefire");
            if (newStance == DiplomacyStance.Hostile && old.Stance != DiplomacyStance.Hostile && threat.CoalitionActive) throw new InvalidOperationException("Coalition ceasefire");
            if (newStance == DiplomacyStance.Hostile && old.Stance == DiplomacyStance.Truce && tick < old.TruceUntilTick) throw new InvalidOperationException("Truce has not expired");
            int goodwill = Clamp((long)old.Goodwill + goodwillDelta, -100, 100);
            if (newStance == DiplomacyStance.Allied && goodwill < 40) throw new InvalidOperationException("Insufficient goodwill");
            if (old.Stance == DiplomacyStance.Allied && newStance == DiplomacyStance.Hostile) goodwill = Clamp((long)goodwill - 40, -100, 100);
            if (newStance == DiplomacyStance.Truce && truceDurationTicks <= 0) throw new ArgumentOutOfRangeException("truceDurationTicks");
            long until = newStance == DiplomacyStance.Truce ? checked(tick + truceDurationTicks) : -1;
            SetRelation(cause, old, newStance, goodwill, until, tick, threat.CoalitionActive && newStance == DiplomacyStance.Hostile);
            Commit("diplomacy", cause, nation1, nation2, (int)newStance, goodwillDelta, truceDurationTicks, tick, 1);
        }
        public int ExpireTruces(string cause, long tick)
        {
            WorldGrowthOperation prior;
            if (!Begin("expire", cause, null, null, 0, 0, 0, tick, out prior)) return prior.Result;
            List<DiplomacyRelationSnapshot> expired = ReadAllRelations().Where(x => x.Stance == DiplomacyStance.Truce && tick >= x.TruceUntilTick).ToList();
            foreach (DiplomacyRelationSnapshot old in expired) SetRelation(cause, old, DiplomacyStance.Neutral, old.Goodwill, -1, tick, false);
            Commit("expire", cause, null, null, 0, 0, 0, tick, expired.Count); return expired.Count;
        }
        public void ChangeCityLevel(string cause, string cityId, int newLevel, long tick)
        {
            RequireCity(cityId); WorldGrowthOperation prior;
            if (!Begin("level", cause, cityId, null, newLevel, 0, 0, tick, out prior)) return;
            if (newLevel < 1 || newLevel > 4) throw new ArgumentOutOfRangeException("newLevel");
            int old = GetCityEffectiveLevel(cityId, tick);
            if (Math.Abs(newLevel - old) != 1) throw new InvalidOperationException("Levels must change by one step");
            if (newLevel > old && GetCityGovernanceStatus(cityId, tick) == CityGovernanceStatus.Evacuated) throw new InvalidOperationException("Cannot develop an evacuated city");
            string digest = Hash(Pack(ScopeId, "level-record", cause, cityId, old, newLevel, tick));
            levels.Add(new CityLevelTransitionRecord(cause, cityId, old, newLevel, tick, digest));
            Commit("level", cause, cityId, null, newLevel, 0, 0, tick, 1);
        }
        private void SetGovernance(string cause, string cityId, string controller, CityGovernanceStatus status, long tick)
        {
            string oldController = GetCityController(cityId, tick); CityGovernanceStatus oldStatus = GetCityGovernanceStatus(cityId, tick);
            string digest = Hash(Pack(ScopeId, "governance-record", cause, cityId, oldController, controller, (int)oldStatus, (int)status, tick));
            governance.Add(new CityGovernanceTransitionRecord(cause, cityId, oldController, controller, oldStatus, status, tick, digest));
        }
        public void RecordCityCapture(string cause, string cityId, string newControllerId, long tick)
        {
            RequireCity(cityId); RequireNation(newControllerId); WorldGrowthOperation prior;
            if (!Begin("capture", cause, cityId, newControllerId, 0, 0, 0, tick, out prior)) return;
            if (GetCityController(cityId, tick) == newControllerId) throw new InvalidOperationException("Controller is unchanged");
            SetGovernance(cause, cityId, newControllerId, cities[cityId].InitialOwnerNationId == newControllerId ? CityGovernanceStatus.Normal : CityGovernanceStatus.Occupied, tick);
            Commit("capture", cause, cityId, newControllerId, 0, 0, 0, tick, 1);
        }
        public void EvacuateCity(string cause, string cityId, long tick)
        {
            RequireCity(cityId); WorldGrowthOperation prior;
            if (!Begin("evacuate", cause, cityId, null, 0, 0, 0, tick, out prior)) return;
            if (GetCityGovernanceStatus(cityId, tick) == CityGovernanceStatus.Evacuated) throw new InvalidOperationException("Already evacuated");
            SetGovernance(cause, cityId, GetCityController(cityId, tick), CityGovernanceStatus.Evacuated, tick);
            Commit("evacuate", cause, cityId, null, 0, 0, 0, tick, 1);
        }
        public void ReclaimCity(string cause, string cityId, long tick)
        {
            RequireCity(cityId); WorldGrowthOperation prior;
            if (!Begin("reclaim", cause, cityId, null, 0, 0, 0, tick, out prior)) return;
            if (GetCityGovernanceStatus(cityId, tick) != CityGovernanceStatus.Evacuated) throw new InvalidOperationException("City is not evacuated");
            string controller = GetCityController(cityId, tick);
            SetGovernance(cause, cityId, controller, controller == cities[cityId].InitialOwnerNationId ? CityGovernanceStatus.Normal : CityGovernanceStatus.Occupied, tick);
            Commit("reclaim", cause, cityId, null, 0, 0, 0, tick, 1);
        }
        public void AdvanceReductionThreat(string cause, int deltaPoints, long tick)
        {
            WorldGrowthOperation prior;
            if (!Begin("threat", cause, null, null, deltaPoints, 0, 0, tick, out prior)) return;
            int points = Clamp((long)threat.ThreatPoints + deltaPoints, 0, 1000); ReductionThreatPhase next = Phase(points); bool active = next == ReductionThreatPhase.Cataclysm;
            string coalitionCause = active ? (threat.CoalitionActive ? threat.CoalitionCause : cause) : null;
            string digest = Hash(Pack(ScopeId, "threat-record", cause, deltaPoints, points, (int)threat.Phase, (int)next, tick));
            threats.Add(new ReductionThreatTransitionRecord(cause, deltaPoints, points, threat.Phase, next, tick, digest));
            threat = new ReductionThreatSnapshot(points, next, tick, active, coalitionCause);
            foreach (DiplomacyRelationSnapshot r in ReadAllRelations())
            {
                bool ceasefire = active && r.Stance == DiplomacyStance.Hostile;
                if (r.CoalitionCeasefire != ceasefire)
                    relations[Pair(r.NationA, r.NationB)] = new DiplomacyRelationSnapshot(r.NationA, r.NationB, r.Stance, r.Goodwill, r.TruceUntilTick, r.LastChangedTick, r.LastCause, ceasefire);
            }
            Commit("threat", cause, null, null, deltaPoints, 0, 0, tick, 1);
        }
        public void Validate()
        {
            try
            {
                WorldDiplomacyAndGrowthEngine replay = new WorldDiplomacyAndGrowthEngine(ScopeId, StartTick, BaselineNations, BaselineCities, operations);
                if (lastTick != replay.lastTick || causes.Count != operations.Count || diplomacy.Count != replay.diplomacy.Count || levels.Count != replay.levels.Count || governance.Count != replay.governance.Count || threats.Count != replay.threats.Count || relations.Count != 15) throw new InvalidOperationException("Journal count mismatch");
                foreach (WorldGrowthOperation op in operations) if (!causes.ContainsKey(op.Cause) || !Object.ReferenceEquals(causes[op.Cause], op)) throw new InvalidOperationException("Cause index mismatch");
                for (int i = 0; i < diplomacy.Count; i++) if (diplomacy[i].Digest != replay.diplomacy[i].Digest || Hash(Pack(ScopeId, "diplomacy-record", diplomacy[i].Cause, diplomacy[i].NationA, diplomacy[i].NationB, (int)diplomacy[i].OldStance, (int)diplomacy[i].NewStance, diplomacy[i].OldGoodwill, diplomacy[i].NewGoodwill, diplomacy[i].TruceUntilTick, diplomacy[i].Tick)) != diplomacy[i].Digest) throw new InvalidOperationException("Diplomacy record mismatch");
                for (int i = 0; i < levels.Count; i++) if (levels[i].Digest != replay.levels[i].Digest || Hash(Pack(ScopeId, "level-record", levels[i].Cause, levels[i].CityId, levels[i].FromLevel, levels[i].ToLevel, levels[i].Tick)) != levels[i].Digest) throw new InvalidOperationException("Level record mismatch");
                for (int i = 0; i < governance.Count; i++) if (governance[i].Digest != replay.governance[i].Digest || Hash(Pack(ScopeId, "governance-record", governance[i].Cause, governance[i].CityId, governance[i].OldControllerId, governance[i].NewControllerId, (int)governance[i].OldStatus, (int)governance[i].NewStatus, governance[i].Tick)) != governance[i].Digest) throw new InvalidOperationException("Governance record mismatch");
                for (int i = 0; i < threats.Count; i++) if (threats[i].Digest != replay.threats[i].Digest || Hash(Pack(ScopeId, "threat-record", threats[i].Cause, threats[i].DeltaPoints, threats[i].NewThreatPoints, (int)threats[i].OldPhase, (int)threats[i].NewPhase, threats[i].Tick)) != threats[i].Digest) throw new InvalidOperationException("Threat record mismatch");
                foreach (DiplomacyRelationSnapshot r in ReadAllRelations())
                {
                    DiplomacyRelationSnapshot x = replay.GetRelation(r.NationA, r.NationB);
                    if (Pack(r.NationA, r.NationB, (int)r.Stance, r.Goodwill, r.TruceUntilTick, r.LastChangedTick, r.LastCause, r.CoalitionCeasefire) != Pack(x.NationA, x.NationB, (int)x.Stance, x.Goodwill, x.TruceUntilTick, x.LastChangedTick, x.LastCause, x.CoalitionCeasefire)) throw new InvalidOperationException("Relation mismatch");
                }
                if (Pack(threat.ThreatPoints, (int)threat.Phase, threat.LastUpdateTick, threat.CoalitionActive, threat.CoalitionCause) != Pack(replay.threat.ThreatPoints, (int)replay.threat.Phase, replay.threat.LastUpdateTick, replay.threat.CoalitionActive, replay.threat.CoalitionCause)) throw new InvalidOperationException("Threat mismatch");
                foreach (CapitalStatusSnapshot c in ReadAllCapitalStatuses())
                {
                    CapitalStatusSnapshot x = replay.GetCapitalStatus(c.NationId);
                    if (Pack(c.NationId, c.CapitalCityId, c.OriginalCapitalCityId, c.TemporaryCapital, c.IsExiled) != Pack(x.NationId, x.CapitalCityId, x.OriginalCapitalCityId, x.TemporaryCapital, x.IsExiled)) throw new InvalidOperationException("Capital mismatch");
                }
            }
            catch (Exception ex)
            {
                IsFaulted = true; FaultReason = ex.Message;
                throw new InvalidOperationException("World journal validation failed", ex);
            }
        }
    }
}
