using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Inheritance.Core
{
    public enum BreakdownOperation { Start, Multiply, Add, Total, Spread }
    public enum TradePriceSide { PlayerBuy, PlayerSell }

    public sealed class BreakdownLine
    {
        public string Key { get; private set; }
        public BreakdownOperation Operation { get; private set; }
        public decimal Operand { get; private set; }
        public decimal Result { get; private set; }
        public string English { get; private set; }
        public string Japanese { get; private set; }

        internal BreakdownLine(string key, BreakdownOperation operation, decimal operand,
            decimal result, string english, string japanese)
        {
            Key = key; Operation = operation; Operand = operand; Result = result;
            string expression = operation == BreakdownOperation.Multiply ? " × " + Format(operand) + " = " + Format(result) :
                operation == BreakdownOperation.Add ? " + " + Format(operand) + " = " + Format(result) :
                ": " + Format(result);
            English = english + expression; Japanese = japanese + expression;
        }

        internal static string Format(decimal value)
        {
            return value.ToString("G29", CultureInfo.InvariantCulture);
        }
    }

    public sealed class BreakdownProjection
    {
        public string Kind { get; private set; }
        public ReadOnlyCollection<BreakdownLine> Lines { get; private set; }
        public decimal FinalValue { get; private set; }
        public decimal? SecondaryValue { get; private set; }
        public bool? SpreadIsNonNegative { get; private set; }
        public string Digest { get; private set; }

        internal BreakdownProjection(string kind, List<BreakdownLine> lines, decimal final,
            decimal? secondary, bool? spreadIsNonNegative)
        {
            Kind = kind; Lines = new List<BreakdownLine>(lines).AsReadOnly();
            FinalValue = final; SecondaryValue = secondary; SpreadIsNonNegative = spreadIsNonNegative;
            StringBuilder data = new StringBuilder();
            Field(data, "Inheritance.TooltipBreakdown.v1"); Field(data, kind);
            Field(data, BreakdownLine.Format(final));
            Field(data, secondary.HasValue ? BreakdownLine.Format(secondary.Value) : "");
            Field(data, spreadIsNonNegative.HasValue ? (spreadIsNonNegative.Value ? "true" : "false") : "");
            foreach (BreakdownLine line in Lines)
            {
                Field(data, line.Key); Field(data, ((int)line.Operation).ToString(CultureInfo.InvariantCulture));
                Field(data, BreakdownLine.Format(line.Operand)); Field(data, BreakdownLine.Format(line.Result));
                Field(data, line.English); Field(data, line.Japanese);
            }
            using (SHA256 hash = SHA256.Create())
            {
                byte[] bytes = hash.ComputeHash(Encoding.UTF8.GetBytes(data.ToString()));
                StringBuilder hex = new StringBuilder(64);
                foreach (byte b in bytes) hex.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                Digest = hex.ToString();
            }
        }

        private static void Field(StringBuilder output, string value)
        {
            output.Append(value.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(value);
        }
    }

    public sealed class BreakdownGene
    {
        public string Id { get; private set; }
        public int Metabolism { get; private set; }
        public int Complexity { get; private set; }

        public BreakdownGene(string id, int metabolism, int complexity)
        {
            if (String.IsNullOrEmpty(id) || id.Length > 100) throw new ArgumentException("Gene ID must have 1 to 100 characters.", "id");
            foreach (char c in id) if (Char.IsControl(c) || Char.IsSurrogate(c)) throw new ArgumentException("Invalid gene ID.", "id");
            if (metabolism < -1000 || metabolism > 1000) throw new ArgumentOutOfRangeException("metabolism");
            if (complexity < 0 || complexity > 1000) throw new ArgumentOutOfRangeException("complexity");
            Id = id; Metabolism = metabolism; Complexity = complexity;
        }
    }

    public static class TooltipBreakdownProjectionModel
    {
        // Bounds make every intermediate product exactly representable by decimal:
        // base <= 100000, up to four factors <= 10, each with at most four decimals.
        private static void Validate(decimal value, decimal max, string name)
        {
            if (value < 0m || value > max || decimal.Round(value, 4) != value)
                throw new ArgumentOutOfRangeException(name, "Expected a nonnegative value within the limit and at most four decimal places.");
        }

        private static void Line(List<BreakdownLine> lines, string key, BreakdownOperation op,
            decimal operand, decimal result, string en, string ja)
        {
            lines.Add(new BreakdownLine(key, op, operand, result, en, ja));
        }

        public static BreakdownProjection Trade(decimal marketValue, decimal tierFactor,
            decimal relationFactor, decimal culturalFactor, decimal scarcityFactor,
            TradePriceSide side, decimal oppositePrice)
        {
            Validate(marketValue, 100000m, "marketValue"); Validate(tierFactor, 10m, "tierFactor");
            Validate(relationFactor, 10m, "relationFactor"); Validate(culturalFactor, 1m, "culturalFactor");
            Validate(scarcityFactor, 10m, "scarcityFactor"); Validate(oppositePrice, 1000000000m, "oppositePrice");
            if (side != TradePriceSide.PlayerBuy && side != TradePriceSide.PlayerSell) throw new ArgumentOutOfRangeException("side");
            List<BreakdownLine> lines = new List<BreakdownLine>();
            decimal result = marketValue;
            Line(lines, "base", BreakdownOperation.Start, result, result, "Base market value", "基本市場価値");
            result *= tierFactor; Line(lines, "tier", BreakdownOperation.Multiply, tierFactor, result, "Tier factor", "階層係数");
            result *= relationFactor; Line(lines, "relation", BreakdownOperation.Multiply, relationFactor, result, "Relation tariff factor", "関係関税係数");
            result *= culturalFactor; Line(lines, "culture", BreakdownOperation.Multiply, culturalFactor, result, "Cultural discount factor", "文化割引係数");
            result *= scarcityFactor; Line(lines, "scarcity", BreakdownOperation.Multiply, scarcityFactor, result, "Scarcity factor", "希少性係数");
            Line(lines, "final", BreakdownOperation.Total, result, result, "Final price", "最終価格");
            decimal buy = side == TradePriceSide.PlayerBuy ? result : oppositePrice;
            decimal sell = side == TradePriceSide.PlayerSell ? result : oppositePrice;
            decimal spread = buy - sell;
            Line(lines, "buy", BreakdownOperation.Total, buy, buy, "Player buy price", "購入価格");
            Line(lines, "sell", BreakdownOperation.Total, sell, sell, "Player sell price", "売却価格");
            Line(lines, "spread", BreakdownOperation.Spread, sell, spread,
                spread >= 0m ? "Buy minus sell (nonnegative; same quote only)" : "Buy minus sell (negative; arbitrage risk)",
                spread >= 0m ? "購入価格－売却価格（非負・同一取引のみ）" : "購入価格－売却価格（負・裁定リスク）");
            return new BreakdownProjection("trade." + (side == TradePriceSide.PlayerBuy ? "buy" : "sell"), lines, result, spread, spread >= 0m);
        }

        public static BreakdownProjection Ration(decimal baseNeed, decimal speciesGeneFactor, decimal activityHazardFactor)
        {
            Validate(baseNeed, 100000m, "baseNeed"); Validate(speciesGeneFactor, 10m, "speciesGeneFactor");
            Validate(activityHazardFactor, 10m, "activityHazardFactor");
            List<BreakdownLine> lines = new List<BreakdownLine>(); decimal result = baseNeed;
            Line(lines, "base", BreakdownOperation.Start, result, result, "Base need", "基本必要量");
            result *= speciesGeneFactor; Line(lines, "speciesGene", BreakdownOperation.Multiply, speciesGeneFactor, result, "Species/gene metabolism factor", "種族・遺伝子の代謝係数");
            result *= activityHazardFactor; Line(lines, "activityHazard", BreakdownOperation.Multiply, activityHazardFactor, result, "Activity/hazard factor", "活動・危険係数");
            Line(lines, "final", BreakdownOperation.Total, result, result, "Nutrition per day", "一日当たりの栄養量");
            return new BreakdownProjection("ration", lines, result, null, null);
        }

        public static BreakdownProjection Genes(IEnumerable<BreakdownGene> genes)
        {
            if (genes == null) throw new ArgumentNullException("genes");
            List<BreakdownGene> items = new List<BreakdownGene>(); HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (BreakdownGene gene in genes)
            {
                if (gene == null || !ids.Add(gene.Id) || items.Count >= 1000) throw new ArgumentException("Genes must be non-null, unique and at most 1000.", "genes");
                items.Add(gene);
            }
            items.Sort(delegate(BreakdownGene a, BreakdownGene b) { return StringComparer.Ordinal.Compare(a.Id, b.Id); });
            List<BreakdownLine> lines = new List<BreakdownLine>(); decimal metabolism = 0m, complexity = 0m;
            Line(lines, "metabolism.base", BreakdownOperation.Start, 0m, 0m, "Metabolism base", "代謝の初期値");
            foreach (BreakdownGene gene in items)
            {
                metabolism += gene.Metabolism;
                Line(lines, "metabolism.gene." + gene.Id, BreakdownOperation.Add, gene.Metabolism, metabolism, "Metabolism [" + gene.Id + "]", "代謝 [" + gene.Id + "]");
            }
            Line(lines, "metabolism.total", BreakdownOperation.Total, metabolism, metabolism, "Total metabolism", "代謝合計");
            Line(lines, "complexity.base", BreakdownOperation.Start, 0m, 0m, "Complexity base", "複雑性の初期値");
            foreach (BreakdownGene gene in items)
            {
                complexity += gene.Complexity;
                Line(lines, "complexity.gene." + gene.Id, BreakdownOperation.Add, gene.Complexity, complexity, "Complexity [" + gene.Id + "]", "複雑性 [" + gene.Id + "]");
            }
            Line(lines, "complexity.total", BreakdownOperation.Total, complexity, complexity, "Total complexity", "複雑性合計");
            return new BreakdownProjection("genes", lines, metabolism, complexity, null);
        }

        public static BreakdownProjection Wave(decimal basePower, decimal defenseFactor, decimal swarmFactor, decimal difficultyFactor)
        {
            Validate(basePower, 100000m, "basePower"); Validate(defenseFactor, 10m, "defenseFactor");
            Validate(swarmFactor, 10m, "swarmFactor"); Validate(difficultyFactor, 10m, "difficultyFactor");
            List<BreakdownLine> lines = new List<BreakdownLine>(); decimal result = basePower;
            Line(lines, "base", BreakdownOperation.Start, result, result, "Base wave power", "波状攻撃の基本戦力");
            result *= defenseFactor; Line(lines, "defense", BreakdownOperation.Multiply, defenseFactor, result, "Defense factor", "防衛係数");
            result *= swarmFactor; Line(lines, "swarm", BreakdownOperation.Multiply, swarmFactor, result, "Swarm factor", "群体係数");
            result *= difficultyFactor; Line(lines, "difficulty", BreakdownOperation.Multiply, difficultyFactor, result, "Difficulty factor", "難易度係数");
            Line(lines, "final", BreakdownOperation.Total, result, result, "Final wave power", "最終波状攻撃戦力");
            return new BreakdownProjection("wave", lines, result, null, null);
        }
    }
}
