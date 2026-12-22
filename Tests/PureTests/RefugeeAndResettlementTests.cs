using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class RefugeeAndResettlementTests
    {
        private static string N(int n) { return n.ToString(CultureInfo.InvariantCulture); }

        private static RefugeeAndResettlementModel Model()
        {
            RefugeeAndResettlementModel m = new RefugeeAndResettlementModel(12, 10, 8, 7);
            m.RegisterCity("city-a", "A & B", RefugeeCityStatus.Besieged);
            m.RegisterCity("city-b", "C: D", RefugeeCityStatus.Occupied);
            return m;
        }

        private static void Conserved(RefugeeAndResettlementModel m, long admitted)
        {
            RefugeeCity a = m.GetCity("A & B");
            RefugeeCity b = m.GetCity("C: D");
            PureAssert.AreEqual(admitted, m.TotalTracked);
            PureAssert.AreEqual(admitted, m.Hosted + m.Returned + m.Resettled + m.Lost);
            PureAssert.AreEqual(m.TotalTracked, a.TotalTracked + b.TotalTracked);
            PureAssert.AreEqual(m.Hosted, (long)a.Hosted + b.Hosted);
            PureAssert.AreEqual(m.Returned, (long)a.Returned + b.Returned);
            PureAssert.AreEqual(m.Resettled, (long)a.Resettled + b.Resettled);
            PureAssert.AreEqual(m.Lost, (long)a.Lost + b.Lost);
            PureAssert.AreEqual(8L, m.HostHeldPrisoners + m.HostReleasedPrisoners);
            PureAssert.AreEqual(7L, m.OtherHeldPrisoners + m.OtherReleasedPrisoners);
        }

        private static void Unchanged(RefugeeAndResettlementModel m, Action action)
        {
            string before = RefugeeResettlementXmlCodec.Serialize(m);
            PureAssert.Throws<InvalidOperationException>(action);
            PureAssert.AreEqual(before, RefugeeResettlementXmlCodec.Serialize(m));
        }

        private static string RichXml()
        {
            RefugeeAndResettlementModel m = Model();
            m.Admit("admit-a", "A & B", 5);
            m.Admit("admit-b", "C: D", 3);
            m.RecordLoss("loss", "A & B", 1);
            m.SetCityStatus("liberate", "A & B", RefugeeCityStatus.Liberated);
            m.Return("return", "A & B", 1, true);
            m.Resettle("resettle", "A & B", 1, true);
            m.SetCapacity("capacity", 15, 14);
            m.ProposeExchange("propose", "deal:1", "Faction & Co", 3, 2);
            m.AcceptExchange("accept", "deal:1", true, true);
            m.CompleteExchange("complete", "deal:1");
            m.ProposeExchange("propose2", "deal2", "Faction & Co", 1, 1);
            m.CancelExchange("cancel", "deal2");
            return RefugeeResettlementXmlCodec.Serialize(m);
        }

        private static string Rehash(string xml)
        {
            int start = xml.IndexOf(" digest=\"", StringComparison.Ordinal);
            int end = xml.IndexOf('"', start + 9);
            string payload = xml.Remove(start, end - start + 1);
            byte[] hash;
            using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(payload));
            string digest = BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            return payload.Insert(start, " digest=\"" + digest + "\"");
        }

        private static void RejectXml(string xml)
        {
            try { RefugeeResettlementXmlCodec.Deserialize(xml); }
            catch (ArgumentException) { return; }
            catch (FormatException) { return; }
            catch (InvalidOperationException) { return; }
            catch (OverflowException) { return; }
            catch (XmlException) { return; }
            throw new Exception("Invalid XML accepted");
        }

        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string name, Action test) { runner.Add("refugees/" + name, test); };

            // Independent occupancy/capacity cases exercise both limiting resources.
            for (int shelter = 0; shelter <= 5; shelter++) for (int food = 0; food <= 5; food++)
            {
                int s = shelter, f = food;
                add("capacity-" + N(s) + "-" + N(f), delegate {
                    RefugeeAndResettlementModel m = new RefugeeAndResettlementModel(s, f, 0, 0);
                    m.RegisterCity("city", "A", RefugeeCityStatus.Besieged);
                    int available = Math.Min(s, f);
                    PureAssert.AreEqual(available, m.AvailableCapacity);
                    if (available > 0) m.Admit("admit", "A", available);
                    PureAssert.AreEqual((long)available, m.Hosted);
                    PureAssert.AreEqual((long)available, m.TotalTracked);
                    PureAssert.AreEqual(available, m.GetCity("A").Goodwill);
                    PureAssert.AreEqual(0, m.AvailableCapacity);
                    Unchanged(m, delegate { m.Admit("blocked", "A", 1); });
                });
            }

            // Vary intake and all partitions; check the invariant after every transition.
            for (int count = 3; count <= 14; count++) for (int returned = 0; returned <= 2; returned++)
            {
                int c = count, r = returned;
                add("transitions-" + N(c) + "-" + N(r), delegate {
                    RefugeeAndResettlementModel m = Model();
                    m.SetCapacity("expand", 30, 30); Conserved(m, 0);
                    m.Admit("admit-a", "A & B", c); Conserved(m, c);
                    m.Admit("admit-b", "C: D", 2); Conserved(m, c + 2);
                    m.RecordLoss("loss", "A & B", 1); Conserved(m, c + 2);
                    m.SetCityStatus("occupied", "A & B", RefugeeCityStatus.Occupied); Conserved(m, c + 2);
                    m.SetCityStatus("liberate", "A & B", RefugeeCityStatus.Liberated); Conserved(m, c + 2);
                    if (r > 0) { m.Return("return", "A & B", r, true); Conserved(m, c + 2); }
                    int settled = c - 1 - r;
                    if (settled > 0) { m.Resettle("resettle", "A & B", settled, true); Conserved(m, c + 2); }
                    PureAssert.AreEqual(2L, m.Hosted);
                    PureAssert.AreEqual((long)r, m.Returned);
                    PureAssert.AreEqual((long)settled, m.Resettled);
                    PureAssert.AreEqual(1L, m.Lost);
                    PureAssert.AreEqual(c, m.GetCity("A & B").Goodwill);
                });
            }

            for (int host = 0; host <= 4; host++) for (int other = 0; other <= 4; other++)
            {
                if (host == 0 && other == 0) continue;
                int h = host, o = other;
                add("exchange-" + N(h) + "-" + N(o), delegate {
                    RefugeeAndResettlementModel m = Model();
                    m.Admit("intake", "A & B", 2); Conserved(m, 2);
                    m.ProposeExchange("propose", "deal", "Faction", h, o); Conserved(m, 2);
                    Unchanged(m, delegate { m.CompleteExchange("early", "deal"); });
                    Unchanged(m, delegate { m.AcceptExchange("one", "deal", false, true); });
                    Unchanged(m, delegate { m.AcceptExchange("two", "deal", true, false); });
                    m.AcceptExchange("accept", "deal", true, true); Conserved(m, 2);
                    m.CompleteExchange("complete", "deal"); Conserved(m, 2);
                    PureAssert.AreEqual(8 - h, m.HostHeldPrisoners);
                    PureAssert.AreEqual(7 - o, m.OtherHeldPrisoners);
                    PureAssert.IsTrue(m.GetAgreement("deal").Completed);
                    Unchanged(m, delegate { m.CompleteExchange("again", "deal"); });
                });
            }

            add("movement-rejections-and-capacity-reuse", delegate {
                RefugeeAndResettlementModel m = Model();
                m.Admit("admit", "A & B", 10); Conserved(m, 10);
                Unchanged(m, delegate { m.Return("early", "A & B", 1, true); });
                Unchanged(m, delegate { m.Resettle("early2", "A & B", 1, true); });
                Unchanged(m, delegate { m.SetCapacity("shrink-s", 9, 12); });
                Unchanged(m, delegate { m.SetCapacity("shrink-f", 12, 9); });
                Unchanged(m, delegate { m.RecordLoss("zero", "A & B", 0); });
                Unchanged(m, delegate { m.RecordLoss("too-many", "A & B", 11); });
                m.SetCityStatus("lib", "A & B", RefugeeCityStatus.Liberated); Conserved(m, 10);
                Unchanged(m, delegate { m.Return("no-consent", "A & B", 1, false); });
                Unchanged(m, delegate { m.Resettle("no-consent2", "A & B", 1, false); });
                Unchanged(m, delegate { m.Admit("lib-intake", "A & B", 1); });
                Unchanged(m, delegate { m.SetCityStatus("reverse", "A & B", RefugeeCityStatus.Occupied); });
                m.Return("return", "A & B", 3, true); Conserved(m, 10);
                m.Admit("reuse", "C: D", 3); Conserved(m, 13);
                PureAssert.AreEqual(0, m.AvailableCapacity);
            });

            add("competing-and-cancelled-agreements", delegate {
                RefugeeAndResettlementModel m = Model();
                m.ProposeExchange("p1", "one", "Faction", 6, 6);
                m.ProposeExchange("p2", "two", "Faction", 3, 2);
                Unchanged(m, delegate { m.ProposeExchange("different", "three", "Other", 1, 1); });
                Unchanged(m, delegate { m.ProposeExchange("empty", "three", "Faction", 0, 0); });
                m.AcceptExchange("a1", "one", true, true);
                m.AcceptExchange("a2", "two", true, true);
                m.CompleteExchange("done", "one"); Conserved(m, 0);
                Unchanged(m, delegate { m.CompleteExchange("insufficient", "two"); });
                m.CancelExchange("cancel", "two"); Conserved(m, 0);
                Unchanged(m, delegate { m.CompleteExchange("cancelled", "two"); });
                Unchanged(m, delegate { m.CancelExchange("again", "two"); });
                Unchanged(m, delegate { m.CancelExchange("completed", "one"); });
            });

            add("duplicate-keys-and-retry-after-reload", delegate {
                RefugeeAndResettlementModel m = Model();
                m.Admit("same", "A & B", 4); Conserved(m, 4);
                Unchanged(m, delegate { m.Admit("same", "A & B", 4); });
                Unchanged(m, delegate { m.SetCapacity("same", 20, 20); });
                m = RefugeeResettlementXmlCodec.Deserialize(RefugeeResettlementXmlCodec.Serialize(m));
                Unchanged(m, delegate { m.Admit("same", "A & B", 4); });
                Unchanged(m, delegate { m.RegisterCity("city-a", "new", RefugeeCityStatus.Occupied); });
                Conserved(m, 4);
                Unchanged(m, delegate { m.Admit("retry", "A & B", 100); });
                m.Admit("retry", "A & B", 1); Conserved(m, 5);
            });

            add("long-population-and-overflow-atomicity", delegate {
                RefugeeAndResettlementModel m = Model();
                m.SetCapacity("big", Int32.MaxValue, Int32.MaxValue);
                m.Admit("max", "A & B", Int32.MaxValue); Conserved(m, Int32.MaxValue);
                m.RecordLoss("loss", "A & B", Int32.MaxValue); Conserved(m, Int32.MaxValue);
                m.Admit("max2", "C: D", Int32.MaxValue); Conserved(m, 2L * Int32.MaxValue);
                m.RecordLoss("loss2", "C: D", 1); Conserved(m, 2L * Int32.MaxValue);
                string before = m.StateDigest;
                PureAssert.Throws<OverflowException>(delegate { m.Admit("overflow", "A & B", 1); });
                PureAssert.AreEqual(before, m.StateDigest); Conserved(m, 2L * Int32.MaxValue);
            });

            for (int count = 0; count <= 20; count++)
            {
                int c = count;
                add("xml-roundtrip-" + N(c), delegate {
                    RefugeeAndResettlementModel m = Model();
                    m.SetCapacity("capacity", 30, 30);
                    if (c > 0) m.Admit("admit", "A & B", c);
                    if (c > 1) m.RecordLoss("loss", "A & B", 1);
                    string xml = RefugeeResettlementXmlCodec.Serialize(m);
                    RefugeeAndResettlementModel copy = RefugeeResettlementXmlCodec.Deserialize(xml);
                    PureAssert.AreEqual(xml, RefugeeResettlementXmlCodec.Serialize(copy));
                    PureAssert.AreEqual(m.StateDigest, copy.StateDigest);
                    PureAssert.AreEqual(c, copy.GetCity("A & B").Goodwill);
                    Conserved(copy, c);
                    copy.SetCityStatus("lib", "A & B", RefugeeCityStatus.Liberated);
                    if (copy.Hosted > 0) copy.Return("return", "A & B", (int)copy.Hosted, true);
                    Conserved(copy, c);
                    PureAssert.AreEqual((long)(c > 1 ? c - 1 : c), m.Hosted);
                });
            }

            add("xml-full-history", delegate {
                string xml = RichXml();
                RefugeeAndResettlementModel m = RefugeeResettlementXmlCodec.Deserialize(xml);
                PureAssert.AreEqual(xml, RefugeeResettlementXmlCodec.Serialize(m));
                Conserved(m, 8);
                PureAssert.AreEqual(5, m.GetCity("A & B").Goodwill);
                PureAssert.IsTrue(m.GetAgreement("deal:1").Completed);
                PureAssert.IsTrue(m.GetAgreement("deal2").Cancelled);
                PureAssert.AreEqual("Faction & Co", m.ExchangeCounterparty);
            });

            string[] from = {
                "version=\"1\"", "shelter=\"12\"", "food=\"10\"", "hostPrisoners=\"8\"", "otherPrisoners=\"7\"",
                "digest=\"", "type=\"city\"", "key=\"city-a\"", "subject=\"A &amp; B\"", "a=\"5\"",
                "b=\"0\"", "<event ", "<refugeeState ", "type=\"return\"", "type=\"complete\"",
                "type=\"propose\"", "subject=\"6:deal:1Faction &amp; Co\"", "key=\"admit-a\"", "</refugeeState>", "<refugeeState"
            };
            string[] to = {
                "version=\"2\"", "shelter=\"13\"", "food=\"11\"", "hostPrisoners=\"9\"", "otherPrisoners=\"8\"",
                "digest=\"0", "type=\"unknown\"", "key=\"city-b\"", "subject=\"unknown\"", "a=\"4\"",
                "b=\"1\"", "<event extra=\"1\" ", "<refugeeState extra=\"1\" ", "type=\"admit\"", "type=\"cancel\"",
                "type=\"bogus\"", "subject=\"99:deal:1Faction &amp; Co\"", "key=\"city-a\"", "<unexpected /></refugeeState>", "<other"
            };
            for (int i = 0; i < from.Length; i++)
            {
                int index = i;
                add("xml-tamper-" + N(index), delegate {
                    string xml = RichXml();
                    PureAssert.IsTrue(xml.Contains(from[index]));
                    RejectXml(xml.Replace(from[index], to[index]));
                });
            }

            string[] replayFrom = { "a=\"5\"", "type=\"return\"", "type=\"complete\"", "key=\"admit-a\"", "b=\"0\"", "subject=\"6:deal:1Faction &amp; Co\"" };
            string[] replayTo = { "a=\"50\"", "type=\"admit\"", "type=\"accept\"", "key=\"city-a\"", "b=\"1\"", "subject=\"99:deal:1Faction &amp; Co\"" };
            for (int i = 0; i < replayFrom.Length; i++)
            {
                int index = i;
                add("xml-rehashed-tamper-" + N(index), delegate {
                    string xml = RichXml();
                    PureAssert.IsTrue(xml.Contains(replayFrom[index]));
                    RejectXml(Rehash(xml.Replace(replayFrom[index], replayTo[index])));
                });
            }
            add("xml-rehashed-valid-history-is-not-authentication", delegate {
                string xml = RichXml();
                string altered = Rehash(xml.Replace("type=\"complete\"", "type=\"cancel\""));
                RefugeeAndResettlementModel m = RefugeeResettlementXmlCodec.Deserialize(altered);
                PureAssert.IsTrue(m.GetAgreement("deal:1").Cancelled);
                PureAssert.IsFalse(m.GetAgreement("deal:1").Completed);
                Conserved(m, 8);
            });
            add("xml-dtd-rejected", delegate { RejectXml("<!DOCTYPE refugeeState [<!ENTITY x SYSTEM 'file:///C:/secret'>]>" + RichXml()); });
            add("xml-trailing-space-rejected", delegate { RejectXml(RichXml() + " "); });
            add("xml-truncated-rejected", delegate { string xml = RichXml(); RejectXml(xml.Substring(0, xml.Length - 2)); });
            add("xml-null-rejected", delegate { PureAssert.Throws<ArgumentNullException>(delegate { RefugeeResettlementXmlCodec.Deserialize(null); }); });
        }
    }
}
