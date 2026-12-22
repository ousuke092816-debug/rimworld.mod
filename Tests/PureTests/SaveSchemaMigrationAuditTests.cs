using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class SaveSchemaMigrationAuditTests
    {
        static readonly string[] BaseTables = { "entities", "reservations", "operations", "pawnCustody", "rationDebits", "colonyState", "worldState" };
        static SaveSchemaDescriptor Schema(int core, int colony, int world)
        {
            var d = new SaveSchemaDescriptor { CoreVersion = core, ColonyVersion = colony, WorldVersion = world, RimWorldVersion = "1.7.5033", EntityCounter = 7, OperationCounter = 6, ProofCounter = 5 };
            d.ActiveModPackageIds.Add("ludeon.rimworld");
            foreach (string name in BaseTables) d.KnownTables.Add(name, 0);
            if (core >= 8) d.KnownTables.Add("supplyIntents", 0);
            if (core >= 9) d.KnownTables.Add("supplyTransfers", 0);
            if (core >= 10) d.KnownTables.Add("deliveryProofs", 0);
            if (colony >= 2) d.KnownTables.Add("colonyV2", 0);
            if (world >= 2) d.KnownTables.Add("worldV2", 0);
            Seal(d); return d;
        }
        static void Seal(SaveSchemaDescriptor d) { d.HeaderDigest = d.ComputeHeaderDigest(); }
        static SaveMigrationAuditReceipt Audit(SaveSchemaDescriptor d, int c, int l, int w) { return new SaveSchemaMigrationAuditor().EvaluateMigration(d, c, l, w); }
        static void Decision(SaveSchemaDescriptor d, int c, int l, int w, MigrationDecisionKind expected)
        {
            var r = Audit(d, c, l, w); PureAssert.AreEqual(expected, r.Decision);
            PureAssert.IsTrue(r.ReceiptDigest.Length == 64);
            if (expected.ToString().StartsWith("Rejected")) { PureAssert.AreEqual(1, r.Violations.Count); PureAssert.IsFalse(r.PreservedCountersVerified); }
        }
        static string Xml() { return SaveMigrationReceiptXmlCodec.ExportXml(Audit(Schema(7, 1, 1), 10, 2, 2)); }
        static void RejectXml(string xml) { PureAssert.Throws<Exception>(delegate { SaveMigrationReceiptXmlCodec.ImportXml(xml); }); }
        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string n, Action a) { runner.Add("migration-audit/" + n, a); };
            for (int core = 7; core <= 10; core++) for (int colony = 1; colony <= 2; colony++) for (int world = 1; world <= 2; world++)
            {
                int c = core, l = colony, w = world;
                add("no-change-" + c + "-" + l + "-" + w, delegate { var r = Audit(Schema(c,l,w),c,l,w); PureAssert.AreEqual(MigrationDecisionKind.AcceptedNoChange,r.Decision); PureAssert.IsTrue(r.PreservedCountersVerified); PureAssert.AreEqual(0,r.MigrationSteps.Count); PureAssert.AreEqual(0,r.AddedEmptyTables.Count); });
                add("roundtrip-" + c + "-" + l + "-" + w, delegate { var r = Audit(Schema(c,l,w),10,2,2); string xml = SaveMigrationReceiptXmlCodec.ExportXml(r); var decoded = SaveMigrationReceiptXmlCodec.ImportXml(xml); PureAssert.AreEqual(xml,SaveMigrationReceiptXmlCodec.ExportXml(decoded)); PureAssert.AreEqual(r.ReceiptDigest,decoded.ReceiptDigest); });
            }
            for (int from = 7; from <= 10; from++) for (int to = from + 1; to <= 10; to++)
            {
                int f = from, t = to;
                add("core-upgrade-" + f + "-" + t, delegate { var d = Schema(f,1,1); d.KnownTables["entities"] = 3; d.KnownTables["operations"] = 4; Seal(d); var r = Audit(d,t,1,1); PureAssert.AreEqual(MigrationDecisionKind.AcceptedCleanUpgrade,r.Decision); PureAssert.AreEqual(t-f,r.MigrationSteps.Count); PureAssert.AreEqual(t-f,r.AddedEmptyTables.Count); PureAssert.AreEqual(7L,r.TargetSchema.EntityCounter); PureAssert.AreEqual(6L,r.TargetSchema.OperationCounter); PureAssert.AreEqual(5L,r.TargetSchema.ProofCounter); PureAssert.AreEqual(3,r.TargetSchema.KnownTables["entities"]); PureAssert.AreEqual(r.TargetSchema.ComputeHeaderDigest(),r.TargetSchema.HeaderDigest); });
            }
            add("sequential-chain", delegate { var d=Schema(7,1,1); for(int v=8;v<=10;v++) { var r=Audit(d,v,1,1); PureAssert.AreEqual(MigrationDecisionKind.AcceptedCleanUpgrade,r.Decision); PureAssert.AreEqual(1,r.AddedEmptyTables.Count); d=r.TargetSchema; } PureAssert.AreEqual(10,d.CoreVersion); PureAssert.IsTrue(d.KnownTables.ContainsKey("deliveryProofs")); });
            add("all-steps-order",delegate { var r=Audit(Schema(7,1,1),10,2,2); PureAssert.AreEqual("supplyIntents,supplyTransfers,deliveryProofs,colonyV2,worldV2",String.Join(",",r.AddedEmptyTables.ToArray())); PureAssert.AreEqual(5,r.MigrationSteps.Count); });
            add("existing-empty-future-table",delegate { var d=Schema(7,1,1); d.KnownTables.Add("supplyIntents",0); Seal(d); var r=Audit(d,8,1,1); PureAssert.AreEqual(MigrationDecisionKind.AcceptedCleanUpgrade,r.Decision); PureAssert.AreEqual(0,r.AddedEmptyTables.Count); PureAssert.AreEqual(1,r.MigrationSteps.Count); });
            for(int axis=0;axis<3;axis++) { int a=axis; add("downgrade-"+a,delegate { var d=Schema(10,2,2); Decision(d,a==0?9:10,a==1?1:2,a==2?1:2,MigrationDecisionKind.RejectedSilentDowngrade); }); }
            string[] future={"supplyIntents","supplyTransfers","deliveryProofs","colonyV2","worldV2"};
            for(int i=0;i<future.Length;i++) { string name=future[i]; add("contamination-"+name,delegate { var d=Schema(7,1,1); d.KnownTables.Add(name,1); Seal(d); Decision(d,10,2,2,MigrationDecisionKind.RejectedForwardContamination); }); add("empty-future-"+name,delegate { var d=Schema(7,1,1); d.KnownTables.Add(name,0); Seal(d); Decision(d,10,2,2,MigrationDecisionKind.AcceptedCleanUpgrade); }); }
            string[] anomaly={"ludeon.rimworld.anomaly","LUDEON.RIMWORLD.ANOMALY","  Ludeon.RimWorld.Anomaly  "};
            foreach(string value in anomaly) { string id=value; add("anomaly-"+id,delegate { var d=Schema(7,1,1); d.ActiveModPackageIds.Add(id); Seal(d); Decision(d,10,1,1,MigrationDecisionKind.RejectedAnomalyPresent); }); }
            add("anomaly-similar-allowed",delegate { var d=Schema(7,1,1); d.ActiveModPackageIds.Add("example.anomaly"); Seal(d); Decision(d,7,1,1,MigrationDecisionKind.AcceptedNoChange); });
            for(int axis=0;axis<3;axis++) { int a=axis; add("negative-counter-"+a,delegate { var d=Schema(10,1,1); if(a==0)d.EntityCounter=-1; if(a==1)d.OperationCounter=-1; if(a==2)d.ProofCounter=-1; Seal(d); Decision(d,10,1,1,MigrationDecisionKind.RejectedCounterRegression); }); add("counter-below-rows-"+a,delegate { var d=Schema(10,1,1); if(a==0)d.KnownTables["entities"]=8; if(a==1)d.KnownTables["operations"]=7; if(a==2)d.KnownTables["deliveryProofs"]=6; Seal(d); Decision(d,10,1,1,MigrationDecisionKind.RejectedCounterRegression); }); add("counter-equals-rows-"+a,delegate { var d=Schema(10,1,1); if(a==0)d.KnownTables["entities"]=7; if(a==1)d.KnownTables["operations"]=6; if(a==2)d.KnownTables["deliveryProofs"]=5; Seal(d); Decision(d,10,1,1,MigrationDecisionKind.AcceptedNoChange); }); }
            for(int core=7;core<=10;core++) { int c=core; var names=new List<string>(Schema(c,2,2).KnownTables.Keys); foreach(string item in names) { string name=item; add("required-"+c+"-"+name,delegate { var d=Schema(c,2,2); d.KnownTables.Remove(name); Seal(d); Decision(d,c,2,2,MigrationDecisionKind.RejectedMissingRequiredTable); }); } }
            for(int axis=0;axis<6;axis++) for(int side=0;side<2;side++) { int a=axis, s=side; add("unsupported-"+a+"-"+s,delegate { var d=Schema(8,1,1); int c=8,l=1,w=1; if(a==0)d.CoreVersion=s==0?6:11; if(a==1)d.ColonyVersion=s==0?0:3; if(a==2)d.WorldVersion=s==0?0:3; if(a==3)c=s==0?6:11; if(a==4)l=s==0?0:3; if(a==5)w=s==0?0:3; Seal(d); Decision(d,c,l,w,MigrationDecisionKind.RejectedUnsupportedVersion); }); }
            add("unsupported-game",delegate { var d=Schema(7,1,1); d.RimWorldVersion=" "; Seal(d); Decision(d,7,1,1,MigrationDecisionKind.RejectedUnsupportedVersion); });
            add("unknown-table",delegate { var d=Schema(7,1,1); d.KnownTables.Add("unknown",0); Seal(d); Decision(d,7,1,1,MigrationDecisionKind.RejectedUnsupportedVersion); });
            add("negative-rows",delegate { var d=Schema(7,1,1); d.KnownTables["entities"]=-1; Seal(d); Decision(d,7,1,1,MigrationDecisionKind.RejectedUnsupportedVersion); });
            add("digest-tampered",delegate { var d=Schema(7,1,1); d.EntityCounter++; Decision(d,7,1,1,MigrationDecisionKind.RejectedTamperedDigest); });
            add("digest-deterministic-and-sensitive",delegate { var a=Schema(7,1,1); var b=Schema(7,1,1); PureAssert.AreEqual(a.HeaderDigest,b.HeaderDigest); PureAssert.AreEqual(Audit(a,10,2,2).ReceiptDigest,Audit(b,10,2,2).ReceiptDigest); b.EntityCounter++; Seal(b); PureAssert.AreNotEqual(a.HeaderDigest,b.HeaderDigest); PureAssert.AreNotEqual(Audit(a,10,2,2).ReceiptDigest,Audit(b,10,2,2).ReceiptDigest); foreach(char ch in a.HeaderDigest) PureAssert.IsTrue((ch>='0'&&ch<='9')||(ch>='a'&&ch<='f')); });
            add("table-order-deterministic",delegate { var a=Schema(7,1,1); var b=Schema(7,1,1); var keys=new List<string>(b.KnownTables.Keys); keys.Reverse(); b.KnownTables.Clear(); foreach(string key in keys)b.KnownTables.Add(key,0); Seal(b); PureAssert.AreEqual(a.HeaderDigest,b.HeaderDigest); PureAssert.AreEqual(Audit(a,10,2,2).ReceiptDigest,Audit(b,10,2,2).ReceiptDigest); });
            add("source-copy-isolated",delegate { var d=Schema(7,1,1); var r=Audit(d,10,2,2); d.KnownTables["entities"]=5; d.ActiveModPackageIds.Add("later"); PureAssert.AreEqual(0,r.SourceSchema.KnownTables["entities"]); PureAssert.AreEqual(1,r.TargetSchema.ActiveModPackageIds.Count); });
            add("xml-dtd",delegate { RejectXml("<!DOCTYPE migrationReceipt [<!ENTITY x 'x'>]><migrationReceipt>&x;</migrationReceipt>"); });
            add("xml-null",delegate { PureAssert.Throws<ArgumentNullException>(delegate { SaveMigrationReceiptXmlCodec.ImportXml(null); }); });
            add("xml-export-null",delegate { PureAssert.Throws<ArgumentException>(delegate { SaveMigrationReceiptXmlCodec.ExportXml(null); }); });
            Action<XmlDocument>[] edits = {
                d=>d.DocumentElement.SetAttribute("extra","x"),
                d=>d.DocumentElement.SetAttribute("format","2"),
                d=>d.DocumentElement.SetAttribute("decision","AcceptedNoChange"),
                d=>d.DocumentElement.SetAttribute("preservedCountersVerified","false"),
                d=>d.DocumentElement.SetAttribute("digest",new string('0',64)),
                d=>d.DocumentElement.RemoveAttribute("digest"),
                d=>d.DocumentElement.AppendChild(d.CreateElement("extra")),
                d=>d.DocumentElement.AppendChild(d.DocumentElement["source"].CloneNode(true)),
                d=>d.DocumentElement.RemoveChild(d.DocumentElement["steps"]),
                d=>d.DocumentElement["source"].SetAttribute("core","8"),
                d=>d.DocumentElement["source"].SetAttribute("colony","2"),
                d=>d.DocumentElement["source"].SetAttribute("world","2"),
                d=>d.DocumentElement["source"].SetAttribute("game","other"),
                d=>d.DocumentElement["source"].SetAttribute("entityCounter","8"),
                d=>d.DocumentElement["source"].SetAttribute("operationCounter","7"),
                d=>d.DocumentElement["source"].SetAttribute("proofCounter","6"),
                d=>d.DocumentElement["source"].SetAttribute("headerDigest","bad"),
                d=>d.DocumentElement["target"].SetAttribute("core","9"),
                d=>d.DocumentElement["target"].SetAttribute("entityCounter","9"),
                d=>d.DocumentElement["target"].SetAttribute("headerDigest","bad"),
                d=>d.DocumentElement["source"]["mods"].FirstChild.Attributes["id"].Value="other",
                d=>d.DocumentElement["source"]["tables"].FirstChild.Attributes["count"].Value="1",
                d=>d.DocumentElement["source"]["tables"].FirstChild.Attributes["name"].Value="unknown",
                d=>d.DocumentElement["source"].RemoveChild(d.DocumentElement["source"]["mods"]),
                d=>d.DocumentElement["source"]["tables"].AppendChild(d.DocumentElement["source"]["tables"].FirstChild.CloneNode(true)),
                d=>d.DocumentElement["added"].FirstChild.Attributes["value"].Value="wrong",
                d=>d.DocumentElement["steps"].FirstChild.Attributes["value"].Value="wrong",
                d=>d.DocumentElement["violations"].AppendChild(d.CreateElement("item")),
                d=>d.DocumentElement["source"].SetAttribute("core","07"),
                d=>d.DocumentElement["source"].SetAttribute("core","999999999999999999999"),
                d=>d.DocumentElement["target"].SetAttribute("extra","x")
            };
            for(int i=0;i<edits.Length;i++) { int j=i; add("xml-tamper-"+j,delegate { var d=new XmlDocument(); d.LoadXml(Xml()); edits[j](d); RejectXml(d.OuterXml); }); }
            add("xml-whitespace-noncanonical",delegate { RejectXml(" "+Xml()); });
            add("xml-declaration-noncanonical",delegate { RejectXml("<?xml version=\"1.0\"?>"+Xml()); });
            add("xml-export-mutated",delegate { var r=Audit(Schema(7,1,1),10,2,2); r.MigrationSteps.Clear(); PureAssert.Throws<InvalidOperationException>(delegate { SaveMigrationReceiptXmlCodec.ExportXml(r); }); });
        }
    }
}
