using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class NationMilitaryAndReinforcementTests
    {
        private static readonly int[,] Profiles = {
            { 6, 4, 1, 2, 2 }, { 8, 3, 1, 2, 1 }, { 4, 3, 4, 1, 3 },
            { 5, 5, 2, 1, 2 }, { 4, 5, 1, 4, 1 }, { 3, 4, 1, 5, 2 }
        };

        private static MilitaryForce Force(int i, int r, int h, int s, int e)
        { return new MilitaryForce(i, r, h, s, e); }

        private static void Same(MilitaryForce expected, MilitaryForce actual)
        {
            PureAssert.AreEqual(expected.Infantry, actual.Infantry);
            PureAssert.AreEqual(expected.Ranged, actual.Ranged);
            PureAssert.AreEqual(expected.Heavy, actual.Heavy);
            PureAssert.AreEqual(expected.Scouts, actual.Scouts);
            PureAssert.AreEqual(expected.Engineers, actual.Engineers);
            PureAssert.AreEqual(expected.Total, actual.Total);
        }

        private static MilitaryForce Sum(MilitaryForce a, MilitaryForce b)
        { return Force(a.Infantry + b.Infantry, a.Ranged + b.Ranged, a.Heavy + b.Heavy, a.Scouts + b.Scouts, a.Engineers + b.Engineers); }

        private static void Conserved(NationMilitaryAndReinforcementModel m, string id)
        {
            ReinforcementDispatch d = m.Dispatch(id);
            Same(d.Sent, Sum(d.Survivors, d.Casualties));
            MilitaryForce outside = d.Phase == ReinforcementPhase.Returned || d.Phase == ReinforcementPhase.Lost ? MilitaryForce.Empty : d.Survivors;
            Same(m.City("home").Capacity, Sum(Sum(m.City("home").Garrison, outside), d.Casualties));
        }

        private static NationMilitaryAndReinforcementModel NewModel(MilitaryDoctrine nation, int tier)
        {
            NationMilitaryAndReinforcementModel m = new NationMilitaryAndReinforcementModel();
            m.AddCity("home", nation, tier, 0);
            return m;
        }

        private static NationMilitaryAndReinforcementModel Example()
        {
            NationMilitaryAndReinforcementModel m = NewModel(MilitaryDoctrine.Starmound, 2);
            m.Prepare("d", "home", MilitaryDoctrine.Forge, Force(3, 2, 1, 1, 1), true, 30, false, 1);
            m.Advance("d", ReinforcementPhase.EnRoute, 2);
            m.Advance("d", ReinforcementPhase.Deployed, 3);
            m.BattleCasualties("d", Force(1, 1, 0, 0, 0), 4);
            return m;
        }

        private static void RoundTrip(NationMilitaryAndReinforcementModel m)
        {
            string xml = NationMilitaryXmlCodec.Serialize(m);
            NationMilitaryAndReinforcementModel copy = NationMilitaryXmlCodec.Deserialize(xml);
            PureAssert.AreEqual(xml, NationMilitaryXmlCodec.Serialize(copy));
            PureAssert.AreEqual(m.StateDigest, copy.StateDigest);
            PureAssert.AreEqual(m.CurrentDay, copy.CurrentDay);
        }

        private static string Rehash(XmlDocument doc)
        {
            string payload = doc.DocumentElement.FirstChild.OuterXml;
            using (SHA256 hash = SHA256.Create())
            {
                StringBuilder hex = new StringBuilder();
                foreach (byte b in hash.ComputeHash(Encoding.UTF8.GetBytes(payload))) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                doc.DocumentElement.SetAttribute("digest", hex.ToString());
            }
            return doc.OuterXml;
        }

        private static void Reject(string xml)
        {
            bool rejected = false;
            try { NationMilitaryXmlCodec.Deserialize(xml); }
            catch (FormatException) { rejected = true; }
            catch (ArgumentException) { rejected = true; }
            catch (InvalidOperationException) { rejected = true; }
            catch (XmlException) { rejected = true; }
            PureAssert.IsTrue(rejected);
        }

        private static string Tamper(int index)
        {
            XmlDocument doc = new XmlDocument(); doc.PreserveWhitespace = true;
            doc.LoadXml(NationMilitaryXmlCodec.Serialize(Example()));
            XmlElement root = doc.DocumentElement;
            XmlElement payload = (XmlElement)root.FirstChild;
            XmlElement city = (XmlElement)payload.ChildNodes[0];
            XmlElement prep = (XmlElement)payload.ChildNodes[1];
            XmlElement route = (XmlElement)payload.ChildNodes[2];
            XmlElement battle = (XmlElement)payload.ChildNodes[4];
            switch (index)
            {
                case 0: payload.SetAttribute("version", "2"); break;
                case 1: payload.SetAttribute("extra", "x"); break;
                case 2: city.SetAttribute("kind", "other"); break;
                case 3: city.SetAttribute("a", " home"); break;
                case 4: city.SetAttribute("b", "starmound"); break;
                case 5: city.SetAttribute("b", "99"); break;
                case 6: city.SetAttribute("c", "0"); break;
                case 7: city.SetAttribute("c", "02"); break;
                case 8: city.SetAttribute("force", "1,0,0,0,0"); break;
                case 9: city.SetAttribute("day", "-1"); break;
                case 10: prep.SetAttribute("a", ""); break;
                case 11: prep.SetAttribute("b", "missing"); break;
                case 12: prep.SetAttribute("c", "Starmound:1:30:0"); break;
                case 13: prep.SetAttribute("c", "Forge:0:69:0"); break;
                case 14: prep.SetAttribute("c", "Forge:1:30:1"); break;
                case 15: prep.SetAttribute("c", "Forge:2:30:0"); break;
                case 16: prep.SetAttribute("c", "Forge:1:101:0"); break;
                case 17: prep.SetAttribute("c", "Forge:1:30"); break;
                case 18: prep.SetAttribute("force", "0,0,0,0,0"); break;
                case 19: prep.SetAttribute("force", "999,0,0,0,0"); break;
                case 20: prep.SetAttribute("force", "03,2,1,1,1"); break;
                case 21: prep.SetAttribute("force", "3,2,1,1"); break;
                case 22: prep.SetAttribute("day", "+1"); break;
                case 23: route.SetAttribute("b", "Returned"); break;
                case 24: route.SetAttribute("b", "enroute"); break;
                case 25: route.SetAttribute("day", "0"); break;
                case 26: battle.SetAttribute("force", "4,0,0,0,0"); break;
                case 27: battle.SetAttribute("force", "0,0,0,0,0"); break;
                case 28: battle.SetAttribute("c", "unused"); break;
                case 29: battle.RemoveAttribute("a"); break;
                case 30: battle.SetAttribute("extra", "x"); break;
                case 31: battle.AppendChild(doc.CreateElement("nested")); break;
                case 32: payload.AppendChild(doc.CreateComment("extra")); break;
                case 33: payload.AppendChild(city.CloneNode(true)); break;
            }
            return Rehash(doc);
        }

        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string name, Action test) { runner.Add("nation-military/" + name, test); };
            for (int n = 0; n < 6; n++) for (int t = 1; t <= 4; t++)
            {
                int nation = n, tier = t;
                add("profile-" + nation + "-" + tier, delegate {
                    MilitaryForce expected = Force(Profiles[nation, 0] * tier, Profiles[nation, 1] * tier, Profiles[nation, 2] * tier, Profiles[nation, 3] * tier, Profiles[nation, 4] * tier);
                    Same(expected, NationMilitaryAndReinforcementModel.PlannedGarrison((MilitaryDoctrine)nation, tier));
                    NationMilitaryAndReinforcementModel m = NewModel((MilitaryDoctrine)nation, tier);
                    Same(expected, m.City("home").Garrison); Same(expected, m.NationCapacity((MilitaryDoctrine)nation));
                    PureAssert.AreEqual(tier, m.City("home").Tier); PureAssert.AreEqual((MilitaryDoctrine)nation, m.City("home").Nation);
                });
                add("lifecycle-" + nation + "-" + tier, delegate {
                    MilitaryDoctrine origin = (MilitaryDoctrine)nation, destination = (MilitaryDoctrine)((nation + 1) % 6);
                    NationMilitaryAndReinforcementModel m = NewModel(origin, tier);
                    MilitaryForce sent = Force(2, 2, 1, 1, 1), dead = Force(1, 1, 0, 0, 0);
                    m.Prepare("d", "home", destination, sent, false, 70, false, 1); Conserved(m, "d");
                    PureAssert.AreEqual(ReinforcementPhase.Prepared, m.Dispatch("d").Phase);
                    m.Advance("d", ReinforcementPhase.EnRoute, 2); Conserved(m, "d");
                    m.Advance("d", ReinforcementPhase.Deployed, 3); Conserved(m, "d");
                    m.BattleCasualties("d", dead, 4); Conserved(m, "d");
                    m.Advance("d", ReinforcementPhase.Returned, 5); Conserved(m, "d");
                    Same(dead, m.Dispatch("d").Casualties); Same(m.City("home").Garrison, m.NationGarrison(origin));
                    m.Replenish("home", dead, 6); Same(m.City("home").Capacity, m.City("home").Garrison);
                });
                add("roundtrip-" + nation + "-" + tier, delegate {
                    NationMilitaryAndReinforcementModel m = NewModel((MilitaryDoctrine)nation, tier);
                    m.Prepare("d", "home", (MilitaryDoctrine)((nation + 1) % 6), Force(2, 1, 1, 1, 1), true, -100, false, 1);
                    if (tier >= 2) m.Advance("d", ReinforcementPhase.EnRoute, 2);
                    if (tier >= 3) m.Advance("d", ReinforcementPhase.Deployed, 3);
                    if (tier >= 4) { m.BattleCasualties("d", Force(1, 0, 0, 0, 0), 4); m.Advance("d", ReinforcementPhase.Returned, 5); }
                    RoundTrip(m);
                    NationMilitaryAndReinforcementModel copy = NationMilitaryXmlCodec.Deserialize(NationMilitaryXmlCodec.Serialize(m));
                    Same(m.City("home").Garrison, copy.City("home").Garrison); Same(m.Dispatch("d").Casualties, copy.Dispatch("d").Casualties);
                    PureAssert.AreEqual(m.Dispatch("d").Phase, copy.Dispatch("d").Phase); Conserved(copy, "d");
                });
            }
            int[] relations = { -100, -1, 0, 69, 70, 71, 100 };
            foreach (int value in relations) for (int ally = 0; ally <= 1; ally++) for (int war = 0; war <= 1; war++)
            {
                int relation = value; bool allied = ally == 1, atWar = war == 1;
                add("diplomacy-" + relation + "-" + allied + "-" + atWar, delegate {
                    NationMilitaryAndReinforcementModel m = NewModel(MilitaryDoctrine.Starmound, 1);
                    Action act = delegate { m.Prepare("d", "home", MilitaryDoctrine.Forge, Force(1, 0, 0, 0, 0), allied, relation, atWar, 0); };
                    if (!atWar && (allied || relation >= 70)) { act(); Conserved(m, "d"); }
                    else { string before = m.StateDigest; PureAssert.Throws<InvalidOperationException>(act); PureAssert.AreEqual(before, m.StateDigest); }
                });
            }
            for (int i = 0; i < 34; i++)
            {
                int index = i;
                add("xml-tamper-" + index, delegate { string bad = Tamper(index); PureAssert.AreNotEqual(NationMilitaryXmlCodec.Serialize(Example()), bad); Reject(bad); });
            }
            add("xml-dtd", delegate { Reject("<!DOCTYPE state [<!ENTITY x 'x'>]><state>&x;</state>"); });
            add("xml-digest", delegate { Reject(NationMilitaryXmlCodec.Serialize(Example()).Replace("digest=\"", "digest=\"0")); });
            add("xml-whitespace", delegate { Reject(NationMilitaryXmlCodec.Serialize(Example()).Replace("</state>", " </state>")); });
            add("xml-empty", delegate { RoundTrip(new NationMilitaryAndReinforcementModel()); });
            add("duplicate-dispatch-rejected-without-mutation", delegate {
                NationMilitaryAndReinforcementModel m = Example(); string before = m.StateDigest;
                PureAssert.Throws<InvalidOperationException>(delegate { m.Prepare("d", "home", MilitaryDoctrine.Forge, Force(3, 2, 1, 1, 1), true, 30, false, 6); });
                PureAssert.AreEqual(before, m.StateDigest); Conserved(m, "d");
            });
            add("duplicate-transition-rejected-without-mutation", delegate {
                NationMilitaryAndReinforcementModel m = Example(); string before = m.StateDigest;
                PureAssert.Throws<InvalidOperationException>(delegate { m.Advance("d", ReinforcementPhase.Deployed, 4); });
                PureAssert.AreEqual(before, m.StateDigest);
            });
            add("cooldown-boundary", delegate {
                NationMilitaryAndReinforcementModel m = NewModel(MilitaryDoctrine.Forge, 2);
                m.Prepare("a", "home", MilitaryDoctrine.Tidering, Force(1, 0, 0, 0, 0), true, 0, false, 10);
                PureAssert.AreEqual(15, m.City("home").CooldownUntilDay);
                string before = m.StateDigest;
                PureAssert.Throws<InvalidOperationException>(delegate { m.Prepare("b", "home", MilitaryDoctrine.Tidering, Force(1, 0, 0, 0, 0), true, 0, false, 14); });
                PureAssert.AreEqual(before, m.StateDigest);
                m.Prepare("b", "home", MilitaryDoctrine.Tidering, Force(1, 0, 0, 0, 0), true, 0, false, 15);
                PureAssert.AreEqual(20, m.City("home").CooldownUntilDay); RoundTrip(m);
            });
            add("loss-and-vacancy", delegate {
                NationMilitaryAndReinforcementModel m = Example(); m.Lose("d", 5); Conserved(m, "d");
                PureAssert.AreEqual(ReinforcementPhase.Lost, m.Dispatch("d").Phase); Same(m.Dispatch("d").Sent, m.Dispatch("d").Casualties);
                m.Replenish("home", m.Dispatch("d").Casualties, 6); Same(m.City("home").Capacity, m.City("home").Garrison); RoundTrip(m);
            });
            add("outstanding-reserves-capacity", delegate {
                NationMilitaryAndReinforcementModel m = Example(); string before = m.StateDigest;
                PureAssert.Throws<InvalidOperationException>(delegate { m.Replenish("home", Force(2, 0, 0, 0, 0), 5); });
                PureAssert.AreEqual(before, m.StateDigest); m.Replenish("home", Force(1, 1, 0, 0, 0), 5);
                m.Advance("d", ReinforcementPhase.Returned, 6); Same(m.City("home").Capacity, m.City("home").Garrison);
            });
            add("all-casualties-close-dispatch", delegate {
                NationMilitaryAndReinforcementModel m = Example(); m.BattleCasualties("d", m.Dispatch("d").Survivors, 5); Conserved(m, "d");
                PureAssert.AreEqual(ReinforcementPhase.Lost, m.Dispatch("d").Phase);
                PureAssert.Throws<InvalidOperationException>(delegate { m.Advance("d", ReinforcementPhase.Returned, 6); }); RoundTrip(m);
            });
            add("invalid-inputs", delegate {
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Force(-1, 0, 0, 0, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Force(1000001, 0, 0, 0, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { NationMilitaryAndReinforcementModel.PlannedGarrison((MilitaryDoctrine)6, 1); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { NationMilitaryAndReinforcementModel.PlannedGarrison(MilitaryDoctrine.Forge, 5); });
                NationMilitaryAndReinforcementModel m = NewModel(MilitaryDoctrine.Forge, 1);
                PureAssert.Throws<InvalidOperationException>(delegate { m.Prepare("d", "home", MilitaryDoctrine.Forge, Force(1, 0, 0, 0, 0), true, 100, false, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.Prepare("d", "home", MilitaryDoctrine.Tidering, Force(1, 0, 0, 0, 0), true, -101, false, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.AddCity("new", MilitaryDoctrine.Forge, 1, -1); });
            });
        }
    }
}
