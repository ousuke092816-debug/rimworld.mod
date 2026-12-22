using System;
using System.Collections.Generic;
using System.Xml;
using Inheritance.World;

internal static class Tests
{
    private static int passed, failed;
    private static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    private static void Throws<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name); }
        catch (T) { Check(true, name); }
        catch (Exception e) { Check(false, name + " (" + e.GetType().Name + ")"); }
    }
    private static DistrictReturnPerson P(string id, DistrictPersonLocation location, string carrier) { return new DistrictReturnPerson(id, location, carrier); }
    private static DistrictReturnAndMapPreservationContractModel M(DistrictReturnPerson[] people, string[] dlcs, bool home, int tiles, bool map, bool site)
    { return new DistrictReturnAndMapPreservationContractModel(people, dlcs, home, tiles, map, site); }
    private static void BadXml(string xml, string name) { Throws<Exception>(delegate { DistrictReturnAndMapPreservationContractModel.FromXml(xml); }, name); }
    private static int Main()
    {
        string[] packs = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        DistrictReturnPerson a = P("a", DistrictPersonLocation.District, null);
        DistrictReturnPerson b = P("b", DistrictPersonLocation.District, "a");
        DistrictReturnPerson c = P("c", DistrictPersonLocation.Home, null);
        DistrictReturnAndMapPreservationContractModel m = M(new DistrictReturnPerson[] { c, b, a }, packs, false, 1, true, true);
        Check(!m.HomeAvailable, "home unavailable"); Check(m.AvailableTiles == 1 && m.CanEnter, "entry");
        Check(m.MapPresent && m.SitePresent, "preservation"); Check(!m.ReturnComplete && !m.CanRemoveDistrict, "pending blocks removal");
        Check(m.People.Count == 3 && m.People[0].Id == "a" && m.People[2].Id == "c", "people sorted");
        Check(m.PendingPeople.Count == 2 && m.PendingPeople[0] == "a" && m.PendingPeople[1] == "b", "pending sorted");
        Check(m.People[1].CarrierId == "a", "carrier retained");
        Check(m.Dlcs.Count == 4 && m.Dlcs[0] == "Biotech" && m.Dlcs[3] == "Royalty", "packs sorted");
        Throws<NotSupportedException>(delegate { m.People.Add(a); }, "people immutable");
        Throws<NotSupportedException>(delegate { m.Dlcs.Add("Royalty"); }, "packs immutable");
        Throws<NotSupportedException>(delegate { m.PendingPeople.Add("x"); }, "pending immutable");
        DistrictReturnAndMapPreservationContractModel empty = M(new DistrictReturnPerson[0], new string[0], true, 0, false, false);
        Check(empty.ReturnComplete && empty.CanRemoveDistrict && !empty.CanEnter, "empty complete");
        Check(empty.HomeAvailable && !empty.MapPresent && !empty.SitePresent, "empty flags");
        DistrictReturnAndMapPreservationContractModel done = M(new DistrictReturnPerson[] { c }, packs, true, 0, false, false);
        Check(done.ReturnComplete && done.CanRemoveDistrict && done.PendingPeople.Count == 0, "home complete");
        DistrictReturnAndMapPreservationContractModel unknown = M(new DistrictReturnPerson[] { P("u", DistrictPersonLocation.Unknown, null) }, new string[0], true, 0, true, true);
        Check(!unknown.ReturnComplete && unknown.PendingPeople[0] == "u", "unknown pending");
        Throws<ArgumentNullException>(delegate { P(null, DistrictPersonLocation.Home, null); }, "null id");
        Throws<ArgumentException>(delegate { P("", DistrictPersonLocation.Home, null); }, "empty id");
        Throws<ArgumentException>(delegate { P(" a", DistrictPersonLocation.Home, null); }, "spaced id");
        Throws<XmlException>(delegate { P("a\u0001", DistrictPersonLocation.Home, null); }, "invalid xml character");
        Throws<ArgumentOutOfRangeException>(delegate { P("a", (DistrictPersonLocation)99, null); }, "invalid location");
        Throws<ArgumentException>(delegate { P("a", DistrictPersonLocation.Home, " "); }, "invalid carrier id");
        Throws<ArgumentNullException>(delegate { M(null, packs, true, 0, true, true); }, "null people");
        Throws<ArgumentNullException>(delegate { M(new DistrictReturnPerson[0], null, true, 0, true, true); }, "null packs");
        Throws<ArgumentOutOfRangeException>(delegate { M(new DistrictReturnPerson[0], packs, true, -1, true, true); }, "negative tiles");
        Throws<ArgumentException>(delegate { M(new DistrictReturnPerson[] { null }, packs, true, 0, true, true); }, "null person");
        Throws<ArgumentException>(delegate { M(new DistrictReturnPerson[] { a, a }, packs, true, 0, true, true); }, "duplicate person");
        Throws<ArgumentException>(delegate { M(new DistrictReturnPerson[] { b }, packs, true, 0, true, true); }, "missing carrier");
        Throws<ArgumentException>(delegate { M(new DistrictReturnPerson[] { P("a", DistrictPersonLocation.Home, "a") }, packs, true, 0, true, true); }, "self carrier");
        Throws<ArgumentException>(delegate { M(new DistrictReturnPerson[] { P("a", DistrictPersonLocation.Home, null), b }, packs, true, 0, true, true); }, "carrier location");
        Throws<ArgumentException>(delegate { M(new DistrictReturnPerson[] { a, b, P("d", DistrictPersonLocation.District, "b") }, packs, true, 0, true, true); }, "nested carrier");
        Throws<ArgumentException>(delegate { M(new DistrictReturnPerson[] { a }, packs, true, 0, false, true); }, "missing map");
        Throws<ArgumentException>(delegate { M(new DistrictReturnPerson[] { a }, packs, true, 0, true, false); }, "missing site");
        Throws<ArgumentNullException>(delegate { M(new DistrictReturnPerson[0], new string[] { null }, true, 0, true, true); }, "null pack");
        Throws<ArgumentException>(delegate { M(new DistrictReturnPerson[0], new string[] { "Royalty", "Royalty" }, true, 0, true, true); }, "duplicate pack");
        Throws<ArgumentException>(delegate { M(new DistrictReturnPerson[0], new string[] { "Anomaly" }, true, 0, true, true); }, "excluded pack");
        Throws<ArgumentException>(delegate { M(new DistrictReturnPerson[0], new string[] { "royalty" }, true, 0, true, true); }, "pack case");
        string xml = m.ToXml();
        DistrictReturnAndMapPreservationContractModel round = DistrictReturnAndMapPreservationContractModel.FromXml(xml);
        Check(round.ToXml() == xml, "roundtrip xml"); Check(round.Sha256() == m.Sha256(), "roundtrip digest");
        Check(m.Sha256().Length == 64, "digest length"); Check(done.Sha256() != m.Sha256(), "digest changes");
        Check(M(new DistrictReturnPerson[] { a, b, c }, new string[] { "Odyssey", "Biotech", "Ideology", "Royalty" }, false, 1, true, true).ToXml() == xml, "canonical ordering");
        DistrictReturnAndMapPreservationContractModel escaped = M(new DistrictReturnPerson[] { P("a&<\"", DistrictPersonLocation.Home, null) }, new string[0], true, 0, false, false);
        Check(DistrictReturnAndMapPreservationContractModel.FromXml(escaped.ToXml()).People[0].Id == "a&<\"", "escaped identifier");
        Throws<ArgumentNullException>(delegate { DistrictReturnAndMapPreservationContractModel.FromXml(null); }, "null xml");
        BadXml("<!DOCTYPE districtReturn [<!ENTITY x 'x'>]><districtReturn home='true' tiles='0' map='true' site='true'/>", "dtd prohibited");
        BadXml("<wrong home='true' tiles='0' map='true' site='true'/>", "root");
        BadXml("<districtReturn home='true' tiles='0' map='true'/>", "missing attribute");
        BadXml("<districtReturn home='true' tiles='0' map='true' site='true' extra='x'/>", "extra root attribute");
        BadXml("<districtReturn home='maybe' tiles='0' map='true' site='true'/>", "invalid boolean");
        BadXml("<districtReturn home='true' tiles='-1' map='true' site='true'/>", "negative xml tiles");
        BadXml("<districtReturn home='true' tiles='x' map='true' site='true'/>", "invalid xml tiles");
        BadXml("<districtReturn home='true' tiles='0' map='true' site='true'><x/></districtReturn>", "unknown element");
        BadXml("<districtReturn home='true' tiles='0' map='true' site='true'><dlc id='Royalty' extra='x'/></districtReturn>", "extra child attribute");
        BadXml("<districtReturn home='true' tiles='0' map='true' site='true'><dlc/></districtReturn>", "missing child attribute");
        BadXml("<districtReturn home='true' tiles='0' map='true' site='true'><person id='a' location='1'/></districtReturn>", "numeric location");
        BadXml("<districtReturn home='true' tiles='0' map='true' site='true'><person id='a' location='home'/></districtReturn>", "location case");
        BadXml("<districtReturn home='true' tiles='0' map='true' site='true'><person id='a' location='Home'>text</person></districtReturn>", "child content");
        BadXml("<districtReturn home='true' tiles='0' map='true' site='true'><person id='a' location='District'/></districtReturnX>", "malformed xml");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 && passed >= 40 ? 0 : 1;
    }
}
