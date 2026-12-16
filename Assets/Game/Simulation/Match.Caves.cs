using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Two cave orientations defined by the original Teleport_1 and Teleport_2 classes.</summary>
    public enum ClassicCaveFacing { SouthWest, SouthEast }

    /// <summary>Immutable authored cave endpoint. The destination is another index in the scenario's cave list.</summary>
    public readonly struct ClassicCaveDefinition
    {
        public readonly Position Position;
        public readonly int Destination;
        public readonly ClassicCaveFacing Facing;

        /// <summary>Create one linked cave endpoint without mutating map state.</summary>
        public ClassicCaveDefinition(Position position, int destination, ClassicCaveFacing facing)
        { Position = position; Destination = destination; Facing = facing; }
    }

    public sealed partial class Match
    {
        // Original class radius 200, exit vectors (+/-250,250), TelMinDist 20, TelFOV 120.
        public const int CaveRadius = 200 * ReferenceScale;
        public const int CaveCapacity = 10000;
        private const int CaveExitAxis = 250 * ReferenceScale;
        private sealed class CaveTravelPlan
        {
            public int Faction, Entrance, Commander = -1;
            public Position Approach;
            public readonly List<int> Members = new List<int>();
        }
        private ClassicCaveDefinition[] caves = Array.Empty<ClassicCaveDefinition>();
        private readonly List<CaveTravelPlan> cavePlans = new List<CaveTravelPlan>();
        private readonly Dictionary<int, CaveTravelPlan> caveTravelOwners = new Dictionary<int, CaveTravelPlan>();
        public int CaveCount => caves.Length;
        /// <summary>Read the authored immutable cave endpoint by its stable scenario index.</summary>
        public ClassicCaveDefinition CaveAt(int index) => caves[index];

        /// <summary>Validate authored endpoints. No caves are invented for an ordinary random map.</summary>
        private void InitializeCaves(ClassicMatchOptions options)
        {
            if (!ClassicRules || options == null || options.CaveCount == 0) return;
            caves = new ClassicCaveDefinition[options.CaveCount];
            for (int i = 0; i < caves.Length; i++)
            {
                ClassicCaveDefinition cave = options.CaveAt(i);
                if (!World.Contains(cave.Position) || navigation != null && !navigation.IsWalkable(cave.Position))
                    throw new ArgumentException("Each authored cave needs a walkable point inside the map.", nameof(options));
                caves[i] = cave;
            }
        }

        /// <summary>Expose only visible cave markers; the linked endpoint need not be explored before travel.</summary>
        public bool CanSeeCave(int faction, int index) => ValidPlayer(faction) && (uint)index < caves.Length &&
            (Fog == null || Fog.At(faction, caves[index].Position) == FogState.Visible);

        /// <summary>Land units can enter; ships, controlled wildlife and held units cannot use this candidate command.</summary>
        private bool CanTravelCave(int faction, int id) => OwnsLivingUnit(faction, id) &&
            TryGetUnit(id, out UnitState unit) && !IsWaterUnit(unit.ClassId) && !IsWildlife(unit.ClassId) && unit.ClassId != ClassicUnitClass.GGhost;

        /// <summary>Queue a complete owned land selection and include the living field members of any selected hero.</summary>
        public bool QueueCaveTravel(int faction, IReadOnlyList<int> ids, int index)
        {
            if (!ClassicRules || benchmark || Result != MatchResult.Running || ids == null || !CanSeeCave(faction, index) || IsEliminated(faction)) return false;
            var unique = new SortedSet<int>();
            foreach (int id in ids)
            {
                if (!CanTravelCave(faction, id)) continue;
                unique.Add(id);
                if (heroSquads.Find(id) is HeroSquadRoster.Squad squad)
                    foreach (int member in squad.Members)
                    {
                        if (!CanTravelCave(faction, member)) return false;
                        unique.Add(member);
                    }
                if (unique.Count > CaveCapacity) return false;
            }
            if (unique.Count == 0 || !TryCaveApproach(index,out _)) return false;
            var members = new int[unique.Count]; unique.CopyTo(members);
            orders.Add(new Order { Kind = OrderKind.CaveTravel, Faction = faction, TargetId = index, Members = members });
            return true;
        }

        /// <summary>Release one unit from its cave command on replacement, death or transfer.</summary>
        private void CancelCaveTravel(int id) => caveTravelOwners.Remove(id);

        /// <summary>Approach the authored entrance while preserving stable identities and hero membership.</summary>
        private void ApplyCaveTravel(Order order)
        {
            if (!CanSeeCave(order.Faction, order.TargetId) || IsEliminated(order.Faction)) return;
            foreach (int id in order.Members) if (!CanTravelCave(order.Faction, id)) return;
            if (!TryCaveApproach(order.TargetId,out Position entrance)) return;
            // A selected hero and its roster travel together; independent selected units
            // use their own entrance plans, rather than waiting for unrelated stragglers.
            var armyPlans = new Dictionary<int, CaveTravelPlan>();
            foreach (int id in order.Members)
            {
                int commander = heroSquads.Find(id) != null ? id : heroSquads.Commander(id);
                bool selectedArmy = commander >= 0 && Array.BinarySearch(order.Members, commander) >= 0;
                CaveTravelPlan plan;
                if (!selectedArmy || !armyPlans.TryGetValue(commander, out plan))
                {
                    plan = new CaveTravelPlan { Faction = order.Faction, Entrance = order.TargetId,
                        Approach = entrance, Commander = selectedArmy ? commander : -1 };
                    if (selectedArmy) armyPlans.Add(commander, plan);
                    cavePlans.Add(plan);
                }
                CancelTactical(id); SuspendHeroFollow(id); ApplyMoveTo(id, entrance, 0);
                int slot = unitSlots[id]; UnitState unit = units[slot];
                unit.TacticalMode = TacticalOrderMode.Move; unit.TacticalDestination = entrance; units[slot] = unit;
                plan.Members.Add(id); caveTravelOwners[id] = plan;
            }
        }

        /// <summary>Choose an integer-only candidate for the native exit vector and distance factor.
        /// Single-unit angles sample the documented 120-degree sector in 10-degree bins; group exits use its centerline.</summary>
        private Position CaveExitCenter(CaveTravelPlan plan, ClassicCaveDefinition exit)
        {
            uint sample = unchecked((uint)(plan.Members[0] + 1) * 747796405u + (uint)Tick * 2891336453u + (uint)(plan.Entrance + 1) * 277803737u + (uint)Environment.Seed);
            int factor = 20 + (int)(sample % 80);
            int axis = NativePlan == null ? 3536 + CaveExitAxis * factor / 100 :
                2210 + ((250 * 125 + 4) / 8) * factor / 100;
            int x = exit.Facing == ClassicCaveFacing.SouthWest ? -axis : axis;
            // Native source Y grows downward; authored world Z is its inverse.
            int z = NativePlan == null ? axis : -axis;
            if (plan.Members.Count == 1)
            {
                (int sin, int cos) = ((sample >> 8) % 12) switch
                {
                    0 => (-866,500), 1 => (-766,643), 2 => (-643,766), 3 => (-500,866),
                    4 => (-342,940), 5 => (-174,985), 6 => (0,1000), 7 => (174,985),
                    8 => (342,940), 9 => (500,866), 10 => (643,766), _ => (766,643)
                };
                int rotatedX = (x * cos - z * sin) / 1000;
                z = (x * sin + z * cos) / 1000; x = rotatedX;
            }
            return World.Clamp(new Position(exit.Position.X + x, exit.Position.Z + z));
        }

        /// <summary>Convert the original cave radius using the authored projection, not the generated-world scale.</summary>
        private int EffectiveCaveRadius => NativePlan == null ? CaveRadius : (200 * 125 + 4) / 8;

        /// <summary>Use the exact entrance if free, or a bounded free candidate inside its source radius.</summary>
        private bool TryCaveApproach(int index,out Position approach)
        {
            approach=caves[index].Position;
            if (navigation==null || navigation.IsWalkable(approach)) return true;
            return NativePlan!=null && TryNativePlacement(approach,approach,EffectiveCaveRadius,out approach);
        }

        /// <summary>Finish an interrupted or blocked command without changing position or leaving an orphan plan.</summary>
        private void FinishCaveTravel(CaveTravelPlan plan)
        {
            foreach (int id in plan.Members)
                if (caveTravelOwners.TryGetValue(id, out CaveTravelPlan current) && current == plan && TryGetUnit(id, out UnitState unit))
                { caveTravelOwners.Remove(id); ApplyMoveTo(id, unit.Position, 0); }
        }

        /// <summary>Allow an army member touching the entrance to join the transfer without requiring overlapping bodies.</summary>
        private bool ReachedCaveEntrance(UnitState unit, Position entrance, bool army)
        {
            if (unit.Position.Equals(entrance)) return true;
            if (!army) return false;
            int radius = Math.Min(EffectiveCaveRadius, Math.Max(1, LocalAvoidance.ClassicRadius(unit, NativePlan != null)));
            return unit.Position.DistanceSquared(entrance) <= (long)radius * radius &&
                (navigation == null || navigation.HasDirectRoute(unit.Position, entrance, 16));
        }

        /// <summary>Resolve a group once every remaining member has reached the entrance; relocate before rebuilding the spatial grid.</summary>
        private void ResolveCaveTravel()
        {
            for (int index = 0; index < cavePlans.Count;)
            {
                CaveTravelPlan plan = cavePlans[index];
                int keep = 0; bool ready = true;
                Position entrance = plan.Approach;
                if (NativePlan!=null && !navigation.IsWalkable(entrance))
                { FinishCaveTravel(plan); cavePlans.RemoveAt(index); continue; }
                for (int member = 0; member < plan.Members.Count; member++)
                {
                    int id = plan.Members[member];
                    if (!caveTravelOwners.TryGetValue(id, out CaveTravelPlan current) || current != plan) continue;
                    if (!CanTravelCave(plan.Faction, id)) { caveTravelOwners.Remove(id); continue; }
                    UnitState unit = units[unitSlots[id]];
                    if (!unit.Destination.Equals(entrance)) { caveTravelOwners.Remove(id); continue; }
                    plan.Members[keep++] = id;
                    if (!ReachedCaveEntrance(unit, entrance, plan.Commander >= 0)) ready = false;
                }
                if (keep < plan.Members.Count) plan.Members.RemoveRange(keep, plan.Members.Count - keep);
                if (keep == 0) { cavePlans.RemoveAt(index); continue; }
                // Do not teleport an abandoned army after the commander explicitly cancels travel.
                if (plan.Commander >= 0 && plan.Members.BinarySearch(plan.Commander) < 0)
                { FinishCaveTravel(plan); cavePlans.RemoveAt(index); continue; }
                if (!ready) { index++; continue; }
                ClassicCaveDefinition exit = caves[caves[plan.Entrance].Destination];
                Position desired = CaveExitCenter(plan, exit);
                var slots = FormationSlots.Find(World, navigation, desired, keep, true);
                bool valid = slots.Count == keep;
                // Do not turn a blocked exit or oversized army into a teleport to a distant free cell.
                foreach (Position slot in slots)
                    if (slot.DistanceSquared(desired) > 20000L * 20000 || slot.DistanceSquared(exit.Position) < (long)EffectiveCaveRadius * EffectiveCaveRadius)
                    { valid = false; break; }
                if (!valid) { FinishCaveTravel(plan); cavePlans.RemoveAt(index); continue; }
                for (int i = 0; i < keep; i++)
                {
                    int id = plan.Members[i], slot = unitSlots[id]; UnitState unit = units[slot];
                    int before = World.ChunkAt(unit.Position), after = World.ChunkAt(slots[i]);
                    if (before != after)
                    {
                        chunkPopulation[before * PlayerCount + unit.Faction]--;
                        chunkPopulation[after * PlayerCount + unit.Faction]++;
                    }
                    caveTravelOwners.Remove(id); unit.Position = unit.Destination = unit.TacticalDestination = slots[i];
                    unit.TacticalMode = TacticalOrderMode.None; unit.SquadMoveSpeed = 0;
                    unit.TargetId = unit.PendingAttackTarget = -1; unit.AttackWindup = 0; units[slot] = unit;
                    if (routeHints != null) routeHints[slot] = default;
                }
                foreach (int id in plan.Members)
                    if (heroSquads.Find(id) is HeroSquadRoster.Squad squad)
                    {
                        bool complete = true;
                        foreach (int member in squad.Members) if (plan.Members.BinarySearch(member) < 0) { complete = false; break; }
                        if (complete) ResumeHeroFollow(id, squad, true);
                    }
                cavePlans.RemoveAt(index);
            }
        }
    }
}
