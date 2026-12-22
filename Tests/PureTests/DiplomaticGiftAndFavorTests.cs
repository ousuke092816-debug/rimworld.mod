using System;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

namespace Inheritance.PureTests
{
    public static class DiplomaticGiftAndFavorTests
    {
        private static DiplomaticGiftAndFavorModel NewModel(GiftNation nation, int relation, bool war, int start)
        {
            return new DiplomaticGiftAndFavorModel(nation, 1000000, 100, new int[] { 1000, 1000, 1000, 1000, 1000, 1000 }, relation, war, start);
        }

        private static void Reject(string xml)
        {
            try { DiplomaticGiftFavorXmlCodec.Deserialize(xml); }
            catch (FormatException) { return; }
            catch (ArgumentException) { return; }
            catch (InvalidOperationException) { return; }
            catch (XmlException) { return; }
            catch (OverflowException) { return; }
            throw new Exception("Tampered XML was accepted");
        }

        private static string Rehash(XmlDocument doc)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(doc.DocumentElement.FirstChild.OuterXml);
            using (SHA256 sha = SHA256.Create())
                doc.DocumentElement.SetAttribute("digest", BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant());
            return doc.OuterXml;
        }

        private static string Alter(string xml, string path, string attribute, string value, bool rehash)
        {
            XmlDocument doc = new XmlDocument(); doc.LoadXml(xml);
            XmlElement element = (XmlElement)doc.SelectSingleNode(path);
            PureAssert.IsNotNull(element);
            element.SetAttribute(attribute, value);
            return rehash ? Rehash(doc) : doc.OuterXml;
        }

        private static void RoundTrip(DiplomaticGiftAndFavorModel model)
        {
            string xml = DiplomaticGiftFavorXmlCodec.Serialize(model);
            DiplomaticGiftAndFavorModel copy = DiplomaticGiftFavorXmlCodec.Deserialize(xml);
            PureAssert.AreEqual(xml, DiplomaticGiftFavorXmlCodec.Serialize(copy));
            PureAssert.AreEqual(model.StateDigest, copy.StateDigest);
            PureAssert.AreEqual(model.Nation, copy.Nation);
            PureAssert.AreEqual(model.State, copy.State);
            PureAssert.AreEqual(model.Relation, copy.Relation);
            PureAssert.AreEqual(model.PlayerSilver, copy.PlayerSilver);
            PureAssert.AreEqual(model.NationSilver, copy.NationSilver);
            PureAssert.AreEqual(model.Ledger.Count, copy.Ledger.Count);
            for (int i = 1; i <= 6; i++)
            {
                PureAssert.AreEqual(model.PlayerItems((GiftCategory)i), copy.PlayerItems((GiftCategory)i));
                PureAssert.AreEqual(model.NationItems((GiftCategory)i), copy.NationItems((GiftCategory)i));
            }
        }

        public static void Register(TestSuiteRunner runner)
        {
            Action<string, Action> add = delegate(string name, Action test) { runner.Add("gift-favor/" + name, test); };
            for (int n = 0; n < 6; n++) for (int c = 0; c < 7; c++)
            {
                GiftNation nation = (GiftNation)n; GiftCategory category = (GiftCategory)c;
                int expected = c == 0 ? 100 : c - 1 == n ? 150 : c - 1 == (n + 1) % 6 ? 0 : 100;
                add("preference-" + nation + "-" + category, delegate {
                    DiplomaticGiftAndFavorModel m = NewModel(nation, 0, false, 0);
                    PureAssert.AreEqual(expected, m.PreferencePercent(category));
                    if (expected == 0)
                    {
                        string before = m.StateDigest;
                        PureAssert.Throws<InvalidOperationException>(delegate { m.Give("rejected", 0, category, 10); });
                        PureAssert.AreEqual(before, m.StateDigest); PureAssert.AreEqual(0, m.Ledger.Count);
                    }
                    else
                    {
                        DiplomaticGiftReceipt r = m.Give("gift", 0, category, 10);
                        long value = category == GiftCategory.Silver ? 10L : 10L * expected;
                        PureAssert.AreEqual(value, r.WeightedValue);
                        int expectedChange = (int)((Math.Min(value, 1000L) * 10L + Math.Max(0L, value - 1000L) * 5L) / 1000L);
                        PureAssert.AreEqual(expectedChange, r.RelationChange);
                        if (category == GiftCategory.Silver) { PureAssert.AreEqual(999990L, m.PlayerSilver); PureAssert.AreEqual(110L, m.NationSilver); }
                        else { PureAssert.AreEqual(990, m.PlayerItems(category)); PureAssert.AreEqual(10, m.NationItems(category)); }
                    }
                });
            }
            int[] values = { 1, 99, 100, 999, 1000, 1001, 1199, 1200, 2999, 3000, 3001, 3999, 4000, 7999, 8000, 8999, 9000, 10000, 1000000 };
            int[] points = { 0, 0, 1, 9, 10, 10, 10, 11, 19, 20, 20, 20, 20, 20, 20, 20, 20, 20, 20 };
            for (int i = 0; i < values.Length; i++)
            {
                int value = values[i], expected = points[i];
                add("diminishing-" + value, delegate {
                    DiplomaticGiftAndFavorModel m = NewModel(GiftNation.Starmound, 0, false, 0);
                    DiplomaticGiftReceipt r = m.Give("silver", 0, GiftCategory.Silver, value);
                    PureAssert.AreEqual(expected, r.RelationChange); PureAssert.AreEqual(expected, m.Relation);
                });
            }
            add("quadrum-split-and-reset", delegate {
                DiplomaticGiftAndFavorModel m = NewModel(GiftNation.Starmound, 0, false, 0);
                PureAssert.AreEqual(10, m.Give("a", 0, GiftCategory.Silver, 1000).RelationChange);
                PureAssert.AreEqual(1, m.Give("b", 14, GiftCategory.Silver, 200).RelationChange);
                PureAssert.AreEqual(9, m.Give("c", 14, GiftCategory.Silver, 1800).RelationChange);
                PureAssert.AreEqual(0, m.Give("d", 14, GiftCategory.Silver, 1000).RelationChange);
                PureAssert.AreEqual(1, m.Give("e", 15, GiftCategory.Silver, 100).RelationChange);
                PureAssert.AreEqual(21, m.Relation); RoundTrip(m);
            });
            int[] relations = { -100, -99, -1, 0, 1, 80, 81, 99, 100 };
            foreach (int initial in relations)
            {
                int relation = initial;
                add("relation-clamp-" + relation, delegate {
                    DiplomaticGiftAndFavorModel m = NewModel(GiftNation.Forge, relation, false, 0);
                    DiplomaticGiftReceipt r = m.Give("gift", 1, GiftCategory.Silver, 3000);
                    PureAssert.AreEqual(Math.Min(20, 100 - relation), r.RelationChange);
                    PureAssert.AreEqual(Math.Min(100, relation + 20), m.Relation);
                });
            }
            int[] days = { 0, 1, 15, 100 }; int[] cities = { 0, 1, 7, 10000 }; int[] warRelations = { -100, -1, 0, 100 };
            foreach (int dayValue in days) foreach (int cityValue in cities) foreach (int relValue in warRelations)
            {
                int day = dayValue, city = cityValue, rel = relValue;
                add("reparation-" + day + "-" + city + "-" + rel, delegate {
                    DiplomaticGiftAndFavorModel m = NewModel(GiftNation.Tidering, rel, true, 10);
                    long expected = 500L + day * 20L + city * 300L + Math.Max(0, -rel) * 10L;
                    PureAssert.AreEqual(expected, m.QuoteReparation(10 + day, city));
                    if (expected <= m.PlayerSilver)
                    {
                        DiplomaticGiftReceipt r = m.PayReparation("peace", 10 + day, city);
                        PureAssert.AreEqual(expected, r.SilverTransferred); PureAssert.AreEqual(1000000L - expected, m.PlayerSilver);
                        PureAssert.AreEqual(100L + expected, m.NationSilver); PureAssert.AreEqual(rel, m.Relation);
                        PureAssert.AreEqual(GiftDiplomaticState.Ceasefire, m.State);
                    }
                    else { PureAssert.Throws<InvalidOperationException>(delegate { m.PayReparation("peace", 10 + day, city); }); PureAssert.AreEqual(GiftDiplomaticState.War, m.State); }
                });
            }
            add("gift-replay-and-conflict", delegate {
                DiplomaticGiftAndFavorModel m = NewModel(GiftNation.Starmound, 0, false, 0);
                DiplomaticGiftReceipt first = m.Give("key", 2, GiftCategory.Art, 2); string digest = m.StateDigest;
                PureAssert.IsTrue(Object.ReferenceEquals(first, m.Give("key", 2, GiftCategory.Art, 2)));
                PureAssert.AreEqual(digest, m.StateDigest); PureAssert.AreEqual(1, m.Ledger.Count);
                PureAssert.Throws<InvalidOperationException>(delegate { m.Give("key", 2, GiftCategory.Art, 3); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.Give("key", 3, GiftCategory.Art, 2); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.PayReparation("key", 2, 0); });
                PureAssert.AreEqual(digest, m.StateDigest);
                DiplomaticGiftAndFavorModel copy = DiplomaticGiftFavorXmlCodec.Deserialize(DiplomaticGiftFavorXmlCodec.Serialize(m));
                copy.Give("key", 2, GiftCategory.Art, 2); PureAssert.AreEqual(digest, copy.StateDigest);
            });
            add("reparation-replay-and-conflict", delegate {
                DiplomaticGiftAndFavorModel m = NewModel(GiftNation.Skymark, -20, true, 5);
                DiplomaticGiftReceipt first = m.PayReparation("peace", 9, 2); string digest = m.StateDigest;
                PureAssert.IsTrue(Object.ReferenceEquals(first, m.PayReparation("peace", 9, 2)));
                PureAssert.Throws<InvalidOperationException>(delegate { m.PayReparation("peace", 9, 3); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.QuoteReparation(9, 2); });
                PureAssert.AreEqual(digest, m.StateDigest); PureAssert.AreEqual(1, m.Ledger.Count);
                DiplomaticGiftAndFavorModel copy = DiplomaticGiftFavorXmlCodec.Deserialize(DiplomaticGiftFavorXmlCodec.Serialize(m));
                copy.PayReparation("peace", 9, 2); PureAssert.AreEqual(digest, copy.StateDigest);
                m.Give("after", 9, GiftCategory.Silver, 100); PureAssert.AreEqual(-19, m.Relation);
            });
            add("invalid-inputs-and-atomicity", delegate {
                DiplomaticGiftAndFavorModel m = NewModel(GiftNation.Forge, 0, false, 0); string before = m.StateDigest;
                PureAssert.Throws<ArgumentException>(delegate { m.Give(" ", 0, GiftCategory.Art, 1); });
                PureAssert.Throws<ArgumentException>(delegate { m.Give("a", 0, (GiftCategory)99, 1); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.Give("a", 0, GiftCategory.Art, 0); });
                PureAssert.Throws<InvalidOperationException>(delegate { m.Give("a", 0, GiftCategory.Art, 1001); });
                PureAssert.Throws<ArgumentException>(delegate { m.PlayerItems(GiftCategory.Silver); });
                PureAssert.AreEqual(before, m.StateDigest);
                m.Give("ok", 5, GiftCategory.Silver, 1); before = m.StateDigest;
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { m.Give("late", 4, GiftCategory.Silver, 1); });
                PureAssert.AreEqual(before, m.StateDigest);
                DiplomaticGiftAndFavorModel war = NewModel(GiftNation.Forge, 0, true, 5); before = war.StateDigest;
                PureAssert.Throws<InvalidOperationException>(delegate { war.Give("war", 5, GiftCategory.Silver, 1); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { war.QuoteReparation(4, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { war.QuoteReparation(5, -1); });
                PureAssert.AreEqual(before, war.StateDigest);
            });
            for (int i = 0; i < 24; i++)
            {
                int index = i;
                add("xml-roundtrip-" + index, delegate {
                    GiftNation nation = (GiftNation)(index % 6); bool war = index % 4 >= 2;
                    DiplomaticGiftAndFavorModel m = NewModel(nation, index - 12, war, war ? 5 : 0);
                    if (war && index % 4 == 2) m.PayReparation("peace & <" + index, 6, index % 3);
                    if (!war || index % 4 == 2)
                    {
                        m.Give("gift & <" + index, 7, (GiftCategory)(1 + index % 6), index + 1);
                        m.Give("silver \"" + index, 15, GiftCategory.Silver, 1234);
                    }
                    RoundTrip(m);
                    DiplomaticGiftAndFavorModel copy = DiplomaticGiftFavorXmlCodec.Deserialize(DiplomaticGiftFavorXmlCodec.Serialize(m));
                    if (copy.State != GiftDiplomaticState.War)
                    {
                        DiplomaticGiftReceipt a = m.Give("continuation", 16, GiftCategory.Silver, 100);
                        DiplomaticGiftReceipt b = copy.Give("continuation", 16, GiftCategory.Silver, 100);
                        PureAssert.AreEqual(a.RelationChange, b.RelationChange); PureAssert.AreEqual(m.StateDigest, copy.StateDigest);
                    }
                });
            }
            string[] paths = {
                "/diplomaticGift", "/diplomaticGift/giftState", "/diplomaticGift/giftState", "/diplomaticGift/giftState", "/diplomaticGift/giftState", "/diplomaticGift/giftState", "/diplomaticGift/giftState", "/diplomaticGift/giftState", "/diplomaticGift/giftState/items/item[1]",
                "/diplomaticGift/giftState/ledger/event", "/diplomaticGift/giftState/ledger/event", "/diplomaticGift/giftState/ledger/event", "/diplomaticGift/giftState/ledger/event", "/diplomaticGift/giftState/ledger/event", "/diplomaticGift/giftState/ledger/event", "/diplomaticGift/giftState/ledger/event", "/diplomaticGift/giftState/ledger/event", "/diplomaticGift/giftState/ledger/event", "/diplomaticGift/giftState/ledger/event",
                "/diplomaticGift/giftState/current", "/diplomaticGift/giftState/current", "/diplomaticGift/giftState/current", "/diplomaticGift/giftState/current", "/diplomaticGift/giftState/current/item[1]", "/diplomaticGift/giftState/current/item[1]"
            };
            string[] attrs = { "digest", "version", "nation", "playerSilver", "nationSilver", "relation", "war", "warStart", "count", "cause", "kind", "day", "category", "quantity", "cities", "silver", "value", "relationChange", "extra", "playerSilver", "nationSilver", "relation", "state", "player", "nation" };
            string[] changed = { "bad", "2", "99", "-1", "-1", "101", "2", "1", "-1", "", "9", "-1", "99", "0", "1", "99", "99", "99", "x", "1", "1", "1", "2", "1", "1" };
            for (int i = 0; i < paths.Length; i++)
            {
                string path = paths[i], attr = attrs[i], value = changed[i]; int index = i;
                add("xml-tamper-" + index + "-" + attr, delegate {
                    DiplomaticGiftAndFavorModel m = NewModel(GiftNation.Starmound, 0, false, 0); m.Give("gift", 0, GiftCategory.Art, 2);
                    string xml = DiplomaticGiftFavorXmlCodec.Serialize(m);
                    Reject(Alter(xml, path, attr, value, index != 0));
                });
            }
            add("xml-dtd-and-structure", delegate {
                DiplomaticGiftAndFavorModel m = NewModel(GiftNation.Starmound, 0, false, 0);
                string xml = DiplomaticGiftFavorXmlCodec.Serialize(m);
                Reject("<!DOCTYPE diplomaticGift [<!ENTITY x 'x'>]>" + xml);
                Reject(xml.Replace("<ledger />", "<ledger><unexpected /></ledger>"));
                Reject(xml.Replace("<items>", "<items><item count=\"0\" />"));
                Reject(xml.Replace("<diplomaticGift ", "<other ").Replace("</diplomaticGift>", "</other>"));
                Reject(" " + xml); Reject(xml + " ");
            });
        }
    }
}
