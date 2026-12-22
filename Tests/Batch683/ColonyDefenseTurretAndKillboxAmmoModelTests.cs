using System;
using System.Collections.Generic;
using System.Globalization;
using Inheritance.Colony;

public static class ColonyDefenseTurretAndKillboxAmmoModelTests
{
    static int passed, failed;
    static void Check(bool condition, string name) { if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject(Action action, string name) { try { action(); Check(false, name); } catch (ArgumentException) { Check(true, name); } catch (FormatException) { Check(true, name); } catch (System.Xml.XmlException) { Check(true, name); } }
    static DefenseTurret T(string id, string zone, decimal a, decimal ar, decimal p, decimal pr, decimal c) { return new DefenseTurret(id, zone, a, ar, p, pr, c); }
    static ColonyDefenseTurretAndKillboxAmmoModel M(string[] z, DefenseTurret[] t, string[] d) { return new ColonyDefenseTurretAndKillboxAmmoModel(z, t, d); }
    static void Main()
    {
        string[] zones = { "z2", "z1", "empty" };
        DefenseTurret[] ts = { T("b", "z1", 2m, 4m, 9m, 3m, 0.8m), T("a", "z1", 10m, 5m, 1m, 4m, 1m), T("c", "z2", 0m, 1m, 0m, 1m, 1m) };
        string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        ColonyDefenseTurretAndKillboxAmmoModel m = M(zones, ts, all);
        Check(ts[0].AmmoReadiness == 0.5m, "ammo ratio"); Check(ts[0].PowerReadiness == 1m, "power cap"); Check(ts[0].Readiness == 0.5m, "minimum ammo");
        Check(ts[1].AmmoReadiness == 1m, "ammo cap"); Check(ts[1].PowerReadiness == 0.25m, "power ratio"); Check(ts[1].Readiness == 0.25m, "minimum power");
        Check(m.AmmoReadiness == 0.5m, "average ammo"); Check(m.PowerReadiness == 1.25m / 3m, "average power"); Check(m.BreakthroughCoverage == 0.65m / 3m, "coverage empty zone");
        Check(m.Zones[0] == "empty" && m.Zones[2] == "z2", "zone ordering"); Check(m.Turrets[0].Id == "a" && m.Turrets[2].Id == "c", "turret ordering"); Check(m.Dlcs[0] == "Biotech" && m.Dlcs[3] == "Royalty", "dlc ordering");
        ColonyDefenseTurretAndKillboxAmmoModel cap = M(new string[] { "z" }, new DefenseTurret[] { T("a", "z", 1m, 1m, 1m, 1m, 1m), T("b", "z", 1m, 1m, 1m, 1m, 1m) }, new string[0]);
        Check(cap.BreakthroughCoverage == 1m, "coverage cap"); Check(cap.Dlcs.Count == 0, "empty dlc");
        DefenseTurret edge = T(new string('x', 128), "z", 1000000000m, 1000000000m, 1000000000m, 1000000000m, 0m);
        Check(edge.Readiness == 1m && edge.Cover == 0m, "upper bounds"); Check(T("a", "z", 0m, 1m, 0m, 1m, 1m).Readiness == 0m, "lower bounds");
        Reject(delegate { T(null, "z", 1m, 1m, 1m, 1m, 1m); }, "null id"); Reject(delegate { T("", "z", 1m, 1m, 1m, 1m, 1m); }, "empty id");
        Reject(delegate { T(" a", "z", 1m, 1m, 1m, 1m, 1m); }, "trim id"); Reject(delegate { T(new string('a', 129), "z", 1m, 1m, 1m, 1m, 1m); }, "long id");
        Reject(delegate { T("a\u0001", "z", 1m, 1m, 1m, 1m, 1m); }, "invalid xml id"); Reject(delegate { T("a", null, 1m, 1m, 1m, 1m, 1m); }, "null zone id");
        Reject(delegate { T("a", "z", -1m, 1m, 1m, 1m, 1m); }, "negative ammo"); Reject(delegate { T("a", "z", 1000000001m, 1m, 1m, 1m, 1m); }, "high ammo");
        Reject(delegate { T("a", "z", 1m, 0m, 1m, 1m, 1m); }, "zero required ammo"); Reject(delegate { T("a", "z", 1m, 1000000001m, 1m, 1m, 1m); }, "high required ammo");
        Reject(delegate { T("a", "z", 1m, 1m, -1m, 1m, 1m); }, "negative power"); Reject(delegate { T("a", "z", 1m, 1m, 1000000001m, 1m, 1m); }, "high power");
        Reject(delegate { T("a", "z", 1m, 1m, 1m, 0m, 1m); }, "zero required power"); Reject(delegate { T("a", "z", 1m, 1m, 1m, 1000000001m, 1m); }, "high required power");
        Reject(delegate { T("a", "z", 1m, 1m, 1m, 1m, -0.1m); }, "negative cover"); Reject(delegate { T("a", "z", 1m, 1m, 1m, 1m, 1.1m); }, "high cover");
        Reject(delegate { M(null, ts, all); }, "null zones"); Reject(delegate { M(zones, null, all); }, "null turrets"); Reject(delegate { M(zones, ts, null); }, "null dlcs");
        Reject(delegate { M(new string[0], ts, all); }, "empty zones"); Reject(delegate { M(zones, new DefenseTurret[0], all); }, "empty turrets");
        Reject(delegate { M(new string[] { "z1", "z1" }, ts, all); }, "duplicate zones"); Reject(delegate { M(zones, new DefenseTurret[] { null }, all); }, "null turret");
        Reject(delegate { M(zones, new DefenseTurret[] { ts[0], ts[0] }, all); }, "duplicate turret"); Reject(delegate { M(zones, new DefenseTurret[] { T("x", "missing", 1m, 1m, 1m, 1m, 1m) }, all); }, "unknown zone");
        Reject(delegate { M(zones, ts, new string[] { "Anomaly" }); }, "unsupported dlc"); Reject(delegate { M(zones, ts, new string[] { "Royalty", "Royalty" }); }, "duplicate dlc"); Reject(delegate { M(zones, ts, new string[] { "royalty" }); }, "case sensitive dlc");
        for (int mask = 0; mask < 16; mask++) {
            List<string> ds = new List<string>(); for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) ds.Add(all[i]);
            ColonyDefenseTurretAndKillboxAmmoModel original = M(zones, ts, ds.ToArray()); string xml = original.ToXml(); ColonyDefenseTurretAndKillboxAmmoModel copy = ColonyDefenseTurretAndKillboxAmmoModel.FromXml(xml);
            Check(copy.ToXml() == xml, "roundtrip xml " + mask); Check(copy.Sha256Digest() == original.Sha256Digest(), "roundtrip hash " + mask);
            Check(copy.AmmoReadiness == original.AmmoReadiness && copy.PowerReadiness == original.PowerReadiness && copy.BreakthroughCoverage == original.BreakthroughCoverage, "roundtrip results " + mask);
            Check(copy.Zones.Count == original.Zones.Count && copy.Turrets.Count == original.Turrets.Count && copy.Dlcs.Count == ds.Count, "roundtrip counts " + mask);
            for (int i = 0; i < copy.Turrets.Count; i++) { DefenseTurret x = original.Turrets[i], y = copy.Turrets[i]; Check(x.Id == y.Id && x.ZoneId == y.ZoneId && x.AmmoAvailable == y.AmmoAvailable && x.AmmoRequired == y.AmmoRequired && x.PowerAvailable == y.PowerAvailable && x.PowerRequired == y.PowerRequired && x.Cover == y.Cover, "roundtrip fields " + mask); }
        }
        string s = m.ToXml(); string digest = m.Sha256Digest(); Check(digest.Length == 64 && m.VerifyDigest(digest), "digest accepted"); Check(!m.VerifyDigest(null) && !m.VerifyDigest("x"), "invalid digest"); Check(!m.VerifyDigest(digest.ToUpperInvariant()), "digest case");
        ColonyDefenseTurretAndKillboxAmmoModel altered = ColonyDefenseTurretAndKillboxAmmoModel.FromXml(s.Replace("ammoAvailable=\"2\"", "ammoAvailable=\"3\""));
        Check(!altered.VerifyDigest(digest), "tamper rejected"); Check(!m.VerifyDigest(altered.Sha256Digest()), "recomputed digest rejected by original"); Check(altered.VerifyDigest(altered.Sha256Digest()), "recomputed digest matches altered model");
        Reject(delegate { ColonyDefenseTurretAndKillboxAmmoModel.FromXml("<!DOCTYPE defense [<!ENTITY x 'bad'>]>" + s); }, "DTD rejected");
        Reject(delegate { ColonyDefenseTurretAndKillboxAmmoModel.FromXml(null); }, "null xml"); Reject(delegate { ColonyDefenseTurretAndKillboxAmmoModel.FromXml(""); }, "empty xml");
        Reject(delegate { ColonyDefenseTurretAndKillboxAmmoModel.FromXml(s.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Reject(delegate { ColonyDefenseTurretAndKillboxAmmoModel.FromXml(s.Replace("<zone ", "<unknown ")); }, "unknown element");
        Reject(delegate { ColonyDefenseTurretAndKillboxAmmoModel.FromXml(s.Replace("ammoAvailable=\"2\"", "ammoAvailable=\"bad\"")); }, "invalid decimal");
        Reject(delegate { ColonyDefenseTurretAndKillboxAmmoModel.FromXml(s.Replace("<zone id=", "<zone extra=\"x\" id=")); }, "extra attribute");
        Reject(delegate { ColonyDefenseTurretAndKillboxAmmoModel.FromXml(s.Replace("Royalty", "Anomaly")); }, "unsupported dlc xml");
        CultureInfo saved = System.Threading.Thread.CurrentThread.CurrentCulture; try { System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR"); Check(m.ToXml() == s, "invariant culture"); Check(ColonyDefenseTurretAndKillboxAmmoModel.FromXml(s).ToXml() == s, "invariant parse"); } finally { System.Threading.Thread.CurrentThread.CurrentCulture = saved; }
        Console.WriteLine("{0} passed, {1} failed", passed, failed); Environment.ExitCode = failed == 0 ? 0 : 1;
    }
}
