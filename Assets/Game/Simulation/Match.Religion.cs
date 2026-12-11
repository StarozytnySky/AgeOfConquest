using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        public const int BaseHealAmount = 19;
        // Both original mage Heal clips use duration 2184 ms and action time 728 ms.
        public const int HealPeriod = 44, HealAction = 15;
        private struct LearnPlan { public int Target, NextTick; public bool InRange; }
        private readonly SortedDictionary<int, LearnPlan> learnOrders = new SortedDictionary<int, LearnPlan>();
        private readonly List<int> learnUpdates = new List<int>();
        private readonly List<int> learnNearby = new List<int>();
        private struct HealPlan { public int Target, NextTick, Amount; public bool InRange; }
        private readonly SortedDictionary<int, HealPlan> healOrders = new SortedDictionary<int, HealPlan>();
        private readonly List<int> healUpdates = new List<int>();
        private static bool IsHealer(UnitState unit) => unit.ClassId == ClassicUnitClass.GDruid || unit.ClassId == ClassicUnitClass.RPriest;
        private bool CanHeal(UnitState healer, UnitState target) => healer.OnField && IsHealer(healer) && target.OnField && target.Id != healer.Id &&
            !IsHostile(healer.Faction, target.Faction) && CanSeeUnit(healer.Faction, target) && target.Health < GetUnitSpec(target).Health &&
            target.ClassId != ClassicUnitClass.ShipL && target.ClassId != ClassicUnitClass.ShipS && !IsChannelingRitual(target.Id);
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
            healOrders[healer.Id] = new HealPlan { Target = target.Id, Amount = BaseHealAmount + EffectiveLevel(healer) };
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
                    healer.Destination = target.Position; plan.InRange = false;
                }
                else
                {
                    healer.Destination = healer.Position;
                    if (!plan.InRange) { plan.InRange = true; plan.NextTick = Tick + HealAction; healer.RitualHidden = false; hiddenOwners.Remove(healer.Id); }
                    if (Tick >= plan.NextTick)
                    {
                        healer.RitualHidden = false; hiddenOwners.Remove(healer.Id);
                        HealItemTarget(target.Id, plan.Amount);
                        plan.NextTick = Tick + HealPeriod;
                    }
                }
                healOrders[id] = plan; units[unitSlots[id]] = healer;
            }
            ResolveLearnOrders();
        }

        /// <summary>Learning uses personal XP only and cannot target enemies, hidden or held units.</summary>
        public bool CanLearnFrom(int faction, int learnerId, int teacherId) => ClassicRules && !benchmark &&
            OwnsLivingUnit(faction, learnerId) && TryGetUnit(learnerId, out UnitState learner) &&
            TryGetUnit(teacherId, out UnitState teacher) && CanLearn(learner, teacher);

        private bool CanLearn(UnitState learner, UnitState teacher) => learner.OnField && IsHealer(learner) &&
            teacher.OnField && learner.Id != teacher.Id && teacher.Experience > learner.Experience &&
            !IsHostile(learner.Faction, teacher.Faction) && CanSeeUnit(learner.Faction, teacher);

        /// <summary>Queue the original targeted Learn command; no research prerequisite appears on this command declaration.</summary>
        public bool QueueLearn(int faction, int learnerId, int teacherId)
        {
            if (Result != MatchResult.Running || !CanLearnFrom(faction, learnerId, teacherId)) return false;
            orders.Add(new Order { Kind = OrderKind.Learn, Faction = faction, UnitId = learnerId, TargetId = teacherId });
            return true;
        }

        public bool IsLearning(int faction, int id) => OwnsLivingUnit(faction, id) && learnOrders.ContainsKey(id);

        private void ApplyLearnOrder(Order order)
        {
            if (!CanLearnFrom(order.Faction, order.UnitId, order.TargetId)) return;
            int id = order.UnitId;
            CancelTactical(id); SuspendHeroFollow(id);
            ApplyMoveTo(id, units[unitSlots[order.TargetId]].Position, 0);
            learnOrders[id] = new LearnPlan { Target = order.TargetId };
        }

        /// <summary>Deterministic local replacement for native FindUnit2HTL(3), whose selection policy is unknown.</summary>
        private int FindTeacher(UnitState learner)
        {
            int range = TacticalSight(learner), bestId = -1;
            long best = (long)range * range;
            if (useSpatialGrid) grid.CollectWithin(units, learner.Position, range, learnNearby);
            int count = useSpatialGrid ? learnNearby.Count : units.Count;
            for (int i = 0; i < count; i++)
            {
                var candidate = units[useSpatialGrid ? learnNearby[i] : i];
                if (!CanLearn(learner, candidate)) continue;
                long distance = learner.Position.DistanceSquared(candidate.Position);
                if (distance > best || distance == best && bestId >= 0 && candidate.Id >= bestId) continue;
                best = distance; bestId = candidate.Id;
            }
            return bestId;
        }

        /// <summary>Approach a teacher, learn at the original Teach action moment, and cap personal XP at the teacher's XP.</summary>
        private void ResolveLearnOrders()
        {
            learnUpdates.Clear(); foreach (var pair in learnOrders) learnUpdates.Add(pair.Key);
            foreach (int id in learnUpdates)
            {
                if (!TryGetUnit(id, out UnitState learner) || !OwnsLivingUnit(learner.Faction, id)) { learnOrders.Remove(id); continue; }
                LearnPlan plan = learnOrders[id];
                if (!TryGetUnit(plan.Target, out UnitState teacher) || !CanLearn(learner, teacher))
                {
                    int replacement = FindTeacher(learner);
                    if (replacement < 0 || !TryGetUnit(replacement, out teacher))
                    { learnOrders.Remove(id); learner.Destination = learner.Position; units[unitSlots[id]] = learner; continue; }
                    plan = new LearnPlan { Target = replacement };
                }
                int range = GetUnitSpec(learner).Range;
                if (learner.Position.DistanceSquared(teacher.Position) > (long)range * range)
                { learner.Destination = teacher.Position; plan.InRange = false; }
                else
                {
                    learner.Destination = learner.Position;
                    bool priest = learner.ClassId == ClassicUnitClass.RPriest;
                    if (!plan.InRange) { plan.InRange = true; plan.NextTick = Tick + ClassicCombat.AnimationTicks(priest ? 280 : 560); }
                    if (Tick >= plan.NextTick)
                    {
                        int gain = (ClassicProgression.Level(learner.Experience) + 3) / 4;
                        ClassicProgression.Grant(ref learner, Math.Min(gain, teacher.Experience - learner.Experience));
                        plan.NextTick = Tick + ClassicCombat.AnimationTicks(priest ? 630 : 1330);
                    }
                }
                learnOrders[id] = plan; units[unitSlots[id]] = learner;
            }
        }
    }
}
