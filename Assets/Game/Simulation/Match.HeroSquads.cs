using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        private readonly HeroSquadRoster heroSquads = new HeroSquadRoster();

        // Attachment can complete in a shared owned town holder. Field orders remain field-only.
        private int AttachCapacity(int faction, int heroId) =>
            ClassicRules && !benchmark && ValidPlayer(faction) && !IsEliminated(faction) &&
            TryGetUnit(heroId, out UnitState hero) && hero.Alive && hero.Faction == faction &&
            hero.ClassId == ClassicUnitClass.Hero && hero.VehicleHolder == 0 &&
            (hero.OnField || hero.HolderSite > 0 && OwnsHolder(faction, hero.HolderSite - 1))
                ? ClassicUnitCatalog.Get(hero.ClassId).MaxArmy : 0;

        private bool EligibleAttachment(int faction, UnitState unit) =>
            unit.Alive && unit.Faction == faction && unit.VehicleHolder == 0 &&
            (unit.OnField || unit.HolderSite > 0 && OwnsHolder(faction, unit.HolderSite - 1)) &&
            CanJoinHeroClass(unit.ClassId);

        /// <summary>Return the original per-hero command capacity, or zero for an ineligible unit.</summary>
        public int HeroCapacity(int faction, int heroId) => ClassicRules && !benchmark &&
            (uint)faction < PlayerCount && !IsEliminated(faction) && TryGetUnit(heroId, out UnitState hero) && hero.OnField && hero.Faction == faction && hero.ClassId == ClassicUnitClass.Hero
                ? ClassicUnitCatalog.Get(hero.ClassId).MaxArmy : 0;

        /// <summary>Read the current member count without exposing the authoritative roster.</summary>
        public int HeroMemberCount(int faction, int heroId) => AttachCapacity(faction, heroId) > 0 ? heroSquads.Find(heroId)?.Members.Count ?? 0 : 0;

        /// <summary>Read aggregate living squad-member health, excluding the commander and unrelated selections.
        /// Ownership is checked before inspecting the roster; no allocation or state mutation is required.</summary>
        public bool TryGetHeroArmyHealth(int faction, int heroId, out long health, out long maximum)
        {
            health = maximum = 0;
            if (HeroCapacity(faction, heroId) == 0 || !(heroSquads.Find(heroId) is HeroSquadRoster.Squad squad)) return false;
            foreach (int id in squad.Members)
            {
                if (!TryGetUnit(id, out UnitState member) || !member.Alive || member.Faction != faction || id == heroId) continue;
                int capacity = GetUnitSpec(member).Health;
                if (capacity <= 0) continue;
                health += Math.Min(member.Health, capacity);
                maximum += capacity;
            }
            return maximum > 0;
        }

        /// <summary>Read food and capacity for the owned commander and currently controllable attached
        /// members, independent of the UI selection. The presentation decides how to display the average.</summary>
        public bool TryGetHeroArmyFood(int faction, int heroId, out long food, out long maximum, out int count)
        {
            food = maximum = 0; count = 0;
            if (HeroCapacity(faction, heroId) == 0 || !TryGetUnit(heroId, out UnitState hero)) return false;
            AddArmyFood(hero, ref food, ref maximum, ref count);
            if (heroSquads.Find(heroId) is HeroSquadRoster.Squad squad)
                foreach (int id in squad.Members)
                {
                    if (id == heroId || !TryGetUnit(id, out UnitState member) || member.Faction != faction ||
                        !CanControlUnit(faction, member)) continue;
                    AddArmyFood(member, ref food, ref maximum, ref count);
                }
            return count > 0;
        }

        /// <summary>Include only supply-using units and use the actual class-specific capacity.</summary>
        private static void AddArmyFood(UnitState unit, ref long food, ref long maximum, ref int count)
        {
            int capacity = ClassicSupply.FoodCapacity(unit.ClassId);
            if (capacity <= 0) return;
            food += unit.Food;
            maximum += capacity;
            count++;
        }

        /// <summary>Read the formation of an owned commander; unassigned heroes use Horse Wings.</summary>
        public HeroFormation GetHeroFormation(int faction, int heroId) => HeroCapacity(faction, heroId) > 0
            ? heroSquads.Find(heroId)?.Formation ?? HeroFormation.HorseWings : HeroFormation.HorseWings;

        /// <summary>Read the owning hero of a living friendly member, or -1.</summary>
        public int HeroCommander(int faction, int memberId) =>
            TryGetUnit(memberId, out UnitState member) && EligibleAttachment(faction, member) ? heroSquads.Commander(memberId) : -1;

        /// <summary>Copy owned member IDs into a caller-owned reusable buffer.</summary>
        public void CopyHeroMembers(int faction, int heroId, List<int> destination)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            destination.Clear();
            if (AttachCapacity(faction, heroId) > 0 && heroSquads.Find(heroId) is HeroSquadRoster.Squad squad)
                destination.AddRange(squad.Members);
        }

        /// <summary>Expand selected living commanders into their current rosters, once per selection action.
        /// The caller-owned set is rebuilt alongside the sorted list, without duplicate identities.</summary>
        public void ExpandHeroSelection(int faction, List<int> selection, HashSet<int> selected)
        {
            if (selection == null) throw new ArgumentNullException(nameof(selection));
            if (selected == null) throw new ArgumentNullException(nameof(selected));
            selected.Clear();
            int write = 0;
            for (int i = 0; i < selection.Count; i++)
                if (TryGetUnit(selection[i],out UnitState candidate) && CanControlUnit(faction,candidate) && selected.Add(selection[i])) selection[write++] = selection[i];
            if (write < selection.Count) selection.RemoveRange(write, selection.Count - write);
            int originalCount = selection.Count;
            for (int i = 0; i < originalCount; i++)
            {
                int heroId = selection[i];
                if (!TryGetUnit(heroId,out UnitState hero) || HeroCapacity(hero.Faction, heroId) == 0) continue;
                var squad = heroSquads.Find(heroId);
                if (squad == null) continue;
                foreach (int member in squad.Members)
                    if (TryGetUnit(member,out UnitState soldier) && CanControlUnit(faction,soldier) && selected.Add(member)) selection.Add(member);
            }
            selection.Sort();
        }

        /// <summary>Handle a contextual right-click on a friendly hero using the currently selected soldiers.
        /// A full or already assigned roster consumes the attach gesture rather than issuing a move.</summary>
        public bool TryQueueHeroAttachFromSelection(int faction, int heroId, IReadOnlyList<int> selection)
        {
            if (selection == null) throw new ArgumentNullException(nameof(selection));
            if (Result != MatchResult.Running || AttachCapacity(faction, heroId) == 0 || selection.Count == 0) return false;
            var candidates = new List<int>();
            bool handled = false;
            for (int i = 0; i < selection.Count; i++)
            {
                int id = selection[i];
                if (!TryGetUnit(id, out UnitState unit) || !EligibleAttachment(faction, unit)) continue;
                int commander = heroSquads.Commander(id);
                handled = true;
                int pending = PendingHeroCommander(faction, id);
                if (commander != heroId || pending >= 0 && pending != heroId) candidates.Add(id);
            }
            if (candidates.Count > 0) QueueHeroAttach(faction, heroId, candidates);
            return handled;
        }

        /// <summary>Whether the current selection includes a new eligible soldier for the contextual Attach button.</summary>
        public bool HasHeroAttachCandidates(int faction, int heroId, IReadOnlyList<int> candidates)
        {
            int capacity = AttachCapacity(faction, heroId);
            if (capacity == 0) return false;
            bool full = capacity <= HeroMemberCount(faction, heroId);
            bool fieldHero = TryGetUnit(heroId, out UnitState hero) && hero.OnField;
            for (int i = 0; i < candidates.Count; i++)
                if (TryGetUnit(candidates[i], out UnitState unit) && EligibleAttachment(faction, unit) &&
                    heroSquads.Commander(unit.Id) != heroId && PendingHeroCommander(faction, unit.Id) != heroId &&
                    (!full || fieldHero && unit.OnField && heroSquads.Commander(unit.Id) < 0 &&
                        ProtectedCommander(faction, unit.Id) != heroId)) return true;
            return false;
        }

        /// <summary>Reject heroes, transports, unsupported classes and the original Freedom speciality.</summary>
        internal static bool CanJoinHero(UnitState unit)
        {
            return unit.OnField && CanJoinHeroClass(unit.ClassId);
        }

        private static bool CanJoinHeroClass(ClassicUnitClass id)
        {
            if (id == ClassicUnitClass.Peasant) return true;
            if ((int)id < (int)ClassicUnitClass.GSwordsman || (int)id > (int)ClassicUnitClass.RPriest) return false;
            return (ClassicSpecialities.For(id) & ClassicSpeciality.Freedom) == 0;
        }

        /// <summary>Queue unique eligible soldiers in stable ID order. Capacity is rechecked on the tick.</summary>
        public void QueueHeroAttach(int faction, int heroId, IReadOnlyList<int> candidates)
        {
            if (candidates == null) throw new ArgumentNullException(nameof(candidates));
            if (Result != MatchResult.Running || AttachCapacity(faction, heroId) == 0) return;
            var ids = new SortedSet<int>();
            for (int i = 0; i < candidates.Count; i++)
                if (TryGetUnit(candidates[i], out UnitState unit) && EligibleAttachment(faction, unit)) ids.Add(unit.Id);
            foreach (int id in ids) orders.Add(new Order { Kind = OrderKind.HeroAttach, Faction = faction, UnitId = heroId, TargetId = id });
        }

        /// <summary>Queue a shared-holder attachment without ever releasing a unit to the field.</summary>
        public bool QueueGarrisonHeroAttach(int faction,int site,int heroId,IReadOnlyList<int> candidates)
        {
            if (candidates==null) throw new ArgumentNullException(nameof(candidates));
            if (Result!=MatchResult.Running || !OwnsHolder(faction,site) ||
                AttachCapacity(faction,heroId)==0 || !TryGetUnit(heroId,out UnitState hero) ||
                hero.HolderSite!=site+1) return false;
            int available=AttachCapacity(faction,heroId)-HeroMemberCount(faction,heroId);
            if (available<=0) return false;
            var ids=new SortedSet<int>();
            foreach (int id in candidates)
                if (TryGetUnit(id,out UnitState unit) && unit.HolderSite==site+1 &&
                    EligibleAttachment(faction,unit) && heroSquads.Commander(id)!=heroId) ids.Add(id);
            foreach (int id in ids)
            {
                orders.Add(new Order { Kind=OrderKind.HeroAttach,Faction=faction,UnitId=heroId,TargetId=id,SettlementId=site+1 });
                if (--available==0) break;
            }
            return ids.Count>0;
        }

        /// <summary>Queue removal of selected members or, with no explicit members, disband the army.</summary>
        public void QueueHeroDetach(int faction, int heroId, IReadOnlyList<int> candidates = null)
        {
            if (Result != MatchResult.Running || AttachCapacity(faction, heroId) == 0) return;
            if (candidates == null)
            {
                orders.Add(new Order { Kind = OrderKind.HeroDetach, Faction = faction, UnitId = heroId, TargetId = -1 });
                return;
            }
            var ids = new SortedSet<int>();
            for (int i = 0; i < candidates.Count; i++)
                if (candidates[i] != heroId && TryGetUnit(candidates[i], out UnitState candidate) &&
                    EligibleAttachment(faction, candidate)) ids.Add(candidates[i]);
            foreach (int id in ids) orders.Add(new Order { Kind = OrderKind.HeroDetach, Faction = faction, UnitId = heroId, TargetId = id });
        }

        /// <summary>Queue a supported formation selection, independently of other commanders.</summary>
        public void QueueHeroFormation(int faction, int heroId, HeroFormation formation)
        {
            if (Result != MatchResult.Running || HeroCapacity(faction, heroId) == 0 || (uint)formation > (uint)HeroFormation.RangedWings) return;
            orders.Add(new Order { Kind = OrderKind.HeroFormation, Faction = faction, UnitId = heroId, TargetId = (int)formation });
        }

        /// <summary>Queue a coordinated move. The roster is resolved at execution, not enqueue time.</summary>
        public bool QueueHeroMove(int faction, int heroId, Position destination)
        {
            if (Result != MatchResult.Running || HeroCapacity(faction, heroId) == 0) return false;
            destination = World.Clamp(destination);
            if (navigation != null && !navigation.IsWalkable(destination)) return false;
            orders.Add(new Order { Kind = OrderKind.HeroMove, Faction = faction, UnitId = heroId, Destination = destination });
            return true;
        }

        /// <summary>Queue an army attack without targeting hidden or friendly units.</summary>
        public void QueueHeroAttack(int faction, int heroId, int targetId)
        {
            if (Result != MatchResult.Running || HeroCapacity(faction, heroId) == 0 || !TryGetUnit(targetId, out UnitState target) ||
                !IsHostile(faction, target.Faction) || !CanSeeUnit(faction, target)) return;
            orders.Add(new Order { Kind = OrderKind.HeroAttack, Faction = faction, UnitId = heroId, TargetId = targetId });
        }

        /// <summary>Apply a hero-specific command at the same tick boundary as ordinary orders.</summary>
        private void ApplyHeroOrder(Order order)
        {
            int heroId = order.UnitId;
            int capacity = order.Kind == OrderKind.HeroAttach || order.Kind == OrderKind.HeroDetach
                ? AttachCapacity(order.Faction, heroId) : HeroCapacity(order.Faction, heroId);
            if (capacity == 0) return;
            var squad = heroSquads.Find(heroId);
            switch (order.Kind)
            {
                case OrderKind.HeroAttach:
                    if (order.SettlementId>0 && (!OwnsHolder(order.Faction,order.SettlementId-1) ||
                        !TryGetUnit(heroId,out UnitState heldHero) || heldHero.HolderSite!=order.SettlementId ||
                        !TryGetUnit(order.TargetId,out UnitState heldMember) || heldMember.HolderSite!=order.SettlementId)) break;
                    BeginPendingAttachment(order.Faction, heroId, order.TargetId, capacity);
                    break;
                case OrderKind.HeroDetach:
                    CancelHeroAttachments(heroId, order.TargetId);
                    if (order.TargetId < 0)
                    {
                        if (squad == null) break;
                        while (squad.Members.Count > 0) DetachHeroMember(squad.Members[squad.Members.Count - 1]);
                        ClearSquadSpeed(heroId);
                    }
                    else if (heroSquads.Commander(order.TargetId) == heroId) DetachHeroMember(order.TargetId);
                    break;
                case OrderKind.HeroFormation:
                    heroSquads.SetFormation(heroId, (HeroFormation)order.TargetId);
                    if (squad != null && squad.Members.Count > 0) dirtyHeroFormations.Add(heroId);
                    break;
                case OrderKind.HeroMove:
                    if (ApplyHeroMove(order.Faction, heroId, order.Destination, squad))
                    {
                        SetDirectHeroMarchMode(heroId);
                        if (squad != null) foreach (int member in squad.Members)
                            if (OwnsLivingUnit(order.Faction, member)) SetDirectHeroMarchMode(member);
                    }
                    break;
                case OrderKind.HeroAttack:
                    if (!TryGetUnit(order.TargetId, out UnitState target) || !IsHostile(order.Faction, target.Faction) || !CanSeeUnit(order.Faction, target)) break;
                    // Resolve the current roster at execution, including attachments earlier
                    // in this tick. Both direct and contextual attacks share one tactical plan.
                    var attackIds = new List<int> { heroId };
                    if (squad != null)
                        foreach (int member in squad.Members)
                            if (OwnsLivingUnit(order.Faction, member)) attackIds.Add(member);
                    attackIds.Sort();
                    ApplyTacticalOrder(new Order { Kind = OrderKind.Tactical, Faction = order.Faction,
                        Controller = order.Faction, UnitId = heroId, Members = attackIds.ToArray(),
                        Tactical = new TacticalStep { Mode = TacticalOrderMode.AttackTarget,
                            Target = target.Id, Destination = target.Position } });
                    break;
            }
        }

        /// <summary>Direct hero march APIs use the same non-engaging movement stance as tactical Move.</summary>
        private void SetDirectHeroMarchMode(int id)
        {
            CancelTactical(id);
            if (!unitSlots.TryGetValue(id, out int slot)) return;
            var unit = units[slot];
            if (!unit.OnField) return;
            unit.TacticalMode = TacticalOrderMode.Move;
            unit.TacticalDestination = unit.Destination;
            units[slot] = unit;
        }

        /// <summary>Assign distinct destinations and cap march speed to the slowest living member.</summary>
        private bool ApplyHeroMove(int faction, int heroId, Position center, HeroSquadRoster.Squad squad)
        {
            if (!TryGetUnit(heroId, out UnitState hero) || navigation != null && !navigation.IsWalkable(center)) return false;
            if (squad == null || squad.Members.Count == 0) { ApplyMoveTo(heroId, center, 0); return true; }
            var members = new List<UnitState>(squad.Members.Count);
            int speed = GetUnitSpec(hero).Speed;
            foreach (int id in squad.Members)
                if (TryGetUnit(id, out UnitState unit) && unit.OnField && unit.Faction == faction)
                { members.Add(unit); speed = Math.Min(speed, GetUnitSpec(unit).Speed); }
            if (squad.Formation == HeroFormation.Block)
                members.Sort((a, b) =>
                {
                    int role = ClassicCombat.CanAttack(a.ClassId).CompareTo(ClassicCombat.CanAttack(b.ClassId));
                    return role != 0 ? role : a.Id.CompareTo(b.Id);
                });
            if (!dirtyHeroFormations.Contains(heroId) && members.TrueForAll(member => followingMembers.Contains(member.Id)))
            {
                var stable = new List<int>(members.Count+1) { heroId };
                foreach (var member in members) stable.Add(member.Id);
                if (TryTranslateFormationSlots(stable,hero.Destination,center,out var translated))
                {
                    for (int i=0;i<stable.Count;i++) ApplyMoveTo(stable[i],translated[i],speed);
                    RegisterFormationMarch(stable.ToArray());
                    ResumeHeroFollow(heroId,squad,false);
                    return true;
                }
            }
            var positions = HeroFormationGeometry.Place(World, navigation, hero.Position, center, members, squad.Formation, NativePlan != null);
            // In a restricted destination region, try a compact physical-radius formation.
            // Never reserve a slot across a wall, or silently leave some members behind.
            if (Array.Exists(positions, position => !position.HasValue))
                positions = HeroFormationGeometry.Place(World, navigation, hero.Position, center, members,
                    squad.Formation, NativePlan != null, compact: true);
            foreach (Position? position in positions) if (!position.HasValue) return false;
            var origins = new Position[members.Count];
            var destinations = new Position[members.Count];
            var roles = new int[members.Count];
            for (int i = 0; i < members.Count; i++)
            {
                origins[i] = members[i].Position;
                destinations[i] = positions[i + 1].Value;
                roles[i] = HeroFormationGeometry.SlotRole(members[i], squad.Formation, NativePlan != null);
            }
            FormationSlots.ReduceCrossings(origins, destinations, roles);
            ApplyMoveTo(heroId, positions[0].Value, speed);
            var ids = new int[members.Count + 1];
            ids[0] = heroId;
            for (int i = 0; i < members.Count; i++)
            {
                ids[i + 1] = members[i].Id;
                ApplyMoveTo(members[i].Id, destinations[i], speed);
            }
            RegisterFormationMarch(ids);
            ResumeHeroFollow(heroId, squad, false);
            return true;
        }

        /// <summary>Translate already assigned slots for a small correction instead of rotating or reassigning them.
        /// Reject the whole translation if even one destination is unusable.</summary>
        private bool TryTranslateFormationSlots(IReadOnlyList<int> ids,Position previous,Position next,out List<Position> slots)
        {
            slots = null;
            int limit = Math.Max(1500,ClassicUnitCatalog.ReferenceDistance(120,NativePlan!=null));
            if (previous.DistanceSquared(next) > (long)limit * limit) return false;
            var translated = new List<Position>(ids.Count);
            foreach (int id in ids)
            {
                if (!TryGetUnit(id,out UnitState unit) || !unit.OnField || unit.TargetId>=0 || unit.AttackWindup>0 ||
                    unit.TrainingPartnerId>=0 || unit.TransportAction!=TransportAction.None ||
                    unit.TacticalMode!=TacticalOrderMode.Move && unit.TacticalMode!=TacticalOrderMode.StandGround &&
                    unit.TacticalMode!=TacticalOrderMode.None) return false;
                Position goal = new Position(unit.Destination.X + next.X - previous.X,unit.Destination.Z + next.Z - previous.Z);
                if (!World.Contains(goal) || navigation!=null &&
                    (!navigation.IsWalkable(goal) || !navigation.AreStaticallyConnected(unit.Position,goal))) return false;
                translated.Add(goal);
            }
            slots=translated;
            return true;
        }

        /// <summary>Set a march destination using the ordinary movement state and cancellation rules.</summary>
        private void ApplyMoveTo(int id, Position destination, int speed)
        {
            neutralAttackOrders.Remove(id);
            pendingHeroAttachments.Remove(id);
            protectionOrders.Remove(id);
            automaticTributeCarriers.Remove(id);
            CancelCaveTravel(id); CancelRitual(id); CancelNavalOrders(id); CancelStructureOrders(id); entryOrders.Remove(id); healOrders.Remove(id); learnOrders.Remove(id); jupiterOrders.Remove(id); ruinOrders.Remove(id); captureOrders.Remove(id); itemApproaches.Remove(id); targetedItemApproaches.Remove(id); StopExploring(id);
            if (!unitSlots.TryGetValue(id, out int slot)) return;
            var unit = units[slot];
            unit.TransportAction = TransportAction.None; unit.TransportSite = -1;
            unit.TacticalMode = TacticalOrderMode.None; unit.TacticalDestination = destination;
            unit.Destination = destination; unit.TargetId = -1; unit.TrainingPartnerId = -1;
            unit.AttackWindup = 0; unit.PendingAttackTarget = -1; unit.SquadMoveSpeed = speed;
            units[slot] = unit;
        }

        /// <summary>Move noncombat support toward a staging area behind the visible target.
        /// This is a one-shot escort order, never pursuit of a hidden enemy.</summary>
        private void MoveHeroSupport(int heroId, HeroSquadRoster.Squad squad, Position target)
        {
            if (!TryGetUnit(heroId, out UnitState hero)) return;
            var support = new List<UnitState>();
            foreach (int id in squad.Members)
                if (TryGetUnit(id, out UnitState unit) && unit.OnField && !ClassicCombat.CanAttack(unit.ClassId)) support.Add(unit);
            if (support.Count == 0) return;
            long dx = (long)hero.Position.X - target.X, dz = (long)hero.Position.Z - target.Z;
            long distance = Math.Abs(dx) + Math.Abs(dz);
            // Avoid advancing support into an enemy at very short range.
            const int stagingDistance = 4000;
            if (distance <= stagingDistance) return;
            var center = World.Clamp(new Position(target.X + (int)(dx * stagingDistance / distance),
                target.Z + (int)(dz * stagingDistance / distance)));
            var positions = HeroFormationGeometry.Place(World, navigation, hero.Position, center, support, HeroFormation.HorseWings, NativePlan != null);
            for (int i = 0; i < support.Count; i++)
                if (positions[i + 1].HasValue) ApplyMoveTo(support[i].Id, positions[i + 1].Value, 0);
        }

        /// <summary>Ranged descendants in the original land roster receive an explicit unit target.</summary>
        internal static bool UsesExplicitHeroAttack(ClassicUnitClass id) =>
            id == ClassicUnitClass.GArcher || id == ClassicUnitClass.RArcher || id == ClassicUnitClass.TeutonArcher;

        /// <summary>Keep the reached formation position as a guard anchor, without changing membership.</summary>
        private void SetHeroStanding(int id)
        {
            if (!unitSlots.TryGetValue(id, out int slot)) return;
            UnitState unit = units[slot];
            if (!unit.OnField || unit.TargetId >= 0 || unit.AttackWindup > 0) return;
            unit.TacticalMode = TacticalOrderMode.StandGround;
            unit.TacticalDestination = unit.Destination = unit.Position;
            unit.SquadMoveSpeed = 0;
            units[slot] = unit;
        }

        /// <summary>Number of uncached army-wide target searches in the last combat phase.</summary>
        public int HeroSightScansLastTick { get; private set; }

        /// <summary>Number of observer-level spatial queries in the last combat phase.</summary>
        public int HeroSightObserversLastTick { get; private set; }

        // Cache is rebuilt each combat phase; it is derived from the current spatial snapshot.
        private readonly Dictionary<(int Hero, bool CombatOnly), int> heroSightTargets =
            new Dictionary<(int Hero, bool CombatOnly), int>();

        /// <summary>Identify a commander-controlled advance, never an ordinary selection or detached order.</summary>
        private bool TryCoordinatedAdvance(UnitState unit, out int hero)
        {
            hero = -1;
            if (unit.TacticalMode != TacticalOrderMode.AttackMove ||
                !tacticalOwners.TryGetValue(unit.Id, out TacticalPlan plan) || !plan.HeroCoordinated ||
                plan.Current.Mode != TacticalOrderMode.AttackMove || !OwnsTactical(plan, plan.Hero)) return false;
            hero = plan.Hero;
            return true;
        }

        private readonly Dictionary<(int Hero, int Target), bool> heroPursuitVisibility =
            new Dictionary<(int Hero, int Target), bool>();

        /// <summary>Keep autonomous pursuit within actual army sight, including with fog disabled.</summary>
        private bool HeroPursuitInSight(int heroId, UnitState target)
        {
            var key = (heroId, target.Id);
            if (heroPursuitVisibility.TryGetValue(key, out bool cached)) return cached;
            bool visible = false;
            if (TryGetUnit(heroId, out UnitState hero) && hero.OnField && CanSeeUnit(hero.Faction, target))
            {
                visible = WithinTacticalSight(hero, target);
                var squad = heroSquads.Find(heroId);
                if (!visible && squad != null)
                    foreach (int id in squad.Members)
                        if (followingMembers.Contains(id) && TryGetUnit(id, out UnitState member) &&
                            member.OnField && member.Faction == hero.Faction && WithinTacticalSight(member, target))
                        { visible = true; break; }
            }
            heroPursuitVisibility[key] = visible;
            return visible;
        }

        /// <summary>Test one observer against its effective tactical sight radius.</summary>
        private bool WithinTacticalSight(UnitState observer, UnitState target)
        {
            int sight = TacticalSight(observer);
            return observer.Position.DistanceSquared(target.Position) <= (long)sight * sight;
        }

        /// <summary>Check autonomous pursuit separately from explicit attack orders.</summary>
        private bool AutonomousPursuitInSight(UnitState unit, UnitState target)
        {
            if (TryCoordinatedAdvance(unit, out int hero)) return HeroPursuitInSight(hero, target);
            if (unit.TacticalMode == TacticalOrderMode.Engage)
            {
                int commander = EngageCommander(unit);
                if (commander >= 0) return HeroPursuitInSight(commander, target);
            }
            return WithinTacticalSight(unit, target);
        }

        /// <summary>Approximate BestTargetInSquadSight from the union of living field members' sight.
        /// One search per commander and filter per combat tick; stable IDs break distance ties.</summary>
        private int FindHeroSightTarget(int heroId, bool combatOnly)
        {
            var key = (heroId, combatOnly);
            if (heroSightTargets.TryGetValue(key, out int cached)) return cached;
            HeroSightScansLastTick++;
            int bestSlot = -1;
            long bestDistance = long.MaxValue;
            if (TryGetUnit(heroId, out UnitState hero) && hero.OnField)
            {
                ConsiderHeroSight(hero, hero.Position, combatOnly, ref bestSlot, ref bestDistance);
                var squad = heroSquads.Find(heroId);
                if (squad != null)
                    foreach (int id in squad.Members)
                        if (followingMembers.Contains(id) && TryGetUnit(id, out UnitState member) &&
                            member.OnField && member.Faction == hero.Faction)
                            ConsiderHeroSight(member, hero.Position, combatOnly, ref bestSlot, ref bestDistance);
            }
            heroSightTargets[key] = bestSlot;
            return bestSlot;
        }

        /// <summary>Consider a visible enemy observed by one army member.</summary>
        private void ConsiderHeroSight(UnitState observer, Position anchor, bool combatOnly, ref int bestSlot, ref long bestDistance)
        {
            HeroSightObserversLastTick++;
            int sight = TacticalSight(observer);
            int candidate = useSpatialGrid
                ? grid.FindEnemy(units, observer, sight, Fog, hostileMask: HostileMask(observer.Faction),
                    combatOnly: combatOnly, rankFrom: anchor)
                : FindHeroSightTargetWithoutGrid(observer, anchor, sight, combatOnly);
            if (candidate < 0) return;
            UnitState target = units[candidate];
            if (!CanSeeUnit(observer.Faction, target)) return;
            long distance = anchor.DistanceSquared(target.Position);
            if (distance < bestDistance || distance == bestDistance &&
                (bestSlot < 0 || target.Id < units[bestSlot].Id))
            { bestSlot = candidate; bestDistance = distance; }
        }

        /// <summary>Use identical sight filtering and anchor ranking in the managed reference scan.</summary>
        private int FindHeroSightTargetWithoutGrid(UnitState observer, Position anchor, int sight, bool combatOnly)
        {
            long radius = (long)sight * sight, best = long.MaxValue;
            int result = -1;
            for (int i = 0; i < units.Count; i++)
            {
                UnitState target = units[i];
                if (!IsHostile(observer.Faction, target.Faction) || !CanSeeUnit(observer.Faction, target) ||
                    combatOnly && !HasNativeAttackValue(target) ||
                    observer.Position.DistanceSquared(target.Position) > radius) continue;
                long score = anchor.DistanceSquared(target.Position);
                if (score < best || score == best && (result < 0 || target.Id < units[result].Id))
                { best = score; result = i; }
            }
            return result;
        }

        /// <summary>Combatants attack normally; support has its own staging order.</summary>
        private void ApplyHeroAttack(int id, UnitState target)
        {
            pendingHeroAttachments.Remove(id);
            protectionOrders.Remove(id);
            automaticTributeCarriers.Remove(id);
            CancelCaveTravel(id); CancelRitual(id); CancelNavalOrders(id); CancelStructureOrders(id); entryOrders.Remove(id); healOrders.Remove(id); learnOrders.Remove(id); jupiterOrders.Remove(id); ruinOrders.Remove(id); captureOrders.Remove(id); itemApproaches.Remove(id); targetedItemApproaches.Remove(id); StopExploring(id);
            if (!unitSlots.TryGetValue(id, out int slot)) return;
            var unit = units[slot];
            if (!unit.Alive || !ClassicCombat.CanAttack(unit.ClassId)) return;
            unit.SquadMoveSpeed = 0; unit.TransportAction = TransportAction.None; unit.TransportSite = -1;
            unit.TacticalMode = TacticalOrderMode.None; unit.TacticalDestination = target.Position;
            unit.TargetId = target.Id; unit.Destination = target.Position; unit.TrainingPartnerId = -1;
            if (unit.PendingAttackTarget != target.Id) { unit.AttackWindup = 0; unit.PendingAttackTarget = -1; }
            units[slot] = unit;
        }

        /// <summary>Remove a soldier and release its march-speed cap.</summary>
        private void DetachHeroMember(int id)
        {
            int hero = heroSquads.Commander(id);
            if (!heroSquads.Detach(id)) return;
            CancelTactical(id);
            SuspendHeroFollow(id);
            if (hero >= 0) dirtyHeroFormations.Add(hero);
            ClearSquadSpeed(id);
            if (heroSquads.Find(hero)?.Members.Count == 0) ClearSquadSpeed(hero);
        }

        /// <summary>Clear a march cap without changing the unit's current destination.</summary>
        private void ClearSquadSpeed(int id)
        {
            if (!unitSlots.TryGetValue(id, out int slot)) return;
            var unit = units[slot];
            if (unit.SquadMoveSpeed == 0) return;
            unit.SquadMoveSpeed = 0; units[slot] = unit;
        }

        /// <summary>Clean up before dense-slot retirement; surviving members become independent.</summary>
        private void RetireHeroLinks(int id)
        {
            if (heroSquads.Find(id) is HeroSquadRoster.Squad squad)
                foreach (int member in squad.Members) { ClearSquadSpeed(member); SuspendHeroFollow(member); }
            DetachHeroMember(id);
            heroSquads.Retire(id);
            followingHeroes.Remove(id); dirtyHeroFormations.Remove(id); SuspendHeroFollow(id);
        }
    }
}
