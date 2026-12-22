using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Colony;

internal static class Batch124ATests
{
    private static int checks;
    private static void Check(bool condition, string name) { checks++; if (!condition) throw new Exception(name); }
    private static void Reject(Action action, string name) { checks++; try { action(); } catch (Exception) { return; } throw new Exception("Expected rejection: " + name); }
    private static string Redigest(string xml)
    {
        int start = xml.IndexOf("<State", StringComparison.Ordinal), end = xml.LastIndexOf("</Recovery>", StringComparison.Ordinal);
        string state = xml.Substring(start, end - start); StringBuilder hash = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(state))) hash.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return "<Recovery digest=\"" + hash + "\">" + state + "</Recovery>";
    }
    private static void Invariants(DelegatedDisasterRecoveryModel model)
    {
        foreach (RecoveryResource r in new RecoveryResource[] { RecoveryResource.Food, RecoveryResource.Medicine, RecoveryResource.Fuel })
            Check(model.OnHand(r) >= 0 && model.Reserved(r) >= 0 && model.Reserved(r) <= model.OnHand(r) && model.Available(r) == model.OnHand(r) - model.Reserved(r), "stock invariant");
        foreach (RecoveryOrder o in model.Orders) if (o.State == RecoveryOrderState.HeldUnresolved) Check(o.Deadline > model.Tick && o.Deadline - model.Tick <= DelegatedDisasterRecoveryModel.MaximumHoldTicks, "bounded hold");
    }
    public static int Main()
    {
        Stopwatch clock = Stopwatch.StartNew();
        DisasterCondition all = DisasterCondition.Raid | DisasterCondition.ToxicFallout | DisasterCondition.SolarFlare | DisasterCondition.ColdSnap | DisasterCondition.MedicineDepletion;
        DelegatedDisasterRecoveryModel m = new DelegatedDisasterRecoveryModel(10, 3, 2, all);
        m.Hold("treatment", RecoveryResource.Medicine, 3, 4); m.Hold("food_order", RecoveryResource.Food, 2, 10);
        Reject(delegate { m.Hold("shortage", RecoveryResource.Medicine, 1, 5); }, "depleted medicine");
        Reject(delegate { m.Hold("invalid", RecoveryResource.Food, 9, 5); }, "over reserve");
        Reject(delegate { m.Hold("far", RecoveryResource.Fuel, 1, 1000001); }, "unbounded deadline");
        Reject(delegate { m.Hold("food_order", RecoveryResource.Food, 1, 5); }, "duplicate");
        Reject(delegate { m.CommitWithEvidence("treatment", ""); }, "missing evidence");
        Check(m.OnHand(RecoveryResource.Medicine) == 3 && m.Reserved(RecoveryResource.Medicine) == 3, "failed commit atomic");
        List<RationRequest> requests = new List<RationRequest>();
        requests.Add(new RationRequest("adult", false, false, 5)); requests.Add(new RationRequest("child", false, true, 4));
        requests.Add(new RationRequest("injured", true, false, 4)); requests.Add(new RationRequest("both", true, true, 2));
        IList<RationGrant> grants = m.Ration(requests);
        Check(grants[0].Id == "both" && grants[0].Quantity == 2 && grants[1].Id == "child" && grants[1].Quantity == 4 && grants[2].Id == "injured" && grants[2].Quantity == 2 && grants[3].Quantity == 0, "priority and tie order");
        Check(m.OnHand(RecoveryResource.Food) == 2 && m.Reserved(RecoveryResource.Food) == 2, "rations protect reservations");
        string before = DisasterRecoveryXmlCodec.Encode(m);
        requests.Add(requests[0]); Reject(delegate { m.Ration(requests); }, "duplicate ration request"); Check(before == DisasterRecoveryXmlCodec.Encode(m), "invalid rations atomic");
        m.CommitWithEvidence("treatment", "treatment_receipt_1");
        Check(m.OnHand(RecoveryResource.Medicine) == 0 && m.Reserved(RecoveryResource.Medicine) == 0, "commit debit");
        Reject(delegate { m.CommitWithEvidence("treatment", "again"); }, "double commit");
        m.AdvanceTo(9); Check(m.AuditLeakedLocks() == 1, "hold before deadline");
        m.AdvanceTo(10); Check(m.AuditLeakedLocks() == 0 && m.Available(RecoveryResource.Food) == 2, "expiry release");
        Reject(delegate { m.AdvanceTo(9); }, "clock regression");
        m.Hold("remaining", RecoveryResource.Food, 2, 11);
        Reject(delegate { m.Reconcile(); }, "active crisis");
        m.SetConditions(DisasterCondition.None); m.Reconcile();
        Check(m.Reconciled && m.AuditLeakedLocks() == 0 && m.Reserved(RecoveryResource.Food) == 0, "reconciliation");
        Reject(delegate { m.AddStock(RecoveryResource.Food, 1); }, "closed recovery");
        Invariants(m);
        string xml = DisasterRecoveryXmlCodec.Encode(m);
        Check(DisasterRecoveryXmlCodec.Encode(DisasterRecoveryXmlCodec.Decode(xml)) == xml, "closed round trip");
        Reject(delegate { DisasterRecoveryXmlCodec.Decode(xml.Replace("food=\"2\"", "food=\"3\"")); }, "digest tampering");
        Reject(delegate { DisasterRecoveryXmlCodec.Decode("<!DOCTYPE Recovery [<!ENTITY x SYSTEM 'file:///x'>]>" + xml); }, "DTD");
        Reject(delegate { DisasterRecoveryXmlCodec.Decode(Redigest(xml.Replace("food=\"2\"", "food=\"02\""))); }, "noncanonical number");
        Reject(delegate { DisasterRecoveryXmlCodec.Decode(Redigest(xml.Replace("version=\"1\"", "version=\"1\" extra=\"1\""))); }, "unknown attribute");
        Reject(delegate { DisasterRecoveryXmlCodec.Decode(Redigest(xml.Replace("<Order", "<Other"))); }, "unknown element");
        Reject(delegate { DisasterRecoveryXmlCodec.Decode(xml + " "); }, "trailing whitespace");
        DelegatedDisasterRecoveryModel active = new DelegatedDisasterRecoveryModel(5, 1, 0, all); active.Hold("a", RecoveryResource.Food, 4, 12);
        string activeXml = DisasterRecoveryXmlCodec.Encode(active);
        Check(DisasterRecoveryXmlCodec.Encode(DisasterRecoveryXmlCodec.Decode(activeXml)) == activeXml, "active round trip");
        Reject(delegate { DisasterRecoveryXmlCodec.Decode(Redigest(activeXml.Replace("quantity=\"4\"", "quantity=\"6\""))); }, "over-reserved snapshot");
        Reject(delegate { DisasterRecoveryXmlCodec.Decode(Redigest(activeXml.Replace("deadline=\"12\"", "deadline=\"0\""))); }, "expired snapshot");
        Reject(delegate { DisasterRecoveryXmlCodec.Decode(Redigest(activeXml.Replace("reconciled=\"0\"", "reconciled=\"1\""))); }, "false reconciliation");
        active.CancelAndReleaseReservation("a"); Check(active.Available(RecoveryResource.Food) == 5, "explicit cancellation");
        Reject(delegate { active.CancelAndReleaseReservation("a"); }, "double cancellation");
        DelegatedDisasterRecoveryModel max = new DelegatedDisasterRecoveryModel(Int32.MaxValue, 0, 0, all);
        Reject(delegate { max.AddStock(RecoveryResource.Food, 1); }, "overflow");
        max.Hold("max", RecoveryResource.Food, Int32.MaxValue, 1); max.CommitWithEvidence("max", "proof"); Check(max.OnHand(RecoveryResource.Food) == 0, "maximum debit");
        Random random = new Random(124); DelegatedDisasterRecoveryModel fuzz = new DelegatedDisasterRecoveryModel(1000, 1000, 1000, all);
        for (int i = 0; i < 200; i++)
        {
            RecoveryResource r = (RecoveryResource)random.Next(3); string id = "o" + i.ToString(CultureInfo.InvariantCulture);
            if (fuzz.Available(r) > 0) { fuzz.Hold(id, r, 1, fuzz.Tick + 1 + random.Next(10)); if (i % 3 == 0) fuzz.CommitWithEvidence(id, "e"); else if (i % 3 == 1) fuzz.CancelAndReleaseReservation(id); }
            if (i % 4 == 0) fuzz.AdvanceTo(fuzz.Tick + 1);
            Invariants(fuzz);
            if (i % 25 == 0) fuzz = DisasterRecoveryXmlCodec.Decode(DisasterRecoveryXmlCodec.Encode(fuzz));
        }
        fuzz.SetConditions(DisasterCondition.None); fuzz.Reconcile(); Invariants(fuzz); Check(fuzz.AuditLeakedLocks() == 0, "fuzz reconciled");
        clock.Stop(); Console.WriteLine("Batch 124A: " + checks + " checks passed in " + clock.ElapsedMilliseconds + " ms");
        return 0;
    }
}
