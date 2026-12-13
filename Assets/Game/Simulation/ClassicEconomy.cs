using System;

namespace Aoc.Simulation
{
    /// <summary>Local settlement inventory and civilian population. Fractional production remains local.</summary>
    public struct SettlementEconomy
    {
        public int Gold, Food, Population;
        internal int GoldRemainder, FoodRemainder;
    }

    public enum RecruitmentStatus
    {
        Available, InvalidClass, InvalidSettlement, NotOwned, NoRecruitment, InsufficientGold, InsufficientPopulation, MissingEquipment, ServiceBusy, ClassLimit
    }

    /// <summary>Reference economy constants with provisional growth and initial neutral stocks.</summary>
    public static class ClassicEconomy
    {
        public const int ProductionTicks = 2 * Match.TicksPerSecond;
        public const int GrowthTicks = 20 * Match.TicksPerSecond;
        public const int GoldPerHundred = 24, FoodPerHundred = 20;
        public const int MinimumPopulation = 10, DefaultPopulation = 100;
        public const int InitialGold = 2500, InitialFood = 220;
        public const int ShipyardStockLimit = 10000, VillageStockLimit = 5000;
        public static bool IsOutpost(SettlementKind kind) => kind == SettlementKind.GallicOutpost || kind == SettlementKind.RomanOutpost;
        public static int Capacity(SettlementKind kind) => kind == SettlementKind.Shipyard || IsOutpost(kind) ? ShipyardStockLimit : kind == SettlementKind.Village ? VillageStockLimit : StockLimit;
        public const int StockLimit = 100000, PopulationLimit = 1000000;

        /// <summary>Initialize a home or neutral settlement; neutral starting population and food are provisional.</summary>
        public static SettlementEconomy Create(bool home, int startingPopulation)
        {
            if (startingPopulation != 50 && startingPopulation != 100 && startingPopulation != 150)
                throw new ArgumentOutOfRangeException(nameof(startingPopulation));
            return new SettlementEconomy { Population = home ? startingPopulation : 50,
                Gold = home ? InitialGold : 0, Food = home ? InitialFood : 0 };
        }

        /// <summary>Advance production and population on their fixed tick boundaries, without pooling inventories.</summary>
        public static SettlementEconomy Advance(SettlementEconomy state, SettlementKind kind, int tick, int townFoodRate = 0, int populationGrowthLimit = PopulationLimit, int goldCapacity = -1, int foodCapacity = -1)
        {
            if (populationGrowthLimit < 0 || goldCapacity < -1 || foodCapacity < -1)
                throw new ArgumentOutOfRangeException(nameof(populationGrowthLimit));
            if (tick <= 0 || kind == SettlementKind.Shipyard || IsOutpost(kind)) return state;
            int goldLimit = goldCapacity < 0 ? Capacity(kind) : goldCapacity;
            int foodLimit = foodCapacity < 0 ? Capacity(kind) : foodCapacity;
            if (tick % ProductionTicks == 0)
            {
                if (kind == SettlementKind.Village)
                    Produce(ref state.Food, ref state.FoodRemainder, state.Population, FoodPerHundred, foodLimit);
                else
                {
                    Produce(ref state.Gold, ref state.GoldRemainder, state.Population, GoldPerHundred, goldLimit);
                    if (townFoodRate > 0) Produce(ref state.Food, ref state.FoodRemainder, state.Population, townFoodRate, foodLimit);
                }
            }
            if (tick % GrowthTicks == 0 && state.Population < populationGrowthLimit)
                state.Population++;
            return state;
        }

        /// <summary>Preserve fractional production with a bounded integer remainder; discard overflow at capacity.</summary>
        private static void Produce(ref int stock, ref int remainder, int population, int rate, int capacity)
        {
            // A full store cannot produce more, but production must not erase existing overflow.
            if (stock >= capacity) { remainder = 0; return; }
            long scaled = (long)population * rate + remainder;
            long total = stock + scaled / 100;
            stock = (int)Math.Min(capacity, total);
            remainder = stock == capacity ? 0 : (int)(scaled % 100);
        }

        /// <summary>Check the local prerequisites without mutating stock or population.</summary>
        public static RecruitmentStatus Check(SettlementKind kind, SettlementEconomy state, int gold, bool transport = false)
        {
            if (kind == SettlementKind.Shipyard || IsOutpost(kind) || kind == SettlementKind.Village && !transport) return RecruitmentStatus.NoRecruitment;
            if (gold < 0) return RecruitmentStatus.InvalidClass;
            if (state.Population <= MinimumPopulation) return RecruitmentStatus.InsufficientPopulation;
            if (state.Gold < gold) return RecruitmentStatus.InsufficientGold;
            return RecruitmentStatus.Available;
        }

        /// <summary>Debit a previously validated recruitment after successful unit placement.</summary>
        internal static SettlementEconomy Debit(SettlementEconomy state, int gold)
        {
            state.Gold -= gold;
            state.Population--;
            return state;
        }
    }
}
