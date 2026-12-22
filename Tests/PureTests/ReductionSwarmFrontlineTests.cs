using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class ReductionSwarmFrontlineTests
    {
        private static ReductionSwarmFrontlineModel Example()
        {
            ReductionSwarmFrontlineModel m = new ReductionSwarmFrontlineModel();
            m.AddNode(1, 20, 30, 10); m.AddNode(2, 0, 0, 0);
            m.AddLink(1, 2); m.AdvanceSpread();
            m.PreparePurification("one", 1, PurificationForce.Player, "fire", 30);
            m.Execute("one");
            m.PreparePurification("two", 2, PurificationForce.Coalition, "ice", 10);
            return m;
        }

        private static void SameState(ReductionSwarmFrontlineModel a, ReductionSwarmFrontlineModel b)
        {
            PureAssert.AreEqual(ReductionSwarmFrontlineXmlCodec.Write(a), ReductionSwarmFrontlineXmlCodec.Write(b));
            PureAssert.AreEqual(ReductionSwarmFrontlineXmlCodec.StateDigest(a), ReductionSwarmFrontlineXmlCodec.StateDigest(b));
            PureAssert.AreEqual(a.Phase, b.Phase); PureAssert.AreEqual(a.CurrentThreat, b.CurrentThreat);
            PureAssert.AreEqual(a.PeakThreat, b.PeakThreat); PureAssert.AreEqual(a.Nodes.Count, b.Nodes.Count);
            PureAssert.AreEqual(a.Operations.Count, b.Operations.Count);
            foreach (FrontlineNode n in a.Nodes)
            {
                FrontlineNode c = b.GetNode(n.Tile);
                PureAssert.AreEqual(n.Encroachment, c.Encroachment); PureAssert.AreEqual(n.HiveStrength, c.HiveStrength);
                PureAssert.AreEqual(n.RelayStrength, c.RelayStrength); PureAssert.AreEqual(n.AdjacentTiles.Count, c.AdjacentTiles.Count);
                for (int i = 0; i < n.AdjacentTiles.Count; i++) PureAssert.AreEqual(n.AdjacentTiles[i], c.AdjacentTiles[i]);
            }
            foreach (PurificationOperation o in a.Operations)
            {
                PurificationOperation c = b.GetOperation(o.Id);
                PureAssert.AreEqual(o.Tile, c.Tile); PureAssert.AreEqual(o.Force, c.Force); PureAssert.AreEqual(o.Tactic, c.Tactic);
                PureAssert.AreEqual(o.Strength, c.Strength); PureAssert.AreEqual(o.Status, c.Status);
                PureAssert.AreEqual(o.AppliedResistancePercent, c.AppliedResistancePercent); PureAssert.AreEqual(o.EffectiveStrength, c.EffectiveStrength);
            }
        }

        private static void Reject(string xml)
        {
            try { ReductionSwarmFrontlineXmlCodec.Read(xml); }
            catch (FormatException) { return; }
            catch (ArgumentException) { return; }
            catch (InvalidOperationException) { return; }
            catch (KeyNotFoundException) { return; }
            catch (XmlException) { return; }
            throw new Exception("Tampered XML was accepted");
        }

        private static string Rehash(XmlDocument doc)
        {
            string body = doc.DocumentElement.FirstChild.OuterXml;
            using (SHA256 sha = SHA256.Create())
            {
                string hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(body))).Replace("-", "").ToLowerInvariant();
                doc.DocumentElement.SetAttribute("digest", hash);
            }
            return doc.OuterXml;
        }

        private static string Tamper(int index)
        {
            XmlDocument doc = new XmlDocument(); doc.PreserveWhitespace = true;
            doc.LoadXml(ReductionSwarmFrontlineXmlCodec.Write(Example()));
            XmlElement root = doc.DocumentElement, events = (XmlElement)root.FirstChild;
            XmlElement node = (XmlElement)events.ChildNodes[0], link = (XmlElement)events.ChildNodes[2];
            XmlElement spread = (XmlElement)events.ChildNodes[3], prepare = (XmlElement)events.ChildNodes[4];
            XmlElement execute = (XmlElement)events.ChildNodes[5];
            switch (index)
            {
                case 0: root.SetAttribute("version", "2"); break;
                case 1: root.SetAttribute("extra", "x"); break;
                case 2: root.RemoveAttribute("version"); break;
                case 3: events.SetAttribute("extra", "x"); break;
                case 4: node.SetAttribute("k", "unknown"); break;
                case 5: node.SetAttribute("a", "-1"); break;
                case 6: node.SetAttribute("a", "01"); break;
                case 7: node.SetAttribute("a", "x"); break;
                case 8: node.SetAttribute("b", "101"); break;
                case 9: node.SetAttribute("c", "101"); break;
                case 10: node.SetAttribute("d", "101"); break;
                case 11: node.SetAttribute("e", "unused"); break;
                case 12: node.RemoveAttribute("a"); break;
                case 13: node.SetAttribute("extra", "x"); break;
                case 14: node.AppendChild(doc.CreateElement("nested")); break;
                case 15: link.SetAttribute("a", "2"); break;
                case 16: link.SetAttribute("b", "999"); break;
                case 17: link.SetAttribute("c", "unused"); break;
                case 18: spread.SetAttribute("a", "unused"); break;
                case 19: prepare.SetAttribute("a", ""); break;
                case 20: prepare.SetAttribute("a", "bad id"); break;
                case 21: prepare.SetAttribute("b", "999"); break;
                case 22: prepare.SetAttribute("c", "2"); break;
                case 23: prepare.SetAttribute("d", ""); break;
                case 24: prepare.SetAttribute("d", "bad tactic"); break;
                case 25: prepare.SetAttribute("e", "0"); break;
                case 26: prepare.SetAttribute("e", "101"); break;
                case 27: execute.SetAttribute("a", "missing"); break;
                case 28: execute.SetAttribute("b", "unused"); break;
                case 29: events.AppendChild(node.CloneNode(true)); break;
                case 30: events.AppendChild(execute.CloneNode(true)); break;
                case 31: events.AppendChild(doc.CreateComment("extra")); break;
                case 32: events.RemoveChild(link); break;
                case 33: root.AppendChild(doc.CreateElement("extra")); break;
                case 34: events.AppendChild(prepare.CloneNode(true)); break;
                default: throw new ArgumentOutOfRangeException("index");
            }
            return Rehash(doc);
        }

        private static void SpreadCase(int seed)
        {
            ReductionSwarmFrontlineModel a = new ReductionSwarmFrontlineModel(), b = new ReductionSwarmFrontlineModel();
            int source = seed * 3 % 101, hive = seed % 2 == 0 ? 10 : 0, relay = seed % 2 == 0 ? 0 : 10;
            a.AddNode(0, source, hive, relay); a.AddNode(1, seed, 0, 0); a.AddNode(2, 0, 0, 0);
            b.AddNode(2, 0, 0, 0); b.AddNode(1, seed, 0, 0); b.AddNode(0, source, hive, relay);
            a.AddLink(0, 1); a.AddLink(1, 2); b.AddLink(2, 1); b.AddLink(1, 0);
            int expected = Math.Max(1, (source + hive + relay) / 10);
            PureAssert.AreEqual(expected, a.AdjacentSpreadPressure(1)); PureAssert.AreEqual(0, a.AdjacentSpreadPressure(2));
            for (int step = 1; step <= 3; step++)
            {
                a.AdvanceSpread(); b.AdvanceSpread();
                PureAssert.AreEqual(Math.Min(100, seed + expected * step), a.GetNode(1).Encroachment);
                PureAssert.AreEqual(0, a.GetNode(2).Encroachment);
                for (int tile = 0; tile < 3; tile++) PureAssert.AreEqual(a.GetNode(tile).Encroachment, b.GetNode(tile).Encroachment);
            }
            PureAssert.AreEqual(2, a.GetNode(1).AdjacentTiles.Count);
            PureAssert.AreEqual(0, a.GetNode(1).AdjacentTiles[0]); PureAssert.AreEqual(2, a.GetNode(1).AdjacentTiles[1]);
        }

        private static void ResistanceCase(int count)
        {
            ReductionSwarmFrontlineModel m = new ReductionSwarmFrontlineModel();
            for (int i = 0; i < count; i++) m.AddNode(i, 100, 0, 0);
            for (int i = 0; i < count; i++)
            {
                int expected = Math.Min(35, i * 5); string id = "op" + i;
                PureAssert.AreEqual(expected, m.ResistanceFor("fire"));
                m.PreparePurification(id, i, i % 2 == 0 ? PurificationForce.Player : PurificationForce.Coalition, "fire", 100);
                PurificationOperation op = m.Execute(id);
                PureAssert.AreEqual(expected, op.AppliedResistancePercent); PureAssert.IsTrue(op.AppliedResistancePercent <= 35);
                PureAssert.AreEqual(100 - expected, op.EffectiveStrength); PureAssert.AreEqual(expected, m.GetNode(i).Encroachment);
            }
            PureAssert.AreEqual(Math.Min(35, count * 5), m.ResistanceFor("fire")); PureAssert.AreEqual(0, m.ResistanceFor("ice"));
        }

        private static void RoundTripCase(int seed)
        {
            ReductionSwarmFrontlineModel m = new ReductionSwarmFrontlineModel();
            if (seed > 0)
            {
                m.AddNode(1, 10 + seed, 20, 5); m.AddNode(2, 0, 0, 0); m.AddLink(1, 2);
                if (seed % 2 == 0) m.AdvanceSpread();
                if (seed % 3 != 0)
                {
                    m.PreparePurification("op", 1, seed % 2 == 0 ? PurificationForce.Player : PurificationForce.Coalition, "tactic", 30);
                    if (seed % 4 != 0) m.Execute("op");
                }
            }
            string xml = ReductionSwarmFrontlineXmlCodec.Write(m);
            ReductionSwarmFrontlineModel copy = ReductionSwarmFrontlineXmlCodec.Read(xml);
            SameState(m, copy);
            if (m.Operations.Count == 1 && m.GetOperation("op").Status == PurificationStatus.Prepared)
            { m.Execute("op"); copy.Execute("op"); SameState(m, copy); }
            else { m.AdvanceSpread(); copy.AdvanceSpread(); SameState(m, copy); }
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int i = 0; i < 32; i++) { int n = i; runner.Add("swarm/spread-" + n, delegate { SpreadCase(n); }); }
            for (int i = 1; i <= 20; i++) { int n = i; runner.Add("swarm/adaptation-" + n, delegate { ResistanceCase(n); }); }
            for (int i = 0; i < 32; i++) { int n = i; runner.Add("swarm/xml-roundtrip-" + n, delegate { RoundTripCase(n); }); }
            for (int i = 0; i < 35; i++) { int n = i; runner.Add("swarm/xml-tamper-rehashed-" + n, delegate { Reject(Tamper(n)); }); }

            runner.Add("swarm/pressure-cap-and-synchronous-spread", delegate {
                ReductionSwarmFrontlineModel m = new ReductionSwarmFrontlineModel(); m.AddNode(0, 99, 0, 0);
                for (int i = 1; i <= 4; i++) { m.AddNode(i, 100, 100, 100); m.AddLink(0, i); }
                PureAssert.AreEqual(100, m.AdjacentSpreadPressure(0)); m.AdvanceSpread(); PureAssert.AreEqual(100, m.GetNode(0).Encroachment);
            });
            runner.Add("swarm/minimum-pressure-and-snapshot", delegate {
                ReductionSwarmFrontlineModel m = new ReductionSwarmFrontlineModel(); m.AddNode(0, 0, 1, 0); m.AddNode(1, 0, 1, 0); m.AddNode(2, 0, 0, 0);
                m.AddLink(0, 1); m.AddLink(1, 2); m.AdvanceSpread(); PureAssert.AreEqual(1, m.GetNode(1).Encroachment); PureAssert.AreEqual(1, m.GetNode(2).Encroachment);
            });
            runner.Add("swarm/spread-uses-previous-state", delegate {
                ReductionSwarmFrontlineModel m = new ReductionSwarmFrontlineModel();
                m.AddNode(0, 100, 100, 0); m.AddNode(1, 89, 10, 0); m.AddNode(2, 0, 0, 0);
                m.AddLink(0, 1); m.AddLink(1, 2); m.AdvanceSpread();
                PureAssert.AreEqual(100, m.GetNode(1).Encroachment); PureAssert.AreEqual(9, m.GetNode(2).Encroachment);
                m.AdvanceSpread(); PureAssert.AreEqual(20, m.GetNode(2).Encroachment);
            });
            runner.Add("swarm/event-limit-does-not-mutate", delegate {
                ReductionSwarmFrontlineModel m = new ReductionSwarmFrontlineModel();
                for (int i = 0; i < ReductionSwarmFrontlineModel.MaximumEvents; i++) m.AdvanceSpread();
                PureAssert.Throws<InvalidOperationException>(delegate { m.AdvanceSpread(); });
                PureAssert.AreEqual(FrontlineCampaignPhase.Dormant, m.Phase);
                PureAssert.AreEqual(0, m.CurrentThreat);
            });
            runner.Add("swarm/purification-priority-and-idempotency", delegate {
                ReductionSwarmFrontlineModel m = Example(); PurificationOperation op = m.GetOperation("one");
                PureAssert.AreEqual(PurificationStatus.Repelled, op.Status); PureAssert.AreEqual(0, m.GetNode(1).Encroachment);
                PureAssert.AreEqual(20, m.GetNode(1).HiveStrength); PureAssert.AreEqual(10, m.GetNode(1).RelayStrength);
                string before = ReductionSwarmFrontlineXmlCodec.Write(m);
                PureAssert.Throws<InvalidOperationException>(delegate { m.Execute("one"); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.PreparePurification("other", 2, PurificationForce.Player, "x", 1); });
                PureAssert.AreEqual(before, ReductionSwarmFrontlineXmlCodec.Write(m));
                m.PreparePurification("finish", 1, PurificationForce.Coalition, "ice", 25); m.Execute("finish");
                PureAssert.AreEqual(0, m.GetNode(1).HiveStrength); PureAssert.AreEqual(5, m.GetNode(1).RelayStrength);
            });
            runner.Add("swarm/containment-victory", delegate {
                ReductionSwarmFrontlineModel m = new ReductionSwarmFrontlineModel(); PureAssert.AreEqual(FrontlineCampaignPhase.Dormant, m.Phase);
                m.AddNode(1, 20, 30, 10); PureAssert.AreEqual(FrontlineCampaignPhase.Escalating, m.Phase);
                m.PreparePurification("first", 1, PurificationForce.Player, "fire", 30); m.Execute("first");
                PureAssert.AreEqual(FrontlineCampaignPhase.Containing, m.Phase); PureAssert.AreEqual(60, m.PeakThreat);
                m.PreparePurification("last", 1, PurificationForce.Coalition, "ice", 30); PureAssert.AreEqual(PurificationStatus.Cleared, m.Execute("last").Status);
                PureAssert.AreEqual(FrontlineCampaignPhase.Contained, m.Phase); PureAssert.AreEqual(0, m.CurrentThreat);
                PureAssert.Throws<InvalidOperationException>(delegate { m.PreparePurification("clear", 1, PurificationForce.Player, "fire", 1); });
                SameState(m, ReductionSwarmFrontlineXmlCodec.Read(ReductionSwarmFrontlineXmlCodec.Write(m)));
            });
            runner.Add("swarm/tactic-switch-resets-and-reload-continues", delegate {
                ReductionSwarmFrontlineModel m = new ReductionSwarmFrontlineModel(); m.AddNode(1, 100, 100, 100);
                for (int i = 0; i < 10; i++) { string id = "a" + i; m.PreparePurification(id, 1, PurificationForce.Player, "fire", 1); m.Execute(id); }
                PureAssert.AreEqual(35, m.ResistanceFor("fire")); ReductionSwarmFrontlineModel copy = ReductionSwarmFrontlineXmlCodec.Read(ReductionSwarmFrontlineXmlCodec.Write(m));
                foreach (ReductionSwarmFrontlineModel x in new ReductionSwarmFrontlineModel[] { m, copy })
                { x.PreparePurification("switch", 1, PurificationForce.Coalition, "ice", 1); PureAssert.AreEqual(0, x.Execute("switch").AppliedResistancePercent); PureAssert.AreEqual(0, x.ResistanceFor("fire")); PureAssert.AreEqual(5, x.ResistanceFor("ice")); }
                SameState(m, copy);
            });
            runner.Add("swarm/rejected-inputs-are-atomic", delegate {
                ReductionSwarmFrontlineModel m = Example(); string before = ReductionSwarmFrontlineXmlCodec.Write(m);
                PureAssert.Throws<ArgumentException>(delegate { m.AddLink(1, 1); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.AddLink(2, 1); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.AddNode(3, 101, 0, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.PreparePurification("x", 1, (PurificationForce)2, "fire", 10); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.PreparePurification("x", 1, PurificationForce.Player, "fire", 0); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.PreparePurification("one", 1, PurificationForce.Player, "fire", 10); });
                PureAssert.AreEqual(before, ReductionSwarmFrontlineXmlCodec.Write(m));
            });
            runner.Add("swarm/xml-digest-tamper", delegate { Reject(ReductionSwarmFrontlineXmlCodec.Write(Example()).Replace("digest=\"", "digest=\"0")); });
            runner.Add("swarm/xml-unhashed-tamper", delegate { Reject(ReductionSwarmFrontlineXmlCodec.Write(Example()).Replace("a=\"one\"", "a=\"altered\"")); });
            runner.Add("swarm/xml-dtd", delegate { Reject("<!DOCTYPE frontline [<!ENTITY x 'x'>]>" + ReductionSwarmFrontlineXmlCodec.Write(Example())); });
            runner.Add("swarm/xml-whitespace", delegate { Reject(" " + ReductionSwarmFrontlineXmlCodec.Write(Example())); });
            runner.Add("swarm/xml-size", delegate { Reject(new string(' ', 1000001)); });
            runner.Add("swarm/xml-null", delegate { PureAssert.Throws<ArgumentNullException>(delegate { ReductionSwarmFrontlineXmlCodec.Read(null); }); PureAssert.Throws<ArgumentNullException>(delegate { ReductionSwarmFrontlineXmlCodec.Write(null); }); });
            runner.Add("swarm/no-excluded-dlc-reference", delegate {
                string excluded = "Ano" + "maly";
                string exeDir = Path.GetDirectoryName(typeof(ReductionSwarmFrontlineTests).Assembly.Location);
                string root = Path.GetFullPath(Path.Combine(exeDir, "..", ".."));
                string source = File.ReadAllText(Path.Combine(root, "Source", "World", "ReductionSwarmFrontlineModel.cs"));
                PureAssert.IsTrue(source.IndexOf(excluded, StringComparison.OrdinalIgnoreCase) < 0);
                foreach (AssemblyName name in typeof(ReductionSwarmFrontlineModel).Assembly.GetReferencedAssemblies())
                    PureAssert.IsTrue(name.Name.IndexOf(excluded, StringComparison.OrdinalIgnoreCase) < 0);
                PureAssert.IsTrue(ReductionSwarmFrontlineXmlCodec.Write(Example()).IndexOf(excluded, StringComparison.OrdinalIgnoreCase) < 0);
            });
        }
    }
}
