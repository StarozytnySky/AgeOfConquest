using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        public const int MinimumCargoCreationStock = 100, SmallCargoLoad = 250, LargeCargoLoad = 1000;

        // Presentation acknowledgement only; never consulted by simulation decisions.
        private readonly Dictionary<int,int> lastManualCargoMules = new Dictionary<int,int>();

        /// <summary>Return the most recent successfully created manual mule, or -1 before any successful request.</summary>
        public int LastManualCargoMule(int faction) =>
            ValidPlayer(faction) && lastManualCargoMules.TryGetValue(faction,out int id) ? id : -1;

        /// <summary>Original loaded-boat commands require a functioning owned shipyard and at least 100 local resources.</summary>
        public bool CanCreateCargoBoat(int faction,int yard,bool gold,int amount)
        {
            if (!NavalEnabled || Result != MatchResult.Running || !OwnsStructure(faction,yard) ||
                structures[yard].Kind != ClassicStructureKind.Shipyard || !structures[yard].Alive ||
                !TryCargoDock(structures[yard].Site,out var dock) || ShipyardAt(structures[yard].Site)!=yard ||
                WaterRegion(dock.Water)<=0 || (amount != SmallCargoLoad && amount != LargeCargoLoad)) return false;
            var stock = localEconomies[structures[yard].Site];
            return (gold ? stock.Gold : stock.Food) >= MinimumCargoCreationStock;
        }

        /// <summary>Queue one loaded ShipS; cargo is charged only if spawn succeeds on the authoritative tick.</summary>
        public bool QueueCreateCargoBoat(int faction,int yard,bool gold,int amount)
        {
            if (!CanCreateCargoBoat(faction,yard,gold,amount)) return false;
            orders.Add(new Order { Kind = OrderKind.CreateCargoBoat, Faction = faction, TargetId = yard,
                ExpectedItem = amount, Append = gold }); return true;
        }

        /// <summary>Conserve stock; partial loads are a provisional interpretation of the native minimum verifier.</summary>
        private void ApplyCreateCargoBoat(Order order)
        {
            int yard = order.TargetId;
            if (!CanCreateCargoBoat(order.Faction,yard,order.Append,order.ExpectedItem)) return;
            CreateLoadedCargoBoat(order);
        }

        /// <summary>Create a validated manual or automatic cargo boat, respecting the reserved load.</summary>
        private void CreateLoadedCargoBoat(Order order)
        {
            int yard = order.TargetId;
            if (order.ExpectedItem <= 0 || order.ExpectedItem > LargeCargoLoad) return;
            int site = structures[yard].Site;
            var stock = localEconomies[site];
            int amount = Math.Min(order.ExpectedItem, order.Append ? stock.Gold : stock.Food);
            if (!Spawn(order.Faction,UnitKind.Infantry,shipyardDocks[yard].Water,ClassicUnitClass.ShipS)) return;
            int id = nextUnitId-1;
            shipPassengers.Add(id,new List<int>(0));
            var boat = units[unitSlots[id]];
            if (order.Append) { stock.Gold -= amount; boat.CargoGold = amount; }
            else { stock.Food -= amount; boat.CargoFood = amount; }
            localEconomies[site] = stock; units[unitSlots[id]] = boat;
        }

        /// <summary>Check the native loaded-mule resource threshold and an owned land site.</summary>
        public bool CanCreateCargoMule(int faction, int site, bool gold, int amount)
        {
            if (!ClassicRules || benchmark || Result != MatchResult.Running || !ValidPlayer(faction) || IsEliminated(faction) ||
                !OwnsTransportSite(faction,site) || (amount != SmallCargoLoad && amount != LargeCargoLoad)) return false;
            var stock = localEconomies[site];
            return (gold ? stock.Gold : stock.Food) >= MinimumCargoCreationStock;
        }

        /// <summary>Request a loaded land carrier; revalidate resources and ownership at execution.</summary>
        public bool QueueCreateCargoMule(int faction, int site, bool gold, int amount)
        {
            if (!CanCreateCargoMule(faction,site,gold,amount)) return false;
            orders.Add(new Order { Kind = OrderKind.CreateCargoMule, Faction = faction, SettlementId = site,
                ExpectedItem = amount, Append = gold });
            return true;
        }

        /// <summary>Spawn on reachable land before debiting stock; the native creation function's fee remains unverified.</summary>
        private void ApplyCreateCargoMule(Order order)
        {
            if (!CanCreateCargoMule(order.Faction,order.SettlementId,order.Append,order.ExpectedItem)) return;
            int id = nextUnitId;
            CreateLoadedMule(order);
            if (nextUnitId == id || !TryGetUnit(id,out UnitState mule)) return;
            lastManualCargoMules[order.Faction] = id;

            // The source issues a move after creating the mule. Its radius-based destination is not
            // fully recovered; use the existing safe exterior placement and a reachable local exit.
            int site = order.SettlementId;
            Position center = settlements[site].Position;
            Position desired = World.Clamp(new Position(center.X + 4000,center.Z + 4000));
            Position exit;
            bool found = NativePlan != null
                ? TryNativePlacement(center,desired,8000,out exit,mule.Position)
                : TryLocalRecruitPlacement(mule.Position,desired,out exit);
            if (found && !exit.Equals(mule.Position) && HasLandCargoRoute(order.Faction,mule.Position,exit))
            {
                ApplyMoveTo(id,exit,0);
                mule = units[unitSlots[id]];
                mule.TacticalMode = TacticalOrderMode.Move; mule.TacticalDestination = exit;
                units[unitSlots[id]] = mule;
            }
        }

        /// <summary>Create an already validated physical carrier, including reserved-stock tribute loads.</summary>
        private void CreateLoadedMule(Order order)
        {
            int site = order.SettlementId;
            if (!OwnsTransportSite(order.Faction,site) || order.ExpectedItem <= 0 || order.ExpectedItem > LargeCargoLoad) return;
            if (!TryCargoMulePlacement(site, out Position placement) ||
                !Spawn(order.Faction,UnitKind.Infantry,placement,ClassicUnitClass.Wagon)) return;
            var stock = localEconomies[site];
            int amount = Math.Min(order.ExpectedItem,order.Append ? stock.Gold : stock.Food);
            int slot = unitSlots[nextUnitId-1];
            var mule = units[slot];
            if (order.Append) { stock.Gold -= amount; mule.CargoGold = amount; }
            else { stock.Food -= amount; mule.CargoFood = amount; }
            localEconomies[site] = stock; units[slot] = mule;
        }

        /// <summary>Resolve the actual land carrier spawn point before automatic dispatch debits local stock.</summary>
        private bool TryCargoMulePlacement(int site, out Position placement)
        {
            var center = settlements[site].Position;
            var requested = World.Clamp(new Position(center.X + 4000, center.Z + 4000));
            return NativePlan != null ? TryLandCargoPoint(site, out placement) : TryLocalRecruitPlacement(center, requested, out placement);
        }

        /// <summary>Optional scenario support for an already existing original ShipS cargo class.</summary>
        private void SpawnScenarioCargoBoats()
        {
            if (!NavalEnabled) return;
            for (int faction = 0; faction < PlayerCount; faction++)
            {
                int yard = ShipyardAt(NearestOwnedPort(faction,HomeSettlement(faction)));
                if (!shipyardDocks.TryGetValue(yard,out var dock)) continue;
                if (Spawn(faction,UnitKind.Infantry,dock.Water,ClassicUnitClass.ShipS))
                    shipPassengers.Add(nextUnitId-1,new System.Collections.Generic.List<int>(0));
            }
        }
        /// <summary>Allow land deliveries to an active player under ceasefire, never foreign withdrawals.</summary>
        private bool CanDeliverLandCargo(int faction, int site)
        {
            if (!ValidPlayer(faction) || IsEliminated(faction) || (uint)site >= settlements.Count) return false;
            int owner = settlements[site].Owner;
            return ValidPlayer(owner) && !IsEliminated(owner) && !IsHostile(faction,owner) &&
                TryLandCargoPoint(site,out _);
        }

        /// <summary>Validate the route and resolve its endpoint in one pass; land access must be connected to the carrier.</summary>
        private bool TryTransportDestination(UnitState carrier, int site, TransportAction action, out Position point)
        {
            point=default;
            if (!carrier.OnField || !ValidPlayer(carrier.Faction) || IsEliminated(carrier.Faction) || (uint)site >= settlements.Count) return false;
            int owner=settlements[site].Owner;
            bool delivery=ClassicSupply.IsUnload(action);
            if (!ValidPlayer(owner) || IsEliminated(owner) || (delivery ? IsHostile(carrier.Faction,owner) : owner!=carrier.Faction)) return false;
            if (carrier.ClassId==ClassicUnitClass.Wagon)
                return TryLandCargoPoint(site,out point,carrier.Position);
            if (carrier.ClassId!=ClassicUnitClass.ShipS || !NavalEnabled || !IsNavigableWater(carrier.Position) || !TryCargoDock(site,out var dock)) return false;
            int region=WaterRegion(carrier.Position);
            if (region<=0 || region!=WaterRegion(dock.Water)) return false;
            point=dock.Water; return true;
        }

        /// <summary>Validate existing callers without resolving an independent second destination.</summary>
        private bool CanTransportAt(UnitState carrier,int site,TransportAction action=TransportAction.None) =>
            TryTransportDestination(carrier,site,action,out _);

        /// <summary>Resolve a functioning port's validated water endpoint without requiring a walkable land center.</summary>
        private bool TryCargoDock(int site,out DockPair dock)
        {
            dock=default;
            int yard=ShipyardAt(site);
            return yard>=0 && structures[yard].Alive && shipyardDocks.TryGetValue(yard,out dock) && IsNavigableWater(dock.Water);
        }
        /// <summary>Resolve the same land arrival point for loading, delivery and carrier creation.
        /// Authored sites with an admitted access pack use only its live candidates or a validated dock.</summary>
        private bool TryLandCargoPoint(int site,out Position point,Position? origin=null)
        {
            point=default;
            if ((uint)site>=settlements.Count) return false;
            var center=settlements[site].Position;
            if (NativePlan!=null)
            {
                if (settlements[site].Kind==SettlementKind.Shipyard && TryCargoDock(site,out var dock) && navigation.IsWalkable(dock.Land) &&
                    (!origin.HasValue || navigation.AreStaticallyConnected(origin.Value,dock.Land)))
                { point=dock.Land; return true; }
                if (NativePlan.ExperimentalAccessEnabled)
                {
                    if (TryNativeBuildingAccess(SettlementCenterAt(site),origin??center,out point,requireStaticConnection:origin.HasValue))
                        return true;
                    // Some village/outpost centers lack an exported entry point. Keep the
                    // provisional endpoint local and in the origin's static region when known.
                    int building = SettlementCenterAt(site);
                    if ((uint)building >= (uint)structures.Count || !structures[building].Alive || HasNativeAccessCandidates(building)) return false;
                    return TryNativePlacement(center,center,8000,out point,origin);
                }
            }
            point=center;
            return navigation==null || navigation.IsWalkable(point) &&
                (NativePlan==null || !origin.HasValue || navigation.AreStaticallyConnected(origin.Value,point));
        }

        /// <summary>Require the actual access cell on authored maps, rather than a radius through a wall.</summary>
        internal static bool HasReachedCargoDestination(Position position,Position destination,NavigationGrid grid,bool authored)
        {
            if (authored && grid!=null)
                return grid.World.XCell(position.X,grid.CellSizeMillimeters)==grid.World.XCell(destination.X,grid.CellSizeMillimeters) &&
                    grid.World.ZCell(position.Z,grid.CellSizeMillimeters)==grid.World.ZCell(destination.Z,grid.CellSizeMillimeters);
            return position.DistanceSquared(destination)<=(long)ClassicSupply.ArrivalRadius*ClassicSupply.ArrivalRadius;
        }
    }
}
