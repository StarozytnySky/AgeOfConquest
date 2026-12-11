using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public struct WildlifeState
    {
        public int Id, Health, ControlledUnit;
        public ClassicUnitClass ClassId;
        public Position Position;
        public bool Neutral => Health > 0 && ControlledUnit < 0;
    }

    public sealed partial class Match
    {
        public const int BeastControlSight = 1500, BeastControlToll = 2;
        private const int WildlifeLimit = 512;
        private readonly List<WildlifeState> wildlife = new List<WildlifeState>();
        private readonly Dictionary<int,int> controlledWildlife = new Dictionary<int,int>();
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
                        AddNeutralAnimal(kind,point);
                    }
                    break;
                }
            }
        }
        private int AddNeutralAnimal(ClassicUnitClass kind,Position point)
        {
            // Bound records without recycling stable wildlife identities.
            if (wildlife.Count >= WildlifeLimit) return -1;
            int index = wildlife.Count;
            wildlife.Add(new WildlifeState { Id = index, ClassId = kind, Position = point, Health = ClassicUnitCatalog.Get(kind).Health, ControlledUnit = -1 });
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
                    animal.Health = unit.Health; animal.Position = unit.Position;
                    CancelTactical(id); DamageItemTarget(id,int.MaxValue);
                }
                else animal.Health = 0;
                wildlife[index] = animal;
            }
        }
        private void MarkWildlifeDeath(UnitState unit)
        {
            if (!controlledWildlife.TryGetValue(unit.Id,out int index)) return;
            controlledWildlife.Remove(unit.Id);
            var animal = wildlife[index]; animal.Health = 0; animal.ControlledUnit = -1; animal.Position = unit.Position; wildlife[index] = animal;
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
