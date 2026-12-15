using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Reusable dense grid for bounded maps. Cell chains contain transient dense slots.</summary>
    internal sealed class SpatialGrid
    {
        private const int CellSize = 4000;
        private readonly WorldLayout world;
        private readonly int Columns, Rows;
        private readonly int[] heads, muleHeads, factionMasks;
        private int[] next, muleNext;
        private readonly int[] occupied;
        private int occupiedCount;

        public SpatialGrid(int capacity, WorldLayout world)
        {
            this.world = world; Columns = world.Columns(CellSize); Rows = world.Rows(CellSize);
            heads = new int[Columns * Rows]; Array.Fill(heads, -1);
            muleHeads = new int[heads.Length]; Array.Fill(muleHeads, -1);
            factionMasks = new int[heads.Length];
            occupied = new int[heads.Length]; next = new int[capacity]; muleNext = new int[capacity];
        }

        private int XCell(long x) => world.XCell(x, CellSize);
        private int ZCell(long z) => world.ZCell(z, CellSize);

        /// <summary>Rebuild once after movement; dead units are omitted.</summary>
        public void Rebuild(IUnitStore units)
        {
            for (int i = 0; i < occupiedCount; i++)
            {
                int cell = occupied[i];
                heads[cell] = muleHeads[cell] = -1;
                factionMasks[cell] = 0;
            }
            occupiedCount = 0;
            if (next.Length < units.Count)
            {
                Array.Resize(ref next, Math.Max(units.Count, next.Length * 2));
                Array.Resize(ref muleNext, next.Length);
            }
            for (int i = units.Count - 1; i >= 0; i--)
            {
                UnitState unit = units[i];
                if (!unit.OnField) continue;
                int cell = ZCell(unit.Position.Z) * Columns + XCell(unit.Position.X);
                if (heads[cell] < 0) occupied[occupiedCount++] = cell;
                next[i] = heads[cell];
                heads[cell] = i;
                factionMasks[cell] |= 1 << unit.Faction;
                if (unit.ClassId == ClassicUnitClass.Wagon)
                {
                    muleNext[i] = muleHeads[cell];
                    muleHeads[cell] = i;
                }
            }
        }

        /// <summary>Find a hostile in the observer's range, optionally ranking by a common army anchor.
        /// Ties preserve lowest stable ID regardless of cell traversal.</summary>
        public int FindEnemy(IUnitStore units, UnitState source, int range, WorldFog fog = null, bool ceasefire = false, int hostileMask = -1, int minimumRange = 0, bool combatOnly = false, Position? rankFrom = null)
        {
            if (ceasefire) return -1;
            hostileMask &= ~(1 << source.Faction);
            if (hostileMask == 0) return -1;
            long radius = (long)range * range, best = rankFrom.HasValue ? long.MaxValue : radius;
            long minimum = (long)minimumRange * minimumRange;
            int result = -1;
            Bounds(source.Position, range, out int x0, out int z0, out int x1, out int z1);
            for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                int cell = z * Columns + x;
                // The mask is conservative until the next rebuild: casualties may leave bits set.
                if ((factionMasks[cell] & hostileMask) == 0) continue;
                for (int i = heads[cell]; i >= 0; i = next[i])
                {
                    UnitState target = units[i];
                    if (!target.OnField || target.RitualHidden || target.Faction == source.Faction || (hostileMask & (1 << target.Faction)) == 0 || (fog != null && !fog.CanSee(source.Faction, target))) continue;
                    if (combatOnly && !Match.HasNativeAttackValue(target)) continue;
                    long distance = source.Position.DistanceSquared(target.Position);
                    if (distance < minimum || distance > radius) continue;
                    long score = rankFrom.HasValue ? rankFrom.Value.DistanceSquared(target.Position) : distance;
                    if (score <= best && (result < 0 || score < best || target.Id < units[result].Id))
                    {
                        best = score;
                        result = i;
                    }
                }
            }
            return result;
        }

        /// <summary>Collect current field slots in an exact circle, reusing caller storage. No dense-slot retirement may occur before consumption.</summary>
        public void CollectWithin(IUnitStore units,Position center,int range,List<int> slots)
        {
            slots.Clear();
            long radius = (long)range*range;
            Bounds(center,range,out int x0,out int z0,out int x1,out int z1);
            for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
                for (int slot = heads[z*Columns+x]; slot >= 0; slot = next[slot])
                    if (units[slot].OnField && units[slot].Position.DistanceSquared(center) <= radius) slots.Add(slot);
            slots.Sort();
        }

        /// <summary>Return faction-presence bits within radius, ignoring casualties since rebuild.</summary>
        public int Presence(IUnitStore units, Position center, int range, bool includeCivilians = false, bool includePeasants = false)
        {
            long radius = (long)range * range;
            int presence = 0;
            Bounds(center, range, out int x0, out int z0, out int x1, out int z1);
            for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                int cell = z * Columns + x;
                // Presence is a bitwise union; a cell cannot add already observed factions.
                if ((factionMasks[cell] & ~presence) == 0) continue;
                for (int i = heads[cell]; i >= 0; i = next[i])
                {
                    UnitState unit = units[i];
                    if (unit.OnField && !Match.IsWaterUnit(unit.ClassId) && !Match.IsWildlife(unit.ClassId) && (includeCivilians || unit.ClassId != ClassicUnitClass.Wagon && (includePeasants || unit.ClassId != ClassicUnitClass.Peasant)) && unit.Position.DistanceSquared(center) <= radius)
                        presence |= 1 << unit.Faction;
                }
            }
            return presence;
        }

        /// <summary>Find the closest living friendly food carrier with a stable-ID tie break.</summary>
        public int FindFoodMule(IUnitStore units, UnitState source, int range, int friendlyMask = -1)
        {
            if (friendlyMask < 0) friendlyMask = 1 << source.Faction;
            long best = (long)range * range;
            int result = -1;
            Bounds(source.Position, range, out int x0, out int z0, out int x1, out int z1);
            for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                int cell = z * Columns + x;
                if ((factionMasks[cell] & friendlyMask) == 0) continue;
                for (int i = muleHeads[cell]; i >= 0; i = muleNext[i])
                {
                    UnitState mule = units[i];
                    if (!mule.OnField || (friendlyMask & (1 << mule.Faction)) == 0 || mule.ClassId != ClassicUnitClass.Wagon || mule.CargoFood <= 0) continue;
                    long distance = source.Position.DistanceSquared(mule.Position);
                    if (distance > best || (distance == best && result >= 0 && mule.Id >= units[result].Id)) continue;
                    result = i; best = distance;
                }
            }
            return result;
        }

        private void Bounds(Position p, int range, out int x0, out int z0, out int x1, out int z1)
        {
            x0 = XCell((long)p.X - range); x1 = XCell((long)p.X + range);
            z0 = ZCell((long)p.Z - range); z1 = ZCell((long)p.Z + range);
        }
    }
}
