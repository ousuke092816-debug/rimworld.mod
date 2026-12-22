using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

internal static class CulturalWeaponCombatRoleMatrixModelTests
{
    private static int passed;
    private static int failed;
    private static readonly string[] Ids = {
        "INH_Wep_StarmoundHammer", "INH_Wep_StarmoundEchoGun", "INH_Wep_IrontreeSpear", "INH_Wep_IrontreeBlowgun",
        "INH_Wep_ForgeMaul", "INH_Wep_ForgeShotgun", "INH_Wep_WhitecrownSpear", "INH_Wep_WhitecrownBow",
        "INH_Wep_TideringHarpoon", "INH_Wep_TideringWaterJet", "INH_Wep_SkymarkSword", "INH_Wep_SkymarkRifle"
    };
    private static readonly string[] Cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] Roles = { "Hammer", "EchoGun", "Spear", "Blowgun", "Maul", "Shotgun", "Spear", "Longbow", "Harpoon", "WaterJet", "Sword", "Sniper" };
    private static readonly string[] DlcNames = { "Royalty", "Ideology", "Biotech", "Odyssey" };

    private static void Check(bool value, string name)
    {
        if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name + " accepted"); }
        catch (T) { Check(true, name); }
        catch (Exception ex) { Check(false, name + " threw " + ex.GetType().Name); }
    }
    private static List<CulturalWeaponCombatProfile> Profiles()
    {
        List<CulturalWeaponCombatProfile> result = new List<CulturalWeaponCombatProfile>();
        for (int i = 0; i < Ids.Length; i++)
            result.Add(new CulturalWeaponCombatProfile(Ids[i], 10 + i / 2, i % 2 == 0 ? 0 : 20 + i / 2, (i / 2) / 10m, (i / 2) / 10m));
        return result;
    }
    private static CulturalWeaponCombatRoleMatrixModel Model()
    { return new CulturalWeaponCombatRoleMatrixModel(Profiles(), DlcNames); }
    private static CulturalWeaponCombatProfile Profile(string id, decimal dps, decimal range, decimal pen, decimal sup)
    { return new CulturalWeaponCombatProfile(id, dps, range, pen, sup); }
    private static XmlDocument Parse(string xml)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.PreserveWhitespace = true;
        using (StringReader input = new StringReader(xml))
        using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
        return doc;
    }
    private static string Rehash(XmlDocument doc)
    {
        XmlElement root = doc.DocumentElement;
        root.RemoveAttribute("sha256");
        byte[] bytes = Encoding.UTF8.GetBytes(doc.OuterXml);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(bytes);
        StringBuilder hex = new StringBuilder();
        foreach (byte b in hash) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        root.SetAttribute("sha256", hex.ToString());
        return doc.OuterXml;
    }
    private static XmlElement First(XmlDocument doc, string name)
    { return (XmlElement)doc.DocumentElement.SelectSingleNode(name); }
    private static void RejectMutation(Action<XmlDocument> mutate, string name)
    {
        XmlDocument doc = Parse(Model().ToXml());
        mutate(doc);
        string altered = Rehash(doc);
        Reject<Exception>(delegate { CulturalWeaponCombatRoleMatrixModel.FromXml(altered); }, name + " (rehashed)");
    }
    private static void CatalogueAndComparison()
    {
        List<CulturalWeaponCombatProfile> profiles = Profiles();
        for (int i = 0; i < 12; i++)
        {
            CulturalWeaponCombatProfile p = profiles[i];
            Check(p.Id == Ids[i] && p.Culture == Cultures[i / 2] && p.Role == Roles[i] && p.Kind == (i % 2 == 0 ? CulturalWeaponKind.Melee : CulturalWeaponKind.Ranged), "catalogue " + i);
        }
        CulturalWeaponCombatRoleMatrixModel model = Model();
        ReadOnlyCollection<CulturalWeaponCombatComparison> comparisons = model.Compare();
        Check(comparisons.Count == 12, "comparison count");
        foreach (CulturalWeaponCombatComparison comparison in comparisons)
        {
            int index = Array.IndexOf(Ids, comparison.Weapon.Id);
            decimal dps = 0, range = 0, pen = 0, sup = 0;
            List<string> dominating = new List<string>();
            for (int j = index % 2; j < 12; j += 2)
            {
                if (j == index) continue;
                CulturalWeaponCombatProfile peer = profiles[j];
                dps += peer.Dps; range += peer.Range; pen += peer.Penetration; sup += peer.Suppression;
                if (j / 2 > index / 2) dominating.Add(peer.Id);
            }
            dominating.Sort(StringComparer.Ordinal);
            Check(comparison.PeerMeanDps == dps / 5 && comparison.PeerMeanRange == range / 5 && comparison.PeerMeanPenetration == pen / 5 && comparison.PeerMeanSuppression == sup / 5, "peer averages " + index);
            Check(String.Join(",", new List<string>(comparison.DominatedBy).ToArray()) == String.Join(",", dominating.ToArray()), "dominance " + index);
        }
        List<CulturalWeaponCombatProfile> equal = new List<CulturalWeaponCombatProfile>();
        for (int i = 0; i < 12; i++) equal.Add(Profile(Ids[i], 10, i % 2 == 0 ? 0 : 20, 0.5m, 0.5m));
        foreach (CulturalWeaponCombatComparison c in new CulturalWeaponCombatRoleMatrixModel(equal, new string[0]).Compare()) Check(c.DominatedBy.Count == 0, "equal peers are not dominant");
        equal[2] = Profile(Ids[2], 11, 0, 0.4m, 0.5m);
        foreach (CulturalWeaponCombatComparison c in new CulturalWeaponCombatRoleMatrixModel(equal, new string[0]).Compare())
            if (c.Weapon.Id == Ids[0]) Check(!c.DominatedBy.Contains(Ids[2]), "tradeoff is not dominance");
        Reject<NotSupportedException>(delegate { ((IList<CulturalWeaponCombatProfile>)model.Weapons).Add(profiles[0]); }, "weapons readonly");
        Reject<NotSupportedException>(delegate { ((IList<string>)model.Dlcs).Add("Royalty"); }, "dlcs readonly");
        Reject<NotSupportedException>(delegate { ((IList<string>)comparisons[0].DominatedBy).Add("x"); }, "dominance readonly");
    }
    private static void CombinationsAndRoundTrips()
    {
        for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlcs = new List<string>();
            for (int i = 0; i < 4; i++) if ((mask & (1 << i)) != 0) dlcs.Add(DlcNames[i]);
            List<CulturalWeaponCombatProfile> profiles = Profiles();
            CulturalWeaponCombatRoleMatrixModel original = new CulturalWeaponCombatRoleMatrixModel(profiles, dlcs);
            string xml = original.ToXml();
            CulturalWeaponCombatRoleMatrixModel restored = CulturalWeaponCombatRoleMatrixModel.FromXml(xml);
            Check(restored.ToXml() == xml && restored.Digest == original.Digest, "exact XML and digest roundtrip " + mask);
            Check(restored.Weapons.Count == 12 && restored.Dlcs.Count == dlcs.Count, "roundtrip counts " + mask);
            for (int i = 0; i < original.Weapons.Count; i++)
            {
                CulturalWeaponCombatProfile a = original.Weapons[i], b = restored.Weapons[i];
                Check(a.Id == b.Id && a.Culture == b.Culture && a.Kind == b.Kind && a.Role == b.Role && a.Dps == b.Dps && a.Range == b.Range && a.Penetration == b.Penetration && a.Suppression == b.Suppression, "roundtrip fields " + mask + "/" + i);
            }
            profiles.Reverse(); dlcs.Reverse();
            Check(new CulturalWeaponCombatRoleMatrixModel(profiles, dlcs).ToXml() == xml, "order independent " + mask);
        }
        XmlDocument validChange = Parse(Model().ToXml());
        First(validChange, "weapon").SetAttribute("dps", "100");
        string changed = Rehash(validChange);
        Check(CulturalWeaponCombatRoleMatrixModel.FromXml(changed).ToXml() == changed, "valid rehashed value accepted");
        string xml0 = Model().ToXml();
        Reject<FormatException>(delegate { CulturalWeaponCombatRoleMatrixModel.FromXml(xml0.Replace("dps=\"10\"", "dps=\"99\"")); }, "unrehashed value");
    }
    private static void Inputs()
    {
        Check(Profile(Ids[0], 0.0000000000000000000000000001m, 0, 0, 1).Dps > 0, "minimum positive DPS");
        Check(Profile(Ids[1], 10000, 10000, 1, 0).Range == 10000, "upper bounds");
        Check(Profile(Ids[1], 1, 0.0000000000000000000000000001m, 0, 0).Range > 0, "minimum positive ranged range");
        Reject<ArgumentNullException>(delegate { Profile(null, 1, 0, 0, 0); }, "null id");
        Reject<ArgumentException>(delegate { Profile("Anomaly", 1, 0, 0, 0); }, "unknown id");
        Reject<ArgumentException>(delegate { Profile(Ids[0].ToLowerInvariant(), 1, 0, 0, 0); }, "case sensitive id");
        Reject<ArgumentOutOfRangeException>(delegate { Profile(Ids[0], 0, 0, 0, 0); }, "zero DPS");
        Reject<ArgumentOutOfRangeException>(delegate { Profile(Ids[0], -1, 0, 0, 0); }, "negative DPS");
        Reject<ArgumentOutOfRangeException>(delegate { Profile(Ids[0], 10000.1m, 0, 0, 0); }, "DPS over max");
        Reject<ArgumentOutOfRangeException>(delegate { Profile(Ids[0], 1, -1, 0, 0); }, "negative range");
        Reject<ArgumentOutOfRangeException>(delegate { Profile(Ids[0], 1, 1, 0, 0); }, "melee range");
        Reject<ArgumentOutOfRangeException>(delegate { Profile(Ids[1], 1, 0, 0, 0); }, "zero ranged range");
        Reject<ArgumentOutOfRangeException>(delegate { Profile(Ids[1], 1, 10001, 0, 0); }, "range over max");
        Reject<ArgumentOutOfRangeException>(delegate { Profile(Ids[0], 1, 0, -0.1m, 0); }, "negative penetration");
        Reject<ArgumentOutOfRangeException>(delegate { Profile(Ids[0], 1, 0, 1.1m, 0); }, "penetration over max");
        Reject<ArgumentOutOfRangeException>(delegate { Profile(Ids[0], 1, 0, 0, -0.1m); }, "negative suppression");
        Reject<ArgumentOutOfRangeException>(delegate { Profile(Ids[0], 1, 0, 0, 1.1m); }, "suppression over max");
        Reject<ArgumentNullException>(delegate { new CulturalWeaponCombatRoleMatrixModel(null, DlcNames); }, "null weapons");
        Reject<ArgumentNullException>(delegate { new CulturalWeaponCombatRoleMatrixModel(Profiles(), null); }, "null DLC list");
        Reject<ArgumentException>(delegate { new CulturalWeaponCombatRoleMatrixModel(new CulturalWeaponCombatProfile[0], DlcNames); }, "empty weapons");
        List<CulturalWeaponCombatProfile> missing = Profiles(); missing.RemoveAt(0);
        Reject<ArgumentException>(delegate { new CulturalWeaponCombatRoleMatrixModel(missing, DlcNames); }, "missing weapon");
        List<CulturalWeaponCombatProfile> duplicate = Profiles(); duplicate[0] = duplicate[1];
        Reject<ArgumentException>(delegate { new CulturalWeaponCombatRoleMatrixModel(duplicate, DlcNames); }, "duplicate weapon");
        List<CulturalWeaponCombatProfile> nullItem = Profiles(); nullItem[0] = null;
        Reject<ArgumentException>(delegate { new CulturalWeaponCombatRoleMatrixModel(nullItem, DlcNames); }, "null weapon");
        Reject<ArgumentNullException>(delegate { new CulturalWeaponCombatRoleMatrixModel(Profiles(), new string[] { null }); }, "null DLC");
        Reject<ArgumentException>(delegate { new CulturalWeaponCombatRoleMatrixModel(Profiles(), new string[] { "Anomaly" }); }, "Anomaly DLC");
        Reject<ArgumentException>(delegate { new CulturalWeaponCombatRoleMatrixModel(Profiles(), new string[] { "royalty" }); }, "DLC case");
        Reject<ArgumentException>(delegate { new CulturalWeaponCombatRoleMatrixModel(Profiles(), new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
    }
    private static void XmlRejections()
    {
        Reject<ArgumentNullException>(delegate { CulturalWeaponCombatRoleMatrixModel.FromXml(null); }, "null XML");
        Reject<ArgumentException>(delegate { CulturalWeaponCombatRoleMatrixModel.FromXml(""); }, "empty XML");
        Reject<ArgumentException>(delegate { CulturalWeaponCombatRoleMatrixModel.FromXml(new string('x', 100001)); }, "XML length");
        Reject<XmlException>(delegate { CulturalWeaponCombatRoleMatrixModel.FromXml("<!DOCTYPE culturalWeaponCombatRoles [<!ENTITY x 'bad'>]>" + Model().ToXml()); }, "DTD injection");
        RejectMutation(delegate(XmlDocument d) { d.DocumentElement.SetAttribute("version", "2"); }, "version");
        RejectMutation(delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "x"); }, "extra root attribute");
        RejectMutation(delegate(XmlDocument d) { d.DocumentElement.RemoveAttribute("version"); }, "missing version");
        RejectMutation(delegate(XmlDocument d) { First(d, "weapon").SetAttribute("extra", "x"); }, "extra weapon attribute");
        RejectMutation(delegate(XmlDocument d) { First(d, "weapon").RemoveAttribute("dps"); }, "missing weapon attribute");
        RejectMutation(delegate(XmlDocument d) { First(d, "weapon").SetAttribute("id", "Anomaly"); }, "unknown weapon");
        RejectMutation(delegate(XmlDocument d) { First(d, "weapon").SetAttribute("dps", "0"); }, "zero DPS XML");
        RejectMutation(delegate(XmlDocument d) { First(d, "weapon").SetAttribute("dps", "01"); }, "noncanonical number");
        RejectMutation(delegate(XmlDocument d) { First(d, "weapon").SetAttribute("penetration", "1.1"); }, "penetration XML");
        RejectMutation(delegate(XmlDocument d) { First(d, "weapon").SetAttribute("suppression", "-1"); }, "suppression XML");
        RejectMutation(delegate(XmlDocument d) { First(d, "weapon").SetAttribute("range", "10001"); }, "range XML");
        RejectMutation(delegate(XmlDocument d) { First(d, "dlc").SetAttribute("name", "Anomaly"); }, "Anomaly XML");
        RejectMutation(delegate(XmlDocument d) { First(d, "dlc").SetAttribute("extra", "x"); }, "extra DLC attribute");
        RejectMutation(delegate(XmlDocument d) { First(d, "dlc").RemoveAttribute("name"); }, "missing DLC name");
        RejectMutation(delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateElement("extra")); }, "extra element");
        RejectMutation(delegate(XmlDocument d) { XmlElement e = First(d, "weapon"); e.AppendChild(d.CreateElement("extra")); }, "nested element");
        RejectMutation(delegate(XmlDocument d) { XmlElement e = First(d, "weapon"); e.AppendChild(d.CreateTextNode("x")); }, "element text");
        RejectMutation(delegate(XmlDocument d) { XmlElement e = First(d, "weapon"); e.ParentNode.RemoveChild(e); }, "missing weapon XML");
        RejectMutation(delegate(XmlDocument d) { XmlElement e = First(d, "weapon"); e.ParentNode.AppendChild(e.CloneNode(true)); }, "duplicate weapon XML");
        RejectMutation(delegate(XmlDocument d) { XmlElement e = First(d, "dlc"); e.ParentNode.AppendChild(e.CloneNode(true)); }, "duplicate DLC XML");
        RejectMutation(delegate(XmlDocument d) { d.DocumentElement.AppendChild(d.CreateComment("x")); }, "comment child");
    }
    public static int Main()
    {
        try { CatalogueAndComparison(); CombinationsAndRoundTrips(); Inputs(); XmlRejections(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
