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
        private struct HealPlan { public int Target, NextTick, Amount, StationaryEnd; public bool InRange, Stationary; }
        private readonly SortedDictionary<int, HealPlan> healOrders = new SortedDictionary<int, HealPlan>();
        private readonly List<int> healUpdates = new List<int>();
        private static bool IsHealer(UnitState unit) => unit.ClassId == ClassicUnitClass.GDruid || unit.ClassId == ClassicUnitClass.RPriest;
        private bool CanHeal(UnitState healer, UnitState target) => healer.OnField && IsHealer(healer) && target.OnField && target.Id != healer.Id &&
            !IsHostile(healer.Faction,target.Faction) && CanSeeUnit(healer.Faction, target) && target.Health < GetUnitSpec(target).Health &&
            target.ClassId != ClassicUnitClass.ShipL && target.ClassId != ClassicUnitClass.ShipS && !IsChannelingRitual(target.Id);
        /// <summary>Queue the original targeted heal order for a living druid or priest.</summary>
        public bool QueueHeal(int faction, int healer, int target)
        {
            if (!ClassicRules || benchmark || Result != MatchResult.Running || !OwnsLivingUnit(faction, healer) ||
                !TryGetUnit(target, out UnitState victim) || !CanHeal(units[unitSlots[healer]], victim)) return false;
            orders.Add(new Order { Kind = OrderKind.Heal, Faction = faction, UnitId = healer, TargetId = target }); return true;
        }
        public bool IsHealing(int faction, int healer) => OwnsLivingUnit(faction, healer) && healOrders.ContainsKey(healer);
        /// <summary>Read the current in-range mage action for presentation only; no order is advanced.</summary>
        public bool TryGetMageVisualAction(int observer, int id, out bool teaching, out int elapsedTicks, out Position targetPosition)
        {
            teaching = false; elapsedTicks = 0; targetPosition = default;
            if (!TryGetUnit(id, out UnitState mage) || !IsHealer(mage) || !CanSeeUnit(observer, mage)) return false;
            if (healOrders.TryGetValue(id, out HealPlan heal) && heal.InRange &&
                TryGetUnit(heal.Target, out UnitState patient) && CanSeeUnit(observer, patient))
            {
                int start = heal.Stationary ? heal.StationaryEnd - HealPeriod : heal.NextTick - HealAction;
                if (!heal.Stationary && start > Tick) start -= HealPeriod;
                elapsedTicks = Math.Max(0, Tick - start);
                targetPosition = patient.Position; return true;
            }
            if (learnOrders.TryGetValue(id, out LearnPlan learn) && learn.InRange &&
                TryGetUnit(learn.Target, out UnitState teacher) && CanSeeUnit(observer, teacher))
            {
                bool priest = mage.ClassId == ClassicUnitClass.RPriest;
                int action = ClassicCombat.AnimationTicks(priest ? 280 : 560);
                int period = ClassicCombat.AnimationTicks(priest ? 630 : 1330);
                int start = learn.NextTick - action;
                if (start > Tick) start -= period;
                teaching = true; elapsedTicks = Math.Max(0, Tick - start);
                targetPosition = teacher.Position; return true;
            }
            return false;
        }

        private void ApplyHealOrder(Order order)
        {
            if (!OwnsLivingUnit(order.Faction, order.UnitId) || !TryGetUnit(order.TargetId, out UnitState target)) return;
            var healer = units[unitSlots[order.UnitId]]; if (!CanHeal(healer, target)) return;
            CancelTactical(healer.Id); SuspendHeroFollow(healer.Id); ApplyMoveTo(healer.Id, target.Position, 0);
            healer = units[unitSlots[healer.Id]]; healer.TacticalMode = TacticalOrderMode.None; units[unitSlots[healer.Id]] = healer;
            healOrders[healer.Id] = new HealPlan { Target = target.Id, Amount = BaseHealAmount + EffectiveLevel(healer) };
        }
        /// <summary>Find a visible wounded ally in actual weapon range without pursuing or revealing the mage.</summary>
        private bool IsHealingAlly(UnitState healer,UnitState target) => healer.Faction==target.Faction || Relation(healer.Faction,target.Faction)==DiplomaticRelation.Ally;

        private int FindStationaryHealTarget(UnitState healer)
        {
            int range = GetUnitSpec(healer).Range, bestId = -1;
            long best = (long)range * range;
            if (useSpatialGrid) grid.CollectWithin(units, healer.Position, range, learnNearby);
            int count = useSpatialGrid ? learnNearby.Count : units.Count;
            for (int i = 0; i < count; i++)
            {
                UnitState target = units[useSpatialGrid ? learnNearby[i] : i];
                if (!CanHeal(healer, target) || !IsHealingAlly(healer,target)) continue;
                long distance = healer.Position.DistanceSquared(target.Position);
                if (distance > best || distance == best && bestId >= 0 && target.Id >= bestId) continue;
                best = distance; bestId = target.Id;
            }
            return bestId;
        }

        /// <summary>Idle and assembled formation healers may heal without cancelling movement or explicit service orders.</summary>
        private bool CanStationaryHeal(UnitState healer) => healer.OnField && IsHealer(healer) &&
            !healer.RitualHidden && !IsChannelingRitual(healer.Id) && healer.Position.Equals(healer.Destination) &&
            (healer.TacticalMode == TacticalOrderMode.None || healer.TacticalMode == TacticalOrderMode.StandGround ||
             healer.TacticalMode == TacticalOrderMode.Engage || healer.TacticalMode == TacticalOrderMode.Move) &&
            !learnOrders.ContainsKey(healer.Id) && !jupiterOrders.ContainsKey(healer.Id) &&
            !entryOrders.ContainsKey(healer.Id) && !ruinOrders.ContainsKey(healer.Id) &&
            !caveTravelOwners.ContainsKey(healer.Id) && !pendingHeroAttachments.ContainsKey(healer.Id) &&
            !protectionOrders.ContainsKey(healer.Id);

        /// <summary>Resolve explicit heals and staggered in-place heals using the same fixed animation timing.</summary>
        private void ResolveReligiousOrders()
        {
            // One linear pass; spatial queries are staggered and restricted to eligible mages.
            for (int i = 0; i < units.Count; i++)
            {
                UnitState healer = units[i];
                int id = healer.Id;
                if ((Tick + (long)id) % TicksPerSecond != 0 || !CanStationaryHeal(healer) || healOrders.ContainsKey(id)) continue;
                int target = FindStationaryHealTarget(healer);
                if (target >= 0) healOrders[id] = new HealPlan { Target = target, Stationary = true,
                    Amount = BaseHealAmount + EffectiveLevel(healer), NextTick = Tick + HealAction, StationaryEnd = Tick + HealPeriod, InRange = true };
            }
            healUpdates.Clear(); foreach (var pair in healOrders) healUpdates.Add(pair.Key);
            foreach (int id in healUpdates)
            {
                if (!TryGetUnit(id, out UnitState healer)) { healOrders.Remove(id); continue; }
                HealPlan plan = healOrders[id];
                if (plan.Stationary)
                {
                    if (!CanStationaryHeal(healer)) { healOrders.Remove(id); continue; }
                    bool valid = TryGetUnit(plan.Target, out UnitState patient) && CanHeal(healer, patient) && IsHealingAlly(healer,patient) &&
                        healer.Position.DistanceSquared(patient.Position) <= (long)GetUnitSpec(healer).Range * GetUnitSpec(healer).Range;
                    if (plan.NextTick != 0 && Tick >= plan.NextTick)
                    {
                        if (valid) HealItemTarget(patient.Id, plan.Amount);
                        plan.NextTick = 0;
                    }
                    if (Tick >= plan.StationaryEnd)
                    {
                        // The complete animation ends before a fresh action or target can begin.
                        if (!valid) { healOrders.Remove(id); continue; }
                        plan.NextTick = Tick + HealAction;
                        plan.StationaryEnd = Tick + HealPeriod;
                    }
                    healOrders[id] = plan;
                    continue;
                }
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
                        int previous = learner.Experience;
                        ClassicProgression.Grant(ref learner, Math.Min(gain, teacher.Experience - learner.Experience));
                        if (learner.Experience > previous) RecordWorldEffect(learner,ClassicWorldEffectKind.Teach);
                        plan.NextTick = Tick + ClassicCombat.AnimationTicks(priest ? 630 : 1330);
                    }
                }
                learnOrders[id] = plan; units[unitSlots[id]] = learner;
            }
        }
    }
}
