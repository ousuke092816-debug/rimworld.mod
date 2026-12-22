using System;
using System.Collections.Generic;
using Inheritance.Colony;

namespace Inheritance.PureTests
{
    public static class DirectMapInventoryBridgeContractTests
    {
        private static DirectMapInventoryBridgeContract State(string map, DirectMapStock[] stocks, DirectMapResearch[] research)
        { return new DirectMapInventoryBridgeContract(map, stocks, research); }
        private static DirectMapStock Stock(string id, string def, int count, int reserved, int transit, bool forbidden, bool local, bool pile)
        { return new DirectMapStock(id, def, count, reserved, transit, forbidden, local, pile); }
        private static DirectMapInventoryBridgeContract Sample()
        {
            return State("map-A", new DirectMapStock[] {
                Stock("a", "Steel", 20, 3, 2, false, true, true),
                Stock("b", "Steel", 7, 0, 0, false, false, true),
                Stock("c", "Wood", 4, 0, 0, false, true, true)
            }, new DirectMapResearch[] { new DirectMapResearch("Electricity", 12.5f, false), new DirectMapResearch("Smithing", 50f, true) });
        }
        private static void Reject(string xml)
        {
            bool rejected = false;
            try { DirectMapBridgeXmlCodec.Read(xml); }
            catch (FormatException) { rejected = true; }
            catch (ArgumentException) { rejected = true; }
            catch (System.Xml.XmlException) { rejected = true; }
            catch (OverflowException) { rejected = true; }
            PureAssert.IsTrue(rejected);
        }
        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string name, Action action) { runner.Add("direct-map-bridge/" + name, action); };
            for (int count = 1; count <= 8; count++) for (int reserved = 0; reserved <= count; reserved++)
            {
                int c = count, r = reserved;
                add("reservation-" + c + "-" + r, delegate {
                    DirectMapInventoryBridgeContract state = State("local", new DirectMapStock[] { Stock("s", "Steel", c, r, 0, false, true, true) }, new DirectMapResearch[0]);
                    PureAssert.AreEqual((long)(c - r), state.LocalCraftingMaterial("Steel"));
                    PureAssert.AreEqual(c == r ? 0 : 1, state.CaravanReadyStock().Count);
                    if (c != r) { DirectMapStock ready = state.CaravanReadyStock()[0]; PureAssert.AreEqual(c - r, ready.Count); PureAssert.AreEqual(0, ready.Reserved); PureAssert.AreEqual(0, ready.InTransit); }
                });
            }
            for (int reserved = 0; reserved <= 5; reserved++) for (int transit = 0; transit <= 5; transit++)
            {
                int r = reserved, t = transit;
                add("overlapping-exclusions-" + r + "-" + t, delegate {
                    DirectMapStock s = Stock("s", "Steel", 5, r, t, false, true, true);
                    DirectMapInventoryBridgeContract state = State("map", new DirectMapStock[] { s }, new DirectMapResearch[0]);
                    int expected = Math.Max(0, 5 - r - t);
                    PureAssert.AreEqual(expected, s.Available); PureAssert.AreEqual((long)expected, state.LocalCraftingMaterial("Steel"));
                    PureAssert.AreEqual(expected == 0 ? 0 : 1, state.CaravanReadyStock().Count);
                });
            }
            for (int mask = 0; mask < 8; mask++)
            {
                int flags = mask;
                add("eligibility-" + flags, delegate {
                    bool forbidden = (flags & 1) != 0, local = (flags & 2) != 0, pile = (flags & 4) != 0;
                    DirectMapStock s = Stock("s", "Steel", 9, 2, 1, forbidden, local, pile);
                    DirectMapInventoryBridgeContract state = State("map", new DirectMapStock[] { s }, new DirectMapResearch[0]);
                    int expected = !forbidden && local && pile ? 6 : 0;
                    PureAssert.AreEqual(expected, s.Available); PureAssert.AreEqual((long)expected, state.LocalCraftingMaterial("Steel")); PureAssert.AreEqual(expected > 0 ? 1 : 0, state.CaravanReadyStock().Count);
                });
            }
            add("aggregate-and-remote-isolation", delegate {
                DirectMapInventoryBridgeContract s = State("A", new DirectMapStock[] { Stock("one", "Steel", 10, 2, 1, false, true, true), Stock("two", "Steel", 6, 1, 0, false, true, true), Stock("remote", "Steel", 100, 0, 0, false, false, true), Stock("wood", "Wood", 15, 0, 0, false, true, true) }, new DirectMapResearch[0]);
                PureAssert.AreEqual  (12L, s.LocalCraftingMaterial("Steel")); PureAssert.AreEqual(15L, s.LocalCraftingMaterial("Wood")); PureAssert.AreEqual(0L, s.LocalCraftingMaterial("steel")); PureAssert.AreEqual(3, s.CaravanReadyStock().Count);
            });
            add("large-aggregate-uses-long", delegate {
                DirectMapInventoryBridgeContract s = State("A", new DirectMapStock[] { Stock("a", "Steel", Int32.MaxValue, 0, 0, false, true, true), Stock("b", "Steel", Int32.MaxValue, 0, 0, false, true, true) }, new DirectMapResearch[0]);
                PureAssert.AreEqual(4294967294L, s.LocalCraftingMaterial("Steel"));
            });
            add("reservation-updated-observation-prevents-double-count", delegate {
                DirectMapInventoryBridgeContract before = State("A", new DirectMapStock[] { Stock("s", "Meal", 20, 0, 0, false, true, true) }, new DirectMapResearch[0]);
                DirectMapInventoryBridgeContract after = State("A", new DirectMapStock[] { Stock("s", "Meal", 20, 8, 0, false, true, true) }, new DirectMapResearch[0]);
                PureAssert.AreEqual(20, before.CaravanReadyStock()[0].Count); PureAssert.AreEqual(12, after.CaravanReadyStock()[0].Count); PureAssert.AreEqual(12L, after.LocalCraftingMaterial("Meal"));
            });
            add("research-shared-snapshot-across-maps", delegate {
                DirectMapResearch[] shared = { new DirectMapResearch("Smithing", 20f, false), new DirectMapResearch("Electricity", 42.5f, true) };
                DirectMapInventoryBridgeContract a = State("A", new DirectMapStock[0], shared), b = State("B", new DirectMapStock[0], shared);
                for (int i = 0; i < shared.Length; i++) { PureAssert.AreEqual(a.Research[i].DefName, b.Research[i].DefName); PureAssert.AreEqual(a.Research[i].Progress, b.Research[i].Progress); PureAssert.AreEqual(a.Research[i].Finished, b.Research[i].Finished); }
                shared[0] = new DirectMapResearch("Smithing", 30f, true); PureAssert.AreEqual(20f, a.Research[1].Progress);
                DirectMapInventoryBridgeContract updated = State("B", new DirectMapStock[0], shared); PureAssert.AreEqual(30f, updated.Research[1].Progress); PureAssert.AreEqual(20f, a.Research[1].Progress);
            });
            add("defensive-sorted-collections", delegate {
                List<DirectMapStock> stocks = new List<DirectMapStock> { Stock("z", "Wood", 1, 0, 0, false, true, true), Stock("a", "Steel", 2, 0, 0, false, true, true) };
                DirectMapInventoryBridgeContract s = new DirectMapInventoryBridgeContract("A", stocks, new DirectMapResearch[0]); stocks.Clear();
                PureAssert.AreEqual(2, s.Stocks.Count); PureAssert.AreEqual("a", s.Stocks[0].Id); PureAssert.Throws<NotSupportedException>(delegate { ((IList<DirectMapStock>)s.Stocks).Clear(); }); PureAssert.Throws<NotSupportedException>(delegate { ((IList<DirectMapStock>)s.CaravanReadyStock()).Clear(); });
            });
            add("duplicates-and-invalid-input", delegate {
                PureAssert.Throws<ArgumentException>(delegate { State("A", new DirectMapStock[] { Stock("x", "A", 1, 0, 0, false, true, true), Stock("x", "B", 1, 0, 0, false, true, true) }, new DirectMapResearch[0]); });
                PureAssert.Throws<ArgumentException>(delegate { State("A", new DirectMapStock[0], new DirectMapResearch[] { new DirectMapResearch("R", 1, false), new DirectMapResearch("R", 2, true) }); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { Stock("x", "A", 1, 2, 0, false, true, true); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new DirectMapResearch("R", Single.NaN, false); });
                PureAssert.Throws<ArgumentException>(delegate { State(" ", new DirectMapStock[0], new DirectMapResearch[0]); });
            });
            for (int i = 0; i < 20; i++)
            {
                int value = i;
                add("xml-roundtrip-" + value, delegate {
                    DirectMapInventoryBridgeContract s = State("map&" + value, new DirectMapStock[] { Stock("id<" + value, "Steel", value + 1, value / 2, 0, false, true, true) }, new DirectMapResearch[] { new DirectMapResearch("R", value / 3f, value % 2 == 0) });
                    string xml = DirectMapBridgeXmlCodec.Write(s); DirectMapInventoryBridgeContract copy = DirectMapBridgeXmlCodec.Read(xml);
                    PureAssert.AreEqual(xml, DirectMapBridgeXmlCodec.Write(copy)); PureAssert.AreEqual(s.StateDigest, copy.StateDigest); PureAssert.AreEqual(s.LocalCraftingMaterial("Steel"), copy.LocalCraftingMaterial("Steel")); PureAssert.AreEqual(s.Research[0].Progress, copy.Research[0].Progress);
                });
            }
            add("xml-empty-roundtrip", delegate { DirectMapInventoryBridgeContract s = State("empty", new DirectMapStock[0], new DirectMapResearch[0]); string xml = DirectMapBridgeXmlCodec.Write(s); PureAssert.AreEqual(xml, DirectMapBridgeXmlCodec.Write(DirectMapBridgeXmlCodec.Read(xml))); });
            string valid = DirectMapBridgeXmlCodec.Write(Sample());
            string[,] changes = {
                { "digest=\"", "digest=\"0" }, { "version=\"1\"", "version=\"2\"" }, { "map=\"map-A\"", "map=\"map-B\"" },
                { "id=\"a\"", "id=\"x\"" }, { "def=\"Steel\"", "def=\"Gold\"" }, { "count=\"20\"", "count=\"21\"" },
                { "reserved=\"3\"", "reserved=\"4\"" }, { "transit=\"2\"", "transit=\"3\"" }, { "forbidden=\"false\"", "forbidden=\"true\"" },
                { "local=\"true\"", "local=\"false\"" }, { "stockpile=\"true\"", "stockpile=\"false\"" }, { "progress=\"12.5\"", "progress=\"12.6\"" },
                { "finished=\"false\"", "finished=\"true\"" }, { "<bridge ", "<bridge extra=\"x\" " }, { "<directMapBridge ", "<directMapBridge extra=\"x\" " },
                { "<stocks>", "<stocks extra=\"x\">" }, { "<stock ", "<stock extra=\"x\" " }, { "<research>", "<research extra=\"x\">" },
                { "<project ", "<project extra=\"x\" " }, { "count=\"20\"", "count=\"020\"" }, { "reserved=\"3\"", "reserved=\"-1\"" },
                { "transit=\"2\"", "transit=\"99\"" }, { "forbidden=\"false\"", "forbidden=\"False\"" }, { "progress=\"12.5\"", "progress=\"NaN\"" },
                { "version=\"1\"", "version=\"1\" xmlns=\"urn:other\"" }, { "<stocks>", "<!--comment--><stocks>" }, { "<stocks>", " <stocks>" },
                { "<stocks>", "<wrong>" }, { "</research>", "</research><research />" }, { "id=\"a\"", "id=\"b\"" },
                { "count=\"20\"", "count=\"0\"" }, { "map=\"map-A\"", "map=\" map-A\"" }, { "progress=\"12.5\"", "progress=\"Infinity\"" },
                { "<bridge ", "<bridge xmlns:x=\"urn:x\" " }, { "<directMapBridge ", "<directMapBridge x=\"1\" " }
            };
            for (int i = 0; i < changes.GetLength(0); i++)
            {
                int index = i; string from = changes[i, 0], to = changes[i, 1];
                add("xml-tamper-" + index, delegate { PureAssert.IsTrue(valid.Contains(from)); string altered = valid.Replace(from, to); PureAssert.AreNotEqual(valid, altered); Reject(altered); });
            }
            add("xml-dtd-rejected", delegate { Reject("<!DOCTYPE bridge [<!ENTITY x 'bad'>]>" + valid); });
            add("xml-truncated-rejected", delegate { Reject(valid.Substring(0, valid.Length - 5)); });
            add("xml-deterministic-order", delegate {
                DirectMapInventoryBridgeContract s = Sample(); DirectMapStock[] reverse = { s.Stocks[2], s.Stocks[1], s.Stocks[0] }; DirectMapResearch[] research = { s.Research[1], s.Research[0] };
                DirectMapInventoryBridgeContract t = State(s.MapId, reverse, research); PureAssert.AreEqual(DirectMapBridgeXmlCodec.Write(s), DirectMapBridgeXmlCodec.Write(t)); PureAssert.AreEqual(s.StateDigest, t.StateDigest);
            });
        }
    }
}
