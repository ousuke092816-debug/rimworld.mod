using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using Inheritance.Core;

namespace Inheritance.PureTests
{
    public static class TooltipBreakdownProjectionTests
    {
        private static long ticks;

        private static void Add(TestSuiteRunner runner, string name, Action action)
        {
            runner.Add("tooltip breakdown " + name, delegate {
                long start = Stopwatch.GetTimestamp();
                try { action(); }
                finally { ticks += Stopwatch.GetTimestamp() - start; }
            });
        }

        private static string Number(decimal value)
        {
            return value.ToString("G29", CultureInfo.InvariantCulture);
        }

        private static void Line(BreakdownProjection p, int index, string key, BreakdownOperation op,
            decimal operand, decimal result, string english, string japanese)
        {
            BreakdownLine line = p.Lines[index];
            PureAssert.AreEqual(key, line.Key);
            PureAssert.AreEqual(op, line.Operation);
            PureAssert.AreEqual(operand, line.Operand);
            PureAssert.AreEqual(result, line.Result);
            string suffix = op == BreakdownOperation.Multiply ? " × " + Number(operand) + " = " + Number(result) :
                op == BreakdownOperation.Add ? " + " + Number(operand) + " = " + Number(result) : ": " + Number(result);
            PureAssert.AreEqual(english + suffix, line.English);
            PureAssert.AreEqual(japanese + suffix, line.Japanese);
        }

        private static void Trade(decimal b, decimal tier, decimal relation, decimal culture, decimal scarcity,
            TradePriceSide side, decimal other)
        {
            BreakdownProjection p = TooltipBreakdownProjectionModel.Trade(b, tier, relation, culture, scarcity, side, other);
            decimal t = b * tier, r = t * relation, c = r * culture, f = c * scarcity;
            decimal buy = side == TradePriceSide.PlayerBuy ? f : other;
            decimal sell = side == TradePriceSide.PlayerSell ? f : other;
            decimal spread = buy - sell;
            PureAssert.AreEqual(side == TradePriceSide.PlayerBuy ? "trade.buy" : "trade.sell", p.Kind);
            PureAssert.AreEqual(9, p.Lines.Count);
            PureAssert.AreEqual(f, p.FinalValue);
            PureAssert.AreEqual((decimal?)spread, p.SecondaryValue);
            PureAssert.AreEqual((bool?)(spread >= 0m), p.SpreadIsNonNegative);
            Line(p, 0, "base", BreakdownOperation.Start, b, b, "Base market value", "基本市場価値");
            Line(p, 1, "tier", BreakdownOperation.Multiply, tier, t, "Tier factor", "階層係数");
            Line(p, 2, "relation", BreakdownOperation.Multiply, relation, r, "Relation tariff factor", "関係関税係数");
            Line(p, 3, "culture", BreakdownOperation.Multiply, culture, c, "Cultural discount factor", "文化割引係数");
            Line(p, 4, "scarcity", BreakdownOperation.Multiply, scarcity, f, "Scarcity factor", "希少性係数");
            Line(p, 5, "final", BreakdownOperation.Total, f, f, "Final price", "最終価格");
            Line(p, 6, "buy", BreakdownOperation.Total, buy, buy, "Player buy price", "購入価格");
            Line(p, 7, "sell", BreakdownOperation.Total, sell, sell, "Player sell price", "売却価格");
            Line(p, 8, "spread", BreakdownOperation.Spread, sell, spread,
                spread >= 0m ? "Buy minus sell (nonnegative; same quote only)" : "Buy minus sell (negative; arbitrage risk)",
                spread >= 0m ? "購入価格－売却価格（非負・同一取引のみ）" : "購入価格－売却価格（負・裁定リスク）");
        }

        private static void Ration(decimal b, decimal species, decimal activity)
        {
            BreakdownProjection p = TooltipBreakdownProjectionModel.Ration(b, species, activity);
            decimal first = b * species, final = first * activity;
            PureAssert.AreEqual("ration", p.Kind); PureAssert.AreEqual(4, p.Lines.Count);
            PureAssert.AreEqual(final, p.FinalValue); PureAssert.IsNull(p.SecondaryValue); PureAssert.IsNull(p.SpreadIsNonNegative);
            Line(p, 0, "base", BreakdownOperation.Start, b, b, "Base need", "基本必要量");
            Line(p, 1, "speciesGene", BreakdownOperation.Multiply, species, first, "Species/gene metabolism factor", "種族・遺伝子の代謝係数");
            Line(p, 2, "activityHazard", BreakdownOperation.Multiply, activity, final, "Activity/hazard factor", "活動・危険係数");
            Line(p, 3, "final", BreakdownOperation.Total, final, final, "Nutrition per day", "一日当たりの栄養量");
        }

        private static void Wave(decimal b, decimal defense, decimal swarm, decimal difficulty)
        {
            BreakdownProjection p = TooltipBreakdownProjectionModel.Wave(b, defense, swarm, difficulty);
            decimal first = b * defense, second = first * swarm, final = second * difficulty;
            PureAssert.AreEqual("wave", p.Kind); PureAssert.AreEqual(5, p.Lines.Count);
            PureAssert.AreEqual(final, p.FinalValue); PureAssert.IsNull(p.SecondaryValue); PureAssert.IsNull(p.SpreadIsNonNegative);
            Line(p, 0, "base", BreakdownOperation.Start, b, b, "Base wave power", "波状攻撃の基本戦力");
            Line(p, 1, "defense", BreakdownOperation.Multiply, defense, first, "Defense factor", "防衛係数");
            Line(p, 2, "swarm", BreakdownOperation.Multiply, swarm, second, "Swarm factor", "群体係数");
            Line(p, 3, "difficulty", BreakdownOperation.Multiply, difficulty, final, "Difficulty factor", "難易度係数");
            Line(p, 4, "final", BreakdownOperation.Total, final, final, "Final wave power", "最終波状攻撃戦力");
        }

        private static void Genes(int a, int b, int ac, int bc)
        {
            BreakdownGene first = new BreakdownGene("A", a, ac), second = new BreakdownGene("z", b, bc);
            BreakdownProjection p = TooltipBreakdownProjectionModel.Genes(new BreakdownGene[] { second, first });
            PureAssert.AreEqual("genes", p.Kind); PureAssert.AreEqual(8, p.Lines.Count);
            PureAssert.AreEqual((decimal)(a + b), p.FinalValue); PureAssert.AreEqual((decimal?)(ac + bc), p.SecondaryValue);
            PureAssert.IsNull(p.SpreadIsNonNegative);
            Line(p, 0, "metabolism.base", BreakdownOperation.Start, 0m, 0m, "Metabolism base", "代謝の初期値");
            Line(p, 1, "metabolism.gene.A", BreakdownOperation.Add, a, a, "Metabolism [A]", "代謝 [A]");
            Line(p, 2, "metabolism.gene.z", BreakdownOperation.Add, b, a + b, "Metabolism [z]", "代謝 [z]");
            Line(p, 3, "metabolism.total", BreakdownOperation.Total, a + b, a + b, "Total metabolism", "代謝合計");
            Line(p, 4, "complexity.base", BreakdownOperation.Start, 0m, 0m, "Complexity base", "複雑性の初期値");
            Line(p, 5, "complexity.gene.A", BreakdownOperation.Add, ac, ac, "Complexity [A]", "複雑性 [A]");
            Line(p, 6, "complexity.gene.z", BreakdownOperation.Add, bc, ac + bc, "Complexity [z]", "複雑性 [z]");
            Line(p, 7, "complexity.total", BreakdownOperation.Total, ac + bc, ac + bc, "Total complexity", "複雑性合計");
            PureAssert.AreEqual(p.Digest, TooltipBreakdownProjectionModel.Genes(new BreakdownGene[] { first, second }).Digest);
        }

        private static void Field(StringBuilder buffer, string value)
        {
            buffer.Append(value.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(value);
        }

        private static string ReferenceDigest(BreakdownProjection p)
        {
            StringBuilder text = new StringBuilder();
            Field(text, "Inheritance.TooltipBreakdown.v1"); Field(text, p.Kind); Field(text, Number(p.FinalValue));
            Field(text, p.SecondaryValue.HasValue ? Number(p.SecondaryValue.Value) : "");
            Field(text, p.SpreadIsNonNegative.HasValue ? (p.SpreadIsNonNegative.Value ? "true" : "false") : "");
            foreach (BreakdownLine line in p.Lines)
            {
                Field(text, line.Key); Field(text, ((int)line.Operation).ToString(CultureInfo.InvariantCulture));
                Field(text, Number(line.Operand)); Field(text, Number(line.Result)); Field(text, line.English); Field(text, line.Japanese);
            }
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(text.ToString()));
                return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
            }
        }

        public static void Register(TestSuiteRunner runner)
        {
            for (int i = 0; i < 32; i++)
            {
                int n = i;
                Add(runner, "trade matrix " + n, delegate {
                    Trade(n * 3.125m, (n % 11) / 10m, (n % 7) / 5m, (n % 11) / 10m,
                        (n % 9) / 4m, n % 2 == 0 ? TradePriceSide.PlayerBuy : TradePriceSide.PlayerSell, (n % 5) * 20m);
                });
                Add(runner, "ration matrix " + n, delegate { Ration(n / 10m, (n % 11) / 10m, (n % 7) / 4m); });
                Add(runner, "wave matrix " + n, delegate { Wave(n / 4m, (n % 5) / 4m, (n % 9) / 4m, (n % 11) / 10m); });
                Add(runner, "gene matrix " + n, delegate { Genes(n - 20, 10 - n, n, 31 - n); });
            }
            Add(runner, "trade extreme precision buy", delegate { Trade(99999.9999m, 9.9999m, 9.9999m, 0.9999m, 9.9999m, TradePriceSide.PlayerBuy, 1000000000m); });
            Add(runner, "trade extreme sell", delegate { Trade(100000m, 10m, 10m, 1m, 10m, TradePriceSide.PlayerSell, 0m); });
            Add(runner, "trade equal spread buy", delegate { Trade(100m, 1m, 1m, 1m, 1m, TradePriceSide.PlayerBuy, 100m); });
            Add(runner, "trade equal spread sell", delegate { Trade(100m, 1m, 1m, 1m, 1m, TradePriceSide.PlayerSell, 100m); });
            Add(runner, "ration maximum", delegate { Ration(100000m, 10m, 10m); });
            Add(runner, "wave maximum", delegate { Wave(100000m, 10m, 10m, 10m); });
            Add(runner, "gene negative extremes", delegate { Genes(-1000, -1000, 1000, 1000); });
            Add(runner, "gene positive extremes", delegate { Genes(1000, 1000, 0, 1000); });
            Add(runner, "empty genes", delegate {
                BreakdownProjection p = TooltipBreakdownProjectionModel.Genes(new BreakdownGene[0]);
                PureAssert.AreEqual(4, p.Lines.Count); PureAssert.AreEqual(0m, p.FinalValue); PureAssert.AreEqual((decimal?)0m, p.SecondaryValue);
                Line(p, 0, "metabolism.base", BreakdownOperation.Start, 0m, 0m, "Metabolism base", "代謝の初期値");
                Line(p, 1, "metabolism.total", BreakdownOperation.Total, 0m, 0m, "Total metabolism", "代謝合計");
                Line(p, 2, "complexity.base", BreakdownOperation.Start, 0m, 0m, "Complexity base", "複雑性の初期値");
                Line(p, 3, "complexity.total", BreakdownOperation.Total, 0m, 0m, "Total complexity", "複雑性合計");
            });
            Add(runner, "gene capacity", delegate {
                List<BreakdownGene> genes = new List<BreakdownGene>();
                for (int i = 0; i < 1000; i++) genes.Add(new BreakdownGene(i.ToString("D4", CultureInfo.InvariantCulture), -1000, 1000));
                BreakdownProjection p = TooltipBreakdownProjectionModel.Genes(genes);
                PureAssert.AreEqual(-1000000m, p.FinalValue); PureAssert.AreEqual((decimal?)1000000m, p.SecondaryValue);
                PureAssert.AreEqual(2004, p.Lines.Count);
                genes.Add(new BreakdownGene("extra", 0, 0));
                PureAssert.Throws<ArgumentException>(delegate { TooltipBreakdownProjectionModel.Genes(genes); });
            });
            Add(runner, "gene invalid", delegate {
                PureAssert.Throws<ArgumentNullException>(delegate { TooltipBreakdownProjectionModel.Genes(null); });
                PureAssert.Throws<ArgumentException>(delegate { TooltipBreakdownProjectionModel.Genes(new BreakdownGene[] { null }); });
                PureAssert.Throws<ArgumentException>(delegate { TooltipBreakdownProjectionModel.Genes(new BreakdownGene[] { new BreakdownGene("A", 0, 0), new BreakdownGene("A", 1, 1) }); });
                foreach (string id in new string[] { null, "", new String('a', 101), "a\nb", "\ud800" })
                    PureAssert.Throws<ArgumentException>(delegate { new BreakdownGene(id, 0, 0); });
                new BreakdownGene(new String('a', 100), -1000, 1000);
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new BreakdownGene("a", -1001, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new BreakdownGene("a", 1001, 0); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new BreakdownGene("a", 0, -1); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { new BreakdownGene("a", 0, 1001); });
            });
            Add(runner, "numeric validation", delegate {
                decimal[] bad = { -0.0001m, 0.00001m, 100000.0001m };
                foreach (decimal value in bad)
                {
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { TooltipBreakdownProjectionModel.Ration(value, 1m, 1m); });
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { TooltipBreakdownProjectionModel.Wave(value, 1m, 1m, 1m); });
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { TooltipBreakdownProjectionModel.Trade(value, 1m, 1m, 1m, 1m, TradePriceSide.PlayerBuy, 0m); });
                }
                foreach (decimal value in new decimal[] { -1m, 0.00001m, 10.0001m })
                {
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { TooltipBreakdownProjectionModel.Ration(1m, value, 1m); });
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { TooltipBreakdownProjectionModel.Ration(1m, 1m, value); });
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { TooltipBreakdownProjectionModel.Wave(1m, value, 1m, 1m); });
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { TooltipBreakdownProjectionModel.Wave(1m, 1m, value, 1m); });
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { TooltipBreakdownProjectionModel.Wave(1m, 1m, 1m, value); });
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { TooltipBreakdownProjectionModel.Trade(1m, value, 1m, 1m, 1m, TradePriceSide.PlayerBuy, 0m); });
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { TooltipBreakdownProjectionModel.Trade(1m, 1m, value, 1m, 1m, TradePriceSide.PlayerBuy, 0m); });
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { TooltipBreakdownProjectionModel.Trade(1m, 1m, 1m, 1m, value, TradePriceSide.PlayerBuy, 0m); });
                }
                foreach (decimal value in new decimal[] { -1m, 0.00001m, 1.0001m })
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { TooltipBreakdownProjectionModel.Trade(1m, 1m, 1m, value, 1m, TradePriceSide.PlayerBuy, 0m); });
                foreach (decimal value in new decimal[] { -1m, 0.00001m, 1000000000.0001m })
                    PureAssert.Throws<ArgumentOutOfRangeException>(delegate { TooltipBreakdownProjectionModel.Trade(1m, 1m, 1m, 1m, 1m, TradePriceSide.PlayerBuy, value); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { TooltipBreakdownProjectionModel.Trade(1m, 1m, 1m, 1m, 1m, (TradePriceSide)(-1), 0m); });
                PureAssert.Throws<ArgumentOutOfRangeException>(delegate { TooltipBreakdownProjectionModel.Trade(1m, 1m, 1m, 1m, 1m, (TradePriceSide)2, 0m); });
            });
            Add(runner, "digest reference and sensitivity", delegate {
                BreakdownProjection[] samples = {
                    TooltipBreakdownProjectionModel.Trade(100m, 1.2m, 1.1m, 0.9m, 1.5m, TradePriceSide.PlayerBuy, 170m),
                    TooltipBreakdownProjectionModel.Ration(1.25m, 1.2m, 1.5m),
                    TooltipBreakdownProjectionModel.Wave(80m, 0.75m, 1.2m, 1.5m),
                    TooltipBreakdownProjectionModel.Genes(new BreakdownGene[] { new BreakdownGene("日:A", -2, 3) }) };
                foreach (BreakdownProjection p in samples) { PureAssert.AreEqual(64, p.Digest.Length); PureAssert.AreEqual(ReferenceDigest(p), p.Digest); }
                PureAssert.AreNotEqual(samples[0].Digest, TooltipBreakdownProjectionModel.Trade(100m, 1.2m, 1.1m, 0.9m, 1.5m, TradePriceSide.PlayerBuy, 171m).Digest);
                PureAssert.AreNotEqual(samples[1].Digest, TooltipBreakdownProjectionModel.Ration(1.25m, 1.5m, 1.2m).Digest);
                PureAssert.AreNotEqual(samples[2].Digest, TooltipBreakdownProjectionModel.Wave(80m, 0.75m, 1.2m, 1.5001m).Digest);
                PureAssert.AreNotEqual(samples[3].Digest, TooltipBreakdownProjectionModel.Genes(new BreakdownGene[] { new BreakdownGene("日:B", -2, 3) }).Digest);
                PureAssert.AreEqual(TooltipBreakdownProjectionModel.Ration(1.0m, 1.00m, 1m).Digest, TooltipBreakdownProjectionModel.Ration(1m, 1m, 1m).Digest);
                PureAssert.Throws<NotSupportedException>(delegate { ((IList<BreakdownLine>)samples[0].Lines).Clear(); });
            });
            Add(runner, "culture invariant", delegate {
                CultureInfo original = Thread.CurrentThread.CurrentCulture;
                try {
                    string baseline = TooltipBreakdownProjectionModel.Ration(1.25m, 1.2m, 1.5m).Digest;
                    foreach (string name in new string[] { "en-US", "ja-JP", "fr-FR", "tr-TR" }) {
                        Thread.CurrentThread.CurrentCulture = new CultureInfo(name);
                        Ration(1.25m, 1.2m, 1.5m);
                        PureAssert.AreEqual(baseline, TooltipBreakdownProjectionModel.Ration(1.25m, 1.2m, 1.5m).Digest);
                    }
                } finally { Thread.CurrentThread.CurrentCulture = original; }
            });
            runner.Add("tooltip breakdown execution time", delegate {
                Console.WriteLine("Tooltip breakdown test bodies: {0:F2} ms", ticks * 1000.0 / Stopwatch.Frequency);
            });
        }
    }
}
