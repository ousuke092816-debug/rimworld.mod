using System;
using System.Text;
using System.Security.Cryptography;
using Inheritance.Colony;

public static class ColonySeasonalPowerAndHeatingGridModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (Exception) { Check(true, name); } }
    static ColonySeasonalPowerAndHeatingGridModel Make(GridWeather w, int h, long g, long l, long b, long d, long c, string[] dlcs, GridInsulationBuilding[] buildings) { return new ColonySeasonalPowerAndHeatingGridModel(w, h, g, l, b, d, c, dlcs, buildings); }
    static string[] D = new string[0];
    static GridInsulationBuilding[] B = new GridInsulationBuilding[0];
    static string Rehash(string xml) {
        int start = xml.IndexOf("<grid", StringComparison.Ordinal);
        int end = xml.IndexOf("</grid>", StringComparison.Ordinal) + 7;
        string payload = xml.Substring(start, end - start);
        string digest;
        using (SHA256 sha = SHA256.Create()) { digest = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant(); }
        return "<snapshot digest=\"" + digest + "\">" + payload + "</snapshot>";
    }
    public static int Main() {
        foreach (GridWeather w in Enum.GetValues(typeof(GridWeather))) {
            for (int mask = 0; mask < 16; mask++) {
                string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
                System.Collections.Generic.List<string> selected = new System.Collections.Generic.List<string>();
                for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) selected.Add(names[i]);
                ColonySeasonalPowerAndHeatingGridModel m = Make(w, 2, 100, 20, 40, 100, 100, selected.ToArray(), B);
                GridForecast f = m.Forecast();
                Check(f.ThermalDemandWatts == 100 && f.AvailableThermalWatts == 100 && f.ThermalShortfallWatts == 0 && f.PowerShortfallWattHours == 0 && f.RemainingBatteryWattHours == 0, "forecast " + w + mask);
                string xml = m.ToXml(); ColonySeasonalPowerAndHeatingGridModel copy = ColonySeasonalPowerAndHeatingGridModel.FromXml(xml);
                Check(copy.ToXml() == xml && copy.StateDigest == m.StateDigest && copy.Weather == w && copy.Dlcs.Count == selected.Count, "roundtrip " + w + mask);
            }
        }
        GridInsulationBuilding[] buildings = { new GridInsulationBuilding("z&", GridCulture.Starmound, 5000), new GridInsulationBuilding("a", GridCulture.Starmound, 2000), new GridInsulationBuilding("b", GridCulture.Irontree, 5000), new GridInsulationBuilding("c", GridCulture.Forge, 0), new GridInsulationBuilding("d", GridCulture.Whitecrown, 0), new GridInsulationBuilding("e", GridCulture.Tidering, 0), new GridInsulationBuilding("f", GridCulture.Skymark, 0) };
        ColonySeasonalPowerAndHeatingGridModel model = Make(GridWeather.ColdWave, 2, 10, 20, 5, 100, 80, new string[] { "Odyssey", "Royalty" }, buildings);
        GridForecast forecast = model.Forecast();
        Check(forecast.ThermalDemandWatts == 25 && forecast.AvailableThermalWatts == 0 && forecast.ThermalShortfallWatts == 25 && forecast.PowerShortfallWattHours == 65 && forecast.RemainingBatteryWattHours == 0, "compound and base deficit");
        string snapshot = model.ToXml();
        ColonySeasonalPowerAndHeatingGridModel restored = ColonySeasonalPowerAndHeatingGridModel.FromXml(snapshot);
        Check(restored.ToXml() == snapshot && restored.Buildings.Count == 7 && restored.Buildings[6].Id == "z&" && restored.Dlcs[0] == "Odyssey", "complete canonical roundtrip");
        Check(Make(GridWeather.HeatWave, 1, 100, 10, 50, 100, 30, D, B).Forecast().RemainingBatteryWattHours == 50, "capacity and unused battery");
        Check(Make(GridWeather.HeatWave, 1, 100, 10, 50, 100, 30, D, B).Forecast().ThermalShortfallWatts == 70, "capacity shortfall");
        Check(Make(GridWeather.ColdWave, 1, 0, 0, 50, 100, 100, D, B).Forecast().AvailableThermalWatts == 50, "battery supplies thermal");
        Check(Make(GridWeather.ColdWave, 10000, 1000000000000L, 0, 1000000000000L, 1000000000000L, 1000000000000L, D, B).Forecast().ThermalShortfallWatts == 0, "maximum inputs");
        Check(Make(GridWeather.ColdWave, 1, 0, 0, 0, 0, 0, D, B).Forecast().PowerShortfallWattHours == 0, "minimum inputs");
        Check(Make(GridWeather.ColdWave, 1, 0, 0, 0, 100, 100, D, new GridInsulationBuilding[] { new GridInsulationBuilding("x", GridCulture.Skymark, 10000) }).Forecast().ThermalDemandWatts == 0, "full insulation");
        Reject(delegate { new GridInsulationBuilding(null, GridCulture.Forge, 0); }, "null id");
        Reject(delegate { new GridInsulationBuilding(" ", GridCulture.Forge, 0); }, "blank id");
        Reject(delegate { new GridInsulationBuilding(" x", GridCulture.Forge, 0); }, "trim id");
        Reject(delegate { new GridInsulationBuilding(new string('x', 129), GridCulture.Forge, 0); }, "long id");
        Reject(delegate { new GridInsulationBuilding("x\u0001", GridCulture.Forge, 0); }, "invalid xml id");
        Reject(delegate { new GridInsulationBuilding("x", (GridCulture)6, 0); }, "invalid culture");
        Reject(delegate { new GridInsulationBuilding("x", GridCulture.Forge, -1); }, "negative reduction");
        Reject(delegate { new GridInsulationBuilding("x", GridCulture.Forge, 10001); }, "high reduction");
        Reject(delegate { Make((GridWeather)2, 1, 0, 0, 0, 0, 0, D, B); }, "weather");
        foreach (int h in new int[] { 0, -1, 10001 }) { int x = h; Reject(delegate { Make(GridWeather.ColdWave, x, 0, 0, 0, 0, 0, D, B); }, "hours"); }
        for (int i = 0; i < 5; i++) { for (int j = 0; j < 2; j++) { long[] v = new long[5]; v[i] = j == 0 ? -1 : 1000000000001L; Reject(delegate { Make(GridWeather.ColdWave, 1, v[0], v[1], v[2], v[3], v[4], D, B); }, "power bounds"); } }
        Reject(delegate { Make(GridWeather.ColdWave, 1, 0, 0, 0, 0, 0, null, B); }, "null dlcs");
        Reject(delegate { Make(GridWeather.ColdWave, 1, 0, 0, 0, 0, 0, D, null); }, "null buildings");
        foreach (string s in new string[] { "Anomaly", "royalty", "", null, "unknown" }) { string x = s; Reject(delegate { Make(GridWeather.ColdWave, 1, 0, 0, 0, 0, 0, new string[] { x }, B); }, "unsupported dlc"); }
        Reject(delegate { Make(GridWeather.ColdWave, 1, 0, 0, 0, 0, 0, new string[] { "Royalty", "Royalty" }, B); }, "duplicate dlc");
        Reject(delegate { Make(GridWeather.ColdWave, 1, 0, 0, 0, 0, 0, D, new GridInsulationBuilding[] { null }); }, "null building");
        Reject(delegate { Make(GridWeather.ColdWave, 1, 0, 0, 0, 0, 0, D, new GridInsulationBuilding[] { buildings[0], buildings[0] }); }, "duplicate building");
        Reject(delegate { model.Dlcs.Add("Biotech"); }, "readonly dlcs");
        Reject(delegate { model.Buildings.Clear(); }, "readonly buildings");
        Reject(delegate { ColonySeasonalPowerAndHeatingGridModel.FromXml(null); }, "null xml");
        Reject(delegate { ColonySeasonalPowerAndHeatingGridModel.FromXml(snapshot.Replace("hours=\"2\"", "hours=\"3\"")); }, "modified digest");
        Reject(delegate { ColonySeasonalPowerAndHeatingGridModel.FromXml(snapshot.Replace("digest=\"", "digest=\"0")); }, "modified digest field");
        Reject(delegate { ColonySeasonalPowerAndHeatingGridModel.FromXml(Rehash(snapshot.Replace("hours=\"2\"", "hours=\"0\""))); }, "rehashed invalid hours");
        Reject(delegate { ColonySeasonalPowerAndHeatingGridModel.FromXml(Rehash(snapshot.Replace("name=\"Royalty\"", "name=\"Anomaly\""))); }, "rehashed unsupported dlc");
        Reject(delegate { ColonySeasonalPowerAndHeatingGridModel.FromXml(Rehash(snapshot.Replace("hours=\"2\"", "hours=\"02\""))); }, "rehashed noncanonical number");
        Reject(delegate { ColonySeasonalPowerAndHeatingGridModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + snapshot); }, "DTD");
        Reject(delegate { ColonySeasonalPowerAndHeatingGridModel.FromXml("<!DOCTYPE snapshot SYSTEM 'file:///C:/secret'>" + snapshot); }, "external DTD");
        string validChange = Rehash(snapshot.Replace("hours=\"2\"", "hours=\"3\""));
        Check(ColonySeasonalPowerAndHeatingGridModel.FromXml(validChange).Hours == 3, "digest is not authentication");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
