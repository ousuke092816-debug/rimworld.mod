using System;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class SwarmWaveTacticalSimulatorTests
    {
        private static SwarmWaveRequest Request(string key, int[] roles, int garrison, int reinforcements, int wall, int turret, int resistance, SwarmWaveSite site)
        {
            return new SwarmWaveRequest(key, site, roles[0], roles[1], roles[2], roles[3], roles[4], garrison, reinforcements, wall, turret, resistance);
        }

        private static SwarmWaveRequest Generated(int seed, string key)
        {
            Random r = new Random(seed);
            int[] roles = { r.Next(1, 20), r.Next(20), r.Next(20), r.Next(10), r.Next(8) };
            return Request(key, roles, r.Next(80), r.Next(40), r.Next(6), r.Next(6), r.Next(36), (SwarmWaveSite)r.Next(3));
        }

        private static void CheckBattle(SwarmWaveBattle battle)
        {
            SwarmWaveRequest r = battle.Request;
            long attack = 50L * r.Scout + 110L * r.Sapper + 160L * r.Striker + 280L * r.NodeCommander + 450L * r.SiegeBreaker;
            long breach = 30L * r.Sapper + 80L * r.SiegeBreaker;
            long defense = (150L * r.Defenders + Math.Max(0L, (long)r.Defenders * (15 * r.WallTier + 20 * r.TurretTier) - breach)) * (100 - r.ResistancePercent) / 100;
            SwarmWaveOutcome expected = defense >= 2 * attack ? SwarmWaveOutcome.DecisiveVictory : defense >= attack ? SwarmWaveOutcome.CostlyVictory : defense * 2 >= attack && r.Defenders > 0 ? SwarmWaveOutcome.TacticalRetreat : SwarmWaveOutcome.Overrun;
            int defenderLoss = (int)(r.Defenders * attack / (attack + defense));
            int attackerLoss = (int)(r.Attackers * defense / (attack + defense));
            int garrisonLoss = r.Defenders == 0 ? 0 : (int)((long)defenderLoss * r.Garrison / r.Defenders);
            PureAssert.AreEqual(expected, battle.Outcome);
            PureAssert.AreEqual(defenderLoss, battle.DefenderCasualties);
            PureAssert.AreEqual(attackerLoss, battle.AttackerCasualties);
            PureAssert.AreEqual(garrisonLoss, battle.GarrisonCasualties);
            PureAssert.AreEqual(defenderLoss - garrisonLoss, battle.ReinforcementCasualties);
            PureAssert.AreEqual(r.Defenders, battle.DefenderCasualties + battle.DefenderSurvivors);
            PureAssert.AreEqual(r.Attackers, battle.AttackerCasualties + battle.AttackerSurvivors);
            PureAssert.IsTrue(battle.GarrisonCasualties <= r.Garrison && battle.ReinforcementCasualties <= r.Reinforcements);
            bool victory = expected == SwarmWaveOutcome.DecisiveVictory || expected == SwarmWaveOutcome.CostlyVictory;
            PureAssert.AreEqual(victory ? attackerLoss * 2 : 0, battle.SteelSalvage);
            PureAssert.AreEqual(victory ? attackerLoss / 5 : 0, battle.ComponentSalvage);
            int severity = expected == SwarmWaveOutcome.DecisiveVictory ? 10 : expected == SwarmWaveOutcome.CostlyVictory ? 30 : expected == SwarmWaveOutcome.TacticalRetreat ? 60 : 90;
            PureAssert.AreEqual(Math.Max(0, Math.Min(100, severity + (int)Math.Min(10L, breach / 150) - r.WallTier * 2)), battle.InfrastructureDamagePercent);
        }

        private static void RoleCase(int role)
        {
            int[] counts = new int[5]; counts[role] = 10;
            SwarmWaveRequest r = Request("role", counts, 20, 0, 0, 0, 0, SwarmWaveSite.DirectCity);
            for (int i = 0; i < 5; i++) PureAssert.AreEqual(counts[i], r.CountFor((SwarmUnitRole)i));
            PureAssert.AreEqual(10, r.Attackers); CheckBattle(new SwarmWaveTacticalSimulatorModel().Resolve(r));
        }

        private static void ResistanceCase(int resistance)
        {
            int[] roles = { 8, 4, 6, 2, 1 };
            SwarmWaveRequest r = Request("cap", roles, 25, 7, 3, 2, resistance, SwarmWaveSite.AlliedCity);
            PureAssert.AreEqual(resistance, r.ResistancePercent);
            CheckBattle(new SwarmWaveTacticalSimulatorModel().Resolve(r));
        }

        private static void SeedCase(int seed)
        {
            SwarmWaveTacticalSimulatorModel a = new SwarmWaveTacticalSimulatorModel();
            SwarmWaveTacticalSimulatorModel b = new SwarmWaveTacticalSimulatorModel();
            for (int i = 0; i < 3; i++)
            {
                SwarmWaveBattle first = a.Resolve(Generated(seed * 10 + i, "battle" + i));
                SwarmWaveBattle second = b.Resolve(Generated(seed * 10 + i, "battle" + i));
                CheckBattle(first); CheckBattle(second);
                PureAssert.AreEqual(first.Outcome, second.Outcome);
                PureAssert.AreEqual(first.DefenderCasualties, second.DefenderCasualties);
            }
            PureAssert.AreEqual(SwarmWaveSimulatorXmlCodec.Write(a), SwarmWaveSimulatorXmlCodec.Write(b));
            PureAssert.AreEqual(SwarmWaveSimulatorXmlCodec.StateDigest(a), SwarmWaveSimulatorXmlCodec.StateDigest(b));
        }

        private static SwarmWaveTacticalSimulatorModel Example(int seed)
        {
            SwarmWaveTacticalSimulatorModel model = new SwarmWaveTacticalSimulatorModel();
            for (int i = 0; i < seed % 4; i++) model.Resolve(Generated(seed * 7 + i, "b" + i));
            return model;
        }

        private static void RoundTrip(int seed)
        {
            SwarmWaveTacticalSimulatorModel original = Example(seed);
            string xml = SwarmWaveSimulatorXmlCodec.Write(original);
            SwarmWaveTacticalSimulatorModel copy = SwarmWaveSimulatorXmlCodec.Read(xml);
            PureAssert.AreEqual(xml, SwarmWaveSimulatorXmlCodec.Write(copy));
            PureAssert.AreEqual(SwarmWaveSimulatorXmlCodec.StateDigest(original), SwarmWaveSimulatorXmlCodec.StateDigest(copy));
            PureAssert.AreEqual(original.Battles.Count, copy.Battles.Count);
            foreach (SwarmWaveBattle battle in copy.Battles) CheckBattle(battle);
            original.Resolve(Generated(seed, "next")); copy.Resolve(Generated(seed, "next"));
            PureAssert.AreEqual(SwarmWaveSimulatorXmlCodec.Write(original), SwarmWaveSimulatorXmlCodec.Write(copy));
        }

        private static string Rehash(XmlDocument doc)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(doc.DocumentElement.FirstChild.OuterXml));
                doc.DocumentElement.SetAttribute("StateDigest", BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant());
            }
            return doc.OuterXml;
        }

        private static string Tamper(int index)
        {
            SwarmWaveTacticalSimulatorModel model = new SwarmWaveTacticalSimulatorModel();
            model.Resolve(Request("one", new int[] { 5, 4, 3, 2, 1 }, 30, 10, 2, 3, 20, SwarmWaveSite.DirectCity));
            XmlDocument doc = new XmlDocument(); doc.PreserveWhitespace = true; doc.LoadXml(SwarmWaveSimulatorXmlCodec.Write(model));
            XmlElement root = doc.DocumentElement, list = (XmlElement)root.FirstChild, battle = (XmlElement)list.FirstChild;
            string[] inputs = battle.GetAttribute("input").Split(',');
            if (index < 12)
            {
                string[] invalid = { "bad key", "3", "-1", "1000001", "x", "01", "-1", "1000001", "-1", "6", "6", "36" };
                inputs[index] = invalid[index]; battle.SetAttribute("input", String.Join(",", inputs));
            }
            else if (index < 19)
            {
                string[] fields = { "outcome", "garrisonLoss", "reinforcementLoss", "attackerLoss", "damage", "steel", "components" };
                string field = fields[index - 12]; battle.SetAttribute(field, battle.GetAttribute(field) + "1");
            }
            else switch (index)
            {
                case 19: root.SetAttribute("version", "2"); break;
                case 20: root.SetAttribute("extra", "x"); break;
                case 21: root.RemoveAttribute("version"); break;
                case 22: list.SetAttribute("extra", "x"); break;
                case 23: battle.SetAttribute("extra", "x"); break;
                case 24: battle.RemoveAttribute("input"); break;
                case 25: battle.RemoveAttribute("outcome"); break;
                case 26: battle.AppendChild(doc.CreateElement("nested")); break;
                case 27: list.AppendChild(battle.CloneNode(true)); break;
                case 28: list.AppendChild(doc.CreateComment("extra")); break;
                case 29: root.AppendChild(doc.CreateElement("extra")); break;
                case 30: battle.SetAttribute("input", battle.GetAttribute("input") + ",1"); break;
                case 31: battle.SetAttribute("input", "one,0,0,0,0,0,0,30,10,2,3,20"); break;
                case 32: battle.SetAttribute("input", "one,0,5,4,3,2,1,30,10,2,3"); break;
                case 33: list.AppendChild(doc.CreateElement("unknown")); break;
                case 34: battle.SetAttribute("input", "one,0,5,4,3,2,1,30,10,2,3,2147483648"); break;
                default: throw new ArgumentOutOfRangeException("index");
            }
            return Rehash(doc);
        }

        private static void Reject(string xml)
        {
            try { SwarmWaveSimulatorXmlCodec.Read(xml); }
            catch (FormatException) { return; }
            catch (ArgumentException) { return; }
            catch (InvalidOperationException) { return; }
            catch (XmlException) { return; }
            throw new Exception("Invalid XML was accepted");
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int i = 0; i < 5; i++) { int n = i; runner.Add("wave/role-" + n, delegate { RoleCase(n); }); }
            for (int i = 0; i <= 35; i++) { int n = i; runner.Add("wave/resistance-" + n, delegate { ResistanceCase(n); }); }
            for (int i = 0; i < 40; i++) { int n = i; runner.Add("wave/seeded-replay-" + n, delegate { SeedCase(n); }); }
            for (int i = 0; i < 32; i++) { int n = i; runner.Add("wave/xml-roundtrip-" + n, delegate { RoundTrip(n); }); }
            for (int i = 0; i < 35; i++) { int n = i; runner.Add("wave/xml-rehashed-tamper-" + n, delegate { Reject(Tamper(n)); }); }
            runner.Add("wave/all-outcomes-and-boundaries", delegate {
                int[] roles = { 3, 0, 0, 0, 0 };
                int[] defenders = { 2, 1, 1, 0 }; int[] resistance = { 0, 0, 35, 0 };
                SwarmWaveOutcome[] outcomes = { SwarmWaveOutcome.DecisiveVictory, SwarmWaveOutcome.CostlyVictory, SwarmWaveOutcome.TacticalRetreat, SwarmWaveOutcome.Overrun };
                for (int i = 0; i < outcomes.Length; i++) { SwarmWaveBattle b = new SwarmWaveTacticalSimulatorModel().Resolve(Request("x", roles, defenders[i], 0, 0, 0, resistance[i], SwarmWaveSite.DirectCity)); PureAssert.AreEqual(outcomes[i], b.Outcome); CheckBattle(b); }
                SwarmWaveBattle below = new SwarmWaveTacticalSimulatorModel().Resolve(Request("x", new int[] { 4, 0, 0, 0, 0 }, 1, 0, 0, 0, 0, SwarmWaveSite.DirectCity));
                PureAssert.AreEqual(SwarmWaveOutcome.TacticalRetreat, below.Outcome);
                SwarmWaveBattle half = new SwarmWaveTacticalSimulatorModel().Resolve(Request("x", new int[] { 6, 0, 0, 0, 0 }, 1, 0, 0, 0, 0, SwarmWaveSite.DirectCity));
                PureAssert.AreEqual(SwarmWaveOutcome.TacticalRetreat, half.Outcome);
            });
            runner.Add("wave/reinforcements-change-battle", delegate {
                int[] roles = { 12, 0, 0, 0, 0 };
                SwarmWaveBattle a = new SwarmWaveTacticalSimulatorModel().Resolve(Request("x", roles, 1, 0, 0, 0, 0, SwarmWaveSite.AlliedCity));
                SwarmWaveBattle b = new SwarmWaveTacticalSimulatorModel().Resolve(Request("x", roles, 1, 7, 0, 0, 0, SwarmWaveSite.AlliedCity));
                PureAssert.AreEqual(SwarmWaveOutcome.Overrun, a.Outcome); PureAssert.AreEqual(SwarmWaveOutcome.DecisiveVictory, b.Outcome);
                PureAssert.IsTrue(b.AttackerCasualties > a.AttackerCasualties); PureAssert.IsTrue(b.ReinforcementCasualties > 0); CheckBattle(a); CheckBattle(b);
            });
            runner.Add("wave/adaptation-cap-rejection", delegate {
                int[] roles = { 1, 0, 0, 0, 0 };
                PureAssert.AreEqual(35, ReductionSwarmFrontlineModel.MaximumResistancePercent);
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Request("x", roles, 1, 0, 0, 0, -1, SwarmWaveSite.DirectCity); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Request("x", roles, 1, 0, 0, 0, 36, SwarmWaveSite.DirectCity); });
            });
            runner.Add("wave/frontline-adaptation-fed-into-battle", delegate {
                ReductionSwarmFrontlineModel frontline = new ReductionSwarmFrontlineModel(); frontline.AddNode(1, 100, 100, 100);
                for (int i = 0; i < 12; i++) { string key = "op" + i; frontline.PreparePurification(key, 1, PurificationForce.Player, "fire", 1); frontline.Execute(key); }
                int resistance = frontline.ResistanceFor("fire"); PureAssert.AreEqual(35, resistance);
                SwarmWaveBattle battle = new SwarmWaveTacticalSimulatorModel().Resolve(Request("x", new int[] { 2, 1, 1, 1, 1 }, 20, 5, 2, 1, resistance, SwarmWaveSite.DirectCity));
                PureAssert.AreEqual(35, battle.Request.ResistancePercent); CheckBattle(battle);
            });
            runner.Add("wave/from-encounter-preserves-allocations", delegate {
                SwarmEncounterPlan plan = ReductionSwarmPlanner.BuildEncounter(ReductionThreatPhase.Cataclysm, 5000, "seed");
                SwarmWaveRequest request = SwarmWaveRequest.FromEncounter("encounter", SwarmWaveSite.AlliedCity, plan, 20, 3, 2, 1, 15);
                int[] expected = new int[5]; foreach (SwarmUnitAllocation a in plan.Allocations) expected[(int)a.UnitSpec.Role] += a.Count;
                for (int i = 0; i < 5; i++) PureAssert.AreEqual(expected[i], request.CountFor((SwarmUnitRole)i));
                PureAssert.AreEqual(plan.TotalUnits, request.Attackers); PureAssert.AreEqual(23, request.Defenders);
                CheckBattle(new SwarmWaveTacticalSimulatorModel().Resolve(request));
            });
            runner.Add("wave/cause-idempotence-and-conflict", delegate {
                SwarmWaveTacticalSimulatorModel m = new SwarmWaveTacticalSimulatorModel(); SwarmWaveBattle b = m.Resolve(Generated(5, "same"));
                PureAssert.IsTrue(Object.ReferenceEquals(b, m.Resolve(Generated(5, "same")))); string before = SwarmWaveSimulatorXmlCodec.Write(m);
                PureAssert.Throws<InvalidOperationException>(delegate { m.Resolve(Generated(6, "same")); });
                PureAssert.AreEqual(before, SwarmWaveSimulatorXmlCodec.Write(m)); PureAssert.AreEqual(1, m.Battles.Count);
            });
            runner.Add("wave/no-excluded-rewards", delegate {
                PropertyInfo[] properties = typeof(SwarmWaveBattle).GetProperties();
                foreach (PropertyInfo property in properties) PureAssert.IsFalse(property.Name.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0);
                SwarmWaveTacticalSimulatorModel model = Example(3); string xml = SwarmWaveSimulatorXmlCodec.Write(model);
                PureAssert.IsFalse(xml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0);
                foreach (SwarmWaveBattle b in model.Battles) CheckBattle(b);
            });
            runner.Add("wave/xml-hash-and-structure", delegate {
                string xml = SwarmWaveSimulatorXmlCodec.Write(Example(3));
                Reject(xml.Replace("StateDigest=\"", "StateDigest=\"0")); Reject(" " + xml);
                Reject("<!DOCTYPE swarmWave [<!ENTITY x 'x'>]>" + xml); Reject(new string(' ', 2000001));
                PureAssert.Throws<ArgumentNullException>(delegate { SwarmWaveSimulatorXmlCodec.Read(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { SwarmWaveSimulatorXmlCodec.Write(null); });
            });
            runner.Add("wave/max-forces-and-invalid-inputs", delegate {
                int max = SwarmWaveRequest.MaximumForcePerGroup; int[] roles = { max, max, max, max, max };
                CheckBattle(new SwarmWaveTacticalSimulatorModel().Resolve(Request("maximum", roles, max, max, 5, 5, 35, SwarmWaveSite.DelegatedOutpost)));
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Request("x", roles, max + 1, 0, 0, 0, 0, SwarmWaveSite.DirectCity); });
                PureAssert.Throws<ArgumentException>(delegate { Request("x", new int[5], 0, 0, 0, 0, 0, SwarmWaveSite.DirectCity); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Request("x", roles, 0, 0, 0, 0, 0, (SwarmWaveSite)3); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Request("x", roles, 0, 0, 0, 0, 0, SwarmWaveSite.DirectCity).CountFor((SwarmUnitRole)5); });
                PureAssert.Throws<ArgumentNullException>(delegate { new SwarmWaveTacticalSimulatorModel().Resolve(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { SwarmWaveRequest.FromEncounter("x", SwarmWaveSite.DirectCity, null, 0, 0, 0, 0, 0); });
            });
        }
    }
}
