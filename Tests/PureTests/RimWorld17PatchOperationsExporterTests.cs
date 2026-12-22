using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class RimWorld17PatchOperationsExporterTests
    {
        private static readonly string[] Dlcs = { null, "royalty", "ideology", "biotech", "odyssey" };
        private static readonly string[] Names = { null, "Royalty", "Ideology", "Biotech", "Odyssey" };
        private const string Target = "INH_Faction_Starmound";

        private static RimWorld17FactionPatchMapping Mapping(string pawn, string dlc)
        {
            return new RimWorld17FactionPatchMapping(new FactionReplacementRule("OutlanderCivil", EncounterChannel.Raid,
                ReplacementPolicy.ReplaceWithSixNations, "starmound", dlc), pawn, Target);
        }
        private static XmlDocument Parse(string xml)
        {
            XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.LoadXml(xml); return doc;
        }
        private static string IndependentHash(string text)
        {
            using (SHA256 sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "").ToLowerInvariant();
        }
        private static XmlDocument Defs(string pawn, bool target, string faction)
        {
            XmlDocument doc = Parse("<Defs><PawnKindDef><defName>" + pawn + "</defName><defaultFactionDef>" + faction + "</defaultFactionDef></PawnKindDef></Defs>");
            if (target) { XmlElement e = doc.CreateElement("FactionDef"); e.InnerXml = "<defName>" + Target + "</defName>"; doc.DocumentElement.AppendChild(e); }
            return doc;
        }
        // A small interpreter for the four emitted operations, independent of exporter validation.
        private static void Apply(XmlElement op, XmlDocument defs, HashSet<string> mods)
        {
            string type = op.GetAttribute("Class");
            if (type == "PatchOperationFindMod" || type == "PatchOperationConditional")
            {
                bool match = type == "PatchOperationFindMod" ? mods.Contains(op["mods"]["li"].InnerText) : defs.SelectNodes(op["xpath"].InnerText).Count > 0;
                XmlElement branch = op[match ? "match" : "nomatch"];
                if (branch != null) Apply(branch, defs, mods);
                return;
            }
            PureAssert.IsTrue(type == "PatchOperationAdd" || type == "PatchOperationReplace");
            List<XmlNode> selected = new List<XmlNode>();
            foreach (XmlNode node in defs.SelectNodes(op["xpath"].InnerText)) selected.Add(node);
            foreach (XmlNode node in selected) foreach (XmlNode value in op["value"].ChildNodes)
            {
                XmlNode copy = defs.ImportNode(value, true);
                if (type == "PatchOperationAdd") node.AppendChild(copy); else node.ParentNode.ReplaceChild(copy, node);
            }
        }
        private static void ApplyPatch(string xml, XmlDocument defs, params string[] active)
        {
            HashSet<string> mods = new HashSet<string>(active, StringComparer.Ordinal);
            foreach (XmlElement op in Parse(xml).DocumentElement.ChildNodes) Apply(op, defs, mods);
        }
        private static string Change(string xml, string path, string value)
        {
            XmlDocument doc = Parse(xml); XmlNode node = doc.SelectSingleNode(path);
            PureAssert.IsNotNull(node); node.InnerText = value; return doc.OuterXml;
        }
        private static void CheckGrammar(string xml)
        {
            RimWorld17PatchOperationsExporter.ValidateXml(xml);
            XmlDocument doc = Parse(xml); PureAssert.AreEqual("Patch", doc.DocumentElement.Name);
            foreach (XmlElement op in doc.SelectNodes("//*[@Class]"))
            {
                string cls = op.GetAttribute("Class");
                PureAssert.IsTrue(cls == "PatchOperationFindMod" || cls == "PatchOperationConditional" || cls == "PatchOperationAdd" || cls == "PatchOperationReplace");
                PureAssert.AreEqual(1, op.Attributes.Count);
            }
            XmlDocument defs = Parse("<Defs/>");
            foreach (XmlNode path in doc.SelectNodes("//xpath"))
            {
                PureAssert.IsFalse(String.IsNullOrWhiteSpace(path.InnerText));
                defs.SelectNodes(path.InnerText);
            }
            foreach (string excluded in new string[] { "Anomaly", "HoraxCult", "Entities" })
                PureAssert.AreEqual(-1, xml.IndexOf(excluded, StringComparison.OrdinalIgnoreCase));
        }
        public static void Register(TestSuiteRunner runner)
        {
            List<RimWorld17FactionPatchMapping> maps = new List<RimWorld17FactionPatchMapping>();
            for (int i = 0; i < Dlcs.Length; i++) maps.Add(Mapping("Pawn" + i, Dlcs[i]));
            string tab = RimWorld17PatchOperationsExporter.ExportMainTabPatch();
            runner.Add("72B supported DLCs exact", delegate {
                PureAssert.AreEqual(4, RimWorld17PatchOperationsExporter.SupportedDlcs.Count);
                for (int i = 1; i < Dlcs.Length; i++) PureAssert.AreEqual(Dlcs[i], RimWorld17PatchOperationsExporter.SupportedDlcs[i - 1]);
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<string>)RimWorld17PatchOperationsExporter.SupportedDlcs)[0] = "bad"; });
            });
            runner.Add("72B tab grammar", delegate { CheckGrammar(tab); });
            runner.Add("72B tab fields", delegate {
                XmlDocument doc = Parse(tab); XmlNode value = doc.SelectSingleNode("//value/MainButtonDef");
                PureAssert.AreEqual("INH_SphereDashboard", value["defName"].InnerText);
                PureAssert.AreEqual("Inheritance.World.RimWorld17MainTabBridge", value["tabWindowClass"].InnerText);
                PureAssert.AreEqual("95", value["order"].InnerText); PureAssert.AreEqual("true", value["validWithoutMap"].InnerText);
            });
            runner.Add("72B tab world gate and idempotence", delegate {
                XmlDocument d = Parse("<Defs/>"); ApplyPatch(tab, d); PureAssert.AreEqual(0, d.SelectNodes("/Defs/MainButtonDef").Count);
                ApplyPatch(tab, d, RimWorld17PatchOperationsExporter.WorldModName); ApplyPatch(tab, d, RimWorld17PatchOperationsExporter.WorldModName);
                PureAssert.AreEqual(1, d.SelectNodes("/Defs/MainButtonDef[defName='INH_SphereDashboard']").Count);
            });
            runner.Add("72B tab preserves existing definition", delegate {
                XmlDocument d = Parse("<Defs><MainButtonDef><defName>INH_SphereDashboard</defName><label>existing</label></MainButtonDef></Defs>");
                ApplyPatch(tab, d, RimWorld17PatchOperationsExporter.WorldModName); PureAssert.AreEqual(1, d.SelectNodes("/Defs/MainButtonDef").Count);
                PureAssert.AreEqual("existing", d.SelectSingleNode("/Defs/MainButtonDef/label").InnerText);
            });
            runner.Add("72B tab digest", delegate { PureAssert.AreEqual(IndependentHash(tab), RimWorld17PatchOperationsExporter.Digest(tab)); PureAssert.AreEqual(tab, RimWorld17PatchOperationsExporter.ExportMainTabPatch()); });
            for (int i = 0; i < Dlcs.Length; i++)
            {
                int index = i; string dlc = Dlcs[i]; string pawn = "Pawn" + i;
                string xml = RimWorld17PatchOperationsExporter.ExportFactionPatch(maps, dlc);
                runner.Add("72B document grammar " + i, delegate { CheckGrammar(xml); });
                runner.Add("72B document selection " + i, delegate {
                    XmlDocument d = Parse(xml); PureAssert.AreEqual(1, d.SelectNodes("/Patch/Operation").Count);
                    for (int j = 0; j < Dlcs.Length; j++) PureAssert.AreEqual(j == index, xml.Contains("Pawn" + j));
                    PureAssert.AreEqual(RimWorld17PatchOperationsExporter.WorldModName, d.SelectSingleNode("/Patch/Operation/mods/li").InnerText);
                    PureAssert.AreEqual(index == 0 ? 1 : 2, d.SelectNodes("//*[@Class='PatchOperationFindMod']").Count);
                    if (index > 0) PureAssert.AreEqual(Names[index], d.SelectSingleNode("/Patch/Operation/match/mods/li").InnerText);
                });
                runner.Add("72B document digest " + i, delegate {
                    PureAssert.AreEqual(IndependentHash(xml), RimWorld17PatchOperationsExporter.Digest(xml));
                    PureAssert.AreEqual(64, RimWorld17PatchOperationsExporter.Digest(xml).Length);
                    PureAssert.AreNotEqual(RimWorld17PatchOperationsExporter.Digest(xml), RimWorld17PatchOperationsExporter.Digest(xml + "\n"));
                    List<RimWorld17FactionPatchMapping> reversed = new List<RimWorld17FactionPatchMapping>(maps); reversed.Reverse();
                    PureAssert.AreEqual(xml, RimWorld17PatchOperationsExporter.ExportFactionPatch(reversed, dlc));
                });
                for (int mask = 0; mask < 16; mask++)
                {
                    int flags = mask;
                    runner.Add("72B faction gates " + i + "/" + mask, delegate {
                        bool world = (flags & 1) != 0, dlcActive = (flags & 2) != 0, hasTarget = (flags & 4) != 0, original = (flags & 8) != 0;
                        List<string> active = new List<string>(); if (world) active.Add(RimWorld17PatchOperationsExporter.WorldModName);
                        if (dlcActive && index > 0) active.Add(Names[index]);
                        string faction = original ? "OutlanderCivil" : "OtherFaction";
                        XmlDocument d = Defs(pawn, hasTarget, faction); ApplyPatch(xml, d, active.ToArray());
                        string expected = world && (index == 0 || dlcActive) && hasTarget && original ? Target : faction;
                        PureAssert.AreEqual(expected, d.SelectSingleNode("/Defs/PawnKindDef/defaultFactionDef").InnerText);
                        ApplyPatch(xml, d, active.ToArray()); PureAssert.AreEqual(expected, d.SelectSingleNode("/Defs/PawnKindDef/defaultFactionDef").InnerText);
                    });
                }
            }
            runner.Add("72B sort multiple selected mappings", delegate {
                RimWorld17FactionPatchMapping a = Mapping("Alpha", null), z = Mapping("Zulu", null);
                string forward = RimWorld17PatchOperationsExporter.ExportFactionPatch(new RimWorld17FactionPatchMapping[] { z, a }, null);
                PureAssert.AreEqual(forward, RimWorld17PatchOperationsExporter.ExportFactionPatch(new RimWorld17FactionPatchMapping[] { a, z }, null));
                PureAssert.IsTrue(forward.IndexOf("Alpha", StringComparison.Ordinal) < forward.IndexOf("Zulu", StringComparison.Ordinal)); CheckGrammar(forward);
            });
            runner.Add("72B empty patch", delegate { string xml = RimWorld17PatchOperationsExporter.ExportFactionPatch(new RimWorld17FactionPatchMapping[0], null); CheckGrammar(xml); PureAssert.AreEqual(0, Parse(xml).DocumentElement.ChildNodes.Count); });
            runner.Add("72B swarm target", delegate {
                FactionReplacementRule rule = new FactionReplacementRule("Mechanoid", EncounterChannel.Raid, ReplacementPolicy.ReplaceWithReductionSwarm, null, null);
                string xml = RimWorld17PatchOperationsExporter.ExportFactionPatch(new RimWorld17FactionPatchMapping[] { new RimWorld17FactionPatchMapping(rule, "MechPawn", "INH_ReductionSwarm") }, null);
                CheckGrammar(xml); PureAssert.IsTrue(xml.Contains("INH_ReductionSwarm"));
            });
            string[] invalidPaths = { "[", "Defs/", "Defs//[", "Defs[", "Defs]", "Defs[=1]", "Defs[@]", "Defs[foo=]", "Defs[foo", "Defs///foo", "(", ")", "Defs|", "|Defs", "Defs/@", "Defs::foo", "Defs[1+ ]", "Defs[foo and]", "Defs[foo or]", "Defs[foo='x'", "count(Defs)", "true()", "1+1", "'literal'", " ", "" };
            foreach (string input in invalidPaths)
            {
                string path = input;
                runner.Add("72B reject XPath " + Array.IndexOf(invalidPaths, path), delegate {
                    string bad = Change(tab, "//xpath", path);
                    PureAssert.Throws<FormatException>(delegate { RimWorld17PatchOperationsExporter.ValidateXml(bad); });
                    PureAssert.Throws<FormatException>(delegate { RimWorld17PatchOperationsExporter.Digest(bad); });
                });
            }
            string[] invalidXml = {
                "<Wrong/>", "<Patch bad='1'/>", "<Patch><Bad/></Patch>", "<Patch><!--comment--></Patch>",
                "<Patch><Operation/></Patch>", "<Patch><Operation Class='PatchOperationRemove'/></Patch>",
                "<Patch><Operation Class='PatchOperationAdd' extra='x'><xpath>Defs</xpath><value><x/></value></Operation></Patch>",
                "<Patch><Operation Class='PatchOperationAdd'><value><x/></value></Operation></Patch>",
                "<Patch><Operation Class='PatchOperationAdd'><xpath>Defs</xpath><xpath>Defs</xpath><value><x/></value></Operation></Patch>",
                "<Patch><Operation Class='PatchOperationAdd'><xpath bad='1'>Defs</xpath><value><x/></value></Operation></Patch>",
                "<Patch><Operation Class='PatchOperationAdd'><xpath><x/></xpath><value><x/></value></Operation></Patch>",
                "<Patch><Operation Class='PatchOperationAdd'><xpath>Defs</xpath><value/></Operation></Patch>",
                "<Patch><Operation Class='PatchOperationAdd'><xpath>Defs</xpath><value bad='1'><x/></value></Operation></Patch>",
                "<Patch><Operation Class='PatchOperationAdd'><xpath>Defs</xpath><value>text</value></Operation></Patch>",
                "<Patch><Operation Class='PatchOperationAdd'><xpath>Defs</xpath><value><x/></value><extra/></Operation></Patch>",
                "<Patch><Operation Class='PatchOperationConditional'><xpath>Defs</xpath></Operation></Patch>",
                "<Patch><Operation Class='PatchOperationConditional'><xpath>Defs</xpath><unexpected Class='PatchOperationAdd'><xpath>Defs</xpath><value><x/></value></unexpected></Operation></Patch>",
                "<Patch><Operation Class='PatchOperationFindMod'><mods><li>Royalty</li></mods></Operation></Patch>",
                "<Patch><Operation Class='PatchOperationFindMod'><mods><li>Unknown</li></mods><match Class='PatchOperationAdd'><xpath>Defs</xpath><value><x/></value></match></Operation></Patch>",
                "<Patch><Operation Class='PatchOperationFindMod'><mods><li>Royalty</li><li>Biotech</li></mods><match Class='PatchOperationAdd'><xpath>Defs</xpath><value><x/></value></match></Operation></Patch>",
                "<Patch><Operation Class='PatchOperationFindMod'><mods bad='1'><li>Royalty</li></mods><match Class='PatchOperationAdd'><xpath>Defs</xpath><value><x/></value></match></Operation></Patch>",
                "<Patch><Operation Class='PatchOperationFindMod'><mods><li bad='1'>Royalty</li></mods><match Class='PatchOperationAdd'><xpath>Defs</xpath><value><x/></value></match></Operation></Patch>",
                "<Patch><Operation Class='PatchOperationConditional'><xpath>Defs</xpath><match Class='PatchOperationRemove'/></Operation></Patch>"
            };
            for (int i = 0; i < invalidXml.Length; i++)
            {
                string bad = invalidXml[i]; int id = i;
                runner.Add("72B reject tamper " + id, delegate { PureAssert.Throws<FormatException>(delegate { RimWorld17PatchOperationsExporter.ValidateXml(bad); }); });
            }
            foreach (string excluded in new string[] { "Anomaly", "aNoMaLy", "HoraxCult", "hORAXcULT", "Entities", "eNTITIES" })
            {
                string word = excluded;
                runner.Add("72B reject excluded " + word, delegate {
                    PureAssert.Throws<FormatException>(delegate { RimWorld17PatchOperationsExporter.ValidateXml("<Patch><!--" + word + "--></Patch>"); });
                    PureAssert.Throws<ArgumentException>(delegate { Mapping(word, null); });
                });
            }
            foreach (string encoded in new string[] { "&#65;nomaly", "&#x61;nomaly", "&#72;oraxCult", "&#69;ntities" })
            {
                string word = encoded;
                runner.Add("72B reject encoded exclusion " + word, delegate {
                    string text = "<Patch><Operation Class='PatchOperationAdd'><xpath>Defs</xpath><value><x>" + word + "</x></value></Operation></Patch>";
                    string attr = "<Patch><Operation Class='PatchOperationAdd'><xpath>Defs</xpath><value><x name='" + word + "'/></value></Operation></Patch>";
                    PureAssert.Throws<FormatException>(delegate { RimWorld17PatchOperationsExporter.ValidateXml(text); });
                    PureAssert.Throws<FormatException>(delegate { RimWorld17PatchOperationsExporter.ValidateXml(attr); });
                    PureAssert.Throws<FormatException>(delegate { RimWorld17PatchOperationsExporter.Digest(text); });
                });
            }
            foreach (string badValue in new string[] { "anomaly", "Royalty", "", "royalty ", "unknown" })
            {
                string bad = badValue;
                runner.Add("72B reject DLC " + bad, delegate { PureAssert.Throws<ArgumentException>(delegate { RimWorld17PatchOperationsExporter.ExportFactionPatch(maps, bad); }); });
            }
            foreach (string badValue in new string[] { "", "1Pawn", "bad name", "bad'quote", "bad/path", "bad-dash", "a:b", "x[1]" })
            {
                string bad = badValue;
                runner.Add("72B reject defName " + bad, delegate { PureAssert.Throws<ArgumentException>(delegate { Mapping(bad, null); }); });
            }
            runner.Add("72B reject null XML", delegate { PureAssert.Throws<ArgumentNullException>(delegate { RimWorld17PatchOperationsExporter.ValidateXml(null); }); });
            runner.Add("72B reject malformed XML", delegate { PureAssert.Throws<XmlException>(delegate { RimWorld17PatchOperationsExporter.ValidateXml("<Patch>"); }); });
            runner.Add("72B reject DTD", delegate { PureAssert.Throws<XmlException>(delegate { RimWorld17PatchOperationsExporter.ValidateXml("<!DOCTYPE Patch [<!ENTITY x 'x'>]><Patch>&x;</Patch>"); }); });
            runner.Add("72B reject null mappings", delegate { PureAssert.Throws<ArgumentNullException>(delegate { RimWorld17PatchOperationsExporter.ExportFactionPatch(null, null); }); });
            runner.Add("72B reject null mapping", delegate { PureAssert.Throws<ArgumentException>(delegate { RimWorld17PatchOperationsExporter.ExportFactionPatch(new RimWorld17FactionPatchMapping[] { null }, null); }); });
            runner.Add("72B reject duplicate pawn across DLCs", delegate { PureAssert.Throws<ArgumentException>(delegate { RimWorld17PatchOperationsExporter.ExportFactionPatch(new RimWorld17FactionPatchMapping[] { Mapping("Same", null), Mapping("Same", "royalty") }, null); }); });
            runner.Add("72B reject mismatched culture", delegate { PureAssert.Throws<ArgumentException>(delegate { new RimWorld17FactionPatchMapping(new FactionReplacementRule("Pirate", EncounterChannel.Raid, ReplacementPolicy.ReplaceWithSixNations, "forge", null), "Pawn", Target); }); });
            runner.Add("72B reject unsupported policy", delegate { PureAssert.Throws<ArgumentException>(delegate { new RimWorld17FactionPatchMapping(new FactionReplacementRule("Pirate", EncounterChannel.Raid, ReplacementPolicy.Suppress, null, null), "Pawn", Target); }); });
            runner.Add("72B accept valid DLC MayRequire on Operation and reject invalid MayRequire", delegate {
                RimWorld17PatchOperationsExporter.ValidateXml("<Patch><Operation Class=\"PatchOperationAdd\" MayRequire=\"Ludeon.RimWorld.Ideology\"><xpath>Defs</xpath><value><x/></value></Operation></Patch>");
                PureAssert.Throws<FormatException>(delegate { RimWorld17PatchOperationsExporter.ValidateXml("<Patch><Operation Class=\"PatchOperationAdd\" MayRequire=\"Ludeon.RimWorld.Anomaly\"><xpath>Defs</xpath><value><x/></value></Operation></Patch>"); });
                PureAssert.Throws<FormatException>(delegate { RimWorld17PatchOperationsExporter.ValidateXml("<Patch><Operation Class=\"PatchOperationAdd\" MayRequire=\"unknown.mod\"><xpath>Defs</xpath><value><x/></value></Operation></Patch>"); });
            });
        }
    }
}
