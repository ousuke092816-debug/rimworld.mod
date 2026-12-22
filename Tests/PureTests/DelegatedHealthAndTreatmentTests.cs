using System;
using System.Xml;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class DelegatedHealthAndTreatmentTests
    {
        private static DelegatedHealthAndTreatmentModel Model()
        { return new DelegatedHealthAndTreatmentModel("resident", 0, DelegatedStarvationStage.Fed, 0.8m, 0.6m, 0.2m); }
        private static DelegatedHealthAndTreatmentModel Prepared(DelegatedHealthCondition condition, bool facility)
        {
            DelegatedHealthAndTreatmentModel m = Model();
            m.RegisterMedicine("stock", "stack", 2, 1);
            m.PrepareTreatment("treat", "medic", "stack", facility, 2, 3, condition, 0.3m);
            return m;
        }
        private static void Apply(DelegatedHealthAndTreatmentModel m, Action persist, Action consume, Action heal)
        { m.ApplyTreatment("treat", 5, "medic", "stack", true, persist, consume, heal); }
        private static void Nothing() { }
        private static void RoundTrip(DelegatedHealthAndTreatmentModel m)
        {
            string xml = DelegatedHealthAndTreatmentXmlCodec.Serialize(m);
            DelegatedHealthAndTreatmentModel copy = DelegatedHealthAndTreatmentXmlCodec.Deserialize(xml);
            PureAssert.AreEqual(xml, DelegatedHealthAndTreatmentXmlCodec.Serialize(copy));
            PureAssert.AreEqual(m.ResidentId, copy.ResidentId);
            PureAssert.AreEqual(m.IsAlive, copy.IsAlive);
            PureAssert.AreEqual(m.Injury, copy.Injury);
            PureAssert.AreEqual(m.Infection, copy.Infection);
        }
        private static void RejectXml(string xml)
        { PureAssert.Throws<Exception>(delegate { DelegatedHealthAndTreatmentXmlCodec.Deserialize(xml); }); }
        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string name, Action test) { runner.Add("health-treatment/" + name, test); };
            foreach (bool confirmed in new[] { false, true }) { bool applied = confirmed; add("resolve-held-" + applied, delegate {
                var m = Prepared(DelegatedHealthCondition.Injury, false);
                PureAssert.Throws<Exception>(delegate { Apply(m, delegate { throw new Exception("persist"); }, Nothing, Nothing); });
                m.ResolveHeldTreatment("treat", "resolution", applied, 6, "reviewed");
                PureAssert.AreEqual(applied ? DelegatedTreatmentPhase.Committed : DelegatedTreatmentPhase.Cancelled, m.TreatmentPhase("treat"));
                PureAssert.AreEqual(applied ? 1 : 2, m.MedicineUses("stack")); PureAssert.AreEqual(applied ? 0.5m : 0.8m, m.Injury);
                m = DelegatedHealthAndTreatmentXmlCodec.Deserialize(DelegatedHealthAndTreatmentXmlCodec.Serialize(m));
                m.ResolveHeldTreatment("treat", "resolution", applied, 6, "reviewed");
                PureAssert.Throws<InvalidOperationException>(delegate { m.ResolveHeldTreatment("treat", "resolution", !applied, 6, "reviewed"); });
                m.PrepareTreatment("next", "medic", "stack", false, 7, 1, DelegatedHealthCondition.Injury, 0.1m); RoundTrip(m);
            }); }
            add("resolve-held-cancel-preserves-consumed-medicine", delegate {
                var m = Prepared(DelegatedHealthCondition.Injury, false); int calls = 0;
                PureAssert.Throws<Exception>(delegate { Apply(m, delegate { if (++calls == 2) throw new Exception("persist"); }, Nothing, Nothing); });
                PureAssert.AreEqual(1, m.MedicineUses("stack")); m.ResolveHeldTreatment("treat", "resolution", false, 6, "medicine consumed but no healing");
                PureAssert.AreEqual(1, m.MedicineUses("stack")); PureAssert.AreEqual(0.8m, m.Injury); RoundTrip(m);
            });
            DelegatedStarvationStage[] stages = { DelegatedStarvationStage.Fed, DelegatedStarvationStage.Hungry, DelegatedStarvationStage.Starving };
            for (int i = 0; i < stages.Length; i++) for (int j = 0; j < stages.Length; j++)
            {
                int from = i, to = j;
                add("starvation-transition-" + from + "-" + to, delegate {
                    DelegatedHealthAndTreatmentModel m = Model();
                    m.UpdateHealth("first", 1, stages[from], 0.8m, 0.6m, 0.2m);
                    m.UpdateHealth("second", 2, stages[to], 0.7m, 0.5m, 0.4m);
                    PureAssert.AreEqual(stages[to], m.Starvation); PureAssert.AreEqual(2L, m.Tick);
                    PureAssert.AreEqual(0.7m, m.Injury); PureAssert.AreEqual(0.5m, m.Infection); PureAssert.AreEqual(0.4m, m.Immunity);
                    RoundTrip(m);
                });
            }
            add("health-replay", delegate { var m = Model(); m.UpdateHealth("h", 2, stages[1], 0.5m, 0.4m, 0.3m); m.UpdateHealth("later", 3, stages[2], 0.4m, 0.3m, 0.5m); m.UpdateHealth("h", 2, stages[1], 0.5m, 0.4m, 0.3m); PureAssert.AreEqual(stages[2], m.Starvation); PureAssert.AreEqual(3L, m.Tick); });
            add("health-cause-conflict", delegate { var m = Model(); m.UpdateHealth("h", 1, stages[1], 0.5m, 0.4m, 0.3m); PureAssert.Throws<InvalidOperationException>(delegate { m.UpdateHealth("h", 1, stages[2], 0.5m, 0.4m, 0.3m); }); });
            add("health-backwards", delegate { var m = Model(); m.UpdateHealth("h", 2, stages[1], 0.5m, 0.4m, 0.3m); PureAssert.Throws<InvalidOperationException>(delegate { m.UpdateHealth("other", 1, stages[0], 0m, 0m, 0m); }); });
            decimal[] badValues = { -0.01m, 1.01m };
            for (int i = 0; i < 2; i++) for (int field = 0; field < 3; field++)
            {
                int v = i, f = field;
                add("invalid-health-" + v + "-" + f, delegate { var m = Model(); PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.UpdateHealth("h", 1, stages[0], f == 0 ? badValues[v] : 0m, f == 1 ? badValues[v] : 0m, f == 2 ? badValues[v] : 0m); }); });
            }
            for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++)
            {
                DelegatedHealthCondition condition = (DelegatedHealthCondition)i; bool facility = j == 1;
                add("successful-" + i + "-" + j, delegate {
                    var m = Prepared(condition, facility); int p = 0, c = 0, h = 0;
                    Apply(m, delegate { p++; PureAssert.AreEqual(DelegatedTreatmentPhase.HeldUnresolved, m.TreatmentPhase("treat")); }, delegate { c++; }, delegate { h++; });
                    PureAssert.AreEqual(2, p); PureAssert.AreEqual(1, c); PureAssert.AreEqual(1, h); PureAssert.AreEqual(1, m.MedicineUses("stack"));
                    PureAssert.AreEqual(condition == DelegatedHealthCondition.Injury ? 0.5m : 0.8m, m.Injury);
                    PureAssert.AreEqual(condition == DelegatedHealthCondition.Infection ? 0.3m : 0.6m, m.Infection);
                    Apply(m, Nothing, delegate { c++; }, delegate { h++; }); m.CommitTreatment("treat", 6); m.CommitTreatment("treat", 6);
                    PureAssert.AreEqual(1, c); PureAssert.AreEqual(1, h); PureAssert.AreEqual(DelegatedTreatmentPhase.Committed, m.TreatmentPhase("treat")); RoundTrip(m);
                });
            }
            for (int i = 0; i < 7; i++)
            {
                int gate = i;
                add("apply-gate-" + gate, delegate {
                    var m = Prepared(DelegatedHealthCondition.Injury, true); int calls = 0; Action callback = delegate { calls++; };
                    PureAssert.Throws<InvalidOperationException>(delegate { m.ApplyTreatment("treat", gate == 0 ? 4 : 5, gate == 1 ? "wrong" : "medic", gate == 2 ? "wrong" : "stack", gate != 3, gate == 4 ? null : callback, gate == 5 ? null : callback, gate == 6 ? null : callback); });
                    PureAssert.AreEqual(0, calls); PureAssert.AreEqual(2, m.MedicineUses("stack")); PureAssert.AreEqual(DelegatedTreatmentPhase.Prepared, m.TreatmentPhase("treat")); PureAssert.AreEqual(2L, m.Tick);
                });
            }
            add("facility-not-required", delegate { var m = Prepared(DelegatedHealthCondition.Injury, false); m.ApplyTreatment("treat", 5, "medic", "stack", false, Nothing, Nothing, Nothing); PureAssert.AreEqual(DelegatedTreatmentPhase.Applied, m.TreatmentPhase("treat")); });
            add("missing-medicine", delegate { var m = Model(); PureAssert.Throws<InvalidOperationException>(delegate { m.PrepareTreatment("t", "medic", "missing", false, 1, 1, DelegatedHealthCondition.Injury, 0.1m); }); });
            add("medicine-replay", delegate { var m = Model(); m.RegisterMedicine("s", "stack", 2, 1); m.RegisterMedicine("s", "stack", 2, 1); PureAssert.AreEqual(2, m.MedicineUses("stack")); PureAssert.Throws<InvalidOperationException>(delegate { m.RegisterMedicine("s", "stack", 3, 1); }); });
            add("prepare-replay-and-conflict", delegate { var m = Prepared(DelegatedHealthCondition.Injury, true); m.PrepareTreatment("treat", "medic", "stack", true, 2, 3, DelegatedHealthCondition.Injury, 0.3m); PureAssert.Throws<InvalidOperationException>(delegate { m.PrepareTreatment("treat", "other", "stack", true, 2, 3, DelegatedHealthCondition.Injury, 0.3m); }); });
            add("commit-before-apply", delegate { var m = Prepared(DelegatedHealthCondition.Injury, true); PureAssert.Throws<InvalidOperationException>(delegate { m.CommitTreatment("treat", 5); }); });
            for (int i = 0; i < 4; i++)
            {
                int fault = i;
                add("uncertain-callback-" + fault, delegate {
                    var m = Prepared(DelegatedHealthCondition.Injury, true); int p = 0, c = 0, h = 0;
                    Action persist = delegate { p++; if ((fault == 0 && p == 1) || (fault == 2 && p == 2)) throw new Exception("persist"); };
                    Action consume = delegate { c++; if (fault == 1) throw new Exception("consume"); };
                    Action heal = delegate { h++; if (fault == 3) throw new Exception("heal"); };
                    PureAssert.Throws<Exception>(delegate { Apply(m, persist, consume, heal); });
                    PureAssert.AreEqual(DelegatedTreatmentPhase.HeldUnresolved, m.TreatmentPhase("treat"));
                    int oldC = c, oldH = h; int uses = m.MedicineUses("stack"); decimal injury = m.Injury;
                    PureAssert.Throws<InvalidOperationException>(delegate { Apply(m, Nothing, consume, heal); });
                    PureAssert.Throws<InvalidOperationException>(delegate { m.CommitTreatment("treat", 6); });
                    PureAssert.Throws<InvalidOperationException>(delegate { m.PrepareTreatment("new", "medic", "stack", false, 6, 1, DelegatedHealthCondition.Injury, 0.1m); });
                    PureAssert.AreEqual(oldC, c); PureAssert.AreEqual(oldH, h); PureAssert.AreEqual(uses, m.MedicineUses("stack")); PureAssert.AreEqual(injury, m.Injury);
                    var copy = DelegatedHealthAndTreatmentXmlCodec.Deserialize(DelegatedHealthAndTreatmentXmlCodec.Serialize(m));
                    PureAssert.Throws<InvalidOperationException>(delegate { Apply(copy, Nothing, consume, heal); }); PureAssert.AreEqual(oldC, c); PureAssert.AreEqual(oldH, h); RoundTrip(copy);
                });
            }
            add("death-ownership-replay", delegate { var m = Model(); m.RecordDeath("death", 1, "corpse", "owner"); m.RecordDeath("death", 1, "corpse", "owner"); PureAssert.IsFalse(m.IsAlive); PureAssert.AreEqual("resident", m.ResidentId); PureAssert.AreEqual("corpse", m.CorpseId); PureAssert.AreEqual("owner", m.CorpseOwnerId); PureAssert.Throws<InvalidOperationException>(delegate { m.RecordDeath("death", 1, "corpse", "other"); }); PureAssert.Throws<InvalidOperationException>(delegate { m.RecordDeath("other", 2, "corpse2", "owner2"); }); RoundTrip(m); });
            add("dead-rejects-health-and-treatment", delegate { var m = Model(); m.RegisterMedicine("stock", "stack", 2, 0); m.RecordDeath("death", 1, "corpse", "owner"); PureAssert.Throws<InvalidOperationException>(delegate { m.UpdateHealth("h", 2, stages[0], 0m, 0m, 0m); }); PureAssert.Throws<InvalidOperationException>(delegate { m.PrepareTreatment("t", "medic", "stack", false, 2, 1, DelegatedHealthCondition.Injury, 0.1m); }); PureAssert.IsFalse(m.IsAlive); PureAssert.AreEqual("resident", m.ResidentId); });
            for (int i = 0; i < 2; i++)
            {
                bool applied = i == 1;
                add("death-holds-order-" + i, delegate { var m = Prepared(DelegatedHealthCondition.Injury, false); if (applied) Apply(m, Nothing, Nothing, Nothing); m.RecordDeath("death", 6, "corpse", "owner"); PureAssert.AreEqual(DelegatedTreatmentPhase.HeldUnresolved, m.TreatmentPhase("treat")); PureAssert.Throws<InvalidOperationException>(delegate { Apply(m, Nothing, Nothing, Nothing); }); PureAssert.Throws<InvalidOperationException>(delegate { m.CommitTreatment("treat", 7); }); RoundTrip(m); });
            }
            for (int i = 0; i < 30; i++)
            {
                int index = i;
                add("xml-roundtrip-values-" + index, delegate { decimal value = index / 30m; var m = new DelegatedHealthAndTreatmentModel("resident-" + index, index, stages[index % 3], value, 1m - value, value); RoundTrip(m); });
            }
            for (int i = 0; i < 16; i++)
            {
                int index = i;
                add("healing-clamp-" + index, delegate {
                    decimal severity = index / 20m; DelegatedHealthCondition condition = (DelegatedHealthCondition)(index % 2);
                    var m = new DelegatedHealthAndTreatmentModel("resident", 0, stages[index % 3], severity, severity, 0.2m);
                    m.RegisterMedicine("stock", "stack", 1, 1); m.PrepareTreatment("treat", "medic", "stack", false, 2, 3, condition, 0.5m);
                    Apply(m, Nothing, Nothing, Nothing);
                    decimal expected = Math.Max(0m, severity - 0.5m);
                    PureAssert.AreEqual(condition == DelegatedHealthCondition.Injury ? expected : severity, m.Injury);
                    PureAssert.AreEqual(condition == DelegatedHealthCondition.Infection ? expected : severity, m.Infection);
                    PureAssert.AreEqual(0, m.MedicineUses("stack")); RoundTrip(m);
                });
            }
            string[] attributes = { "resident", "tick", "starvation", "injury", "infection", "immunity", "alive", "corpse", "owner", "id", "uses", "key", "payload", "medic", "stack", "facility", "start", "duration", "condition", "amount", "phase", "consumed", "effect" };
            for (int i = 0; i < attributes.Length; i++)
            {
                string attribute = attributes[i];
                add("xml-tamper-" + attribute, delegate { var m = Prepared(DelegatedHealthCondition.Injury, true); var d = new XmlDocument(); d.LoadXml(DelegatedHealthAndTreatmentXmlCodec.Serialize(m)); XmlNodeList nodes = d.SelectNodes("//*[@" + attribute + "]"); PureAssert.IsTrue(nodes.Count > 0); XmlElement e = (XmlElement)nodes[0]; e.SetAttribute(attribute, e.GetAttribute(attribute) + "x"); RejectXml(d.OuterXml); });
            }
            add("xml-digest", delegate { string x = DelegatedHealthAndTreatmentXmlCodec.Serialize(Model()); RejectXml(x.Replace("digest=\"", "digest=\"0")); });
            add("xml-root", delegate { string x = DelegatedHealthAndTreatmentXmlCodec.Serialize(Model()); RejectXml(x.Replace("delegatedHealth", "wrong")); });
            add("xml-extra-child", delegate { string x = DelegatedHealthAndTreatmentXmlCodec.Serialize(Model()); RejectXml(x.Replace("</delegatedHealth>", "<extra/></delegatedHealth>")); });
            add("xml-dtd", delegate { RejectXml("<!DOCTYPE delegatedHealth [<!ENTITY e 'x'>]><delegatedHealth>&e;</delegatedHealth>"); });
            add("xml-truncated", delegate { string x = DelegatedHealthAndTreatmentXmlCodec.Serialize(Model()); RejectXml(x.Substring(0, x.Length - 5)); });
        }
    }
}
