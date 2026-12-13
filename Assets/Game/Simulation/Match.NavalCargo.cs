using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        public const int MinimumCargoCreationStock = 100, SmallCargoLoad = 250, LargeCargoLoad = 1000;

        /// <summary>Original loaded-boat commands require a functioning owned shipyard and at least 100 local resources.</summary>
        public bool CanCreateCargoBoat(int faction,int yard,bool gold,int amount)
        {
            if (NativePlan!=null || !NavalEnabled || Result != MatchResult.Running || !OwnsStructure(faction,yard) ||
                structures[yard].Kind != ClassicStructureKind.Shipyard || !structures[yard].Alive ||
                !shipyardDocks.ContainsKey(yard) || (amount != SmallCargoLoad && amount != LargeCargoLoad)) return false;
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
            CreateLoadedMule(order);
        }

        /// <summary>Create an already validated physical carrier, including reserved-stock tribute loads.</summary>
        private void CreateLoadedMule(Order order)
        {
            int site = order.SettlementId;
            if (!OwnsTransportSite(order.Faction,site) || order.ExpectedItem <= 0 || order.ExpectedItem > LargeCargoLoad) return;
            var center = settlements[site].Position;
            var requested = World.Clamp(new Position(center.X + 4000,center.Z + 4000));
            if (!TryLocalRecruitPlacement(center,requested,out Position placement) ||
                !Spawn(order.Faction,UnitKind.Infantry,placement,ClassicUnitClass.Wagon)) return;
            var stock = localEconomies[site];
            int amount = Math.Min(order.ExpectedItem,order.Append ? stock.Gold : stock.Food);
            int slot = unitSlots[nextUnitId-1];
            var mule = units[slot];
            if (order.Append) { stock.Gold -= amount; mule.CargoGold = amount; }
            else { stock.Food -= amount; mule.CargoFood = amount; }
            localEconomies[site] = stock; units[slot] = mule;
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
                (navigation == null || navigation.IsWalkable(settlements[site].Position));
        }

        /// <summary>Validate land carriers and boats using their route domains and the requested cargo direction.</summary>
        private bool CanTransportAt(UnitState carrier, int site, TransportAction action = TransportAction.None)
        {
            if (!ValidPlayer(carrier.Faction) || IsEliminated(carrier.Faction)) return false;
            if (carrier.ClassId == ClassicUnitClass.Wagon && (action == TransportAction.UnloadFood || action == TransportAction.UnloadGold))
                return CanDeliverLandCargo(carrier.Faction,site);
            bool delivery = action == TransportAction.UnloadFood || action == TransportAction.UnloadGold;
            if (carrier.ClassId == ClassicUnitClass.Wagon) return OwnsTransportSite(carrier.Faction,site);
            if (carrier.ClassId != ClassicUnitClass.ShipS || !NavalEnabled || (uint)site >= settlements.Count) return false;
            if (delivery ? !CanDeliverLandCargo(carrier.Faction,site) : !OwnsTransportSite(carrier.Faction,site)) return false;
            int yard = ShipyardAt(site);
            return yard >= 0 && structures[yard].Alive && shipyardDocks.TryGetValue(yard,out var dock) &&
                WaterRegion(carrier.Position) == WaterRegion(dock.Water);
        }
        private Position CargoDestination(UnitState carrier, int site) => carrier.ClassId == ClassicUnitClass.ShipS ? shipyardDocks[ShipyardAt(site)].Water : settlements[site].Position;
    }
}
