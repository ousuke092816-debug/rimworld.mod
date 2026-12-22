using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

internal static class WorldMapCaravanWeatherHazardModelTests
{
    private static int passed, failed;
    private static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    private static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (ArgumentException) { Check(true, name); } catch (FormatException) { Check(true, name); } catch (System.Xml.XmlException) { Check(true, name); } }
    private static WeatherRoute Route(string id, decimal severity, decimal distance, decimal shelter) { return new WeatherRoute(id, WeatherBiome.Tundra, WeatherSeason.Winter, CaravanHazard.Blizzard, severity, distance, shelter); }
    private static WorldMapCaravanWeatherHazardModel Model(WeatherRoute route) { return new WorldMapCaravanWeatherHazardModel(20m, 100m, 0.1m, new string[] { "Royalty", "Ideology", "Biotech", "Odyssey" }, new WeatherRoute[] { route }); }
    private static string Rehash(string xml) {
        int start = xml.IndexOf("<weather", StringComparison.Ordinal); int end = xml.IndexOf("</weather>", StringComparison.Ordinal) + 10;
        string payload = xml.Substring(start, end - start); byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder b = new StringBuilder(); foreach (byte x in hash) b.Append(x.ToString("x2"));
        return "<snapshot digest=\"" + b.ToString() + "\">" + payload + "</snapshot>";
    }
    private static void MainTests() {
        decimal[] factors = { 0m, 1.25m, 1.10m, 1m, 1.15m, 1.10m, 1.25m };
        for (int b = 1; b <= 6; b++) for (int s = 1; s <= 4; s++) for (int h = 1; h <= 3; h++) {
            WeatherRoute r = new WeatherRoute("r", (WeatherBiome)b, (WeatherSeason)s, (CaravanHazard)h, 0.4m, 35m, 12m);
            WorldMapCaravanWeatherHazardModel m = Model(r); WeatherRouteResult result = m.Calculate("r");
            decimal seasonal = (h == 1 && s == 4) || (h == 2 && s == 2) || (h == 3 && s == 1) ? 1.25m : 1m;
            decimal intensity = 0.4m * factors[b] * seasonal;
            decimal speed = 20m * (1m - 0.65m * intensity); decimal days = 35m / speed + 0.5m;
            decimal spoil = h == 1 ? 0.25m : (h == 2 ? 2m : 0.75m);
            Check(result.RouteId == "r" && result.SpeedKmPerDay == speed && result.TravelDays == days && result.FoodSpoiledKg == Math.Min(100m, 100m * Math.Min(1m, 0.1m * days * (1m + spoil * intensity))), "combination " + b + "/" + s + "/" + h);
        }
        WorldMapCaravanWeatherHazardModel zero = Model(Route("zero", 0m, 20m, 0m));
        Check(zero.Calculate("zero").SpeedKmPerDay == 20m && zero.Calculate("zero").TravelDays == 1m && zero.Calculate("zero").FoodSpoiledKg == 10m, "zero severity");
        WorldMapCaravanWeatherHazardModel capped = Model(Route("cap", 1m, 100000m, 100000m));
        Check(capped.Calculate("cap").SpeedKmPerDay == 7m && capped.Calculate("cap").FoodSpoiledKg == 100m, "caps");
        WorldMapCaravanWeatherHazardModel bounds = new WorldMapCaravanWeatherHazardModel(10000m, 100000000m, 1m, new string[0], new WeatherRoute[] { Route(new string('x', 100), 1m, 0.0001m, 100000m) });
        Check(bounds.Routes.Count == 1 && bounds.Dlcs.Count == 0, "upper and lower boundaries");
        WorldMapCaravanWeatherHazardModel ties = new WorldMapCaravanWeatherHazardModel(20m, 0m, 0m, new string[0], new WeatherRoute[] { Route("z", 0m, 20m, 0m), Route("a", 0m, 20m, 0m), Route("slow", 0m, 40m, 0m) });
        Check(ties.FastestRoute().RouteId == "a" && ties.Calculate("a").FoodSpoiledKg == 0m, "fastest tie and zero food");
        string xml = Model(new WeatherRoute("a&\"b", WeatherBiome.Desert, WeatherSeason.Summer, CaravanHazard.Heatwave, 0.3m, 32m, 8m)).ToXml();
        WorldMapCaravanWeatherHazardModel copy = WorldMapCaravanWeatherHazardModel.FromXml(xml);
        Check(copy.ToXml() == xml, "exact XML roundtrip"); Check(copy.Digest() == Model(new WeatherRoute("a&\"b", WeatherBiome.Desert, WeatherSeason.Summer, CaravanHazard.Heatwave, 0.3m, 32m, 8m)).Digest(), "digest roundtrip");
        WeatherRoute cr = copy.Routes[0]; Check(cr.Id == "a&\"b" && cr.Biome == WeatherBiome.Desert && cr.Season == WeatherSeason.Summer && cr.Hazard == CaravanHazard.Heatwave && cr.Severity == 0.3m && cr.DistanceKm == 32m && cr.ShelterHours == 8m, "all route fields");
        Check(copy.BaseSpeedKmPerDay == 20m && copy.FoodKg == 100m && copy.BaseSpoilagePerDay == 0.1m && copy.Dlcs.Count == 4, "all model fields");
        for (int mask = 0; mask < 16; mask++) { string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" }; List<string> ds = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) ds.Add(names[i]); WorldMapCaravanWeatherHazardModel m = new WorldMapCaravanWeatherHazardModel(20m, 100m, 0.1m, ds, new WeatherRoute[] { Route("r", 0m, 1m, 0m) }); Check(WorldMapCaravanWeatherHazardModel.FromXml(m.ToXml()).ToXml() == m.ToXml(), "dlc set " + mask); }
        Reject(delegate { Route(null, 0m, 1m, 0m); }, "null id"); Reject(delegate { Route(" x", 0m, 1m, 0m); }, "trim id"); Reject(delegate { Route(new string('x', 101), 0m, 1m, 0m); }, "long id"); Reject(delegate { Route("x\u0001", 0m, 1m, 0m); }, "invalid XML id");
        Reject(delegate { new WeatherRoute("r", (WeatherBiome)0, WeatherSeason.Spring, CaravanHazard.Storm, 0m, 1m, 0m); }, "biome"); Reject(delegate { new WeatherRoute("r", WeatherBiome.Desert, (WeatherSeason)5, CaravanHazard.Storm, 0m, 1m, 0m); }, "season"); Reject(delegate { new WeatherRoute("r", WeatherBiome.Desert, WeatherSeason.Spring, (CaravanHazard)4, 0m, 1m, 0m); }, "hazard");
        Reject(delegate { Route("r", -0.1m, 1m, 0m); }, "severity low"); Reject(delegate { Route("r", 1.1m, 1m, 0m); }, "severity high"); Reject(delegate { Route("r", 0m, 0m, 0m); }, "distance low"); Reject(delegate { Route("r", 0m, 100001m, 0m); }, "distance high"); Reject(delegate { Route("r", 0m, 1m, -1m); }, "shelter low"); Reject(delegate { Route("r", 0m, 1m, 100001m); }, "shelter high");
        WeatherRoute[] routes = { Route("r", 0m, 1m, 0m) }; string[] no = new string[0];
        Reject(delegate { new WorldMapCaravanWeatherHazardModel(0m, 0m, 0m, no, routes); }, "speed low"); Reject(delegate { new WorldMapCaravanWeatherHazardModel(10001m, 0m, 0m, no, routes); }, "speed high"); Reject(delegate { new WorldMapCaravanWeatherHazardModel(1m, -1m, 0m, no, routes); }, "food low"); Reject(delegate { new WorldMapCaravanWeatherHazardModel(1m, 100000001m, 0m, no, routes); }, "food high"); Reject(delegate { new WorldMapCaravanWeatherHazardModel(1m, 0m, -1m, no, routes); }, "spoilage low"); Reject(delegate { new WorldMapCaravanWeatherHazardModel(1m, 0m, 2m, no, routes); }, "spoilage high");
        Reject(delegate { new WorldMapCaravanWeatherHazardModel(1m, 0m, 0m, null, routes); }, "null dlcs"); Reject(delegate { new WorldMapCaravanWeatherHazardModel(1m, 0m, 0m, no, null); }, "null routes"); Reject(delegate { new WorldMapCaravanWeatherHazardModel(1m, 0m, 0m, no, new WeatherRoute[0]); }, "empty routes"); Reject(delegate { new WorldMapCaravanWeatherHazardModel(1m, 0m, 0m, no, new WeatherRoute[] { null }); }, "null route"); Reject(delegate { new WorldMapCaravanWeatherHazardModel(1m, 0m, 0m, no, new WeatherRoute[] { routes[0], routes[0] }); }, "duplicate route");
        Reject(delegate { new WorldMapCaravanWeatherHazardModel(1m, 0m, 0m, new string[] { "Anomaly" }, routes); }, "excluded dlc"); Reject(delegate { new WorldMapCaravanWeatherHazardModel(1m, 0m, 0m, new string[] { "Royalty", "Royalty" }, routes); }, "duplicate dlc"); Reject(delegate { new WorldMapCaravanWeatherHazardModel(1m, 0m, 0m, new string[] { null }, routes); }, "null dlc"); Reject(delegate { zero.Calculate(null); }, "null lookup"); Reject(delegate { zero.Calculate("missing"); }, "unknown lookup");
        Reject(delegate { WorldMapCaravanWeatherHazardModel.FromXml(xml.Replace("speed=\"20\"", "speed=\"21\"")); }, "tamper"); Reject(delegate { WorldMapCaravanWeatherHazardModel.FromXml(xml.Replace("digest=\"", "digest=\"0")); }, "digest tamper");
        Reject(delegate { WorldMapCaravanWeatherHazardModel.FromXml(Rehash(xml.Replace("biome=\"Desert\"", "biome=\"Bogus\""))); }, "rehash invalid enum"); Reject(delegate { WorldMapCaravanWeatherHazardModel.FromXml(Rehash(xml.Replace("name=\"Biotech\"", "name=\"Anomaly\""))); }, "rehash excluded dlc"); Reject(delegate { WorldMapCaravanWeatherHazardModel.FromXml(Rehash(xml.Replace("severity=\"0.3\"", "severity=\"2\""))); }, "rehash invalid severity"); Reject(delegate { WorldMapCaravanWeatherHazardModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'abc'>]>" + xml); }, "DTD");
        string changed = Rehash(xml.Replace("speed=\"20\"", "speed=\"21\"")); Check(WorldMapCaravanWeatherHazardModel.FromXml(changed).BaseSpeedKmPerDay == 21m, "unkeyed digest is not authentication");
    }
    public static int Main() { try { MainTests(); } catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); } Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 && passed >= 40 ? 0 : 1; }
}
