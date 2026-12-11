using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        public const int BaseHealAmount = 19;
        // Original script waits for animation action/finish; timing remains provisional.
        public const int HealPeriod = TicksPerSecond;
        private struct HealPlan { public int Target, NextTick; }
        private readonly SortedDictionary<int, HealPlan> healOrders = new SortedDictionary<int, HealPlan>();
        private readonly List<int> healUpdates = new List<int>();
        private static bool IsHealer(UnitState unit) => unit.ClassId == ClassicUnitClass.GDruid || unit.ClassId == ClassicUnitClass.RPriest;
        private bool CanHeal(UnitState healer, UnitState target) => healer.OnField && IsHealer(healer) && target.OnField && target.Id != healer.Id &&
            !IsHostile(healer.Faction, target.Faction) && CanSeeUnit(healer.Faction, target) && target.Health < GetUnitSpec(target).Health &&
            target.ClassId != ClassicUnitClass.ShipL && target.ClassId != ClassicUnitClass.ShipS;
        /// <summary>Queue the original targeted heal order for a living druid or priest.</summary>
        public bool QueueHeal(int faction, int healer, int target)
        {
            if (!ClassicRules || benchmark || Result != MatchResult.Running || !OwnsLivingUnit(faction, healer) ||
                !TryGetUnit(target, out UnitState victim) || !CanHeal(units[unitSlots[healer]], victim)) return false;
            orders.Add(new Order { Kind = OrderKind.Heal, Faction = faction, UnitId = healer, TargetId = target }); return true;
        }
        public bool IsHealing(int faction, int healer) => OwnsLivingUnit(faction, healer) && healOrders.ContainsKey(healer);
        private void ApplyHealOrder(Order order)
        {
            if (!OwnsLivingUnit(order.Faction, order.UnitId) || !TryGetUnit(order.TargetId, out UnitState target)) return;
            var healer = units[unitSlots[order.UnitId]]; if (!CanHeal(healer, target)) return;
            CancelTactical(healer.Id); SuspendHeroFollow(healer.Id); ApplyMoveTo(healer.Id, target.Position, 0);
            healer = units[unitSlots[healer.Id]]; healer.TacticalMode = TacticalOrderMode.None; units[unitSlots[healer.Id]] = healer;
            healOrders[healer.Id] = new HealPlan { Target = target.Id, NextTick = Tick + HealPeriod };
        }
        private void ResolveReligiousOrders()
        {
            healUpdates.Clear(); foreach (var pair in healOrders) healUpdates.Add(pair.Key);
            foreach (int id in healUpdates)
            {
                if (!TryGetUnit(id, out UnitState healer)) { healOrders.Remove(id); continue; }
                HealPlan plan = healOrders[id];
                if (!TryGetUnit(plan.Target, out UnitState target) || !CanHeal(healer, target))
                { healOrders.Remove(id); if (healer.Alive) { healer.Destination = healer.Position; units[unitSlots[id]] = healer; } continue; }
                int range = GetUnitSpec(healer).Range;
                if (healer.Position.DistanceSquared(target.Position) > (long)range * range)
                {
                    healer.Destination = target.Position; plan.NextTick = Tick + HealPeriod;
                }
                else
                {
                    healer.Destination = healer.Position;
                    if (Tick >= plan.NextTick)
                    {
                        HealItemTarget(target.Id, BaseHealAmount + ClassicProgression.Level(healer.Experience));
                        plan.NextTick = Tick + HealPeriod;
                    }
                }
                healOrders[id] = plan; units[unitSlots[id]] = healer;
            }
        }
    }
}
