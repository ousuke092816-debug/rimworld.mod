using System;
using System.Diagnostics;
using System.Xml;
using Inheritance.Colony;

internal static class Batch84ATests
{
    private static int checks;
    private static void Check(bool value, string name) { checks++; if (!value) throw new Exception(name); }
    private static void Reject(Action action, string name) { bool rejected = false; try { action(); } catch (Exception) { rejected = true; } Check(rejected, name); }
    private static void Conserved(DelegatedSeasonalHazardModel m)
    {
        Check(m.InitialFuel + m.FuelDelivered == m.Fuel + m.FuelConsumed, "fuel conservation");
        Check(m.InitialFood + m.FoodDelivered == m.Food + m.FoodConsumed, "food conservation");
        Check(m.InitialMedicine + m.MedicineDelivered == m.Medicine + m.MedicineConsumed, "medicine conservation");
    }
    public static void Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        long[] fuels = { 0, 3, 0, 0, 0, 0 }, foods = { 0, 1, 1, 1, 3, 4 }, medicines = { 0, 0, 1, 2, 0, 0 };
        for (int i = 0; i < 6; i++)
        {
            SeasonalHazard hazard = (SeasonalHazard)i;
            DelegatedSeasonalHazardModel m = new DelegatedSeasonalHazardModel(20, 20, 20);
            m.AdvanceDay(hazard, 0, 0, 0);
            Check(m.FuelConsumed == fuels[i] && m.FoodConsumed == foods[i] && m.MedicineConsumed == medicines[i], "policy");
            Check(m.HealthRiskLevel == 0, "first day nonlethal warning");
            Check(m.GetAlert("en").Title.Length > 0 && m.GetAlert("ja").Title.Length > 0, "localized titles");
            Check(m.GetAlert("en").PauseOutdoorLabor == (i >= 1 && i <= 3), "outdoor pause");
            Check(m.GetAlert("en").GraceDaysRemaining == (i == 0 ? 0 : 1), "grace remaining");
            Conserved(m);
            if (i == 0) continue;
            m.AdvanceDay(hazard, 0, 0, 0);
            Check(m.HealthRiskLevel == 0 && m.GetAlert("ja").GraceDaysRemaining == 0, "second grace day");
            m.AdvanceDay(hazard, 0, 0, 0);
            Check(m.HealthRiskLevel == 1, "third day escalation");
            for (int j = 0; j < 8; j++) m.AdvanceDay(hazard, 0, 0, 0);
            Check(m.HealthRiskLevel == 3, "risk cap");
            m.AdvanceDay(SeasonalHazard.None, 0, 0, 0);
            Check(m.ConsecutiveHazardDays == 0 && m.HealthRiskLevel == 0, "hazard ends");
            m.AdvanceDay(hazard, 0, 0, 0);
            Check(m.ConsecutiveHazardDays == 1 && m.HealthRiskLevel == 0, "grace restarts");
            Conserved(m);
        }
        DelegatedSeasonalHazardModel shortages = new DelegatedSeasonalHazardModel(1, 0, 1);
        shortages.AdvanceDay(SeasonalHazard.ColdSnap, 0, 0, 0);
        Check(shortages.Fuel == 0 && shortages.FuelConsumed == 1 && shortages.FuelShortfall == 2 && shortages.FoodShortfall == 1, "shortfall");
        shortages.AdvanceDay(SeasonalHazard.ToxicFallout, 2, 3, 4);
        Check(shortages.Medicine == 3 && shortages.Food == 2 && shortages.Fuel == 2, "delivery before drain");
        Check(shortages.ConsecutiveHazardDays == 1 && shortages.HealthRiskLevel == 0, "new hazard grace");
        Conserved(shortages);
        string xml = DelegatedSeasonalHazardXmlCodec.Serialize(shortages);
        DelegatedSeasonalHazardModel restored = DelegatedSeasonalHazardXmlCodec.Deserialize(xml);
        Check(restored.StateDigest == shortages.StateDigest && xml == DelegatedSeasonalHazardXmlCodec.Serialize(restored), "canonical round trip");
        shortages.AdvanceDay(SeasonalHazard.ToxicFallout, 0, 0, 0);
        restored.AdvanceDay(SeasonalHazard.ToxicFallout, 0, 0, 0);
        Check(restored.StateDigest == shortages.StateDigest, "continuation after load");
        Reject(delegate { DelegatedSeasonalHazardXmlCodec.Deserialize(xml.Replace("ToxicFallout", "Blight")); }, "changed state");
        Reject(delegate { DelegatedSeasonalHazardXmlCodec.Deserialize(xml.Replace("stateDigest=\"", "stateDigest=\"0")); }, "changed digest");
        Reject(delegate { DelegatedSeasonalHazardXmlCodec.Deserialize(xml.Replace("ToxicFallout", "Unknown")); }, "unknown hazard");
        Reject(delegate { DelegatedSeasonalHazardXmlCodec.Deserialize(xml.Replace("ToxicFallout", "99")); }, "numeric hazard");
        Reject(delegate { DelegatedSeasonalHazardXmlCodec.Deserialize("<!DOCTYPE x [<!ENTITY a SYSTEM 'file:///C:/secret'>]><x>&a;</x>"); }, "DTD");
        Reject(delegate { DelegatedSeasonalHazardXmlCodec.Deserialize(xml.Replace("<day", "<!--x--><day")); }, "comment");
        Reject(delegate { DelegatedSeasonalHazardXmlCodec.Deserialize(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Reject(delegate { DelegatedSeasonalHazardXmlCodec.Deserialize(xml + " "); }, "noncanonical");
        Reject(delegate { DelegatedSeasonalHazardXmlCodec.Deserialize(new string('x', 2000001)); }, "XML size");
        Reject(delegate { shortages.AdvanceDay((SeasonalHazard)99, 0, 0, 0); }, "invalid hazard");
        Reject(delegate { shortages.AdvanceDay(SeasonalHazard.None, -1, 0, 0); }, "negative delivery");
        Reject(delegate { shortages.GetAlert("fr"); }, "unsupported language");
        Reject(delegate { shortages.Days.Clear(); }, "read-only history");
        DelegatedSeasonalHazardModel overflow = new DelegatedSeasonalHazardModel(long.MaxValue, 1, 1);
        string before = overflow.StateDigest;
        Reject(delegate { overflow.AdvanceDay(SeasonalHazard.None, 1, 0, 0); }, "overflow");
        Check(before == overflow.StateDigest && overflow.Days.Count == 0, "overflow is atomic");
        DelegatedSeasonalHazardModel fuzz = new DelegatedSeasonalHazardModel(10, 10, 10);
        Random random = new Random(84);
        for (int n = 0; n < 500; n++)
        {
            fuzz.AdvanceDay((SeasonalHazard)random.Next(6), random.Next(4), random.Next(4), random.Next(4));
            Conserved(fuzz);
            Check(fuzz.Fuel >= 0 && fuzz.Food >= 0 && fuzz.Medicine >= 0, "nonnegative supplies");
        }
        Check(DelegatedSeasonalHazardXmlCodec.Deserialize(DelegatedSeasonalHazardXmlCodec.Serialize(fuzz)).StateDigest == fuzz.StateDigest, "history replay");
        DelegatedSeasonalHazardModel maxHistory = new DelegatedSeasonalHazardModel(0, 0, 0);
        for (int n = 0; n < DelegatedSeasonalHazardModel.MaximumDays; n++) maxHistory.AdvanceDay(SeasonalHazard.None, 0, 0, 0);
        string maxXml = DelegatedSeasonalHazardXmlCodec.Serialize(maxHistory);
        Check(DelegatedSeasonalHazardXmlCodec.Deserialize(maxXml).Days.Count == DelegatedSeasonalHazardModel.MaximumDays, "maximum history round trip");
        Reject(delegate { maxHistory.AdvanceDay(SeasonalHazard.None, 0, 0, 0); }, "history limit");
        Check(maxHistory.Days.Count == DelegatedSeasonalHazardModel.MaximumDays, "limit is atomic");
        timer.Stop();
        Console.WriteLine("Batch 84A: {0} checks passed in {1} ms", checks, timer.ElapsedMilliseconds);
        if (timer.ElapsedMilliseconds >= 400) throw new Exception("Test time exceeded 400 ms.");
    }
}
