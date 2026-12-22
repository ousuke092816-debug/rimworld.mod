using System;
using System.Diagnostics;
using Inheritance.Core;
class Batch128ATests
{
    static int checks;
    static void Check(bool b) { checks++; if (!b) throw new Exception("check " + checks); }
    static void Reject(string xml) { bool failed = false; try { NativeWiringChecklistXmlCodec.Deserialize(xml); } catch (Exception) { failed = true; } Check(failed); }
    static int Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        NativeWiringObservation o = new NativeWiringObservation();
        NativeWiringChecklistReport empty = PreWireLegacyCompatibilityAuditModel.Audit(o);
        Check(!empty.Passed && !empty.DependencyGraphValid && empty.Steps.Count == 16);
        foreach (NativeWiringChecklistStep step in empty.Steps) { Check(!step.Verified); o.SetVerified(step.Id, true); }
        o.DependencyInventoryComplete = true; o.CrossDllTypeLookupInventoryComplete = true;
        o.SetReference(1, 0, true); o.SetReference(2, 1, true); o.SetReference(2, 0, true);
        NativeWiringChecklistReport pass = PreWireLegacyCompatibilityAuditModel.Audit(o);
        Check(pass.Passed && pass.DependencyGraphValid && !pass.HasCycle);
        string xml = NativeWiringChecklistXmlCodec.Serialize(pass);
        Check(xml == NativeWiringChecklistXmlCodec.Serialize(pass));
        Check(NativeWiringChecklistXmlCodec.Deserialize(xml).Passed);
        foreach (NativeWiringChecklistStep step in pass.Steps) { o.SetVerified(step.Id, false); Check(!PreWireLegacyCompatibilityAuditModel.Audit(o).Passed); o.SetVerified(step.Id, true); }
        o.SetVerified("codec_life", false); Check(pass.Passed); Check(!PreWireLegacyCompatibilityAuditModel.Audit(o).Passed);
        o.SetVerified("codec_life", true); o.SetReference(0, 2, true);
        Check(PreWireLegacyCompatibilityAuditModel.Audit(o).HasCycle && !PreWireLegacyCompatibilityAuditModel.Audit(o).Passed);
        o.SetReference(0, 2, false); o.SetReference(2, 1, false); Check(!PreWireLegacyCompatibilityAuditModel.Audit(o).DependencyGraphValid);
        o.SetReference(2, 1, true); o.CrossDllTypeGetTypeAssumptionsPresent = true; Check(!PreWireLegacyCompatibilityAuditModel.Audit(o).Passed);
        o.CrossDllTypeGetTypeAssumptionsPresent = false; o.CrossDllTypeLookupInventoryComplete = false; Check(!PreWireLegacyCompatibilityAuditModel.Audit(o).Passed);
        o.CrossDllTypeLookupInventoryComplete = true; o.DependencyInventoryComplete = false; Check(!PreWireLegacyCompatibilityAuditModel.Audit(o).Passed);
        o.DependencyInventoryComplete = true;
        for (int mask = 0; mask < 512; mask++) {
            for (int a = 0; a < 3; a++) for (int b = 0; b < 3; b++) o.SetReference(a, b, (mask & (1 << (a * 3 + b))) != 0);
            bool expectedGraph = mask == ((1 << 3) | (1 << 7)) || mask == ((1 << 3) | (1 << 7) | (1 << 6));
            Check(PreWireLegacyCompatibilityAuditModel.Audit(o).DependencyGraphValid == expectedGraph);
        }
        Reject(xml.Replace("version=\"1\"", "version=\"2\""));
        Reject(xml.Replace("sha256=\"", "unknown=\""));
        Reject(xml.Replace(">110", ">010"));
        Reject(xml.Replace("</NativeWiringChecklist>", "<extra /></NativeWiringChecklist>"));
        Reject("<!DOCTYPE NativeWiringChecklist [<!ENTITY x 'x'>]>" + xml);
        Reject(" " + xml); Reject(xml + "<!--x-->");
        bool bad = false; try { o.SetVerified("bad", true); } catch (ArgumentException) { bad = true; } Check(bad);
        watch.Stop(); Console.WriteLine("Batch128A: " + checks + " checks passed; " + watch.ElapsedMilliseconds + " ms"); return 0;
    }
}


