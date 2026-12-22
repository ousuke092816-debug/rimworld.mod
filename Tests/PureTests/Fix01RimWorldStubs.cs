// Minimal test doubles for exercising the actual RimWorld-facing hosts offline.
using System.Collections.Generic;
namespace RimWorld.Planet
{
    public class World { }
    public class WorldComponent
    {
        public WorldComponent(World world) { }
        public virtual void WorldComponentTick() { }
        public virtual void ExposeData() { }
    }
}
namespace Verse
{
    public interface IExposable { void ExposeData(); }
    public enum LoadSaveMode { Inactive, Saving, LoadingVars }
    public sealed class ScribeLoader
    {
        // Mirror the serialized elements inspected by the host before Scribe_Values.Look.
        // Assigning InnerText keeps nested XML payloads escaped, as in a real save.
        public System.Xml.XmlNode curXmlParent
        {
            get
            {
                var doc = new System.Xml.XmlDocument();
                var component = doc.CreateElement("li");
                doc.AppendChild(component);
                foreach (var field in Scribe_Values.Data)
                {
                    var child = doc.CreateElement(field.Key);
                    child.InnerText = System.Convert.ToString(field.Value, System.Globalization.CultureInfo.InvariantCulture);
                    component.AppendChild(child);
                }
                return component;
            }
        }
    }
    public static class Scribe { public static LoadSaveMode mode; public static ScribeLoader loader = new ScribeLoader(); }
    public static class Scribe_Values
    {
        public static readonly Dictionary<string, object> Data = new Dictionary<string, object>(); public static int StringLookCount;
        public static void Look(ref bool value, string label, bool defaultValue, bool forceSave)
        { if (Scribe.mode == LoadSaveMode.Saving) Data[label] = value; else if (Scribe.mode == LoadSaveMode.LoadingVars) value = Data.ContainsKey(label) ? (bool)Data[label] : defaultValue; }
        public static void Look(ref string value, string label, string defaultValue, bool forceSave)
        { StringLookCount++; if (Scribe.mode == LoadSaveMode.Saving) Data[label] = value; else if (Scribe.mode == LoadSaveMode.LoadingVars) value = Data.ContainsKey(label) ? (string)Data[label] : defaultValue; }
    }
    public static class Log { public static readonly List<string> Errors = new List<string>(); public static readonly HashSet<int> Once = new HashSet<int>(); public static void Error(string value) { Errors.Add(value); } public static void ErrorOnce(string value, int key) { if (Once.Add(key)) Errors.Add(value); } }
    public class TickManager { public int TicksGame; }
    public static class Find { public static TickManager TickManager = new TickManager(); public static RimWorld.ResearchManager ResearchManager = new RimWorld.ResearchManager(); }
    public class ModContentPack { public string PackageId; }
    public enum ThingCategory { Item, Other }
    public class ThingDef { public ThingCategory category; public ModContentPack modContentPack; public string defName; public bool useHitPoints, IsNutritionGivingIngestible; }
    public class IntVec3 { public object GetSlotGroup(Map map) { return new object(); } }
    public class Thing
    {
        public bool Destroyed, Spawned = true; public Map Map; public ThingDef def; public int stackCount = 1, HitPoints; public string Id; public IntVec3 Position = new IntVec3(); public ThingDef Stuff; public float GetStatValue(object stat) { return 1f; }
        public bool IsForbidden(RimWorld.Faction faction) { return false; }
        public string GetUniqueLoadID() { return Id; }
    }
    public class ListerThings { public List<Thing> AllThings = new List<Thing>(); }
    public class PhysicalInteractionReservationManager { public Thing Reserved; public bool IsReserved(Thing thing) { return Reserved == thing; } }
    public class Map
    {
        public int uniqueID = 1; public ListerThings listerThings = new ListerThings();
        public AI.ReservationManager reservationManager = new AI.ReservationManager(); public PhysicalInteractionReservationManager physicalInteractionReservationManager = new PhysicalInteractionReservationManager();
    }
    public class MapComponent { protected Map map; public MapComponent(Map value) { map = value; } }
    public class Pawn : Thing { public RaceProperties RaceProps; public bool Dead; }
    public class RaceProperties { public bool Animal; }
    public class Language { public string folderName; }
    public static class LanguageDatabase { public static Language activeLanguage; }
    public struct TaggedString { public string Value; public static implicit operator TaggedString(string x) { return new TaggedString { Value = x }; } }
    public static class DefDatabase<T> { public static List<T> AllDefsListForReading = new List<T>(); }
}
namespace RimWorld
{
    public class Faction { public static Faction OfPlayer = new Faction(); }
    public class ResearchProjectDef { public Verse.ModContentPack modContentPack; public string defName; public bool IsFinished; }
    public class ResearchManager { public float GetProgress(ResearchProjectDef project) { return 0; } }
}

namespace UnityEngine { public static class Time { public static int frameCount; } }
namespace Verse.AI
{
    public struct LocalTargetInfo { public Verse.Thing Thing; }
    public class ReservationManager
    {
        public const int StackCount_All = -1;
        public class Reservation { public LocalTargetInfo Target; public int StackCount; }
        public List<Reservation> ReservationsReadOnly = new List<Reservation>();
    }
}
namespace RimWorld
{
    public static class ModsConfig { public static bool RoyaltyActive, IdeologyActive, BiotechActive, OdysseyActive, AnomalyActive; public static bool IsActive(string id) { return false; } }
    public static class StatDefOf { public static object Mass = new object(), Nutrition = new object(); }
    public enum AlertPriority { Critical, High, Medium }
    public struct AlertReport { public bool Active; public static AlertReport Inactive { get { return new AlertReport(); } } public static implicit operator AlertReport(bool active) { return new AlertReport { Active = active }; } }
    public class Alert
    {
        protected AlertPriority defaultPriority;
        public virtual AlertReport GetReport() { return false; }
        public virtual string GetLabel() { return ""; }
        public virtual Verse.TaggedString GetExplanation() { return ""; }
        protected virtual void OnClick() { }
    }
}