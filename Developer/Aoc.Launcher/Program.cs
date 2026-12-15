using System.Diagnostics;
using System.Globalization;
using System.Xml.Linq;
using System.Text.Json;
using System.Security.Cryptography;
using Aoc.Simulation;

namespace Aoc.Launcher;

/// <summary>Starts the real Unity project or executes its shared managed simulation.</summary>
internal static class Program
{
    /// <summary>Dispatch a development command and report actionable failures.</summary>
    private static int Main(string[] args)
    {
        try
        {
            string mode = args.Length == 0 ? "play-menu" : args[0].ToLowerInvariant();
            return mode switch
            {
                "simulate" when args.Length <= 2 => Simulate(ReadNumber(args, 1, 600, 1, 100000)),
                "benchmark" or "benchmark-nav" or "benchmark-formation" or "benchmark-roads" when args.Length <= 3 => Benchmark(ReadNumber(args, 1, 5000, 2, Match.MaximumBenchmarkUnits),
                    ReadNumber(args, 2, 120, 1, 100000), mode != "benchmark", mode == "benchmark-formation" || mode == "benchmark-roads"),
                "benchmark-classic" when args.Length <= 8 => BenchmarkClassic(
                    ReadNumber(args, 1, 20000, 18, Match.MaximumBenchmarkUnits),
                    ReadNumber(args, 2, 1200, 1, 1000000),
                    args.Length > 3 ? args[3] : "TestResults/classic-performance.json",
                    args.Length > 4 ? args[4] : "gameplay", ReadNumber(args, 5, 40, 0, 1000), ReadNumber(args, 6, 2, 2, 8), args.Length > 7 ? args[7] : "distributed"),
                "validate-maps" when args.Length <= 5 => ValidateMaps(ReadNumber(args, 1, 3, 1, 128),
                    ReadSeed(args, 2, 1729), args.Length > 3 ? args[3] : "TestResults/map-validation.json",
                    ReadForest(args, 4, ForestDensity.Dense)),
                "validate-map" when args.Length <= 6 => ValidateMap(args),
                "unity-tests" when args.Length <= 2 => RunUnityTests(FindProjectRoot(), args.Length == 2 ? args[1] : "TestResults"),
                "play-menu" or "play" or "editor" or "build" or "player" when args.Length <= 1
                    => RunUnityCommand(mode, FindProjectRoot()),
                "help" or "--help" or "-h" => Help(),
                _ => throw new ArgumentException("Unknown command or arguments. Use help to list the supported commands.")
            };
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine("Age of Conquest: " + exception.Message);
            return 1;
        }
    }

    /// <summary>Print the supported launcher modes.</summary>
    private static int Help()
    {
        Console.WriteLine("play-menu | play | editor | build | player | unity-tests [results directory] | simulate [ticks] | benchmark [even units] [ticks] | benchmark-nav [even units] [ticks] | benchmark-formation [even units] [ticks] | benchmark-roads [even units] [ticks]");
        Console.WriteLine("benchmark-classic [even units] [ticks] [JSON path] [gameplay|fixed|profile] [warmup ticks] [players] [distributed|battle|orders|economy]");
        Console.WriteLine("benchmark-roads is a compatibility alias for benchmark-formation (uniform speed).");
        Console.WriteLine("validate-maps [seeds per family/size] [first seed] [JSON path] [forest: None|Sparse|Normal|Dense]");
        Console.WriteLine("validate-map [family] [scale] [seed] [attempts] [JSON path]");
        Console.WriteLine("Set UNITY_EDITOR_PATH to the full editor executable path for a custom Unity installation.");
        return 0;
    }

    /// <summary>Measure the generated Classic world with normal AI, fog, combat and economy enabled.</summary>
    private static int BenchmarkClassic(int count, int ticks, string path, string mode, int warmupTicks, int players, string workload)
    {
        if (mode != "gameplay" && mode != "fixed" && mode != "profile") throw new ArgumentException("Unknown benchmark mode.");
        bool fixedPopulation = mode == "fixed";
        if (count % players != 0 || count < players * Match.StartingUnitsPerFaction)
            throw new ArgumentException("Unit count must be divisible by the number of players and cover starting armies.");
        if (workload != "distributed" && workload != "battle" && workload != "orders" && workload != "economy")
            throw new ArgumentException("Unknown workload.");
        // Match's null options disable infrastructure, so the former two-player fixture did not exercise it.
        var options = new ClassicMatchOptions(
            Enumerable.Range(0, players).Select(i => i % 2 == 0 ? Civilization.Gaul : Civilization.Roman).ToArray(),
            victoryRule: players == 2 ? ClassicVictoryRule.HomeCapture : ClassicVictoryRule.Elimination,
            enableInfrastructure: true);
        var setup = Stopwatch.StartNew();
        var terrain = new ProceduralTerrain(WorldLayout.FromScale(8), 1729, MapFamily.Continent, SettlementDensity.Normal);
        var roads = new WorldRoads(new WorldVegetation(terrain, ForestDensity.Dense));
        var navigation = roads.CreateClassicNavigation();
        if (warmupTicks > 0)
        {
            int multiple = players % 2 == 0 ? players : 2 * players;
            int warmupCount = Math.Min(count, 1000);
            warmupCount -= warmupCount % multiple;
            using var warmup = Match.CreateWorldStress(warmupCount, terrain, roads.CreateClassicNavigation(), classicRoster: true, matchOptions: options);
            for (int i = 0; i < warmupTicks && warmup.Result == MatchResult.Running; i++) warmup.Step();
        }
        using var match = Match.CreateWorldStress(count, terrain, navigation, classicRoster: true, matchOptions: options);
        setup.Stop();
        int Population(int[]? byFaction = null)
        {
            if (byFaction != null) Array.Clear(byFaction);
            int active = 0;
            for (int i = 0; i < match.UnitCount; i++)
            {
                var unit = match.UnitAt(i);
                if (!unit.OnField) continue;
                active++;
                if (byFaction != null && (uint)unit.Faction < (uint)byFaction.Length)
                    byFaction[unit.Faction]++;
            }
            return active;
        }
        int initial = Population();
        int moveRequests = 0;
        int recruitRequests = 0;
        var battleCenter = new Position(0, 0);
        if (workload == "battle" && !navigation.TryFindPlacement(battleCenter, 0, out battleCenter))
            throw new InvalidOperationException("No walkable battle center.");
        // Direct orders are deliberately issued outside the measured tick loop.
        for (int i = 0; i < match.UnitCount; i++)
        {
            var unit = match.UnitAt(i);
            if (!unit.OnField) continue;
            var target = workload == "battle" ? battleCenter : match.World.Clamp(new Position(-unit.Position.X, unit.Position.Z));
            if (workload == "economy") continue;
            if (navigation.IsWalkable(target)) { match.QueueMove(unit.Faction, unit.Id, target); moveRequests++; }
        }
        var templates = Enumerable.Range(0, players).Select(_ => new List<UnitState>()).ToArray();
        for (int i = 0; i < match.UnitCount; i++)
        {
            var unit = match.UnitAt(i);
            if (unit.OnField && unit.Faction >= 0 && unit.Faction < templates.Length) templates[unit.Faction].Add(unit);
        }
        var cursors = new int[templates.Length];
        var activeByFaction = new int[templates.Length];
        int replacements = 0, replacementFailures = 0, rawMinimum = initial, overBudget = 0;
        double refillMs = 0;
        var phaseTotals = new Dictionary<string, double>();
        long phaseStart = 0;
        Action<string>? observer = mode == "profile" ? phase =>
        {
            long now = Stopwatch.GetTimestamp();
            if (phase != "start")
                phaseTotals[phase] = phaseTotals.GetValueOrDefault(phase) + Stopwatch.GetElapsedTime(phaseStart, now).TotalMilliseconds;
            phaseStart = now;
        } : null;
        var times = new double[ticks];
        var spikes = new List<object>(32);
        var memorySamples = new List<object>();
        int populationDecrease = 0, populationIncrease = 0, previousActive = initial;
        int previousGc0 = GC.CollectionCount(0), previousGc1 = GC.CollectionCount(1), previousGc2 = GC.CollectionCount(2);
        var timer = new Stopwatch();
        int samples = 0, minimum = initial, peak = initial;
        var wall = Stopwatch.StartNew();
        long allocated = GC.GetTotalAllocatedBytes(true);
        long memoryStart = GC.GetTotalMemory(false);
        int gen0 = GC.CollectionCount(0), gen1 = GC.CollectionCount(1), gen2 = GC.CollectionCount(2);
        while (samples < ticks && match.Result == MatchResult.Running)
        {
            timer.Restart();
            if (workload == "orders" && samples % 20 == 0)
            {
                for (int i = 0; i < match.UnitCount; i++)
                {
                    var unit = match.UnitAt(i);
                    if (!unit.OnField) continue;
                    var target = match.World.Clamp(new Position(-unit.Position.X, -unit.Position.Z));
                    if (navigation.IsWalkable(target)) { match.QueueMove(unit.Faction, unit.Id, target); moveRequests++; }
                }
            }
            if (workload == "economy" && samples % 20 == 0)
                for (int f = 0; f < players; f++) { match.QueueRecruit(f, UnitKind.Infantry); recruitRequests++; }
            match.Step(observer);
            int active = Population(fixedPopulation ? activeByFaction : null);
            rawMinimum = Math.Min(rawMinimum, active);
            populationDecrease += Math.Max(0, previousActive - active);
            populationIncrease += Math.Max(0, active - previousActive);
            if (fixedPopulation && match.Result == MatchResult.Running)
            {
                long refillStart = Stopwatch.GetTimestamp();
                for (int faction = 0; faction < templates.Length; faction++)
                {
                    int deficit = templates[faction].Count - activeByFaction[faction];
                    for (int j = 0; j < deficit; j++)
                    {
                        var template = templates[faction][cursors[faction]++ % templates[faction].Count];
                        if (match.TryRestoreStressUnit(template)) replacements++;
                        else replacementFailures++;
                    }
                }
                active = Population();
                refillMs += Stopwatch.GetElapsedTime(refillStart).TotalMilliseconds;
            }
            timer.Stop();
            times[samples++] = timer.Elapsed.TotalMilliseconds;
            int currentGc0 = GC.CollectionCount(0), currentGc1 = GC.CollectionCount(1), currentGc2 = GC.CollectionCount(2);
            if (timer.Elapsed.TotalMilliseconds > 1000.0 / Match.TicksPerSecond)
            {
                overBudget++;
                if (spikes.Count < 32)
                    spikes.Add(new { Tick = match.Tick, Ms = timer.Elapsed.TotalMilliseconds, Active = active,
                        Gen0 = currentGc0 - previousGc0, Gen1 = currentGc1 - previousGc1, Gen2 = currentGc2 - previousGc2 });
            }
            previousGc0 = currentGc0; previousGc1 = currentGc1; previousGc2 = currentGc2;
            previousActive = active;
            // Sample the same precise process-wide allocation counter as the baseline and final total.
            // Approximate readings can include allocation-context estimates and exceed the precise total.
            // Sampling stays outside the timed tick, just like the other memory diagnostics.
            if (samples == 1 || samples % 200 == 0 || samples == ticks)
                memorySamples.Add(new { Tick = match.Tick, Active = active, ManagedBytes = GC.GetTotalMemory(false),
                    AllocatedBytes = GC.GetTotalAllocatedBytes(true) - allocated });
            minimum = Math.Min(minimum, active);
            peak = Math.Max(peak, active);
        }
        wall.Stop();
        long allocationDelta = GC.GetTotalAllocatedBytes(true) - allocated;
        long memoryEnd = GC.GetTotalMemory(false);
        Array.Sort(times, 0, samples);
        double Percentile(double q) => samples == 0 ? 0 : times[(int)Math.Ceiling(samples * q) - 1];
        double sum = 0;
        for (int i = 0; i < samples; i++) sum += times[i];
        double p95 = Percentile(.95), p99 = Percentile(.99);
        bool sustained = samples == ticks && initial >= count && minimum >= count && replacementFailures == 0;
        bool tickBudget = samples == ticks && p99 <= 1000.0 / Match.TicksPerSecond;
        bool completed = samples == ticks;
        bool passed = completed && initial >= count && tickBudget && (!fixedPopulation || sustained);
        WriteValidationJson(path, new
        {
            SchemaVersion = 2,
            GameVersion = File.ReadAllText(Path.Combine(FindProjectRoot(), "VERSION")).Trim(),
            Mode = mode, WarmupTicks = warmupTicks, Passed = passed, Completed = completed,
            RawMinimumActive = rawMinimum, Replacements = replacements, ReplacementFailures = replacementFailures,
            RefillMs = refillMs, OverBudgetTicks = overBudget, PhaseTotalsMs = phaseTotals,
            Workload = workload, Players = players, Seed = 1729, RecruitRequests = recruitRequests,
            PopulationNetDecrease = populationDecrease, PopulationNetIncrease = populationIncrease,
            SpikeSamples = spikes, MemorySamples = memorySamples,
            FinalFactionPopulation = Enumerable.Range(0, players).Select(match.LivingCount).ToArray(),
            Runtime = Environment.Version.ToString(), OS = Environment.OSVersion.ToString(),
            LogicalProcessors = Environment.ProcessorCount,
            RequestedUnits = count, InitialActive = initial, MinimumActive = minimum, PeakActive = peak, MoveRequests = moveRequests,
            FinalActive = Population(), RequestedTicks = ticks, ExecutedTicks = samples,
            WallMs = wall.Elapsed.TotalMilliseconds, SimulatedSeconds = (double)samples / Match.TicksPerSecond,
            SetupMs = setup.Elapsed.TotalMilliseconds, MeanMs = samples == 0 ? 0 : sum / samples,
            P95Ms = p95, P99Ms = p99, MaxMs = samples == 0 ? 0 : times[samples - 1],
            AllocatedBytes = allocationDelta, ManagedMemoryStart = memoryStart, ManagedMemoryEnd = memoryEnd,
            Gen0 = GC.CollectionCount(0) - gen0, Gen1 = GC.CollectionCount(1) - gen1, Gen2 = GC.CollectionCount(2) - gen2,
            SustainedPopulation = sustained, TickBudget = tickBudget, MatchResult = match.Result.ToString(),
            InfrastructureEnabled = match.InfrastructureEnabled, FogEnabled = match.Fog != null,
            ObservableStateSha256 = ObservableStateHash(match),
            RenderingMeasured = false, MultiplayerMeasured = false
        });
        Console.WriteLine($"Mode={mode}; completed={completed}; initial={initial}; minimum={minimum}; raw minimum={rawMinimum}; P99={p99:F2}ms; over budget={overBudget}; replacements={replacements}; replacement failures={replacementFailures}; passed={passed}");
        return passed ? 0 : 1;
    }

    /// <summary>Hash a stable projection of public simulation state after timing, not a complete save or replay hash.</summary>
    private static string ObservableStateHash(Match match)
    {
        var snapshot = new
        {
            match.Tick, match.Result, match.ActiveGlobalRitual, match.GlobalRitualRemaining,
            Units = Enumerable.Range(0, match.UnitCount).Select(match.UnitAt).OrderBy(unit => unit.Id).ToArray(),
            Settlements = Enumerable.Range(0, match.SettlementCount).Select(match.SettlementAt).OrderBy(site => site.Id)
                .Select(site => new { Site = site, Economy = match.SettlementEconomyAt(site.Id) }).ToArray(),
            Stocks = Enumerable.Range(0, match.PlayerCount).Select(match.GetStock).ToArray(),
            Living = Enumerable.Range(0, match.PlayerCount).Select(match.LivingCount).ToArray()
        };
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(snapshot, new JsonSerializerOptions { IncludeFields = true });
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    /// <summary>Parse a bounded positive integer or use the supplied default.</summary>
    private static int ReadNumber(string[] args, int index, int fallback, int minimum, int maximum)
    {
        if (index >= args.Length)
            return fallback;
        if (!int.TryParse(args[index], NumberStyles.None, CultureInfo.InvariantCulture, out int result) ||
            result < minimum || result > maximum)
            throw new ArgumentException($"Argument {index} must be an integer from {minimum} to {maximum}.");
        return result;
    }

    /// <summary>Parse the complete signed seed domain, including the two integer extremes.</summary>
    private static int ReadSeed(string[] args, int index, int fallback)
    {
        if (index >= args.Length) return fallback;
        if (!int.TryParse(args[index], NumberStyles.Integer, CultureInfo.InvariantCulture, out int seed))
            throw new ArgumentException($"Argument {index} must be a signed 32-bit seed.");
        return seed;
    }

    /// <summary>Parse only defined forest density values.</summary>
    private static ForestDensity ReadForest(string[] args, int index, ForestDensity fallback)
    {
        if (index >= args.Length) return fallback;
        if (!Enum.TryParse(args[index], true, out ForestDensity forest) || !Enum.IsDefined(forest))
            throw new ArgumentException("Unknown forest density.");
        return forest;
    }

    /// <summary>Validate the selected map with the same bounded generation policy used by gameplay.</summary>
    private static int ValidateMap(string[] args)
    {
        MapFamily family = MapFamily.Continent;
        if (args.Length > 1 && (!Enum.TryParse(args[1], true, out family) || !Enum.IsDefined(family)))
            throw new ArgumentException("Unknown map family.");
        int scale = ReadNumber(args, 2, 1, 1, 8), seed = ReadSeed(args, 3, 1729);
        int attempts = ReadNumber(args, 4, WorldMapGeneration.DefaultAttempts, 1, WorldMapGeneration.MaximumAttempts);
        string path = args.Length > 5 ? args[5] : "TestResults/map-validation-single.json";
        var world = WorldLayout.FromScale(scale);
        long start = Stopwatch.GetTimestamp();
        bool success = WorldMapGeneration.TryGenerate(world, seed, family, ForestDensity.Normal, SettlementDensity.Normal, 0,
            attempts, out var generated, out var reports);
        WriteValidationJson(path, new { ValidatorVersion = WorldMapValidator.Version, TerrainVersion = ProceduralTerrain.GeneratorVersion,
            VegetationVersion = WorldVegetation.GeneratorVersion, SettlementVersion = WorldSettlements.GeneratorVersion,
            RoadsVersion = WorldRoads.GeneratorVersion, RequestedSeed = seed, Scale = scale, Family = family.ToString(),
            Playable = success, EffectiveSeed = generated?.EffectiveSeed, ElapsedMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds, Attempts = reports });
        Console.WriteLine($"{family} / x{scale} / requested {seed}: {(success ? $"accepted {generated!.EffectiveSeed}" : "rejected")} ({reports.Count} attempts)");
        return success ? 0 : 1;
    }

    /// <summary>Audit exact seeds without fallback so rejected maps cannot be hidden by a successful retry.</summary>
    private static int ValidateMaps(int seedsPerCombination, int firstSeed, string path, ForestDensity forest)
    {
        var cases = new List<object>();
        int rejected = 0, warned = 0;
        foreach (MapFamily family in Enum.GetValues<MapFamily>())
        foreach (int scale in new[] { 1, 2, 4, 8 })
        {
            var world = WorldLayout.FromScale(scale);
            int groupRejected = 0;
            for (int i = 0; i < seedsPerCombination; i++)
            {
                int seed = unchecked(firstSeed + i);
                long start = Stopwatch.GetTimestamp();
                bool success = WorldMapGeneration.TryGenerate(world, seed, family, forest, SettlementDensity.Dense, 0,
                    1, out _, out var reports);
                var report = reports[0];
                if (!success) { rejected++; groupRejected++; }
                if (report.WarningCount > 0) warned++;
                cases.Add(new { Scale = scale, Family = family.ToString(), Seed = seed,
                    ElapsedMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds, Report = report });
            }
            Console.WriteLine($"{family} / x{scale}: {seedsPerCombination - groupRejected}/{seedsPerCombination} playable");
        }
        WriteValidationJson(path, new { ValidatorVersion = WorldMapValidator.Version, TerrainVersion = ProceduralTerrain.GeneratorVersion,
            VegetationVersion = WorldVegetation.GeneratorVersion, SettlementVersion = WorldSettlements.GeneratorVersion,
            RoadsVersion = WorldRoads.GeneratorVersion, Forest = forest.ToString(), Settlements = SettlementDensity.Dense.ToString(),
            FirstSeed = firstSeed, SeedsPerCombination = seedsPerCombination, Total = cases.Count,
            Rejected = rejected, Warned = warned, Cases = cases });
        Console.WriteLine($"Map validation: {cases.Count - rejected}/{cases.Count} playable; {warned} with warnings.");
        return rejected == 0 ? 0 : 1;
    }

    /// <summary>Persist machine-readable diagnostics without touching game saves or generated geometry.</summary>
    private static void WriteValidationJson(string path, object report)
    {
        string full = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, JsonSerializer.Serialize(report, new JsonSerializerOptions
        {
            WriteIndented = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        }));
        Console.WriteLine("Diagnostic report: " + full);
    }

    /// <summary>Find the Unity root relative to the launcher output or current directory.</summary>
    private static string FindProjectRoot()
    {
        foreach (string start in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
        {
            for (DirectoryInfo? directory = new(start); directory != null; directory = directory.Parent)
            {
                if (File.Exists(Path.Combine(directory.FullName, "ProjectSettings", "ProjectVersion.txt")) &&
                    File.Exists(Path.Combine(directory.FullName, "Packages", "manifest.json")) &&
                    Directory.Exists(Path.Combine(directory.FullName, "Assets")))
                    return directory.FullName;
            }
        }
        throw new DirectoryNotFoundException("Unity project not found. Keep Developer inside the AgeOfConquest project.");
    }

    /// <summary>Resolve the exact project editor version or an explicit local override.</summary>
    private static string FindUnityEditor(string root)
    {
        string? configured = Environment.GetEnvironmentVariable("UNITY_EDITOR_PATH");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            string path = Path.GetFullPath(configured.Trim().Trim('"'));
            if (!File.Exists(path))
                throw new FileNotFoundException("UNITY_EDITOR_PATH does not point to an existing editor: " + path);
            return path;
        }

        const string prefix = "m_EditorVersion:";
        string? versionLine = File.ReadLines(Path.Combine(root, "ProjectSettings", "ProjectVersion.txt"))
            .FirstOrDefault(line => line.StartsWith(prefix, StringComparison.Ordinal));
        string? version = versionLine?[prefix.Length..].Trim();
        if (string.IsNullOrWhiteSpace(version) || version.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            version.Contains('/') || version.Contains('\\') || version == "." || version == "..")
            throw new InvalidDataException("ProjectVersion.txt does not contain a valid Unity editor version.");

        if (OperatingSystem.IsWindows())
        {
            foreach (string programFiles in new[] {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            }.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (string.IsNullOrEmpty(programFiles))
                    continue;
                string path = Path.Combine(programFiles, "Unity", "Hub", "Editor", version, "Editor", "Unity.exe");
                if (File.Exists(path))
                    return path;
            }
        }

        throw new FileNotFoundException(
            $"Unity {version} was not found. Install that version using Unity Hub, or set UNITY_EDITOR_PATH " +
            "in Rider's run configuration to the full path of a compatible editor executable.");
    }

    /// <summary>Run an external program without shell quoting or command interpolation.</summary>
    private static int RunProcess(string executable, string directory, IEnumerable<string> arguments)
    {
        var info = new ProcessStartInfo
        {
            FileName = executable,
            WorkingDirectory = directory,
            UseShellExecute = false
        };
        foreach (string argument in arguments)
            info.ArgumentList.Add(argument);

        using Process process = Process.Start(info) ?? throw new InvalidOperationException("Failed to start " + executable);
        process.WaitForExit();
        return process.ExitCode;
    }

    /// <summary>Open Unity, enter Play Mode, build a player or execute Unity's full test suite.</summary>
    private static int RunUnityCommand(string mode, string root)
    {
        string? acceptanceOutput = mode == "build" ? Environment.GetEnvironmentVariable("AOC_ACCEPTANCE_BUILD_OUTPUT") : null;
        string player = string.IsNullOrWhiteSpace(acceptanceOutput)
            ? Path.Combine(root, "Builds", "Windows", "AgeOfConquest.exe")
            : Path.Combine(Path.GetFullPath(acceptanceOutput), "AgeOfConquest.exe");
        if (mode == "player")
        {
            if (!OperatingSystem.IsWindows())
                throw new PlatformNotSupportedException("The generated player targets Windows x64.");
            if (!File.Exists(player))
                throw new FileNotFoundException("Windows player not found. Run the Build Windows player profile first.");
            return RunProcess(player, Path.GetDirectoryName(player)!, Array.Empty<string>());
        }

        if (mode == "build" && !OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("This development build profile targets a Windows host.");

        string unity = FindUnityEditor(root);
        string logs = Path.Combine(root, "Logs");
        Directory.CreateDirectory(logs);
        string log = Path.Combine(logs, "rider-" + mode + ".log");
        if (mode == "build") File.Delete(log);
        var arguments = new List<string> { "-projectPath", root, "-logFile", log };
        switch (mode)
        {
            case "play-menu":
                arguments.AddRange(new[] { "-executeMethod", "Aoc.Editor.FrontendSetup.PlayFromCommandLine" });
                break;
            case "play":
                arguments.AddRange(new[] { "-executeMethod", "Aoc.Editor.PrototypeSetup.PlayFromCommandLine" });
                break;
            case "build":
                arguments.AddRange(new[] { "-batchmode", "-quit", "-buildTarget", "Win64",
                    "-executeMethod", "Aoc.Editor.PrototypeSetup.BuildWindowsFromCommandLine" });
                break;
        }

        Console.WriteLine($"Unity: {unity}\nProject: {root}\nLog: {log}");
        Console.WriteLine("Close any Unity Editor instance using this project before launching this profile.");
        int exitCode = RunProcess(unity, root, arguments);
        if (exitCode != 0)
        {
            Console.Error.WriteLine($"Unity returned exit code {exitCode}. See {log}");
            return exitCode;
        }

        if (mode == "build")
        {
            if (!File.Exists(player) || !File.Exists(Path.Combine(Path.GetDirectoryName(player)!, "aoc-build.json")))
                throw new IOException("Unity did not produce the expected player and manifest. See " + log);
            Console.WriteLine("Windows player: " + player);
        }
        return 0;
    }

    /// <summary>Run EditMode and PlayMode in separate Unity processes with independent logs and fresh XML results.</summary>
    private static int RunUnityTests(string root, string resultsDirectory)
    {
        string unity = FindUnityEditor(root);
        string results = Path.GetFullPath(resultsDirectory, root);
        Directory.CreateDirectory(results);
        bool success = true;
        bool requireGraphicsAtlasCases = false;
        foreach (var (platform, minimum) in new[] { ("EditMode", 339), ("PlayMode", 26) })
        {
            string log = Path.Combine(results, platform + ".log");
            string xml = Path.Combine(results, platform + ".xml");
            File.Delete(xml);
            File.Delete(log);
            var arguments = new List<string> { "-projectPath", root, "-logFile", log,
                "-batchmode", "-runTests", "-testPlatform", platform, "-testResults", xml };
            // PlayMode must be able to exercise the real graphics device.
            if (platform == "EditMode") arguments.Add("-nographics");
            Console.WriteLine($"Unity {platform}: {unity}. Close other editors using this project.");
            try
            {
                int code = RunProcess(unity, root, arguments);
                XElement? report = File.Exists(xml) ? XDocument.Load(xml).Root : null;
                if (code != 0 || report is null || !UnityReportPasses(report, platform, minimum, out int passed, out int skipped))
                {
                    Console.Error.WriteLine($"{platform} failed or incomplete (exit {code}). See {log} and {xml}.");
                    success = false;
                    continue;
                }
                if (platform == "EditMode") requireGraphicsAtlasCases = skipped > 0;
                if (platform == "PlayMode" && requireGraphicsAtlasCases && !HasGraphicsAtlasCases(report))
                {
                    Console.Error.WriteLine("PlayMode is missing the required graphics-enabled atlas tests.");
                    success = false;
                    continue;
                }
                Console.WriteLine($"{platform} passed: {passed}; expected skipped: {skipped}. Results: {xml}");
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"{platform}: {exception.Message}. See {log}");
                success = false;
            }
        }
        return success ? 0 : 1;
    }

    /// <summary>Require real graphics equivalents whenever the headless atlas cases were skipped.</summary>
    private static bool HasGraphicsAtlasCases(XElement report)
    {
        var passed = report.Descendants("test-case")
            .Where(test => (string?)test.Attribute("result") == "Passed")
            .Select(test => (string?)test.Attribute("fullname")).ToHashSet(StringComparer.Ordinal);
        return passed.Contains("Aoc.Tests.LocalArtLifecycleTests.AtlasMatchesUnityPngDecoderOnGraphicsDevice") &&
            passed.Contains("Aoc.Tests.LocalArtLifecycleTests.AtlasR8UploadOnGraphicsDevice");
    }

    /// <summary>Authorize only the two known headless atlas skips; the GPU equivalents run in PlayMode.</summary>
    private static bool IsExpectedUnitySkip(XElement test, string platform)
    {
        if (platform != "EditMode" || (string?)test.Attribute("label") != "Ignored") return false;
        string? reason = test.Element("reason")?.Element("message")?.Value.Trim();
        return ((string?)test.Attribute("fullname"), reason) switch
        {
            ("Aoc.Tests.ClassicAtlasStreamingTests.MatchesUnityPngDecoder", "No graphics device.") => true,
            ("Aoc.Tests.ClassicAtlasStreamingTests.R8Upload", "R8 unavailable.") => true,
            _ => false
        };
    }

    /// <summary>Validate the NUnit summary, individual case identities, outcomes and explicit skip policy.</summary>
    private static bool UnityReportPasses(XElement report, string platform, int minimum, out int passed, out int skipped)
    {
        passed = skipped = 0;
        if (report.Name.LocalName != "test-run") return false;
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (string key in new[] { "total", "passed", "failed", "skipped", "inconclusive" })
        {
            if (!int.TryParse((string?)report.Attribute(key), out int count) || count < 0) return false;
            counts.Add(key, count);
        }
        passed = counts["passed"];
        skipped = counts["skipped"];
        if (passed < minimum || counts["failed"] != 0 || counts["inconclusive"] != 0 ||
            counts["total"] != (long)passed + skipped) return false;

        string? result = (string?)report.Attribute("result");
        if (result != "Passed" && !(result == "Skipped:Ignored" && skipped > 0)) return false;
        var identities = new HashSet<string>(StringComparer.Ordinal);
        var skippedNames = new HashSet<string>(StringComparer.Ordinal);
        int observedPassed = 0, observedSkipped = 0;
        foreach (XElement test in report.Descendants("test-case"))
        {
            string? identity = (string?)test.Attribute("id");
            if (string.IsNullOrEmpty(identity)) identity = (string?)test.Attribute("fullname");
            if (string.IsNullOrEmpty(identity) || !identities.Add(identity) || test.Element("failure") is not null) return false;
            switch ((string?)test.Attribute("result"))
            {
                case "Passed":
                    observedPassed++;
                    break;
                case "Skipped" when IsExpectedUnitySkip(test, platform):
                    if (!skippedNames.Add((string)test.Attribute("fullname")!)) return false;
                    observedSkipped++;
                    break;
                default:
                    return false;
            }
        }
        return observedPassed == passed && observedSkipped == skipped &&
            !report.Descendants("test-suite").Any(suite => suite.Element("failure") is not null ||
                ((string?)suite.Attribute("result"))?.StartsWith("Failed", StringComparison.Ordinal) == true);
    }

    /// <summary>Exercise the same managed game simulation without Unity or rendering.</summary>
    private static int Simulate(int ticks)
    {
        using var match = new Match();
        match.QueueRecruit(0, UnitKind.Infantry);
        match.QueueMove(0, 0, match.SettlementAt(4).Position);
        for (int i = 0; i < ticks && match.Result == MatchResult.Running; i++)
            match.Step();
        Console.WriteLine($"Ticks: {match.Tick}; result: {match.Result}");
        for (int faction = 0; faction < 2; faction++)
        {
            Stock stock = match.GetStock(faction);
            Console.WriteLine($"Faction {faction}: {match.LivingCount(faction)} living; gold {stock.Gold}; food {stock.Food}");
        }
        return 0;
    }

    /// <summary>Measure managed simulation only, excluding Unity rendering and native Jobs.</summary>
    private static int Benchmark(int count, int ticks, bool navigation, bool formation)
    {
        if (count % 2 != 0)
            throw new ArgumentException("Benchmark requires an even unit count.");
        using var warmup = Match.CreateBenchmark(Math.Min(count, 100),
            navigation: navigation ? NavigationGrid.CreatePrototype(WorldLayout.Prototype) : null, localAvoidance: navigation);
        for (int i = 0; i < 20; i++)
            warmup.Step();

        NavigationGrid? grid = navigation ? NavigationGrid.CreatePrototype(WorldLayout.ForBenchmark(count)) : null;
        using var match = Match.CreateBenchmark(count, navigation: grid, localAvoidance: navigation);
        double orderMs = 0;
        if (formation)
        {
            long orderStart = Stopwatch.GetTimestamp();
            match.QueueBenchmarkFormations();
            orderMs = Stopwatch.GetElapsedTime(orderStart).TotalMilliseconds;
        }
        long deferred = 0, fields = 0;
        var times = new double[ticks];
        for (int i = 0; i < ticks; i++)
        {
            long start = Stopwatch.GetTimestamp();
            match.Step();
            times[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            deferred += grid?.DeferredQueries ?? 0;
            fields += grid?.FieldsBuiltThisTick ?? 0;
        }
        Array.Sort(times);
        double p95 = times[(int)Math.Ceiling(times.Length * 0.95) - 1];
        Console.WriteLine(FormattableString.Invariant(
            $"Managed .NET simulation; units={count}; world={match.World.HalfWidth * 2}x{match.World.HalfDepth * 2} mm; navigation={navigation}; formation={formation}; weighted_roads=false; order_ms={orderMs:F3}; fields={fields}; deferred_queries={deferred}; alive_end={match.UnitCount}; ticks={match.Tick}; mean={times.Average():F3} ms; p95={p95:F3} ms; max={times[^1]:F3} ms"));
        Console.WriteLine("Not a Unity FPS, Burst or rendering benchmark. Prefer Release configuration for performance measurements.");
        return 0;
    }
}
