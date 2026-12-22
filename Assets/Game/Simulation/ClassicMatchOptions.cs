using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public enum ClassicVictoryRule { HomeCapture, Elimination, ScoreLimit, TimeLimitMilitary, TimeLimitScore }

    /// <summary>Three reference difficulties plus the project-specific Expert preset.</summary>
    public enum ClassicAiDifficulty { Easy, Normal, Hard, Expert }

    /// <summary>Separate economy, strategy, recruitment and squad scheduling parameters.</summary>
    public readonly struct ClassicAiProfile
    {
        public readonly int EconomyMilliseconds, StrategyMilliseconds, RecruitMilliseconds, SquadMilliseconds;
        public readonly int MaxMilitary, MaxMilitaryEvaluation, MaxAttentionPoints, DruidsPerHundred;
        public readonly bool UpgradeBarracks, UseItems;
        private ClassicAiProfile(int economy,int strategy,int recruit,int squad,int military,int evaluation,int attention,int druids,bool upgrade,bool items)
        {
            EconomyMilliseconds = economy; StrategyMilliseconds = strategy; RecruitMilliseconds = recruit; SquadMilliseconds = squad;
            MaxMilitary = military; MaxMilitaryEvaluation = evaluation; MaxAttentionPoints = attention; DruidsPerHundred = druids;
            UpgradeBarracks = upgrade; UseItems = items;
        }
        /// <summary>Get the profile without inventing combat bonuses or resource multipliers.</summary>
        public static ClassicAiProfile For(ClassicAiDifficulty difficulty) => difficulty switch
        {
            ClassicAiDifficulty.Easy => new ClassicAiProfile(5000,2000,10000,5000,100,20000,1,0,false,false),
            ClassicAiDifficulty.Normal => new ClassicAiProfile(3000,1500,5000,1000,-1,-1,3,10,true,false),
            ClassicAiDifficulty.Hard => new ClassicAiProfile(2000,1000,2000,1000,-1,-1,10,20,true,true),
            ClassicAiDifficulty.Expert => new ClassicAiProfile(1500,800,1500,800,-1,-1,12,25,true,true),
            _ => throw new ArgumentOutOfRangeException(nameof(difficulty))
        };
        /// <summary>Determine the recruitment cadence in simulation ticks.</summary>
        public int PlannerIntervalTicks => RecruitMilliseconds * Match.TicksPerSecond / 1000;
    }

    /// <summary>Immutable local skirmish configuration; player identity is independent of civilization.</summary>
    public sealed class ClassicMatchOptions
    {
        private readonly Civilization[] nations;
        private readonly int[] teams;
        private readonly ClassicAiDifficulty[] difficulties;
        private readonly ClassicCaveDefinition[] caves;
        private readonly bool[] helpSacrificePlayers;
        private readonly Position[] teutonCamps;
        public int TeutonCampCount => teutonCamps.Length;
        /// <summary>Read an authored Teuton tent location.</summary>
        public Position TeutonCampAt(int index) => teutonCamps[index];
        public int CaveCount => caves.Length;
        /// <summary>Read an immutable authored cave endpoint.</summary>
        public ClassicCaveDefinition CaveAt(int index) => caves[index];
        /// <summary>Check the explicit per-player scenario research grant.</summary>
        internal bool ScenarioHelpSacrificeAt(int index) => helpSacrificePlayers[index];
        public bool GenerateTeutonCamps { get; }
        public bool DisableWildlife { get; }
        public bool DisableRuins { get; }
        public bool DisableStonehenge { get; }
        public bool SharedSupport { get; }
        public bool SharedVision { get; }
        public bool SharedControl { get; }
        public bool ScenarioCargoBoats { get; }
        public int VictoryLimit { get; }
        public int PlayerCount => nations.Length;
        public bool ExtendedRoster => PlayerCount>Match.MaximumPlayers;
        public ClassicVictoryRule VictoryRule { get; }
        public bool EnableInfrastructure { get; }
        /// <summary>Validate and copy all match options, including optional authored caves and research grants.</summary>
        public ClassicMatchOptions(IReadOnlyList<Civilization> nations, ClassicVictoryRule victoryRule = ClassicVictoryRule.Elimination, bool enableInfrastructure = true, IReadOnlyList<int> teams = null, bool sharedSupport = false, int victoryLimit = 0, bool sharedVision = false, bool scenarioCargoBoats = false, bool sharedControl = false, IReadOnlyList<ClassicCaveDefinition> caves = null, IReadOnlyList<int> helpSacrificePlayers = null, IReadOnlyList<Position> teutonCamps = null, bool generateTeutonCamps = false, bool disableWildlife = false, bool disableRuins = false, bool disableStonehenge = false, IReadOnlyList<ClassicAiDifficulty> difficulties = null, bool experimentalExtendedRoster = false)
        {
            int rosterLimit=experimentalExtendedRoster?Match.RosterCapacity:Match.MaximumPlayers;
            if (nations == null || nations.Count < 2 || nations.Count > rosterLimit) throw new ArgumentOutOfRangeException(nameof(nations));
            if ((uint)victoryRule > (uint)ClassicVictoryRule.TimeLimitScore) throw new ArgumentOutOfRangeException(nameof(victoryRule));
            if (victoryLimit < 0 || victoryLimit > 1000000) throw new ArgumentOutOfRangeException(nameof(victoryLimit));
            VictoryLimit = victoryLimit == 0 ? (victoryRule == ClassicVictoryRule.ScoreLimit ? 5000 : 1800) : victoryLimit;
            SharedVision = sharedVision; ScenarioCargoBoats = scenarioCargoBoats; SharedControl = sharedControl;
            if (teams != null && teams.Count != nations.Count) throw new ArgumentException("Each player requires a team.", nameof(teams));
            this.nations = new Civilization[nations.Count]; this.teams = new int[nations.Count];
            if (difficulties != null && difficulties.Count != nations.Count) throw new ArgumentException("Each participant requires a difficulty entry.",nameof(difficulties));
            this.difficulties = new ClassicAiDifficulty[nations.Count];
            for (int i = 0; i < nations.Count; i++)
            {
                if (nations[i] != Civilization.Gaul && nations[i] != Civilization.Roman) throw new ArgumentException("Unsupported playable nation.", nameof(nations));
                this.nations[i] = nations[i];
                int team = teams == null ? i : teams[i];
                if ((uint)team >= rosterLimit) throw new ArgumentOutOfRangeException(nameof(teams));
                this.teams[i] = team;
                var difficulty = difficulties == null ? ClassicAiDifficulty.Normal : difficulties[i];
                ClassicAiProfile.For(difficulty);
                this.difficulties[i] = difficulty;
            }
            this.caves = new ClassicCaveDefinition[caves?.Count ?? 0];
            var cavePositions = new HashSet<Position>();
            for (int i = 0; i < this.caves.Length; i++)
            {
                ClassicCaveDefinition cave = caves[i];
                if ((uint)cave.Destination >= this.caves.Length || cave.Destination == i ||
                    (uint)cave.Facing > (uint)ClassicCaveFacing.SouthEast || !cavePositions.Add(cave.Position))
                    throw new ArgumentException("Caves require distinct positions, supported facing and a different linked endpoint.", nameof(caves));
                this.caves[i] = cave;
            }
            this.helpSacrificePlayers = new bool[nations.Count];
            if (helpSacrificePlayers != null) foreach (int player in helpSacrificePlayers)
            {
                if ((uint)player >= nations.Count || !enableInfrastructure) throw new ArgumentException("Help Sacrifice requires a valid player and infrastructure.", nameof(helpSacrificePlayers));
                this.helpSacrificePlayers[player] = true;
            }
            if ((teutonCamps?.Count ?? 0) > 32 || !enableInfrastructure && (teutonCamps?.Count ?? 0) != 0)
                throw new ArgumentException("Teuton tents require infrastructure and at most 32 authored sites.", nameof(teutonCamps));
            this.teutonCamps = new Position[teutonCamps?.Count ?? 0];
            var campPositions = new HashSet<Position>();
            for (int i = 0; i < this.teutonCamps.Length; i++)
            {
                Position point = teutonCamps[i];
                if (!campPositions.Add(point) || cavePositions.Contains(point))
                    throw new ArgumentException("Teuton tents require distinct locations.", nameof(teutonCamps));
                this.teutonCamps[i] = point;
            }
            if (generateTeutonCamps && (!enableInfrastructure || this.teutonCamps.Length != 0))
                throw new ArgumentException("Generated tents require infrastructure and cannot be combined with authored tents.", nameof(generateTeutonCamps));
            GenerateTeutonCamps = generateTeutonCamps; DisableWildlife = disableWildlife; DisableRuins = disableRuins; DisableStonehenge = disableStonehenge;
            VictoryRule = victoryRule; EnableInfrastructure = enableInfrastructure; SharedSupport = sharedSupport;
        }
        public Civilization NationAt(int index) => nations[index];
        public int TeamAt(int index) => teams[index];
        public ClassicAiDifficulty DifficultyAt(int index) => difficulties[index];
    }

    public sealed partial class Match
    {
        // Live Classic sessions remain capped until large-roster AI, fog and performance acceptance.
        public const int MaximumPlayers = 8;
        public const int RosterCapacity = 32;
        public const int EliminationTimeoutSeconds = 180;
        private Civilization[] nations;
        private ClassicAiDifficulty[] aiDifficulties;
        public ClassicAiDifficulty AiDifficultyAt(int player) => ValidPlayer(player) ? aiDifficulties[player] : throw new ArgumentOutOfRangeException(nameof(player));
        private int[] initialTeams;
        public bool SharedSupport { get; private set; }
        public bool SharedVision { get; private set; }
        public bool SharedControl { get; private set; }
        public int VictoryLimit { get; private set; }
        public int TeamOf(int player) => ValidPlayer(player) ? initialTeams[player] : -1;
        /// <summary>Share food only from active allies who grant support.</summary>
        public int SupplyMask(int player)
        {
            if (!ValidPlayer(player)) return 0;
            int mask = 1 << player;
            for (int i = 0; i < PlayerCount; i++)
                if (HasDiplomaticGrant(i,player,DiplomaticPolicy.Support)) mask |= 1 << i;
            return mask;
        }
        private int[] homeSites, eliminationRemaining, militaryCounts;
        private bool[] eliminated, hasTownHall, everOwnedTownHall;
        public int PlayerCount => nations.Length;
        public ClassicVictoryRule VictoryRule { get; private set; }
        public int TotalLivingCount { get { int total = 0; foreach (int count in living) total += count; return total; } }
        private bool ValidPlayer(int player) => (uint)player < PlayerCount;
        public int HomeSettlement(int player)
        {
            if (!ValidPlayer(player)) return -1;
            int home=homeSites[player];
            if (NativePlan?.IsLocalCompatibility!=true || home>=0 && settlements[home].Owner==player) return home;
            Position start=NativePlan.TryGetSourceStart(player,out var sourceStart) ? sourceStart : default;
            int best=-1;
            long distance=long.MaxValue;
            for (int i=0;i<settlements.Count;i++)
            {
                if (settlements[i].Owner!=player || !IsTownHall(settlements[i].Kind)) continue;
                long candidate=start.DistanceSquared(settlements[i].Position);
                if (candidate<distance) { best=i; distance=candidate; }
            }
            return best;
        }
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
            aiDifficulties = new ClassicAiDifficulty[PlayerCount];
            VictoryRule = options?.VictoryRule ?? ClassicVictoryRule.HomeCapture;
            SharedControl = options?.SharedControl ?? false; SharedSupport = options?.SharedSupport ?? false; SharedVision = options?.SharedVision ?? false; VictoryLimit = options?.VictoryLimit ?? 0; initialTeams = new int[PlayerCount];
            homeSites = new int[PlayerCount]; eliminationRemaining = new int[PlayerCount]; eliminated = new bool[PlayerCount];
            hasTownHall = new bool[PlayerCount]; everOwnedTownHall = new bool[PlayerCount]; militaryCounts = new int[PlayerCount];
            aiScouts = new int[PlayerCount]; aiDefenseTargets = new int[PlayerCount]; relations = new DiplomaticRelation[PlayerCount, PlayerCount];
            Array.Fill(homeSites, -1); Array.Fill(eliminationRemaining, -1); Array.Fill(aiScouts, -1); Array.Fill(aiDefenseTargets, -1);
            for (int i = 0; i < PlayerCount; i++)
            {
                nations[i] = options?.NationAt(i) ?? ClassicUnitCatalog.NationForFaction(i);
                aiDifficulties[i] = options?.DifficultyAt(i) ?? ClassicAiDifficulty.Normal;
                initialTeams[i] = options?.TeamAt(i) ?? i;
                for (int j = 0; j <= i; j++) if (initialTeams[i] == initialTeams[j]) relations[i,j] = relations[j,i] = DiplomaticRelation.Ally;
            }
            InitializeDiplomaticPolicies();
        }
        /// <summary>Keep existing two start sites and choose additional separated, already generated settlement pads.</summary>
        private void AssignPlayerHomes()
        {
            if (settlements.Count < PlayerCount) throw new MapGenerationException("Map has too few reachable settlement sites for the selected players. Choose a larger or denser map.");
            // Planned maps already own one fortress per participant; legacy worlds retain promotion.
            for (int i=0;i<settlements.Count;i++)
            {
                int faction=settlements[i].HomeFaction;
                if (ValidPlayer(faction) && settlements[i].Owner==faction && IsTownHall(settlements[i].Kind))
                {
                    if (homeSites[faction]>=0) throw new MapGenerationException("Duplicate planned starting fortress.");
                    homeSites[faction]=i;
                }
            }
            for (int f = 0; f < PlayerCount; f++)
            {
                if (homeSites[f]>=0) continue;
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
            AssignStartingVillages();
        }

        /// <summary>Give each starting city one nearby village for basic food supply.</summary>
        private void AssignStartingVillages()
        {
            for (int f = 0; f < PlayerCount; f++)
            {
                int home = homeSites[f];
                if (home < 0) continue;
                int bestVillage = -1;
                long bestDist = long.MaxValue;
                for (int i = 0; i < settlements.Count; i++)
                {
                    var site = settlements[i];
                    if (site.Owner >= 0 || site.Kind != SettlementKind.Village) continue;
                    long dist = settlements[home].Position.DistanceSquared(site.Position);
                    if (dist < bestDist && dist < 25000L * 25000L) // reasonable range
                    {
                        bestDist = dist;
                        bestVillage = i;
                    }
                }
                if (bestVillage >= 0)
                {
                    var village = settlements[bestVillage];
                    village.Owner = village.HomeFaction = f;
                    settlements[bestVillage] = village;
                    if (localEconomies.Count > bestVillage)
                        localEconomies[bestVillage] = ClassicEconomy.Create(false, startingPopulation);
                }
            }
        }
        /// <summary>Reference elimination script: a player without a town hall has 180 seconds to recover, or loses immediately without military units.</summary>
        private void EvaluateClassicVictory()
        {
            if (VictoryRule == ClassicVictoryRule.HomeCapture || Tick % TicksPerSecond != 0 || Result != MatchResult.Running) return;
            Array.Clear(hasTownHall, 0, PlayerCount); Array.Clear(militaryCounts, 0, PlayerCount);
            foreach (var site in settlements) if (ValidPlayer(site.Owner) && IsTownHall(site.Kind)) hasTownHall[site.Owner] = true;
            for (int i = 0; i < units.Count; i++) { var u = units[i]; if (u.Alive && !IsWildlife(u.ClassId) && ClassicCombat.CanAttack(u.ClassId)) militaryCounts[u.Faction]++; }
            for (int f = 0; f < PlayerCount; f++)
            {
                if (eliminated[f]) continue;
                if (hasTownHall[f]) { everOwnedTownHall[f]=true; eliminationRemaining[f] = -1; continue; }
                if (NativePlan?.IsLocalCompatibility==true && NativePlan.CompatibilityHomeId(f)<0 && !everOwnedTownHall[f])
                {
                    if (militaryCounts[f]==0) { eliminated[f]=true; eliminationRemaining[f]=0; }
                    continue;
                }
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
