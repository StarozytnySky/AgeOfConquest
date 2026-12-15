using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        // This is a route-planning overlay, not a second collision grid. Actual gate state is
        // still decided by ResolveStructures, using the existing ownership and occupancy rules.
        internal sealed class AutomaticGateGraph
        {
            private readonly Dictionary<int, List<Connection>> edges = new Dictionary<int, List<Connection>>();
            private readonly Dictionary<int, Dictionary<int, Position[]>> fields = new Dictionary<int, Dictionary<int, Position[]>>();
            private readonly Queue<int> fieldOrder = new Queue<int>();
            private const int FieldCapacity = 32;

            private struct Connection
            {
                public int Other;
                public Position[] OtherApproaches;
            }

            /// <summary>Connect distinct physical regions around one removable gate panel.</summary>
            public void AddPassage(NavigationGrid navigation, Position[] approaches)
            {
                var byRegion = new SortedDictionary<int, List<Position>>();
                foreach (Position point in approaches)
                {
                    int region = navigation.PhysicalRegion(point);
                    if (region < 0) continue;
                    if (!byRegion.TryGetValue(region, out List<Position> points))
                        byRegion.Add(region, points = new List<Position>());
                    points.Add(point);
                }
                if (byRegion.Count < 2) return;
                var boundaries = new SortedDictionary<int, Position[]>();
                foreach (var pair in byRegion) boundaries.Add(pair.Key, pair.Value.ToArray());
                foreach (var from in boundaries)
                {
                    if (!edges.TryGetValue(from.Key, out List<Connection> list))
                        edges.Add(from.Key, list = new List<Connection>());
                    foreach (var to in boundaries)
                        if (from.Key != to.Key)
                            list.Add(new Connection { Other = to.Key, OtherApproaches = to.Value });
                }
            }

            /// <summary>Return an approach on the source side of the first conditional gate.
            /// Reverse fields are shared between units headed for the same physical region.</summary>
            public bool TryApproach(int source, int target, Position from, out Position approach)
            {
                approach = default;
                if (source == target || !edges.ContainsKey(source) || !edges.ContainsKey(target)) return false;
                if (!fields.TryGetValue(target, out Dictionary<int, Position[]> field))
                {
                    if (fields.Count >= FieldCapacity) fields.Remove(fieldOrder.Dequeue());
                    var distances = new Dictionary<int, int> { { target, 0 } };
                    var alternatives = new Dictionary<int, List<Position>>();
                    var pending = new Queue<int>();
                    pending.Enqueue(target);
                    while (pending.Count != 0)
                    {
                        int current = pending.Dequeue();
                        int distance = distances[current] + 1;
                        foreach (Connection connection in edges[current])
                        {
                            if (!distances.TryGetValue(connection.Other, out int known))
                            {
                                distances.Add(connection.Other, distance);
                                alternatives.Add(connection.Other, new List<Position>());
                                pending.Enqueue(connection.Other);
                                known = distance;
                            }
                            if (known != distance) continue;
                            // Retain every first-gate alternative on a shortest gate-count
                            // route, including parallel gates between the same two regions.
                            alternatives[connection.Other].AddRange(connection.OtherApproaches);
                        }
                    }
                    field = new Dictionary<int, Position[]> { { target, Array.Empty<Position>() } };
                    foreach (var alternative in alternatives)
                        field.Add(alternative.Key, alternative.Value.ToArray());
                    fields.Add(target, field); fieldOrder.Enqueue(target);
                }
                if (!field.TryGetValue(source, out Position[] choices) || choices.Length == 0) return false;
                long best = long.MaxValue;
                foreach (Position choice in choices)
                {
                    long distance = choice.DistanceSquared(from);
                    if (distance >= best) continue;
                    best = distance; approach = choice;
                }
                return best != long.MaxValue;
            }
        }

        private sealed class GateGraphCache
        {
            public int CheckedTick = -1, Revision = -1, OwnershipRevision = -1;
            public readonly List<int> Eligible = new List<int>();
            public readonly List<int> Scratch = new List<int>();
            public AutomaticGateGraph Graph;
        }

        private readonly Dictionary<int, GateGraphCache> automaticGateGraphs = new Dictionary<int, GateGraphCache>();
        private readonly HashSet<int> gateApproachUnits = new HashSet<int>();
        internal int AutomaticGateGraphBuildCount { get; private set; }

        /// <summary>Use the same activation radius as the existing automatic gate policy.</summary>
        private int AutomaticGateRange(int id) => HasNativeGatePanel(id)
            ? (350 * 125 + 4) / 8 : 350 * ReferenceScale;

        /// <summary>Plan a safe approach to a friendly automatic gate when physical navigation
        /// cannot reach the original destination. The actual destination is not changed.
        /// Hostile, manual-closed and unsupported native gates are not traversable portals.</summary>
        internal bool TryAutomaticGateApproach(int faction, Position from, Position goal, out Position approach)
        {
            approach = default;
            if (navigation == null || !ValidPlayer(faction) || IsEliminated(faction) || structures.Count == 0) return false;
            int source = navigation.PhysicalRegion(from), target = navigation.PhysicalRegion(goal);
            if (source < 0 || target < 0 || source == target) return false;
            return GetAutomaticGateGraph(faction).TryApproach(source, target, from, out approach);
        }

        /// <summary>Prove that a cargo route has a physical path or a friendly automatic-gate chain.
        /// Do not spend the per-tick waypoint budget on preflight validation.</summary>
        internal bool HasLandCargoRoute(int faction, Position from, Position goal)
        {
            if (navigation == null) return true;
            int region = navigation.PhysicalRegion(from);
            return region >= 0 && (region == navigation.PhysicalRegion(goal) ||
                TryAutomaticGateApproach(faction, from, goal, out _));
        }

        /// <summary>Reuse reverse gate fields across ticks while the exact eligible gate list,
        /// physical topology and exclusive panel ownership remain unchanged.</summary>
        private AutomaticGateGraph GetAutomaticGateGraph(int faction)
        {
            if (!automaticGateGraphs.TryGetValue(faction, out GateGraphCache cache))
                automaticGateGraphs.Add(faction, cache = new GateGraphCache());
            bool topologyChanged = cache.Revision != navigation.Revision ||
                cache.OwnershipRevision != navigation.ConditionalGateRevision;
            if (cache.CheckedTick == Tick && !topologyChanged && cache.Graph != null) return cache.Graph;
            cache.CheckedTick = Tick;
            cache.Scratch.Clear();
            for (int id = 0; id < structures.Count; id++)
            {
                ClassicStructureState gate = structures[id];
                if (gate.Kind != ClassicStructureKind.Gate || !gate.Alive || gate.GateOpen ||
                    (NativePlan != null && !HasNativeGatePanel(id)) ||
                    EffectiveGateMode(gate.GateMode, gate.GateOverrideUntilTick, Tick) != ClassicGateMode.Automatic) continue;
                int owner = StructureOwner(gate);
                if (!ValidPlayer(owner) || IsEliminated(owner) || (GateFriendlyMask(owner) & (1 << faction)) == 0) continue;
                cache.Scratch.Add(id);
            }
            bool same = cache.Eligible.Count == cache.Scratch.Count;
            for (int i = 0; same && i < cache.Eligible.Count; i++)
                same = cache.Eligible[i] == cache.Scratch[i];
            if (!topologyChanged && same && cache.Graph != null) return cache.Graph;
            cache.Revision = navigation.Revision;
            cache.OwnershipRevision = navigation.ConditionalGateRevision;
            cache.Eligible.Clear();
            cache.Eligible.AddRange(cache.Scratch);
            var graph = new AutomaticGateGraph();
            foreach (int id in cache.Eligible)
                foreach (Position[] passage in navigation.ConditionalGateApproaches(id, structures[id].Position, AutomaticGateRange(id)))
                    graph.AddPassage(navigation, passage);
            cache.Graph = graph;
            AutomaticGateGraphBuildCount++;
            return graph;
        }
    }
}
