using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public struct WildlifeState
    {
        public int Id, Health, ControlledUnit, PackId, NextDecisionTick, SpeedPercent, LastReleasedUnit;
        public ClassicUnitClass ClassId;
        public Position Position, Destination, Facing;
        public bool Wandering => !Position.Equals(Destination);
        public bool Neutral => Health > 0 && ControlledUnit < 0;
    }

    public sealed partial class Match
    {
        public const int BeastControlSight = 1500, BeastControlToll = 2;
        private const int WildlifeLimit = 512;
        private readonly List<WildlifeState> wildlife = new List<WildlifeState>();
        private readonly Dictionary<int,int> controlledWildlife = new Dictionary<int,int>();
        private readonly List<int> wildlifeNearbySlots = new List<int>();
        public int WildlifeCount => wildlife.Count;
        public WildlifeState WildlifeAt(int index) => wildlife[index];
        public static bool IsWildlife(ClassicUnitClass id) => id == ClassicUnitClass.Wolf || id == ClassicUnitClass.Deer || IsFlyingAnimal(id);
        public static bool IsFlyingAnimal(ClassicUnitClass id) => id == ClassicUnitClass.Eagle || id == ClassicUnitClass.Crow;

        /// <summary>Seed a bounded neutral wildlife layer, outside the player-indexed simulation store. Placement is provisional.</summary>
        private void SeedWildlife(int seed)
        {
            uint random = unchecked((uint)seed + 1u);
            int packs = Math.Min(16,World.ChunkCount);
            for (int pack = 0; pack < packs; pack++)
            {
                ClassicUnitClass kind = (ClassicUnitClass)((int)ClassicUnitClass.Wolf + pack % 4);
                for (int attempt = 0; attempt < 32; attempt++)
                {
                    random = unchecked(random*1664525u+1013904223u);
                    int x = (int)(random % (uint)(World.HalfWidth*2+1))-World.HalfWidth;
                    random = unchecked(random*1664525u+1013904223u);
                    int z = (int)(random % (uint)(World.HalfDepth*2+1))-World.HalfDepth;
                    var center = new Position(x,z);
                    if (!IsFlyingAnimal(kind) && navigation != null && !navigation.IsWalkable(center)) continue;
                    bool nearTown = false;
                    foreach (var town in settlements) if (town.Position.DistanceSquared(center) < 8000L*8000) { nearTown = true; break; }
                    if (nearTown) continue;
                    for (int member = 0; member < (IsFlyingAnimal(kind) ? 1 : 3); member++)
                    {
                        Position point = World.Clamp(new Position(x+member*1200,z-member*900));
                        if (!IsFlyingAnimal(kind) && navigation != null && !navigation.IsWalkable(point)) continue;
                        AddNeutralAnimal(kind,point,pack);
                    }
                    break;
                }
            }
        }
        private int AddNeutralAnimal(ClassicUnitClass kind,Position point,int pack = -1)
        {
            // Bound records without recycling stable wildlife identities.
            if (wildlife.Count >= WildlifeLimit) return -1;
            int index = wildlife.Count;
            wildlife.Add(new WildlifeState { Id = index, ClassId = kind, Position = point, Destination = point, Health = ClassicUnitCatalog.Get(kind).Health, ControlledUnit = -1, LastReleasedUnit = -1, PackId = pack, NextDecisionTick = Tick + 1 + index % TicksPerSecond, SpeedPercent = 100 });
            return index;
        }
        /// <summary>Claim a nearby animal's visible same-class pack, or place an eagle when no neutral animal is nearby.</summary>
        private bool StartBeastControl(RitualPlan plan)
        {
            int radius = BeastControlSight*ReferenceScale;
            var candidates = new List<int>();
            for (int i = 0; i < wildlife.Count; i++)
                if (wildlife[i].Neutral && wildlife[i].Position.DistanceSquared(plan.Center) <= (long)radius*radius) candidates.Add(i);
            int chosen;
            if (candidates.Count == 0)
            {
                chosen = AddNeutralAnimal(ClassicUnitClass.Eagle,World.Clamp(new Position(plan.Center.X,plan.Center.Z+50*ReferenceScale)));
                if (chosen < 0) return false;
            }
            else chosen = candidates[(int)(unchecked((uint)Tick*1664525u+(uint)plan.Owner*1013904223u) % (uint)candidates.Count)];
            WildlifeState leader = wildlife[chosen];
            int sight = ClassicUnitCatalog.Get(leader.ClassId).Sight*ReferenceScale;
            for (int i = 0; i < wildlife.Count; i++)
            {
                WildlifeState animal = wildlife[i];
                if (!animal.Neutral || animal.ClassId != leader.ClassId || animal.Position.DistanceSquared(leader.Position) > (long)sight*sight) continue;
                if (!Spawn(plan.Owner,ClassicUnitCatalog.Get(animal.ClassId).Archetype,animal.Position,animal.ClassId)) continue;
                int id = nextUnitId-1, slot = unitSlots[id];
                UnitState unit = units[slot]; unit.Health = animal.Health; units[slot] = unit;
                animal.ControlledUnit = id; wildlife[i] = animal; controlledWildlife.Add(id,i); plan.Beasts.Add(i);
                // The native script sends the controlled group to the ritual site.
                Position destination = plan.Center;
                if (IsFlyingAnimal(animal.ClassId) || navigation == null || navigation.IsWalkable(destination))
                { ApplyMoveTo(id,destination,0); unit = units[slot]; unit.TacticalMode = TacticalOrderMode.Move; unit.TacticalDestination = destination; units[slot] = unit; }
            }
            return plan.Beasts.Count > 0;
        }
        /// <summary>Release the same wildlife records, preserving current health and position; no player-owned duplicate survives.</summary>
        private void ReleaseBeasts(RitualPlan plan)
        {
            foreach (int index in plan.Beasts)
            {
                var animal = wildlife[index]; int id = animal.ControlledUnit;
                if (id < 0) continue;
                controlledWildlife.Remove(id); animal.ControlledUnit = -1;
                if (TryGetUnit(id,out UnitState unit) && unit.Alive)
                {
                    animal.LastReleasedUnit = id; animal.Health = unit.Health; animal.Position = animal.Destination = unit.Position; animal.NextDecisionTick = Tick + TicksPerSecond;
                    CancelTactical(id); DamageItemTarget(id,int.MaxValue);
                }
                else animal.Health = 0;
                wildlife[index] = animal;
            }
        }
        /// <summary>Presentation can distinguish release from death without retaining dead player entities.</summary>
        public bool WasWildlifeReleased(int unitId)
        {
            for (int i = 0; i < wildlife.Count; i++) if (wildlife[i].LastReleasedUnit == unitId) return true;
            return false;
        }
        private void MarkWildlifeDeath(UnitState unit)
        {
            if (!controlledWildlife.TryGetValue(unit.Id,out int index)) return;
            controlledWildlife.Remove(unit.Id);
            var animal = wildlife[index]; animal.Health = 0; animal.ControlledUnit = -1; animal.Position = animal.Destination = unit.Position; wildlife[index] = animal;
        }
        /// <summary>Advance neutral wildlife outside player arrays; only bounded, deterministic local decisions are made.
        /// Native deer/wolf/crow/eagle scripts guide the behavior; exact animation-state and predator logic remain open.</summary>
        private void AdvanceNeutralWildlife()
        {
            for (int i = 0; i < wildlife.Count; i++)
            {
                var animal = wildlife[i];
                if (!animal.Neutral) continue;
                if (Tick >= animal.NextDecisionTick)
                {
                    animal.NextDecisionTick = Tick + 2 * TicksPerSecond;
                    ChooseWildlifeDestination(ref animal);
                }
                if (animal.Wandering)
                {
                    int speed = Math.Max(1, ClassicUnitCatalog.Spec(animal.ClassId).Speed * animal.SpeedPercent / 100);
                    Position next = MovementKernel.Advance(new MovementInput { From = animal.Position, To = animal.Destination, Speed = speed });
                    if (!IsFlyingAnimal(animal.ClassId) && navigation != null && !navigation.HasDirectRoute(animal.Position,next,8))
                        animal.Destination = animal.Position;
                    else
                    {
                        animal.Facing = new Position(next.X-animal.Position.X,next.Z-animal.Position.Z);
                        animal.Position = next;
                    }
                }
                wildlife[i] = animal;
            }
        }

        /// <summary>Choose a local goal: deer flee threats, wolves follow their seeded pack leader, birds roam.</summary>
        private void ChooseWildlifeDestination(ref WildlifeState animal)
        {
            uint random = unchecked((uint)(animal.Id+1)*747796405u + (uint)Tick*2891336453u + 1u);
            int sight = ClassicUnitCatalog.Get(animal.ClassId).Sight * ReferenceScale;
            if (animal.ClassId == ClassicUnitClass.Deer && TryWildlifeThreat(animal.Position,sight,out Position threat))
            {
                int dx = animal.Position.X-threat.X, dz = animal.Position.Z-threat.Z;
                long length = Math.Abs((long)dx)+Math.Abs((long)dz);
                if (length == 0) { dx = 1; length = 1; }
                var flee = World.Clamp(new Position(animal.Position.X+(int)(dx*(long)sight*2/length),animal.Position.Z+(int)(dz*(long)sight*2/length)));
                if (WildlifeRoute(animal,flee)) { animal.Destination = flee; animal.SpeedPercent = 170; return; }
                // A blocked escape falls through to bounded alternate local directions.
                animal.Destination = animal.Position;
            }
            if (animal.ClassId == ClassicUnitClass.Wolf && animal.PackId >= 0)
            {
                for (int i = 0; i < animal.Id; i++)
                {
                    var leader = wildlife[i];
                    if (!leader.Neutral || leader.ClassId != animal.ClassId || leader.PackId != animal.PackId) continue;
                    Position follow = World.Clamp(new Position(leader.Position.X+(animal.Id-i)*1200,leader.Position.Z-(animal.Id-i)*900));
                    if (WildlifeRoute(animal,follow)) { animal.Destination = follow; animal.SpeedPercent = 100; return; }
                    break;
                }
            }
            if (animal.Wandering) return;
            // A stationary crow can rest before its next flight. Deer/wolves also pause rather than spin.
            if (animal.ClassId != ClassicUnitClass.Eagle && random % 4 == 0) return;
            int radius = animal.ClassId == ClassicUnitClass.Eagle ? 1000*ReferenceScale : animal.ClassId == ClassicUnitClass.Deer ? 375*ReferenceScale : sight;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                random = unchecked(random*1664525u+1013904223u);
                int dx = (int)(random % (uint)(radius*2+1))-radius;
                random = unchecked(random*1664525u+1013904223u);
                int dz = (int)(random % (uint)(radius*2+1))-radius;
                Position point = World.Clamp(new Position(animal.Position.X+dx,animal.Position.Z+dz));
                if (!WildlifeRoute(animal,point) || point.Equals(animal.Position)) continue;
                animal.Destination = point; animal.SpeedPercent = animal.ClassId == ClassicUnitClass.Deer ? 150 : 100;
                return;
            }
        }

        /// <summary>Keep terrestrial wildlife on passable cells without adding unit-to-unit collision.</summary>
        private bool WildlifeRoute(WildlifeState animal,Position point) => IsFlyingAnimal(animal.ClassId) || navigation == null || navigation.HasDirectRoute(animal.Position,point,64);

        /// <summary>Find a nearby potential threat using the current spatial index, not an all-army scan in normal play.</summary>
        private bool TryWildlifeThreat(Position position,int sight,out Position threat)
        {
            long best = (long)sight*sight; threat = default; bool found = false;
            if (useSpatialGrid) grid.CollectWithin(units,position,sight,wildlifeNearbySlots);
            int count = useSpatialGrid ? wildlifeNearbySlots.Count : units.Count;
            for (int i = 0; i < count; i++)
            {
                var unit = units[useSpatialGrid ? wildlifeNearbySlots[i] : i];
                if (!unit.OnField || unit.RitualHidden || IsWaterUnit(unit.ClassId) || IsFlyingAnimal(unit.ClassId) || unit.ClassId == ClassicUnitClass.Deer) continue;
                long distance = unit.Position.DistanceSquared(position);
                if (distance <= best) { best = distance; threat = unit.Position; found = true; }
            }
            for (int i = 0; i < wildlife.Count; i++)
            {
                var wolf = wildlife[i]; if (!wolf.Neutral || wolf.ClassId != ClassicUnitClass.Wolf) continue;
                long distance = wolf.Position.DistanceSquared(position);
                if (distance <= best) { best = distance; threat = wolf.Position; found = true; }
            }
            for (int i = 0; i < structures.Count; i++)
            {
                var building = structures[i]; if (!building.Alive) continue;
                long distance = building.Position.DistanceSquared(position);
                if (distance <= best) { best = distance; threat = building.Position; found = true; }
            }
            return found;
        }

        /// <summary>Fly directly across land or water with map-bound targets; native turning, altitude and hover patterns are not yet modeled.</summary>
        public bool QueueAnimalFlight(int faction,int id,Position destination)
        {
            if (Result != MatchResult.Running || !OwnsLivingUnit(faction,id) || !IsFlyingAnimal(units[unitSlots[id]].ClassId) || !World.Contains(destination)) return false;
            orders.Add(new Order { Kind = OrderKind.AnimalFlight, Faction = faction, UnitId = id, Destination = destination }); return true;
        }
        private void ApplyAnimalFlight(Order order)
        {
            if (!OwnsLivingUnit(order.Faction,order.UnitId) || !IsFlyingAnimal(units[unitSlots[order.UnitId]].ClassId) || !World.Contains(order.Destination)) return;
            int id = order.UnitId;
            CancelTactical(id); ApplyMoveTo(id,order.Destination,0);
            var unit = units[unitSlots[id]]; unit.TacticalMode = TacticalOrderMode.Move; unit.TacticalDestination = order.Destination; units[unitSlots[id]] = unit;
        }
    }
}
