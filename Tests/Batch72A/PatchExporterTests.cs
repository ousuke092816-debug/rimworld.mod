using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Xml;
using Inheritance.World;

// Minimal test doubles keep this harness isolated from game assemblies.
namespace Inheritance.World
{
    public enum ReplacementPolicy { ReplaceWithSixNations, ReplaceWithReductionSwarm, ReplaceWithIndependentGuild, Suppress }
    public sealed class FactionReplacementRule
    {
        public string VanillaFactionDefName; public ReplacementPolicy Policy; public string TargetCultureKey; public string RequiresDlc;
        public FactionReplacementRule(string source, ReplacementPolicy policy, string culture, string dlc) { VanillaFactionDefName = source; Policy = policy; TargetCultureKey = culture; RequiresDlc = dlc; }
    }
    internal static class P12Validation
    {
        internal static bool Anomaly(string s) { return s != null && (s.IndexOf("HoraxCult", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("Entities", StringComparison.OrdinalIgnoreCase) >= 0 || s.IndexOf("Anomaly", StringComparison.OrdinalIgnoreCase) >= 0); }
    }
}
public static class PatchExporterTests
{
    private static int checks;
    private static void Check(bool b, string message) { checks++; if (!b) throw new Exception(message); }
    private static void Reject(Action a) { bool failed = false; try { a(); } catch (Exception) { failed = true; } Check(failed, "expected rejection"); }
    private static RimWorld17FactionPatchMapping Mapping(string pawn, string dlc)
    { return new RimWorld17FactionPatchMapping(new FactionReplacementRule("OutlanderCivil", ReplacementPolicy.ReplaceWithSixNations, "starmound", dlc), pawn, "INH_Faction_Starmound"); }
    private static XmlDocument Parse(string xml) { XmlDocument d = new XmlDocument(); d.LoadXml(xml); return d; }
    private static void Apply(XmlElement op, XmlDocument defs, HashSet<string> mods)
    {
        string type = op.GetAttribute("Class");
        if (type == "PatchOperationFindMod") { XmlElement b = op[mods.Contains(op["mods"].InnerText) ? "match" : "nomatch"]; if (b != null) Apply(b, defs, mods); }
        else if (type == "PatchOperationConditional") { XmlElement b = op[defs.SelectNodes(op["xpath"].InnerText).Count > 0 ? "match" : "nomatch"]; if (b != null) Apply(b, defs, mods); }
        else
        {
            XmlNodeList nodes = defs.SelectNodes(op["xpath"].InnerText);
            List<XmlNode> copy = new List<XmlNode>(); foreach (XmlNode n in nodes) copy.Add(n);
            foreach (XmlNode n in copy) foreach (XmlNode value in op["value"].ChildNodes)
                if (type == "PatchOperationAdd") n.AppendChild(defs.ImportNode(value, true)); else n.ParentNode.ReplaceChild(defs.ImportNode(value, true), n);
        }
    }
    private static void ApplyPatch(string xml, XmlDocument defs, params string[] active)
    { foreach (XmlElement op in Parse(xml).DocumentElement.ChildNodes) Apply(op, defs, new HashSet<string>(active, StringComparer.Ordinal)); }
    private static void Run()
    {
        Stopwatch sw = Stopwatch.StartNew();
        List<RimWorld17FactionPatchMapping> maps = new List<RimWorld17FactionPatchMapping>();
        maps.Add(Mapping("ColonistA", null));
        foreach (string d in RimWorld17PatchOperationsExporter.SupportedDlcs) maps.Add(Mapping("Pawn_" + d, d));
        string vanilla = RimWorld17PatchOperationsExporter.ExportFactionPatch(maps, null);
        Check(vanilla == RimWorld17PatchOperationsExporter.ExportFactionPatch(maps, null), "deterministic output");
        Check(RimWorld17PatchOperationsExporter.Digest(vanilla).Length == 64, "digest");
        Check(RimWorld17PatchOperationsExporter.Digest(vanilla) != RimWorld17PatchOperationsExporter.Digest(vanilla + "\n"), "digest exact bytes");
        XmlDocument defs = Parse("<Defs><FactionDef><defName>INH_Faction_Starmound</defName></FactionDef><PawnKindDef><defName>ColonistA</defName><defaultFactionDef>OutlanderCivil</defaultFactionDef></PawnKindDef></Defs>");
        ApplyPatch(vanilla, defs); Check(defs.SelectSingleNode("Defs/PawnKindDef/defaultFactionDef").InnerText == "OutlanderCivil", "world absent");
        ApplyPatch(vanilla, defs, RimWorld17PatchOperationsExporter.WorldModName); Check(defs.SelectSingleNode("Defs/PawnKindDef/defaultFactionDef").InnerText == "INH_Faction_Starmound", "replacement");
        XmlDocument missing = Parse("<Defs><PawnKindDef><defName>ColonistA</defName><defaultFactionDef>OutlanderCivil</defaultFactionDef></PawnKindDef></Defs>");
        ApplyPatch(vanilla, missing, RimWorld17PatchOperationsExporter.WorldModName); Check(missing.SelectSingleNode("Defs/PawnKindDef/defaultFactionDef").InnerText == "OutlanderCivil", "missing target");
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" }; int i = 0;
        foreach (string d in RimWorld17PatchOperationsExporter.SupportedDlcs)
        {
            string xml = RimWorld17PatchOperationsExporter.ExportFactionPatch(maps, d);
            defs = Parse("<Defs><FactionDef><defName>INH_Faction_Starmound</defName></FactionDef><PawnKindDef><defName>Pawn_" + d + "</defName><defaultFactionDef>OutlanderCivil</defaultFactionDef></PawnKindDef></Defs>");
            ApplyPatch(xml, defs, RimWorld17PatchOperationsExporter.WorldModName); Check(defs.SelectSingleNode("Defs/PawnKindDef/defaultFactionDef").InnerText == "OutlanderCivil", "dlc absent");
            ApplyPatch(xml, defs, names[i]); Check(defs.SelectSingleNode("Defs/PawnKindDef/defaultFactionDef").InnerText == "OutlanderCivil", "world absent for dlc");
            ApplyPatch(xml, defs, names[i], RimWorld17PatchOperationsExporter.WorldModName); Check(defs.SelectSingleNode("Defs/PawnKindDef/defaultFactionDef").InnerText == "INH_Faction_Starmound", "dlc present"); i++;
        }
        string tab = RimWorld17PatchOperationsExporter.ExportMainTabPatch(); defs = Parse("<Defs/>");
        ApplyPatch(tab, defs); Check(defs.SelectNodes("Defs/MainButtonDef").Count == 0, "tab gated");
        ApplyPatch(tab, defs, RimWorld17PatchOperationsExporter.WorldModName); ApplyPatch(tab, defs, RimWorld17PatchOperationsExporter.WorldModName);
        Check(defs.SelectNodes("Defs/MainButtonDef").Count == 1, "tab idempotent");
        Check(defs.SelectSingleNode("Defs/MainButtonDef/tabWindowClass").InnerText == "Inheritance.World.RimWorld17MainTabBridge", "tab bridge");
        Reject(delegate { RimWorld17PatchOperationsExporter.ValidateXml("<!DOCTYPE Patch [<!ENTITY x 'a'>]><Patch>&x;</Patch>"); });
        Reject(delegate { RimWorld17PatchOperationsExporter.ValidateXml("<Patch><Operation Class='PatchOperationAdd'><xpath>Defs/Foo[</xpath><value><x/></value></Operation></Patch>"); });
        Reject(delegate { RimWorld17PatchOperationsExporter.ValidateXml("<Patch><Operation Class='PatchOperationAdd'><xpath>count(Defs)</xpath><value><x/></value></Operation></Patch>"); });
        Reject(delegate { RimWorld17PatchOperationsExporter.ValidateXml("<Patch><Operation Class='PatchOperationRemove'><xpath>Defs</xpath></Operation></Patch>"); });
        Reject(delegate { RimWorld17PatchOperationsExporter.ValidateXml("<Patch><Operation Class='PatchOperationAdd'><xpath>Defs</xpath><value><x>Anomaly</x></value></Operation></Patch>"); });
        Reject(delegate { Mapping("bad' or 1=1", null); });
        Reject(delegate { RimWorld17PatchOperationsExporter.ExportFactionPatch(maps, "anomaly"); });
        Reject(delegate { RimWorld17PatchOperationsExporter.ExportFactionPatch(new RimWorld17FactionPatchMapping[] { maps[0], maps[0] }, null); });
        Reject(delegate { new RimWorld17FactionPatchMapping(new FactionReplacementRule("Pirate", ReplacementPolicy.ReplaceWithSixNations, "forge", null), "X", "INH_Faction_Starmound"); });
        sw.Stop(); Console.WriteLine("Batch72A: " + checks + " checks, " + sw.ElapsedMilliseconds + " ms");
        Check(sw.ElapsedMilliseconds < 500, "time budget");
    }
    public static int Main() { try { Run(); return 0; } catch (Exception e) { Console.Error.WriteLine(e); return 1; } }
}
