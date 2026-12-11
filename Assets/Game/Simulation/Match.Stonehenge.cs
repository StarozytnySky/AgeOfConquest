using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public enum GlobalRitual { WindOfWisdom, Starvation, GoldenRain, DeathWish, Bloodlust, TeutonUprising }

    /// <summary>Source-backed mage requirements and durations. Only Bloodlust has an executable effect in this release.</summary>
    public static class ClassicGlobalRituals
    {
        public static int RequiredMages(GlobalRitual ritual) => ritual switch
        {
            GlobalRitual.WindOfWisdom => 1, GlobalRitual.Starvation => 3, GlobalRitual.GoldenRain => 5,
            GlobalRitual.DeathWish => 6, GlobalRitual.Bloodlust => 8, GlobalRitual.TeutonUprising => 10,
            _ => throw new ArgumentOutOfRangeException(nameof(ritual))
        };
        public static int DurationSeconds(GlobalRitual ritual) => ritual switch
        {
            GlobalRitual.WindOfWisdom => 0, GlobalRitual.Starvation => 300, GlobalRitual.GoldenRain => 120,
            GlobalRitual.DeathWish => 60, GlobalRitual.Bloodlust => 360, GlobalRitual.TeutonUprising => 300,
            _ => throw new ArgumentOutOfRangeException(nameof(ritual))
        };
    }

    public sealed partial class Match
    {
        private const int StonehengeSight = 900 * ReferenceScale;
        private readonly List<int> globalCasters = new List<int>(8);
        private int globalRitualEnd, globalRitualOwner = -1;
        public bool HasStonehenge { get; private set; }
        public Position StonehengePosition { get; private set; }
        public bool BloodlustActive => globalRitualEnd > Tick && globalCasters.Count > 0;
        public int BloodlustRemaining => BloodlustActive ? globalRitualEnd - Tick : 0;

        /// <summary>Choose a reachable, unoccupied point near a neutral site; native map placement remains open.</summary>
        private void SeedStonehenge()
        {
            if (!InfrastructureEnabled) return;
            foreach (var site in settlements)
            {
                if (site.Owner >= 0) continue;
                Position desired = World.Clamp(new Position(site.Position.X + 6000,site.Position.Z + 4000));
                if (!TryLocalRecruitPlacement(site.Position,desired,out Position location)) continue;
                bool clear = true;
                foreach (var other in settlements) if (other.Position.DistanceSquared(location) < 4000L*4000) { clear = false; break; }
                foreach (var ruin in ruins) if (ruin.Position.DistanceSquared(location) < 3000L*3000) { clear = false; break; }
                if (!clear) continue;
                HasStonehenge = true; StonehengePosition = location; break;
            }
        }

        public bool CanSeeStonehenge(int faction) => HasStonehenge && ValidPlayer(faction) &&
            (Fog == null || Fog.At(faction,StonehengePosition) == FogState.Visible);

        /// <summary>Count living, controllable mages in the original Stonehenge sight radius.</summary>
        public int StonehengeMageCount(int faction)
        {
            if (!HasStonehenge || !ValidPlayer(faction) || IsEliminated(faction)) return 0;
            int count = 0;
            for (int i = 0; i < units.Count; i++) if (EligibleGlobalMage(faction,units[i])) count++;
            return count;
        }

        private bool EligibleGlobalMage(int faction,UnitState mage) => CanControlUnit(faction,mage) && IsHealer(mage) &&
            !IsChannelingRitual(mage.Id) && mage.Position.DistanceSquared(StonehengePosition) <= (long)StonehengeSight*StonehengeSight;

        /// <summary>Queue the one implemented ritual, whose original command description specifies maximum damage for six minutes.</summary>
        public bool QueueBloodlust(int faction)
        {
            if (Result != MatchResult.Running || !CanSeeStonehenge(faction) || globalCasters.Count != 0 ||
                StonehengeMageCount(faction) < ClassicGlobalRituals.RequiredMages(GlobalRitual.Bloodlust)) return false;
            orders.Add(new Order { Kind = OrderKind.Bloodlust, Faction = faction }); return true;
        }

        private void ApplyBloodlust(Order order)
        {
            if (!CanSeeStonehenge(order.Faction) || globalCasters.Count != 0 || StonehengeMageCount(order.Faction) < 8) return;
            var candidates = new List<int>();
            for (int i = 0; i < units.Count; i++) if (EligibleGlobalMage(order.Faction,units[i])) candidates.Add(units[i].Id);
            candidates.Sort();
            for (int i = 0; i < 8; i++)
            {
                int id = candidates[i]; CancelTactical(id); SuspendHeroFollow(id);
                var mage = units[unitSlots[id]]; ApplyMoveTo(id,mage.Position,0);
                mage = units[unitSlots[id]]; mage.TacticalMode = TacticalOrderMode.StandGround; units[unitSlots[id]] = mage;
                globalCasters.Add(id);
            }
            globalRitualOwner = order.Faction;
            globalRitualEnd = Tick + ClassicGlobalRituals.DurationSeconds(GlobalRitual.Bloodlust) * TicksPerSecond;
        }

        /// <summary>Replacement orders release a contributor; an empty ritual cannot continue.</summary>
        private void CancelGlobalRitual(int id) => globalCasters.Remove(id);

        /// <summary>End early when no casters survive; at the reference deadline sacrifice the remaining contributors.</summary>
        private void ResolveGlobalRitual()
        {
            if (globalCasters.Count == 0) { globalRitualEnd = 0; globalRitualOwner = -1; return; }
            for (int i = globalCasters.Count - 1; i >= 0; i--)
                if (!TryGetUnit(globalCasters[i],out UnitState mage) || !CanControlUnit(globalRitualOwner,mage)) globalCasters.RemoveAt(i);
            if (globalCasters.Count == 0) { globalRitualEnd = 0; globalRitualOwner = -1; return; }
            if (Tick < globalRitualEnd) return;
            // Remove the channel before applying death effects, so no callback can mutate the list being iterated.
            int[] sacrificed = globalCasters.ToArray(); globalCasters.Clear(); globalRitualEnd = 0; globalRitualOwner = -1;
            foreach (int id in sacrificed) DamageItemTarget(id,int.MaxValue);
        }
    }
}
