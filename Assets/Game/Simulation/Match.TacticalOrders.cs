using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Reference command families; None preserves autonomous idle behaviour.</summary>
    public enum TacticalOrderMode { None, Move, AttackMove, Patrol, StandGround, AttackTarget, Engage }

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
            public bool Reforming, WasEngaged, HeroCoordinated, HeroAttackApproach;
            public bool RetreatRegroup, RetreatWait, SneakEngaging;
            public int ConsumedThreatTick, EngageResumeTick, SneakAdvanceTarget = -1;
            public Position EngageOrigin;
            public Position HeroApproachTarget;
            public int HoldUntil;
        }
        private struct TacticalStep
        {
            public TacticalOrderMode Mode;
            public Position Destination;
            public int Target;
            public bool FilterClass, HeroCombatReposition, ApproachTarget, HeroSneak, HeroRetreat, PassiveAttack;
            public ClassicUnitClass TargetClass;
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

        /// <summary>Stop immediately at current positions and engage visible nearby hostiles without a second click.</summary>
        public bool QueueEngageNow(int faction,IReadOnlyList<int> ids)
        {
            if (!ClassicRules || benchmark || ids==null || Result!=MatchResult.Running) return false;
            var valid=new SortedSet<int>();
            foreach (int id in ids)
            {
                if (!OwnsLivingUnit(faction,id)) continue;
                valid.Add(id);
                if (heroSquads.Find(id) is HeroSquadRoster.Squad squad)
                    foreach (int member in squad.Members) if (OwnsLivingUnit(faction,member)) valid.Add(member);
            }
            if (valid.Count==0) return false;
            var members=new int[valid.Count]; valid.CopyTo(members);
            orders.Add(new Order { Kind=OrderKind.EngageNow,Faction=faction,Members=members });
            return true;
        }

        private void ApplyEngageNow(Order order)
        {
            foreach (int id in order.Members)
            {
                if (!OwnsLivingUnit(order.Faction,id) || !TryGetUnit(id,out UnitState unit)) continue;
                CancelTactical(id);
                ApplyMoveTo(id,unit.Position,0);
                unit=units[unitSlots[id]];
                unit.TacticalMode=ClassicCombat.CanAttack(unit.ClassId) ? TacticalOrderMode.Engage : TacticalOrderMode.StandGround;
                unit.TacticalDestination=unit.Position;
                units[unitSlots[id]]=unit;
            }
        }

        /// <summary>Queue a visible hostile target, with no tracking of unexplored or hidden targets.</summary>
        public bool QueueTacticalAttack(int faction, IReadOnlyList<int> ids, int target, bool append = false, int hero = -1)
        {
            if ((uint)faction >= PlayerCount || !TryGetUnit(target, out UnitState enemy) || !IsHostile(faction, enemy.Faction) || !CanSeeUnit(faction, enemy)) return false;
            return QueueTactical(faction, ids, new TacticalStep { Mode = TacticalOrderMode.AttackTarget, Destination = enemy.Position, Target = target }, append, hero);
        }

        /// <summary>Attack a visible hostile class, then select another visible member of that class after target loss.
        /// The original command identifies a type; native search radius and target ordering remain unverified.</summary>
        public bool QueueAttackUnitType(int faction, IReadOnlyList<int> ids, int example, bool append = false, int hero = -1)
        {
            if (!TryGetUnit(example, out UnitState enemy) || !CanSeeUnit(faction, enemy) || !IsHostile(faction, enemy.Faction)) return false;
            return QueueTactical(faction, ids, new TacticalStep { Mode = TacticalOrderMode.AttackTarget,
                Destination = enemy.Position, Target = example, FilterClass = true, TargetClass = enemy.ClassId }, append, hero);
        }

        /// <summary>Approach a visible moving unit without assigning a combat target.
        /// The native unit script repeats Goto(target, 20, ...); hero formations retain their own slots.</summary>
        public bool QueueApproachUnit(int faction, IReadOnlyList<int> ids, int target, bool append = false, int hero = -1)
        {
            if (!TryGetUnit(target, out UnitState unit) || !CanSeeUnit(faction, unit)) return false;
            return QueueTactical(faction, ids, new TacticalStep { Mode = TacticalOrderMode.Move,
                Destination = unit.Position, Target = target, ApproachTarget = true }, append, hero);
        }

        // Committed direct strikes and attributable hostile damage provide a
        // candidate for TimePastLastAttack. Only real unit IDs can trigger a targeted Sneak response.
        private readonly Dictionary<int, (int Tick, int Attacker)> lastHeroThreat =
            new Dictionary<int, (int Tick, int Attacker)>();

        /// <summary>Preserve a stable attacker choice when several attacks reach a hero in the same tick.</summary>
        private void RecordHeroThreat(UnitState target, int attacker)
        {
            if (!target.OnField) return;
            if (lastHeroThreat.TryGetValue(target.Id, out var previous) && previous.Tick == Tick &&
                previous.Attacker >= 0 && (attacker < 0 || previous.Attacker <= attacker)) return;
            lastHeroThreat[target.Id] = (Tick, attacker);
        }

        private bool RecentlyAttacked(int hero, int intervalTicks, out int attacker, out int hitTick)
        {
            attacker = -1; hitTick = 0;
            if (!lastHeroThreat.TryGetValue(hero, out var threat)) return false;
            attacker = threat.Attacker; hitTick = threat.Tick;
            return (long)Tick - threat.Tick < intervalTicks;
        }

        /// <summary>Contextual HERO_SMARTMOVE: near-fight reposition, retreat or defensive formation move.</summary>
        public bool QueueHeroSmartMove(int faction, int heroId, Position destination)
        {
            if (HeroCapacity(faction, heroId) == 0 || !TryGetUnit(heroId, out UnitState hero) ||
                !World.Contains(destination) || navigation != null && !navigation.IsWalkable(destination)) return false;
            bool threatened = RecentlyAttacked(heroId, TicksPerSecond * 5 / 2, out _, out _);
            int halfSight = UnitSightDistance(hero) / 2;
            if (threatened && hero.Position.DistanceSquared(destination) < (long)halfSight * halfSight &&
                QueueHeroCombatReposition(faction, heroId, destination)) return true;
            var ids = new List<int> { heroId };
            var squad = heroSquads.Find(heroId);
            if (squad != null)
                foreach (int id in squad.Members)
                    if (OwnsLivingUnit(faction, id)) ids.Add(id);
            return QueueTactical(faction, ids, new TacticalStep { Mode = TacticalOrderMode.Move,
                Destination = destination, Target = -1, HeroRetreat = threatened, HeroSneak = !threatened },
                false, heroId);
        }

        /// <summary>Queue the original nearby hero combat reposition as an independent hero order.
        /// The army retains its current commands. The native Goto attack-interruption semantics remain provisional.</summary>
        public bool QueueHeroCombatReposition(int faction, int hero, Position destination)
        {
            if (!CanHeroCombatReposition(faction, hero, destination)) return false;
            return QueueTactical(faction, new[] { hero }, new TacticalStep { Mode = TacticalOrderMode.Move,
                Destination = destination, Target = -1, HeroCombatReposition = true }, false, -1);
        }

        /// <summary>Mirror HERO_MOVEINFIGHT_VERIFY: visible nearby enemies, destination within half sight, not stand-ground.</summary>
        private bool CanHeroCombatReposition(int faction, int id, Position destination)
        {
            if (!ClassicRules || benchmark || Result != MatchResult.Running || !OwnsLivingUnit(faction, id) ||
                !TryGetUnit(id, out UnitState hero) || hero.ClassId != ClassicUnitClass.Hero || hero.TacticalMode == TacticalOrderMode.StandGround ||
                !World.Contains(destination) || navigation != null && !navigation.IsWalkable(destination)) return false;
            int sight = UnitSightDistance(hero);
            int half = sight / 2;
            if (hero.Position.DistanceSquared(destination) >= (long)half * half) return false;
            for (int i = 0; i < units.Count; i++)
            {
                var enemy = units[i];
                if (IsHostile(faction, enemy.Faction) && CanSeeUnit(faction, enemy) &&
                    hero.Position.DistanceSquared(enemy.Position) <= (long)sight * sight) return true;
            }
            return false;
        }

        /// <summary>Choose the closest jointly visible hostile of the requested class within squad sight, using stable IDs for ties.
        /// This scan happens only at command start or target loss, never for every soldier every tick.</summary>
        private bool TryFindClassTarget(TacticalPlan plan, ClassicUnitClass targetClass, out UnitState target)
        {
            target = default;
            long x = 0, z = 0;
            int count = 0;
            long minX = long.MaxValue, minZ = long.MaxValue, maxX = long.MinValue, maxZ = long.MinValue;
            foreach (int id in plan.Ids)
                if (TryGetUnit(id, out UnitState member) && member.OnField && member.Faction == plan.Faction)
                {
                    x += member.Position.X; z += member.Position.Z; count++;
                    int sight = TacticalSight(member);
                    minX = Math.Min(minX, (long)member.Position.X - sight); maxX = Math.Max(maxX, (long)member.Position.X + sight);
                    minZ = Math.Min(minZ, (long)member.Position.Z - sight); maxZ = Math.Max(maxZ, (long)member.Position.Z + sight);
                }
            if (count == 0) return false;
            Position center = new Position((int)(x / count), (int)(z / count));
            long best = long.MaxValue;
            bool found = false;
            for (int i = 0; i < units.Count; i++)
            {
                UnitState candidate = units[i];
                if (candidate.ClassId != targetClass || candidate.Position.X < minX || candidate.Position.X > maxX ||
                    candidate.Position.Z < minZ || candidate.Position.Z > maxZ || !IsHostile(plan.Faction, candidate.Faction) ||
                    !CanSeeUnit(plan.Faction, candidate) || !CanSeeUnit(plan.Controller, candidate) ||
                    !IsHostile(plan.Controller, candidate.Faction)) continue;
                long distance = center.DistanceSquared(candidate.Position);
                if (found && (distance > best || distance == best && candidate.Id >= target.Id)) continue;
                bool withinSquadSight = false;
                foreach (int id in plan.Ids)
                {
                    if (!TryGetUnit(id, out UnitState member) || !member.OnField || member.Faction != plan.Faction) continue;
                    int sight = TacticalSight(member);
                    if (member.Position.DistanceSquared(candidate.Position) <= (long)sight * sight)
                    { withinSquadSight = true; break; }
                }
                if (!withinSquadSight) continue;
                target = candidate; best = distance; found = true;
            }
            return found;
        }

        /// <summary>Grant tactical land control only to living, direct allies on the configured team.</summary>
        public bool CanShareTacticalControl(int controller, int owner) => ClassicRules && !benchmark && HasDiplomaticGrant(owner,controller,DiplomaticPolicy.Control);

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
                if (step.ApproachTarget && (id == step.Target || !TryGetUnit(step.Target, out UnitState approached) || !CanSeeUnit(unit.Faction, approached))) continue;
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
            neutralAttackOrders.Remove(id);
            pendingHeroAttachments.Remove(id);
            protectionOrders.Remove(id);
            automaticTributeCarriers.Remove(id);
            CancelCaveTravel(id); CancelRitual(id); CancelNavalOrders(id); CancelStructureOrders(id); entryOrders.Remove(id); healOrders.Remove(id); learnOrders.Remove(id); jupiterOrders.Remove(id); ruinOrders.Remove(id); captureOrders.Remove(id); itemApproaches.Remove(id); targetedItemApproaches.Remove(id); StopExploring(id);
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
            if (order.Tactical.Mode == TacticalOrderMode.Move && !order.Tactical.ApproachTarget)
                foreach (int id in valid)
                {
                    int commander = heroSquads.Commander(id);
                    if (commander >= 0 && !valid.Contains(commander)) DetachHeroMember(id);
                }
            // Detachment cancels tactical ownership but must not clear the new move stance.
            foreach (int id in valid)
            {
                if (order.Tactical.Mode == TacticalOrderMode.Move && TryGetUnit(id,out UnitState member))
                { member.TacticalMode = TacticalOrderMode.Move; units[unitSlots[id]] = member; }
                tacticalOwners[id] = plan;
            }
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
            int fieldCount = 1;
            foreach (int id in squad.Members)
            {
                if (!OwnsLivingUnit(plan.Faction, id)) continue;
                fieldCount++;
                if (!plan.Ids.Contains(id)) return false;
            }
            return plan.Ids.Count == fieldCount;
        }

        // Original UNIT_APPROACH uses a 20-reference-unit stopping distance.
        private int ApproachStopRadius => ClassicUnitCatalog.ReferenceDistance(20,NativePlan!=null);
        private const int ApproachRefreshTicks = 5;

        /// <summary>Read a target only while both its commander and the controlling player can see it.</summary>
        private bool TryGetApproachTarget(TacticalPlan plan, int id, out UnitState target)
        {
            return TryGetUnit(id, out target) && !plan.Ids.Contains(id) &&
                CanSeeUnit(plan.Faction, target) && CanSeeUnit(plan.Controller, target);
        }

        /// <summary>Original DRUID_ATTACK, PEACEFUL_ATTACK and WAGON_ATTACK approach without dealing damage.</summary>
        private static bool CanPassiveAttackApproach(ClassicUnitClass id) =>
            id == ClassicUnitClass.GDruid || id == ClassicUnitClass.RPriest ||
            id == ClassicUnitClass.Peasant || id == ClassicUnitClass.Wagon;

        /// <summary>Use the wagon's sight radius and the other passive classes' existing action ranges.</summary>
        private int PassiveAttackRadius(UnitState unit) => unit.ClassId == ClassicUnitClass.Wagon ?
            UnitSightDistance(unit) : Math.Max(1, GetUnitSpec(unit).Range);

        /// <summary>Refresh independent passive approaches without granting a weapon or following a concealed target.</summary>
        private bool UpdatePassiveAttackApproach(TacticalPlan plan, UnitState target)
        {
            bool complete = true;
            foreach (int id in plan.Ids)
            {
                if (!TryGetUnit(id, out UnitState unit) || !unit.OnField) continue;
                int radius = PassiveAttackRadius(unit);
                bool reached = unit.Position.DistanceSquared(target.Position) <= (long)radius * radius;
                complete &= reached;
                Position destination = reached ? unit.Position : target.Position;
                if (!reached && navigation != null && !navigation.IsWalkable(destination))
                { complete = true; StopApproach(plan); return true; }
                if (!unit.Destination.Equals(destination))
                {
                    unit.Destination = destination;
                    unit.TacticalDestination = destination;
                    units[unitSlots[id]] = unit;
                    if (routeHints != null) routeHints[unitSlots[id]] = default;
                }
            }
            return complete;
        }

        /// <summary>Stop pursuing an unavailable or reached object without replacing queued waypoints.</summary>
        private void StopApproach(TacticalPlan plan)
        {
            foreach (int id in plan.Ids)
                if (OwnsTactical(plan, id) && TryGetUnit(id, out UnitState member))
                    ApplyMoveTo(id, member.Position, 0);
        }

        private int heroRouteProbeTick = -1, heroRouteProbeNodes;
        private const int HeroRouteProbeNodesPerTick = 8192;

        /// <summary>Approximate the source PathTo/sight threshold without unbounded path fields.</summary>
        private bool HeroAttackPathWithinSight(UnitState commander, UnitState target, int sight)
        {
            if (navigation == null) return commander.Position.DistanceSquared(target.Position) <= (long)sight * sight;
            if (heroRouteProbeTick != Tick)
            { heroRouteProbeTick = Tick; heroRouteProbeNodes = HeroRouteProbeNodesPerTick; }
            return navigation.HasRouteWithinDistance(commander.Position, target.Position, sight, ref heroRouteProbeNodes);
        }

        /// <summary>Prefer the original offset staging point when it is on the target's side
        /// of an obstacle; a walkable target is a fallback for an obstructed land approach.</summary>
        private bool TryHeroAttackStagingPoint(UnitState commander, UnitState target, int sight, out Position approach)
        {
            approach = MovementKernel.Advance(new MovementInput
                { From = target.Position, To = commander.Position, Speed = Math.Max(1, sight * 2 / 3) });
            if (navigation == null) return true;
            bool targetWalkable = navigation.IsWalkable(target.Position);
            if (navigation.IsWalkable(approach) && (!targetWalkable || navigation.HasDirectRoute(approach, target.Position))) return true;
            if (!targetWalkable || !navigation.AreStaticallyConnected(commander.Position, target.Position)) return false;
            approach = target.Position;
            return true;
        }

        /// <summary>Start a finite or persistent step with current validated group membership and geometry.</summary>
        private bool StartTacticalStep(TacticalPlan plan, TacticalStep step, bool skipHeroApproach = false)
        {
            bool heroAttackApproach = false;
            if (step.HeroRetreat || step.HeroSneak)
            {
                if (!CompleteHeroRoster(plan)) return false;
                plan.RetreatRegroup = plan.RetreatWait = plan.SneakEngaging = false;
                plan.ConsumedThreatTick = plan.EngageResumeTick = plan.HoldUntil = 0;
                plan.SneakAdvanceTarget = -1;
            }
            if (step.Mode == TacticalOrderMode.AttackTarget && !step.FilterClass)
            {
                bool passiveOnly = plan.Ids.Count > 0;
                foreach (int id in plan.Ids)
                    if (!TryGetUnit(id, out UnitState member) || !CanPassiveAttackApproach(member.ClassId))
                    { passiveOnly = false; break; }
                if (passiveOnly)
                { step.Mode = TacticalOrderMode.Move; step.ApproachTarget = step.PassiveAttack = true; }
            }
            if (step.ApproachTarget)
            {
                if (!TryGetApproachTarget(plan, step.Target, out UnitState approached) ||
                    step.PassiveAttack && (!IsHostile(plan.Faction, approached.Faction) || !IsHostile(plan.Controller, approached.Faction))) return false;
                step.Destination = approached.Position;
            }
            if (step.HeroCombatReposition)
            {
                if (plan.Ids.Count != 1 || !CanHeroCombatReposition(plan.Faction, plan.Ids[0], step.Destination)) return false;
                ApplyMoveTo(plan.Ids[0], step.Destination, 0);
                plan.HoldUntil = 0;
            }
            else if (step.PassiveAttack)
            {
                if (navigation != null && !navigation.IsWalkable(step.Destination)) return false;
                foreach (int id in plan.Ids)
                {
                    UnitState unit = units[unitSlots[id]];
                    int radius = PassiveAttackRadius(unit);
                    ApplyMoveTo(id, unit.Position.DistanceSquared(step.Destination) <= (long)radius * radius ?
                        unit.Position : step.Destination, 0);
                }
            }
            else if (step.Mode == TacticalOrderMode.AttackTarget)
            {
                bool validTarget = TryGetUnit(step.Target, out UnitState target) && IsHostile(plan.Faction, target.Faction) &&
                    CanSeeUnit(plan.Faction, target) && (!step.FilterClass || target.ClassId == step.TargetClass &&
                    CanSeeUnit(plan.Controller, target) && IsHostile(plan.Controller, target.Faction));
                if (!validTarget && (!step.FilterClass || !TryFindClassTarget(plan, step.TargetClass, out target))) return false;
                step.Target = target.Id; step.Destination = target.Position;
                bool attackers = false;
                foreach (int id in plan.Ids) if (TryGetUnit(id, out UnitState unit) && ClassicCombat.CanAttack(unit.ClassId)) { attackers = true; break; }
                if (!attackers) return false;
                bool armyAttack = CompleteHeroRoster(plan) && !step.FilterClass;
                if (armyAttack && !skipHeroApproach && plan.Ids.Count > 1 &&
                    TryGetUnit(plan.Hero, out UnitState commander))
                {
                    // CK checks native PathTo against sight, then marches until two
                    // thirds of sight. Use bounded physical evidence rather than distance alone.
                    int sight = UnitSightDistance(commander);
                    if (!HeroAttackPathWithinSight(commander, target, sight) &&
                        TryHeroAttackStagingPoint(commander, target, sight, out Position approach))
                        heroAttackApproach = ApplyHeroMove(plan.Faction, plan.Hero, approach, heroSquads.Find(plan.Hero));
                }
                if (!heroAttackApproach)
                {
                    foreach (int id in plan.Ids)
                    {
                        UnitState unit = units[unitSlots[id]];
                        if (!ClassicCombat.CanAttack(unit.ClassId) ||
                            armyAttack && id != plan.Hero && !UsesExplicitHeroAttack(unit.ClassId))
                            ApplyMoveTo(id, unit.Position, 0);
                        else ApplyHeroAttack(id, target);
                    }
                    if (CompleteHeroRoster(plan) && heroSquads.Find(plan.Hero) is HeroSquadRoster.Squad squad)
                    { MoveHeroSupport(plan.Hero, squad, target.Position); ResumeHeroFollow(plan.Hero, squad, true); }
                }
            }
            else
            {
                if (!World.Clamp(step.Destination).Equals(step.Destination) || navigation != null && !navigation.IsWalkable(step.Destination)) return false;
                if (CompleteHeroRoster(plan) && !step.HeroRetreat)
                {
                    if (!ApplyHeroMove(plan.Faction, plan.Hero, step.Destination, heroSquads.Find(plan.Hero))) return false;
                }
                else
                {
                    List<Position> slots = null;
                    bool translated = step.Mode == TacticalOrderMode.Move && plan.Ids.Count>1 &&
                        tacticalOwners.TryGetValue(plan.Ids[0],out TacticalPlan prior) &&
                        prior.Current.Mode == TacticalOrderMode.Move && prior.Ids.Count == plan.Ids.Count &&
                        plan.Ids.TrueForAll(id => OwnsTactical(prior,id)) &&
                        TryTranslateFormationSlots(plan.Ids,prior.Current.Destination,step.Destination,out slots);
                    if (!translated)
                    {
                        slots = plan.Ids.Count == 1 ? new List<Position> { step.Destination } : FindClassicSelectionSlots(plan.Ids, step.Destination);
                        if (slots.Count != plan.Ids.Count) return false;
                        ReduceSelectionCrossings(plan.Ids, slots);
                    }
                    for (int i = 0; i < slots.Count; i++) ApplyMoveTo(plan.Ids[i], slots[i], 0);
                    // Ordinary tactical selections and the first retreat phase retain independent speed.
                    if (step.HeroRetreat) ResumeHeroFollow(plan.Hero, heroSquads.Find(plan.Hero), false);
                }
            }
            bool completeRoster = CompleteHeroRoster(plan);
            plan.HeroCoordinated = completeRoster;
            plan.HeroAttackApproach = heroAttackApproach;
            if (heroAttackApproach) plan.HeroApproachTarget = step.Destination;
            foreach (int id in plan.Ids)
            {
                if (!completeRoster) SuspendHeroFollow(id);
                int slot = unitSlots[id]; UnitState unit = units[slot];
                unit.TacticalMode = heroAttackApproach ? TacticalOrderMode.Move : step.Mode;
                // HERO_ATTACK: the commander and Ranged descendants attack the explicit
                // unit; other combatants engage targets in squad sight. Typed attack keeps
                // its separate, explicit class-filtered semantics.
                if (!heroAttackApproach && step.Mode == TacticalOrderMode.AttackTarget && completeRoster && !step.FilterClass && id != plan.Hero)
                    unit.TacticalMode = !ClassicCombat.CanAttack(unit.ClassId) ? TacticalOrderMode.Move :
                        UsesExplicitHeroAttack(unit.ClassId) ? TacticalOrderMode.AttackTarget : TacticalOrderMode.Engage;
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

        /// <summary>Restore a formation around a moving commander without replacing the tactical plan.</summary>
        private bool ResumeLifecycleFormation(TacticalPlan plan)
        {
            if (!CompleteHeroRoster(plan) ||
                !ApplyHeroMove(plan.Faction, plan.Hero, plan.Current.Destination, heroSquads.Find(plan.Hero)))
            {
                // A late attachment, detached soldier or restricted formation must not
                // indefinitely hold the still-owned orders or overwrite newer ones.
                var slots = plan.Ids.Count == 1 ? new List<Position> { plan.Current.Destination } :
                    FindClassicSelectionSlots(plan.Ids, plan.Current.Destination);
                if (slots.Count != plan.Ids.Count) return false;
                ReduceSelectionCrossings(plan.Ids, slots);
                for (int i = 0; i < slots.Count; i++)
                    if (OwnsTactical(plan, plan.Ids[i])) ApplyMoveTo(plan.Ids[i], slots[i], 0);
            }
            foreach (int id in plan.Ids)
            {
                if (!OwnsTactical(plan, id)) continue;
                int slot = unitSlots[id]; UnitState member = units[slot];
                member.TacticalMode = TacticalOrderMode.Move;
                member.TacticalDestination = member.Destination;
                units[slot] = member;
            }
            return true;
        }

        /// <summary>Suppress autoattack during independent retreat and the brief engagement cooldown.</summary>
        private bool IsLifecycleCombatSuppressed(int id) =>
            tacticalOwners.TryGetValue(id, out TacticalPlan plan) &&
            (plan.Current.HeroRetreat && !plan.RetreatRegroup ||
             plan.Current.HeroSneak && plan.EngageResumeTick != 0);

        /// <summary>Use the commander for coordinated Engage, including the commander itself.</summary>
        private int EngageCommander(UnitState unit)
        {
            if (protectionOrders.TryGetValue(unit.Id, out ProtectionOrder protection)) return protection.Commander;
            if (unit.ClassId==ClassicUnitClass.Hero &&
                (!tacticalOwners.TryGetValue(unit.Id,out TacticalPlan plan) ||
                 plan.Current.HeroSneak && plan.SneakEngaging)) return unit.Id;
            return heroSquads.Commander(unit.Id);
        }

        /// <summary>Capture the source-inspired best squad-sight target while the combat grid
        /// still owns valid dense slots. Store only its stable ID for the later tactical phase.</summary>
        private void CaptureSneakAdvanceTargets()
        {
            foreach (TacticalPlan plan in tacticalPlans)
            {
                if (!plan.Current.HeroSneak || plan.SneakEngaging ||
                    (Tick + (long)plan.Hero) % 5 != 0 ||
                    !OwnsTactical(plan, plan.Hero) || !TryGetUnit(plan.Hero, out UnitState hero) ||
                    hero.Position.Equals(hero.TacticalDestination)) continue;
                plan.SneakAdvanceTarget = -1;
                int candidate = FindHeroSightTarget(hero.Id, false);
                if (candidate < 0) continue;
                UnitState enemy = units[candidate];
                int radius = UnitSightDistance(hero) / 2;
                if (enemy.OnField && IsHostile(hero.Faction, enemy.Faction) &&
                    CanSeeUnit(hero.Faction, enemy) &&
                    enemy.Position.DistanceSquared(plan.Current.Destination) < (long)radius * radius)
                    plan.SneakAdvanceTarget = enemy.Id;
            }
        }

        /// <summary>Start or stop a defensive engagement while retaining the original sneak destination.</summary>
        private void SetSneakEngagement(TacticalPlan plan, bool engage)
        {
            foreach (int id in plan.Ids)
            {
                if (!OwnsTactical(plan, id) || !TryGetUnit(id, out UnitState member)) continue;
                ApplyMoveTo(id, member.Position, 0);
                int slot = unitSlots[id]; member = units[slot];
                member.TacticalMode = engage && ClassicCombat.CanAttack(member.ClassId) ?
                    TacticalOrderMode.Engage : TacticalOrderMode.Move;
                member.TacticalDestination = member.Position;
                units[slot] = member;
            }
        }

        /// <summary>Advance the source-inspired smart-move phases; true means this tick is consumed.</summary>
        private bool AdvanceHeroLifecycle(TacticalPlan plan)
        {
            if (!plan.Current.HeroRetreat && !plan.Current.HeroSneak) return false;
            if (!OwnsTactical(plan, plan.Hero) || !TryGetUnit(plan.Hero, out UnitState hero))
            {
                // A newer commander order invalidates this lifecycle, without overwriting it.
                StopApproach(plan);
                plan.Current.HeroRetreat = plan.Current.HeroSneak = false;
                return false;
            }
            if (plan.Current.HeroRetreat)
            {
                if (!plan.RetreatRegroup)
                {
                    bool arrived = hero.Position.Equals(hero.TacticalDestination);
                    if (!arrived && RecentlyAttacked(hero.Id, 5 * TicksPerSecond, out _, out _)) return true;
                    if (!ResumeLifecycleFormation(plan)) return false;
                    plan.RetreatRegroup = true; plan.RetreatWait = arrived;
                    return true;
                }
                if (!plan.RetreatWait) return false;
                foreach (int id in plan.Ids)
                {
                    UnitState member = units[unitSlots[id]];
                    if (!member.Position.Equals(member.TacticalDestination)) return true;
                }
                if (plan.HoldUntil == 0) plan.HoldUntil = Tick + 5 * TicksPerSecond;
                return Tick < plan.HoldUntil;
            }
            if (plan.SneakEngaging)
            {
                int radius = ClassicUnitCatalog.ReferenceDistance(1000, NativePlan != null);
                bool fighting = false;
                foreach (int id in plan.Ids)
                {
                    UnitState member = units[unitSlots[id]];
                    if (member.TargetId >= 0 || member.AttackWindup > 0) { fighting = true; break; }
                }
                if (plan.EngageResumeTick == 0)
                {
                    if (fighting && hero.Position.DistanceSquared(plan.EngageOrigin) <= (long)radius * radius) return true;
                    SetSneakEngagement(plan, false);
                    plan.EngageResumeTick = Tick + TicksPerSecond / 2;
                }
                if (Tick < plan.EngageResumeTick) return true;
                if (!ResumeLifecycleFormation(plan))
                {
                    StopApproach(plan);
                    plan.Current.HeroSneak = false;
                    plan.SneakEngaging = false; plan.EngageResumeTick = 0;
                    return false;
                }
                plan.SneakEngaging = false; plan.EngageResumeTick = 0;
                return true;
            }
            if (RecentlyAttacked(hero.Id, TicksPerSecond * 5 / 2, out int attacker, out int hitTick) &&
                hitTick > plan.ConsumedThreatTick && TryGetUnit(attacker, out UnitState threat) &&
                IsHostile(hero.Faction, threat.Faction) && CanSeeUnit(hero.Faction, threat))
            {
                plan.ConsumedThreatTick = hitTick;
                plan.SneakAdvanceTarget = -1;
                plan.EngageOrigin = hero.Position; plan.SneakEngaging = true;
                SetSneakEngagement(plan, true);
                return true;
            }
            if (plan.SneakAdvanceTarget >= 0)
            {
                int candidate = plan.SneakAdvanceTarget; plan.SneakAdvanceTarget = -1;
                int radius = UnitSightDistance(hero) / 2;
                if (TryGetUnit(candidate, out UnitState enemy) && enemy.OnField &&
                    IsHostile(hero.Faction, enemy.Faction) && CanSeeUnit(hero.Faction, enemy) &&
                    enemy.Position.DistanceSquared(plan.Current.Destination) < (long)radius * radius)
                {
                    var advance = plan.Current;
                    advance.HeroSneak = false; advance.Mode = TacticalOrderMode.AttackMove;
                    if (StartTacticalStep(plan, advance)) return true;
                }
            }
            return false;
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
                if (AdvanceHeroLifecycle(plan)) { index++; continue; }
                if (plan.HeroAttackApproach)
                {
                    bool targetValid = TryGetUnit(plan.Current.Target, out UnitState approachedEnemy) &&
                        IsHostile(plan.Faction, approachedEnemy.Faction) && CanSeeUnit(plan.Faction, approachedEnemy);
                    if (targetValid)
                    {
                        bool ownsCommander = OwnsTactical(plan, plan.Hero) && TryGetUnit(plan.Hero, out _);
                        bool launch = !ownsCommander;
                        if (ownsCommander && TryGetUnit(plan.Hero, out UnitState marchingHero))
                        {
                            int sight = UnitSightDistance(marchingHero);
                            int close = Math.Max(1, sight * 2 / 3);
                            launch = marchingHero.Position.DistanceSquared(approachedEnemy.Position) <= (long)close * close &&
                                (navigation == null || navigation.HasDirectRoute(marchingHero.Position, approachedEnemy.Position));
                            bool atAnchor = marchingHero.Position.Equals(marchingHero.Destination);
                            int refresh = Math.Max(1, sight / 3);
                            bool moved = approachedEnemy.Position.DistanceSquared(plan.HeroApproachTarget) >= (long)refresh * refresh;
                            if (!launch && moved && (atAnchor || Tick % 5 == 0))
                            {
                                if (StartTacticalStep(plan, plan.Current)) { index++; continue; }
                                launch = true;
                            }
                            else launch |= atAnchor;
                        }
                        if (!launch) { index++; continue; }
                        if (StartTacticalStep(plan, plan.Current, skipHeroApproach: true)) { index++; continue; }
                    }
                    // No hidden/dead/friendly target tracking. Stop only participants
                    // still owned by this plan and allow queued orders or idle reassembly.
                    StopApproach(plan);
                    plan.HeroAttackApproach = false;
                }
                bool done = true, engaged = false;
                foreach (int id in plan.Ids)
                {
                    UnitState unit = units[unitSlots[id]];
                    engaged |= unit.TargetId >= 0 || unit.AttackWindup > 0;
                    if (unit.TargetId >= 0 || unit.AttackWindup > 0 || !unit.Position.Equals(unit.TacticalDestination) && plan.Current.Mode != TacticalOrderMode.AttackTarget) done = false;
                }
                if (plan.Current.PassiveAttack)
                {
                    if (!TryGetApproachTarget(plan, plan.Current.Target, out UnitState passiveTarget) ||
                        !IsHostile(plan.Faction, passiveTarget.Faction) || !IsHostile(plan.Controller, passiveTarget.Faction))
                    { StopApproach(plan); done = true; }
                    else done = UpdatePassiveAttackApproach(plan, passiveTarget);
                }
                else if (plan.Current.ApproachTarget)
                {
                    bool visible = TryGetApproachTarget(plan, plan.Current.Target, out UnitState approached);
                    bool reached = visible && TacticalCenter(plan).DistanceSquared(approached.Position) <= (long)ApproachStopRadius * ApproachStopRadius;
                    if (!visible || reached)
                    {
                        StopApproach(plan); done = true;
                    }
                    else if (!approached.Position.Equals(plan.Current.Destination) &&
                        (done || Tick % ApproachRefreshTicks == 0 && approached.Position.DistanceSquared(plan.Current.Destination) >= (long)ApproachStopRadius * ApproachStopRadius))
                    {
                        if (StartTacticalStep(plan, plan.Current)) { index++; continue; }
                        StopApproach(plan); done = true;
                    }
                }
                // The original hero-only move waits seven seconds after reaching the requested point.
                if (plan.Current.HeroCombatReposition)
                {
                    UnitState hero = units[unitSlots[plan.Ids[0]]];
                    if (!hero.Position.Equals(hero.TacticalDestination)) { index++; continue; }
                    if (plan.HoldUntil == 0) plan.HoldUntil = Tick + 7 * TicksPerSecond;
                    if (Tick < plan.HoldUntil) { index++; continue; }
                    done = true;
                }
                // Formation selection during an active ground order can change its slots,
                // including a persistent stand-ground order that would otherwise never finish.
                if (!engaged && !plan.Current.ApproachTarget && !plan.Current.HeroSneak && !plan.Current.HeroRetreat && Tick % 5 == 0 && plan.Current.Mode != TacticalOrderMode.AttackTarget &&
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
                if (plan.Current.Mode == TacticalOrderMode.AttackTarget && plan.Current.FilterClass &&
                    TryFindClassTarget(plan, plan.Current.TargetClass, out UnitState replacement))
                {
                    TacticalStep next = plan.Current;
                    next.Target = replacement.Id; next.Destination = replacement.Position;
                    if (StartTacticalStep(plan, next)) { index++; continue; }
                }
                if (plan.Current.Mode == TacticalOrderMode.AttackTarget && CompleteHeroRoster(plan) && plan.Ids.Count > 1 &&
                    !plan.Reforming && plan.Pending.Count == 0 && TryGetUnit(plan.Hero, out UnitState commander))
                {
                    plan.Reforming = true;
                    // Reassemble around the commander rather than marching him toward the
                    // average position of scattered soldiers. A queued order takes precedence.
                    if (StartTacticalStep(plan, new TacticalStep { Mode = TacticalOrderMode.Move, Destination = commander.Position, Target = -1 })) { index++; continue; }
                }
                bool started = false;
                while (plan.Pending.Count > 0 && !started)
                {
                    TacticalStep next = plan.Pending.Dequeue();
                    plan.PatrolOrigin = TacticalCenter(plan); plan.Reforming = false; plan.WasEngaged = false;
                    started = StartTacticalStep(plan, next);
                }
                if (started) { index++; continue; }
                bool stand = plan.Current.Mode == TacticalOrderMode.Move && plan.HeroCoordinated &&
                    !plan.Current.ApproachTarget && !plan.Current.HeroCombatReposition && CompleteHeroRoster(plan);
                foreach (int id in plan.Ids)
                {
                    CancelTactical(id);
                    if (stand) SetHeroStanding(id);
                }
                tacticalPlans.RemoveAt(index);
            }
        }

        /// <summary>Use the same source identity and world scale as fog visibility, including named hero overrides.</summary>
        private int UnitSightDistance(UnitState unit)
        {
            string sourceClass = null;
            if (NativePlan!=null && unit.ClassId == ClassicUnitClass.Hero)
                nativeUnitVisualClasses.TryGetValue(unit.Id,out sourceClass);
            return ClassicUnitCatalog.ReferenceDistance(ClassicUnitCatalog.SightReference(unit.ClassId,sourceClass),NativePlan!=null);
        }

        private int TacticalSight(UnitState unit) => Math.Max(GetUnitSpec(unit).Range,UnitSightDistance(unit));

        // UNIT_STAND_POSITION.VS uses an anchor radius of 120 reference units for melee.
        public const int GuardRadius = 120 * ClassicUnitCatalog.MillimetersPerReferenceUnit;
        private int GuardRadiusForWorld => ClassicUnitCatalog.ReferenceDistance(120,NativePlan!=null);

        /// <summary>Use the existing reference range classification, including mounted archers.</summary>
        private static bool IsRangedGuard(UnitState unit) => ClassicUnitCatalog.Get(unit.ClassId).Range >= 100;

        /// <summary>Check the original guard anchor, not the current pursuit position.</summary>
        private bool InsideGuardArea(UnitState guard, UnitState target)
        {
            int radius = IsRangedGuard(guard) ? GetUnitSpec(guard).Range : GuardRadiusForWorld;
            return guard.TacticalDestination.DistanceSquared(target.Position) <= (long)radius * radius;
        }

        /// <summary>Allow native attack-to-engage continuation only for an ordinary, unqueued tactical selection.</summary>
        private bool CanResumeOrdinaryEngage(int id) =>
            tacticalOwners.TryGetValue(id, out TacticalPlan plan) &&
            plan.Current.Mode == TacticalOrderMode.AttackTarget && !plan.Current.FilterClass &&
            plan.Hero < 0 && plan.Pending.Count == 0 && !plan.HeroAttackApproach &&
            (!TryGetUnit(plan.Current.Target, out UnitState original) ||
                IsHostile(plan.Faction, original.Faction));

        /// <summary>Resume the planned slot when an autonomous pursuit ends; never track an unseen enemy.</summary>
        private void EndTacticalPursuit(ref UnitState unit)
        {
            if (unit.TacticalMode == TacticalOrderMode.AttackMove || unit.TacticalMode == TacticalOrderMode.Patrol || unit.TacticalMode == TacticalOrderMode.StandGround) unit.Destination = unit.TacticalDestination;
            else if (unit.TacticalMode == TacticalOrderMode.AttackTarget || unit.TacticalMode == TacticalOrderMode.Engage) unit.Destination = unit.Position;
        }
    }
}
