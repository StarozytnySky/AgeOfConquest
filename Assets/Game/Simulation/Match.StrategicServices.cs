using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Economy rules from OUTPOST_IDLE.VS and VXCONST.INI; stock saturates at the original holder capacity.</summary>
    public static class ClassicOutposts
    {
        public const int RefreshTicks = 2 * Match.TicksPerSecond;
        public const int InitialGold = 500, FoodSale = 20, FoodReturn = 10, RomanRequiredGold = 2000, RomanReturn = 8;

        /// <summary>Advance a single two-second exchange; do not consume food when the gold store cannot accept payment.</summary>
        public static SettlementEconomy Advance(SettlementEconomy stock, SettlementKind kind, bool sellFood, int goldCapacity = -1)
        {
            int capacity = goldCapacity < 0 ? ClassicEconomy.Capacity(kind) : goldCapacity;
            if (kind == SettlementKind.GallicOutpost && sellFood && stock.Food > FoodSale && stock.Gold <= capacity - FoodReturn)
            { stock.Food -= FoodSale; stock.Gold += FoodReturn; }
            else if (kind == SettlementKind.RomanOutpost && stock.Gold >= RomanRequiredGold)
                stock.Gold = Math.Max(stock.Gold, Math.Min(capacity, stock.Gold + RomanReturn));
            return stock;
        }
    }

    public sealed partial class Match
    {
        public const int ScoutAreaGold = 200, ScoutAreaTicks = 30 * TicksPerSecond;
        // Native Scout Area radius is not exposed in COMMANDS.XML; use six fog cells pending calibration.
        public const int ScoutAreaRadiusCells = 6;
        private bool[] outpostSales;
        private readonly List<ScoutSight> scoutSight = new List<ScoutSight>();

        /// <summary>Reuse at most two generated neutral village pads, leaving at least one village and all assigned homes intact.</summary>
        private void PrepareOutposts()
        {
            int remaining = 0;
            foreach (var site in settlements) if (site.Kind == SettlementKind.Village && site.Owner < 0) remaining++;
            int created = 0;
            for (int i = 0; i < settlements.Count && remaining > 1 && created < 2; i++)
            {
                var site = settlements[i];
                if (site.Kind != SettlementKind.Village || site.Owner >= 0) continue;
                site.Kind = created == 0 ? SettlementKind.GallicOutpost : SettlementKind.RomanOutpost;
                settlements[i] = site;
                localEconomies[i] = new SettlementEconomy { Gold = ClassicOutposts.InitialGold };
                remaining--; created++;
            }
        }

        /// <summary>Allocate policy after all independent settlements have been placed.</summary>
        private void InitializeStrategicServices() => outpostSales = new bool[settlements.Count];

        /// <summary>Read the current Gallic outpost exchange policy for its owner.</summary>
        public bool OutpostSellsFood(int faction, int site) => ValidPlayer(faction) && OwnsTransportSite(faction,site) && outpostSales != null &&
            settlements[site].Kind == SettlementKind.GallicOutpost && outpostSales[site];

        /// <summary>Queue the original Sell Food or Stop Selling Food command.</summary>
        public bool QueueOutpostSales(int faction, int site, bool enabled)
        {
            if (!ClassicRules || benchmark || Result != MatchResult.Running || !ValidPlayer(faction) || IsEliminated(faction) ||
                !OwnsTransportSite(faction,site) || settlements[site].Kind != SettlementKind.GallicOutpost) return false;
            orders.Add(new Order { Kind = OrderKind.OutpostSales, Faction = faction, SettlementId = site, Append = enabled });
            return true;
        }

        /// <summary>Clear the previous owner's sale preference when ownership changes.</summary>
        private void ResetOutpostPolicy(int site) { if (outpostSales != null) outpostSales[site] = false; }

        /// <summary>Check the Roman tavern, Free Wine research and local payment before arming temporary reconnaissance.</summary>
        public bool CanScoutArea(int faction, int site) => Result == MatchResult.Running && Fog != null && InfrastructureEnabled &&
            OwnsGarrison(faction,site) && NationOf(faction) == Civilization.Roman && ServiceOperational(site,SettlementService.Tavern) &&
            LocalResearch(site,"Free Wine") != 0 && localEconomies[site].Gold >= ScoutAreaGold;

        /// <summary>Queue temporary visibility, revalidating the owner's resources and target at execution.</summary>
        public bool QueueScoutArea(int faction, int site, Position center)
        {
            if (!CanScoutArea(faction,site) || !World.Contains(center)) return false;
            orders.Add(new Order { Kind = OrderKind.ScoutArea, Faction = faction, SettlementId = site, Destination = center });
            return true;
        }

        private void ApplyStrategicService(Order order)
        {
            int faction = order.Faction, site = order.SettlementId;
            if (order.Kind == OrderKind.OutpostSales)
            {
                if (ValidPlayer(faction) && !IsEliminated(faction) && OwnsTransportSite(faction,site) && settlements[site].Kind == SettlementKind.GallicOutpost)
                    outpostSales[site] = order.Append;
                return;
            }
            if (!CanScoutArea(faction,site) || !World.Contains(order.Destination)) return;
            var stock = localEconomies[site]; stock.Gold -= ScoutAreaGold; localEconomies[site] = stock;
            scoutSight.Add(new ScoutSight { Owner = faction, Center = order.Destination, EndTick = Tick + ScoutAreaTicks });
        }

        /// <summary>Expire paid sight and execute local outpost production before automatic dispatch.</summary>
        private void ResolveStrategicServices()
        {
            for (int i = scoutSight.Count - 1; i >= 0; i--)
                if (Tick >= scoutSight[i].EndTick || IsEliminated(scoutSight[i].Owner)) scoutSight.RemoveAt(i);
            if (Tick % ClassicOutposts.RefreshTicks != 0) return;
            for (int i = 0; i < settlements.Count; i++)
            {
                var site = settlements[i];
                if (!ClassicEconomy.IsOutpost(site.Kind) || !ValidPlayer(site.Owner) || IsEliminated(site.Owner)) continue;
                localEconomies[i] = ClassicOutposts.Advance(localEconomies[i],site.Kind,outpostSales[i],SettlementStockCapacity(i,true));
            }
        }
    }
}
