using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.IO;
using Inheritance.Core;

public static class ColonyLivestockAndPackAnimalModelTests
{
    static int passed, failed;
    static void Check(bool value, string label) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + label); } }
    static void Reject(Action action, string label) { try { action(); Check(false, label); } catch (Exception e) { Check(e is ArgumentException || e is FormatException || e is XmlException || e is OverflowException, label + " exception " + e.GetType().Name); } }
    static LivestockSnapshot Make(LivestockAnimal[] a, string[] d, int days, decimal feed, decimal cargo, decimal b, decimal i) { return new LivestockSnapshot(a, d, days, feed, cargo, b, i); }
    static string Rehash(string xml) {
        int start = xml.IndexOf('>') + 1; int end = xml.LastIndexOf("</envelope>", StringComparison.Ordinal);
        byte[] hash; using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(xml.Substring(start, end - start)));
        StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2"));
        return "<envelope sha256=\"" + b.ToString() + "\">" + xml.Substring(start);
    }
    public static int Main() {
        LivestockAnimal[] animals = { new LivestockAnimal("d", 100, 4, true, true), new LivestockAnimal("b", 100, 2, true, false), new LivestockAnimal("c", 100, 3, false, true), new LivestockAnimal("a", 100, 1, false, false) };
        string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        LivestockSnapshot s = Make(animals, dlcs, 10, 75, 300, 0.8m, 0.5m);
        Check(s.EffectiveCapacity == 280, "all flag combinations"); Check(s.WinterFeedRequired == 100, "feed required"); Check(s.FeedShortfall == 25, "feed shortfall"); Check(s.CargoShortfall == 20, "cargo shortfall");
        Check(s.Animals[0].Id == "a" && s.Animals[3].Id == "d", "animal sorting"); Check(s.Dlcs[0] == "Biotech" && s.Dlcs[3] == "Royalty", "dlc sorting");
        LivestockSnapshot reverse = Make(animals, dlcs, 10, 100, 0, 0.3m, 0.9m);
        Check(reverse.EffectiveCapacity == 250, "minimum fraction reverse"); Check(reverse.FeedShortfall == 0 && reverse.CargoShortfall == 0, "no shortfall");
        LivestockSnapshot zero = Make(new LivestockAnimal[] { new LivestockAnimal("x", 0, 0, true, true) }, new string[0], 0, 0, 0, 0, 0);
        Check(zero.EffectiveCapacity == 0 && zero.WinterFeedRequired == 0, "zero bounds");
        LivestockSnapshot max = Make(new LivestockAnimal[] { new LivestockAnimal(new string('a',128), 1000000, 1000000, true, true) }, dlcs, 10000, 1000000000, 1000000000, 1, 1);
        Check(max.EffectiveCapacity == 1000000 && max.WinterFeedRequired == 10000000000m, "upper bounds");
        for (int mask = 0; mask < 16; mask++) { List<string> d = new List<string>(); for (int k = 0; k < 4; k++) if ((mask & (1 << k)) != 0) d.Add(dlcs[k]); LivestockSnapshot t = Make(animals, d.ToArray(), 10, 75, 300, 0.8m, 0.5m); string xml = ColonyLivestockAndPackAnimalModel.Serialize(t); LivestockSnapshot r = ColonyLivestockAndPackAnimalModel.Deserialize(xml); Check(ColonyLivestockAndPackAnimalModel.Serialize(r) == xml && r.EffectiveCapacity == t.EffectiveCapacity && r.WinterFeedRequired == t.WinterFeedRequired && r.FeedShortfall == t.FeedShortfall && r.CargoShortfall == t.CargoShortfall, "round trip DLC " + mask); }
        Reject(delegate { new LivestockAnimal(null, 0, 0, false, false); }, "null id"); Reject(delegate { new LivestockAnimal("", 0, 0, false, false); }, "empty id"); Reject(delegate { new LivestockAnimal(" x", 0, 0, false, false); }, "trim id"); Reject(delegate { new LivestockAnimal(new string('x',129), 0, 0, false, false); }, "long id"); Reject(delegate { new LivestockAnimal("a\n", 0, 0, false, false); }, "control id"); Reject(delegate { new LivestockAnimal("\ud800", 0, 0, false, false); }, "surrogate id");
        Reject(delegate { new LivestockAnimal("a", -1, 0, false, false); }, "negative capacity"); Reject(delegate { new LivestockAnimal("a", 1000001, 0, false, false); }, "capacity max"); Reject(delegate { new LivestockAnimal("a", 0, -1, false, false); }, "negative feed"); Reject(delegate { new LivestockAnimal("a", 0, 1000001, false, false); }, "feed max");
        Reject(delegate { Make(null, dlcs, 0, 0, 0, 0, 0); }, "null animals"); Reject(delegate { Make(animals, null, 0, 0, 0, 0, 0); }, "null dlcs"); Reject(delegate { Make(new LivestockAnimal[0], dlcs, 0, 0, 0, 0, 0); }, "empty animals"); Reject(delegate { Make(new LivestockAnimal[] { null }, dlcs, 0, 0, 0, 0, 0); }, "null animal"); Reject(delegate { Make(new LivestockAnimal[] { animals[0], animals[0] }, dlcs, 0, 0, 0, 0, 0); }, "duplicate animal");
        Reject(delegate { Make(animals, new string[] { "Anomaly" }, 0, 0, 0, 0, 0); }, "Anomaly"); Reject(delegate { Make(animals, new string[] { "royalty" }, 0, 0, 0, 0, 0); }, "case DLC"); Reject(delegate { Make(animals, new string[] { "Royalty", "Royalty" }, 0, 0, 0, 0, 0); }, "duplicate DLC");
        Reject(delegate { Make(animals, dlcs, -1, 0, 0, 0, 0); }, "days low"); Reject(delegate { Make(animals, dlcs, 10001, 0, 0, 0, 0); }, "days high"); Reject(delegate { Make(animals, dlcs, 0, -1, 0, 0, 0); }, "stock low"); Reject(delegate { Make(animals, dlcs, 0, 1000000001, 0, 0, 0); }, "stock high"); Reject(delegate { Make(animals, dlcs, 0, 0, -1, 0, 0); }, "cargo low"); Reject(delegate { Make(animals, dlcs, 0, 0, 1000000001, 0, 0); }, "cargo high"); Reject(delegate { Make(animals, dlcs, 0, 0, 0, -0.1m, 0); }, "breeding low"); Reject(delegate { Make(animals, dlcs, 0, 0, 0, 1.1m, 0); }, "breeding high"); Reject(delegate { Make(animals, dlcs, 0, 0, 0, 0, -0.1m); }, "injury low"); Reject(delegate { Make(animals, dlcs, 0, 0, 0, 0, 1.1m); }, "injury high");
        string original = ColonyLivestockAndPackAnimalModel.Serialize(s);
        string[] mutations = { original.Replace("days=\"10\"", "days=\"010\""), original.Replace("feed=\"75\"", "feed=\"75.0\""), original.Replace("cargo=\"300\"", "cargo=\"300\" extra=\"x\""), original.Replace("name=\"Biotech\"", "name=\"Anomaly\""), original.Replace("breeding=\"true\"", "breeding=\"True\""), original.Replace("<animal ", "<animal extra=\"1\" "), original.Replace("</livestock>", "<unknown /></livestock>"), original.Replace("<dlc name=\"Biotech\" />", "<dlc name=\"Biotech\"></dlc>"), original.Replace("id=\"a\"", "id=\" a\""), original.Replace("capacity=\"100\"", "capacity=\"-1\"") };
        for (int n = 0; n < mutations.Length; n++) { string modified = Rehash(mutations[n]); Check(modified != original, "mutation applied " + n); Reject(delegate { ColonyLivestockAndPackAnimalModel.Deserialize(modified); }, "rehashed mutation " + n); }
        Reject(delegate { ColonyLivestockAndPackAnimalModel.Deserialize(original.Replace("sha256=\"", "sha256=\"0")); }, "digest mismatch"); Reject(delegate { ColonyLivestockAndPackAnimalModel.Deserialize("<!DOCTYPE envelope [<!ENTITY x 'x'>]>" + original); }, "DTD"); Reject(delegate { ColonyLivestockAndPackAnimalModel.Deserialize(null); }, "null XML"); Reject(delegate { ColonyLivestockAndPackAnimalModel.Deserialize(new string('x',4000001)); }, "oversized XML");
        Console.WriteLine("Passed: " + passed + "; failed: " + failed); return failed == 0 ? 0 : 1;
    }
}

