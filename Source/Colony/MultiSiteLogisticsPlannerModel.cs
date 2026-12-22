using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    public enum SiteStrategicEventKind { SupplyDisruption = 0, FacilityDamage = 1, BumperHarvest = 2 }
    internal static class LogisticsUtil
    {
        internal static readonly CultureInfo C = CultureInfo.InvariantCulture;
        internal static void Name(string s) { if (String.IsNullOrWhiteSpace(s)) throw new ArgumentException("Identifier is required"); }
        internal static string Key(string a, string b) { return a.Length.ToString(C) + ":" + a + b; }
        internal static string Hash(params string[] fields) {
            StringBuilder b = new StringBuilder(); foreach (string s in fields) { if (s == null) b.Append("-1:"); else { b.Append(s.Length.ToString(C)); b.Append(':'); b.Append(s); } }
            using (SHA256 h = SHA256.Create()) { byte[] bytes = h.ComputeHash(Encoding.UTF8.GetBytes(b.ToString())); StringBuilder result = new StringBuilder(); foreach (byte x in bytes) result.Append(x.ToString("x2", C)); return result.ToString(); }
        }
        internal static string S(long x) { return x.ToString(C); }
        internal static string S(int x) { return x.ToString(C); }
        internal static string S(float x) { return x.ToString("R", C); }
        internal static string S(bool x) { return x ? "true" : "false"; }
    }
    public sealed class SiteStockpilePolicy
    {
        public string SiteId { get; private set; } public string ItemDefName { get; private set; }
        public int MinReserveQuantity { get; private set; } public int TargetQuantity { get; private set; } public int MaxExportPerShipment { get; private set; }
        public SiteStockpilePolicy(string siteId, string itemDefName, int minReserveQuantity, int targetQuantity, int maxExportPerShipment) {
            LogisticsUtil.Name(siteId); LogisticsUtil.Name(itemDefName); if (minReserveQuantity < 0 || targetQuantity < minReserveQuantity || maxExportPerShipment < 0) throw new ArgumentOutOfRangeException("quantity");
            SiteId = siteId; ItemDefName = itemDefName; MinReserveQuantity = minReserveQuantity; TargetQuantity = targetQuantity; MaxExportPerShipment = maxExportPerShipment;
        }
    }
    public sealed class SiteInventorySnapshot
    {
        public string SiteId { get; private set; } public string ItemDefName { get; private set; }
        public int AvailableQuantity { get; private set; } public int ReservedQuantity { get; private set; } public int InTransitInboundQuantity { get; private set; }
        public int EffectiveQuantity { get { return checked(AvailableQuantity + InTransitInboundQuantity); } }
        public SiteInventorySnapshot(string siteId, string itemDefName, int availableQuantity, int reservedQuantity, int inTransitInboundQuantity) {
            LogisticsUtil.Name(siteId); LogisticsUtil.Name(itemDefName); if (availableQuantity < 0 || reservedQuantity < 0 || inTransitInboundQuantity < 0) throw new ArgumentOutOfRangeException("quantity");
            SiteId = siteId; ItemDefName = itemDefName; AvailableQuantity = availableQuantity; ReservedQuantity = reservedQuantity; InTransitInboundQuantity = inTransitInboundQuantity; checked { int ignored = availableQuantity + inTransitInboundQuantity; if (ignored < 0) throw new OverflowException(); }
        }
    }
    public sealed class ScheduledRouteSnapshot
    {
        public string RouteId { get; private set; } public string SourceSiteId { get; private set; } public string DestinationSiteId { get; private set; } public string ItemDefName { get; private set; }
        public long IntervalTicks { get; private set; } public int CapacityLimit { get; private set; } public long LastDispatchedTick { get; private set; } public long DisruptedUntilTick { get; private set; } public bool Enabled { get; private set; }
        internal ScheduledRouteSnapshot(string id, string src, string dst, string item, long interval, int capacity, long last, long disrupted, bool enabled) { RouteId=id; SourceSiteId=src; DestinationSiteId=dst; ItemDefName=item; IntervalTicks=interval; CapacityLimit=capacity; LastDispatchedTick=last; DisruptedUntilTick=disrupted; Enabled=enabled; }
        internal ScheduledRouteSnapshot Change(long last, long disrupted, bool enabled) { return new ScheduledRouteSnapshot(RouteId,SourceSiteId,DestinationSiteId,ItemDefName,IntervalTicks,CapacityLimit,last,disrupted,enabled); }
    }
    public sealed class PlannedShipmentProposal
    {
        public string RouteId { get; private set; } public string SourceSiteId { get; private set; } public string DestinationSiteId { get; private set; } public string ItemDefName { get; private set; }
        public int Quantity { get; private set; } public long PlannedTick { get; private set; } public int DestinationDeficitBefore { get; private set; } public int SourceSurplusBefore { get; private set; }
        internal PlannedShipmentProposal(ScheduledRouteSnapshot r, int quantity, long tick, int deficit, int surplus) { RouteId=r.RouteId; SourceSiteId=r.SourceSiteId; DestinationSiteId=r.DestinationSiteId; ItemDefName=r.ItemDefName; Quantity=quantity; PlannedTick=tick; DestinationDeficitBefore=deficit; SourceSurplusBefore=surplus; }
    }
    public sealed class SiteStrategicEventSnapshot
    {
        public string EventId { get; private set; } public string Cause { get; private set; } public SiteStrategicEventKind Kind { get; private set; } public string SiteId { get; private set; } public string AffectedRouteId { get; private set; }
        public long StartTick { get; private set; } public long EndTick { get; private set; } public float EfficiencyMultiplier { get; private set; } public bool Resolved { get; private set; } public string ResolveCause { get; private set; } public long ResolvedTick { get; private set; } public string Digest { get; private set; }
        internal SiteStrategicEventSnapshot(string id, string cause, SiteStrategicEventKind kind, string site, string route, long start, long end, float multiplier, bool resolved, string resolveCause, long resolvedTick) {
            EventId=id; Cause=cause; Kind=kind; SiteId=site; AffectedRouteId=route; StartTick=start; EndTick=end; EfficiencyMultiplier=multiplier; Resolved=resolved; ResolveCause=resolveCause; ResolvedTick=resolvedTick; Digest=CalculateDigest();
        }
        internal string CalculateDigest() { return LogisticsUtil.Hash(EventId,Cause,LogisticsUtil.S((int)Kind),SiteId,AffectedRouteId,LogisticsUtil.S(StartTick),LogisticsUtil.S(EndTick),LogisticsUtil.S(EfficiencyMultiplier),LogisticsUtil.S(Resolved),ResolveCause,LogisticsUtil.S(ResolvedTick)); }
        internal SiteStrategicEventSnapshot Resolve(string cause, long tick) { return new SiteStrategicEventSnapshot(EventId,Cause,Kind,SiteId,AffectedRouteId,StartTick,EndTick,EfficiencyMultiplier,true,cause,tick); }
    }
    internal sealed class LogisticsDispatch { internal string Cause, RouteId; internal long Tick; }
    public sealed class MultiSiteLogisticsPlannerEngine
    {
        internal readonly SortedDictionary<string, SiteStockpilePolicy> Policies = new SortedDictionary<string, SiteStockpilePolicy>(StringComparer.Ordinal);
        internal readonly SortedDictionary<string, ScheduledRouteSnapshot> Routes = new SortedDictionary<string, ScheduledRouteSnapshot>(StringComparer.Ordinal);
        internal readonly SortedDictionary<string, SiteStrategicEventSnapshot> Events = new SortedDictionary<string, SiteStrategicEventSnapshot>(StringComparer.Ordinal);
        internal readonly HashSet<string> DisruptionMembers = new HashSet<string>(StringComparer.Ordinal);
        internal readonly SortedDictionary<string, LogisticsDispatch> Dispatches = new SortedDictionary<string, LogisticsDispatch>(StringComparer.Ordinal);
        public string ScopeId { get; private set; } public bool IsFaulted { get; private set; } public string FaultReason { get; private set; }
        public MultiSiteLogisticsPlannerEngine(string scopeId) { LogisticsUtil.Name(scopeId); ScopeId=scopeId; }
        private void Gate() { if (IsFaulted) throw new InvalidOperationException("Planner is faulted: " + FaultReason); }
        public ReadOnlyCollection<SiteStockpilePolicy> ReadPolicies() { Gate(); return new List<SiteStockpilePolicy>(Policies.Values).AsReadOnly(); }
        public ReadOnlyCollection<ScheduledRouteSnapshot> ReadRoutes() { Gate(); return new List<ScheduledRouteSnapshot>(Routes.Values).AsReadOnly(); }
        public ReadOnlyCollection<SiteStrategicEventSnapshot> ReadEvents() { Gate(); return new List<SiteStrategicEventSnapshot>(Events.Values).AsReadOnly(); }
        public void UpsertPolicy(SiteStockpilePolicy policy) { Gate(); if (policy == null) throw new ArgumentNullException("policy"); Policies[LogisticsUtil.Key(policy.SiteId,policy.ItemDefName)]=policy; }
        public void RegisterRoute(string routeId, string sourceSiteId, string destinationSiteId, string itemDefName, long intervalTicks, int capacityLimit, long initialTick, bool enabled = true) {
            Gate(); LogisticsUtil.Name(routeId); LogisticsUtil.Name(sourceSiteId); LogisticsUtil.Name(destinationSiteId); LogisticsUtil.Name(itemDefName);
            if (sourceSiteId == destinationSiteId || intervalTicks <= 0 || capacityLimit <= 0 || initialTick < 0 || Routes.ContainsKey(routeId)) throw new ArgumentException("Invalid or duplicate route");
            Routes.Add(routeId,new ScheduledRouteSnapshot(routeId,sourceSiteId,destinationSiteId,itemDefName,intervalTicks,capacityLimit,initialTick,-1,enabled));
        }
        private ScheduledRouteSnapshot Route(string id) { LogisticsUtil.Name(id); ScheduledRouteSnapshot r; if (!Routes.TryGetValue(id,out r)) throw new ArgumentException("Unknown route"); return r; }
        public void SetRouteEnabled(string routeId, bool enabled) { Gate(); ScheduledRouteSnapshot r=Route(routeId); Routes[routeId]=r.Change(r.LastDispatchedTick,r.DisruptedUntilTick,enabled); }
        private bool CauseUsed(string cause) { if (Dispatches.ContainsKey(cause)) return true; foreach (SiteStrategicEventSnapshot e in Events.Values) if (e.Cause == cause || e.ResolveCause == cause) return true; return false; }
        public void RecordRouteDispatched(string cause, string routeId, long tick) {
            Gate(); LogisticsUtil.Name(cause); LogisticsDispatch d; if (Dispatches.TryGetValue(cause,out d)) { if (d.RouteId == routeId && d.Tick == tick) return; throw new ArgumentException("Cause conflict"); }
            if (CauseUsed(cause)) throw new ArgumentException("Cause conflict"); ScheduledRouteSnapshot r=Route(routeId); if (tick < r.LastDispatchedTick) throw new ArgumentOutOfRangeException("tick");
            Dispatches.Add(cause,new LogisticsDispatch { Cause=cause, RouteId=routeId, Tick=tick }); Routes[routeId]=r.Change(tick,r.DisruptedUntilTick,r.Enabled);
        }
        public ReadOnlyCollection<PlannedShipmentProposal> GenerateDueShipments(long currentTick, IEnumerable<SiteInventorySnapshot> inventories) {
            Gate(); if (currentTick < 0) throw new ArgumentOutOfRangeException("currentTick"); if (inventories == null) throw new ArgumentNullException("inventories");
            Dictionary<string,long> available=new Dictionary<string,long>(StringComparer.Ordinal), effective=new Dictionary<string,long>(StringComparer.Ordinal);
            foreach (SiteInventorySnapshot i in inventories) { if (i == null) throw new ArgumentException("Null inventory"); string k=LogisticsUtil.Key(i.SiteId,i.ItemDefName); if (available.ContainsKey(k)) throw new ArgumentException("Duplicate inventory"); available.Add(k,i.AvailableQuantity); effective.Add(k,i.EffectiveQuantity); }
            List<PlannedShipmentProposal> result=new List<PlannedShipmentProposal>();
            foreach (ScheduledRouteSnapshot r in Routes.Values) {
                if (!r.Enabled || currentTick < r.LastDispatchedTick || currentTick-r.LastDispatchedTick < r.IntervalTicks) continue;
                bool blocked=false; foreach (SiteStrategicEventSnapshot e in Events.Values) if (!e.Resolved && e.Kind == SiteStrategicEventKind.SupplyDisruption && e.AffectedRouteId == r.RouteId && e.StartTick <= currentTick && currentTick < e.EndTick) { blocked=true; break; } if (blocked) continue;
                string sk=LogisticsUtil.Key(r.SourceSiteId,r.ItemDefName), dk=LogisticsUtil.Key(r.DestinationSiteId,r.ItemDefName); SiteStockpilePolicy sp,dp; long sa,de;
                if (!Policies.TryGetValue(sk,out sp) || !Policies.TryGetValue(dk,out dp) || !available.TryGetValue(sk,out sa) || !effective.TryGetValue(dk,out de)) continue;
                int deficit=(int)Math.Max(0L,(long)dp.TargetQuantity-de), surplus=(int)Math.Max(0L,sa-sp.MinReserveQuantity);
                int qty=Math.Min(Math.Min(deficit,surplus),Math.Min(r.CapacityLimit,sp.MaxExportPerShipment)); if (qty <= 0) continue;
                result.Add(new PlannedShipmentProposal(r,qty,currentTick,deficit,surplus)); available[sk]-=qty; effective[sk]-=qty; effective[dk]+=qty;
            } return result.AsReadOnly();
        }
        public float GetSiteProductionEfficiency(string siteId, long atTick) {
            Gate(); LogisticsUtil.Name(siteId); if (atTick < 0) throw new ArgumentOutOfRangeException("atTick"); double value=1.0;
            foreach (SiteStrategicEventSnapshot e in Events.Values) if (!e.Resolved && e.SiteId==siteId && e.Kind!=SiteStrategicEventKind.SupplyDisruption && e.StartTick<=atTick && atTick<e.EndTick) value*=e.EfficiencyMultiplier;
            return (float)Math.Max(0.0,Math.Min(2.0,value));
        }
        public SiteStrategicEventSnapshot TriggerEvent(string cause, SiteStrategicEventKind kind, string siteId, string affectedRouteId, long startTick, long durationTicks, float efficiencyMultiplier) {
            Gate(); LogisticsUtil.Name(cause); LogisticsUtil.Name(siteId); if (startTick<0 || durationTicks<=0) throw new ArgumentOutOfRangeException("durationTicks"); long end=checked(startTick+durationTicks);
            foreach (SiteStrategicEventSnapshot old in Events.Values) if (old.Cause==cause) { if (old.Kind==kind && old.SiteId==siteId && old.AffectedRouteId==affectedRouteId && old.StartTick==startTick && old.EndTick==end && old.EfficiencyMultiplier==efficiencyMultiplier) return old; throw new ArgumentException("Cause conflict"); }
            if (CauseUsed(cause)) throw new ArgumentException("Cause conflict"); foreach (SiteStrategicEventSnapshot old in Events.Values) if (old.StartTick>startTick) throw new ArgumentOutOfRangeException("startTick");
            ScheduledRouteSnapshot r=null; if (kind==SiteStrategicEventKind.SupplyDisruption) { r=Route(affectedRouteId); if (efficiencyMultiplier!=1f) throw new ArgumentException("Invalid multiplier"); }
            else if (kind==SiteStrategicEventKind.FacilityDamage) { if (affectedRouteId!=null || !(efficiencyMultiplier>=0f && efficiencyMultiplier<1f)) throw new ArgumentException("Invalid damage"); }
            else if (kind==SiteStrategicEventKind.BumperHarvest) { if (affectedRouteId!=null || !(efficiencyMultiplier>1f && efficiencyMultiplier<=2f)) throw new ArgumentException("Invalid harvest"); }
            else throw new ArgumentException("Invalid event kind");
            string id=LogisticsUtil.Hash(ScopeId,cause); SiteStrategicEventSnapshot ev=new SiteStrategicEventSnapshot(id,cause,kind,siteId,affectedRouteId,startTick,end,efficiencyMultiplier,false,null,-1);
            Events.Add(id,ev); if (r!=null) { DisruptionMembers.Add(id); Routes[r.RouteId]=r.Change(r.LastDispatchedTick,Math.Max(r.DisruptedUntilTick,end),r.Enabled); } return ev;
        }
        public SiteStrategicEventSnapshot ResolveEvent(string cause, string eventId, long resolveTick) {
            Gate(); LogisticsUtil.Name(cause); LogisticsUtil.Name(eventId); SiteStrategicEventSnapshot e; if (!Events.TryGetValue(eventId,out e)) throw new ArgumentException("Unknown event");
            if (e.Resolved && e.ResolveCause==cause && e.ResolvedTick==resolveTick) return e;
            if (CauseUsed(cause) || e.Resolved) throw new ArgumentException("Cause conflict or event resolved"); if (resolveTick<e.StartTick) throw new ArgumentOutOfRangeException("resolveTick");
            e=e.Resolve(cause,resolveTick); Events[eventId]=e; if (e.Kind==SiteStrategicEventKind.SupplyDisruption) { ScheduledRouteSnapshot r=Route(e.AffectedRouteId); long until=-1; foreach (SiteStrategicEventSnapshot x in Events.Values) if (x.Kind==SiteStrategicEventKind.SupplyDisruption && x.AffectedRouteId==r.RouteId) { if (!x.Resolved && x.StartTick<=resolveTick && resolveTick<x.EndTick) { DisruptionMembers.Add(x.EventId); until=Math.Max(until,x.EndTick); } else DisruptionMembers.Remove(x.EventId); } Routes[r.RouteId]=r.Change(r.LastDispatchedTick,until,r.Enabled); } return e;
        }
        public void Validate() {
            Gate(); try {
                LogisticsUtil.Name(ScopeId); HashSet<string> causes=new HashSet<string>(StringComparer.Ordinal);
                foreach (KeyValuePair<string,SiteStockpilePolicy> p in Policies) { SiteStockpilePolicy x=p.Value; new SiteStockpilePolicy(x.SiteId,x.ItemDefName,x.MinReserveQuantity,x.TargetQuantity,x.MaxExportPerShipment); if (p.Key!=LogisticsUtil.Key(x.SiteId,x.ItemDefName)) throw new InvalidOperationException("Policy key"); }
                foreach (KeyValuePair<string,ScheduledRouteSnapshot> p in Routes) { ScheduledRouteSnapshot r=p.Value; LogisticsUtil.Name(r.RouteId); LogisticsUtil.Name(r.SourceSiteId); LogisticsUtil.Name(r.DestinationSiteId); LogisticsUtil.Name(r.ItemDefName); if (p.Key!=r.RouteId || r.SourceSiteId==r.DestinationSiteId || r.IntervalTicks<=0 || r.CapacityLimit<=0 || r.LastDispatchedTick<0) throw new InvalidOperationException("Invalid route"); long until=-1; foreach (SiteStrategicEventSnapshot e in Events.Values) if (DisruptionMembers.Contains(e.EventId) && !e.Resolved && e.Kind==SiteStrategicEventKind.SupplyDisruption && e.AffectedRouteId==r.RouteId) until=Math.Max(until,e.EndTick); if (until!=r.DisruptedUntilTick) throw new InvalidOperationException("Disruption mismatch"); }
                foreach (KeyValuePair<string,SiteStrategicEventSnapshot> p in Events) { SiteStrategicEventSnapshot e=p.Value; LogisticsUtil.Name(e.Cause); LogisticsUtil.Name(e.SiteId); if (p.Key!=e.EventId || e.EventId!=LogisticsUtil.Hash(ScopeId,e.Cause) || e.Digest!=e.CalculateDigest() || e.StartTick<0 || e.EndTick<=e.StartTick || !causes.Add(e.Cause)) throw new InvalidOperationException("Invalid event");
                    if (e.Resolved) { LogisticsUtil.Name(e.ResolveCause); if (e.ResolvedTick<e.StartTick || !causes.Add(e.ResolveCause)) throw new InvalidOperationException("Invalid resolution"); } else if (e.ResolveCause!=null || e.ResolvedTick!=-1) throw new InvalidOperationException("Invalid unresolved event");
                    if (e.Kind==SiteStrategicEventKind.SupplyDisruption) { if (e.AffectedRouteId==null || !Routes.ContainsKey(e.AffectedRouteId) || e.EfficiencyMultiplier!=1f) throw new InvalidOperationException("Invalid disruption"); }
                    else if (e.Kind==SiteStrategicEventKind.FacilityDamage) { if (e.AffectedRouteId!=null || !(e.EfficiencyMultiplier>=0f && e.EfficiencyMultiplier<1f)) throw new InvalidOperationException("Invalid damage"); }
                    else if (e.Kind==SiteStrategicEventKind.BumperHarvest) { if (e.AffectedRouteId!=null || !(e.EfficiencyMultiplier>1f && e.EfficiencyMultiplier<=2f)) throw new InvalidOperationException("Invalid harvest"); } else throw new InvalidOperationException("Invalid event kind");
                }
                foreach (string id in DisruptionMembers) { SiteStrategicEventSnapshot member; if (!Events.TryGetValue(id,out member) || member.Resolved || member.Kind!=SiteStrategicEventKind.SupplyDisruption) throw new InvalidOperationException("Invalid disruption member"); }
                foreach (KeyValuePair<string,LogisticsDispatch> p in Dispatches) { LogisticsDispatch d=p.Value; LogisticsUtil.Name(d.Cause); ScheduledRouteSnapshot r; if (p.Key!=d.Cause || !causes.Add(d.Cause) || !Routes.TryGetValue(d.RouteId,out r) || d.Tick<0 || d.Tick>r.LastDispatchedTick) throw new InvalidOperationException("Invalid dispatch"); }
            } catch (Exception ex) { IsFaulted=true; FaultReason=ex.Message; throw new InvalidOperationException("Invalid logistics state",ex); }
        }
    }
    public static class MultiSiteLogisticsXmlCodec
    {
        private static string N(string x) { return x ?? ""; }
        private static void Attr(XmlElement e, string name, string value) { e.SetAttribute(name,value); }
        private static XmlElement Add(XmlDocument d, XmlElement parent, string name) { XmlElement e=d.CreateElement(name); parent.AppendChild(e); return e; }
        private static void Fields(XmlElement e, params string[] names) {
            if (e.NamespaceURI.Length!=0 || e.Attributes.Count!=names.Length) throw new FormatException("Unexpected attributes on " + e.Name);
            foreach (string name in names) if (!e.HasAttribute(name)) throw new FormatException("Missing attribute " + name);
            foreach (XmlAttribute a in e.Attributes) if (a.NamespaceURI.Length!=0 || Array.IndexOf(names,a.Name)<0) throw new FormatException("Unknown attribute " + a.Name);
        }
        private static List<XmlElement> Children(XmlElement e, string name) {
            List<XmlElement> result=new List<XmlElement>(); foreach (XmlNode node in e.ChildNodes) { XmlElement c=node as XmlElement; if (c==null || c.Name!=name || c.NamespaceURI.Length!=0) throw new FormatException("Unexpected XML content in " + e.Name); result.Add(c); } return result;
        }
        private static string A(XmlElement e,string name) { return e.GetAttribute(name); }
        private static long L(XmlElement e,string name) { long x; if (!Int64.TryParse(A(e,name),NumberStyles.AllowLeadingSign,LogisticsUtil.C,out x)) throw new FormatException("Invalid integer " + name); return x; }
        private static int I(XmlElement e,string name) { int x; if (!Int32.TryParse(A(e,name),NumberStyles.AllowLeadingSign,LogisticsUtil.C,out x)) throw new FormatException("Invalid integer " + name); return x; }
        private static float F(XmlElement e,string name) { float x; if (!Single.TryParse(A(e,name),NumberStyles.Float,LogisticsUtil.C,out x) || Single.IsNaN(x) || Single.IsInfinity(x)) throw new FormatException("Invalid float " + name); return x; }
        private static bool B(XmlElement e,string name) { string x=A(e,name); if (x=="true") return true; if (x=="false") return false; throw new FormatException("Invalid boolean " + name); }
        private static string Optional(string x) { return x.Length==0 ? null : x; }
        private static void Empty(XmlElement e) { if (e.HasChildNodes) throw new FormatException("Unexpected child of " + e.Name); }
        private static void Canonical(XmlElement e, List<string> values, bool root) {
            values.Add(e.Name); List<string> names=new List<string>(); foreach (XmlAttribute a in e.Attributes) if (!(root && a.Name=="digest")) names.Add(a.Name); names.Sort(StringComparer.Ordinal); values.Add(LogisticsUtil.S(names.Count)); foreach (string n in names) { values.Add(n); values.Add(e.GetAttribute(n)); }
            values.Add(LogisticsUtil.S(e.ChildNodes.Count)); foreach (XmlNode n in e.ChildNodes) { XmlElement child=n as XmlElement; if (child==null) throw new FormatException("Unexpected XML content"); Canonical(child,values,false); }
        }
        private static string TreeDigest(XmlElement root) { List<string> fields=new List<string>(); Canonical(root,fields,true); return LogisticsUtil.Hash(fields.ToArray()); }
        public static string Serialize(MultiSiteLogisticsPlannerEngine engine) {
            if (engine==null || engine.IsFaulted) throw new InvalidOperationException("Cannot serialize null or faulted engine"); engine.Validate();
            XmlDocument d=new XmlDocument(); XmlElement root=d.CreateElement("MultiSiteLogistics"); d.AppendChild(root);
            Attr(root,"format","1"); Attr(root,"scope",engine.ScopeId); Attr(root,"policyCount",LogisticsUtil.S(engine.Policies.Count)); Attr(root,"routeCount",LogisticsUtil.S(engine.Routes.Count)); Attr(root,"eventCount",LogisticsUtil.S(engine.Events.Count)); Attr(root,"dispatchCount",LogisticsUtil.S(engine.Dispatches.Count));
            XmlElement policies=Add(d,root,"policies"); foreach (SiteStockpilePolicy p in engine.Policies.Values) { XmlElement e=Add(d,policies,"policy"); Attr(e,"site",p.SiteId); Attr(e,"item",p.ItemDefName); Attr(e,"min",LogisticsUtil.S(p.MinReserveQuantity)); Attr(e,"target",LogisticsUtil.S(p.TargetQuantity)); Attr(e,"maxExport",LogisticsUtil.S(p.MaxExportPerShipment)); }
            XmlElement routes=Add(d,root,"routes"); foreach (ScheduledRouteSnapshot r in engine.Routes.Values) { XmlElement e=Add(d,routes,"route"); Attr(e,"id",r.RouteId); Attr(e,"source",r.SourceSiteId); Attr(e,"destination",r.DestinationSiteId); Attr(e,"item",r.ItemDefName); Attr(e,"interval",LogisticsUtil.S(r.IntervalTicks)); Attr(e,"capacity",LogisticsUtil.S(r.CapacityLimit)); Attr(e,"last",LogisticsUtil.S(r.LastDispatchedTick)); Attr(e,"disruptedUntil",LogisticsUtil.S(r.DisruptedUntilTick)); Attr(e,"enabled",LogisticsUtil.S(r.Enabled)); }
            XmlElement events=Add(d,root,"events"); foreach (SiteStrategicEventSnapshot x in engine.Events.Values) { XmlElement e=Add(d,events,"event"); Attr(e,"id",x.EventId); Attr(e,"cause",x.Cause); Attr(e,"kind",LogisticsUtil.S((int)x.Kind)); Attr(e,"site",x.SiteId); Attr(e,"route",N(x.AffectedRouteId)); Attr(e,"start",LogisticsUtil.S(x.StartTick)); Attr(e,"end",LogisticsUtil.S(x.EndTick)); Attr(e,"multiplier",LogisticsUtil.S(x.EfficiencyMultiplier)); Attr(e,"resolved",LogisticsUtil.S(x.Resolved)); Attr(e,"resolveCause",N(x.ResolveCause)); Attr(e,"resolvedTick",LogisticsUtil.S(x.ResolvedTick)); Attr(e,"digest",x.Digest); Attr(e,"tracked",LogisticsUtil.S(engine.DisruptionMembers.Contains(x.EventId))); }
            XmlElement dispatches=Add(d,root,"dispatches"); foreach (LogisticsDispatch x in engine.Dispatches.Values) { XmlElement e=Add(d,dispatches,"dispatch"); Attr(e,"cause",x.Cause); Attr(e,"route",x.RouteId); Attr(e,"tick",LogisticsUtil.S(x.Tick)); }
            Attr(root,"digest",TreeDigest(root)); return d.OuterXml;
        }
        public static MultiSiteLogisticsPlannerEngine Deserialize(string xml, string expectedScopeId = null) {
            if (xml==null) throw new ArgumentNullException("xml"); XmlDocument d=new XmlDocument(); d.XmlResolver=null;
            XmlReaderSettings settings=new XmlReaderSettings(); settings.DtdProcessing=DtdProcessing.Prohibit; settings.XmlResolver=null; settings.IgnoreWhitespace=true;
            using (StringReader sr=new StringReader(xml)) using (XmlReader reader=XmlReader.Create(sr,settings)) d.Load(reader);
            XmlElement root=d.DocumentElement; if (root==null || root.Name!="MultiSiteLogistics" || root.NamespaceURI.Length!=0) throw new FormatException("Invalid root");
            Fields(root,"format","scope","policyCount","routeCount","eventCount","dispatchCount","digest"); if (A(root,"format")!="1") throw new FormatException("Invalid format"); if (A(root,"digest")!=TreeDigest(root)) throw new FormatException("State digest mismatch");
            string scope=A(root,"scope"); if (expectedScopeId!=null && scope!=expectedScopeId) throw new FormatException("Scope mismatch"); MultiSiteLogisticsPlannerEngine engine=new MultiSiteLogisticsPlannerEngine(scope);
            Dictionary<string,XmlElement> sections=new Dictionary<string,XmlElement>(StringComparer.Ordinal); foreach (XmlNode n in root.ChildNodes) { XmlElement e=n as XmlElement; if (e==null || e.NamespaceURI.Length!=0 || (e.Name!="policies" && e.Name!="routes" && e.Name!="events" && e.Name!="dispatches") || sections.ContainsKey(e.Name)) throw new FormatException("Invalid section"); Fields(e); sections.Add(e.Name,e); } if (sections.Count!=4) throw new FormatException("Missing section");
            List<XmlElement> policies=Children(sections["policies"],"policy"), routes=Children(sections["routes"],"route"), events=Children(sections["events"],"event"), dispatches=Children(sections["dispatches"],"dispatch");
            if (I(root,"policyCount")!=policies.Count || I(root,"routeCount")!=routes.Count || I(root,"eventCount")!=events.Count || I(root,"dispatchCount")!=dispatches.Count) throw new FormatException("Count mismatch");
            foreach (XmlElement e in policies) { Fields(e,"site","item","min","target","maxExport"); Empty(e); SiteStockpilePolicy p=new SiteStockpilePolicy(A(e,"site"),A(e,"item"),I(e,"min"),I(e,"target"),I(e,"maxExport")); engine.Policies.Add(LogisticsUtil.Key(p.SiteId,p.ItemDefName),p); }
            foreach (XmlElement e in routes) { Fields(e,"id","source","destination","item","interval","capacity","last","disruptedUntil","enabled"); Empty(e); engine.RegisterRoute(A(e,"id"),A(e,"source"),A(e,"destination"),A(e,"item"),L(e,"interval"),I(e,"capacity"),L(e,"last"),B(e,"enabled")); ScheduledRouteSnapshot r=engine.Routes[A(e,"id")]; engine.Routes[r.RouteId]=r.Change(r.LastDispatchedTick,L(e,"disruptedUntil"),r.Enabled); }
            foreach (XmlElement e in events) { Fields(e,"id","cause","kind","site","route","start","end","multiplier","resolved","resolveCause","resolvedTick","digest","tracked"); Empty(e); int kind=I(e,"kind"); if (kind<0 || kind>2) throw new FormatException("Invalid event kind"); SiteStrategicEventSnapshot x=new SiteStrategicEventSnapshot(A(e,"id"),A(e,"cause"),(SiteStrategicEventKind)kind,A(e,"site"),Optional(A(e,"route")),L(e,"start"),L(e,"end"),F(e,"multiplier"),B(e,"resolved"),Optional(A(e,"resolveCause")),L(e,"resolvedTick")); if (x.Digest!=A(e,"digest")) throw new FormatException("Event digest mismatch"); engine.Events.Add(x.EventId,x); if (B(e,"tracked")) engine.DisruptionMembers.Add(x.EventId); }
            foreach (XmlElement e in dispatches) { Fields(e,"cause","route","tick"); Empty(e); LogisticsDispatch x=new LogisticsDispatch { Cause=A(e,"cause"), RouteId=A(e,"route"), Tick=L(e,"tick") }; engine.Dispatches.Add(x.Cause,x); }
            engine.Validate(); return engine;
        }
    }
}
