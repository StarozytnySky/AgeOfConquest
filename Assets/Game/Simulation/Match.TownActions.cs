using System;

namespace Aoc.Simulation
{
    public enum TownAction { IncreasePopulation, BuyFood, InvestGold, TakeLoan, RepayLoan }
    public sealed partial class Match
    {
        private struct TownPlan { public int Owner, Finish; public TownAction Action; }
        private TownPlan[] townPlans;
        /// <summary>Validate local ownership, service availability, immediate payments and timed work separately.</summary>
        public bool CanTownAction(int faction, int site, TownAction action)
        {
            if (!OwnsGarrison(faction, site) || (uint)action > (uint)TownAction.RepayLoan) return false;
            if (InfrastructureEnabled && !ServiceOperational(site,SettlementService.Tavern)) return false;
            // COMMANDS.XML marks Buy Food, Get Loan and Repay Loan immediate, not traincommand.
            // They do not occupy or replace the existing timed job; the local stock is revalidated at execution.
            bool timed = action == TownAction.IncreasePopulation || action == TownAction.InvestGold;
            if (timed && (townPlans[site].Finish != 0 || InfrastructureEnabled &&
                (ResearchRemaining(faction, site, SettlementService.Tavern) > 0 || ServiceHasRecruitment(site, SettlementService.Tavern)))) return false;
            if (action == TownAction.TakeLoan || action == TownAction.RepayLoan) return CanLoanAction(faction, site, action);
            if (InfrastructureEnabled && action == TownAction.InvestGold && LocalResearch(site, "Free Wine") == 0) return false;
            var economy = localEconomies[site];
            if (action == TownAction.IncreasePopulation) return economy.Food >= (NationOf(faction) == Civilization.Gaul ? 400 : 800) &&
                economy.Population <= SettlementPopulationGrowthLimit(site) - 10;
            if (action == TownAction.BuyFood)
                return NationOf(faction) == Civilization.Roman && economy.Gold >= 500 &&
                    economy.Food < SettlementStockCapacity(site,false);
            return NationOf(faction) == Civilization.Roman && economy.Gold >= 4000;
        }
        public int TownActionRemaining(int faction, int site) => OwnsGarrison(faction, site) ? Math.Max(0, townPlans[site].Finish - Tick) : 0;
        /// <summary>Report remaining work only for the corresponding timed action; instant actions have no timer.</summary>
        public int TownActionRemaining(int faction, int site, TownAction action) => OwnsGarrison(faction, site) &&
            townPlans[site].Owner == faction && townPlans[site].Action == action ? TownActionRemaining(faction, site) : 0;

        public bool QueueTownAction(int faction, int site, TownAction action)
        {
            if (Result != MatchResult.Running || !CanTownAction(faction, site, action)) return false;
            orders.Add(new Order { Kind = OrderKind.TownAction, Faction = faction, SettlementId = site, TargetId = (int)action }); return true;
        }
        private void ApplyTownAction(Order order)
        {
            var action = (TownAction)order.TargetId; int site = order.SettlementId, faction = order.Faction;
            if (!CanTownAction(faction, site, action)) return;
            if (action == TownAction.TakeLoan || action == TownAction.RepayLoan) { ApplyLoanAction(site, action); return; }
            var e = localEconomies[site]; int duration;
            if (action == TownAction.IncreasePopulation) { e.Food -= NationOf(faction) == Civilization.Gaul ? 400 : 800; duration = 10; }
            else if (action == TownAction.BuyFood) { e.Gold -= 500; e.Food = Math.Max(e.Food, Math.Min(SettlementStockCapacity(site,false), e.Food + 500)); duration = 0; }
            else { e.Gold -= 4000; duration = 300; }
            localEconomies[site] = e;
            if (duration > 0) townPlans[site] = new TownPlan { Owner = faction, Finish = Tick + duration * TicksPerSecond, Action = action };
        }
        private void ResolveTownActions()
        {
            for (int site = 0; site < townPlans.Length; site++)
            {
                var plan = townPlans[site]; if (plan.Finish == 0) continue;
                if (!OwnsGarrison(plan.Owner, site)) { townPlans[site] = default; continue; }
                if (InfrastructureEnabled && !ServiceOperational(site,SettlementService.Tavern)) { plan.Finish++; townPlans[site] = plan; continue; }
                if (Tick < plan.Finish) continue;
                var e = localEconomies[site];
                if (plan.Action == TownAction.IncreasePopulation)
                    e.Population = Math.Max(e.Population,Math.Min(SettlementPopulationGrowthLimit(site),e.Population + 10));
                else if (plan.Action == TownAction.InvestGold) e.Gold = Math.Max(e.Gold, Math.Min(SettlementStockCapacity(site,true), e.Gold + 6000));
                localEconomies[site] = e; townPlans[site] = default;
            }
        }
    }
}
