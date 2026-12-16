using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        public const int TributeInterval = 3 * TicksPerSecond;
        public const int OutpostMinimumAutomaticStock = 100;

        /// <summary>Outposts dispatch strictly above the source threshold; village native threshold is unverified.</summary>
        public static bool CanDispatchAutomaticStock(bool outpost,int available) =>
            outpost ? available > OutpostMinimumAutomaticStock : available >= SmallCargoLoad;
        private int[] tributeTargets, tributeOwners, tributeCarriers;
        private readonly HashSet<int> automaticTributeCarriers = new HashSet<int>();

        /// <summary>Allocate one persistent supply destination and one in-flight carrier per settlement.</summary>
        private void InitializeTribute()
        {
            tributeTargets = new int[settlements.Count]; tributeOwners = new int[settlements.Count]; tributeCarriers = new int[settlements.Count];
            Array.Fill(tributeTargets,-1); Array.Fill(tributeOwners,-1); Array.Fill(tributeCarriers,-1);
        }

        public int TributeTarget(int site) => tributeTargets != null && (uint)site < tributeTargets.Length ? tributeTargets[site] : -1;

        /// <summary>Validate both current owners and the available route domain. A negative destination stops future dispatch.</summary>
        private bool CanSetTribute(int faction,int source,int destination)
        {
            if (!ClassicRules || benchmark || !ValidPlayer(faction) || IsEliminated(faction) ||
                (uint)source >= (uint)settlements.Count || settlements[source].Owner != faction) return false;
            if (destination == -1) return true;
            return source != destination && OwnsTransportSite(faction,source) && (OwnsTransportSite(faction,destination) ||
                ClassicEconomy.IsOutpost(settlements[source].Kind) && CanDeliverLandCargo(faction,destination));
        }

        /// <summary>Start or stop a persistent physical supply route; existing dispatched carriers are not recalled.</summary>
        public bool QueueTribute(int faction,int source,int destination)
        {
            if (Result != MatchResult.Running || !CanSetTribute(faction,source,destination)) return false;
            orders.Add(new Order { Kind = OrderKind.Tribute, Faction = faction, SettlementId = source, TargetId = destination }); return true;
        }

        private void ApplyTribute(Order order)
        {
            int source = order.SettlementId;
            if (!CanSetTribute(order.Faction,source,order.TargetId)) return;
            tributeTargets[source] = order.TargetId; tributeOwners[source] = order.TargetId < 0 ? -1 : order.Faction;
        }

        /// <summary>Native village tribute is food-only; outpost dispatch prefers gold.
        /// Village dispatch retains a provisional one-carrier limit; outposts may dispatch each refresh.</summary>
        private void ResolveTribute()
        {
            if (tributeTargets == null || Result != MatchResult.Running || Tick % TributeInterval != 0 && Tick % ClassicOutposts.RefreshTicks != 0) return;
            for (int source = 0; source < tributeTargets.Length; source++)
            {
                bool outpost = ClassicEconomy.IsOutpost(settlements[source].Kind);
                if (Tick % (outpost ? ClassicOutposts.RefreshTicks : TributeInterval) != 0) continue;
                int destination = tributeTargets[source], owner = tributeOwners[source];
                if (destination < 0) continue;
                if (!ValidPlayer(owner) || IsEliminated(owner) || settlements[source].Owner != owner ||
                    (uint)destination >= (uint)settlements.Count ||
                    (settlements[destination].Owner != owner &&
                     (!outpost || !ValidPlayer(settlements[destination].Owner) ||
                      IsEliminated(settlements[destination].Owner) || IsHostile(owner,settlements[destination].Owner))))
                { tributeTargets[source] = tributeOwners[source] = -1; continue; }
                if (!CanSetTribute(owner,source,destination)) continue;
                int previous = tributeCarriers[source];
                if (!outpost && automaticTributeCarriers.Contains(previous) && TryGetUnit(previous,out UnitState existing) && existing.OnField &&
                    existing.Faction == owner && existing.TransportAction != TransportAction.None) continue;
                tributeCarriers[source] = -1;
                var stock = localEconomies[source]; var target = localEconomies[destination];
                int goldCap = SettlementStockCapacity(destination,true), foodCap = SettlementStockCapacity(destination,false);
                // Avoid launching into a full destination. Remaining cargo is retained if capacity changes en route.
                int availableGold = stock.Gold; int availableFood = stock.Food;
                if (outpost)
                {
                    if (settlements[source].Kind == SettlementKind.RomanOutpost) availableGold = Math.Max(0, availableGold - ClassicOutposts.RomanRequiredGold);
                    if (garrisons[source].Count > 0) availableFood = Math.Max(0, availableFood - 100);
                    if (OutpostSellsFood(owner,source)) availableFood = 0;
                }
                bool gold = settlements[source].Kind != SettlementKind.Village &&
                    CanDispatchAutomaticStock(outpost,availableGold) && target.Gold < goldCap;
                if (!gold && (!CanDispatchAutomaticStock(outpost,availableFood) || target.Food >= foodCap)) continue;
                int yard = ShipyardAt(source), targetYard = ShipyardAt(destination);
                bool boat = OwnsTransportSite(owner,destination) && NavalEnabled && shipyardDocks.TryGetValue(yard,out DockPair from) && shipyardDocks.TryGetValue(targetYard,out DockPair to) &&
                    structures[yard].Alive && structures[targetYard].Alive && WaterRegion(from.Water) == WaterRegion(to.Water);
                // Resolve the actual spawn point and destination before committing a paid carrier.
                Position endpoint;
                if (boat)
                {
                    if (!TryCargoDock(source, out var departure) || !TryCargoDock(destination, out var arrival) ||
                        WaterRegion(departure.Water) <= 0 || WaterRegion(departure.Water) != WaterRegion(arrival.Water)) continue;
                    endpoint = arrival.Water;
                }
                else
                {
                    if (!TryCargoMulePlacement(source, out var fromLand) || !TryLandCargoPoint(destination, out endpoint, fromLand) ||
                        !HasLandCargoRoute(owner, fromLand, endpoint)) continue;
                }
                int id = nextUnitId;
                var creation = new Order { Faction = owner, SettlementId = source, TargetId = yard, ExpectedItem = outpost ? Math.Min(LargeCargoLoad,gold ? availableGold : availableFood) : LargeCargoLoad, Append = gold };
                if (boat)
                {
                    // Automatic outpost loads may be any amount, unlike the two manual sizes.
                    if (!CanCreateCargoBoat(owner,yard,gold,LargeCargoLoad)) continue;
                    CreateLoadedCargoBoat(creation);
                }
                else
                {
                    // Automatic carriers use the already validated stock and route, never the manual
                    // creation acknowledgement or the manual departure order.
                    CreateLoadedMule(creation);
                }
                if (nextUnitId == id || !TryGetUnit(id,out UnitState carrier)) continue;
                var unload = gold ? TransportAction.UnloadGold : TransportAction.UnloadFood;
                // Start unloading immediately, using the same physical transfer pipeline as manual orders.
                int slot = unitSlots[id];
                carrier.TransportAction = unload;
                carrier.TransportSite = destination; carrier.TransportLoadLimit = LargeCargoLoad; carrier.Destination = endpoint;
                carrier.TacticalMode = TacticalOrderMode.None; units[slot] = carrier;
                int index = activeTransports.BinarySearch(id); if (index < 0) activeTransports.Insert(~index,id);
                tributeCarriers[source] = id; automaticTributeCarriers.Add(id);
            }
        }
    }
}
