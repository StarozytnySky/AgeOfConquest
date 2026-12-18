using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>A known map feasibility failure, not an arbitrary programming or resource exception.</summary>
    public sealed class MapGenerationException : InvalidOperationException
    {
        public MapGenerationException(string message) : base(message) { }
    }

    /// <summary>Validated immutable geography and fresh navigation, ready to be passed into Match.</summary>
    public sealed class GeneratedWorld
    {
        public ProceduralTerrain Terrain { get; }
        public WorldVegetation Vegetation { get; }
        public WorldRoads Roads { get; }
        public NavigationGrid Navigation { get; }
        public int RequestedSeed { get; }
        public int EffectiveSeed => Terrain.Seed;
        public MapValidationReport Validation { get; }
        public IReadOnlyList<MapValidationReport> Attempts { get; }
        internal GeneratedWorld(WorldRoads roads, NavigationGrid navigation, int requestedSeed,
            MapValidationReport validation, List<MapValidationReport> attempts)
        {
            Roads = roads; Terrain = roads.Terrain; Vegetation = roads.Vegetation; Navigation = navigation;
            RequestedSeed = requestedSeed; Validation = validation; Attempts = attempts.AsReadOnly();
        }
    }

    /// <summary>Deterministic bounded generation. Exact seeds remain the default; new matches may prefer fewer balance warnings.</summary>
    public static class WorldMapGeneration
    {
        public const int DefaultAttempts = 4;
        public const int MaximumAttempts = 8;

        /// <summary>Derive independent, deterministic layer seeds without consuming a shared random stream.</summary>
        internal static int LayerSeed(int seed,int layer)
        {
            unchecked
            {
                uint h=(uint)seed+(uint)layer*0x9E3779B9u;
                h=(h^(h>>16))*0x7FEB352Du;h=(h^(h>>15))*0x846CA68Bu;
                return (int)(h^(h>>16));
            }
        }

        /// <summary>Return the original seed on attempt zero and a reproducible distinct seed on each retry.</summary>
        public static int SeedForAttempt(int seed, int attempt)
        {
            if (attempt < 0 || attempt >= MaximumAttempts) throw new ArgumentOutOfRangeException(nameof(attempt));
            return unchecked(seed + attempt * (int)0x9E3779B9u);
        }

        /// <summary>Build a world and reject only known feasibility failures or failed hard invariants.
        /// Return every attempted report, including rejected seeds; configuration/programming errors propagate.</summary>
        public static bool TryGenerate(WorldLayout world, int seed, MapFamily family, ForestDensity forest,
            SettlementDensity density, int settlementCount, int maximumAttempts,
            out GeneratedWorld result, out IReadOnlyList<MapValidationReport> reports, bool preferBalanced = false, int players=2, bool plannedStarts=false, int decorationChancePercent=-1)
        {
            if (world == null) throw new ArgumentNullException(nameof(world));
            if (maximumAttempts < 1 || maximumAttempts > MaximumAttempts) throw new ArgumentOutOfRangeException(nameof(maximumAttempts));
            if (!Enum.IsDefined(typeof(MapFamily), family)) throw new ArgumentOutOfRangeException(nameof(family));
            if (!Enum.IsDefined(typeof(ForestDensity), forest)) throw new ArgumentOutOfRangeException(nameof(forest));
            if (decorationChancePercent < -1 || decorationChancePercent > 100) throw new ArgumentOutOfRangeException(nameof(decorationChancePercent));
            if (plannedStarts) WorldSettlements.SkirmishTargetCount(world,density,settlementCount,players);
            else WorldSettlements.TargetCount(world, density, settlementCount);
            return TryGenerateCore(world, seed, family, maximumAttempts,
                effective => new WorldRoads(new WorldVegetation(new ProceduralTerrain(world, effective, family, density, settlementCount, players, plannedStarts), forest, decorationChancePercent)),
                WorldMapValidator.Validate, out result, out reports, preferBalanced);
        }

        /// <summary>Execute the bounded retry policy; delegates permit deterministic fault injection in regression tests.</summary>
        internal static bool TryGenerateCore(WorldLayout world, int seed, MapFamily family, int maximumAttempts,
            Func<int, WorldRoads> build, Func<WorldRoads, NavigationGrid, MapValidationReport> validate,
            out GeneratedWorld result, out IReadOnlyList<MapValidationReport> reports, bool preferBalanced = false)
        {
            var attempts = new List<MapValidationReport>(maximumAttempts);
            reports = attempts.AsReadOnly(); result = null;
            WorldRoads bestRoads=null;
            NavigationGrid bestNavigation=null;
            MapValidationReport bestReport=null;
            int bestScore=int.MaxValue;
            for (int attempt = 0; attempt < maximumAttempts; attempt++)
            {
                int effective = SeedForAttempt(seed, attempt);
                try
                {
                    var roads = build(effective);
                    var navigation = roads.CreateNavigation();
                    MapValidationReport report = validate(roads, navigation);
                    attempts.Add(report);
                    if (!report.IsPlayable) continue;
                    int score=report.BalanceWarningCount;
                    if (roads.Terrain.Settlements.PlannedStarts)
                        score+=100*Math.Max(0,report.RequestedSettlements-report.ActualSettlements);
                    if (!preferBalanced || score==0)
                    {
                        result = new GeneratedWorld(roads,navigation,seed,report,attempts);
                        return true;
                    }
                    if (score<bestScore)
                    {
                        bestScore=score; bestRoads=roads; bestNavigation=navigation; bestReport=report;
                    }
                }
                catch (MapGenerationException ex)
                {
                    var report = new MapValidationReport(world, effective, family);
                    report.Add("generation_feasibility", ex.Message);
                    attempts.Add(report);
                }
            }
            if (bestReport==null) return false;
            result=new GeneratedWorld(bestRoads,bestNavigation,seed,bestReport,attempts);
            return true;
        }
    }
}
