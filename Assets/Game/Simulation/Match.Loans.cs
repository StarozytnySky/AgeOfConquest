using System;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        public const int LoanAmount = 4000, LoanInterestPercent = 10, LoanPeriod = 180 * TicksPerSecond;
        private struct LoanState { public int Principal, Due; }
        private LoanState[] loans;
        private void InitializeLoans() => loans = new LoanState[settlements.Count];
        public int LoanOutstanding(int faction, int site) => InfrastructureEnabled && OwnsGarrison(faction, site) ? loans[site].Principal : 0;

        /// <summary>Read the remaining ticks until the next provisional interest charge for an owned settlement.</summary>
        public int LoanInterestRemaining(int faction,int site) =>
            LoanOutstanding(faction,site) > 0 ? Math.Max(0,loans[site].Due-Tick) : 0;
        /// <summary>Borrow at a researched Gaul tavern, or repay as much as the local gold stock allows.</summary>
        private bool CanLoanAction(int faction, int site, TownAction action)
        {
            if (!InfrastructureEnabled || !OwnsGarrison(faction, site)) return false;
            var debt = loans[site]; var e = localEconomies[site];
            if (action == TownAction.TakeLoan) return NationOf(faction) == Civilization.Gaul && LocalResearch(site, "Free Beer") != 0 && debt.Principal == 0 && e.Gold <= SettlementStockCapacity(site,true) - LoanAmount;
            return action == TownAction.RepayLoan && debt.Principal > 0 && e.Gold > 0;
        }
        private void ApplyLoanAction(int site, TownAction action)
        {
            var e = localEconomies[site]; var debt = loans[site];
            if (action == TownAction.TakeLoan) { debt.Principal = LoanAmount; debt.Due = Tick + LoanPeriod; e.Gold += LoanAmount; }
            else { int pay = Math.Min(e.Gold, debt.Principal); e.Gold -= pay; debt.Principal -= pay; if (debt.Principal == 0) debt.Due = 0; }
            localEconomies[site] = e; loans[site] = debt;
        }
        /// <summary>Provisional engine-side interest interpretation: add 10% of outstanding debt each reference 180-second interval.</summary>
        private void ResolveLoans()
        {
            // The 180-second interval is relative to the borrowing tick, not to the world clock's second.
            if (!InfrastructureEnabled) return;
            for (int site = 0; site < loans.Length; site++)
            {
                var loan = loans[site]; if (loan.Principal <= 0 || Tick < loan.Due) continue;
                loan.Principal = (int)Math.Min(1000000, (long)loan.Principal + (long)loan.Principal * LoanInterestPercent / 100);
                loan.Due += LoanPeriod; loans[site] = loan;
            }
        }
    }
}
