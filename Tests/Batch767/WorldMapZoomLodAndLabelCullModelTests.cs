using System;
using System.Collections.Generic;
using Inheritance.World;

internal static class WorldMapZoomLodAndLabelCullModelTests
{
    private static int passed;
    private static int failed;
    private static void Check(bool value, string name)
    {
        if (value) passed++;
        else { failed++; Console.WriteLine("FAIL: " + name); }
    }
    private static void Throws<T>(Action action, string name) where T : Exception
    {
        try { action(); Check(false, name); }
        catch (T) { Check(true, name); }
        catch (Exception e) { Check(false, name + " (" + e.GetType().Name + ")"); }
    }
    private static WorldMapLabel Label(string id, double x, double y, double size, double zoom, int priority)
    { return new WorldMapLabel(id, id, "Base", x, y, size, size, zoom, priority); }
    private static List<WorldMapLabel> Labels()
    {
        List<WorldMapLabel> list = new List<WorldMapLabel>();
        for (int i = 0; i < 24; i++)
            list.Add(Label(i.ToString("D2"), 0.1 + (i % 6) * 0.15, 0.1 + (i / 6) * 0.2, 0.1, 0.5, i));
        return list;
    }
    private static WorldMapLabelCullReason Reason(WorldMapZoomLodAndLabelCullModel model, double zoom, string id)
    {
        foreach (WorldMapLabelDecision decision in model.Evaluate(zoom))
            if (decision.Label.Id == id) return decision.Reason;
        throw new Exception("Missing label " + id);
    }
    private static void Run()
    {
        List<WorldMapLabel> input = Labels();
        WorldMapZoomLodAndLabelCullModel model = new WorldMapZoomLodAndLabelCullModel(input);
        Check(model.Labels.Count == 24, "count");
        input.Clear();
        Check(model.Labels.Count == 24, "defensive copy");
        for (int i = 0; i < 24; i++)
        {
            Check(model.Labels[i].Id == i.ToString("D2"), "id order " + i);
            Check(Reason(model, 0.49, i.ToString("D2")) == WorldMapLabelCullReason.BelowZoom, "below zoom " + i);
            Check(Reason(model, 0.5, i.ToString("D2")) == WorldMapLabelCullReason.Visible, "zoom boundary " + i);
            Check(model.Evaluate(1)[i].Label.Priority == 23 - i, "priority order " + i);
        }
        Throws<NotSupportedException>(delegate { ((IList<WorldMapLabel>)model.Labels).Add(Label("extra", 0.5, 0.5, 0.1, 0, 0)); }, "read only labels");
        Throws<NotSupportedException>(delegate { ((IList<WorldMapLabelDecision>)model.Evaluate(1)).Clear(); }, "read only decisions");
        Throws<ArgumentNullException>(delegate { new WorldMapZoomLodAndLabelCullModel(null); }, "null collection");
        Throws<ArgumentException>(delegate { new WorldMapZoomLodAndLabelCullModel(new WorldMapLabel[0]); }, "short collection");
        List<WorldMapLabel> bad = Labels(); bad.Add(Label("extra", 0.5, 0.5, 0.1, 0, 0));
        Throws<ArgumentException>(delegate { new WorldMapZoomLodAndLabelCullModel(bad); }, "long collection");
        bad = Labels(); bad[1] = bad[0];
        Throws<ArgumentException>(delegate { new WorldMapZoomLodAndLabelCullModel(bad); }, "duplicate");
        bad = Labels(); bad[1] = null;
        Throws<ArgumentException>(delegate { new WorldMapZoomLodAndLabelCullModel(bad); }, "null label");
        Throws<ArgumentNullException>(delegate { Label(null, 0.5, 0.5, 0.1, 0, 0); }, "null id");
        Throws<ArgumentException>(delegate { Label(" x", 0.5, 0.5, 0.1, 0, 0); }, "trim id");
        Throws<ArgumentException>(delegate { new WorldMapLabel("x", "x", "Anomaly", 0.5, 0.5, 0.1, 0.1, 0, 0); }, "unsupported dlc");
        string[] dlcs = { "Base", "Royalty", "Ideology", "Biotech", "Odyssey" };
        foreach (string dlc in dlcs) Check(new WorldMapLabel("x", "x", dlc, 0, 1, 1, 1, 1, 1000).Dlc == dlc, "dlc " + dlc);
        double[] invalid = { -0.01, 1.01, Double.NaN, Double.NegativeInfinity, Double.PositiveInfinity };
        foreach (double v in invalid)
        {
            double n = v;
            Throws<ArgumentOutOfRangeException>(delegate { Label("x", n, 0.5, 0.1, 0, 0); }, "invalid x");
            Throws<ArgumentOutOfRangeException>(delegate { Label("x", 0.5, n, 0.1, 0, 0); }, "invalid y");
            Throws<ArgumentOutOfRangeException>(delegate { Label("x", 0.5, 0.5, n, 0, 0); }, "invalid size");
            Throws<ArgumentOutOfRangeException>(delegate { model.Evaluate(n); }, "invalid zoom");
        }
        Throws<ArgumentOutOfRangeException>(delegate { Label("x", 0.5, 0.5, 0, 0, 0); }, "zero size");
        Throws<ArgumentOutOfRangeException>(delegate { Label("x", 0.5, 0.5, 0.1, 0, -1); }, "priority low");
        Throws<ArgumentOutOfRangeException>(delegate { Label("x", 0.5, 0.5, 0.1, 0, 1001); }, "priority high");
        List<WorldMapLabel> geometry = Labels();
        geometry[0] = Label("00", 0.25, 0.25, 0.25, 0, 100);
        geometry[1] = Label("01", 0.5, 0.25, 0.25, 0, 99);
        geometry[2] = Label("02", 0.3, 0.25, 0.25, 0, 98);
        geometry[3] = Label("03", 0, 0.5, 0.1, 0.8, 97);
        geometry[4] = Label("04", 0.05, 0.9, 0.1, 0, 96);
        WorldMapZoomLodAndLabelCullModel gm = new WorldMapZoomLodAndLabelCullModel(geometry);
        Check(Reason(gm, 1, "00") == WorldMapLabelCullReason.Visible, "first visible");
        Check(Reason(gm, 1, "01") == WorldMapLabelCullReason.Visible, "touching edges");
        Check(Reason(gm, 1, "02") == WorldMapLabelCullReason.Overlap, "overlap");
        Check(Reason(gm, 0.5, "03") == WorldMapLabelCullReason.BelowZoom, "zoom before viewport");
        Check(Reason(gm, 1, "03") == WorldMapLabelCullReason.OutsideViewport, "outside");
        Check(Reason(gm, 1, "04") == WorldMapLabelCullReason.Visible, "viewport edge");
        geometry[1] = Label("01", 0.25, 0.25, 0.25, 0, 100);
        gm = new WorldMapZoomLodAndLabelCullModel(geometry);
        Check(Reason(gm, 1, "00") == WorldMapLabelCullReason.Visible, "tie winner ordinal");
        Check(Reason(gm, 1, "01") == WorldMapLabelCullReason.Overlap, "tie loser ordinal");
        string xml = model.ToXml();
        WorldMapZoomLodAndLabelCullModel restored = WorldMapZoomLodAndLabelCullModel.FromXml(xml);
        Check(restored.ToXml() == xml, "round trip");
        Check(restored.Digest() == model.Digest() && model.Digest().Length == 64, "digest");
        List<WorldMapLabel> reverse = Labels(); reverse.Reverse();
        Check(new WorldMapZoomLodAndLabelCullModel(reverse).ToXml() == xml, "canonical ordering");
        Throws<ArgumentNullException>(delegate { WorldMapZoomLodAndLabelCullModel.FromXml(null); }, "null xml");
        Throws<ArgumentException>(delegate { WorldMapZoomLodAndLabelCullModel.FromXml(""); }, "empty xml");
        Throws<FormatException>(delegate { WorldMapZoomLodAndLabelCullModel.FromXml(xml.Replace("text=\"00\"", "text=\"changed\"")); }, "tamper");
        Throws<FormatException>(delegate { WorldMapZoomLodAndLabelCullModel.FromXml(xml.Replace("version=\"1\"", "version=\"2\"")); }, "version");
        Throws<FormatException>(delegate { WorldMapZoomLodAndLabelCullModel.FromXml(xml.Replace("<snapshot ", "<snapshot extra=\"1\" ")); }, "extra attribute");
        Throws<System.Xml.XmlException>(delegate { WorldMapZoomLodAndLabelCullModel.FromXml("<!DOCTYPE snapshot [<!ENTITY x 'x'>]>" + xml); }, "dtd");
    }
    private static int Main()
    {
        try { Run(); }
        catch (Exception e) { failed++; Console.WriteLine("UNEXPECTED: " + e); }
        Console.WriteLine("Passed: " + passed + ", failed: " + failed);
        return failed == 0 ? 0 : 1;
    }
}
