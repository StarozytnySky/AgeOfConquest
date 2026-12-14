using System;

namespace Aoc.Simulation
{
    /// <summary>One-shot cargo commands; settlement ownership is checked again on arrival.</summary>
    public enum TransportAction { None, LoadFood, UnloadFood, LoadGold, UnloadGold, UnloadCargo }

    /// <summary>Reference supply intervals and provisional transfer/healing parameters.</summary>
    public static class ClassicSupply
    {
        public const int MealTicks = 10 * Match.TicksPerSecond;
        public const int HungerTicks = 5 * Match.TicksPerSecond;
        public const int HungerDamage = 5, MinimumHealthPercent = 10;
        public const int MealFood = 1, HealPerMeal = 5;
        public const int SupplyRadius = 4500, ArrivalRadius = 2000;
        // The base Wagon definition has no price. Cargo and recruitment are provisional.
        public const int CargoCapacity = 1000, MuleGold = 50;

        /// <summary>Resolve the provisional mule price without modifying observed reference values.</summary>
        public static int RecruitmentGold(ClassicUnitClass id) =>
            id == ClassicUnitClass.Wagon ? MuleGold : ClassicUnitCatalog.Get(id).Gold;

        /// <summary>Return the individual food limit, excluding the cargo-only transport prototype.</summary>
        public static int FoodCapacity(ClassicUnitClass id) =>
            id == ClassicUnitClass.Legacy || id == ClassicUnitClass.Wagon || id == ClassicUnitClass.ShipS ? 0 :
            Math.Max(0, ClassicUnitCatalog.Get(id).MaxFood);

        /// <summary>Apply a scheduled meal or starvation check, preserving the reference health floor.</summary>
        public static void Advance(ref UnitState unit, int maximumHealth, bool meal)
        {
            if (!unit.Alive || FoodCapacity(unit.ClassId) == 0) return;
            if (unit.Food >= MealFood)
            {
                if (meal)
                {
                    unit.Food -= MealFood;
                    unit.Health = Math.Min(maximumHealth, unit.Health + HealPerMeal);
                }
                return;
            }
            int floor = Math.Max(1, (maximumHealth * MinimumHealthPercent + 99) / 100);
            if (unit.Health > floor) unit.Health = Math.Max(floor, unit.Health - HungerDamage);
        }

        /// <summary>Recognize resource-specific and contextual deliveries without changing existing enum values.</summary>
        public static bool IsUnload(TransportAction action) => action == TransportAction.UnloadFood || action == TransportAction.UnloadGold || action == TransportAction.UnloadCargo;

        /// <summary>Deliver both resource balances independently, retaining any overflow in legacy mixed carriers.</summary>
        public static int DeliverCargo(ref SettlementEconomy site, ref UnitState carrier, int goldLimit, int foodLimit) =>
            Transfer(ref site, ref carrier, TransportAction.UnloadGold, goldLimit) +
            Transfer(ref site, ref carrier, TransportAction.UnloadFood, foodLimit);

        /// <summary>Transfer as much as possible between one local stock and a living mule, conserving resources.</summary>
        public static int Transfer(ref SettlementEconomy site, ref UnitState mule, TransportAction action, int stockLimit = ClassicEconomy.StockLimit, int loadLimit = CargoCapacity)
        {
            if (!mule.Alive || (mule.ClassId != ClassicUnitClass.Wagon && mule.ClassId != ClassicUnitClass.ShipS)) return 0;
            int free = Math.Min(Math.Max(0, loadLimit), Math.Max(0, CargoCapacity - mule.CargoGold - mule.CargoFood));
            switch (action)
            {
                case TransportAction.LoadFood: return Move(ref site.Food, ref mule.CargoFood, free);
                case TransportAction.LoadGold: return Move(ref site.Gold, ref mule.CargoGold, free);
                case TransportAction.UnloadFood: return Move(ref mule.CargoFood, ref site.Food, stockLimit - site.Food);
                case TransportAction.UnloadGold: return Move(ref mule.CargoGold, ref site.Gold, stockLimit - site.Gold);
                default: return 0;
            }
        }

        /// <summary>Move a bounded quantity without allowing negative stock or creating resources.</summary>
        private static int Move(ref int from, ref int to, int capacity)
        {
            int amount = Math.Max(0, Math.Min(from, capacity));
            from -= amount; to += amount;
            return amount;
        }
    }
}
