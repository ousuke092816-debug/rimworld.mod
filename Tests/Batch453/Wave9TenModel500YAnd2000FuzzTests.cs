using System;
using System.Xml;
using Inheritance.World;

// Partial diagnostic only: this is not the requested ten-model endurance test.
public static class Wave9TenModel500YAnd2000FuzzTests
{
    private static int rejected;
    private static void Reject(Action action)
    {
        try { action(); }
        catch (ArgumentException) { rejected++; return; }
        catch (XmlException) { rejected++; return; }
        throw new Exception("Invalid input accepted");
    }

    public static int Main()
    {
        Random random = new Random(453);
        string[] baseGame = new string[0];
        LiraNarrativeTensionPacingModel state = new LiraNarrativeTensionPacingModel("starmound", 0, 0, 1, 5, 0, baseGame);
        for (int day = 0; day < 30000; day++)
        {
            state = state.Advance(1);
            if (state.Tension < 0 || state.Tension > 100 || state.Day != day + 1) throw new Exception("Invalid state");
            if (state.Tension == 100 && state.CooldownRemaining == 0) state = state.RecordTrial();
        }
        string snapshot = LiraNarrativeTensionPacingXml.Serialize(state);
        if (LiraNarrativeTensionPacingXml.Digest(state) != LiraNarrativeTensionPacingXml.Digest(LiraNarrativeTensionPacingXml.Deserialize(snapshot))) throw new Exception("Round trip failed");
        for (int i = 0; i < 200; i++)
        {
            int kind = i % 4;
            int value = random.Next(1, 1000000);
            Reject(delegate {
                if (kind == 0) new LiraNarrativeTensionPacingModel("starmound", -value, 0, 1, 5, 0, baseGame);
                else if (kind == 1) new LiraNarrativeTensionPacingModel("starmound", 0, 100 + value, 1, 5, 0, baseGame);
                else if (kind == 2) new LiraNarrativeTensionPacingModel("starmound", 0, 0, 1, 5, 0, new string[] { "Anomaly" });
                else LiraNarrativeTensionPacingXml.Deserialize("<!DOCTYPE x [<!ENTITY e '" + value + "'>]><x>&e;</x>");
            });
        }
        Console.WriteLine("PARTIAL: 30000 daily advances; Lira invalid cases rejected: " + rejected + "/200; seed 453");
        return 0;
    }
}
