using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.World
{
    public enum CityDistrictKind { MarketSquare = 0, SanctuaryWard = 1, ForgeQuarter = 2, GarrisonWard = 3, ArchiveHall = 4, CouncilSeat = 5 }
    public enum VisitSessionPhase { Active = 0, Departed = 1, Expelled = 2 }
    public enum EnvoyActionKind { PurchaseBlueprint = 0, RequestEmergencyAid = 1, NegotiateTradeCharter = 2, HostCulturalFestival = 3, SubmitTribute = 4 }

    public sealed class DistrictAccessReport
    {
        public string CityId { get; private set; }
        public string VisitorNationId { get; private set; }
        public string HostNationId { get; private set; }
        public int EffectiveCityLevel { get; private set; }
        public CityGovernanceStatus GovernanceStatus { get; private set; }
        public DiplomacyStance RelationStance { get; private set; }
        public bool CoalitionCeasefire { get; private set; }
        public bool EntryAllowed { get; private set; }
        public string DenialReason { get; private set; }
        public ReadOnlyCollection<CityDistrictKind> AccessibleDistricts { get; private set; }
        internal DistrictAccessReport(string city, string visitor, string host, int level, CityGovernanceStatus status, DiplomacyStance stance, bool ceasefire, string denial, List<CityDistrictKind> districts)
        { CityId = city; VisitorNationId = visitor; HostNationId = host; EffectiveCityLevel = level; GovernanceStatus = status; RelationStance = stance; CoalitionCeasefire = ceasefire; DenialReason = denial; EntryAllowed = denial == null; AccessibleDistricts = districts.AsReadOnly(); }
    }
    public sealed class DistrictVisitSessionSnapshot
    {
        public string Id { get; private set; }
        public string Cause { get; private set; }
        public string VisitorPartyId { get; private set; }
        public string VisitorNationId { get; private set; }
        public string HostNationId { get; private set; }
        public string CityId { get; private set; }
        public long EnteredTick { get; private set; }
        public long EndedTick { get; private set; }
        public VisitSessionPhase Phase { get; private set; }
        public string EndReason { get; private set; }
        public string Digest { get; private set; }
        internal DistrictVisitSessionSnapshot(string id, string cause, string party, string visitor, string host, string city, long entered, long ended, VisitSessionPhase phase, string reason, string digest)
        { Id = id; Cause = cause; VisitorPartyId = party; VisitorNationId = visitor; HostNationId = host; CityId = city; EnteredTick = entered; EndedTick = ended; Phase = phase; EndReason = reason; Digest = digest; }
    }
    public sealed class EnvoyActionRecordSnapshot
    {
        public string Id { get; private set; }
        public string Cause { get; private set; }
        public string SessionId { get; private set; }
        public EnvoyActionKind ActionKind { get; private set; }
        public CityDistrictKind District { get; private set; }
        public string TargetKey { get; private set; }
        public int SilverPaid { get; private set; }
        public int GoodwillDelta { get; private set; }
        public long Tick { get; private set; }
        public string Digest { get; private set; }
        internal EnvoyActionRecordSnapshot(string id, string cause, string session, EnvoyActionKind kind, CityDistrictKind district, string target, int silver, int goodwill, long tick, string digest)
        { Id = id; Cause = cause; SessionId = session; ActionKind = kind; District = district; TargetKey = target; SilverPaid = silver; GoodwillDelta = goodwill; Tick = tick; Digest = digest; }
    }
    // Every operation is retained, including departures, so replays remain exact after reload.
    internal sealed class VisitOperation
    {
        internal string Kind, Cause, A, B, C, D, Digest;
        internal int Number, Extra;
        internal long Tick;
        internal string Id { get { return Kind + ":" + Cause; } }
    }
    public sealed class DistrictVisitAndEnvoyEngine
    {
        public const long TradeCharterCooldownTicks = 300000L;
        public const long CulturalFestivalCooldownTicks = 600000L;
        private readonly List<VisitOperation> journal = new List<VisitOperation>();
        private readonly Dictionary<string, VisitOperation> causes = new Dictionary<string, VisitOperation>(StringComparer.Ordinal);
        private readonly Dictionary<string, DistrictVisitSessionSnapshot> sessions = new Dictionary<string, DistrictVisitSessionSnapshot>(StringComparer.Ordinal);
        private readonly Dictionary<string, EnvoyActionRecordSnapshot> actions = new Dictionary<string, EnvoyActionRecordSnapshot>(StringComparer.Ordinal);
        private readonly SortedSet<string> blueprints = new SortedSet<string>(StringComparer.Ordinal);
        private long lastTick = -1;
        public string ScopeId { get; private set; }
        public bool IsFaulted { get; private set; }
        public string FaultReason { get; private set; }
        public ReadOnlyCollection<string> UnlockedBlueprints { get { return new List<string>(blueprints).AsReadOnly(); } }
        internal IEnumerable<VisitOperation> Journal { get { return journal; } }
        public DistrictVisitAndEnvoyEngine(string scopeId) { Token(scopeId, "scopeId"); ScopeId = scopeId; }
        internal static void Token(string value, string name) { WorldDiplomacyAndGrowthEngine.ValidateToken(value, name); }
        internal static string Pack(params object[] values)
        {
            StringBuilder b = new StringBuilder();
            foreach (object v in values) { string s = v == null ? null : Convert.ToString(v, CultureInfo.InvariantCulture); if (s == null) b.Append("-1:"); else b.Append(s.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(s); }
            return b.ToString();
        }
        internal static string Hash(string value) { using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").ToLowerInvariant(); }
        private string OpDigest(VisitOperation o) { return Hash(Pack(ScopeId, o.Kind, o.Cause, o.A, o.B, o.C, o.D, o.Number, o.Extra, o.Tick)); }
        private string SessionDigest(DistrictVisitSessionSnapshot s) { return Hash(Pack(ScopeId, "session", s.Id, s.Cause, s.VisitorPartyId, s.VisitorNationId, s.HostNationId, s.CityId, s.EnteredTick, s.EndedTick, (int)s.Phase, s.EndReason)); }
        private string ActionDigest(EnvoyActionRecordSnapshot a) { return Hash(Pack(ScopeId, "action", a.Id, a.Cause, a.SessionId, (int)a.ActionKind, (int)a.District, a.TargetKey, a.SilverPaid, a.GoodwillDelta, a.Tick)); }
        private DistrictVisitSessionSnapshot Session(string id, string cause, string party, string visitor, string host, string city, long entered, long ended, VisitSessionPhase phase, string reason)
        { DistrictVisitSessionSnapshot s = new DistrictVisitSessionSnapshot(id, cause, party, visitor, host, city, entered, ended, phase, reason, null); return new DistrictVisitSessionSnapshot(id, cause, party, visitor, host, city, entered, ended, phase, reason, SessionDigest(s)); }
        private EnvoyActionRecordSnapshot Action(VisitOperation o)
        { int delta = o.Number == 2 ? 12 : o.Number == 3 ? 20 : o.Number == 4 ? 15 : 0; EnvoyActionRecordSnapshot a = new EnvoyActionRecordSnapshot(o.Id, o.Cause, o.A, (EnvoyActionKind)o.Number, (CityDistrictKind)o.Extra, o.B, Int32.Parse(o.C, CultureInfo.InvariantCulture), delta, o.Tick, null); return new EnvoyActionRecordSnapshot(a.Id, a.Cause, a.SessionId, a.ActionKind, a.District, a.TargetKey, a.SilverPaid, a.GoodwillDelta, a.Tick, ActionDigest(a)); }
        private bool Begin(VisitOperation o)
        {
            if (IsFaulted) throw new InvalidOperationException("Engine is faulted: " + FaultReason);
            Token(o.Cause, "cause"); VisitOperation old;
            if (causes.TryGetValue(o.Cause, out old)) { if (Pack(old.Kind, old.A, old.B, old.C, old.D, old.Number, old.Extra, old.Tick) != Pack(o.Kind, o.A, o.B, o.C, o.D, o.Number, o.Extra, o.Tick)) throw new InvalidOperationException("Cause reused with different input"); return false; }
            if (o.Tick < 0 || o.Tick < lastTick) throw new ArgumentOutOfRangeException("tick"); return true;
        }
        private void Commit(VisitOperation o) { o.Digest = OpDigest(o); Apply(o); journal.Add(o); causes.Add(o.Cause, o); lastTick = o.Tick; }
        private void Apply(VisitOperation o)
        {
            if (o.Kind == "enter") sessions.Add(o.Id, Session(o.Id, o.Cause, o.A, o.B, o.C, o.D, o.Tick, -1, VisitSessionPhase.Active, null));
            else if (o.Kind == "depart" || o.Kind == "expel") { DistrictVisitSessionSnapshot s = sessions[o.A]; sessions[o.A] = Session(s.Id, s.Cause, s.VisitorPartyId, s.VisitorNationId, s.HostNationId, s.CityId, s.EnteredTick, o.Tick, o.Kind == "depart" ? VisitSessionPhase.Departed : VisitSessionPhase.Expelled, o.B); }
            else if (o.Kind == "action") { EnvoyActionRecordSnapshot a = Action(o); actions.Add(a.Id, a); if (a.ActionKind == EnvoyActionKind.PurchaseBlueprint) blueprints.Add(a.TargetKey); }
            else throw new InvalidOperationException("Unknown operation");
        }
        public DistrictAccessReport EvaluateAccess(WorldDiplomacyAndGrowthEngine world, string visitorNationId, string cityId, long atTick)
        {
            if (world == null) throw new ArgumentNullException("world"); if (world.ScopeId != ScopeId) throw new ArgumentException("Scope mismatch"); world.Validate(); if (atTick < world.StartTick) throw new ArgumentOutOfRangeException("atTick"); Token(visitorNationId, "visitorNationId");
            CityGovernanceStatus status = world.GetCityGovernanceStatus(cityId, atTick); string host = world.GetCityController(cityId, atTick); int level = world.GetCityEffectiveLevel(cityId, atTick); bool own = visitorNationId == host; DiplomacyStance stance = DiplomacyStance.Allied; bool cease = false;
            if (!own) { DiplomacyRelationSnapshot rel = world.GetRelation(visitorNationId, host); stance = rel.Stance; cease = rel.CoalitionCeasefire; }
            string denial = status == CityGovernanceStatus.Evacuated ? "CityEvacuated" : stance == DiplomacyStance.Hostile && !cease ? "HostileNation" : null;
            List<CityDistrictKind> districts = new List<CityDistrictKind>();
            if (denial == null) for (int i = 0; i < 6; i++) { int minimum = i < 2 ? 1 : i < 4 ? 2 : i == 4 ? 3 : 4; if (level < minimum) continue; if (!own && !cease && stance != DiplomacyStance.Allied && (stance == DiplomacyStance.Tense ? i != 0 : i == 3 || i == 5)) continue; districts.Add((CityDistrictKind)i); }
            return new DistrictAccessReport(cityId, visitorNationId, host, level, status, stance, cease, denial, districts);
        }
        public DistrictVisitSessionSnapshot EnterCity(WorldDiplomacyAndGrowthEngine world, string cause, string visitorPartyId, string visitorNationId, string cityId, long tick)
        {
            Token(visitorPartyId, "visitorPartyId"); Token(visitorNationId, "visitorNationId"); Token(cityId, "cityId");
            VisitOperation existing; if (causes.TryGetValue(cause ?? "", out existing)) { VisitOperation replay = new VisitOperation { Kind = "enter", Cause = cause, A = visitorPartyId, B = visitorNationId, C = existing.C, D = cityId, Tick = tick }; if (world == null || world.ScopeId != ScopeId) throw new ArgumentException("World scope mismatch"); Begin(replay); return Session(existing.Id, existing.Cause, existing.A, existing.B, existing.C, existing.D, existing.Tick, -1, VisitSessionPhase.Active, null); }
            if (world == null) throw new ArgumentNullException("world"); DistrictAccessReport access = EvaluateAccess(world, visitorNationId, cityId, tick);
            VisitOperation o = new VisitOperation { Kind = "enter", Cause = cause, A = visitorPartyId, B = visitorNationId, C = access.HostNationId, D = cityId, Tick = tick }; Begin(o);
            if (!access.EntryAllowed) throw new InvalidOperationException(access.DenialReason); if (sessions.Values.Any(s => s.VisitorPartyId == visitorPartyId && s.Phase == VisitSessionPhase.Active)) throw new InvalidOperationException("Party already visiting"); Commit(o); return sessions[o.Id];
        }
        public DistrictVisitSessionSnapshot DepartCity(string cause, string sessionId, long tick) { return End(cause, sessionId, null, tick, false); }
        public DistrictVisitSessionSnapshot ExpelVisitor(string cause, string sessionId, string reason, long tick) { Token(reason, "reason"); return End(cause, sessionId, reason, tick, true); }
        private DistrictVisitSessionSnapshot End(string cause, string id, string reason, long tick, bool expel)
        {
            Token(id, "sessionId"); VisitOperation o = new VisitOperation { Kind = expel ? "expel" : "depart", Cause = cause, A = id, B = reason, Tick = tick }; if (!Begin(o)) return sessions[id]; DistrictVisitSessionSnapshot s; if (!sessions.TryGetValue(id, out s) || s.Phase != VisitSessionPhase.Active || tick < s.EnteredTick) throw new InvalidOperationException("Session is not active"); Commit(o); return sessions[id];
        }
        public EnvoyActionRecordSnapshot ExecuteEnvoyAction(WorldDiplomacyAndGrowthEngine world, string cause, string sessionId, EnvoyActionKind actionKind, CityDistrictKind district, string targetKey, int silverPaid, long tick)
        {
            Token(sessionId, "sessionId"); if (targetKey != null) Token(targetKey, "targetKey"); VisitOperation o = new VisitOperation { Kind = "action", Cause = cause, A = sessionId, B = targetKey, C = silverPaid.ToString(CultureInfo.InvariantCulture), Number = (int)actionKind, Extra = (int)district, Tick = tick }; if (!Begin(o)) return actions[o.Id];
            if (!Enum.IsDefined(typeof(EnvoyActionKind), actionKind) || !Enum.IsDefined(typeof(CityDistrictKind), district) || silverPaid < 0) throw new ArgumentException("Invalid action"); DistrictVisitSessionSnapshot s; if (!sessions.TryGetValue(sessionId, out s) || s.Phase != VisitSessionPhase.Active || tick < s.EnteredTick) throw new InvalidOperationException("Session is not active");
            DistrictAccessReport a = EvaluateAccess(world, s.VisitorNationId, s.CityId, tick); if (!a.EntryAllowed || !a.AccessibleDistricts.Contains(district) || a.HostNationId != s.HostNationId) throw new InvalidOperationException("Access denied or city controller changed"); bool foreign = s.VisitorNationId != s.HostNationId;
            if (actionKind == EnvoyActionKind.PurchaseBlueprint) { Token(targetKey, "targetKey"); if (district != CityDistrictKind.ArchiveHall || silverPaid <= 0 || blueprints.Contains(targetKey)) throw new InvalidOperationException("Invalid blueprint purchase"); }
            else if (actionKind == EnvoyActionKind.RequestEmergencyAid) { if ((district != CityDistrictKind.SanctuaryWard && district != CityDistrictKind.GarrisonWard) || !foreign || (a.RelationStance != DiplomacyStance.Allied && !a.CoalitionCeasefire) || silverPaid != 0) throw new InvalidOperationException("Invalid aid request"); }
            else { if (!foreign || silverPaid <= 0 || (actionKind == EnvoyActionKind.HostCulturalFestival ? district != CityDistrictKind.CouncilSeat : district != CityDistrictKind.MarketSquare)) throw new InvalidOperationException("Invalid diplomatic action"); long cooldown = actionKind == EnvoyActionKind.NegotiateTradeCharter ? TradeCharterCooldownTicks : actionKind == EnvoyActionKind.HostCulturalFestival ? CulturalFestivalCooldownTicks : 0; if (cooldown != 0 && actions.Values.Any(x => x.ActionKind == actionKind && sessions[x.SessionId].VisitorNationId == s.VisitorNationId && sessions[x.SessionId].HostNationId == s.HostNationId && tick - x.Tick < cooldown)) throw new InvalidOperationException("Action cooldown"); DiplomacyRelationSnapshot rel = world.GetRelation(s.VisitorNationId, s.HostNationId); long duration = rel.Stance == DiplomacyStance.Truce ? Math.Max(1L, rel.TruceUntilTick - tick) : 0L; int delta = actionKind == EnvoyActionKind.NegotiateTradeCharter ? 12 : actionKind == EnvoyActionKind.HostCulturalFestival ? 20 : 15; world.ChangeDiplomacy("envoy-dip:" + cause, s.VisitorNationId, s.HostNationId, rel.Stance, delta, duration, tick); }
            Commit(o); return actions[o.Id];
        }
        internal void Restore(VisitOperation o)
        {
            if (!Begin(o) || o.Digest != OpDigest(o)) throw new InvalidOperationException("Invalid operation digest or duplicate cause");
            if (o.Kind == "enter") { Token(o.A, "party"); Token(o.B, "visitor"); Token(o.C, "host"); Token(o.D, "city"); if (o.Number != 0 || o.Extra != 0 || sessions.Values.Any(s => s.VisitorPartyId == o.A && s.Phase == VisitSessionPhase.Active)) throw new InvalidOperationException("Invalid entry"); }
            else if (o.Kind == "depart" || o.Kind == "expel") { Token(o.A, "session"); if (o.Kind == "expel") Token(o.B, "reason"); else if (o.B != null) throw new InvalidOperationException("Invalid departure"); DistrictVisitSessionSnapshot s; if (o.C != null || o.D != null || o.Number != 0 || o.Extra != 0 || !sessions.TryGetValue(o.A, out s) || s.Phase != VisitSessionPhase.Active || o.Tick < s.EnteredTick) throw new InvalidOperationException("Invalid session end"); }
            else if (o.Kind == "action")
            {
                DistrictVisitSessionSnapshot s; int silver; if (o.D != null || !sessions.TryGetValue(o.A ?? "", out s) || s.Phase != VisitSessionPhase.Active || o.Tick < s.EnteredTick || !Enum.IsDefined(typeof(EnvoyActionKind), o.Number) || !Enum.IsDefined(typeof(CityDistrictKind), o.Extra) || !Int32.TryParse(o.C, NumberStyles.None, CultureInfo.InvariantCulture, out silver) || silver < 0 || o.C != silver.ToString(CultureInfo.InvariantCulture)) throw new InvalidOperationException("Invalid action");
                if (o.B != null) Token(o.B, "target"); EnvoyActionKind kind = (EnvoyActionKind)o.Number; CityDistrictKind district = (CityDistrictKind)o.Extra; bool foreign = s.VisitorNationId != s.HostNationId;
                if (kind == EnvoyActionKind.PurchaseBlueprint) { Token(o.B, "target"); if (district != CityDistrictKind.ArchiveHall || silver == 0 || blueprints.Contains(o.B)) throw new InvalidOperationException("Invalid blueprint"); }
                else if (kind == EnvoyActionKind.RequestEmergencyAid) { if (!foreign || silver != 0 || (district != CityDistrictKind.SanctuaryWard && district != CityDistrictKind.GarrisonWard)) throw new InvalidOperationException("Invalid aid"); }
                else { if (!foreign || silver == 0 || (kind == EnvoyActionKind.HostCulturalFestival ? district != CityDistrictKind.CouncilSeat : district != CityDistrictKind.MarketSquare)) throw new InvalidOperationException("Invalid diplomacy"); long cooldown = kind == EnvoyActionKind.NegotiateTradeCharter ? TradeCharterCooldownTicks : kind == EnvoyActionKind.HostCulturalFestival ? CulturalFestivalCooldownTicks : 0; if (cooldown != 0 && actions.Values.Any(x => x.ActionKind == kind && sessions[x.SessionId].VisitorNationId == s.VisitorNationId && sessions[x.SessionId].HostNationId == s.HostNationId && o.Tick - x.Tick < cooldown)) throw new InvalidOperationException("Invalid cooldown"); }
            }
            else throw new InvalidOperationException("Unknown operation");
            Apply(o); journal.Add(o); causes.Add(o.Cause, o); lastTick = o.Tick;
        }
        public void Validate()
        {
            if (IsFaulted) throw new InvalidOperationException("Engine is faulted: " + FaultReason);
            try
            {
                DistrictVisitAndEnvoyEngine copy = new DistrictVisitAndEnvoyEngine(ScopeId); foreach (VisitOperation o in journal) copy.Restore(o);
                if (copy.lastTick != lastTick || copy.causes.Count != causes.Count || copy.sessions.Count != sessions.Count || copy.actions.Count != actions.Count || !copy.blueprints.SetEquals(blueprints)) throw new InvalidOperationException("State count mismatch");
                foreach (KeyValuePair<string, VisitOperation> pair in causes) { VisitOperation c; if (!copy.causes.TryGetValue(pair.Key, out c) || c.Digest != pair.Value.Digest) throw new InvalidOperationException("Cause mismatch"); }
                foreach (KeyValuePair<string, DistrictVisitSessionSnapshot> pair in sessions) { DistrictVisitSessionSnapshot s; if (!copy.sessions.TryGetValue(pair.Key, out s) || pair.Value.Digest != SessionDigest(pair.Value) || s.Digest != pair.Value.Digest) throw new InvalidOperationException("Session digest mismatch"); }
                foreach (KeyValuePair<string, EnvoyActionRecordSnapshot> pair in actions) { EnvoyActionRecordSnapshot a; if (!copy.actions.TryGetValue(pair.Key, out a) || pair.Value.Digest != ActionDigest(pair.Value) || a.Digest != pair.Value.Digest) throw new InvalidOperationException("Action digest mismatch"); }
            }
            catch (Exception ex) { IsFaulted = true; FaultReason = ex.Message; throw new InvalidOperationException("Visit validation failed", ex); }
        }
    }
    public static class DistrictVisitXmlCodec
    {
        private static string Nullable(string s) { return s == null ? "0" : "1" + s; }
        private static string Unnullable(string s) { if (s == "0") return null; if (s.Length > 0 && s[0] == '1') return s.Substring(1); throw new FormatException("Invalid nullable field"); }
        private static string Num(long n) { return n.ToString(CultureInfo.InvariantCulture); }
        public static string Serialize(DistrictVisitAndEnvoyEngine engine)
        {
            if (engine == null) throw new ArgumentNullException("engine"); engine.Validate(); StringBuilder b = new StringBuilder(); XmlWriterSettings settings = new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false };
            using (XmlWriter w = XmlWriter.Create(b, settings))
            {
                w.WriteStartElement("DistrictVisit"); w.WriteAttributeString("scope", engine.ScopeId); w.WriteAttributeString("count", Num(engine.Journal.Count()));
                foreach (VisitOperation o in engine.Journal) { w.WriteStartElement("Operation"); w.WriteAttributeString("kind", o.Kind); w.WriteAttributeString("cause", o.Cause); w.WriteAttributeString("a", Nullable(o.A)); w.WriteAttributeString("b", Nullable(o.B)); w.WriteAttributeString("c", Nullable(o.C)); w.WriteAttributeString("d", Nullable(o.D)); w.WriteAttributeString("number", Num(o.Number)); w.WriteAttributeString("extra", Num(o.Extra)); w.WriteAttributeString("tick", Num(o.Tick)); w.WriteAttributeString("digest", o.Digest); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            return b.ToString();
        }
        private static void Attributes(XmlElement e, params string[] expected)
        {
            if (e.Attributes.Count != expected.Length) throw new FormatException("Unexpected attributes"); foreach (string name in expected) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute " + name); foreach (XmlAttribute a in e.Attributes) if (a.NamespaceURI.Length != 0 || Array.IndexOf(expected, a.Name) < 0) throw new FormatException("Unknown attribute");
        }
        private static long ParseLong(string s) { long n; if (!Int64.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n) || Num(n) != s) throw new FormatException("Invalid integer"); return n; }
        private static int ParseInt(string s) { long n = ParseLong(s); if (n < Int32.MinValue || n > Int32.MaxValue) throw new FormatException("Integer out of range"); return (int)n; }
        public static DistrictVisitAndEnvoyEngine Deserialize(string xml, string expectedScopeId)
        {
            if (xml == null) throw new ArgumentNullException("xml"); DistrictVisitAndEnvoyEngine.Token(expectedScopeId, "expectedScopeId"); XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }; XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; using (XmlReader r = XmlReader.Create(new StringReader(xml), settings)) doc.Load(r);
            XmlElement root = doc.DocumentElement; if (root == null || root.Name != "DistrictVisit" || root.NamespaceURI.Length != 0) throw new FormatException("Invalid root"); foreach (XmlNode n in doc.ChildNodes) if (n != root && n.NodeType != XmlNodeType.XmlDeclaration && n.NodeType != XmlNodeType.Whitespace) throw new FormatException("Unexpected document node"); Attributes(root, "scope", "count"); if (root.GetAttribute("scope") != expectedScopeId) throw new FormatException("Scope mismatch"); int count = ParseInt(root.GetAttribute("count")); if (count < 0) throw new FormatException("Invalid count"); DistrictVisitAndEnvoyEngine engine = new DistrictVisitAndEnvoyEngine(expectedScopeId); int actual = 0;
            foreach (XmlNode node in root.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace) continue; XmlElement e = node as XmlElement; if (e == null || e.Name != "Operation" || e.NamespaceURI.Length != 0 || e.HasChildNodes) throw new FormatException("Unexpected operation node"); Attributes(e, "kind", "cause", "a", "b", "c", "d", "number", "extra", "tick", "digest"); VisitOperation o = new VisitOperation { Kind = e.GetAttribute("kind"), Cause = e.GetAttribute("cause"), A = Unnullable(e.GetAttribute("a")), B = Unnullable(e.GetAttribute("b")), C = Unnullable(e.GetAttribute("c")), D = Unnullable(e.GetAttribute("d")), Number = ParseInt(e.GetAttribute("number")), Extra = ParseInt(e.GetAttribute("extra")), Tick = ParseLong(e.GetAttribute("tick")), Digest = e.GetAttribute("digest") }; engine.Restore(o); actual++;
            }
            if (actual != count) throw new FormatException("Count mismatch"); engine.Validate(); return engine;
        }
    }
}

