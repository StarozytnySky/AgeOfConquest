using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        private struct ExploreState { public Position Last, Rejected; public int LastProgress; public bool HasRejected; }
        private readonly SortedDictionary<int, ExploreState> explorers = new SortedDictionary<int, ExploreState>();
        private readonly List<int> explorationUpdates = new List<int>();
        private int explorationCursor;
        public bool IsExploring(int faction, int id) => OwnsLivingUnit(faction, id) && explorers.ContainsKey(id);

        /// <summary>Explore from an explicit starting point. Original UNIT_EXPLORE rejects a hero with an army.</summary>
        public bool QueueExplore(int faction, IReadOnlyList<int> ids, Position start)
        {
            if (!ClassicRules || benchmark || Fog == null || Result != MatchResult.Running || ids == null || !World.Contains(start)) return false;
            var valid = new SortedSet<int>();
            foreach (int id in ids) if (OwnsLivingUnit(faction, id) && CanExplore(units[unitSlots[id]])) valid.Add(id);
            if (valid.Count == 0) return false;
            int[] roster = new int[valid.Count]; valid.CopyTo(roster);
            orders.Add(new Order { Kind = OrderKind.Explore, Faction = faction, Members = roster, Destination = start }); return true;
        }
        private bool CanExplore(UnitState unit) => unit.OnField && !IsWaterUnit(unit.ClassId) && !IsFlyingAnimal(unit.ClassId) && unit.ClassId != ClassicUnitClass.Wagon &&
            (unit.ClassId != ClassicUnitClass.Hero || HeroMemberCount(unit.Faction, unit.Id) == 0);
        private void ApplyExploreOrder(Order order)
        {
            foreach (int id in order.Members)
            {
                if (!OwnsLivingUnit(order.Faction, id) || !CanExplore(units[unitSlots[id]])) continue;
                UnitState u = units[unitSlots[id]];
                Position start = order.Destination;
                if (navigation != null && !navigation.IsWalkable(start)) start = u.Position;
                CancelTactical(id); SuspendHeroFollow(id); ApplyMoveTo(id, start, 0);
                u = units[unitSlots[id]]; u.TacticalMode = TacticalOrderMode.Move; u.TacticalDestination = start; units[unitSlots[id]] = u;
                explorers[id] = new ExploreState { Last = u.Position, LastProgress = Tick };
            }
        }
        private void StopExploring(int id)
        {
            if (!explorers.Remove(id) || !unitSlots.TryGetValue(id, out int slot)) return;
            UnitState u = units[slot]; u.TacticalMode = TacticalOrderMode.None; u.Destination = u.Position; units[slot] = u;
        }
        /// <summary>Bound frontier searches to eight units per tick; maintain a stable fair cursor.</summary>
        private void AdvanceExplorers()
        {
            if (explorers.Count == 0 || Fog == null) return;
            explorationUpdates.Clear();
            foreach (var pair in explorers) if (pair.Key >= explorationCursor) { explorationUpdates.Add(pair.Key); if (explorationUpdates.Count == 8) break; }
            if (explorationUpdates.Count < 8) foreach (var pair in explorers)
            { if (pair.Key >= explorationCursor) break; explorationUpdates.Add(pair.Key); if (explorationUpdates.Count == 8) break; }
            foreach (int id in explorationUpdates)
            {
                if (!TryGetUnit(id, out UnitState u) || !CanExplore(u)) { StopExploring(id); continue; }
                ExploreState state = explorers[id];
                if (!u.Position.Equals(state.Last)) { state.Last = u.Position; state.LastProgress = Tick; }
                bool stalled = Tick - state.LastProgress >= 5 * TicksPerSecond;
                if (!u.Position.Equals(u.Destination) && !stalled) { explorers[id] = state; continue; }
                if (stalled) { state.Rejected = u.Destination; state.HasRejected = true; }
                if (!TryExploreFrontier(u, state, out Position destination)) { StopExploring(id); continue; }
                u.Destination = u.TacticalDestination = destination; u.TargetId = -1; u.AttackWindup = 0; u.PendingAttackTarget = -1;
                units[unitSlots[id]] = u;
                state.LastProgress = Tick; state.Last = u.Position; explorers[id] = state;
            }
            if (explorationUpdates.Count > 0) explorationCursor = explorationUpdates[explorationUpdates.Count - 1] + 1;
        }
        /// <summary>Find a nearby unexplored walkable cell without inspecting hidden opponents or resources.</summary>
        private bool TryExploreFrontier(UnitState unit, ExploreState state, out Position destination)
        {
            destination = default; int size = WorldFog.CellSize;
            int cx = World.XCell(unit.Position.X, size), cz = World.ZCell(unit.Position.Z, size);
            // Radius 24 limits a single search to at most 2400 cells. Remote disconnected frontiers remain a parity gate.
            for (int ring = 1; ring <= 24; ring++)
            {
                bool found = false; long best = long.MaxValue;
                for (int z = Math.Max(0, cz - ring); z <= Math.Min(Fog.Rows - 1, cz + ring); z++)
                for (int x = Math.Max(0, cx - ring); x <= Math.Min(Fog.Columns - 1, cx + ring);
                    x += Math.Abs(z - cz) == ring ? 1 : Math.Max(1, cx + ring - x))
                {
                    if (Math.Max(Math.Abs(x - cx), Math.Abs(z - cz)) != ring || Fog.At(unit.Faction, x, z) != FogState.Unexplored) continue;
                    Position p = World.Clamp(new Position(-World.HalfWidth + x * size + size / 2, -World.HalfDepth + z * size + size / 2));
                    if (state.HasRejected && p.Equals(state.Rejected) || navigation != null && !navigation.IsWalkable(p)) continue;
                    long score = unit.Position.DistanceSquared(p); if (score >= best) continue;
                    best = score; destination = p; found = true;
                }
                if (found) return true;
            }
            return false;
        }
    }
}
