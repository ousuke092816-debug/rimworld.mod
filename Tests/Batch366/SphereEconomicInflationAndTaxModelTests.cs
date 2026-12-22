using System;
using System.Collections.Generic;
using System.Text;
using System.Security.Cryptography;
using Inheritance.World;

public static class SphereEconomicInflationAndTaxModelTests
{
    static int passed, failed;
    static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static SphereEconomicCity City(string id, decimal w, decimal i, decimal b, decimal r) { return new SphereEconomicCity(id, w, i, b, r); }
    static SphereEconomicInflationAndTaxModel Model(IEnumerable<SphereEconomicCity> c, IEnumerable<string> d, decimal p, decimal r, decimal s, decimal v, decimal t) { return new SphereEconomicInflationAndTaxModel(c, d, p, r, s, v, t); }
    static string Rehash(string xml) {
        int start = xml.IndexOf("<economy", StringComparison.Ordinal);
        int end = xml.IndexOf("</economy>", StringComparison.Ordinal) + 10;
        string payload = xml.Substring(start, end - start);
        byte[] hash; using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2"));
        return "<snapshot sha256=\"" + b.ToString() + "\">" + payload + "</snapshot>";
    }
    public static int Main() {
        SphereEconomicCity a = City("b", 1m, 2m, 100m, 0.1m), b = City("a", 3m, 4m, 200m, 0.2m);
        SphereEconomicCity[] cs = new SphereEconomicCity[] { a, b };
        string[] ds = new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" };
        SphereEconomicInflationAndTaxModel m = Model(cs, ds, 100m, 0.2m, 700m, 100m, 1.75m);
        Check(m.InflationIndex == 3.5m, "weighted index"); Check(m.TotalTaxRevenue == 50m, "tax"); Check(a.TaxRevenue == 10m, "city tax");
        Check(m.BondRepayment == 120m, "bond"); Check(m.StabilizationSpending == 100m, "reserve limited"); Check(m.StabilizedCurrencySupply == 600m, "supply");
        Check(m.Cities[0].Id == "a" && m.Dlcs[0] == "Biotech", "sort");
        Check(Model(cs, ds, 0, 0, 700, 1000, 1.75m).StabilizationSpending == 350m, "excess limited");
        Check(Model(cs, ds, 0, 0, 700, 1000, 3.5m).StabilizationSpending == 0m, "equal target");
        Check(Model(cs, ds, 0, 0, 700, 1000, 4m).StabilizationSpending == 0m, "below target");
        Check(Model(cs, ds, 0, 0, 0, 1000, 1m).StabilizationSpending == 0m, "zero supply");
        City("min", 0.000001m, 0.000001m, 0m, 0m); City("max", 1000000m, 1000000m, 1000000000m, 1m); Check(true, "city endpoints");
        Model(cs, ds, 1000000000m, 1m, 1000000000m, 1000000000m, 1000000m); Model(cs, ds, 0, 0, 0, 0, 0.000001m); Check(true, "model endpoints");
        for (int mask = 0; mask < 16; mask++) { List<string> list = new List<string>(); for (int j = 0; j < 4; j++) if ((mask & (1 << j)) != 0) list.Add(ds[j]); SphereEconomicInflationAndTaxModel x = Model(cs, list, 1, 0, 1, 0, 1); Check(SphereEconomicInflationAndTaxModel.FromXml(x.ToXml()).ToXml() == x.ToXml(), "dlc roundtrip " + mask); }
        string xml = m.ToXml(); SphereEconomicInflationAndTaxModel copy = SphereEconomicInflationAndTaxModel.FromXml(xml);
        Check(copy.ToXml() == xml && copy.Digest() == m.Digest(), "exact xml"); Check(copy.Cities.Count == 2 && copy.Dlcs.Count == 4 && copy.InflationIndex == m.InflationIndex && copy.TotalTaxRevenue == m.TotalTaxRevenue && copy.BondRepayment == m.BondRepayment && copy.StabilizationSpending == m.StabilizationSpending, "roundtrip values");
        Reject(delegate { City(null, 1, 1, 0, 0); }, "null id"); Reject(delegate { City(" x", 1, 1, 0, 0); }, "whitespace id"); Reject(delegate { City(new string('x', 101), 1, 1, 0, 0); }, "long id"); Reject(delegate { City("\u0001", 1, 1, 0, 0); }, "invalid xml id");
        Reject(delegate { City("x", 0, 1, 0, 0); }, "weight low"); Reject(delegate { City("x", 1000001, 1, 0, 0); }, "weight high"); Reject(delegate { City("x", 1, 0, 0, 0); }, "index low"); Reject(delegate { City("x", 1, 1000001, 0, 0); }, "index high"); Reject(delegate { City("x", 1, 1, -1, 0); }, "tax base low"); Reject(delegate { City("x", 1, 1, 1000000001, 0); }, "tax base high"); Reject(delegate { City("x", 1, 1, 0, -1); }, "tax rate low"); Reject(delegate { City("x", 1, 1, 0, 2); }, "tax rate high");
        Reject(delegate { Model(null, ds, 0, 0, 0, 0, 1); }, "null cities"); Reject(delegate { Model(cs, null, 0, 0, 0, 0, 1); }, "null dlcs"); Reject(delegate { Model(new SphereEconomicCity[0], ds, 0, 0, 0, 0, 1); }, "empty cities"); Reject(delegate { Model(new SphereEconomicCity[] { null }, ds, 0, 0, 0, 0, 1); }, "null city"); Reject(delegate { Model(new SphereEconomicCity[] { a, a }, ds, 0, 0, 0, 0, 1); }, "duplicate city");
        Reject(delegate { Model(cs, new string[] { "Anomaly" }, 0, 0, 0, 0, 1); }, "unsupported dlc"); Reject(delegate { Model(cs, new string[] { "Royalty", "Royalty" }, 0, 0, 0, 0, 1); }, "duplicate dlc"); Reject(delegate { Model(cs, new string[] { null }, 0, 0, 0, 0, 1); }, "null dlc");
        Reject(delegate { Model(cs, ds, -1, 0, 0, 0, 1); }, "principal low"); Reject(delegate { Model(cs, ds, 1000000001, 0, 0, 0, 1); }, "principal high"); Reject(delegate { Model(cs, ds, 0, -1, 0, 0, 1); }, "bond rate low"); Reject(delegate { Model(cs, ds, 0, 2, 0, 0, 1); }, "bond rate high"); Reject(delegate { Model(cs, ds, 0, 0, -1, 0, 1); }, "supply low"); Reject(delegate { Model(cs, ds, 0, 0, 1000000001, 0, 1); }, "supply high"); Reject(delegate { Model(cs, ds, 0, 0, 0, -1, 1); }, "reserve low"); Reject(delegate { Model(cs, ds, 0, 0, 0, 1000000001, 1); }, "reserve high"); Reject(delegate { Model(cs, ds, 0, 0, 0, 0, 0); }, "target low"); Reject(delegate { Model(cs, ds, 0, 0, 0, 0, 1000001); }, "target high");
        string[] mutations = new string[] { xml.Replace("version=\"1\"", "version=\"2\""), xml.Replace("version=\"1\"", "version=\"1\" extra=\"x\""), xml.Replace("<city ", "<other "), xml.Replace("name=\"Royalty\"", "name=\"Anomaly\""), xml.Replace("taxRate=\"0.1\"", "taxRate=\"2\""), xml.Replace("weight=\"1\"", "weight=\"0\""), xml.Replace("<dlc name=\"Royalty\" />", "<dlc name=\"Royalty\"><x /></dlc>"), xml.Replace("bondPrincipal=\"100\"", "bondPrincipal=\"-1\"") };
        for (int i = 0; i < mutations.Length; i++) { string mutated = mutations[i]; Check(mutated != xml, "mutation applied " + i); Reject(delegate { SphereEconomicInflationAndTaxModel.FromXml(Rehash(mutated)); }, "rehash invalid " + i); }
        Reject(delegate { SphereEconomicInflationAndTaxModel.FromXml(xml.Replace("bondPrincipal=\"100\"", "bondPrincipal=\"101\"")); }, "digest mismatch"); Reject(delegate { SphereEconomicInflationAndTaxModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + xml); }, "DTD"); Reject(delegate { SphereEconomicInflationAndTaxModel.FromXml(null); }, "null xml");
        Console.WriteLine("passed=" + passed + " failed=" + failed); return failed == 0 ? 0 : 1;
    }
}
