using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        private readonly Dictionary<int, Position> catapultGroundTargets = new Dictionary<int, Position>();
        private readonly Dictionary<int, int> catapultUnitTargets = new Dictionary<int, int>();
        private readonly HashSet<int> stoppedCatapults = new HashSet<int>();
        private readonly Dictionary<int, int> catapultTargets = new Dictionary<int, int>();
        private readonly Dictionary<int, int> catapultAutoUnits = new Dictionary<int, int>();
        private readonly Dictionary<int, int> catapultAutoStructures = new Dictionary<int, int>();
        private readonly List<int> catapultEntryUpdates = new List<int>();
        public int CatapultCrewCount(int id) => catapultCrew.TryGetValue(id, out var crew) ? crew.Count : 0;
        /// <summary>Native build_catapult excludes heroes and large ships from eligible military builders.</summary>
        private bool CanBuildCatapult(int faction,int id) => OwnsLivingUnit(faction,id) &&
            ClassicProgression.Eligible(units[unitSlots[id]].ClassId) &&
            units[unitSlots[id]].ClassId != ClassicUnitClass.Hero &&
            !IsWaterUnit(units[unitSlots[id]].ClassId) && ClassicCombat.CanAttack(units[unitSlots[id]].ClassId);

        /// <summary>Find a connected free entry cell; the native GetEnterPoint implementation is not known.</summary>
        private bool TryCatapultApproach(Position origin, Position center, out Position approach)
        {
            approach = center;
            if (NativePlan == null || navigation == null) return true;
            if (navigation.IsWalkable(center) && navigation.AreStaticallyConnected(origin,center)) return true;
            return TryNativePlacement(center,origin,ClassicUnitCatalog.ReferenceDistance(80,true),out approach,origin);
        }

        /// <summary>Assign an entry approach without replacing the actual catapult identity.</summary>
        private void SetCatapultApproach(int id,int catapult,Position approach)
        {
            CancelTactical(id); SuspendHeroFollow(id); ApplyMoveTo(id,approach,0);
            var u = units[unitSlots[id]]; u.TacticalMode = TacticalOrderMode.Move;
            u.TacticalDestination = approach; units[unitSlots[id]] = u;
            catapultEntries[id] = catapult;
        }

        /// <summary>Assign at most ten nearest selected soldiers to a stationary catapult construction site.</summary>
        public bool QueueBuildCatapult(int faction, IReadOnlyList<int> ids, Position position)
        {
            if (!StructuresEnabled || Result != MatchResult.Running || !ValidPlayer(faction) || ids == null || !World.Clamp(position).Equals(position) || navigation != null && !navigation.IsWalkable(position)) return false;
            var builders = new List<int>();
            foreach (int id in ids) if (CanBuildCatapult(faction, id) && !catapultEntries.ContainsKey(id) && !builders.Contains(id) &&
                TryCatapultApproach(units[unitSlots[id]].Position,position,out _)) builders.Add(id);
            if (builders.Count < CatapultMinimumCrew) return false;
            builders.Sort((a,b) => { int compare = units[unitSlots[a]].Position.DistanceSquared(position).CompareTo(units[unitSlots[b]].Position.DistanceSquared(position)); return compare != 0 ? compare : a.CompareTo(b); });
            if (builders.Count > CatapultCapacity) builders.RemoveRange(CatapultCapacity, builders.Count - CatapultCapacity);
            orders.Add(new Order { Kind = OrderKind.BuildCatapult, Faction = faction, Members = builders.ToArray(), Destination = position }); return true;
        }
        /// <summary>Send additional soldiers to an existing friendly catapult without replacing its current crew.</summary>
        public bool QueueCatapultCrew(int faction, IReadOnlyList<int> ids, int catapult)
        {
            if (Result != MatchResult.Running || ids == null || !OwnsStructure(faction,catapult) || structures[catapult].Kind != ClassicStructureKind.Catapult || !structures[catapult].Alive || CatapultCrewCount(catapult) >= CatapultCapacity) return false;
            var candidates = new SortedSet<int>();
            foreach (int id in ids) if (CanBuildCatapult(faction,id) &&
                TryCatapultApproach(units[unitSlots[id]].Position,structures[catapult].Position,out _)) candidates.Add(id);
            if (candidates.Count == 0) return false;
            var members = new int[candidates.Count]; candidates.CopyTo(members);
            orders.Add(new Order { Kind = OrderKind.JoinCatapult, Faction = faction, TargetId = catapult, Members = members }); return true;
        }
        public bool QueueCatapultDisband(int faction, int id)
        {
            if (Result != MatchResult.Running || !OwnsStructure(faction,id) || structures[id].Kind != ClassicStructureKind.Catapult || !structures[id].Alive) return false;
            orders.Add(new Order { Kind = OrderKind.DisbandCatapult, Faction = faction, TargetId = id }); return true;
        }
        public bool QueueCatapultAttack(int faction, int id, int target)
        {
            if (Result != MatchResult.Running || !OwnsStructure(faction,id) || structures[id].Kind != ClassicStructureKind.Catapult || !structures[id].Built || !structures[id].Alive || !CanAttackStructure(faction,target) || !CatapultInRange(structures[id],structures[target].Position)) return false;
            orders.Add(new Order { Kind = OrderKind.CatapultAttack, Faction = faction, UnitId = id, TargetId = target }); return true;
        }
        /// <summary>Order sustained fire at a map point within the native minimum and maximum ranges.</summary>
        public bool QueueCatapultGround(int faction,int id,Position target)
        {
            if (!CanCommandCatapult(faction,id) || !World.Contains(target) || !CatapultInRange(structures[id],target)) return false;
            orders.Add(new Order { Kind = OrderKind.CatapultGround, Faction = faction, UnitId = id, Destination = target }); return true;
        }
        /// <summary>Track only a currently visible hostile unit; a lost target ends the explicit order.</summary>
        public bool QueueCatapultUnit(int faction,int id,int target)
        {
            if (!CanCommandCatapult(faction,id) || !TryGetUnit(target,out UnitState unit) || !CanSeeUnit(faction,unit) || !IsHostile(faction,unit.Faction) || !CatapultInRange(structures[id],unit.Position)) return false;
            orders.Add(new Order { Kind = OrderKind.CatapultUnit, Faction = faction, UnitId = id, TargetId = target }); return true;
        }
        /// <summary>Stop firing without cancelling already launched projectiles.</summary>
        public bool QueueCatapultStop(int faction,int id)
        {
            if (!CanCommandCatapult(faction,id)) return false;
            orders.Add(new Order { Kind = OrderKind.CatapultStop, Faction = faction, UnitId = id }); return true;
        }
        private bool CanCommandCatapult(int faction,int id) => Result == MatchResult.Running && OwnsStructure(faction,id) && structures[id].Kind == ClassicStructureKind.Catapult && structures[id].Built && structures[id].Alive;
        private void ClearCatapultTarget(int id)
        {
            catapultTargets.Remove(id); catapultGroundTargets.Remove(id); catapultUnitTargets.Remove(id);
            stoppedCatapults.Remove(id); catapultAutoUnits.Remove(id); catapultAutoStructures.Remove(id);
            CancelPendingCatapultShot(id);
        }
        private bool CatapultInRange(ClassicStructureState catapult, Position target)
        {
            long distance = catapult.Position.DistanceSquared(target);
            int minimum=ClassicUnitCatalog.ReferenceDistance(301,NativePlan!=null), maximum=ClassicUnitCatalog.ReferenceDistance(800,NativePlan!=null);
            return distance >= (long)minimum*minimum && distance <= (long)maximum*maximum;
        }
        private void ApplyCatapultOrder(Order order)
        {
            if (order.Kind == OrderKind.JoinCatapult)
            {
                int cat = order.TargetId;
                if (!OwnsStructure(order.Faction,cat) || structures[cat].Kind != ClassicStructureKind.Catapult || !structures[cat].Alive) return;
                int free = CatapultCapacity - CatapultCrewCount(cat);
                foreach (var pending in catapultEntries) if (pending.Value == cat) free--;
                if (free <= 0) return;
                Position position = structures[cat].Position;
                foreach (int member in order.Members)
                {
                    if (!CanBuildCatapult(order.Faction,member) || catapultEntries.ContainsKey(member) ||
                        !TryCatapultApproach(units[unitSlots[member]].Position,position,out var approach)) continue;
                    SetCatapultApproach(member,cat,approach);
                    if (--free == 0) break;
                }
                return;
            }
            if (order.Kind == OrderKind.DisbandCatapult)
            {
                if (!OwnsStructure(order.Faction,order.TargetId) || structures[order.TargetId].Kind != ClassicStructureKind.Catapult) return;
                ReleaseCatapult(order.TargetId); DamageStructure(order.TargetId,int.MaxValue); return;
            }
            if (order.Kind == OrderKind.CatapultGround || order.Kind == OrderKind.CatapultUnit || order.Kind == OrderKind.CatapultStop)
            {
                int id = order.UnitId;
                if (!CanCommandCatapult(order.Faction,id)) return;
                if (order.Kind == OrderKind.CatapultStop) { ClearCatapultTarget(id); stoppedCatapults.Add(id); return; }
                if (order.Kind == OrderKind.CatapultGround && World.Contains(order.Destination) && CatapultInRange(structures[id],order.Destination))
                { ClearCatapultTarget(id); catapultGroundTargets[id] = order.Destination; }
                else if (order.Kind == OrderKind.CatapultUnit && TryGetUnit(order.TargetId,out UnitState target) && CanSeeUnit(order.Faction,target) && IsHostile(order.Faction,target.Faction) && CatapultInRange(structures[id],target.Position))
                { ClearCatapultTarget(id); catapultUnitTargets[id] = target.Id; }
                return;
            }
            if (order.Kind == OrderKind.CatapultAttack)
            {
                int id = order.UnitId;
                if (OwnsStructure(order.Faction,id) && structures[id].Kind == ClassicStructureKind.Catapult && structures[id].Built && structures[id].Alive && CanAttackStructure(order.Faction,order.TargetId) && CatapultInRange(structures[id],structures[order.TargetId].Position)) { ClearCatapultTarget(id); catapultTargets[id] = order.TargetId; }
                return;
            }
            if (!StructuresEnabled || order.Members == null || navigation != null && !navigation.IsWalkable(order.Destination)) return;
            int count = 0; foreach (int id in order.Members) if (CanBuildCatapult(order.Faction,id) && !catapultEntries.ContainsKey(id) &&
                TryCatapultApproach(units[unitSlots[id]].Position,order.Destination,out _)) count++;
            if (count < CatapultMinimumCrew) return;
            int spacing = ClassicUnitCatalog.ReferenceDistance(80,NativePlan!=null);
            foreach (var s in structures) if (s.Alive && s.Position.DistanceSquared(order.Destination) < (long)spacing * spacing) return;
            int catapult = AddStructure(ClassicStructureKind.Catapult,-1,order.Faction,order.Destination,CatapultHealth,false);
            catapultCrew.Add(catapult,new List<int>(CatapultCapacity));
            foreach (int id in order.Members)
            {
                if (!CanBuildCatapult(order.Faction,id) || catapultEntries.ContainsKey(id) ||
                    !TryCatapultApproach(units[unitSlots[id]].Position,order.Destination,out var approach)) continue;
                SetCatapultApproach(id,catapult,approach);
            }
        }
        private void ResolveCatapultEntries()
        {
            if (catapultEntries.Count == 0) return;
            catapultEntryUpdates.Clear(); foreach (var pair in catapultEntries) catapultEntryUpdates.Add(pair.Key);
            foreach (int id in catapultEntryUpdates)
            {
                if (!catapultEntries.TryGetValue(id,out int target)) continue;
                var catapult = structures[target]; var crew = catapultCrew[target];
                if (!TryGetUnit(id,out UnitState u) || !CanBuildCatapult(u.Faction,id) || u.Faction != catapult.Owner ||
                    !catapult.Alive || !u.Destination.Equals(u.TacticalDestination) || crew.Count >= CatapultCapacity)
                { catapultEntries.Remove(id); continue; }
                if (NativePlan != null && navigation != null)
                {
                    if (!navigation.IsWalkable(u.Destination))
                    {
                        if (Tick % TicksPerSecond == 0 &&
                            TryCatapultApproach(u.Position,catapult.Position,out var alternative))
                            SetCatapultApproach(id,target,alternative);
                        continue;
                    }
                    int cell = navigation.CellSizeMillimeters;
                    if (World.XCell(u.Position.X,cell) != World.XCell(u.Destination.X,cell) ||
                        World.ZCell(u.Position.Z,cell) != World.ZCell(u.Destination.Z,cell)) continue;
                }
                else if (!u.Destination.Equals(catapult.Position) ||
                    u.Position.DistanceSquared(catapult.Position) > 2000L*2000) continue;
                EnterVehicle(id,-target-1,catapult.Position); crew.Add(id);
            }
        }
        private void ResolveCatapult(int id)
        {
            var catapult = structures[id]; var crew = catapultCrew[id];
            if (crew.Count == 0)
            {
                catapultAutoUnits.Remove(id); catapultAutoStructures.Remove(id);
                CancelPendingCatapultShot(id);
                catapultEmptyTicks[id] += TicksPerSecond/2;
                if (catapultEmptyTicks[id] > 20*TicksPerSecond) DamageStructure(id,CatapultHealth*CatapultDecayPercent/200);
                return;
            }
            catapultEmptyTicks[id] = 0;
            if (!catapult.Built)
            {
                catapult.Health = Math.Min(catapult.MaximumHealth,catapult.Health + CatapultHealth*CatapultBuildPercent*crew.Count/(CatapultCapacity*200));
                catapult.Built = catapult.Health == catapult.MaximumHealth; structures[id] = catapult; return;
            }
            if (catapult.ShotActionTick != 0 || Tick < structureFireTick[id] || stoppedCatapults.Contains(id)) return;
            if (catapultGroundTargets.TryGetValue(id,out Position ground))
            { BeginCatapultShot(catapult,ground,crew.Count); return; }
            if (catapultUnitTargets.TryGetValue(id,out int unitTarget))
            {
                if (TryGetUnit(unitTarget,out UnitState victim) && CanSeeUnit(catapult.Owner,victim) && IsHostile(catapult.Owner,victim.Faction) && CatapultInRange(catapult,victim.Position))
                { BeginCatapultShot(catapult,victim.Position,crew.Count); return; }
                ClearCatapultTarget(id); stoppedCatapults.Add(id); return;
            }
            if (catapultTargets.TryGetValue(id,out int explicitTarget) && (!CanAttackStructure(catapult.Owner,explicitTarget) || !CatapultInRange(catapult,structures[explicitTarget].Position)))
            { ClearCatapultTarget(id); stoppedCatapults.Add(id); return; }
            if (catapultAutoUnits.TryGetValue(id,out int retainedUnit))
            {
                if (TryGetUnit(retainedUnit,out UnitState retained) && CanSeeUnit(catapult.Owner,retained) && IsHostile(catapult.Owner,retained.Faction) && CatapultInRange(catapult,retained.Position))
                { BeginCatapultShot(catapult,retained.Position,crew.Count,true); return; }
                catapultAutoUnits.Remove(id);
                CancelPendingCatapultShot(id); catapult = structures[id];
            }
            if (catapultAutoStructures.TryGetValue(id,out int retainedStructure))
            {
                if (CanAttackStructure(catapult.Owner,retainedStructure) && !ShouldAvoidAutonomousOutpostAttack(retainedStructure) && CatapultInRange(catapult,structures[retainedStructure].Position))
                { BeginCatapultShot(catapult,structures[retainedStructure].Position,crew.Count,true); return; }
                catapultAutoStructures.Remove(id);
                CancelPendingCatapultShot(id); catapult = structures[id];
            }
            bool explicitOrder = catapultTargets.TryGetValue(id,out int target);
            if (!explicitOrder)
            {
                target = -1; long nearest = long.MaxValue;
                foreach (var s in structures)
                {
                    if (!CanAttackStructure(catapult.Owner,s.Id) || ShouldAvoidAutonomousOutpostAttack(s.Id) || !CatapultInRange(catapult,s.Position)) continue;
                    long distance = catapult.Position.DistanceSquared(s.Position); if (distance >= nearest) continue; nearest = distance; target = s.Id;
                }
            }
            if (target >= 0)
            {
                if (!explicitOrder) catapultAutoStructures[id] = target;
                BeginCatapultShot(catapult,structures[target].Position,crew.Count,!explicitOrder); return;
            }
            int unit = FindStructureTarget(catapult.Owner,catapult.Position,ClassicUnitCatalog.ReferenceDistance(301,NativePlan!=null),ClassicUnitCatalog.ReferenceDistance(800,NativePlan!=null));
            if (unit >= 0 && TryGetUnit(unit,out UnitState enemy))
            { catapultAutoUnits[id] = unit; BeginCatapultShot(catapult,enemy.Position,crew.Count,true); }
            else structureFireTick[id] = Tick + TicksPerSecond;
        }
        private void ReleaseCatapult(int id)
        {
            if (!catapultCrew.TryGetValue(id,out var crew)) return;
            foreach (int member in crew)
                if (TryGetUnit(member,out UnitState u) && u.Alive && u.VehicleHolder == -id-1)
                    ExitVehicle(member,structures[id].Position);
            crew.Clear(); ClearCatapultTarget(id);
        }
    }
}
