using System;
using RimWorld;
using Verse;

namespace Inheritance.Core
{
    public sealed class RimWorld17BossMusicComponent : MapComponent
    {
        public RimWorld17BossMusicComponent(Map map) : base(map) { }

        public override void MapComponentTick()
        {
            if (Current.Game == null || Find.TickManager == null || Find.TickManager.TicksGame % 150 != 0 ||
                map == null || map.Disposed || map != Find.CurrentMap || map.mapPawns == null) return;

            string songName;
            if (HasOvermind()) songName = "INH_Music_OvermindBoss";
            else if (IsHive()) songName = "INH_Music_HiveDomain";
            else return;

            SongDef song = DefDatabase<SongDef>.GetNamedSilentFail(songName);
            if (song == null) return;
            try
            {
                // The manager getter itself expects a live Root_Play. The game also
                // reads clip.length unconditionally once it starts switching songs.
                MusicManagerPlay music = Find.MusicManagerPlay;
                if (music != null && music.CurrentSong != song && song.clip != null)
                    music.ForcePlaySong(song, false);
            }
            catch (Exception) { } // Batch mode may have no audio backend.
        }

        private bool HasOvermind()
        {
            var pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; ++i)
            {
                Pawn pawn = pawns[i];
                if (pawn != null && pawn.kindDef != null && pawn.kindDef.defName == "INH_Swarm_Overmind" &&
                    pawn.health != null && !pawn.Dead) return true;
            }
            return false;
        }

        private bool IsHive()
        {
            BiomeDef biome = map.Biome;
            if (biome != null && biome.defName == "INH_Biome_ReductionHive") return true;
            if (map.terrainGrid == null) return false;

            // Converted maps can retain their original biome. Sample a fixed grid
            // including the center, without consuming simulation RNG.
            IntVec3 size = map.Size;
            for (int x = 1; x <= 3; ++x)
            {
                for (int z = 1; z <= 3; ++z)
                {
                    IntVec3 cell = new IntVec3(size.x * x / 4, 0, size.z * z / 4);
                    TerrainDef terrain = map.terrainGrid.TerrainAt(cell);
                    if (terrain != null && (terrain.defName == "INH_Terrain_HiveMembrane" ||
                        terrain.defName == "INH_Terrain_HiveMineralCrust")) return true;
                }
            }
            return false;
        }
    }
}
