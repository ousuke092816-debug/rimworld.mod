using System;
using System.Collections.Generic;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class RimWorld17DefCrossReferenceValidatorTests
    {
        private static IDictionary<string, string> Pack(string path, string xml)
        {
            return new Dictionary<string, string> { { path, xml } };
        }

        private static string Def(string type, string name, string body)
        {
            return "<" + type + "><defName>" + name + "</defName>" + body + "</" + type + ">";
        }

        private static string Wrap(string content) { return "<Defs>" + content + "</Defs>"; }

        private static XmlCrossRefAuditReport Audit(string xml)
        {
            return RimWorld17DefCrossReferenceValidator.Audit(Pack("Pack/Defs/Things.xml", xml));
        }

        private static void Valid(IDictionary<string, string> documents)
        {
            XmlCrossRefAuditReport report = RimWorld17DefCrossReferenceValidator.Audit(documents);
            if (!report.IsValid || report.Errors.Count != 0)
                throw new Exception("Unexpected diagnostic: " + (report.Errors.Count == 0 ? "invalid" : report.Errors[0].Code + " " + report.Errors[0].Detail));
            PureAssert.AreEqual(64, report.Sha256Digest.Length);
        }

        private static void Error(XmlCrossRefAuditReport report, string code, string path, string type, string name, string detail)
        {
            PureAssert.IsFalse(report.IsValid);
            foreach (XmlCrossRefError error in report.Errors)
            {
                if (error.Code == code && (path == null || error.Path == path) &&
                    (type == null || error.DefType == type) && (name == null || error.DefName == name) &&
                    (detail == null || error.Detail == detail)) return;
            }
            throw new Exception("Missing diagnostic " + code + " for " + type + "/" + name + ": " + detail);
        }

        private static IDictionary<string, string> FullPack(string culture, string dlc)
        {
            string id = "INH_" + culture;
            return new Dictionary<string, string> {
                { "Pack/Defs/01_Bases.xml", Wrap(
                    "<ThingDef Name='" + id + "_Base' Abstract='True' ParentName='BuildingBase'><graphicData><texPath>Things/" + culture + "</texPath></graphicData></ThingDef>" +
                    "<GeneDef Name='" + id + "_GeneBase' Abstract='True' MayRequire='Ludeon.RimWorld.Biotech'><displayCategory>" + id + "_Category</displayCategory><iconPath>UI/Genes/" + culture + "</iconPath></GeneDef>" +
                    "<PawnKindDef Name='" + id + "_PawnBase' Abstract='True'><lifeStages><li><bodyGraphicData><texPath>Things/Pawn</texPath></bodyGraphicData></li></lifeStages></PawnKindDef>") },
                { "Pack/Defs/02_Content.xml", Wrap(
                    "<ThingDef ParentName='" + id + "_Base'><defName>" + id + "_Building</defName></ThingDef>" +
                    "<GeneDef ParentName='" + id + "_GeneBase' MayRequire='Ludeon.RimWorld.Biotech'><defName>" + id + "_Gene</defName></GeneDef>" +
                    "<PawnKindDef ParentName='" + id + "_PawnBase'><defName>" + id + "_Pawn</defName></PawnKindDef>" +
                    "<ResearchProjectDef MayRequire='Ludeon.RimWorld." + dlc + "'><defName>" + id + "_Project</defName><prerequisites><li>" + id + "_Prerequisite</li><li>Electricity</li></prerequisites></ResearchProjectDef>") },
                { "Pack/Defs/03_References.xml", Wrap("<GeneCategoryDef MayRequire='Ludeon.RimWorld.Biotech'><defName>" + id + "_Category</defName></GeneCategoryDef>" + Def("ResearchProjectDef", id + "_Prerequisite", "")) },
                { "Pack/Languages/Japanese/Keyed/Names.xml", "<LanguageData><INH_Name>継承圏</INH_Name></LanguageData>" }
            };
        }

        public static void Register(TestSuiteRunner runner)
        {
            string[] cultures = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
            string[] dlcs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
            foreach (string cultureValue in cultures) foreach (string dlcValue in dlcs)
            {
                string culture = cultureValue, dlc = dlcValue;
                runner.Add("107B valid multi-file " + culture + " " + dlc, delegate { Valid(FullPack(culture, dlc)); });
            }

            string[] invalidNames = { "a-b", "-a", "a-", "a.b", "a/b", "a:b", "a b", "a&#x9;b", "a&#xA;b", "a&amp;b", "a+b", "a@b", "a#b", "a$b", "a%b", "a!b", "a?b", "a(b)", "a[b]", "日本語", "", " leading", "trailing " };
            foreach (string value in invalidNames)
            {
                string name = value;
                runner.Add("107B invalid defName " + name, delegate {
                    Error(Audit(Wrap(Def("ThingDef", name, ""))), "INVALID_DEFNAME", "Pack/Defs/Things.xml", "ThingDef", null, null);
                });
            }
            foreach (string value in new string[] { "A", "a", "0", "_", "INH_ABC_123", "A0_z" })
            {
                string name = value;
                runner.Add("107B valid defName " + name, delegate { Valid(Pack("Defs/a.xml", Wrap(Def("ThingDef", name, "")))); });
            }
            runner.Add("107B missing defName", delegate { Error(Audit(Wrap("<ThingDef/>")), "INVALID_DEFNAME", null, "ThingDef", "", ""); });
            runner.Add("107B multiple defNames", delegate { Error(Audit(Wrap("<ThingDef><defName>A</defName><defName>B</defName></ThingDef>")), "INVALID_DEFNAME", null, "ThingDef", "A", "A"); });
            foreach (string flagValue in new string[] { "True", "true", "TRUE" })
            {
                string flag = flagValue;
                runner.Add("107B abstract with defName " + flag, delegate {
                    Error(Audit(Wrap("<ThingDef Name='Base' Abstract='" + flag + "'><defName>Bad</defName></ThingDef>")), "ABSTRACT_DEFNAME", null, "ThingDef", "Bad", "Bad");
                });
            }

            foreach (string parentValue in new string[] { "BaseHuman", "FestivalBase", "Settlement", "FactionBase" })
            foreach (string typeValue in new string[] { "ThingDef", "FactionDef", "WorldObjectDef", "PreceptDef" })
            {
                string parent = parentValue, type = typeValue;
                runner.Add("107B invalid parent " + type + " " + parent, delegate {
                    Error(Audit(Wrap("<" + type + " ParentName='" + parent + "'><defName>Child</defName></" + type + ">")), "UNKNOWN_PARENT", null, type, "Child", parent);
                });
            }
            foreach (string parentValue in new string[] { "BuildingBase", "BasePawn", "ResourceBase", "ApparelMakeableBase", "BaseMeleeWeapon_Sharp_Quality", "BaseHumanMakeableGun" })
            {
                string parent = parentValue;
                runner.Add("107B known parent " + parent, delegate { Valid(Pack("Defs/a.xml", Wrap("<ThingDef ParentName='" + parent + "'><defName>Child</defName></ThingDef>"))); });
            }
            runner.Add("107B parent must match type", delegate {
                Error(Audit(Wrap("<ThingDef Name='Base' Abstract='True'/><FactionDef ParentName='Base'><defName>Child</defName></FactionDef>")), "UNKNOWN_PARENT", null, "FactionDef", "Child", "Base");
            });
            runner.Add("107B duplicate abstract names", delegate {
                Error(Audit(Wrap("<ThingDef Name='Base' Abstract='True'/><ThingDef Name='Base' Abstract='True'/>")), "DUPLICATE_ABSTRACT_NAME", null, "ThingDef", "", "Base");
            });
            runner.Add("107B parent cycle", delegate {
                Error(Audit(Wrap("<ThingDef Name='A' Abstract='True' ParentName='B'/><ThingDef Name='B' Abstract='True' ParentName='A'/><ThingDef ParentName='A'><defName>Child</defName></ThingDef>")), "PARENT_CYCLE", null, "ThingDef", "Child", null);
            });

            foreach (string categoryValue in new string[] { "Unknown", "INH_Missing", "archite", "Missing_01", "Missing_02", "Missing_03" })
            {
                string category = categoryValue;
                runner.Add("107B missing gene category " + category, delegate {
                    Error(Audit(Wrap(Def("GeneDef", "Gene", "<displayCategory>" + category + "</displayCategory><iconPath>UI/Gene</iconPath>"))), "UNKNOWN_GENE_CATEGORY", null, "GeneDef", "Gene", category);
                });
            }
            foreach (string categoryValue in new string[] { "Archite", "Ability", "Hemogen", "Healing", "Psychic", "Beauty", "Movement", "Mood", "Temperature", "ResistanceAndWeakness", "Violence", "Sleep", "Pain", "Cosmetic_Body", "Aptitudes", "Drugs", "Reproduction" })
            {
                string category = categoryValue;
                runner.Add("107B vanilla gene category " + category, delegate {
                    Valid(Pack("Defs/a.xml", Wrap(Def("GeneDef", "Gene", "<displayCategory>" + category + "</displayCategory><iconPath>UI/Gene</iconPath>"))));
                });
            }
            foreach (string iconValue in new string[] { "", "<iconPath/>", "<iconPath> </iconPath>", "<iconPath>&#x9;</iconPath>" })
            {
                string icon = iconValue;
                runner.Add("107B missing gene icon " + icon, delegate {
                    Error(Audit(Wrap(Def("GeneDef", "Gene", icon))), "MISSING_ICON_PATH", null, "GeneDef", "Gene", "iconPath");
                });
            }
            foreach (string stagesValue in new string[] { "", "<lifeStages/>", "<lifeStages> </lifeStages>", "<lifeStages><other/></lifeStages>" })
            {
                string stages = stagesValue;
                runner.Add("107B missing life stages " + stages, delegate {
                    Error(Audit(Wrap(Def("PawnKindDef", "Pawn", stages))), "MISSING_LIFE_STAGES", null, "PawnKindDef", "Pawn", "lifeStages");
                });
            }
            runner.Add("107B inherited gene category missing", delegate {
                Error(Audit(Wrap("<GeneDef Name='Base' Abstract='True'><displayCategory>Missing</displayCategory><iconPath>UI/Gene</iconPath></GeneDef><GeneDef ParentName='Base'><defName>Gene</defName></GeneDef>")), "UNKNOWN_GENE_CATEGORY", null, "GeneDef", "Gene", "Missing");
            });
            runner.Add("107B child overrides inherited gene icon", delegate {
                Error(Audit(Wrap("<GeneDef Name='Base' Abstract='True'><iconPath>UI/Gene</iconPath></GeneDef><GeneDef ParentName='Base'><defName>Gene</defName><iconPath/></GeneDef>")), "MISSING_ICON_PATH", null, "GeneDef", "Gene", "iconPath");
            });
            runner.Add("107B child overrides inherited life stages", delegate {
                Error(Audit(Wrap("<PawnKindDef Name='Base' Abstract='True'><lifeStages><li/></lifeStages></PawnKindDef><PawnKindDef ParentName='Base'><defName>Pawn</defName><lifeStages/></PawnKindDef>")), "MISSING_LIFE_STAGES", null, "PawnKindDef", "Pawn", "lifeStages");
            });

            foreach (string pathValue in new string[] { "Defs/a.xml", "Pack/Defs/a.xml", "Pack\\Defs\\Sub\\a.xml", "pack/defs/a.xml" })
            {
                string path = pathValue;
                runner.Add("107B invalid root under " + path, delegate {
                    Error(RimWorld17DefCrossReferenceValidator.Audit(Pack(path, "<LanguageData/>")), "INVALID_ROOT", path, "", "", "LanguageData");
                });
            }
            runner.Add("107B non Defs root outside Defs", delegate { Valid(Pack("Languages/Japanese/Keyed/a.xml", "<LanguageData><key>value</key></LanguageData>")); });
            runner.Add("107B namespaced root", delegate { Error(Audit("<Defs xmlns='urn:test'/>"), "INVALID_ROOT", null, "", "", "Defs"); });
            runner.Add("107B namespaced def", delegate { Error(Audit("<Defs><x:ThingDef xmlns:x='urn:test'><defName>A</defName></x:ThingDef></Defs>"), "UNSUPPORTED_NAMESPACE", null, "x:ThingDef", null, "urn:test"); });

            foreach (string tokenValue in new string[] { "Anomaly", "anomaly", "Ludeon.RimWorld.Anomaly", "CreepJoiner", "EntityHolder", "Monolith", "VoidMonolith", "AnomalyResearch", "KnowledgeCategoryDef", "Shambler", "Fleshbeast", "Gorehulk", "Sightstealer", "Noctol", "Devourer" })
            foreach (string locationValue in new string[] { "attribute", "text", "element" })
            {
                string token = tokenValue, location = locationValue;
                runner.Add("107B excluded reference " + token + " " + location, delegate {
                    string content = location == "attribute" ? "<ThingDef MayRequire='" + token + "'><defName>Safe</defName></ThingDef>" :
                        location == "text" ? Def("ThingDef", "Safe", "<description>" + token + "</description>") : "<" + token + "><defName>Safe</defName></" + token + ">";
                    Error(Audit(Wrap(content)), "ANOMALY_REFERENCE", "Pack/Defs/Things.xml", "", "", null);
                });
            }
            foreach (string dlcValue in dlcs)
            {
                string dlc = dlcValue;
                runner.Add("107B allowed DLC " + dlc, delegate { Valid(Pack("Defs/a.xml", Wrap("<ThingDef MayRequire='Ludeon.RimWorld." + dlc + "'><defName>Safe</defName></ThingDef>"))); });
            }

            foreach (string typeValue in new string[] { "ThingDef", "FactionDef", "ResearchProjectDef", "GeneCategoryDef", "WorldObjectDef", "RecipeDef" })
            {
                string type = typeValue;
                runner.Add("107B duplicate across files " + type, delegate {
                    IDictionary<string, string> docs = new Dictionary<string, string> { { "Defs/a.xml", Wrap(Def(type, "Same", "")) }, { "Defs/b.xml", Wrap(Def(type, "Same", "")) } };
                    Error(RimWorld17DefCrossReferenceValidator.Audit(docs), "DUPLICATE_DEFNAME", "Defs/b.xml", type, "Same", "Same");
                });
            }
            runner.Add("107B same name different types", delegate { Valid(Pack("Defs/a.xml", Wrap(Def("ThingDef", "Same", "") + Def("FactionDef", "Same", "")))); });
            foreach (string dtdValue in new string[] {
                "<!DOCTYPE Defs><Defs/>",
                "<!DOCTYPE Defs [<!ENTITY x 'value'>]><Defs>&x;</Defs>",
                "<!DOCTYPE Defs SYSTEM 'file:///nonexistent'><Defs/>",
                "<!DOCTYPE Defs [<!ENTITY x SYSTEM 'file:///nonexistent'>]><Defs>&x;</Defs>",
                "<!DOCTYPE Defs [<!ENTITY % x SYSTEM 'file:///nonexistent'>%x;]><Defs/>" })
            {
                string dtd = dtdValue;
                runner.Add("107B reject DTD " + dtd, delegate { Error(Audit(dtd), "INVALID_XML", "Pack/Defs/Things.xml", "", "", null); });
            }
            foreach (string invalidValue in new string[] { "", "<Defs>", "<Defs><ThingDef></Defs>", "<Defs/><Defs/>", "<Defs>&undefined;</Defs>" })
            {
                string invalid = invalidValue;
                runner.Add("107B malformed XML " + invalid, delegate { Error(Audit(invalid), "INVALID_XML", null, "", "", null); });
            }
            runner.Add("107B null XML", delegate { Error(RimWorld17DefCrossReferenceValidator.Audit(Pack("Defs/a.xml", null)), "INVALID_XML", "Defs/a.xml", "", "", "0:0"); });
            runner.Add("107B null documents", delegate { PureAssert.Throws<ArgumentNullException>(delegate { RimWorld17DefCrossReferenceValidator.Audit(null); }); });
            runner.Add("107B missing research", delegate {
                Error(Audit(Wrap(Def("ResearchProjectDef", "Project", "<prerequisites><li>Missing</li></prerequisites>"))), "UNKNOWN_RESEARCH", null, "ResearchProjectDef", "Project", "Missing");
            });
            runner.Add("107B empty nested icon", delegate { Error(Audit(Wrap(Def("ThingDef", "Thing", "<nested><iconPath/></nested>"))), "EMPTY_ICON_PATH", null, "ThingDef", "Thing", "iconPath"); });
            runner.Add("107B missing texture", delegate { Error(Audit(Wrap(Def("ThingDef", "Thing", "<graphicData/>"))), "MISSING_TEX_PATH", null, "ThingDef", "Thing", "graphicData/texPath"); });
            runner.Add("107B digest deterministic across document order", delegate {
                IDictionary<string, string> first = FullPack("Forge", "Royalty");
                IDictionary<string, string> second = new Dictionary<string, string>();
                List<string> keys = new List<string>(first.Keys); keys.Sort(StringComparer.Ordinal); keys.Reverse();
                foreach (string key in keys) second.Add(key, first[key]);
                PureAssert.AreEqual(RimWorld17DefCrossReferenceValidator.Audit(first).Sha256Digest, RimWorld17DefCrossReferenceValidator.Audit(second).Sha256Digest);
            });
            runner.Add("107B digest changes with document content", delegate {
                PureAssert.AreNotEqual(Audit(Wrap(Def("ThingDef", "One", ""))).Sha256Digest, Audit(Wrap(Def("ThingDef", "Two", ""))).Sha256Digest);
            });
        }
    }
}
