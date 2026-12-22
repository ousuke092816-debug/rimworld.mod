using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.World;

public static class CitySpecialtyMarket130bTests
{
    private static int passed;
    private static int failed;
    private static readonly string[,] Goods = {
        { "INH_Good_StarmoundTablet", "INH_Good_StarmoundSalt" },
        { "INH_Good_IrontreeSap", "INH_Good_IrontreeFungus" },
        { "INH_Good_ForgeIron", "INH_Good_ForgeCeramic" },
        { "INH_Good_WhitecrownTextile", "INH_Good_WhitecrownMeat" },
        { "INH_Good_TideringSalt", "INH_Good_TideringMembrane" },
        { "INH_Good_SkymarkLens", "INH_Good_SkymarkFrameGood" }
    };

    private static void Check(bool condition, string label)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }
    private static void Throws<T>(Action action, string label) where T : Exception
    {
        try { action(); Check(false, label + " did not throw"); }
        catch (T) { Check(true, label); }
        catch (Exception ex) { Check(false, label + " threw " + ex.GetType().Name); }
    }
    private static List<SpecialtyCityInput> Inputs(int friendship, bool besieged)
    {
        List<SpecialtyCityInput> values = new List<SpecialtyCityInput>();
        for (int c = 5; c >= 0; c--)
            for (int t = 4; t >= 1; t--)
                values.Add(new SpecialtyCityInput((SpecialtyCulture)c, t, friendship, besieged));
        return values;
    }
    private static string ReplaceOnce(string text, string oldValue, string newValue)
    {
        int index = text.IndexOf(oldValue, StringComparison.Ordinal);
        if (index < 0) throw new InvalidOperationException("Test fixture not found: " + oldValue);
        return text.Substring(0, index) + newValue + text.Substring(index + oldValue.Length);
    }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf(" sha256=\"", StringComparison.Ordinal);
        int end = xml.IndexOf('"', start + 9);
        string payload = xml.Remove(start, end - start + 1);
        string hash;
        using (SHA256 sha = SHA256.Create())
            hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant();
        return payload.Insert(start, " sha256=\"" + hash + "\"");
    }
    private static void Reject(string xml, string label)
    {
        Throws<Exception>(delegate { CitySpecialtyMarketXmlCodec.Deserialize(xml); }, label);
    }
    private static void NormalCases()
    {
        int[] friendships = { -100, -1, 0, 1, 100 };
        int[] days = { 0, 4, Int32.MaxValue };
        int[] seasonal = { 100, 95, 90, 120 };
        foreach (int day in days)
        for (int season = 0; season < 4; season++)
        foreach (int friendship in friendships)
        for (int siege = 0; siege < 2; siege++)
        {
            CitySpecialtyMarketModel market = new CitySpecialtyMarketModel(day, (SpecialtySeason)season, Inputs(friendship, siege == 1));
            Check(market.Day == day && (int)market.Season == season && market.Cities.Count == 24, "model fields");
            for (int c = 0; c < 6; c++)
            for (int tier = 1; tier <= 4; tier++)
            {
                SpecialtyCitySnapshot city = market.Cities[c * 4 + tier - 1];
                string expectedId = "INH_City_" + ((SpecialtyCulture)c).ToString() + "_Tier" + tier.ToString(CultureInfo.InvariantCulture);
                Check(city.Input.CityId == expectedId && city.Input.Friendship == friendship && city.Input.Besieged == (siege == 1), "city order and fields");
                Check(city.Items.Count == 2, "two goods");
                for (int i = 0; i < 2; i++)
                {
                    long numerator = (100L + 25L * tier + 15L * i) * seasonal[season] * (100 - friendship / 5) * (siege == 1 ? 150 : 100);
                    int price = (int)((numerator + 999999) / 1000000);
                    int stock = tier * 5 + (int)(((long)day + c * 7 + tier * 3 + i * 11) % 5);
                    if (season == 3) stock = (stock + 1) / 2;
                    if (siege == 1) stock = stock / 2;
                    Check(city.Items[i].ItemId == Goods[c, i], "goods catalogue");
                    Check(city.Items[i].UnitPrice == price, "rounded price");
                    Check(city.Items[i].Stock == stock, "stock rotation");
                }
            }
            string xml = CitySpecialtyMarketXmlCodec.Serialize(market);
            CitySpecialtyMarketModel restored = CitySpecialtyMarketXmlCodec.Deserialize(xml);
            Check(CitySpecialtyMarketXmlCodec.Serialize(restored) == xml, "exact XML round trip");
            Check(restored.Digest == market.Digest && market.Digest.Length == 64, "digest round trip");
        }
        CitySpecialtyMarketModel example = new CitySpecialtyMarketModel(0, SpecialtySeason.Spring, Inputs(0, false));
        Check(example.Cities[0].Items[0].UnitPrice == 125 && example.Cities[0].Items[0].Stock == 8, "known spring example");
        CitySpecialtyMarketModel winter = new CitySpecialtyMarketModel(0, SpecialtySeason.Winter, Inputs(-100, true));
        Check(winter.Cities[0].Items[0].UnitPrice == 270 && winter.Cities[0].Items[0].Stock == 2, "known winter siege example");
        Throws<NotSupportedException>(delegate { ((IList<SpecialtyCitySnapshot>)example.Cities).Clear(); }, "cities immutable");
        Throws<NotSupportedException>(delegate { ((IList<SpecialtyMarketItem>)example.Cities[0].Items).Clear(); }, "items immutable");
    }
    private static void InvalidCases()
    {
        Throws<ArgumentOutOfRangeException>(delegate { new SpecialtyCityInput((SpecialtyCulture)(-1), 1, 0, false); }, "negative culture");
        Throws<ArgumentOutOfRangeException>(delegate { new SpecialtyCityInput((SpecialtyCulture)6, 1, 0, false); }, "unknown culture");
        Throws<ArgumentOutOfRangeException>(delegate { new SpecialtyCityInput(SpecialtyCulture.Forge, 0, 0, false); }, "tier below");
        Throws<ArgumentOutOfRangeException>(delegate { new SpecialtyCityInput(SpecialtyCulture.Forge, 5, 0, false); }, "tier above");
        Throws<ArgumentOutOfRangeException>(delegate { new SpecialtyCityInput(SpecialtyCulture.Forge, 1, -101, false); }, "friendship below");
        Throws<ArgumentOutOfRangeException>(delegate { new SpecialtyCityInput(SpecialtyCulture.Forge, 1, 101, false); }, "friendship above");
        Throws<ArgumentOutOfRangeException>(delegate { new CitySpecialtyMarketModel(-1, SpecialtySeason.Spring, Inputs(0, false)); }, "negative day");
        Throws<ArgumentOutOfRangeException>(delegate { new CitySpecialtyMarketModel(0, (SpecialtySeason)4, Inputs(0, false)); }, "unknown season");
        Throws<ArgumentNullException>(delegate { new CitySpecialtyMarketModel(0, SpecialtySeason.Spring, null); }, "null inputs");
        Throws<ArgumentException>(delegate { new CitySpecialtyMarketModel(0, SpecialtySeason.Spring, new List<SpecialtyCityInput>()); }, "empty inputs");
        List<SpecialtyCityInput> missing = Inputs(0, false); missing.RemoveAt(0);
        Throws<ArgumentException>(delegate { new CitySpecialtyMarketModel(0, SpecialtySeason.Spring, missing); }, "missing city");
        List<SpecialtyCityInput> duplicate = Inputs(0, false); duplicate[0] = duplicate[1];
        Throws<ArgumentException>(delegate { new CitySpecialtyMarketModel(0, SpecialtySeason.Spring, duplicate); }, "duplicate city");
        List<SpecialtyCityInput> nullCity = Inputs(0, false); nullCity[0] = null;
        Throws<ArgumentException>(delegate { new CitySpecialtyMarketModel(0, SpecialtySeason.Spring, nullCity); }, "null city");
        Throws<ArgumentNullException>(delegate { CitySpecialtyMarketXmlCodec.Serialize(null); }, "null serialize");
        Throws<ArgumentNullException>(delegate { CitySpecialtyMarketXmlCodec.Digest(null); }, "null digest");
        Throws<ArgumentNullException>(delegate { CitySpecialtyMarketXmlCodec.Deserialize(null); }, "null xml");
        Throws<ArgumentException>(delegate { CitySpecialtyMarketXmlCodec.Deserialize(""); }, "empty xml");
        Throws<ArgumentException>(delegate { CitySpecialtyMarketXmlCodec.Deserialize(new string('x', 131073)); }, "oversize xml");
        string xml = CitySpecialtyMarketXmlCodec.Serialize(new CitySpecialtyMarketModel(0, SpecialtySeason.Spring, Inputs(0, false)));
        Reject(ReplaceOnce(xml, "version=\"1\"", "version=\"2\""), "version tamper");
        Reject(ReplaceOnce(xml, "day=\"0\"", "day=\"1\""), "day tamper");
        Reject(ReplaceOnce(xml, "sha256=\"", "sha256=\"0"), "digest tamper");
        Reject(Rehash(ReplaceOnce(xml, "price=\"125\"", "price=\"126\"")), "rehashed price tamper");
        Reject(Rehash(ReplaceOnce(xml, "stock=\"8\"", "stock=\"9\"")), "rehashed stock tamper");
        Reject(Rehash(ReplaceOnce(xml, "INH_Good_StarmoundTablet", "INH_Good_Forged")), "rehashed item tamper");
        Reject(Rehash(ReplaceOnce(xml, "INH_City_Starmound_Tier1", "INH_City_Starmound_Tier2")), "rehashed city id tamper");
        Reject(Rehash(ReplaceOnce(xml, "besieged=\"false\"", "besieged=\"False\"")), "invalid boolean");
        Reject(Rehash(ReplaceOnce(xml, "friendship=\"0\"", "friendship=\"101\"")), "xml friendship out of range");
        Reject(Rehash(ReplaceOnce(xml, "tier=\"1\"", "tier=\"2\"")), "xml duplicate city");
        Reject(Rehash(ReplaceOnce(xml, "season=\"Spring\"", "season=\"4\"")), "xml invalid season");
        Reject(Rehash(ReplaceOnce(xml, "culture=\"Starmound\"", "culture=\"" + "Ano" + "maly\"")), "excluded content");
        Reject(Rehash(ReplaceOnce(xml, "culture=\"Starmound\"", "culture=\"" + "aNo" + "MaLy\"")), "excluded content case insensitive");
        Reject("<!DOCTYPE citySpecialtyMarket [<!ENTITY injected 'x'>]>" + xml, "internal DTD");
        Reject("<!DOCTYPE citySpecialtyMarket SYSTEM 'file:///C:/not-present.dtd'>" + xml, "external DTD");
        Reject(" " + xml, "noncanonical whitespace");
        Reject(ReplaceOnce(xml, "<city ", "<city extra=\"x\" "), "unknown attribute");
        Reject(ReplaceOnce(xml, "<city ", "<!--unexpected--><city "), "unexpected node");
        Reject("<citySpecialtyMarket", "malformed xml");
    }
    public static int Main()
    {
        try { NormalCases(); InvalidCases(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
