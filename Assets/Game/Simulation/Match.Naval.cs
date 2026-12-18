using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        public const int ShipCapacity = 60, ShipGold = 1000, ShipBuildSeconds = 20;
        private const int DockArrival = 1400;
        private NavigationGrid waterNavigation;
        private WorldHydrology waterTopology;
        private int[] nativeWaterRegions;
        private struct DockPair { public Position Land, Water; }
        private struct BoardingPlan { public int Ship; public DockPair Dock; }
        private struct ShipJob { public int Owner, Finish; }
        private readonly List<DockPair> docks = new List<DockPair>();
        private readonly Dictionary<int,List<DockPair>> nativeShoreDocks = new Dictionary<int,List<DockPair>>();
        private readonly Dictionary<int, DockPair> shipyardDocks = new Dictionary<int, DockPair>();
        private readonly SortedDictionary<int, ShipJob> shipJobs = new SortedDictionary<int, ShipJob>();
        private readonly SortedDictionary<int, List<int>> shipPassengers = new SortedDictionary<int, List<int>>();
        private readonly SortedDictionary<int, BoardingPlan> boarding = new SortedDictionary<int, BoardingPlan>();
        private readonly SortedDictionary<int, DockPair> unloading = new SortedDictionary<int, DockPair>();
        private readonly List<int> navalUpdates = new List<int>();
        private readonly List<int> sunkShips = new List<int>();
        public bool NavalEnabled => waterNavigation != null;
        public static bool IsWaterUnit(ClassicUnitClass id) => id == ClassicUnitClass.ShipL || id == ClassicUnitClass.ShipS;
        public bool IsNavigableWater(Position position) => waterNavigation != null && waterNavigation.IsWalkable(position);
        public IEnumerable<int> ShipIds => shipPassengers.Keys;
        public int ShipPassengerCount(int id) => shipPassengers.TryGetValue(id, out var passengers) ? passengers.Count : 0;
        public int ShipyardAt(int site) => shipyardStructures != null && (uint)site < shipyardStructures.Length ? shipyardStructures[site] : -1;
        public int ShipBuildRemaining(int id) => shipJobs.TryGetValue(id, out var job) ? Math.Max(0, job.Finish - Tick) : 0;

        private readonly SortedDictionary<int, DockPair> independentPorts = new SortedDictionary<int, DockPair>();
        public static bool IsTownHall(SettlementKind kind) => kind == SettlementKind.Fortress || kind == SettlementKind.City;

        /// <summary>Create independent coastal settlement identities before sizing any site-indexed arrays.</summary>
        private void PrepareIndependentPorts(ProceduralTerrain terrain, WorldRoads generatedRoads)
        {
            waterTopology = terrain.Hydrology;
            if (waterTopology.WaterCellCount == 0) return;
            waterNavigation = waterTopology.CreateNavigation();
            foreach (Position shore in waterTopology.ShoreSites())
            {
                if (!navigation.IsWalkable(shore)) continue;
                int x = World.XCell(shore.X, NavigationGrid.CellSize), z = World.ZCell(shore.Z, NavigationGrid.CellSize);
                for (int direction = 0; direction < 4; direction++)
                {
                    int nx = x + (direction == 0 ? -1 : direction == 1 ? 1 : 0), nz = z + (direction == 2 ? -1 : direction == 3 ? 1 : 0);
                    if ((uint)nx >= waterNavigation.WidthCells || (uint)nz >= waterNavigation.DepthCells || !waterTopology.IsNavigable(nx, nz)) continue;
                    docks.Add(new DockPair { Land = shore, Water = waterNavigation.GetCellCenter(nx, nz) });
                }
            }
            int originalCount = settlements.Count;
            // The procedural frontend supplies the validated road plan. Spawn exactly the
            // planned docks rather than choosing an independent shore disconnected from roads.
            if (terrain.Settlements.PlannedStarts && generatedRoads != null)
            {
                for (int i = 0; i < generatedRoads.PortCount; i++)
                {
                    PortApproach approach = generatedRoads.PortAt(i);
                    int site = approach.SettlementId;
                    int region = navigation.PhysicalRegion(settlements[site].Position);
                    int selected = docks.FindIndex(d => d.Land.Equals(approach.Shore));
                    if (region < 0 || selected < 0 || navigation.PhysicalRegion(approach.Shore) != region)
                        throw new MapGenerationException("Validated port approach is not a reachable runtime dock.");
                    AddIndependentPort(site, docks[selected]);
                }
                return;
            }
            // Compatibility fallback for standalone callers without a validated road plan.
            for (int site = 0; site < originalCount; site++)
            {
                if (!IsTownHall(settlements[site].Kind)) continue;
                Position center = settlements[site].Position;
                int region = navigation.PhysicalRegion(center);
                if (region < 0) continue;
                long best = (long)GeneratedSettlementLayout.PortSearchRadius * GeneratedSettlementLayout.PortSearchRadius; int chosen = -1;
                for (int i = 0; i < docks.Count; i++)
                {
                    var dock = docks[i]; long distance = dock.Land.DistanceSquared(center);
                    if (distance >= best) continue;
                    bool clear = true;
                    foreach (var other in settlements)
                        if (other.Position.DistanceSquared(dock.Land) < 8000L * 8000 ||
                            terrain.Settlements.PlannedStarts && GeneratedSettlementLayout.WithinPad(other.Position,other.Kind,dock.Land,GeneratedSettlementLayout.PortClearanceCells)) { clear = false; break; }
                    if (!clear) continue;
                    // Do not discard the entire town's port just because its closest dock is on an unreachable shore.
                    if (navigation.PhysicalRegion(dock.Land) != region) continue;
                    best = distance; chosen = i;
                }
                if (chosen < 0) continue;
                var selected = docks[chosen];
                if (!navigation.TryGetWaypoint(center,selected.Land,out _)) continue;
                AddIndependentPort(site, selected);
            }
        }

        /// <summary>Bind the shoreline selection to a separate settlement economy and stable identity.</summary>
        private void AddIndependentPort(int site, DockPair selected)
        {
            int port = settlements.Count;
            AddSettlement(settlements[site].Owner, -1, SettlementKind.Shipyard, selected.Land);
            localEconomies[port] = new SettlementEconomy { Food = 150 };
            independentPorts.Add(port, selected);
        }

        /// <summary>Bind each independent port to its own building and water endpoint.</summary>
        private void InitializeNaval()
        {
            foreach (var pair in independentPorts)
            {
                int site = pair.Key;
                int id = AddStructure(ClassicStructureKind.Shipyard, site, settlements[site].Owner, pair.Value.Land, BuildingHealth);
                shipyardStructures[site] = id; shipyardDocks.Add(id, pair.Value);
            }
        }

        /// <summary>Find a functioning owned port nearest a town; never alias its stock to the town.</summary>
        public int NearestOwnedPort(int faction, int site)
        {
            if (!ValidPlayer(faction) || (uint)site >= settlements.Count) return -1;
            int bestSite = -1; long best = long.MaxValue;
            foreach (var pair in independentPorts)
            {
                int yard = ShipyardAt(pair.Key);
                if (!OwnsStructure(faction,yard) || !structures[yard].Alive) continue;
                long distance = settlements[site].Position.DistanceSquared(pair.Value.Land);
                if (distance < best) { best = distance; bestSite = pair.Key; }
            }
            return bestSite;
        }
        private int WaterRegion(Position position)
        {
            if (waterNavigation==null) return 0;
            if (nativeWaterRegions==null)
                return waterTopology.RegionAt(World.XCell(position.X,NavigationGrid.CellSize),World.ZCell(position.Z,NavigationGrid.CellSize));
            if (!World.Contains(position)) return 0;
            int size=waterNavigation.CellSizeMillimeters;
            return nativeWaterRegions[World.ZCell(position.Z,size)*waterNavigation.WidthCells+World.XCell(position.X,size)];
        }
        /// <summary>Build candidate shoreline pairs once on the native fine grid, indexed by connected water region.
        /// This is a conservative reconstruction; it never creates a port or clears original pass bits.</summary>
        private void InitializeNativeShoreDocks()
        {
            if (NativePlan == null || nativeWaterRegions == null || waterNavigation == null) return;
            int width=waterNavigation.WidthCells, height=waterNavigation.DepthCells;
            for (int z=0;z<height;z++)
            for (int x=0;x<width;x++)
            {
                if (navigation.IsStaticBlocked(x,z)) continue;
                for (int direction=0;direction<4;direction++)
                {
                    int nx=x+(direction==0?-1:direction==1?1:0), nz=z+(direction==2?-1:direction==3?1:0);
                    if ((uint)nx>=width || (uint)nz>=height) continue;
                    int region=nativeWaterRegions[nz*width+nx];
                    if (region==0) continue;
                    if (!nativeShoreDocks.TryGetValue(region,out var pairs))
                    { pairs=new List<DockPair>(); nativeShoreDocks.Add(region,pairs); }
                    pairs.Add(new DockPair { Land=navigation.GetCellCenter(x,z), Water=waterNavigation.GetCellCenter(nx,nz) });
                }
            }
        }

        /// <summary>Count source-backed natural shoreline candidates, independently of constructed ports.</summary>
        public int NativeShoreDockCount
        {
            get { int count=0; foreach (var pair in nativeShoreDocks) count+=pair.Value.Count; return count; }
        }

        /// <summary>Find a current land/water rendezvous in the vessel's own connected water region.</summary>
        private bool TryDock(Position requested, Position vessel, long maximumDistance, out DockPair result, Position? landOrigin = null)
        {
            result=default;
            if (waterNavigation==null || !waterNavigation.IsWalkable(vessel)) return false;
            int region=WaterRegion(vessel); if (region==0) return false;
            long best=maximumDistance;
            bool found=false; DockPair selected=default;
            Consider(docks);
            if (nativeShoreDocks.TryGetValue(region,out var shore)) Consider(shore);
            result=selected; return found;

            void Consider(List<DockPair> candidates)
            {
                foreach (var dock in candidates)
                {
                    long distance=requested.DistanceSquared(dock.Land);
                    if (distance>best || (found && distance==best) || !navigation.IsWalkable(dock.Land) ||
                        !IsNavigableWater(dock.Water) || WaterRegion(dock.Water)!=region ||
                        landOrigin.HasValue && NativePlan != null &&
                        !navigation.AreStaticallyConnected(landOrigin.Value,dock.Land)) continue;
                    best=distance; selected=dock; found=true;
                }
            }
        }
        private bool OwnsVessel(int faction, int id) => OwnsLivingUnit(faction,id) && IsWaterUnit(units[unitSlots[id]].ClassId);
        private bool OwnsShip(int faction, int id) => OwnsLivingUnit(faction,id) && units[unitSlots[id]].ClassId == ClassicUnitClass.ShipL;
        public bool CanBuildShip(int faction, int yard) => NavalEnabled && OwnsStructure(faction,yard) && structures[yard].Alive && shipyardDocks.TryGetValue(yard,out var dock) && IsNavigableWater(dock.Water) && !shipJobs.ContainsKey(yard) && localEconomies[structures[yard].Site].Gold >= ShipGold;
        public bool QueueBuildShip(int faction, int yard)
        {
            if (Result != MatchResult.Running || !CanBuildShip(faction,yard)) return false;
            orders.Add(new Order { Kind = OrderKind.BuildShip, Faction = faction, TargetId = yard }); return true;
        }
        public bool QueueShipMove(int faction, int ship, Position destination)
        {
            if (Result != MatchResult.Running || !OwnsVessel(faction,ship) || !IsNavigableWater(destination) || WaterRegion(units[unitSlots[ship]].Position) != WaterRegion(destination)) return false;
            orders.Add(new Order { Kind = OrderKind.ShipMove, Faction = faction, UnitId = ship, Destination = destination }); return true;
        }
        public bool QueueShipAttack(int faction, int ship, int target)
        {
            if (Result != MatchResult.Running || !OwnsShip(faction,ship) || !TryGetUnit(target,out UnitState enemy) || !CanSeeUnit(faction,enemy) || !IsHostile(faction,enemy.Faction)) return false;
            orders.Add(new Order { Kind = OrderKind.ShipAttack, Faction = faction, UnitId = ship, TargetId = target }); return true;
        }
        /// <summary>Boarding is available to non-hostile players; the vessel must be visible and have a free seat.</summary>
        public bool CanBoardVessel(int faction, int ship) => NavalEnabled && Result == MatchResult.Running &&
            CanContinueBoarding(faction,ship) && CanSeeUnit(faction,units[unitSlots[ship]]) &&
            FreeBoardingSeats(ship) > 0 &&
            (units[unitSlots[ship]].Faction == faction || units[unitSlots[ship]].TargetId < 0 && !unloading.ContainsKey(ship));

        /// <summary>Account for passengers already travelling to this ship, not only those aboard.</summary>
        private int FreeBoardingSeats(int ship)
        {
            int free = ShipCapacity - ShipPassengerCount(ship);
            foreach (var pending in boarding) if (pending.Value.Ship == ship) free--;
            return Math.Max(0,free);
        }

        /// <summary>Board only living, owned land units; exclude a unit already committed to another vessel.</summary>
        private bool IsBoardingCandidate(int faction,int id) =>
            OwnsLivingUnit(faction,id) && !boarding.ContainsKey(id) &&
            !IsWaterUnit(units[unitSlots[id]].ClassId) && !IsWildlife(units[unitSlots[id]].ClassId);

        /// <summary>Preserve the land component constraint for authored maps.</summary>
        private bool CanReachBoardingDock(int id,DockPair dock) =>
            NativePlan == null || navigation == null ||
            navigation.AreStaticallyConnected(units[unitSlots[id]].Position,dock.Land);

        /// <summary>Revalidate the ship and bilateral relation without losing a valid rendezvous merely due to fog.</summary>
        private bool CanContinueBoarding(int faction,int ship) => ValidPlayer(faction) && !IsEliminated(faction) &&
            TryGetUnit(ship,out UnitState vessel) && vessel.OnField && vessel.ClassId == ClassicUnitClass.ShipL &&
            shipPassengers.ContainsKey(ship) && !IsEliminated(vessel.Faction) &&
            !IsHostile(faction,vessel.Faction) && !IsHostile(vessel.Faction,faction) && ShipPassengerCount(ship) < ShipCapacity;

        /// <summary>Move the ship and the selected land units to a shared shoreline pair before boarding.</summary>
        public bool QueueBoardShip(int faction, IReadOnlyList<int> ids, int ship)
        {
            if (!CanBoardVessel(faction,ship) || ids == null) return false;
            var valid = new SortedSet<int>();
            foreach (int id in ids)
            {
                if (!IsBoardingCandidate(faction,id)) continue;
                valid.Add(id);
                // HERO_BOARD orders the hero's army to board as well.
                if (units[unitSlots[id]].ClassId != ClassicUnitClass.Hero) continue;
                var squad = heroSquads.Find(id);
                if (squad != null)
                    foreach (int member in squad.Members)
                        if (IsBoardingCandidate(faction,member)) valid.Add(member);
            }
            if (valid.Count == 0) return false;
            var members = new int[valid.Count]; valid.CopyTo(members);
            if (!TryBoardingRendezvous(faction,ship,members,out _)) return false;
            orders.Add(new Order { Kind = OrderKind.BoardShip, Faction = faction, UnitId = ship, Members = members }); return true;
        }
        /// <summary>Unload only onto a valid dry shore, preserving passengers on invalid destinations.</summary>
        public bool QueueUnloadShip(int faction, int ship, Position destination)
        {
            if (Result != MatchResult.Running || !OwnsShip(faction,ship) || ShipPassengerCount(ship) == 0 || !World.Clamp(destination).Equals(destination) || !navigation.IsWalkable(destination) || !TryDock(destination,units[unitSlots[ship]].Position,4000L*4000,out _,destination)) return false;
            orders.Add(new Order { Kind = OrderKind.UnloadShip, Faction = faction, UnitId = ship, Destination = destination }); return true;
        }
        private void ApplyShipMove(int id, Position goal)
        {
            CancelTactical(id); SuspendHeroFollow(id); ApplyMoveTo(id,goal,0);
            var ship = units[unitSlots[id]]; ship.TacticalMode = TacticalOrderMode.Move; ship.TacticalDestination = goal; units[unitSlots[id]] = ship;
        }
        private void ApplyNavalOrder(Order order)
        {
            if (order.Kind == OrderKind.BuildShip)
            {
                if (!CanBuildShip(order.Faction,order.TargetId)) return;
                int site = structures[order.TargetId].Site; var economy = localEconomies[site]; economy.Gold -= ShipGold; localEconomies[site] = economy;
                shipJobs[order.TargetId] = new ShipJob { Owner = order.Faction, Finish = Tick + ShipBuildSeconds*TicksPerSecond }; return;
            }
            int id = order.UnitId;
            if (order.Kind == OrderKind.BoardShip) { ApplyBoardingOrder(order); return; }
            if (!OwnsVessel(order.Faction,id)) return;
            var ship = units[unitSlots[id]];
            if (order.Kind == OrderKind.ShipMove)
            {
                if (IsNavigableWater(order.Destination) && WaterRegion(ship.Position) == WaterRegion(order.Destination)) { CancelVesselBoarding(id); ApplyShipMove(id,order.Destination); }
                return;
            }
            if (!OwnsShip(order.Faction,id)) return;
            if (order.Kind == OrderKind.ShipAttack)
            {
                if (!TryGetUnit(order.TargetId,out UnitState enemy) || !IsHostile(order.Faction,enemy.Faction) || !CanSeeUnit(order.Faction,enemy)) return;
                CancelVesselBoarding(id); ApplyShipMove(id,ship.Position); ship = units[unitSlots[id]]; ship.TargetId = enemy.Id; ship.TacticalMode = TacticalOrderMode.AttackTarget; units[unitSlots[id]] = ship; return;
            }
            if (order.Kind == OrderKind.UnloadShip)
            {
                if (ShipPassengerCount(id) == 0 || !navigation.IsWalkable(order.Destination) || !TryDock(order.Destination,ship.Position,4000L*4000,out DockPair exit,order.Destination)) return;
                CancelVesselBoarding(id); ApplyShipMove(id,exit.Water); unloading[id] = exit; return;
            }
        }
        /// <summary>Keep an existing rendezvous, or select a dock reachable by at least one selected passenger.</summary>
        private bool TryBoardingRendezvous(int faction,int shipId,IReadOnlyList<int> members,out DockPair dock)
        {
            dock = default;
            foreach (var pending in boarding)
            {
                if (pending.Value.Ship != shipId) continue;
                dock = pending.Value.Dock;
                if (!navigation.IsWalkable(dock.Land) || !IsNavigableWater(dock.Water)) return false;
                foreach (int member in members)
                    if (IsBoardingCandidate(faction,member) && CanReachBoardingDock(member,dock)) return true;
                return false;
            }
            Position vessel = units[unitSlots[shipId]].Position;
            foreach (int member in members)
            {
                if (!IsBoardingCandidate(faction,member)) continue;
                Position origin = units[unitSlots[member]].Position;
                if (TryDock(origin,vessel,long.MaxValue,out dock,origin)) return true;
            }
            return false;
        }

        /// <summary>Reserve capacity and send passengers to a shared dock, without changing their faction.</summary>
        private void ApplyBoardingOrder(Order order)
        {
            int id = order.UnitId;
            if (!CanBoardVessel(order.Faction,id) || order.Members == null) return;
            var ship = units[unitSlots[id]];
            // A foreign passenger request must not interrupt a vessel's active attack or unloading order.
            if (ship.Faction != order.Faction && (ship.TargetId >= 0 || unloading.ContainsKey(id))) return;
            if (!TryBoardingRendezvous(order.Faction,id,order.Members,out DockPair boardingDock)) return;
            int capacity = FreeBoardingSeats(id);
            if (capacity <= 0) return;
            ApplyShipMove(id,boardingDock.Water);
            foreach (int member in order.Members)
            {
                if (!IsBoardingCandidate(order.Faction,member) || !CanReachBoardingDock(member,boardingDock)) continue;
                CancelTactical(member); SuspendHeroFollow(member); ApplyMoveTo(member,boardingDock.Land,0);
                var u = units[unitSlots[member]]; u.TacticalMode = TacticalOrderMode.Move; u.TacticalDestination = boardingDock.Land; units[unitSlots[member]] = u;
                boarding[member] = new BoardingPlan { Ship = id, Dock = boardingDock };
                if (--capacity == 0) break;
            }
        }
        /// <summary>Route vessels through water only. Explicit attacks pursue the last visible water position.</summary>
        private void PrepareNavalMovement(int slot, UnitState ship)
        {
            int speed = ship.OnField && ship.AttackWindup == 0 ? GetUnitSpec(ship).Speed : 0;
            if (ship.OnField && ship.TargetId >= 0)
            {
                if (!TryGetUnit(ship.TargetId,out UnitState target) || !CanSeeUnit(ship.Faction,target) || !IsHostile(ship.Faction,target.Faction))
                { ship.TargetId = -1; ship.Destination = ship.Position; ship.TacticalMode = TacticalOrderMode.None; }
                else if (ship.Position.DistanceSquared(target.Position) <= (long)GetUnitSpec(ship).Range*GetUnitSpec(ship).Range) { ship.Destination = ship.Position; speed = 0; }
                else if (waterNavigation.IsWalkable(target.Position) && WaterRegion(ship.Position) == WaterRegion(target.Position)) ship.Destination = target.Position;
                else { ship.Destination = ship.Position; speed = 0; } // Shore targets can be fired on only from range.
            }
            units[slot] = ship;
            Position waypoint = ship.Destination;
            if (speed > 0 && !waterNavigation.TryGetWaypointForTick(ship.Position,ship.Destination,ship.Id,ref routeHints[slot],out waypoint,out _,true)) speed = 0;
            movementInput[slot] = new MovementInput { From = ship.Position, To = waypoint, Speed = speed };
        }
        /// <summary>Store a passenger in a vessel or catapult without creating a replacement unit.</summary>
        private void EnterVehicle(int id, int holder, Position position)
        {
            CancelTactical(id); RetireHeroLinks(id); var u = units[unitSlots[id]];
            MoveHeldUnit(ref u,position); u.VehicleHolder = holder; u.TacticalMode = TacticalOrderMode.None;
            u.TargetId = u.PendingAttackTarget = u.TrainingPartnerId = -1; u.AttackWindup = u.SquadMoveSpeed = 0;
            u.TransportAction = TransportAction.None; u.TransportSite = -1; units[unitSlots[id]] = u;
        }
        private void MoveHeldUnit(ref UnitState u, Position position)
        {
            int from = World.ChunkAt(u.Position), to = World.ChunkAt(position);
            if (from != to && u.Alive) { chunkPopulation[from*PlayerCount+u.Faction]--; chunkPopulation[to*PlayerCount+u.Faction]++; }
            u.Position = u.Destination = position;
        }
        private void ExitVehicle(int id, Position position)
        {
            var u = units[unitSlots[id]]; MoveHeldUnit(ref u,position); u.VehicleHolder = 0; u.TacticalDestination = position; units[unitSlots[id]] = u;
            if (routeHints != null) routeHints[unitSlots[id]] = default;
        }
        private void ResolveNaval()
        {
            if (!NavalEnabled) return;
            navalUpdates.Clear(); foreach (var pair in shipJobs) navalUpdates.Add(pair.Key);
            foreach (int id in navalUpdates)
            {
                var job = shipJobs[id]; if (!OwnsStructure(job.Owner,id) || !structures[id].Alive) { shipJobs.Remove(id); continue; }
                if (Tick < job.Finish) continue;
                if (Spawn(job.Owner,UnitKind.Archer,shipyardDocks[id].Water,ClassicUnitClass.ShipL))
                { shipPassengers.Add(nextUnitId-1,new List<int>(ShipCapacity)); shipJobs.Remove(id); }
            }
            foreach (var pair in shipPassengers)
                if (TryGetUnit(pair.Key,out UnitState ship) && ship.Alive)
                    foreach (int member in pair.Value) if (TryGetUnit(member,out UnitState u) && u.Alive) { MoveHeldUnit(ref u,ship.Position); units[unitSlots[member]] = u; }
            navalUpdates.Clear(); foreach (var pair in boarding) navalUpdates.Add(pair.Key);
            foreach (int id in navalUpdates)
            {
                if (!boarding.TryGetValue(id,out var plan)) continue;
                if (!TryGetUnit(id,out UnitState u) || !OwnsLivingUnit(u.Faction,id) || !CanContinueBoarding(u.Faction,plan.Ship) || !u.Destination.Equals(plan.Dock.Land) || ShipPassengerCount(plan.Ship) >= ShipCapacity)
                { CancelBoardingPassenger(id,plan); continue; }
                var ship = units[unitSlots[plan.Ship]];
                if (!ship.Destination.Equals(plan.Dock.Water) || ship.TargetId >= 0 || !navigation.IsWalkable(plan.Dock.Land) ||
                    !IsNavigableWater(plan.Dock.Water) || !CanReachBoardingDock(id,plan.Dock))
                { CancelBoardingPassenger(id,plan); continue; }
                if (ship.Position.DistanceSquared(plan.Dock.Water) > (long)DockArrival*DockArrival || u.Position.DistanceSquared(plan.Dock.Land) > (long)DockArrival*DockArrival) continue;
                EnterVehicle(id,plan.Ship+1,ship.Position); shipPassengers[plan.Ship].Add(id);
            }
            navalUpdates.Clear(); foreach (var pair in unloading) navalUpdates.Add(pair.Key);
            foreach (int id in navalUpdates)
            {
                var dock = unloading[id];
                if (!TryGetUnit(id,out UnitState ship) || !ship.OnField || !ship.Destination.Equals(dock.Water) || !navigation.IsWalkable(dock.Land) || !IsNavigableWater(dock.Water)) { unloading.Remove(id); continue; }
                if (ship.Position.DistanceSquared(dock.Water) > (long)DockArrival*DockArrival) continue;
                foreach (int member in shipPassengers[id]) if (TryGetUnit(member,out UnitState u) && u.Alive) ExitVehicle(member,dock.Land);
                shipPassengers[id].Clear(); unloading.Remove(id);
            }
        }
        /// <summary>Resolve drowning before dense-slot retirement so each passenger is accounted for once.</summary>
        private void ResolveSinking()
        {
            if (!NavalEnabled || !hasCasualties) return;
            sunkShips.Clear(); foreach (var pair in shipPassengers) if (!TryGetUnit(pair.Key,out UnitState ship) || !ship.Alive) sunkShips.Add(pair.Key);
            foreach (int id in sunkShips)
            {
                foreach (int member in shipPassengers[id]) DamageItemTarget(member,int.MaxValue);
                shipPassengers.Remove(id); unloading.Remove(id);
            }
        }
        private void RetireVehicleMember(UnitState unit)
        {
            if (unit.VehicleHolder > 0 && shipPassengers.TryGetValue(unit.VehicleHolder-1,out var passengers)) passengers.Remove(unit.Id);
            if (unit.VehicleHolder < 0 && catapultCrew.TryGetValue(-unit.VehicleHolder-1,out var crew)) crew.Remove(unit.Id);
        }
        /// <summary>Cancel the old rendezvous only if the passenger still follows its boarding route.</summary>
        private void CancelBoardingPassenger(int id,BoardingPlan plan)
        {
            boarding.Remove(id);
            if (!TryGetUnit(id,out UnitState unit) || !unit.OnField || !unit.Destination.Equals(plan.Dock.Land)) return;
            ApplyMoveTo(id,unit.Position,0);
            unit = units[unitSlots[id]]; unit.TacticalMode = TacticalOrderMode.None; unit.TacticalDestination = unit.Position; units[unitSlots[id]] = unit;
        }
        /// <summary>Explicit vessel movement, combat and unloading take precedence over waiting passengers.</summary>
        private void CancelVesselBoarding(int ship)
        {
            navalUpdates.Clear();
            foreach (var pair in boarding) if (pair.Value.Ship == ship) navalUpdates.Add(pair.Key);
            foreach (int id in navalUpdates) CancelBoardingPassenger(id,boarding[id]);
        }
        private void CancelNavalOrders(int id) { boarding.Remove(id); unloading.Remove(id); }
    }
}
