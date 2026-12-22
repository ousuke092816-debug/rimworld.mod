using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using Inheritance.Core;

internal static class Batch96ATests
{
    private static int checks;
    private static void Check(bool condition, string message)
    {
        checks++;
        if (!condition) throw new Exception(message);
    }
    private static void Throws<T>(Action action) where T : Exception
    {
        bool caught = false;
        try { action(); } catch (T) { caught = true; }
        Check(caught, "Expected " + typeof(T).Name);
    }
    private static void Reconcile(BreakdownProjection p)
    {
        decimal current = 0m;
        foreach (BreakdownLine line in p.Lines)
        {
            Check(!String.IsNullOrEmpty(line.English) && !String.IsNullOrEmpty(line.Japanese), "language parity");
            Check(line.English.Contains(BreakdownNumber(line.Result)) && line.Japanese.Contains(BreakdownNumber(line.Result)), "displayed value");
            if (line.Operation == BreakdownOperation.Start) current = line.Operand;
            else if (line.Operation == BreakdownOperation.Multiply) current *= line.Operand;
            else if (line.Operation == BreakdownOperation.Add) current += line.Operand;
            if (line.Operation == BreakdownOperation.Start || line.Operation == BreakdownOperation.Multiply || line.Operation == BreakdownOperation.Add)
                Check(current == line.Result, "line does not reconcile: " + line.Key);
            else if (line.Operation == BreakdownOperation.Total && line.Key != "buy" && line.Key != "sell")
                Check(current == line.Result, "total does not reconcile: " + line.Key);
        }
    }
    private static string BreakdownNumber(decimal value) { return value.ToString("G29", CultureInfo.InvariantCulture); }

    public static int Main()
    {
        Stopwatch timer = Stopwatch.StartNew();
        BreakdownProjection trade = TooltipBreakdownProjectionModel.Trade(100m, 1.2m, 1.1m, 0.9m, 1.5m, TradePriceSide.PlayerBuy, 170m);
        Reconcile(trade);
        Check(trade.FinalValue == 178.2m && trade.SecondaryValue == 8.2m && trade.SpreadIsNonNegative == true, "trade math");
        Check(trade.Lines.Count == 9 && trade.Lines[8].Result == trade.Lines[6].Result - trade.Lines[7].Result, "trade spread");
        BreakdownProjection loss = TooltipBreakdownProjectionModel.Trade(100m, 1m, 1m, 1m, 1m, TradePriceSide.PlayerSell, 99m);
        Check(loss.FinalValue == 100m && loss.SecondaryValue == -1m && loss.SpreadIsNonNegative == false, "sell side arbitrage");
        Check(TooltipBreakdownProjectionModel.Trade(0m, 1m, 1m, 1m, 1m, TradePriceSide.PlayerBuy, 0m).SpreadIsNonNegative == true, "zero spread");
        BreakdownProjection ration = TooltipBreakdownProjectionModel.Ration(1.25m, 1.2m, 1.5m);
        Reconcile(ration); Check(ration.FinalValue == 2.25m, "ration math");
        BreakdownProjection wave = TooltipBreakdownProjectionModel.Wave(80m, 0.75m, 1.2m, 1.5m);
        Reconcile(wave); Check(wave.FinalValue == 108m, "wave math");
        BreakdownGene a = new BreakdownGene("A", -2, 3), b = new BreakdownGene("B", 3, 4);
        BreakdownProjection genes = TooltipBreakdownProjectionModel.Genes(new BreakdownGene[] { b, a });
        Reconcile(genes); Check(genes.FinalValue == 1m && genes.SecondaryValue == 7m, "gene sums");
        Check(genes.Digest == TooltipBreakdownProjectionModel.Genes(new BreakdownGene[] { a, b }).Digest, "canonical gene order");
        BreakdownProjection empty = TooltipBreakdownProjectionModel.Genes(new BreakdownGene[0]);
        Reconcile(empty); Check(empty.FinalValue == 0m && empty.SecondaryValue == 0m, "empty genes");
        Check(trade.Digest.Length == 64 && trade.Digest == TooltipBreakdownProjectionModel.Trade(100m, 1.2m, 1.1m, 0.9m, 1.5m, TradePriceSide.PlayerBuy, 170m).Digest, "stable digest");
        Check(trade.Digest != TooltipBreakdownProjectionModel.Trade(100m, 1.2m, 1.1m, 0.9m, 1.5m, TradePriceSide.PlayerBuy, 171m).Digest, "digest covers opposite price");
        Check(TooltipBreakdownProjectionModel.Ration(1.0m, 1.00m, 1m).Digest == TooltipBreakdownProjectionModel.Ration(1m, 1m, 1m).Digest, "decimal normalization");
        CultureInfo original = Thread.CurrentThread.CurrentCulture;
        try { Thread.CurrentThread.CurrentCulture = new CultureInfo("fr-FR"); Check(ration.Digest == TooltipBreakdownProjectionModel.Ration(1.25m, 1.2m, 1.5m).Digest, "culture independence"); }
        finally { Thread.CurrentThread.CurrentCulture = original; }
        Throws<NotSupportedException>(delegate { ((IList<BreakdownLine>)trade.Lines).Clear(); });
        Throws<ArgumentOutOfRangeException>(delegate { TooltipBreakdownProjectionModel.Ration(-1m, 1m, 1m); });
        Throws<ArgumentOutOfRangeException>(delegate { TooltipBreakdownProjectionModel.Ration(0.00001m, 1m, 1m); });
        Throws<ArgumentOutOfRangeException>(delegate { TooltipBreakdownProjectionModel.Trade(1m, 1m, 1m, 1.0001m, 1m, TradePriceSide.PlayerBuy, 0m); });
        Throws<ArgumentOutOfRangeException>(delegate { TooltipBreakdownProjectionModel.Trade(1m, 1m, 1m, 1m, 1m, (TradePriceSide)9, 0m); });
        Throws<ArgumentNullException>(delegate { TooltipBreakdownProjectionModel.Genes(null); });
        Throws<ArgumentException>(delegate { TooltipBreakdownProjectionModel.Genes(new BreakdownGene[] { a, a }); });
        Throws<ArgumentException>(delegate { TooltipBreakdownProjectionModel.Genes(new BreakdownGene[] { null }); });
        Throws<ArgumentException>(delegate { new BreakdownGene("a\nb", 0, 0); });
        Throws<ArgumentOutOfRangeException>(delegate { new BreakdownGene("x", 0, -1); });
        BreakdownProjection extreme = TooltipBreakdownProjectionModel.Trade(99999.9999m, 9.9999m, 9.9999m, 0.9999m, 9.9999m, TradePriceSide.PlayerBuy, 0m);
        Reconcile(extreme);
        Check(extreme.FinalValue == 99999.9999m * 9.9999m * 9.9999m * 0.9999m * 9.9999m, "precision bound");
        for (int i = 0; i < 1000; i++)
        {
            decimal x = i / 1000m;
            BreakdownProjection item = TooltipBreakdownProjectionModel.Ration(x, 1.2345m, 0.9876m);
            Check(item.FinalValue == x * 1.2345m * 0.9876m, "ration matrix");
        }
        timer.Stop(); Console.WriteLine("Batch 96A: " + checks + " checks passed in " + timer.ElapsedMilliseconds + " ms");
        return 0;
    }
}
