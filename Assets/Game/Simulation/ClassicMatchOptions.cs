using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public enum ClassicVictoryRule { HomeCapture, Elimination, ScoreLimit, TimeLimitMilitary, TimeLimitScore }

    /// <summary>Immutable local skirmish configuration; player identity is independent of civilization.</summary>
    public sealed class ClassicMatchOptions
    {
        private readonly Civilization[] nations;
        private readonly int[] teams;
        public bool SharedSupport { get; }
        public bool SharedVision { get; }
        public bool SharedControl { get; }
        public bool ScenarioCargoBoats { get; }
        public int VictoryLimit { get; }
        public int PlayerCount => nations.Length;
        public ClassicVictoryRule VictoryRule { get; }
        public bool EnableInfrastructure { get; }
        public ClassicMatchOptions(IReadOnlyList<Civilization> nations, ClassicVictoryRule victoryRule = ClassicVictoryRule.Elimination, bool enableInfrastructure = true, IReadOnlyList<int> teams = null, bool sharedSupport = false, int victoryLimit = 0, bool sharedVision = false, bool scenarioCargoBoats = false, bool sharedControl = false)
        {
            if (nations == null || nations.Count < 2 || nations.Count > Match.MaximumPlayers) throw new ArgumentOutOfRangeException(nameof(nations));
            if ((uint)victoryRule > (uint)ClassicVictoryRule.TimeLimitScore) throw new ArgumentOutOfRangeException(nameof(victoryRule));
            if (victoryLimit < 0 || victoryLimit > 1000000) throw new ArgumentOutOfRangeException(nameof(victoryLimit));
            VictoryLimit = victoryLimit == 0 ? (victoryRule == ClassicVictoryRule.ScoreLimit ? 5000 : 1800) : victoryLimit;
            SharedVision = sharedVision; ScenarioCargoBoats = scenarioCargoBoats; SharedControl = sharedControl;
            if (teams != null && teams.Count != nations.Count) throw new ArgumentException("Each player requires a team.", nameof(teams));
            this.nations = new Civilization[nations.Count]; this.teams = new int[nations.Count];
            for (int i = 0; i < nations.Count; i++)
            {
                if (nations[i] != Civilization.Gaul && nations[i] != Civilization.Roman) throw new ArgumentException("Unsupported playable nation.", nameof(nations));
                this.nations[i] = nations[i];
                int team = teams == null ? i : teams[i];
                if ((uint)team >= Match.MaximumPlayers) throw new ArgumentOutOfRangeException(nameof(teams));
                this.teams[i] = team;
            }
            VictoryRule = victoryRule; EnableInfrastructure = enableInfrastructure; SharedSupport = sharedSupport;
        }
        public Civilization NationAt(int index) => nations[index];
        public int TeamAt(int index) => teams[index];
    }

    public sealed partial class Match
    {
        public const int MaximumPlayers = 8;
        public const int EliminationTimeoutSeconds = 180;
        private Civilization[] nations;
        private int[] initialTeams;
        public bool SharedSupport { get; private set; }
        public bool SharedVision { get; private set; }
        public bool SharedControl { get; private set; }
        public int VictoryLimit { get; private set; }
        public int TeamOf(int player) => ValidPlayer(player) ? initialTeams[player] : -1;
        /// <summary>Share food only within the configured team while the alliance remains active.</summary>
        public int SupplyMask(int player)
        {
            if (!ValidPlayer(player)) return 0;
            int mask = 1 << player;
            if (SharedSupport) for (int i = 0; i < PlayerCount; i++)
                if (initialTeams[player] == initialTeams[i] && Relation(player, i) == DiplomaticRelation.Ally) mask |= 1 << i;
            return mask;
        }
        private int[] homeSites, eliminationRemaining, militaryCounts;
        private bool[] eliminated, hasTownHall;
        public int PlayerCount => nations.Length;
        public ClassicVictoryRule VictoryRule { get; private set; }
        public int TotalLivingCount { get { int total = 0; foreach (int count in living) total += count; return total; } }
        private bool ValidPlayer(int player) => (uint)player < PlayerCount;
        public int HomeSettlement(int player) => ValidPlayer(player) ? homeSites[player] : -1;
        public bool IsEliminated(int player) => ValidPlayer(player) && eliminated[player];
        public int EliminationSecondsRemaining(int player) => ValidPlayer(player) ? eliminationRemaining[player] : -1;
        public int HostileMask(int player)
        {
            int mask = 0;
            if (!ValidPlayer(player)) return mask;
            for (int i = 0; i < PlayerCount; i++) if (IsHostile(player, i)) mask |= 1 << i;
            return mask;
        }
        private void InitializePlayers(ClassicMatchOptions options, bool allowOptions)
        {
            if (options != null && !allowOptions) throw new ArgumentException("Custom players require a classic non-benchmark match.");
            nations = new Civilization[options?.PlayerCount ?? 2];
            VictoryRule = options?.VictoryRule ?? ClassicVictoryRule.HomeCapture;
            SharedControl = options?.SharedControl ?? false; SharedSupport = options?.SharedSupport ?? false; SharedVision = options?.SharedVision ?? false; VictoryLimit = options?.VictoryLimit ?? 0; initialTeams = new int[PlayerCount];
            homeSites = new int[PlayerCount]; eliminationRemaining = new int[PlayerCount]; eliminated = new bool[PlayerCount];
            hasTownHall = new bool[PlayerCount]; militaryCounts = new int[PlayerCount];
            aiScouts = new int[PlayerCount]; aiDefenseTargets = new int[PlayerCount]; relations = new DiplomaticRelation[PlayerCount, PlayerCount];
            Array.Fill(homeSites, -1); Array.Fill(eliminationRemaining, -1); Array.Fill(aiScouts, -1); Array.Fill(aiDefenseTargets, -1);
            for (int i = 0; i < PlayerCount; i++)
            {
                nations[i] = options?.NationAt(i) ?? ClassicUnitCatalog.NationForFaction(i);
                initialTeams[i] = options?.TeamAt(i) ?? i;
                for (int j = 0; j <= i; j++) if (initialTeams[i] == initialTeams[j]) relations[i,j] = relations[j,i] = DiplomaticRelation.Ally;
            }
        }
        /// <summary>Keep existing two start sites and choose additional separated, already generated settlement pads.</summary>
        private void AssignPlayerHomes()
        {
            if (settlements.Count < PlayerCount) throw new MapGenerationException("Map has too few reachable settlement sites for the selected players. Choose a larger or denser map.");
            homeSites[0] = 0; homeSites[1] = 1;
            for (int f = 2; f < PlayerCount; f++)
            {
                int best = -1; long bestDistance = -1;
                for (int i = 2; i < settlements.Count; i++)
                {
                    var site = settlements[i]; if (site.Owner >= 0) continue;
                    long nearest = long.MaxValue;
                    for (int previous = 0; previous < f; previous++) nearest = Math.Min(nearest, site.Position.DistanceSquared(settlements[homeSites[previous]].Position));
                    if (nearest > bestDistance) { bestDistance = nearest; best = i; }
                }
                if (best < 0) throw new MapGenerationException("No free starting site.");
                var selected = settlements[best]; selected.Owner = selected.HomeFaction = f; selected.Kind = SettlementKind.Fortress; selected.Fortress = true;
                settlements[best] = selected; localEconomies[best] = ClassicEconomy.Create(true, startingPopulation); homeSites[f] = best;
            }
        }
        /// <summary>Reference elimination script: a player without a town hall has 180 seconds to recover, or loses immediately without military units.</summary>
        private void EvaluateClassicVictory()
        {
            if (VictoryRule == ClassicVictoryRule.HomeCapture || Tick % TicksPerSecond != 0 || Result != MatchResult.Running) return;
            Array.Clear(hasTownHall, 0, PlayerCount); Array.Clear(militaryCounts, 0, PlayerCount);
            foreach (var site in settlements) if (ValidPlayer(site.Owner) && site.Kind != SettlementKind.Village) hasTownHall[site.Owner] = true;
            for (int i = 0; i < units.Count; i++) { var u = units[i]; if (u.Alive && !IsWildlife(u.ClassId) && ClassicCombat.CanAttack(u.ClassId)) militaryCounts[u.Faction]++; }
            for (int f = 0; f < PlayerCount; f++)
            {
                if (eliminated[f]) continue;
                if (hasTownHall[f]) { eliminationRemaining[f] = -1; continue; }
                if (eliminationRemaining[f] < 0) eliminationRemaining[f] = EliminationTimeoutSeconds;
                else eliminationRemaining[f]--;
                if (militaryCounts[f] == 0 || eliminationRemaining[f] == 0) { eliminated[f] = true; eliminationRemaining[f] = 0; }
            }
            if (eliminated[0]) { Result = MatchResult.PlayerDefeat; return; }
            bool hadRival = false, livingRival = false;
            for (int f = 1; f < PlayerCount; f++) if (Relation(0, f) != DiplomaticRelation.Ally) { hadRival = true; livingRival |= !eliminated[f]; }
            if (hadRival && !livingRival) { Result = MatchResult.PlayerVictory; return; }
            if (VictoryRule != ClassicVictoryRule.Elimination) EvaluateScoreVictory();
        }
    }
}
