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
        public const int CatapultAttackDurationMs = 2234, CatapultAttackActionMs = 300, CatapultTurnDurationMs = 504;
        public static int CatapultTurnStepTicks => ClassicCombat.AnimationTicks(CatapultTurnDurationMs);
        public static int CatapultAttackDurationTicks => ClassicCombat.AnimationTicks(CatapultAttackDurationMs);
        public static int CatapultAttackActionTicks => ClassicCombat.AnimationTicks(CatapultAttackActionMs);
        private readonly List<int> pendingCatapultShots = new List<int>();

        /// <summary>Quantize the source crew fire rate upward, without overlapping attack clips.</summary>
        public static int CatapultFireIntervalTicks(int crew)
        {
            if (crew < 1 || crew > CatapultCapacity) throw new ArgumentOutOfRangeException(nameof(crew));
            int rate = 40 + 28 * crew;
            return Math.Max(CatapultAttackDurationTicks,(600 * TicksPerSecond + rate - 1) / rate);
        }

        /// <summary>Resolve one of eight world headings with deterministic integer octant boundaries.</summary>
        public static int CatapultDirection(Position origin, Position target)
        {
            long x = (long)target.X - origin.X, z = (long)target.Z - origin.Z;
            long ax = Math.Abs(x), az = Math.Abs(z);
            if (ax == 0 && az == 0) return 0;
            if (ax * 1000 <= az * 414) return z < 0 ? 0 : 4;
            if (az * 1000 <= ax * 414) return x < 0 ? 2 : 6;
            return z < 0 ? (x < 0 ? 1 : 7) : (x < 0 ? 3 : 5);
        }

        /// <summary>Return a unit-direction vector in the same eight-heading order as CatapultDirection.</summary>
        public static Position CatapultDirectionVector(int direction)
        {
            switch (direction & 7)
            {
                case 0: return new Position(0,-1);
                case 1: return new Position(-1,-1);
                case 2: return new Position(-1,0);
                case 3: return new Position(-1,1);
                case 4: return new Position(0,1);
                case 5: return new Position(1,1);
                case 6: return new Position(1,0);
                default: return new Position(1,-1);
            }
        }

        /// <summary>Choose the shortest turn, using left for a deterministic half-turn tie.</summary>
        public static int CatapultSignedTurn(int from, int to)
        {
            int delta = (to - from + 8) & 7;
            return delta <= 4 ? delta : delta - 8;
        }

        /// <summary>Expose only the active 45-degree step and local clip time, not a second animation clock.</summary>
        public static bool TryCatapultTurnPose(ClassicStructureState catapult, int tick, out int from, out int to, out int elapsed)
        {
            from = to = catapult.CatapultFacing; elapsed = 0;
            int age = tick - catapult.TurnStartTick, stepTicks = CatapultTurnStepTicks;
            if (catapult.TurnSteps == 0 || age < 0 || age >= Math.Abs(catapult.TurnSteps) * stepTicks) return false;
            int sign = Math.Sign(catapult.TurnSteps);
            from = (catapult.TurnFrom + age / stepTicks * sign + 8) & 7;
            to = (from + sign + 8) & 7;
            elapsed = age % stepTicks;
            return true;
        }

        /// <summary>Commit the first turn and attack clip; the stone leaves at the original action marker.</summary>
        private void BeginCatapultShot(ClassicStructureState source, Position target, int crew, bool automatic = false)
        {
            if (source.ShotActionTick != 0) return;
            Position impact = CatapultScatter(World,target,source.Id,Tick,NativePlan!=null);
            // The original autofire script scatters before RotateTo; explicit orders rotate toward the clicked point.
            Position aim = automatic ? impact : target;
            int direction = CatapultDirection(source.Position,aim);
            source.TurnFrom = source.CatapultFacing;
            source.TurnSteps = source.CatapultRotated ? 0 : CatapultSignedTurn(source.CatapultFacing,direction);
            source.TurnStartTick = Tick;
            source.CatapultFacing = direction;
            source.CatapultRotated = true;
            source.Aim = aim; source.ShotTarget = impact;
            source.AttackStartTick = Tick + Math.Abs(source.TurnSteps) * CatapultTurnStepTicks;
            source.ShotActionTick = source.AttackStartTick + CatapultAttackActionTicks;
            structures[source.Id] = source;
            pendingCatapultShots.Add(source.Id);
            if (source.TurnSteps != 0 && CanSeeStructure(0,source.Id))
                RecordClassicEffectAudio(source.Position,"catapultrotate");
            structureFireTick[source.Id] = source.AttackStartTick + CatapultFireIntervalTicks(crew);
        }

        /// <summary>Cancel an unlaunched stone and retain the last completed turn step; launched stones are independent.</summary>
        private void CancelPendingCatapultShot(int id)
        {
            var source = structures[id];
            if (TryCatapultTurnPose(source,Tick,out int from,out _,out _)) source.CatapultFacing = from;
            if (source.ShotActionTick != 0) source.AttackStartTick = 0;
            source.ShotActionTick = 0; source.TurnSteps = 0; source.CatapultRotated = false;
            structures[id] = source;
        }

        /// <summary>Resolve committed stones on every simulation tick, not on the half-second structure poll.</summary>
        private void ResolveCatapultShotActions()
        {
            int keep = 0;
            for (int i = 0; i < pendingCatapultShots.Count; i++)
            {
                int id = pendingCatapultShots[i];
                var source = structures[id];
                if (source.ShotActionTick == 0) continue;
                if (!source.Alive || !source.Built || IsEliminated(source.Owner) ||
                    CatapultCrewCount(id) == 0 || stoppedCatapults.Contains(id))
                {
                    CancelPendingCatapultShot(id); continue;
                }
                if (Tick < source.ShotActionTick) { pendingCatapultShots[keep++] = id; continue; }
                source.ShotActionTick = 0;
                LaunchCatapultShot(source,source.ShotTarget);
            }
            if (keep < pendingCatapultShots.Count)
                pendingCatapultShots.RemoveRange(keep,pendingCatapultShots.Count-keep);
        }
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
        private void LaunchCatapultShot(ClassicStructureState source,Position impact)
        {
            source.LastShotTick = Tick; structures[source.Id] = source;
            RecordClassicCatapultAudio(source);
            int distance = Math.Abs(source.Position.X-impact.X) + Math.Abs(source.Position.Z-impact.Z);
            int flight = Math.Max(1,(distance + SiegeFlightSpeed - 1)/SiegeFlightSpeed);
            siegeProjectiles.Add(new SiegeProjectile(source.Owner,Tick,Tick+flight,source.Position,impact));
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
                    foreach (int slot in siegeImpactSlots) DamageItemTarget(units[slot].Id,60,shot.Owner);
                }
                else for (int slot = 0; slot < units.Count; slot++)
                {
                    var unit = units[slot];
                    if (unit.OnField && unit.Position.DistanceSquared(shot.Impact) <= radiusSquared) DamageItemTarget(unit.Id,60,shot.Owner);
                }
                for (int structure = 0; structure < structures.Count; structure++)
                    if (structures[structure].Alive && structures[structure].Position.DistanceSquared(shot.Impact) <= radiusSquared) DamageStructure(structure,60);
            }
            if (keep < siegeProjectiles.Count) siegeProjectiles.RemoveRange(keep,siegeProjectiles.Count-keep);
        }
    }
}
