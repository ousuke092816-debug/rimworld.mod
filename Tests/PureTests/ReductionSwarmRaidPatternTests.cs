using System;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class ReductionSwarmRaidPatternTests
    {
        private static void CheckPlan(int points, SwarmRaidArrival arrival)
        {
            SwarmRaidPlan a = ReductionSwarmRaidPatternModel.Plan(points, arrival);
            SwarmRaidPlan b = ReductionSwarmRaidPatternModel.Plan(points, arrival);
            PureAssert.AreEqual(points, a.Budget);
            PureAssert.AreEqual(arrival, a.Arrival);
            PureAssert.AreEqual(ReductionSwarmRaidPatternModel.StageFor(points), a.Stage);
            PureAssert.AreEqual(5, a.Allocations.Count);
            int total = 0;
            for (int i = 0; i < a.Allocations.Count; i++)
            {
                SwarmRaidAllocation x = a.Allocations[i], y = b.Allocations[i];
                PureAssert.IsTrue(x.Count >= 0);
                PureAssert.AreEqual(x.Count * x.Unit.PointCost, x.Points);
                PureAssert.IsTrue((long)x.Points * 100 <= (long)points * x.Unit.MaxBudgetPercent);
                if (x.Unit.MinimumStage > a.Stage) PureAssert.AreEqual(0, x.Count);
                PureAssert.AreEqual(x.Unit.DefName, y.Unit.DefName);
                PureAssert.AreEqual(x.Count, y.Count);
                total += x.Points;
            }
            PureAssert.AreEqual(total, a.Spent);
            PureAssert.AreEqual(a.Spent, b.Spent);
            PureAssert.IsTrue((long)a.Spent * 100 <= (long)points * 105);
            PureAssert.IsTrue(a.Spent <= points);
            PureAssert.AreEqual(points - total, a.Remaining);
            PureAssert.IsTrue(a.Remaining >= 0 && a.Remaining < 50);
            PureAssert.AreEqual(a.Spent > 0, a.Deployable);
        }

        private static void CheckCooldown(int points, int cooldown)
        {
            ReductionSwarmRaidPatternModel m = new ReductionSwarmRaidPatternModel();
            SwarmRaidWave first = m.AddWave(points, SwarmRaidArrival.EdgeWalkIn, 10, 20);
            PureAssert.AreEqual(cooldown, first.Plan.CooldownTicks);
            PureAssert.AreEqual(20L + cooldown, first.NextAllowedTick);
            PureAssert.AreEqual(first.NextAllowedTick, m.NextAllowedTick);
            string before = ReductionSwarmRaidPatternXmlCodec.Write(m);
            long rejected = first.NextAllowedTick - 1;
            PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.AddWave(points, SwarmRaidArrival.EdgeWalkIn, rejected, rejected + 1); });
            PureAssert.AreEqual(before, ReductionSwarmRaidPatternXmlCodec.Write(m));
            SwarmRaidWave next = m.AddWave(points, SwarmRaidArrival.EdgeWalkIn, first.NextAllowedTick, first.NextAllowedTick);
            PureAssert.AreEqual(first.NextAllowedTick, next.StartTick);
            PureAssert.AreEqual(2, m.Waves.Count);
        }

        private static ReductionSwarmRaidPatternModel Example()
        {
            ReductionSwarmRaidPatternModel m = new ReductionSwarmRaidPatternModel();
            m.AddWave(800, SwarmRaidArrival.EdgeWalkIn, 1, 20);
            m.AddWave(2000, SwarmRaidArrival.SplitPincer, 20, 30);
            m.AddWave(5000, SwarmRaidArrival.BreacherAssault, 60030, 60040);
            m.AddWave(9000, SwarmRaidArrival.DropPodCenter, 150040, 150050);
            return m;
        }

        private static void Reject(string xml)
        {
            try { ReductionSwarmRaidPatternXmlCodec.Read(xml); }
            catch (FormatException) { return; }
            catch (ArgumentException) { return; }
            catch (InvalidOperationException) { return; }
            catch (XmlException) { return; }
            catch (OverflowException) { return; }
            throw new Exception("Invalid raid pattern XML accepted");
        }

        private static string Tamper(int index)
        {
            XmlDocument doc = new XmlDocument();
            doc.PreserveWhitespace = true;
            doc.LoadXml(ReductionSwarmRaidPatternXmlCodec.Write(Example()));
            XmlElement root = doc.DocumentElement, body = (XmlElement)root.FirstChild;
            XmlElement wave = (XmlElement)body.ChildNodes[1], unit = (XmlElement)wave.FirstChild;
            switch (index)
            {
                case 0: root.SetAttribute("version", "2"); break;
                case 1: root.RemoveAttribute("version"); break;
                case 2: root.SetAttribute("extra", "x"); break;
                case 3: body.SetAttribute("extra", "x"); break;
                case 4: wave.SetAttribute("points", "2501"); break;
                case 5: wave.SetAttribute("points", "34"); break;
                case 6: wave.SetAttribute("points", "10001"); break;
                case 7: wave.SetAttribute("points", "02000"); break;
                case 8: wave.SetAttribute("points", "-1"); break;
                case 9: wave.RemoveAttribute("points"); break;
                case 10: wave.SetAttribute("arrival", "9"); break;
                case 11: wave.SetAttribute("arrival", "3"); break;
                case 12: wave.RemoveAttribute("arrival"); break;
                case 13: wave.SetAttribute("start", "19"); break;
                case 14: wave.SetAttribute("end", "19"); break;
                case 15: wave.SetAttribute("start", "-1"); break;
                case 16: wave.SetAttribute("end", "9223372036854775807"); break;
                case 17: wave.SetAttribute("stage", "3"); break;
                case 18: wave.SetAttribute("spent", "1"); break;
                case 19: wave.SetAttribute("next", "1"); break;
                case 20: wave.SetAttribute("extra", "x"); break;
                case 21: unit.SetAttribute("def", "Other"); break;
                case 22: unit.SetAttribute("count", "999"); break;
                case 23: unit.RemoveAttribute("count"); break;
                case 24: unit.SetAttribute("extra", "x"); break;
                case 25: wave.RemoveChild(unit); break;
                case 26: wave.AppendChild(unit.CloneNode(true)); break;
                case 27: wave.AppendChild(doc.CreateElement("extra")); break;
                case 28: body.AppendChild(wave.CloneNode(true)); break;
                case 29: root.AppendChild(doc.CreateElement("extra")); break;
                case 30: body.AppendChild(doc.CreateComment("extra")); break;
                default: throw new ArgumentOutOfRangeException("index");
            }
            using (SHA256 sha = SHA256.Create())
                root.SetAttribute("digest", BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(body.OuterXml))).Replace("-", "").ToLowerInvariant());
            return doc.OuterXml;
        }

        public static void Register(TestSuiteRunner runner)
        {
            int[] boundaries = { 35, 49, 50, 51, 799, 800, 801, 802, 2499, 2500, 2501, 2502, 5999, 6000, 6001, 6002, 9999, 10000 };
            foreach (int value in boundaries)
            {
                int points = value;
                runner.Add("raid-pattern/budget-boundary-" + points, delegate { CheckPlan(points, SwarmRaidArrival.EdgeWalkIn); });
            }
            // Fixed seeds generate inputs; the model itself intentionally has no seed parameter.
            for (int i = 0; i < 64; i++)
            {
                int seed = i;
                runner.Add("raid-pattern/deterministic-budget-" + seed, delegate {
                    Random rng = new Random(seed);
                    int points = rng.Next(35, 10001);
                    int stage = (int)ReductionSwarmRaidPatternModel.StageFor(points);
                    CheckPlan(points, (SwarmRaidArrival)rng.Next(stage + 1));
                });
            }
            for (int i = 0; i < 20; i++)
            {
                int points = 35 + i * 40;
                runner.Add("raid-pattern/early-exclusion-" + points, delegate {
                    PureAssert.AreEqual(SwarmRaidStage.Early, ReductionSwarmRaidPatternModel.StageFor(points));
                    foreach (SwarmRaidArrival arrival in new SwarmRaidArrival[] { SwarmRaidArrival.SplitPincer, SwarmRaidArrival.BreacherAssault, SwarmRaidArrival.DropPodCenter })
                    {
                        PureAssert.IsTrue(!ReductionSwarmRaidPatternModel.ArrivalAllowed(points, arrival));
                        PureAssert.Throws<ArgumentException>(delegate { ReductionSwarmRaidPatternModel.Plan(points, arrival); });
                    }
                    foreach (SwarmRaidAllocation a in ReductionSwarmRaidPatternModel.Plan(points, SwarmRaidArrival.EdgeWalkIn).Allocations)
                        if (a.Unit.Role == SwarmRaidRole.Breacher) PureAssert.AreEqual(0, a.Count);
                });
            }
            int[] budgets = { 50, 800, 801, 1000, 2499, 2500, 2501, 3000, 5999, 6000, 6001, 7000, 9999, 10000 };
            foreach (int value in budgets)
            {
                int points = value;
                runner.Add("raid-pattern/cooldown-" + points, delegate {
                    int cooldown = points <= 800 ? 0 : points <= 2500 ? 60000 : points <= 6000 ? 90000 : 120000;
                    CheckCooldown(points, cooldown);
                });
            }
            for (int i = 0; i < 31; i++)
            {
                int index = i;
                runner.Add("raid-pattern/rehash-tamper-" + index, delegate { Reject(Tamper(index)); });
            }
            runner.Add("raid-pattern/xml-roundtrip", delegate {
                ReductionSwarmRaidPatternModel m = Example(); string xml = ReductionSwarmRaidPatternXmlCodec.Write(m);
                ReductionSwarmRaidPatternModel copy = ReductionSwarmRaidPatternXmlCodec.Read(xml);
                PureAssert.AreEqual(xml, ReductionSwarmRaidPatternXmlCodec.Write(copy));
                PureAssert.AreEqual(ReductionSwarmRaidPatternXmlCodec.StateDigest(m), ReductionSwarmRaidPatternXmlCodec.StateDigest(copy));
                PureAssert.AreEqual(4, copy.Waves.Count);
                PureAssert.AreEqual(m.NextAllowedTick, copy.NextAllowedTick);
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { copy.AddWave(50, SwarmRaidArrival.EdgeWalkIn, copy.NextAllowedTick - 1, copy.NextAllowedTick); });
                copy.AddWave(50, SwarmRaidArrival.EdgeWalkIn, copy.NextAllowedTick, copy.NextAllowedTick);
                PureAssert.AreEqual(5, copy.Waves.Count);
            });
            runner.Add("raid-pattern/xml-empty", delegate {
                ReductionSwarmRaidPatternModel m = new ReductionSwarmRaidPatternModel();
                string xml = ReductionSwarmRaidPatternXmlCodec.Write(m);
                PureAssert.AreEqual(xml, ReductionSwarmRaidPatternXmlCodec.Write(ReductionSwarmRaidPatternXmlCodec.Read(xml)));
            });
            runner.Add("raid-pattern/xml-digest", delegate { Reject(ReductionSwarmRaidPatternXmlCodec.Write(Example()).Replace("digest=\"", "digest=\"0")); });
            runner.Add("raid-pattern/xml-dtd", delegate { Reject("<!DOCTYPE swarmRaidPattern [<!ENTITY x 'x'>]>" + ReductionSwarmRaidPatternXmlCodec.Write(Example())); });
            runner.Add("raid-pattern/xml-null", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { ReductionSwarmRaidPatternXmlCodec.Read(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { ReductionSwarmRaidPatternXmlCodec.Write(null); });
            });
            runner.Add("raid-pattern/invalid-points-and-arrival", delegate {
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { ReductionSwarmRaidPatternModel.StageFor(34); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { ReductionSwarmRaidPatternModel.StageFor(10001); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { ReductionSwarmRaidPatternModel.ArrivalAllowed(10000, (SwarmRaidArrival)4); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { ReductionSwarmRaidPatternModel.ArrivalAllowed(10000, (SwarmRaidArrival)(-1)); });
            });
            runner.Add("raid-pattern/undeployable-and-overflow-atomic", delegate {
                ReductionSwarmRaidPatternModel m = new ReductionSwarmRaidPatternModel();
                PureAssert.Throws<InvalidOperationException>(delegate { m.AddWave(49, SwarmRaidArrival.EdgeWalkIn, 0, 0); });
                PureAssert.Throws<OverflowException>(delegate { m.AddWave(801, SwarmRaidArrival.EdgeWalkIn, 0, Int64.MaxValue); });
                PureAssert.AreEqual(0, m.Waves.Count);
            });
        }
    }
}
