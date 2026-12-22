using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;

namespace Inheritance.World
{
    public enum NationalHeroStatus { InNation, AlliedVisit, Recruited, DuelActive, Defeated }
    public enum BountyKind { BanditHunt, HiveSweep, CulturalDelivery, WarSupply, AncientVault }
    public enum BountyStatus { Available, Accepted, Completed, Expired }
    public enum NationalDoctrineKind { None, FrontierCommerce, IronBastion, ArchivalAcademy, SixNationHarmony }

    public sealed class NationalHeroRecord
    {
        public readonly string CultureId, NameJa, NameEn, Gender, XenotypeDefName, WeaponDefName,
            ArmorDefName, HelmDefName, HeirloomDefName, MaterialDefName, AlternateWeaponDefName;
        public NationalHeroStatus Status;
        public int CooldownUntilDay, DefeatedCount, VisitEndTick;
        public string PawnThingId = String.Empty;

        internal NationalHeroRecord(string nation, string ja, string en, string gender,
            string weapon, string alternate, string material)
        {
            CultureId = nation.ToLowerInvariant();
            NameJa = ja;
            NameEn = en;
            Gender = gender;
            XenotypeDefName = "INH_Xeno_" + nation;
            WeaponDefName = weapon;
            AlternateWeaponDefName = alternate;
            ArmorDefName = "INH_AppApexArmor_" + nation;
            HelmDefName = "INH_AppApexHelm_" + nation;
            HeirloomDefName = "INH_Heirloom_" + nation + "_01";
            MaterialDefName = "INH_Mat_" + nation + material;
        }

        public string Name(bool ja) { return ja ? NameJa : NameEn; }
    }

    public sealed class BountyContractRecord
    {
        public int Id, RequestedCount, RewardSilver, RewardGoodwill, ExpiryDay;
        public BountyKind Kind;
        public string IssuerCultureId, TitleJa, TitleEn, DescJa, DescEn;
        public string RequestedDefName = String.Empty;
        public int TargetTile = -1;
        public BountyStatus Status;

        // Evidence belongs to this acceptance, even if the game is saved during a raid.
        public int HiveRemaining, ArrivalTick, HomeMapId = -1;
        public string WarlordThingId = String.Empty;
        public readonly List<string> RaiderIds = new List<string>();
        public bool Engaged { get { return !String.IsNullOrEmpty(WarlordThingId) || RaiderIds.Count != 0; } }
        public bool Cleared;

        public int Silver(bool harmony) { return RewardSilver + (harmony ? RewardSilver / 4 : 0); }
        public int Goodwill(bool harmony) { return RewardGoodwill + (harmony ? 5 : 0); }
        public int SupplyPrice { get { return RequestedCount * 2; } }
        public bool Active { get { return Status == BountyStatus.Available || Status == BountyStatus.Accepted; } }
    }

    public sealed class HeroBountyDoctrineModel
    {
        public const int BoardInterval = 5, BoardLimit = 6, SwitchInterval = 10;
        public NationalDoctrineKind ActiveDoctrine;
        public int LastDoctrineSwitchDay = -1, NextContractId = 1, LastBoardRefreshDay = -1;
        public readonly List<BountyContractRecord> Contracts = new List<BountyContractRecord>();
        public readonly List<NationalHeroRecord> Heroes = new List<NationalHeroRecord> {
            new NationalHeroRecord("Starmound", "碑守のアルヴァス", "Alvas, Keepwarden of the Starmound", "Male",
                "INH_WepT3_StarmoundRelicCannon", "INH_WepT3_StarmoundLauncher", "Core"),
            new NationalHeroRecord("Irontree", "翠脈のセリナ", "Selina of the Verdant Vein", "Female",
                "INH_WepT3_IrontreeBioRifle", "INH_WepT3_IrontreePulseBow", "Heartwood"),
            new NationalHeroRecord("Forge", "熾鉄のガルド", "Gald of the Ember Anvil", "Male",
                "INH_WepT3_ForgePlasmaCannon", "INH_WepT3_ForgePlasmaMG", "AlloyCore"),
            new NationalHeroRecord("Whitecrown", "雪冠のイゾルデ", "Isolde of the Frost Crown", "Female",
                "INH_WepT3_WhitecrownCryoLance", "INH_WepT3_WhitecrownRailRifle", "Ivory"),
            new NationalHeroRecord("Tidering", "蒼濤のカイエン", "Kaien of the Azure Tide", "Male",
                "INH_WepT3_TideringHydroBeam", "INH_WepT3_TideringHydroCannon", "Pearl"),
            new NationalHeroRecord("Skymark", "天測のルミナ", "Lumina, Astrolabe Sovereign", "Female",
                "INH_WepT3_SkymarkBeamRifle", null, "Gyro")
        };

        public NationalHeroRecord Hero(string cultureId)
        {
            foreach (NationalHeroRecord h in Heroes)
                if (String.Equals(h.CultureId, cultureId, StringComparison.OrdinalIgnoreCase)) return h;
            return null;
        }

        public BountyContractRecord Contract(int id)
        {
            foreach (BountyContractRecord b in Contracts) if (b.Id == id) return b;
            return null;
        }

        public int SwitchDaysLeft(int day)
        {
            return LastDoctrineSwitchDay < 0 ? 0 : Math.Max(0, LastDoctrineSwitchDay + SwitchInterval - day);
        }

        public bool TrySwitch(NationalDoctrineKind kind, int day)
        {
            if (kind <= NationalDoctrineKind.None || kind > NationalDoctrineKind.SixNationHarmony ||
                kind == ActiveDoctrine || SwitchDaysLeft(day) > 0) return false;
            ActiveDoctrine = kind;
            LastDoctrineSwitchDay = day;
            return true;
        }

        public void Expire(int day)
        {
            foreach (BountyContractRecord b in Contracts)
                if (b.Active && day >= b.ExpiryDay) b.Status = BountyStatus.Expired;
        }

        public bool RefreshDue(int day)
        {
            return LastBoardRefreshDay < 0 || day >= LastBoardRefreshDay + BoardInterval;
        }

        public void RefreshBoard(int day, List<NationalHeroRecord> issuers, bool bandits, int hiveTile, bool vault)
        {
            Expire(day);
            if (!RefreshDue(day) || issuers.Count == 0) return;
            Contracts.RemoveAll(delegate(BountyContractRecord b) { return b.Status != BountyStatus.Accepted; });
            LastBoardRefreshDay = day;
            int cycle = day / BoardInterval;
            // Never issue competing claims on one boss, hive clear or vault.
            for (int i = 0; i < 5 && Contracts.Count < BoardLimit; i++)
            {
                BountyKind kind = (BountyKind)((cycle + i) % 5);
                if ((kind == BountyKind.HiveSweep && hiveTile < 0) ||
                    (kind == BountyKind.AncientVault && !vault) || (kind == BountyKind.BanditHunt && !bandits) ||
                    Contracts.Exists(delegate(BountyContractRecord b) { return b.Kind == kind; })) continue;
                Issue(issuers[(cycle + Contracts.Count) % issuers.Count], kind, hiveTile, day);
            }
            while (Contracts.Count < BoardLimit)
            {
                int balance = 0;
                foreach (BountyContractRecord b in Contracts)
                {
                    if (b.Kind == BountyKind.CulturalDelivery) balance++;
                    if (b.Kind == BountyKind.WarSupply) balance--;
                }
                bool goods = balance < 0 || (balance == 0 && cycle % 2 == 0);
                Issue(issuers[(cycle + Contracts.Count) % issuers.Count],
                    goods ? BountyKind.CulturalDelivery : BountyKind.WarSupply, hiveTile, day);
            }
        }

        private void Issue(NationalHeroRecord nation, BountyKind kind, int hiveTile, int day)
        {
            BountyContractRecord b = new BountyContractRecord {
                Id = NextContractId++, Kind = kind, IssuerCultureId = nation.CultureId, ExpiryDay = day + BoardInterval
            };
            switch (kind)
            {
                case BountyKind.BanditHunt:
                    b.TitleJa = "混成山賊の首領討伐";
                    b.TitleEn = "Hunt the bandit warlord";
                    b.DescJa = "首領を倒す。今すぐ誘い出すか、受注から1日後に本拠地で迎撃する。";
                    b.DescEn = "Defeat the warlord. Lure the squad now or defend your home in one day.";
                    b.RewardSilver = 900;
                    b.RewardGoodwill = 12;
                    break;
                case BountyKind.HiveSweep:
                    b.TitleJa = "還元群の巣域掃討";
                    b.TitleEn = "Clear the hive perimeter";
                    b.DescJa = "受注後に大巣域の任意の1タイルを掃討する。";
                    b.DescEn = "Clear any one tile of the hive cluster after accepting.";
                    b.TargetTile = hiveTile;
                    b.RewardSilver = 800;
                    b.RewardGoodwill = 10;
                    break;
                case BountyKind.AncientVault:
                    b.TitleJa = "古代の継承庫";
                    b.TitleEn = "Ancient inheritance vault";
                    b.DescJa = "キャラバンを派遣し、指定された継承庫の宝箱を1つ開封する。";
                    b.DescEn = "Send a caravan and unseal one treasure cache in the designated vault.";
                    b.RewardSilver = 1200;
                    b.RewardGoodwill = 15;
                    break;
                case BountyKind.CulturalDelivery:
                    b.TitleJa = "特産素材の調達";
                    b.TitleEn = "Cultural materials";
                    b.DescJa = "本拠地から特産素材を納品する。";
                    b.DescEn = "Deliver cultural materials from your home.";
                    b.RequestedDefName = nation.MaterialDefName;
                    b.RequestedCount = 3 + b.Id % 3;
                    b.RewardSilver = b.RequestedCount * 160;
                    b.RewardGoodwill = 8;
                    break;
                case BountyKind.WarSupply:
                    b.TitleJa = "前線への軍需物資";
                    b.TitleEn = "Supply the front";
                    b.DescJa = "本拠地から鋼鉄または代金を送る。";
                    b.DescEn = "Send steel or its silver equivalent from home.";
                    b.RequestedDefName = "Steel";
                    b.RequestedCount = 100 + (b.Id % 3) * 25;
                    b.RewardSilver = b.SupplyPrice + 100;
                    b.RewardGoodwill = 6;
                    break;
            }
            Contracts.Add(b);
        }

        private static void Put(XmlElement e, string key, object value)
        {
            e.SetAttribute(key, Convert.ToString(value, CultureInfo.InvariantCulture));
        }

        public string SaveToXml()
        {
            XmlDocument doc = new XmlDocument { XmlResolver = null };
            XmlElement root = doc.CreateElement("HeroBountyDoctrine");
            doc.AppendChild(root);
            Put(root, "doctrine", ActiveDoctrine);
            Put(root, "switched", LastDoctrineSwitchDay);
            Put(root, "next", NextContractId);
            Put(root, "refreshed", LastBoardRefreshDay);
            foreach (NationalHeroRecord h in Heroes)
            {
                XmlElement e = doc.CreateElement("Hero");
                root.AppendChild(e);
                Put(e, "culture", h.CultureId);
                Put(e, "status", h.Status);
                Put(e, "cooldown", h.CooldownUntilDay);
                Put(e, "defeats", h.DefeatedCount);
                Put(e, "pawn", h.PawnThingId);
                Put(e, "visitEnd", h.VisitEndTick);
            }
            foreach (BountyContractRecord b in Contracts)
            {
                XmlElement e = doc.CreateElement("Contract");
                root.AppendChild(e);
                Put(e, "id", b.Id);
                Put(e, "kind", b.Kind);
                Put(e, "issuer", b.IssuerCultureId);
                Put(e, "titleJa", b.TitleJa);
                Put(e, "titleEn", b.TitleEn);
                Put(e, "descJa", b.DescJa);
                Put(e, "descEn", b.DescEn);
                Put(e, "item", b.RequestedDefName);
                Put(e, "count", b.RequestedCount);
                Put(e, "silver", b.RewardSilver);
                Put(e, "goodwill", b.RewardGoodwill);
                Put(e, "tile", b.TargetTile);
                Put(e, "status", b.Status);
                Put(e, "expiry", b.ExpiryDay);
                Put(e, "remaining", b.HiveRemaining);
                Put(e, "arrival", b.ArrivalTick);
                Put(e, "home", b.HomeMapId);
                Put(e, "warlord", b.WarlordThingId);
                foreach (string id in b.RaiderIds)
                {
                    XmlElement raider = doc.CreateElement("Raider");
                    e.AppendChild(raider);
                    Put(raider, "pawn", id);
                }
                Put(e, "cleared", b.Cleared);
            }
            return doc.OuterXml;
        }

        private static int Number(XmlElement e, string key, int fallback = 0)
        {
            int n;
            return Int32.TryParse(e.GetAttribute(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? n : fallback;
        }

        private static T Choice<T>(XmlElement e, string key, T fallback) where T : struct
        {
            T result;
            return Enum.TryParse<T>(e.GetAttribute(key), out result) && Enum.IsDefined(typeof(T), result) ? result : fallback;
        }

        public static HeroBountyDoctrineModel LoadFromXml(string xml)
        {
            HeroBountyDoctrineModel m = new HeroBountyDoctrineModel();
            if (String.IsNullOrWhiteSpace(xml)) return m;
            XmlReaderSettings settings = new XmlReaderSettings {
                DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 262144
            };
            XmlDocument doc = new XmlDocument { XmlResolver = null };
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "HeroBountyDoctrine") throw new XmlException("Invalid hero board root.");
            m.ActiveDoctrine = Choice(root, "doctrine", NationalDoctrineKind.None);
            m.LastDoctrineSwitchDay = Number(root, "switched", -1);
            m.NextContractId = Math.Max(1, Number(root, "next", 1));
            m.LastBoardRefreshDay = Number(root, "refreshed", -1);
            foreach (XmlNode node in root.ChildNodes)
            {
                XmlElement e = node as XmlElement;
                if (e == null) continue;
                if (e.Name == "Hero")
                {
                    NationalHeroRecord h = m.Hero(e.GetAttribute("culture"));
                    if (h == null) continue;
                    h.Status = Choice(e, "status", NationalHeroStatus.InNation);
                    h.CooldownUntilDay = Number(e, "cooldown");
                    h.DefeatedCount = Number(e, "defeats");
                    h.PawnThingId = e.GetAttribute("pawn");
                    h.VisitEndTick = Number(e, "visitEnd");
                }
                else if (e.Name == "Contract" && m.Contracts.Count < BoardLimit)
                {
                    BountyContractRecord b = new BountyContractRecord {
                        Id = Number(e, "id"), Kind = Choice(e, "kind", (BountyKind)(-1)),
                        IssuerCultureId = e.GetAttribute("issuer"), Status = Choice(e, "status", BountyStatus.Expired),
                        TitleJa = e.GetAttribute("titleJa"), TitleEn = e.GetAttribute("titleEn"),
                        DescJa = e.GetAttribute("descJa"), DescEn = e.GetAttribute("descEn"),
                        RequestedDefName = e.GetAttribute("item"), RequestedCount = Number(e, "count"),
                        RewardSilver = Number(e, "silver"), RewardGoodwill = Number(e, "goodwill"),
                        TargetTile = Number(e, "tile", -1), ExpiryDay = Number(e, "expiry"),
                        HiveRemaining = Number(e, "remaining"), ArrivalTick = Number(e, "arrival"),
                        HomeMapId = Number(e, "home", -1), WarlordThingId = e.GetAttribute("warlord"),
                        Cleared = e.GetAttribute("cleared") == Boolean.TrueString
                    };
                    if (b.Id <= 0 || b.Id == Int32.MaxValue || m.Contract(b.Id) != null || (int)b.Kind < 0 ||
                        m.Hero(b.IssuerCultureId) == null || b.RewardSilver <= 0 || b.RewardSilver > 100000 ||
                        b.RequestedCount < 0 || b.RequestedCount > 100000) continue;
                    if (b.Kind == BountyKind.BanditHunt)
                        foreach (XmlNode child in e.ChildNodes)
                        {
                            XmlElement raider = child as XmlElement;
                            if (raider == null || raider.Name != "Raider") continue;
                            string id = raider.GetAttribute("pawn");
                            if (!String.IsNullOrEmpty(id)) b.RaiderIds.Add(id);
                        }
                    m.Contracts.Add(b);
                    m.NextContractId = Math.Max(m.NextContractId, b.Id + 1);
                }
            }
            return m;
        }
    }
}
