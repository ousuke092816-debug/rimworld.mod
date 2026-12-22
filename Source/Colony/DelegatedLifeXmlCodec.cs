using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;

namespace Inheritance.Colony
{
    public static class DelegatedLifeXmlCodec
    {
        public const int CurrentFormatVersion = 1;

        public static string Serialize(DelegatedLifeEngine engine)
        {
            if (engine == null || engine.IsFaulted)
                throw new InvalidOperationException("Cannot serialize null or faulted delegated life engine");
            engine.Validate();

            var sb = new StringBuilder();
            var settings = new XmlWriterSettings
            {
                Indent = true,
                Encoding = new UTF8Encoding(false),
                OmitXmlDeclaration = false
            };
            using (var sw = new Utf8StringWriter(sb))
            using (var w = XmlWriter.Create(sw, settings))
            {
                w.WriteStartDocument();
                w.WriteStartElement("DelegatedLifeState");
                WriteInt(w, "format", CurrentFormatVersion);
                w.WriteElementString("scopeId", engine.ScopeId);
                w.WriteElementString("siteId", engine.SiteId);
                WriteLong(w, "nextLocalId", engine.NextLocalId);

                var resList = engine.InternalResidents.Values.OrderBy(x => x.Spec.EntityId, StringComparer.Ordinal).ToList();
                var whList = engine.InternalWarehouse.Values.OrderBy(x => x.NativeThingId, StringComparer.Ordinal).ToList();
                WriteInt(w, "residentCount", resList.Count);
                WriteInt(w, "intervalCount", engine.InternalIntervals.Count);
                WriteInt(w, "alertCount", engine.InternalAlerts.Count);
                WriteInt(w, "warehouseCount", whList.Count);
                WriteInt(w, "careCount", engine.InternalCareOrders.Count);
                WriteInt(w, "productionCount", engine.InternalProductionOrders.Count);
                WriteInt(w, "usedCauseCount", engine.InternalUsedCauses.Count);

                w.WriteStartElement("residents");
                foreach (var r in resList)
                {
                    w.WriteStartElement("resident");
                    w.WriteElementString("entityId", r.Spec.EntityId);
                    w.WriteElementString("nativeId", r.Spec.NativeId);
                    w.WriteElementString("displayName", r.Spec.DisplayName);
                    w.WriteElementString("cityId", r.Spec.CityId);
                    w.WriteElementString("storeTransferId", r.Spec.StoreTransferId);
                    WriteFloat(w, "dailyNutritionDemand", r.Spec.DailyNutritionDemand);
                    WriteFloat(w, "initialFoodNutrition", r.Spec.InitialFoodNutrition);
                    WriteBool(w, "supportedForLife", r.Spec.SupportedForLife);
                    WriteOpt(w, "unsupportedReason", r.Spec.UnsupportedReason);
                    w.WriteElementString("mode", r.Mode.ToString());
                    WriteFloat(w, "currentFoodNutrition", r.CurrentFoodNutrition);
                    WriteBool(w, "workSuspended", r.WorkSuspended);
                    WriteLong(w, "pendingUnprocessedTicks", r.PendingUnprocessedTicks);
                    if (r.Reservation != null)
                    {
                        w.WriteStartElement("reservation");
                        w.WriteElementString("cause", r.Reservation.Cause);
                        w.WriteElementString("policyName", r.Reservation.PolicyName);
                        WriteInt(w, "modelVersion", r.Reservation.ModelVersion);
                        WriteLong(w, "scheduledStartTick", r.Reservation.ScheduledStartTick);
                        WriteLong(w, "createdTick", r.Reservation.CreatedTick);
                        w.WriteElementString("digest", r.Reservation.Digest);
                        w.WriteEndElement();
                    }
                    w.WriteEndElement();
                }
                w.WriteEndElement();

                w.WriteStartElement("intervals");
                foreach (var iv in engine.InternalIntervals)
                {
                    w.WriteStartElement("interval");
                    w.WriteElementString("id", iv.Id);
                    w.WriteElementString("cause", iv.Cause);
                    w.WriteElementString("entityId", iv.EntityId);
                    w.WriteElementString("cityId", iv.CityId);
                    WriteOpt(w, "previousIntervalId", iv.PreviousIntervalId);
                    WriteOpt(w, "rationProofId", iv.RationProofId);
                    WriteOpt(w, "holdReason", iv.HoldReason);
                    WriteOpt(w, "failureReason", iv.FailureReason);
                    w.WriteElementString("digest", iv.Digest);
                    WriteLong(w, "startTick", iv.StartTick);
                    WriteLong(w, "endTick", iv.EndTick);
                    WriteFloat(w, "requiredNutrition", iv.RequiredNutrition);
                    WriteFloat(w, "suppliedNutrition", iv.SuppliedNutrition);
                    WriteFloat(w, "remainingNutritionAfter", iv.RemainingNutritionAfter);
                    WriteBool(w, "workSuspended", iv.WorkSuspended);
                    w.WriteElementString("phase", iv.Phase.ToString());
                    w.WriteEndElement();
                }
                w.WriteEndElement();

                w.WriteStartElement("alerts");
                foreach (var a in engine.InternalAlerts)
                {
                    w.WriteStartElement("alert");
                    w.WriteElementString("siteId", a.SiteId);
                    w.WriteElementString("entityId", a.EntityId);
                    w.WriteElementString("residentName", a.ResidentName);
                    w.WriteElementString("reasonCode", a.ReasonCode);
                    w.WriteElementString("severity", a.Severity.ToString());
                    w.WriteElementString("recommendedAction", a.RecommendedAction.ToString());
                    WriteFloat(w, "remainingFoodDays", a.RemainingFoodDays);
                    WriteLong(w, "firstTick", a.FirstTick);
                    WriteLong(w, "lastTick", a.LastTick);
                    WriteInt(w, "aggregatedOccurrences", a.AggregatedOccurrences);
                    w.WriteEndElement();
                }
                w.WriteEndElement();

                w.WriteStartElement("warehouse");
                foreach (var s in whList)
                {
                    w.WriteStartElement("slot");
                    w.WriteElementString("nativeThingId", s.NativeThingId);
                    w.WriteElementString("cityId", s.CityId);
                    w.WriteElementString("defName", s.DefName);
                    w.WriteElementString("depositCause", s.DepositCause);
                    WriteInt(w, "quantity", s.Quantity);
                    WriteInt(w, "reservedQuantity", s.ReservedQuantity);
                    w.WriteEndElement();
                }
                w.WriteEndElement();

                w.WriteStartElement("careOrders");
                foreach (var c in engine.InternalCareOrders)
                {
                    w.WriteStartElement("care");
                    w.WriteElementString("id", c.Id);
                    w.WriteElementString("cause", c.Cause);
                    w.WriteElementString("patientEntityId", c.PatientEntityId);
                    w.WriteElementString("medicEntityId", c.MedicEntityId);
                    w.WriteElementString("injuryId", c.InjuryId);
                    w.WriteElementString("medicineNativeId", c.MedicineNativeId);
                    WriteOpt(w, "proofId", c.ProofId);
                    WriteOpt(w, "failureReason", c.FailureReason);
                    w.WriteElementString("digest", c.Digest);
                    WriteBool(w, "hasMedicalFacility", c.HasMedicalFacility);
                    WriteLong(w, "plannedTick", c.PlannedTick);
                    WriteLong(w, "committedTick", c.CommittedTick);
                    w.WriteElementString("phase", c.Phase.ToString());
                    w.WriteEndElement();
                }
                w.WriteEndElement();

                w.WriteStartElement("productionOrders");
                foreach (var p in engine.InternalProductionOrders)
                {
                    w.WriteStartElement("production");
                    w.WriteElementString("id", p.Id);
                    w.WriteElementString("cause", p.Cause);
                    w.WriteElementString("cityId", p.CityId);
                    w.WriteElementString("workerEntityId", p.WorkerEntityId);
                    w.WriteElementString("recipeId", p.RecipeId);
                    w.WriteElementString("facilityId", p.FacilityId);
                    w.WriteElementString("materialNativeId", p.MaterialNativeId);
                    w.WriteElementString("outputDefName", p.OutputDefName);
                    WriteOpt(w, "producedOutputId", p.ProducedOutputId);
                    WriteOpt(w, "resolutionProofId", p.ResolutionProofId);
                    WriteOpt(w, "failureReason", p.FailureReason);
                    w.WriteElementString("digest", p.Digest);
                    WriteInt(w, "reservedMaterialQuantity", p.ReservedMaterialQuantity);
                    WriteInt(w, "expectedOutputQuantity", p.ExpectedOutputQuantity);
                    WriteLong(w, "requiredWorkTicks", p.RequiredWorkTicks);
                    WriteLong(w, "completedWorkTicks", p.CompletedWorkTicks);
                    WriteLong(w, "createdTick", p.CreatedTick);
                    WriteLong(w, "committedTick", p.CommittedTick);
                    w.WriteElementString("phase", p.Phase.ToString());
                    w.WriteEndElement();
                }
                w.WriteEndElement();

                w.WriteStartElement("usedCauses");
                foreach (var cause in engine.InternalUsedCauses.OrderBy(x => x, StringComparer.Ordinal))
                    w.WriteElementString("cause", cause);
                w.WriteEndElement();

                w.WriteEndElement();
                w.WriteEndDocument();
            }
            return sb.ToString();
        }

        public static DelegatedLifeEngine Deserialize(string xml, string expectedScopeId = null)
        {
            if (string.IsNullOrWhiteSpace(xml)) throw new FormatException("Empty XML");
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreWhitespace = true
            };
            var doc = new XmlDocument { XmlResolver = null };
            using (var sr = new StringReader(xml))
            using (var reader = XmlReader.Create(sr, settings))
                doc.Load(reader);

            var root = doc.DocumentElement;
            if (root == null || root.Name != "DelegatedLifeState")
                throw new FormatException("Invalid root element");
            RejectAttributes(root);

            var rootFields = ReadUniqueChildren(root, new[]
            {
                "format","scopeId","siteId","nextLocalId","residentCount","intervalCount","alertCount",
                "warehouseCount","careCount","productionCount","usedCauseCount",
                "residents","intervals","alerts","warehouse","careOrders","productionOrders","usedCauses"
            }, new[]
            {
                "format","scopeId","siteId","nextLocalId","residentCount","intervalCount","alertCount",
                "warehouseCount","careCount","productionCount","usedCauseCount",
                "residents","intervals","alerts","warehouse","careOrders","productionOrders","usedCauses"
            });

            int format = ParseInt(rootFields["format"]);
            if (format != CurrentFormatVersion) throw new FormatException("Unsupported format: " + format);
            string scopeId = rootFields["scopeId"].InnerText;
            string siteId = rootFields["siteId"].InnerText;
            if (expectedScopeId != null && scopeId != expectedScopeId)
                throw new FormatException("Scope mismatch");
            long nextLocalId = ParseLong(rootFields["nextLocalId"]);
            if (nextLocalId < 1L) throw new FormatException("Invalid nextLocalId");

            var engine = new DelegatedLifeEngine(scopeId, siteId);
            engine.NextLocalId = nextLocalId;

            int expRes = ParseInt(rootFields["residentCount"]);
            int expIv = ParseInt(rootFields["intervalCount"]);
            int expAlert = ParseInt(rootFields["alertCount"]);
            int expWh = ParseInt(rootFields["warehouseCount"]);
            int expCare = ParseInt(rootFields["careCount"]);
            int expProd = ParseInt(rootFields["productionCount"]);
            int expCause = ParseInt(rootFields["usedCauseCount"]);

            var resNodes = ReadList(rootFields["residents"], "resident");
            if (resNodes.Count != expRes) throw new FormatException("residentCount mismatch");
            foreach (var n in resNodes)
            {
                var f = ReadUniqueChildren(n,
                    new[] { "entityId","nativeId","displayName","cityId","storeTransferId","dailyNutritionDemand","initialFoodNutrition","supportedForLife","unsupportedReason","mode","currentFoodNutrition","workSuspended","pendingUnprocessedTicks","reservation" },
                    new[] { "entityId","nativeId","displayName","cityId","storeTransferId","dailyNutritionDemand","initialFoodNutrition","supportedForLife","mode","currentFoodNutrition","workSuspended","pendingUnprocessedTicks" });
                var spec = new DelegatedResidentSpec(
                    f["entityId"].InnerText, f["nativeId"].InnerText, f["displayName"].InnerText, f["cityId"].InnerText,
                    f["storeTransferId"].InnerText, ParseFloat(f["dailyNutritionDemand"]), ParseFloat(f["initialFoodNutrition"]),
                    ParseBool(f["supportedForLife"]), OptText(f, "unsupportedReason"));
                engine.RegisterResident(spec);
                var rt = engine.InternalResidents[spec.EntityId];
                rt.Mode = ParseEnum<LifeResponsibilityMode>(f["mode"].InnerText);
                rt.CurrentFoodNutrition = ParseFloat(f["currentFoodNutrition"]);
                rt.WorkSuspended = ParseBool(f["workSuspended"]);
                rt.PendingUnprocessedTicks = ParseLong(f["pendingUnprocessedTicks"]);
                if (rt.PendingUnprocessedTicks < 0L || !DelegatedLifeEngine.IsFiniteNonNegative(rt.CurrentFoodNutrition))
                    throw new FormatException("Invalid resident numeric state");
                XmlElement resEl;
                if (f.TryGetValue("reservation", out resEl))
                {
                    var rf = ReadUniqueChildren(resEl,
                        new[] { "cause","policyName","modelVersion","scheduledStartTick","createdTick","digest" },
                        new[] { "cause","policyName","modelVersion","scheduledStartTick","createdTick","digest" });
                    int mv = ParseInt(rf["modelVersion"]);
                    long st = ParseLong(rf["scheduledStartTick"]);
                    long ct = ParseLong(rf["createdTick"]);
                    string dig = rf["digest"].InnerText;
                    string expectedDig = DelegatedLifeEngine.Hash("life-start-v1", scopeId, siteId, rf["cause"].InnerText,
                        spec.EntityId, spec.StoreTransferId, rf["policyName"].InnerText,
                        mv.ToString(CultureInfo.InvariantCulture), st.ToString(CultureInfo.InvariantCulture), ct.ToString(CultureInfo.InvariantCulture));
                    if (dig != expectedDig) throw new FormatException("Reservation digest mismatch");
                    rt.Reservation = new DelegatedLifeStartReservation(rf["cause"].InnerText, spec.EntityId, siteId,
                        spec.StoreTransferId, rf["policyName"].InnerText, mv, st, ct, dig);
                }
            }

            var ivNodes = ReadList(rootFields["intervals"], "interval");
            if (ivNodes.Count != expIv) throw new FormatException("intervalCount mismatch");
            foreach (var n in ivNodes)
            {
                var f = ReadUniqueChildren(n,
                    new[] { "id","cause","entityId","cityId","previousIntervalId","rationProofId","holdReason","failureReason","digest","startTick","endTick","requiredNutrition","suppliedNutrition","remainingNutritionAfter","workSuspended","phase" },
                    new[] { "id","cause","entityId","cityId","digest","startTick","endTick","requiredNutrition","suppliedNutrition","remainingNutritionAfter","workSuspended","phase" });
                engine.InternalIntervals.Add(new LifeIntervalRecord
                {
                    Id = f["id"].InnerText, Cause = f["cause"].InnerText, EntityId = f["entityId"].InnerText, CityId = f["cityId"].InnerText,
                    PreviousIntervalId = OptText(f, "previousIntervalId"), RationProofId = OptText(f, "rationProofId"),
                    HoldReason = OptText(f, "holdReason"), FailureReason = OptText(f, "failureReason"),
                    Digest = f["digest"].InnerText, StartTick = ParseLong(f["startTick"]), EndTick = ParseLong(f["endTick"]),
                    RequiredNutrition = ParseFloat(f["requiredNutrition"]), SuppliedNutrition = ParseFloat(f["suppliedNutrition"]),
                    RemainingNutritionAfter = ParseFloat(f["remainingNutritionAfter"]), WorkSuspended = ParseBool(f["workSuspended"]),
                    Phase = ParseEnum<LifeIntervalPhase>(f["phase"].InnerText)
                });
            }

            var alertNodes = ReadList(rootFields["alerts"], "alert");
            if (alertNodes.Count != expAlert) throw new FormatException("alertCount mismatch");
            foreach (var n in alertNodes)
            {
                var f = ReadUniqueChildren(n,
                    new[] { "siteId","entityId","residentName","reasonCode","severity","recommendedAction","remainingFoodDays","firstTick","lastTick","aggregatedOccurrences" },
                    new[] { "siteId","entityId","residentName","reasonCode","severity","recommendedAction","remainingFoodDays","firstTick","lastTick","aggregatedOccurrences" });
                engine.InternalAlerts.Add(new LifeAlertRecord
                {
                    SiteId = f["siteId"].InnerText, EntityId = f["entityId"].InnerText, ResidentName = f["residentName"].InnerText,
                    ReasonCode = f["reasonCode"].InnerText, Severity = ParseEnum<LifeAlertSeverity>(f["severity"].InnerText),
                    RecommendedAction = ParseEnum<LifeRecommendedAction>(f["recommendedAction"].InnerText),
                    RemainingFoodDays = ParseFloat(f["remainingFoodDays"]), FirstTick = ParseLong(f["firstTick"]),
                    LastTick = ParseLong(f["lastTick"]), AggregatedOccurrences = ParseInt(f["aggregatedOccurrences"])
                });
            }

            var whNodes = ReadList(rootFields["warehouse"], "slot");
            if (whNodes.Count != expWh) throw new FormatException("warehouseCount mismatch");
            foreach (var n in whNodes)
            {
                var f = ReadUniqueChildren(n,
                    new[] { "nativeThingId","cityId","defName","depositCause","quantity","reservedQuantity" },
                    new[] { "nativeThingId","cityId","defName","depositCause","quantity","reservedQuantity" });
                var slot = new SharedWarehouseSlotRecord
                {
                    NativeThingId = f["nativeThingId"].InnerText, CityId = f["cityId"].InnerText,
                    DefName = f["defName"].InnerText, DepositCause = f["depositCause"].InnerText,
                    Quantity = ParseInt(f["quantity"]), ReservedQuantity = ParseInt(f["reservedQuantity"])
                };
                if (engine.InternalWarehouse.ContainsKey(slot.NativeThingId)) throw new FormatException("Duplicate warehouse slot");
                engine.InternalWarehouse.Add(slot.NativeThingId, slot);
                if (!slot.DepositCause.StartsWith("prod-out:", StringComparison.Ordinal))
                    engine.InternalWarehouseCauses[slot.DepositCause] = slot.NativeThingId;
            }

            var careNodes = ReadList(rootFields["careOrders"], "care");
            if (careNodes.Count != expCare) throw new FormatException("careCount mismatch");
            foreach (var n in careNodes)
            {
                var f = ReadUniqueChildren(n,
                    new[] { "id","cause","patientEntityId","medicEntityId","injuryId","medicineNativeId","proofId","failureReason","digest","hasMedicalFacility","plannedTick","committedTick","phase" },
                    new[] { "id","cause","patientEntityId","medicEntityId","injuryId","medicineNativeId","digest","hasMedicalFacility","plannedTick","committedTick","phase" });
                engine.InternalCareOrders.Add(new MedicalCareOrderRecord
                {
                    Id = f["id"].InnerText, Cause = f["cause"].InnerText, PatientEntityId = f["patientEntityId"].InnerText,
                    MedicEntityId = f["medicEntityId"].InnerText, InjuryId = f["injuryId"].InnerText,
                    MedicineNativeId = f["medicineNativeId"].InnerText, ProofId = OptText(f, "proofId"),
                    FailureReason = OptText(f, "failureReason"), Digest = f["digest"].InnerText,
                    HasMedicalFacility = ParseBool(f["hasMedicalFacility"]), PlannedTick = ParseLong(f["plannedTick"]),
                    CommittedTick = ParseLong(f["committedTick"]), Phase = ParseEnum<CareOrderPhase>(f["phase"].InnerText)
                });
            }

            var prodNodes = ReadList(rootFields["productionOrders"], "production");
            if (prodNodes.Count != expProd) throw new FormatException("productionCount mismatch");
            foreach (var n in prodNodes)
            {
                var f = ReadUniqueChildren(n,
                    new[] { "id","cause","cityId","workerEntityId","recipeId","facilityId","materialNativeId","outputDefName","producedOutputId","resolutionProofId","failureReason","digest","reservedMaterialQuantity","expectedOutputQuantity","requiredWorkTicks","completedWorkTicks","createdTick","committedTick","phase" },
                    new[] { "id","cause","cityId","workerEntityId","recipeId","facilityId","materialNativeId","outputDefName","digest","reservedMaterialQuantity","expectedOutputQuantity","requiredWorkTicks","completedWorkTicks","createdTick","committedTick","phase" });
                engine.InternalProductionOrders.Add(new ProductionOrderRecord
                {
                    Id = f["id"].InnerText, Cause = f["cause"].InnerText, CityId = f["cityId"].InnerText,
                    WorkerEntityId = f["workerEntityId"].InnerText, RecipeId = f["recipeId"].InnerText,
                    FacilityId = f["facilityId"].InnerText, MaterialNativeId = f["materialNativeId"].InnerText,
                    OutputDefName = f["outputDefName"].InnerText, ProducedOutputId = OptText(f, "producedOutputId"), ResolutionProofId = OptText(f, "resolutionProofId"),
                    FailureReason = OptText(f, "failureReason"), Digest = f["digest"].InnerText,
                    ReservedMaterialQuantity = ParseInt(f["reservedMaterialQuantity"]), ExpectedOutputQuantity = ParseInt(f["expectedOutputQuantity"]),
                    RequiredWorkTicks = ParseLong(f["requiredWorkTicks"]), CompletedWorkTicks = ParseLong(f["completedWorkTicks"]),
                    CreatedTick = ParseLong(f["createdTick"]), CommittedTick = ParseLong(f["committedTick"]),
                    Phase = ParseEnum<ProductionOrderPhase>(f["phase"].InnerText)
                });
            }

            var causeNodes = ReadList(rootFields["usedCauses"], "cause");
            if (causeNodes.Count != expCause) throw new FormatException("usedCauseCount mismatch");
            foreach (var n in causeNodes)
            {
                RejectAttributes(n);
                if (!engine.InternalUsedCauses.Add(n.InnerText)) throw new FormatException("Duplicate usedCause");
            }

            engine.Validate();
            return engine;
        }

        private sealed class Utf8StringWriter : StringWriter
        {
            public Utf8StringWriter(StringBuilder sb) : base(sb, CultureInfo.InvariantCulture) { }
            public override Encoding Encoding { get { return new UTF8Encoding(false); } }
        }

        private static void WriteInt(XmlWriter w, string name, int v) { w.WriteElementString(name, v.ToString(CultureInfo.InvariantCulture)); }
        private static void WriteLong(XmlWriter w, string name, long v) { w.WriteElementString(name, v.ToString(CultureInfo.InvariantCulture)); }
        private static void WriteFloat(XmlWriter w, string name, float v) { w.WriteElementString(name, v.ToString("R", CultureInfo.InvariantCulture)); }
        private static void WriteBool(XmlWriter w, string name, bool v) { w.WriteElementString(name, v ? "true" : "false"); }
        private static void WriteOpt(XmlWriter w, string name, string v) { if (v != null) w.WriteElementString(name, v); }
        private static void RejectAttributes(XmlElement el) { if (el.Attributes != null && el.Attributes.Count > 0) throw new FormatException("Unexpected attribute on " + el.Name); }
        private static string OptText(Dictionary<string, XmlElement> d, string k) { XmlElement el; return d.TryGetValue(k, out el) ? el.InnerText : null; }

        private static Dictionary<string, XmlElement> ReadUniqueChildren(XmlElement parent, string[] allowed, string[] required)
        {
            RejectAttributes(parent);
            var allowSet = new HashSet<string>(allowed, StringComparer.Ordinal);
            var map = new Dictionary<string, XmlElement>(StringComparer.Ordinal);
            foreach (XmlNode node in parent.ChildNodes)
            {
                if (node.NodeType != XmlNodeType.Element) throw new FormatException("Unexpected node in " + parent.Name);
                var el = (XmlElement)node;
                if (!allowSet.Contains(el.Name)) throw new FormatException("Unknown element " + el.Name);
                if (map.ContainsKey(el.Name)) throw new FormatException("Duplicate element " + el.Name);
                RejectAttributes(el);
                map.Add(el.Name, el);
            }
            foreach (string req in required)
                if (!map.ContainsKey(req)) throw new FormatException("Missing required element " + req);
            return map;
        }

        private static List<XmlElement> ReadList(XmlElement container, string itemName)
        {
            RejectAttributes(container);
            var list = new List<XmlElement>();
            foreach (XmlNode node in container.ChildNodes)
            {
                if (node.NodeType != XmlNodeType.Element) throw new FormatException("Unexpected node in " + container.Name);
                var el = (XmlElement)node;
                if (el.Name != itemName) throw new FormatException("Unexpected item element " + el.Name);
                RejectAttributes(el);
                list.Add(el);
            }
            return list;
        }

        private static int ParseInt(XmlElement el)
        { int v; if (!int.TryParse(el.InnerText, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) throw new FormatException("Bad int: " + el.Name); return v; }
        private static long ParseLong(XmlElement el)
        { long v; if (!long.TryParse(el.InnerText, NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) throw new FormatException("Bad long: " + el.Name); return v; }
        private static float ParseFloat(XmlElement el)
        { float v; if (!float.TryParse(el.InnerText, NumberStyles.Float, CultureInfo.InvariantCulture, out v) || float.IsNaN(v) || float.IsInfinity(v)) throw new FormatException("Bad float: " + el.Name); return v; }
        private static bool ParseBool(XmlElement el)
        { if (el.InnerText == "true") return true; if (el.InnerText == "false") return false; throw new FormatException("Bad bool: " + el.Name); }
        private static TEnum ParseEnum<TEnum>(string text) where TEnum : struct
        {
            TEnum value;
            if (!Enum.TryParse<TEnum>(text, false, out value) || !Enum.IsDefined(typeof(TEnum), value) || value.ToString() != text)
                throw new FormatException("Bad enum value: " + text);
            return value;
        }
    }
}
