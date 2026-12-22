using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class CityHospitalityAndMarketCycleModelTests
{
    private static int passed, failed;
    private static void Check(bool condition, string name)
    { if (condition) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    private static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name + " accepted"); }
        catch (T) { Check(true, name); }
        catch (Exception e) { Check(false, name + " wrong exception " + e.GetType().Name); }
    }
    private static string Rehash(string xml, Action<XmlDocument> mutate)
    {
        XmlReaderSettings settings = new XmlReaderSettings();
        settings.DtdProcessing = DtdProcessing.Prohibit; settings.XmlResolver = null;
        XmlDocument doc = new XmlDocument(); doc.XmlResolver = null;
        using (XmlReader reader = XmlReader.Create(new StringReader(xml), settings)) doc.Load(reader);
        mutate(doc);
        string payload = doc.DocumentElement.FirstChild.OuterXml;
        using (SHA256 sha = SHA256.Create())
            doc.DocumentElement.SetAttribute("sha256", BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant());
        return doc.OuterXml;
    }
    public static int Main()
    {
        string[] keys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        string[] names = { "星墓 (Starmound)", "鉄樹 (Irontree)", "炉 (Forge)", "白冠 (Whitecrown)", "潮環 (Tidering)", "空標 (Skymark)" };
        int[] costs = { 40, 35, 45, 45, 35, 40 };
        string[] rewards = { "ComponentIndustrial", "MedicineHerbal", "Steel", "MedicineIndustrial", "MealSurvivalPack", "ComponentIndustrial" };
        int[] counts = { 2, 10, 75, 5, 8, 2 }, gifts = { 3, 12, 90, 6, 10, 3 };
        int[,] trends = { {1,0,0,-1}, {-1,1,-1,0}, {1,-1,1,-1}, {0,1,-1,0}, {-1,0,1,0}, {1,0,0,-1} };
        string[] dlc = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        CityHospitalityAndMarketCycleModel empty = new CityHospitalityAndMarketCycleModel(0, dlc);
        Check(empty.Dlc.Count == 4 && empty.Dlc[0] == "Biotech" && empty.Dlc[3] == "Royalty", "DLC sorted");
        Check(CityHospitalityAndMarketCycleModel.CultureCatalog.Count == 6, "catalog count");
        for (int i = 0; i < keys.Length; i++)
        {
            HospitalityCulture c = CityHospitalityAndMarketCycleModel.GetCulture(keys[i]);
            Check(c.Name == names[i] && c.ParticipationCost == costs[i] && c.RewardItem == rewards[i] && c.RewardCount == counts[i] && c.EventName.Length > 0 && c.GuestRole.Length > 0, "culture " + keys[i]);
            for (int choice = 1; choice <= 3; choice++)
            {
                HospitalityEncounter p = CityHospitalityAndMarketCycleModel.PreviewChoice(keys[i], (HospitalityChoice)choice);
                Check(p.Choice == choice && p.SilverCost == (choice == 1 ? costs[i] : 0) && p.Goodwill == (choice == 1 ? 6 : choice == 2 ? 2 : 0) && p.RefreshMarket == (choice == 2) && p.JournalEntry == (choice == 3) && p.RewardItem == (choice == 1 ? rewards[i] : "") && p.RewardCount == (choice == 1 ? counts[i] : 0), "choice preview " + keys[i] + choice);
                CityHospitalityAndMarketCycleModel pending = empty.DrawEncounter("event", keys[i]);
                CityHospitalityAndMarketCycleModel resolved = pending.ResolveEncounter("event", (HospitalityChoice)choice, choice == 1 ? costs[i] : 0);
                Check(pending.Encounters[0].Choice == 0 && resolved.Encounters[0].Choice == choice, "resolve immutable " + keys[i] + choice);
            }
            CityHospitalityAndMarketCycleModel guest = empty.Invite("guest", keys[i], 120);
            Check(guest.AdvanceTo(4).Milestones.Count == 0 && guest.AdvanceTo(9).ActiveGuestCount == 1, "guest before boundaries " + keys[i]);
            HospitalityGuestMilestone gift = guest.AdvanceTo(5).Milestones[0];
            Check(gift.Day == 5 && gift.GuestId == "guest" && gift.Culture == keys[i] && gift.IsGift && gift.GiftItem == rewards[i] && gift.GiftCount == gifts[i] && gift.Goodwill == 0 && !gift.JournalEntry, "gift " + keys[i]);
            HospitalityGuestMilestone departure = guest.AdvanceTo(10).Milestones[1];
            Check(guest.AdvanceTo(10).ActiveGuestCount == 0 && departure.Day == 10 && !departure.IsGift && departure.GiftItem == "" && departure.GiftCount == 0 && departure.Goodwill == 5 && departure.JournalEntry, "departure " + keys[i]);
            for (int cycle = 0; cycle < 3; cycle++)
            {
                HospitalityMarket market = empty.AdvanceTo(cycle * 5).Market(keys[i]);
                int p = (cycle + i) % 3;
                int[] actual = { market.Food, market.Steel, market.Medicine, market.Crafts };
                int[] delta = { p == 0 ? 0 : p == 1 ? 1 : -1, p == 1 ? 0 : p == 2 ? 1 : -1, p == 2 ? 0 : p == 0 ? 1 : -1, p == 0 ? -1 : p == 1 ? 0 : 1 };
                bool ok = market.Culture == keys[i] && market.Cycle == cycle;
                for (int j = 0; j < 4; j++) ok = ok && actual[j] == Math.Max(-1, Math.Min(1, trends[i,j] + delta[j]));
                Check(ok, "market " + keys[i] + cycle);
                HospitalityMarket last = empty.AdvanceTo(cycle * 5 + 4).Market(keys[i]);
                Check(last.Cycle == cycle && last.Food == market.Food && last.Steel == market.Steel && last.Medicine == market.Medicine && last.Crafts == market.Crafts, "market interval " + keys[i] + cycle);
            }
        }
        CityHospitalityAndMarketCycleModel two = empty.Invite("b", "forge", 120).Invite("a", "starmound", 120);
        Check(empty.Guests.Count == 0 && two.Guests[0].Id == "a" && two.ActiveGuestCount == 2, "immutable sorted capacity");
        Reject<InvalidOperationException>(delegate { two.Invite("c", "forge", 120); }, "capacity");
        Check(two.AdvanceTo(10).Invite("c", "forge", 120).ActiveGuestCount == 1, "capacity released");
        Reject<ArgumentOutOfRangeException>(delegate { new CityHospitalityAndMarketCycleModel(-1, dlc); }, "negative day");
        Reject<ArgumentNullException>(delegate { new CityHospitalityAndMarketCycleModel(0, null); }, "null DLC");
        Reject<ArgumentNullException>(delegate { new CityHospitalityAndMarketCycleModel(0, new string[] { null }); }, "null DLC item");
        Reject<ArgumentException>(delegate { new CityHospitalityAndMarketCycleModel(0, new string[] { "Anomaly" }); }, "excluded DLC");
        Reject<ArgumentException>(delegate { new CityHospitalityAndMarketCycleModel(0, new string[] { "royalty" }); }, "DLC case");
        Reject<ArgumentException>(delegate { new CityHospitalityAndMarketCycleModel(0, new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject<ArgumentOutOfRangeException>(delegate { two.AdvanceTo(-1); }, "reverse day");
        Reject<ArgumentNullException>(delegate { empty.Invite(null, "forge", 120); }, "null id");
        Reject<ArgumentException>(delegate { empty.Invite("", "forge", 120); }, "empty id");
        Reject<ArgumentException>(delegate { empty.Invite(new string('a', 129), "forge", 120); }, "long id");
        Check(empty.Invite(new string('a', 128), "forge", 120).Guests.Count == 1, "maximum id");
        Reject<ArgumentException>(delegate { empty.Invite("a b", "forge", 120); }, "invalid id");
        Reject<ArgumentException>(delegate { empty.Invite("xAnOmAlYx", "forge", 120); }, "excluded id");
        Reject<ArgumentException>(delegate { empty.Invite("a", "Anomaly", 120); }, "excluded culture");
        Reject<ArgumentNullException>(delegate { empty.Market(null); }, "null culture");
        Reject<ArgumentOutOfRangeException>(delegate { empty.Invite("a", "forge", -1); }, "negative silver");
        Reject<InvalidOperationException>(delegate { empty.Invite("a", "forge", 119); }, "guest cost");
        Reject<ArgumentException>(delegate { two.AdvanceTo(10).Invite("a", "forge", 120); }, "duplicate guest");
        Reject<ArgumentException>(delegate { new CityHospitalityAndMarketCycleModel(Int32.MaxValue - 9, dlc).Invite("a", "forge", 120); }, "guest day overflow");
        Check(new CityHospitalityAndMarketCycleModel(Int32.MaxValue - 10, dlc).Invite("a", "forge", 120).AdvanceTo(Int32.MaxValue).Milestones.Count == 2, "max day boundary");
        CityHospitalityAndMarketCycleModel pendingOne = empty.DrawEncounter("e", "forge");
        Reject<InvalidOperationException>(delegate { pendingOne.DrawEncounter("f", "forge"); }, "second pending");
        Reject<ArgumentOutOfRangeException>(delegate { CityHospitalityAndMarketCycleModel.PreviewChoice("forge", (HospitalityChoice)0); }, "invalid preview choice");
        Reject<ArgumentOutOfRangeException>(delegate { pendingOne.ResolveEncounter("e", (HospitalityChoice)4, 100); }, "invalid choice");
        Reject<ArgumentOutOfRangeException>(delegate { pendingOne.ResolveEncounter("e", HospitalityChoice.Listen, -1); }, "negative encounter silver");
        Reject<InvalidOperationException>(delegate { pendingOne.ResolveEncounter("missing", HospitalityChoice.Listen, 0); }, "missing encounter");
        Reject<InvalidOperationException>(delegate { pendingOne.ResolveEncounter("e", HospitalityChoice.Participate, 44); }, "participation cost");
        CityHospitalityAndMarketCycleModel done = pendingOne.ResolveEncounter("e", HospitalityChoice.Listen, 0);
        Reject<InvalidOperationException>(delegate { done.ResolveEncounter("e", HospitalityChoice.Listen, 0); }, "already resolved");
        Reject<ArgumentException>(delegate { done.DrawEncounter("e", "forge"); }, "duplicate encounter");
        CityHospitalityAndMarketCycleModel original = two.AdvanceTo(10).DrawEncounter("z", "tidering").ResolveEncounter("z", HospitalityChoice.Participate, 35).DrawEncounter("y", "skymark");
        string xml = original.ToXml(); CityHospitalityAndMarketCycleModel round = CityHospitalityAndMarketCycleModel.FromXml(xml);
        Check(round.ToXml() == xml && round.Digest == original.Digest && round.Day == 10 && round.Dlc.Count == 4 && round.Guests.Count == 2 && round.Encounters.Count == 2 && round.Milestones.Count == 4, "complete XML round trip");
        Check(CityHospitalityAndMarketCycleModel.FromXml(empty.ToXml()).ToXml() == empty.ToXml(), "empty round trip");
        Reject<ArgumentNullException>(delegate { CityHospitalityAndMarketCycleModel.FromXml(null); }, "null XML");
        Reject<ArgumentException>(delegate { CityHospitalityAndMarketCycleModel.FromXml(""); }, "empty XML");
        Reject<InvalidOperationException>(delegate { CityHospitalityAndMarketCycleModel.FromXml(xml.Replace("day=\"10\"", "day=\"11\"")); }, "stale digest");
        Reject<XmlException>(delegate { CityHospitalityAndMarketCycleModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'a'>]>" + xml); }, "DTD");
        Action<XmlDocument>[] mutations = {
            delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/hospitality")).SetAttribute("version", "2"); },
            delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("/snapshot/hospitality")).SetAttribute("day", "010"); },
            delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//item")).SetAttribute("name", "Anomaly"); },
            delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//guest")).SetAttribute("day", "11"); },
            delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//guest")).SetAttribute("culture", "Anomaly"); },
            delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//encounter")).SetAttribute("choice", "4"); },
            delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("//guest"); n.ParentNode.AppendChild(n.CloneNode(true)); },
            delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("//item"); n.ParentNode.AppendChild(n.CloneNode(true)); },
            delegate(XmlDocument d) { ((XmlElement)d.SelectSingleNode("//guest")).SetAttribute("extra", "x"); },
            delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("//guests"); n.AppendChild(d.CreateElement("unexpected")); },
            delegate(XmlDocument d) { XmlElement e = (XmlElement)d.SelectSingleNode("//encounter[@id='z']"); e.SetAttribute("choice", "0"); },
            delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("//guest"); n.AppendChild(d.CreateElement("child")); },
            delegate(XmlDocument d) { XmlNode n = d.SelectSingleNode("//encounters"); n.ParentNode.RemoveChild(n); }
        };
        for (int i = 0; i < mutations.Length; i++)
        {
            string bad = Rehash(xml, mutations[i]);
            Reject<Exception>(delegate { CityHospitalityAndMarketCycleModel.FromXml(bad); }, "rehashed mutation " + i);
        }
        Console.WriteLine("CityHospitalityAndMarketCycleModelTests: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
