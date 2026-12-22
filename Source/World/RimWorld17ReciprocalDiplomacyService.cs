using System;
using System.Collections.Generic;

namespace Inheritance.World
{
    internal enum Exchange11
    {
        None, Silver, Specialty, Food, Medicine, Steel, Hosting, Tariff, Passage, Rival,
        Quest, Defense, Asylum, Prisoner, Wounded
    }

    internal static class Nations11
    {
        internal static readonly string[] Keys = { "starmound", "irontree", "forge", "whitecrown", "tidering", "skymark" };
        internal static readonly string[] Names = { "星墓", "鉄樹", "炉", "白冠", "潮環", "空標" };
        internal static readonly string[] Goods = { "StarmoundTablet", "IrontreeSap", "ForgeIron",
            "WhitecrownTextile", "TideringSalt", "SkymarkLens" };
        internal static int Index(string key) { return Array.IndexOf(Keys, key); }
        internal static string Pascal(int i) { return Char.ToUpperInvariant(Keys[i][0]) + Keys[i].Substring(1); }
        internal static int CityNation(string city)
        {
            if (String.IsNullOrEmpty(city) || city.Length < 3 || city[city.Length - 2] != '-') return -1;
            char rank = city[city.Length - 1];
            return rank < '1' || rank > '4' ? -1 : Index(city.Substring(0, city.Length - 2));
        }
    }

    internal sealed class Terms11
    {
        internal readonly string Item, Label;
        internal readonly int Count, Gain, Delay;
        internal Terms11(string item, string label, int count, int gain, int delay)
        {
            Item = item; Label = label; Count = count; Gain = gain; Delay = delay;
        }
    }

    internal interface IDiplomacyPort11
    {
        bool CanChange(string target, int amount);
        bool Enemies(string a, string b);
        int Available(string item);
        bool Pay(string item, int count);
        bool ChangeOnce(string id, string nation, int amount);
    }

    internal sealed partial class Delivery11
    {
        internal string Id, Player, Target, Rival;
        internal Exchange11 Kind;
        internal long Due;
        internal bool PenaltyApplied;
    }

    internal sealed class RimWorld17ReciprocalDiplomacyService
    {
        private readonly IDiplomacyPort11 port;
        private readonly List<Delivery11> pending;
        private readonly HashSet<string> spent;
        private bool busy;

        internal RimWorld17ReciprocalDiplomacyService(IDiplomacyPort11 owner, List<Delivery11> orders, HashSet<string> used)
        {
            port = owner; pending = orders; spent = used;
        }

        internal static Terms11 Quote(Exchange11 kind, string target)
        {
            int i = Nations11.Index(target);
            if (i < 0) return null;
            switch (kind)
            {
                case Exchange11.Silver: return new Terms11("Silver", "シルバー", 100, 5, 15000);
                case Exchange11.Specialty: return new Terms11("INH_Good_" + Nations11.Goods[i], "特産品", 3, 6, 15000);
                case Exchange11.Food: return new Terms11("Pemmican", "ペミカン", 40, 4, 15000);
                case Exchange11.Medicine: return new Terms11("MedicineIndustrial", "医薬品", 5, 6, 15000);
                case Exchange11.Steel: return new Terms11("Steel", "スチール", 50, 4, 15000);
                case Exchange11.Hosting: return new Terms11("Silver", "会談の開催費（シルバー）", 180, 8, 60000);
                case Exchange11.Tariff: return new Terms11("Silver", "関税の譲歩（シルバー）", 120, 7, 60000);
                case Exchange11.Passage: return new Terms11("Silver", "通行権の譲歩（シルバー）", 120, 7, 60000);
                case Exchange11.Rival: return new Terms11("Silver", "敵対国との関係が6悪化（シルバー）", 80, 8, 60000);
                case Exchange11.Quest: return new Terms11(null, "要請の達成", 0, 12, 0);
                case Exchange11.Defense: return new Terms11(null, "還元群との共同防戦", 0, 4, 0);
                case Exchange11.Asylum: return new Terms11(null, "難民の受け入れ", 0, 10, 0);
                case Exchange11.Prisoner: return new Terms11(null, "捕虜の返還", 0, 8, 0);
                case Exchange11.Wounded: return new Terms11(null, "負傷者の返還", 0, 6, 0);
                default: return null;
            }
        }

        // UI can submit a priced order only. The event owner supplies completion IDs after committing its own effects.
        internal string Send(string player, string nation, Exchange11 kind, string rival, long now, long serial)
        {
            Terms11 q = Quote(kind, nation);
            if (q == null || q.Count <= 0 || serial <= 0) return "対価を指定してください。";
            return Enqueue(player, nation, kind, rival, now, "shipment-" + serial, q);
        }

        internal string Completed(string player, string nation, Exchange11 kind, string receipt, long now)
        {
            Terms11 q = Quote(kind, nation);
            if (q == null || q.Count != 0 || String.IsNullOrWhiteSpace(receipt) || receipt.Length > 128)
                return "履行記録を確認できません。";
            // Returning the same pawn as both a captive and a casualty must never give two awards.
            string group = kind == Exchange11.Prisoner || kind == Exchange11.Wounded ? "return" : kind.ToString();
            return Enqueue(player, nation, kind, null, now, group + "-" + receipt.Trim(), q);
        }

        private string Enqueue(string player, string nation, Exchange11 kind, string rival, long now, string id, Terms11 q)
        {
            if (busy || now < 0 || now > Int64.MaxValue - q.Delay || String.IsNullOrWhiteSpace(player) ||
                nation == player || spent.Contains(id)) return "対象または手続きの重複を確認してください。";
            busy = true;
            try
            {
                if (!port.CanChange(nation, q.Gain)) return "外交関係を確認できないか、友好度が上限です。";
                if (kind == Exchange11.Rival)
                {
                    if (Nations11.Index(rival) < 0 || rival == nation || rival == player ||
                        !port.Enemies(nation, rival) || !port.CanChange(rival, -6)) return "敵対国への影響を確認できません。";
                }
                else if (rival != null) return "協定の相手を確認してください。";
                if (q.Count > 0)
                {
                    int have = port.Available(q.Item);
                    if (have < q.Count) return q.Label + "が不足しています。必要数 " + q.Count + "、利用可能数 " + Math.Max(have, 0) + "。";
                    if (!port.Pay(q.Item, q.Count)) return "本拠地の在庫や予約が変わったため、発送を中止しました。";
                }
                spent.Add(id);
                pending.Add(new Delivery11 { Id = id, Player = player, Target = nation, Rival = rival, Kind = kind, Due = now + q.Delay });
                return null;
            }
            finally { busy = false; }
        }

        internal bool Deliver(Delivery11 row, string player, long now)
        {
            if (busy || row == null || !pending.Contains(row) || String.IsNullOrEmpty(row.Id) ||
                !spent.Contains(row.Id) || row.Player != player || row.Target == player || row.Due < 0 || now < row.Due) return false;
            Terms11 q = Quote(row.Kind, row.Target);
            if (q == null) return false;
            busy = true;
            try
            {
                if (row.Kind == Exchange11.Rival && !row.PenaltyApplied)
                {
                    if (row.Rival == player || row.Rival == row.Target || Nations11.Index(row.Rival) < 0 ||
                        !port.ChangeOnce(row.Id + "-loss", row.Rival, -6)) return false;
                    row.PenaltyApplied = true;
                }
                if (!port.ChangeOnce(row.Id + "-gain", row.Target, q.Gain)) return false;
                pending.Remove(row);
                return true;
            }
            finally { busy = false; }
        }
    }
}
