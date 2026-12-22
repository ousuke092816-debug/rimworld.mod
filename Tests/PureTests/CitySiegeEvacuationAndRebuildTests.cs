using System;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class CitySiegeEvacuationAndRebuildTests
    {
        private static CitySiegeEvacuationAndRebuildModel Setup(int tier, long population)
        {
            CitySiegeEvacuationAndRebuildModel m = new CitySiegeEvacuationAndRebuildModel();
            m.AddCity("city", "owner", tier, population);
            m.AddCity("refuge", "ally", 1, 10);
            return m;
        }
        private static void Siege(CitySiegeEvacuationAndRebuildModel m)
        { m.BeginSiege("city", SiegeAttackerKind.HostileNation, "enemy", 30, 20, 90, 80, 10); }
        private static void RoundTrip(CitySiegeEvacuationAndRebuildModel m)
        {
            string xml = CitySiegeRebuildXmlCodec.Serialize(m);
            CitySiegeEvacuationAndRebuildModel copy = CitySiegeRebuildXmlCodec.Deserialize(xml);
            PureAssert.AreEqual(xml, CitySiegeRebuildXmlCodec.Serialize(copy));
            PureAssert.AreEqual(m.TotalPopulation, copy.TotalPopulation);
            PureAssert.AreEqual(CitySiegeRebuildXmlCodec.StateDigest(m), CitySiegeRebuildXmlCodec.StateDigest(copy));
        }
        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string name, Action test) { runner.Add("city-siege/" + name, test); };
            add("convoy-reroute-and-resolution", delegate {
                CitySiegeEvacuationAndRebuildModel m = Setup(2, 100); m.AddCity("alternate", "ally", 1, 7); Siege(m);
                m.DispatchConvoy("v", "city", "refuge", 20);
                m.BeginSiege("refuge", SiegeAttackerKind.HostileNation, "enemy", 1, 1, 1, 1, 1);
                PureAssert.Throws<InvalidOperationException>(delegate { m.ArriveConvoy("v"); });
                m.RerouteConvoy("v", "alternate", "reroute", 4); m.RerouteConvoy("v", "alternate", "reroute", 4);
                PureAssert.Throws<InvalidOperationException>(delegate { m.RerouteConvoy("v", "alternate", "reroute", 5); });
                RoundTrip(m); m.ArriveConvoy("v"); PureAssert.AreEqual(117L, m.TotalPopulation); PureAssert.AreEqual(27L, m.GetCity("alternate").Population); RoundTrip(m);
            });
            add("convoy-abort-and-return", delegate {
                CitySiegeEvacuationAndRebuildModel m = Setup(2, 100); Siege(m); m.DispatchConvoy("a", "city", "refuge", 10); m.DispatchConvoy("b", "city", "refuge", 10);
                PureAssert.Throws<InvalidOperationException>(delegate { m.ReturnConvoyToOriginOrAbort("a", "return", true, 1); });
                m.ReturnConvoyToOriginOrAbort("a", "abort", false, 2); m.ReturnConvoyToOriginOrAbort("a", "abort", false, 2);
                PureAssert.AreEqual(EvacuationConvoyStatus.Aborted, m.GetConvoy("a").Status); m.CaptureCity("city", 1); m.ReclaimCity("city");
                m.ReturnConvoyToOriginOrAbort("b", "return", true, 3); PureAssert.AreEqual(110L, m.TotalPopulation); RoundTrip(m);
                CitySiegeEvacuationAndRebuildModel copy = CitySiegeRebuildXmlCodec.Deserialize(CitySiegeRebuildXmlCodec.Serialize(m)); copy.ReturnConvoyToOriginOrAbort("a", "abort", false, 2); PureAssert.AreEqual(110L, copy.TotalPopulation);
                copy.RerouteConvoy("a", "refuge", "resume", 4); copy.ArriveConvoy("a"); PureAssert.AreEqual(110L, copy.TotalPopulation); RoundTrip(copy);
            });
            for (int t = 1; t <= 4; t++) for (int remaining = 0; remaining <= t; remaining++)
            {
                int tier = t, left = remaining;
                add("capture-rebuild-" + tier + "-" + left, delegate {
                    CitySiegeEvacuationAndRebuildModel m = Setup(tier, 100); Siege(m);
                    m.CaptureCity("city", left);
                    PureAssert.IsTrue(m.GetCity("city").Captured); PureAssert.IsFalse(m.GetCity("city").UnderSiege);
                    PureAssert.AreEqual(tier, m.DamageRecords[0].PreviousTier); PureAssert.AreEqual(left, m.DamageRecords[0].RemainingTier);
                    PureAssert.AreEqual(tier, m.GetCity("city").FoundingTier); RoundTrip(m);
                    m.ReclaimCity("city"); PureAssert.IsTrue(m.GetCity("city").HasBeenReclaimed);
                    for (int step = left + 1; step <= tier; step++)
                    {
                        string id = "order" + step;
                        m.CreateReconstructionOrder(id, "city", step, step * 10, step * 20, step);
                        m.CompleteReconstructionOrder(id, step * 10, step * 20, step);
                        PureAssert.AreEqual(step, m.GetCity("city").InfrastructureTier); PureAssert.IsTrue(m.GetOrder(id).Completed);
                        RoundTrip(m);
                    }
                    PureAssert.AreEqual(tier, m.GetCity("city").FoundingTier);
                });
            }
            for (int i = 1; i <= 30; i++)
            {
                int count = i;
                add("evacuation-conservation-" + count, delegate {
                    CitySiegeEvacuationAndRebuildModel m = Setup(4, 30); Siege(m);
                    m.DispatchConvoy("convoy", "city", "refuge", count);
                    PureAssert.AreEqual(40L, m.TotalPopulation); PureAssert.AreEqual(30L - count, m.GetCity("city").Population);
                    PureAssert.AreEqual(EvacuationConvoyStatus.InTransit, m.GetConvoy("convoy").Status); RoundTrip(m);
                    m.ArriveConvoy("convoy"); PureAssert.AreEqual(40L, m.TotalPopulation);
                    PureAssert.AreEqual(10L + count, m.GetCity("refuge").Population);
                    PureAssert.AreEqual(EvacuationConvoyStatus.Arrived, m.GetConvoy("convoy").Status); RoundTrip(m);
                });
                add("siege-update-" + count, delegate {
                    CitySiegeEvacuationAndRebuildModel m = Setup(2, 4); Siege(m);
                    m.UpdateSiege("city", count, count + 1, count + 2, count + 3, count + 4);
                    SiegeCity c = m.GetCity("city"); PureAssert.IsTrue(c.UnderSiege); PureAssert.AreEqual(count, c.DefenseRating);
                    PureAssert.AreEqual(count + 1, c.GarrisonStrength); PureAssert.AreEqual(count + 2, c.WallIntegrity);
                    PureAssert.AreEqual(count + 3, c.SupplyIntegrity); PureAssert.AreEqual(count + 4, c.Pressure); RoundTrip(m);
                });
            }
            for (int i = 0; i < 25; i++)
            {
                int n = i;
                add("roundtrip-stage-" + n, delegate {
                    CitySiegeEvacuationAndRebuildModel m = Setup(4, 100 + n); Siege(m);
                    if (n % 3 == 0) m.DispatchConvoy("v", "city", "refuge", n + 1);
                    if (n % 3 == 1) { m.CaptureCity("city", n % 4); m.ReclaimCity("city"); }
                    if (n % 3 == 2) m.UpdateSiege("city", n, n, n, n, n);
                    RoundTrip(m);
                });
            }
            string[] mutations = {
                "version=\"2\"", "digest=\"bad\"", "extra=\"1\"", "<wrong>", "<operations extra=\"1\">",
                "kind=\"unknown\"", "a=\"\"", "b=\"\"", "c=\"unexpected\"", "x=\"0\"", "x=\"5\"", "x=\"01\"", "x=\"+1\"", "x=\"-0\"", "x=\"nan\"", "x=\"9223372036854775808\"", "y=\"-1\"", "y=\"101\"", "z=\"1\"", "w=\"1\"", "other=\"city\"", "<operation extra=\"1\"", "<operation>text</operation>", "<!--tamper-->", "<operation />"
            };
            for (int i = 0; i < mutations.Length; i++)
            {
                int index = i;
                add("xml-tamper-" + index, delegate {
                    string xml = CitySiegeRebuildXmlCodec.Serialize(Setup(1, 100)); string bad;
                    switch (index)
                    {
                        case 0: bad = xml.Replace("version=\"1\"", mutations[index]); break;
                        case 1: bad = xml.Replace("digest=\"", mutations[index] + " ignored=\""); break;
                        case 2: bad = xml.Replace("version=\"1\"", "version=\"1\" " + mutations[index]); break;
                        case 3: bad = xml.Replace("<operations>", mutations[index]); break;
                        case 4: bad = xml.Replace("<operations>", mutations[index]); break;
                        case 5: bad = xml.Replace("kind=\"city\"", mutations[index]); break;
                        case 6: bad = xml.Replace("a=\"city\"", mutations[index]); break;
                        case 7: bad = xml.Replace("b=\"owner\"", mutations[index]); break;
                        case 8: bad = xml.Replace("c=\"\"", mutations[index]); break;
                        case 9: case 10: case 11: case 12: case 13: case 14: case 15: bad = xml.Replace("x=\"1\"", mutations[index]); break;
                        case 16: case 17: bad = xml.Replace("y=\"100\"", mutations[index]); break;
                        case 18: bad = xml.Replace("z=\"0\"", mutations[index]); break;
                        case 19: bad = xml.Replace("w=\"0\"", mutations[index]); break;
                        case 20: bad = xml.Replace("a=\"city\"", mutations[index]); break;
                        case 21: bad = xml.Replace("<operation ", mutations[index] + " "); break;
                        case 22: case 24: bad = xml.Replace("<operations>", "<operations>" + mutations[index]); break;
                        default: bad = xml.Replace("</operations>", mutations[index] + "</operations>"); break;
                    }
                    PureAssert.AreNotEqual(xml, bad);
                    PureAssert.Throws<Exception>(delegate { CitySiegeRebuildXmlCodec.Deserialize(bad); });
                });
            }
            add("invalid-transitions-preserve-state", delegate {
                CitySiegeEvacuationAndRebuildModel m = Setup(4, 20); string before = CitySiegeRebuildXmlCodec.Serialize(m);
                PureAssert.Throws<InvalidOperationException>(delegate { m.CaptureCity("city", 0); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.ReclaimCity("city"); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.DispatchConvoy("v", "city", "refuge", 1); });
                PureAssert.AreEqual(before, CitySiegeRebuildXmlCodec.Serialize(m)); Siege(m);
                before = CitySiegeRebuildXmlCodec.Serialize(m);
                PureAssert.Throws<InvalidOperationException>(delegate { m.DispatchConvoy("v", "city", "refuge", 21); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.DispatchConvoy("v", "city", "city", 1); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.CaptureCity("city", 5); });
                PureAssert.AreEqual(before, CitySiegeRebuildXmlCodec.Serialize(m));
                m.CaptureCity("city", 0); m.ReclaimCity("city");
                PureAssert.Throws<InvalidOperationException>(delegate { m.CreateReconstructionOrder("skip", "city", 2, 1, 1, 1); });
                m.CreateReconstructionOrder("one", "city", 1, 5, 7, 2);
                PureAssert.Throws<InvalidOperationException>(delegate { m.CompleteReconstructionOrder("one", 4, 7, 2); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.CompleteReconstructionOrder("one", 5, 6, 2); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.CompleteReconstructionOrder("one", 5, 7, 1); });
                m.CancelReconstructionOrder("one"); PureAssert.IsTrue(m.GetOrder("one").Cancelled);
                PureAssert.Throws<InvalidOperationException>(delegate { m.CancelReconstructionOrder("one"); });
            });
        }
    }
}
