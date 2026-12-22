using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;
using Model = Inheritance.World.WorldGlobe24CityGeodesicSpacingModel;

public static class WorldGlobe24CityGeodesicSpacingModelTests
{
    private static int passed, failed;
    private static void Check(bool ok, string name) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    private static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    private static Model.City City(int i, bool capital, bool suitable) { return new Model.City("city" + i.ToString("D2"), "culture", "biome", 0, i * 10 - 120, capital, suitable); }
    private static List<Model.City> Cities() { List<Model.City> c = new List<Model.City>(); for (int i = 0; i < 24; i++) c.Add(City(i, i == 0, true)); return c; }
    private static Model Make(List<Model.City> c, string[] d, double min, double max) { return new Model(c, d, min, max); }
    private static string Rehash(string xml) { int start = xml.IndexOf("<placement", StringComparison.Ordinal); int end = xml.IndexOf("</snapshot>", StringComparison.Ordinal); string p = xml.Substring(start, end - start); using (SHA256 s = SHA256.Create()) { byte[] hash = s.ComputeHash(Encoding.UTF8.GetBytes(p)); StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2")); return "<snapshot digest=\"" + b.ToString() + "\">" + p + "</snapshot>"; } }
    public static int Main()
    {
        string[] packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        for (int mask = 0; mask < 16; mask++) {
            List<string> d = new List<string>(); for (int j = 0; j < 4; j++) if ((mask & (1 << j)) != 0) d.Add(packs[j]);
            Model m = Make(Cities(), d.ToArray(), 0, 180); string xml = m.ToXml(); Model copy = Model.FromXml(xml);
            Check(m.IsValidPlacement(), "placement " + mask); Check(copy.ToXml() == xml, "roundtrip " + mask); Check(copy.Digest == m.Digest, "digest " + mask); Check(copy.Dlcs.Count == d.Count, "dlcs " + mask);
            for (int i = 0; i < 24; i++) { Model.City a = m.Cities[i], b = copy.Cities[i]; Check(a.Id == b.Id && a.Culture == b.Culture && a.Biome == b.Biome && a.Latitude == b.Latitude && a.Longitude == b.Longitude && a.IsCapital == b.IsCapital && a.Suitable == b.Suitable, "city roundtrip"); }
        }
        Model.City origin = new Model.City("a", "c", "b", 0, 0, true, true);
        Model.City opposite = new Model.City("b", "c", "b", 0, 180, false, true);
        Check(opposite.Longitude == -180, "longitude normalization"); Check(Math.Abs(Model.Distance(origin, opposite) - 180) < 1e-8, "antipodes"); Check(Model.Distance(origin, origin) == 0, "same point");
        Check(new Model.City("p", "c", "b", 90, 120, false, true).Longitude == 0, "north pole"); Check(new Model.City("p", "c", "b", -90, -120, false, true).Longitude == 0, "south pole");
        Check(Make(Cities(), packs, 10, 180).IsValidPlacement(), "spacing boundary"); Check(!Make(Cities(), packs, 10.01, 180).IsValidPlacement(), "spacing failure"); Check(!Make(Cities(), packs, 0, 0).IsValidPlacement(), "capital distance failure");
        List<Model.City> bad = Cities(); bad[1] = City(1, false, false); Check(!Make(bad, packs, 0, 180).IsValidPlacement(), "unsuitable");
        Reject(delegate { new Model.City("", "c", "b", 0, 0, false, true); }, "empty id"); Reject(delegate { new Model.City(" a", "c", "b", 0, 0, false, true); }, "whitespace"); Reject(delegate { new Model.City("a", null, "b", 0, 0, false, true); }, "null culture"); Reject(delegate { new Model.City("a", "c", "b", 91, 0, false, true); }, "latitude high"); Reject(delegate { new Model.City("a", "c", "b", -91, 0, false, true); }, "latitude low"); Reject(delegate { new Model.City("a", "c", "b", 0, 181, false, true); }, "longitude high"); Reject(delegate { new Model.City("a", "c", "b", 0, -181, false, true); }, "longitude low"); Reject(delegate { new Model.City("a", "c", "b", double.NaN, 0, false, true); }, "nan"); Reject(delegate { new Model.City("a", "c", "b", 0, double.PositiveInfinity, false, true); }, "infinity");
        Reject(delegate { Make(null, packs, 0, 180); }, "null cities"); Reject(delegate { Make(Cities(), null, 0, 180); }, "null dlcs"); Reject(delegate { Make(Cities(), packs, -1, 180); }, "negative spacing"); Reject(delegate { Make(Cities(), packs, 181, 180); }, "spacing high"); Reject(delegate { Make(Cities(), packs, 0, double.NaN); }, "nan maximum"); Reject(delegate { Make(Cities(), packs, 0, 181); }, "maximum high");
        Reject(delegate { List<Model.City> c = Cities(); c.RemoveAt(0); Make(c, packs, 0, 180); }, "count"); Reject(delegate { List<Model.City> c = Cities(); c[1] = c[0]; Make(c, packs, 0, 180); }, "duplicate city"); Reject(delegate { List<Model.City> c = Cities(); c[1] = null; Make(c, packs, 0, 180); }, "null city"); Reject(delegate { List<Model.City> c = Cities(); c[0] = City(0, false, true); Make(c, packs, 0, 180); }, "no capital"); Reject(delegate { List<Model.City> c = Cities(); c[1] = City(1, true, true); Make(c, packs, 0, 180); }, "two capitals");
        Reject(delegate { Make(Cities(), new string[] { "Anomaly" }, 0, 180); }, "excluded DLC"); Reject(delegate { Make(Cities(), new string[] { "Royalty", "Royalty" }, 0, 180); }, "duplicate DLC"); Reject(delegate { Make(Cities(), new string[] { "royalty" }, 0, 180); }, "unknown DLC"); Reject(delegate { Model.Distance(null, origin); }, "null distance");
        string valid = Make(Cities(), packs, 0, 180).ToXml();
        Reject(delegate { Model.FromXml(valid.Replace("biome=\"biome\"", "biome=\"other\"")); }, "tampered digest");
        Reject(delegate { Model.FromXml(Rehash(valid.Replace("schema=\"9\"", "schema=\"8\""))); }, "rehash invalid schema");
        Reject(delegate { Model.FromXml(Rehash(valid.Replace("name=\"Royalty\"", "name=\"Anomaly\""))); }, "rehash excluded DLC");
        Reject(delegate { Model.FromXml(Rehash(valid.Replace("latitude=\"0\"", "latitude=\"91\""))); }, "rehash invalid latitude");
        Reject(delegate { Model.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'test'>]>" + valid); }, "DTD"); Reject(delegate { Model.FromXml(null); }, "null xml"); Reject(delegate { Model.FromXml(valid.Replace("<snapshot", "<unknown")); }, "malformed xml");
        string changed = Rehash(valid.Replace("biome=\"biome\"", "biome=\"other\"")); Check(Model.FromXml(changed).ToXml() == changed, "valid rehash is not authenticated");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}

