using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Inheritance.Core
{
    public static class SpentWitnessRetirementXmlCodec
    {
        private static string Hash(string value)
        {
            using (SHA256 h = SHA256.Create())
            {
                StringBuilder b = new StringBuilder();
                foreach (byte x in h.ComputeHash(Encoding.UTF8.GetBytes(value)))
                    b.Append(x.ToString("x2", CultureInfo.InvariantCulture));
                return b.ToString();
            }
        }

        private static string Value(object v)
        {
            if (v is bool) return (bool)v ? "true" : "false";
            if (v is float) return ((float)v).ToString("R", CultureInfo.InvariantCulture);
            if (v is int) return ((int)v).ToString(CultureInfo.InvariantCulture);
            return v == null ? String.Empty : v.ToString();
        }

        private static XmlElement Record(XmlDocument doc, string name, object obj)
        {
            XmlElement e = doc.CreateElement(name);
            foreach (PropertyInfo p in obj.GetType().GetProperties())
            {
                Type t = p.PropertyType;
                if (t == typeof(string) || t == typeof(int) || t == typeof(float) || t == typeof(bool) || t.IsEnum)
                    e.SetAttribute(p.Name, Value(p.GetValue(obj, null)));
            }
            return e;
        }

        private static XmlElement BuildUnsignedRoot(XmlDocument doc, SpentWitnessRetirementEngine engine)
        {
            XmlElement root = doc.CreateElement("InheritanceSpentWitnessRetirementState");
            root.SetAttribute("Version", "1");
            root.SetAttribute("SchemaVersion", ((int)engine.SchemaVersion).ToString(CultureInfo.InvariantCulture));
            root.SetAttribute("ScopeId", engine.ScopeId);
            root.SetAttribute("DefaultBatchSizeCap", engine.DefaultBatchSizeCap.ToString(CultureInfo.InvariantCulture));

            XmlElement ws = doc.CreateElement("Witnesses");
            XmlElement ds = doc.CreateElement("Dispositions");
            XmlElement bs = doc.CreateElement("Batches");
            XmlElement ix = doc.CreateElement("CompactIndex");
            XmlElement hs = doc.CreateElement("RetentionHolds");
            XmlElement cs = doc.CreateElement("UsedCauses");

            foreach (SpentFoodWitnessEntry w in engine.Witnesses)
            {
                ws.AppendChild(Record(doc, "Witness", w));
                XmlElement d = doc.CreateElement("Disposition");
                d.SetAttribute("WitnessRowId", w.WitnessRowId);
                d.SetAttribute("Value", engine.GetDisposition(w.WitnessRowId).ToString());
                ds.AppendChild(d);
            }
            foreach (RetirementBatchRecord b in engine.Batches)
            {
                XmlElement x = Record(doc, "Batch", b);
                XmlElement targets = doc.CreateElement("Targets");
                XmlElement confirmed = doc.CreateElement("Confirmed");
                XmlElement unresolved = doc.CreateElement("Unresolved");
                foreach (RetirementTargetSnapshot t in b.TargetRows)
                    targets.AppendChild(Record(doc, "Target", t));
                foreach (string id in b.ConfirmedDestroyedRowIds)
                {
                    XmlElement r = doc.CreateElement("Row");
                    r.SetAttribute("WitnessRowId", id);
                    confirmed.AppendChild(r);
                }
                foreach (string id in b.UnresolvedRowIds)
                {
                    XmlElement r = doc.CreateElement("Row");
                    r.SetAttribute("WitnessRowId", id);
                    unresolved.AppendChild(r);
                }
                x.AppendChild(targets);
                x.AppendChild(confirmed);
                x.AppendChild(unresolved);
                bs.AppendChild(x);
            }
            foreach (CompactRetiredWitnessIndexEntry i in engine.CompactIndex)
                ix.AppendChild(Record(doc, "Index", i));
            foreach (RetentionHoldRecord h in engine.RetentionHolds)
                hs.AppendChild(Record(doc, "Hold", h));
            foreach (KeyValuePair<string, string> c in engine.InternalCauses)
            {
                XmlElement ce = doc.CreateElement("Cause");
                ce.SetAttribute("CauseKey", c.Key);
                ce.SetAttribute("Binding", c.Value);
                cs.AppendChild(ce);
            }
            root.AppendChild(ws);
            root.AppendChild(ds);
            root.AppendChild(bs);
            root.AppendChild(ix);
            root.AppendChild(hs);
            root.AppendChild(cs);
            return root;
        }

        public static string ExportXml(SpentWitnessRetirementEngine engine)
        {
            if (engine == null || engine.IsFaulted) throw new InvalidOperationException("Engine is null or faulted.");
            if (engine.VerifyIntegrity().Count != 0) throw new InvalidOperationException("Engine failed integrity.");
            XmlDocument doc = new XmlDocument();
            XmlElement root = BuildUnsignedRoot(doc, engine);
            string unsignedXml = root.OuterXml;
            root.SetAttribute("StateDigest", Hash(unsignedXml));
            doc.AppendChild(root);
            return root.OuterXml;
        }

        private static string A(XmlElement e, string name)
        {
            if (!e.HasAttribute(name)) throw new InvalidOperationException("Missing attribute: " + name);
            return e.GetAttribute(name);
        }

        private static int Int(XmlElement e, string name)
        {
            int n;
            if (!Int32.TryParse(A(e, name), NumberStyles.None, CultureInfo.InvariantCulture, out n))
                throw new InvalidOperationException("Invalid integer: " + name);
            return n;
        }

        private static float Float(XmlElement e, string name)
        {
            float n;
            if (!Single.TryParse(A(e, name), NumberStyles.Float, CultureInfo.InvariantCulture, out n) ||
                Single.IsNaN(n) || Single.IsInfinity(n) || n < 0f)
                throw new InvalidOperationException("Invalid float: " + name);
            return n;
        }

        private static bool Bool(XmlElement e, string name)
        {
            string v = A(e, name);
            if (v == "true") return true;
            if (v == "false") return false;
            throw new InvalidOperationException("Invalid boolean: " + name);
        }

        private static T EnumValue<T>(XmlElement e, string name) where T : struct
        {
            string v = A(e, name);
            T n;
            if (!Enum.TryParse<T>(v, false, out n) || !Enum.IsDefined(typeof(T), n) || n.ToString() != v)
                throw new InvalidOperationException("Invalid enum: " + name);
            return n;
        }

        private static List<XmlElement> Children(XmlElement e, string name)
        {
            List<XmlElement> result = new List<XmlElement>();
            foreach (XmlNode node in e.ChildNodes)
            {
                XmlElement x = node as XmlElement;
                if (x == null || x.Name != name)
                    throw new InvalidOperationException("Unexpected child node in " + e.Name);
                result.Add(x);
            }
            return result;
        }

        private static XmlElement Section(XmlElement parent, string name)
        {
            XmlElement found = null;
            foreach (XmlNode node in parent.ChildNodes)
            {
                XmlElement x = node as XmlElement;
                if (x == null) throw new InvalidOperationException("Unexpected non-element child in " + parent.Name);
                if (x.Name == name)
                {
                    if (found != null) throw new InvalidOperationException("Duplicate section: " + name);
                    found = x;
                }
            }
            if (found == null) throw new InvalidOperationException("Missing section: " + name);
            return found;
        }

        private static List<string> Rows(XmlElement e)
        {
            List<string> r = new List<string>();
            foreach (XmlElement x in Children(e, "Row")) r.Add(A(x, "WitnessRowId"));
            return r;
        }

        public static SpentWitnessRetirementEngine ImportXml(string xml)
        {
            if (String.IsNullOrWhiteSpace(xml)) throw new ArgumentException("XML is required.", "xml");
            try { return ImportCore(xml); }
            catch (InvalidOperationException) { throw; }
            catch (Exception ex) { throw new InvalidOperationException("Invalid retirement XML.", ex); }
        }

        private static SpentWitnessRetirementEngine ImportCore(string xml)
        {
            XmlDocument doc = new XmlDocument();
            doc.XmlResolver = null;
            XmlReaderSettings settings = new XmlReaderSettings();
            settings.DtdProcessing = DtdProcessing.Prohibit;
            settings.XmlResolver = null;
            using (StringReader sr = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(sr, settings))
                doc.Load(reader);

            XmlElement root = doc.DocumentElement;
            foreach (XmlNode node in doc.ChildNodes)
            {
                if (node != root) throw new InvalidOperationException("Unexpected document content.");
            }
            if (root == null || root.Name != "InheritanceSpentWitnessRetirementState")
                throw new InvalidOperationException("Invalid root.");

            string digest = A(root, "StateDigest");
            XmlElement unsigned = (XmlElement)root.CloneNode(true);
            unsigned.RemoveAttribute("StateDigest");
            if (digest != Hash(unsigned.OuterXml))
                throw new InvalidOperationException("State digest mismatch.");

            if (A(root, "Version") != "1") throw new InvalidOperationException("Unsupported version.");
            int version = Int(root, "SchemaVersion");
            if (version != 7 && version != 8) throw new InvalidOperationException("Unsupported schema.");
            string scope = A(root, "ScopeId");
            int cap = Int(root, "DefaultBatchSizeCap");

            XmlElement ws = Section(root, "Witnesses");
            XmlElement ds = Section(root, "Dispositions");
            XmlElement bs = Section(root, "Batches");
            XmlElement ix = Section(root, "CompactIndex");
            XmlElement hs = Section(root, "RetentionHolds");
            XmlElement cs = Section(root, "UsedCauses");
            if (root.ChildNodes.Count != 6) throw new InvalidOperationException("Unexpected root sections.");

            List<SpentFoodWitnessEntry> witnesses = new List<SpentFoodWitnessEntry>();
            Dictionary<string, SpentFoodWitnessEntry> byId = new Dictionary<string, SpentFoodWitnessEntry>(StringComparer.Ordinal);
            foreach (XmlElement x in Children(ws, "Witness"))
            {
                SpentFoodWitnessEntry w = new SpentFoodWitnessEntry(
                    A(x, "WitnessRowId"), A(x, "RationId"), A(x, "FirstProofDigest"),
                    A(x, "SecondProofId"), A(x, "SecondProofIdentity"), Int(x, "RowIndex"),
                    A(x, "OriginalFoodId"), A(x, "SpentThingId"), Int(x, "Count"),
                    A(x, "FoodDefName"), A(x, "StuffDefName"), Int(x, "HitPoints"),
                    Float(x, "UnitNutrition"), EnumValue<SpentWitnessSourceStage>(x, "SourceStage"),
                    Bool(x, "SecondProofCommitted"), Bool(x, "OwnedByCoreHolder"), Bool(x, "ResidentAlreadyReleased"));
                if (A(x, "RowIdentityDigest") != w.RowIdentityDigest)
                    throw new InvalidOperationException("Witness digest mismatch.");
                witnesses.Add(w);
                byId.Add(w.WitnessRowId, w);
            }

            Dictionary<string, SpentWitnessDisposition> dispositions = new Dictionary<string, SpentWitnessDisposition>(StringComparer.Ordinal);
            foreach (XmlElement x in Children(ds, "Disposition"))
                dispositions.Add(A(x, "WitnessRowId"), EnumValue<SpentWitnessDisposition>(x, "Value"));

            List<RetirementBatchRecord> batches = new List<RetirementBatchRecord>();
            Dictionary<string, RetirementBatchRecord> byBatch = new Dictionary<string, RetirementBatchRecord>(StringComparer.Ordinal);
            foreach (XmlElement x in Children(bs, "Batch"))
            {
                List<RetirementTargetSnapshot> targets = new List<RetirementTargetSnapshot>();
                foreach (XmlElement t in Children(Section(x, "Targets"), "Target"))
                    targets.Add(new RetirementTargetSnapshot(byId[A(t, "WitnessRowId")]));
                SpentFoodWitnessEntry.RequireToken(A(x, "BatchId"), "BatchId");
                SpentFoodWitnessEntry.RequireToken(A(x, "Actor"), "Actor");
                SpentFoodWitnessEntry.RequireToken(A(x, "CauseKey"), "CauseKey");
                RetirementBatchRecord b = new RetirementBatchRecord(
                    A(x, "BatchId"), A(x, "Actor"), A(x, "CauseKey"), Int(x, "BatchSizeCap"),
                    targets, Int(x, "CreatedTick"), Int(x, "UpdatedTick"),
                    EnumValue<RetirementBatchPhase>(x, "Phase"),
                    A(x, "ApplyProofId"), A(x, "CommitProofId"), A(x, "HoldProofId"),
                    Rows(Section(x, "Confirmed")), Rows(Section(x, "Unresolved")));
                if (A(x, "TargetManifestHash") != b.TargetManifestHash || A(x, "BatchDigest") != b.BatchDigest)
                    throw new InvalidOperationException("Batch digest mismatch.");
                batches.Add(b);
                byBatch.Add(b.BatchId, b);
            }

            List<CompactRetiredWitnessIndexEntry> indexes = new List<CompactRetiredWitnessIndexEntry>();
            foreach (XmlElement x in Children(ix, "Index"))
            {
                CompactRetiredWitnessIndexEntry i = new CompactRetiredWitnessIndexEntry(
                    byId[A(x, "WitnessRowId")], A(x, "BatchId"), A(x, "DisposalProofId"), Int(x, "RetiredTick"));
                if (A(x, "IndexDigest") != i.IndexDigest)
                    throw new InvalidOperationException("Index digest mismatch.");
                indexes.Add(i);
            }

            List<RetentionHoldRecord> holds = new List<RetentionHoldRecord>();
            foreach (XmlElement x in Children(hs, "Hold"))
            {
                RetentionHoldRecord h = new RetentionHoldRecord(
                    scope, A(x, "BatchId"), byId[A(x, "WitnessRowId")],
                    EnumValue<DestroyObservationOutcome>(x, "ObservationOutcome"),
                    A(x, "FailureDetail"), Int(x, "RecordedTick"));
                if (A(x, "IdentityHash") != h.IdentityHash || A(x, "HoldDigest") != h.HoldDigest)
                    throw new InvalidOperationException("Hold digest mismatch.");
                holds.Add(h);
            }

            Dictionary<string, string> causes = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (XmlElement x in Children(cs, "Cause"))
            {
                string key = A(x, "CauseKey");
                SpentFoodWitnessEntry.RequireToken(key, "CauseKey");
                causes.Add(key, A(x, "Binding"));
            }

            if (version == 7)
            {
                if (batches.Count != 0 || indexes.Count != 0 || holds.Count != 0 || causes.Count != 0)
                    throw new InvalidOperationException("Core7 contains retirement data.");
                foreach (SpentWitnessDisposition d in dispositions.Values)
                    if (d != SpentWitnessDisposition.Live)
                        throw new InvalidOperationException("Core7 disposition.");
            }

            SpentWitnessRetirementEngine engine = SpentWitnessRetirementEngine.RestoreFromValidatedData(
                scope, (CoreSchemaMigrationVersion)version, cap, witnesses, dispositions, batches, indexes, holds, causes);
            XmlDocument expectedDoc = new XmlDocument();
            XmlElement expected = BuildUnsignedRoot(expectedDoc, engine);
            if (!String.Equals(unsigned.OuterXml, expected.OuterXml, StringComparison.Ordinal))
                throw new InvalidOperationException("Unexpected or inconsistent XML content.");
            return engine;
        }
    }
}
