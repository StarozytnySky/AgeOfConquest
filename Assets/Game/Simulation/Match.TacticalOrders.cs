using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Reference command families; None preserves autonomous idle behaviour.</summary>
    public enum TacticalOrderMode { None, Move, AttackMove, Patrol, StandGround, AttackTarget }

    public sealed partial class Match
    {
        private const int MaxQueuedTacticalSteps = 32;
        private sealed class TacticalPlan
        {
            public int Faction, Hero, Controller;
            public readonly List<int> Ids = new List<int>();
            public readonly Queue<TacticalStep> Pending = new Queue<TacticalStep>();
            public TacticalStep Current;
            public Position PatrolOrigin;
            public bool Reforming, WasEngaged;
        }
        private struct TacticalStep
        {
            public TacticalOrderMode Mode;
            public Position Destination;
            public int Target;
        }
        private readonly List<TacticalPlan> tacticalPlans = new List<TacticalPlan>();
        private readonly Dictionary<int, TacticalPlan> tacticalOwners = new Dictionary<int, TacticalPlan>();

        /// <summary>Queue a validated ground command for stable owned identities. Append applies to the same selection.</summary>
        public bool QueueTacticalGround(int faction, IReadOnlyList<int> ids, TacticalOrderMode mode, Position destination, bool append = false, int hero = -1)
        {
            if (mode != TacticalOrderMode.Move && mode != TacticalOrderMode.AttackMove && mode != TacticalOrderMode.Patrol && mode != TacticalOrderMode.StandGround) return false;
            if (!World.Clamp(destination).Equals(destination) || navigation != null && !navigation.IsWalkable(destination)) return false;
            return QueueTactical(faction, ids, new TacticalStep { Mode = mode, Destination = destination, Target = -1 }, append, hero);
        }

        /// <summary>Queue a visible hostile target, with no tracking of unexplored or hidden targets.</summary>
        public bool QueueTacticalAttack(int faction, IReadOnlyList<int> ids, int target, bool append = false, int hero = -1)
        {
            if ((uint)faction >= PlayerCount || !TryGetUnit(target, out UnitState enemy) || !IsHostile(faction, enemy.Faction) || !CanSeeUnit(faction, enemy)) return false;
            return QueueTactical(faction, ids, new TacticalStep { Mode = TacticalOrderMode.AttackTarget, Destination = enemy.Position, Target = target }, append, hero);
        }

        /// <summary>Grant tactical land control only to living, direct allies on the configured team.</summary>
        public bool CanShareTacticalControl(int controller, int owner) => SharedControl && ClassicRules && !benchmark &&
            ValidPlayer(controller) && ValidPlayer(owner) && controller != owner && !IsEliminated(controller) && !IsEliminated(owner) &&
            TeamOf(controller) == TeamOf(owner) && Relation(controller, owner) == DiplomaticRelation.Ally;

        /// <summary>Selection permission is deliberately narrower than ownership; allied ships and logistics stay owner-only.</summary>
        public bool CanControlUnit(int controller, UnitState unit) => unit.OnField && ValidPlayer(controller) && !IsEliminated(controller) &&
            (unit.Faction == controller || CanShareTacticalControl(controller, unit.Faction) && !IsWaterUnit(unit.ClassId) &&
             unit.ClassId != ClassicUnitClass.Wagon && !IsWildlife(unit.ClassId) && CanSeeUnit(controller, unit));

        /// <summary>Keep AI from replacing an allied player's currently delegated tactical plan.</summary>
        private bool HasDelegatedTacticalOrder(int id) => tacticalOwners.TryGetValue(id, out TacticalPlan plan) && plan.Controller != plan.Faction && CanShareTacticalControl(plan.Controller, plan.Faction);

        /// <summary>Copy and partition controlled identities by their actual owner; never transfer ownership.</summary>
        private bool QueueTactical(int faction, IReadOnlyList<int> ids, TacticalStep step, bool append, int hero)
        {
            if (!ClassicRules || benchmark || Result != MatchResult.Running || ids == null) return false;
            if (!ValidPlayer(faction) || IsEliminated(faction)) return false;
            var byOwner = new SortedSet<int>[PlayerCount];
            foreach (int id in ids)
            {
                if (!TryGetUnit(id, out UnitState unit) || !CanControlUnit(faction, unit) || IsWaterUnit(unit.ClassId) || IsFlyingAnimal(unit.ClassId)) continue;
                if (step.Mode == TacticalOrderMode.AttackTarget && (!TryGetUnit(step.Target, out UnitState target) || !IsHostile(unit.Faction, target.Faction) || !CanSeeUnit(unit.Faction, target))) continue;
                var group = byOwner[unit.Faction] ?? (byOwner[unit.Faction] = new SortedSet<int>());
                group.Add(id);
                // A delegated commander receives his complete living roster, not a transfer.
                if (unit.Faction != faction && unit.ClassId == ClassicUnitClass.Hero && heroSquads.Find(id) is HeroSquadRoster.Squad squad)
                    foreach (int member in squad.Members)
                        if (OwnsLivingUnit(unit.Faction, member)) group.Add(member);
            }
            bool queued = false;
            for (int owner = 0; owner < byOwner.Length; owner++)
            {
                var group = byOwner[owner]; if (group == null || group.Count == 0) continue;
                var roster = new int[group.Count]; group.CopyTo(roster);
                int commander = group.Contains(hero) ? hero : -1;
                if (owner != faction && commander < 0)
                    foreach (int id in roster)
                        if (HeroCapacity(owner,id) > 0) { if (commander >= 0) { commander = -1; break; } commander = id; }
                orders.Add(new Order { Kind = OrderKind.Tactical, Faction = owner, Controller = faction, UnitId = commander, Members = roster, Tactical = step, Append = append });
                queued = true;
            }
            return queued;
        }

        /// <summary>Expose current command and pending count for presentation without mutable plan access.</summary>
        public TacticalOrderMode GetTacticalMode(int faction, int id) => TryGetUnit(id, out UnitState unit) && CanControlUnit(faction, unit) ? unit.TacticalMode : TacticalOrderMode.None;

        /// <summary>Return the number of unstarted steps in the unit's current group plan.</summary>
        public int PendingTacticalOrders(int faction, int id) => TryGetUnit(id,out UnitState unit) && CanControlUnit(faction,unit) && tacticalOwners.TryGetValue(id, out TacticalPlan plan) ? plan.Pending.Count : 0;

        /// <summary>Remove ownership of one unit, without cancelling unrelated participants.</summary>
        private void CancelTactical(int id)
        {
            CancelRitual(id); CancelNavalOrders(id); CancelStructureOrders(id); entryOrders.Remove(id); healOrders.Remove(id); jupiterOrders.Remove(id); ruinOrders.Remove(id); captureOrders.Remove(id); itemApproaches.Remove(id); targetedItemApproaches.Remove(id); StopExploring(id);
            if (!tacticalOwners.Remove(id)) return;
            if (!unitSlots.TryGetValue(id, out int slot)) return;
            UnitState unit = units[slot];
            unit.TacticalMode = TacticalOrderMode.None;
            units[slot] = unit;
        }

        /// <summary>Append only to an identical living group; reject ambiguous queues rather than overwrite existing orders.</summary>
        private void ApplyTacticalOrder(Order order)
        {
            if (order.Controller != order.Faction && !CanShareTacticalControl(order.Controller,order.Faction)) return;
            var valid = new List<int>(order.Members.Length);
            foreach (int id in order.Members) if (OwnsLivingUnit(order.Faction, id) && !IsWaterUnit(units[unitSlots[id]].ClassId) && !IsFlyingAnimal(units[unitSlots[id]].ClassId)) valid.Add(id);
            if (valid.Count == 0) return;
            if (order.Append && tacticalOwners.TryGetValue(valid[0], out TacticalPlan existing))
            {
                int count = 0;
                foreach (int id in existing.Ids) if (OwnsTactical(existing, id)) count++;
                if (existing.Controller != order.Controller || count != valid.Count || existing.Hero != order.UnitId || existing.Pending.Count >= MaxQueuedTacticalSteps || TerminalStep(existing.Current.Mode)) return;
                foreach (int id in valid) if (!OwnsTactical(existing, id)) return;
                foreach (TacticalStep queued in existing.Pending) if (TerminalStep(queued.Mode)) return;
                existing.Pending.Enqueue(order.Tactical);
                return;
            }
            // Shift on a selection with partially existing orders must not silently cancel them.
            if (order.Append) foreach (int id in valid) if (tacticalOwners.ContainsKey(id)) return;
            var plan = new TacticalPlan { Faction = order.Faction, Controller = order.Controller, Hero = order.UnitId, Current = order.Tactical };
            plan.Ids.AddRange(valid);
            plan.PatrolOrigin = TacticalCenter(plan);
            if (!StartTacticalStep(plan, order.Tactical)) return;
            foreach (int id in valid) tacticalOwners[id] = plan;
            tacticalPlans.Add(plan);
        }

        /// <summary>Patrol and stand-ground are ongoing orders, not finite waypoint steps.</summary>
        private static bool TerminalStep(TacticalOrderMode mode) => mode == TacticalOrderMode.Patrol || mode == TacticalOrderMode.StandGround;

        /// <summary>Test ownership by stable ID, including transfer or a newer independent command.</summary>
        private bool OwnsTactical(TacticalPlan plan, int id) => tacticalOwners.TryGetValue(id, out TacticalPlan owner) && ReferenceEquals(owner, plan) && OwnsLivingUnit(plan.Faction, id);

        /// <summary>Use the commander as the patrol anchor when present, otherwise the group centroid.</summary>
        private Position TacticalCenter(TacticalPlan plan)
        {
            if (plan.Hero >= 0 && plan.Ids.Contains(plan.Hero) && TryGetUnit(plan.Hero, out UnitState hero) && hero.Alive) return hero.Position;
            long x = 0, z = 0; int count = 0;
            foreach (int id in plan.Ids) if (TryGetUnit(id, out UnitState unit) && unit.Alive) { x += unit.Position.X; z += unit.Position.Z; count++; }
            return count == 0 ? default : new Position((int)(x / count), (int)(z / count));
        }

        /// <summary>Use hero formation only for its entire current roster; partial groups must not override unrelated orders.</summary>
        private bool CompleteHeroRoster(TacticalPlan plan)
        {
            if (HeroCapacity(plan.Faction, plan.Hero) == 0 || !plan.Ids.Contains(plan.Hero)) return false;
            var squad = heroSquads.Find(plan.Hero);
            if (squad == null) return plan.Ids.Count == 1;
            if (plan.Ids.Count != squad.Members.Count + 1) return false;
            foreach (int id in squad.Members) if (!plan.Ids.Contains(id)) return false;
            return true;
        }

        /// <summary>Start a finite or persistent step with current validated group membership and geometry.</summary>
        private bool StartTacticalStep(TacticalPlan plan, TacticalStep step)
        {
            if (step.Mode == TacticalOrderMode.AttackTarget)
            {
                if (!TryGetUnit(step.Target, out UnitState target) || !IsHostile(plan.Faction, target.Faction) || !CanSeeUnit(plan.Faction, target)) return false;
                bool attackers = false;
                foreach (int id in plan.Ids) if (TryGetUnit(id, out UnitState unit) && ClassicCombat.CanAttack(unit.ClassId)) { attackers = true; break; }
                if (!attackers) return false;
                foreach (int id in plan.Ids)
                {
                    UnitState unit = units[unitSlots[id]];
                    if (ClassicCombat.CanAttack(unit.ClassId)) ApplyHeroAttack(id, target);
                    else ApplyMoveTo(id, unit.Position, 0);
                }
                if (CompleteHeroRoster(plan) && heroSquads.Find(plan.Hero) is HeroSquadRoster.Squad squad)
                { MoveHeroSupport(plan.Hero, squad, target.Position); ResumeHeroFollow(plan.Hero, squad, true); }
            }
            else
            {
                if (!World.Clamp(step.Destination).Equals(step.Destination) || navigation != null && !navigation.IsWalkable(step.Destination)) return false;
                if (CompleteHeroRoster(plan))
                {
                    if (!ApplyHeroMove(plan.Faction, plan.Hero, step.Destination, heroSquads.Find(plan.Hero))) return false;
                }
                else
                {
                    var slots = plan.Ids.Count == 1 ? new List<Position> { step.Destination } : FormationSlots.Find(World, navigation, step.Destination, plan.Ids.Count, true);
                    if (slots.Count != plan.Ids.Count) return false;
                    for (int i = 0; i < slots.Count; i++) ApplyMoveTo(plan.Ids[i], slots[i], 0);
                    if (slots.Count > 1 && slots.Count <= 128) ApplyGroupMarch(plan.Faction, plan.Ids.ToArray());
                }
            }
            bool completeRoster = CompleteHeroRoster(plan);
            foreach (int id in plan.Ids)
            {
                if (!completeRoster) SuspendHeroFollow(id);
                int slot = unitSlots[id]; UnitState unit = units[slot];
                unit.TacticalMode = step.Mode;
                unit.TacticalDestination = unit.Destination;
                units[slot] = unit;
            }
            plan.Current = step;
            return true;
        }

        /// <summary>Stop delegated plans whose permissions expired; never disturb a newer order from the owner.</summary>
        private void RevokeInvalidDelegatedOrders()
        {
            for (int index = tacticalPlans.Count - 1; index >= 0; index--)
            {
                var plan = tacticalPlans[index];
                if (plan.Controller == plan.Faction || CanShareTacticalControl(plan.Controller,plan.Faction)) continue;
                foreach (int id in plan.Ids)
                    if (OwnsTactical(plan,id) && TryGetUnit(id,out UnitState unit))
                    { CancelTactical(id); SuspendHeroFollow(id); ApplyMoveTo(id,unit.Position,0); }
                tacticalPlans.RemoveAt(index);
            }
        }

        /// <summary>Advance completed plans and patrol legs once per tick, never run multiple commands in one tick.</summary>
        private void AdvanceTacticalPlans()
        {
            for (int index = 0; index < tacticalPlans.Count;)
            {
                TacticalPlan plan = tacticalPlans[index];
                int keep = 0;
                for (int member = 0; member < plan.Ids.Count; member++)
                    if (OwnsTactical(plan, plan.Ids[member])) plan.Ids[keep++] = plan.Ids[member];
                if (keep < plan.Ids.Count) plan.Ids.RemoveRange(keep, plan.Ids.Count - keep);
                if (plan.Ids.Count == 0) { tacticalPlans.RemoveAt(index); continue; }
                bool done = true, engaged = false;
                foreach (int id in plan.Ids)
                {
                    UnitState unit = units[unitSlots[id]];
                    engaged |= unit.TargetId >= 0 || unit.AttackWindup > 0;
                    if (unit.TargetId >= 0 || unit.AttackWindup > 0 || !unit.Position.Equals(unit.TacticalDestination) && plan.Current.Mode != TacticalOrderMode.AttackTarget) done = false;
                }
                // Formation selection during an active ground order can change its slots,
                // including a persistent stand-ground order that would otherwise never finish.
                if (!engaged && Tick % 5 == 0 && plan.Current.Mode != TacticalOrderMode.AttackTarget &&
                    dirtyHeroFormations.Contains(plan.Hero) && CompleteHeroRoster(plan) && plan.Ids.Count > 1 &&
                    StartTacticalStep(plan, plan.Current)) { index++; continue; }
                if (plan.Current.Mode == TacticalOrderMode.AttackMove || plan.Current.Mode == TacticalOrderMode.Patrol)
                {
                    if (engaged) plan.WasEngaged = true;
                    else if (plan.WasEngaged)
                    {
                        plan.WasEngaged = false;
                        if (plan.Ids.Count > 1 && StartTacticalStep(plan, plan.Current)) { index++; continue; }
                    }
                }
                if (!done || plan.Current.Mode == TacticalOrderMode.StandGround) { index++; continue; }
                if (plan.Current.Mode == TacticalOrderMode.Patrol)
                {
                    TacticalStep leg = plan.Current;
                    Position end = leg.Destination;
                    leg.Destination = plan.PatrolOrigin;
                    if (StartTacticalStep(plan, leg)) plan.PatrolOrigin = end;
                    index++; continue;
                }
                if (plan.Current.Mode == TacticalOrderMode.AttackTarget && CompleteHeroRoster(plan) && plan.Ids.Count > 1 && !plan.Reforming)
                {
                    plan.Reforming = true;
                    if (StartTacticalStep(plan, new TacticalStep { Mode = TacticalOrderMode.Move, Destination = TacticalCenter(plan), Target = -1 })) { index++; continue; }
                }
                bool started = false;
                while (plan.Pending.Count > 0 && !started)
                {
                    TacticalStep next = plan.Pending.Dequeue();
                    plan.PatrolOrigin = TacticalCenter(plan); plan.Reforming = false; plan.WasEngaged = false;
                    started = StartTacticalStep(plan, next);
                }
                if (started) { index++; continue; }
                foreach (int id in plan.Ids) CancelTactical(id);
                tacticalPlans.RemoveAt(index);
            }
        }

        /// <summary>Convert the original class sight radius using the same scale as fog and weapon range.</summary>
        private int TacticalSight(UnitState unit) => Math.Max(GetUnitSpec(unit).Range, ClassicUnitCatalog.Get(unit.ClassId).Sight * ClassicUnitCatalog.MillimetersPerReferenceUnit);

        /// <summary>Resume the planned slot when an autonomous pursuit ends; never track an unseen enemy.</summary>
        private void EndTacticalPursuit(ref UnitState unit)
        {
            if (unit.TacticalMode == TacticalOrderMode.AttackMove || unit.TacticalMode == TacticalOrderMode.Patrol) unit.Destination = unit.TacticalDestination;
            else if (unit.TacticalMode == TacticalOrderMode.AttackTarget) unit.Destination = unit.Position;
        }
    }
}
