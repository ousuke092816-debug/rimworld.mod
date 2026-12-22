using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class SwarmCountermeasureResearchTests
    {
        private static readonly int[] Prerequisites = { 0, 1, 1, 2, 4, 24 };
        private static readonly int[] Costs = { 2, 3, 4, 5, 6, 8 };
        private static readonly int[] ResearchCosts = { 500, 700, 800, 900, 1100, 1600 };
        private static readonly int[] Tactical = { 0, 3, 4, 3, 7, 8 };
        private static readonly int[] Reduction = { 5, 0, 5, 5, 7, 8 };

        public static void Register(TestSuiteRunner runner)
        {
            runner.Add("91B node count and DAG", NodeGraph);
            runner.Add("91B exports and language parity", Exports);
            runner.Add("91B salvage rejection is atomic", SalvageValidation);
            runner.Add("91B research validation is atomic", ResearchValidation);
            runner.Add("91B event limit", EventLimit);
            runner.Add("91B XML null and size limits", XmlLimits);
            for (int i = 0; i < 6; i++)
            {
                int node = i;
                runner.Add("91B node contract " + node, delegate { NodeContract(node); });
                runner.Add("91B node completion " + node, delegate { Completion(node); });
            }
            for (int i = 0; i < 64; i++)
            {
                int mask = i;
                runner.Add("91B completion subset " + mask, delegate { Subset(mask); });
            }
            for (int i = 0; i < 31; i++)
            {
                int reduction = i;
                runner.Add("91B adaptation boundary " + reduction, delegate { Adaptation(reduction); });
            }
            for (int i = 0; i < 24; i++)
            {
                int history = i;
                runner.Add("91B XML round trip " + history, delegate { RoundTrip(history); });
            }
            string[] invalid = InvalidXml();
            for (int i = 0; i < invalid.Length; i++)
            {
                int index = i;
                runner.Add("91B XML rejects tamper " + index, delegate { RejectXml(invalid[index]); });
            }
        }

        private static SwarmCountermeasureResearchModel Funded()
        {
            SwarmCountermeasureResearchModel m = new SwarmCountermeasureResearchModel();
            for (int i = 0; i < 5; i++) m.ClaimSalvage("fund_" + i, SwarmSalvageSource.DeactivatedCore);
            return m;
        }

        private static void NodeGraph()
        {
            PureAssert.AreEqual(6, SwarmCountermeasureResearchModel.Nodes.Count);
            HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
            int resolved = 0;
            for (int pass = 0; pass < 6; pass++)
                for (int i = 0; i < 6; i++)
                    if ((Prerequisites[i] & resolved) == Prerequisites[i]) resolved |= 1 << i;
            PureAssert.AreEqual(63, resolved);
            foreach (SwarmResearchNode n in SwarmCountermeasureResearchModel.Nodes)
            {
                PureAssert.IsTrue(names.Add(n.DefName));
                PureAssert.IsTrue(Regex.IsMatch(n.DefName, "\\A[A-Za-z0-9_]+\\z"));
            }
        }

        private static void NodeContract(int i)
        {
            SwarmResearchNode n = SwarmCountermeasureResearchModel.Nodes[i];
            PureAssert.AreEqual((SwarmResearch)i, n.Id);
            PureAssert.AreEqual("INH_Swarm_" + ((SwarmResearch)i).ToString(), n.DefName);
            PureAssert.AreEqual(ResearchCosts[i], n.ResearchCost);
            PureAssert.AreEqual(Costs[i], n.DataCost);
            PureAssert.IsTrue(n.LabelEn.Length > 0 && n.LabelJa.Length > 0);
            int mask = 0;
            foreach (SwarmResearch p in n.Prerequisites) { PureAssert.IsTrue((int)p >= 0 && (int)p < 6); mask |= 1 << (int)p; }
            PureAssert.AreEqual(Prerequisites[i], mask);
            PureAssert.AreEqual(n.Prerequisites.Count, CountBits(mask));
        }

        private static int CountBits(int value)
        {
            int result = 0;
            for (int i = 0; i < 6; i++) if ((value & (1 << i)) != 0) result++;
            return result;
        }

        private static void Completion(int node)
        {
            SwarmCountermeasureResearchModel empty = new SwarmCountermeasureResearchModel();
            PureAssert.IsFalse(empty.CanComplete((SwarmResearch)node));
            SwarmCountermeasureResearchModel m = Funded();
            for (int i = 0; i < node; i++) if (IsAncestor(i, node)) m.Complete((SwarmResearch)i);
            PureAssert.IsTrue(m.CanComplete((SwarmResearch)node));
            int before = m.ResearchData;
            m.Complete((SwarmResearch)node);
            PureAssert.AreEqual(before - Costs[node], m.ResearchData);
            PureAssert.IsTrue(m.IsCompleted((SwarmResearch)node));
            PureAssert.IsFalse(m.CanComplete((SwarmResearch)node));
            string snapshot = m.SaveXml();
            PureAssert.Throws<InvalidOperationException>(delegate { m.Complete((SwarmResearch)node); });
            PureAssert.AreEqual(snapshot, m.SaveXml());
        }

        private static bool IsAncestor(int candidate, int node)
        {
            int ancestors = Prerequisites[node];
            for (int i = 5; i >= 0; i--) if ((ancestors & (1 << i)) != 0) ancestors |= Prerequisites[i];
            return (ancestors & (1 << candidate)) != 0;
        }

        private static void Subset(int requested)
        {
            SwarmCountermeasureResearchModel m = Funded();
            int completed = 0;
            int data = 30;
            for (int i = 0; i < 6; i++)
            {
                bool expected = (completed & Prerequisites[i]) == Prerequisites[i] && data >= Costs[i];
                PureAssert.AreEqual(expected, m.CanComplete((SwarmResearch)i));
                if ((requested & (1 << i)) != 0 && expected) { m.Complete((SwarmResearch)i); completed |= 1 << i; data -= Costs[i]; }
            }
            int tactical = 0, reduction = 0;
            for (int i = 0; i < 6; i++)
            {
                bool selected = (completed & (1 << i)) != 0;
                PureAssert.AreEqual(selected, m.IsCompleted((SwarmResearch)i));
                PureAssert.AreEqual(!selected && (completed & Prerequisites[i]) == Prerequisites[i] && data >= Costs[i], m.CanComplete((SwarmResearch)i));
                if (selected) { tactical += Tactical[i]; reduction += Reduction[i]; }
            }
            PureAssert.AreEqual(data, m.ResearchData);
            PureAssert.AreEqual(Math.Min(25, tactical), m.TacticalBonusPercent);
            PureAssert.AreEqual(Math.Min(30, reduction), m.AdaptationReductionPercent);
            PureAssert.IsTrue(m.TacticalBonusPercent >= 0 && m.TacticalBonusPercent <= 25);
            PureAssert.IsTrue(m.AdaptationReductionPercent >= 0 && m.AdaptationReductionPercent <= 30);
        }

        private static void Adaptation(int reduction)
        {
            int[] values = { 0, 1, 29, 30, 31, 50, 99, 100 };
            foreach (int resistance in values)
                PureAssert.AreEqual(Math.Max(0, resistance - reduction), SwarmCountermeasureResearchModel.ApplyAdaptationReduction(resistance, reduction));
            PureAssert.Throws<ArgumentOutOfRangeException>(delegate { SwarmCountermeasureResearchModel.ApplyAdaptationReduction(-1, reduction); });
            PureAssert.Throws<ArgumentOutOfRangeException>(delegate { SwarmCountermeasureResearchModel.ApplyAdaptationReduction(101, reduction); });
            PureAssert.Throws<ArgumentOutOfRangeException>(delegate { SwarmCountermeasureResearchModel.ApplyAdaptationReduction(0, -1); });
            PureAssert.Throws<ArgumentOutOfRangeException>(delegate { SwarmCountermeasureResearchModel.ApplyAdaptationReduction(0, 31); });
        }

        private static XmlDocument Parse(string xml)
        {
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.LoadXml(xml); return doc;
        }

        private static void Exports()
        {
            string defsText = SwarmCountermeasureResearchModel.ExportResearchDefsXml();
            string enText = SwarmCountermeasureResearchModel.ExportKeyedXml(false);
            string jaText = SwarmCountermeasureResearchModel.ExportKeyedXml(true);
            foreach (string xml in new string[] { defsText, enText, jaText, Funded().SaveXml() })
                PureAssert.IsTrue(xml.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) < 0);
            PureAssert.AreEqual(-1, jaText.IndexOf("リダクション群体", StringComparison.Ordinal));
            PureAssert.AreEqual(-1, jaText.IndexOf("還元群体", StringComparison.Ordinal));
            PureAssert.IsTrue(jaText.IndexOf("還元群", StringComparison.Ordinal) >= 0);
            XmlDocument defs = Parse(defsText), en = Parse(enText), ja = Parse(jaText);
            PureAssert.AreEqual("Defs", defs.DocumentElement.Name);
            PureAssert.AreEqual(6, defs.SelectNodes("/Defs/ResearchProjectDef").Count);
            PureAssert.AreEqual(1, defs.SelectNodes("/Defs/ResearchTabDef").Count);
            PureAssert.AreEqual("LanguageData", en.DocumentElement.Name);
            PureAssert.AreEqual("LanguageData", ja.DocumentElement.Name);
            PureAssert.AreEqual(13, en.DocumentElement.ChildNodes.Count);
            PureAssert.AreEqual(13, ja.DocumentElement.ChildNodes.Count);
            HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (XmlNode n in en.DocumentElement.ChildNodes)
            {
                PureAssert.IsTrue(Regex.IsMatch(n.Name, "\\A[A-Za-z0-9_]+\\z"));
                PureAssert.IsTrue(keys.Add(n.Name));
                XmlNode translated = ja.DocumentElement.SelectSingleNode(n.Name);
                PureAssert.IsNotNull(translated);
                PureAssert.IsTrue(n.InnerText.Length > 0 && translated.InnerText.Length > 0);
            }
            foreach (SwarmResearchNode n in SwarmCountermeasureResearchModel.Nodes)
            {
                XmlNode project = defs.SelectSingleNode("/Defs/ResearchProjectDef[defName='" + n.DefName + "']");
                PureAssert.IsNotNull(project);
                PureAssert.AreEqual(n.LabelEn, project.SelectSingleNode("label").InnerText);
                PureAssert.AreEqual(n.LabelEn, en.DocumentElement.SelectSingleNode(n.DefName + "_Label").InnerText);
                PureAssert.AreEqual(n.LabelJa, ja.DocumentElement.SelectSingleNode(n.DefName + "_Label").InnerText);
                PureAssert.AreEqual(n.ResearchCost.ToString(System.Globalization.CultureInfo.InvariantCulture), project.SelectSingleNode("baseCost").InnerText);
                PureAssert.AreEqual(n.X.ToString(System.Globalization.CultureInfo.InvariantCulture), project.SelectSingleNode("researchViewX").InnerText);
                PureAssert.AreEqual(n.Y.ToString(System.Globalization.CultureInfo.InvariantCulture), project.SelectSingleNode("researchViewY").InnerText);
                PureAssert.AreEqual("INH_SwarmCountermeasureTab", project.SelectSingleNode("tab").InnerText);
                XmlNodeList prerequisites = project.SelectNodes("prerequisites/li");
                PureAssert.AreEqual(n.Prerequisites.Count, prerequisites.Count);
                for (int i = 0; i < prerequisites.Count; i++) PureAssert.AreEqual(SwarmCountermeasureResearchModel.Nodes[(int)n.Prerequisites[i]].DefName, prerequisites[i].InnerText);
            }
        }

        private static void SalvageValidation()
        {
            SwarmCountermeasureResearchModel m = new SwarmCountermeasureResearchModel();
            m.ClaimSalvage("wreck", SwarmSalvageSource.SwarmWreck);
            m.ClaimSalvage("relay", SwarmSalvageSource.PurifiedRelay);
            m.ClaimSalvage("core", SwarmSalvageSource.DeactivatedCore);
            PureAssert.AreEqual(105, m.Steel); PureAssert.AreEqual(6, m.Components); PureAssert.AreEqual(12, m.ResearchData);
            string snapshot = m.SaveXml();
            PureAssert.Throws<InvalidOperationException>(delegate { m.ClaimSalvage("wreck", SwarmSalvageSource.DeactivatedCore); });
            PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.ClaimSalvage("new", (SwarmSalvageSource)3); });
            foreach (string id in new string[] { null, "", "space id", "<bad>", new string('x', 65) })
                PureAssert.Throws<ArgumentException>(delegate { m.ClaimSalvage(id, SwarmSalvageSource.SwarmWreck); });
            PureAssert.AreEqual(snapshot, m.SaveXml());
            m.ClaimSalvage(new string('x', 64), SwarmSalvageSource.SwarmWreck);
            m.ClaimSalvage("valid-A_09", SwarmSalvageSource.SwarmWreck);
        }

        private static void ResearchValidation()
        {
            SwarmCountermeasureResearchModel m = Funded();
            string snapshot = m.SaveXml();
            PureAssert.Throws<InvalidOperationException>(delegate { m.Complete(SwarmResearch.CoreNeutralizer); });
            PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.Complete((SwarmResearch)(-1)); });
            PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.CanComplete((SwarmResearch)6); });
            PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.IsCompleted((SwarmResearch)6); });
            PureAssert.AreEqual(snapshot, m.SaveXml());
        }

        private static void EventLimit()
        {
            SwarmCountermeasureResearchModel m = new SwarmCountermeasureResearchModel();
            for (int i = 0; i < SwarmCountermeasureResearchModel.MaximumEvents; i++) m.ClaimSalvage("e" + i, SwarmSalvageSource.SwarmWreck);
            PureAssert.IsFalse(m.CanComplete(SwarmResearch.SensorSweeps));
            PureAssert.Throws<InvalidOperationException>(delegate { m.ClaimSalvage("overflow", SwarmSalvageSource.SwarmWreck); });
            PureAssert.Throws<InvalidOperationException>(delegate { m.Complete(SwarmResearch.SensorSweeps); });
            PureAssert.AreEqual(2048, m.ResearchData);
        }

        private static void RoundTrip(int history)
        {
            SwarmCountermeasureResearchModel m = new SwarmCountermeasureResearchModel();
            for (int i = 0; i <= history; i++) m.ClaimSalvage("h" + i, (SwarmSalvageSource)(i % 3));
            for (int i = 0; i < 6; i++) if (((history + i) % 3 != 0) && m.CanComplete((SwarmResearch)i)) m.Complete((SwarmResearch)i);
            string xml = m.SaveXml();
            SwarmCountermeasureResearchModel loaded = SwarmCountermeasureResearchModel.LoadXml(xml);
            PureAssert.AreEqual(xml, loaded.SaveXml());
            PureAssert.AreEqual(m.Steel, loaded.Steel); PureAssert.AreEqual(m.Components, loaded.Components); PureAssert.AreEqual(m.ResearchData, loaded.ResearchData);
            PureAssert.AreEqual(m.TacticalBonusPercent, loaded.TacticalBonusPercent); PureAssert.AreEqual(m.AdaptationReductionPercent, loaded.AdaptationReductionPercent);
            for (int i = 0; i < 6; i++) { PureAssert.AreEqual(m.IsCompleted((SwarmResearch)i), loaded.IsCompleted((SwarmResearch)i)); PureAssert.AreEqual(m.CanComplete((SwarmResearch)i), loaded.CanComplete((SwarmResearch)i)); }
            PureAssert.Throws<InvalidOperationException>(delegate { loaded.ClaimSalvage("h0", SwarmSalvageSource.SwarmWreck); });
        }

        private static void XmlLimits()
        {
            PureAssert.Throws<ArgumentNullException>(delegate { SwarmCountermeasureResearchModel.LoadXml(null); });
            PureAssert.Throws<InvalidDataException>(delegate { SwarmCountermeasureResearchModel.LoadXml(new string('x', 131073)); });
            string empty = new SwarmCountermeasureResearchModel().SaveXml();
            PureAssert.AreEqual(empty, SwarmCountermeasureResearchModel.LoadXml(empty).SaveXml());
        }

        private static string[] InvalidXml()
        {
            const string root = "<SwarmCountermeasureState version=\"1\">";
            const string end = "</SwarmCountermeasureState>";
            const string salvage = "<salvage id=\"x\" source=\"0\" />";
            const string research = "<research def=\"INH_Swarm_SensorSweeps\" />";
            return new string[] {
                "", "<bad />", "<SwarmCountermeasureState />", "<SwarmCountermeasureState version=\"2\" />",
                "<SwarmCountermeasureState version=\"1\" extra=\"x\" />", "<SwarmCountermeasureState version=\"01\" />",
                root + "<unknown />" + end, root + "text" + end, root + "<!--comment-->" + end,
                root + "<salvage id=\"x\" />" + end, root + "<salvage source=\"0\" />" + end,
                root + "<salvage id=\"x\" source=\"0\" extra=\"x\" />" + end,
                root + "<salvage id=\"\" source=\"0\" />" + end, root + "<salvage id=\"bad id\" source=\"0\" />" + end,
                root + "<salvage id=\"x\" source=\"3\" />" + end, root + "<salvage id=\"x\" source=\"-1\" />" + end,
                root + "<salvage id=\"x\" source=\"abc\" />" + end, root + "<salvage id=\"x\" source=\"00\" />" + end,
                root + "<salvage id=\"x\" source=\"+0\" />" + end, root + "<salvage id=\"x\" source=\" 0\" />" + end,
                root + salvage + salvage + end, root + research + end,
                root + "<research def=\"INH_Swarm_HardenedBulkheads\" />" + end,
                root + "<research def=\"unknown\" />" + end, root + "<research />" + end,
                root + "<research def=\"INH_Swarm_SensorSweeps\" extra=\"x\" />" + end,
                root + salvage + research + research + end,
                root + "<salvage id=\"x\" source=\"0\"><nested /></salvage>" + end,
                root + "<salvage source=\"0\" id=\"x\" />" + end,
                root + "<salvage id=\"x\" source=\"0\"></salvage>" + end,
                "<?xml version=\"1.0\"?>" + root + salvage + end,
                "<!DOCTYPE SwarmCountermeasureState [<!ENTITY x 'abc'>]>" + root + "&x;" + end,
                root + salvage + end + " ", root + salvage + "<research def=\"INH_Swarm_CoreNeutralizer\" />" + end
            };
        }

        private static void RejectXml(string xml)
        {
            try { SwarmCountermeasureResearchModel.LoadXml(xml); }
            catch (InvalidDataException) { return; }
            catch (XmlException) { return; }
            throw new Exception("Tampered XML was accepted: " + xml);
        }
    }
}
