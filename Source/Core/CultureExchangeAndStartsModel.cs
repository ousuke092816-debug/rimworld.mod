using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Inheritance.Core
{
    public static class CanonicalCultureNames
    {
        private static readonly string[] keys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static readonly string[] english = { "Starmound", "Irontree", "Forge", "Whitecrown", "Tidering", "Skymark" };
        private static readonly string[] japanese = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        public static string Get(string key, bool japaneseLanguage)
        {
            int index = Array.IndexOf(keys, key);
            if (index < 0) throw new ArgumentException("Unknown culture.", "key");
            return japaneseLanguage ? japanese[index] : english[index];
        }
    }
    internal static class CultureModelUtil
    {
        internal static string Id(string value, string name)
        {
            if (String.IsNullOrWhiteSpace(value)) throw new ArgumentException("A non-empty identifier is required.", name);
            return value.Trim().ToLowerInvariant();
        }
        internal static string Required(string value, string name)
        {
            if (String.IsNullOrWhiteSpace(value)) throw new ArgumentException("A non-empty value is required.", name);
            return value.Trim();
        }
        internal static ReadOnlyCollection<string> Ids(IEnumerable<string> values)
        {
            SortedSet<string> result = new SortedSet<string>(StringComparer.Ordinal);
            if (values != null) foreach (string value in values) result.Add(Id(value, "values"));
            return new List<string>(result).AsReadOnly();
        }
        internal static HashSet<string> Set(IEnumerable<string> values)
        {
            return new HashSet<string>(Ids(values), StringComparer.Ordinal);
        }
        internal static bool Contains(IEnumerable<string> values, string value)
        {
            return value == null || Set(values).Contains(Id(value, "value"));
        }
    }

    public sealed class ModuleContractDefinition
    {
        public string PackageId { get; private set; }
        public ReadOnlyCollection<string> RequiredDependencies { get; private set; }
        public ReadOnlyCollection<string> OptionalDependencies { get; private set; }
        public ReadOnlyCollection<string> LoadAfter { get; private set; }
        public bool IsSpeciesPack { get; private set; }
        public ModuleContractDefinition(string packageId, IEnumerable<string> requiredDependencies, IEnumerable<string> optionalDependencies, IEnumerable<string> loadAfter, bool isSpeciesPack)
        {
            PackageId = CultureModelUtil.Id(packageId, "packageId");
            RequiredDependencies = CultureModelUtil.Ids(requiredDependencies);
            OptionalDependencies = CultureModelUtil.Ids(optionalDependencies);
            LoadAfter = CultureModelUtil.Ids(loadAfter);
            IsSpeciesPack = isSpeciesPack;
        }
    }

    public sealed class ModuleResolutionReport
    {
        public ReadOnlyCollection<string> LoadOrder { get; private set; }
        public ReadOnlyDictionary<string, ReadOnlyCollection<string>> MissingRequiredByModule { get; private set; }
        public bool HasCycle { get; private set; }
        public ReadOnlyCollection<string> CyclePath { get; private set; }
        public ReadOnlyCollection<string> BoundaryViolations { get; private set; }
        internal ModuleResolutionReport(List<string> order, Dictionary<string, ReadOnlyCollection<string>> missing, List<string> cycle, List<string> violations)
        {
            LoadOrder = order.AsReadOnly(); MissingRequiredByModule = new ReadOnlyDictionary<string, ReadOnlyCollection<string>>(missing);
            HasCycle = cycle.Count != 0; CyclePath = cycle.AsReadOnly(); BoundaryViolations = violations.AsReadOnly();
        }
    }

    public static class InheritanceModuleGraph
    {
        // 25 contracts: three runtime packs, three logical modules, and 19 content packs.
        public const int RuntimePackCount = 3;
        public const int LogicalModuleCount = 3;
        public const int ContentPackCount = 19;
        public const string AnomalyPackageId = "ludeon.rimworld.anomaly";
        public const string HarPackageId = "erdelf.humanoidalienraces";
        public const string BiotechPackageId = "ludeon.rimworld.biotech";
        internal const string Core = "inheritance.core";
        internal static readonly string[] Cultures = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        private static ModuleContractDefinition Module(string id, bool species, params string[] required)
        { return new ModuleContractDefinition(id, required, null, null, species); }
        public static ReadOnlyCollection<ModuleContractDefinition> CreateStandardManifest()
        {
            List<ModuleContractDefinition> list = new List<ModuleContractDefinition>();
            list.Add(Module(Core, false));
            foreach (string name in new string[] { "world", "colony", "settlement", "exchange" }) list.Add(Module("inheritance." + name, false, Core));
            list.Add(Module("inheritance.genes", false, Core, BiotechPackageId));
            list.Add(Module("inheritance.starts", false, Core, BiotechPackageId, "inheritance.settlement"));
            foreach (string culture in Cultures)
            {
                list.Add(Module("inheritance.species." + culture, true, Core, BiotechPackageId, HarPackageId));
                list.Add(Module("inheritance.architecture." + culture, false, Core));
                list.Add(Module("inheritance.arsenal." + culture, false, Core));
            }
            return list.AsReadOnly();
        }
        public static ModuleResolutionReport Evaluate(IEnumerable<ModuleContractDefinition> definitions, IEnumerable<string> installedExternalPackages)
        {
            if (definitions == null) throw new ArgumentNullException("definitions");
            SortedDictionary<string, ModuleContractDefinition> modules = new SortedDictionary<string, ModuleContractDefinition>(StringComparer.Ordinal);
            foreach (ModuleContractDefinition d in definitions)
            {
                if (d == null) throw new ArgumentException("A module cannot be null.", "definitions");
                if (modules.ContainsKey(d.PackageId)) throw new ArgumentException("Duplicate module: " + d.PackageId, "definitions");
                modules.Add(d.PackageId, d);
            }
            HashSet<string> external = CultureModelUtil.Set(installedExternalPackages);
            Dictionary<string, ReadOnlyCollection<string>> missing = new Dictionary<string, ReadOnlyCollection<string>>(StringComparer.OrdinalIgnoreCase);
            SortedDictionary<string, SortedSet<string>> edges = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            List<string> violations = new List<string>();
            foreach (KeyValuePair<string, ModuleContractDefinition> pair in modules)
            {
                ModuleContractDefinition d = pair.Value;
                SortedSet<string> deps = new SortedSet<string>(StringComparer.Ordinal);
                List<string> absent = new List<string>();
                foreach (string dep in d.RequiredDependencies)
                {
                    if (modules.ContainsKey(dep)) deps.Add(dep); else if (!external.Contains(dep)) absent.Add(dep);
                    if (dep == HarPackageId && !d.IsSpeciesPack) violations.Add(d.PackageId + ":HARRequired");
                    if ((d.PackageId == "inheritance.genes" || d.PackageId.StartsWith("inheritance.architecture.", StringComparison.Ordinal) || d.PackageId.StartsWith("inheritance.arsenal.", StringComparison.Ordinal)) && dep.StartsWith("inheritance.species.", StringComparison.Ordinal)) violations.Add(d.PackageId + ":SpeciesRequired:" + dep);
                    if ((d.PackageId.StartsWith("inheritance.architecture.", StringComparison.Ordinal) || d.PackageId.StartsWith("inheritance.arsenal.", StringComparison.Ordinal)) && dep == "inheritance.world") violations.Add(d.PackageId + ":WorldRequired");
                }
                foreach (string dep in d.LoadAfter) if (modules.ContainsKey(dep)) deps.Add(dep);
                if (d.RequiredDependencies.Contains(AnomalyPackageId) || d.OptionalDependencies.Contains(AnomalyPackageId) || d.LoadAfter.Contains(AnomalyPackageId)) violations.Add(d.PackageId + ":AnomalyDependency");
                if (absent.Count > 0) missing.Add(d.PackageId, absent.AsReadOnly());
                edges.Add(pair.Key, deps);
            }
            List<string> cycle = new List<string>();
            Dictionary<string, int> state = new Dictionary<string, int>(StringComparer.Ordinal);
            List<string> stack = new List<string>();
            foreach (string id in modules.Keys) if (Visit(id, edges, state, stack, cycle)) break;
            Dictionary<string, int> degree = new Dictionary<string, int>(StringComparer.Ordinal);
            SortedDictionary<string, SortedSet<string>> reverse = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            foreach (string id in modules.Keys) { degree.Add(id, edges[id].Count); reverse.Add(id, new SortedSet<string>(StringComparer.Ordinal)); }
            foreach (string id in modules.Keys) foreach (string dep in edges[id]) reverse[dep].Add(id);
            SortedSet<string> ready = new SortedSet<string>(StringComparer.Ordinal);
            foreach (string id in modules.Keys) if (degree[id] == 0) ready.Add(id);
            List<string> order = new List<string>();
            while (ready.Count > 0)
            {
                string id = ready.Min; ready.Remove(id); order.Add(id);
                foreach (string next in reverse[id]) { degree[next]--; if (degree[next] == 0) ready.Add(next); }
            }
            violations.Sort(StringComparer.Ordinal);
            return new ModuleResolutionReport(order, missing, cycle, violations);
        }
        private static bool Visit(string id, SortedDictionary<string, SortedSet<string>> edges, Dictionary<string, int> state, List<string> stack, List<string> cycle)
        {
            int value;
            if (state.TryGetValue(id, out value))
            {
                if (value == 1) { int index = stack.IndexOf(id); cycle.AddRange(stack.GetRange(index, stack.Count - index)); cycle.Add(id); return true; }
                return false;
            }
            state[id] = 1; stack.Add(id);
            foreach (string dep in edges[id]) if (Visit(dep, edges, state, stack, cycle)) return true;
            stack.RemoveAt(stack.Count - 1); state[id] = 2; return false;
        }
    }

    public sealed class StartRosterSlot
    {
        public string SpeciesCultureKey { get; private set; }
        public int Count { get; private set; }
        public StartRosterSlot(string speciesCultureKey, int count)
        {
            SpeciesCultureKey = CultureModelUtil.Id(speciesCultureKey, "speciesCultureKey");
            if (Array.IndexOf(InheritanceModuleGraph.Cultures, SpeciesCultureKey) < 0) throw new ArgumentException("Unknown culture.", "speciesCultureKey");
            if (count <= 0) throw new ArgumentOutOfRangeException("count"); Count = count;
        }
    }
    public sealed class StartRouteDefinition
    {
        public string Id { get; private set; }
        public string NameJa { get; private set; }
        public string NameEn { get; private set; }
        public ReadOnlyCollection<string> RequiredModules { get; private set; }
        public ReadOnlyCollection<StartRosterSlot> Roster { get; private set; }
        public int TotalColonists { get; private set; }
        public bool AllowHumanFallback { get { return false; } }
        public StartRouteDefinition(string id, string nameJa, string nameEn, IEnumerable<string> requiredModules, IEnumerable<StartRosterSlot> roster)
        {
            Id = CultureModelUtil.Id(id, "id"); NameJa = CultureModelUtil.Required(nameJa, "nameJa"); NameEn = CultureModelUtil.Required(nameEn, "nameEn");
            RequiredModules = CultureModelUtil.Ids(requiredModules);
            if (roster == null) throw new ArgumentNullException("roster");
            List<StartRosterSlot> slots = new List<StartRosterSlot>(); int total = 0;
            foreach (StartRosterSlot slot in roster) { if (slot == null) throw new ArgumentException("Null slot.", "roster"); slots.Add(slot); total = checked(total + slot.Count); }
            if (slots.Count == 0) throw new ArgumentException("A roster is required.", "roster"); Roster = slots.AsReadOnly(); TotalColonists = total;
        }
    }
    public sealed class StartRouteAvailability
    {
        public StartRouteDefinition Route { get; private set; }
        public bool IsAvailable { get { return MissingModules.Count == 0; } }
        public ReadOnlyCollection<string> MissingModules { get; private set; }
        internal StartRouteAvailability(StartRouteDefinition route, List<string> missing) { Route = route; MissingModules = missing.AsReadOnly(); }
    }
    public static class InheritanceStartRoutes
    {
        private static StartRouteDefinition Route(string id, string ja, string en, string[] cultures, int count)
        {
            List<string> requirements = new List<string>(new string[] { InheritanceModuleGraph.Core, InheritanceModuleGraph.BiotechPackageId, InheritanceModuleGraph.HarPackageId, "inheritance.settlement", "inheritance.starts" });
            List<StartRosterSlot> slots = new List<StartRosterSlot>();
            foreach (string culture in cultures) { requirements.Add("inheritance.species." + culture); slots.Add(new StartRosterSlot(culture, count)); }
            return new StartRouteDefinition(id, ja, en, requirements, slots);
        }
        public static ReadOnlyCollection<StartRouteDefinition> CreateStandardEight()
        {
            List<StartRouteDefinition> routes = new List<StartRouteDefinition>();
            for (int i = 0; i < 6; i++) routes.Add(Route(InheritanceModuleGraph.Cultures[i], CanonicalCultureNames.Get(InheritanceModuleGraph.Cultures[i], true) + "の始まり", InheritanceModuleGraph.Cultures[i] + " start", new string[] { InheritanceModuleGraph.Cultures[i] }, 3));
            routes.Add(Route("four-fires-one-home", "四つの火、ひとつの家", "Four Fires, One Home", new string[] { "starmound", "irontree", "forge", "whitecrown" }, 2));
            routes.Add(Route("six-hands-home", "六つの手で築く家", "A Home Built by Six Hands", InheritanceModuleGraph.Cultures, 1));
            return routes.AsReadOnly();
        }
        public static ReadOnlyCollection<StartRouteAvailability> Resolve(IEnumerable<StartRouteDefinition> routes, IEnumerable<string> activePackages)
        {
            if (routes == null) throw new ArgumentNullException("routes"); HashSet<string> active = CultureModelUtil.Set(activePackages);
            List<StartRouteAvailability> result = new List<StartRouteAvailability>();
            foreach (StartRouteDefinition route in routes)
            {
                if (route == null) throw new ArgumentException("Null route.", "routes");
                List<string> missing = new List<string>(); foreach (string id in route.RequiredModules) if (!active.Contains(id)) missing.Add(id);
                result.Add(new StartRouteAvailability(route, missing));
            }
            return result.AsReadOnly();
        }
    }

    public enum TechAcquisitionPath { TradeCompletedItem = 0, ResearchAndCraft = 1 }
    public sealed class CulturalTechItem
    {
        public string Id { get; private set; }
        public string CultureKey { get; private set; }
        public string DisplayNameJa { get; private set; }
        public string DisplayNameEn { get; private set; }
        public string RequiredPackId { get; private set; }
        public string RequiresBasicResearchId { get; private set; }
        public string RequiresBlueprintId { get; private set; }
        public string RequiresWorkbenchTag { get; private set; }
        public string RequiredMaterialTag { get; private set; }
        public string BodyCompatibilityNote { get; private set; }
        public ReadOnlyCollection<string> DisallowedBodyTags { get; private set; }
        public CulturalTechItem(string id, string cultureKey, string displayNameJa, string displayNameEn, string requiredPackId, string requiresBasicResearchId, string requiresBlueprintId, string requiresWorkbenchTag, string requiredMaterialTag, string bodyCompatibilityNote, IEnumerable<string> disallowedBodyTags)
        {
            Id = CultureModelUtil.Id(id, "id"); CultureKey = CultureModelUtil.Id(cultureKey, "cultureKey");
            DisplayNameJa = CultureModelUtil.Required(displayNameJa, "displayNameJa"); DisplayNameEn = CultureModelUtil.Required(displayNameEn, "displayNameEn");
            RequiredPackId = CultureModelUtil.Id(requiredPackId, "requiredPackId"); RequiresBasicResearchId = CultureModelUtil.Id(requiresBasicResearchId, "requiresBasicResearchId");
            RequiresBlueprintId = CultureModelUtil.Id(requiresBlueprintId, "requiresBlueprintId"); RequiresWorkbenchTag = CultureModelUtil.Id(requiresWorkbenchTag, "requiresWorkbenchTag");
            RequiredMaterialTag = CultureModelUtil.Id(requiredMaterialTag, "requiredMaterialTag"); DisallowedBodyTags = CultureModelUtil.Ids(disallowedBodyTags);
            if (DisallowedBodyTags.Count > 0) BodyCompatibilityNote = CultureModelUtil.Required(bodyCompatibilityNote, "bodyCompatibilityNote"); else BodyCompatibilityNote = bodyCompatibilityNote;
        }
    }
    public sealed class ExchangeRecipeDefinition
    {
        public string Id { get; private set; }
        public string NameJa { get; private set; }
        public string NameEn { get; private set; }
        public string CultureA { get; private set; }
        public string CultureB { get; private set; }
        public ReadOnlyCollection<string> RequiredModules { get; private set; }
        public string PurposeTag { get; private set; }
        public string BurdenTag { get; private set; }
        public ExchangeRecipeDefinition(string id, string nameJa, string nameEn, string cultureA, string cultureB, IEnumerable<string> requiredModules, string purposeTag, string burdenTag)
        {
            Id = CultureModelUtil.Id(id, "id"); NameJa = CultureModelUtil.Required(nameJa, "nameJa"); NameEn = CultureModelUtil.Required(nameEn, "nameEn");
            CultureA = CultureModelUtil.Id(cultureA, "cultureA"); CultureB = CultureModelUtil.Id(cultureB, "cultureB");
            if (CultureA == CultureB) throw new ArgumentException("Two different cultures are required.", "cultureB");
            RequiredModules = CultureModelUtil.Ids(requiredModules);
            if (!RequiredModules.Contains("inheritance.exchange") || !HasCulturePack(RequiredModules, CultureA) || !HasCulturePack(RequiredModules, CultureB)) throw new ArgumentException("Exchange and both culture packs are required.", "requiredModules");
            PurposeTag = CultureModelUtil.Required(purposeTag, "purposeTag"); BurdenTag = CultureModelUtil.Required(burdenTag, "burdenTag");
        }
        private static bool HasCulturePack(IEnumerable<string> modules, string culture)
        {
            foreach (string id in modules) if (id == "inheritance.architecture." + culture || id == "inheritance.arsenal." + culture || id == "inheritance.species." + culture) return true;
            return false;
        }
    }
    public sealed class PawnTechContext
    {
        public string SpeciesKey { get; set; }
        public string CultureKey { get; set; }
        public string BodyTag { get; set; }
        public IEnumerable<string> UnlockedResearchIds { get; set; }
        public IEnumerable<string> OwnedBlueprintIds { get; set; }
        public IEnumerable<string> AvailableWorkbenches { get; set; }
        public IEnumerable<string> AvailableMaterials { get; set; }
        public PawnTechContext() { }
        public PawnTechContext(string speciesKey, string cultureKey, string bodyTag, IEnumerable<string> unlockedResearchIds, IEnumerable<string> ownedBlueprintIds, IEnumerable<string> availableWorkbenches, IEnumerable<string> availableMaterials)
        {
            SpeciesKey = speciesKey; CultureKey = cultureKey; BodyTag = bodyTag; UnlockedResearchIds = unlockedResearchIds;
            OwnedBlueprintIds = ownedBlueprintIds; AvailableWorkbenches = availableWorkbenches; AvailableMaterials = availableMaterials;
        }
    }
    public sealed class TechCheckResult
    {
        public bool Allowed { get; private set; }
        public TechAcquisitionPath Path { get; private set; }
        public string ReasonCode { get; private set; }
        public string AlternativeGuidance { get; private set; }
        internal TechCheckResult(TechAcquisitionPath path, string reason, string guidance) { Path = path; ReasonCode = reason; Allowed = reason == null; AlternativeGuidance = guidance; }
    }
    public sealed class CultureExchangeEngine
    {
        private readonly Dictionary<string, CulturalTechItem> items;
        private readonly List<ExchangeRecipeDefinition> recipes;
        public CultureExchangeEngine() : this(CreateStandardTechItems(), CreateStandardExchangeRecipes()) { }
        public CultureExchangeEngine(IEnumerable<CulturalTechItem> techItems, IEnumerable<ExchangeRecipeDefinition> exchangeRecipes)
        {
            if (techItems == null) throw new ArgumentNullException("techItems"); if (exchangeRecipes == null) throw new ArgumentNullException("exchangeRecipes");
            items = new Dictionary<string, CulturalTechItem>(StringComparer.Ordinal); recipes = new List<ExchangeRecipeDefinition>();
            foreach (CulturalTechItem item in techItems) { if (item == null) throw new ArgumentException("Null item.", "techItems"); if (items.ContainsKey(item.Id)) throw new ArgumentException("Duplicate item: " + item.Id, "techItems"); items.Add(item.Id, item); }
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (ExchangeRecipeDefinition recipe in exchangeRecipes) { if (recipe == null) throw new ArgumentException("Null recipe.", "exchangeRecipes"); if (!ids.Add(recipe.Id)) throw new ArgumentException("Duplicate recipe: " + recipe.Id, "exchangeRecipes"); recipes.Add(recipe); }
        }
        public static ReadOnlyCollection<CulturalTechItem> CreateStandardTechItems()
        {
            List<CulturalTechItem> list = new List<CulturalTechItem>();
            for (int i = 0; i < 6; i++)
            {
                string c = InheritanceModuleGraph.Cultures[i];
                list.Add(new CulturalTechItem(c + "-equipment", c, CanonicalCultureNames.Get(c, true) + "の装備", c + " equipment", "inheritance.arsenal." + c, c + "_basics", c + "-equipment-plan", "smithy", "metal", "大型身体向けに調整された装備を使用してください。", new string[] { "oversized" }));
                list.Add(new CulturalTechItem(c + "-structure", c, CanonicalCultureNames.Get(c, true) + "の建築", c + " structure", "inheritance.architecture." + c, c + "_basics", c + "-structure-plan", "construction-bench", "building-material", null, null));
            }
            return list.AsReadOnly();
        }
        private static ExchangeRecipeDefinition Recipe(string id, string ja, string en, string a, string b, string packA, string packB, string purpose, string burden)
        {
            return new ExchangeRecipeDefinition(id, ja, en, a, b, new string[] { "inheritance.exchange", "inheritance." + packA + "." + a, "inheritance." + packB + "." + b }, purpose, burden);
        }
        public static ReadOnlyCollection<ExchangeRecipeDefinition> CreateStandardExchangeRecipes()
        {
            return new List<ExchangeRecipeDefinition> {
                Recipe("repair-barricade", "補修防壁", "Repair Barricade", "starmound", "irontree", "architecture", "architecture", "repair-defense", "maintenance-materials"),
                Recipe("firing-emplacement", "射撃設備", "Firing Emplacement", "forge", "skymark", "arsenal", "arsenal", "ranged-defense", "ammunition-and-power"),
                Recipe("coastal-scout-gear", "沿岸斥候装具", "Coastal Scout Gear", "whitecrown", "tidering", "arsenal", "arsenal", "coastal-scouting", "light-protection"),
                Recipe("heavy-forged-fortress-door", "重鍛造要塞扉", "Heavy Forged Fortress Door", "starmound", "forge", "architecture", "architecture", "fortress-access", "high-material-and-work"),
                Recipe("purifying-cultivation-tank", "浄水栽培槽", "Purifying Cultivation Tank", "irontree", "tidering", "architecture", "architecture", "water-and-cultivation", "power-and-maintenance"),
                Recipe("observation-patrol-tower", "観測哨戒塔", "Observation Patrol Tower", "whitecrown", "skymark", "architecture", "architecture", "observation", "construction-and-staffing")
            }.AsReadOnly();
        }
        private CulturalTechItem Find(string itemId)
        {
            CulturalTechItem item; if (!items.TryGetValue(CultureModelUtil.Id(itemId, "itemId"), out item)) throw new ArgumentException("Unknown item: " + itemId, "itemId"); return item;
        }
        public TechCheckResult CanUsePurchasedItem(string itemId, PawnTechContext pawn, IEnumerable<string> activePackages)
        {
            if (pawn == null) throw new ArgumentNullException("pawn"); CulturalTechItem item = Find(itemId); TechAcquisitionPath path = TechAcquisitionPath.TradeCompletedItem;
            if (!CultureModelUtil.Contains(activePackages, item.RequiredPackId)) return new TechCheckResult(path, "MissingCulturePack", null);
            if (!String.IsNullOrWhiteSpace(pawn.BodyTag) && item.DisallowedBodyTags.Contains(CultureModelUtil.Id(pawn.BodyTag, "BodyTag"))) return new TechCheckResult(path, "BodyIncompatible", item.BodyCompatibilityNote);
            return new TechCheckResult(path, null, null);
        }
        public TechCheckResult CanResearchAndCraft(string itemId, PawnTechContext pawn, IEnumerable<string> activePackages)
        {
            if (pawn == null) throw new ArgumentNullException("pawn"); CulturalTechItem item = Find(itemId); TechAcquisitionPath path = TechAcquisitionPath.ResearchAndCraft;
            if (!CultureModelUtil.Contains(activePackages, item.RequiredPackId)) return new TechCheckResult(path, "MissingCulturePack", null);
            if (!CultureModelUtil.Contains(pawn.UnlockedResearchIds, item.RequiresBasicResearchId)) return new TechCheckResult(path, "MissingBasicResearch", null);
            if (!CultureModelUtil.Contains(pawn.OwnedBlueprintIds, item.RequiresBlueprintId)) return new TechCheckResult(path, "MissingBlueprint", null);
            if (!CultureModelUtil.Contains(pawn.AvailableWorkbenches, item.RequiresWorkbenchTag)) return new TechCheckResult(path, "MissingWorkbench", null);
            if (!CultureModelUtil.Contains(pawn.AvailableMaterials, item.RequiredMaterialTag)) return new TechCheckResult(path, "MissingMaterial", null);
            return new TechCheckResult(path, null, null);
        }
        public ReadOnlyCollection<ExchangeRecipeDefinition> ResolveAvailableExchangeRecipes(IEnumerable<string> activePackages)
        {
            HashSet<string> active = CultureModelUtil.Set(activePackages); List<ExchangeRecipeDefinition> result = new List<ExchangeRecipeDefinition>();
            foreach (ExchangeRecipeDefinition recipe in recipes) { bool available = true; foreach (string id in recipe.RequiredModules) if (!active.Contains(id)) { available = false; break; } if (available) result.Add(recipe); }
            return result.AsReadOnly();
        }
    }
    public sealed class SettlementConditionSnapshot
    {
        public int ColonistCount { get; set; }
        public float FoodDaysReserve { get; set; }
        public bool HasShelterForAll { get; set; }
        public bool HasMedicalBed { get; set; }
        public int StableDaysHeld { get; set; }
        public int ActiveCriticalInjuries { get; set; }
        public bool HasActiveHostileRaid { get; set; }
        public SettlementConditionSnapshot() { }
        public SettlementConditionSnapshot(int colonistCount, float foodDaysReserve, bool hasShelterForAll, bool hasMedicalBed, int stableDaysHeld, int activeCriticalInjuries, bool hasActiveHostileRaid)
        { ColonistCount = colonistCount; FoodDaysReserve = foodDaysReserve; HasShelterForAll = hasShelterForAll; HasMedicalBed = hasMedicalBed; StableDaysHeld = stableDaysHeld; ActiveCriticalInjuries = activeCriticalInjuries; HasActiveHostileRaid = hasActiveHostileRaid; }
    }
    public sealed class SettlementEvaluationResult
    {
        public bool Achieved { get { return UnmetRequirements.Count == 0; } }
        public ReadOnlyCollection<string> UnmetRequirements { get; private set; }
        internal SettlementEvaluationResult(List<string> unmet) { UnmetRequirements = unmet.AsReadOnly(); }
    }
    public static class SettlementProgressEvaluator
    {
        public static SettlementEvaluationResult Evaluate(SettlementConditionSnapshot s, int minColonists = 3, float minFoodDays = 5.0f, int minStableDays = 10)
        {
            if (s == null) throw new ArgumentNullException("s");
            if (minColonists < 0) throw new ArgumentOutOfRangeException("minColonists");
            if (minFoodDays < 0 || Single.IsNaN(minFoodDays) || Single.IsInfinity(minFoodDays)) throw new ArgumentOutOfRangeException("minFoodDays");
            if (minStableDays < 0) throw new ArgumentOutOfRangeException("minStableDays");
            if (s.ColonistCount < 0 || s.StableDaysHeld < 0 || s.ActiveCriticalInjuries < 0 || s.FoodDaysReserve < 0 || Single.IsNaN(s.FoodDaysReserve) || Single.IsInfinity(s.FoodDaysReserve)) throw new ArgumentOutOfRangeException("s", "Snapshot values must be finite and non-negative.");
            List<string> unmet = new List<string>();
            if (s.ColonistCount < minColonists) unmet.Add("ColonistCount");
            if (s.FoodDaysReserve < minFoodDays) unmet.Add("FoodDaysReserve");
            if (!s.HasShelterForAll) unmet.Add("ShelterForAll");
            if (!s.HasMedicalBed) unmet.Add("MedicalBed");
            if (s.StableDaysHeld < minStableDays) unmet.Add("StableDaysHeld");
            if (s.ActiveCriticalInjuries != 0) unmet.Add("ActiveCriticalInjuries");
            if (s.HasActiveHostileRaid) unmet.Add("ActiveHostileRaid");
            return new SettlementEvaluationResult(unmet);
        }
    }
}
