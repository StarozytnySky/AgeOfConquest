using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Read-only snapshot of a settlement's region and current control.</summary>
    public readonly struct TerritoryState
    {
        public readonly int SettlementId, Owner, CellCount;
        public readonly bool Contested;
        internal TerritoryState(int id, int owner, int count, bool contested)
        { SettlementId = id; Owner = owner; CellCount = count; Contested = contested; }
    }

    /// <summary>Deterministic land catchments with incremental ownership and dispute accounting.
    /// Static geography is independent of forests, temporary obstacles and presentation.</summary>
    public sealed class WorldTerritories
    {
        public const int GeneratorVersion = 1;
        public const int Unclaimed = -1;
        public const int Step = ProceduralTerrain.Step;
        private readonly int[] regions;
        private readonly TerritoryState[] states;
        private readonly int[] ownerCells;
        public int PlayerCount => ownerCells.Length - 1;
        public WorldLayout World { get; }
        public int Columns { get; }
        public int Rows { get; }
        public int RegionCount => states.Length;
        public int ClaimableCellCount { get; }
        public int UnclaimedCellCount { get; }
        public int ContestedCellCount { get; private set; }
        public int Revision { get; private set; }

        /// <summary>Assign each reachable dry cell to its closest settlement by four-neighbor distance.
        /// Equal-distance ties go to the lower stable settlement ID. Water, rock and unseeded islands stay unclaimed.</summary>
        internal WorldTerritories(WorldLayout world, ProceduralTerrain terrain, IReadOnlyList<SettlementState> settlements, int playerCount = 2, NativeWorldAssembly native = null)
        {
            ownerCells = new int[playerCount + 1];
            World = world; Columns = world.Columns(Step); Rows = world.Rows(Step);
            regions = new int[Columns * Rows]; Array.Fill(regions, Unclaimed);
            states = new TerritoryState[settlements.Count];
            var queue = new int[regions.Length]; var counts = new int[states.Length];
            var land = new bool[regions.Length]; int claimable = 0;
            for (int z = 0; z < Rows; z++) for (int x = 0; x < Columns; x++)
            {
                TerrainSurface surface = terrain == null ? TerrainSurface.Grass : terrain.SurfaceAt(x, z);
                if (native != null)
                {
                    int id = native.Sample(NativeGridLayer.Terrain,new Position(x*Step-world.HalfWidth+Step/2,z*Step-world.HalfDepth+Step/2));
                    if (id == 12 || id == 13) continue;
                }
                else if (surface == TerrainSurface.Water || surface == TerrainSurface.Rock) continue;
                land[z * Columns + x] = true; claimable++;
            }
            ClaimableCellCount = claimable;
            int head = 0, tail = 0;
            for (int i = 0; i < settlements.Count; i++)
            {
                SettlementState site = settlements[i];
                int cell = world.ZCell(site.Position.Z, Step) * Columns + world.XCell(site.Position.X, Step);
                if (site.Id != i || !land[cell] || regions[cell] != Unclaimed)
                {
                    if (native != null) continue;
                    throw new InvalidOperationException("Invalid territory settlement seed.");
                }
                regions[cell] = i; counts[i]++; queue[tail++] = cell;
            }
            while (head < tail)
            {
                int cell = queue[head++], x = cell % Columns, z = cell / Columns, region = regions[cell];
                if (x > 0) Visit(cell - 1, region);
                if (x + 1 < Columns) Visit(cell + 1, region);
                if (z > 0) Visit(cell - Columns, region);
                if (z + 1 < Rows) Visit(cell + Columns, region);
            }
            UnclaimedCellCount = claimable - tail;
            for (int i = 0; i < states.Length; i++)
            {
                states[i] = new TerritoryState(i, settlements[i].Owner, counts[i], false);
                ownerCells[settlements[i].Owner + 1] += counts[i];
            }
            void Visit(int cell, int region)
            {
                if (!land[cell] || regions[cell] != Unclaimed) return;
                regions[cell] = region; counts[region]++; queue[tail++] = cell;
            }
        }

        /// <summary>Return a stable settlement region ID or -1 for excluded or unseeded land.</summary>
        public int RegionAt(int x, int z) => x < 0 || x >= Columns || z < 0 || z >= Rows ? Unclaimed : regions[z * Columns + x];

        /// <summary>Resolve a world coordinate without clamping an out-of-world query into a territory.</summary>
        public int RegionAt(Position p) => World.Contains(p) ? RegionAt(World.XCell(p.X, Step), World.ZCell(p.Z, Step)) : Unclaimed;

        /// <summary>Read one region's current control snapshot.</summary>
        public TerritoryState At(int region) => states[region];

        /// <summary>Return cell area belonging to neutral (-1) or either current faction (0, 1).</summary>
        public int OwnedCells(int owner)
        {
            if (owner < -1 || owner >= ownerCells.Length - 1) throw new ArgumentOutOfRangeException(nameof(owner));
            return ownerCells[owner + 1];
        }

        /// <summary>Return exact square meters of owned land; simulation cells are two meters square.</summary>
        public long OwnedSquareMeters(int owner) => (long)OwnedCells(owner) * Step * Step / 1000000;

        /// <summary>Update only the affected region at the authoritative capture boundary.</summary>
        internal void UpdateControl(int region, int owner, bool contested)
        {
            TerritoryState old = states[region];
            if (old.Owner == owner && old.Contested == contested) return;
            if (old.Owner != owner)
            {
                ownerCells[old.Owner + 1] -= old.CellCount;
                ownerCells[owner + 1] += old.CellCount;
            }
            if (old.Contested != contested) ContestedCellCount += contested ? old.CellCount : -old.CellCount;
            states[region] = new TerritoryState(region, owner, old.CellCount, contested);
            unchecked { Revision++; }
        }
    }
}
