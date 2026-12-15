using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        // Permanent membership and independent player orders are separate concerns.
        private readonly SortedSet<int> followingHeroes = new SortedSet<int>();
        private readonly HashSet<int> followingMembers = new HashSet<int>();
        private readonly HashSet<int> dirtyHeroFormations = new HashSet<int>();
        private readonly List<int> retiredFollowHeroes = new List<int>();
        private readonly List<UnitState> followScratch = new List<UnitState>(50);

        // Stable soldier order resolves competing arrivals deterministically.
        private readonly struct PendingHeroAttachment
        {
            public readonly int Commander, PreviousFollower;
            public PendingHeroAttachment(int commander, int previousFollower)
            { Commander = commander; PreviousFollower = previousFollower; }
        }

        private readonly SortedDictionary<int, PendingHeroAttachment> pendingHeroAttachments =
            new SortedDictionary<int, PendingHeroAttachment>();
        private readonly List<int> attachmentUpdates = new List<int>();
        private readonly SortedDictionary<int, ProtectionOrder> protectionOrders = new SortedDictionary<int, ProtectionOrder>();
        private readonly List<int> protectionUpdates = new List<int>();

        private readonly struct ProtectionOrder
        {
            public readonly int Commander;
            public readonly Position Offset;
            public ProtectionOrder(int commander, Position offset) { Commander = commander; Offset = offset; }
        }

        /// <summary>Read the independent escort target; protection never consumes an army slot.</summary>
        public int ProtectedCommander(int faction, int id) =>
            TryGetUnit(id, out UnitState member) && member.OnField && member.Faction == faction &&
            protectionOrders.TryGetValue(id, out ProtectionOrder order) &&
            TryGetUnit(order.Commander, out UnitState hero) && hero.OnField && hero.Faction == faction
                ? order.Commander : -1;

        /// <summary>Start the source-inspired full-army fallback for a free field soldier.</summary>
        private void BeginProtection(UnitState member, UnitState hero)
        {
            CancelTactical(member.Id);
            SuspendHeroFollow(member.Id);
            ApplyMoveTo(member.Id, member.Position, 0);
            protectionOrders[member.Id] = new ProtectionOrder(hero.Id,
                new Position(member.Position.X - hero.Position.X, member.Position.Z - hero.Position.Z));
            RefreshProtection(member.Id, protectionOrders[member.Id], true);
        }

        /// <summary>Refresh the initial offset relative to the protected unit's destination.
        /// Combat temporarily owns the destination; explicit orders cancel protection.</summary>
        private void RefreshProtection(int id, ProtectionOrder order, bool initial)
        {
            if (!TryGetUnit(id, out UnitState member) || !member.OnField ||
                !TryGetUnit(order.Commander, out UnitState hero) || !hero.OnField || hero.Faction != member.Faction)
            {
                protectionOrders.Remove(id);
                if (TryGetUnit(id, out member) && member.OnField)
                { ApplyMoveTo(id, member.Position, 0); SetDirectHeroMarchMode(id); }
                return;
            }
            if (member.TargetId >= 0 || member.AttackWindup > 0) return;
            if (!initial && (Tick + (long)id) % 5 != 0) return;
            Position goal = World.Clamp(new Position(hero.Destination.X + order.Offset.X, hero.Destination.Z + order.Offset.Z));
            if (navigation != null && (!navigation.IsWalkable(goal) || !navigation.AreStaticallyConnected(member.Position, goal)))
                goal = hero.Destination;
            if (navigation != null && (!navigation.IsWalkable(goal) || !navigation.AreStaticallyConnected(member.Position, goal)))
            {
                if (!initial) return;
                goal = member.Position;
            }
            member.Destination = member.TacticalDestination = goal;
            member.TacticalMode = TacticalOrderMode.Engage;
            member.SquadMoveSpeed = 0;
            units[unitSlots[id]] = member;
        }

        /// <summary>Update stable escort IDs without mutating an active dictionary enumerator.</summary>
        private void UpdateProtectionOrders()
        {
            if (protectionOrders.Count == 0) return;
            protectionUpdates.Clear();
            foreach (var pair in protectionOrders) protectionUpdates.Add(pair.Key);
            foreach (int id in protectionUpdates)
                if (protectionOrders.TryGetValue(id, out ProtectionOrder order)) RefreshProtection(id, order, false);
        }

        /// <summary>Return the pending commander without treating an approaching soldier as a member.</summary>
        public int PendingHeroCommander(int faction, int memberId) =>
            TryGetUnit(memberId, out UnitState member) && EligibleAttachment(faction, member) &&
            pendingHeroAttachments.TryGetValue(memberId, out PendingHeroAttachment request) &&
            AttachCapacity(faction, request.Commander) > 0 ? request.Commander : -1;

        /// <summary>Native UNIT_ATTACH uses strict distance less than 1500 reference units or a shared holder.</summary>
        private bool AttachmentReached(UnitState member, UnitState hero)
        {
            if (member.HolderSite > 0 && member.HolderSite == hero.HolderSite) return true;
            if (!member.OnField || !hero.OnField) return false;
            int radius = ClassicUnitCatalog.ReferenceDistance(1500, NativePlan != null);
            // Distance alone must not admit a soldier across a closed gate. A direct
            // clear segment avoids building a physical component map in open terrain.
            if (member.Position.DistanceSquared(hero.Position) >= (long)radius * radius) return false;
            if (navigation == null || navigation.HasDirectRoute(member.Position, hero.Position)) return true;
            int region = navigation.PhysicalRegion(member.Position);
            return region >= 0 && region == navigation.PhysicalRegion(hero.Position);
        }

        private void BeginPendingAttachment(int faction, int heroId, int memberId, int capacity)
        {
            if (!TryGetUnit(memberId, out UnitState member) || !EligibleAttachment(faction, member) ||
                !TryGetUnit(heroId, out _)) return;
            if (heroSquads.Commander(memberId) == heroId)
            {
                if (pendingHeroAttachments.ContainsKey(memberId))
                {
                    StopPendingAttachment(memberId);
                    BeginHeroFollow(heroId, memberId);
                }
                return;
            }
            bool replacing = pendingHeroAttachments.TryGetValue(memberId, out PendingHeroAttachment previous);
            if (replacing && previous.Commander == heroId ||
                protectionOrders.TryGetValue(memberId, out ProtectionOrder protection) &&
                protection.Commander == heroId && (heroSquads.Find(heroId)?.Members.Count ?? 0) >= capacity) return;
            // Do not steal an existing roster member when the target army is full.
            if ((heroSquads.Find(heroId)?.Members.Count ?? 0) >= capacity &&
                heroSquads.Commander(memberId) >= 0) return;
            int oldFollower = replacing ? previous.PreviousFollower :
                followingMembers.Contains(memberId) ? heroSquads.Commander(memberId) : -1;
            var request = new PendingHeroAttachment(heroId, oldFollower);
            CancelTactical(memberId);
            SuspendHeroFollow(memberId);
            if (member.OnField) ApplyMoveTo(memberId, member.Position, 0);
            pendingHeroAttachments[memberId] = request;
            ProcessAttachment(memberId, request, false, true);
        }

        /// <summary>Cancel an incoming attachment and stop only its own approach.</summary>
        private void StopPendingAttachment(int memberId)
        {
            if (!pendingHeroAttachments.TryGetValue(memberId, out PendingHeroAttachment request)) return;
            pendingHeroAttachments.Remove(memberId);
            if (!TryGetUnit(memberId, out UnitState member) || !member.OnField) return;
            CancelTactical(memberId);
            ApplyMoveTo(memberId, member.Position, 0);
            SetDirectHeroMarchMode(memberId);
            // A failed/cancelled transfer is not an explicit new order for the soldier.
            // Restore only the old follow state that this request suspended.
            if (request.PreviousFollower >= 0 && heroSquads.Commander(memberId) == request.PreviousFollower &&
                OwnsLivingUnit(member.Faction, request.PreviousFollower))
                BeginHeroFollow(request.PreviousFollower, memberId);
        }

        private void CancelHeroAttachments(int hero, int member)
        {
            protectionUpdates.Clear();
            foreach (var pair in protectionOrders)
                if (pair.Value.Commander == hero && (member < 0 || pair.Key == member)) protectionUpdates.Add(pair.Key);
            foreach (int id in protectionUpdates)
            {
                protectionOrders.Remove(id);
                if (TryGetUnit(id, out UnitState escort) && escort.OnField)
                { ApplyMoveTo(id, escort.Position, 0); SetDirectHeroMarchMode(id); }
            }
            if (member >= 0)
            {
                if (pendingHeroAttachments.TryGetValue(member, out PendingHeroAttachment target) && target.Commander == hero)
                    StopPendingAttachment(member);
                return;
            }
            attachmentUpdates.Clear();
            foreach (var pair in pendingHeroAttachments)
                if (pair.Value.Commander == hero) attachmentUpdates.Add(pair.Key);
            foreach (int id in attachmentUpdates) StopPendingAttachment(id);
        }

        /// <summary>Resolve pending arrivals independently of formation membership.</summary>
        private void UpdatePendingAttachments(bool afterMovement = false)
        {
            // Admission is always checked after movement/holder transitions. Only the
            // five-tick refresh needs the additional pre-movement traversal.
            if (pendingHeroAttachments.Count == 0 || !afterMovement && Tick % 5 != 0) return;
            attachmentUpdates.Clear();
            foreach (var pair in pendingHeroAttachments) attachmentUpdates.Add(pair.Key);
            foreach (int id in attachmentUpdates)
                if (pendingHeroAttachments.TryGetValue(id, out PendingHeroAttachment request))
                    ProcessAttachment(id, request, afterMovement, false);
        }

        private void ProcessAttachment(int memberId, PendingHeroAttachment request, bool afterMovement, bool initial)
        {
            int heroId = request.Commander;
            if (!TryGetUnit(memberId, out UnitState member) || !EligibleAttachment(member.Faction, member) ||
                !TryGetUnit(heroId, out UnitState hero))
            { StopPendingAttachment(memberId); return; }
            int capacity = AttachCapacity(member.Faction, heroId);
            if (capacity == 0) { StopPendingAttachment(memberId); return; }
            bool full = (heroSquads.Find(heroId)?.Members.Count ?? 0) >= capacity;
            if (full && (heroSquads.Commander(memberId) >= 0 || !member.OnField || !hero.OnField))
            { StopPendingAttachment(memberId); return; }
            if (AttachmentReached(member, hero))
            {
                if (full) { BeginProtection(member, hero); return; }
                int oldHero = heroSquads.Commander(memberId);
                if (!heroSquads.Attach(heroId, memberId, capacity))
                { StopPendingAttachment(memberId); return; }
                pendingHeroAttachments.Remove(memberId);
                if (member.OnField)
                {
                    CancelTactical(memberId);
                    ApplyMoveTo(memberId, member.Position, 0);
                }
                BeginHeroFollow(heroId, memberId);
                if (oldHero >= 0) dirtyHeroFormations.Add(oldHero);
                ClearSquadSpeed(memberId);
                if (oldHero >= 0 && heroSquads.Find(oldHero)?.Members.Count == 0) ClearSquadSpeed(oldHero);
                return;
            }
            if (afterMovement || !initial && Tick % 5 != 0) return;
            // Exit an owned holder before approaching a different holder or field commander.
            if (!member.OnField)
            {
                if (!ReleaseGarrison(member.HolderSite - 1, memberId)) return;
                if (!TryGetUnit(memberId, out member) || !member.OnField) return;
                initial = true;
            }
            if (hero.HolderSite > 0)
            {
                int site = hero.HolderSite - 1;
                // Ordinary peasant entry consumes it as civilian population.
                if (member.ClassId == ClassicUnitClass.Peasant || !CanEnterSettlement(member, site))
                { StopPendingAttachment(memberId); return; }
                if (entryOrders.TryGetValue(memberId, out int entering) && entering == site) return;
                Position destination = settlements[site].Position;
                if (NativePlan != null && !TryAuthoredGarrisonApproach(site, member.Position, out destination)) return;
                SetGarrisonApproach(memberId, site, destination);
                pendingHeroAttachments[memberId] = request;
                return;
            }
            Position approach = hero.Position;
            int refresh = Math.Max(1, ClassicUnitCatalog.ReferenceDistance(20, NativePlan != null));
            if (!initial && !entryOrders.ContainsKey(memberId) &&
                member.Destination.DistanceSquared(approach) < (long)refresh * refresh) return;
            CancelTactical(memberId);
            ApplyMoveTo(memberId, approach, 0);
            SetDirectHeroMarchMode(memberId);
            pendingHeroAttachments[memberId] = request;
        }

        /// <summary>Track a newly attached soldier and request formation assembly near its commander.</summary>
        private void BeginHeroFollow(int hero, int member)
        {
            followingHeroes.Add(hero); followingMembers.Add(member); dirtyHeroFormations.Add(hero);
        }

        /// <summary>Allow an individual explicit command to override follow without detaching membership.</summary>
        private void SuspendHeroFollow(int id) => followingMembers.Remove(id);

        /// <summary>Restore follow for the complete army on a new commander-issued order.</summary>
        private void ResumeHeroFollow(int hero, HeroSquadRoster.Squad squad, bool reform)
        {
            if (squad == null || squad.Members.Count == 0) return;
            followingHeroes.Add(hero);
            foreach (int id in squad.Members) followingMembers.Add(id);
            if (reform) dirtyHeroFormations.Add(hero); else dirtyHeroFormations.Remove(hero);
        }

        /// <summary>Require a full set of slots anchored at the current commander.</summary>
        private static bool CompleteIdleSlots(Position?[] slots, Position anchor)
        {
            if (slots.Length == 0 || !slots[0].HasValue || !slots[0].Value.Equals(anchor)) return false;
            foreach (Position? slot in slots) if (!slot.HasValue) return false;
            return true;
        }

        /// <summary>Refresh a late follower's trailing point without restarting the army's movement plan.</summary>
        private void UpdateLateFollower(UnitState hero, UnitState member)
        {
            Position heading = HeroFormationGeometry.Heading(hero.Position, hero.Destination);
            int gap = HeroFormationGeometry.FormationRadius(hero, NativePlan != null) +
                HeroFormationGeometry.FormationRadius(member, NativePlan != null);
            Position trailing = World.Clamp(new Position(
                hero.Position.X - (int)((long)heading.X * gap / HeroFormationGeometry.HeadingScale),
                hero.Position.Z - (int)((long)heading.Z * gap / HeroFormationGeometry.HeadingScale)));
            if (navigation != null && !navigation.IsWalkable(trailing)) trailing = hero.Position;
            if (navigation != null && !navigation.IsWalkable(trailing)) return;
            int refresh = Math.Max(1, gap / 3);
            // Do not repeatedly reset an unchanged route or an already satisfied approach.
            if (member.Destination.DistanceSquared(trailing) <= (long)refresh * refresh) return;
            ApplyMoveTo(member.Id, trailing, 0);
            SetDirectHeroMarchMode(member.Id);
        }

        /// <summary>Direct hero marches and idle reassembly install standing orders only at reached slots.</summary>
        private void FinishDirectHeroMarch(UnitState hero, HeroSquadRoster.Squad squad)
        {
            if (tacticalOwners.ContainsKey(hero.Id) || !hero.OnField || hero.TargetId >= 0 ||
                hero.AttackWindup > 0 || !hero.Position.Equals(hero.Destination)) return;
            bool complete = true, hasFollower = false;
            foreach (int id in squad.Members)
            {
                if (!followingMembers.Contains(id) || !TryGetUnit(id, out UnitState member) || !member.OnField ||
                    tacticalOwners.ContainsKey(id)) continue;
                hasFollower = true;
                if (member.TacticalMode == TacticalOrderMode.Move && member.Position.Equals(member.Destination))
                    SetHeroStanding(id);
                else if (member.TargetId >= 0 || member.AttackWindup > 0 || !member.Position.Equals(member.Destination))
                    complete = false;
            }
            if (hasFollower && complete && hero.TacticalMode == TacticalOrderMode.Move) SetHeroStanding(hero.Id);
        }

        /// <summary>Reassemble dirty idle squads; newly attached soldiers approach a marching commander without overriding his active formation.</summary>
        private void UpdateHeroFollow()
        {
            if (followingHeroes.Count == 0 || Tick % 5 != 0) return;
            retiredFollowHeroes.Clear();
            foreach (int heroId in followingHeroes)
            {
                var squad = heroSquads.Find(heroId);
                if (!TryGetUnit(heroId, out UnitState hero) || !hero.Alive || squad == null || squad.Members.Count == 0)
                { retiredFollowHeroes.Add(heroId); continue; }
                if (!hero.OnField) continue;
                if (tacticalOwners.TryGetValue(heroId, out TacticalPlan heroPlan) && heroPlan.Current.HeroCombatReposition) continue;
                if (hero.TrainingPartnerId >= 0) continue;
                if (!dirtyHeroFormations.Contains(heroId))
                {
                    FinishDirectHeroMarch(hero, squad);
                    continue;
                }
                bool marching = hero.TargetId < 0 && hero.AttackWindup == 0 && !hero.Position.Equals(hero.Destination);
                bool busy = hero.TargetId >= 0 || hero.AttackWindup > 0 || marching || tacticalOwners.ContainsKey(heroId);
                followScratch.Clear();
                foreach (int id in squad.Members)
                {
                    if (!followingMembers.Contains(id) || !TryGetUnit(id, out UnitState member) || !member.OnField) continue;
                    if (member.TargetId >= 0 || member.AttackWindup > 0 || member.TrainingPartnerId >= 0 || tacticalOwners.ContainsKey(id))
                    { busy = true; continue; }
                    followScratch.Add(member);
                    // Members already assigned a march slot keep it. A late attachment
                    // follows a trailing point instead of repeatedly targeting the commander's body.
                    if (marching && member.SquadMoveSpeed == 0) UpdateLateFollower(hero, member);
                }
                if (busy || followScratch.Count == 0) continue;
                if (squad.Formation == HeroFormation.Block)
                    followScratch.Sort((a, b) => { int role = ClassicCombat.CanAttack(a.ClassId).CompareTo(ClassicCombat.CanAttack(b.ClassId)); return role != 0 ? role : a.Id.CompareTo(b.Id); });
                Position?[] slots = HeroFormationGeometry.Place(World, navigation, hero.Position, hero.Position, followScratch, squad.Formation, NativePlan != null);
                // Try physical-radius spacing when full formation spacing is unavailable.
                // Neither variant may move the idle commander to an alternate anchor.
                if (!CompleteIdleSlots(slots, hero.Position))
                    slots = HeroFormationGeometry.Place(World, navigation, hero.Position, hero.Position,
                        followScratch, squad.Formation, NativePlan != null, compact: true);
                if (!CompleteIdleSlots(slots, hero.Position)) continue;
                // Reassembly after combat uses the same role-compatible slot assignment
                // as a new march, rather than sending soldiers across each other's paths.
                var origins = new Position[followScratch.Count];
                var destinations = new Position[followScratch.Count];
                var roles = new int[followScratch.Count];
                for (int i = 0; i < followScratch.Count; i++)
                {
                    UnitState member = followScratch[i];
                    origins[i] = member.Position;
                    destinations[i] = slots[i + 1].Value;
                    roles[i] = HeroFormationGeometry.SlotRole(member, squad.Formation, NativePlan != null);
                }
                FormationSlots.ReduceCrossings(origins, destinations, roles);
                for (int i = 0; i < followScratch.Count; i++)
                {
                    ApplyMoveTo(followScratch[i].Id, destinations[i], 0);
                    SetDirectHeroMarchMode(followScratch[i].Id);
                }
                dirtyHeroFormations.Remove(heroId);
            }
            foreach (int id in retiredFollowHeroes) { followingHeroes.Remove(id); dirtyHeroFormations.Remove(id); }
        }
    }
}
