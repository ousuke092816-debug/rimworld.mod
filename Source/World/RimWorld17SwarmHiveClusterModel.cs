using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;

namespace Inheritance.World
{
    public enum HiveRingTier { CenterBoss = 0, InnerGuard = 1, BarrierRing = 2, OuterPatrol = 3 }

    public sealed class HiveTileNode
    {
        public int Tile;
        public int RingDistance;
        public HiveRingTier Tier;
        public int GarrisonPower;
        public bool Cleared;
        public int ClearedDay = -1;
        public string OriginalBiome = String.Empty;
    }

    public sealed class SwarmHiveClusterModel
    {
        public bool Generated;
        public int CenterTile = -1;
        public bool BossDefeated;
        public int DefeatedDay = -1;
        public int ClusterSeed;
        public List<HiveTileNode> Nodes = new List<HiveTileNode>();

        public int RemainingRingCount(int maxRing)
        {
            int count = 0;
            foreach (HiveTileNode node in Nodes)
                if (!node.Cleared && node.RingDistance >= 1 && node.RingDistance <= maxRing) count++;
            return count;
        }

        public int TotalRemainingSatelliteTiles()
        {
            return RemainingRingCount(3);
        }

        public float BossDamageReductionRatio()
        {
            // Sum thousandths so a full 6/12/18 formation reaches the cap without rounding drift.
            int shield = 0;
            foreach (HiveTileNode node in Nodes)
            {
                if (node.Cleared) continue;
                switch (node.RingDistance)
                {
                    case 1: shield += 45; break;
                    case 2: shield += 20; break;
                    case 3: shield += 8; break;
                }
            }
            return Math.Min(650, shield) / 1000f;
        }

        public int BossReinforcementIntervalTicks()
        {
            // Coastal hives also start at full strength. The center never counts as a satellite.
            int total = 0;
            foreach (HiveTileNode node in Nodes)
                if (node.RingDistance >= 1) total++;
            return total == 0 ? 660 : 660 - (300 * TotalRemainingSatelliteTiles() + total / 2) / total;
        }

        public int RecommendedRaidPoints(HiveRingTier tier)
        {
            switch (tier)
            {
                case HiveRingTier.OuterPatrol: return 900;
                case HiveRingTier.BarrierRing: return 1900;
                case HiveRingTier.InnerGuard: return 3200;
                case HiveRingTier.CenterBoss: return 4500;
                default: throw new ArgumentOutOfRangeException("tier");
            }
        }

        internal HiveTileNode FindNode(int tile)
        {
            foreach (HiveTileNode node in Nodes)
                if (node.Tile == tile) return node;
            return null;
        }

        public bool MarkTileCleared(int tile, int day)
        {
            HiveTileNode target = FindNode(tile);
            if (target == null || target.Cleared || BossDefeated) return false;
            target.Cleared = true;
            target.ClearedDay = day;
            if (target.RingDistance == 0)
            {
                BossDefeated = true;
                DefeatedDay = day;
                foreach (HiveTileNode node in Nodes)
                {
                    if (node.Cleared) continue;
                    node.Cleared = true;
                    node.ClearedDay = day;
                }
            }
            return true;
        }

        public string ToXml()
        {
            XmlDocument doc = new XmlDocument { XmlResolver = null };
            XmlElement root = doc.CreateElement("HiveCluster");
            doc.AppendChild(root);
            root.SetAttribute("generated", XmlConvert.ToString(Generated));
            root.SetAttribute("center", XmlConvert.ToString(CenterTile));
            root.SetAttribute("defeated", XmlConvert.ToString(BossDefeated));
            root.SetAttribute("day", XmlConvert.ToString(DefeatedDay));
            root.SetAttribute("seed", XmlConvert.ToString(ClusterSeed));
            foreach (HiveTileNode node in Nodes)
            {
                XmlElement item = doc.CreateElement("Tile");
                item.SetAttribute("id", XmlConvert.ToString(node.Tile));
                item.SetAttribute("ring", XmlConvert.ToString(node.RingDistance));
                item.SetAttribute("power", XmlConvert.ToString(node.GarrisonPower));
                item.SetAttribute("cleared", XmlConvert.ToString(node.Cleared));
                item.SetAttribute("day", XmlConvert.ToString(node.ClearedDay));
                if (!String.IsNullOrEmpty(node.OriginalBiome))
                    item.SetAttribute("origBiome", node.OriginalBiome);
                root.AppendChild(item);
            }
            return doc.OuterXml;
        }

        public static SwarmHiveClusterModel FromXml(string xml)
        {
            SwarmHiveClusterModel model = new SwarmHiveClusterModel();
            if (String.IsNullOrWhiteSpace(xml)) return model;
            XmlReaderSettings settings = new XmlReaderSettings {
                DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null,
                MaxCharactersInDocument = 32768, IgnoreComments = true, IgnoreWhitespace = true
            };
            XmlDocument doc = new XmlDocument { XmlResolver = null };
            using (StringReader input = new StringReader(xml))
            using (XmlReader reader = XmlReader.Create(input, settings)) doc.Load(reader);
            XmlElement root = doc.DocumentElement;
            if (root == null || root.Name != "HiveCluster" || root.ChildNodes.Count > 37)
                throw new FormatException("Invalid hive cluster.");
            model.Generated = XmlConvert.ToBoolean(root.GetAttribute("generated"));
            model.CenterTile = XmlConvert.ToInt32(root.GetAttribute("center"));
            model.BossDefeated = XmlConvert.ToBoolean(root.GetAttribute("defeated"));
            model.DefeatedDay = XmlConvert.ToInt32(root.GetAttribute("day"));
            model.ClusterSeed = XmlConvert.ToInt32(root.GetAttribute("seed"));
            foreach (XmlNode child in root.ChildNodes)
            {
                XmlElement item = child as XmlElement;
                if (item == null || item.Name != "Tile" || item.HasChildNodes)
                    throw new FormatException("Invalid hive tile.");
                HiveTileNode node = new HiveTileNode();
                node.Tile = XmlConvert.ToInt32(item.GetAttribute("id"));
                node.RingDistance = XmlConvert.ToInt32(item.GetAttribute("ring"));
                node.Tier = (HiveRingTier)node.RingDistance;
                node.GarrisonPower = XmlConvert.ToInt32(item.GetAttribute("power"));
                node.Cleared = XmlConvert.ToBoolean(item.GetAttribute("cleared"));
                node.ClearedDay = XmlConvert.ToInt32(item.GetAttribute("day"));
                node.OriginalBiome = item.GetAttribute("origBiome") ?? String.Empty;
                if (node.Tile < 0 || model.FindNode(node.Tile) != null ||
                    node.RingDistance < 0 || node.RingDistance > 3 ||
                    (node.RingDistance == 0) != (node.Tile == model.CenterTile) ||
                    (model.BossDefeated && !node.Cleared))
                    throw new FormatException("Inconsistent hive tile.");
                model.Nodes.Add(node);
            }
            HiveTileNode center = model.FindNode(model.CenterTile);
            if (model.Generated ? center == null || center.Cleared != model.BossDefeated :
                model.Nodes.Count != 0 || model.BossDefeated)
                throw new FormatException("Inconsistent hive center.");
            return model;
        }
    }
}
