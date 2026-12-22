using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class CampaignVictoryArcTests
    {
        private static readonly CampaignVictoryPath[] Paths = {
            CampaignVictoryPath.SixNationCoalitionUnity, CampaignVictoryPath.ReductionSwarmPurification,
            CampaignVictoryPath.GrandInheritanceArchive, CampaignVictoryPath.ProsperousSphereMetropolis
        };

        private static CampaignVictoryObservation Observation(int day, int missing)
        {
            return new CampaignVictoryObservation(day, missing == 0 ? 62 : 63, missing == 1 ? 62 : 63,
                missing != 2, missing == 3 ? 0 : 2, missing == 4 ? 1 : 0,
                missing != 3 && missing != 4 && missing != 5, missing == 6 ? 62 : 63,
                missing == 7 ? 0 : 1, missing == 8 ? 0 : 1, missing == 9 ? 0 : 1,
                missing == 10 ? 0 : 1, missing != 9 && missing != 10 && missing != 11, missing != 12);
        }

        private static CampaignVictoryArcModel Ready(int days)
        {
            CampaignVictoryArcModel model = new CampaignVictoryArcModel();
            for (int day = 0; day < days; day++) model.Observe(Observation(day, -1));
            return model;
        }

        private static string Wrap(string payload)
        {
            StringBuilder hash = new StringBuilder();
            using (SHA256 sha = SHA256.Create()) {
                foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload)))
                    hash.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            }
            return "<CampaignVictory version=\"1\" StateDigest=\"" + hash + "\">" + payload + "</CampaignVictory>";
        }

        private static void RejectXml(string xml)
        {
            bool rejected = false;
            try { CampaignVictoryXmlCodec.Deserialize(xml); }
            catch (FormatException) { rejected = true; }
            catch (ArgumentException) { rejected = true; }
            catch (InvalidOperationException) { rejected = true; }
            catch (System.Xml.XmlException) { rejected = true; }
            PureAssert.IsTrue(rejected);
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int i = 0; i < Paths.Length; i++) {
                CampaignVictoryPath path = Paths[i];
                runner.Add("68B initial " + path, delegate {
                    CampaignVictoryArcModel m = new CampaignVictoryArcModel();
                    PureAssert.AreEqual(0, m.GetStage(path)); PureAssert.AreEqual(-1, m.GetClaimDay(path));
                    PureAssert.IsFalse(m.CanClaim(path));
                    PureAssert.Throws<InvalidOperationException>(delegate { m.Claim(path); });
                    PureAssert.Throws<InvalidOperationException>(delegate { m.CreateEpilogue(path, "en"); });
                });
                runner.Add("68B foundation " + path, delegate {
                    CampaignVictoryArcModel m = Ready(1);
                    PureAssert.AreEqual(1, m.GetStage(path)); PureAssert.IsFalse(m.CanClaim(path));
                    PureAssert.Throws<InvalidOperationException>(delegate { m.Claim(path); });
                });
                runner.Add("68B completion and epilogue " + path, delegate {
                    CampaignVictoryArcModel m = Ready(30); m.Claim(path);
                    PureAssert.AreEqual(3, m.GetStage(path)); PureAssert.AreEqual(29, m.GetClaimDay(path));
                    CampaignVictoryCard en = m.CreateEpilogue(path, "en"), ja = m.CreateEpilogue(path, "ja");
                    PureAssert.AreEqual(path, en.Path); PureAssert.AreEqual(en.Path, ja.Path);
                    PureAssert.AreEqual(29, en.Day); PureAssert.AreEqual(en.Day, ja.Day);
                    PureAssert.IsTrue(en.Title.Length > 0 && ja.Title.Length > 0 && en.Summary.Length > 0 && ja.Summary.Length > 0);
                    PureAssert.AreNotEqual(en.Title, ja.Title); PureAssert.AreNotEqual(en.Summary, ja.Summary);
                    PureAssert.Throws<ArgumentException>(delegate { m.CreateEpilogue(path, "fr"); });
                });
                runner.Add("68B duplicate claim preserves record " + path, delegate {
                    CampaignVictoryArcModel m = Ready(30); m.Claim(path);
                    string before = CampaignVictoryXmlCodec.Serialize(m);
                    PureAssert.IsFalse(m.CanClaim(path));
                    PureAssert.Throws<InvalidOperationException>(delegate { m.Claim(path); });
                    PureAssert.AreEqual(before, CampaignVictoryXmlCodec.Serialize(m));
                    m.Observe(Observation(30, -1));
                    PureAssert.Throws<InvalidOperationException>(delegate { m.Claim(path); });
                    PureAssert.AreEqual(29, m.GetClaimDay(path));
                    PureAssert.AreEqual(3, CampaignVictoryXmlCodec.Deserialize(CampaignVictoryXmlCodec.Serialize(m)).GetStage(path));
                });
                for (int d = 0; d < 8; d++) {
                    int days = d;
                    runner.Add("68B partial replay " + path + " " + days, delegate {
                        CampaignVictoryArcModel m = Ready(days);
                        string xml = CampaignVictoryXmlCodec.Serialize(m);
                        CampaignVictoryArcModel copy = CampaignVictoryXmlCodec.Deserialize(xml);
                        PureAssert.AreEqual(xml, CampaignVictoryXmlCodec.Serialize(copy));
                        PureAssert.AreEqual(m.GetStage(path), copy.GetStage(path));
                        PureAssert.AreEqual(m.CanClaim(path), copy.CanClaim(path));
                        PureAssert.AreEqual(m.StableDays, copy.StableDays);
                        PureAssert.AreEqual(m.GetClaimDay(path), copy.GetClaimDay(path));
                    });
                }
            }

            int[] affected = { 0,0,0,1,1,1,2,2,2,3,3,3,3 };
            for (int i = 0; i < affected.Length; i++) {
                int missing = i; CampaignVictoryPath path = Paths[affected[i]];
                runner.Add("68B missing prerequisite " + missing, delegate {
                    CampaignVictoryArcModel m = Ready(30); m.Observe(Observation(30, missing));
                    PureAssert.AreEqual(2, m.GetStage(path)); PureAssert.IsFalse(m.CanClaim(path));
                    string before = CampaignVictoryXmlCodec.Serialize(m);
                    PureAssert.Throws<InvalidOperationException>(delegate { m.Claim(path); });
                    PureAssert.AreEqual(before, CampaignVictoryXmlCodec.Serialize(m));
                    m.Observe(Observation(31, -1));
                    if (path != Paths[3]) PureAssert.IsTrue(m.CanClaim(path));
                    else PureAssert.IsFalse(m.CanClaim(path));
                });
                runner.Add("68B missing prerequisite cannot advance " + missing, delegate {
                    CampaignVictoryArcModel m = new CampaignVictoryArcModel();
                    m.Observe(Observation(0, -1));
                    for (int day = 1; day <= 30; day++) m.Observe(Observation(day, missing));
                    PureAssert.AreEqual(1, m.GetStage(path)); PureAssert.IsFalse(m.CanClaim(path));
                });
                runner.Add("68B recomputed digest cannot forge prerequisite " + missing, delegate {
                    CampaignVictoryArcModel m = Ready(30); m.Observe(Observation(30, missing));
                    string xml = CampaignVictoryXmlCodec.Serialize(m);
                    int start = xml.IndexOf("<Events>", StringComparison.Ordinal);
                    int end = xml.IndexOf("</Events>", StringComparison.Ordinal) + "</Events>".Length;
                    string payload = xml.Substring(start, end - start).Replace("</Events>",
                        "<Claim path=\"" + path + "\" /></Events>");
                    RejectXml(Wrap(payload));
                });
            }

            for (int day = 0; day <= 35; day++) {
                int days = day;
                runner.Add("68B stability boundary " + days, delegate {
                    CampaignVictoryArcModel m = Ready(days);
                    PureAssert.AreEqual(Math.Min(days, 30), m.StableDays);
                    PureAssert.AreEqual(days >= 30, m.CanClaim(Paths[3]));
                    PureAssert.AreEqual(days == 0 ? 0 : days < 30 ? 1 : 2, m.GetStage(Paths[3]));
                });
            }
            runner.Add("68B stability gap and restart", delegate {
                CampaignVictoryArcModel m = Ready(29); m.Observe(Observation(30, -1));
                PureAssert.AreEqual(1, m.StableDays); PureAssert.IsFalse(m.CanClaim(Paths[3]));
                m.Observe(Observation(31, 12)); PureAssert.AreEqual(0, m.StableDays);
                for (int day = 32; day <= 61; day++) m.Observe(Observation(day, -1));
                PureAssert.AreEqual(30, m.StableDays); PureAssert.IsTrue(m.CanClaim(Paths[3]));
            });
            runner.Add("68B masks require matching nations", delegate {
                CampaignVictoryArcModel m = new CampaignVictoryArcModel();
                m.Observe(new CampaignVictoryObservation(0, 1, 2, false, 0, 0, false, 0, 0, 0, 0, 0, false, false));
                PureAssert.AreEqual(0, m.GetStage(Paths[0]));
                m.Observe(new CampaignVictoryObservation(1, 2, 2, false, 0, 0, false, 0, 0, 0, 0, 0, false, false));
                PureAssert.AreEqual(1, m.GetStage(Paths[0]));
            });
            runner.Add("68B order and invalid paths", delegate {
                CampaignVictoryArcModel m = Ready(1); string before = CampaignVictoryXmlCodec.Serialize(m);
                PureAssert.Throws<ArgumentNullException>(delegate { m.Observe(null); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.Observe(Observation(0, -1)); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.GetStage((CampaignVictoryPath)(-1)); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.CanClaim((CampaignVictoryPath)4); });
                PureAssert.AreEqual(before, CampaignVictoryXmlCodec.Serialize(m));
            });

            string baseXml = CampaignVictoryXmlCodec.Serialize(Ready(2));
            string[] tampered = {
                baseXml.Replace("version=\"1\"", "version=\"2\""),
                baseXml.Replace("CampaignVictory", "WrongRoot"),
                baseXml.Replace("StateDigest=\"", "StateDigest=\"0"),
                baseXml.Replace("<Events>", "<Events extra=\"1\">"),
                baseXml.Replace("<Events>", "<Events><!--x-->"),
                baseXml.Replace("<Events>", "<Events> "),
                baseXml.Replace("<Events>", "<Events><Unknown />"),
                baseXml.Replace("<Observe ", "<Observe extra=\"1\" "),
                baseXml.Replace("day=\"0\"", "day=\"1\""),
                baseXml.Replace("day=\"0\"", "day=\"00\""),
                baseXml.Replace("allied=\"63\"", "allied=\"64\""),
                baseXml.Replace("peaceful=\"63\"", "peaceful=\"-1\""),
                baseXml.Replace("council=\"1\"", "council=\"true\""),
                baseXml.Replace("nodes=\"2\"", "nodes=\"0\""),
                baseXml.Replace("unpurified=\"0\"", "unpurified=\"3\""),
                baseXml.Replace("containment=\"1\"", "containment=\"0\""),
                baseXml.Replace("cultures=\"63\"", "cultures=\"62\""),
                baseXml.Replace("relics=\"1\"", "relics=\"0\""),
                baseXml.Replace("research=\"1\"", "research=\"0\""),
                baseXml.Replace("direct=\"1\"", "direct=\"0\""),
                baseXml.Replace("delegated=\"1\"", "delegated=\"0\""),
                baseXml.Replace("tier4=\"1\"", "tier4=\"2\""),
                baseXml.Replace("stable=\"1\"", "stable=\"0\""),
                baseXml.Replace("<Events>", "<Events><Claim path=\"SixNationCoalitionUnity\" />"),
                baseXml.Replace("</Events>", "</Events><Events />"),
                "<!DOCTYPE x [<!ENTITY x SYSTEM 'file:///C:/x'>]><x>&x;</x>",
                Wrap("<Events><Claim path=\"0\" /></Events>"),
                Wrap("<Events><Claim path=\"SixNationCoalitionUnity\" /></Events>"),
                Wrap("<Events><Claim path=\"ProsperousSphereMetropolis\" /></Events>"),
                Wrap("<Events><Observe day=\"0\" /></Events>")
            };
            for (int i = 0; i < tampered.Length; i++) {
                int caseNumber = i; string xml = tampered[i];
                runner.Add("68B XML tamper " + caseNumber, delegate { RejectXml(xml); });
            }
            for (int i = 0; i < Paths.Length; i++) {
                CampaignVictoryPath path = Paths[i];
                runner.Add("68B forged signed claim " + path, delegate {
                    string xml = CampaignVictoryXmlCodec.Serialize(Ready(1));
                    int start = xml.IndexOf("<Events>", StringComparison.Ordinal);
                    int end = xml.IndexOf("</Events>", StringComparison.Ordinal) + "</Events>".Length;
                    string payload = xml.Substring(start, end - start).Replace("</Events>", "<Claim path=\"" + path + "\" /></Events>");
                    RejectXml(Wrap(payload));
                });
                runner.Add("68B claimed XML replay " + path, delegate {
                    CampaignVictoryArcModel m = Ready(30); m.Claim(path);
                    string xml = CampaignVictoryXmlCodec.Serialize(m);
                    CampaignVictoryArcModel copy = CampaignVictoryXmlCodec.Deserialize(xml);
                    PureAssert.AreEqual(xml, CampaignVictoryXmlCodec.Serialize(copy));
                    PureAssert.AreEqual(3, copy.GetStage(path)); PureAssert.AreEqual(29, copy.GetClaimDay(path));
                    PureAssert.AreEqual(m.CreateEpilogue(path, "ja").Summary, copy.CreateEpilogue(path, "ja").Summary);
                    string forged = xml.Replace("</Events>", "<Claim path=\"" + path + "\" /></Events>");
                    int start = forged.IndexOf("<Events>", StringComparison.Ordinal);
                    int end = forged.IndexOf("</Events>", StringComparison.Ordinal) + "</Events>".Length;
                    RejectXml(Wrap(forged.Substring(start, end - start)));
                });
            }
        }
    }
}
