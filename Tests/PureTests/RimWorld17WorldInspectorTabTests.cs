using System;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class RimWorld17WorldInspectorTabTests
    {
        private static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] NamesEn = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] NamesJa = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };

        private static WorldInspectorFacts City()
        {
            return new WorldInspectorFacts { Id = "city_1", Name = "星墓 & <A>", Culture = "starmound", Kind = InspectorObjectKind.City, Tier = 4, Population = 100, Garrison = 25, Goodwill = 42, RestockDays = 3, Stance = InspectorStance.Neutral, Siege = InspectorSiege.Besieged, CaravanReady = true, AidAvailable = true, EvacuationRouteReady = true, TruceAvailable = true, CounterattackReady = true, Decrees = new string[] { "法令 A", "B" }, Permits = new string[] { "許可" } };
        }

        private static void ActionIs(WorldInspectorFacts facts, int index, string en, string ja)
        {
            WorldInspectorAction action = new RimWorld17WorldInspectorTabModel(facts).ActionAt(index);
            PureAssert.AreEqual((InspectorActionKind)index, action.Kind);
            PureAssert.IsTrue(!String.IsNullOrEmpty(action.LabelEn));
            PureAssert.IsTrue(!String.IsNullOrEmpty(action.LabelJa));
            PureAssert.AreEqual(en == null, action.Enabled);
            PureAssert.AreEqual(en, action.DisabledReasonEn);
            PureAssert.AreEqual(ja, action.DisabledReasonJa);
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int c = 0; c < 6; c++) for (int t = 1; t <= 4; t++)
            {
                int culture = c, tier = t;
                runner.Add("109B culture and tier " + culture + " " + tier, delegate {
                    WorldInspectorFacts f = City(); f.Culture = Cultures[culture]; f.Tier = tier;
                    RimWorld17WorldInspectorTabModel m = new RimWorld17WorldInspectorTabModel(f);
                    PureAssert.AreEqual(NamesEn[culture], m.CultureEn); PureAssert.AreEqual(NamesJa[culture], m.CultureJa);
                    PureAssert.AreEqual((int?)tier, m.Facts.Tier); PureAssert.AreEqual(5, m.ActionCount);
                    string xml = WorldInspectorSnapshotCodec.Serialize(m);
                    PureAssert.AreEqual(xml, WorldInspectorSnapshotCodec.Serialize(WorldInspectorSnapshotCodec.Deserialize(xml)));
                });
            }

            for (int kind = 0; kind < 2; kind++) for (int stance = 0; stance < 5; stance++) for (int available = 0; available < 2; available++)
            {
                int k = kind, s = stance, a = available;
                runner.Add("109B aid and truce " + k + " " + s + " " + a, delegate {
                    WorldInspectorFacts f = City(); f.Kind = (InspectorObjectKind)k; f.Stance = (InspectorStance)s; f.AidAvailable = a == 1; f.TruceAvailable = a == 1;
                    bool friendly = s == 1 || s == 2 || s == 4;
                    ActionIs(f, 1, !friendly ? "A non-hostile known stance is required." : a == 0 ? "Aid is currently unavailable." : null, !friendly ? "敵対していない既知の関係が必要です。" : a == 0 ? "現在、援助を要請できません。" : null);
                    ActionIs(f, 3, s != 3 ? "A hostile stance is required." : a == 0 ? "Truce negotiations are currently unavailable." : null, s != 3 ? "敵対関係が必要です。" : a == 0 ? "現在、停戦交渉できません。" : null);
                });
            }
            for (int kind = 0; kind < 2; kind++) for (int ready = 0; ready < 2; ready++)
            {
                int k = kind, r = ready;
                runner.Add("109B caravan " + k + " " + r, delegate {
                    WorldInspectorFacts f = City(); f.Kind = (InspectorObjectKind)k; f.CaravanReady = r == 1;
                    ActionIs(f, 0, r == 0 ? "No dispatchable caravan or valid route." : null, r == 0 ? "派遣可能なキャラバンまたは有効な経路がありません。" : null);
                });
            }
            for (int population = 0; population < 3; population++) for (int evacuation = 0; evacuation < 4; evacuation++) for (int route = 0; route < 2; route++)
            {
                int p = population, e = evacuation, r = route;
                runner.Add("109B evacuation precedence " + p + " " + e + " " + r, delegate {
                    WorldInspectorFacts f = City(); f.Population = p == 0 ? (int?)null : p == 1 ? 0 : 1; f.Evacuation = (InspectorEvacuation)e; f.EvacuationRouteReady = r == 1;
                    string en = p == 0 ? "Population is unknown." : p == 1 ? "There are no residents to evacuate." : e != 0 ? "Evacuation is already underway or complete." : r == 0 ? "No evacuation route is available." : null;
                    string ja = p == 0 ? "人口が不明です。" : p == 1 ? "避難する住民がいません。" : e != 0 ? "避難は既に進行中か完了しています。" : r == 0 ? "避難経路がありません。" : null;
                    ActionIs(f, 2, en, ja);
                });
            }
            for (int kind = 0; kind < 3; kind++) for (int siege = 0; siege < 2; siege++) for (int ready = 0; ready < 2; ready++)
            {
                int k = kind, s = siege, r = ready;
                runner.Add("109B counterattack " + k + " " + s + " " + r, delegate {
                    WorldInspectorFacts f = City(); f.Kind = (InspectorObjectKind)k; f.Siege = (InspectorSiege)s; f.CounterattackReady = r == 1;
                    if (k == 2) { f.Culture = null; f.Tier = null; }
                    ActionIs(f, 4, k != 2 && s == 0 ? "The site is not under siege." : r == 0 ? "No counterattack force is ready." : null, k != 2 && s == 0 ? "この地点は包囲されていません。" : r == 0 ? "反撃可能な部隊がありません。" : null);
                });
            }
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                runner.Add("109B stronghold action " + index, delegate {
                    WorldInspectorFacts f = City(); f.Kind = InspectorObjectKind.SwarmStronghold; f.Culture = null; f.Tier = null; f.Stance = InspectorStance.Hostile;
                    string[] en = { "Caravans cannot be dispatched to this stronghold.", "Aid is unavailable at a swarm stronghold.", "A swarm stronghold cannot be evacuated.", "A truce cannot be negotiated with this stronghold." };
                    string[] ja = { "この拠点にはキャラバンを派遣できません。", "還元群の拠点には援助を要請できません。", "還元群の拠点は避難できません。", "この拠点とは停戦交渉できません。" };
                    RimWorld17WorldInspectorTabModel m = new RimWorld17WorldInspectorTabModel(f);
                    PureAssert.AreEqual("Reduction Swarm", m.CultureEn); PureAssert.AreEqual("還元群", m.CultureJa);
                    ActionIs(f, index, en[index], ja[index]);
                    string xml = WorldInspectorSnapshotCodec.Serialize(m);
                    PureAssert.AreEqual(xml, WorldInspectorSnapshotCodec.Serialize(WorldInspectorSnapshotCodec.Deserialize(xml)));
                });
            }
            for (int i = 0; i < 3; i++)
            {
                int state = i;
                runner.Add("109B host state projection " + state, delegate {
                    WorldInspectorFacts f = City();
                    if (state == 0) { f.Siege = InspectorSiege.Besieged; f.Population = 100; }
                    if (state == 1) { f.Siege = InspectorSiege.None; f.Population = 0; f.Evacuation = InspectorEvacuation.Complete; }
                    if (state == 2) { f.Siege = InspectorSiege.None; f.Population = 1; f.Evacuation = InspectorEvacuation.None; f.Tier = 1; }
                    RimWorld17WorldInspectorTabModel m = new RimWorld17WorldInspectorTabModel(f);
                    PureAssert.AreEqual(f.Siege, m.Facts.Siege); PureAssert.AreEqual(f.Population, m.Facts.Population); PureAssert.AreEqual(f.Evacuation, m.Facts.Evacuation); PureAssert.AreEqual(f.Tier, m.Facts.Tier);
                    PureAssert.AreEqual(state == 0, m.ActionAt(4).Enabled); PureAssert.AreEqual(state != 1, m.ActionAt(2).Enabled);
                });
            }
            runner.Add("109B snapshot copies and all fields round trip", delegate {
                WorldInspectorFacts f = City(); RimWorld17WorldInspectorTabModel m = new RimWorld17WorldInspectorTabModel(f);
                string xml = WorldInspectorSnapshotCodec.Serialize(m); f.Name = "changed"; f.Decrees[0] = "changed";
                WorldInspectorFacts copy = m.Facts; copy.Permits[0] = "changed";
                WorldInspectorFacts d = WorldInspectorSnapshotCodec.Deserialize(xml).Facts;
                PureAssert.AreEqual("星墓 & <A>", d.Name); PureAssert.AreEqual("city_1", d.Id); PureAssert.AreEqual("starmound", d.Culture);
                PureAssert.AreEqual(InspectorObjectKind.City, d.Kind); PureAssert.AreEqual((int?)4, d.Tier); PureAssert.AreEqual((int?)100, d.Population); PureAssert.AreEqual((int?)25, d.Garrison); PureAssert.AreEqual((int?)42, d.Goodwill); PureAssert.AreEqual((int?)3, d.RestockDays);
                PureAssert.AreEqual(InspectorStance.Neutral, d.Stance); PureAssert.AreEqual(InspectorSiege.Besieged, d.Siege); PureAssert.AreEqual(InspectorEvacuation.None, d.Evacuation);
                PureAssert.IsTrue(d.CaravanReady && d.AidAvailable && d.EvacuationRouteReady && d.TruceAvailable && d.CounterattackReady);
                PureAssert.AreEqual("法令 A", d.Decrees[0]); PureAssert.AreEqual("B", d.Decrees[1]); PureAssert.AreEqual("許可", d.Permits[0]);
                PureAssert.AreEqual(xml, WorldInspectorSnapshotCodec.Serialize(m));
            });
            runner.Add("109B refuge nullable fields and false permissions round trip", delegate {
                WorldInspectorFacts f = City(); f.Kind = InspectorObjectKind.Refuge; f.Tier = null; f.Population = null; f.Garrison = null; f.Goodwill = null; f.RestockDays = null;
                f.CaravanReady = false; f.AidAvailable = false; f.EvacuationRouteReady = false; f.TruceAvailable = false; f.CounterattackReady = false; f.Decrees = new string[0]; f.Permits = new string[0];
                string xml = WorldInspectorSnapshotCodec.Serialize(new RimWorld17WorldInspectorTabModel(f)); WorldInspectorFacts d = WorldInspectorSnapshotCodec.Deserialize(xml).Facts;
                PureAssert.IsNull(d.Tier); PureAssert.IsNull(d.Population); PureAssert.IsNull(d.Garrison); PureAssert.IsNull(d.Goodwill); PureAssert.IsNull(d.RestockDays);
                PureAssert.IsFalse(d.CaravanReady || d.AidAvailable || d.EvacuationRouteReady || d.TruceAvailable || d.CounterattackReady);
                PureAssert.AreEqual(0, d.Decrees.Length); PureAssert.AreEqual(0, d.Permits.Length);
            });
            string snapshot = WorldInspectorSnapshotCodec.Serialize(new RimWorld17WorldInspectorTabModel(City()));
            string[] oldParts = { "id=\"city_1\"", "name=\"星墓 &amp; &lt;A&gt;\"", "kind=\"City\"", "culture=\"starmound\"", "tier=\"4\"", "population=\"100\"", "garrison=\"25\"", "goodwill=\"42\"", "restockDays=\"3\"", "stance=\"Neutral\"", "siege=\"Besieged\"", "evacuation=\"None\"", "caravanReady=\"true\"", "aidAvailable=\"true\"", "evacuationRouteReady=\"true\"", "truceAvailable=\"true\"", "counterattackReady=\"true\"", "name=\"法令 A\"", "name=\"許可\"" };
            string[] newParts = { "id=\"city_2\"", "name=\"other\"", "kind=\"Refuge\"", "culture=\"forge\"", "tier=\"3\"", "population=\"101\"", "garrison=\"26\"", "goodwill=\"43\"", "restockDays=\"4\"", "stance=\"Allied\"", "siege=\"None\"", "evacuation=\"Complete\"", "caravanReady=\"false\"", "aidAvailable=\"false\"", "evacuationRouteReady=\"false\"", "truceAvailable=\"false\"", "counterattackReady=\"false\"", "name=\"法令 C\"", "name=\"別許可\"" };
            for (int i = 0; i < oldParts.Length; i++)
            {
                int n = i;
                runner.Add("109B XML field tamper " + n, delegate {
                    PureAssert.IsTrue(snapshot.Contains(oldParts[n]));
                    PureAssert.Throws<FormatException>(delegate { WorldInspectorSnapshotCodec.Deserialize(snapshot.Replace(oldParts[n], newParts[n])); });
                });
            }
            string[] badXml = { snapshot.Replace("version=\"1\"", "version=\"2\""), snapshot.Replace("sha256=\"", "sha256=\"0"), snapshot.Replace("<inspector ", "<inspector extra=\"x\" "), snapshot.Replace("<decree", "<!--comment--><decree"), snapshot.Replace("<decree", "<unknown"), snapshot + " ", snapshot.Replace("<permit", "<permit extra=\"x\""), snapshot.Replace("caravanReady=\"true\"", "caravanReady=\"True\"") };
            for (int i = 0; i < badXml.Length; i++)
            {
                int n = i;
                runner.Add("109B XML structural tamper " + n, delegate { PureAssert.Throws<FormatException>(delegate { WorldInspectorSnapshotCodec.Deserialize(badXml[n]); }); });
            }
            runner.Add("109B XML DTD rejected", delegate { PureAssert.Throws<XmlException>(delegate { WorldInspectorSnapshotCodec.Deserialize("<!DOCTYPE inspector [<!ENTITY x SYSTEM 'file:///secret'>]>" + snapshot); }); });
            runner.Add("109B XML size and null rejected", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { WorldInspectorSnapshotCodec.Deserialize(null); });
                PureAssert.Throws<ArgumentNullException>(delegate { WorldInspectorSnapshotCodec.Serialize(null); });
                PureAssert.Throws<ArgumentException>(delegate { WorldInspectorSnapshotCodec.Deserialize(new string('x', 262145)); });
            });
            for (int i = 0; i < 16; i++)
            {
                int n = i;
                runner.Add("109B invalid host facts " + n, delegate {
                    WorldInspectorFacts f = City();
                    switch (n) {
                        case 0: f.Tier = 0; break; case 1: f.Tier = 5; break; case 2: f.Tier = null; break;
                        case 3: f.Culture = "unknown"; break; case 4: f.Population = -1; break; case 5: f.Garrison = -1; break;
                        case 6: f.RestockDays = -1; break; case 7: f.Goodwill = -101; break; case 8: f.Goodwill = 101; break;
                        case 9: f.Stance = (InspectorStance)99; break; case 10: f.Siege = (InspectorSiege)(-1); break;
                        case 11: f.Evacuation = (InspectorEvacuation)99; break; case 12: f.Kind = (InspectorObjectKind)99; break;
                        case 13: f.Decrees = new string[] { "x", "x" }; break; case 14: f.Permits = null; break; case 15: f.Name = "bad\u0001"; break;
                    }
                    PureAssert.Throws<ArgumentException>(delegate { new RimWorld17WorldInspectorTabModel(f); });
                });
            }
        }
    }
}
