using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public readonly struct SiegeProjectile
    {
        public readonly int Owner, LaunchTick, ImpactTick;
        public readonly Position Origin, Impact;
        public SiegeProjectile(int owner,int launchTick,int impactTick,Position origin,Position impact)
        { Owner = owner; LaunchTick = launchTick; ImpactTick = impactTick; Origin = origin; Impact = impact; }
    }

    public sealed partial class Match
    {
        public const int CatapultVariationRadius = 200, CatapultSplashRadius = 100;
        // Native projectile timing is unavailable: a fixed integer flight speed is provisional.
        private const int SiegeFlightSpeed = 1000;
        private readonly List<int> siegeImpactSlots = new List<int>();
        private readonly List<SiegeProjectile> siegeProjectiles = new List<SiegeProjectile>();
        public int SiegeProjectileCount => siegeProjectiles.Count;
        public SiegeProjectile SiegeProjectileAt(int index) => siegeProjectiles[index];

        /// <summary>Generate a deterministic point within the reference variation circle; native distribution is unknown.</summary>
        public static Position CatapultScatter(WorldLayout world,Position target,int sourceId,int tick,bool authored = false)
        {
            uint state = unchecked((uint)sourceId * 747796405u + (uint)tick * 2891336453u + 1u);
            int radius = ClassicUnitCatalog.ReferenceDistance(CatapultVariationRadius,authored);
            for (int i = 0; i < 32; i++)
            {
                state = unchecked(state * 1664525u + 1013904223u);
                int x = (int)(state % (uint)(radius * 2 + 1)) - radius;
                state = unchecked(state * 1664525u + 1013904223u);
                int z = (int)(state % (uint)(radius * 2 + 1)) - radius;
                if ((long)x*x + (long)z*z <= (long)radius*radius) return world.Clamp(new Position(target.X+x,target.Z+z));
            }
            return world.Clamp(target);
        }
        /// <summary>Schedule a fixed impact point, independent of subsequent target movement or launcher destruction.</summary>
        private void LaunchCatapultShot(ClassicStructureState source,Position target,int crew)
        {
            source.Aim = target; source.LastShotTick = Tick; structures[source.Id] = source;
            Position impact = CatapultScatter(World,target,source.Id,Tick,NativePlan!=null);
            int distance = Math.Abs(source.Position.X-impact.X) + Math.Abs(source.Position.Z-impact.Z);
            int flight = Math.Max(1,(distance + SiegeFlightSpeed - 1)/SiegeFlightSpeed);
            siegeProjectiles.Add(new SiegeProjectile(source.Owner,Tick,Tick+flight,source.Position,impact));
            structureFireTick[source.Id] = Tick + Math.Max(1,600*TicksPerSecond/(40+28*crew));
        }
        /// <summary>Resolve impacts once in launch order; full splash including friendly fire is a provisional rule.</summary>
        private void ResolveSiegeProjectiles()
        {
            int keep = 0;
            int radius = ClassicUnitCatalog.ReferenceDistance(CatapultSplashRadius,NativePlan!=null);
            long radiusSquared = (long)radius*radius;
            for (int i = 0; i < siegeProjectiles.Count; i++)
            {
                var shot = siegeProjectiles[i];
                if (Tick < shot.ImpactTick) { siegeProjectiles[keep++] = shot; continue; }
                RecordWorldEffect(shot.Impact,ClassicWorldEffectKind.SiegeExplosion);
                if (useSpatialGrid)
                {
                    grid.CollectWithin(units,shot.Impact,radius,siegeImpactSlots);
                    foreach (int slot in siegeImpactSlots) DamageItemTarget(units[slot].Id,60);
                }
                else for (int slot = 0; slot < units.Count; slot++)
                {
                    var unit = units[slot];
                    if (unit.OnField && unit.Position.DistanceSquared(shot.Impact) <= radiusSquared) DamageItemTarget(unit.Id,60);
                }
                for (int structure = 0; structure < structures.Count; structure++)
                    if (structures[structure].Alive && structures[structure].Position.DistanceSquared(shot.Impact) <= radiusSquared) DamageStructure(structure,60);
            }
            if (keep < siegeProjectiles.Count) siegeProjectiles.RemoveRange(keep,siegeProjectiles.Count-keep);
        }
    }
}
