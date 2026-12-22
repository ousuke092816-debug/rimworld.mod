using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Inheritance.Core;

internal static class RoyalTitlePrivilegeMatrixModelTests
{
    private static int passed;
    private static int failed;
    private static string mutationBaseline;
    private static readonly string[] Nations = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
    private static readonly string[] NationsJa = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
    private static readonly string[,] Names = {
        { "Stone Keeper", "Archive Warden", "High Archivist" }, { "Root Keeper", "Grove Warden", "Elder of the Grove" },
        { "Forge Keeper", "Forge Warden", "Master of the Forge" }, { "Crown Envoy", "Crown Steward", "High Steward" },
        { "Tide Keeper", "Harbor Warden", "Tide Councillor" }, { "Sky Envoy", "Sky Warden", "Sky Councillor" } };
    private static readonly string[,] NamesJa = {
        { "石守", "記録守", "大記録官" }, { "根守", "森守", "森の長老" },
        { "炉守", "鍛冶守", "鍛冶の長" }, { "王冠の使者", "王冠の執政", "大執政" },
        { "潮守", "港守", "潮の評議員" }, { "空の使者", "空守", "空の評議員" } };
    private static readonly string[] Ids = { "EnvoyEscort", "EmergencyRationDrop", "TradeTariffWaiver", "GarrisonReinforcement" };
    private static readonly string[] PermitEn = { "Envoy escort", "Emergency ration drop", "Trade tariff waiver", "Garrison reinforcement" };
    private static readonly string[] PermitJa = { "使節護衛", "緊急食糧投下", "交易関税免除", "守備隊増援" };
    private static readonly int[] Costs = { 3, 4, 2, 6 };
    private static readonly long[] Cooldowns = { 60000, 60000, 60000, 120000 };
    private static readonly string[] DlcNames = { "Royalty", "Ideology", "Biotech", "Odyssey" };
    private static readonly string Excluded = "Anom" + "aly";

    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name + " (no exception)"); }
        catch (T) { Check(true, name); }
        catch (Exception ex) { Check(false, name + " (" + ex.GetType().Name + ")"); }
    }
    private static RoyalPrivilegeSnapshot NewActive()
    { return new RoyalPrivilegeSnapshot("pawn-1", "Starmound", new string[] { "Royalty" }); }
    private static string Rehash(string xml)
    {
        int start = xml.IndexOf(" digest=\"", StringComparison.Ordinal);
        int end = xml.IndexOf('"', start + 9);
        if (start < 0 || end < 0) throw new InvalidOperationException("Digest attribute missing");
        string payload = xml.Remove(start, end - start + 1);
        byte[] digest;
        using (SHA256 hash = SHA256.Create()) digest = hash.ComputeHash(Encoding.UTF8.GetBytes(payload));
        StringBuilder hex = new StringBuilder();
        foreach (byte b in digest) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
        return payload.Insert(start, " digest=\"" + hex.ToString() + "\"");
    }
    private static void InvalidXml(string xml, string name)
    {
        Check(xml != mutationBaseline, name + " mutation applied");
        string rehashed = Rehash(xml);
        Reject<Exception>(delegate { RoyalPrivilegeXml.Deserialize(rehashed); }, name);
    }

    private static void Catalogue()
    {
        Check(RoyalTitlePrivilegeMatrixModel.Titles().Count == 18, "title count");
        for (int n = 0; n < Nations.Length; n++) for (int tier = 1; tier <= 3; tier++)
        {
            RoyalPrivilegeTitle title = RoyalTitlePrivilegeMatrixModel.Title(Nations[n], tier);
            Check(title.Nation == Nations[n] && title.NationJapanese == NationsJa[n], "nation " + n);
            Check(title.Tier == tier && title.RequiredFavor == tier * 5, "title tier " + n + "/" + tier);
            Check(title.English == Names[n, tier - 1] && title.Japanese == NamesJa[n, tier - 1], "title names " + n + "/" + tier);
            RoyalPrivilegeTitle listed = RoyalTitlePrivilegeMatrixModel.Titles()[n * 3 + tier - 1];
            Check(listed.Nation == Nations[n] && listed.Tier == tier, "catalogue order");
        }
        Check(RoyalTitlePrivilegeMatrixModel.Support().Count == 4, "permit count");
        for (int i = 0; i < Ids.Length; i++)
        {
            RoyalPrivilegePermit permit = RoyalTitlePrivilegeMatrixModel.Permit(Ids[i]);
            Check(permit.Id == Ids[i] && permit.English == PermitEn[i] && permit.Japanese == PermitJa[i], "permit names " + i);
            Check(permit.FavorCost == Costs[i] && permit.CooldownTicks == Cooldowns[i], "permit costs " + i);
            Check(RoyalTitlePrivilegeMatrixModel.Support()[i].Id == Ids[i], "permit order " + i);
        }
        Reject<NotSupportedException>(delegate { ((IList<RoyalPrivilegeTitle>)RoyalTitlePrivilegeMatrixModel.Titles()).Clear(); }, "titles readonly");
        Reject<NotSupportedException>(delegate { ((IList<RoyalPrivilegePermit>)RoyalTitlePrivilegeMatrixModel.Support()).Clear(); }, "permits readonly");
    }
    private static void States()
    {
        for (int n = 0; n < Nations.Length; n++) for (int mask = 0; mask < 16; mask++)
        {
            List<string> dlcs = new List<string>();
            for (int d = 3; d >= 0; d--) if ((mask & (1 << d)) != 0) dlcs.Add(DlcNames[d]);
            RoyalPrivilegeSnapshot initial = new RoyalPrivilegeSnapshot("actor_1", Nations[n], dlcs);
            Check(initial.ActorId == "actor_1" && initial.Nation == Nations[n] && initial.Tier == 0 && initial.Favor == 0, "initial state");
            Check(initial.RoyaltyActive == ((mask & 1) != 0), "active flag");
            string xml = RoyalPrivilegeXml.Serialize(initial);
            Check(RoyalPrivilegeXml.Serialize(RoyalPrivilegeXml.Deserialize(xml)) == xml, "initial exact XML");
            if (!initial.RoyaltyActive)
            {
                Check(Object.ReferenceEquals(initial, initial.GrantFavor(1)), "inactive favor");
                Check(Object.ReferenceEquals(initial, initial.EarnNextTitle()), "inactive title");
                foreach (string id in Ids) Check(Object.ReferenceEquals(initial, initial.RequestPermit(id, 0)), "inactive permit");
            }
            else
            {
                RoyalPrivilegeSnapshot funded = initial.GrantFavor(30);
                RoyalPrivilegeSnapshot one = funded.EarnNextTitle();
                RoyalPrivilegeSnapshot two = one.EarnNextTitle();
                RoyalPrivilegeSnapshot three = two.EarnNextTitle();
                Check(initial.Favor == 0 && funded.Favor == 30 && funded.Tier == 0, "immutable funding");
                Check(one.Tier == 1 && one.Favor == 25 && two.Tier == 2 && two.Favor == 15 && three.Tier == 3 && three.Favor == 0, "title advancement");
                Reject<InvalidOperationException>(delegate { three.EarnNextTitle(); }, "maximum title");
                Check(RoyalPrivilegeXml.Serialize(RoyalPrivilegeXml.Deserialize(RoyalPrivilegeXml.Serialize(three))) == RoyalPrivilegeXml.Serialize(three), "advanced exact XML");
            }
            Reject<NotSupportedException>(delegate { ((IList<string>)initial.Dlcs).Clear(); }, "dlc readonly");
            int before = initial.Dlcs.Count; dlcs.Clear(); Check(initial.Dlcs.Count == before, "defensive DLC copy");
        }
        for (int i = 0; i < Ids.Length; i++)
        {
            string id = Ids[i]; int cost = Costs[i]; long cooldown = Cooldowns[i];
            RoyalPrivilegeSnapshot ready = NewActive().GrantFavor(5 + cost * 2).EarnNextTitle();
            RoyalPrivilegeSnapshot used = ready.RequestPermit(id, 0);
            Check(ready.Favor == cost * 2 && ready.NextPermitTick(id) == 0, "permit source immutable");
            Check(used.Favor == cost && used.NextPermitTick(id) == cooldown, "permit first use");
            for (int j = 0; j < Ids.Length; j++) if (j != i) Check(used.NextPermitTick(Ids[j]) == 0, "separate cooldown");
            Reject<InvalidOperationException>(delegate { used.RequestPermit(id, cooldown - 1); }, "cooldown before boundary");
            RoyalPrivilegeSnapshot again = used.RequestPermit(id, cooldown);
            Check(again.Favor == 0 && again.NextPermitTick(id) == cooldown * 2, "cooldown exact boundary");
            Reject<InvalidOperationException>(delegate { again.RequestPermit(id, cooldown * 2); }, "insufficient permit favor");
            Reject<OverflowException>(delegate { ready.RequestPermit(id, Int64.MaxValue); }, "tick overflow");
            Check(RoyalPrivilegeXml.Serialize(RoyalPrivilegeXml.Deserialize(RoyalPrivilegeXml.Serialize(again))) == RoyalPrivilegeXml.Serialize(again), "permit exact XML");
        }
        Reject<InvalidOperationException>(delegate { NewActive().EarnNextTitle(); }, "insufficient title favor");
        Reject<InvalidOperationException>(delegate { NewActive().GrantFavor(4).EarnNextTitle(); }, "title below boundary");
        Check(NewActive().GrantFavor(5).EarnNextTitle().Favor == 0, "title exact boundary");
        Reject<InvalidOperationException>(delegate { NewActive().GrantFavor(100).RequestPermit(Ids[0], 0); }, "permit requires title");
        Reject<OverflowException>(delegate { NewActive().GrantFavor(Int32.MaxValue).GrantFavor(1); }, "favor overflow");
        Check(NewActive().GrantFavor(Int32.MaxValue).Favor == Int32.MaxValue, "max favor");
        Check(new RoyalPrivilegeSnapshot(new string('a', 128), "Forge", new string[0]).ActorId.Length == 128, "maximum identifier");
    }
    private static void Inputs()
    {
        Reject<ArgumentNullException>(delegate { RoyalTitlePrivilegeMatrixModel.Title(null, 1); }, "null nation");
        Reject<ArgumentException>(delegate { RoyalTitlePrivilegeMatrixModel.Title("", 1); }, "empty nation");
        Reject<ArgumentException>(delegate { RoyalTitlePrivilegeMatrixModel.Title("starmound", 1); }, "unknown nation");
        Reject<ArgumentOutOfRangeException>(delegate { RoyalTitlePrivilegeMatrixModel.Title("Forge", 0); }, "tier zero");
        Reject<ArgumentOutOfRangeException>(delegate { RoyalTitlePrivilegeMatrixModel.Title("Forge", 4); }, "tier four");
        Reject<ArgumentNullException>(delegate { RoyalTitlePrivilegeMatrixModel.Permit(null); }, "null permit");
        Reject<ArgumentException>(delegate { RoyalTitlePrivilegeMatrixModel.Permit(""); }, "empty permit");
        Reject<ArgumentException>(delegate { RoyalTitlePrivilegeMatrixModel.Permit("unknown"); }, "unknown permit");
        Reject<ArgumentNullException>(delegate { new RoyalPrivilegeSnapshot(null, "Forge", new string[0]); }, "null actor");
        Reject<ArgumentException>(delegate { new RoyalPrivilegeSnapshot("", "Forge", new string[0]); }, "empty actor");
        Reject<ArgumentException>(delegate { new RoyalPrivilegeSnapshot("bad actor", "Forge", new string[0]); }, "invalid actor");
        Reject<ArgumentException>(delegate { new RoyalPrivilegeSnapshot(new string('x', 129), "Forge", new string[0]); }, "long actor");
        Reject<ArgumentException>(delegate { new RoyalPrivilegeSnapshot(Excluded, "Forge", new string[0]); }, "excluded actor");
        Reject<ArgumentNullException>(delegate { new RoyalPrivilegeSnapshot("p", "Forge", null); }, "null DLC collection");
        Reject<ArgumentNullException>(delegate { new RoyalPrivilegeSnapshot("p", "Forge", new string[] { null }); }, "null DLC");
        Reject<ArgumentException>(delegate { new RoyalPrivilegeSnapshot("p", "Forge", new string[] { "" }); }, "empty DLC");
        Reject<ArgumentException>(delegate { new RoyalPrivilegeSnapshot("p", "Forge", new string[] { "Royalty", "Royalty" }); }, "duplicate DLC");
        Reject<ArgumentException>(delegate { new RoyalPrivilegeSnapshot("p", "Forge", new string[] { Excluded }); }, "excluded DLC");
        Reject<ArgumentException>(delegate { new RoyalPrivilegeSnapshot("p", "Forge", new string[] { "royalty" }); }, "DLC case");
        Reject<ArgumentOutOfRangeException>(delegate { NewActive().GrantFavor(0); }, "zero favor");
        Reject<ArgumentOutOfRangeException>(delegate { NewActive().GrantFavor(-1); }, "negative favor");
        Reject<ArgumentOutOfRangeException>(delegate { NewActive().RequestPermit(Ids[0], -1); }, "negative tick");
        Reject<ArgumentException>(delegate { NewActive().NextPermitTick("unknown"); }, "unknown cooldown");
        Reject<ArgumentNullException>(delegate { RoyalPrivilegeXml.Serialize(null); }, "null serialize");
        Reject<ArgumentNullException>(delegate { RoyalPrivilegeXml.Digest(null); }, "null digest");
        Reject<ArgumentNullException>(delegate { RoyalPrivilegeXml.Deserialize(null); }, "null XML");
        Reject<FormatException>(delegate { RoyalPrivilegeXml.Deserialize(""); }, "empty XML");
        Reject<FormatException>(delegate { RoyalPrivilegeXml.Deserialize(new string('x', 65537)); }, "oversized XML");
    }
    private static void XmlMutations()
    {
        RoyalPrivilegeSnapshot state = NewActive().GrantFavor(100).EarnNextTitle().RequestPermit(Ids[0], 12);
        string xml = RoyalPrivilegeXml.Serialize(state);
        mutationBaseline = xml;
        Check(RoyalPrivilegeXml.Serialize(RoyalPrivilegeXml.Deserialize(xml)) == xml, "full XML exact round trip");
        Check(Rehash(xml) == xml, "independent digest matches");
        string validEdit = Rehash(xml.Replace("favor=\"92\"", "favor=\"91\""));
        Check(RoyalPrivilegeXml.Deserialize(validEdit).Favor == 91, "valid rehashed edit accepted");
        Reject<FormatException>(delegate { RoyalPrivilegeXml.Deserialize(xml.Replace("favor=\"92\"", "favor=\"91\"")); }, "unrehashed edit");
        InvalidXml(xml.Replace("version=\"1\"", "version=\"2\""), "version");
        InvalidXml(xml.Replace("actor=\"pawn-1\"", "actor=\"\""), "empty actor XML");
        InvalidXml(xml.Replace("actor=\"pawn-1\"", "actor=\"" + Excluded + "\""), "excluded actor XML");
        InvalidXml(xml.Replace("nation=\"Starmound\"", "nation=\"Unknown\""), "unknown nation XML");
        InvalidXml(xml.Replace("tier=\"1\"", "tier=\"4\""), "tier range XML");
        InvalidXml(xml.Replace("tier=\"1\"", "tier=\"01\""), "noncanonical tier XML");
        InvalidXml(xml.Replace("favor=\"92\"", "favor=\"-1\""), "negative favor XML");
        InvalidXml(xml.Replace("favor=\"92\"", "favor=\"2147483648\""), "favor overflow XML");
        InvalidXml(xml.Replace("version=\"1\"", "version=\"1\" extra=\"1\""), "extra attribute");
        InvalidXml(xml.Replace(" actor=\"pawn-1\"", ""), "missing attribute");
        InvalidXml(xml.Replace("<Dlc id=\"Royalty\" />", "<Dlc id=\"Royalty\" /><Dlc id=\"Royalty\" />"), "duplicate DLC XML");
        InvalidXml(xml.Replace("<Dlc id=\"Royalty\" />", "<Dlc id=\"" + Excluded + "\" />"), "excluded DLC XML");
        InvalidXml(xml.Replace("<Dlc id=\"Royalty\" />", ""), "inactive state XML");
        InvalidXml(xml.Replace("<Dlc id=\"Royalty\" />", "<Dlc id=\"Royalty\">text</Dlc>"), "DLC text");
        InvalidXml(xml.Replace("<Dlc id=\"Royalty\" />", "<Dlc id=\"Royalty\" extra=\"x\" />"), "DLC extra attribute");
        InvalidXml(xml.Replace("<Permit id=\"EnvoyEscort\" next=\"60012\" />", ""), "missing permit");
        InvalidXml(xml.Replace("<Permit id=\"EnvoyEscort\" next=\"60012\" />", "<Permit id=\"EnvoyEscort\" next=\"60012\" /><Permit id=\"EnvoyEscort\" next=\"60012\" />"), "duplicate permit");
        InvalidXml(xml.Replace("id=\"EnvoyEscort\"", "id=\"Unknown\""), "unknown permit XML");
        InvalidXml(xml.Replace("next=\"60012\"", "next=\"1\""), "invalid cooldown XML");
        InvalidXml(xml.Replace("next=\"60012\"", "next=\"-1\""), "negative cooldown XML");
        InvalidXml(xml.Replace("next=\"60012\"", "next=\"9223372036854775808\""), "cooldown overflow XML");
        InvalidXml(xml.Replace("<Permit id=\"EnvoyEscort\"", "<Other id=\"EnvoyEscort\""), "unknown child");
        InvalidXml(xml.Replace("</RoyalPrivilege>", "<!-- comment --></RoyalPrivilege>"), "comment child");
        InvalidXml(xml.Replace("<RoyalPrivilege ", "<RoyalPrivilege xmlns=\"urn:bad\" "), "namespace");
        Reject<Exception>(delegate { RoyalPrivilegeXml.Deserialize("<!DOCTYPE RoyalPrivilege [<!ENTITY x 'x'>]>" + xml); }, "DTD rejected");
        Reject<Exception>(delegate { RoyalPrivilegeXml.Deserialize("<!DOCTYPE RoyalPrivilege SYSTEM 'file:///no-such-file'>" + xml); }, "external DTD rejected");
    }
    public static int Main()
    {
        try { Catalogue(); States(); Inputs(); XmlMutations(); }
        catch (Exception ex) { failed++; Console.WriteLine("UNEXPECTED: " + ex); }
        Console.WriteLine("Passed: " + passed + "; failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
