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
                if (tacticalOwners.TryGetValue(heroId, out TacticalPlan heroPlan) && heroPlan.Current.HeroCombatReposition) continue;
                if (!dirtyHeroFormations.Contains(heroId)) continue;
                if (hero.TrainingPartnerId >= 0) continue;
                bool busy = hero.TargetId >= 0 || hero.AttackWindup > 0 || !hero.Position.Equals(hero.Destination) || tacticalOwners.ContainsKey(heroId);
                followScratch.Clear();
                foreach (int id in squad.Members)
                {
                    if (!followingMembers.Contains(id) || !TryGetUnit(id, out UnitState member) || !member.Alive) continue;
                    if (member.TargetId >= 0 || member.AttackWindup > 0 || member.TrainingPartnerId >= 0 || tacticalOwners.ContainsKey(id))
                    { busy = true; continue; }
                    followScratch.Add(member);
                    // Ordinary march owners already have proper relative slots. A newly attached
                    // follower without such a slot approaches the current (not hidden) hero position.
                    if (busy && hero.TargetId < 0 && member.SquadMoveSpeed == 0 && member.Position.DistanceSquared(hero.Position) > 4500L * 4500 &&
                        (navigation == null || navigation.IsWalkable(hero.Position))) ApplyMoveTo(id, hero.Position, 0);
                }
                if (busy || followScratch.Count == 0) continue;
                if (squad.Formation == HeroFormation.Block)
                    followScratch.Sort((a, b) => { int role = ClassicCombat.CanAttack(a.ClassId).CompareTo(ClassicCombat.CanAttack(b.ClassId)); return role != 0 ? role : a.Id.CompareTo(b.Id); });
                Position?[] slots = HeroFormationGeometry.Place(World, navigation, hero.Position, hero.Position, followScratch, squad.Formation);
                // The idle commander never moves to an alternate formation anchor.
                if (!slots[0].HasValue || !slots[0].Value.Equals(hero.Position)) continue;
                bool complete = true;
                foreach (Position? slot in slots) if (!slot.HasValue) { complete = false; break; }
                if (!complete) continue;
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
                    roles[i] = HeroFormationGeometry.Role(member, squad.Formation) * 2 +
                        (member.ClassId != ClassicUnitClass.Legacy && ClassicCombat.CanAttack(member.ClassId) ? 1 : 0);
                }
                FormationSlots.ReduceCrossings(origins, destinations, roles);
                for (int i = 0; i < followScratch.Count; i++) ApplyMoveTo(followScratch[i].Id, destinations[i], 0);
                dirtyHeroFormations.Remove(heroId);
            }
            foreach (int id in retiredFollowHeroes) { followingHeroes.Remove(id); dirtyHeroFormations.Remove(id); }
        }
    }
}
