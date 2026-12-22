using System;
using System.Collections.Generic;
using System.Reflection;
using Inheritance.Core;
using Inheritance.World;
using Inheritance.Colony;

public static class ThreeDllCodecIsolation
{
    private static string XmlFor(RimWorld17BlobCodec codec)
    {
        switch (codec)
        {
            case RimWorld17BlobCodec.RationSupplyDelivery: return RationSupplyDeliveryXmlCodec.Serialize(new RationSupplyDeliveryJournal("scope"));
            case RimWorld17BlobCodec.SpentWitnessRetirement: return SpentWitnessRetirementXmlCodec.ExportXml(new SpentWitnessRetirementEngine("scope"));
            case RimWorld17BlobCodec.DelegatedLife: return DelegatedLifeXmlCodec.Serialize(new DelegatedLifeEngine("scope", "site"));
            case RimWorld17BlobCodec.DelegatedRescueHandover: return DelegatedRescueHandoverXmlCodec.ExportXml(new DelegatedRescueHandoverEngine("scope", "site", 5));
            case RimWorld17BlobCodec.WorldDiplomacy:
                List<WorldBaselineNation> nations = new List<WorldBaselineNation>();
                List<WorldBaselineCity> cities = new List<WorldBaselineCity>();
                for (int i = 0; i < 6; i++) { nations.Add(new WorldBaselineNation("n" + i, "ng" + i, "culture" + i, "Nation" + i, "c" + i + "4")); for (int j = 1; j <= 4; j++) cities.Add(new WorldBaselineCity("c" + i + j, "g" + i + j, "culture" + i, "n" + i, j)); }
                return WorldDiplomacyXmlCodec.Serialize(new WorldDiplomacyAndGrowthEngine("scope", 0, nations, cities));
            default: throw new ArgumentOutOfRangeException("codec");
        }
    }
    public static int Main()
    {
        try
        {
            Assembly core = typeof(RimWorldAdapterContracts).Assembly;
            Assembly world = Assembly.LoadFrom("Inheritance.World.dll");
            Assembly colony = Assembly.LoadFrom("Inheritance.Colony.dll");
            if (core == world || core == colony || world == colony) throw new Exception("Assemblies are not separate");
            if (world.GetType("Inheritance.World.WorldDiplomacyXmlCodec", true).Assembly != world || colony.GetType("Inheritance.Colony.DelegatedLifeXmlCodec", true).Assembly != colony) throw new Exception("Wrong codec assembly");
            RimWorldAdapterContracts.ClearRegisteredCodecValidators();
            foreach (RimWorld17BlobCodec codec in (RimWorld17BlobCodec[])Enum.GetValues(typeof(RimWorld17BlobCodec)))
            {
                RimWorldAdapterContracts.ValidateCodec(XmlFor(codec), codec);
                bool rejected = false;
                try { RimWorldAdapterContracts.ValidateCodec("<bad>", codec); } catch (Exception ex) { if (ex is TargetInvocationException || ex.Message.Contains("Required XML codec is unavailable")) throw; rejected = true; }
                if (!rejected) throw new Exception("Malformed input accepted: " + codec);
                Console.WriteLine("PASS isolated codec " + codec);
            }
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
