using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public enum ForestDensity : byte { None, Sparse, Normal, Dense }
    public enum PlantKind : byte { Oak, Pine, Willow, Shrub, Grass }

    /// <summary>Compact deterministic plant descriptor; positions and sizes are in millimeters.</summary>
    public readonly struct Plant
    {
        public readonly Position Position;
        public readonly PlantKind Kind;
        public readonly ushort Height;
        public readonly ushort Rotation;
        public readonly bool BlocksMovement;

        internal Plant(Position position, PlantKind kind, int height, int rotation, bool blocksMovement)
        {
            Position = position; Kind = kind; Height = (ushort)height;
            Rotation = (ushort)rotation; BlocksMovement = blocksMovement;
        }

        public bool IsTree => (byte)Kind <= (byte)PlantKind.Willow;
    }

    /// <summary>Immutable vegetation layer with deterministic chunk-local placement and isolated tree obstacles.</summary>
    public sealed class WorldVegetation
    {
        public const int GeneratorVersion = 6;
        public const int SettlementClearance = 12000;
        public ProceduralTerrain Terrain { get; }
        public ForestDensity Density { get; }
        public int DecorationChancePercent { get; }
        public int TreeCount { get; }
        public int PlantCount { get; }
        private readonly Plant[][] chunks;
        private readonly bool[] treeCells;

        /// <summary>Generate at most one plant per navigation cell, preserving connected land and coastal access.</summary>
        public WorldVegetation(ProceduralTerrain terrain, ForestDensity density = ForestDensity.Normal, int decorationChancePercent = -1)
        {
            Terrain = terrain ?? throw new ArgumentNullException(nameof(terrain));
            if (!Enum.IsDefined(typeof(ForestDensity), density)) throw new ArgumentOutOfRangeException(nameof(density));
            if (decorationChancePercent < -1 || decorationChancePercent > 100)
                throw new ArgumentOutOfRangeException(nameof(decorationChancePercent));
            Density = density; DecorationChancePercent = decorationChancePercent;
            bool empty = density == ForestDensity.None && decorationChancePercent <= 0;
            var world = terrain.World;
            chunks = new Plant[world.ChunkCount][];
            treeCells = new bool[terrain.Columns * terrain.Rows];
            bool[] protectedSites = empty ? null : BuildSettlementProtection();
            bool planned=terrain.Settlements.PlannedStarts;
            int forestSeed=planned?WorldMapGeneration.LayerSeed(terrain.Seed,5):terrain.Seed;
            int decorSeed=planned?WorldMapGeneration.LayerSeed(terrain.Seed,6):terrain.Seed;
            int trees = 0, plants = 0;
            int threshold = density == ForestDensity.Sparse ? 300 : density == ForestDensity.Normal ? -80 : -420;
            if (planned && density != ForestDensity.None)
                SelectWoodland(protectedSites,forestSeed,threshold);
            for (int chunk = 0; chunk < chunks.Length; chunk++)
            {
                if (empty) { chunks[chunk] = Array.Empty<Plant>(); continue; }
                world.GetChunkBounds(chunk, out Position min, out Position max);
                var list = new List<Plant>();
                int step = ProceduralTerrain.Step;
                for (int z = (min.Z + world.HalfDepth) / step; z < (max.Z + world.HalfDepth) / step; z++)
                    for (int x = (min.X + world.HalfWidth) / step; x < (max.X + world.HalfWidth) / step; x++)
                    {
                        TerrainSurface surface = terrain.SurfaceAt(x, z);
                        if (surface == TerrainSurface.Rock || surface == TerrainSurface.Water) continue;
                        var center = new Position(x * step - world.HalfWidth + step / 2, z * step - world.HalfDepth + step / 2);
                        if (protectedSites[z * terrain.Columns + x] || ProtectedCorridor(center)) continue;
                        uint roll = Hash(x, z, forestSeed);
                        bool wet = NearWater(x, z);
                        // Planned woodland uses a deterministic irregular exclusion mask;
                        // the old parity lattice is retained only for legacy fixtures.
                        bool tree = planned ? treeCells[z*terrain.Columns+x] :
                            density != ForestDensity.None && (x & 1) == (forestSeed & 1) &&
                            (z & 1) == ((forestSeed >> 1) & 1) &&
                            ProceduralTerrain.Noise(center.X,center.Z,18000,terrain.Seed^0x5F3759DF)>=threshold &&
                            roll%100<90 && ClearRing(x,z);
                        PlantKind kind;
                        int height;
                        if (tree)
                        {
                            kind = wet ? PlantKind.Willow : surface == TerrainSurface.Highland || (roll >> 8) % 4 == 0 ? PlantKind.Pine : PlantKind.Oak;
                            height = 3000 + (int)((roll >> 12) % 2201);
                            treeCells[z * terrain.Columns + x] = true; trees++;
                        }
                        else
                        {
                            roll=Hash(x,z,decorSeed);
                            int chance = density == ForestDensity.Sparse ? 14 : density == ForestDensity.Normal ? 29 : 48;
                            if (decorationChancePercent >= 0) chance = decorationChancePercent;
                            else if (wet) chance += 12;
                            if (roll % 100 >= chance) continue;
                            kind = (roll >> 8) % 3 == 0 ? PlantKind.Shrub : PlantKind.Grass;
                            height = kind == PlantKind.Shrub ? 550 + (int)((roll >> 12) % 500) : 180 + (int)((roll >> 12) % 260);
                        }
                        int jitter=planned?Math.Min(750,step/2-1):300;
                        uint range=(uint)(jitter*2+1);
                        int placementSeed=tree?forestSeed:decorSeed;
                        uint offsetX=planned?Hash(x,z,placementSeed^0x183A9F):roll>>16;
                        uint offsetZ=planned?Hash(x,z,placementSeed^0x713C29):roll>>22;
                        var point = new Position(center.X + (int)(offsetX%range)-jitter,
                            center.Z + (int)(offsetZ%range)-jitter);
                        list.Add(new Plant(point, kind, height, (int)((roll >> 5) % 360), tree));
                    }
                chunks[chunk] = list.ToArray(); plants += list.Count;
            }
            TreeCount = trees; PlantCount = plants;
        }

        /// <summary>Rank suitable cells by woodland strength and seeded priority, then
        /// select a nonadjacent subset. Every blocking tree retains a dry eight-neighbor
        /// ring, so the irregular woodland cannot split a four-connected land component.
        /// Lower density is a prefix of the same ranking, preserving nested tree masks.</summary>
        private void SelectWoodland(bool[] protectedSites,int seed,int threshold)
        {
            int w=Terrain.Columns,h=Terrain.Rows,step=ProceduralTerrain.Step;
            var world=Terrain.World;
            var candidates=new List<(int cell,int strength,uint priority)>();
            for (int z=1;z<h-1;z++) for (int x=1;x<w-1;x++)
            {
                int cell=z*w+x;
                if (protectedSites[cell]) continue;
                int px=x*step-world.HalfWidth+step/2,pz=z*step-world.HalfDepth+step/2;
                int strength=(ProceduralTerrain.Noise(px,pz,38000,seed)*4+
                    ProceduralTerrain.Noise(px,pz,12000,seed^0x5F3759DF))/5;
                if (strength<threshold || !ClearRing(x,z)) continue;
                candidates.Add((cell,strength,Hash(x,z,seed)));
            }
            candidates.Sort((a,b)=>
            {
                int comparison=b.strength.CompareTo(a.strength);
                if (comparison!=0) return comparison;
                comparison=b.priority.CompareTo(a.priority);
                return comparison!=0?comparison:a.cell.CompareTo(b.cell);
            });
            foreach (var candidate in candidates)
            {
                bool isolated=true;
                for (int dz=-1;dz<=1 && isolated;dz++) for (int dx=-1;dx<=1;dx++)
                    if (treeCells[candidate.cell+dz*w+dx]) { isolated=false; break; }
                if (isolated) treeCells[candidate.cell]=true;
            }
            // Thin the final mask so rejected trees cannot be replaced by a neighbor.
            // Use an independent salt shared by all density presets to preserve nesting.
            foreach (var candidate in candidates)
            {
                int cell = candidate.cell;
                if (treeCells[cell] && Hash(cell % w, cell / w, seed ^ 0x4C139B27) % 100u < 40u)
                    treeCells[cell] = false;
            }
        }

        /// <summary>Return read-only plant data for a chunk, in stable row-major cell order.</summary>
        public ReadOnlySpan<Plant> PlantsInChunk(int chunk) => chunks[chunk];

        /// <summary>Check whether a cell contains a blocking tree.</summary>
        public bool BlocksCell(int x, int z) => x >= 0 && x < Terrain.Columns && z >= 0 && z < Terrain.Rows && treeCells[z * Terrain.Columns + x];

        /// <summary>Build a fresh ground mask combining immutable terrain and vegetation obstacles.</summary>
        public NavigationGrid CreateNavigation()
        {
            var mask = new bool[treeCells.Length];
            for (int z = 0; z < Terrain.Rows; z++)
                for (int x = 0; x < Terrain.Columns; x++)
                {
                    var surface = Terrain.SurfaceAt(x, z);
                    mask[z * Terrain.Columns + x] = BlocksCell(x, z) || surface == TerrainSurface.Rock || surface == TerrainSurface.Water;
                }
            return new NavigationGrid(mask, Terrain.World);
        }

        /// <summary>Rasterize all settlement clearances once instead of scanning every site for every plant cell.</summary>
        private bool[] BuildSettlementProtection()
        {
            int step = ProceduralTerrain.Step, w = Terrain.Columns;
            var world = Terrain.World;
            var mask = new bool[w * Terrain.Rows];
            for (int i = 0; i < Terrain.Settlements.Count; i++)
            {
                Position p = Terrain.SettlementPosition(i);
                bool planned=Terrain.Settlements.PlannedStarts;
                var kind=Terrain.Settlements.At(i).Kind;
                int clearance=planned?Math.Max(SettlementClearance,GeneratedSettlementLayout.PadCells(kind)*step):SettlementClearance;
                int minX = world.XCell(p.X - clearance, step), maxX = world.XCell(p.X + clearance, step);
                int minZ = world.ZCell(p.Z - clearance, step), maxZ = world.ZCell(p.Z + clearance, step);
                for (int z = minZ; z <= maxZ; z++) for (int x = minX; x <= maxX; x++)
                {
                    var center = new Position(x * step - world.HalfWidth + step / 2, z * step - world.HalfDepth + step / 2);
                    if (center.DistanceSquared(p) <= (long)SettlementClearance * SettlementClearance || planned && GeneratedSettlementLayout.WithinPad(p,kind,center)) mask[z * w + x] = true;
                }
            }
            return mask;
        }

        /// <summary>Preserve the original inland cross corridors.</summary>
        private bool ProtectedCorridor(Position p) => !Terrain.Settlements.PlannedStarts && (Terrain.Family == MapFamily.Continent || Terrain.Family == MapFamily.Mountainous) &&
            (Math.Abs(p.X) <= 8000 || Math.Abs(p.Z) <= 10000);

        /// <summary>Only block an interior cell surrounded by dry, traversable cells.</summary>
        private bool ClearRing(int x, int z)
        {
            if (x == 0 || z == 0 || x == Terrain.Columns - 1 || z == Terrain.Rows - 1) return false;
            for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
            {
                var s = Terrain.SurfaceAt(x + dx, z + dz);
                if (s == TerrainSurface.Water || s == TerrainSurface.Rock) return false;
            }
            return true;
        }

        /// <summary>Identify riparian cells near water without changing hydrology.</summary>
        private bool NearWater(int x, int z)
        {
            for (int dz = -2; dz <= 2; dz++) for (int dx = -2; dx <= 2; dx++)
            {
                int cx = x + dx, cz = z + dz;
                if (cx >= 0 && cx < Terrain.Columns && cz >= 0 && cz < Terrain.Rows && Terrain.SurfaceAt(cx, cz) == TerrainSurface.Water) return true;
            }
            return false;
        }

        /// <summary>Mix coordinates and seed independently of traversal or runtime RNG state.</summary>
        private static uint Hash(int x, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)seed ^ (uint)x * 0x9E3779B9u ^ (uint)z * 0x85EBCA6Bu ^ 0xA341316Cu;
                h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15; h *= 0x846CA68Bu; return h ^ (h >> 16);
            }
        }
    }
}
