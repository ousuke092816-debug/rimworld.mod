using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

internal static class MedicalAlertProjectionTests
{
    private static int checks;
    private static void Check(bool ok, string name) { checks++; if (!ok) throw new Exception(name); }
    private static void Reject(Action action, string name) { bool failed = false; try { action(); } catch (Exception) { failed = true; } Check(failed, name); }
    private static MedicalAlertObservation O(MedicalAlertCategory c, MedicalAlertSeverity s, string r, string site) { return new MedicalAlertObservation(c, s, r, site); }
    private static MedicalAlertProjectionState P(long tick, long cooldown, MedicalAlertProjectionState prior, params MedicalAlertObservation[] input) { return RimWorld17MedicalAlertProjection.Project(tick, cooldown, input, prior); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf("<state", StringComparison.Ordinal); int end = xml.LastIndexOf("</medicalAlerts>", StringComparison.Ordinal);
        string payload = xml.Substring(start, end - start); StringBuilder digest = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) digest.Append(b.ToString("x2"));
        return "<medicalAlerts digest=\"" + digest + "\">" + payload + "</medicalAlerts>";
    }
    private static void Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        MedicalAlertObservation a = O(MedicalAlertCategory.AcuteBleeding, MedicalAlertSeverity.High, "A", "site1");
        MedicalAlertObservation aCritical = O(MedicalAlertCategory.AcuteBleeding, MedicalAlertSeverity.Critical, "A", "site1");
        MedicalAlertObservation b = O(MedicalAlertCategory.AcuteBleeding, MedicalAlertSeverity.Normal, "B", "site2");
        MedicalAlertObservation disease = O(MedicalAlertCategory.UntreatedDisease, MedicalAlertSeverity.Critical, "B", "site2");
        MedicalAlertObservation hold = O(MedicalAlertCategory.UnresolvedTreatmentHold, MedicalAlertSeverity.High, "C", "site3");
        MedicalAlertObservation medicine = O(MedicalAlertCategory.MedicineShortage, MedicalAlertSeverity.Normal, "D", "site4");
        MedicalAlertObservation doctor = O(MedicalAlertCategory.DoctorOverload, MedicalAlertSeverity.High, "E", "site5");
        MedicalAlertProjectionState state = P(10, 20, null, b, a, disease, aCritical, hold, medicine, doctor, a);
        Check(state.Alerts.Count == 5, "all categories");
        Check(state.Alerts[0].Category == MedicalAlertCategory.AcuteBleeding && state.Alerts[1].Category == MedicalAlertCategory.UntreatedDisease, "severity and category ordering");
        Check(state.Alerts[2].Category == MedicalAlertCategory.UnresolvedTreatmentHold && state.Alerts[3].Category == MedicalAlertCategory.DoctorOverload && state.Alerts[4].Category == MedicalAlertCategory.MedicineShortage, "remaining ordering");
        Check(state.Alerts[0].Targets.Count == 2 && state.Alerts[0].Targets[0].ResidentId == "A" && state.Alerts[0].Targets[0].Severity == MedicalAlertSeverity.Critical && state.Alerts[0].Targets[1].SiteId == "site2", "dedup and jump targets");
        MedicalAlertProjectionState tie = P(0, 0, null, O(MedicalAlertCategory.AcuteBleeding, MedicalAlertSeverity.High, "z", "s"), O(MedicalAlertCategory.AcuteBleeding, MedicalAlertSeverity.High, "a", "s"));
        Check(tie.Alerts[0].Targets[0].ResidentId == "a", "ordinal target ties");
        Check(state.Alerts[0].Label(false) == "Acute bleeding" && state.Alerts[0].Label(true) == "急性出血", "localization");
        Check(state.Alerts[0].Explanation(true).Contains("\n- A @ site1 [危機]") && state.Alerts[0].Explanation(false).Contains("\n- B @ site2 [Normal]"), "multiline explanation");
        MedicalAlertProjectionState shuffled = P(10, 20, null, doctor, medicine, hold, a, aCritical, disease, b);
        Check(MedicalAlertProjectionXmlCodec.Serialize(state) == MedicalAlertProjectionXmlCodec.Serialize(shuffled), "input order independence");
        MedicalAlertProjectionState ongoing = P(11, 20, state, aCritical);
        Check(ongoing.Alerts.Count == 1, "continuous condition remains visible");
        MedicalAlertProjectionState gone = P(12, 20, ongoing);
        Check(gone.Alerts.Count == 0, "condition clears");
        MedicalAlertProjectionState suppressed = P(13, 20, gone, a);
        Check(suppressed.Alerts.Count == 0, "flapping suppressed");
        Check(P(29, 20, suppressed, a).Alerts.Count == 0, "before boundary");
        Check(P(30, 20, suppressed, a).Alerts.Count == 1, "cooldown boundary");
        MedicalAlertProjectionState h = P(0, 50, null, a);
        h = P(1, 50, h);
        Check(P(2, 50, h, aCritical).Alerts.Count == 1, "worsening bypasses cooldown");
        Check(P(2, 0, h, a).Alerts.Count == 1, "zero cooldown");
        Reject(delegate { P(1, 1, state, a); }, "backwards time");
        Reject(delegate { P(1, -1, null, a); }, "negative cooldown");
        Reject(delegate { P(1, 1, null, a, O(MedicalAlertCategory.DoctorOverload, MedicalAlertSeverity.High, "A", "other")); }, "conflicting sites");
        Reject(delegate { P(1, 1, null, (MedicalAlertObservation)null); }, "null item");
        Reject(delegate { O((MedicalAlertCategory)42, MedicalAlertSeverity.High, "A", "site"); }, "invalid category");
        Reject(delegate { O(MedicalAlertCategory.AcuteBleeding, (MedicalAlertSeverity)42, "A", "site"); }, "invalid severity");
        Reject(delegate { O(MedicalAlertCategory.AcuteBleeding, MedicalAlertSeverity.High, " A", "site"); }, "invalid id");
        string xml = MedicalAlertProjectionXmlCodec.Serialize(suppressed);
        MedicalAlertProjectionState loaded = MedicalAlertProjectionXmlCodec.Deserialize(xml);
        Check(MedicalAlertProjectionXmlCodec.Serialize(loaded) == xml, "canonical roundtrip");
        Check(MedicalAlertProjectionXmlCodec.Serialize(P(30, 20, loaded, a)) == MedicalAlertProjectionXmlCodec.Serialize(P(30, 20, suppressed, a)), "roundtrip cooldown");
        Check(MedicalAlertProjectionXmlCodec.Digest(state).Length == 64, "sha256");
        Reject(delegate { MedicalAlertProjectionXmlCodec.Deserialize(xml.Replace("site1", "site9")); }, "digest tampering");
        Reject(delegate { MedicalAlertProjectionXmlCodec.Deserialize(xml.Replace("<state", "<state extra=\"x\"")); }, "unknown attribute");
        Reject(delegate { MedicalAlertProjectionXmlCodec.Deserialize(Rehash(xml.Replace("<state", "<state extra=\"x\""))); }, "unknown attribute with valid digest");
        Reject(delegate { MedicalAlertProjectionXmlCodec.Deserialize(Rehash(xml.Replace("last=\"10\"", "last=\"999\""))); }, "future history with valid digest");
        Reject(delegate { MedicalAlertProjectionXmlCodec.Deserialize(Rehash(xml.Replace("category=\"AcuteBleeding\"", "category=\"0\""))); }, "numeric enum with valid digest");
        Reject(delegate { MedicalAlertProjectionXmlCodec.Deserialize("<!DOCTYPE medicalAlerts [<!ENTITY x SYSTEM 'file:///etc/passwd'>]>" + xml); }, "DTD prohibited");
        Reject(delegate { MedicalAlertProjectionXmlCodec.Deserialize(xml.Replace("visible=\"0\"", "visible=\"2\"")); }, "invalid boolean");
        MedicalAlertObservation special = O(MedicalAlertCategory.UntreatedDisease, MedicalAlertSeverity.High, "A & <B>", "site\"one");
        string escaped = MedicalAlertProjectionXmlCodec.Serialize(P(0, 0, null, special));
        Check(MedicalAlertProjectionXmlCodec.Deserialize(escaped).Alerts[0].Targets[0].ResidentId == special.ResidentId, "XML escaping");
        Check(P(Int64.MaxValue, Int64.MaxValue, P(0, 0, P(0, 0, null, a)), a).Alerts.Count == 1, "tick boundary");
        timer.Stop(); Console.WriteLine("Batch 105A: {0} checks passed in {1} ms", checks, timer.ElapsedMilliseconds);
        if (timer.ElapsedMilliseconds >= 400) throw new Exception("Test time limit exceeded.");
    }
}
