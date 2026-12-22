using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Inheritance.World;

public static class PlayerCityEvacuationAndRecaptureModelTests
{
    private static int passed;
    private static int failed;
    private static void Check(bool condition, string name)
    {
        if (condition) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Reject(Action action, string name)
    {
        bool rejected = false;
        try { action(); }
        catch (ArgumentException) { rejected = true; }
        catch (FormatException) { rejected = true; }
        catch (InvalidOperationException) { rejected = true; }
        catch (NotSupportedException) { rejected = true; }
        catch (System.Xml.XmlException) { rejected = true; }
        catch (OverflowException) { rejected = true; }
        Check(rejected, name);
    }
    private static CityFallResident Resident(string id, EvacueeKind kind, bool child, bool injured, int health, string state, int weight)
    { return new CityFallResident(id, id, kind, child, injured, health, state, weight); }
    private static PlayerCityEvacuationAndRecaptureModel Model(int cities, int capacity, CityFallPhase phase, IEnumerable<CityFallResident> residents, IEnumerable<CityFallCargo> cargo)
    { return new PlayerCityEvacuationAndRecaptureModel("city", "raid", 0, 5, cities, capacity, phase, residents, cargo); }
    private static string Rehash(string xml)
    {
        Match match = Regex.Match(xml, " sha256=\"[0-9a-f]{64}\"");
        if (!match.Success) throw new Exception("Fixture has no digest");
        string body = xml.Remove(match.Index, match.Length);
        byte[] hash;
        using (SHA256 sha = SHA256.Create()) hash = sha.ComputeHash(Encoding.UTF8.GetBytes(body));
        StringBuilder hex = new StringBuilder();
        foreach (byte b in hash) hex.Append(b.ToString("x2"));
        return body.Insert(match.Index, " sha256=\"" + hex.ToString() + "\"");
    }
    private static void Mutation(string original, string oldValue, string newValue, string name)
    {
        Check(original.Contains(oldValue), "mutation fixture " + name);
        string changed = Rehash(original.Replace(oldValue, newValue));
        Reject(delegate { PlayerCityEvacuationAndRecaptureModel.FromXml(changed); }, "rehashed " + name);
    }
    public static int Main()
    {
        CityFallResident child = Resident("child", EvacueeKind.Person, true, true, 100, "family & <home>", 2);
        CityFallResident injured = Resident("injured", EvacueeKind.Person, false, true, 0, "wound", 3);
        CityFallResident adult = Resident("adult", EvacueeKind.Person, false, false, 50, "skills", 1);
        CityFallResident animal = Resident("animal", EvacueeKind.Animal, false, true, 90, "bond", 2);
        CityFallCargo first = new CityFallCargo("food", 2, 0);
        CityFallCargo second = new CityFallCargo("tools", 1, 1);
        CityFallResident[] people = new CityFallResident[] { animal, adult, injured, child };
        CityFallCargo[] goods = new CityFallCargo[] { second, first };
        PlayerCityEvacuationAndRecaptureModel all = Model(1, 11, CityFallPhase.Warning, people, goods);
        Check(all.Residents.Count == 4 && all.Residents[0].Id == "child" && all.Residents[1].Id == "injured" && all.Residents[2].Id == "adult" && all.Residents[3].Id == "animal", "resident priority and child precedence");
        Check(all.Cargo[0].Id == "food" && all.Cargo[1].Id == "tools", "cargo priority");
        Check(all.Evacuated.Count == 4 && all.Remaining.Count == 0 && all.LoadedCargo.Count == 2 && all.UsedCapacity == 11, "exact capacity");
        Check(!all.CampEstablished && all.RecapturedResidents.Count == 0, "warning state");
        PlayerCityEvacuationAndRecaptureModel partial = Model(1, 4, CityFallPhase.Warning, people, goods);
        Check(partial.Evacuated.Count == 2 && partial.Evacuated[0].Id == "child" && partial.Evacuated[1].Id == "adult", "skip overweight resident");
        Check(partial.Remaining.Count == 2 && partial.Remaining[0].Id == "injured" && partial.Remaining[1].Id == "animal", "remaining order");
        Check(partial.LoadedCargo.Count == 1 && partial.LoadedCargo[0].Id == "tools" && partial.UsedCapacity == 4, "skip overweight cargo");
        PlayerCityEvacuationAndRecaptureModel zero = Model(1, 0, CityFallPhase.Warning, people, goods);
        Check(zero.Evacuated.Count == 0 && zero.Remaining.Count == 4 && zero.UsedCapacity == 0, "zero capacity");
        Check(!zero.Fall(5).CampEstablished, "no evacuated camp");
        Check(!Model(2, 11, CityFallPhase.Warning, people, goods).Fall(6).CampEstablished, "other city remains");
        Reject(delegate { partial.Fall(4); }, "early fall");
        Reject(delegate { partial.Recapture(); }, "early recapture");
        PlayerCityEvacuationAndRecaptureModel fallen = partial.Fall(5);
        Check(partial.Phase == CityFallPhase.Warning && fallen.Phase == CityFallPhase.Fallen && fallen.CampEstablished, "immutable fall");
        Reject(delegate { fallen.Fall(6); }, "repeated fall");
        PlayerCityEvacuationAndRecaptureModel recaptured = fallen.Recapture();
        Check(recaptured.Phase == CityFallPhase.Recaptured && recaptured.CampEstablished && recaptured.RecapturedResidents.Count == 2, "recapture phase");
        CityFallResident restored = recaptured.RecapturedResidents[0];
        Check(restored.Id == "injured" && restored.Name == "injured" && restored.Kind == EvacueeKind.Person && !restored.Child && restored.Injured && restored.Health == 0 && restored.State == "wound" && restored.Weight == 3, "resident state preserved");
        Reject(delegate { recaptured.Recapture(); }, "repeated recapture");
        Reject(delegate { recaptured.Fall(5); }, "fall after recapture");
        Reject(delegate { all.Residents.Clear(); }, "read-only residents");
        Reject(delegate { all.Cargo.Clear(); }, "read-only cargo");
        Reject(delegate { all.Evacuated.Clear(); }, "read-only evacuated");
        Reject(delegate { all.Remaining.Clear(); }, "read-only remaining");
        Reject(delegate { all.LoadedCargo.Clear(); }, "read-only loaded");
        CityFallResident[] ties = new CityFallResident[] { Resident("z", EvacueeKind.Person, false, false, 0, "s", 1), Resident("a", EvacueeKind.Person, false, false, 100, "s", 1) };
        CityFallCargo[] cargoTies = new CityFallCargo[] { new CityFallCargo("z", 1, 7), new CityFallCargo("a", 1, 7) };
        PlayerCityEvacuationAndRecaptureModel tied = Model(1, 3, CityFallPhase.Warning, ties, cargoTies);
        Check(tied.Evacuated[0].Id == "a" && tied.Evacuated[1].Id == "z" && tied.LoadedCargo[0].Id == "a", "ordinal tie break");
        for (int capacity = 0; capacity <= 12; capacity++)
        {
            PlayerCityEvacuationAndRecaptureModel m = Model(1, capacity, CityFallPhase.Warning, people, goods);
            int[] weights = new int[] { 2, 3, 1, 2, 2, 1 };
            int used = 0, persons = 0, items = 0;
            for (int i = 0; i < weights.Length; i++) if (used + weights[i] <= capacity) { used += weights[i]; if (i < 4) persons++; else items++; }
            Check(m.UsedCapacity == used && m.Evacuated.Count == persons && m.LoadedCargo.Count == items && m.Remaining.Count == 4 - persons, "capacity " + capacity);
        }
        Check(Model(Int32.MaxValue, 1000000000, CityFallPhase.Warning, people, goods).UsedCapacity == 11, "maximum capacity and cities");
        Check(new CityFallCargo("x", 1000000, 1000000).Weight == 1000000, "cargo maxima");
        Check(Resident("x", EvacueeKind.Person, false, false, 100, new String('s', 512), 1000000).State.Length == 512, "resident maxima");
        string[] badText = new string[] { null, "", " ", " x", "x ", new String('x', 513), "a\u0001b", "AnOmAlY" };
        foreach (string s in badText)
        {
            string value = s;
            Reject(delegate { new CityFallResident(value, "n", EvacueeKind.Person, false, false, 1, "s", 1); }, "bad resident id");
            Reject(delegate { new CityFallResident("id", value, EvacueeKind.Person, false, false, 1, "s", 1); }, "bad name");
            Reject(delegate { new CityFallResident("id", "n", EvacueeKind.Person, false, false, 1, value, 1); }, "bad state");
            Reject(delegate { new CityFallCargo(value, 1, 0); }, "bad cargo id");
            Reject(delegate { new PlayerCityEvacuationAndRecaptureModel(value, "t", 0, 1, 1, 1, CityFallPhase.Warning, people, goods); }, "bad city");
            Reject(delegate { new PlayerCityEvacuationAndRecaptureModel("c", value, 0, 1, 1, 1, CityFallPhase.Warning, people, goods); }, "bad threat");
        }
        foreach (int health in new int[] { -1, 101, Int32.MinValue, Int32.MaxValue }) { int n = health; Reject(delegate { Resident("x", EvacueeKind.Person, false, false, n, "s", 1); }, "health range"); }
        foreach (int weight in new int[] { -1, 0, 1000001, Int32.MaxValue }) { int n = weight; Reject(delegate { Resident("x", EvacueeKind.Person, false, false, 1, "s", n); }, "resident weight"); Reject(delegate { new CityFallCargo("x", n, 0); }, "cargo weight"); }
        foreach (int priority in new int[] { -1, 1000001, Int32.MaxValue }) { int n = priority; Reject(delegate { new CityFallCargo("x", 1, n); }, "cargo priority range"); }
        Reject(delegate { Resident("x", (EvacueeKind)0, false, false, 1, "s", 1); }, "kind range");
        Reject(delegate { Resident("x", EvacueeKind.Animal, true, false, 1, "s", 1); }, "animal child");
        Reject(delegate { new PlayerCityEvacuationAndRecaptureModel("c", "t", -1, 1, 1, 0, CityFallPhase.Warning, people, goods); }, "negative warning");
        Reject(delegate { new PlayerCityEvacuationAndRecaptureModel("c", "t", 5, 5, 1, 0, CityFallPhase.Warning, people, goods); }, "attack equals warning");
        Reject(delegate { new PlayerCityEvacuationAndRecaptureModel("c", "t", 5, 4, 1, 0, CityFallPhase.Warning, people, goods); }, "attack before warning");
        Reject(delegate { Model(0, 0, CityFallPhase.Warning, people, goods); }, "zero cities");
        Reject(delegate { Model(1, -1, CityFallPhase.Warning, people, goods); }, "negative capacity");
        Reject(delegate { Model(1, 1000000001, CityFallPhase.Warning, people, goods); }, "capacity above maximum");
        Reject(delegate { Model(1, 0, (CityFallPhase)0, people, goods); }, "invalid phase");
        Reject(delegate { Model(1, 0, CityFallPhase.Warning, null, goods); }, "null residents");
        Reject(delegate { Model(1, 0, CityFallPhase.Warning, people, null); }, "null cargo");
        Reject(delegate { Model(1, 0, CityFallPhase.Warning, new CityFallResident[0], goods); }, "empty residents");
        Reject(delegate { Model(1, 0, CityFallPhase.Warning, new CityFallResident[] { null }, goods); }, "null resident");
        Reject(delegate { Model(1, 0, CityFallPhase.Warning, people, new CityFallCargo[] { null }); }, "null cargo item");
        Reject(delegate { Model(1, 0, CityFallPhase.Warning, new CityFallResident[] { child, child }, goods); }, "duplicate resident");
        Reject(delegate { Model(1, 0, CityFallPhase.Warning, people, new CityFallCargo[] { first, first }); }, "duplicate cargo");
        Check(Model(1, 0, CityFallPhase.Warning, new CityFallResident[] { child }, new CityFallCargo[0]).Cargo.Count == 0, "empty cargo accepted");
        List<CityFallResident> many = new List<CityFallResident>();
        for (int i = 0; i < 10001; i++) many.Add(Resident("p" + i, EvacueeKind.Person, false, false, 1, "s", 1));
        Check(Model(1, 0, CityFallPhase.Warning, many.GetRange(0, 10000), new CityFallCargo[0]).Residents.Count == 10000, "resident count maximum");
        Reject(delegate { Model(1, 0, CityFallPhase.Warning, many, goods); }, "resident count overflow");
        List<CityFallCargo> manyCargo = new List<CityFallCargo>();
        for (int i = 0; i < 10001; i++) manyCargo.Add(new CityFallCargo("g" + i, 1, 0));
        Check(Model(1, 0, CityFallPhase.Warning, new CityFallResident[] { child }, manyCargo.GetRange(0, 10000)).Cargo.Count == 10000, "cargo count maximum");
        Reject(delegate { Model(1, 0, CityFallPhase.Warning, people, manyCargo); }, "cargo count overflow");
        foreach (CityFallPhase phase in new CityFallPhase[] { CityFallPhase.Warning, CityFallPhase.Fallen, CityFallPhase.Recaptured })
        {
            PlayerCityEvacuationAndRecaptureModel m = Model(1, 4, phase, people, goods);
            string xml = m.ToXml();
            PlayerCityEvacuationAndRecaptureModel read = PlayerCityEvacuationAndRecaptureModel.FromXml(xml);
            Check(read.ToXml() == xml && read.Digest == m.Digest && read.Phase == phase && read.Remaining.Count == 2 && read.Residents[0].State == child.State, "exact round trip " + phase);
        }
        string valid = partial.ToXml();
        Check(valid.Contains("&amp;") && valid.Contains("&lt;"), "XML escaped text");
        Check(PlayerCityEvacuationAndRecaptureModel.FromXml(Rehash(valid.Replace("health=\"50\"", "health=\"51\""))).Residents[2].Health == 51, "valid rehashed change is accepted");
        Mutation(valid, "version=\"1\"", "version=\"2\"", "version");
        Mutation(valid, "city=\"city\"", "city=\"\"", "empty city");
        Mutation(valid, "threat=\"raid\"", "threat=\"AnOmAlY\"", "excluded text");
        Mutation(valid, "warning=\"0\"", "warning=\"5\"", "warning");
        Mutation(valid, "attack=\"5\"", "attack=\"0\"", "attack");
        Mutation(valid, "cities=\"1\"", "cities=\"0\"", "cities");
        Mutation(valid, "capacity=\"4\"", "capacity=\"1000000001\"", "capacity");
        Mutation(valid, "phase=\"1\"", "phase=\"4\"", "phase");
        Mutation(valid, "kind=\"1\"", "kind=\"9\"", "kind");
        Mutation(valid, "child=\"1\"", "child=\"true\"", "boolean");
        Mutation(valid, "health=\"50\"", "health=\"101\"", "health");
        Mutation(valid, "state=\"wound\"", "state=\"\"", "state");
        Mutation(valid, "weight=\"3\"", "weight=\"0\"", "weight");
        Mutation(valid, "priority=\"1\"", "priority=\"1000001\"", "priority");
        Mutation(valid, "id=\"adult\"", "id=\"child\"", "duplicate resident");
        Mutation(valid, "id=\"tools\"", "id=\"food\"", "duplicate cargo");
        Mutation(valid, "<residents>", "<residents extra=\"1\">", "container attribute");
        Mutation(valid, "<cargo>", "<cargo><unknown />", "unknown element");
        Mutation(valid, "<resident ", "<resident extra=\"1\" ", "extra attribute");
        Mutation(valid, "</residents>", "<unknown /></residents>", "resident element");
        Mutation(valid, "<item ", "<item extra=\"1\" ", "item attribute");
        Mutation(valid, "warning=\"0\"", "warning=\"00\"", "noncanonical number");
        Reject(delegate { PlayerCityEvacuationAndRecaptureModel.FromXml(null); }, "null XML");
        Reject(delegate { PlayerCityEvacuationAndRecaptureModel.FromXml(""); }, "empty XML");
        Reject(delegate { PlayerCityEvacuationAndRecaptureModel.FromXml(valid.Replace("health=\"50\"", "health=\"51\"")); }, "stale digest");
        Reject(delegate { PlayerCityEvacuationAndRecaptureModel.FromXml("<!DOCTYPE cityFall [<!ENTITY x 'bad'>]>" + valid); }, "DTD injection");
        Reject(delegate { PlayerCityEvacuationAndRecaptureModel.FromXml("<!DOCTYPE cityFall SYSTEM 'file:///missing'>" + valid); }, "external DTD injection");
        Console.WriteLine("Batch 206b: " + passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
