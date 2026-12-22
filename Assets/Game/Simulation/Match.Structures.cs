using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    // The first five values intentionally match SettlementService.
    public enum ClassicStructureKind { Barracks, Blacksmith, Tavern, Arena, Religion, Wall, Gate, Tower, Shipyard, Catapult, SettlementCenter }
    public enum ClassicGateMode { Automatic, Open, Closed, TemporaryOpen, TemporaryClosed }

    /// <summary>Stable independent building identity. Settlement-linked structures inherit current ownership.</summary>
    public struct ClassicStructureState
    {
        public int Id, Site, Owner, Health, MaximumHealth;
        public ClassicStructureKind Kind;
        public Position Position, Aim;
        public int LastShotTick, AttackStartTick, ShotActionTick;
        public int CatapultFacing, TurnFrom, TurnSteps, TurnStartTick;
        public bool CatapultRotated;
        public Position ShotTarget;
        public int GateOverrideUntilTick, GateTransitionTick;
        public bool GateOpen, Built;
        internal int TownPartCode;
        public string TownSourceClass => TownPartCode == 0 ? null : ClassicTownPart.Get(TownPartCode).Name;
        public byte GeneratedSpan;
        public bool GeneratedAlongZ;
        public ClassicGateMode GateMode;
        public bool Alive => Health > 0;
    }

    public sealed partial class Match
    {
        public const int GateOverrideTicks = 10 * TicksPerSecond;
        public const int BuildingHealth = 5000, TowerHealth = 1500, CatapultHealth = 1000;
        public const int CatapultCapacity = 10, CatapultMinimumCrew = 1;
        public const int CatapultBuildPercent = 15, CatapultDecayPercent = 10;
        private const int ReferenceScale = ClassicUnitCatalog.MillimetersPerReferenceUnit;
        private const int RepairInterval = 2 * TicksPerSecond;
        private const int StructureRepairGold = 500; // Provisional service price, not a verified general repair command.
        private struct StructureAttack { public int Target, NextHit, StartTick, EndTick; public Position Approach; public bool CaptureAfter, Engaging; }
        private readonly List<ClassicStructureState> structures = new List<ClassicStructureState>();
        private readonly List<int> structureFireTick = new List<int>();
        private readonly List<int> structureRepairTick = new List<int>();
        private readonly List<int> catapultEmptyTicks = new List<int>();
        private readonly Dictionary<int, List<int>> catapultCrew = new Dictionary<int, List<int>>();
        private readonly SortedDictionary<int, int> catapultEntries = new SortedDictionary<int, int>();
        private readonly SortedDictionary<int, StructureAttack> structureAttacks = new SortedDictionary<int, StructureAttack>();
        private readonly List<int> structureUpdates = new List<int>();
        private int[,] serviceStructures;
        private int[] shipyardStructures, settlementCenters;
        public const int SettlementRepairGold = 500, SettlementRepairTicks = 60 * TicksPerSecond;
        public int SettlementCenterAt(int site) => settlementCenters != null && (uint)site < settlementCenters.Length ? settlementCenters[site] : -1;
        public int StructureCount => structures.Count;
        public ClassicStructureState StructureAt(int id) => structures[id];
        public bool StructuresEnabled => serviceStructures != null;

        /// <summary>Generate deterministic service locations and a small defensive perimeter sample on existing land.</summary>
        private void InitializeStructures(ProceduralTerrain terrain)
        {
            if (!InfrastructureEnabled) return;
            serviceStructures = new int[settlements.Count, ClassicResearch.ServiceCount];
            shipyardStructures = new int[settlements.Count];
            Array.Fill(shipyardStructures, -1);
            settlementCenters = new int[settlements.Count]; Array.Fill(settlementCenters,-1);
            var occupied = new HashSet<Position>();
            foreach (var site in settlements) occupied.Add(site.Position);
            for (int site = 0; site < settlements.Count; site++)
            {
                for (int service = 0; service < ClassicResearch.ServiceCount; service++) serviceStructures[site, service] = -1;
                var siteState = settlements[site];
                if (siteState.Kind != SettlementKind.Shipyard)
                {
                    Position building=UsesGeneratedSettlementLayout ? GeneratedSettlementLayout.CenterBuildingPosition(siteState.Position) : siteState.Position;
                    settlementCenters[site] = AddStructure(ClassicStructureKind.SettlementCenter,site,siteState.Owner,building,ClassicEconomy.IsOutpost(siteState.Kind) ? 10000 : BuildingHealth);
                    if (UsesGeneratedSettlementLayout && navigation!=null &&
                        !SetGeneratedStructureFootprint(settlementCenters[site],true))
                        throw new MapGenerationException("Reserved settlement center or village footprint is obstructed.");
                }
                if (!IsTownHall(siteState.Kind)) continue;
                Position center = siteState.Position;
                occupied.Add(center);
                if (UsesGeneratedSettlementLayout)
                {
                    InitializePlannedTown(site,siteState,occupied);
                    continue;
                }
                for (int service = 0; service < ClassicResearch.ServiceCount; service++)
                {
                    Position request = World.Clamp(new Position(center.X + (service - 2) * 2400, center.Z - 4000));
                    if (!TryStructurePlacement(request, center, occupied, out Position position)) continue;
                    serviceStructures[site, service] = AddStructure((ClassicStructureKind)service, site, settlements[site].Owner, position, BuildingHealth);
                }
                // Do not block a town centre or replace the authored map connectivity. These are sample independent fortifications.
                if (navigation == null || terrain == null || settlements[site].Kind != SettlementKind.Fortress) continue;
                for (int part = 0; part < 3; part++)
                {
                    Position request = World.Clamp(new Position(center.X + (part - 1) * 4000, center.Z + 6000));
                    int x = World.XCell(request.X, NavigationGrid.CellSize), z = World.ZCell(request.Z, NavigationGrid.CellSize);
                    Position position = navigation.GetCellCenter(x, z);
                    if (occupied.Contains(position) || !navigation.IsWalkable(position) || position.DistanceSquared(center) < 4000L * 4000) continue;
                    var kind = part == 0 ? ClassicStructureKind.Wall : part == 1 ? ClassicStructureKind.Gate : ClassicStructureKind.Tower;
                    if (kind != ClassicStructureKind.Tower && !CanBlockGeneratedStructureCell(x,z)) continue;
                    int id=AddStructure(kind, site, settlements[site].Owner, position, kind == ClassicStructureKind.Tower ? TowerHealth : BuildingHealth);
                    if (kind!=ClassicStructureKind.Tower) SetGeneratedStructureFootprint(id,true);
                    occupied.Add(position);
                }
            }
            if (terrain != null) InitializeNaval();
        }

        /// <summary>Build the whole planned town or fail explicitly; never scatter individual
        /// buildings into adjacent cells, incomplete walls or other settlement footprints.</summary>
        private void InitializePlannedTown(int site,SettlementState state,HashSet<Position> occupied)
        {
            int variant=state.HomeFaction < 0 ? site & 1 : (NationOf(state.HomeFaction)==Civilization.Roman ? 1 : 0);
            for (int service=0;service<ClassicResearch.ServiceCount;service++)
            {
                Position p=GeneratedSettlementLayout.ServicePosition(state.Position,service,variant | (site & 2),World.ClassicTowns);
                if (!occupied.Add(p) || navigation!=null && !navigation.IsWalkable(p))
                    throw new MapGenerationException("Reserved civic building anchor is obstructed.");
                int id=AddStructure((ClassicStructureKind)service,site,state.Owner,p,BuildingHealth);
                serviceStructures[site,service]=id;
                if (World.ClassicTowns)
                {
                    var serviceState = structures[id];
                    serviceState.TownPartCode = ClassicTownPart.Code(variant | (site & 2), service);
                    structures[id] = serviceState;
                }
                if (navigation!=null && !SetGeneratedStructureFootprint(id,true))
                    throw new MapGenerationException("Reserved service building footprint is obstructed.");
            }
            if (navigation==null) return;
            foreach (var piece in GeneratedSettlementLayout.Fortifications(state.Position,World.ClassicTowns ? variant | (site & 2) : site,World.ClassicTowns))
            {
                if (!occupied.Add(piece.Position)) throw new MapGenerationException("Reserved fortification anchor overlaps.");
                int id=AddStructure(piece.Kind,site,state.Owner,piece.Position,piece.Kind==ClassicStructureKind.Tower?TowerHealth:BuildingHealth);
                var structure=structures[id];
                structure.TownPartCode = piece.SourceCode;
                structure.GeneratedSpan=(byte)piece.Span; structure.GeneratedAlongZ=piece.AlongZ;
                // Neutral forts must remain enterable. Owned automatic gates close only through the usual policy.
                structure.GateOpen=piece.Kind==ClassicStructureKind.Gate;
                structures[id]=structure;
                if (!structure.GateOpen && !SetGeneratedStructureFootprint(id,true))
                    throw new MapGenerationException("Reserved fortification footprint is obstructed.");
            }
        }

        private bool TryStructurePlacement(Position request, Position center, HashSet<Position> occupied, out Position position)
        {
            position = request;
            if (navigation == null) return occupied.Add(position);
            int cx = World.XCell(request.X, NavigationGrid.CellSize), cz = World.ZCell(request.Z, NavigationGrid.CellSize);
            long best = long.MaxValue;
            for (int z = Math.Max(0, cz - 2); z <= Math.Min(navigation.DepthCells - 1, cz + 2); z++)
                for (int x = Math.Max(0, cx - 2); x <= Math.Min(navigation.WidthCells - 1, cx + 2); x++)
                {
                    Position candidate = navigation.GetCellCenter(x, z);
                    long distance = candidate.DistanceSquared(request);
                    if (distance >= best || occupied.Contains(candidate) || !navigation.IsWalkable(candidate) || candidate.DistanceSquared(center) < 2000L * 2000) continue;
                    best = distance; position = candidate;
                }
            return best != long.MaxValue && occupied.Add(position);
        }

        private int AddStructure(ClassicStructureKind kind, int site, int owner, Position position, int health, bool built = true)
        {
            int id = structures.Count;
            structures.Add(new ClassicStructureState { Id = id, Site = site, Owner = owner, Kind = kind, Position = position, Aim = position,
                Health = built ? health : 1, MaximumHealth = health, Built = built });
            structureFireTick.Add(0); structureRepairTick.Add(0); catapultEmptyTicks.Add(0);
            return id;
        }

        public int ServiceStructure(int site, SettlementService service) => StructuresEnabled && (uint)site < settlements.Count && (uint)service < ClassicResearch.ServiceCount ? serviceStructures[site, (int)service] : -1;
        private bool ServiceOperational(int site, SettlementService service)
        {
            int id = ServiceStructure(site, service);
            // Maps lacking room retain the previous logical service instead of becoming unplayable.
            return id < 0 ? NativePlan == null : structures[id].Alive;
        }
        private int StructureOwner(ClassicStructureState structure) => structure.Site >= 0 ? settlements[structure.Site].Owner : structure.Owner;
        public int StructureOwner(int id) => (uint)id < structures.Count ? StructureOwner(structures[id]) : -1;
        public bool CanSeeStructure(int faction, int id) => ValidPlayer(faction) && (uint)id < structures.Count &&
            (StructureOwner(id) == faction || Fog == null || Fog.At(faction, structures[id].Position) == FogState.Visible);
        private bool OwnsStructure(int faction, int id) => ValidPlayer(faction) && !IsEliminated(faction) && (uint)id < structures.Count && StructureOwner(id) == faction;

        /// <summary>Manual open/closed and automatic gate policies; actual closing waits for a vacant cell.</summary>
        /// <summary>Report gate command availability; only separately admitted authored gate experiments permit changes.</summary>
        public bool CanSetGateMode(int faction, int id) => (NativePlan == null || HasNativeGatePanel(id)) && Result == MatchResult.Running &&
            OwnsStructure(faction, id) && structures[id].Alive && structures[id].Kind == ClassicStructureKind.Gate;

        /// <summary>Queue a supported gate policy without bypassing the authored collision admission gate.</summary>
        public bool QueueGateMode(int faction, int id, ClassicGateMode mode)
        {
            if (!CanSetGateMode(faction,id) || (uint)mode > (uint)ClassicGateMode.TemporaryClosed) return false;
            orders.Add(new Order { Kind = OrderKind.GateMode, Faction = faction, TargetId = id, ExpectedItem = (int)mode }); return true;
        }
        public bool QueueStructureRepair(int faction, int id)
        {
            if (Result != MatchResult.Running || !CanRepairStructure(faction, id)) return false;
            orders.Add(new Order { Kind = OrderKind.StructureRepair, Faction = faction, TargetId = id }); return true;
        }
        /// <summary>Check repair ownership, local funds, damage and an existing repair job.</summary>
        public bool CanRepairStructure(int faction, int id) => OwnsStructure(faction, id) && structures[id].Site >= 0 &&
            structures[id].Health < structures[id].MaximumHealth && structureRepairTick[id] == 0 &&
            (structures[id].Kind != ClassicStructureKind.SettlementCenter || !ClassicEconomy.IsOutpost(settlements[structures[id].Site].Kind)) &&
            localEconomies[structures[id].Site].Gold >= StructureRepairPrice(id);

        private int StructureRepairPrice(int id) => structures[id].Kind == ClassicStructureKind.Tower ? 250 : StructureRepairGold;
        public bool CanRepairSettlement(int faction,int site) => CanRepairStructure(faction,SettlementCenterAt(site));
        public bool QueueSettlementRepair(int faction,int site) => QueueStructureRepair(faction,SettlementCenterAt(site));
        public int SettlementRepairRemaining(int faction,int site)
        {
            int id = SettlementCenterAt(site);
            return OwnsStructure(faction,id) ? Math.Max(0,structureRepairTick[id]-Tick) : 0;
        }

        /// <summary>Queue an attack on a currently visible hostile structure with stable unit identities.</summary>
        public bool QueueStructureAttack(int faction, IReadOnlyList<int> ids, int target)
        {
            if (Result != MatchResult.Running || !CanAttackStructure(faction, target) || ids == null) return false;
            var valid = new SortedSet<int>();
            foreach (int id in ids) if (OwnsLivingUnit(faction, id) && !IsWaterUnit(units[unitSlots[id]].ClassId) && ClassicCombat.CanAttack(units[unitSlots[id]].ClassId)) valid.Add(id);
            if (valid.Count == 0) return false;
            var roster = new int[valid.Count]; valid.CopyTo(roster);
            orders.Add(new Order { Kind = OrderKind.StructureAttack, Faction = faction, TargetId = target, Members = roster }); return true;
        }
        private bool CanAttackStructure(int faction, int target) => CanSeeStructure(faction, target) && structures[target].Alive &&
            (structures[target].Kind != ClassicStructureKind.SettlementCenter || structures[target].Health > 1) &&
            (IsHostile(faction, StructureOwner(target)) || StructureOwner(target) < 0 && structures[target].Kind == ClassicStructureKind.SettlementCenter && ClassicEconomy.IsOutpost(settlements[structures[target].Site].Kind));
        /// <summary>Autonomous siege leaves capturable outposts to infantry.</summary>
        private bool ShouldAvoidAutonomousOutpostAttack(int id)
        {
            var target=structures[id];
            return target.Kind==ClassicStructureKind.SettlementCenter && target.Site>=0 &&
                ClassicEconomy.IsOutpost(settlements[target.Site].Kind);
        }

        private void ApplyStructureOrder(Order order)
        {
            int id = order.TargetId;
            if (order.Kind == OrderKind.GateMode)
            {
                if (!CanSetGateMode(order.Faction,id)) return;
                var gate = structures[id];
                if (gate.Owner != order.Faction)
                {
                    gate.Owner = order.Faction; structureRepairTick[id] = 0;
                }
                gate.GateMode = (ClassicGateMode)order.ExpectedItem;
                gate.GateOverrideUntilTick = IsTemporaryGateMode(gate.GateMode) ? Tick + GateOverrideTicks : 0;
                structures[id] = gate;
                if (gate.GateMode != ClassicGateMode.Automatic)
                    SetGateOpen(id, gate.GateMode == ClassicGateMode.Open || gate.GateMode == ClassicGateMode.TemporaryOpen);
                return;
            }
            if (order.Kind == OrderKind.StructureRepair)
            {
                if (!CanRepairStructure(order.Faction, id)) return;
                int site = structures[id].Site; var economy = localEconomies[site]; economy.Gold -= StructureRepairPrice(id); localEconomies[site] = economy;
                structureRepairTick[id] = Tick + (structures[id].Kind == ClassicStructureKind.SettlementCenter ? SettlementRepairTicks : RepairInterval); return;
            }
            if (!CanAttackStructure(order.Faction, id)) return;
            foreach (int member in order.Members)
            {
                if (!OwnsLivingUnit(order.Faction, member)) continue;
                var unit = units[unitSlots[member]];
                if (IsWaterUnit(unit.ClassId) || !ClassicCombat.CanAttack(unit.ClassId)) continue;
                Position approach;
                if (order.Append && structures[id].Site >= 0)
                {
                    if (!TryCaptureApproach(unit.Position,structures[id].Site,out approach)) continue;
                }
                else if (!TryAssaultApproach(unit,id,out approach)) continue;
                CancelTactical(member); SuspendHeroFollow(member); ApplyMoveTo(member, approach, 0);
                unit = units[unitSlots[member]]; unit.TacticalMode = TacticalOrderMode.Move; unit.TacticalDestination = approach; units[unitSlots[member]] = unit;
                structureAttacks[member] = new StructureAttack { Target = id, Approach = approach, NextHit = Tick, CaptureAfter = order.Append };
            }
        }
        /// <summary>Use the same effective range for approach selection and the eventual structure strike.</summary>
        private int StructureAttackRange(UnitState unit,int target) =>
            Math.Max(GetUnitSpec(unit).Range,NavigationGrid.CellSize+500) +
            (IsGeneratedService(structures[target]) ?
                GeneratedSettlementLayout.ServiceRadiusX((int)structures[target].Kind)*NavigationGrid.CellSize+NavigationGrid.CellSize/2 :
                IsGeneratedCenter(structures[target]) ?
                    (IsTownHall(settlements[structures[target].Site].Kind)?2:1)*NavigationGrid.CellSize+NavigationGrid.CellSize/2 : 0);

        /// <summary>Use the accessible side of a closed gate for a strike, even when the opposite cell is closer.</summary>
        private bool TryAssaultApproach(UnitState unit, int target, out Position approach)
        {
            var building = structures[target];
            int range = StructureAttackRange(unit,target);
            if (building.Kind != ClassicStructureKind.Gate || building.GateOpen || navigation == null)
                return TryStructureApproach(unit.Position,building.Position,range,out approach);
            approach = unit.Position;
            if (unit.Position.DistanceSquared(building.Position) <= (long)range * range) return true;
            int size = navigation.CellSizeMillimeters;
            int radius = (range + size - 1) / size;
            int cx = World.XCell(building.Position.X,size), cz = World.ZCell(building.Position.Z,size);
            long best = long.MaxValue;
            for (int z = Math.Max(0,cz-radius); z <= Math.Min(navigation.DepthCells-1,cz+radius); z++)
                for (int x = Math.Max(0,cx-radius); x <= Math.Min(navigation.WidthCells-1,cx+radius); x++)
                {
                    if (navigation.IsBlocked(x,z)) continue;
                    Position candidate = navigation.GetCellCenter(x,z);
                    long distance = candidate.DistanceSquared(unit.Position);
                    if (distance >= best || candidate.DistanceSquared(building.Position) > (long)range * range ||
                        !HasLandCargoRoute(unit.Faction,unit.Position,candidate)) continue;
                    best = distance;
                    approach = candidate;
                }
            return best < long.MaxValue;
        }

        /// <summary>Never choose an authored approach outside the attacker's effective range.</summary>
        private bool TryStructureApproach(Position origin, Position center,int range,out Position approach)
        {
            approach = center;
            if (origin.DistanceSquared(center) <= (long)range * range &&
                (navigation == null || navigation.IsWalkable(origin))) { approach = origin; return true; }
            if (navigation == null) return true;
            if (NativePlan != null)
            {
                if (navigation.IsWalkable(center) && navigation.AreStaticallyConnected(origin,center)) return true;
                return TryNativePlacement(center,origin,range,out approach,origin);
            }
            if (navigation.IsWalkable(center)) return true;
            int cx = World.XCell(center.X, NavigationGrid.CellSize), cz = World.ZCell(center.Z, NavigationGrid.CellSize);
            long best = long.MaxValue;
            int radius = UsesGeneratedSettlementLayout ? Math.Min(8,Math.Max(1,(range+NavigationGrid.CellSize-1)/NavigationGrid.CellSize)) : 1;
            for (int z = Math.Max(0, cz - radius); z <= Math.Min(navigation.DepthCells - 1, cz + radius); z++)
                for (int x = Math.Max(0, cx - radius); x <= Math.Min(navigation.WidthCells - 1, cx + radius); x++)
                {
                    Position candidate = navigation.GetCellCenter(x,z); long distance = candidate.DistanceSquared(origin);
                    if (distance >= best || !navigation.IsWalkable(candidate) || candidate.DistanceSquared(center) > (long)range*range || UsesGeneratedSettlementLayout && !navigation.AreStaticallyConnected(origin,candidate)) continue;
                    best = distance; approach = candidate;
                }
            return best != long.MaxValue;
        }
        /// <summary>Identify the original ten-second gate overrides, distinct from permanent policies.</summary>
        public static bool IsTemporaryGateMode(ClassicGateMode mode) =>
            mode == ClassicGateMode.TemporaryOpen || mode == ClassicGateMode.TemporaryClosed;

        /// <summary>Return the remaining override time without exposing mutable gate state.</summary>
        public int GateOverrideRemaining(int id) => (uint)id < structures.Count &&
            structures[id].Alive && IsTemporaryGateMode(structures[id].GateMode)
            ? Math.Max(0, structures[id].GateOverrideUntilTick - Tick) : 0;

        /// <summary>Resolve expired manual actions back to the original automatic policy.</summary>
        public static ClassicGateMode EffectiveGateMode(ClassicGateMode mode, int until, int tick) =>
            IsTemporaryGateMode(mode) && tick >= until ? ClassicGateMode.Automatic : mode;

        /// <summary>Do not close or restore a generated fortification over a living land occupant.</summary>
        private bool CanBlockGeneratedStructureCell(int x,int z)
        {
            if (navigation==null || NativePlan!=null || navigation.IsStaticBlocked(x,z)) return false;
            for (int i=0;i<units.Count;i++)
            {
                var unit=units[i];
                if (unit.OnField && !IsWaterUnit(unit.ClassId) && !IsFlyingAnimal(unit.ClassId) &&
                    navigation.Contains(x,z,unit.Position)) return false;
            }
            foreach (var animal in wildlife)
                if (animal.Neutral && !IsFlyingAnimal(animal.ClassId) && navigation.Contains(x,z,animal.Position)) return false;
            foreach (var camp in teutonCamps)
                foreach (var troop in camp.Troops)
                    if (troop.Alive && troop.Outside && navigation.Contains(x,z,troop.Position)) return false;
            return true;
        }

        /// <summary>Whether this structure owns the procedural civic collision envelope.</summary>
        private bool IsGeneratedService(ClassicStructureState structure) =>
            UsesGeneratedSettlementLayout && NativePlan==null && structure.Site>=0 &&
            (uint)structure.Kind < ClassicResearch.ServiceCount;

        /// <summary>Identify the physical center owned by an original generated settlement.</summary>
        private bool IsGeneratedCenter(ClassicStructureState structure) =>
            UsesGeneratedSettlementLayout && NativePlan==null && structure.Site>=0 &&
            structure.Kind==ClassicStructureKind.SettlementCenter;

        /// <summary>The road, garrison and logistics anchor is the walkable main entrance.</summary>
        public bool TryGeneratedCenterEntrance(int site,out Position entrance)
        {
            entrance=default;
            int id=SettlementCenterAt(site);
            if ((uint)id>=structures.Count || !IsGeneratedCenter(structures[id])) return false;
            entrance=settlements[site].Position;
            return navigation==null || navigation.IsWalkable(entrance);
        }

        /// <summary>Inspect the precise physical claim of a generated civic building.</summary>
        public int[] GeneratedCivicFootprint(int id)
        {
            if ((uint)id>=structures.Count) return Array.Empty<int>();
            var structure=structures[id];
            if (IsGeneratedCenter(structure))
            {
                var site=settlements[structure.Site];
                return new List<int>(GeneratedSettlementLayout.CenterFootprint(World,site.Position,site.Kind,structure.Site)).ToArray();
            }
            if (structure.TownPartCode != 0 && IsGeneratedService(structure))
                return ClassicTownPart.Get(structure.TownPartCode).Cells(World,
                    GeneratedSettlementLayout.CenterBuildingPosition(settlements[structure.Site].Position));
            if (IsGeneratedService(structure))
                return new List<int>(GeneratedSettlementLayout.BuildingReservation(World,structure.Position,
                    GeneratedSettlementLayout.ServiceRadiusX((int)structure.Kind),GeneratedSettlementLayout.ServiceRadiusCells)).ToArray();
            return Array.Empty<int>();
        }

        /// <summary>Test the planned cell envelope without confusing the public doorway with a solid building.</summary>
        public bool ContainsGeneratedCivicFootprint(int structureId,Position point)
        {
            if ((uint)structureId>=structures.Count || !World.Contains(point)) return false;
            var structure=structures[structureId];
            if (!structure.Alive || structure.Position.DistanceSquared(point)>18000L*18000) return false;
            int width=World.Columns(ProceduralTerrain.Step);
            int cell=World.ZCell(point.Z,ProceduralTerrain.Step)*width+World.XCell(point.X,ProceduralTerrain.Step);
            foreach (int claimed in GeneratedCivicFootprint(structureId))
                if (claimed==cell) return true;
            return false;
        }

        /// <summary>Return the deterministic service entrance used by recruitment and inspection.</summary>
        public bool TryGeneratedServiceEntrance(int id,out Position entrance)
        {
            entrance=default;
            if ((uint)id>=structures.Count || !IsGeneratedService(structures[id]) || !structures[id].Alive) return false;
            var structure=structures[id];
            entrance=GeneratedSettlementLayout.ServiceEntrance(World,settlements[structure.Site].Position,structure.Position,(int)structure.Kind);
            return navigation==null || navigation.IsWalkable(entrance);
        }

        /// <summary>Replace only this generated structure's own dynamic claim. Debug obstacles remain independent.</summary>
        internal bool SetGeneratedStructureFootprint(int id,bool blocked)
        {
            if (NativePlan!=null || navigation==null || (uint)id>=structures.Count) return false;
            var structure=structures[id];
            if (structure.Kind!=ClassicStructureKind.Wall && structure.Kind!=ClassicStructureKind.Gate &&
                !(structure.Kind==ClassicStructureKind.Tower && structure.GeneratedSpan>0) && !IsGeneratedService(structure) && !IsGeneratedCenter(structure)) return false;
            if (!blocked)
            {
                navigation.ReplaceDynamicFootprint(id,Array.Empty<int>());
                return true;
            }
            int[] cells=IsGeneratedService(structure) || IsGeneratedCenter(structure) ?
                GeneratedCivicFootprint(id) :
                structure.TownPartCode != 0 ? ClassicTownPart.Get(structure.TownPartCode).Cells(World,
                    GeneratedSettlementLayout.CenterBuildingPosition(settlements[structure.Site].Position)) :
                GeneratedSettlementLayout.Footprint(World,navigation.CellSizeMillimeters,structure.Position,
                Math.Max(1,(int)structure.GeneratedSpan),structure.GeneratedAlongZ);
            foreach (int cell in cells)
                if (!CanBlockGeneratedStructureCell(cell%navigation.WidthCells,cell/navigation.WidthCells)) return false;
            navigation.ReplaceDynamicFootprint(id,cells);
            return true;
        }

        /// <summary>Change gate state only when its independent collision claim is accepted.</summary>
        private void SetGateOpen(int id, bool open)
        {
            var gate = structures[id];
            if (navigation == null || gate.GateOpen == open) return;
            if (NativePlan != null)
            {
                if (!TrySetNativeGatePanel(id,open)) return;
            }
            else
            {
                if (!SetGeneratedStructureFootprint(id,!open)) return;
                gate.GateOpen = open; structures[id] = gate;
            }
            gate = structures[id]; gate.GateTransitionTick = Tick; structures[id] = gate;
            // Both native gate families resolve to the same original WAVs.
            if (gate.Alive && CanSeeStructure(0,id)) RecordClassicEffectAudio(gate.Position,open?"ggateopen":"ggateclose");
        }
        private void DamageStructure(int id, int amount)
        {
            var building = structures[id]; if (!building.Alive || amount <= 0) return;
            // Central buildings retain a repairable minimum until native destruction/ownership semantics are established.
            building.Health = Math.Max(building.Kind == ClassicStructureKind.SettlementCenter ? 1 : 0, building.Health - amount); structures[id] = building;
            if (building.Alive) return;
            if (building.Kind == ClassicStructureKind.Gate)
            {
                building.GateMode = ClassicGateMode.Automatic; building.GateOverrideUntilTick = 0;
                structures[id] = building; SetGateOpen(id, true);
            }
            else if ((building.Kind == ClassicStructureKind.Wall || building.Kind==ClassicStructureKind.Tower && building.GeneratedSpan>0 || IsGeneratedService(building)) && navigation != null && NativePlan == null)
                SetGeneratedStructureFootprint(id,false);
            if (building.Kind == ClassicStructureKind.Catapult)
            {
                int direction = TryCatapultTurnPose(building,Tick,out int from,out _,out _) ? from : building.CatapultFacing;
                RecordWorldEffect(building.Position,ClassicWorldEffectKind.CatapultDestroyed,StructureOwner(building),
                    CatapultDirectionVector(direction));
                ReleaseCatapult(id);
            }
        }
        /// <summary>Building assaults normally own the weapon; temporary melee engagements use the direct combat phase.</summary>
        private bool HasExclusiveStructureAttack(int id) =>
            structureAttacks.Count != 0 && structureAttacks.TryGetValue(id, out var plan) && !plan.Engaging;

        /// <summary>Stop on reaching effective range; do not walk into a building while attacking it.</summary>
        private bool InStructureAttackRange(UnitState unit)
        {
            if (structureAttacks.Count == 0 || !structureAttacks.TryGetValue(unit.Id,out var plan) || plan.Engaging) return false;
            int range = StructureAttackRange(unit,plan.Target);
            return unit.Destination.Equals(plan.Approach) && CanAttackStructure(unit.Faction,plan.Target) &&
                ReachedStructureAttackRange(unit, plan, range);
        }

        /// <summary>Capture assaults reach their admitted perimeter cell, not a distant blocked center.</summary>
        private bool ReachedStructureAttackRange(UnitState unit, StructureAttack plan, int range)
        {
            if (plan.CaptureAfter && (NativePlan != null || UsesGeneratedSettlementLayout))
                return HasReachedCargoDestination(unit.Position,plan.Approach,navigation,true) &&
                    (navigation==null || navigation.IsWalkable(plan.Approach));
            return unit.Position.DistanceSquared(structures[plan.Target].Position) <= (long)range*range;
        }

        /// <summary>Read the authoritative attack clip clock for visible siege participants.</summary>
        public bool TryGetStructureAttackVisual(int observer,int id,out int startTick,out Position target)
        {
            startTick = 0; target = default;
            if (structureAttacks.Count == 0 || !structureAttacks.TryGetValue(id,out var plan) || plan.Engaging || plan.EndTick <= Tick ||
                !TryGetUnit(id,out var unit) || !CanSeeUnit(observer,unit) ||
                !CanSeeStructure(observer,plan.Target)) return false;
            startTick = plan.StartTick; target = structures[plan.Target].Position; return true;
        }

        private void ResolveStructures()
        {
            if (!StructuresEnabled) return;
            ResolveSiegeProjectiles();
            ResolveCatapultShotActions();
            structureUpdates.Clear(); foreach (var pair in structureAttacks) structureUpdates.Add(pair.Key);
            foreach (int id in structureUpdates)
            {
                if (!structureAttacks.TryGetValue(id,out var plan)) continue;
                if (!TryGetUnit(id, out UnitState unit) || !OwnsLivingUnit(unit.Faction, id) ||
                    !unit.OnField || !plan.Engaging && !unit.Destination.Equals(plan.Approach))
                { structureAttacks.Remove(id); continue; }
                if (plan.CaptureAfter && !OutpostNeedsWeakening(structures[plan.Target].Site))
                {
                    structureAttacks.Remove(id);
                    ApplyCaptureOrder(new Order { Kind = OrderKind.Capture, Faction = unit.Faction, SettlementId = structures[plan.Target].Site, Members = new[] { id } });
                    continue;
                }
                if (!CanAttackStructure(unit.Faction, plan.Target))
                {
                    structureAttacks.Remove(id);
                    if (plan.Engaging)
                    {
                        // The independent unit engagement may finish, but no destroyed
                        // or newly friendly building remains a destination.
                        unit.TacticalMode = TacticalOrderMode.None;
                        units[unitSlots[id]] = unit;
                    }
                    continue;
                }
                var building = structures[plan.Target];
                // MELEE_ATTACK remembers the building while fighting an acquired unit.
                // Resume the same assault when that target is no longer valid.
                if (plan.Engaging)
                {
                    if (unit.TargetId >= 0 && TryGetUnit(unit.TargetId, out UnitState enemy) &&
                        CanSeeUnit(unit.Faction, enemy) && IsHostile(unit.Faction, enemy.Faction)) continue;
                    plan.Engaging = false; plan.EndTick = plan.NextHit = 0;
                    unit.TargetId = unit.PendingAttackTarget = -1; unit.AttackWindup = 0;
                    unit.TacticalMode = TacticalOrderMode.None;
                    unit.Destination = unit.TacticalDestination = plan.Approach;
                    units[unitSlots[id]] = unit;
                    structureAttacks[id] = plan;
                    if (routeHints != null) routeHints[unitSlots[id]] = default;
                    continue;
                }
                int range = StructureAttackRange(unit,plan.Target);
                if (!ReachedStructureAttackRange(unit,plan,range))
                {
                    if (plan.EndTick > Tick) { plan.EndTick = plan.NextHit = 0; structureAttacks[id] = plan; }
                    Position alternative;
                    if (NativePlan != null && Tick % TicksPerSecond == 0 && !navigation.IsWalkable(plan.Approach) &&
                        (plan.CaptureAfter && building.Site >= 0
                            ? TryCaptureApproach(unit.Position,building.Site,out alternative)
                            : TryStructureApproach(unit.Position,building.Position,range,out alternative)))
                    {
                        plan.Approach = alternative; structureAttacks[id] = plan;
                        unit.Destination = unit.TacticalDestination = alternative; units[unitSlots[id]] = unit;
                        if (routeHints != null) routeHints[unitSlots[id]] = default;
                    }
                    continue;
                }
                if (plan.EndTick <= Tick)
                {
                    if (unit.Cooldown > 0) continue;
                    plan.StartTick = Tick;
                    plan.NextHit = Tick + ClassicCombat.ActionFor(unit.ClassId);
                    plan.EndTick = Tick + ClassicCombat.PeriodFor(unit.ClassId);
                    unit.RitualHidden = false; hiddenOwners.Remove(unit.Id);
                    unit.TrainingPartnerId = -1;
                    unit.Cooldown = ClassicCombat.PeriodFor(unit.ClassId);
                    units[unitSlots[id]] = unit;
                    structureAttacks[id] = plan;
                    continue;
                }
                if (plan.NextHit == 0 || Tick < plan.NextHit) continue;
                // Building defense is zero in the base definition; unit-versus-building rounding remains provisional.
                var definition = ClassicUnitCatalog.Get(unit.ClassId);
                if (arrowVisuals != null && CanSeeUnit(0,unit) && CanSeeStructure(0,plan.Target) &&
                    TryBuildingArrowKind(unit.ClassId,out var arrowKind))
                    RecordArrowVisual(unit.Position,building.Position,arrowKind);
                RecordClassicAttackAudio(unit);
                int hit = Math.Max(1, definition.MaxAttack + unit.ItemAttack + unit.ItemMaxAttack);
                if (plan.CaptureAfter)
                    hit = Math.Min(hit, Math.Max(0, building.Health - building.MaximumHealth / 2));
                DamageStructure(plan.Target, hit);
                plan.NextHit = 0;
                // The native melee script looks for a unit after attacking a building.
                // Reuse the current grid and deterministic sight selection, not an
                // unrestricted scan. Ranged attackers retain their explicit building order.
                if (!plan.CaptureAfter && building.Kind != ClassicStructureKind.Catapult &&
                    !IsRangedGuard(unit) && CanAttackStructure(unit.Faction, plan.Target))
                {
                    int candidate = FindEnemy(unit, TacticalSight(unit));
                    if (candidate >= 0)
                    {
                        UnitState enemy = units[candidate];
                        plan.Engaging = true; plan.EndTick = 0;
                        unit.TargetId = enemy.Id; unit.Destination = enemy.Position;
                        unit.TacticalMode = TacticalOrderMode.AttackTarget;
                        unit.PendingAttackTarget = -1; unit.AttackWindup = 0;
                        units[unitSlots[id]] = unit;
                        if (routeHints != null) routeHints[unitSlots[id]] = default;
                    }
                }
                structureAttacks[id] = plan;
            }
            if (Tick % (TicksPerSecond / 2) != 0) return;
            ResolveCatapultEntries();
            for (int id = 0; id < structures.Count; id++)
            {
                var building = structures[id]; int owner = StructureOwner(building);
                if (building.Site >= 0 && building.Owner != owner)
                {
                    building.Owner=owner; building.GateMode=ClassicGateMode.Automatic; building.GateOverrideUntilTick=0;
                    structures[id]=building; structureRepairTick[id]=0;
                    if (owner<0 && building.Kind==ClassicStructureKind.Gate && building.GeneratedSpan>0)
                    { SetGateOpen(id,true); building=structures[id]; }
                }
                if (structureRepairTick[id] > 0 && Tick >= structureRepairTick[id])
                {
                    if (building.Kind == ClassicStructureKind.SettlementCenter)
                    {
                        building.Health = building.MaximumHealth; structures[id] = building; structureRepairTick[id] = 0; continue;
                    }
                    bool restoring = !building.Alive;
                    if (restoring && (building.Kind == ClassicStructureKind.Wall || building.Kind==ClassicStructureKind.Tower && building.GeneratedSpan>0 || IsGeneratedService(building)) && navigation != null && NativePlan == null && !SetGeneratedStructureFootprint(id,true)) continue;
                    building.Health = Math.Min(building.MaximumHealth, building.Health + 250); structures[id] = building;
                    structureRepairTick[id] = building.Health == building.MaximumHealth ? 0 : Tick + RepairInterval;
                }
                if (!building.Alive || !ValidPlayer(owner) || IsEliminated(owner)) continue;
                if (building.Kind == ClassicStructureKind.Gate)
                {
                    if (NativePlan != null && !HasNativeGatePanel(id)) continue;
                    ClassicGateMode mode = EffectiveGateMode(building.GateMode, building.GateOverrideUntilTick, Tick);
                    if (mode != building.GateMode)
                    {
                        building.GateMode = mode; building.GateOverrideUntilTick = 0; structures[id] = building;
                    }
                    bool open = mode == ClassicGateMode.Open || mode == ClassicGateMode.TemporaryOpen;
                    if (mode == ClassicGateMode.Automatic)
                    {
                        int gateRange = AutomaticGateRange(id);
                        int presence = useSpatialGrid ? grid.Presence(units, building.Position, gateRange, includeCivilians: true) : StructurePresence(building.Position, gateRange);
                        bool hostile = (presence & HostileMask(owner)) != 0;
                        bool friendly = (presence & GateFriendlyMask(owner)) != 0;
                        if (hostile) automaticGateHoldUntil.Remove(id);
                        else if (friendly) automaticGateHoldUntil[id] = Tick + 2 * TicksPerSecond;
                        else if (building.GateOpen)
                        {
                            int departureRange = gateRange + Math.Max(1000,gateRange / 3);
                            int departing = useSpatialGrid ? grid.Presence(units,building.Position,departureRange,includeCivilians:true) :
                                StructurePresence(building.Position,departureRange);
                            if ((departing & GateFriendlyMask(owner)) != 0)
                                automaticGateHoldUntil[id] = Tick + 2 * TicksPerSecond;
                        }
                        open = !hostile && (friendly || building.GateOpen &&
                            automaticGateHoldUntil.TryGetValue(id,out int until) && Tick < until);
                    }
                    else automaticGateHoldUntil.Remove(id);
                    SetGateOpen(id, open);
                }
                else if (building.Kind == ClassicStructureKind.Tower && Tick >= structureFireTick[id])
                {
                    int target = FindStructureTarget(owner, building.Position, ClassicUnitCatalog.ReferenceDistance(250,NativePlan!=null), ClassicUnitCatalog.ReferenceDistance(500,NativePlan!=null));
                    if (target >= 0)
                    {
                        if (arrowVisuals != null && CanSeeStructure(0,id) &&
                            TryGetUnit(target,out UnitState victim) && CanSeeUnit(0,victim))
                            RecordArrowVisual(building.Position,victim.Position,ClassicArrowKind.Arrow);
                        DamageItemTarget(target,40,owner);
                        structureFireTick[id] = Tick + 8;
                    }
                }
                else if (building.Kind == ClassicStructureKind.Catapult) ResolveCatapult(id);
            }
        }
        private int FindStructureTarget(int owner, Position center, int minimumRange, int maximumRange)
        {
            if (useSpatialGrid)
            {
                int slot = grid.FindEnemy(units,new UnitState { Faction = owner, Position = center },maximumRange,Fog,hostileMask:HostileMask(owner),minimumRange:minimumRange);
                return slot < 0 ? -1 : units[slot].Id;
            }
            int target = -1; long best = (long)maximumRange * maximumRange;
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i]; if (!u.OnField || !IsHostile(owner, u.Faction) || !CanSeeUnit(owner, u)) continue;
                long distance = u.Position.DistanceSquared(center);
                if (distance < (long)minimumRange * minimumRange || distance > best || distance == best && target >= 0 && target < u.Id) continue;
                best = distance; target = u.Id;
            }
            return target;
        }
        private int GateFriendlyMask(int owner)
        {
            int mask = 1 << owner;
            for (int faction = 0; faction < PlayerCount; faction++) if (Relation(owner,faction) == DiplomaticRelation.Ally) mask |= 1 << faction;
            return mask;
        }
        private readonly Dictionary<int,int> automaticGateHoldUntil = new Dictionary<int,int>();
        private int StructurePresence(Position position,int range)
        {
            int mask = 0;
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i]; if (u.OnField && !IsWaterUnit(u.ClassId) && !IsWildlife(u.ClassId) && u.Position.DistanceSquared(position) <= (long)range*range) mask |= 1 << u.Faction;
            }
            return mask;
        }
        private void CancelStructureOrders(int id) { structureAttacks.Remove(id); catapultEntries.Remove(id); }
    }
}
