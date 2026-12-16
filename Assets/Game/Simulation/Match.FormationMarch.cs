using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        // Temporary movement groups are separate from permanent hero membership.
        private sealed class FormationMarch
        {
            public readonly int[] Ids;
            public readonly Position ReferenceHeading;
            public Position Heading;
            /// <summary>Keep the order-time roster in stable identity order, with the leader first.</summary>
            public FormationMarch(int[] ids, Position heading) { Ids = ids; ReferenceHeading = Heading = heading; }
        }

        private readonly Dictionary<int, FormationMarch> formationMarches = new Dictionary<int, FormationMarch>();
        private readonly Dictionary<int, FormationMarch> marchOwners = new Dictionary<int, FormationMarch>();
        private readonly List<int> finishedMarches = new List<int>();

        /// <summary>Start a temporary group after its ordinary destination orders have executed.</summary>
        private void ApplyGroupMarch(int faction, int[] ids)
        {
            int speed = int.MaxValue;
            var livingIds = new List<int>(ids.Length);
            foreach (int id in ids)
                if (OwnsLivingUnit(faction, id) && TryGetUnit(id, out UnitState unit))
                { livingIds.Add(id); speed = Math.Min(speed, GetUnitSpec(unit).Speed); }
            if (livingIds.Count < 2) return;
            foreach (int id in livingIds)
            {
                int slot = unitSlots[id];
                UnitState unit = units[slot]; unit.SquadMoveSpeed = speed; units[slot] = unit;
            }
            RegisterFormationMarch(livingIds.ToArray());
        }

        /// <summary>Register stable identities after destinations and shared speed are assigned.</summary>
        private void RegisterFormationMarch(int[] ids)
        {
            int leader = ids[0];
            // Cancel only the old group's ownership, not the new orders or speed caps of its members.
            if (formationMarches.TryGetValue(leader, out FormationMarch previous))
            {
                foreach (int id in previous.Ids)
                    if (marchOwners.TryGetValue(id, out FormationMarch owner) && ReferenceEquals(owner, previous))
                    {
                        marchOwners.Remove(id);
                        if (Array.IndexOf(ids, id) < 0) ClearSquadSpeed(id);
                    }
            }
            if (!TryGetUnit(leader, out UnitState commander)) return;
            var march = new FormationMarch(ids, HeroFormationGeometry.Heading(commander.Position, commander.Destination));
            // A redirected army keeps turning from its existing heading, not from a snapped new one.
            if (previous != null) march.Heading = previous.Heading;
            formationMarches[leader] = march;
            foreach (int id in ids) marchOwners[id] = march;
        }

        /// <summary>Resolve only currently owned participants, preserving newer independent orders.</summary>
        private bool TryMarchUnit(FormationMarch march, int id, out int slot, out UnitState unit)
        {
            unit = default; slot = -1;
            if (!marchOwners.TryGetValue(id, out FormationMarch owner) || !ReferenceEquals(owner, march) ||
                !unitSlots.TryGetValue(id, out slot)) return false;
            unit = units[slot];
            return unit.OnField && unit.SquadMoveSpeed > 0 && unit.TargetId < 0 && unit.TrainingPartnerId < 0;
        }

        /// <summary>Translate a member's final offset to the current or next leader position.</summary>
        private static Position MarchSlot(FormationMarch march, UnitState leader, UnitState member, Position anchor)
        {
            var offset = new Position(member.Destination.X - leader.Destination.X,
                member.Destination.Z - leader.Destination.Z);
            offset = HeroFormationGeometry.RotateOffset(offset, march.ReferenceHeading, march.Heading);
            return new Position(anchor.X + offset.X, anchor.Z + offset.Z);
        }

        /// <summary>Keep formation assembly local, and never steer through impassable terrain.</summary>
        private bool CanAssembleAt(Position from, Position to)
        {
            if (!World.Clamp(to).Equals(to)) return false;
            const int maximumDistance = 24000;
            if (Math.Abs((long)from.X - to.X) + Math.Abs((long)from.Z - to.Z) > maximumDistance) return false;
            return navigation == null || navigation.HasDirectRoute(from, to,
                Math.Max(16, maximumDistance / navigation.CellSizeMillimeters + 2));
        }

        /// <summary>Only nearby trailing members may reduce the commander's march pace.
        /// Distant or already forward members keep their independent route.</summary>
        internal static bool NeedsLocalCatchup(Position member, Position slot, Position heading, int separation)
        {
            long dx = (long)slot.X - member.X, dz = (long)slot.Z - member.Z;
            long distance = dx * dx + dz * dz;
            int near = Math.Max(700, separation);
            int far = Math.Max(near * 4, 2800);
            return distance > (long)near * near && distance <= (long)far * far &&
                dx * heading.X + dz * heading.Z > 0;
        }

        /// <summary>Check whether a nominal front rank is lagging behind the commander along the march axis.</summary>
        internal static bool FrontRankBehindCommander(Position member,Position leader,Position slot,Position next,Position heading)
        {
            long slotForward=((long)slot.X-next.X)*heading.X+((long)slot.Z-next.Z)*heading.Z;
            long memberForward=((long)member.X-leader.X)*heading.X+((long)member.Z-leader.Z)*heading.Z;
            return slotForward>0 && memberForward<0;
        }

        /// <summary>Identify a nearby follower ahead of its assigned moving slot, with little lateral deviation.</summary>
        internal static bool AheadOfMarchSlot(Position member, Position slot, Position heading, int tolerance)
        {
            long x = (long)member.X - slot.X, z = (long)member.Z - slot.Z;
            long limit = (long)tolerance * HeroFormationGeometry.HeadingScale;
            long forward = x * heading.X + z * heading.Z;
            long lateral = x * heading.Z - z * heading.X;
            return forward > 0 && forward <= limit && Math.Abs(lateral) <= limit / 2;
        }

        /// <summary>Keep a moving formation without making the commander wait for exact slot assembly.
        /// Followers steer independently where the local formation slot is obstructed.
        /// A modest march-speed reserve allows slower members to catch up on clear ground.</summary>
        private void CoordinateFormationMarches()
        {
            if (formationMarches.Count == 0) return;
            finishedMarches.Clear();
            foreach (var pair in formationMarches)
            {
                FormationMarch march = pair.Value;
                if (!TryMarchUnit(march, pair.Key, out int leaderSlot, out UnitState leader))
                { finishedMarches.Add(pair.Key); continue; }

                int count = 1;
                bool arrived = leader.Position.Equals(leader.Destination);
                bool moving = leader.AttackWindup == 0 && !gateApproachUnits.Contains(leader.Id) &&
                    movementInput[leaderSlot].Speed > 0;
                bool needsCatchup = false, frontBehind=false, allArrived=arrived;
                Position next = MovementKernel.Advance(movementInput[leaderSlot]);
                moving &= !next.Equals(leader.Position);
                if (moving)
                    march.Heading = HeroFormationGeometry.TurnHeading(march.Heading,
                        HeroFormationGeometry.Heading(leader.Position, movementInput[leaderSlot].To));

                for (int i = 1; i < march.Ids.Length; i++)
                {
                    if (!TryMarchUnit(march, march.Ids[i], out _, out UnitState member)) continue;
                    count++;
                    allArrived &= member.Position.Equals(member.Destination);
                    if (!moving || member.AttackWindup > 0 || InStructureAttackRange(member) || gateApproachUnits.Contains(member.Id)) continue;
                    Position slot = MarchSlot(march, leader, member, next);
                    // Do not slow the commander for members separated by walls or distant routes.
                    int separation = HeroFormationGeometry.FormationRadius(leader, NativePlan != null) +
                        HeroFormationGeometry.FormationRadius(member, NativePlan != null);
                    if (NeedsLocalCatchup(member.Position,slot,march.Heading,separation) &&
                        CanAssembleAt(next,slot) && CanAssembleAt(member.Position,slot))
                    {
                        needsCatchup=true;
                        // Front ranks should be ahead of the leader, not merely behind a distant slot.
                        // A bounded slowdown, rather than a hard wait, lets the rank recover without gridlock.
                        if (FrontRankBehindCommander(member.Position,leader.Position,slot,next,march.Heading)) frontBehind=true;
                    }
                }
                if (count<2 || allArrived) { finishedMarches.Add(pair.Key); continue; }
                if (!moving) continue;

                if (needsCatchup)
                {
                    MovementInput input = movementInput[leaderSlot];
                    input.Speed = Math.Max(1,frontBehind ? input.Speed/2 : input.Speed*3/4);
                    movementInput[leaderSlot] = input;
                    next = MovementKernel.Advance(input);
                }

                for (int i = 1; i < march.Ids.Length; i++)
                {
                    if (!TryMarchUnit(march, march.Ids[i], out int slot, out UnitState member) ||
                        member.AttackWindup > 0 || InStructureAttackRange(member) || gateApproachUnits.Contains(member.Id)) continue;
                    Position destination = MarchSlot(march, leader, member, next);
                    // Do not pull followers to a lateral slot across a wall from the commander.
                    // Their normal routes remain active through narrow portals.
                    if (!CanAssembleAt(next, destination) || !CanAssembleAt(member.Position, destination)) continue;
                    int speed = GetUnitSpec(member).Speed;
                    if (navigation != null) speed = navigation.ScaleSpeed(member.Position, speed);
                    // A nearby follower keeps the local march pace instead of sprinting
                    // to every slightly rotated slot. Distant members retain catch-up speed.
                    int tolerance = Math.Max(1, LocalAvoidance.ClassicRadius(member, NativePlan != null));
                    // A small forward overshoot should be absorbed by the moving slot, not a U-turn.
                    if (AheadOfMarchSlot(member.Position, destination, march.Heading, tolerance))
                    {
                        movementInput[slot] = new MovementInput { From = member.Position, To = member.Position, Speed = 0 };
                        continue;
                    }
                    if (member.Position.DistanceSquared(destination) <= (long)tolerance * tolerance)
                        speed = Math.Min(speed, Math.Max(1, movementInput[leaderSlot].Speed));
                    Position step = MovementKernel.Advance(new MovementInput
                        { From = member.Position, To = destination, Speed = speed });
                    if (navigation != null && !navigation.CanTraverse(member.Position, step)) continue;
                    movementInput[slot] = new MovementInput { From = member.Position, To = destination, Speed = speed };
                }
            }
            foreach (int leader in finishedMarches)
            {
                FormationMarch march = formationMarches[leader];
                foreach (int id in march.Ids)
                    if (marchOwners.TryGetValue(id, out FormationMarch owner) && ReferenceEquals(owner, march))
                    { marchOwners.Remove(id); ClearSquadSpeed(id); }
                formationMarches.Remove(leader);
            }
        }
    }
}
