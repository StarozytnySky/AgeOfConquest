using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>
    /// Single-authority, fixed-tick prototype simulation. All mutations occur on the simulation thread.
    /// No Unity dependencies, wall clock, floating-point positions or random state.
    /// </summary>
    public sealed partial class Match : IDisposable
    {
        public const int TicksPerSecond = 20;
        public const int HalfWidth = 48000;
        public const int HalfDepth = 32000;
        public const int MaximumBenchmarkUnits = 50000;
        public WorldLayout World { get; }
        public bool ClassicRules { get; }

        /// <summary>Read the current authoritative nation for a faction.</summary>
        public Civilization NationOf(int faction) => nations[faction];

        /// <summary>Resolve actual health, movement and range for a stored class or legacy archetype.</summary>
        public UnitSpec GetUnitSpec(UnitState unit)
        {
            if (unit.ClassId == ClassicUnitClass.Legacy) return Balance.Get(unit.Kind);
            UnitSpec spec = ClassicUnitCatalog.Spec(unit.ClassId,NativePlan != null);
            if (!ClassicProgression.Eligible(unit.ClassId)) return spec;
            if (unit.Experience < ClassicProgression.ExperienceB && unit.ItemHealth == 0) return spec;
            return new UnitSpec(ClassicProgression.MaximumHealth(unit), spec.Damage, spec.Range, spec.Speed, spec.Gold, spec.Food);
        }
        public const int CaptureDuration = 100;
        private const int CombatPeriod = 20;
        private const int CaptureRadius = 4500;
        private const int StockLimit = 1000000;

        private enum OrderKind { Move, Attack, Recruit, Transport, Train, StopTraining, GroupMarch, HeroAttach, HeroDetach, HeroFormation, HeroMove, HeroAttack, Tactical, ItemPickup, ItemDrop, ItemTransfer, ItemUse, Capture, Diplomacy, Explore, Heal, EnterGarrison, ExitGarrison, VisitRuin, TownAction, Research, MassHeal, Jupiter, GateMode, StructureRepair, StructureAttack, BuildCatapult, DisbandCatapult, CatapultAttack, BuildShip, ShipMove, ShipAttack, BoardShip, UnloadShip, Ritual, JoinCatapult, CatapultGround, CatapultUnit, CatapultStop, AnimalFlight, CreateCargoBoat, CreateCargoMule, Tribute, DiplomaticPolicy, Learn, OutpostSales, ScoutArea, GlobalRitual, HelpSacrifice, CaveTravel, DiplomaticOffer, CancelRecruit, CancelResearch, CancelTownAction, CancelShip, CancelRepair, TeutonRelease, EngageNow, NeutralAttack, GarrisonTransfer }
        private struct Order
        {
            public OrderKind Kind;
            public int Faction, UnitId, TargetId, SettlementId, Controller;
            public Position Destination;
            public UnitKind UnitKind;
            public ClassicUnitClass ClassId;
            public GlobalRitual GlobalRitual;
            public TransportAction TransportAction;
            public int[] Members;
            public TacticalStep Tactical;
            public bool Append;
            public int ExpectedItem;
        }

        private readonly IUnitStore units;
        private readonly Dictionary<int, int> unitSlots = new Dictionary<int, int>();
        private int nextUnitId;
        private bool hasCasualties;
        private readonly LocalAvoidance avoidance;
        private readonly List<SettlementState> settlements = new List<SettlementState>(5);
        private readonly List<SettlementEconomy> localEconomies = new List<SettlementEconomy>(5);
        private readonly int startingPopulation;
        private readonly List<Order> orders = new List<Order>(128);
        // Sorted stable IDs, independent of dense slot retirement or render order.
        private readonly List<int> activeTransports = new List<int>();
        // Presentation-only retirement evidence, retained for the renderer's five-tick observation window.
        private readonly Queue<(int Id, int Tick)> cargoRetirements = new Queue<(int Id, int Tick)>();
        private readonly HashSet<int> recentCargoRetirements = new HashSet<int>();

        /// <summary>Distinguish successful cargo consumption from a combat casualty.</summary>
        public bool WasCargoDelivered(int id) => recentCargoRetirements.Contains(id);
        // Optional, bounded presentation history. Never used by simulation decisions.
        public readonly struct UnitCasualtyVisual
        {
            public readonly UnitState Unit;
            public readonly int DeathTick;
            public readonly string SourceClass;
            internal UnitCasualtyVisual(UnitState unit, int tick, string sourceClass)
            { Unit = unit; DeathTick = tick; SourceClass = sourceClass; }
        }
        private const int UnitCasualtyVisualLimit = 4096;
        // The longest supported hero death timeline is 14234 ms; keep up to 15 seconds of known deaths.
        public const int UnitCasualtyRetentionTicks = 15 * TicksPerSecond;
        public long UnitCasualtyVisualDropped { get; private set; }
        private Queue<UnitCasualtyVisual> unitCasualtyVisuals;
        private int lastUnitCasualtyVisualTick = -1;

        /// <summary>Enable a match-owned history only for an active presentation consumer.</summary>
        public void SetUnitCasualtyPresentation(bool enabled)
        {
            if (enabled) unitCasualtyVisuals ??= new Queue<UnitCasualtyVisual>();
            else { unitCasualtyVisuals = null; UnitCasualtyVisualDropped = 0; lastUnitCasualtyVisualTick = -1; }
        }

        /// <summary>Copy recent observed casualties after the caller's last tick, excluding hidden locations.</summary>
        public void CopyUnitCasualtyVisuals(int afterTick, List<UnitCasualtyVisual> destination) =>
            CopyUnitCasualtyVisuals(afterTick,destination,true);

        /// <summary>Copy deaths already observed by player zero at retirement, even if sight has since expired.
        /// Presentation consumers must still check current fog before drawing; unseen deaths are never recorded.</summary>
        public void CopyObservedUnitCasualtyVisuals(int afterTick, List<UnitCasualtyVisual> destination) =>
            CopyUnitCasualtyVisuals(afterTick,destination,false);

        /// <summary>Share the bounded history and expiry policy between current and remembered observations.</summary>
        private void CopyUnitCasualtyVisuals(int afterTick, List<UnitCasualtyVisual> destination, bool requireCurrentSight)
        {
            destination.Clear();
            if (unitCasualtyVisuals == null) return;
            while (unitCasualtyVisuals.Count > 0 && (long)Tick-unitCasualtyVisuals.Peek().DeathTick >= UnitCasualtyRetentionTicks)
                unitCasualtyVisuals.Dequeue();
            if (afterTick >= lastUnitCasualtyVisualTick) return;
            foreach (var visual in unitCasualtyVisuals)
                if (visual.DeathTick > afterTick && (long)Tick-visual.DeathTick < UnitCasualtyRetentionTicks &&
                    (!requireCurrentSight || Fog == null || Fog.At(0,visual.Unit.Position) == FogState.Visible))
                    destination.Add(visual);
        }

        /// <summary>Record actual field deaths, not deliveries, wildlife releases or deaths inside holders.</summary>
        private void RecordUnitCasualtyVisual(UnitState unit)
        {
            if (unitCasualtyVisuals == null || unit.HolderSite != 0 || unit.VehicleHolder != 0 ||
                (unit.Faction != 0 && unit.RitualHidden) || WasCargoDelivered(unit.Id) || populationArrivals.Contains(unit.Id) ||
                (IsWildlife(unit.ClassId) && WasWildlifeReleased(unit.Id)) ||
                (Fog != null && Fog.At(0,unit.Position) != FogState.Visible)) return;
            while (unitCasualtyVisuals.Count > 0 &&
                (long)Tick-unitCasualtyVisuals.Peek().DeathTick >= UnitCasualtyRetentionTicks)
                unitCasualtyVisuals.Dequeue();
            if (unitCasualtyVisuals.Count >= UnitCasualtyVisualLimit)
            {
                unitCasualtyVisuals.Dequeue();
                UnitCasualtyVisualDropped++;
            }
            nativeUnitVisualClasses.TryGetValue(unit.Id, out string sourceClass);
            unitCasualtyVisuals.Enqueue(new UnitCasualtyVisual(unit, Tick, sourceClass));
            lastUnitCasualtyVisualTick = Tick;
        }

        private readonly Stock[] stock;
        private int[] damage;
        private NavigationGrid.RouteHint[] routeHints;
        private int routeCursor;
        private MovementInput[] movementInput;
        private Position[] movementOutput;
        private readonly IMovementBackend movement;
        private readonly SpatialGrid grid;
        private readonly NavigationGrid navigation;
        private readonly int[] living;
        private readonly int[] chunkPopulation;
        private readonly bool benchmark;
        private readonly bool coastalStarts;
        private readonly bool useSpatialGrid;
        private bool disposed;
        private bool worldStress;
        public int Tick { get; private set; }
        public MatchResult Result { get; private set; }
        public int UnitCount => units.Count;
        public int SettlementCount => settlements.Count;
        public WorldTerritories Territories { get; }
        public WorldFog Fog { get; }
        public WorldEnvironment Environment { get; }

        /// <summary>Check faction visibility; reference matches without fog retain full information.</summary>
        public bool CanSeeUnit(int faction, UnitState unit) => ValidPlayer(faction) && unit.OnField && (unit.Faction == faction || !unit.RitualHidden) && (Fog == null || Fog.CanSee(faction, unit));

        /// <summary>Read the visible settlement or its last observed snapshot, suppressing stale capture progress.</summary>
        public bool TryGetKnownSettlement(int faction, int index, out SettlementState state, out bool current)
        {
            state = default; current = false;
            if (!ValidPlayer(faction) || (uint)index >= (uint)settlements.Count) return false;
            state = settlements[index];
            current = Fog == null || state.Owner == faction || Fog.At(faction, state.Position) == FogState.Visible;
            if (current) return true;
            if (!Fog.TryRecall(faction, index, out state)) return false;
            state.CaptureTicks = 0; state.CaptureFaction = -1;
            return true;
        }
        /// <summary>Read a dense iteration slot. Its index is not a permanent unit identity.</summary>
        public UnitState UnitAt(int index) => units[index];

        /// <summary>Resolve a permanent ID; retired identities never refer to a replacement unit.</summary>
        public bool TryGetUnit(int id, out UnitState unit)
        {
            if (unitSlots.TryGetValue(id, out int slot)) { unit = units[slot]; return true; }
            unit = default;
            return false;
        }
        public SettlementState SettlementAt(int index) => settlements[index];
        /// <summary>Read faction totals for display only; classic recruitment never spends this aggregate.</summary>
        public Stock GetStock(int faction)
        {
            if ((uint)faction >= PlayerCount) throw new ArgumentOutOfRangeException(nameof(faction));
            if (!ClassicRules || benchmark) return stock[faction];
            Stock total = default;
            for (int i = 0; i < settlements.Count; i++)
            {
                if (settlements[i].Owner != faction) continue;
                total.Gold += localEconomies[i].Gold;
                total.Food += localEconomies[i].Food;
            }
            return total;
        }

        /// <summary>Read the authoritative local inventory by stable settlement ID.</summary>
        public SettlementEconomy SettlementEconomyAt(int settlementId)
        {
            if (!ClassicRules || benchmark) throw new InvalidOperationException("Local economy requires classic settlement rules.");
            return localEconomies[settlementId];
        }

        /// <summary>Inspect recruitment eligibility without mutating or disclosing foreign inventories.</summary>
        public RecruitmentStatus GetRecruitmentStatus(int faction, int settlementId, ClassicUnitClass id)
        {
            if (!ClassicRules || benchmark || (uint)faction >= PlayerCount || IsEliminated(faction) ||
                !ClassicUnitCatalog.CanRecruit(NationOf(faction), id)) return RecruitmentStatus.InvalidClass;
            if ((uint)settlementId >= (uint)settlements.Count) return RecruitmentStatus.InvalidSettlement;
            SettlementState site = settlements[settlementId];
            if (site.Owner != faction) return RecruitmentStatus.NotOwned;
            if (id == ClassicUnitClass.Peasant && !InfrastructureEnabled) return RecruitmentStatus.NoRecruitment;
            return InfrastructureEnabled ? InfrastructureRecruitmentStatus(faction, settlementId, id) : ClassicEconomy.Check(site.Kind, localEconomies[settlementId], ClassicSupply.RecruitmentGold(id), id == ClassicUnitClass.Wagon);
        }

        /// <summary>Build a reproducible sandbox with two home forts, three neutral villages and two armies.</summary>
        public Match(IMovementBackend movement = null, bool useSpatialGrid = true, NavigationGrid navigation = null,
            IUnitStore unitStore = null, bool localAvoidance = false, WorldLayout world = null, int initialUnitCapacity = 256, ProceduralTerrain terrain = null, bool fogOfWar = false, WorldEnvironment environment = null, bool classicRules = false, int startingPopulation = ClassicEconomy.DefaultPopulation, ClassicMatchOptions matchOptions = null, WorldRoads generatedRoads = null)
            : this(movement, 0, useSpatialGrid, navigation, unitStore, localAvoidance, world, initialUnitCapacity, terrain, fogOfWar, environment, classicRules, startingPopulation, matchOptions, generatedRoads: generatedRoads) { }

        /// <summary>Create an isolated stress scenario without settlements or AI recruitment.</summary>
        public static Match CreateBenchmark(int totalUnits, IMovementBackend movement = null, bool useSpatialGrid = true,
            NavigationGrid navigation = null, IUnitStore unitStore = null, bool localAvoidance = false, WorldLayout world = null, bool classicRules = false)
        {
            if (totalUnits < 2 || totalUnits > MaximumBenchmarkUnits || totalUnits % 2 != 0)
                throw new ArgumentOutOfRangeException(nameof(totalUnits));
            return new Match(movement, totalUnits, useSpatialGrid, navigation, unitStore, localAvoidance, world ?? navigation?.World ?? WorldLayout.ForBenchmark(totalUnits), classicRules: classicRules);
        }

        /// <summary>Create a full-world rendering workload with settlements, fog and real living units.
        /// Added units occupy distinct traversable cells; normal combat, capture, movement and AI remain enabled.</summary>
        public static Match CreateWorldStress(int totalUnits, ProceduralTerrain terrain, NavigationGrid navigation,
            IMovementBackend movement = null, IUnitStore unitStore = null, bool localAvoidance = true,
            bool fogOfWar = true, WorldEnvironment environment = null, bool classicRoster = false, ClassicMatchOptions matchOptions = null)
        {
            if (totalUnits < 18 || totalUnits > MaximumBenchmarkUnits || totalUnits % 2 != 0)
                throw new ArgumentOutOfRangeException(nameof(totalUnits));
            int playerCount = matchOptions?.PlayerCount ?? 2;
            if (totalUnits % playerCount != 0 || totalUnits < StartingUnitsPerFaction * playerCount)
                throw new ArgumentOutOfRangeException(nameof(totalUnits));
            if (terrain == null) throw new ArgumentNullException(nameof(terrain));
            if (navigation == null) throw new ArgumentNullException(nameof(navigation));
            var match = new Match(movement, navigation: navigation, unitStore: unitStore, localAvoidance: localAvoidance,
                world: terrain.World, initialUnitCapacity: totalUnits, terrain: terrain, fogOfWar: fogOfWar, environment: environment, classicRules: classicRoster, matchOptions: matchOptions);
            try
            {
                var occupied = new bool[navigation.CellCount];
                for (int i = 0; i < match.UnitCount; i++)
                {
                    Position pos = match.UnitAt(i).Position;
                    int x = match.World.XCell(pos.X, NavigationGrid.CellSize);
                    int z = match.World.ZCell(pos.Z, NavigationGrid.CellSize);
                    occupied[z * navigation.WidthCells + x] = true;
                }
                // 7919 is prime and exceeds either supported dimension, so this permutes the rectangular grid.
                // Distribute units across the map instead of filling the first rows with all recruits.
                for (int i = 0; i < occupied.Length && match.UnitCount < totalUnits; i++)
                {
                    int cell = (int)((long)i * 7919 % occupied.Length);
                    int x = cell % navigation.WidthCells, z = cell / navigation.WidthCells;
                    if (occupied[cell] || navigation.IsBlocked(x, z)) continue;
                    Position position = navigation.GetCellCenter(x, z);
                    int faction = position.X < 0 ? 0 : 1;
                    if (playerCount > 2)
                    {
                        faction = -1;
                        long nearest = long.MaxValue;
                        for (int f = 0; f < playerCount; f++)
                        {
                            if (match.LivingCount(f) >= totalUnits / playerCount) continue;
                            long distance = position.DistanceSquared(match.SettlementAt(match.HomeSettlement(f)).Position);
                            if (distance < nearest) { nearest = distance; faction = f; }
                        }
                        if (faction < 0) break;
                    }
                    if (match.LivingCount(faction) >= totalUnits / playerCount) continue;
                    int livingCount = match.LivingCount(faction);
                    ClassicUnitClass classId = classicRoster ? ClassicUnitCatalog.RosterAt(match.NationOf(faction), livingCount % ClassicUnitCatalog.PlayableRosterSize) : ClassicUnitClass.Legacy;
                    UnitKind kind = classicRoster ? ClassicUnitCatalog.Get(classId).Archetype : (UnitKind)(livingCount % 4);
                    if (!match.Spawn(faction, kind, position, classId)) continue;
                    occupied[cell] = true;
                }
                if (match.UnitCount != totalUnits)
                    throw new InvalidOperationException("The generated world has insufficient distinct land cells for this stress workload.");
                match.Fog?.Refresh(match.units, match.settlements, match.structures);
                match.worldStress = true;
                return match;
            }
            catch { match.Dispose(); throw; }
        }

        /// <summary>Restore a stress workload using a previously captured unit template.
        /// Not available to normal matches; replacement identities are always new.</summary>
        public bool TryRestoreStressUnit(UnitState template)
        {
            if (!worldStress || disposed || Result != MatchResult.Running)
                throw new InvalidOperationException("Replacement is restricted to active world stress matches.");
            if (!template.OnField || !ValidPlayer(template.Faction) || IsEliminated(template.Faction))
                return false;
            return Spawn(template.Faction, template.Kind, template.Position, template.ClassId);
        }

        /// <summary>Initialize all bounded simulation buffers and optionally attach static navigation.</summary>
        private Match(IMovementBackend backend, int stressUnits, bool useSpatialGrid, NavigationGrid navigation, IUnitStore unitStore, bool localAvoidance, WorldLayout world, int initialUnitCapacity = 256, ProceduralTerrain terrain = null, bool fogOfWar = false, WorldEnvironment environment = null, bool classicRules = false, int startingPopulation = ClassicEconomy.DefaultPopulation, ClassicMatchOptions matchOptions = null, NativeMatchPlan nativePlan = null, WorldRoads generatedRoads = null)
        {
            if (generatedRoads != null && !ReferenceEquals(generatedRoads.Terrain, terrain))
                throw new ArgumentException("Road plan must belong to the supplied terrain.", nameof(generatedRoads));
            ClassicRules = classicRules;
            if (matchOptions?.ExtendedRoster==true &&
                (nativePlan!=null || terrain?.Settlements.PlannedStarts!=true || terrain.Settlements.PlayerCount!=matchOptions.PlayerCount ||
                 matchOptions.PlayerCount>WorldSettlements.PlanningCapacity(terrain.World)))
                throw new ArgumentException("Extended roster requires a sufficiently large planned procedural world.",nameof(matchOptions));
            InitializePlayers(matchOptions, classicRules && stressUnits == 0);
            living = new int[PlayerCount]; stock = new Stock[PlayerCount];
            for (int i = 0; i < PlayerCount; i++) stock[i] = new Stock { Gold = 300, Food = 220 };
            if (classicRules && startingPopulation != 50 && startingPopulation != 100 && startingPopulation != 150)
                throw new ArgumentOutOfRangeException(nameof(startingPopulation));
            this.startingPopulation = startingPopulation;
            Environment = environment ?? new WorldEnvironment(terrain?.Seed ?? 1729);
            if (initialUnitCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(initialUnitCapacity));
            World = world ?? navigation?.World ?? terrain?.World ?? WorldLayout.Prototype;
            if (terrain != null && (navigation == null || terrain.World.HalfWidth != World.HalfWidth || terrain.World.HalfDepth != World.HalfDepth))
                throw new ArgumentException("Terrain requires matching world and navigation.", nameof(terrain));
            coastalStarts = terrain != null && terrain.Family != MapFamily.Continent && terrain.Family != MapFamily.Mountainous;
            if (navigation != null && (navigation.World.HalfWidth != World.HalfWidth || navigation.World.HalfDepth != World.HalfDepth))
                throw new ArgumentException("Navigation dimensions must match the world.", nameof(navigation));
            if (stressUnits > 5000)
            {
                int rows = (World.HalfDepth * 2 - 2000) / 1000;
                if (12000L + ((stressUnits / 2 - 1) / rows) * 1000 > World.HalfWidth - 1000)
                    throw new ArgumentException("World is too small for distinct benchmark spawn positions.", nameof(world));
            }
            else if (stressUnits > 0 && World.HalfWidth < 36000)
                throw new ArgumentException("World is too small for the legacy benchmark.", nameof(world));
            chunkPopulation = new int[World.ChunkCount * PlayerCount];
            benchmark = stressUnits > 0;
            this.useSpatialGrid = useSpatialGrid;
            this.navigation = navigation;
            int capacity = benchmark ? stressUnits : initialUnitCapacity;
            units = unitStore ?? new ManagedUnitStore();
            if (units.Count != 0) throw new ArgumentException("Unit storage must be empty.", nameof(unitStore));
            // Classic traffic uses soft steering in actual worlds and explicit isolated tests.
            // The legacy hard separation resolver remains limited to non-Classic matches.
            bool enableAvoidance = ClassicRules ? !benchmark && (nativePlan != null || terrain != null || localAvoidance) : localAvoidance;
            avoidance = enableAvoidance ? new LocalAvoidance(capacity, World) : null;
            damage = new int[capacity];
            if (navigation != null) routeHints = new NavigationGrid.RouteHint[capacity];
            movementInput = new MovementInput[capacity];
            movementOutput = new Position[capacity];
            grid = new SpatialGrid(capacity, World);
            movement = backend ?? new ManagedMovementBackend();
            if (benchmark)
            {
                int perSide = stressUnits / 2;
                for (int faction = 0; faction < 2; faction++)
                for (int i = 0; i < perSide; i++)
                {
                    int sign = faction == 0 ? -1 : 1;
                    int rows = stressUnits <= 5000 ? 80 : (World.HalfDepth * 2 - 2000) / 1000;
                    int x = stressUnits <= 5000 ? sign * (6000 + (i / 80) * 950) : sign * (12000 + i / rows * 1000);
                    int z = stressUnits <= 5000 ? (i % 80) * 750 - 29625 : -World.HalfDepth + 1000 + i % rows * 1000;
                    if (!Spawn(faction, (UnitKind)(i % 4), new Position(x, z))) continue;
                    UnitState unit = units[units.Count - 1];
                    Position goal = stressUnits > 5000 && navigation != null
                        ? new Position(-sign * (World.HalfWidth / 2), 0) : new Position(-x, z);
                    if (navigation == null || navigation.TryFindPlacement(goal, 0, out goal)) unit.Destination = goal;
                    units[units.Count - 1] = unit;
                }
                return;
            }
            if (nativePlan != null)
            {
                NativePlan = nativePlan;
                InitializeNativeSettlements(nativePlan);
                InitializeGarrisons();
                townPlans = new TownPlan[settlements.Count];
                InitializeInfrastructure(true, matchOptions);
                InitializeLoans(); InitializeTribute(); InitializeStrategicServices();
                InitializeNativeEntities(nativePlan);
                Territories = new WorldTerritories(World, null, settlements, PlayerCount, nativePlan.Assembly);
                if (fogOfWar)
                {
                    Fog = new WorldFog(World, settlements.Count, PlayerCount,authored:true);
                    RefreshClassicFog();
                }
                return;
            }
            UsesGeneratedSettlementLayout=terrain?.Settlements.PlannedStarts==true;
            int settlementCount = terrain?.Settlements.Count ?? 5;
            for (int i = 0; i < settlementCount; i++)
            {
                if (terrain != null)
                {
                    SettlementSite site = terrain.Settlements.At(i);
                    AddSettlement(site.HomeFaction, site.HomeFaction, site.Kind, site.Position);
                }
                else AddSettlement(i < 2 ? i : -1, i < 2 ? i : -1,
                    i < 2 ? SettlementKind.Fortress : SettlementKind.Village, ProceduralTerrain.PrototypeSettlement(World, i));
            }
            AssignPlayerHomes();
            if (ClassicRules && matchOptions?.EnableInfrastructure == true && terrain != null && !terrain.Settlements.PlannedStarts) PrepareOutposts();
            if (ClassicRules && matchOptions?.EnableInfrastructure == true && terrain != null) PrepareIndependentPorts(terrain, generatedRoads);
            if (ClassicRules) { InitializeGarrisons(); townPlans = new TownPlan[settlements.Count]; InitializeInfrastructure(matchOptions?.EnableInfrastructure ?? false, matchOptions); InitializeLoans(); InitializeTribute(); InitializeStrategicServices(); }
            Territories = new WorldTerritories(World, terrain, settlements, PlayerCount);
            for (int faction = 0; faction < PlayerCount; faction++)
            {
                Position home = settlements[homeSites[faction]].Position;
                for (int i = 0; i < StartingUnitsPerFaction; i++)
                {
                    bool planned=terrain?.Settlements.PlannedStarts==true;
                    Position start = planned ? PlannedStartingUnitPosition(home,i) : StartingUnitPosition(home, faction, i, coastalStarts);
                    if (planned && navigation!=null && !navigation.IsWalkable(start))
                        throw new MapGenerationException("Planned starting formation is blocked.");
                    if (!planned && faction >= 2 && !TryLocalRecruitPlacement(home, start, out start)) throw new MapGenerationException("Additional start is not reachable.");
                    if (!Spawn(faction, i == 0 ? UnitKind.Hero : (UnitKind)((i - 1) % 4), start) && planned)
                        throw new MapGenerationException("Planned starting unit could not spawn.");
                }
            }
            InitializeStructures(terrain);
            InitializeCaves(matchOptions);
            if (InfrastructureEnabled && UsesGeneratedSettlementLayout && CaveCount==0) SeedGeneratedCaves(terrain);
            InitializeTeutonCamps(matchOptions);
            if (matchOptions?.ScenarioCargoBoats == true) SpawnScenarioCargoBoats();
            if (fogOfWar) { Fog = new WorldFog(World, settlements.Count, PlayerCount); RefreshClassicFog(); }
            if (ClassicRules)
            {
                SeedSkirmishItems(terrain);
                if (matchOptions?.DisableRuins != true) SeedRuins(terrain);
                if (matchOptions?.DisableStonehenge != true) SeedStonehenge(terrain);
                if (InfrastructureEnabled && matchOptions?.GenerateTeutonCamps == true) SeedTeutonCamps(terrain?.Seed ?? 0);
                if (InfrastructureEnabled && matchOptions?.DisableWildlife != true) SeedWildlife(terrain?.Seed ?? 0);
            }
        }

        /// <summary>True only for the independently generated modular skirmish layout.</summary>
        public bool UsesGeneratedSettlementLayout { get; private set; }

        public const int StartingUnitsPerFaction = 9;

        /// <summary>Return the exact requested starting formation position for generation and validation.</summary>
        internal static Position StartingUnitPosition(Position home, int faction, int index, bool coastal)
        {
            int sign = faction < 2 ? (faction == 0 ? 1 : -1) : (home.X <= 0 ? 1 : -1);
            int x = home.X + sign * (coastal ? 5000 : 8000);
            if (index == 0) return new Position(x, home.Z);
            int i = index - 1;
            return new Position(x + (i % 2) * (coastal ? sign * 1200 : 1700), home.Z + (i / 2 - 2) * 2000 + 1000);
        }

        /// <summary>Place the complete starting formation in the reserved muster court.</summary>
        internal static Position PlannedStartingUnitPosition(Position home,int index) =>
            GeneratedSettlementLayout.StartingPosition(home,index);

        /// <summary>Append a stable settlement identity and its initial ownership.</summary>
        private void AddSettlement(int owner, int home, SettlementKind kind, Position position)
        {
            settlements.Add(new SettlementState { Id = settlements.Count, Owner = owner, HomeFaction = home,
                Fortress = kind == SettlementKind.Fortress, Kind = kind, Position = position, CaptureFaction = -1, Loyalty = MaximumLoyalty });
            if (ClassicRules) localEconomies.Add(ClassicEconomy.IsOutpost(kind)?new SettlementEconomy { Gold=ClassicOutposts.InitialGold }:ClassicEconomy.Create(home >= 0, startingPopulation));
        }

        /// <summary>Create one living unit with a new identity and a reusable dense slot.</summary>
        private bool Spawn(int faction, UnitKind kind, Position position, ClassicUnitClass classId = ClassicUnitClass.Legacy, int holderSite = -1)
        {
            // A source-backed barracks fallback creates a held unit atomically, never a field unit at a blocked center.
            if (holderSite != -1)
            {
                if (NativePlan == null || !NativePlan.ExperimentalAccessEnabled || !OwnsGarrison(faction, holderSite) ||
                    garrisons[holderSite].Count >= TownHallCapacity || IsWaterUnit(classId) || IsWildlife(classId) ||
                    classId == ClassicUnitClass.Peasant || classId == ClassicUnitClass.Legacy)
                    return false;
                position = settlements[holderSite].Position;
            }
            else
            {
                position = World.Clamp(position);
                NavigationGrid spawnGrid = IsFlyingAnimal(classId) ? null : IsWaterUnit(classId) ? waterNavigation : navigation;
                if (IsWaterUnit(classId) && spawnGrid == null || spawnGrid != null && !spawnGrid.TryFindPlacement(position, 0, out position)) return false;
            }
            // Identities never repeat; dense slots are reclaimed after combat.
            EnsureCapacity(units.Count + 1);
            if (nextUnitId == int.MaxValue) throw new InvalidOperationException("Unit identity space exhausted.");
            int slot = units.Count;
            if (ClassicRules && classId == ClassicUnitClass.Legacy) classId = ClassicUnitCatalog.DefaultClass(NationOf(faction), kind);
            UnitSpec spec = classId == ClassicUnitClass.Legacy ? Balance.Get(kind) : ClassicUnitCatalog.Spec(classId,NativePlan != null);
            units.Add(new UnitState { Id = nextUnitId, Faction = faction, Kind = kind, ClassId = classId,
                Health = spec.Health, Food = ClassicRules && !benchmark ? ClassicSupply.FoodCapacity(classId) : 0, TransportSite = -1,
                HolderSite = holderSite + 1,
                Position = World.Clamp(position), Destination = World.Clamp(position), TargetId = -1, PendingAttackTarget = -1, TrainingPartnerId = -1, LastStrikeTargetId = -1, LastStrikeTick = -ClassicSpecialities.ChargeTicks });
            unitSlots.Add(nextUnitId, slot);
            if (holderSite >= 0) garrisons[holderSite].Add(nextUnitId);
            nextUnitId++;
            if (routeHints != null) routeHints[slot] = default;
            living[faction]++;
            chunkPopulation[World.ChunkAt(position) * PlayerCount + faction]++;
            return true;
        }

        public int LivingCount(int faction) => faction >= 0 && faction < PlayerCount ? living[faction] : 0;

        /// <summary>Read the current living population of a world chunk for one faction.</summary>
        public int GetChunkPopulation(int chunk, int faction)
        {
            if (chunk < 0 || chunk >= World.ChunkCount) throw new ArgumentOutOfRangeException(nameof(chunk));
            if (faction < 0 || faction >= living.Length) throw new ArgumentOutOfRangeException(nameof(faction));
            return chunkPopulation[chunk * PlayerCount + faction];
        }

        /// <summary>Validate ownership using a permanent identity, never a dense slot.</summary>
        private bool OwnsLivingUnit(int faction, int id) =>
            faction >= 0 && faction < PlayerCount && !IsEliminated(faction) && TryGetUnit(id, out UnitState unit) &&
            unit.OnField && unit.Faction == faction;

        /// <summary>Queue a move to a walkable position; a blocked click leaves the current order intact.</summary>
        public void QueueMove(int faction, int id, Position destination)
        {
            if (Result != MatchResult.Running || !OwnsLivingUnit(faction, id)) return;
            destination = World.Clamp(destination);
            if (IsFlyingAnimal(units[unitSlots[id]].ClassId)) { QueueAnimalFlight(faction,id,destination); return; }
            if (IsWaterUnit(units[unitSlots[id]].ClassId)) { QueueShipMove(faction,id,destination); return; }
            if (navigation != null && !navigation.IsWalkable(destination)) return;
            orders.Add(new Order { Kind = OrderKind.Move, Faction = faction, UnitId = id,
                Destination = destination });
        }

        /// <summary>Update a dynamic obstacle between ticks; never trap an existing living unit.</summary>
        public bool TrySetObstacle(int x, int z, bool blocked)
        {
            if (disposed) throw new ObjectDisposedException(nameof(Match));
            if (NativePlan != null || navigation == null || navigation.IsStaticBlocked(x, z)) return false;
            if (blocked)
                for (int i = 0; i < units.Count; i++)
                {
                    UnitState unit = units[i];
                    if (unit.OnField && navigation.Contains(x, z, unit.Position)) return false;
                }
            navigation.SetDynamicBlocked(x, z, blocked);
            return true;
        }

        /// <summary>Queue centered formation slots with bounded obstacle clearance and unique destinations.</summary>
        public bool QueueFormationMove(int faction, IReadOnlyList<int> ids, Position center)
        {
            if (ids == null) throw new ArgumentNullException(nameof(ids));
            if (Result != MatchResult.Running) return false;
            center = World.Clamp(center);
            if (ClassicRules && !benchmark && navigation != null && !navigation.IsWalkable(center)) return false;
            var valid = new List<int>(ids.Count);
            var seen = new HashSet<int>();
            for (int i = 0; i < ids.Count; i++)
                if (OwnsLivingUnit(faction, ids[i]) && !IsWaterUnit(units[unitSlots[ids[i]]].ClassId) && !IsFlyingAnimal(units[unitSlots[ids[i]]].ClassId) && seen.Add(ids[i])) valid.Add(ids[i]);
            valid.Sort();
            if (valid.Count == 0) return false;
            // Single-unit commands preserve the clicked coordinate, not a formation lattice cell.
            if (ClassicRules && !benchmark && valid.Count == 1)
            {
                QueueMove(faction, valid[0], center);
                return true;
            }
            List<Position> slots = ClassicRules && !benchmark ? FindClassicSelectionSlots(valid, center) :
                FormationSlots.Find(World, navigation, center, valid.Count);
            if (slots.Count == 0 || ClassicRules && !benchmark && slots.Count != valid.Count) return false;
            if (ClassicRules && !benchmark) ReduceSelectionCrossings(valid, slots);
            for (int i = 0; i < slots.Count; i++) QueueMove(faction, valid[i], slots[i]);
            // Ordinary selections are independent move commands, not a hero's attached army.
            // In particular, do not stop the first soldier while the other units assemble.
            return true;
        }

        /// <summary>Try conventional spacing, then a compact physical-radius lattice in the same region.
        /// If a genuinely tiny region cannot fit all soldiers, share safe rally positions rather than
        /// silently dropping members or cancelling the whole order. This last resort allows overlap.</summary>
        private List<Position> FindClassicSelectionSlots(IReadOnlyList<int> ids, Position center)
        {
            int radius = 1;
            foreach (int id in ids)
                if (TryGetUnit(id, out UnitState unit))
                    radius = Math.Max(radius, LocalAvoidance.ClassicRadius(unit, NativePlan != null));
            return FormationSlots.FindClassicRally(World, navigation, center, ids.Count, radius);
        }

        /// <summary>Improve selection destinations without changing ownership or reserved positions.</summary>
        private void ReduceSelectionCrossings(IReadOnlyList<int> ids, IList<Position> slots)
        {
            if (ids.Count != slots.Count || ids.Count < 2) return;
            var origins = new Position[ids.Count];
            for (int i = 0; i < ids.Count; i++)
            {
                if (!TryGetUnit(ids[i], out UnitState unit)) return;
                origins[i] = unit.Position;
            }
            FormationSlots.ReduceCrossings(origins, slots);
        }

        /// <summary>Queue distributed opposing formation goals in an isolated benchmark match.</summary>
        public void QueueBenchmarkFormations()
        {
            if (!benchmark) throw new InvalidOperationException("Formation workload requires a benchmark match.");
            var first = new List<int>(living[0]);
            var second = new List<int>(living[1]);
            for (int i = 0; i < units.Count; i++)
            {
                UnitState unit = units[i];
                (unit.Faction == 0 ? first : second).Add(unit.Id);
            }
            QueueFormationMove(0, first, new Position(World.HalfWidth / 2, 0));
            QueueFormationMove(1, second, new Position(-World.HalfWidth / 2, 0));
        }

        /// <summary>Queue an attack between living units identified by permanent IDs.</summary>
        public void QueueAttack(int faction, int id, int target)
        {
            if (Result != MatchResult.Running || !OwnsLivingUnit(faction, id) ||
                !TryGetUnit(target, out UnitState targetUnit) || !CanSeeUnit(faction, targetUnit) || !IsHostile(faction, targetUnit.Faction)) return;
            if (IsWaterUnit(units[unitSlots[id]].ClassId)) { QueueShipAttack(faction,id,target); return; }
            if (ClassicRules && TryGetUnit(id, out UnitState attacker) && !ClassicCombat.CanAttack(attacker.ClassId))
            {
                if (CanPassiveAttackApproach(attacker.ClassId)) QueueTacticalAttack(faction, new[] { id }, target);
                return;
            }
            orders.Add(new Order { Kind = OrderKind.Attack, Faction = faction, UnitId = id, TargetId = target });
        }

        public void QueueRecruit(int faction, UnitKind kind)
        {
            if (!benchmark && Result == MatchResult.Running && faction >= 0 && faction < PlayerCount && !IsEliminated(faction) && Balance.CanRecruit(kind))
                orders.Add(new Order { Kind = OrderKind.Recruit, Faction = faction, UnitKind = kind, SettlementId = HomeSettlement(faction) });
        }

        /// <summary>Queue recruitment of an actual nation-specific land class; unavailable or foreign classes are ignored.</summary>
        public void QueueRecruit(int faction, ClassicUnitClass id)
        {
            if (!ValidPlayer(faction) || IsEliminated(faction)) return;
            QueueRecruit(faction, HomeSettlement(faction), id);
        }

        /// <summary>Queue an exact class at a specific owned site; revalidate prerequisites at execution.</summary>
        public void QueueRecruit(int faction, int settlementId, ClassicUnitClass id, bool multiple = false)
        {
            if (!ClassicRules || benchmark || Result != MatchResult.Running || (uint)faction >= PlayerCount ||
                GetRecruitmentStatus(faction, settlementId, id) != RecruitmentStatus.Available) return;
            int count = multiple && InfrastructureEnabled && ClassicRecruitment.Spec(id).Service == SettlementService.Barracks ? BarracksMultipleCount : 1;
            // Each order independently revalidates resources, equipment and queue capacity at execution.
            for (int i = 0; i < count; i++)
                orders.Add(new Order { Kind = OrderKind.Recruit, Faction = faction, SettlementId = settlementId,
                    UnitKind = ClassicUnitCatalog.Get(id).Archetype, ClassId = id });
        }

        /// <summary>Queue one physical cargo operation at a walkable settlement; foreign land cargo can only be delivered under ceasefire.</summary>
        public bool QueueTransport(int faction, int unitId, int settlementId, TransportAction action, int loadLimit = LargeCargoLoad)
        {
            if (!ClassicRules || benchmark || Result != MatchResult.Running ||
                (uint)action < (uint)TransportAction.LoadFood || (uint)action > (uint)TransportAction.UnloadCargo ||
                !OwnsLivingUnit(faction, unitId) || !TryGetUnit(unitId, out UnitState mule) ||
                !CanTransportAt(mule, settlementId, action) || (loadLimit != SmallCargoLoad && loadLimit != LargeCargoLoad) ||
                action==TransportAction.UnloadCargo && mule.CargoGold==0 && mule.CargoFood==0) return false;
            orders.Add(new Order { Kind = OrderKind.Transport, Faction = faction, UnitId = unitId,
                SettlementId = settlementId, TransportAction = action, ExpectedItem = loadLimit });
            return true;
        }

        /// <summary>Check the destination against the current owner and navigation state.</summary>
        private bool OwnsTransportSite(int faction, int siteId) =>
            (uint)siteId < (uint)settlements.Count && settlements[siteId].Owner == faction && TryLandCargoPoint(siteId,out _);

        /// <summary>Legacy default-map clamp; new systems use the owning world.</summary>
        public static Position Clamp(Position p) => WorldLayout.Prototype.Clamp(p);

        /// <summary>Grow snapshot and damage arrays geometrically without changing stable unit IDs.</summary>
        private void EnsureCapacity(int required)
        {
            if (required <= damage.Length) return;
            int capacity = Math.Max(required, checked(damage.Length * 2));
            Array.Resize(ref movementInput, capacity);
            Array.Resize(ref movementOutput, capacity);
            Array.Resize(ref damage, capacity);
            if (routeHints != null) Array.Resize(ref routeHints, capacity);
        }

        /// <summary>Advance exactly one authoritative simulation tick.</summary>
        public void Step() => Step(null);

        /// <summary>Advance a tick with optional diagnostic phase boundaries; observers must not mutate the match.</summary>
        public void Step(Action<string> phase)
        {
            if (disposed) throw new ObjectDisposedException(nameof(Match));
            if (Result != MatchResult.Running) return;
            Tick++;
            PruneArrowVisuals();
            PruneWorldEffects();
            phase?.Invoke("start");
            ApplyOrders();
            RevokeInvalidDelegatedOrders();
            ResolveDelayedItems();
            UpdatePendingAttachments();
            UpdateHeroFollow();
            UpdateProtectionOrders();
            phase?.Invoke("orders");
            UpdateNeutralAttackApproaches();
            MoveUnits();
            if (ClassicRules && !benchmark) { ResolveGarrisonEntries(); ResolveRuinVisits(); ResolveNaval(); ResolveCaveTravel(); }
            UpdatePendingAttachments(afterMovement: true);
            if (useSpatialGrid) grid.Rebuild(units);
            phase?.Invoke("movement-spatial");
            ResolveCombat();
            ResolveNeutralAttackOrders();
            if (ClassicRules && !benchmark) CaptureSneakAdvanceTargets();
            if (ClassicRules && !benchmark && wildlife.Count != 0) AdvanceNeutralWildlife();
            if (ClassicRules && !benchmark && teutonCamps.Count != 0) AdvanceTeutonCamps();
            if (ClassicRules && !benchmark && nativeGuards.Count != 0) AdvanceNativeGuards();
            if (ClassicRules && !benchmark) ResolveStructures();
            if (!benchmark) { if (ClassicRules) ResolveClassicCapture(); else CaptureSettlements(); }
            if (ClassicRules && !benchmark) { ResolveItemApproaches(); ResolveNativeWitchHuts(); ResolveReligiousOrders(); ResolveTownActions(); ResolveInfrastructure(); ResolveJupiterOrders(); ResolveRituals(); ResolveGlobalRitual(); ResolveLoans(); EvaluateClassicVictory(); }
            // The spatial grid still refers to the current dense slots here.
            if (ClassicRules && !benchmark)
            {
                ResolveTransports();
                if (Tick % ClassicSupply.HungerTicks == 0) ResolveSupply();
            }
            if (ClassicRules && !benchmark && hasCasualties) { ResolveSinking(); ResolveMassHealDeaths(); }
            phase?.Invoke("combat-services");
            RetireCasualties();
            if (ClassicRules && !benchmark) { ResolveStrategicServices(); ResolveTribute(); }
            if (Result == MatchResult.Running) { AdvanceTacticalPlans(); AdvanceExplorers(); }
            phase?.Invoke("retirement-tactics");
            if (Fog != null && Tick % WorldFog.RefreshPeriod == 0) RefreshClassicFog();
            phase?.Invoke("fog");
            if (benchmark) return;
            if (ClassicRules)
            {
                if (Tick % ClassicEconomy.ProductionTicks == 0)
                    for (int i = 0; i < settlements.Count; i++)
                        localEconomies[i] = ClassicEconomy.Advance(localEconomies[i], settlements[i].Kind, Tick,
                            LocalResearch(i, "Food Tax") != 0 ? 10 : 0, SettlementPopulationGrowthLimit(i),
                            SettlementStockCapacity(i,true), SettlementStockCapacity(i,false));
            }
            else if (Tick % TicksPerSecond == 0) Produce();
            if (Result == MatchResult.Running && (ClassicRules || Tick % (TicksPerSecond * 5) == 0)) PlanOpponent();
            phase?.Invoke("economy-ai");
        }

        /// <summary>Resolve queued stable IDs at the tick boundary and apply validated orders.</summary>
        private void ApplyOrders()
        {
            foreach (Order order in orders)
            {
                if (order.Kind == OrderKind.CancelRecruit || order.Kind == OrderKind.CancelResearch ||
                    order.Kind == OrderKind.CancelTownAction || order.Kind == OrderKind.CancelShip || order.Kind == OrderKind.CancelRepair)
                { ApplyProductionCancellation(order); continue; }
                if (order.Kind == OrderKind.Recruit)
                {
                    Recruit(order.Faction, order.SettlementId, order.UnitKind, order.ClassId);
                    continue;
                }
                if (order.Kind == OrderKind.Train || order.Kind == OrderKind.StopTraining) { ApplyTrainingOrder(order); continue; }
                if (order.Kind == OrderKind.GroupMarch) { ApplyGroupMarch(order.Faction, order.Members); continue; }
                if (order.Kind == OrderKind.Tactical) { ApplyTacticalOrder(order); continue; }
                if (order.Kind == OrderKind.EngageNow) { ApplyEngageNow(order); continue; }
                if (order.Kind == OrderKind.NeutralAttack) { ApplyNeutralAttack(order); continue; }
                if (order.Kind == OrderKind.GarrisonTransfer) { ApplyGarrisonTransfer(order); continue; }
                if (order.Kind == OrderKind.Capture) { ApplyCaptureOrder(order); continue; }
                if (order.Kind == OrderKind.TeutonRelease) { ApplyTeutonCampExit(order); continue; }
                if (order.Kind == OrderKind.GateMode || order.Kind == OrderKind.StructureRepair || order.Kind == OrderKind.StructureAttack) { ApplyStructureOrder(order); continue; }
                if (order.Kind == OrderKind.BuildCatapult || order.Kind == OrderKind.DisbandCatapult || order.Kind == OrderKind.CatapultAttack || order.Kind == OrderKind.JoinCatapult || order.Kind == OrderKind.CatapultGround || order.Kind == OrderKind.CatapultUnit || order.Kind == OrderKind.CatapultStop) { ApplyCatapultOrder(order); continue; }
                if (order.Kind == OrderKind.BuildShip || order.Kind == OrderKind.ShipMove || order.Kind == OrderKind.ShipAttack || order.Kind == OrderKind.BoardShip || order.Kind == OrderKind.UnloadShip) { ApplyNavalOrder(order); continue; }
                if (order.Kind == OrderKind.CreateCargoBoat) { ApplyCreateCargoBoat(order); continue; }
                if (order.Kind == OrderKind.CreateCargoMule) { ApplyCreateCargoMule(order); continue; }
                if (order.Kind == OrderKind.AnimalFlight) { ApplyAnimalFlight(order); continue; }
                if (order.Kind == OrderKind.Ritual) { ApplyRitual(order); continue; }
                if (order.Kind == OrderKind.HelpSacrifice) { ApplyHelpSacrifice(order); continue; }
                if (order.Kind == OrderKind.CaveTravel) { ApplyCaveTravel(order); continue; }
                if (order.Kind == OrderKind.TownAction) { ApplyTownAction(order); continue; }
                if (order.Kind == OrderKind.Research) { ApplyResearch(order); continue; }
                if (order.Kind == OrderKind.MassHeal || order.Kind == OrderKind.Jupiter) { ApplySacrifice(order); continue; }
                if (order.Kind == OrderKind.VisitRuin) { ApplyRuinOrder(order); continue; }
                if (order.Kind == OrderKind.Heal) { ApplyHealOrder(order); continue; }
                if (order.Kind == OrderKind.Learn) { ApplyLearnOrder(order); continue; }
                if (order.Kind == OrderKind.GlobalRitual) { ApplyGlobalRitual(order); continue; }
                if (order.Kind == OrderKind.OutpostSales || order.Kind == OrderKind.ScoutArea) { ApplyStrategicService(order); continue; }
                if (order.Kind == OrderKind.EnterGarrison || order.Kind == OrderKind.ExitGarrison) { ApplyGarrisonOrder(order); continue; }
                if (order.Kind == OrderKind.Explore) { ApplyExploreOrder(order); continue; }
                if (order.Kind == OrderKind.Diplomacy) { ApplyDiplomacy(order); continue; }
                if (order.Kind == OrderKind.DiplomaticOffer) { ApplyDiplomaticOffer(order); continue; }
                if (order.Kind == OrderKind.DiplomaticPolicy) { ApplyDiplomaticPolicy(order); continue; }
                if (order.Kind == OrderKind.Tribute) { ApplyTribute(order); continue; }
                if ((int)order.Kind >= (int)OrderKind.ItemPickup && (int)order.Kind <= (int)OrderKind.ItemUse) { ApplyItemOrder(order); continue; }
                if ((int)order.Kind >= (int)OrderKind.HeroAttach) { ApplyHeroOrder(order); continue; }
                if (!OwnsLivingUnit(order.Faction, order.UnitId)) continue;
                int slot = unitSlots[order.UnitId];
                UnitState unit = units[slot];
                if (order.Kind == OrderKind.Transport)
                {
                    if (!TryTransportDestination(unit, order.SettlementId, order.TransportAction,out Position cargoEndpoint) ||
                        order.TransportAction==TransportAction.UnloadCargo && unit.CargoGold==0 && unit.CargoFood==0) continue;
                    CancelTactical(unit.Id); SuspendHeroFollow(unit.Id);
                    // Cancellation can update the stored unit (e.g. reveal a ritual participant).
                    unit = units[slot]; unit.TacticalMode = TacticalOrderMode.None;
                    unit.TrainingPartnerId = -1;
                    unit.SquadMoveSpeed = 0;
                    unit.TransportAction = order.TransportAction; unit.TransportSite = order.SettlementId; unit.TransportLoadLimit = order.ExpectedItem; unit.TransportOrigin = unit.Position;
                    unit.Destination = cargoEndpoint;
                    if (routeHints!=null) routeHints[slot]=default;
                    unit.TargetId = -1; unit.AttackWindup = 0; unit.PendingAttackTarget = -1;
                    int index = activeTransports.BinarySearch(unit.Id);
                    if (index < 0) activeTransports.Insert(~index, unit.Id);
                }
                else if (order.Kind == OrderKind.Move)
                {
                    DetachHeroMember(unit.Id);
                    CancelTactical(unit.Id); SuspendHeroFollow(unit.Id);
                    // Cancellation can update the stored unit (e.g. reveal a ritual participant).
                    unit = units[slot]; unit.TacticalMode = TacticalOrderMode.None;
                    unit.TrainingPartnerId = -1;
                    unit.SquadMoveSpeed = 0;
                    unit.TransportAction = TransportAction.None; unit.TransportSite = -1;
                    unit.Destination = order.Destination;
                    unit.TargetId = -1;
                    unit.AttackWindup = 0; unit.PendingAttackTarget = -1;
                    if (ClassicRules && !benchmark) { unit.TacticalMode = TacticalOrderMode.Move; unit.TacticalDestination = order.Destination; }
                }
                else if (TryGetUnit(order.TargetId, out UnitState target) && CanSeeUnit(unit.Faction, target) && IsHostile(unit.Faction, target.Faction))
                {
                    CancelTactical(unit.Id); SuspendHeroFollow(unit.Id);
                    // Cancellation can update the stored unit (e.g. reveal a ritual participant).
                    unit = units[slot]; unit.TacticalMode = TacticalOrderMode.None; unit.TrainingPartnerId = -1; unit.SquadMoveSpeed = 0; unit.TransportAction = TransportAction.None; unit.TransportSite = -1; unit.TargetId = order.TargetId; unit.Destination = target.Position;
                    if (unit.PendingAttackTarget != order.TargetId) { unit.AttackWindup = 0; unit.PendingAttackTarget = -1; }
                }
                units[slot] = unit;
            }
            orders.Clear();
        }

        /// <summary>Recruit a valid unit and charge resources only after a successful spawn.</summary>
        private void Recruit(int faction, int settlementId, UnitKind kind, ClassicUnitClass classId)
        {
            if (ClassicRules)
            {
                if (classId == ClassicUnitClass.Legacy)
                {
                    if (!Balance.CanRecruit(kind)) return;
                    classId = ClassicUnitCatalog.DefaultClass(NationOf(faction), kind);
                }
                if (GetRecruitmentStatus(faction, settlementId, classId) != RecruitmentStatus.Available) return;
                if (InfrastructureEnabled && classId != ClassicUnitClass.Wagon) { BeginRecruitment(faction, settlementId, classId); return; }
                kind = ClassicUnitCatalog.Get(classId).Archetype;
                SettlementState site = settlements[settlementId];
                int offset = nextUnitId % 9;
                Position requested = World.Clamp(new Position(site.Position.X + (faction == 0 ? 1 : -1) * (4000 + offset % 3 * 1000),
                    site.Position.Z + (offset / 3 - 1) * 1400));
                if (!TryLocalRecruitPlacement(site.Position, requested, out Position placement) ||
                    !Spawn(faction, kind, placement, classId)) return;
                localEconomies[settlementId] = ClassicEconomy.Debit(localEconomies[settlementId], ClassicSupply.RecruitmentGold(classId));
                return;
            }
            else if (!Balance.CanRecruit(kind)) return;
            SettlementState home = settlements[faction];
            if (home.Owner != faction) return;
            UnitSpec spec = classId == ClassicUnitClass.Legacy ? Balance.Get(kind) : ClassicUnitCatalog.Spec(classId,NativePlan != null);
            Stock current = stock[faction];
            if (current.Gold < spec.Gold || current.Food < spec.Food) return;
            int slot = nextUnitId % 9;
            int sign = faction == 0 ? 1 : -1;
            if (!Spawn(faction, kind, new Position(home.Position.X + sign * (coastalStarts ? 5000 + slot % 3 * 700 : 6000 + slot % 3 * 1200),
                home.Position.Z + (slot / 3 - 1) * 1400), classId)) return;
            current.Gold -= spec.Gold; current.Food -= spec.Food;
            stock[faction] = current;
        }

        /// <summary>Choose a spawn cell reachable from the site within a bounded local search.</summary>
        private bool TryLocalRecruitPlacement(Position center, Position requested, out Position placement)
        {
            placement = requested;
            if (navigation == null) return true;
            if (!navigation.IsWalkable(center) &&
                (NativePlan == null || !TryNativePlacement(center,center,8000,out center))) return false;
            int size = navigation.CellSizeMillimeters;
            int radius = 8000 / size;
            int cx = World.XCell(center.X, size);
            int cz = World.ZCell(center.Z, size);
            int width = radius * 2 + 1;
            var seen = new bool[width * width];
            var queue = new int[seen.Length];
            int head = 0, tail = 0, origin = radius * width + radius;
            queue[tail++] = origin; seen[origin] = true;
            long best = long.MaxValue;
            while (head < tail)
            {
                int cell = queue[head++];
                int x = cell % width, z = cell / width;
                Position candidate = navigation.GetCellCenter(cx + x - radius, cz + z - radius);
                long distance = candidate.DistanceSquared(requested);
                if (distance < best) { best = distance; placement = candidate; }
                for (int d = 0; d < 4; d++)
                {
                    int nx = x + (d == 0 ? -1 : d == 1 ? 1 : 0);
                    int nz = z + (d == 2 ? -1 : d == 3 ? 1 : 0);
                    if ((uint)nx >= (uint)width || (uint)nz >= (uint)width) continue;
                    int next = nz * width + nx;
                    int wx = cx + nx - radius, wz = cz + nz - radius;
                    if (seen[next] || (uint)wx >= (uint)navigation.WidthCells ||
                        (uint)wz >= (uint)navigation.DepthCells || navigation.IsBlocked(wx, wz)) continue;
                    seen[next] = true; queue[tail++] = next;
                }
            }
            return best != long.MaxValue;
        }

        /// <summary>Resolve targets and waypoints before advancing and publishing the movement snapshot.</summary>
        private void MoveUnits()
        {
            // The first deferred request starts the next tick, preventing permanent starvation.
            // All positions still come from the same snapshot, independent of traversal order.
            navigation?.BeginTick(); waterNavigation?.BeginTick();
            gateApproachUnits.Clear();
            heroPursuitVisibility.Clear();
            int count = units.Count;
            int first = count == 0 ? 0 : routeCursor % count, firstDeferred = -1;
            for (int offset = 0; offset < count; offset++)
            {
                int i = (first + offset) % count;
                UnitState unit = units[i];
                if (IsFlyingAnimal(unit.ClassId))
                { movementInput[i] = new MovementInput { From = unit.Position, To = unit.Destination, Speed = unit.OnField ? GetUnitSpec(unit).Speed : 0 }; continue; }
                if (waterNavigation != null && IsWaterUnit(unit.ClassId)) { PrepareNavalMovement(i,unit); continue; }
                int speed = 0;
                if (unit.OnField)
                {
                    UnitSpec spec = GetUnitSpec(unit);
                    speed = unit.AttackWindup > 0 || InStructureAttackRange(unit) ? 0 : unit.SquadMoveSpeed > 0 ? Math.Min(spec.Speed, unit.SquadMoveSpeed) : spec.Speed;
                    if (unit.TacticalMode == TacticalOrderMode.StandGround && unit.RitualHidden)
                    {
                        unit.TargetId = unit.PendingAttackTarget = -1;
                        unit.AttackWindup = 0; unit.Destination = unit.TacticalDestination;
                        speed = spec.Speed;
                    }
                    if (unit.TargetId >= 0)
                    {
                        if (!TryGetUnit(unit.TargetId, out UnitState target) || !CanSeeUnit(unit.Faction, target) || !IsHostile(unit.Faction, target.Faction) ||
                            unit.TacticalMode == TacticalOrderMode.StandGround && !InsideGuardArea(unit, target) ||
                            (unit.TacticalMode == TacticalOrderMode.AttackMove || unit.TacticalMode == TacticalOrderMode.Patrol ||
                             unit.TacticalMode == TacticalOrderMode.Engage) && !AutonomousPursuitInSight(unit, target))
                        {
                            if (unit.PendingAttackTarget == unit.TargetId)
                            { unit.AttackWindup = 0; unit.PendingAttackTarget = -1; speed = unit.SquadMoveSpeed > 0 ? Math.Min(spec.Speed, unit.SquadMoveSpeed) : spec.Speed; }
                            unit.TargetId = -1;
                            // Pursue only the last observed location, never a hidden or retired target.
                            if (Fog == null) unit.Destination = unit.Position;
                            EndTacticalPursuit(ref unit);
                            if (unit.TacticalMode == TacticalOrderMode.StandGround)
                            { unit.AttackWindup = 0; unit.PendingAttackTarget = -1; speed = spec.Speed; }
                        }
                        else
                        {
                            unit.Destination = target.Position;
                            if (unit.Position.DistanceSquared(target.Position) <= (long)spec.Range * spec.Range &&
                                (!ClassicRules || HasClassicStrikePath(unit,target)))
                                speed = 0;
                        }
                    }
                    units[i] = unit;
                }
                Position routingGoal = unit.Destination, waypoint = routingGoal;
                if (speed > 0 && navigation != null &&
                    !navigation.TryGetWaypointForTick(unit.Position, routingGoal, unit.Id, ref routeHints[i], out waypoint, out bool deferred, ClassicRules && !benchmark))
                {
                    bool resolved = false;
                    if (!deferred && ClassicRules && !benchmark &&
                        TryAutomaticGateApproach(unit.Faction, unit.Position, routingGoal, out Position approach))
                    {
                        routingGoal = approach;
                        gateApproachUnits.Add(unit.Id);
                        resolved = navigation.TryGetWaypointForTick(unit.Position, routingGoal, unit.Id, ref routeHints[i], out waypoint, out deferred, true);
                    }
                    if (!resolved)
                    {
                        speed = 0;
                        if (deferred && firstDeferred < 0) firstDeferred = i;
                    }
                }
                // Generated land grids use reference speed; custom test grids may explicitly supply a profile.
                if (navigation != null && speed > 0) speed = navigation.ScaleSpeed(unit.Position, speed);
                // Rounding near a corner can make a cached direct segment unsafe. Fall back immediately.
                if (navigation != null && speed > 0 && routeHints[i].Valid && (routeHints[i].Direct || routeHints[i].Smoothed) &&
                    !navigation.CanTraverse(unit.Position, MovementKernel.Advance(new MovementInput { From = unit.Position, To = waypoint, Speed = speed })))
                {
                    routeHints[i] = default;
                    if (!navigation.TryGetWaypointForTick(unit.Position, routingGoal, unit.Id, ref routeHints[i], out waypoint, out bool deferredFallback))
                    {
                        speed = 0;
                        if (deferredFallback && firstDeferred < 0) firstDeferred = i;
                    }
                }
                movementInput[i] = new MovementInput { From = unit.Position, To = waypoint, Speed = speed };
            }

            routeCursor = firstDeferred >= 0 ? firstDeferred : count == 0 ? 0 : (first + 1) % count;
            CoordinateFormationMarches();
            movement.Execute(movementInput, movementOutput, units.Count);
            if (ClassicRules) avoidance?.ResolveClassic(units, movementInput, movementOutput, navigation, Tick, NativePlan != null);
            else avoidance?.Resolve(units, movementOutput, navigation, Tick);

            // Phase 2 publishes all positions together. No backend can modify the authoritative list.
            for (int i = 0; i < units.Count; i++)
            {
                UnitState unit = units[i];
                Position next = movementOutput[i];
                if (unit.Alive)
                {
                    // Preserve terrain and dynamic obstacle safety without testing other soldiers.
                    NavigationGrid movementGrid = IsFlyingAnimal(unit.ClassId) ? null : IsWaterUnit(unit.ClassId) ? waterNavigation : navigation;
                    if (ClassicRules && movementGrid != null && !next.Equals(unit.Position) &&
                        !movementGrid.CanTraverse(unit.Position, next)) next = unit.Position;
                    int before = World.ChunkAt(unit.Position), after = World.ChunkAt(next);
                    if (after < 0) throw new InvalidOperationException("Movement backend returned an out-of-world position.");
                    if (before != after)
                    {
                        chunkPopulation[before * PlayerCount + unit.Faction]--;
                        chunkPopulation[after * PlayerCount + unit.Faction]++;
                    }
                }
                unit.Position = next;
                units[i] = unit;
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            try { movement.Dispose(); }
            finally { classicAttackAudio = null; followingHeroes.Clear(); followingMembers.Clear(); dirtyHeroFormations.Clear(); tacticalPlans.Clear(); tacticalOwners.Clear(); formationMarches.Clear(); marchOwners.Clear(); heroSquads.Clear(); pendingHeroAttachments.Clear(); protectionOrders.Clear(); lastHeroThreat.Clear(); firstStrikeHistory.Clear(); activeTraining.Clear(); unitSlots.Clear(); if (!ReferenceEquals(movement, units)) units.Dispose(); }
        }

        /// <summary>Accumulate simultaneous damage and record casualties for post-capture retirement.</summary>
        private void ResolveCombat()
        {
            Array.Clear(damage, 0, units.Count);
            if (ClassicRules)
            {
                classicHits.Clear(); heroSightTargets.Clear();
                HeroSightScansLastTick = HeroSightObserversLastTick = 0;
            }
            for (int i = 0; i < units.Count; i++)
            {
                UnitState unit = units[i];
                if (!unit.OnField) continue;
                if (unit.Cooldown > 0) unit.Cooldown--;
                if (ClassicRules)
                {
                    ResolveClassicAttack(i, ref unit);
                    units[i] = unit;
                    continue;
                }
                if (unit.Cooldown == 0)
                {
                    UnitSpec spec = Balance.Get(unit.Kind);
                    int target = FindEnemy(unit, spec.Range);
                    if (target >= 0)
                    {
                        int hit = spec.Damage;
                        if (unit.Kind == UnitKind.Spearman && units[target].Kind == UnitKind.Cavalry) hit *= 2;
                        damage[target] += hit;
                        unit.Cooldown = CombatPeriod;
                    }
                }
                units[i] = unit;
            }
            if (ClassicRules && classicHits.Count > 0) FinishClassicHits();
            // Apply all hits after target acquisition to prevent first-iteration kill advantage.
            for (int i = 0; i < units.Count; i++)
            {
                if (damage[i] == 0) continue;
                UnitState unit = units[i];
                bool wasAlive = unit.Alive;
                if (unit.TrainingPartnerId >= 0) unit.Destination = unit.Position;
                unit.TrainingPartnerId = -1;
                unit.Health = Math.Max(0, unit.Health - damage[i]);
                if (wasAlive && !unit.Alive)
                {
                    hasCasualties = true;
                    living[unit.Faction]--;
                    chunkPopulation[World.ChunkAt(unit.Position) * PlayerCount + unit.Faction]--;
                }
                units[i] = unit;
            }
            if (ClassicRules) { ApplyClassicRewards(); ResolveTraining(); }
        }

        /// <summary>Schedule and resolve one committed attack at a fixed action tick.
        /// Target loss cancels the hit, while simultaneous damage is still applied after the scan.</summary>
        private void ResolveClassicAttack(int attackerSlot, ref UnitState unit)
        {
            if (!ClassicCombat.CanAttack(unit.ClassId) || HasExclusiveStructureAttack(unit.Id) || neutralAttackOrders.ContainsKey(unit.Id)) return;
            if (IsLifecycleCombatSuppressed(unit.Id)) { unit.AttackWindup = 0; unit.PendingAttackTarget = -1; return; }
            UnitSpec spec = GetUnitSpec(unit);
            // HERO_IDLE searches armed targets in army sight. Explicit orders and
            // concealed commanders remain authoritative; stagger the periodic search.
            if (!benchmark && unit.TargetId<0 && unit.AttackWindup==0 &&
                !unit.RitualHidden && unit.TrainingPartnerId<0 && !tacticalOwners.ContainsKey(unit.Id) &&
                !captureOrders.ContainsKey(unit.Id) && !entryOrders.ContainsKey(unit.Id) && !caveTravelOwners.ContainsKey(unit.Id) &&
                !IsChannelingRitual(unit.Id) && !learnOrders.ContainsKey(unit.Id) && !ruinOrders.ContainsKey(unit.Id) &&
                (unit.TacticalMode==TacticalOrderMode.None || unit.TacticalMode==TacticalOrderMode.Move) &&
                unit.Position.Equals(unit.Destination) && !structureAttacks.ContainsKey(unit.Id) &&
                unit.TransportAction==TransportAction.None && !pendingHeroAttachments.ContainsKey(unit.Id) &&
                !protectionOrders.ContainsKey(unit.Id))
            {
                int defensiveTarget=-1;
                if (RecentlyAttacked(unit.Id,5*TicksPerSecond,out int attacker,out _) && TryGetUnit(attacker,out var aggressor) &&
                    IsHostile(unit.Faction,aggressor.Faction) && HasNativeAttackValue(aggressor) && CanSeeUnit(unit.Faction,aggressor) &&
                    (unit.ClassId == ClassicUnitClass.Hero ? HeroPursuitInSight(unit.Id,aggressor) : WithinTacticalSight(unit,aggressor)))
                    defensiveTarget=attacker;
                else if ((Tick+(long)unit.Id)%5==0)
                {
                    int candidateSlot=unit.ClassId==ClassicUnitClass.Hero ?
                        FindHeroSightTarget(unit.Id,true) : FindEnemy(unit,TacticalSight(unit),true);
                    if (candidateSlot>=0) defensiveTarget=units[candidateSlot].Id;
                }
                if (defensiveTarget>=0 && TryGetUnit(defensiveTarget,out UnitState defense))
                {
                    unit.TacticalMode=TacticalOrderMode.Engage;
                    unit.TargetId=defense.Id;
                    unit.Destination=defense.Position;
                    unit.SquadMoveSpeed=0;
                }
            }
            // Move ignores hostiles until arrival; guards can strike while pursuing inside their anchor radius.
            bool guard = unit.TacticalMode == TacticalOrderMode.StandGround;
            // UNIT_STAND_POSITION waits while concealed rather than revealing itself.
            if (guard && unit.RitualHidden)
            {
                unit.AttackWindup = 0; unit.PendingAttackTarget = -1;
                unit.TargetId = -1; unit.Destination = unit.TacticalDestination;
                return;
            }
            // UNIT_ATTACK queues Engage on target loss. Existing user-queued steps
            // and coordinated hero reassembly remain authoritative.
            if (unit.TacticalMode == TacticalOrderMode.AttackTarget && unit.TargetId < 0 &&
                unit.AttackWindup == 0 && CanResumeOrdinaryEngage(unit.Id))
            {
                int next = FindEnemy(unit, TacticalSight(unit));
                if (next >= 0)
                {
                    unit.TacticalMode = TacticalOrderMode.Engage;
                    unit.TargetId = units[next].Id; unit.Destination = units[next].Position;
                }
            }
            if ((unit.TacticalMode == TacticalOrderMode.Move || guard && unit.TargetId < 0) && !unit.Position.Equals(unit.TacticalDestination))
            {
                unit.AttackWindup = 0; unit.PendingAttackTarget = -1;
                return;
            }
            if ((unit.TacticalMode == TacticalOrderMode.AttackMove || unit.TacticalMode == TacticalOrderMode.Patrol ||
                unit.TacticalMode == TacticalOrderMode.Engage) && unit.TargetId < 0)
            {
                int nearby;
                if (unit.TacticalMode == TacticalOrderMode.Engage)
                {
                    int commander = EngageCommander(unit);
                    // An idle hero's implicit Engage is the continuation of HERO_IDLE,
                    // not the explicit Engage command, and must keep its armed-target policy.
                    bool implicitHero = unit.ClassId==ClassicUnitClass.Hero && commander==unit.Id &&
                        !tacticalOwners.ContainsKey(unit.Id);
                    nearby = commander >= 0 ? FindHeroSightTarget(commander, implicitHero) : FindEnemy(unit, TacticalSight(unit));
                }
                else if (TryCoordinatedAdvance(unit, out int advanceHero))
                    nearby = (Tick + (long)advanceHero) % 5 == 0 ? FindHeroSightTarget(advanceHero, true) :
                        unit.Cooldown == 0 ? FindEnemy(unit, spec.Range, true) : -1;
                else
                    nearby = (Tick + unit.Id) % 5 == 0 ? FindEnemy(unit, TacticalSight(unit)) : unit.Cooldown == 0 ? FindEnemy(unit, spec.Range) : -1;
                if (nearby >= 0) { unit.TargetId = units[nearby].Id; unit.Destination = units[nearby].Position; }
                else if (unit.ClassId==ClassicUnitClass.Hero && unit.TacticalMode==TacticalOrderMode.Engage &&
                    !tacticalOwners.ContainsKey(unit.Id) && unit.AttackWindup==0)
                {
                    unit.TacticalMode=TacticalOrderMode.None;
                    unit.Destination=unit.TacticalDestination=unit.Position;
                    if (followingHeroes.Contains(unit.Id)) dirtyHeroFormations.Add(unit.Id);
                }
            }
            if (unit.AttackWindup > 0)
            {
                if (--unit.AttackWindup == 0)
                {
                    if (unitSlots.TryGetValue(unit.PendingAttackTarget, out int slot))
                    {
                        UnitState target = units[slot];
                        if (target.Alive && IsHostile(unit.Faction, target.Faction) && CanSeeUnit(unit.Faction, target) &&
                            target.OnField && WithinCommittedStrikeReach(unit, target, spec.Range) &&
                            HasClassicStrikePath(unit,target) &&
                            (!guard || InsideGuardArea(unit, target)))
                            RecordClassicStrike(attackerSlot, ref unit, slot, target);
                    }
                    unit.PendingAttackTarget = -1;
                }
                return;
            }
            // Native melee guards look around their original position, not around the moving soldier.
            // Ranged guards stay at the anchor. Reuse the same query result for a possible immediate strike.
            int candidate = -1;
            bool searchedGuard = guard && unit.TargetId < 0 && !IsRangedGuard(unit);
            if (searchedGuard && (unit.Cooldown == 0 || (Tick + (long)unit.Id) % 5 == 0))
            {
                UnitState anchor = unit;
                anchor.Position = unit.TacticalDestination;
                candidate = FindEnemy(anchor, GuardRadiusForWorld);
                if (candidate >= 0 && unit.Position.DistanceSquared(units[candidate].Position) > (long)spec.Range * spec.Range)
                {
                    unit.TargetId = units[candidate].Id;
                    unit.Destination = units[candidate].Position;
                    unit.SquadMoveSpeed = 0;
                    return;
                }
            }
            if (unit.Cooldown != 0) return;
            if (unit.TacticalMode == TacticalOrderMode.AttackTarget || unit.TacticalMode == TacticalOrderMode.AttackMove || unit.TacticalMode == TacticalOrderMode.Patrol ||
                unit.TacticalMode == TacticalOrderMode.Engage || guard && unit.TargetId >= 0)
            {
                if (!unitSlots.TryGetValue(unit.TargetId, out candidate) || !CanSeeUnit(unit.Faction, units[candidate]) || !IsHostile(unit.Faction, units[candidate].Faction) || unit.Position.DistanceSquared(units[candidate].Position) > (long)spec.Range * spec.Range) return;
            }
            else if (!searchedGuard)
            {
                bool idleHero=!benchmark && unit.ClassId==ClassicUnitClass.Hero &&
                    unit.TacticalMode==TacticalOrderMode.None && unit.TargetId<0 && !tacticalOwners.ContainsKey(unit.Id);
                if (idleHero && unit.RitualHidden) return;
                candidate = FindEnemy(unit,spec.Range,idleHero);
            }
            if (candidate < 0 || guard && !InsideGuardArea(unit, units[candidate]) || !HasClassicStrikePath(unit,units[candidate])) return;
            unit.RitualHidden = false;
            hiddenOwners.Remove(unit.Id);
            if (unit.TrainingPartnerId >= 0) unit.Destination = unit.Position;
            unit.TrainingPartnerId = -1;
            unit.PendingAttackTarget = units[candidate].Id;
            unit.AttackWindup = ClassicCombat.ActionFor(unit.ClassId);
            unit.Cooldown = ClassicCombat.PeriodFor(unit.ClassId);
        }

        /// <summary>Authored land melee strikes may not pass through a closed gate or an impassable terrain segment.
        /// Ranged strikes retain their source-independent trajectory model.</summary>
        private bool HasClassicStrikePath(UnitState attacker,UnitState target) =>
            NativePlan==null || navigation==null || IsWaterUnit(attacker.ClassId) ||
            IsWaterUnit(target.ClassId) || IsFlyingAnimal(target.ClassId) ||
            ClassicUnitCatalog.Get(attacker.ClassId).Range>=100 ||
            navigation.HasDirectRoute(attacker.Position,target.Position);

        /// <summary>A committed strike may land on a target that moved during the action animation.
        /// Bound the reach by the target's normal travel budget; holder transitions, visibility and hostility
        /// are still revalidated by the caller. This is a conservative candidate, not native Attack internals.</summary>
        internal bool WithinCommittedStrikeReach(UnitState attacker, UnitState target, int range)
        {
            long reach = (long)range + (long)GetUnitSpec(target).Speed * ClassicCombat.ActionFor(attacker.ClassId);
            return attacker.Position.DistanceSquared(target.Position) <= reach * reach;
        }

        /// <summary>Resolve active cargo orders in stable-ID order; dead, cancelled or captured destinations never transfer.</summary>
        private void ResolveTransports()
        {
            while (cargoRetirements.Count > 0 && (long)Tick - cargoRetirements.Peek().Tick > 5)
                recentCargoRetirements.Remove(cargoRetirements.Dequeue().Id);
            for (int i = 0; i < activeTransports.Count;)
            {
                int id = activeTransports[i];
                if (!unitSlots.TryGetValue(id, out int slot) || !units[slot].Alive ||
                    units[slot].TransportAction == TransportAction.None)
                { automaticTributeCarriers.Remove(id); activeTransports.RemoveAt(i); continue; }
                UnitState mule = units[slot];
                int siteId = mule.TransportSite;
                bool owned = TryTransportDestination(mule, siteId, mule.TransportAction,out Position arrival);
                if (!owned && automaticTributeCarriers.Contains(id) && mule.ClassId == ClassicUnitClass.Wagon &&
                    (uint)siteId < (uint)settlements.Count && ValidPlayer(settlements[siteId].Owner) &&
                    !IsEliminated(settlements[siteId].Owner) && !IsHostile(mule.Faction,settlements[siteId].Owner))
                { i++; continue; } // A temporary blocked access cell does not abandon the paid delivery.
                if (owned)
                {
                    if (!HasReachedCargoDestination(mule.Position,arrival,mule.ClassId==ClassicUnitClass.ShipS ? waterNavigation : navigation,NativePlan!=null))
                    {
                        if (!mule.Destination.Equals(arrival))
                        {
                            mule.Destination=arrival; units[slot]=mule;
                            if (routeHints!=null) routeHints[slot]=default;
                        }
                        i++; continue;
                    }
                }
                int transferred = 0;
                bool unloading = ClassicSupply.IsUnload(mule.TransportAction);
                if (owned)
                {
                    SettlementEconomy site = localEconomies[siteId];
                    transferred = mule.TransportAction==TransportAction.UnloadCargo
                        ? ClassicSupply.DeliverCargo(ref site,ref mule,SettlementStockCapacity(siteId,true),SettlementStockCapacity(siteId,false))
                        : ClassicSupply.Transfer(ref site, ref mule, mule.TransportAction, SettlementStockCapacity(siteId, mule.TransportAction == TransportAction.UnloadGold || mule.TransportAction == TransportAction.LoadGold),
                        mule.TransportLoadLimit > 0 ? mule.TransportLoadLimit : LargeCargoLoad);
                    localEconomies[siteId] = site;
                }
                mule.TransportAction = TransportAction.None; mule.TransportSite = -1; mule.TransportLoadLimit = 0;
                mule.Destination = owned && !unloading ? mule.TransportOrigin : mule.Position;
                mule.TransportOrigin = default;
                units[slot] = mule;
                activeTransports.RemoveAt(i);
                bool automatic = automaticTributeCarriers.Remove(id);
                // ShipS inherits Wagon.unload in the original class hierarchy. Preserve overflow and no-op orders.
                if (owned && unloading && transferred > 0 && (automatic || mule.ClassId == ClassicUnitClass.Wagon || mule.ClassId == ClassicUnitClass.ShipS) && mule.CargoGold == 0 && mule.CargoFood == 0)
                {
                    recentCargoRetirements.Add(id);
                    cargoRetirements.Enqueue((id, Tick));
                    DamageItemTarget(id, int.MaxValue);
                }
            }
        }

        /// <summary>Refill and advance individual food on fixed intervals; legacy benchmarks are unaffected.</summary>
        private void ResolveSupply()
        {
            bool meal = Tick % ClassicSupply.MealTicks == 0;
            for (int i = 0; i < units.Count; i++)
            {
                UnitState unit = units[i];
                if (!unit.Alive) continue;
                int capacity = ClassicSupply.FoodCapacity(unit.ClassId);
                if (capacity == 0) continue;
                // Refill before a meal or when empty, using only existing friendly local resources.
                if (unit.Food < capacity && (meal || unit.Food == 0))
                {
                    int siteId = FindFoodSettlement(unit);
                    if (siteId >= 0)
                    {
                        SettlementEconomy site = localEconomies[siteId];
                        int amount = Math.Min(capacity - unit.Food, site.Food);
                        unit.Food += amount; site.Food -= amount; localEconomies[siteId] = site;
                    }
                    if (unit.Food < capacity)
                    {
                        int slot = FindFoodMule(unit);
                        if (slot >= 0)
                        {
                            UnitState mule = units[slot];
                            int amount = Math.Min(capacity - unit.Food, mule.CargoFood);
                            mule.CargoFood -= amount; unit.Food += amount; units[slot] = mule;
                        }
                    }
                }
                ClassicSupply.Advance(ref unit, GetUnitSpec(unit).Health, meal);
                units[i] = unit;
            }
        }

        private int[] townSupplyRadius;
        /// <summary>Cache the local settlement footprint, not its entire strategic territory.</summary>
        private int SupplyRadiusAt(int site)
        {
            if (!IsTownHall(settlements[site].Kind)) return ClassicSupply.SupplyRadius;
            if (townSupplyRadius == null)
            {
                townSupplyRadius = new int[settlements.Count];
                for (int i=0;i<settlements.Count;i++)
                    townSupplyRadius[i] = IsTownHall(settlements[i].Kind) ? 12000 : ClassicSupply.SupplyRadius;
                foreach (var structure in structures)
                    if ((uint)structure.Site < (uint)settlements.Count && IsTownHall(settlements[structure.Site].Kind))
                        townSupplyRadius[structure.Site] = Math.Max(townSupplyRadius[structure.Site],
                            (int)Math.Ceiling(Math.Sqrt(structure.Position.DistanceSquared(settlements[structure.Site].Position))) + ClassicSupply.SupplyRadius);
            }
            return townSupplyRadius[site];
        }

        /// <summary>Choose the closest stocked friendly settlement within its local footprint and supply buffer.</summary>
        private int FindFoodSettlement(UnitState unit)
        {
            int mask = SupplyMask(unit.Faction);
            int result = -1;
            long best = long.MaxValue;
            if (unit.HolderSite > 0)
            {
                int held = unit.HolderSite - 1;
                if ((uint)held < (uint)settlements.Count && settlements[held].Owner >= 0 &&
                    (mask & (1 << settlements[held].Owner)) != 0 && localEconomies[held].Food > 0) return held;
            }
            for (int i = 0; i < settlements.Count; i++)
            {
                if (settlements[i].Owner < 0 || (mask & (1 << settlements[i].Owner)) == 0 || localEconomies[i].Food <= 0) continue;
                long distance = unit.Position.DistanceSquared(settlements[i].Position);
                int radius = SupplyRadiusAt(i);
                if (distance > (long)radius * radius || distance > best || (distance == best && result >= 0)) continue;
                result = i; best = distance;
            }
            return result;
        }

        /// <summary>Find a stocked friendly mule; the reference scan uses the same distance and ID tie break.</summary>
        private int FindFoodMule(UnitState unit)
        {
            int mask = SupplyMask(unit.Faction);
            if (useSpatialGrid) return grid.FindFoodMule(units, unit, ClassicSupply.SupplyRadius, mask);
            int result = -1;
            long best = (long)ClassicSupply.SupplyRadius * ClassicSupply.SupplyRadius;
            for (int i = 0; i < units.Count; i++)
            {
                UnitState mule = units[i];
                if (!mule.OnField || (mask & (1 << mule.Faction)) == 0 || mule.ClassId != ClassicUnitClass.Wagon || mule.CargoFood <= 0) continue;
                long distance = mule.Position.DistanceSquared(unit.Position);
                if (distance > best || (distance == best && result >= 0 && mule.Id >= units[result].Id)) continue;
                result = i; best = distance;
            }
            return result;
        }

        /// <summary>Reclaim dead dense slots after all consumers of the combat grid have finished.</summary>
        private void RetireCasualties()
        {
            if (!hasCasualties) return;
            hasCasualties = false;
            for (int i = units.Count - 1; i >= 0; i--)
            {
                UnitState unit = units[i];
                if (unit.Alive) continue;
                RecordUnitCasualtyVisual(unit);
                RetireCommandedTeuton(unit.Id);
                populationArrivals.Remove(unit.Id);
                nativeUnitVisualClasses.Remove(unit.Id);
                int last = units.Count - 1;
                CancelTactical(unit.Id); automaticTributeCarriers.Remove(unit.Id);
                RetireHeroLinks(unit.Id); RetireVehicleMember(unit);
                if (unit.ClassId == ClassicUnitClass.Hero)
                { CancelHeroAttachments(unit.Id, -1); }
                lastHeroThreat.Remove(unit.Id);
                if (unit.HolderSite > 0) garrisons[unit.HolderSite - 1].Remove(unit.Id);
                if (InfrastructureEnabled && unit.ClassId == ClassicUnitClass.RLiberatus) bestLiberatus[unit.Faction] = Math.Max(bestLiberatus[unit.Faction], ClassicProgression.Level(unit.Experience));
                MarkWildlifeDeath(unit); RetireItems(unit); captureOrders.Remove(unit.Id);
                firstStrikeHistory.Remove(unit.Id);
                unitSlots.Remove(unit.Id);
                if (i != last)
                {
                    unitSlots[units[last].Id] = i;
                    if (routeHints != null) routeHints[i] = routeHints[last];
                    if (routeCursor == last) routeCursor = i;
                }
                if (routeHints != null) routeHints[last] = default;
                units.RemoveAtSwap(i);
            }
        }

        /// <summary>Find a target dense slot, breaking equal-distance ties by permanent ID.</summary>
        internal static bool HasNativeAttackValue(UnitState unit) => unit.ClassId == ClassicUnitClass.Legacy ?
            Balance.Get(unit.Kind).Damage > 0 : ClassicUnitCatalog.Get(unit.ClassId).MaxAttack > 0;

        private int FindEnemy(UnitState source, int range, bool combatOnly = false)
        {
            long best = (long)range * range;
            if (unitSlots.TryGetValue(source.TargetId, out int targetSlot))
            {
                UnitState explicitTarget = units[targetSlot];
                if (explicitTarget.Alive && IsHostile(source.Faction, explicitTarget.Faction) &&
                    (!ClassicRules || CanSeeUnit(source.Faction, explicitTarget)) && (!combatOnly || HasNativeAttackValue(explicitTarget)) &&
                    source.Position.DistanceSquared(explicitTarget.Position) <= best) return targetSlot;
            }
            if (useSpatialGrid) return grid.FindEnemy(units, source, range, ClassicRules ? Fog : null, hostileMask: HostileMask(source.Faction), combatOnly: combatOnly);
            int result = -1;
            for (int i = 0; i < units.Count; i++)
            {
                UnitState target = units[i];
                if (!target.OnField || !IsHostile(source.Faction, target.Faction) || (ClassicRules && !CanSeeUnit(source.Faction, target)) ||
                    combatOnly && !HasNativeAttackValue(target)) continue;
                long distance = source.Position.DistanceSquared(target.Position);
                if (distance <= best && (result < 0 || distance < best || target.Id < units[result].Id))
                {
                    best = distance; result = i;
                }
            }
            return result;
        }

        private void CaptureSettlements()
        {
            for (int i = 0; i < settlements.Count; i++)
            {
                SettlementState settlement = settlements[i];
                int presence = useSpatialGrid ? grid.Presence(units, settlement.Position, CaptureRadius) : 0;
                if (!useSpatialGrid)
                for (int j = 0; j < units.Count; j++)
                {
                    UnitState unit = units[j];
                    if (unit.Alive && unit.ClassId != ClassicUnitClass.Wagon && unit.Position.DistanceSquared(settlement.Position) <= (long)CaptureRadius * CaptureRadius)
                        presence |= 1 << unit.Faction;
                    if (presence == 3) break;
                }
                int attacker = presence == 1 ? 0 : presence == 2 ? 1 : -1;
                if (attacker < 0 || attacker == settlement.Owner)
                {
                    settlement.CaptureFaction = -1; settlement.CaptureTicks = 0;
                }
                else
                {
                    if (attacker != settlement.CaptureFaction) settlement.CaptureTicks = 0;
                    settlement.CaptureFaction = attacker;
                    if (++settlement.CaptureTicks >= CaptureDuration)
                    {
                        settlement.Owner = attacker; settlement.CaptureTicks = 0; settlement.CaptureFaction = -1;
                    }
                }
                settlements[i] = settlement;
                Territories.UpdateControl(i, settlement.Owner, presence == 3 || settlement.CaptureTicks > 0);
            }
            bool lost = settlements[0].Owner != 0, won = settlements[1].Owner != 1;
            if (lost || won)
                Result = lost && won ? MatchResult.Draw : lost ? MatchResult.PlayerDefeat : MatchResult.PlayerVictory;
        }

        private void Produce()
        {
            for (int i = 0; i < settlements.Count; i++)
            {
                SettlementState settlement = settlements[i];
                if (settlement.Owner < 0) continue;
                Stock current = stock[settlement.Owner];
                current.Gold = Math.Min(StockLimit, current.Gold + (settlement.Kind == SettlementKind.City ? 12 : settlement.Fortress ? 4 : 7));
                current.Food = Math.Min(StockLimit, current.Food + (settlement.Kind == SettlementKind.City ? 12 : settlement.Fortress ? 5 : 10));
                stock[settlement.Owner] = current;
            }
        }

        /// <summary>Queue the scripted opponent orders using stable IDs after casualty retirement.</summary>
        private void PlanOpponent()
        {
            if (ClassicRules)
            {
                for (int faction = 1; faction < PlayerCount; faction++)
                {
                    var profile = ClassicAiProfile.For(aiDifficulties[faction]);
                    if (IsEliminated(faction)) continue;
                    // Keep Classic scheduling unchanged; distribute the experimental larger roster over deterministic phases.
                    int phase=PlayerCount>MaximumPlayers?faction:0;
                    if (InfrastructureEnabled && (Tick+phase) % (profile.EconomyMilliseconds * TicksPerSecond / 1000) == 0)
                        PlanAiSettlementEconomy(faction);
                    if ((Tick+phase) % profile.PlannerIntervalTicks == 0) PlanClassicOpponent(faction);
                }
                return;
            }
            // A simple scripted baseline, not the final strategic AI.
            if (LivingCount(1) < 14) QueueRecruit(1, (UnitKind)((Tick / 100) % 4));
            Position goal = Fog == null ? settlements[0].Position : new Position(-World.HalfWidth / 2,
                ((Tick / (TicksPerSecond * 5)) % 5 - 2) * (World.HalfDepth / 3));
            if (Fog != null && TryGetKnownSettlement(1, 0, out SettlementState home, out _) && home.Owner != 1) goal = home.Position;
            if (Fog != null && navigation != null && navigation.TryFindPlacement(goal, 0, out Position scouting)) goal = scouting;
            for (int i = 2; i < settlements.Count; i++)
            {
                if (TryGetKnownSettlement(1, i, out SettlementState known, out _) && known.Owner != 1)
                {
                    goal = known.Position; break;
                }
            }
            int slot = 0;
            for (int i = 0; i < units.Count; i++)
            {
                UnitState unit = units[i];
                if (!unit.Alive || unit.Faction != 1 || unit.ClassId == ClassicUnitClass.Wagon) continue;
                // Keep a small initial reserve near the home fortress.
                if (slot++ < 2) continue;
                QueueMove(1, unit.Id, new Position(goal.X + ((slot % 3) - 1) * 1200, goal.Z + ((slot % 5) - 2) * 1000));
            }
        }
    }
}
