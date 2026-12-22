using System;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Partition = Inheritance.World.RimWorld17SeedTerritoryPartitioner;

namespace Inheritance.World
{
    // Unit edge lengths. Each tile enters the queue at most once per pass.
    internal sealed class NationalRoads
    {
        private readonly WorldGrid grid;
        private readonly Partition.Cell[] cells;
        private readonly Partition.Plan plan;
        private readonly int[] queue, parent, distance;
        private readonly RoadDef stone = DefDatabase<RoadDef>.GetNamed("StoneRoad");
        private readonly RoadDef dirt = DefDatabase<RoadDef>.GetNamed("DirtRoad");
        private int edges, hash = 17;

        internal NationalRoads(WorldGrid grid, Partition.Cell[] cells, Partition.Plan plan)
        {
            this.grid = grid;
            this.cells = cells;
            this.plan = plan;
            queue = new int[cells.Length];
            parent = new int[cells.Length];
            distance = new int[cells.Length];
        }

        private void Search(int nation, bool capitalOnly)
        {
            int count = 0;
            for (int i = 0; i < parent.Length; i++) parent[i] = -1;
            for (int tier = 3; tier >= (capitalOnly ? 3 : 0); tier--)
            {
                int id = plan.City[nation, tier];
                queue[count++] = parent[id] = id;
                distance[id] = 0;
            }
            for (int head = 0; head < count; head++)
            {
                int tile = queue[head];
                foreach (int next in cells[tile].Neighbors)
                {
                    if (parent[next] >= 0 || !cells[next].Land) continue;
                    parent[next] = tile;
                    distance[next] = distance[tile] + 1;
                    queue[count++] = next;
                }
            }
        }

        private int Connect(int tile, RoadDef road)
        {
            if (tile < 0 || parent[tile] < 0) return 0;
            while (parent[tile] != tile)
            {
                int next = parent[tile];
                grid.OverlayRoad(new PlanetTile(tile, 0), new PlanetTile(next, 0), road);
                hash = unchecked(((hash * 31 + tile) * 31 + next) * 31 + (road == stone ? 1 : 0));
                edges++;
                tile = next;
            }
            return 1;
        }

        internal void Build()
        {
            var adjacent = new bool[6, 6];
            for (int i = 0; i < cells.Length; i++)
            {
                int a = plan.Owner[i];
                if (a < 0) continue;
                foreach (int j in cells[i].Neighbors)
                    if (plan.Owner[j] > a) adjacent[a, plan.Owner[j]] = true;
            }
            int major = 0, local = 0, trade = 0, borders = 0;
            for (int n = 0; n < 6; n++)
            {
                Search(n, true);
                for (int t = 0; t < 3; t++) major += Connect(plan.City[n,t], stone);
                Search(n, false);
                for (int k = 0; k < plan.RegionalCount; k++) local += Connect(plan.Local[n,k], dirt);
                for (int other = n + 1; other < 6; other++)
                {
                    if (!adjacent[n,other]) continue;
                    borders++;
                    int best = -1;
                    for (int t = 3; t >= 0; t--)
                    {
                        int id = plan.City[other,t];
                        if (parent[id] >= 0 && (best < 0 || distance[id] < distance[best])) best = id;
                    }
                    trade += Connect(best, stone);
                }
            }
            Log.Message("[Inheritance-Roads] major=" + major + " local=" + local + " trade=" + trade +
                "/" + borders + " steps=" + edges + " hash=" + hash);
        }
    }
}
