using System;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class PreWireLegacyCompatibilityAuditTests
    {
        private static readonly string[] Ids = {
            "codec_ration", "codec_retirement", "codec_life", "codec_rescue", "codec_diplomacy", "codec_order",
            "restore_handlers", "world_projection", "colony_factory", "alert_provider", "alert_dashboard",
            "settings_read", "settings_write", "about_core", "about_world", "about_colony"
        };

        public static void Register(TestSuiteRunner runner)
        {
            for (int mask = 0; mask < 512; mask++)
            {
                int graph = mask;
                runner.Add("PreWire graph " + graph, delegate { Graph(graph); });
            }
            for (int i = 0; i < Ids.Length; i++)
            {
                int index = i;
                runner.Add("PreWire missing " + Ids[index], delegate { Missing(index); });
                runner.Add("PreWire checklist " + Ids[index], delegate { Checklist(index); });
            }
            for (int i = 0; i < 28; i++)
            {
                int bit = i;
                runner.Add("PreWire tamper bit " + bit, delegate { TamperBit(bit); });
                runner.Add("PreWire round trip bit " + bit, delegate { RoundTripBit(bit); });
            }
            runner.Add("PreWire inventories and lookup", Inventories);
            runner.Add("PreWire snapshot independence", Snapshot);
            runner.Add("PreWire unknown requirements", UnknownRequirements);
            runner.Add("PreWire index bounds", IndexBounds);
            runner.Add("PreWire null arguments", NullArguments);
            runner.Add("PreWire XML malformed structures", InvalidXml);
            runner.Add("PreWire XML noncanonical forms", NoncanonicalXml);
            runner.Add("PreWire XML external entities and size", XmlSecurity);
        }

        private static NativeWiringObservation Complete()
        {
            NativeWiringObservation o = new NativeWiringObservation();
            o.DependencyInventoryComplete = true;
            o.CrossDllTypeLookupInventoryComplete = true;
            o.SetReference(1, 0, true);
            o.SetReference(2, 1, true);
            foreach (string id in Ids) o.SetVerified(id, true);
            return o;
        }

        private static bool Edge(int graph, int from, int to)
        { return (graph & (1 << (from * 3 + to))) != 0; }

        private static bool ExpectedCycle(int graph)
        {
            for (int a = 0; a < 3; a++)
            {
                if (Edge(graph, a, a)) return true;
                for (int b = a + 1; b < 3; b++)
                    if (Edge(graph, a, b) && Edge(graph, b, a)) return true;
            }
            return (Edge(graph, 0, 1) && Edge(graph, 1, 2) && Edge(graph, 2, 0)) ||
                   (Edge(graph, 0, 2) && Edge(graph, 2, 1) && Edge(graph, 1, 0));
        }

        private static void Graph(int graph)
        {
            NativeWiringObservation o = Complete();
            for (int a = 0; a < 3; a++)
                for (int b = 0; b < 3; b++) o.SetReference(a, b, Edge(graph, a, b));
            NativeWiringChecklistReport report = PreWireLegacyCompatibilityAuditModel.Audit(o);
            bool valid = graph == ((1 << 3) | (1 << 7)) || graph == ((1 << 3) | (1 << 6) | (1 << 7));
            PureAssert.AreEqual(ExpectedCycle(graph), report.HasCycle);
            PureAssert.AreEqual(valid, report.DependencyGraphValid);
            PureAssert.AreEqual(valid, report.Passed);
        }

        private static void Missing(int index)
        {
            NativeWiringObservation o = Complete();
            o.SetVerified(Ids[index], false);
            NativeWiringChecklistReport report = PreWireLegacyCompatibilityAuditModel.Audit(o);
            PureAssert.IsTrue(report.DependencyGraphValid);
            PureAssert.IsFalse(report.Passed);
            for (int i = 0; i < Ids.Length; i++) PureAssert.AreEqual(i != index, report.Steps[i].Verified);
            o.SetVerified(Ids[index], true);
            PureAssert.IsTrue(PreWireLegacyCompatibilityAuditModel.Audit(o).Passed);
        }

        private static void Checklist(int index)
        {
            NativeWiringChecklistReport report = PreWireLegacyCompatibilityAuditModel.Audit(Complete());
            PureAssert.AreEqual(16, report.Steps.Count);
            NativeWiringChecklistStep step = report.Steps[index];
            PureAssert.AreEqual(index + 1, step.Order);
            PureAssert.AreEqual(Ids[index], step.Id);
            PureAssert.AreEqual(index < 6 ? "BUG-001" : index == 6 ? "BUG-002" : index < 13 ? "BUG-021" : "BUG-023", step.Bug);
            PureAssert.IsFalse(String.IsNullOrWhiteSpace(step.Instruction));
            PureAssert.IsTrue(step.Verified);
            PureAssert.IsTrue(PreWireLegacyCompatibilityAuditModel.IsRequirement(step.Id));
        }

        private static string Xml(NativeWiringObservation o)
        { return NativeWiringChecklistXmlCodec.Serialize(PreWireLegacyCompatibilityAuditModel.Audit(o)); }

        private static void TamperBit(int bit)
        {
            string xml = Xml(Complete());
            int start = xml.IndexOf('>') + 1;
            char flipped = xml[start + bit] == '0' ? '1' : '0';
            string tampered = xml.Substring(0, start + bit) + flipped + xml.Substring(start + bit + 1);
            PureAssert.Throws<FormatException>(delegate { NativeWiringChecklistXmlCodec.Deserialize(tampered); }, "Digest mismatch");
        }

        private static void RoundTripBit(int bit)
        {
            NativeWiringObservation o = new NativeWiringObservation();
            if (bit == 0) o.DependencyInventoryComplete = true;
            else if (bit == 1) o.CrossDllTypeLookupInventoryComplete = true;
            else if (bit == 2) o.CrossDllTypeGetTypeAssumptionsPresent = true;
            else if (bit < 12) o.SetReference((bit - 3) / 3, (bit - 3) % 3, true);
            else o.SetVerified(Ids[bit - 12], true);
            string xml = Xml(o);
            NativeWiringChecklistReport report = NativeWiringChecklistXmlCodec.Deserialize(xml);
            PureAssert.AreEqual(xml, NativeWiringChecklistXmlCodec.Serialize(report));
            PureAssert.AreEqual(bit == 0, report.DependencyInventoryComplete);
            PureAssert.AreEqual(bit == 1, report.CrossDllTypeLookupInventoryComplete);
            PureAssert.AreEqual(bit == 2, report.CrossDllTypeGetTypeAssumptionsPresent);
            for (int i = 0; i < Ids.Length; i++) PureAssert.AreEqual(bit == i + 12, report.Steps[i].Verified);
            PureAssert.AreEqual(bit >= 3 && bit < 12 && (bit - 3) / 3 == (bit - 3) % 3, report.HasCycle);
            PureAssert.IsFalse(report.Passed);
        }

        private static void Inventories()
        {
            NativeWiringObservation o = Complete();
            PureAssert.IsTrue(PreWireLegacyCompatibilityAuditModel.Audit(o).Passed);
            o.DependencyInventoryComplete = false;
            NativeWiringChecklistReport r = PreWireLegacyCompatibilityAuditModel.Audit(o);
            PureAssert.IsFalse(r.DependencyGraphValid); PureAssert.IsFalse(r.HasCycle); PureAssert.IsFalse(r.Passed);
            o.DependencyInventoryComplete = true; o.CrossDllTypeLookupInventoryComplete = false;
            r = PreWireLegacyCompatibilityAuditModel.Audit(o);
            PureAssert.IsTrue(r.DependencyGraphValid); PureAssert.IsFalse(r.Passed);
            o.CrossDllTypeLookupInventoryComplete = true; o.CrossDllTypeGetTypeAssumptionsPresent = true;
            PureAssert.IsFalse(PreWireLegacyCompatibilityAuditModel.Audit(o).Passed);
        }

        private static void Snapshot()
        {
            NativeWiringObservation o = Complete();
            NativeWiringChecklistReport report = PreWireLegacyCompatibilityAuditModel.Audit(o);
            string xml = NativeWiringChecklistXmlCodec.Serialize(report);
            o.SetVerified(Ids[0], false); o.SetReference(0, 0, true); o.DependencyInventoryComplete = false;
            PureAssert.IsTrue(report.Passed); PureAssert.IsTrue(report.Steps[0].Verified);
            PureAssert.AreEqual(xml, NativeWiringChecklistXmlCodec.Serialize(report));
            PureAssert.IsTrue(NativeWiringChecklistXmlCodec.Deserialize(xml).Passed);
            PureAssert.IsFalse(PreWireLegacyCompatibilityAuditModel.Audit(o).Passed);
            PureAssert.Throws<NotSupportedException>(delegate { ((System.Collections.Generic.IList<NativeWiringChecklistStep>)report.Steps).Clear(); });
        }

        private static void UnknownRequirements()
        {
            NativeWiringObservation o = new NativeWiringObservation();
            PureAssert.IsFalse(PreWireLegacyCompatibilityAuditModel.IsRequirement(null));
            PureAssert.IsFalse(PreWireLegacyCompatibilityAuditModel.IsRequirement("CODEC_RATION"));
            PureAssert.Throws<ArgumentException>(delegate { o.SetVerified("codec_ration ", true); });
            PureAssert.Throws<ArgumentException>(delegate { o.IsVerified(null); });
        }

        private static void IndexBounds()
        {
            NativeWiringObservation o = new NativeWiringObservation();
            PureAssert.Throws<ArgumentOutOfRangeException>(delegate { o.SetReference(-1, 0, true); });
            PureAssert.Throws<ArgumentOutOfRangeException>(delegate { o.SetReference(0, 3, true); });
            PureAssert.Throws<ArgumentOutOfRangeException>(delegate { o.HasReference(3, 0); });
            PureAssert.Throws<ArgumentOutOfRangeException>(delegate { o.HasReference(0, -1); });
        }

        private static void NullArguments()
        {
            PureAssert.Throws<ArgumentNullException>(delegate { PreWireLegacyCompatibilityAuditModel.Audit(null); });
            PureAssert.Throws<ArgumentNullException>(delegate { NativeWiringChecklistXmlCodec.Serialize(null); });
            PureAssert.Throws<ArgumentNullException>(delegate { NativeWiringChecklistXmlCodec.Deserialize(null); });
        }

        private static void InvalidXml()
        {
            string xml = Xml(Complete());
            PureAssert.Throws<FormatException>(delegate { NativeWiringChecklistXmlCodec.Deserialize(xml.Replace("version=\"1\"", "version=\"2\"")); });
            PureAssert.Throws<FormatException>(delegate { NativeWiringChecklistXmlCodec.Deserialize(xml.Replace("version=\"1\"", "version=\"1\" extra=\"x\"")); });
            PureAssert.Throws<FormatException>(delegate { NativeWiringChecklistXmlCodec.Deserialize(xml.Replace("NativeWiringChecklist", "Other")); });
            PureAssert.Throws<FormatException>(delegate { NativeWiringChecklistXmlCodec.Deserialize(xml.Replace("sha256=\"", "sha256=\"x")); });
            int start = xml.IndexOf('>') + 1;
            PureAssert.Throws<FormatException>(delegate { NativeWiringChecklistXmlCodec.Deserialize(xml.Remove(start, 1)); });
            PureAssert.Throws<FormatException>(delegate { NativeWiringChecklistXmlCodec.Deserialize(xml.Remove(start, 1).Insert(start, "x")); });
            PureAssert.Throws<FormatException>(delegate { NativeWiringChecklistXmlCodec.Deserialize(xml.Insert(start, "<extra/>")); });
        }

        private static void NoncanonicalXml()
        {
            string xml = Xml(Complete());
            PureAssert.Throws<FormatException>(delegate { NativeWiringChecklistXmlCodec.Deserialize(" " + xml); });
            PureAssert.Throws<FormatException>(delegate { NativeWiringChecklistXmlCodec.Deserialize("<?xml version=\"1.0\"?>" + xml); });
            PureAssert.Throws<FormatException>(delegate { NativeWiringChecklistXmlCodec.Deserialize(xml.Replace("version=\"1\"", "version='1'")); });
            PureAssert.Throws<FormatException>(delegate { NativeWiringChecklistXmlCodec.Deserialize(xml + "\n"); });
        }

        private static void XmlSecurity()
        {
            PureAssert.Throws<XmlException>(delegate { NativeWiringChecklistXmlCodec.Deserialize("<!DOCTYPE NativeWiringChecklist [<!ENTITY x SYSTEM 'file:///secret'>]><NativeWiringChecklist>&x;</NativeWiringChecklist>"); });
            PureAssert.Throws<XmlException>(delegate { NativeWiringChecklistXmlCodec.Deserialize("<NativeWiringChecklist>" + new string('0', 4096) + "</NativeWiringChecklist>"); });
        }
    }
}
