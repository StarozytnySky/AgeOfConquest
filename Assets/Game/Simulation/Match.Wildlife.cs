using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public struct WildlifeState
    {
        public int Id, Health, ControlledUnit, PackId, NextDecisionTick, SpeedPercent, LastReleasedUnit, HuntAnimal, HuntUnit, NextHuntStrike;
        public ClassicUnitClass ClassId;
        public Position Position, Destination, Facing;
        public bool Grazing, LongDeerMovePending;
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

        /// <summary>Use the original group counts and sizes with a bounded provisional map placement algorithm.</summary>
        private void SeedWildlife(int seed)
        {
            uint random = unchecked((uint)seed ^ 0x9e3779b9u);
            int size = World.HalfWidth <= (UsesGeneratedSettlementLayout?72000:48000) ? 8192 : World.HalfWidth <= 96000 ? 16384 : 32768;
            int pack = 0;
            // RANDOMMAP/PLACEOBJECTS.XML: group count, members per group, minimum center distance and group distance.
            if (size == 8192)
            {
                SeedWildlifeGroups(ClassicUnitClass.Crow,1,2,3,6,2000,50,size,ref random,ref pack);
                SeedWildlifeGroups(ClassicUnitClass.Wolf,1,3,2,5,2000,100,size,ref random,ref pack);
                SeedWildlifeGroups(ClassicUnitClass.Eagle,1,3,1,2,1500,300,size,ref random,ref pack);
                SeedWildlifeGroups(ClassicUnitClass.Deer,3,5,2,4,1500,100,size,ref random,ref pack);
            }
            else if (size == 16384)
            {
                SeedWildlifeGroups(ClassicUnitClass.Crow,3,5,3,6,3000,50,size,ref random,ref pack);
                SeedWildlifeGroups(ClassicUnitClass.Wolf,5,10,2,5,2000,100,size,ref random,ref pack);
                SeedWildlifeGroups(ClassicUnitClass.Eagle,2,5,1,2,1500,300,size,ref random,ref pack);
                SeedWildlifeGroups(ClassicUnitClass.Deer,4,10,3,5,1500,100,size,ref random,ref pack);
            }
            else
            {
                SeedWildlifeGroups(ClassicUnitClass.Crow,8,20,3,6,3000,50,size,ref random,ref pack);
                SeedWildlifeGroups(ClassicUnitClass.Wolf,5,20,2,5,2000,100,size,ref random,ref pack);
                SeedWildlifeGroups(ClassicUnitClass.Eagle,5,15,1,2,1500,300,size,ref random,ref pack);
                SeedWildlifeGroups(ClassicUnitClass.Deer,10,20,3,5,1500,100,size,ref random,ref pack);
            }
        }

        /// <summary>Place complete groups or skip the site; never place terrestrial animals in blocked cells.</summary>
        private void SeedWildlifeGroups(ClassicUnitClass kind,int minimum,int maximum,int minGroup,int maxGroup,int distance,int memberDistance,int size,ref uint random,ref int pack)
        {
            int groups = minimum + (int)(NextPlacementRandom(ref random) % (uint)(maximum-minimum+1));
            int spacing = (int)(distance * 2L * World.HalfWidth / size);
            int offset = Math.Max(1,memberDistance * ReferenceScale);
            var centers = new List<Position>();
            var members = new List<Position>(maxGroup);
            for (int attempt = 0; attempt < groups*128 && centers.Count < groups; attempt++)
            {
                var center = new Position((int)(NextPlacementRandom(ref random) % (uint)(World.HalfWidth*2+1))-World.HalfWidth,
                    (int)(NextPlacementRandom(ref random) % (uint)(World.HalfDepth*2+1))-World.HalfDepth);
                bool clear = true;
                foreach (var other in centers) if (other.DistanceSquared(center) < (long)spacing*spacing) { clear = false; break; }
                if (!clear) continue;
                int count = minGroup + (int)(NextPlacementRandom(ref random) % (uint)(maxGroup-minGroup+1));
                if (wildlife.Count + count > WildlifeLimit) break;
                members.Clear();
                for (int member = 0; member < count; member++)
                {
                    var point = new Position(center.X + (member%3-1)*offset,center.Z + (member/3)*offset);
                    if (!World.Contains(point) || !IsFlyingAnimal(kind) && navigation != null && !navigation.IsWalkable(point)) { clear = false; break; }
                    foreach (var town in settlements) if (town.Position.DistanceSquared(point) < 8000L*8000 || UsesGeneratedSettlementLayout && GeneratedSettlementLayout.WithinPad(town.Position,town.Kind,point,1)) { clear = false; break; }
                    if (!clear) break;
                    members.Add(point);
                }
                // Commit only after validating every location, so a group is never partially committed.
                if (!clear) continue;
                foreach (var point in members) AddNeutralAnimal(kind,point,pack);
                centers.Add(center); pack++;
            }
        }
        private int AddNeutralAnimal(ClassicUnitClass kind,Position point,int pack = -1)
        {
            // Bound records without recycling stable wildlife identities.
            if (wildlife.Count >= WildlifeLimit) return -1;
            int index = wildlife.Count;
            wildlife.Add(new WildlifeState { Id = index, ClassId = kind, Position = point, Destination = point, Health = ClassicUnitCatalog.Get(kind).Health, ControlledUnit = -1, LastReleasedUnit = -1, HuntAnimal = -1, HuntUnit = -1, PackId = pack, NextDecisionTick = Tick + 1 + index % TicksPerSecond, SpeedPercent = 100 });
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
                    animal.LastReleasedUnit = id; animal.Health = unit.Health; animal.Grazing = animal.LongDeerMovePending = false; animal.HuntAnimal = animal.HuntUnit = -1; animal.Position = animal.Destination = unit.Position; animal.NextDecisionTick = Tick + TicksPerSecond;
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
                    if (animal.ClassId == ClassicUnitClass.Wolf) { SplitLargeWolfPack(ref animal); SelectWolfPrey(ref animal); }
                    if (animal.ClassId != ClassicUnitClass.Wolf || animal.HuntAnimal < 0 && animal.HuntUnit < 0) ChooseWildlifeDestination(ref animal);
                }
                if (animal.ClassId == ClassicUnitClass.Wolf && (animal.HuntAnimal >= 0 || animal.HuntUnit >= 0))
                    AdvanceWolfHunt(ref animal);
                if (animal.Neutral && animal.Wandering)
                {
                    int speed = Math.Max(1, ClassicUnitCatalog.Spec(animal.ClassId,NativePlan != null).Speed * animal.SpeedPercent / 100);
                    Position next = MovementKernel.Advance(new MovementInput { From = animal.Position, To = animal.Destination, Speed = speed });
                    if (!IsFlyingAnimal(animal.ClassId) && navigation != null && !navigation.HasDirectRoute(animal.Position,next,8))
                    { animal.Destination = animal.Position; animal.Grazing = false; }
                    else
                    {
                        animal.Facing = new Position(next.X-animal.Position.X,next.Z-animal.Position.Z);
                        animal.Position = next;
                        if (animal.Grazing && next.Equals(animal.Destination))
                        {
                            int maximum = ClassicUnitCatalog.Get(animal.ClassId).Health;
                            animal.Health = Math.Min(maximum,animal.Health + maximum/6);
                            animal.Grazing = false; animal.LongDeerMovePending = true;
                        }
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
                animal.Grazing = animal.LongDeerMovePending = false;
                if (WildlifeRoute(animal,flee)) { animal.Destination = flee; animal.SpeedPercent = 170; return; }
                // A blocked escape falls through to bounded alternate local directions.
                animal.Destination = animal.Position;
            }
            if (animal.ClassId == ClassicUnitClass.Wolf && TryArmedWildlifeThreat(animal.Position,sight,out Position armedThreat))
            {
                int dx = animal.Position.X-armedThreat.X, dz = animal.Position.Z-armedThreat.Z;
                long length = Math.Abs((long)dx)+Math.Abs((long)dz);
                if (length == 0) { dx = 1; length = 1; }
                Position escape = World.Clamp(new Position(animal.Position.X+(int)(dx*(long)sight*3/length),animal.Position.Z+(int)(dz*(long)sight*3/length)));
                animal.Destination = WildlifeRoute(animal,escape) ? escape : animal.Position;
                animal.SpeedPercent = 100; return;
            }
            if (animal.ClassId == ClassicUnitClass.Crow && animal.PackId >= 0 && !animal.Wandering)
            {
                for (int i = 0; i < animal.Id; i++)
                {
                    var bird = wildlife[i];
                    if (!bird.Neutral || bird.ClassId != ClassicUnitClass.Crow || bird.PackId != animal.PackId || !bird.Wandering || bird.Position.DistanceSquared(animal.Position) > (long)sight*sight) continue;
                    animal.Destination = World.Clamp(new Position(bird.Destination.X + (animal.Id-i)*50*ReferenceScale,bird.Destination.Z));
                    animal.SpeedPercent = 100; return;
                }
            }
            if (animal.ClassId == ClassicUnitClass.Wolf && animal.PackId >= 0)
            {
                for (int i = 0; i < animal.Id; i++)
                {
                    var leader = wildlife[i];
                    if (!leader.Neutral || leader.ClassId != animal.ClassId || leader.PackId != animal.PackId) continue;
                    if (!leader.Wandering && animal.Position.DistanceSquared(leader.Position) <= 50L*ReferenceScale*50*ReferenceScale)
                    {
                        int maximum = ClassicUnitCatalog.Get(animal.ClassId).Health;
                        animal.Health = Math.Min(maximum,animal.Health + maximum/3);
                        animal.Destination = animal.Position; animal.SpeedPercent = 100; return;
                    }
                    Position follow = World.Clamp(new Position(leader.Position.X+(animal.Id-i)*1200,leader.Position.Z-(animal.Id-i)*900));
                    if (WildlifeRoute(animal,follow)) { animal.Destination = follow; animal.SpeedPercent = 100; return; }
                    break;
                }
            }
            if (animal.Wandering) return;
            if (animal.ClassId == ClassicUnitClass.Deer)
            {
                ChooseDeerMove(ref animal,random); return;
            }
            // A stationary crow can rest before its next flight. Deer/wolves also pause rather than spin.
            if (animal.ClassId != ClassicUnitClass.Eagle && random % 4 == 0) return;
            int radius = animal.ClassId == ClassicUnitClass.Eagle ? 1000*ReferenceScale : sight;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                random = unchecked(random*1664525u+1013904223u);
                int dx = (int)(random % (uint)(radius*2+1))-radius;
                random = unchecked(random*1664525u+1013904223u);
                int dz = (int)(random % (uint)(radius*2+1))-radius;
                Position point = World.Clamp(new Position(animal.Position.X+dx,animal.Position.Z+dz));
                if (!WildlifeRoute(animal,point) || point.Equals(animal.Position)) continue;
                animal.Destination = point; animal.SpeedPercent = 100;
                return;
            }
        }

        /// <summary>Alternate native short grazing and longer deer movement. Eight deterministic headings approximate native random rotation.</summary>
        private void ChooseDeerMove(ref WildlifeState animal,uint random)
        {
            bool longMove = animal.LongDeerMovePending;
            int length = (longMove ? 225 + (int)(random % 150) : 15 + (int)(random % 50)) * ReferenceScale;
            int diagonal = length*707/1000;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                int heading = ((int)(random % 8) + attempt) % 8;
                int dx = heading == 0 ? length : heading == 4 ? -length : heading == 1 || heading == 7 ? diagonal : heading == 3 || heading == 5 ? -diagonal : 0;
                int dz = heading == 2 ? length : heading == 6 ? -length : heading == 1 || heading == 3 ? diagonal : heading == 5 || heading == 7 ? -diagonal : 0;
                var target = World.Clamp(new Position(animal.Position.X+dx,animal.Position.Z+dz));
                if (target.Equals(animal.Position) || !WildlifeRoute(animal,target)) continue;
                animal.Destination = target; animal.SpeedPercent = longMove ? 150 : 7;
                animal.Grazing = !longMove; animal.LongDeerMovePending = false; return;
            }
        }

        /// <summary>Find a nearby armed land unit; native predator engagement is still a separate mechanic.</summary>
        private bool TryArmedWildlifeThreat(Position position,int sight,out Position threat)
        {
            threat = default; long best = (long)sight*sight; int target = -1;
            if (useSpatialGrid) grid.CollectWithin(units,position,sight,wildlifeNearbySlots);
            int count = useSpatialGrid ? wildlifeNearbySlots.Count : units.Count;
            for (int i = 0; i < count; i++)
            {
                var unit = units[useSpatialGrid ? wildlifeNearbySlots[i] : i];
                if (!unit.OnField || unit.RitualHidden || IsWaterUnit(unit.ClassId) || IsWildlife(unit.ClassId) || unit.ClassId == ClassicUnitClass.Legacy || ClassicUnitCatalog.Get(unit.ClassId).MaxAttack <= 1) continue;
                long distance = unit.Position.DistanceSquared(position);
                if (distance > best || (distance == best && target >= 0 && unit.Id >= target)) continue;
                best = distance; target = unit.Id; threat = unit.Position;
            }
            bool found = target >= 0;
            foreach (var building in structures)
            {
                if (!building.Alive || !building.Built || building.Kind != ClassicStructureKind.Tower) continue;
                long distance = building.Position.DistanceSquared(position);
                if (distance > best || distance == best && found) continue;
                best = distance; threat = building.Position; found = true;
            }
            foreach (var camp in teutonCamps)
            {
                long distance = camp.Position.DistanceSquared(position);
                if (distance > best || distance == best && found) continue;
                best = distance; threat = camp.Position; found = true;
            }
            return found;
        }

        /// <summary>Keep terrestrial wildlife on passable cells without adding unit-to-unit collision.</summary>
        private bool WildlifeRoute(WildlifeState animal,Position point) => IsFlyingAnimal(animal.ClassId) || navigation == null || navigation.HasDirectRoute(animal.Position,point,64);

        /// <summary>Compute the centroid of nearby threats as in the original deer script, using the current spatial index.</summary>
        private bool TryWildlifeThreat(Position position,int sight,out Position threat)
        {
            long limit = (long)sight*sight, sumX = 0, sumZ = 0; int threats = 0; threat = default;
            if (useSpatialGrid) grid.CollectWithin(units,position,sight,wildlifeNearbySlots);
            int count = useSpatialGrid ? wildlifeNearbySlots.Count : units.Count;
            for (int i = 0; i < count; i++)
            {
                var unit = units[useSpatialGrid ? wildlifeNearbySlots[i] : i];
                if (!unit.OnField || unit.RitualHidden || IsWaterUnit(unit.ClassId) || IsFlyingAnimal(unit.ClassId) || unit.ClassId == ClassicUnitClass.Deer) continue;
                long distance = unit.Position.DistanceSquared(position);
                if (distance <= limit) { sumX += unit.Position.X; sumZ += unit.Position.Z; threats++; }
            }
            for (int i = 0; i < wildlife.Count; i++)
            {
                var wolf = wildlife[i]; if (!wolf.Neutral || wolf.ClassId != ClassicUnitClass.Wolf) continue;
                long distance = wolf.Position.DistanceSquared(position);
                if (distance <= limit) { sumX += wolf.Position.X; sumZ += wolf.Position.Z; threats++; }
            }
            for (int i = 0; i < structures.Count; i++)
            {
                var building = structures[i]; if (!building.Alive) continue;
                long distance = building.Position.DistanceSquared(position);
                if (distance <= limit) { sumX += building.Position.X; sumZ += building.Position.Z; threats++; }
            }
            if (threats == 0) return false;
            threat = new Position((int)(sumX/threats),(int)(sumZ/threats)); return true;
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
