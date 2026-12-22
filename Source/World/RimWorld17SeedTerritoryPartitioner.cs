using System;
using System.Collections.Generic;

namespace Inheritance.World
{
    // IDs are dense surface tile indices. Edges include water for physical city spacing.
    public static class RimWorld17SeedTerritoryPartitioner
    {
        public const int MinimumSteps = 3;

        public struct Cell
        {
            public int[] Neighbors;
            public bool Land, Reserved, Cold, Mountain, Forest, Dry, Hills;
            public bool Temperate, Plateau, Flat, Coast, Warm, Grass;
            public double X, Y, Z;
        }

        public sealed class Plan
        {
            public readonly int[] Owner; // -1 outside, otherwise WorldPlanner.Cultures index
            public readonly int[,] City = new int[6, 4]; // tier minus one, capital at 3
            public readonly int[,] Local;
            public readonly int RegionalCount;
            public readonly int LandCount;
            public int Claimed { get; internal set; }

            internal Plan(int size, int land, int target)
            {
                Local = new int[6, target - 4];
                RegionalCount = (int)Math.Round(target * 0.24);
                Owner = new int[size];
                for (int i = 0; i < size; i++) Owner[i] = -1;
                LandCount = land;
            }
        }

        public static int Affinity(int nation, Cell t)
        {
            switch (nation)
            {
                case 0: return (t.Cold ? 6 : 0) + (t.Mountain ? 4 : 0);
                case 1: return t.Forest ? 10 : 0;
                case 2: return (t.Dry ? 6 : 0) + (t.Hills ? 4 : 0);
                case 3: return (t.Temperate ? 5 : 0) + (t.Plateau ? 3 : 0) + (t.Flat ? 2 : 0);
                case 4: return (t.Coast ? 7 : 0) + (t.Warm ? 3 : 0);
                case 5: return (t.Grass ? 6 : 0) + (t.Plateau ? 3 : 0) + (t.Flat ? 1 : 0);
                default: throw new ArgumentOutOfRangeException("nation");
            }
        }

        private static uint Mix(uint seed, int id, int index)
        {
            unchecked
            {
                uint h = seed ^ (uint)id * 2654435761u ^ (uint)index * 2246822519u;
                h = (h ^ (h >> 16)) * 2246822519u;
                h = (h ^ (h >> 13)) * 3266489917u;
                return h ^ (h >> 16);
            }
        }

        private sealed class Island
        {
            internal readonly List<int> Tiles = new List<int>();
            internal int Free;
        }

        private static List<Island> Components(Cell[] map, out int land)
        {
            land = 0;
            bool[] seen = new bool[map.Length];
            List<Island> result = new List<Island>();
            for (int i = 0; i < map.Length; i++)
            {
                if (!map[i].Land || seen[i]) continue;
                Island part = new Island();
                part.Tiles.Add(i);
                seen[i] = true;
                for (int k = 0; k < part.Tiles.Count; k++)
                {
                    int at = part.Tiles[k];
                    if (!map[at].Reserved) part.Free++;
                    foreach (int j in map[at].Neighbors)
                    {
                        if (!map[j].Land || seen[j]) continue;
                        seen[j] = true;
                        part.Tiles.Add(j);
                    }
                }
                land += part.Tiles.Count;
                if (part.Free >= 4) result.Add(part);
            }
            result.Sort(delegate(Island a, Island b) {
                int d = b.Tiles.Count.CompareTo(a.Tiles.Count);
                return d != 0 ? d : a.Tiles[0].CompareTo(b.Tiles[0]);
            });
            return result;
        }

        public static int TargetSites(float coverage)
        {
            return (int)Math.Max(10, Math.Min(120, Math.Round(50 * (coverage / 0.50f))));
        }

        public static Plan Partition(Cell[] map, string seed, float coverage = 0.30f)
        {
            if (map == null || String.IsNullOrEmpty(seed)) throw new ArgumentException("Missing map or seed");
            uint salt = 2166136261u;
            foreach (char c in seed) salt = unchecked((salt ^ c) * 16777619u);
            int land;
            List<Island> parts = Components(map, out land);
            if (land < 24 || parts.Count == 0) throw new InvalidOperationException("Insufficient habitable land");
            // Cover large disconnected continents first. No nation can span two islands.
            int included = 0, area = 0;
            while (included < Math.Min(parts.Count, 6) && area * 100 < land * 94 &&
                (included == 0 || parts[included].Tiles.Count * 8 >= land))
                area += parts[included++].Tiles.Count;
            for (int count = included; count > 0; count--)
            {
                int[] quota = new int[count];
                for (int i = 0; i < count; i++) quota[i] = 1;
                for (int k = count; k < 6; k++)
                {
                    int largest = -1;
                    for (int i = 0; i < count; i++)
                    {
                        if (parts[i].Free < 4 * (quota[i] + 1)) continue;
                        if (largest < 0 || parts[i].Tiles.Count * (quota[largest] + 1) >
                            parts[largest].Tiles.Count * (quota[i] + 1)) largest = i;
                    }
                    if (largest < 0) break;
                    quota[largest]++;
                }
                for (int attempt = 0; attempt < 8; attempt++)
                {
                    uint key = Mix(salt, count, attempt);
                    int[] roots = Seeds(map, parts, quota, key, attempt);
                    if (roots == null) continue;
                    Plan p = Grow(map, roots, land, key, TargetSites(coverage));
                    if (!PlaceCities(map, p, key)) continue;
                    Validate(map, p);
                    PlaceLocal(map, p, key);
                    return p;
                }
            }
            throw new InvalidOperationException("No connected six-nation layout with 24 spaced sites");
        }

        private static int[] Seeds(Cell[] map, List<Island> parts, int[] quota, uint key, int attempt)
        {
            int[] roots = new int[6];
            int[] nearest = new int[map.Length];
            for (int i = 0; i < nearest.Length; i++) nearest[i] = Int32.MaxValue;
            int n = 0;
            Queue<int> queue = new Queue<int>();
            for (int c = 0; c < quota.Length; c++)
            {
                List<int> tiles = parts[c].Tiles;
                for (int k = 0; k < quota[c]; k++)
                {
                    int nation = (n++ + attempt) % 6;
                    int span = 1;
                    if (k != 0)
                        foreach (int i in tiles) if (!map[i].Reserved) span = Math.Max(span, nearest[i]);
                    int best = -1;
                    double high = -1;
                    foreach (int i in tiles)
                    {
                        if (map[i].Reserved || nearest[i] == 0) continue;
                        double spread = k == 0 ? 0 : (double)nearest[i] / span;
                        if (k > 0 && spread < 0.55) continue;
                        int degree = 0;
                        foreach (int j in map[i].Neighbors) if (map[j].Land) degree++;
                        double score = spread * (attempt < 4 ? 14 : 35) + Affinity(nation, map[i])
                            + degree * 0.55 + (Mix(key, i, nation) & 1023) / 1024.0;
                        if (score > high || (score == high && i < best)) { high = score; best = i; }
                    }
                    if (best < 0) return null;
                    roots[nation] = best;
                    nearest[best] = 0;
                    queue.Enqueue(best);
                    while (queue.Count > 0)
                    {
                        int i = queue.Dequeue();
                        foreach (int j in map[i].Neighbors)
                        {
                            if (!map[j].Land || nearest[j] <= nearest[i] + 1) continue;
                            nearest[j] = nearest[i] + 1;
                            queue.Enqueue(j);
                        }
                    }
                }
            }
            return n == 6 ? roots : null;
        }

        private struct Edge : IComparable<Edge>
        {
            internal int Cost, Nation, Tile, Parent;
            internal uint Tie;
            public int CompareTo(Edge other)
            {
                int d = Cost.CompareTo(other.Cost);
                if (d == 0) d = Tie.CompareTo(other.Tie);
                if (d == 0) d = Tile.CompareTo(other.Tile);
                if (d == 0) d = Nation.CompareTo(other.Nation);
                return d == 0 ? Parent.CompareTo(other.Parent) : d;
            }
        }

        // The frontier needs only insert / pop-min. A contiguous heap avoids
        // allocating a tree node for each of the surface's competing edges.
        private sealed class Frontier
        {
            private Edge[] items = new Edge[256];
            internal int Count { get; private set; }

            internal void Add(Edge value)
            {
                if (Count == items.Length) Array.Resize(ref items, Count * 2);
                int i = Count++;
                while (i > 0)
                {
                    int parent = (i - 1) / 2;
                    if (items[parent].CompareTo(value) <= 0) break;
                    items[i] = items[parent];
                    i = parent;
                }
                items[i] = value;
            }

            internal Edge Pop()
            {
                Edge min = items[0], last = items[--Count];
                int i = 0;
                while (2 * i + 1 < Count)
                {
                    int child = 2 * i + 1;
                    if (child + 1 < Count && items[child + 1].CompareTo(items[child]) < 0) child++;
                    if (last.CompareTo(items[child]) <= 0) break;
                    items[i] = items[child];
                    i = child;
                }
                items[i] = last;
                return min;
            }
        }

        // Only expand from finalized tiles. A competing front cannot cut a parent link.
        private static Plan Grow(Cell[] map, int[] roots, int land, uint key, int target)
        {
            Plan p = new Plan(map.Length, land, target);
            int[] size = new int[6];
            Frontier[] fronts = new Frontier[6];
            for (int n = 0; n < 6; n++)
            {
                fronts[n] = new Frontier();
                fronts[n].Add(new Edge { Tile = roots[n], Nation = n, Parent = -1 });
            }
            while (p.Claimed * 100 < land * 95)
            {
                int n = -1;
                for (int k = 0; k < 6; k++)
                    if (fronts[k].Count > 0 && (n < 0 || size[k] < size[n])) n = k;
                if (n < 0) break;
                Edge e = fronts[n].Pop();
                int i = e.Tile;
                if (p.Owner[i] >= 0) continue;
                p.Owner[i] = n;
                size[n]++;
                p.Claimed++;
                foreach (int j in map[i].Neighbors)
                {
                    if (!map[j].Land || p.Owner[j] >= 0) continue;
                    fronts[n].Add(new Edge { Tile = j, Parent = i, Nation = n, Tie = Mix(key, j, n),
                        Cost = e.Cost + 20 - Affinity(n, map[j]) + (map[j].Mountain ? 2 : 0) });
                }
            }
            Balance(map, p.Owner, size, p.Claimed);
            return p;
        }

        // A tile can be removed iff all of its same-owner neighbours can still
        // reach one another. A search hitting the work limit refuses the move.
        private static bool CanYield(Cell[] map, int[] owner, int tile, int[] seen, int stamp, int[] queue)
        {
            int n = owner[tile], end = 0, remaining = 0;
            seen[tile] = stamp;
            foreach (int j in map[tile].Neighbors)
                if (owner[j] == n)
                {
                    if (end == 0) { queue[end++] = j; seen[j] = stamp; }
                    else { seen[j] = -stamp; remaining++; }
                }
            for (int k = 0; k < end && remaining > 0; k++)
                foreach (int j in map[queue[k]].Neighbors)
                {
                    if (owner[j] != n || seen[j] == stamp) continue;
                    if (seen[j] == -stamp && --remaining == 0) return true;
                    if (end == queue.Length) return false;
                    queue[end++] = j;
                    seen[j] = stamp;
                }
            return remaining == 0;
        }

        private static void Balance(Cell[] map, int[] owner, int[] size, int total)
        {
            var border = new List<int>();
            var listed = new bool[map.Length];
            var seen = new int[map.Length];
            int[] queue = new int[512];
            int stamp = 0;
            for (int i = 0; i < map.Length; i++)
                if (owner[i] >= 0)
                    foreach (int j in map[i].Neighbors)
                        if (owner[j] >= 0 && owner[j] != owner[i])
                        { border.Add(i); listed[i] = true; break; }

            // A sequence of downhill transfers lets an intermediate neighbour
            // relay area to a smaller landlocked country. Each lowers sum(size²).
            for (int pass = 0; pass < 512; pass++)
            {
                int moved = 0, min = Int32.MaxValue, max = 0;
                foreach (int s in size) { min = Math.Min(min, s); max = Math.Max(max, s); }
                if (min * 6 >= total * 0.96 && max * 6 <= total * 1.04) break;
                for (int k = border.Count - 1; k >= 0; k--)
                {
                    int i = border[k], a = owner[i], b = -1;
                    int own = 0, shared = 0;
                    foreach (int j in map[i].Neighbors)
                    {
                        int other = owner[j];
                        if (other == a) own++;
                        else if (other >= 0 && (b < 0 || size[other] < size[b])) b = other;
                    }
                    if (b < 0)
                    {
                        listed[i] = false;
                        border[k] = border[border.Count - 1];
                        border.RemoveAt(border.Count - 1);
                        continue;
                    }
                    if (size[a] - size[b] <= Math.Max(2, total / 1200)) continue;
                    foreach (int j in map[i].Neighbors) if (owner[j] == b) shared++;
                    // Prefer straightening concave borders over moving a flat front.
                    if (shared < own && pass % 4 != 3 && shared < 2) continue;
                    if (!CanYield(map, owner, i, seen, ++stamp, queue)) continue;
                    owner[i] = b;
                    size[a]--;
                    size[b]++;
                    moved++;
                    foreach (int j in map[i].Neighbors)
                        if (!listed[j] && owner[j] >= 0) { listed[j] = true; border.Add(j); }
                }
                if (moved == 0 && pass % 4 == 3) break;
            }
        }

        private static double Distance2(Cell t, double x, double y, double z)
        {
            double a = t.X - x, b = t.Y - y, c = t.Z - z;
            return a * a + b * b + c * c;
        }

        private static void MarkNear(Cell[] map, bool[] blocked, int city)
        {
            blocked[city] = true;
            foreach (int j in map[city].Neighbors)
            {
                blocked[j] = true;
                foreach (int k in map[j].Neighbors) blocked[k] = true;
            }
        }

        private static bool PlaceCities(Cell[] map, Plan p, uint key)
        {
            bool[] blocked = new bool[map.Length];
            List<int>[] districts = new List<int>[6];
            int[] order = { 0, 1, 2, 3, 4, 5 };
            for (int n = 0; n < 6; n++) districts[n] = new List<int>();
            for (int i = 0; i < map.Length; i++)
                if (p.Owner[i] >= 0) districts[p.Owner[i]].Add(i);
            Array.Sort(order, delegate(int a, int b) {
                int d = districts[a].Count.CompareTo(districts[b].Count);
                return d != 0 ? d : a.CompareTo(b);
            });
            foreach (int n in order)
            {
                List<int> tiles = districts[n];
                if (tiles.Count < 4) return false;
                double x = 0, y = 0, z = 0;
                foreach (int i in tiles) { x += map[i].X; y += map[i].Y; z += map[i].Z; }
                x /= tiles.Count;
                y /= tiles.Count;
                z /= tiles.Count;
                double moment = 0;
                foreach (int i in tiles) moment += Distance2(map[i], x, y, z);
                double ideal = moment / tiles.Count;
                for (int tier = 3; tier >= 0; tier--)
                {
                    int best = -1;
                    double low = Double.PositiveInfinity;
                    foreach (int i in tiles)
                    {
                        if (blocked[i] || map[i].Reserved) continue;
                        double d = Distance2(map[i], x, y, z);
                        double cost = d;
                        if (tier < 3)
                        {
                            double gap = Double.PositiveInfinity;
                            for (int k = tier + 1; k < 4; k++)
                            {
                                Cell other = map[p.City[n, k]];
                                gap = Math.Min(gap, Distance2(map[i], other.X, other.Y, other.Z));
                            }
                            cost = Math.Abs(d - ideal * 0.65) - 0.6 * Math.Min(ideal, gap)
                                - 0.012 * ideal * Affinity(n, map[i]);
                        }
                        if (cost < low || (cost == low && Mix(key, i, tier) < Mix(key, best, tier)))
                        { best = i; low = cost; }
                    }
                    if (best < 0) return false;
                    p.City[n, tier] = best;
                    MarkNear(map, blocked, best);
                }
            }
            return true;
        }

        // Incremental multi-source distance field. A new site only visits cells
        // whose previous nearest site is farther away. Include borders and water
        // in the spacing metric so straits cannot hide adjacent settlements.
        private static void UpdateDistance(Cell[] map, int[] distance, Queue<int> queue, int tile)
        {
            distance[tile] = 0;
            queue.Enqueue(tile);
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                if (map[i].Neighbors == null) continue;
                foreach (int j in map[i].Neighbors)
                {
                    if (distance[j] <= distance[i] + 1) continue;
                    distance[j] = distance[i] + 1;
                    queue.Enqueue(j);
                }
            }
        }

        private static void PlaceLocal(Cell[] map, Plan p, uint key)
        {
            List<int>[] candidates = new List<int>[6];
            int[] distance = new int[map.Length];
            var queue = new Queue<int>();
            for (int n = 0; n < 6; n++) candidates[n] = new List<int>();
            for (int i = 0; i < map.Length; i++)
            {
                distance[i] = Int32.MaxValue;
                if (p.Owner[i] >= 0 && !map[i].Reserved) candidates[p.Owner[i]].Add(i);
            }
            foreach (int tile in p.City) UpdateDistance(map, distance, queue, tile);
            // Retain the regional exclusion radius even for later frontier sites.
            var exclusion = new bool[map.Length];
            foreach (int tile in p.City) MarkNear(map, exclusion, tile);
            for (int slot = 0; slot < p.Local.GetLength(1); slot++)
            for (int n = 0; n < 6; n++)
            {
                p.Local[n, slot] = -1;
                int best = -1;
                double high = -1;
                foreach (int i in candidates[n])
                {
                    if (exclusion[i] || distance[i] < (slot < p.RegionalCount ? 3 : 2)) continue;
                    // Affinity contributes at most 1, deterministic jitter < 0.5.
                    if (distance[i] + 1.5 <= high) continue;
                    double score = distance[i] + 0.1 * Affinity(n, map[i]) + (Mix(key, i, slot) % 1000) * 0.0005;
                    if (score > high) { best = i; high = score; }
                }
                if (best < 0) continue;
                p.Local[n, slot] = best;
                if (slot < p.RegionalCount) MarkNear(map, exclusion, best);
                UpdateDistance(map, distance, queue, best);
            }
        }

        public static void Validate(Cell[] map, Plan p)
        {
            bool[] visited = new bool[map.Length], blocked = new bool[map.Length];
            Queue<int> queue = new Queue<int>();
            int reached = 0, land = 0;
            for (int n = 0; n < 6; n++)
            {
                int root = p.City[n, 3];
                if (root < 0 || root >= map.Length || p.Owner[root] != n)
                    throw new InvalidOperationException("Capital outside territory");
                queue.Enqueue(root);
                visited[root] = true;
                while (queue.Count != 0)
                {
                    int i = queue.Dequeue();
                    reached++;
                    foreach (int j in map[i].Neighbors)
                    {
                        if (visited[j] || p.Owner[j] != n) continue;
                        queue.Enqueue(j);
                        visited[j] = true;
                    }
                }
                for (int k = 3; k >= 0; k--)
                {
                    int i = p.City[n, k];
                    if (i < 0 || i >= map.Length || p.Owner[i] != n || !visited[i] || map[i].Reserved || blocked[i])
                        throw new InvalidOperationException("Unreachable, occupied or overlapping city");
                    MarkNear(map, blocked, i);
                }
            }
            for (int i = 0; i < map.Length; i++)
            {
                if (map[i].Land) land++;
                if (p.Owner[i] != -1 && (!map[i].Land || !visited[i]))
                    throw new InvalidOperationException("Invalid territory or exclave");
            }
            if (reached != p.Claimed || land != p.LandCount) throw new InvalidOperationException("Area mismatch");
        }
    }
}
