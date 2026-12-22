using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class ConvoyScheduleOptimizerTests
    {
        private static void Add(TestSuiteRunner runner, string name, Action test)
        { runner.Add("convoy optimizer " + name, test); }

        private static ConvoyScheduleOptimizerModel Simple(int available, int target, int capacity, long horizon, bool winter, int multiplier)
        {
            return new ConvoyScheduleOptimizerModel(horizon,
                new ConvoySiteStock[] { new ConvoySiteStock("source", ConvoySiteKind.DirectCity, "food", available, 2, 5, 2, 3), new ConvoySiteStock("dest", ConvoySiteKind.DelegatedSite, "food", 0, 0, target, 2, 3) },
                new ConvoyCaravan[] { new ConvoyCaravan("wagon", "source", capacity * 2, capacity * 3, 0) },
                new ConvoyPeriodicRoute[] { new ConvoyPeriodicRoute("route", "source", "dest", "food", 0, 4, 2, winter, multiplier) });
        }

        private static ConvoyScheduleOptimizerModel Competition(bool reverse)
        {
            List<ConvoySiteStock> stocks = new List<ConvoySiteStock> {
                new ConvoySiteStock("source", ConvoySiteKind.DirectCity, "food", 25, 2, 5, 2, 1),
                new ConvoySiteStock("alpha", ConvoySiteKind.DelegatedSite, "food", 0, 0, 12, 2, 1),
                new ConvoySiteStock("beta", ConvoySiteKind.DirectCity, "food", 0, 0, 12, 2, 1) };
            List<ConvoyCaravan> fleet = new List<ConvoyCaravan> { new ConvoyCaravan("one", "source", 8, 3, 0), new ConvoyCaravan("two", "source", 100, 4, 0) };
            List<ConvoyPeriodicRoute> routes = new List<ConvoyPeriodicRoute> { new ConvoyPeriodicRoute("b", "source", "beta", "food", 0, 4, 2, false, 15000), new ConvoyPeriodicRoute("a", "source", "alpha", "food", 0, 4, 2, false, 15000) };
            if (reverse) { stocks.Reverse(); fleet.Reverse(); routes.Reverse(); }
            return new ConvoyScheduleOptimizerModel(12, stocks, fleet, routes);
        }

        private static void RejectXml(string xml)
        {
            try { ConvoyScheduleXmlCodec.Deserialize(xml); }
            catch (FormatException) { return; }
            catch (XmlException) { return; }
            catch (ArgumentException) { return; }
            catch (OverflowException) { return; }
            throw new Exception("Invalid schedule XML was accepted");
        }

        private static string Rehash(XmlDocument doc)
        {
            XmlElement root = doc.DocumentElement;
            root.RemoveAttribute("StateDigest");
            string body = doc.OuterXml;
            StringBuilder hash = new StringBuilder();
            using (SHA256 sha = SHA256.Create())
                foreach (byte value in sha.ComputeHash(Encoding.UTF8.GetBytes(body))) hash.Append(value.ToString("x2", CultureInfo.InvariantCulture));
            root.SetAttribute("StateDigest", hash.ToString());
            return doc.OuterXml;
        }

        private static void Tamper(TestSuiteRunner runner, string element, string attribute, string value, bool rehash)
        {
            Add(runner, "XML rejects " + element + "." + attribute + (rehash ? " rehashed" : " stale digest"), delegate {
                XmlDocument doc = new XmlDocument(); doc.LoadXml(ConvoyScheduleXmlCodec.Serialize(Competition(false)));
                XmlElement node = element == "root" ? doc.DocumentElement : (XmlElement)doc.DocumentElement.SelectSingleNode(element);
                PureAssert.IsNotNull(node);
                PureAssert.AreNotEqual(value, node.GetAttribute(attribute));
                node.SetAttribute(attribute, value);
                RejectXml(rehash ? Rehash(doc) : doc.OuterXml);
            });
        }

        private static void CheckRoundTrip(ConvoyScheduleOptimizerModel model)
        {
            string xml = ConvoyScheduleXmlCodec.Serialize(model);
            ConvoyScheduleOptimizerModel restored = ConvoyScheduleXmlCodec.Deserialize(xml);
            PureAssert.AreEqual(xml, ConvoyScheduleXmlCodec.Serialize(restored));
            PureAssert.AreEqual(model.StateDigest, restored.StateDigest);
            PureAssert.AreEqual(model.Dispatches.Count, restored.Dispatches.Count);
            PureAssert.AreEqual(model.Bottlenecks.Count, restored.Bottlenecks.Count);
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int n = 0; n < 64; n++) {
                int amount = n;
                Add(runner, "surplus and deficit sweep " + amount, delegate {
                    ConvoyScheduleOptimizerModel model = Simple(amount, 40, 3, 12, false, 10000);
                    int sent = 0; long previousReturn = 0;
                    foreach (ConvoyDispatch dispatch in model.Dispatches) {
                        PureAssert.IsTrue(dispatch.DepartureTick >= previousReturn);
                        PureAssert.IsTrue(dispatch.Quantity > 0 && dispatch.Quantity <= 3);
                        PureAssert.AreEqual(dispatch.DepartureTick + 2, dispatch.ArrivalTick);
                        PureAssert.AreEqual(dispatch.DepartureTick + 4, dispatch.ReturnTick);
                        previousReturn = dispatch.ReturnTick; sent += dispatch.Quantity;
                    }
                    int expected = Math.Min(Math.Max(0, amount - 5), 12);
                    PureAssert.AreEqual(expected, sent);
                    int deficit = -1;
                    foreach (ConvoyBottleneck alert in model.Bottlenecks) if (alert.SiteId == "dest") deficit = alert.UnallocatedDeficit;
                    PureAssert.AreEqual(40 - expected, deficit);
                });
            }
            for (int n = 0; n < 24; n++) {
                int multiplier = 10000 + n * 1379;
                Add(runner, "winter ceiling and reuse " + multiplier, delegate {
                    ConvoyScheduleOptimizerModel model = Simple(100, 50, 1, 12, true, multiplier);
                    long oneWay = (2L * multiplier + 9999) / 10000;
                    long ready = 0;
                    foreach (ConvoyDispatch dispatch in model.Dispatches) {
                        PureAssert.IsTrue(dispatch.DepartureTick >= ready);
                        PureAssert.AreEqual(dispatch.DepartureTick + oneWay, dispatch.ArrivalTick);
                        PureAssert.AreEqual(dispatch.DepartureTick + 2 * oneWay, dispatch.ReturnTick);
                        ready = dispatch.ReturnTick;
                    }
                    int count = 0; long next = 0;
                    for (long tick = 0; tick <= 12; tick += 4) if (tick >= next) { count++; next = tick + 2 * oneWay; }
                    PureAssert.AreEqual(count, model.Dispatches.Count);
                });
            }
            for (int n = 0; n < 25; n++) {
                int seed = n;
                Add(runner, "XML round trip scenario " + seed, delegate {
                    CheckRoundTrip(Simple(seed * 2, seed + 1, 1 + seed % 5, seed % 13, seed % 2 == 0, 10000 + seed * 500));
                });
            }
            Add(runner, "empty XML round trip", delegate { CheckRoundTrip(new ConvoyScheduleOptimizerModel(0, new ConvoySiteStock[0], new ConvoyCaravan[0], new ConvoyPeriodicRoute[0])); });
            Add(runner, "competition XML round trip", delegate { CheckRoundTrip(Competition(false)); });
            Add(runner, "ordered competition conserves stock and vehicles", delegate {
                ConvoyScheduleOptimizerModel m = Competition(false);
                PureAssert.AreEqual(7, m.Dispatches.Count);
                PureAssert.AreEqual("a", m.Dispatches[0].RouteId); PureAssert.AreEqual("one", m.Dispatches[0].CaravanId);
                PureAssert.AreEqual(3, m.Dispatches[0].Quantity); PureAssert.AreEqual(4, m.Dispatches[1].Quantity);
                Dictionary<string, long> ready = new Dictionary<string, long>(); int sent = 0;
                foreach (ConvoyDispatch d in m.Dispatches) {
                    long previous; if (ready.TryGetValue(d.CaravanId, out previous)) PureAssert.IsTrue(d.DepartureTick >= previous);
                    ready[d.CaravanId] = d.ReturnTick; sent += d.Quantity;
                    PureAssert.IsTrue(d.Quantity <= (d.CaravanId == "one" ? 3 : 4));
                }
                PureAssert.AreEqual(20, sent); PureAssert.AreEqual(1, m.Bottlenecks.Count);
                PureAssert.AreEqual("beta", m.Bottlenecks[0].SiteId); PureAssert.AreEqual(4, m.Bottlenecks[0].UnallocatedDeficit);
            });
            Add(runner, "input permutation and repeat determinism", delegate {
                string xml = ConvoyScheduleXmlCodec.Serialize(Competition(false));
                PureAssert.AreEqual(xml, ConvoyScheduleXmlCodec.Serialize(Competition(true)));
                PureAssert.AreEqual(xml, ConvoyScheduleXmlCodec.Serialize(Competition(false)));
                PureAssert.AreEqual(64, Competition(false).StateDigest.Length);
            });
            Add(runner, "no routes alerts every unmet item", delegate {
                ConvoyScheduleOptimizerModel m = new ConvoyScheduleOptimizerModel(0, new ConvoySiteStock[] {
                    new ConvoySiteStock("a", ConvoySiteKind.DirectCity, "food", 0, 0, 4, 1, 1),
                    new ConvoySiteStock("b", ConvoySiteKind.DelegatedSite, "medicine", 2, 0, 5, 1, 1) }, new ConvoyCaravan[0], new ConvoyPeriodicRoute[0]);
                PureAssert.AreEqual(0, m.Dispatches.Count); PureAssert.AreEqual(2, m.Bottlenecks.Count);
                PureAssert.AreEqual(4, m.Bottlenecks[0].UnallocatedDeficit); PureAssert.AreEqual(3, m.Bottlenecks[1].UnallocatedDeficit);
            });
            Add(runner, "no capacity and late availability produce alert", delegate {
                ConvoySiteStock[] s = { new ConvoySiteStock("a", ConvoySiteKind.DirectCity, "x", 10, 0, 0, 2, 3), new ConvoySiteStock("b", ConvoySiteKind.DelegatedSite, "x", 0, 0, 5, 2, 3) };
                ConvoyScheduleOptimizerModel m = new ConvoyScheduleOptimizerModel(4, s, new ConvoyCaravan[] { new ConvoyCaravan("small", "a", 100, 2, 0), new ConvoyCaravan("late", "a", 100, 100, 5) }, new ConvoyPeriodicRoute[] { new ConvoyPeriodicRoute("r", "a", "b", "x", 0, 2, 1, false, 10000) });
                PureAssert.AreEqual(0, m.Dispatches.Count); PureAssert.AreEqual(5, m.Bottlenecks[0].UnallocatedDeficit);
            });
            Add(runner, "arrival after horizon still allocated", delegate {
                ConvoyScheduleOptimizerModel m = Simple(10, 2, 2, 0, true, 15000);
                PureAssert.AreEqual(1, m.Dispatches.Count); PureAssert.AreEqual(3L, m.Dispatches[0].ArrivalTick); PureAssert.AreEqual(0, m.Bottlenecks.Count);
            });
            Add(runner, "winter disabled ignores multiplier", delegate { PureAssert.AreEqual(2L, new ConvoyPeriodicRoute("r", "a", "b", "x", 0, 1, 2, false, 99999).OneWayTicks); });

            string[,] changes = {
                { "root", "version", "2" }, { "root", "horizon", "13" }, { "root", "StateDigest", "bad" },
                { "Stock", "site", "other" }, { "Stock", "kind", "8" }, { "Stock", "item", "other" }, { "Stock", "available", "1" },
                { "Stock", "reserve", "1" }, { "Stock", "target", "99" }, { "Stock", "weight", "5" }, { "Stock", "slots", "3" },
                { "Caravan", "id", "other" }, { "Caravan", "home", "other" }, { "Caravan", "weight", "7" }, { "Caravan", "slots", "9" }, { "Caravan", "ready", "1" },
                { "Route", "id", "other" }, { "Route", "source", "other" }, { "Route", "destination", "other" }, { "Route", "item", "other" },
                { "Route", "first", "1" }, { "Route", "interval", "5" }, { "Route", "travel", "3" }, { "Route", "winter", "TRUE" }, { "Route", "multiplier", "9999" },
                { "Dispatch", "route", "other" }, { "Dispatch", "caravan", "other" }, { "Dispatch", "quantity", "99" }, { "Dispatch", "departure", "1" }, { "Dispatch", "arrival", "99" }, { "Dispatch", "return", "99" },
                { "Bottleneck", "site", "other" }, { "Bottleneck", "item", "other" }, { "Bottleneck", "deficit", "99" }
            };
            for (int i = 0; i < changes.GetLength(0); i++) Tamper(runner, changes[i, 0], changes[i, 1], changes[i, 2], false);
            string[] computed = { "route", "caravan", "quantity", "departure", "arrival", "return" };
            foreach (string attribute in computed) Tamper(runner, "Dispatch", attribute, "999", true);
            Tamper(runner, "Bottleneck", "deficit", "999", true);
            Add(runner, "XML rejects DTD", delegate { RejectXml("<!DOCTYPE ConvoySchedule [<!ENTITY x SYSTEM 'file:///secret'>]><ConvoySchedule version='1' horizon='0'>&x;</ConvoySchedule>"); });
            Add(runner, "XML rejects unknown element", delegate { RejectXml(ConvoyScheduleXmlCodec.Serialize(Competition(false)).Replace("</ConvoySchedule>", "<Other /></ConvoySchedule>")); });
            Add(runner, "XML rejects extra attribute", delegate { RejectXml(ConvoyScheduleXmlCodec.Serialize(Competition(false)).Replace("<Stock ", "<Stock extra=\"x\" ")); });
            Add(runner, "XML rejects removed dispatch", delegate {
                XmlDocument doc = new XmlDocument(); doc.LoadXml(ConvoyScheduleXmlCodec.Serialize(Competition(false)));
                XmlNode dispatch = doc.DocumentElement.SelectSingleNode("Dispatch"); doc.DocumentElement.RemoveChild(dispatch); RejectXml(Rehash(doc));
            });
            Add(runner, "XML rejects comments", delegate { RejectXml(ConvoyScheduleXmlCodec.Serialize(Competition(false)).Replace("<Stock ", "<!--x--><Stock ")); });
            Add(runner, "XML rejects trailing whitespace", delegate { RejectXml(ConvoyScheduleXmlCodec.Serialize(Competition(false)) + " "); });
            Add(runner, "duplicate stock rejected", delegate { ConvoySiteStock s = new ConvoySiteStock("a", ConvoySiteKind.DirectCity, "x", 0, 0, 0, 1, 1); PureAssert.Throws<ArgumentException>(delegate { new ConvoyScheduleOptimizerModel(0, new ConvoySiteStock[] { s, s }, new ConvoyCaravan[0], new ConvoyPeriodicRoute[0]); }); });
            Add(runner, "duplicate caravan rejected", delegate { ConvoyScheduleOptimizerModel m = Competition(false); PureAssert.Throws<ArgumentException>(delegate { new ConvoyScheduleOptimizerModel(12, m.Stocks, new ConvoyCaravan[] { m.Caravans[0], m.Caravans[0] }, m.Routes); }); });
            Add(runner, "duplicate route rejected", delegate { ConvoyScheduleOptimizerModel m = Competition(false); PureAssert.Throws<ArgumentException>(delegate { new ConvoyScheduleOptimizerModel(12, m.Stocks, m.Caravans, new ConvoyPeriodicRoute[] { m.Routes[0], m.Routes[0] }); }); });
        }
    }
}
