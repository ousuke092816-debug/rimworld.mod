using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using Inheritance.Core;

public static class ModLoadOrderAndDependencyResolverModelTests
{
    static int passed, failed;
    static void Check(bool value, string name) { if (value) passed++; else { failed++; Console.WriteLine("FAIL: " + name); } }
    static void Reject<T>(Action action, string name) where T : Exception
    {
        try { action(); failed++; Console.WriteLine("FAIL: " + name + " accepted"); }
        catch (T) { passed++; }
        catch (Exception e) { failed++; Console.WriteLine("FAIL: " + name + " threw " + e.GetType().Name); }
    }
    static ModLoadOrderDependency E(string a, string b) { return new ModLoadOrderDependency(a, b); }
    static ModLoadOrderAndDependencyResolverModel M(string[] ids, params ModLoadOrderDependency[] edges) { return new ModLoadOrderAndDependencyResolverModel(ids, edges); }
    static string Signed(string payload)
    {
        using (SHA256 s = SHA256.Create())
        {
            StringBuilder b = new StringBuilder();
            foreach (byte x in s.ComputeHash(Encoding.UTF8.GetBytes(payload))) b.Append(x.ToString("x2"));
            return "<snapshot digest=\"" + b + "\">" + payload + "</snapshot>";
        }
    }
    public static int Main()
    {
        string core = "ludeon.rimworld";
        string[] names = { "Royalty", "Ideology", "Biotech", "Odyssey" };
        foreach (string name in names) Check(ModLoadOrderAndDependencyResolverModel.DlcPackageId(name) == core + "." + name.ToLowerInvariant(), "DLC " + name);
        Reject<ArgumentNullException>(delegate { ModLoadOrderAndDependencyResolverModel.DlcPackageId(null); }, "null DLC");
        Reject<ArgumentException>(delegate { ModLoadOrderAndDependencyResolverModel.DlcPackageId("Anomaly"); }, "excluded DLC");
        Reject<ArgumentException>(delegate { ModLoadOrderAndDependencyResolverModel.DlcPackageId(" Royalty"); }, "DLC whitespace");
        ModLoadOrderAndDependencyResolverModel minimal = M(new string[] { core });
        Check(minimal.Mods.Count == 1, "minimal mods");
        Check(minimal.Dependencies.Count == 0, "minimal edges");
        Check(minimal.LoadOrder[0] == core, "minimal order");
        Check(minimal.Digest.Length == 64, "digest length");
        string[] ids = { "Z.mod", "inheritance.colony", "inheritance.world", "INHERITANCE.CORE", core, "a_mod", "ludeon.rimworld.royalty", "ludeon.rimworld.ideology", "ludeon.rimworld.biotech", "ludeon.rimworld.odyssey" };
        ModLoadOrderAndDependencyResolverModel model = M(ids, E("z.mod", "a_mod"), E(core, "z.mod"));
        Check(model.Mods.Count == ids.Length, "all mods");
        Check(model.Mods[0] == "a_mod", "canonical sorted mods");
        Check(model.LoadOrder[0] == core, "base first");
        Check(model.LoadOrder.IndexOf("z.mod") < model.LoadOrder.IndexOf("a_mod"), "explicit edge");
        Check(model.LoadOrder.IndexOf("inheritance.core") < model.LoadOrder.IndexOf("inheritance.world"), "world edge");
        Check(model.LoadOrder.IndexOf("inheritance.core") < model.LoadOrder.IndexOf("inheritance.colony"), "colony edge");
        Check(model.Dependencies.Count == 12, "implicit deduplication");
        Check(E("ABC", "Def").Before == "abc", "edge normalization");
        Reject<NotSupportedException>(delegate { model.Mods.Add("x"); }, "mods immutable");
        Reject<NotSupportedException>(delegate { model.LoadOrder.Add("x"); }, "order immutable");
        Reject<NotSupportedException>(delegate { model.Dependencies.Clear(); }, "edges immutable");
        ModLoadOrderAndDependencyResolverModel round = ModLoadOrderAndDependencyResolverModel.FromXml(model.ToXml());
        Check(round.ToXml() == model.ToXml(), "XML exact round trip");
        Check(round.Digest == model.Digest, "round digest");
        Check(String.Join("|", new List<string>(round.LoadOrder).ToArray()) == String.Join("|", new List<string>(model.LoadOrder).ToArray()), "round order");
        Check(ModLoadOrderAndDependencyResolverModel.FromXml(minimal.ToXml()).ToXml() == minimal.ToXml(), "minimal round trip");
        Reject<ArgumentNullException>(delegate { new ModLoadOrderAndDependencyResolverModel(null, new ModLoadOrderDependency[0]); }, "null ids");
        Reject<ArgumentNullException>(delegate { new ModLoadOrderAndDependencyResolverModel(new string[] { core }, null); }, "null edges");
        Reject<ArgumentException>(delegate { M(new string[0]); }, "missing base");
        Reject<ArgumentNullException>(delegate { M(new string[] { core, null }); }, "null id");
        foreach (string bad in new string[] { "", "space id", "a/b", "a:b", "a\n", new string('a', 129), "anomaly", "ludeon.rimworld.anomaly", "ludeon.rimworld.other" })
            Reject<ArgumentException>(delegate { M(new string[] { core, bad }); }, "bad id " + bad);
        Check(M(new string[] { core, new string('a', 128) }).Mods.Count == 2, "128 character id");
        Check(M(new string[] { core, "a-._09" }).Mods.Count == 2, "allowed id characters");
        Reject<ArgumentException>(delegate { M(new string[] { core, "X", "x" }); }, "duplicate normalized ids");
        Reject<ArgumentException>(delegate { E("x", "X"); }, "self edge");
        Reject<ArgumentException>(delegate { M(new string[] { core }, (ModLoadOrderDependency)null); }, "null edge");
        Reject<ArgumentException>(delegate { M(new string[] { core }, E(core, "missing")); }, "missing endpoint");
        Reject<ArgumentException>(delegate { M(new string[] { core, "x" }, E(core, "x"), E(core, "x")); }, "duplicate edge");
        Reject<ArgumentException>(delegate { M(new string[] { core, "x" }, E("x", core)); }, "cycle with implicit edge");
        Reject<ArgumentException>(delegate { M(new string[] { core, "x", "y" }, E("x", "y"), E("y", "x")); }, "explicit cycle");
        Reject<ArgumentException>(delegate { M(new string[] { core, "inheritance.world" }); }, "world missing core");
        Reject<ArgumentException>(delegate { M(new string[] { core, "inheritance.colony" }); }, "colony missing core");
        List<string> max = new List<string>(); max.Add(core); for (int i = 0; i < 4095; i++) max.Add("mod" + i);
        Check(M(max.ToArray()).Mods.Count == 4096, "4096 mods");
        max.Add("extra"); Reject<ArgumentOutOfRangeException>(delegate { M(max.ToArray()); }, "4097 mods");
        Reject<ArgumentNullException>(delegate { ModLoadOrderAndDependencyResolverModel.FromXml(null); }, "null XML");
        Reject<ArgumentOutOfRangeException>(delegate { ModLoadOrderAndDependencyResolverModel.FromXml(""); }, "empty XML");
        Reject<ArgumentOutOfRangeException>(delegate { ModLoadOrderAndDependencyResolverModel.FromXml(new string('x', 16000001)); }, "oversize XML");
        Reject<XmlException>(delegate { ModLoadOrderAndDependencyResolverModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'bad'>]>" + minimal.ToXml()); }, "DTD");
        Reject<FormatException>(delegate { ModLoadOrderAndDependencyResolverModel.FromXml(model.ToXml().Replace("z.mod", "zz.mod")); }, "tampered payload");
        Reject<FormatException>(delegate { ModLoadOrderAndDependencyResolverModel.FromXml(model.ToXml().Replace(model.Digest, new string('0', 64))); }, "tampered digest");
        Reject<FormatException>(delegate { ModLoadOrderAndDependencyResolverModel.FromXml(Signed("<loadOrder version=\"2\"><mod id=\"ludeon.rimworld\" /></loadOrder>")); }, "resigned wrong version");
        Reject<ArgumentException>(delegate { ModLoadOrderAndDependencyResolverModel.FromXml(Signed("<loadOrder version=\"1\"><mod id=\"ludeon.rimworld\" /><mod id=\"anomaly\" /></loadOrder>")); }, "resigned excluded DLC");
        Reject<FormatException>(delegate { ModLoadOrderAndDependencyResolverModel.FromXml(Signed("<loadOrder version=\"1\"><mod id=\"ludeon.rimworld\" extra=\"x\" /></loadOrder>")); }, "resigned extra attribute");
        Reject<FormatException>(delegate { ModLoadOrderAndDependencyResolverModel.FromXml(Signed("<loadOrder version=\"1\"><mod id=\"LUDEON.RIMWORLD\" /></loadOrder>")); }, "resigned noncanonical payload");
        Reject<FormatException>(delegate { ModLoadOrderAndDependencyResolverModel.FromXml(minimal.ToXml().Replace("<snapshot ", "<snapshot extra=\"x\" ")); }, "extra root attribute");
        Console.WriteLine("{0} passed, {1} failed", passed, failed);
        return failed == 0 ? 0 : 1;
    }
}
