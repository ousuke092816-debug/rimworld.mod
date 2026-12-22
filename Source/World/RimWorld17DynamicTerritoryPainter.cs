using System;
using System.Collections.Generic;

namespace Inheritance.World
{
    public enum CityRank { Frontier, Regional, Major, Capital, Delegated, Player }

    public struct TerritorySite
    {
        public readonly int Tile, Owner, Tier;
        public readonly CityRank Rank;
        public readonly bool Occupied;

        public TerritorySite(int tile, int owner, CityRank rank, int tier, bool occupied)
        {
            if (tile < 0 || owner < 0 || owner > 6 || rank < CityRank.Frontier || rank > CityRank.Player ||
                tier < 1 || tier > 5) throw new ArgumentOutOfRangeException("site");
            Tile = tile;
            Owner = owner;
            Rank = rank;
            Tier = tier;
            Occupied = occupied;
        }

        public int Radius
        {
            get
            {
                if (Rank == CityRank.Player) return 2 * Tier;
                if (Rank == CityRank.Delegated) return 2;
                return Occupied ? 3 + (int)Rank : 0;
            }
        }

        public bool Same(TerritorySite other)
        {
            return Tile == other.Tile && Owner == other.Owner && Rank == other.Rank &&
                Tier == other.Tier && Occupied == other.Occupied;
        }
    }

    // -2 is excluded terrain. -1 is claimable neutral land. 0..5 are nations, 6 is independent.
    public sealed class RimWorld17DynamicTerritoryPainter
    {
        public delegate void Adjacency(int tile, List<int> result);
        private readonly int[] baseline;
        private readonly Adjacency neighbors;
        private readonly Action dirty;
        private int[] owners;
        private List<TerritorySite> previous;
        public long Revision { get; private set; }
        public int OwnedCount { get; private set; }

        public RimWorld17DynamicTerritoryPainter(int[] initial, Adjacency adjacent, Action onChange)
        {
            if (initial == null || adjacent == null || onChange == null) throw new ArgumentNullException();
            baseline = (int[])initial.Clone();
            foreach (int n in baseline)
                if (n < -2 || n > 6) throw new ArgumentOutOfRangeException("initial");
            neighbors = adjacent;
            dirty = onChange;
        }

        public int OwnerAt(int tile)
        {
            return owners != null && tile >= 0 && tile < owners.Length ? owners[tile] : -2;
        }

        public bool Repaint(IList<TerritorySite> sites)
        {
            if (sites == null) throw new ArgumentNullException("sites");
            var sorted = new List<TerritorySite>(sites);
            sorted.Sort(delegate(TerritorySite a, TerritorySite b) { return a.Tile.CompareTo(b.Tile); });
            bool same = previous != null && sorted.Count == previous.Count;
            for (int i = 0; i < sorted.Count; i++)
            {
                int t = sorted[i].Tile;
                if (t >= baseline.Length || baseline[t] == -2 || (i != 0 && sorted[i - 1].Tile == t))
                    throw new ArgumentException("Invalid or duplicate territory anchor");
                if (same && !sorted[i].Same(previous[i])) same = false;
            }
            if (same) return false;

            // Rebuild from the immutable partition so withdrawal and liberation leave no residue.
            int[] next = (int[])baseline.Clone();
            byte[] strength = new byte[next.Length];
            foreach (TerritorySite s in sorted)
            {
                strength[s.Tile] = Byte.MaxValue;
                next[s.Tile] = s.Owner;
            }
            var nearby = new List<int>(8);
            var queue = new Queue<int>();
            var distance = new Dictionary<int, int>();
            foreach (TerritorySite s in sorted)
            {
                if (s.Radius == 0) continue;
                distance.Clear();
                distance.Add(s.Tile, 0);
                queue.Enqueue(s.Tile);
                while (queue.Count > 0)
                {
                    int t = queue.Dequeue();
                    int d = distance[t] + 1;
                    nearby.Clear();
                    neighbors(t, nearby);
                    foreach (int n in nearby)
                    {
                        if (n < 0 || n >= next.Length || baseline[n] == -2 ||
                            strength[n] == Byte.MaxValue || distance.ContainsKey(n)) continue;
                        distance.Add(n, d);
                        int score = s.Radius + 1 - d;
                        // Equal scores resolve to the smaller anchor tile, independent of event order.
                        if (score > strength[n])
                        {
                            strength[n] = (byte)score;
                            next[n] = s.Owner;
                        }
                        if (d < s.Radius) queue.Enqueue(n);
                    }
                }
            }
            int count = 0;
            bool changed = owners == null;
            for (int i = 0; i < next.Length; i++)
            {
                if (next[i] >= 0) count++;
                if (!changed && owners[i] != next[i]) changed = true;
            }
            previous = sorted;
            if (!changed) return false;
            owners = next;
            OwnedCount = count;
            Revision++;
            dirty();
            return true;
        }

        // A bit denotes a polygon side, not an index in the game's unordered neighbor list.
        public static int RemoveInterior<T>(int mask, IList<T> polygon, IList<T> friendly)
        {
            for (int i = 0; i < polygon.Count; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                T a = polygon[i], b = polygon[(i + 1) % polygon.Count];
                for (int j = 0; j < friendly.Count; j++)
                {
                    T x = friendly[j], y = friendly[(j + 1) % friendly.Count];
                    var eq = EqualityComparer<T>.Default;
                    if ((eq.Equals(a, x) && eq.Equals(b, y)) || (eq.Equals(a, y) && eq.Equals(b, x))) return mask & ~(1 << i);
                }
            }
            return mask;
        }
    }
}