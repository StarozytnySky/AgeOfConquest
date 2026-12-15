using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        public const int MassHealBudget = 500, JupiterUnitDamage = 300, JupiterHeroDamage = 50;
        private readonly SortedDictionary<int, int> jupiterOrders = new SortedDictionary<int, int>();
        private readonly List<int> jupiterUpdates = new List<int>();
        private readonly List<int> deathHealers = new List<int>();
        private readonly List<int> massHealTargets = new List<int>();
        public bool CanMassHeal(int faction, int id) => InfrastructureEnabled && OwnsLivingUnit(faction,id) && HasPlayerResearch(faction,"Mass Heal") && units[unitSlots[id]].ClassId == ClassicUnitClass.GDruid;
        public bool CanWrath(int faction, int id) => InfrastructureEnabled && OwnsLivingUnit(faction,id) && HasPlayerResearch(faction,"Wrath of Jupiter") && units[unitSlots[id]].ClassId == ClassicUnitClass.RPriest;
        public bool QueueMassHeal(int faction, int id)
        {
            if (Result != MatchResult.Running || !CanMassHeal(faction,id)) return false;
            orders.Add(new Order { Kind = OrderKind.MassHeal, Faction = faction, UnitId = id }); return true;
        }
        private bool ValidJupiterTarget(int faction, int target) => TryGetUnit(target,out UnitState u) && u.OnField && IsHostile(faction,u.Faction) && CanSeeUnit(faction,u);
        public bool QueueWrath(int faction, int id, int target)
        {
            if (Result != MatchResult.Running || !CanWrath(faction,id) || !ValidJupiterTarget(faction,target)) return false;
            orders.Add(new Order { Kind = OrderKind.Jupiter, Faction = faction, UnitId = id, TargetId = target }); return true;
        }
        private void ApplySacrifice(Order order)
        {
            int id = order.UnitId;
            if (order.Kind == OrderKind.MassHeal)
            {
                if (!CanMassHeal(order.Faction,id)) return;
                CancelTactical(id); DamageItemTarget(id, int.MaxValue); return;
            }
            if (!CanWrath(order.Faction,id) || !ValidJupiterTarget(order.Faction,order.TargetId)) return;
            CancelTactical(id); SuspendHeroFollow(id);
            var target = units[unitSlots[order.TargetId]];
            ApplyMoveTo(id,target.Position,0);
            var u = units[unitSlots[id]]; u.TacticalMode = TacticalOrderMode.Move; u.TacticalDestination = target.Position; units[unitSlots[id]] = u;
            jupiterOrders[id] = order.TargetId;
        }
        /// <summary>Priest approaches a live hostile target, sacrifices itself, and inflicts the reference target-type damage.</summary>
        private void ResolveJupiterOrders()
        {
            if (jupiterOrders.Count == 0) return;
            jupiterUpdates.Clear(); foreach (var pair in jupiterOrders) jupiterUpdates.Add(pair.Key);
            foreach (int id in jupiterUpdates)
            {
                int targetId = jupiterOrders[id];
                if (!TryGetUnit(id,out UnitState priest) || !CanWrath(priest.Faction,id) || !ValidJupiterTarget(priest.Faction,targetId))
                {
                    jupiterOrders.Remove(id);
                    if (priest.OnField) { priest.Destination = priest.Position; priest.TacticalMode = TacticalOrderMode.None; units[unitSlots[id]] = priest; }
                    continue;
                }
                var target = units[unitSlots[targetId]]; int range = GetUnitSpec(priest).Range;
                if (priest.Position.DistanceSquared(target.Position) > (long)range * range)
                { priest.Destination = priest.TacticalDestination = target.Position; units[unitSlots[id]] = priest; continue; }
                jupiterOrders.Remove(id); DamageItemTarget(id,int.MaxValue);
                // The original priest death script creates Lightning3 at the target, including lethal hits.
                RecordWorldEffect(target,ClassicWorldEffectKind.Lightning3);
                DamageItemTarget(targetId,target.ClassId == ClassicUnitClass.Hero ? JupiterHeroDamage : JupiterUnitDamage,priest.Faction,priest.Id);
            }
        }
        /// <summary>Every researched druid death outside a holder distributes up to 500 healing, in stable ID order.</summary>
        private void ResolveMassHealDeaths()
        {
            if (!InfrastructureEnabled) return;
            deathHealers.Clear();
            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i]; if (!u.Alive && u.HolderSite == 0 && u.VehicleHolder == 0 && u.ClassId == ClassicUnitClass.GDruid && HasPlayerResearch(u.Faction,"Mass Heal")) deathHealers.Add(u.Id);
            }
            deathHealers.Sort();
            foreach (int id in deathHealers)
            {
                var druid = units[unitSlots[id]]; int sight = TacticalSight(druid), budget = MassHealBudget;
                massHealTargets.Clear();
                for (int i = 0; i < units.Count; i++)
                {
                    var u = units[i]; if (u.OnField && !IsHostile(druid.Faction,u.Faction) && u.Health < GetUnitSpec(u).Health && druid.Position.DistanceSquared(u.Position) <= (long)sight * sight) massHealTargets.Add(u.Id);
                }
                massHealTargets.Sort();
                foreach (int target in massHealTargets)
                {
                    var u = units[unitSlots[target]]; int give = Math.Min(budget,GetUnitSpec(u).Health-u.Health);
                    if (give <= 0) continue;
                    HealItemTarget(target,give); budget -= give; if (budget == 0) break;
                }
            }
        }
    }
}
