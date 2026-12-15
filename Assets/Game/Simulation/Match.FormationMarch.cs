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
            /// <summary>Keep the order-time roster in stable identity order, with the leader first.</summary>
            public FormationMarch(int[] ids) { Ids = ids; }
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
            var march = new FormationMarch(ids);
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
        private static Position MarchSlot(UnitState leader, UnitState member, Position anchor) =>
            new Position(anchor.X + member.Destination.X - leader.Destination.X,
                anchor.Z + member.Destination.Z - leader.Destination.Z);

        /// <summary>Keep formation assembly local, and never steer through impassable terrain.</summary>
        private bool CanAssembleAt(Position from, Position to)
        {
            if (!World.Clamp(to).Equals(to)) return false;
            const int maximumDistance = 24000;
            if (Math.Abs((long)from.X - to.X) + Math.Abs((long)from.Z - to.Z) > maximumDistance) return false;
            return navigation == null || navigation.HasDirectRoute(from, to, 16);
        }

        /// <summary>Adjust the existing movement snapshot before the managed/Burst/ECS kernel runs.
        /// On clear ground assemble around the leader, then translate every slot by the same step.
        /// In a bottleneck or combat, retain ordinary safe routes and reform when space allows.</summary>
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
                bool assembling = false, canCoordinate = leader.AttackWindup == 0 && !gateApproachUnits.Contains(leader.Id);
                bool arrived = leader.Position.Equals(leader.Destination);
                Position next = MovementKernel.Advance(movementInput[leaderSlot]);
                for (int i = 1; i < march.Ids.Length; i++)
                {
                    if (!TryMarchUnit(march, march.Ids[i], out _, out UnitState member)) continue;
                    count++;
                    arrived &= member.Position.Equals(member.Destination);
                    if (!canCoordinate) continue;
                    if (member.AttackWindup > 0 || gateApproachUnits.Contains(member.Id)) { canCoordinate = false; continue; }
                    Position currentSlot = MarchSlot(leader, member, leader.Position);
                    if (!member.Position.Equals(currentSlot))
                    {
                        assembling = true;
                        if (!CanAssembleAt(member.Position, currentSlot)) canCoordinate = false;
                        if (canCoordinate && navigation != null)
                        {
                            int assemblySpeed = navigation.ScaleSpeed(member.Position, GetUnitSpec(member).Speed);
                            Position step = MovementKernel.Advance(new MovementInput { From = member.Position, To = currentSlot, Speed = assemblySpeed });
                            if (!navigation.CanTraverse(member.Position, step)) canCoordinate = false;
                        }
                    }
                    // A safe translation is required even if the group is currently assembling.
                    // This avoids waiting forever at a narrow passage where the next slot is blocked.
                    Position nextSlot = MarchSlot(leader, member, next);
                    if (!World.Clamp(nextSlot).Equals(nextSlot) ||
                        navigation != null && (!navigation.IsWalkable(currentSlot) || !navigation.CanTraverse(currentSlot, nextSlot)))
                        canCoordinate = false;
                }
                if (count < 2 || arrived) { finishedMarches.Add(pair.Key); continue; }
                if (!canCoordinate) continue;
                if (assembling)
                    movementInput[leaderSlot] = new MovementInput { From = leader.Position, To = leader.Position, Speed = 0 };
                for (int i = 1; i < march.Ids.Length; i++)
                {
                    if (!TryMarchUnit(march, march.Ids[i], out int slot, out UnitState member)) continue;
                    Position destination = MarchSlot(leader, member, assembling ? leader.Position : next);
                    int speed = assembling ? GetUnitSpec(member).Speed : movementInput[leaderSlot].Speed;
                    if (assembling && navigation != null)
                    {
                        speed = navigation.ScaleSpeed(member.Position, speed);
                    }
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
