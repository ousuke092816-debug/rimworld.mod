using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Inheritance.Colony;

public static class ColonyStorageAndSpoilageForecastModelTests
{
    static int passed, failed;
    static void Check(bool condition, string name) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static StorageForecastLot Lot(string id, decimal q, int e) { return new StorageForecastLot(id, q, e); }
    static ColonyStorageAndSpoilageForecastModel Model(StorageForecastLot[] lots, string[] dlcs, decimal daily, int days, int winter, int threshold) { return new ColonyStorageAndSpoilageForecastModel(lots, dlcs, daily, days, winter, threshold); }
    static string Rehash(string xml) {
        string payload = Regex.Replace(xml, " sha256=\"[0-9a-f]{64}\"", "");
        byte[] hash; using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2", CultureInfo.InvariantCulture));
        return Regex.Replace(xml, "sha256=\"[0-9a-f]{64}\"", "sha256=\"" + b.ToString() + "\"");
    }
    public static int Main() {
        StorageForecastLot[] lots = { Lot("b", 7m, 3), Lot("a", 5m, 1), Lot("c", 10m, 9) };
        string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        ColonyStorageAndSpoilageForecastModel m = Model(lots, all, 4m, 4, 4, 3);
        Check(m.SafeDays == 4, "safe days"); Check(m.SpoiledQuantity == 1m, "spoilage"); Check(m.RemainingQuantity == 5m, "remaining");
        Check(m.WinterSafe, "winter equal"); Check(!m.EmergencyRationTriggered, "threshold below");
        Check(m.Lots[0].Id == "a" && m.Lots[1].Id == "b", "expiry ordering"); Check(m.Dlcs[0] == "Biotech" && m.Dlcs[3] == "Royalty", "dlc ordering");
        for (int mask = 0; mask < 16; mask++) {
            List<string> ds = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) ds.Add(all[i]);
            ColonyStorageAndSpoilageForecastModel x = Model(lots, ds.ToArray(), 4m, 4, 4, 4);
            string xml = x.ToXml(); ColonyStorageAndSpoilageForecastModel y = ColonyStorageAndSpoilageForecastModel.FromXml(xml);
            Check(y.ToXml() == xml && y.Digest() == x.Digest() && y.SafeDays == x.SafeDays && y.SpoiledQuantity == x.SpoiledQuantity && y.RemainingQuantity == x.RemainingQuantity && y.Dlcs.Count == ds.Count, "roundtrip " + mask);
            Check(x.EmergencyRationTriggered, "threshold equal " + mask);
        }
        ColonyStorageAndSpoilageForecastModel empty = Model(new StorageForecastLot[] { Lot("zero", 0, 0) }, new string[0], 1, 1, 0, 0);
        Check(empty.SafeDays == 0 && empty.WinterSafe && empty.EmergencyRationTriggered, "zero boundaries");
        ColonyStorageAndSpoilageForecastModel expiry = Model(new StorageForecastLot[] { Lot("x", 3, 0), Lot("y", 2, 1) }, new string[0], 2, 2, 1, 0);
        Check(expiry.SafeDays == 1 && expiry.SpoiledQuantity == 3 && expiry.RemainingQuantity == 0, "expiry at day start");
        ColonyStorageAndSpoilageForecastModel max = Model(new StorageForecastLot[] { Lot(new string('x', 128), 1000000, 1000000) }, new string[0], 1000000, 10000, 10000, 10000);
        Check(max.SafeDays == 1 && !max.WinterSafe, "upper bounds");
        Check(Model(new StorageForecastLot[] { Lot("x", 1.5m, 10) }, new string[0], 1m, 1, 0, 0).RemainingQuantity == 0.5m, "fractional remaining");
        Reject(delegate { Lot(null, 1, 1); }, "null id"); Reject(delegate { Lot(" ", 1, 1); }, "blank id"); Reject(delegate { Lot(" x", 1, 1); }, "trim id"); Reject(delegate { Lot(new string('x', 129), 1, 1); }, "long id"); Reject(delegate { Lot("\u0001", 1, 1); }, "xml chars");
        Reject(delegate { Lot("x", -1, 1); }, "negative quantity"); Reject(delegate { Lot("x", 1000001, 1); }, "quantity max"); Reject(delegate { Lot("x", 1, -1); }, "negative expiry"); Reject(delegate { Lot("x", 1, 1000001); }, "expiry max");
        Reject(delegate { Model(null, all, 1, 1, 0, 0); }, "null lots"); Reject(delegate { Model(lots, null, 1, 1, 0, 0); }, "null dlcs"); Reject(delegate { Model(new StorageForecastLot[0], all, 1, 1, 0, 0); }, "empty lots"); Reject(delegate { Model(new StorageForecastLot[] { null }, all, 1, 1, 0, 0); }, "null lot"); Reject(delegate { Model(new StorageForecastLot[] { Lot("a", 1, 1), Lot("a", 2, 2) }, all, 1, 1, 0, 0); }, "duplicate id");
        Reject(delegate { Model(lots, new string[] { "Anomaly" }, 1, 1, 0, 0); }, "excluded dlc"); Reject(delegate { Model(lots, new string[] { null }, 1, 1, 0, 0); }, "null dlc"); Reject(delegate { Model(lots, new string[] { "royalty" }, 1, 1, 0, 0); }, "dlc case"); Reject(delegate { Model(lots, new string[] { "Royalty", "Royalty" }, 1, 1, 0, 0); }, "duplicate dlc");
        Reject(delegate { Model(lots, all, 0, 1, 0, 0); }, "daily zero"); Reject(delegate { Model(lots, all, 1000001, 1, 0, 0); }, "daily max"); Reject(delegate { Model(lots, all, 1, 0, 0, 0); }, "days zero"); Reject(delegate { Model(lots, all, 1, 10001, 0, 0); }, "days max"); Reject(delegate { Model(lots, all, 1, 1, -1, 0); }, "winter negative"); Reject(delegate { Model(lots, all, 1, 1, 2, 0); }, "winter max"); Reject(delegate { Model(lots, all, 1, 1, 0, -1); }, "threshold negative"); Reject(delegate { Model(lots, all, 1, 1, 0, 2); }, "threshold max");
        Reject(delegate { m.Lots.Add(Lot("z", 1, 1)); }, "immutable lots"); Reject(delegate { m.Dlcs.Add("Royalty"); }, "immutable dlcs");
        string valid = m.ToXml();
        string[] mutations = { valid.Replace("version=\"1\"", "version=\"2\""), valid.Replace("daily=\"4\"", "daily=\"04\""), valid.Replace("<storageForecast ", "<storageForecast extra=\"1\" "), valid.Replace("<lot ", "<lot extra=\"1\" "), valid.Replace("<dlc ", "<dlc extra=\"1\" "), valid.Replace("</storageForecast>", "<unknown /></storageForecast>"), valid.Replace("name=\"Biotech\"", "name=\"Anomaly\""), valid.Replace("quantity=\"5\"", "quantity=\"-1\""), valid.Replace("expiry=\"1\"", "expiry=\"-1\""), valid.Replace("<lot ", "<bad ") };
        for (int i = 0; i < mutations.Length; i++) { string changed = Rehash(mutations[i]); Check(changed != valid, "mutation differs " + i); Reject(delegate { ColonyStorageAndSpoilageForecastModel.FromXml(changed); }, "rehashed mutation " + i); }
        Reject(delegate { ColonyStorageAndSpoilageForecastModel.FromXml(valid.Replace("daily=\"4\"", "daily=\"5\"")); }, "stale digest");
        Reject(delegate { ColonyStorageAndSpoilageForecastModel.FromXml("<!DOCTYPE storageForecast [<!ENTITY x 'x'>]>" + valid); }, "DTD"); Reject(delegate { ColonyStorageAndSpoilageForecastModel.FromXml(null); }, "null xml");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
