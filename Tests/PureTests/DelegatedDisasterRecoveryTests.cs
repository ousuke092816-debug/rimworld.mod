using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class DelegatedDisasterRecoveryTests
    {
        private const DisasterCondition All = DisasterCondition.Raid | DisasterCondition.ToxicFallout | DisasterCondition.SolarFlare | DisasterCondition.ColdSnap | DisasterCondition.MedicineDepletion;

        private static void Add(TestSuiteRunner runner, string name, Action action)
        { runner.Add("disaster recovery " + name, action); }

        private static DelegatedDisasterRecoveryModel Fixture()
        {
            DelegatedDisasterRecoveryModel m = new DelegatedDisasterRecoveryModel(20, 15, 10, All);
            m.Hold("food", RecoveryResource.Food, 4, 10);
            m.Hold("med", RecoveryResource.Medicine, 3, 20);
            m.Hold("fuel", RecoveryResource.Fuel, 2, 30);
            m.CommitWithEvidence("med", "proof");
            m.CancelAndReleaseReservation("fuel");
            m.AdvanceTo(1);
            return m;
        }

        private static void Reject(string xml)
        {
            try { DisasterRecoveryXmlCodec.Decode(xml); }
            catch (FormatException) { return; }
            catch (XmlException) { return; }
            catch (ArgumentException) { return; }
            catch (InvalidOperationException) { return; }
            throw new Exception("Corrupt XML was accepted");
        }

        private static string Rehash(XmlDocument doc)
        {
            string state = doc.DocumentElement.FirstChild.OuterXml;
            StringBuilder hash = new StringBuilder();
            using (SHA256 sha = SHA256.Create())
                foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(state))) hash.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            doc.DocumentElement.SetAttribute("digest", hash.ToString());
            return doc.OuterXml;
        }

        private static void Tamper(TestSuiteRunner runner, string name, Action<XmlDocument> edit, bool rehash)
        {
            Add(runner, "reject XML " + name, delegate {
                XmlDocument doc = new XmlDocument(); doc.PreserveWhitespace = true;
                doc.LoadXml(DisasterRecoveryXmlCodec.Encode(Fixture()));
                edit(doc); Reject(rehash ? Rehash(doc) : doc.OuterXml);
            });
        }

        private static XmlElement State(XmlDocument doc) { return (XmlElement)doc.DocumentElement.FirstChild; }
        private static XmlElement Order(XmlDocument doc, string id)
        { return (XmlElement)State(doc).SelectSingleNode("Order[@id='" + id + "']"); }

        public static void Register(TestSuiteRunner runner)
        {
            for (int maskValue = 0; maskValue < 32; maskValue++)
            {
                int mask = maskValue;
                Add(runner, "condition combination " + mask, delegate {
                    DelegatedDisasterRecoveryModel m = new DelegatedDisasterRecoveryModel(3, 2, 1, (DisasterCondition)mask);
                    PureAssert.AreEqual((DisasterCondition)mask, m.Conditions);
                    string xml = DisasterRecoveryXmlCodec.Encode(m);
                    PureAssert.AreEqual(xml, DisasterRecoveryXmlCodec.Encode(DisasterRecoveryXmlCodec.Decode(xml)));
                    if (mask == 0) PureAssert.Throws<InvalidOperationException>(delegate { m.Ration(new RationRequest[0]); });
                    else PureAssert.AreEqual(0, m.Ration(new RationRequest[0]).Count);
                });
            }

            for (int resourceValue = 0; resourceValue < 3; resourceValue++)
            {
                RecoveryResource resource = (RecoveryResource)resourceValue;
                for (int amountValue = 1; amountValue <= 12; amountValue++)
                {
                    int amount = amountValue;
                    Add(runner, "reservation and commit " + resource + " " + amount, delegate {
                        DelegatedDisasterRecoveryModel m = new DelegatedDisasterRecoveryModel(20, 20, 20, All);
                        m.Hold("order", resource, amount, 5);
                        PureAssert.AreEqual(20, m.OnHand(resource)); PureAssert.AreEqual(amount, m.Reserved(resource));
                        PureAssert.AreEqual(20 - amount, m.Available(resource));
                        m.CommitWithEvidence("order", "receipt");
                        PureAssert.AreEqual(20 - amount, m.OnHand(resource)); PureAssert.AreEqual(0, m.Reserved(resource));
                        PureAssert.AreEqual(20, m.OnHand(resource) + amount);
                        string before = DisasterRecoveryXmlCodec.Encode(m);
                        PureAssert.Throws<InvalidOperationException>(delegate { m.CommitWithEvidence("order", "receipt"); });
                        PureAssert.AreEqual(before, DisasterRecoveryXmlCodec.Encode(m));
                    });
                    Add(runner, "expiry releases " + resource + " " + amount, delegate {
                        DelegatedDisasterRecoveryModel m = new DelegatedDisasterRecoveryModel(20, 20, 20, All);
                        m.Hold("old", resource, amount, 5); m.AdvanceTo(4);
                        PureAssert.AreEqual(amount, m.Reserved(resource)); m.AdvanceTo(5);
                        PureAssert.AreEqual(0, m.Reserved(resource)); PureAssert.AreEqual(20, m.Available(resource));
                        PureAssert.AreEqual(RecoveryOrderState.Cancelled, m.Orders[0].State);
                        m.Hold("replacement", resource, 20, 6); m.CancelAndReleaseReservation("replacement");
                        PureAssert.AreEqual(0, m.AuditLeakedLocks()); PureAssert.AreEqual(20, m.OnHand(resource));
                        string before = DisasterRecoveryXmlCodec.Encode(m);
                        PureAssert.Throws<InvalidOperationException>(delegate { m.CancelAndReleaseReservation("replacement"); });
                        m.AdvanceTo(5); PureAssert.AreEqual(before, DisasterRecoveryXmlCodec.Encode(m));
                    });
                }
            }

            for (int value = 0; value < 24; value++)
            {
                int n = value;
                Add(runner, "five way crisis recovery " + n, delegate {
                    int food = 8 + n, medicine = 5 + n, fuel = 4 + n;
                    DelegatedDisasterRecoveryModel m = new DelegatedDisasterRecoveryModel(food, medicine, fuel, All);
                    m.Hold("unresolved", RecoveryResource.Food, 4, 10);
                    m.Hold("medical", RecoveryResource.Medicine, 3, 20);
                    m.Hold("energy", RecoveryResource.Fuel, 2, 30);
                    m.CommitWithEvidence("medical", "delivered");
                    RationRequest[] requests = { new RationRequest("adult", false, false, 100), new RationRequest("child", false, true, 2), new RationRequest("injured_child", true, true, 2) };
                    var grants = m.Ration(requests);
                    PureAssert.AreEqual("injured_child", grants[0].Id); PureAssert.AreEqual(2, grants[0].Quantity);
                    PureAssert.AreEqual("child", grants[1].Id); PureAssert.AreEqual(2, grants[1].Quantity);
                    PureAssert.AreEqual("adult", grants[2].Id); PureAssert.AreEqual(food - 8, grants[2].Quantity);
                    PureAssert.AreEqual(4, m.OnHand(RecoveryResource.Food)); PureAssert.AreEqual(0, m.Available(RecoveryResource.Food));
                    PureAssert.AreEqual(medicine - 3, m.OnHand(RecoveryResource.Medicine));
                    m.AdvanceTo(10); PureAssert.AreEqual(4, m.Available(RecoveryResource.Food));
                    m.Hold("retry", RecoveryResource.Food, 4, 11); m.CommitWithEvidence("retry", "delivered");
                    m.SetConditions(DisasterCondition.None); m.Reconcile();
                    PureAssert.IsTrue(m.Reconciled); PureAssert.AreEqual(0, m.AuditLeakedLocks());
                    foreach (RecoveryResource r in new RecoveryResource[] { RecoveryResource.Food, RecoveryResource.Medicine, RecoveryResource.Fuel })
                    { PureAssert.AreEqual(0, m.Reserved(r)); PureAssert.IsTrue(m.OnHand(r) >= 0); }
                    PureAssert.AreEqual(0, m.OnHand(RecoveryResource.Food)); PureAssert.AreEqual(fuel, m.OnHand(RecoveryResource.Fuel));
                    string xml = DisasterRecoveryXmlCodec.Encode(m);
                    PureAssert.AreEqual(xml, DisasterRecoveryXmlCodec.Encode(DisasterRecoveryXmlCodec.Decode(xml)));
                    PureAssert.Throws<InvalidOperationException>(delegate { m.Reconcile(); });
                    PureAssert.AreEqual(xml, DisasterRecoveryXmlCodec.Encode(m));
                });
            }

            for (int value = 0; value < 16; value++)
            {
                int n = value;
                Add(runner, "round trip continuation " + n, delegate {
                    DelegatedDisasterRecoveryModel m = Fixture(); m.AddStock(RecoveryResource.Food, n + 1);
                    string xml = DisasterRecoveryXmlCodec.Encode(m);
                    DelegatedDisasterRecoveryModel copy = DisasterRecoveryXmlCodec.Decode(xml);
                    PureAssert.AreEqual(xml, DisasterRecoveryXmlCodec.Encode(copy));
                    m.AdvanceTo(10); copy.AdvanceTo(10);
                    m.SetConditions(DisasterCondition.None); copy.SetConditions(DisasterCondition.None);
                    m.Reconcile(); copy.Reconcile();
                    PureAssert.AreEqual(DisasterRecoveryXmlCodec.Encode(m), DisasterRecoveryXmlCodec.Encode(copy));
                });
            }

            Tamper(runner, "stock checksum", delegate(XmlDocument d) { State(d).SetAttribute("food", "21"); }, false);
            Tamper(runner, "digest", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("digest", new string('0', 64)); }, false);
            Tamper(runner, "extra root attribute", delegate(XmlDocument d) { d.DocumentElement.SetAttribute("extra", "x"); }, true);
            Tamper(runner, "extra state attribute", delegate(XmlDocument d) { State(d).SetAttribute("extra", "x"); }, true);
            Tamper(runner, "extra order attribute", delegate(XmlDocument d) { Order(d, "food").SetAttribute("extra", "x"); }, true);
            Tamper(runner, "version", delegate(XmlDocument d) { State(d).SetAttribute("version", "2"); }, true);
            Tamper(runner, "unknown condition", delegate(XmlDocument d) { State(d).SetAttribute("conditions", "32"); }, true);
            Tamper(runner, "negative stock", delegate(XmlDocument d) { State(d).SetAttribute("food", "-1"); }, true);
            Tamper(runner, "overflow stock", delegate(XmlDocument d) { State(d).SetAttribute("food", "2147483648"); }, true);
            Tamper(runner, "missing stock", delegate(XmlDocument d) { State(d).RemoveAttribute("food"); }, true);
            Tamper(runner, "invalid reconciliation flag", delegate(XmlDocument d) { State(d).SetAttribute("reconciled", "2"); }, true);
            Tamper(runner, "reconciled with crisis", delegate(XmlDocument d) { State(d).SetAttribute("reconciled", "1"); }, true);
            Tamper(runner, "expired hold", delegate(XmlDocument d) { Order(d, "food").SetAttribute("deadline", "1"); }, true);
            Tamper(runner, "over-reservation", delegate(XmlDocument d) { Order(d, "food").SetAttribute("quantity", "21"); }, true);
            Tamper(runner, "zero quantity", delegate(XmlDocument d) { Order(d, "food").SetAttribute("quantity", "0"); }, true);
            Tamper(runner, "invalid resource", delegate(XmlDocument d) { Order(d, "food").SetAttribute("resource", "3"); }, true);
            Tamper(runner, "invalid state", delegate(XmlDocument d) { Order(d, "food").SetAttribute("state", "3"); }, true);
            Tamper(runner, "invalid id", delegate(XmlDocument d) { Order(d, "food").SetAttribute("id", "bad-id"); }, true);
            Tamper(runner, "missing evidence", delegate(XmlDocument d) { Order(d, "med").RemoveAttribute("evidence"); }, true);
            Tamper(runner, "unexpected evidence", delegate(XmlDocument d) { Order(d, "food").SetAttribute("evidence", "proof"); }, true);
            Tamper(runner, "duplicate order", delegate(XmlDocument d) { State(d).AppendChild(Order(d, "food").CloneNode(true)); }, true);
            Tamper(runner, "unknown child", delegate(XmlDocument d) { State(d).AppendChild(d.CreateElement("Other")); }, true);
            Tamper(runner, "nested child", delegate(XmlDocument d) { Order(d, "food").AppendChild(d.CreateElement("Other")); }, true);
            Tamper(runner, "noncanonical number", delegate(XmlDocument d) { State(d).SetAttribute("food", "020"); }, true);
            Add(runner, "reject DTD", delegate { Reject("<!DOCTYPE Recovery [<!ENTITY x 'x'>]><Recovery>&x;</Recovery>"); });
            Add(runner, "reject null XML", delegate { Reject(null); });

            Add(runner, "failed operations preserve state", delegate {
                DelegatedDisasterRecoveryModel m = Fixture(); string before = DisasterRecoveryXmlCodec.Encode(m);
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.Hold("too_much", RecoveryResource.Food, 17, 5); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.AdvanceTo(0); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.Reconcile(); });
                PureAssert.Throws<ArgumentException>(delegate { m.CommitWithEvidence("food", "bad-proof"); });
                PureAssert.AreEqual(before, DisasterRecoveryXmlCodec.Encode(m));
            });
            Add(runner, "reconcile releases outstanding reservations", delegate {
                DelegatedDisasterRecoveryModel m = Fixture(); m.SetConditions(DisasterCondition.None); m.Reconcile();
                PureAssert.AreEqual(0, m.AuditLeakedLocks()); PureAssert.AreEqual(0, m.Reserved(RecoveryResource.Food));
                PureAssert.AreEqual(20, m.OnHand(RecoveryResource.Food)); PureAssert.AreEqual(RecoveryOrderState.Cancelled, m.Orders[0].State);
            });
        }
    }
}
