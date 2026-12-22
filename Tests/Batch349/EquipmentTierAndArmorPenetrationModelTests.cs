using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Inheritance.Core;

public static class EquipmentTierAndArmorPenetrationModelTests
{
    static int passed, failed;
    static void Check(bool ok, string label) { if (ok) passed++; else { failed++; Console.WriteLine("FAIL: " + label); } }
    static void Reject(Action action, string label) { try { action(); Check(false, label); } catch (Exception) { Check(true, label); } }
    static EquipmentTierProfile P(string name, int w, int a, decimal d, decimal pen, decimal armor, decimal swarm) { return new EquipmentTierProfile(name, w, a, d, pen, armor, swarm); }
    static readonly string[] names = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    static EquipmentTierProfile[] Profiles() { var p = new EquipmentTierProfile[6]; for (int i = 0; i < 6; i++) p[i] = P(names[i], i % 5 + 1, 5 - i % 5, 10 + i, i / 10m, i / 10m, 1 + i); return p; }
    static string Rehash(string xml) { string raw = Regex.Replace(xml, " digest=\"[^\"]*\"", "", RegexOptions.None, TimeSpan.FromSeconds(1)); byte[] hash; using (SHA256 s = SHA256.Create()) hash = s.ComputeHash(Encoding.UTF8.GetBytes(raw)); var b = new StringBuilder(); foreach (byte v in hash) b.Append(v.ToString("x2")); return raw.Replace("<EquipmentTierBalance", "<EquipmentTierBalance digest=\"" + b + "\""); }
    public static int Main() {
        var profiles = Profiles();
        for (int mask = 0; mask < 16; mask++) {
            var dlcs = new List<string>(); string[] all = { "Royalty", "Ideology", "Biotech", "Odyssey" }; for (int j = 0; j < 4; j++) if ((mask & (1 << j)) != 0) dlcs.Add(all[j]);
            var model = new EquipmentTierAndArmorPenetrationModel(profiles, dlcs);
            Check(model.Dlcs.Count == dlcs.Count, "DLC count");
            for (int i = 0; i < 6; i++) for (int j = 0; j < 6; j++) for (int s = 0; s < 2; s++) {
                decimal expected = profiles[i].Damage * (1m - Math.Max(0m, profiles[j].Armor - profiles[i].Penetration)) * (s == 1 ? profiles[i].SwarmMultiplier : 1m);
                Check(model.EstimateDamage(names[i], names[j], s == 1) == expected, "damage");
            }
            string xml = model.ToXml(); var copy = EquipmentTierAndArmorPenetrationModel.FromXml(xml);
            Check(copy.ToXml() == xml && copy.Digest == model.Digest, "round trip");
        }
        P("Forge", 1, 5, 0.0001m, 0m, 1m, 10m); P("Forge", 5, 1, 10000m, 1m, 0m, 1m); Check(true, "boundaries");
        Reject(delegate { P(null, 1, 1, 1, 0, 0, 1); }, "null culture");
        Reject(delegate { P("forge", 1, 1, 1, 0, 0, 1); }, "unknown culture");
        foreach (int v in new int[] { 0, 6 }) { int x = v; Reject(delegate { P("Forge", x, 1, 1, 0, 0, 1); }, "weapon tier"); Reject(delegate { P("Forge", 1, x, 1, 0, 0, 1); }, "armor tier"); }
        foreach (decimal v in new decimal[] { 0m, -1m, 10000.1m }) { decimal x = v; Reject(delegate { P("Forge", 1, 1, x, 0, 0, 1); }, "damage range"); }
        foreach (decimal v in new decimal[] { -0.01m, 1.01m }) { decimal x = v; Reject(delegate { P("Forge", 1, 1, 1, x, 0, 1); }, "penetration range"); Reject(delegate { P("Forge", 1, 1, 1, 0, x, 1); }, "armor range"); }
        foreach (decimal v in new decimal[] { 0.99m, 10.01m }) { decimal x = v; Reject(delegate { P("Forge", 1, 1, 1, 0, 0, x); }, "multiplier range"); }
        Reject(delegate { new EquipmentTierAndArmorPenetrationModel(null, new string[0]); }, "null profiles");
        Reject(delegate { new EquipmentTierAndArmorPenetrationModel(profiles, null); }, "null dlcs");
        Reject(delegate { new EquipmentTierAndArmorPenetrationModel(new EquipmentTierProfile[0], new string[0]); }, "missing profiles");
        var dup = Profiles(); dup[0] = dup[1]; Reject(delegate { new EquipmentTierAndArmorPenetrationModel(dup, new string[0]); }, "duplicate culture");
        dup = Profiles(); dup[0] = null; Reject(delegate { new EquipmentTierAndArmorPenetrationModel(dup, new string[0]); }, "null profile");
        Reject(delegate { new EquipmentTierAndArmorPenetrationModel(profiles, new string[] { "Anomaly" }); }, "unsupported DLC");
        Reject(delegate { new EquipmentTierAndArmorPenetrationModel(profiles, new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        var m = new EquipmentTierAndArmorPenetrationModel(profiles, new string[] { "Royalty" });
        Reject(delegate { m.EstimateDamage(null, "Forge", false); }, "null attacker"); Reject(delegate { m.EstimateDamage("Forge", "invalid", false); }, "unknown defender");
        string valid = m.ToXml();
        string[] mutations = { valid.Replace(" weaponTier=\"1\"", " weaponTier=\"01\""), valid.Replace("<Culture ", "<Culture extra=\"x\" "), valid.Replace("<Dlc name=\"Royalty\" />", "<Dlc name=\"Anomaly\" />"), valid.Replace("</EquipmentTierBalance>", "<Extra /></EquipmentTierBalance>"), valid.Replace("<Culture ", "<Culture><Extra /></Culture><Culture "), valid.Replace("<Dlc name=\"Royalty\" />", "<Dlc name=\"Royalty\" /><Dlc name=\"Royalty\" />"), valid.Replace(" damage=\"10\"", " damage=\"0\"") };
        foreach (string mutation in mutations) { string x = Rehash(mutation); Check(x != valid, "mutation applied"); Reject(delegate { EquipmentTierAndArmorPenetrationModel.FromXml(x); }, "rehashed mutation"); }
        Reject(delegate { EquipmentTierAndArmorPenetrationModel.FromXml("<!DOCTYPE EquipmentTierBalance [<!ENTITY x 'x'>]>" + valid); }, "DTD");
        Reject(delegate { EquipmentTierAndArmorPenetrationModel.FromXml(valid.Replace(m.Digest, new string('0', 64))); }, "digest");
        Reject(delegate { EquipmentTierAndArmorPenetrationModel.FromXml(null); }, "null XML");
        Console.WriteLine("{0} passed, {1} failed", passed, failed); return failed == 0 ? 0 : 1;
    }
}
