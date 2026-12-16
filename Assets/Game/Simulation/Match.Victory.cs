using System;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        public const int SuddenDeathSeconds = 300, ScoreLeadRequired = 1000, NearScorePercent = 80;
        private readonly int[] sharedSight = new int[RosterCapacity];
        private readonly long[] teamRatings = new long[RosterCapacity];
        private readonly bool[] activeRatingTeams = new bool[RosterCapacity];
        private int suddenDeathEnd = -1;
        public bool InSuddenDeath => suddenDeathEnd >= 0;
        /// <summary>Return a countdown only for a timed rule or sudden death; a score threshold is not time.</summary>
        public int VictorySecondsRemaining => InSuddenDeath ? Math.Max(0, suddenDeathEnd - Tick / TicksPerSecond) :
            VictoryRule == ClassicVictoryRule.TimeLimitMilitary || VictoryRule == ClassicVictoryRule.TimeLimitScore ? Math.Max(0, VictoryLimit - Tick / TicksPerSecond) : -1;
        /// <summary>Expose the provisional team rating of an active participant only.</summary>
        public long TeamRating(int player) => ValidPlayer(player) && !IsEliminated(player) ? teamRatings[TeamOf(player)] : 0;

        /// <summary>Return the longest remaining elimination countdown when every non-allied rival is losing; otherwise -1.</summary>
        public int RivalEliminationSecondsRemaining(int player)
        {
            if (!ValidPlayer(player) || IsEliminated(player) || VictoryRule == ClassicVictoryRule.HomeCapture) return -1;
            int longest = -1;
            for (int i = 0; i < PlayerCount; i++)
            {
                if (i == player || Relation(player,i) == DiplomaticRelation.Ally) continue;
                if (!IsEliminated(i) && eliminationRemaining[i] < 0) return -1;
                longest = Math.Max(longest, eliminationRemaining[i]);
            }
            return longest;
        }

        /// <summary>Return the highest active provisional rating once it strictly exceeds the reference warning threshold.</summary>
        public long NearScoreRating
        {
            get
            {
                if (VictoryRule != ClassicVictoryRule.ScoreLimit || InSuddenDeath || Result != MatchResult.Running) return -1;
                long best = -1;
                for (int i = 0; i < RosterCapacity; i++) if (activeRatingTeams[i]) best = Math.Max(best, teamRatings[i]);
                return best > (long)VictoryLimit * NearScorePercent / 100 && best < VictoryLimit ? best : -1;
            }
        }

        /// <summary>Share direct allied sight without leaking visibility through unrelated third-party alliances.</summary>
        private int[] SharedSightMasks()
        {
            for (int owner = 0; owner < PlayerCount; owner++)
            {
                int mask = 1 << owner;
                for (int viewer = 0; viewer < PlayerCount; viewer++)
                    if (HasDiplomaticGrant(owner,viewer,DiplomaticPolicy.Vision)) mask |= 1 << viewer;
                sharedSight[owner] = mask;
            }
            return sharedSight;
        }

        /// <summary>Compute explicitly provisional ratings; the original engine's score functions are not available in its scripts.</summary>
        private void UpdateVictoryRatings()
        {
            Array.Clear(teamRatings, 0, teamRatings.Length);
            Array.Clear(activeRatingTeams, 0, activeRatingTeams.Length);
            for (int f = 0; f < PlayerCount; f++) if (!eliminated[f]) activeRatingTeams[TeamOf(f)] = true;
            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (!unit.Alive || eliminated[unit.Faction] || unit.ClassId == ClassicUnitClass.Legacy) continue;
                if (ClassicCombat.CanAttack(unit.ClassId)) teamRatings[TeamOf(unit.Faction)] += Math.Max(0, ClassicUnitCatalog.Get(unit.ClassId).Gold);
                if (VictoryRule != ClassicVictoryRule.TimeLimitMilitary) teamRatings[TeamOf(unit.Faction)] += unit.CargoGold;
            }
            if (VictoryRule == ClassicVictoryRule.TimeLimitMilitary) return;
            for (int i = 0; i < settlements.Count; i++)
            {
                int owner = settlements[i].Owner;
                if (ValidPlayer(owner) && !eliminated[owner]) teamRatings[TeamOf(owner)] += localEconomies[i].Gold;
            }
        }

        /// <summary>Apply score/time rules at one-second intervals, including the reference five-minute sudden-death window.</summary>
        private void EvaluateScoreVictory()
        {
            UpdateVictoryRatings();
            long best = -1, second = -1;
            int leader = -1;
            for (int i = 0; i < RosterCapacity; i++)
            {
                if (!activeRatingTeams[i]) continue;
                long rating = teamRatings[i];
                if (rating > best) { second = best; best = rating; leader = i; }
                else if (rating > second) second = rating;
            }
            if (leader < 0) return;
            int now = Tick / TicksPerSecond;
            if (!InSuddenDeath)
            {
                if (VictoryRule == ClassicVictoryRule.ScoreLimit ? best < VictoryLimit : now < VictoryLimit) return;
                bool decisive = VictoryRule == ClassicVictoryRule.ScoreLimit ? second < 0 || best - second >= ScoreLeadRequired : best > second;
                if (decisive) { Result = TeamOf(0) == leader ? MatchResult.PlayerVictory : MatchResult.PlayerDefeat; return; }
                suddenDeathEnd = now + SuddenDeathSeconds;
            }
            if (now < suddenDeathEnd) return;
            // Reference scripts award the top score even if tied; a local match represents the player's result.
            Result = teamRatings[TeamOf(0)] == best ? MatchResult.PlayerVictory : MatchResult.PlayerDefeat;
        }
    }
}
