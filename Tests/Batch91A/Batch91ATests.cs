using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml;
using Inheritance.World;

internal static class Batch91ATests
{
    private static int checks;
    private static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    private static void Reject(Action action) { bool rejected = false; try { action(); } catch (ArgumentException) { rejected = true; } catch (InvalidOperationException) { rejected = true; } catch (InvalidDataException) { rejected = true; } catch (XmlException) { rejected = true; } Check(rejected, "expected rejection"); }
    private static XmlDocument Read(string text) { XmlDocument d = new XmlDocument(); d.LoadXml(text); return d; }
    private static void Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        string defs = SwarmCountermeasureResearchModel.ExportResearchDefsXml(), en = SwarmCountermeasureResearchModel.ExportKeyedXml(false), ja = SwarmCountermeasureResearchModel.ExportKeyedXml(true);
        XmlDocument d = Read(defs), english = Read(en), japanese = Read(ja);
        Check(d.SelectNodes("/Defs/ResearchTabDef").Count == 1 && d.SelectNodes("/Defs/ResearchProjectDef").Count == 6, "tree count");
        HashSet<string> ids = new HashSet<string>(), coordinates = new HashSet<string>(), keys = new HashSet<string>();
        foreach (XmlNode n in d.SelectNodes("/Defs/ResearchProjectDef")) {
            string id = n.SelectSingleNode("defName").InnerText;
            Check(Regex.IsMatch(id, "^[A-Za-z0-9_]+$") && ids.Add(id), "identifier");
            Check(coordinates.Add(n.SelectSingleNode("researchViewX").InnerText + "," + n.SelectSingleNode("researchViewY").InnerText), "coordinates");
            Check(n.SelectSingleNode("tab").InnerText == "INH_SwarmCountermeasureTab" && Int32.Parse(n.SelectSingleNode("baseCost").InnerText) > 0, "research fields");
            foreach (XmlNode p in n.SelectNodes("prerequisites/li")) Check(ids.Contains(p.InnerText), "acyclic and resolved prerequisites");
        }
        foreach (XmlNode n in english.DocumentElement.ChildNodes) Check(keys.Add(n.Name) && n.InnerText.Length > 0, "English keys");
        Check(keys.Count == 13, "key count");
        foreach (XmlNode n in japanese.DocumentElement.ChildNodes) Check(keys.Remove(n.Name) && n.InnerText.Length > 0, "Japanese keys");
        Check(keys.Count == 0, "key parity");
        Check((defs + en + ja).IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) < 0, "excluded content");
        Check(defs == SwarmCountermeasureResearchModel.ExportResearchDefsXml() && ja == SwarmCountermeasureResearchModel.ExportKeyedXml(true), "deterministic exports");
        SwarmCountermeasureResearchModel empty = new SwarmCountermeasureResearchModel();
        Check(empty.TacticalBonusPercent == 0 && empty.AdaptationReductionPercent == 0, "empty bonuses");
        Reject(delegate { empty.Complete(SwarmResearch.SensorSweeps); });
        Reject(delegate { empty.ClaimSalvage("x", (SwarmSalvageSource)3); });
        Reject(delegate { empty.ClaimSalvage("bad id", SwarmSalvageSource.SwarmWreck); });
        Reject(delegate { empty.IsCompleted((SwarmResearch)(-1)); });
        empty.ClaimSalvage("one", SwarmSalvageSource.SwarmWreck);
        Check(empty.Steel == 20 && empty.Components == 1 && empty.ResearchData == 2, "wreck yield");
        Reject(delegate { empty.ClaimSalvage("one", SwarmSalvageSource.DeactivatedCore); });
        empty.Complete(SwarmResearch.SensorSweeps);
        Check(empty.ResearchData == 0 && empty.IsCompleted(SwarmResearch.SensorSweeps), "spend and complete");
        Reject(delegate { empty.Complete(SwarmResearch.SensorSweeps); });
        empty.ClaimSalvage("two", SwarmSalvageSource.PurifiedRelay);
        empty.ClaimSalvage("three", SwarmSalvageSource.DeactivatedCore);
        Check(empty.Steel == 105 && empty.Components == 6 && empty.ResearchData == 10, "yield totals");
        Reject(delegate { empty.Complete(SwarmResearch.CoreNeutralizer); });
        string state = empty.SaveXml();
        SwarmCountermeasureResearchModel restored = SwarmCountermeasureResearchModel.LoadXml(state);
        Check(restored.SaveXml() == state && restored.Steel == empty.Steel && restored.ResearchData == empty.ResearchData, "replay");
        Reject(delegate { restored.ClaimSalvage("one", SwarmSalvageSource.SwarmWreck); });
        Reject(delegate { SwarmCountermeasureResearchModel.LoadXml("<!DOCTYPE SwarmCountermeasureState [<!ENTITY e 'x'>]><SwarmCountermeasureState version=\"1\">&e;</SwarmCountermeasureState>"); });
        Reject(delegate { SwarmCountermeasureResearchModel.LoadXml(state.Replace("version=\"1\"", "version=\"2\"")); });
        Reject(delegate { SwarmCountermeasureResearchModel.LoadXml(state.Replace("source=\"0\"", "source=\"3\"")); });
        Reject(delegate { SwarmCountermeasureResearchModel.LoadXml(state.Replace("source=\"0\"", "source=\"00\"")); });
        Reject(delegate { SwarmCountermeasureResearchModel.LoadXml(state.Replace("</SwarmCountermeasureState>", "<other /></SwarmCountermeasureState>")); });
        Reject(delegate { SwarmCountermeasureResearchModel.LoadXml(state.Replace("<research", "<research unknown=\"x\"")); });
        Reject(delegate { SwarmCountermeasureResearchModel.LoadXml(state.Replace("INH_Swarm_SensorSweeps", "INH_Swarm_CoreNeutralizer")); });
        Reject(delegate { SwarmCountermeasureResearchModel.LoadXml(" " + state); });
        Reject(delegate { SwarmCountermeasureResearchModel.LoadXml(new string('x', 131073)); });
        for (int subset = 0; subset < 64; subset++) {
            SwarmCountermeasureResearchModel m = new SwarmCountermeasureResearchModel();
            for (int i = 0; i < 5; i++) m.ClaimSalvage("s" + i, SwarmSalvageSource.DeactivatedCore);
            for (int i = 0; i < 6; i++) if ((subset & (1 << i)) != 0 && m.CanComplete((SwarmResearch)i)) m.Complete((SwarmResearch)i);
            Check(m.TacticalBonusPercent >= 0 && m.TacticalBonusPercent <= 25 && m.AdaptationReductionPercent >= 0 && m.AdaptationReductionPercent <= 30, "bonus bounds");
            Check(SwarmCountermeasureResearchModel.LoadXml(m.SaveXml()).SaveXml() == m.SaveXml(), "subset replay");
            foreach (SwarmResearchNode n in SwarmCountermeasureResearchModel.Nodes) if (m.IsCompleted(n.Id)) foreach (SwarmResearch p in n.Prerequisites) Check(m.IsCompleted(p), "prerequisite invariant");
        }
        SwarmCountermeasureResearchModel full = new SwarmCountermeasureResearchModel();
        for (int i = 0; i < 5; i++) full.ClaimSalvage("f" + i, SwarmSalvageSource.DeactivatedCore);
        for (int i = 0; i < 6; i++) full.Complete((SwarmResearch)i);
        Check(full.TacticalBonusPercent == 25 && full.AdaptationReductionPercent == 30 && full.ResearchData == 2, "full research caps and costs");
        for (int r = 0; r <= 100; r++) for (int reduction = 0; reduction <= 30; reduction++) Check(SwarmCountermeasureResearchModel.ApplyAdaptationReduction(r, reduction) == Math.Max(0, r - reduction), "adaptation calculation");
        Reject(delegate { SwarmCountermeasureResearchModel.ApplyAdaptationReduction(-1, 0); });
        Reject(delegate { SwarmCountermeasureResearchModel.ApplyAdaptationReduction(50, 31); });
        SwarmCountermeasureResearchModel limit = new SwarmCountermeasureResearchModel();
        for (int i = 0; i < SwarmCountermeasureResearchModel.MaximumEvents; i++) limit.ClaimSalvage("id" + i, SwarmSalvageSource.SwarmWreck);
        Reject(delegate { limit.ClaimSalvage("overflow", SwarmSalvageSource.SwarmWreck); });
        Check(SwarmCountermeasureResearchModel.LoadXml(limit.SaveXml()).SaveXml() == limit.SaveXml(), "event limit replay");
        timer.Stop(); Console.WriteLine("Batch 91A: " + checks + " checks passed in " + timer.ElapsedMilliseconds + " ms");
    }
}
