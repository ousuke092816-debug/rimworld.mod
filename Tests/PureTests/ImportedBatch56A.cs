using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

namespace Inheritance.PureTests.Imported
{
public static class NationMilitaryTests
{
    public static void Register(Inheritance.PureTests.TestSuiteRunner runner) { runner.Add("imported/Batch56A", delegate { Inheritance.PureTests.PureAssert.AreEqual(0, RunIsolated()); }); }

    private static int checks;
    private static void Check(bool value) { checks++; if (!value) throw new Exception("Check failed " + checks); }
    private static void Reject(Action action) { checks++; try { action(); } catch (Exception) { return; } throw new Exception("Expected rejection " + checks); }
    private static MilitaryForce Force(int i, int r, int h, int s, int e) { return new MilitaryForce(i, r, h, s, e); }
    private static string Rehash(string xml)
    {
        int first = xml.IndexOf('>') + 1, last = xml.LastIndexOf("</state>", StringComparison.Ordinal);
        string payload = xml.Substring(first, last - first); StringBuilder hex = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hex.Append(b.ToString("x2"));
        return "<state digest=\"" + hex + "\">" + payload + "</state>";
    }
    private static void RoundTrip(NationMilitaryAndReinforcementModel m)
    {
        string xml = NationMilitaryXmlCodec.Serialize(m); NationMilitaryAndReinforcementModel copy = NationMilitaryXmlCodec.Deserialize(xml);
        Check(copy.StateDigest == m.StateDigest); Check(NationMilitaryXmlCodec.Serialize(copy) == xml);
    }
    public static int RunIsolated()
    {
        Stopwatch sw = Stopwatch.StartNew();
        HashSet<string> profiles = new HashSet<string>();
        foreach (MilitaryDoctrine nation in Enum.GetValues(typeof(MilitaryDoctrine)))
        {
            MilitaryForce first = NationMilitaryAndReinforcementModel.PlannedGarrison(nation, 1);
            profiles.Add(first.Infantry + "," + first.Ranged + "," + first.Heavy + "," + first.Scouts + "," + first.Engineers);
            for (int tier = 1; tier <= 4; tier++)
            {
                MilitaryForce f = NationMilitaryAndReinforcementModel.PlannedGarrison(nation, tier);
                Check(f.Infantry == first.Infantry * tier && f.Ranged == first.Ranged * tier && f.Heavy == first.Heavy * tier && f.Scouts == first.Scouts * tier && f.Engineers == first.Engineers * tier);
            }
        }
        Check(profiles.Count == 6);
        Reject(delegate { NationMilitaryAndReinforcementModel.PlannedGarrison(MilitaryDoctrine.Forge, 0); });
        Reject(delegate { NationMilitaryAndReinforcementModel.PlannedGarrison((MilitaryDoctrine)9, 1); });
        NationMilitaryAndReinforcementModel m = new NationMilitaryAndReinforcementModel();
        m.AddCity("one", MilitaryDoctrine.Forge, 1, 0); m.AddCity("two", MilitaryDoctrine.Forge, 2, 0);
        Check(m.NationCapacity(MilitaryDoctrine.Forge).Heavy == 12); Check(m.NationGarrison(MilitaryDoctrine.Forge).Infantry == 12);
        Reject(delegate { m.Prepare("x", "one", MilitaryDoctrine.Forge, Force(1, 0, 0, 0, 0), true, 100, false, 0); });
        Reject(delegate { m.Prepare("x", "one", MilitaryDoctrine.Starmound, Force(1, 0, 0, 0, 0), false, 69, false, 0); });
        Reject(delegate { m.Prepare("x", "one", MilitaryDoctrine.Starmound, Force(1, 0, 0, 0, 0), true, 100, true, 0); });
        Reject(delegate { m.Prepare("x", "one", MilitaryDoctrine.Starmound, Force(5, 0, 0, 0, 0), true, 0, false, 0); });
        string before = m.StateDigest;
        m.Prepare("x", "one", MilitaryDoctrine.Starmound, Force(3, 1, 2, 1, 1), false, 70, false, 0);
        Check(m.StateDigest != before && m.City("one").Garrison.Total == 7 && m.Dispatch("x").Survivors.Total == 8);
        Reject(delegate { m.Replenish("one", Force(1, 0, 0, 0, 0), 0); });
        Reject(delegate { m.Prepare("y", "one", MilitaryDoctrine.Starmound, Force(1, 0, 0, 0, 0), true, -100, false, 4); });
        Reject(delegate { m.Advance("x", ReinforcementPhase.Deployed, 0); });
        m.Advance("x", ReinforcementPhase.EnRoute, 1); m.Advance("x", ReinforcementPhase.Deployed, 2);
        Reject(delegate { m.BattleCasualties("x", Force(4, 0, 0, 0, 0), 2); });
        m.BattleCasualties("x", Force(1, 0, 1, 0, 0), 2); m.Replenish("one", Force(1, 0, 1, 0, 0), 2);
        Check(m.City("one").Garrison.Total + m.Dispatch("x").Survivors.Total == 15);
        RoundTrip(m); m.Advance("x", ReinforcementPhase.Returned, 3);
        Check(m.City("one").Garrison.Total == 15 && m.Dispatch("x").Casualties.Total == 2);
        Reject(delegate { m.Advance("x", ReinforcementPhase.Returned, 3); });
        Reject(delegate { m.BattleCasualties("x", Force(1, 0, 0, 0, 0), 3); });
        m.Prepare("y", "one", MilitaryDoctrine.Skymark, Force(1, 0, 0, 0, 0), true, -100, false, 5);
        m.Lose("y", 5); Check(m.Dispatch("y").Casualties.Total == 1 && m.Dispatch("y").Phase == ReinforcementPhase.Lost);
        Reject(delegate { m.Lose("y", 5); }); m.Replenish("one", Force(1, 0, 0, 0, 0), 5);
        m.Prepare("z", "one", MilitaryDoctrine.Tidering, Force(1, 0, 0, 0, 0), true, 0, false, 10);
        m.Advance("z", ReinforcementPhase.EnRoute, 10); m.Advance("z", ReinforcementPhase.Deployed, 10);
        m.BattleCasualties("z", Force(1, 0, 0, 0, 0), 10); Check(m.Dispatch("z").Phase == ReinforcementPhase.Lost);
        Reject(delegate { m.AddCity("late", MilitaryDoctrine.Forge, 1, 9); });
        RoundTrip(m);
        string xml = NationMilitaryXmlCodec.Serialize(m);
        Reject(delegate { NationMilitaryXmlCodec.Deserialize(xml.Replace("digest=\"", "digest=\"0")); });
        Reject(delegate { NationMilitaryXmlCodec.Deserialize("<!DOCTYPE state [<!ENTITY x SYSTEM 'file:///no'>]>" + xml); });
        Reject(delegate { NationMilitaryXmlCodec.Deserialize(Rehash(xml.Replace("kind=\"advance\"", "kind=\"unknown\""))); });
        Reject(delegate { NationMilitaryXmlCodec.Deserialize(Rehash(xml.Replace("kind=\"prepare\"", "kind=\"prepare\" extra=\"1\""))); });
        Reject(delegate { NationMilitaryXmlCodec.Deserialize(Rehash(xml.Replace("Starmound:0:70:0", "Starmound:0:69:0"))); });
        Reject(delegate { NationMilitaryXmlCodec.Deserialize(Rehash(xml.Replace("kind=\"advance\" a=\"x\" b=\"EnRoute\"", "kind=\"advance\" a=\"x\" b=\"Returned\""))); });
        sw.Stop(); Console.WriteLine("Batch 56A: " + checks + " checks passed in " + sw.ElapsedMilliseconds + " ms");
        return 0;
    }
}

}
