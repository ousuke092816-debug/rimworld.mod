using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using Inheritance.World;

internal static class Batch119ATests
{
    private static int checks;
    private static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    private static void Reject(Action action)
    {
        bool failed = false; try { action(); } catch (Exception e) { if (e is FormatException || e is XmlException || e is ArgumentException || e is InvalidOperationException) failed = true; else throw; }
        Check(failed, "Expected rejection");
    }
    private static string Sign(string payload)
    {
        StringBuilder hash = new StringBuilder();
        using (SHA256 sha = SHA256.Create()) foreach (byte b in sha.ComputeHash(Encoding.UTF8.GetBytes(payload))) hash.Append(b.ToString("x2"));
        return "<OrbitalSave digest=\"" + hash + "\">" + payload + "</OrbitalSave>";
    }
    public static void Main()
    {
        Stopwatch watch = Stopwatch.StartNew();
        string[] keys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        string[] names = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        OdysseyOrbitalSiteHookModel space = new OdysseyOrbitalSiteHookModel(true), surface = new OdysseyOrbitalSiteHookModel(false);
        Check(space.Sites.Count == 6 && surface.Sites.Count == 6, "six sites");
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < keys.Length; i++)
        {
            OrbitalRelaySite a = space.GetSite(keys[i]), b = surface.GetSite(keys[i]);
            Check(a.JapaneseCulture == names[i] && b.JapaneseCulture == names[i], "canonical terminology");
            Check(a.IsOrbital && !b.IsOrbital && a.FuelCost > 0 && a.VacuumHazard > 0 && b.FuelCost == 0 && b.VacuumHazard == 0, "mode");
            Check(a.BlueprintBonusPercent > 0 && a.LensBonusPercent > 0 && a.CeramicBonusPercent > 0, "exchange");
            Check(ids.Add(a.DefName) && ids.Add(b.DefName), "unique ids");
            Check(Regex.IsMatch(a.DefName, "^[A-Za-z0-9_]+$") && Regex.IsMatch(b.DefName, "^[A-Za-z0-9_]+$"), "valid ids");
            OrbitalInterceptionResult hit = space.RollInterception(keys[i], a.VacuumHazard * 10 - 1);
            OrbitalInterceptionResult miss = space.RollInterception(keys[i], a.VacuumHazard * 10);
            Check(hit.EventAvailable && hit.Intercepted && hit.ThresholdPercent == a.VacuumHazard * 10 && !miss.Intercepted, "threshold");
            Check(hit.EventKind == "ReductionSwarmOrbitalInterception" && hit.JapaneseLabel == "還元群軌道迎撃", "swarm event");
            OrbitalInterceptionResult unavailable = surface.RollInterception(keys[i], 0);
            Check(!unavailable.EventAvailable && unavailable.EventKind == null && unavailable.JapaneseLabel == null && surface.Attempts(keys[i]) == 0, "fallback event");
        }
        Reject(delegate { space.GetSite("Starmound"); });
        Reject(delegate { space.RollInterception("starmound", -1); });
        Reject(delegate { surface.RollInterception("forge", 100); });
        Check(space.Attempts("starmound") == 2 && space.Interceptions("starmound") == 1, "counter");
        string state = OdysseyOrbitalSiteHookXmlCodec.Write(space);
        OdysseyOrbitalSiteHookModel restored = OdysseyOrbitalSiteHookXmlCodec.Read(state, false);
        Check(!restored.HasOdyssey && restored.Attempts("starmound") == 2 && restored.Interceptions("starmound") == 1, "load without DLC");
        Check(OdysseyOrbitalSiteHookXmlCodec.Write(restored) == state, "canonical round trip");
        Check(OdysseyOrbitalSiteHookXmlCodec.Read(state, true).GetSite("forge").IsOrbital, "reload with DLC");
        Reject(delegate { OdysseyOrbitalSiteHookXmlCodec.Read(state.Replace("attempts=\"2\"", "attempts=\"3\""), true); });
        Reject(delegate { OdysseyOrbitalSiteHookXmlCodec.Read("<!DOCTYPE x [<!ENTITY a 'x'>]>" + state, true); });
        Reject(delegate { OdysseyOrbitalSiteHookXmlCodec.Read(state.Replace("<Site ", "<Site extra=\"x\" "), true); });
        Reject(delegate { OdysseyOrbitalSiteHookXmlCodec.Read(state.Replace("<OrbitalState", "<!--x--><OrbitalState"), true); });
        Reject(delegate { OdysseyOrbitalSiteHookXmlCodec.Read(state + " ", true); });
        int start = state.IndexOf("<OrbitalState", StringComparison.Ordinal);
        int end = state.IndexOf("</OrbitalState>", StringComparison.Ordinal) + "</OrbitalState>".Length;
        string payload = state.Substring(start, end - start);
        Reject(delegate { OdysseyOrbitalSiteHookXmlCodec.Read(Sign(payload.Replace("interceptions=\"1\"", "interceptions=\"3\"")), true); });
        Reject(delegate { OdysseyOrbitalSiteHookXmlCodec.Read(Sign(payload.Replace("attempts=\"2\"", "attempts=\"02\"")), true); });
        Reject(delegate { OdysseyOrbitalSiteHookXmlCodec.Read(Sign(payload.Replace("culture=\"forge\"", "culture=\"starmound\"")), true); });
        string defs = OdysseyOrbitalSiteHookModel.ExportWorldObjectDefsXml(); XmlDocument doc = new XmlDocument(); doc.XmlResolver = null; doc.LoadXml(defs);
        Check(doc.DocumentElement.Name == "Defs" && doc.DocumentElement.ChildNodes.Count == 12, "defs count");
        foreach (XmlElement def in doc.DocumentElement.ChildNodes)
        {
            string id = def["defName"].InnerText; Check(ids.Remove(id), "exported id");
            bool orbital = id.IndexOf("OrbitalRelay", StringComparison.Ordinal) >= 0;
            Check(def.GetAttribute("ParentName") == (orbital ? "SpaceBase" : "StaticWorldObjectBase"), "parent");
            Check(orbital ? def.GetAttribute("MayRequire") == "Ludeon.RimWorld.Odyssey" : !def.HasAttribute("MayRequire"), "DLC gate");
        }
        Check(ids.Count == 0, "all references emitted");
        watch.Stop(); Console.WriteLine("Batch 119A: {0} checks passed in {1} ms", checks, watch.ElapsedMilliseconds);
        Check(watch.ElapsedMilliseconds < 400, "test time budget");
    }
}
