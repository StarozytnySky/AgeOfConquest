using System;
using System.Collections.Generic;
using Aoc.Simulation;
using Aoc.Jobs;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

using Unity.Scripting.LifecycleManagement;

namespace Aoc.Prototype
{
    /// <summary>Temporary presentation and controls for the fixed-tick sandbox.</summary>
    public sealed partial class PrototypeView : MonoBehaviour
    {
        [SerializeField] private Shader prototypeShader;
        [SerializeField] private bool useBurstMovement;
        [SerializeField] private bool useEcsMovement;
        [SerializeField] private bool useNavigation = true;
        [SerializeField] private bool useEcsUnitStorage;
        [SerializeField] private bool useEntitiesGraphics;
        [SerializeField] private bool useClassicSprites = true;
        [SerializeField] private int startingPopulation = ClassicEconomy.DefaultPopulation;
        [SerializeField] private bool useClassicRules; // Direct developer fixtures remain legacy unless explicitly enabled.
        [SerializeField] private bool useClassicFoliage = true;
        [SerializeField] private bool useLocalClassicTerrain;
        [SerializeField] private bool useLocalCameraProfile;
        [SerializeField] private bool fidelityFixture, freezeFidelityFixture;
        [SerializeField, Range(20f,80f)] private float classicPitch = ClassicCameraRig.Pitch;
        [SerializeField, Range(-180f,180f)] private float classicYaw = ClassicCameraRig.Yaw;
        [SerializeField, Range(ClassicCameraRig.MinimumZoom,ClassicCameraRig.MaximumZoom)] private float classicZoom = ClassicCameraRig.DefaultZoom;
        private ClassicSpriteArmyRenderer spriteRenderer;
        private ClassicSettlementRenderer classicSettlements;
        private RetainedBattleHud battleHud;
        private Position moveFeedbackPosition;
        private int moveFeedbackUnit = -1;
        private bool moveFeedbackHostile;
        private float moveFeedbackStarted = float.NegativeInfinity;
        private bool moveFeedbackAccepted;
        private const float MoveFeedbackDuration = .7f;
        private LocalClassicHudPack localHud;
        private LocalClassicAudioPack localAudio;
        private Func<Position,Vector3> audioWorldProjection;
        private Texture2D activeClassicCursor;
        private ClassicHudMinimap hudMinimap;
        private bool minimapDrag, minimapDragExpanded, expandedMinimap;
        private int tooltipCommand = -1;
        private float tooltipSince;
        private string tooltipTitle;
        private string hudNation;
        public int RenderedSpriteCount => spriteRenderer?.VisibleCount ?? 0;
        [SerializeField] private bool useLocalAvoidance = false; // Legacy prototype/benchmark switch; Classic world traffic uses soft steering.
        [SerializeField, Range(0, Match.MaximumBenchmarkUnits)] private int stressUnits;
        [SerializeField] private bool renderStressWorld;
        [SerializeField] private bool classicRenderBenchmark;
        [SerializeField] private bool optimizedBenchmarkAtlases = true;
        private ClassicRenderBenchmark renderingBenchmark;
        private double spriteCpuMilliseconds;
        public string RenderingBenchmarkReport => renderingBenchmark?.ReportPath;
        private enum WorldScale { Small = 1, Medium = 2, Large = 4, Huge = 8 }
        [SerializeField] private WorldScale worldScale = WorldScale.Small;
        [SerializeField] private bool useProceduralTerrain = true;
        [SerializeField] private int terrainSeed = 1729;
        [SerializeField] private MapFamily mapFamily = MapFamily.Continent;
        [SerializeField] private ForestDensity forestDensity = ForestDensity.Normal;
        [SerializeField] private SettlementDensity settlementDensity = SettlementDensity.Normal;
        [SerializeField, Range(0, WorldSettlements.MaximumCount)] private int settlementTarget;
        [SerializeField] private bool useFogOfWar; // Developer direct-start retains full information unless enabled.
        [SerializeField] private WorldSeason season = WorldSeason.Summer;
        [SerializeField] private WeatherMode weather = WeatherMode.Clear;
        [SerializeField] private bool dayNightCycle;
        private EnvironmentPresentation environmentPresentation;
        private float environmentPhase = -1, environmentWind = -1, environmentLight = -1;
        public WorldEnvironment Environment => match?.Environment;
        public EnvironmentState CurrentEnvironment => match == null ? default : match.Environment.AtTick(match.Tick);
        public bool PrecipitationVisible => environmentPresentation?.PrecipitationVisible ?? false;
        private FogOverlayRenderer fogRenderer;
        public bool FogEnabled => match?.Fog != null;
        public bool InfrastructureEnabled => match?.InfrastructureEnabled == true;
        public int ExploredCellCount => match?.Fog?.ExploredCells(0) ?? 0;
        /// <summary>Count living units currently exposed to the local player, including friendlies.</summary>
        public int VisiblePlayerUnits
        {
            get
            {
                if (match == null) return 0;
                int count = 0;
                for (int i = 0; i < match.UnitCount; i++) if (match.CanSeeUnit(0, match.UnitAt(i))) count++;
                return count;
            }
        }
        public int ActiveSettlementCount => match?.SettlementCount ?? 0;
        public ProceduralTerrain Terrain { get; private set; }
        public WorldVegetation Vegetation { get; private set; }
        public WorldRoads Roads { get; private set; }
        public MapValidationReport MapValidation { get; private set; }
        public int RequestedMapSeed => terrainSeed;
        public int EffectiveMapSeed => Terrain?.Seed ?? terrainSeed;
        public int MapGenerationAttempts { get; private set; }
        public string InitializationError { get; private set; }
        private ChunkVegetationRenderer vegetationRenderer;
        private EntityArmyRenderer armyRenderer;
        private StrategicArmyRenderer strategicRenderer;
        private ChunkTerrainRenderer chunkRenderer;
        private WorldChunkVisibility chunkVisibility;
        private WorldOverlayGeometry overlayGeometry;
        private TerritoryOverlayRenderer territoryRenderer;
        private bool tacticalTerritories, strategicTerritories;
        private bool showWorldHealthBars, showSupplyRoutes = true;
        private bool renderDiagnostics, combatEffectPreview, environmentMotionPreview;
        public bool TerritoryOverlayVisible => territoryRenderer != null && territoryRenderer.Visible;
        private int strategicTick = -1;
        private bool strategicDirty;
        private int strategicWidth, strategicHeight;
        private int tacticalViewportWidth, tacticalViewportHeight;
        private bool preserveTacticalDensity;
        public bool IsStrategicView => cameraRig != null && cameraRig.IsStrategic;
        public int StrategicMarkerCount => IsStrategicView ? strategicRenderer.Groups.VisibleCount : 0;
        public int StrategicRepresentedUnits => IsStrategicView ? strategicRenderer.Groups.LivingCount : 0;
        private GameObject dynamicObstacle;
        private bool dynamicObstacleEnabled;
        private readonly double[] frameSamples = new double[300];
        private int frameCount, warmupFrames;
        private NavigationGrid navigation;
        private Match match;
        private Camera view;
        private readonly List<GameObject> unitViews = new List<GameObject>();
        private readonly List<Renderer> unitRenderers = new List<Renderer>();
        private readonly List<int> visualMeshIndices = new List<int>();
        private readonly List<MeshFilter> unitFilters = new List<MeshFilter>();
        private WorldArtCatalog artCatalog;
        private UnitArtLibrary unitArt;
        private readonly List<Renderer> settlementViews = new List<Renderer>();
        private readonly List<GameObject> settlementRoots = new List<GameObject>();
        private readonly List<int> selection = new List<int>();
        private readonly List<int> dragSelectionBase = new List<int>();
        private bool dragPreviewActive;
        private bool fieldInventoryOpen;
        private readonly List<int> squadMembers = new List<int>(50);
        private readonly List<int> orderSelection = new List<int>();
        private readonly HashSet<int> orderSelectionIds = new HashSet<int>();
        private readonly ClassicControlGroups controlGroups = new ClassicControlGroups();
        private readonly Texture2D[] commandIcons = new Texture2D[ClassicBattleLayout.CommandCount];
        private int armedCommand = -1, selectedSettlement = -1, rosterPage;
        private int formationMenuHero = -1;
        private readonly ClassicCommandPress commandPress = new ClassicCommandPress();
        private bool pendingLearn;
        private TransportAction pendingTransport;
        private bool tacticalPage;
        private TacticalOrderMode pendingTactical;
        private bool HasTacticalSelection => match.ClassicRules && selection.Count > 0 && selectedSettlement < 0 && !SelectedMulesOnly();
        private bool ShowTacticalCommands => HasTacticalSelection && (tacticalPage || SelectedHero() < 0);
        private bool ShowFormationCommands => localHud != null && formationMenuHero >= 0 &&
            !ShowTacticalCommands && SelectedHero() == formationMenuHero;

        /// <summary>Source COMMANDS.XML declares line, block and horse wings in this order;
        /// ranged wings remains an existing project adaptation in the fourth slot.</summary>
        internal static HeroFormation FormationCommand(int index) => index switch
        {
            0 => HeroFormation.Line, 1 => HeroFormation.Block, 2 => HeroFormation.HorseWings,
            3 => HeroFormation.RangedWings, _ => throw new ArgumentOutOfRangeException(nameof(index))
        };

        private bool HasPendingHudTarget => pendingLearn || pendingEnter || pendingCapture || pendingExplore ||
            pendingCatapult || pendingWrath || pendingRitual.HasValue || pendingScoutSite >= 0 ||
            pendingItemHero >= 0 || pendingTransport != TransportAction.None || pendingTactical != TacticalOrderMode.None;

        /// <summary>Cancel local targeting only; never clear simulation orders already queued.</summary>
        public bool TryCancelHudTarget()
        {
            bool holderSelected = holderSelectionSite >= 0;
            if (holderSelected) ClearHolderSelection();
            if (!HasPendingHudTarget) return holderSelected;
            pendingLearn = pendingEnter = pendingCapture = pendingExplore = pendingCatapult = pendingWrath = false;
            pendingRitual = null; pendingScoutSite = -1;
            pendingTactical = TacticalOrderMode.None; pendingTransport = TransportAction.None;
            ClearItemTarget();
            return true;
        }
        /// <summary>Map the four contextual command buttons to tactical order modes.</summary>
        private static TacticalOrderMode TacticalButton(int index) => (TacticalOrderMode)(index + 1);
        /// <summary>Resolve the source-keyed label for a command mode.</summary>
        private static string TacticalTitle(TacticalOrderMode mode) => mode == TacticalOrderMode.AttackMove ? "Attack" : mode == TacticalOrderMode.AttackTarget ? "Attack target" : mode == TacticalOrderMode.StandGround ? "Stand ground" : mode.ToString();
        [NoAutoStaticsCleanup] // Fixed keyboard lookup; no match state.
        private static readonly Key[] GroupKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
            Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        private bool captureRequested;
        private float fidelitySpriteScale = 1f;
        // Source empty menu is distinct from the contextual command bar. Keep legacy fallback intact.
        private bool HideCompactMinimap => IsStrategicView || match.ClassicRules && (localHud!=null || selection.Count==0);
        private bool NativeFieldRoster => localHud != null && match.ClassicRules && selection.Count > 1 &&
            selectedSettlement < 0 && !HasStructureSelection && (!fieldInventoryOpen || SelectedInventoryUnit()<0);
        private bool NativeEmptyMenu => localHud != null && match.ClassicRules && match.Result == MatchResult.Running &&
            selection.Count == 0 && selectedSettlement < 0 && !HasStructureSelection && !ShowsStonehenge && !ShowsTeutonCamp && !ShowsRuin && !HasPendingHudTarget;
        private ClassicBattleLayout BattleLayout => new ClassicBattleLayout(Screen.width, Screen.height, localHud != null, hudNation == "rome");
        private readonly HashSet<int> selectedIds = new HashSet<int>();
        private GameObject presentationRoot;
        private bool resourcesReleased;
        private Material player, opponent, neutral, selected, ground, stone;
        private Material[] factionMaterials;
        private ClassicMatchOptions matchOptions;
        private bool classicTownLayouts;
        private NativeMatchPlan nativePlan;
        private string nativeMapId;
        /// <summary>Configure the authored development match before scene initialization.</summary>
        public void ConfigureNativePlan(NativeMatchPlan plan, string mapId = null)
        {
            if (match!=null) throw new InvalidOperationException("Configure the authored world before Start.");
            nativePlan=plan??throw new ArgumentNullException(nameof(plan));
            nativeMapId=mapId;
        }
        public void ConfigurePlayers(ClassicMatchOptions options) { if (match != null) throw new InvalidOperationException("Configure players before Start."); matchOptions = options; }
        private float accumulator;
        private bool paused;
        private bool frontendAttached;
        private int suppressInputThroughFrame = -1;
        private bool dragging;
        private Vector2 dragStart, dragEnd;
        private ClassicCameraRig cameraRig;
        private GamePreferences preferences = new GamePreferences();
        private float speedFeedbackUntil = -1f;
        private readonly Color playerColor = new Color(0.18f, 0.60f, 0.95f);
        private readonly Color opponentColor = new Color(0.85f, 0.24f, 0.18f);

        /// <summary>Assign the shader as a serialized scene dependency for standalone builds.</summary>
        public void Configure(Shader shader) => prototypeShader = shader;

        /// <summary>Report current unit count without exposing mutable simulation state.</summary>
        public int ActiveUnitCount => match == null ? 0 : match.TotalLivingCount;
        public int RenderedEntityCount => armyRenderer?.VisibleCount ?? 0;
        public int EntityTransformWrites => armyRenderer?.TransformWrites ?? 0;
        public int VisibleTerrainChunks => chunkRenderer?.VisibleCount ?? 0;
        public int AllocatedTerrainTiles => chunkRenderer?.AllocatedTileCount ?? 0;
        public int ResidentVisibleTerrainChunks => chunkRenderer?.ResidentVisibleCount ?? 0;
        public bool UsesLayeredTerrain => chunkRenderer?.UsesLayeredSurface ?? false;
        public int VisibleTerrainTriangles => chunkRenderer?.VisibleTriangleCount ?? 0;
        public int PendingTerrainChunks => chunkRenderer?.PendingCount ?? 0;
        public int PendingTerrainEvictions => chunkRenderer?.PendingEvictions ?? 0;
        public int TerrainEvictionsThisFrame => chunkRenderer?.EvictionsThisFrame ?? 0;
        public int TerrainBuildsThisFrame => chunkRenderer?.BuildsThisFrame ?? 0;
        public int TotalTerrainBuilds => chunkRenderer?.TotalBuilds ?? 0;
        public int TerrainCacheHits => chunkRenderer?.CacheHits ?? 0;
        public int ResidentOverlayMeshes => overlayGeometry?.ResidentCount ?? 0;
        public int FogSubmittedChunks => fogRenderer?.SubmittedChunks ?? 0;
        public int TerritorySubmittedChunks => territoryRenderer?.SubmittedChunks ?? 0;
        public int FogTextureUploads => fogRenderer?.TextureUploads ?? 0;
        public int TerritoryPaletteUploads => territoryRenderer?.PaletteUploads ?? 0;
        public int VegetationInstances => vegetationRenderer?.SubmittedInstances ?? 0;
        public int VegetationBatches => vegetationRenderer?.SubmittedBatches ?? 0;
        public long VegetationTriangles => vegetationRenderer?.SubmittedTriangles ?? 0;
        public bool IsReady { get; private set; }
        public bool IsPaused => paused;
        public int SimulationTick => match?.Tick ?? 0;
        /// <summary>Expose the actual local outcome without exposing the authoritative match.</summary>
        public MatchResult CurrentResult => match?.Result ?? MatchResult.Running;
        public bool IsAuthoredWorld => nativePlan != null;

        /// <summary>Enable the frontend-specific control hint without changing simulation ownership.</summary>
        private Action requestFrontendPause;

        public void AttachFrontend(Action pauseRequested = null)
        {
            frontendAttached = true;
            requestFrontendPause = pauseRequested;
        }

        /// <summary>Cache local camera and input preferences without allocating on the per-frame path.</summary>
        public void ApplyPreferences(GamePreferences value) => preferences = value.Copy();

        /// <summary>Pause only this simulation and discard transient pointer input. Pending simulation orders remain queued.</summary>
        public void SetPaused(bool value)
        {
            paused = value;
            if (paused) { ResetClassicCursor(); TryCancelHudTarget(); formationMenuHero = -1; localAudio?.Reset(match?.Tick ?? -1); }
            dragging = minimapDrag = false;
            tooltipCommand = -1;
            armedCommand = -1;
            cameraRig?.Stop();
            accumulator = 0;
            // The UI's resume/start click must never become a selection or attack order.
            suppressInputThroughFrame = Time.frameCount + 1;
        }

        /// <summary>Select experimental storage and rendering before the first frame; used by smoke tests.</summary>
        public void ConfigureExperimental(bool enabled)
        {
            if (match != null) throw new InvalidOperationException("Configure the prototype before Start.");
            useEcsUnitStorage = enabled;
            useEcsMovement = enabled;
            useEntitiesGraphics = enabled;
        }

        /// <summary>Select a supported world preset before creating the match.</summary>
        public void ConfigureWorldScale(int scale)
        {
            if (match != null) throw new InvalidOperationException("Configure the world before Start.");
            WorldLayout.FromScale(scale);
            worldScale = (WorldScale)scale;
        }

        /// <summary>Configure the generated-world stress fixture with normal simulation and optional fog.</summary>
        public void ConfigureRenderStress(int units, bool fog = true)
        {
            if (match != null) throw new InvalidOperationException("Configure the prototype before Start.");
            if (units < 18 || units > Match.MaximumBenchmarkUnits || units % 2 != 0)
                throw new ArgumentOutOfRangeException(nameof(units));
            renderStressWorld = true; stressUnits = units; worldScale = WorldScale.Huge;
            useProceduralTerrain = true; useNavigation = true; useFogOfWar = fog;
            mapFamily = MapFamily.Continent; forestDensity = ForestDensity.Dense;
            settlementDensity = SettlementDensity.Normal; settlementTarget = 0;
        }

        /// <summary>Exercise the normal classic renderer with a deterministic full-roster living world, not synthetic draw calls.</summary>
        public void ConfigureClassicRenderBenchmark(int units, bool localArt, bool fog, bool optimizedAtlases = true)
        {
            ConfigureRenderStress(units,fog);
            ConfigureEnvironment(WorldSeason.Spring,WeatherMode.Clear,false);
            terrainSeed = 1729;
            useClassicRules = useClassicSprites = useClassicFoliage = true;
            useLocalClassicTerrain = localArt;
            useLocalCameraProfile = false;
            useBurstMovement = true;
            useEntitiesGraphics = false;
            useEcsMovement = useEcsUnitStorage = false;
            classicZoom = ClassicCameraRig.MaximumZoom;
            classicRenderBenchmark = true; optimizedBenchmarkAtlases = optimizedAtlases;
        }

        /// <summary>Configure a reproducible map family before initialization; false keeps the flat reference scenario.</summary>
        public void ConfigureTerrain(int seed, bool enabled = true, MapFamily family = MapFamily.Continent, ForestDensity density = ForestDensity.Normal,
            SettlementDensity settlements = SettlementDensity.Normal, int settlementCount = 0, bool classicTowns = false)
        {
            if (match != null) throw new InvalidOperationException("Configure terrain before Start.");
            if (!Enum.IsDefined(typeof(MapFamily), family)) throw new ArgumentOutOfRangeException(nameof(family));
            if (!Enum.IsDefined(typeof(ForestDensity), density)) throw new ArgumentOutOfRangeException(nameof(density));
            WorldSettlements.TargetCount(WorldLayout.FromScale((int)worldScale == 0 ? 1 : (int)worldScale), settlements, settlementCount);
            terrainSeed = seed; useProceduralTerrain = enabled; mapFamily = family; forestDensity = density;
            settlementDensity = settlements; settlementTarget = settlementCount; classicTownLayouts = classicTowns;
        }

        /// <summary>Set the reference initial population preset before creating the match.</summary>
        public void ConfigureStartingPopulation(int value)
        {
            if (match != null) throw new InvalidOperationException("Configure the population before Start.");
            _ = ClassicEconomy.Create(true, value);
            startingPopulation = value;
        }

        /// <summary>Set fog visibility before initializing the match.</summary>
        public void ConfigureFog(bool enabled)
        {
            if (match != null) throw new InvalidOperationException("Configure fog before Start.");
            useFogOfWar = enabled;
        }

        /// <summary>Configure the isolated developer fidelity fixture using the normal game renderer.</summary>
        public void ConfigureFidelityFixture(bool localArt, WorldSeason fixtureSeason, bool fog, bool freezeAtStart = true)
        {
            if (match != null) throw new InvalidOperationException("Configure fidelity before Start.");
            ConfigureWorldScale(1);
            ConfigureTerrain(1729);
            ConfigureFog(fog);
            ConfigureEnvironment(fixtureSeason, WeatherMode.Clear, false);
            useClassicRules = true;
            useClassicSprites = true;
            useClassicFoliage = true;
            useLocalClassicTerrain = localArt;
            useLocalCameraProfile = false;
            fidelityFixture = true; freezeFidelityFixture = freezeAtStart;
        }

        /// <summary>Configure a reproducible environment before creating the match.</summary>
        public void ConfigureEnvironment(WorldSeason value, WeatherMode mode, bool cycle)
        {
            if (match != null) throw new InvalidOperationException("Configure environment before Start.");
            _ = new WorldEnvironment(terrainSeed, value, mode, cycle);
            season = value; weather = mode; dayNightCycle = cycle;
        }

        /// <summary>Use the same bounded interpolation clock for world sprites and fallback overlays.</summary>
        private float MovementPresentationAlpha => paused || match == null || match.Result != MatchResult.Running
            ? 1f : Mathf.Clamp01(accumulator * Match.TicksPerSecond);

        private void Start()
        {
            if (frontendAttached) PreferenceRuntime.ApplyFrameLimit();
            else Application.targetFrameRate = stressUnits >= 2 ? -1 : 60;
            try
            {
                match = CreateMatch();
                presentationRoot = new GameObject("Match presentation");
                presentationRoot.transform.SetParent(transform, false);
                CreateWorld();
                CreateFogRenderer();
                CreateTerritoryRenderer();
                CreateArmyRenderer();
                ApplyInitialWorldPreview();
                strategicRenderer = new StrategicArmyRenderer(presentationRoot.transform, player, opponent, selected, neutral, match.World, Terrain, factionMaterials);
                battleHud = new RetainedBattleHud(presentationRoot.transform);
                if (frontendAttached ? preferences.localClassicTerrain : useLocalClassicTerrain)
                {
                    localHud = LocalClassicHudPack.TryLoad();
                    if (localHud != null)
                    {
                        hudNation = LocalClassicHudPack.Nation(match.NationOf(0));
                        hudMinimap = new ClassicHudMinimap(match.World, Terrain, match.NativePlan?.Assembly, match.Environment.Season);
                    }
                }
                for (int i = 0; i < commandIcons.Length; i++)
                    commandIcons[i] = Resources.Load<Texture2D>("AocBattleIcons/" + ((BattleCommand)i));
                if (match.ClassicRules && !classicRenderBenchmark && stressUnits < 2 && !Application.isBatchMode)
                {
                    localAudio = LocalClassicAudioPack.TryLoad(view.gameObject);
                    if (localAudio != null) audioWorldProjection = ToWorld;
                }
                RefreshViews();
                if (localAudio != null) { match.SetUnitCasualtyPresentation(true); match.SetClassicAudioPresentation(true); }
                IsReady = true;
                if (classicRenderBenchmark) renderingBenchmark = new ClassicRenderBenchmark(stressUnits,useLocalClassicTerrain,optimizedBenchmarkAtlases);
                if (fidelityFixture && freezeFidelityFixture) SetPaused(true);
            }
            catch (Exception ex)
            {
                FailInitialization(ex.Message);
            }
        }

        /// <summary>Create a fresh match with the selected backend and the scene's static map.</summary>
        private Match CreateMatch()
        {
            if (nativePlan!=null)
            {
                var authored=Match.CreateAuthored(nativePlan,fogOfWar:useFogOfWar,environment:new WorldEnvironment(0,season,weather,dayNightCycle));
                try
                {
                    var sites=new SettlementState[authored.SettlementCount];
                    for (int i=0;i<sites.Length;i++) sites[i]=authored.SettlementAt(i);
                    Terrain=ProceduralTerrain.FromNative(nativePlan.Assembly,sites);
                    navigation=authored.NativeNavigation; Vegetation=null; Roads=null;
                    var coverage = new System.Text.StringBuilder();
                    foreach (var entry in authored.NativeMissingClasses())
                        coverage.Append(entry.Key).Append('=').Append(entry.Value).Append("; ");
                    int staticOnly=authored.NativeStaticOnlyCount;
                    int missing=authored.NativeUnboundObjectCount-staticOnly;
                    Debug.Log($"Authored simulation bindings: {authored.NativeBoundObjectCount} simulated, " +
                        $"{staticOnly} intentional static/visual-only, {missing} missing; {authored.NativeGuardCount} independent guard previews.");
                    if (missing>0) Debug.LogWarning("Authored gameplay objects without a runtime binding: " + coverage);
                    if (authored.NativeInitialInventoryFailureCount>0)
                        Debug.LogWarning($"Authored units with unsupported initial inventory: {authored.NativeInitialInventoryFailureCount}.");
                    return authored;
                }
                catch { authored.Dispose(); throw; }
            }
            int count = Math.Min(Match.MaximumBenchmarkUnits, stressUnits - stressUnits % 2);
            bool generatedStress = renderStressWorld && count >= 18;
            bool plannedSkirmish=frontendAttached && !fidelityFixture && !classicRenderBenchmark && !generatedStress;
            int scale=generatedStress?8:(int)worldScale==0?1:(int)worldScale;
            WorldLayout world=plannedSkirmish?WorldLayout.ForSkirmishScale(scale,classicTownLayouts,matchOptions):WorldLayout.FromScale(scale);
            if (count >= 2 && WorldLayout.ForBenchmark(count).HalfWidth > world.HalfWidth)
                world = WorldLayout.ForBenchmark(count);
            // Preserve flat benchmark geometry and the no-navigation reference mode.
            NavigationGrid generatedNavigation = null;
            if ((generatedStress || (useProceduralTerrain && useNavigation && count < 2)) && Terrain == null)
            {
                if (!WorldMapGeneration.TryGenerate(world, terrainSeed, mapFamily, forestDensity, settlementDensity,
                    settlementTarget == 0 ? 0 : Mathf.Clamp(settlementTarget, WorldSettlements.MinimumCount, WorldSettlements.MaximumCount),
                    WorldMapGeneration.DefaultAttempts, out GeneratedWorld generated, out var reports,
                    preferBalanced: !fidelityFixture && !classicRenderBenchmark && !generatedStress,
                    players: matchOptions?.PlayerCount ?? 2, plannedStarts: plannedSkirmish))
                {
                    var failures = new List<string>();
                    foreach (var report in reports)
                        foreach (var issue in report.Issues)
                            if (issue.IsError)
                            {
                                string reason = $"{issue.Code}: {issue.Message}";
                                Debug.LogWarning($"Map seed {report.Seed}: {reason}");
                                if (!failures.Contains(reason)) failures.Add(reason);
                            }
                    throw new MapGenerationException($"No playable map for requested seed {terrainSeed} after {reports.Count} attempts. " +
                        string.Join(" / ", failures.GetRange(0,Math.Min(3,failures.Count))));
                }
                if (matchOptions != null && generated.Terrain.Settlements.Count < matchOptions.PlayerCount + (matchOptions.PlayerCount > 2 ? 3 : 0)) throw new MapGenerationException("Not enough valid starting and neutral sites. Select a larger or denser map.");
                Terrain = generated.Terrain; Vegetation = generated.Vegetation; Roads = generated.Roads;
                generatedNavigation = generated.Navigation; MapValidation = generated.Validation; MapGenerationAttempts = reports.Count;
                if (EffectiveMapSeed!=terrainSeed)
                    Debug.Log($"Map seed {terrainSeed}: selected deterministic candidate {EffectiveMapSeed} after {reports.Count} attempts " +
                        $"(balance warnings: {reports[0].BalanceWarningCount} -> {MapValidation.BalanceWarningCount}).");
                foreach (var issue in MapValidation.Issues)
                {
                    if (issue.IsError) Debug.LogError($"Map seed {MapValidation.Seed}: {issue.Code}: {issue.Message}");
                    else Debug.LogWarning($"Map seed {MapValidation.Seed}: {issue.Code}: {issue.Message}");
                }
            }
            bool classicLand = generatedStress ? classicRenderBenchmark : stressUnits < 2 && (frontendAttached || useClassicRules);
            navigation = (generatedStress || useNavigation) ? ((classicLand ? Roads?.CreateClassicNavigation() : null)
                ?? generatedNavigation ?? Roads?.CreateNavigation() ?? NavigationGrid.CreatePrototype(world)) : null;
            dynamicObstacleEnabled = false;
            IMovementBackend backend = null;
            IUnitStore store = null;
            try
            {
                store = useEcsUnitStorage ? (IUnitStore)new EcsUnitStore() : new ManagedUnitStore();
                backend = useEcsMovement ? (store as IMovementBackend ?? new EcsMovementBackend())
                    : useBurstMovement ? (IMovementBackend)new BurstMovementBackend() : new ManagedMovementBackend();
                if (generatedStress)
                    return Match.CreateWorldStress(count, Terrain, navigation, backend, store, useLocalAvoidance, useFogOfWar,
                        new WorldEnvironment(EffectiveMapSeed, season, weather, dayNightCycle), classicRoster: classicRenderBenchmark,
                        matchOptions: classicRenderBenchmark ? new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman },
                            ClassicVictoryRule.HomeCapture, enableInfrastructure: true) : null);
                if (stressUnits >= 2)
                    return Match.CreateBenchmark(count, backend,
                        navigation: navigation, unitStore: store, localAvoidance: useLocalAvoidance, world: world);
                return new Match(backend, navigation: navigation, unitStore: store, localAvoidance: useLocalAvoidance, world: world, terrain: Terrain, fogOfWar: useFogOfWar,
                    environment: new WorldEnvironment(EffectiveMapSeed, season, weather, dayNightCycle), classicRules: frontendAttached || useClassicRules, startingPopulation: startingPopulation, matchOptions: matchOptions, generatedRoads: Roads);
            }
            catch
            {
                try { backend?.Dispose(); }
                finally { store?.Dispose(); }
                throw;
            }
        }

        /// <summary>Use the retained URP material for migrated scenes and preserve a built-in fallback.</summary>
        private Material MakeMaterial(Color color, Material artTemplate = null)
        {
            Material material;
            if (artTemplate != null && artTemplate.shader != null && artTemplate.shader.isSupported &&
                (artTemplate.HasProperty("_BaseColor") || artTemplate.HasProperty("_Color")))
                material = new Material(artTemplate);
            else if (GraphicsSettings.currentRenderPipeline != null)
            {
                Material template = Resources.Load<Material>("AocPrototypeMaterial");
                if (template == null)
                    throw new InvalidOperationException("URP material is missing. Run Age of Conquest > Setup Universal Render Pipeline.");
                material = new Material(template);
            }
            else
            {
                Shader shader = prototypeShader != null && prototypeShader.name == "Standard"
                    ? prototypeShader : Shader.Find("Standard");
                if (shader == null) throw new InvalidOperationException("Built-in Standard shader is missing.");
                material = new Material(shader);
            }
            material.color = color;
            material.enableInstancing = true;
            return material;
        }

        private GameObject Shape(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Transform parent = null)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.SetParent(parent == null ? presentationRoot.transform : parent, false);
            shape.transform.position = position;
            shape.transform.localScale = scale;
            Collider collider = shape.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            shape.GetComponent<Renderer>().sharedMaterial = material;
            return shape;
        }

        /// <summary>Create the scene geometry, including the static navigation demonstration walls.</summary>
        private void CreateWorld()
        {
            artCatalog = Resources.Load<WorldArtCatalog>(WorldArtCatalog.ResourceName);
            if (artCatalog != null)
                foreach (string issue in artCatalog.Validate()) Debug.LogWarning("World art: " + issue);
            unitArt = new UnitArtLibrary(artCatalog);
            Material unitTemplate = artCatalog == null ? null : artCatalog.unitMaterial;
            player = MakeMaterial(match.NativePlan == null && !match.ClassicRules ? playerColor : ClassicPlayerColors.At(match,0), unitTemplate);
            opponent = MakeMaterial(match.NativePlan == null && !match.ClassicRules ? opponentColor : ClassicPlayerColors.At(match,1), unitTemplate);
            neutral = MakeMaterial(new Color(0.69f, 0.61f, 0.42f), unitTemplate);
            factionMaterials = new Material[match.PlayerCount]; factionMaterials[0] = player; factionMaterials[1] = opponent;
            for (int f = 2; f < factionMaterials.Length; f++) factionMaterials[f] = MakeMaterial(ClassicPlayerColors.At(match,f), unitTemplate);
            selected = MakeMaterial(new Color(0.36f, 0.95f, 0.39f), unitTemplate);
            ground = MakeMaterial(new Color(0.27f, 0.37f, 0.24f), artCatalog == null ? null : artCatalog.groundMaterial);
            stone = MakeMaterial(new Color(0.48f, 0.47f, 0.42f), artCatalog == null ? null : artCatalog.buildingMaterial);
            chunkVisibility = new WorldChunkVisibility(match.World);
            if (match.Fog != null || match.Territories != null) overlayGeometry = new WorldOverlayGeometry(match.World, Terrain);
            chunkRenderer = new ChunkTerrainRenderer(match.World, presentationRoot.transform, ground, Terrain, Roads, match.Environment.Season, chunkVisibility, overlayGeometry,
                artCatalog == null || artCatalog.groundMaterial == null,
                frontendAttached ? preferences.localClassicTerrain : useLocalClassicTerrain);
            if (Vegetation != null && Vegetation.PlantCount > 0) vegetationRenderer = new ChunkVegetationRenderer(Vegetation, ground, Roads, match.Environment.Season, chunkVisibility, artCatalog, useClassicFoliage,
                frontendAttached ? preferences.localClassicTerrain : useLocalClassicTerrain);
            if (navigation != null && Terrain == null)
            {
                for (int z = 0; z < navigation.DepthCells; z++)
                for (int x = 0; x < navigation.WidthCells; x++)
                {
                    if (!navigation.IsBlocked(x, z)) continue;
                    float size = NavigationGrid.CellSize / 1000f;
                    Shape("Navigation obstacle", PrimitiveType.Cube,
                        ToWorld(navigation.GetCellCenter(x, z)) + Vector3.up,
                        new Vector3(size, 2, size), stone);
                }
            }
            if (match.SettlementCount > 0)
            {
                try { classicSettlements = new ClassicSettlementRenderer(match, nativePlan != null || (frontendAttached ? preferences.localClassicTerrain : useLocalClassicTerrain), !classicRenderBenchmark || optimizedBenchmarkAtlases); }
                catch (InvalidOperationException exception)
                {
                    Debug.LogWarning("Classic settlements unavailable; using legacy buildings: " + exception.Message);
                }
            }
            if (nativePlan!=null && (classicSettlements==null || !classicSettlements.UsesLocalArt))
                throw new MapGenerationException("Authored preview requires local Classic architecture art.");
            for (int i = 0; i < match.SettlementCount; i++)
            {
                SettlementState state = match.SettlementAt(i);
                var root = new GameObject("Settlement " + i); root.transform.SetParent(presentationRoot.transform, false);
                settlementRoots.Add(root);
                if (state.Kind == SettlementKind.Shipyard) { settlementViews.Add(null); continue; }
                bool generated=match.UsesGeneratedSettlementLayout && match.StructuresEnabled;
                Vector3 p = ToWorld(generated ? GeneratedSettlementLayout.CenterBuildingPosition(state.Position) : state.Position);
                float width = generated ? (Match.IsTownHall(state.Kind)?10f:6f) :
                    state.Kind == SettlementKind.City ? 10f : state.Fortress ? 7f : 4f;
                float depth = generated ? 6f : width;
                // The optional local village art can be absent; show the same solid wing cells
                // with simple original scene geometry instead of leaving invisible obstacles.
                if (generated && state.Kind==SettlementKind.Village &&
                    classicSettlements?.HasGeneratedVillageWings(i)!=true)
                    for (int wing=0;wing<4;wing++)
                    {
                        Vector3 house=ToWorld(GeneratedSettlementLayout.VillageHousePosition(state.Position,wing,i,match.World.ClassicTowns));
                        Shape("Village wing "+wing,PrimitiveType.Cube,house+Vector3.up*1.25f,
                            new Vector3(6f,2.5f,6f),stone,root.transform);
                        Shape("Village wing roof "+wing,PrimitiveType.Cube,house+Vector3.up*2.7f,
                            new Vector3(6f,.4f,6f),neutral,root.transform);
                    }
                Mesh custom = WorldArtCatalog.At(artCatalog == null ? null : artCatalog.settlements,
                    (int)state.Kind, WorldArtCatalog.SettlementEnvelope(state.Kind));
                if (nativePlan != null || (custom == null && classicSettlements != null && (artCatalog == null || artCatalog.buildingMaterial == null)))
                {
                    classicSettlements.EnableSite(i);
                    settlementViews.Add(null);
                    continue;
                }
                if (custom != null)
                {
                    var building = new GameObject("Settlement art");
                    building.transform.SetParent(root.transform, false);
                    building.transform.position = p;
                    building.AddComponent<MeshFilter>().sharedMesh = custom;
                    building.AddComponent<MeshRenderer>().sharedMaterial = stone;
                    GameObject flag = Shape("Owner marker " + i, PrimitiveType.Cube,
                        p + Vector3.up * (custom.bounds.max.y + .5f),
                        new Vector3(1f, 1f, 1f), OwnerMaterial(state.Owner), root.transform);
                    settlementViews.Add(flag.GetComponent<Renderer>());
                    continue;
                }
                Shape("Settlement base " + i, PrimitiveType.Cube, p + Vector3.up * 0.5f,
                    new Vector3(width, 1, depth), stone, root.transform);
                GameObject marker = Shape("Owner marker " + i, PrimitiveType.Cube, p + Vector3.up * 2f,
                    new Vector3(width * .65f, 2, depth * .65f), OwnerMaterial(state.Owner), root.transform);
                settlementViews.Add(marker.GetComponent<Renderer>());
                if (!generated && state.Kind == SettlementKind.City)
                {
                    for (int x = -1; x <= 1; x += 2)
                        for (int z = -1; z <= 1; z += 2)
                            Shape("City house", PrimitiveType.Cube, p + new Vector3(x * 3.6f, 1.65f, z * 3.6f),
                                new Vector3(2f, 2.5f, 2f), stone, root.transform);
                }
                else if (!generated && state.Fortress)
                {
                    for (int x = -1; x <= 1; x += 2)
                        for (int z = -1; z <= 1; z += 2)
                            Shape("Tower", PrimitiveType.Cube, p + new Vector3(x * 3, 2, z * 3),
                                new Vector3(1.3f, 4, 1.3f), stone, root.transform);
                }
            }
            GameObject cameraObject = new GameObject("RTS Camera");
            cameraObject.transform.SetParent(presentationRoot.transform, false);
            view = cameraObject.AddComponent<Camera>();
            view.orthographic = true;
            view.nearClipPlane = 0.1f;
            view.farClipPlane = 220;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.10f, .14f, .17f);
            float halfWidth = match.World.HalfWidth / 1000f, halfDepth = match.World.HalfDepth / 1000f;
            bool authored = nativePlan != null;
            float pitch = authored ? ClassicCameraRig.AuthoredPitch : classicPitch;
            float yaw = authored ? ClassicCameraRig.AuthoredYaw : classicYaw;
            float zoom = authored ? ClassicCameraRig.AuthoredZoom(view.pixelHeight) : classicZoom;
            fidelitySpriteScale = authored ? ClassicCameraRig.AuthoredSpriteScale : 1f;
            preserveTacticalDensity = authored;
            if ((frontendAttached ? preferences.localCameraProfile : useLocalCameraProfile) &&
                ClassicCameraCalibration.TryLoad(out var profile, authored))
            {
                preserveTacticalDensity = profile.referenceHeight > 0f || authored;
                pitch = profile.pitch; yaw = profile.yaw;
                zoom = ClassicCameraRig.MeasuredZoom(profile.zoom, profile.referenceHeight, view.pixelHeight, authored);
                fidelitySpriteScale = profile.SpriteScale;
            }
            strategicTerritories = !match.ClassicRules;
            cameraRig = new ClassicCameraRig(new Rect(-halfWidth, -halfDepth, halfWidth * 2f, halfDepth * 2f),
                InitialFocus(), Terrain == null ? 0f : 12f, pitch, yaw, zoom,
                authored ? ClassicCameraRig.AuthoredMinimumZoom : ClassicCameraRig.MinimumZoom, flatStrategic: match.ClassicRules);
            cameraRig.Apply(view);
            tacticalViewportWidth = view.pixelWidth; tacticalViewportHeight = view.pixelHeight;
            GameObject sun = new GameObject("Sun");
            sun.transform.SetParent(presentationRoot.transform, false);
            Light light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            sun.transform.rotation = Quaternion.Euler(50, -30, 0);
            environmentPresentation = new EnvironmentPresentation(view, light, match.Environment.Seed);
            UpdateEnvironment();
        }

        private Material OwnerMaterial(int faction) => faction >= 0 && faction < factionMaterials.Length ? factionMaterials[faction] : neutral;
        private Vector3 ToWorld(Position p) => new Vector3(p.X / 1000f, Terrain == null ? 0f : Terrain.SurfaceHeightAt(p) / 1000f, p.Z / 1000f);

        private void Update()
        {
            if (!IsReady || match == null) return;
            UpdateTacticalViewport();
            if (IsStrategicView) UpdateStrategicFit();
            if (paused) return;
            if (Time.frameCount > suppressInputThroughFrame) ReadControls();
            if (!IsReady || paused || !isActiveAndEnabled) return;
            UpdateClassicCursor();
            if (match.Result == MatchResult.Running)
            {
                // A bounded catch-up budget avoids a long blocking loop after a frame hitch.
                accumulator += Mathf.Min(Time.unscaledDeltaTime, .25f) *
                    (classicRenderBenchmark ? 1f : GamePreferences.NormalizeGameSpeed(preferences.gameSpeedPercent)/100f);
                const float step = 1f / Match.TicksPerSecond;
                // At high playback speeds a slow frame must not create an unbounded catch-up spiral.
                // Keep fixed ticks; actual wall-clock acceleration can be lower on a busy machine.
                accumulator = Mathf.Min(accumulator,16*step);
                int budget = 16;
                while (accumulator >= step && budget-- > 0)
                {
                    match.Step();
                    accumulator -= step;
                }
            }
            ResolveManualCargoSelection();
            localAudio?.ObserveCombat(match,view,IsStrategicView,audioWorldProjection);
            localAudio?.ObserveAmbient(match,cameraRig.Focus,IsStrategicView);
            localAudio?.ObserveMusic(match.Result == MatchResult.Running);
            RefreshViews();
            if (localAudio != null) { match.SetUnitCasualtyPresentation(true); match.SetClassicAudioPresentation(true); }
            if (!classicRenderBenchmark) RecordStressFrame();
        }

        /// <summary>Sample the authoritative clock and refresh shared visual uniforms only when needed.</summary>
        private void UpdateEnvironment()
        {
            if (environmentPresentation == null) return;
            EnvironmentState state = CurrentEnvironment;
            bool reduced = preferences.reduceEnvironmentEffects || stressUnits >= 2;
            // Bounded phase avoids loss of shader precision in very long sessions. Pause and reset follow the simulation tick.
            float phase = reduced ? 0f : (match.Tick % (3600 * Match.TicksPerSecond)) / (float)Match.TicksPerSecond;
            float light = environmentPresentation.Apply(state, phase, reduced, IsStrategicView, preferences.brightEnvironment);
            float wind = reduced || IsStrategicView ? 0f : state.WindPermille / 1000f;
            float waterPhase = IsStrategicView ? 0f : phase;
            if (waterPhase == environmentPhase && wind == environmentWind && light == environmentLight) return;
            environmentPhase = waterPhase; environmentWind = wind; environmentLight = light;
            chunkRenderer?.ApplyEnvironment(waterPhase, wind, light);
            vegetationRenderer?.ApplyEnvironment(waterPhase, wind, light);
        }

        /// <summary>Submit static vegetation and environment even while gameplay is paused; the draw API is frame-local.</summary>
        private void LateUpdate()
        {
            if (!IsReady) return;
            // Streaming is presentation work and continues while the authoritative clock is paused.
            if (paused)
            {
                if (PendingTerrainChunks > 0 || PendingTerrainEvictions > 0) RefreshViews();
                else RefreshTerrainChunks();
            }
            UpdateEnvironment();
            float spriteDepthScale = IsStrategicView ? 1f : ClassicSpriteDepth.Scale(view, match.World);
            if (classicSettlements != null) classicSettlements.VisualScale = fidelitySpriteScale;
            if (spriteRenderer != null) spriteRenderer.VisualScale = fidelitySpriteScale;
            // Refresh the fog mask before foliage binds it; GPU render queues still govern draw order.
            fogRenderer?.Render(view);
            vegetationRenderer?.Render(view, IsStrategicView, match.Fog, chunkRenderer, spriteDepthScale,
                fogRenderer?.Mask, fogRenderer == null ? Vector4.zero : fogRenderer.Bounds);
            territoryRenderer?.Render(view);
            classicSettlements?.Render(match, view, chunkRenderer, IsStrategicView, spriteDepthScale, preferences.reduceEnvironmentEffects || stressUnits >= 2,
                HasStructureSelection ? selectedStructure : -1, selection.Count==0 && !HasStructureSelection ? selectedSettlement : -1, FlashingHolderSite, HoveredTacticalCave());
            long renderStart = System.Diagnostics.Stopwatch.GetTimestamp();
            float movementAlpha = MovementPresentationAlpha;
            spriteRenderer?.Render(match, selectedIds, view, chunkRenderer, IsStrategicView, spriteDepthScale, classicSettlements?.UsesServiceLayers == true, preferences.reduceEnvironmentEffects || stressUnits >= 2, combatEffectPreview, environmentMotionPreview, movementAlpha);
            DrawNavalVisuals();
            spriteCpuMilliseconds = (System.Diagnostics.Stopwatch.GetTimestamp()-renderStart)*1000.0/System.Diagnostics.Stopwatch.Frequency;
            RefreshHud();
            if (renderingBenchmark != null && !paused && !IsStrategicView && match.Result == MatchResult.Running)
                renderingBenchmark.Record(this, spriteCpuMilliseconds);
            if (captureRequested)
            {
                captureRequested = false;
                try
                {
                    string path = ClassicVisualCapture.Capture(view, cameraRig, BattleLayout, terrainSeed,
                        EffectiveMapSeed, match.Tick, MapValidation == null ? "" : MapValidation.Fingerprint.ToString(),
                        chunkRenderer.UsesLocalClassicSurface ? "local-classic" : chunkRenderer.UsesClassicSurface ? "packaged-classic" : "fallback",
                        FidelitySnapshot(), nativePlan != null, nativeMapId,
                        nativePlan?.ExperimentalGatePanelsEnabled ?? false, nativePlan?.ExperimentalAccessEnabled ?? false,
                        nativePlan?.ExperimentalWaterEnabled ?? false, nativePlan?.SourceOwnerCodeAt(0) ?? -1, nativePlan?.HasPreviewTeams ?? false,
                        nativePlan?.HasMixedHomePreview ?? false, nativePlan?.HasUnmappedLandmarkPreview ?? false,
                        nativePlan?.Options.VictoryRule.ToString(), nativePlan?.Options.VictoryLimit ?? 0,
                        nativePlan?.ComputerOnlyPreviewCount ?? 0);
                    Debug.Log("AOC visual capture requested: " + path);
                }
                catch (Exception ex) { Debug.LogWarning("AOC visual capture failed: " + ex.Message); }
            }
        }

        /// <summary>Identify the isolated developer scene; never toggle the normal frontend pause state from the lab.</summary>
        public bool IsFidelityFixture => fidelityFixture;

        /// <summary>Read the effective tactical camera and local-art scale for developer comparison.</summary>
        public ClassicFidelityPose FidelityPose => view == null || cameraRig == null ? default :
            new ClassicFidelityPose(Mathf.DeltaAngle(0, view.transform.eulerAngles.x),
                Mathf.DeltaAngle(0, view.transform.eulerAngles.y), cameraRig.Zoom, fidelitySpriteScale);

        /// <summary>Apply a bounded preview only in an editor tactical match, preserving the world and focus.</summary>
        public bool TryPreviewFidelity(ClassicFidelityPose pose)
        {
            if (!Application.isEditor || !IsReady || IsStrategicView || !pose.IsValid ||
                nativePlan == null && (pose.Zoom < ClassicCameraRig.MinimumZoom || pose.SpriteScale < .75f)) return false;
            float halfWidth = match.World.HalfWidth / 1000f, halfDepth = match.World.HalfDepth / 1000f;
            cameraRig = new ClassicCameraRig(new Rect(-halfWidth,-halfDepth,halfWidth*2f,halfDepth*2f),
                cameraRig.Focus, Terrain == null ? 0f : 12f, pose.Pitch, pose.Yaw, pose.Zoom,
                nativePlan != null ? ClassicCameraRig.AuthoredMinimumZoom : ClassicCameraRig.MinimumZoom, flatStrategic: match.ClassicRules);
            preserveTacticalDensity = true;
            tacticalViewportWidth = view.pixelWidth; tacticalViewportHeight = view.pixelHeight;
            fidelitySpriteScale = pose.SpriteScale;
            if (classicSettlements != null) classicSettlements.VisualScale = fidelitySpriteScale;
            if (spriteRenderer != null) spriteRenderer.VisualScale = fidelitySpriteScale;
            dragging = minimapDrag = false; armedCommand = -1; suppressInputThroughFrame = Time.frameCount + 1;
            cameraRig.Apply(view);
            RefreshViews();
            return true;
        }

        /// <summary>Request the existing end-of-frame capture without issuing a simulation command.</summary>
        public bool RequestFidelityCapture()
        {
            if (!Application.isEditor || !IsReady) return false;
            captureRequested = true;
            return true;
        }

        /// <summary>Report actual submitted renderer counts, not inferred original sprite dimensions.</summary>
        public ClassicVisualCapture.Presentation FidelitySnapshot()
        {
            EnvironmentState environment = CurrentEnvironment;
            var p = new ClassicVisualCapture.Presentation
            {
                season = environment.Season.ToString(), weather = weather.ToString(), fog = FogEnabled,
                currentWeather = environment.Weather.ToString(), minuteOfDay = environment.MinuteOfDay,
                daylightPermille = environment.DaylightPermille, windPermille = environment.WindPermille,
                dayNightCycle = dayNightCycle, reducedEnvironmentEffects = preferences.reduceEnvironmentEffects || stressUnits >= 2,
                brightEnvironment = preferences.brightEnvironment, precipitationVisible = PrecipitationVisible,
                localHud = localHud != null, localArchitecture = classicSettlements?.UsesLocalArt ?? false,
                localArchitectureShadows = classicSettlements?.UsesLocalShadows ?? false,
                localAnimatedWater = chunkRenderer?.UsesAnimatedLocalWater ?? false,
                localMapObjects = classicSettlements?.UsesLocalMapObjects ?? false,
                localDirectionalWalls = classicSettlements?.UsesDirectionalWalls ?? false,
                localServiceLayers = classicSettlements?.UsesServiceLayers ?? false,
                localNativeDecor = classicSettlements?.UsesNativeDecor ?? false,
                nativeLightPreview = chunkRenderer?.NativeLightPreview ?? false,
                nativeShorePreview = chunkRenderer?.NativeShorePreview ?? false,
                nativeLightMap = chunkRenderer?.NativeLightMap ?? false,
                nativeSeamPreview = chunkRenderer?.NativeSeamPreview ?? false,
                animatedFishSprites = classicSettlements?.VisibleAnimatedFishCount ?? 0,
                localNativeWrecks = classicSettlements?.UsesNativeWrecks ?? false,
                animatedWreckSprites = classicSettlements?.VisibleAnimatedWreckCount ?? 0,
                vegetationArt = vegetationRenderer == null ? "none" : vegetationRenderer.UsesLocalFoliage ? "local-classic (grass fallback)" : vegetationRenderer.UsesClassicSprites ? "packaged-classic" : "mesh",
                graphicsDevice = SystemInfo.graphicsDeviceType.ToString(),
                allocatedBytes = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong(),
                reservedBytes = UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong()
            };
            FillRenderMetrics(p);
            return p;
        }

        /// <summary>Populate reusable numeric counters without allocating a snapshot or formatting strings per benchmark frame.</summary>
        internal void FillRenderMetrics(ClassicVisualCapture.Presentation p)
        {
            p.localUnits = spriteRenderer?.LocalVisibleCount ?? 0; p.spriteUnits = RenderedSpriteCount;
            p.arrowSprites = spriteRenderer?.VisibleArrowCount ?? 0;
            p.worldEffectSprites = spriteRenderer?.VisibleWorldEffectCount ?? 0;
            p.mistSprites = spriteRenderer?.VisibleMistCount ?? 0;
            p.combatEffectPreview = combatEffectPreview;
            p.environmentMotionPreview = environmentMotionPreview;
            p.centerLayerPreview = classicSettlements?.CenterLayerPreview ?? false;
            p.centerLayerSprites = classicSettlements?.VisibleCenterLayerCount ?? 0;
            p.centerLayerBytes = classicSettlements?.CenterLayerBytes ?? 0;
            p.fogEdgePreview = fogRenderer?.EdgePreview ?? false;
            p.localNativeVegetation = classicSettlements?.UsesNativeVegetation ?? false;
            p.animatedVegetationSprites = classicSettlements?.VisibleAnimatedVegetationCount ?? 0;
            p.waterStepSprites = spriteRenderer?.VisibleWaterStepsCount ?? 0;
            p.damagePreviewSprites = spriteRenderer?.VisibleDamagePreviewCount ?? 0;
            p.siegePreviewSprites = spriteRenderer?.VisibleSiegeLayerCount ?? 0;
            p.worldEffectEvents = match?.WorldEffectCount ?? 0;
            p.droppedWorldEffects = match?.WorldEffectDropped ?? 0;
            p.droppedUnitCasualties = (match?.UnitCasualtyVisualDropped ?? 0) +
                (match?.TeutonCasualtyVisualDropped ?? 0) + (spriteRenderer?.DroppedCorpseAdmissions ?? 0);
            p.directionalWallSprites = classicSettlements?.VisibleDirectionalWallCount ?? 0;
            p.directionalWallBytes = classicSettlements?.DirectionalWallBytes ?? 0;
            p.serviceSprites = classicSettlements?.VisibleServiceCount ?? 0;
            p.gateSprites = classicSettlements?.VisibleGateCount ?? 0;
            p.openGateSprites = classicSettlements?.VisibleOpenGateCount ?? 0;
            p.serviceAtlasBytes = classicSettlements?.ServiceAtlasBytes ?? 0;
            p.nativeDecorSprites = classicSettlements?.VisibleNativeDecorCount ?? 0;
            p.missingNativeDecor = classicSettlements?.MissingNativeDecorCount ?? 0;
            p.nativeDecorAtlasBytes = classicSettlements?.NativeDecorAtlasBytes ?? 0;
            p.droppedArrowVisuals = match?.ArrowVisualDropped ?? 0;
            p.localUnitShadows = spriteRenderer?.LocalShadowCount ?? 0; p.corpseSprites = spriteRenderer?.VisibleCorpseCount ?? 0;
            p.unitAtlasBytes = spriteRenderer?.UnitAtlasBytes ?? 0;
            p.shadowAtlasBytes = (spriteRenderer?.ShadowAtlasBytes ?? 0) + (classicSettlements?.ShadowResidentBytes ?? 0);
            p.unitAtlases = spriteRenderer?.ResidentUnitAtlases ?? 0; p.shadowAtlases = spriteRenderer?.ResidentShadowAtlases ?? 0;
            p.compactShadowAtlases = (spriteRenderer?.CompactShadowAtlases ?? 0) + (classicSettlements?.CompactShadowAtlases ?? 0);
            p.pendingAtlases = spriteRenderer?.PendingAtlases ?? 0; p.failedAtlases = spriteRenderer?.FailedAtlases ?? 0;
            p.atlasUploadMilliseconds = spriteRenderer?.UploadMilliseconds ?? 0; p.spriteCpuMilliseconds = spriteCpuMilliseconds;
            p.spriteBatches = spriteRenderer?.BatchCount ?? 0; p.settlementSprites = classicSettlements?.VisibleCount ?? 0;
            p.activeUnits = ActiveUnitCount; p.vegetationInstances = VegetationInstances; p.vegetationBatches = VegetationBatches;
            p.terrainChunks = ResidentVisibleTerrainChunks; p.spriteScale = fidelitySpriteScale;
            p.frameMilliseconds = Time.unscaledDeltaTime * 1000f;
        }

        /// <summary>Resolve camera input before projection-dependent selection and orders.</summary>
        private void ReadControls()
        {
            if (!Application.isFocused)
            {
                dragging = minimapDrag = false;
                armedCommand = tooltipCommand = -1;
                TryCancelHudTarget(); formationMenuHero = -1;
                cameraRig.Stop();
                return;
            }
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keys != null && !classicRenderBenchmark)
            {
                bool faster = keys.numpadMultiplyKey.wasPressedThisFrame;
                bool slower = keys.numpadMinusKey.wasPressedThisFrame || keys.minusKey.wasPressedThisFrame;
                if (faster || slower)
                {
                    preferences.gameSpeedPercent = GamePreferences.StepGameSpeed(preferences.gameSpeedPercent,faster);
                    speedFeedbackUntil = Time.unscaledTime+2f;
                }
            }
            if (keys != null && keys.backquoteKey.wasPressedThisFrame) showWorldHealthBars = !showWorldHealthBars;
            if (keys != null && (keys.leftAltKey.wasPressedThisFrame || keys.rightAltKey.wasPressedThisFrame))
                showSupplyRoutes = !showSupplyRoutes;
            if (keys != null && keys.spaceKey.wasPressedThisFrame && armedCommand < 0 && !minimapDrag && !dragging)
            {
                SetStrategicView(!IsStrategicView);
                return;
            }
            Vector2 point = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            bool inside = mouse != null && view.pixelRect.Contains(point);
            if (!dragging && !minimapDrag && armedCommand < 0 && hudMinimap?.Texture != null &&
                keys != null && keys.mKey.wasPressedThisFrame)
            {
                expandedMinimap = !expandedMinimap;
                cameraRig.Stop();
                return;
            }
            bool overHud = inside && IsOverHud(point);
            if (!frontendAttached && keys != null && keys.escapeKey.wasPressedThisFrame && TryCancelHudTarget()) return;
            if (!dragging && !minimapDrag && armedCommand<0 && HandleContextHotkey(keys)) return;
            if (!dragging && HandleMinimapInput(mouse, point)) return;
            if (inside && !dragging && HandleConquestHud(mouse, keys, point))
            {
                if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) localAudio?.Click();
                cameraRig.Stop(); return;
            }
            if (mouse == null) { dragging = minimapDrag = false; armedCommand = tooltipCommand = -1; }
            if (mouse != null && !dragging && mouse.leftButton.wasPressedThisFrame)
            {
                armedCommand = inside ? HitHudCommand(BattleLayout.PanelPoint(point)) : -1;
                if (armedCommand >= 0 && (!CommandVisible(armedCommand) || !CommandEnabled(armedCommand))) armedCommand = -1;
                if (armedCommand >= 0)
                {
                    if (BuildingCommandContext) pressedBuildingAction=(buildingCommands[armedCommand].action,buildingCommands[armedCommand].value,buildingCommands[armedCommand].pending>0);
                    commandPress.Capture(CommandContext(), selection);
                }
            }
            if (mouse != null && armedCommand >= 0)
            {
                if (mouse.leftButton.wasReleasedThisFrame)
                {
                    int command = armedCommand; armedCommand = -1;
                    if (inside && HitHudCommand(BattleLayout.PanelPoint(point)) == command && CommandVisible(command) && CommandEnabled(command) &&
                        commandPress.Matches(CommandContext(), selection) && PressedBuildingActionMatches(command))
                    {
                        ExecuteHudCommand(command);
                        localAudio?.Click();
                    }
                }
                else if (!mouse.leftButton.isPressed) armedCommand = -1;
                return;
            }
            if (mouse != null && inside && !overHud && mouse.leftButton.wasPressedThisFrame)
            {
                dragging = true;
                dragStart = dragEnd = point;
                dragPreviewActive = false;
                dragSelectionBase.Clear(); dragSelectionBase.AddRange(selection);
                cameraRig.Stop();
            }

            Vector2 direction = Vector2.zero;
            if (keys != null)
            {
                bool wasd = preferences.panKeys != 2, arrows = preferences.panKeys != 1;
                direction.x = ((wasd && keys.dKey.isPressed) || (arrows && keys.rightArrowKey.isPressed) ? 1 : 0)
                    - ((wasd && keys.aKey.isPressed) || (arrows && keys.leftArrowKey.isPressed) ? 1 : 0);
                direction.y = ((wasd && keys.wKey.isPressed) || (arrows && keys.upArrowKey.isPressed) ? 1 : 0)
                    - ((wasd && keys.sKey.isPressed) || (arrows && keys.downArrowKey.isPressed) ? 1 : 0);
                if (!dragging && keys.homeKey.wasPressedThisFrame)
                {
                    SetStrategicView(false);
                    cameraRig.Center(HomeFocus());
                }
                if (!dragging && keys.fKey.wasPressedThisFrame && selection.Count > 0)
                {
                    SetStrategicView(false);
                    CenterSelection();
                }
                if (!dragging && keys.tKey.wasPressedThisFrame)
                {
                    bool shift = keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed;
                    if (shift && match.ClassicRules && !IsStrategicView)
                    {
                        bool stop = keys.leftCtrlKey.isPressed || keys.rightCtrlKey.isPressed;
                        var trainees = new List<int>(selection);
                        int hero = SelectedHero();
                        if (hero >= 0 && selection.Count == 1)
                        {
                            match.CopyHeroMembers(0, hero, trainees);
                            trainees.Add(hero);
                        }
                        if (stop) match.QueueStopTraining(0, trainees);
                        else match.QueueTraining(0, trainees);
                    }
                    else if (!shift) SetTerritoryOverlay(!TerritoryOverlayVisible);
                }
                if (keys.tabKey.wasPressedThisFrame) { TryCancelHudTarget(); formationMenuHero = -1; fieldInventoryOpen=false; SelectAll(); tacticalPage = SelectedHero() < 0; }
                if (!dragging)
                {
                    bool control = keys.leftCtrlKey.isPressed || keys.rightCtrlKey.isPressed;
                    for (int i = 0; i < 9; i++)
                        if (keys[GroupKeys[i]].wasPressedThisFrame)
                        {
                            if (control) controlGroups.Store(i, selection);
                            else
                            {
                                selectedSettlement = -1; selectedStructure = -1; selectedStonehenge = selectedRuin = -1;
                                TryCancelHudTarget(); formationMenuHero = -1;
                                controlGroups.Recall(i, selection, id => match.TryGetUnit(id, out UnitState unit) && match.CanControlUnit(0,unit));
                                match.ExpandHeroSelection(0, selection, selectedIds);
                                pendingTactical = TacticalOrderMode.None; pendingWrath = false; pendingRitual = null; tacticalPage = SelectedHero() < 0;
                                strategicDirty = true;
                            }
                        }
                }
                if (keys.f8Key.wasPressedThisFrame) captureRequested = true;
                if (keys.f5Key.wasPressedThisFrame)
                {
                    bool control = keys.leftCtrlKey.isPressed || keys.rightCtrlKey.isPressed;
                    if (UsesClassicGameplay && !control) diplomacyOpen = !diplomacyOpen;
                    else if (!frontendAttached) { ResetMatch(); return; }
                }
                if (UsesClassicGameplay && match.StructuresEnabled && keys.bKey.wasPressedThisFrame && selection.Count > 0) { bool arm = !pendingCatapult; TryCancelHudTarget(); pendingCatapult = arm; }
                if (UsesClassicGameplay && keys.gKey.wasPressedThisFrame && selection.Count > 0) { bool arm = !pendingEnter; TryCancelHudTarget(); pendingEnter = arm; }
                if (UsesClassicGameplay && keys.lKey.wasPressedThisFrame && selection.Count > 0)
                {
                    bool arm = !pendingLearn; TryCancelHudTarget(); pendingLearn = arm;
                }
                if (UsesClassicGameplay && HasGateSelection && !dragging) HandleGateHotkeys(keys);
                if (UsesClassicGameplay && !HasGateSelection && HasStructureSelection &&
                    OwnStructureSelection && keys.rKey.wasPressedThisFrame)
                    match.QueueStructureRepair(0,selectedStructure);
                if (UsesClassicGameplay && !HasStructureSelection && keys.rKey.wasPressedThisFrame && selection.Count == 0 && selectedSettlement >= 0)
                    match.QueueSettlementRepair(0,selectedSettlement);
                if (UsesClassicGameplay && keys.cKey.wasPressedThisFrame && selection.Count == 0 &&
                    (OwnStructureSelection && match.StructureAt(selectedStructure).Kind == ClassicStructureKind.Tavern ||
                     !HasStructureSelection && selectedSettlement >= 0 && match.SettlementAt(selectedSettlement).Kind == SettlementKind.Village))
                    match.QueueRecruit(0, HasStructureSelection ? match.StructureAt(selectedStructure).Site : selectedSettlement, ClassicUnitClass.Peasant);
                if (UsesClassicGameplay && keys.cKey.wasPressedThisFrame && selection.Count > 0) { bool arm = !pendingCapture; TryCancelHudTarget(); pendingCapture = arm; }
                if (UsesClassicGameplay && keys.eKey.wasPressedThisFrame && selection.Count > 0) { bool arm = !pendingExplore; TryCancelHudTarget(); pendingExplore = arm; }
                if (keys.f6Key.wasPressedThisFrame && match.Fog == null) ToggleDynamicObstacle();
                if (keys.f7Key.wasPressedThisFrame) renderDiagnostics = !renderDiagnostics;
                if (keys.f9Key.wasPressedThisFrame)
                {
                    if (keys.leftCtrlKey.isPressed || keys.rightCtrlKey.isPressed) classicSettlements?.ToggleCenterLayerPreview();
                    else chunkRenderer?.ToggleNativeLightPreview();
                }
                if (keys.f10Key.wasPressedThisFrame)
                {
                    bool control = keys.leftCtrlKey.isPressed || keys.rightCtrlKey.isPressed;
                    if (NativeEmptyMenu && requestFrontendPause != null && !control)
                    {
                        requestFrontendPause.Invoke();
                        return;
                    }
                    chunkRenderer?.ToggleNativeShorePreview();
                }
                if (keys.f11Key.wasPressedThisFrame)
                {
                    if (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed) fogRenderer?.ToggleEdgePreview();
                    else chunkRenderer?.ToggleNativeLightMap();
                }
                if (keys.f12Key.wasPressedThisFrame)
                {
                    if (keys.leftCtrlKey.isPressed || keys.rightCtrlKey.isPressed) combatEffectPreview = !combatEffectPreview;
                    else if (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed)
                    {
                        environmentMotionPreview = !environmentMotionPreview;
                        classicSettlements?.SetVegetationPreview(environmentMotionPreview);
                    }
                    else chunkRenderer?.ToggleNativeSeamPreview();
                }
            }

            if (!dragging && !IsStrategicView)
            {
                if (inside && !overHud && !mouse.leftButton.isPressed)
                {
                    Vector3 viewport = view.ScreenToViewportPoint(point);
                    Vector2 normalized = new Vector2(viewport.x, viewport.y);
                    if (preferences.edgePan && direction.sqrMagnitude == 0f)
                        direction = ClassicCameraRig.EdgeDirection(normalized);
                    float wheel = mouse.scroll.ReadValue().y;
                    if (InputSystem.settings.scrollDeltaBehavior == InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange &&
                        (Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor))
                        wheel /= 120f;
                    if (wheel != 0f)
                    {
                        bool zoom = keys != null && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed);
                        if (zoom || !match.ClassicRules) cameraRig.ZoomAt(wheel * (preferences.invertZoom ? -1f : 1f),
                            normalized, view.aspect, preferences.zoomSpeed);
                        else CycleFieldHero(wheel > 0f);
                    }
                }
                cameraRig.Pan(direction, preferences.panSpeed, Time.unscaledDeltaTime);
                cameraRig.Advance(Time.unscaledDeltaTime);
                cameraRig.Apply(view);
            }
            if (mouse == null) return;
            if (dragging)
            {
                Rect rect = view.pixelRect;
                rect.yMin = Mathf.Max(rect.yMin, BattleLayout.Bottom.height);
                rect.yMax = Mathf.Min(rect.yMax, Screen.height - BattleLayout.Top.height);
                dragEnd = new Vector2(Mathf.Clamp(point.x, rect.xMin, rect.xMax), Mathf.Clamp(point.y, rect.yMin, rect.yMax));
                bool additive = keys != null && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed);
                if (mouse.leftButton.isPressed && (dragPreviewActive || !ClassicBattleLayout.IsSelectionClick(dragStart,dragEnd)))
                {
                    if (!dragPreviewActive)
                    {
                        TryCancelHudTarget(); formationMenuHero=-1;
                        pendingTransport=TransportAction.None; pendingTactical=TacticalOrderMode.None;
                        pendingWrath=false; pendingRitual=null;
                    }
                    if (IsStrategicView) cameraRig.ResetStrategicBuilding();
                    dragPreviewActive=true;
                    RefreshDragSelection(dragEnd,additive);
                }
                if (mouse.leftButton.wasReleasedThisFrame)
                {
                    // A short world click must not become a pick beneath an opaque HUD or outside the viewport.
                    if (!dragPreviewActive && !ClassicBattleLayout.AcceptSelectionRelease(dragStart, point, dragEnd, inside, overHud))
                    {
                        dragging = false;
                        return;
                    }
                    if (IsStrategicView && match.ClassicRules && !dragPreviewActive &&
                        ClassicBattleLayout.IsSelectionClick(dragStart,dragEnd))
                    {
                        dragging = false;
                        NavigateFromStrategicMap(dragEnd);
                        return;
                    }
                    pendingTransport = TransportAction.None; pendingTactical = TacticalOrderMode.None; pendingWrath = false; pendingRitual = null;
                    TryCancelHudTarget(); formationMenuHero = -1;
                    if (dragPreviewActive || !ClassicBattleLayout.IsSelectionClick(dragStart,dragEnd))
                        RefreshDragSelection(dragEnd,additive);
                    else SelectAt(dragEnd, additive);
                    dragPreviewActive=false;
                    tacticalPage = SelectedHero() < 0;
                    dragging = false;
                }
                else if (!mouse.leftButton.isPressed) dragging = false;
                return;
            }
            if (inside && !overHud && mouse.rightButton.wasPressedThisFrame) IssueOrder(point);
        }

        /// <summary>Capture minimap drags independently of world selection and command clicks.</summary>
        private bool HandleMinimapInput(Mouse mouse, Vector2 screen)
        {
            if (mouse == null || hudMinimap?.Texture == null || !expandedMinimap && !minimapDrag && HideCompactMinimap)
            {
                minimapDrag = false;
                return false;
            }
            var layout = BattleLayout;
            Vector2 point = layout.PanelPoint(screen);
            bool insideExpanded = expandedMinimap && layout.ExpandedMinimap.Contains(point);
            if (!minimapDrag && !insideExpanded && HideCompactMinimap) return false;
            if (!minimapDrag && insideExpanded && mouse.leftButton.wasPressedThisFrame &&
                layout.ExpandedMinimapClose.Contains(point))
            {
                expandedMinimap = false;
                cameraRig.Stop();
                return true;
            }
            Rect image = layout.MinimapImage(hudMinimap.Aspect, minimapDrag ? minimapDragExpanded : insideExpanded);
            if (mouse.leftButton.wasPressedThisFrame && image.Contains(point))
            {
                minimapDrag = true;
                minimapDragExpanded = insideExpanded;
                armedCommand = -1;
                SetStrategicView(false);
                cameraRig.Stop();
            }
            if (!minimapDrag)
            {
                if (insideExpanded) cameraRig.Stop();
                return insideExpanded;
            }
            if (mouse.leftButton.isPressed || mouse.leftButton.wasReleasedThisFrame)
            {
                cameraRig.Center(hudMinimap.WorldPoint(image, point));
                cameraRig.Advance(Time.unscaledDeltaTime);
                cameraRig.Apply(view);
            }
            if (!mouse.leftButton.isPressed) minimapDrag = false;
            return true;
        }

        /// <summary>Display full command text after a stable hover without capturing pointer input.</summary>
        private void DrawCommandTooltip(ClassicBattleLayout layout, int hovered, string title, int nativeMask)
        {
            if (hovered < 0 || string.IsNullOrEmpty(title))
            {
                tooltipCommand = -1;
                tooltipTitle = null;
                return;
            }
            if (tooltipCommand != hovered || tooltipTitle != title)
            {
                tooltipCommand = hovered;
                tooltipTitle = title;
                tooltipSince = Time.unscaledTime;
                return;
            }
            if (Time.unscaledTime - tooltipSince < .35f) return;
            float scale = layout.Scale;
            float width = Mathf.Min(layout.Width - 8 * scale, Mathf.Max(160 * scale, title.Length * 7 * scale));
            float x = Mathf.Clamp(HudCommandRect(layout, hovered, nativeMask).center.x - width * .5f, 4 * scale, layout.Width - width - 4 * scale);
            var rect = new Rect(x, layout.Bottom.y - 30 * scale, width, 27 * scale);
            battleHud.Box(rect, "");
            battleHud.Label(rect, title, 13 * scale, true);
        }

        /// <summary>Primary commands and the page switch change meaning with the current selection.</summary>
        private int HitHudCommand(Vector2 point)
        {
            var layout = BattleLayout;
            if (!layout.Bottom.Contains(point)) return -1;
            return BuildingCommandContext ? HitBuildingCommand(point) : NativeEmptyMenu
                ? layout.HitNativeEmptyCommand(point) : UsesNativeContextCommands
                    ? layout.HitNativeContextCommand(point, NativeContextMask()) : layout.HitCommand(point);
        }

        private Rect HudCommandRect(ClassicBattleLayout layout, int index, int nativeMask) => BuildingCommandContext ? layout.BuildingCommandRect(index,buildingCommands.Count) : NativeEmptyMenu
            ? layout.NativeEmptyCommandRect(index) : UsesNativeContextCommands
                ? layout.NativeContextCommandRect(index, nativeMask) : layout.CommandRect(index);

        private bool UsesNativeContextCommands => localHud != null && match.ClassicRules;
        private bool DirectClassicHeroBar
        {
            get
            {
                if (!UsesNativeContextCommands || match.Result!=MatchResult.Running || ShowTacticalCommands || ShowFormationCommands || selectedSettlement>=0 || HasStructureSelection) return false;
                int hero=SelectedHero();
                return hero>=0 && IsExclusiveHeroSelection(hero);
            }
        }

        /// <summary>Source-backed command icons, including the fourth formation and contextual cancellation.</summary>
        private string DirectHeroIcon(int index) => index switch
        {
            0=>"move",1=>"attack",2=>"form-line",3=>"form-block",4=>"form-horse-wings",
            5=>"building-hero-build-catapult",6=>"stand-ground",7=>"patrol",8=>"building-hero-train",9=>"detach",
            _=>HasPendingHudTarget?"cancel":"form-ranged-wings"
        };

        private string DirectHeroTitle(int index) => index switch
        {
            0=>L("Move"),1=>L("Attack"),2=>FormationName(HeroFormation.Line),3=>FormationName(HeroFormation.Block),
            4=>FormationName(HeroFormation.HorseWings),5=>L("Build catapult"),6=>L("Stand ground"),
            7=>L("Patrol"),8=>L("Train"),9=>L("Detach"),_=>HasPendingHudTarget?L("Cancel command"):FormationName(HeroFormation.RangedWings)
        };

        private bool DirectHeroEnabled(int index,int hero) => index switch
        {
            5=>match.StructuresEnabled && !IsStrategicView,
            8=>!IsStrategicView,
            9=>match.HeroMemberCount(0,hero)>0,
            _=>true
        };

        /// <summary>Dispatch the immediate formation actions and retain explicit targeting for movement and attack.</summary>
        private void ExecuteDirectHeroCommand(int index,int hero)
        {
            if (index==10)
            {
                if (!TryCancelHudTarget()) match.QueueHeroFormation(0,hero,HeroFormation.RangedWings);
                return;
            }
            TryCancelHudTarget();
            switch (index)
            {
                case 0: pendingTactical=TacticalOrderMode.Move; break;
                case 1: EngageSelectedNow(); break;
                case 2: case 3: case 4: match.QueueHeroFormation(0,hero,FormationCommand(index-2)); break;
                case 5: pendingCatapult=true; break;
                case 6:
                    if (match.TryGetUnit(hero,out UnitState u))
                    {
                        ExpandOrderSelection();
                        match.QueueTacticalGround(0,orderSelection,TacticalOrderMode.StandGround,u.Position,false,hero);
                    }
                    break;
                case 7: pendingTactical=TacticalOrderMode.Patrol; break;
                case 8: ExpandOrderSelection(); match.QueueTraining(0,orderSelection); break;
                case 9: match.QueueHeroDetach(0,hero,null); break;
            }
        }

        /// <summary>Keep developer-only actions out of the normal Classic command strip; F7/F8 remain available.</summary>
        internal static bool NativeUtilityVisible(int index, bool diagnostics) =>
            diagnostics || index != (int)BattleCommand.Diagnostics && index != (int)BattleCommand.Capture;

        /// <summary>Compute the visible semantic command mask once for the current context.</summary>
        private int NativeContextMask() => NativeContextMask(HasMilitaryStructureSelection, ShowTacticalCommands,
            SelectedHero() >= 0, SelectedMulesOnly());

        private int NativeContextMask(bool military, bool tactical, bool hero, bool mules)
        {
            int mask = 0;
            for (int i = 0; i < ClassicBattleLayout.CommandCount; i++)
                if (CommandVisible(i, military, tactical, hero, mules)) mask |= 1 << i;
            return mask;
        }

        /// <summary>Match the displayed feedback rectangle for input blocking, including non-inventory units.</summary>
        private Rect NativeStatusRect(ClassicBattleLayout layout) => layout.ContextStatus(expandedMinimap, renderDiagnostics);

        private bool ShowsNativeStatus => localHud != null && match.ClassicRules && !BuildingCommandContext &&
            selection.Count > 0 && (renderDiagnostics || SelectedMulesOnly() || HasPendingHudTarget && SelectedInventoryUnit()<0);

        /// <summary>Describe local targeting intent without mutating an already queued order.</summary>
        private string PendingTargetHint()
        {
            if (pendingItemHero >= 0) return L(pendingItemTransfer ? "Transfer — right-click an owned unit" : "Use item — right-click target");
            if (pendingScoutSite >= 0) return L("Scout area — right-click the terrain");
            if (pendingLearn) return L("Learn — right-click a more experienced friendly unit");
            if (pendingEnter) return L("Enter — right-click an owned settlement");
            if (pendingCapture) return L("Capture — right-click a settlement");
            if (pendingExplore) return L("Explore — right-click starting point");
            if (pendingCatapult) return L("Build catapult — right-click the terrain");
            if (pendingWrath) return L("Wrath — right-click an enemy");
            if (pendingRitual.HasValue) return L("Ritual — right-click the terrain");
            if (pendingTransport != TransportAction.None) return L(pendingTransport.ToString()) + " — " +
                (pendingTransport == TransportAction.LoadFood || pendingTransport == TransportAction.LoadGold
                    ? L("Right-click an owned settlement") + " (Shift: 250 / 1000)"
                    : L("Right-click own or non-hostile settlement"));
            if (pendingTactical != TacticalOrderMode.None) return L(TacticalTitle(pendingTactical)) + " — " + L("Right-click destination (Shift queues)");
            return null;
        }

        /// <summary>Only expose source empty-menu commands backed by existing gameplay or frontend behavior.</summary>
        internal static bool NativeEmptyCommandAvailable(int index, bool frontend, bool diplomacy) =>
            index == 1 && diplomacy || index == 6 && frontend || index == 8;

        private static readonly Key[] ContextKeys = { Key.F1,Key.F2,Key.F3,Key.F4,Key.F5,Key.F6,
            Key.F7,Key.F8,Key.F9,Key.F10,Key.F11,Key.F12 };

        /// <summary>Bind every displayed bottom-bar slot to its current action, including research and recruitment.</summary>
        private static string ContextHotkeyLabel(int index) => index<0 || index>=36 ? "" :
            (index<12 ? "Shift+" : index<24 ? "Ctrl+Shift+" : "Alt+Shift+") + "F" + (index%12+1);

        private bool HandleContextHotkey(Keyboard keys)
        {
            if (keys==null || !match.ClassicRules || match.Result!=MatchResult.Running) return false;
            bool shift=keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed;
            bool control=keys.leftCtrlKey.isPressed || keys.rightCtrlKey.isPressed;
            bool alt=keys.leftAltKey.isPressed || keys.rightAltKey.isPressed;
            if (!shift && !control && !alt && keys.xKey.wasPressedThisFrame && HasTacticalSelection)
            { EngageSelectedNow(); return true; }
            if (!shift) return false;
            if (!control && !alt && keys.dKey.wasPressedThisFrame && selection.Count>0)
            {
                foreach (int id in selection)
                {
                    int commander=match.HeroCommander(0,id);
                    if (commander>=0) match.QueueHeroDetach(0,commander,new[] { id });
                }
                return true;
            }
            for (int i=0;i<ContextKeys.Length;i++)
            {
                if (!keys[ContextKeys[i]].wasPressedThisFrame) continue;
                int index=i+(control?12:alt?24:0);
                if (BuildingCommandContext) RefreshBuildingCommands();
                if ((BuildingCommandContext || index<ClassicBattleLayout.CommandCount) && CommandVisible(index) && CommandEnabled(index))
                { ExecuteHudCommand(index,keyboardShortcut:true); localAudio?.Click(); }
                return true;
            }
            return false;
        }

        /// <summary>Route the empty-menu action separately from the prototype contextual enum.</summary>
        private void ExecuteHudCommand(int index,bool keyboardShortcut=false)
        {
            if (!IsReady || paused) return;
            if (BuildingCommandContext) { ExecuteBuildingCommand(index,keyboardShortcut); return; }
            if (NativeEmptyMenu)
            {
                if (!CommandEnabled(index)) return;
                switch (index)
                {
                    case 1: diplomacyOpen = !diplomacyOpen; break;
                    case 6: requestFrontendPause?.Invoke(); break;
                    case 8: SetStrategicView(!IsStrategicView); break;
                }
                return;
            }
            ExecuteBattleCommand((BattleCommand)index);
        }

        /// <summary>Resolve source order, preserving the QLoad/QSave label/image inversion.</summary>
        private static (string key, string title) NativeEmptyCommand(int index) => index switch
        {
            0 => ("help", "Help"),
            1 => ("diplomacy", "Diplomacy (F5)"),
            2 => ("save", "Quick save"),
            3 => ("party", "Select party"),
            4 => ("notes", "Notes"),
            5 => ("load", "Quick load"),
            6 => ("main-menu", "Main menu (F10)"),
            7 => ("chat", "Chat"),
            _ => ("map", "Minimap / overview (Space)")
        };

        /// <summary>Draw the nine original slots, with disabled art and explanatory tooltips for unimplemented actions.</summary>
        private void DrawNativeEmptyCommands(ClassicBattleLayout layout, Vector2 pointer, out int hovered, out string title)
        {
            hovered = -1; title = null;
            for (int i = 0; i < ClassicBattleLayout.NativeEmptyCommandCount; i++)
            {
                Rect slot = layout.NativeEmptyCommandRect(i);
                var command = NativeEmptyCommand(i);
                bool enabled = CommandEnabled(i), hover = slot.Contains(pointer);
                int state = !enabled ? 2 : hover || armedCommand == i || i == 1 && diplomacyOpen || i == 8 && IsStrategicView ? 1 : 0;
                var icon = localHud.Get(hudNation + (i == 8 ? "-map-" : "-empty-" + command.key + "-") + state);
                if (icon != null) battleHud.Icon(slot, icon);
                else
                {
                    battleHud.Box(slot, "", false, enabled && state == 1);
                    battleHud.Label(slot, enabled ? L(command.title) : "× " + L(command.title), 10 * layout.Scale, true, true);
                }
                if (hover)
                {
                    hovered = i;
                    title = enabled ? L(command.title) : L(command.title) + " — unavailable";
                }
            }
        }

        private static bool ContextSensitiveCommand(int index) => index < 4 || index == (int)BattleCommand.Roster;

        /// <summary>Use the same visibility predicate for drawing, pressing and releasing a contextual slot.</summary>
        private bool CommandVisible(int index) => BuildingCommandContext ? (uint)index < (uint)buildingCommands.Count : NativeEmptyMenu ? (uint)index < ClassicBattleLayout.NativeEmptyCommandCount : CommandVisible(index,
            HasMilitaryStructureSelection, ShowTacticalCommands, SelectedHero() >= 0, SelectedMulesOnly());

        /// <summary>Reuse already resolved HUD context when evaluating all visible slots.</summary>
        private bool CommandVisible(int index, bool military, bool tactical, bool hero, bool mules)
        {
            if (DirectClassicHeroBar) return (uint)index<ClassicBattleLayout.CommandCount;
            if (UsesNativeContextCommands && (ShowsRuin || ShowsTeutonCamp) && !renderDiagnostics) return index==(int)BattleCommand.Map;
            if (UsesNativeContextCommands && !NativeUtilityVisible(index, renderDiagnostics)) return false;
            if (!ContextSensitiveCommand(index)) return true;
            if (index == (int)BattleCommand.Roster && match.ClassicRules && HasPendingHudTarget) return true;
            if (military || ShowsStonehenge) return false;
            if (index == (int)BattleCommand.Roster) return match.ClassicRules && hero;
            if (!match.ClassicRules || tactical || hero || mules) return true;
            return false; // Classic recruitment is exposed only through a selected building.
        }

        /// <summary>Share action availability between pointer dispatch and presentation; simulation still revalidates on tick.</summary>
        private bool CommandEnabled(int index) => BuildingCommandContext ? (uint)index < (uint)buildingCommands.Count && buildingCommands[index].enabled : NativeEmptyMenu ? NativeEmptyCommandAvailable(index, requestFrontendPause != null, match.PlayerCount > 1) : DirectClassicHeroBar ? DirectHeroEnabled(index,SelectedHero()) : index >= 4 || CommandEnabled(index,
            HasMilitaryStructureSelection,ShowTacticalCommands,SelectedHero(),SelectedMulesOnly());

        /// <summary>Reuse the context calculated for the current HUD refresh instead of rescanning large selections per slot.</summary>
        private bool CommandEnabled(int index,bool military,bool tactical,int hero,bool mules)
        {
            if (DirectClassicHeroBar) return match.Result==MatchResult.Running && DirectHeroEnabled(index,hero);
            if (index >= 4) return true;
            if (match.Result != MatchResult.Running || military) return false;
            if (!match.ClassicRules)
            {
                var spec = Balance.Get((UnitKind)index);
                var stock = match.GetStock(0);
                return Balance.CanRecruit((UnitKind)index) && stock.Gold >= spec.Gold && stock.Food >= spec.Food;
            }
            if (tactical || ShowFormationCommands) return true;
            if (hero >= 0)
            {
                if (index == 0) return match.HasHeroAttachCandidates(0,hero,selection);
                if (index == 1)
                {
                    if (selection.Count == 1) return match.HeroMemberCount(0,hero) > 0;
                    foreach (int id in selection) if (match.HeroCommander(0,id) == hero) return true;
                    return false;
                }
                return true;
            }
            if (mules) return true;
            return false;
        }

        /// <summary>Capture the meaning of the currently displayed contextual commands, not just their slot number.</summary>
        private (int settlement, int structure, int hero, int page, int mode, int result) CommandContext()
        {
            int mode = BuildingCommandContext ? 9 : NativeEmptyMenu ? 7 : DirectClassicHeroBar ? 10 : ShowFormationCommands ? 8 : !match.ClassicRules ? 0 : HasMilitaryStructureSelection ? 1 : ShowTacticalCommands ? 2 :
                SelectedHero() >= 0 ? 3 : SelectedMulesOnly() ? 4 : HasTacticalSelection ? 5 : 6;
            return (selectedSettlement, selectedStructure, SelectedHero(), rosterPage,
                mode + (HasPendingHudTarget ? 16 : 0) + (UsesNativeContextCommands && renderDiagnostics ? 32 : 0), (int)match.Result);
        }

        /// <summary>Dispatch only commands supported by the current prototype.</summary>
        private void EngageSelectedNow()
        {
            TryCancelHudTarget();
            ExpandOrderSelection();
            match.QueueEngageNow(0,orderSelection);
        }

        private void ExecuteBattleCommand(BattleCommand command)
        {
            if (!IsReady || paused || !CommandVisible((int)command) || !CommandEnabled((int)command)) return;
            if (DirectClassicHeroBar) { ExecuteDirectHeroCommand((int)command,SelectedHero()); return; }
            if (command == BattleCommand.Roster && TryCancelHudTarget()) return;
            if ((int)command <= (int)BattleCommand.Cavalry)
            {
                if (HasMilitaryStructureSelection) return;
                if (match.Result == MatchResult.Running)
                {
                    int hero = SelectedHero();
                    if (ShowTacticalCommands)
                    {
                        TacticalOrderMode mode = TacticalButton((int)command);
                        bool cancel = pendingTactical == mode;
                        TryCancelHudTarget();
                        if (mode==TacticalOrderMode.AttackMove) EngageSelectedNow();
                        else if (!cancel) pendingTactical = mode;
                    }
                    else if (hero >= 0 && ShowFormationCommands)
                    {
                        TryCancelHudTarget();
                        match.QueueHeroFormation(0, hero, FormationCommand((int)command));
                        formationMenuHero = -1;
                    }
                    else if (hero >= 0) { TryCancelHudTarget(); ExecuteHeroCommand(hero, (int)command); }
                    else if (match.ClassicRules && SelectedMulesOnly())
                    {
                        var action = (TransportAction)((int)command + 1);
                        bool cancel = pendingTransport == action;
                        TryCancelHudTarget();
                        if (!cancel) pendingTransport = action;
                    }
                    else if (!match.ClassicRules) match.QueueRecruit(0, (UnitKind)command);
                    // Classic recruitment is dispatched exclusively by the selected building.
                }
                return;
            }
            switch (command)
            {
                case BattleCommand.SelectAll: TryCancelHudTarget(); formationMenuHero = -1; SelectAll(); tacticalPage = SelectedHero() < 0; break;
                case BattleCommand.Focus: SetStrategicView(false); CenterSelection(); break;
                case BattleCommand.Map: SetStrategicView(!IsStrategicView); break;
                case BattleCommand.Territory: SetTerritoryOverlay(!TerritoryOverlayVisible); break;
                case BattleCommand.Diagnostics: renderDiagnostics = !renderDiagnostics; break;
                case BattleCommand.Capture: captureRequested = true; break;
                case BattleCommand.Roster:
                    if (HasMilitaryStructureSelection) break;
                    if (ShowFormationCommands) { formationMenuHero = -1; break; }
                    TryCancelHudTarget();
                    if (HasTacticalSelection) tacticalPage = !tacticalPage;
                    else if (match.ClassicRules) rosterPage = (rosterPage + 1) % 3;
                    break;
            }
        }

        /// <summary>Use the exact layout rectangles for both rendering and world pointer blocking.</summary>
        private bool IsOverHud(Vector2 point) => BattleLayout.Blocks(BattleLayout.PanelPoint(point), renderDiagnostics) ||
            expandedMinimap && BattleLayout.ExpandedMinimap.Contains(BattleLayout.PanelPoint(point)) ||
            localHud != null && NativeStatusRect(BattleLayout).Contains(BattleLayout.PanelPoint(point)) && ShowsNativeStatus ||
            BlocksConquestHud(BattleLayout.PanelPoint(point));

        /// <summary>Reserve both information and command bars for strategic fit.</summary>
        private Rect StrategicViewport()
        {
            var layout = BattleLayout;
            return match.ClassicRules
                ? Rect.MinMaxRect(0,layout.Bottom.height/layout.Height,1,1-layout.Top.height/layout.Height)
                : layout.StrategicViewport();
        }

        /// <summary>Cancel pointer capture and preserve calibrated tactical density when the render viewport changes.</summary>
        private void UpdateTacticalViewport()
        {
            int width = view.pixelWidth, height = view.pixelHeight;
            if (width <= 0 || height <= 0 || (width == tacticalViewportWidth && height == tacticalViewportHeight)) return;
            if (preserveTacticalDensity) cameraRig.ResizeTactical(tacticalViewportHeight, height);
            cameraRig.Stop();
            tacticalViewportWidth = width; tacticalViewportHeight = height;
            dragging = minimapDrag = false; armedCommand = -1;
            suppressInputThroughFrame = Time.frameCount + 1;
            if (!IsStrategicView) cameraRig.Apply(view);
        }

        /// <summary>Refit on resolution/aspect changes and cancel any drag with a stale projection.</summary>
        private void UpdateStrategicFit()
        {
            if (view.pixelWidth <= 0 || view.pixelHeight <= 0 ||
                (strategicWidth == view.pixelWidth && strategicHeight == view.pixelHeight)) return;
            strategicWidth = view.pixelWidth; strategicHeight = view.pixelHeight;
            dragging = false;
            cameraRig.FitStrategic(view.aspect, StrategicViewport());
            cameraRig.Apply(view);
            RefreshTerrainChunks();
            strategicDirty = true;
            RefreshStrategic();
        }

        /// <summary>Switch only presentation and preserve the current tactical pose, selection and pending orders.</summary>
        public void SetStrategicView(bool enabled)
        {
            if (!IsReady || paused || enabled == IsStrategicView) return;
            dragging = false;
            cameraRig.Stop();
            if (enabled)
            {
                expandedMinimap = false; minimapDrag = false;
                cameraRig.EnterStrategic(view.aspect, StrategicViewport());
                strategicWidth = view.pixelWidth; strategicHeight = view.pixelHeight;
                foreach (GameObject obj in unitViews) if (obj != null) obj.SetActive(false);
                armyRenderer?.SetVisible(false);
                strategicRenderer.SetVisible(true);
                strategicDirty = true;
            }
            else
            {
                strategicRenderer.SetVisible(false);
                cameraRig.ExitStrategic();
                armyRenderer?.SetVisible(true);
            }
            cameraRig.Apply(view);
            territoryRenderer?.SetVisible(IsStrategicView ? strategicTerritories : tacticalTerritories);
            RefreshViews();
        }

        /// <summary>Change only the current view's overlay preference, without changing simulation or selection.</summary>
        public void SetTerritoryOverlay(bool enabled)
        {
            if (!IsReady || paused || territoryRenderer == null) return;
            if (IsStrategicView) strategicTerritories = enabled; else tacticalTerritories = enabled;
            territoryRenderer.SetVisible(enabled);
        }

        /// <summary>Opt in to the combined presentation candidate once, without changing simulation or benchmark defaults.</summary>
        private void ApplyInitialWorldPreview()
        {
            if (!frontendAttached || !preferences.localWorldPreview || nativePlan == null || classicRenderBenchmark) return;
            if (chunkRenderer != null)
            {
                if (!chunkRenderer.NativeLightPreview) chunkRenderer.ToggleNativeLightPreview();
                if (!chunkRenderer.NativeShorePreview) chunkRenderer.ToggleNativeShorePreview();
                if (!chunkRenderer.NativeSeamPreview) chunkRenderer.ToggleNativeSeamPreview();
            }
            if (fogRenderer != null && !fogRenderer.EdgePreview) fogRenderer.ToggleEdgePreview();
            if (classicSettlements != null && !classicSettlements.CenterLayerPreview) classicSettlements.ToggleCenterLayerPreview();
            combatEffectPreview = environmentMotionPreview = !preferences.reduceEnvironmentEffects;
            classicSettlements?.SetVegetationPreview(environmentMotionPreview);
        }

        /// <summary>Bind the mask to the current match; a failed visual setup cannot reveal enemy entities.</summary>
        private void CreateFogRenderer()
        {
            if (match.Fog == null) return;
            fogRenderer = new FogOverlayRenderer(match.Fog, overlayGeometry, chunkVisibility);
        }

        /// <summary>Bind the presentation to the new match's static regions; benchmarks have no settlements.</summary>
        private void CreateTerritoryRenderer()
        {
            if (match.Territories == null) return;
            territoryRenderer = new TerritoryOverlayRenderer(match.Territories, overlayGeometry, chunkVisibility, playerColor, opponentColor, fogRenderer, match);
            territoryRenderer.SetVisible(IsStrategicView ? strategicTerritories : tacticalTerritories);
        }

        /// <summary>Rebuild buckets only after simulation or selection/projection changes.</summary>
        private void RefreshStrategic()
        {
            if (!strategicDirty && strategicTick == match.Tick) return;
            strategicRenderer.Refresh(match, selectedIds, view);
            strategicTick = match.Tick;
            strategicDirty = false;
        }

        /// <summary>Apply a local cursor only while the focused battle accepts pointer input.</summary>
        private void UpdateClassicCursor()
        {
            var mouse = Mouse.current;
            if (!preferences.localCursorPreview || localHud == null || mouse == null || paused ||
                !Application.isFocused || Application.isBatchMode || !view.pixelRect.Contains(mouse.position.ReadValue()))
            { ResetClassicCursor(); return; }
            // Explicit attack mode only: no inferred IDC_* resource mapping or per-frame unit scan.
            bool attack = !dragging && (pendingTactical == TacticalOrderMode.AttackMove || pendingWrath || pendingCatapult) &&
                !IsOverHud(mouse.position.ReadValue());
            if (!localHud.TryCursor(attack ? "cursor-sward" : "cursor-arow",out var cursor,out var hotspot))
            { ResetClassicCursor(); return; }
            if (activeClassicCursor == cursor) return;
            Cursor.SetCursor(cursor,hotspot,CursorMode.Auto);
            activeClassicCursor = cursor;
        }

        /// <summary>Release the match-owned pointer before menus, focus loss or texture disposal.</summary>
        private void ResetClassicCursor()
        {
            if (activeClassicCursor == null) return;
            Cursor.SetCursor(null,Vector2.zero,CursorMode.Auto);
            activeClassicCursor = null;
        }

        /// <summary>Stop match-owned sound and discard transient input when the view is disabled.</summary>
        private void OnDisable()
        {
            ResetClassicCursor();
            localAudio?.Reset(match?.Tick ?? -1);
            dragging = minimapDrag = false;
            armedCommand = tooltipCommand = -1;
            cameraRig?.Stop();
            accumulator = 0;
            suppressInputThroughFrame = Time.frameCount + 1;
        }

        /// <summary>Cancel transient drag and camera motion when application focus is lost.</summary>
        private void OnApplicationFocus(bool focused)
        {
            dragging = minimapDrag = false;
            armedCommand = tooltipCommand = -1;
            cameraRig?.Stop();
            suppressInputThroughFrame = Time.frameCount + 1;
            if (focused) return;
            ResetClassicCursor();
            TryCancelHudTarget();
            formationMenuHero = -1;
        }

        /// <summary>Get the home settlement center, or the map center for isolated benchmarks.</summary>
        /// <summary>Use the verified authored slot's original camera start only during initialization.</summary>
        private Vector3 InitialFocus() => nativePlan != null && nativePlan.TryGetSourceStart(0,out Position start)
            ? ToWorld(start) : HomeFocus();

        private Vector3 HomeFocus()
        {
            int home=match.HomeSettlement(0);
            if (home>=0) return ToWorld(match.SettlementAt(home).Position);
            return nativePlan!=null && nativePlan.TryGetSourceStart(0,out var start) ? ToWorld(start) : Vector3.zero;
        }

        private int lastWheelHero = -1;

        /// <summary>Cycle controllable field heroes by stable identity, without changing tactical zoom.</summary>
        private void CycleFieldHero(bool forward)
        {
            int current = SelectedHero();
            if (current < 0) current = lastWheelHero;
            int first = -1, last = -1, next = -1;
            for (int i=0;i<match.UnitCount;i++)
            {
                UnitState u = match.UnitAt(i);
                if (!u.OnField || !match.CanControlUnit(0,u) || match.HeroCapacity(0,u.Id)<=0) continue;
                if (first<0 || u.Id<first) first=u.Id;
                if (last<0 || u.Id>last) last=u.Id;
                if (forward ? u.Id>current && (next<0 || u.Id<next) :
                    u.Id<current && (next<0 || u.Id>next)) next=u.Id;
            }
            if (next<0) next=forward?first:last;
            if (next<0 || !match.TryGetUnit(next,out UnitState hero)) return;
            TryCancelHudTarget(); ClearHolderSelection(); ClearItemTarget();
            selectedSettlement=selectedStructure=selectedTeutonCamp=selectedStonehenge=selectedRuin=-1;
            selection.Clear(); selectedIds.Clear(); selection.Add(next); selectedIds.Add(next);
            match.ExpandHeroSelection(0,selection,selectedIds);
            tacticalPage=false; formationMenuHero=-1; fieldInventoryOpen=false;
            lastWheelHero=next; strategicDirty=true;
            cameraRig.Center(ToWorld(hero.Position));
        }

        /// <summary>Center the camera on the mean position of living selected units.</summary>
        private void CenterSelection()
        {
            Vector3 center = Vector3.zero;
            int count = 0;
            foreach (int id in selection)
            {
                if (!match.TryGetUnit(id, out UnitState unit)) continue;
                if (!unit.Alive) continue;
                center += ToWorld(unit.Position);
                count++;
            }
            if (count > 0) cameraRig.Center(center / count);
        }

        private void SelectAll()
        {
            selectedStructure = selectedRuin = selectedTeutonCamp = -1; pendingCatapult = false; pendingRitual = null;
            strategicDirty = true;
            selectedSettlement = -1;
            selection.Clear();
            for (int i = 0; i < match.UnitCount; i++)
            {
                UnitState unit = match.UnitAt(i);
                if (match.CanControlUnit(0,unit)) selection.Add(unit.Id);
            }
        }

        /// <summary>Pick the nearest visible unit; optionally consider eligible friendly commanders only.</summary>
        private int PickUnit(Vector2 point, int faction, bool heroOnly = false, bool preciseOrder = false)
        {
            int bestId = -1;
            bool bestHero = false;
            float pixelsPerMeter = view.pixelHeight / (2f * view.orthographicSize);
            float fallback = preciseOrder ? Mathf.Clamp(pixelsPerMeter * .65f, 6f, 18f) : 28f;
            float best = float.PositiveInfinity;
            for (int i = 0; i < match.UnitCount; i++)
            {
                UnitState unit = match.UnitAt(i);
                if (!unit.OnField || !match.CanSeeUnit(0, unit) || (faction == -2 ? !match.CanControlUnit(0,unit) : faction < 0 ? !match.IsHostile(0, unit.Faction) : unit.Faction != faction)) continue;
                bool hero = faction == 0 && match.HeroCapacity(faction, unit.Id) > 0;
                if (heroOnly && !hero) continue;
                float distance = UnitPickDistance(unit,point,pixelsPerMeter,preciseOrder,fallback);
                if (distance < best || (bestId >= 0 && distance == best && hero && !bestHero))
                { best = distance; bestId = unit.Id; bestHero = hero; }
            }
            return bestId;
        }

        /// <summary>Prefer the displayed sprite's actual bounds and a small usability margin.
        /// For missing art retain a scale-aware fallback without enlarging the simulation collision radius.</summary>
        private float UnitPickDistance(UnitState unit,Vector2 point,float pixelsPerMeter,bool precise,float fallback)
        {
            if (spriteRenderer != null && spriteRenderer.TryUnitScreenBounds(unit.Id,view,out Rect body))
            {
                return ClassicBattleLayout.UnitBodyPickDistance(body,point);
            }
            Vector3 screen=view.WorldToScreenPoint(ToWorld(unit.Position)+Vector3.up);
            if (screen.z<=0) return float.PositiveInfinity;
            float radius=UnitHitRadius(unit,pixelsPerMeter,precise,fallback);
            radius=Mathf.Max(radius,Mathf.Clamp(pixelsPerMeter*.85f,10f,32f));
            float distance=(new Vector2(screen.x,screen.y)-point).sqrMagnitude;
            return distance<=radius*radius?distance:float.PositiveInfinity;
        }

        /// <summary>Use source-class hit radii on authored maps, retaining the existing generated-world policy.</summary>
        private float UnitHitRadius(UnitState unit,float pixelsPerMeter,bool precise,float fallback) =>
            nativePlan != null && unit.ClassId != ClassicUnitClass.Legacy ?
                ClassicBattleLayout.NativeUnitHitRadius(ClassicUnitCatalog.SelectionRadiusReference(unit.ClassId),pixelsPerMeter,precise) : fallback;

        /// <summary>Pick the closest visible non-hostile teacher for any selected mage.</summary>
        private int PickLearningTarget(Vector2 point)
        {
            float pixelsPerMeter = view.pixelHeight / (2f * view.orthographicSize);
            float fallback = Mathf.Clamp(pixelsPerMeter * .65f, 6f, 18f);
            float best = float.PositiveInfinity; int result = -1;
            for (int i = 0; i < match.UnitCount; i++)
            {
                UnitState unit = match.UnitAt(i);
                if (!unit.OnField || !match.CanSeeUnit(0, unit) || match.IsHostile(0, unit.Faction)) continue;
                float distance=UnitPickDistance(unit,point,pixelsPerMeter,true,fallback);
                if (distance >= best) continue;
                foreach (int id in selection)
                    if (match.CanLearnFrom(0, id, unit.Id)) { result = unit.Id; best = distance; break; }
            }
            return result;
        }

        /// <summary>Recompute the live drag roster from the original selection, not the previous preview.</summary>
        private void RefreshDragSelection(Vector2 point,bool additive)
        {
            selection.Clear();
            if (additive) foreach (int id in dragSelectionBase)
                if (match.TryGetUnit(id,out UnitState u) && match.CanControlUnit(0,u)) selection.Add(id);
            SelectAt(point,additive,true);
            tacticalPage=SelectedHero()<0;
        }

        /// <summary>Focus a visible marker first. A second click on that marker enters tactical view.</summary>
        private void NavigateFromStrategicMap(Vector2 point)
        {
            int site = PickKnownSettlement(point,true);
            int structure = -1;
            if (site < 0 && classicSettlements != null)
                classicSettlements.TryPickBuilding(match,view,point,out structure,out site);
            if (structure >= 0 && match.StructureAt(structure).Kind == ClassicStructureKind.SettlementCenter)
            {
                site = match.StructureAt(structure).Site;
                structure = -1;
            }
            if (site >= 0 && match.TryGetKnownSettlement(0,site,out var known,out _))
            {
                ClearOverviewSelection();
                selectedSettlement = site;
                FocusBuilding(OverviewTarget.Site,site,ClassicSettlementRenderer.CenterVisualPosition(match,known));
                return;
            }
            if (structure >= 0 && match.CanSeeStructure(0,structure))
            {
                ClearOverviewSelection();
                SelectVisibleStructure(structure);
                FocusBuilding(OverviewTarget.Structure,structure,match.StructureAt(structure).Position);
                return;
            }
            if (TryPickTeutonCamp(point))
            {
                int camp = selectedTeutonCamp;
                ClearOverviewSelection();
                selectedTeutonCamp = camp;
                FocusBuilding(OverviewTarget.Camp,camp,match.TeutonCampAt(camp).Position);
                return;
            }
            if (!TryGroundOrderPoint(point,out Position destination)) return;
            cameraRig.SetStrategicReturnFocus(ToWorld(destination));
            SetStrategicView(false);

            void FocusBuilding(OverviewTarget kind,int id,Position anchor)
            {
                if (cameraRig.FocusStrategicBuilding(kind,id,ToWorld(anchor))) SetStrategicView(false);
            }

            void ClearOverviewSelection()
            {
                selection.Clear(); selectedIds.Clear(); ClearHolderSelection(); TryCancelHudTarget();
                selectedSettlement=selectedStructure=selectedTeutonCamp=selectedRuin=selectedStonehenge=-1;
                fieldInventoryOpen=false; researchOpen=false; strategicDirty=true;
            }
        }

        private void SelectAt(Vector2 point, bool additive, bool forceRectangle = false)
        {
            bool click = !forceRectangle && ClassicBattleLayout.IsSelectionClick(dragStart,point);
            fieldInventoryOpen=false;
            ClearHolderSelection();
            selectedTeutonCamp = selectedRuin = -1;
            selectedStonehenge = -1; pendingScoutSite = -1; ClearItemTarget(); pendingLearn = pendingEnter = pendingCapture = pendingExplore = pendingCatapult = false; pendingRitual = null;
            selectedStructure = -1; researchOpen = false;
            if (!additive) { selection.Clear(); selectedSettlement = -1; }
            selectedIds.Clear();
            foreach (int id in selection) selectedIds.Add(id);
            strategicDirty = true;
            if (IsStrategicView)
            {
                strategicRenderer.PickSelection(point, DragRect(dragStart, point), click, view, match);
                for (int i = 0; i < match.UnitCount; i++)
                {
                    UnitState unit = match.UnitAt(i);
                    if (match.CanControlUnit(0,unit) && strategicRenderer.IsPicked(unit) && selectedIds.Add(unit.Id))
                        selection.Add(unit.Id);
                }
            }
            else if (click)
            {
                int id = PickUnit(point, -2);
                if (id >= 0 && selectedIds.Add(id)) selection.Add(id);

            }
            else
            {
                Rect rect = DragRect(dragStart, point);
                for (int i = 0; i < match.UnitCount; i++)
                {
                    UnitState unit = match.UnitAt(i);
                    if (!unit.OnField || !match.CanControlUnit(0,unit)) continue;
                    Vector3 p = view.WorldToScreenPoint(ToWorld(unit.Position) + Vector3.up);
                    Vector2 center = spriteRenderer != null && spriteRenderer.TryUnitScreenBounds(unit.Id,view,out Rect body)
                        ? body.center : new Vector2(p.x,p.y);
                    if (p.z > 0 && rect.Contains(center) && selectedIds.Add(unit.Id))
                        selection.Add(unit.Id);
                }
            }
            if (selection.Count == 0 && !additive && click)
                {
                    if (!SelectStructureAt(point))
                    {
                        selectedSettlement = PickKnownSettlement(point,true);
                        if (selectedSettlement < 0 && !TryPickTeutonCamp(point)) selectedRuin=PickRuin(point);
                    }
                }
            if (selection.Count > 0) selectedSettlement = -1;
            match.ExpandHeroSelection(0, selection, selectedIds);
        }

        /// <summary>Inspect only known sites; never reveal an unseen owner or hidden capture progress.</summary>
        private int PickKnownSettlement(Vector2 point,bool selectionOnly=false)
        {
            if (!IsStrategicView && classicSettlements != null &&
                classicSettlements.TryPickBuilding(match,view,point,out _,out int pickedSite) && pickedSite >= 0) return pickedSite;
            int best = -1; float distance = float.PositiveInfinity;
            Position ground=default;
            bool generatedGround=!IsStrategicView && match.UsesGeneratedSettlementLayout && match.StructuresEnabled &&
                TryGroundOrderPoint(point,out ground);
            for (int i = 0; i < match.SettlementCount; i++)
            {
                if (!match.TryGetKnownSettlement(0, i, out SettlementState site, out _)) continue;
                if (generatedGround && site.Kind!=SettlementKind.Shipyard)
                {
                    bool fallback=classicSettlements?.HasSiteCard(i)!=true;
                    bool fallbackWings=site.Kind==SettlementKind.Village && classicSettlements?.HasGeneratedVillageWings(i)!=true;
                    if ((fallback || fallbackWings) && match.ContainsGeneratedCivicFootprint(match.SettlementCenterAt(i),ground)) return i;
                    continue;
                }
                if (!IsStrategicView && (classicSettlements?.HasSiteCard(i) == true || classicSettlements?.Handles(i) == true)) continue;
                Vector3 center = ToWorld(IsStrategicView && match.ClassicRules
                    ? ClassicSettlementRenderer.CenterVisualPosition(match,site) : site.Position);
                Vector3 screen = view.WorldToScreenPoint(center);
                if (screen.z <= 0) continue;
                float radius = IsStrategicView && match.ClassicRules ? StrategicMarkerRadius(site.Kind) :
                    IsStrategicView ? 14f : Mathf.Max(18f, ClassicSettlementRenderer.CardSize(site.Kind) *
                    view.pixelHeight / (4f * view.orthographicSize));
                float squared = (point - new Vector2(screen.x, screen.y)).sqrMagnitude;
                if (squared <= radius * radius && squared < distance) { best = i; distance = squared; }
            }
            return best;
        }

        private static Rect DragRect(Vector2 a, Vector2 b) =>
            Rect.MinMaxRect(Mathf.Min(a.x,b.x), Mathf.Min(a.y,b.y), Mathf.Max(a.x,b.x), Mathf.Max(a.y,b.y));

        private void IssueOrder(Vector2 screen)
        {
            if (HandleSelectedHolderExit(screen) || HandleTeutonCampExit(screen)) return;
            if (pendingScoutSite >= 0)
            {
                int site = pendingScoutSite; pendingScoutSite = -1;
                if (TryGroundOrderPoint(screen,out Position scoutPoint))
                {
                    RecordOrderFeedback(scoutPoint,match.QueueScoutArea(0,site,scoutPoint),false);
                }
                return;
            }
            if (pendingLearn)
            {
                pendingLearn = false;
                if (!IsStrategicView)
                {
                    int teacher = PickLearningTarget(screen);
                    if (teacher >= 0) foreach (int id in selection) match.QueueLearn(0, id, teacher);
                }
                return;
            }
            if (HandleRitualGround(screen)) return;
            Keyboard keys = Keyboard.current;
            bool append = keys != null && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed);
            bool alternative = keys != null && (keys.leftCtrlKey.isPressed || keys.rightCtrlKey.isPressed);
            TacticalOrderMode mode = pendingTactical != TacticalOrderMode.None ? pendingTactical : alternative ? TacticalOrderMode.AttackMove : TacticalOrderMode.Move;
            bool explicitGround = pendingTactical != TacticalOrderMode.None && pendingTactical != TacticalOrderMode.AttackMove;
            bool contextualAttach = pendingTactical == TacticalOrderMode.None && !alternative && !append;
            bool typeOrApproach = alternative && pendingTactical == TacticalOrderMode.None && !IsStrategicView;
            pendingTactical = TacticalOrderMode.None;
            if (pendingTransport != TransportAction.None)
            {
                int site = PickKnownSettlement(screen);
                int yard = PickStructure(screen);
                if (yard >= 0 && match.StructureAt(yard).Kind == ClassicStructureKind.Shipyard) site = match.StructureAt(yard).Site;
                if (site >= 0 && match.TryGetKnownSettlement(0, site, out SettlementState targetSite, out bool current) &&
                    current && (targetSite.Owner == 0 || targetSite.Owner >= 0 && !match.IsHostile(0,targetSite.Owner) &&
                        (pendingTransport == TransportAction.UnloadFood || pendingTransport == TransportAction.UnloadGold)))
                    foreach (int id in selection) match.QueueTransport(0, id, site, pendingTransport, append ? Match.SmallCargoLoad : Match.LargeCargoLoad);
                // Invalid targets cancel the pending UI command without issuing a move.
                pendingTransport = TransportAction.None;
                return;
            }
            if (contextualAttach && selection.Count == 0 && selectedSettlement >= 0 && match.ClassicRules &&
                (!HasStructureSelection || match.StructureAt(selectedStructure).Kind == ClassicStructureKind.Shipyard))
            {
                int destinationSite = PickKnownSettlement(screen);
                int targetStructure = PickStructure(screen);
                if (targetStructure >= 0 && match.StructureAt(targetStructure).Kind == ClassicStructureKind.Shipyard) destinationSite = match.StructureAt(targetStructure).Site;
                if (destinationSite >= 0 && match.TryGetKnownSettlement(0,destinationSite,out SettlementState tributeSite,out bool visible) && visible && tributeSite.Owner >= 0 && !match.IsHostile(0,tributeSite.Owner) &&
                    match.QueueTribute(0,selectedSettlement,destinationSite == selectedSettlement ? -1 : destinationSite))
                {
                    RecordGarrisonEntryFeedback(destinationSite);
                    return;
                }
            }
            if (pendingCatapult && HandleStructureOrder(screen,contextualAttach)) return;
            if (IsStrategicView && contextualAttach && selection.Count>0 && !HasPendingHudTarget)
            {
                int site=PickKnownSettlement(screen);
                if (site>=0 && match.TryGetKnownSettlement(0,site,out var known,out _) &&
                    (known.Owner<0 || match.IsHostile(0,known.Owner)))
                {
                    ExpandOrderSelection();
                    if (match.QueueCapture(0,orderSelection,site)) RecordGarrisonEntryFeedback(site);
                    return;
                }
            }
            int enemy, friendlyHero = -1;
            if (IsStrategicView)
            {
                int key = strategicRenderer.Pick(screen, -1, view, match);
                enemy = key < 0 ? -1 : strategicRenderer.Groups.At(key).Representative;
                // A grouped strategic marker does not identify a particular hero safely.
                int friendly = strategicRenderer.Pick(screen, 0, view);
                if (enemy < 0 && friendly >= 0 && strategicRenderer.Groups.At(friendly).Count == 1)
                    friendlyHero = strategicRenderer.Groups.At(friendly).Representative;
            }
            else
            {
                enemy = PickUnit(screen, -1, preciseOrder: true);
                if (match.ClassicRules && selection.Count > 0)
                {
                    friendlyHero = PickUnit(screen, 0, heroOnly: true, preciseOrder: true);
                    // Preserve explicit enemy clicks when a hostile is closer to the pointer.
                    if (friendlyHero >= 0 && enemy >= 0 &&
                        match.TryGetUnit(friendlyHero, out UnitState commander) && match.TryGetUnit(enemy, out UnitState hostile))
                    {
                        float ppm=view.pixelHeight/(2f*view.orthographicSize);
                        float fallback=Mathf.Clamp(ppm*.65f,6f,18f);
                        if (UnitPickDistance(hostile,screen,ppm,true,fallback) <
                            UnitPickDistance(commander,screen,ppm,true,fallback)) friendlyHero = -1;
                    }
                }
            }
            if (enemy >= 0 && (!match.TryGetUnit(enemy, out UnitState enemyState) || !match.IsHostile(0, enemyState.Faction))) enemy = -1;
            // An exact rendered unit body should win over the structure behind it.
            // A mere tolerance-margin hit never steals a building command.
            bool preferUnit = !IsStrategicView && selection.Count>0 && !explicitGround && spriteRenderer!=null &&
                !pendingEnter && !pendingCapture && !pendingExplore && !pendingLearn && pendingItemHero<0 &&
                ((contextualAttach && friendlyHero>=0 && spriteRenderer.TryUnitScreenBounds(friendlyHero,view,out Rect heroBody) && heroBody.Contains(screen)) ||
                 (enemy>=0 && spriteRenderer.TryUnitScreenBounds(enemy,view,out Rect enemyBody) && enemyBody.Contains(screen)));
            if (!explicitGround && enemy<0 && friendlyHero<0 && selection.Count>0 && !HasPendingHudTarget &&
                TryPickNeutralEnemy(screen,out int neutralCamp,out int neutralTarget,out var neutralPosition))
            {
                ExpandOrderSelection();
                bool accepted=match.QueueNeutralAttack(0,orderSelection,neutralCamp,neutralTarget);
                RecordOrderFeedback(neutralPosition,accepted);
                if (accepted) { neutralFeedbackCamp=neutralCamp; neutralFeedbackTarget=neutralTarget; }
                return;
            }
            if (!preferUnit && HandleStructureOrder(screen,contextualAttach)) return;
            if (HandleConquestOrder(screen, contextualAttach && !preferUnit, enemy)) return;
            if (pendingExplore)
            {
                pendingExplore = false;
                Ray exploreRay = view.ScreenPointToRay(screen);
                if (Terrain != null && TerrainProjection.TryPick(Terrain, exploreRay, out Position exploreStart)) match.QueueExplore(0, selection, exploreStart);
                else if (Terrain == null && new Plane(Vector3.up, Vector3.zero).Raycast(exploreRay, out float exploreDistance))
                {
                    Vector3 explorePoint = exploreRay.GetPoint(exploreDistance);
                    match.QueueExplore(0, selection, new Position(Mathf.RoundToInt(explorePoint.x * 1000), Mathf.RoundToInt(explorePoint.z * 1000)));
                }
                return;
            }
            if (typeOrApproach && enemy < 0 && match.ClassicRules && selection.Count > 0)
            {
                int friendly = PickUnit(screen, 0, preciseOrder: true);
                if (friendly >= 0)
                {
                    ExpandOrderSelection();
                    int commander = SelectedHero();
                    bool accepted = match.QueueApproachUnit(0, orderSelection, friendly, append,
                        commander >= 0 && IsExclusiveHeroSelection(commander) ? commander : -1);
                    if (match.TryGetUnit(friendly,out UnitState target)) RecordOrderFeedback(target.Position,accepted);
                    return;
                }
            }
            if (contextualAttach && friendlyHero >= 0 && match.TryQueueHeroAttachFromSelection(0, friendlyHero, selection))
            { RecordUnitOrderFeedback(friendlyHero,false); return; }
            if (!explicitGround && enemy >= 0)
            {
                int hero = SelectedHero();
                if (match.ClassicRules)
                {
                    ExpandOrderSelection();
                    bool accepted = typeOrApproach
                        ? match.QueueAttackUnitType(0, orderSelection, enemy, append, hero >= 0 && IsExclusiveHeroSelection(hero) ? hero : -1)
                        : match.QueueTacticalAttack(0, orderSelection, enemy, append, hero >= 0 && IsExclusiveHeroSelection(hero) ? hero : -1);
                    foreach (int id in orderSelection)
                        if (match.TryGetUnit(id,out UnitState vessel) && vessel.ClassId == ClassicUnitClass.ShipL)
                            accepted |= match.QueueShipAttack(0,id,enemy);
                    if (selection.Count > 0 && accepted) RecordUnitOrderFeedback(enemy,true);
                    else if (selection.Count > 0 && match.TryGetUnit(enemy,out UnitState target)) RecordOrderFeedback(target.Position,false);
                }
                else if (hero >= 0 && IsExclusiveHeroSelection(hero)) match.QueueHeroAttack(0, hero, enemy);
                else
                {
                    ExpandOrderSelection();
                    foreach (int id in orderSelection) match.QueueAttack(0, id, enemy);
                }
                return;
            }
            if (TryGroundOrderPoint(screen,out Position destination))
                IssueMove(destination,mode,append,contextualAttach);
        }

        /// <summary>Resolve exactly one selected owned commander for contextual commands.</summary>
        private int SelectedHero()
        {
            if (!match.ClassicRules || selectedSettlement >= 0) return -1;
            int hero = -1;
            foreach (int id in selection)
            {
                if (match.HeroCapacity(0, id) == 0) continue;
                if (hero >= 0) return -1;
                hero = id;
            }
            return hero;
        }

        /// <summary>Keep formation orders distinct from mixed selections containing independent soldiers.</summary>
        private bool IsExclusiveHeroSelection(int hero)
        {
            foreach (int id in selection)
                if (id != hero && match.HeroCommander(0, id) != hero) return false;
            return true;
        }

        /// <summary>Expand selected commanders once, deduplicating members and explicit selections.</summary>
        private void ExpandOrderSelection()
        {
            orderSelection.Clear(); orderSelectionIds.Clear();
            foreach (int id in selection)
            {
                if (orderSelectionIds.Add(id)) orderSelection.Add(id);
                if (match.HeroCapacity(0, id) == 0) continue;
                match.CopyHeroMembers(0, id, squadMembers);
                foreach (int member in squadMembers)
                    if (orderSelectionIds.Add(member)) orderSelection.Add(member);
            }
        }

        /// <summary>Dispatch a move and show immediate local feedback for the ground click.</summary>
        private void IssueMove(Position destination, TacticalOrderMode mode, bool append, bool contextualHero)
        {
            if (selection.Count == 0 || match.Result != MatchResult.Running) return;
            int hero = SelectedHero();
            bool queued;
            if (match.ClassicRules && contextualHero && !append && mode == TacticalOrderMode.Move &&
                !IsStrategicView && hero >= 0 && IsExclusiveHeroSelection(hero) &&
                match.QueueHeroSmartMove(0, hero, destination)) queued = true;
            else if (match.ClassicRules)
            {
                ExpandOrderSelection();
                queued = match.QueueTacticalGround(0, orderSelection, mode, destination, append, hero >= 0 && IsExclusiveHeroSelection(hero) ? hero : -1);
                foreach (int id in orderSelection) if (match.TryGetUnit(id,out UnitState vessel))
                {
                    if (Match.IsFlyingAnimal(vessel.ClassId)) queued |= match.QueueAnimalFlight(0,id,destination);
                    else if (Match.IsWaterUnit(vessel.ClassId)) queued |= match.IsNavigableWater(destination) ? match.QueueShipMove(0,id,destination) : match.QueueUnloadShip(0,id,destination);
                }
            }
            else if (hero >= 0 && IsExclusiveHeroSelection(hero)) queued = match.QueueHeroMove(0, hero, destination);
            else { ExpandOrderSelection(); queued = match.QueueFormationMove(0, orderSelection, destination); }
            RecordOrderFeedback(destination,queued);
        }

        /// <summary>Retain the clicked world location and actual queue admission, without predicting success.</summary>
        private void RecordOrderFeedback(Position position,bool accepted,bool unitCommand = true)
        {
            moveFeedbackUnit=-1;
            neutralFeedbackTarget=-1;
            moveFeedbackPosition=position;
            moveFeedbackStarted=Time.unscaledTime;
            moveFeedbackAccepted=accepted;
            if (accepted && unitCommand) localAudio?.Acknowledge(match,selection);
        }

        /// <summary>Track the acknowledged visible target by stable identity, not its old ground position.</summary>
        private void RecordUnitOrderFeedback(int id,bool hostile)
        {
            if (!match.TryGetUnit(id,out UnitState u)) return;
            RecordOrderFeedback(u.Position,true);
            moveFeedbackUnit=id; moveFeedbackHostile=hostile;
        }

        /// <summary>Project the short-lived order pulse from the clicked world location, even while the camera pans.</summary>
        private void DrawMoveFeedback()
        {
            float progress = (Time.unscaledTime - moveFeedbackStarted) / MoveFeedbackDuration;
            if (progress < 0f || progress >= 1f) return;
            if (neutralFeedbackTarget>=0)
            {
                if (!match.TryGetNeutralAttackTarget(0,neutralFeedbackCamp,neutralFeedbackTarget,out var target,out _)) return;
                Vector3 marker=view.WorldToScreenPoint(ToWorld(target)+Vector3.up);
                if (marker.z>0 && !IsOverHud(new Vector2(marker.x,marker.y)))
                    battleHud.TargetPulse(new Rect(marker.x-15,Screen.height-marker.y-19,30,38),true,progress);
                return;
            }
            if (moveFeedbackUnit>=0)
            {
                if (!match.TryGetUnit(moveFeedbackUnit,out UnitState u) || !u.OnField || !match.CanSeeUnit(0,u)) return;
                Vector3 marker=view.WorldToScreenPoint(ToWorld(u.Position)+Vector3.up);
                if (marker.z<=0 || IsOverHud(new Vector2(marker.x,marker.y))) return;
                Rect body;
                if (IsStrategicView || spriteRenderer==null || !spriteRenderer.TryUnitScreenBounds(u.Id,view,out body))
                    body=new Rect(marker.x-12,marker.y-14,24,28);
                Rect targetRect=new Rect(body.xMin-3,Screen.height-body.yMax-3,body.width+6,body.height+6);
                if (!targetRect.Overlaps(BattleLayout.Top) && !targetRect.Overlaps(BattleLayout.Bottom))
                    battleHud.TargetPulse(targetRect,moveFeedbackHostile,progress);
                return;
            }
            Vector3 world = ToWorld(moveFeedbackPosition);
            if (Terrain != null) world.y = Terrain.SurfaceHeightAt(moveFeedbackPosition) / 1000f;
            Vector3 point = view.WorldToScreenPoint(world);
            var screen = new Vector2(point.x, point.y);
            if (point.z <= 0f || !view.pixelRect.Contains(screen) || IsOverHud(screen)) return;
            float radius = Mathf.Lerp(7f, 22f, progress);
            var rect = new Rect(screen.x - radius, Screen.height - screen.y - radius, radius * 2f, radius * 2f);
            // Avoid covering command bars even near their edges.
            if (rect.Overlaps(BattleLayout.Top) || rect.Overlaps(BattleLayout.Bottom) ||
                (renderDiagnostics && rect.Overlaps(BattleLayout.Diagnostics))) return;
            if (moveFeedbackAccepted && !IsStrategicView && spriteRenderer != null &&
                (match.Fog == null || match.Fog.At(0,moveFeedbackPosition) == FogState.Visible) &&
                spriteRenderer.DrawOrderFeedback(world,progress * MoveFeedbackDuration,view)) return;
            battleHud.MovePulse(rect, moveFeedbackAccepted, 1f - progress);
        }

        /// <summary>Handle the four contextual hero commands without touching settlement recruitment.</summary>
        private void ExecuteHeroCommand(int hero, int command)
        {
            pendingTransport = TransportAction.None;
            switch (command)
            {
                case 0: match.QueueHeroAttach(0, hero, selection); break;
                case 1: match.QueueHeroDetach(0, hero, selection.Count == 1 ? null : selection); break;
                case 2:
                    if (localHud != null) formationMenuHero = hero;
                    else match.QueueHeroFormation(0, hero, (HeroFormation)(((int)match.GetHeroFormation(0, hero) + 1) % 4));
                    break;
                case 3:
                    match.CopyHeroMembers(0, hero, squadMembers);
                    selection.Clear(); selection.Add(hero); selection.AddRange(squadMembers); selection.Sort();
                    strategicDirty = true;
                    break;
            }
        }

        /// <summary>Resolve the optional original state icon for the active formation.</summary>
        private static string HeroFormationIcon(HeroFormation formation)
        {
            switch (formation)
            {
                case HeroFormation.Line: return "form-line";
                case HeroFormation.Block: return "form-block";
                case HeroFormation.RangedWings: return "form-ranged-wings";
                default: return "form-horse-wings";
            }
        }

        /// <summary>Localize the original formation names without changing authoritative identities.</summary>
        private string FormationName(HeroFormation formation) => L(formation == HeroFormation.HorseWings ? "Horse Wings" :
            formation == HeroFormation.RangedWings ? "Ranged Wings" : formation.ToString());

        /// <summary>Start the optional Entities Graphics presentation; fail visibly and retain the reference renderer.</summary>
        private void CreateArmyRenderer()
        {
            if (useClassicSprites && (!useEntitiesGraphics || match.PlayerCount > 2))
            {
                try { spriteRenderer = new ClassicSpriteArmyRenderer(frontendAttached ? preferences.localClassicTerrain : useLocalClassicTerrain, !classicRenderBenchmark || optimizedBenchmarkAtlases); return; }
                catch (Exception ex) { Debug.LogWarning("Classic sprites unavailable; using legacy unit visuals: " + ex.Message); }
            }
            if (!useEntitiesGraphics || match.PlayerCount > 2) return;
            try { armyRenderer = new EntityArmyRenderer(player, opponent, selected, unitArt); }
            catch (Exception exception) { Debug.LogWarning("Entities Graphics unavailable; using GameObjects: " + exception.Message); }
        }

        /// <summary>Toggle a demonstrative temporary obstacle without blocking an occupied cell.</summary>
        private void ToggleDynamicObstacle()
        {
            if (navigation == null || nativePlan != null) return;
            int x = navigation.WidthCells / 2, z = navigation.DepthCells / 2 - 6;
            if (!match.TrySetObstacle(x, z, !dynamicObstacleEnabled)) return;
            dynamicObstacleEnabled = !dynamicObstacleEnabled;
            if (dynamicObstacleEnabled)
                dynamicObstacle = Shape("Temporary obstacle", PrimitiveType.Cube,
                    ToWorld(navigation.GetCellCenter(x, z)) + Vector3.up, new Vector3(2, 2, 2), stone);
            else if (dynamicObstacle != null) { Destroy(dynamicObstacle); dynamicObstacle = null; }
        }

        /// <summary>Collect a bounded frame-time sample in stress mode; not an isolated GPU benchmark.</summary>
        private void RecordStressFrame()
        {
            if (stressUnits < 2 || frameCount >= frameSamples.Length) return;
            if (warmupFrames++ < 120) return;
            frameSamples[frameCount++] = Time.unscaledDeltaTime * 1000.0;
            if (frameCount != frameSamples.Length) return;
            Array.Sort(frameSamples);
            double sum = 0;
            foreach (double value in frameSamples) sum += value;
            Debug.Log(FormattableString.Invariant($"AOC frame sample: generated world={renderStressWorld}; units={match.UnitCount}; alive={match.TotalLivingCount}; ECS storage={useEcsUnitStorage}; entities graphics={armyRenderer != null}; low LOD={armyRenderer?.LowDetailCount ?? 0}; mean={sum / frameCount:F3} ms; p95={frameSamples[284]:F3} ms; max={frameSamples[299]:F3} ms; resolution={Screen.width}x{Screen.height}; terrain={ResidentVisibleTerrainChunks}/{VisibleTerrainChunks}; terrain builds={TotalTerrainBuilds}; cache hits={TerrainCacheHits}; vegetation batches={VegetationBatches}; overlay meshes={ResidentOverlayMeshes}. Includes frame cap/VSync."));
        }

        /// <summary>Refresh terrain residency with the current tactical architecture footprint.</summary>
        private void RefreshTerrainChunks()
        {
            if (classicSettlements != null) classicSettlements.VisualScale = fidelitySpriteScale;
            chunkVisibility.SetArchitectureOverhang(IsStrategicView ? 0f : (classicSettlements?.PresentationOverhang ?? 0f));
            chunkRenderer.Refresh(view,IsStrategicView && match != null && match.UsesGeneratedSettlementLayout);
        }

        private void RefreshViews()
        {
            RefreshTerrainChunks();
            fogRenderer?.Refresh();
            if (TerritoryOverlayVisible) territoryRenderer.Refresh();
            ResolveHolderExitSelection();
            if (IsStrategicView && !strategicDirty && strategicTick == match.Tick) return;
            selection.RemoveAll(id => !match.TryGetUnit(id, out UnitState unit) || !match.CanControlUnit(0,unit));
            selectedIds.Clear();
            foreach (int id in selection) selectedIds.Add(id);
            TrimUnitViews();
            if (IsStrategicView)
            {
                RefreshStrategic();
                RefreshSettlementOwners();
                return;
            }
            if (armyRenderer != null)
            {
                try { armyRenderer.Refresh(match, selectedIds, view, chunkRenderer); }
                catch (Exception exception)
                {
                    Debug.LogWarning("Entities Graphics refresh failed; using GameObjects: " + exception.Message);
                    armyRenderer.Dispose();
                    armyRenderer = null;
                }
            }
            if (armyRenderer == null && spriteRenderer == null)
            {
                float pixelsPerUnit = view.pixelHeight / Math.Max(1f, 2f * view.orthographicSize);
                while (unitViews.Count < match.UnitCount)
                {
                    unitViews.Add(null); unitRenderers.Add(null); unitFilters.Add(null); visualMeshIndices.Add(-1);
                }
                for (int i = 0; i < match.UnitCount; i++)
                {
                    UnitState state = match.UnitAt(i);
                    GameObject obj = unitViews[i];
                    if ((Match.IsWaterUnit(state.ClassId) || Match.IsWildlife(state.ClassId)) || !match.CanSeeUnit(0, state) || !chunkRenderer.IsVisible(state.Position))
                    {
                        if (obj != null && obj.activeSelf) obj.SetActive(false);
                        continue;
                    }
                    bool isSelected = selectedIds.Contains(state.Id);
                    bool distant = UnitArtLibrary.IsDistant(pixelsPerUnit, isSelected,
                        visualMeshIndices[i] >= 0 && visualMeshIndices[i] % 2 == 1);
                    int meshIndex = UnitArtLibrary.MeshIndex(state.Kind, distant);
                    if (obj == null)
                    {
                        obj = new GameObject("Unit visual");
                        obj.transform.SetParent(presentationRoot.transform, false);
                        unitViews[i] = obj;
                        visualMeshIndices[i] = -1;
                        unitFilters[i] = obj.AddComponent<MeshFilter>();
                        unitRenderers[i] = obj.AddComponent<MeshRenderer>();
                        // Match the shadow policy of Entities Graphics.
                        unitRenderers[i].shadowCastingMode = ShadowCastingMode.Off;
                    }
                    if (visualMeshIndices[i] != meshIndex)
                    {
                        obj.name = state.Kind.ToString();
                        unitFilters[i].sharedMesh = unitArt.Meshes[meshIndex];
                        obj.transform.localScale = UnitArtLibrary.Scale(state.Kind, distant);
                        visualMeshIndices[i] = meshIndex;
                    }
                    if (!obj.activeSelf) obj.SetActive(true);
                    obj.transform.position = ToWorld(state.Position) + Vector3.up * unitArt.GroundOffset(state.Kind, distant);
                    Material material = isSelected ? selected : OwnerMaterial(state.Faction);
                    if (unitRenderers[i].sharedMaterial != material) unitRenderers[i].sharedMaterial = material;
                }
            }
            RefreshSettlementOwners();
        }

        /// <summary>Release render slots retired from the dense simulation, including in strategic mode.</summary>
        private void TrimUnitViews()
        {
            armyRenderer?.Trim(match.UnitCount);
            while (unitViews.Count > match.UnitCount)
            {
                int last = unitViews.Count - 1;
                if (unitViews[last] != null) Destroy(unitViews[last]);
                unitViews.RemoveAt(last); unitRenderers.RemoveAt(last); unitFilters.RemoveAt(last); visualMeshIndices.RemoveAt(last);
            }
        }

        /// <summary>Keep ownership colors current in either presentation mode.</summary>
        private void RefreshSettlementOwners()
        {
            for (int i = 0; i < match.SettlementCount; i++)
            {
                bool known = match.TryGetKnownSettlement(0, i, out SettlementState state, out _);
                bool visible = known && !(IsStrategicView && match.ClassicRules);
                if (settlementRoots[i].activeSelf != visible) settlementRoots[i].SetActive(visible);
                if (known && settlementViews[i] != null) settlementViews[i].sharedMaterial = OwnerMaterial(state.Owner);
            }
        }

        /// <summary>Restart the standalone match, retaining presentation preferences and static world assets.</summary>
        internal void ResetMatch()
        {
            if (!IsReady || paused || frontendAttached || !isActiveAndEnabled || classicRenderBenchmark) return;
            try
            {
                ResetConquestControls();
                bool fogEdges = fogRenderer?.EdgePreview == true;
                SetStrategicView(false);
                localAudio?.Reset(match.Tick);
                IsReady = false;
                strategicTick = -1; strategicDirty = true;
                foreach (GameObject obj in unitViews) Destroy(obj);
                unitViews.Clear(); unitRenderers.Clear(); unitFilters.Clear(); visualMeshIndices.Clear(); selection.Clear(); selectedIds.Clear();
                moveFeedbackStarted = float.NegativeInfinity;
            moveFeedbackUnit=-1; lastWheelHero=-1; fieldInventoryOpen=false; dragPreviewActive=false; dragSelectionBase.Clear();
                controlGroups.Clear(); rosterPage = 0; tacticalPage = false; formationMenuHero = -1; pendingTactical = TacticalOrderMode.None; pendingWrath = false; pendingRitual = null; selectedSettlement = armedCommand = selectedRuin = selectedTeutonCamp = -1; minimapDrag = expandedMinimap = false; tooltipCommand = -1; captureRequested = false; pendingTransport = TransportAction.None;
                DisposeOwned(ref armyRenderer);
                DisposeOwned(ref spriteRenderer);
                if (dynamicObstacle != null) { Destroy(dynamicObstacle); dynamicObstacle = null; }
                DisposeOwned(ref territoryRenderer);
                DisposeOwned(ref fogRenderer);
                DisposeOwned(ref match);
                match = CreateMatch();
                CreateFogRenderer();
                if (fogEdges && fogRenderer != null && !fogRenderer.EdgePreview) fogRenderer.ToggleEdgePreview();
                CreateTerritoryRenderer(); CreateArmyRenderer();
                accumulator = 0; dragging = false;
                localAudio?.Reset(match.Tick);
                if (localAudio != null) { match.SetUnitCasualtyPresentation(true); match.SetClassicAudioPresentation(true); }
                if (localHud != null)
                {
                    DisposeOwned(ref hudMinimap);
                    hudMinimap = new ClassicHudMinimap(match.World, Terrain, match.NativePlan?.Assembly, match.Environment.Season);
                }
                cameraRig.Stop(); cameraRig.Center(InitialFocus()); cameraRig.Apply(view);
                suppressInputThroughFrame = Time.frameCount + 1;
                frameCount = 0; warmupFrames = 0;
                RefreshViews();
                IsReady = true;
            }
            catch (Exception ex)
            {
                FailInitialization("Match restart failed: " + ex.Message);
            }
        }

        /// <summary>Use transport commands only when every living selected unit is an owned mule.</summary>
        private bool SelectedMulesOnly()
        {
            bool any = false;
            foreach (int id in selection)
            {
                if (!match.TryGetUnit(id, out UnitState unit) || !match.CanControlUnit(0,unit)) continue;
                if (unit.Faction != 0 || unit.ClassId != ClassicUnitClass.Wagon && unit.ClassId != ClassicUnitClass.ShipS) return false;
                any = true;
            }
            return any;
        }

        /// <summary>Append the common mule after the unchanged national roster.</summary>
        private ClassicUnitClass RecruitmentClass(int index) => index == ClassicUnitCatalog.PlayableRosterSize ?
            ClassicUnitClass.Wagon : ClassicUnitCatalog.RosterAt(match.NationOf(0), index);

        /// <summary>Use the selected settlement, or the home fortress when no settlement is selected.</summary>
        private int RecruitmentSite => selectedSettlement >= 0 ? selectedSettlement : 0;

        /// <summary>Display only the player's local inventory; no enemy or stale stock is disclosed.</summary>
        private string EconomySummary()
        {
            if (!match.ClassicRules)
            {
                Stock stock = match.GetStock(0);
                return L("Prototype stock") + $" | {L("Gold")}: {stock.Gold}   {L("Food")}: {stock.Food}";
            }
            int siteId = RecruitmentSite;
            if ((uint)siteId >= (uint)match.SettlementCount || match.SettlementAt(siteId).Owner != 0)
                return L("Select an owned settlement");
            SettlementEconomy economy = match.SettlementEconomyAt(siteId);
            return (selectedSettlement < 0 ? L("Home stock") : L("Local stock")) +
                $" | {L("Gold")}: {economy.Gold}   {L("Food")}: {economy.Food}   {L("Population")}: {economy.Population}";
        }

        /// <summary>Draw resource icons only from the same authoritative stock used by the text HUD.</summary>
        private void DrawClassicEconomy(Rect info, float scale, float row = 28)
        {
            int gold, food, population = -1;
            if (!match.ClassicRules)
            {
                Stock stock = match.GetStock(0);
                gold = stock.Gold; food = stock.Food;
            }
            else
            {
                int site = RecruitmentSite;
                if ((uint)site >= (uint)match.SettlementCount || match.SettlementAt(site).Owner != 0)
                {
                    battleHud.Label(new Rect(info.x,row*scale,info.width,19*scale),EconomySummary(),13*scale);
                    return;
                }
                SettlementEconomy stock = match.SettlementEconomyAt(site);
                gold = stock.Gold; food = stock.Food; population = stock.Population;
            }
            bool compact = info.width / scale < 650;
            int columns = population >= 0 ? 5 : 4;
            float cell = info.width / columns;
            int column = 0;
            void Stat(string key,string value)
            {
                float x = info.x + column++ * cell;
                battleHud.Icon(new Rect(x,(row+1)*scale,18*scale,18*scale),localHud.Get("stat-" + key));
                battleHud.Label(new Rect(x+20*scale,row*scale,Mathf.Max(0,cell-21*scale),19*scale),value,13*scale);
            }
            Stat("gold",compact ? gold.ToString() : $"{L("Gold")}: {gold}");
            Stat("food",compact ? food.ToString() : $"{L("Food")}: {food}");
            if (population >= 0) Stat("population",compact ? population.ToString() : $"{L("Population")}: {population}");
            Stat("army",compact ? match.LivingCount(0).ToString() : $"{L("Army")}: {match.LivingCount(0)}");
            battleHud.Label(new Rect(info.x+column*cell,row*scale,cell,19*scale),
                $"{L("Time")}: {match.Tick / 20}s",13*scale);
        }

        /// <summary>Draw a source-backed health bar, keeping the army and individual fills independent.</summary>
        private void DrawClassicHealth(Rect frameRect, Rect fillRect, float fraction)
        {
            Texture2D frame = localHud.Get(hudNation + "-health");
            if (frame != null) battleHud.Icon(frameRect, frame, true);
            battleHud.HealthBar(fillRect, fraction);
            Texture2D gradient = localHud.Get("health-gradient");
            if (gradient != null && fraction > 0)
            {
                fillRect.width *= Mathf.Clamp01(fraction);
                battleHud.Icon(fillRect, gradient, true);
            }
        }

        /// <summary>Show owned service queues and holders, never unobserved settlement data.</summary>
        private string SelectedContextStatus()
        {
            if (!match.ClassicRules) return "";
            if (HasStructureSelection && match.StructureOwner(selectedStructure) == 0)
            {
                var structure = match.StructureAt(selectedStructure);
                if (match.InfrastructureEnabled && (int)structure.Kind < ClassicResearch.ServiceCount)
                {
                    var service = (SettlementService)structure.Kind;
                    string queue = $"{L("Queue")}: {match.RecruitmentPending(0,structure.Site,service)}/{Match.RecruitmentQueueLimit}";
                    if (match.TryGetRecruitmentProgress(0,structure.Site,service,out var recruit,out int ticks,out int count))
                        queue += $" | {L(ClassicUnitCatalog.Get(recruit).Name)} x{count}: {(ticks == 0 ? "Ready" : $"{(ticks+Match.TicksPerSecond-1)/Match.TicksPerSecond}s")}";
                    return queue;
                }
                if (structure.Kind == ClassicStructureKind.Catapult)
                    return $"Crew: {match.CatapultCrewCount(selectedStructure)}/{Match.CatapultCapacity}";
                if (structure.Kind == ClassicStructureKind.Shipyard)
                {
                    int remaining = match.ShipBuildRemaining(selectedStructure);
                    return remaining > 0 ? $"Ship: {(remaining+Match.TicksPerSecond-1)/Match.TicksPerSecond}s" : "Shipyard";
                }
            }
            if (selectedSettlement >= 0 && match.TryGetKnownSettlement(0,selectedSettlement,out var site,out bool current) && current)
            {
                string result = $"Loyalty: {site.Loyalty}%";
                if (site.Owner == 0 && match.ClassicRules)
                {
                    int queue = 0;
                    for (int i=0;i<ClassicResearch.ServiceCount;i++) queue += match.RecruitmentPending(0,selectedSettlement,(SettlementService)i);
                    if (match.InfrastructureEnabled)
                    {
                        result += $" | {L("Queue")}: {queue}";
                        int debt = match.LoanOutstanding(0,selectedSettlement);
                        if (debt>0) result += $" | Debt: {debt}";
                    }
                    if (Match.IsTownHall(site.Kind) || ClassicEconomy.IsOutpost(site.Kind))
                        result += $" | Garrison: {match.GarrisonCount(0,selectedSettlement)}/{Match.TownHallCapacity}";
                }
                return result;
            }
            if (selection.Count == 1 && match.TryGetUnit(selection[0],out UnitState unit) && unit.OnField &&
                unit.Faction == 0 && unit.ClassId == ClassicUnitClass.ShipL)
                return $"Passengers: {match.ShipPassengerCount(unit.Id)}/{Match.ShipCapacity}";
            return "";
        }

        /// <summary>Draw a source value icon and text within the same bounded row, with text fallback for older packs.</summary>
        private void DrawNativeValue(Rect row,string icon,string label)
        {
            float scale = BattleLayout.Scale;
            Texture2D texture = localHud.Get("stat-" + icon);
            if (texture != null)
            {
                battleHud.Icon(new Rect(row.x,row.y,20*scale,19*scale),texture);
                row.xMin += 21*scale;
            }
            battleHud.Label(row,label,12*scale);
        }

        /// <summary>Use Unit.SC.XML's four value rows and Hero.SC.XML's average-food override.
        /// The average uses the owned commander and currently controllable roster, not the current selection.</summary>
        private void DrawNativeCombatValues(ClassicBattleLayout layout, UnitState unit, bool hero)
        {
            int level = ClassicProgression.Level(unit.Experience), effective = match.EffectiveLevel(unit);
            var stats = ClassicCombat.EquippedStats(unit);
            var definition = ClassicUnitCatalog.Get(unit.ClassId);
            string food = $"{unit.Food}/{ClassicSupply.FoodCapacity(unit.ClassId)}";
            if (hero && match.TryGetHeroArmyFood(0,unit.Id,out long total,out long capacity,out int count))
                food = $"{(double)total/count:0.#}/{(double)capacity/count:0.#}";
            DrawNativeValue(layout.SelectionValueRow(0,true),"level",$"{level}" + (effective>level?$" (+{effective-level})":"") +
                $" · XP {unit.Experience}/{ClassicProgression.Threshold(Mathf.Min(ClassicProgression.MaximumLevel,level+1))}");
            DrawNativeValue(layout.SelectionValueRow(1,true),definition.DamageType == DamageType.Pierce ? "piercing" : "attack",
                $"{stats.MinAttack}-{stats.MaxAttack}");
            DrawNativeValue(layout.SelectionValueRow(2,true),"defense",$"{stats.SlashDefense}/{stats.PierceDefense}");
            DrawNativeValue(layout.SelectionValueRow(3,true),"food",food);
        }

        /// <summary>Draw the same map and camera polygon in either client area, without independent world projection.</summary>
        private void DrawMinimap(ClassicBattleLayout layout, bool expanded)
        {
            if (hudMinimap?.Texture == null) return;
            Rect frame = expanded ? layout.ExpandedMinimap : layout.Minimap;
            battleHud.Box(frame, "");
            if (expanded)
            {
                float scale = frame.width / 273f;
                battleHud.Label(new Rect(frame.x+9*scale,frame.y+3*scale,frame.width-40*scale,22*scale),
                    L("Minimap") + " (M)",13*scale);
                battleHud.Box(layout.ExpandedMinimapClose, "");
                battleHud.Label(layout.ExpandedMinimapClose,"X",13*scale,true);
            }
            Rect image = layout.MinimapImage(hudMinimap.Aspect, expanded);
            battleHud.Icon(image,hudMinimap.Texture,true);
            if (IsStrategicView || expandedMinimap && !expanded) return;
            Rect safe = Rect.MinMaxRect(0, layout.Bottom.height / layout.Height, 1, 1 - layout.Top.height / layout.Height);
            int count = hudMinimap.CameraFootprint(cameraRig, view.aspect, safe, out Vector2[] footprint);
            battleHud.MinimapFootprint(image, footprint, count);
        }

        /// <summary>Use the actual selected owned economic site, not the home-site fallback.</summary>
        private bool DrawNativeSettlementPanel(ClassicBattleLayout layout)
        {
            if (!match.ClassicRules) return false;
            int siteId = selectedSettlement;
            int service = -1;
            if (HasStructureSelection)
            {
                var structure = match.StructureAt(selectedStructure);
                if (match.StructureOwner(selectedStructure) != 0) return true;
                siteId = structure.Site;
                if ((uint)siteId >= (uint)match.SettlementCount) return true;
                service = (int)structure.Kind < ClassicResearch.ServiceCount ? (int)structure.Kind : -2;
            }
            if (!match.TryGetKnownSettlement(0,siteId,out SettlementState site,out bool current)) return false;
            // Keep the selected context, but never substitute home stocks or read a hidden foreign economy.
            if (!current) return true;
            if (site.Owner != 0)
            {
                DrawNativeValue(layout.SelectionValueRow(3,true),"loyalty",$"{site.Loyalty}%");
                return true;
            }
            SettlementEconomy stock = match.SettlementEconomyAt(siteId);
            bool population = Match.IsTownHall(site.Kind) || site.Kind == SettlementKind.Village;
            if (population)
                DrawNativeValue(layout.SelectionValueRow(0,true),"population",
                    $"{stock.Population}/{match.SettlementPopulationGrowthLimit(siteId)}");
            int debt = match.InfrastructureEnabled ? match.LoanOutstanding(0,siteId) : 0;
            if (ClassicEconomy.IsOutpost(site.Kind))
            {
                DrawNativeValue(layout.SelectionValueRow(1,true),"gold",stock.Gold.ToString());
                DrawNativeValue(layout.SelectionValueRow(2,true),"food",stock.Food.ToString());
            }
            else
            {
                DrawNativeValue(layout.SelectionValueRow(1,true),"gold",stock.Gold.ToString() + (debt>0 ? $" ({L("Debt")}: {debt})" : ""));
                DrawNativeValue(layout.SelectionValueRow(2,true),"food",stock.Food.ToString());
                if (site.Kind==SettlementKind.Village)
                {
                    float rate=stock.Food>=ClassicEconomy.Capacity(site.Kind)?0f:
                        (float)((double)stock.Population*ClassicEconomy.FoodPerHundred*Match.TicksPerSecond/
                            (100d*ClassicEconomy.ProductionTicks));
                    DrawNativeValue(layout.SelectionValueRow(3,true),"food",$"+{rate:0.#}/s");
                }
                else DrawNativeValue(layout.SelectionValueRow(3,true),"loyalty",$"{site.Loyalty}%");
            }
            if (service >= 0)
                DrawNativeRecruitCards(layout,siteId,(SettlementService)service);
            else if (service == -1 && (Match.IsTownHall(site.Kind) || ClassicEconomy.IsOutpost(site.Kind)))
            {
                RefreshHolderCards(siteId);
                int count = holderCards.Count;
                int size = ClassicBattleLayout.HolderPageSize(count,layout.NativeHolderSlots);
                int page = NativeHolderPage(layout,count);
                for (int i=0;i<size && page*size+i<count;i++)
                {
                    var card = holderCards[page*size+i];
                    if (!match.TryGetUnit(card.Representative,out UnitState unit)) continue;
                    match.TryGetNativeUnitVisualClass(unit.Id,out string sourceClass);
                    string portrait = localHud.UnitPortraitKey(unit.ClassId,match.NationOf(unit.Faction),unit.Id,sourceClass);
                    string label = card.IsHero && card.Count == 0 ? "" : card.Count.ToString();
                    DrawNativeHolderCard(layout,i,portrait,label,false,selected:HolderCardSelected(card));
                }
                if (size > 0 && size < layout.NativeHolderSlots && count > size)
                {
                    Rect pageRect = layout.NativeInventorySlot(size);
                    battleHud.Box(pageRect,"");
                    battleHud.Icon(pageRect,localHud.Get(hudNation+"-holder-frame") ?? localHud.Get(hudNation+"-frame"),true);
                    battleHud.Label(pageRect,$"< {page+1}/{(count+size-1)/size} >",12*layout.Scale,true);
                }
            }
            else if (service == -1 && site.Kind == SettlementKind.Village)
                DrawNativeRecruitCards(layout,siteId,SettlementService.Tavern);
            return true;
        }

        /// <summary>Display all paid jobs at once; the active job shows time or its actual progress.</summary>
        private void DrawNativeRecruitCards(ClassicBattleLayout layout,int site,SettlementService service)
        {
            if (!match.InfrastructureEnabled) return;
            int jobs = match.RecruitmentPending(0,site,service);
            for (int i=0;i<jobs;i++)
            {
                if (!match.TryGetRecruitmentJob(0,site,service,i,out ClassicUnitClass id,
                    out int remaining,out int count,out bool active,out int duration)) continue;
                Rect rect = layout.NativeRecruitmentSlot(i,jobs);
                string portrait = localHud.UnitPortraitKey(id,match.NationOf(0),0,null);
                float inset = Mathf.Min(3*layout.Scale,rect.width*.12f);
                battleHud.Box(rect,"");
                battleHud.Icon(rect,localHud.Get(hudNation+"-frame"),true);
                battleHud.Icon(new Rect(rect.x+inset,rect.y+2*layout.Scale,Mathf.Max(1,rect.width-2*inset),52*layout.Scale),
                    localHud.Get("portrait-"+portrait));
                Rect footer = new Rect(rect.x+inset,rect.y+55*layout.Scale,Mathf.Max(1,rect.width-2*inset),18*layout.Scale);
                if (preferences.recruitmentProgressBars)
                    battleHud.HealthBar(new Rect(footer.x,footer.center.y-3*layout.Scale,footer.width,6*layout.Scale),
                        active ? 1f-remaining/(float)Mathf.Max(1,duration) : 0f);
                else
                    battleHud.Label(footer,remaining == 0 ? L("Ready") : $"{(remaining+Match.TicksPerSecond-1)/Match.TicksPerSecond}s",
                        Mathf.Min(11*layout.Scale,Mathf.Max(5,footer.width/3)),true);
                if (count > 1)
                    battleHud.Label(new Rect(rect.x,rect.y,rect.width,14*layout.Scale),count.ToString(),9*layout.Scale,true);
            }
        }

        private readonly Dictionary<(ClassicUnitClass,int),int> fieldRosterIndices = new Dictionary<(ClassicUnitClass,int),int>();
        private readonly List<(UnitState representative,int count,long hp,long max)> fieldRoster = new List<(UnitState,int,long,long)>();

        /// <summary>Present one native portrait per selected class, with live count and aggregate health.
        /// The single commander is already represented by the main portrait.</summary>
        private int RebuildFieldRoster()
        {
            fieldRosterIndices.Clear(); fieldRoster.Clear();
            int commander=SelectedHero();
            if (commander>=0 && !IsExclusiveHeroSelection(commander)) commander=-1;
            foreach (int id in selection)
            {
                if (id==commander || !match.TryGetUnit(id,out UnitState u) || !u.OnField || !match.CanControlUnit(0,u)) continue;
                var key=(u.ClassId,(int)u.Faction);
                int max=match.GetUnitSpec(u).Health;
                if (fieldRosterIndices.TryGetValue(key,out int index))
                {
                    var card=fieldRoster[index];
                    fieldRoster[index]=(card.representative,card.count+1,card.hp+u.Health,card.max+max);
                }
                else
                {
                    fieldRosterIndices.Add(key,fieldRoster.Count);
                    fieldRoster.Add((u,1,u.Health,max));
                }
            }
            return commander;
        }

        /// <summary>Select a roster class, or its representative with Ctrl, without reselecting the commander.</summary>
        private bool HandleFieldRosterInput(Mouse mouse,Keyboard keys,Vector2 point)
        {
            if (!NativeFieldRoster || (!mouse.leftButton.wasPressedThisFrame && !mouse.rightButton.wasPressedThisFrame)) return false;
            RebuildFieldRoster();
            int index=BattleLayout.HitNativeRecruitment(point,fieldRoster.Count);
            if (index<0) return false;
            var representative=fieldRoster[index].representative;
            var group=new List<int>();
            bool individual=keys!=null && (keys.leftCtrlKey.isPressed || keys.rightCtrlKey.isPressed);
            foreach (int id in selection)
                if (match.TryGetUnit(id,out UnitState unit) && unit.ClassId==representative.ClassId &&
                    unit.Faction==representative.Faction && (individual ? id==representative.Id : true)) group.Add(id);
            if (mouse.rightButton.wasPressedThisFrame)
            {
                foreach (int id in group)
                {
                    int commander=match.HeroCommander(0,id);
                    if (commander>=0) match.QueueHeroDetach(0,commander,new[] { id });
                }
                return true;
            }
            TryCancelHudTarget(); formationMenuHero=-1; fieldInventoryOpen=false;
            selection.Clear(); selection.AddRange(group); selectedIds.Clear();
            foreach (int id in group) selectedIds.Add(id);
            tacticalPage=SelectedHero()<0; strategicDirty=true;
            return true;
        }

        private void DrawNativeFieldRoster(ClassicBattleLayout layout)
        {
            int commander=RebuildFieldRoster();
            float scale=layout.Scale;
            for (int i=0;i<fieldRoster.Count;i++)
            {
                var card=fieldRoster[i]; UnitState u=card.representative;
                Rect rect=layout.NativeRecruitmentSlot(i,fieldRoster.Count);
                float inset=Mathf.Min(3*scale,rect.width*.12f);
                match.TryGetNativeUnitVisualClass(u.Id,out string sourceClass);
                string key=localHud.UnitPortraitKey(u.ClassId,match.NationOf(u.Faction),u.Id,sourceClass);
                battleHud.Box(rect,"");
                battleHud.Icon(rect,localHud.Get(hudNation+"-holder-frame") ?? localHud.Get(hudNation+"-frame"),true);
                battleHud.Icon(new Rect(rect.x+inset,rect.y+2*scale,Mathf.Max(1,rect.width-2*inset),63*scale),localHud.Get("portrait-"+key));
                if (card.max>0) battleHud.HealthBar(new Rect(rect.x+inset,rect.y+scale,Mathf.Max(1,rect.width-2*inset),4*scale),(float)card.hp/card.max);
                battleHud.Label(new Rect(rect.x,rect.y+55*scale,rect.width,19*scale),card.count.ToString(),Mathf.Min(13*scale,Mathf.Max(5,rect.width/3)),true);
                if (Mouse.current!=null && rect.Contains(layout.PanelPoint(Mouse.current.position.ReadValue())))
                    battleHud.Label(new Rect(8*scale,layout.Bottom.y-25*scale,layout.Width-16*scale,22*scale),
                        "LMB: select class · Ctrl+LMB: one · RMB: detach",12*scale);
            }
            if (commander>=0 && Mouse.current!=null && layout.Portrait.Contains(layout.PanelPoint(Mouse.current.position.ReadValue())))
                battleHud.Label(new Rect(8*scale,layout.Bottom.y-25*scale,layout.Width-16*scale,22*scale),L("Inventory")+" — LPM",12*scale);
        }

        /// <summary>Render a holder or queue card using the shared native hit geometry.</summary>
        private void DrawNativeHolderCard(ClassicBattleLayout layout,int index,string portrait,string label,bool queue,float health=-1f,bool selected=false)
        {
            Rect rect = layout.NativeInventorySlot(index);
            float scale = layout.Scale;
            battleHud.Box(rect,"");
            battleHud.Icon(rect,localHud.Get(hudNation+(queue ? "-frame" : "-holder-frame")) ?? localHud.Get(hudNation+"-frame"),true);
            battleHud.Icon(new Rect(rect.x+4*scale,rect.y+2*scale,rect.width-8*scale,54*scale),
                localHud.Get("portrait-"+portrait));
            if (health>=0f)
                battleHud.HealthBar(new Rect(rect.center.x-29.5f*scale,rect.y+scale,59*scale,4*scale),health);
            if (selected) battleHud.Box(rect,"",outline:true);
            battleHud.Label(new Rect(rect.x,rect.y+55*scale,rect.width,19*scale),label,11*scale,true);
        }

        /// <summary>Use the source Wagon value2/value3 cargo rows for selected owned transport units.</summary>
        private bool DrawNativeCargoPanel(ClassicBattleLayout layout)
        {
            if (!match.ClassicRules || selection.Count == 0) return false;
            long gold = 0, food = 0;
            foreach (int id in selection)
            {
                if (!match.TryGetUnit(id,out UnitState unit) || unit.Faction != 0 || !match.CanControlUnit(0,unit) ||
                    unit.ClassId != ClassicUnitClass.Wagon && unit.ClassId != ClassicUnitClass.ShipS) return false;
                gold += unit.CargoGold;
                food += unit.CargoFood;
            }
            DrawNativeValue(layout.SelectionValueRow(2,false),"gold",gold.ToString());
            DrawNativeValue(layout.SelectionValueRow(3,false),"food",food.ToString());
            return true;
        }

        /// <summary>Refresh the retained battle HUD without replacing its input geometry.</summary>
        private void RefreshHud()
        {
            if (battleHud == null) return;
            battleHud.Begin(IsReady && match != null && !paused);
            if (!IsReady || match == null || paused) { battleHud.End(); return; }
            ClassicBattleLayout layout = BattleLayout;
            float scale = layout.Scale;
            battleHud.Box(layout.Top, "");
            battleHud.Box(layout.Bottom, "");
            bool original = localHud != null;
            bool hasSelection = selection.Count > 0 || selectedSettlement >= 0 || HasStructureSelection || ShowsStonehenge || ShowsTeutonCamp || ShowsRuin;
            if (original)
            {
                battleHud.NativeStrip(layout.Top, (hasSelection ? localHud.Get(hudNation + "-selected-top") : null) ??
                    localHud.Get(hudNation + "-top"), scale);
                battleHud.NativeStrip(layout.Bottom, localHud.Get(hudNation + "-bottom"), scale);
                battleHud.Icon(new Rect(layout.Width-8*scale,0,8*scale,layout.Top.height),
                    localHud.Get(hudNation+"-right-frame"),true);
            }
            Rect info = original ? layout.Info : new Rect(8 * scale, 0, layout.Width - 16 * scale, layout.Top.height);
            string summary = SelectionSummary(out string portrait, out float healthFraction, out string progression);
            int selectedHero = SelectedHero();
            int inventoryUnit = SelectedInventoryUnit();
            bool nativeUnitInventory = original && inventoryUnit >= 0;
            long armyHealth = 0, armyMaximum = 0;
            bool showArmy = original && selectedHero >= 0 && IsExclusiveHeroSelection(selectedHero) &&
                match.TryGetHeroArmyHealth(0,selectedHero,out armyHealth,out armyMaximum);
            if (original && (hasSelection || !match.ClassicRules))
            {
                battleHud.Icon(layout.Portrait, localHud.Get(hudNation + "-main-frame") ?? localHud.Get(hudNation + "-frame"), true);
                Rect inner = layout.PortraitImage;
                var portraitTexture=localHud.Get("portrait-" + portrait);
                if (portraitTexture!=null) battleHud.Icon(inner,portraitTexture);
                else if (ShowsTeutonCamp && classicSettlements!=null && classicSettlements.TryCampArt(out var campArt,out Rect campUv,out float campAspect))
                    battleHud.AtlasIcon(inner,campArt,campUv,campAspect);
                else if (selectedSettlement>=0 && !HasStructureSelection && classicSettlements!=null &&
                    match.TryGetKnownSettlement(0,selectedSettlement,out var portraitSite,out _) &&
                    classicSettlements.TryStrategicSiteArt(selectedSettlement,portraitSite.Kind,out var siteArt,out Rect siteUv,out float siteAspect))
                    battleHud.AtlasIcon(inner,siteArt,siteUv,siteAspect);
                if (healthFraction >= 0)
                {
                    DrawClassicHealth(layout.SelectionHealthFrame,layout.SelectionHealth,healthFraction);
                    battleHud.Icon(new Rect(113*scale,32*scale,20*scale,20*scale),localHud.Get("stat-health-source") ?? localHud.Get("stat-health"));
                    if (BuildingCommandContext)
                    {
                        int id=HasStructureSelection?selectedStructure:match.SettlementCenterAt(selectedSettlement);
                        if ((uint)id<(uint)match.StructureCount && match.CanSeeStructure(0,id))
                        {
                            var hp=match.StructureAt(id);
                            battleHud.Label(new Rect(137*scale,50*scale,124*scale,26*scale),$"{hp.Health}/{hp.MaximumHealth}",13*scale,true);
                        }
                    }
                }
                if (showArmy)
                {
                    DrawClassicHealth(layout.ArmyHealthFrame,layout.ArmyHealth,(float)armyHealth/armyMaximum);
                    battleHud.Icon(new Rect(113*scale,55*scale,20*scale,20*scale),localHud.Get("stat-army-health"));
                }
                hudMinimap.Refresh(match,Time.unscaledTime);
                if (!HideCompactMinimap) DrawMinimap(layout, false);
            }
            if (hasSelection || !match.ClassicRules)
            {
                if ((int)match.VictoryRule >= (int)ClassicVictoryRule.ScoreLimit)
                    summary += $" | Rating (provisional): {match.TeamRating(0)}" + (match.InSuddenDeath ? $" | Sudden death {match.VictorySecondsRemaining}s" : match.VictoryRule == ClassicVictoryRule.ScoreLimit ? $" / {match.VictoryLimit}" : $" | {match.VictorySecondsRemaining}s left");
                if (match.NearScoreRating >= 0) summary += $" | Near score limit: {match.NearScoreRating}/{match.VictoryLimit}";
                if (original && hasSelection)
                {
                    int separator = summary.IndexOf(" | ", StringComparison.Ordinal);
                    string name = separator < 0 ? summary : summary.Substring(0, separator);
                    const string titleFont = "font-mssans14";
                    if (!preferences.localFontPreview || !battleHud.BitmapLabel(layout.SelectionName,name,15*scale,
                        localHud.Get(titleFont),localHud.Font(titleFont)))
                        battleHud.Label(layout.SelectionName, name, 15 * scale);
                    info = layout.SelectionDetails;
                    summary = separator >= 0 ? summary.Substring(separator + 3) : "";
                }
                bool nativeContextValues = original && !nativeUnitInventory &&
                    (DrawNativeSettlementPanel(layout) || DrawNativeCargoPanel(layout) || DrawNativeTeutonPanel(layout) || DrawNativeRuinPanel(layout));
                if (nativeUnitInventory && match.TryGetUnit(inventoryUnit,out UnitState heroUnit))
                {
                    DrawNativeCombatValues(layout,heroUnit,selectedHero >= 0);
                    if (selectedHero >= 0 && !IsExclusiveHeroSelection(selectedHero)) summary = $"Commander #{selectedHero} | " + summary;
                    if (renderDiagnostics)
                    {
                        Rect status = NativeStatusRect(layout);
                        battleHud.Box(status, "");
                        battleHud.Label(new Rect(status.x+3*scale,status.y,status.width-6*scale,19*scale),summary,12*scale);
                    }
                }
                else if (!nativeContextValues)
                {
                    if (original && match.ClassicRules && selection.Count == 1 &&
                        match.TryGetUnit(selection[0],out UnitState selectedUnit) && match.CanControlUnit(0,selectedUnit) &&
                        ClassicProgression.Eligible(selectedUnit.ClassId))
                    {
                        DrawNativeCombatValues(layout,selectedUnit,false);
                        info.xMin = layout.NativeInventorySlot(0).xMin;
                    }
                    if (!NativeFieldRoster) battleHud.Label(new Rect(info.x, 2 * scale, info.width, 20 * scale), summary, 15 * scale);
                }
                bool nativeFieldContext = original && match.ClassicRules && selection.Count > 0;
                if (original && !nativeUnitInventory && !nativeContextValues && !nativeFieldContext)
                    DrawClassicEconomy(info,scale,22);
                else if (!original)
                    battleHud.Label(new Rect(info.x, 28 * scale, info.width, 21 * scale),
                        EconomySummary() + $"   {L("Army")}: {match.LivingCount(0)}   {L("Time")}: {match.Tick / 20}s", 13 * scale);
                EnvironmentState environment = CurrentEnvironment;
                string detail = (original && match.ClassicRules &&
                    (uint)RecruitmentSite < (uint)match.SettlementCount && match.SettlementAt(RecruitmentSite).Owner == 0 ?
                    L(selectedSettlement < 0 ? "Home stock" : "Local stock") + " | " : "") + L(environment.Season.ToString()) + " | " + L(environment.Weather.ToString()) +
                    $" | {environment.MinuteOfDay / 60:D2}:{environment.MinuteOfDay % 60:D2}";
                if (match.Fog != null)
                    detail += $" | {L("Explored")}: {100f * match.Fog.ExploredCells(0) / match.Fog.CellCount:F1}%";
                else if (match.SettlementCount > 0)
                    detail += $" | {L("Settlements")}: {match.SettlementCount}/{Terrain?.Settlements.RequestedCount ?? match.SettlementCount}" +
                        (Roads == null || !Roads.HasRoadLayer ? "" : $" | {L("Road links")}: {Roads.LinkCount}");
                if (EffectiveMapSeed != terrainSeed) detail += $" | {L("Map seed")}: {terrainSeed} -> {EffectiveMapSeed}";
                if (PendingTerrainChunks > 0) detail += $" | {L("Loading terrain")}: {ResidentVisibleTerrainChunks}/{VisibleTerrainChunks}";
                if (spriteRenderer != null && spriteRenderer.PendingAtlases > 0) detail += $" | CK atlases: {spriteRenderer.PendingAtlases} pending";
                if (nativeFieldContext) detail = "";
                if (selectedHero >= 0)
                    detail = $"{L("Squad")}: {match.HeroMemberCount(0, selectedHero)}/{match.HeroCapacity(0, selectedHero)} | {FormationName(match.GetHeroFormation(0, selectedHero))}";
                else if (selection.Count == 1 && match.HeroCommander(0, selection[0]) >= 0)
                    detail = $"{L("Commander")}: #{match.HeroCommander(0, selection[0])}" + (string.IsNullOrEmpty(detail) ? "" : " | " + detail);
                if (!string.IsNullOrEmpty(progression))
                    detail = selectedHero >= 0 ? detail + " | " + progression : progression + (selection.Count == 1 && match.HeroCommander(0, selection[0]) >= 0 ? $" | {L("Commander")}: #{match.HeroCommander(0, selection[0])}" : "");
                if (selection.Count > 0 && match.ClassicRules)
                {
                    int orderUnit = selectedHero >= 0 ? selectedHero : selection[0];
                    TacticalOrderMode currentOrder = match.GetTacticalMode(0, orderUnit);
                    if (currentOrder != TacticalOrderMode.None) detail += (string.IsNullOrEmpty(detail) ? "" : " | ") + $"{L(TacticalTitle(currentOrder))} +{match.PendingTacticalOrders(0, orderUnit)}";
                }
                if (pendingTactical != TacticalOrderMode.None) detail = L(TacticalTitle(pendingTactical)) + " | " + L("Right-click destination (Shift queues)");
                if (pendingTransport != TransportAction.None)
                    detail = L(pendingTransport.ToString()) + " | " +
                        (pendingTransport == TransportAction.LoadFood || pendingTransport == TransportAction.LoadGold ? L("Right-click an owned settlement") + " (Shift: 250 / default: 1000)" : "Right-click own or non-hostile settlement");
                if (match.ClassicRules && match.EliminationSecondsRemaining(0) >= 0) detail = $"Elimination: {match.EliminationSecondsRemaining(0)}s | " + detail;
                else if (match.ClassicRules && match.RivalEliminationSecondsRemaining(0) > 0) detail = $"Rivals losing in {match.RivalEliminationSecondsRemaining(0)}s | " + detail;
                if (selectedSettlement >= 0 && match.ClassicRules && match.TryGetKnownSettlement(0, selectedSettlement, out SettlementState loyaltySite, out bool loyaltyCurrent) && loyaltyCurrent) detail = $"Loyalty: {loyaltySite.Loyalty}% | " + detail;
                if (pendingCapture) detail = "Capture — right-click a settlement";
                if (pendingScoutSite >= 0) detail = "Scout area — right-click the terrain";
                if (pendingLearn) detail = "Learn — right-click a more experienced friendly unit";
                if (selectedSettlement >= 0 && match.CanRepairSettlement(0,selectedSettlement)) detail += " | R: Repair (500 gold)";
                if (selectedSettlement >= 0 && match.SettlementRepairRemaining(0,selectedSettlement) > 0) detail += $" | Repair: {(match.SettlementRepairRemaining(0,selectedSettlement)+Match.TicksPerSecond-1)/Match.TicksPerSecond}s";
                else if (selection.Count == 1 && match.IsLearning(0, selection[0])) detail = "Learning | " + detail;
                if (selectedSettlement >= 0 && selection.Count == 0 && match.GetRecruitmentStatus(0, selectedSettlement, ClassicUnitClass.Peasant) == RecruitmentStatus.Available)
                    detail += " | C: Call peasants";
                if (pendingExplore) detail = "Explore — right-click starting point";
                if (selection.Count == 1 && match.IsExploring(0, selection[0])) detail = "Exploring | " + detail;
                if (pendingItemHero >= 0) detail = pendingItemTransfer ? "Transfer — right-click an owned unit" : "Use item — right-click target";
                string targetingHint = PendingTargetHint();
                if (targetingHint != null) detail = targetingHint + " | Esc: " + L("Cancel command");
                if (nativeUnitInventory)
                {
                    // Full item names remain accessible without cramming text into 70px source cards.
                    if (!NativeFieldRoster && targetingHint == null && Mouse.current != null)
                    {
                        Vector2 pointer = layout.PanelPoint(Mouse.current.position.ReadValue());
                        for (int i=0;i<ClassicItems.Slots;i++) if (InventorySlot(i).Contains(pointer))
                        {
                            ItemInstance item = match.InventoryAt(0,inventoryUnit,i);
                            if (!item.Empty)
                            {
                                var spec = ClassicItems.Get(item.Kind);
                                detail = spec.Name + (spec.Active ? " | Left: use" : " | Passive") + " / Shift: transfer / Right: drop";
                            }
                            break;
                        }
                    }
                    if (renderDiagnostics)
                    {
                        Rect status = NativeStatusRect(layout);
                        battleHud.Label(new Rect(status.x+3*scale,status.y+19*scale,status.width-6*scale,19*scale),detail,12*scale);
                    }
                    else if (targetingHint != null)
                        battleHud.Label(new Rect(8*scale,layout.Bottom.y-28*scale,layout.Width-16*scale,24*scale),detail,12*scale);
                }
                else if (BuildingCommandContext)
                {
                    if (targetingHint != null)
                        battleHud.Label(new Rect(8*scale,layout.Bottom.y-28*scale,layout.Width-16*scale,24*scale),
                            detail,12*scale);
                }
                else if (nativeContextValues)
                {
                    if (renderDiagnostics)
                    {
                        Rect status = NativeStatusRect(layout);
                        battleHud.Box(status, "");
                        battleHud.Label(new Rect(status.x+3*scale,status.y,status.width-6*scale,19*scale),
                            summary + " | " + SelectedContextStatus(),12*scale);
                        battleHud.Label(new Rect(status.x+3*scale,status.y+19*scale,status.width-6*scale,19*scale),detail,12*scale);
                    }
                }
                else if (NativeFieldRoster && targetingHint == null)
                {
                    // Grouped portraits occupy the source holder strip instead of diagnostics text.
                }
                else if (original && targetingHint != null)
                {
                    Rect status = NativeStatusRect(layout);
                    battleHud.Box(status, "");
                    battleHud.Label(new Rect(status.x+3*scale,status.y,status.width-6*scale,status.height),detail,12*scale);
                }
                else
                {
                    battleHud.Label(new Rect(info.x, (original ? 41 : 51) * scale, info.width, (original ? 19 : 22) * scale), detail, 12 * scale);
                    if (original)
                    {
                        string context = SelectedContextStatus();
                        Rect row = new Rect(info.x,60*scale,info.width,19*scale);
                        if (context.StartsWith("Loyalty:",StringComparison.Ordinal)) DrawNativeValue(row,"loyalty",context);
                        else battleHud.Label(row,context,12*scale);
                    }
                }
            }
            bool muleCommands = match.ClassicRules && SelectedMulesOnly();
            bool tacticalCommands = ShowTacticalCommands, militarySelection = HasMilitaryStructureSelection, formationCommands = ShowFormationCommands;
            int hoveredCommand = -1;
            string hoveredTitle = null;
            var hudMouse = Mouse.current;
            Vector2 hudPointer = hudMouse == null ? new Vector2(-1, -1) : layout.PanelPoint(hudMouse.position.ReadValue());
            bool directHeroBar=DirectClassicHeroBar;
            int nativeMask = original ? NativeContextMask(militarySelection, tacticalCommands, selectedHero >= 0, muleCommands) : 0;
            if (BuildingCommandContext) DrawBuildingCommands(layout,hudPointer,out hoveredCommand,out hoveredTitle);
            else if (NativeEmptyMenu) DrawNativeEmptyCommands(layout, hudPointer, out hoveredCommand, out hoveredTitle);
            else for (int i = 0; i < ClassicBattleLayout.CommandCount; i++)
            {
                var command = (BattleCommand)i;
                // Military structure actions are contextual; do not advertise unrelated home recruitment.
                if (!CommandVisible(i, militarySelection, tacticalCommands, selectedHero >= 0, muleCommands)) continue;
                Rect slot = original && match.ClassicRules ? layout.NativeContextCommandRect(i, nativeMask) : layout.CommandRect(i);
                bool enabled = CommandEnabled(i,militarySelection,tacticalCommands,selectedHero,muleCommands);
                bool active = enabled && (armedCommand == i || (command == BattleCommand.Map && IsStrategicView) ||
                    (command == BattleCommand.Territory && TerritoryOverlayVisible) ||
                    (command == BattleCommand.Diagnostics && renderDiagnostics) ||
                    (muleCommands && i < 4 && pendingTransport == (TransportAction)(i + 1)) ||
                    (tacticalCommands && i < 4 && pendingTactical == TacticalButton(i)) ||
                    (formationCommands && i < 4 && match.GetHeroFormation(0,selectedHero) == FormationCommand(i)));
                if (directHeroBar) active=enabled && (armedCommand==i ||
                    i>=2 && i<=4 && match.GetHeroFormation(0,selectedHero)==FormationCommand(i-2) ||
                     i==10 && !HasPendingHudTarget && match.GetHeroFormation(0,selectedHero)==HeroFormation.RangedWings ||
                    i==0 && pendingTactical==TacticalOrderMode.Move || i==1 && pendingTactical==TacticalOrderMode.AttackMove ||
                    i==5 && pendingCatapult || i==7 && pendingTactical==TacticalOrderMode.Patrol);
                battleHud.Box(slot, "", false, active);
                float iconSize = 29 * scale;
                int iconIndex = i;
                if ((tacticalCommands || selectedHero >= 0) && i < 4) iconIndex = -1;
                else if (match.ClassicRules && i < 4)
                {
                    int index = rosterPage * 4 + i;
                    iconIndex = muleCommands ? -1 : index > ClassicUnitCatalog.PlayableRosterSize ? -1 :
                        (int)ClassicUnitCatalog.Get(RecruitmentClass(index)).Archetype;
                    if (iconIndex == (int)UnitKind.Hero) iconIndex = (int)BattleCommand.Roster;
                }
                Texture2D originalIcon = null;
                bool fullNativeButton = true;
                if (original)
                {
                    bool hover = slot.Contains(hudPointer);
                    int state = !enabled ? 2 : active || hover ? 1 : 0;
                    if (directHeroBar)
                    {
                        string key=DirectHeroIcon(i);
                        if (key!=null) originalIcon=localHud.Command(hudNation,key,state);
                    }
                    else if (command == BattleCommand.Roster && HasPendingHudTarget)
                        originalIcon = localHud.Command(hudNation,"cancel",state);
                    else if (formationCommands && i < 4)
                        originalIcon = localHud.Command(hudNation,HeroFormationIcon(FormationCommand(i)),state);
                    else if (command == BattleCommand.Map) originalIcon = localHud.Get(hudNation + "-map-" + state);
                    else if (tacticalCommands && i < 4)
                        originalIcon = localHud.Command(hudNation,i == 0 ? "move" : i == 1 ? "attack" : i == 2 ? "patrol" : "stand-ground",state);
                    else if (selectedHero >= 0 && i < 4)
                    {
                        string key = i == 0 ? "attach" : i == 1 ? "detach" : i == 2 ?
                            HeroFormationIcon(match.GetHeroFormation(0, selectedHero)) : null;
                        fullNativeButton = key != null;
                        originalIcon = key == null ? localHud.Get("stat-army") : localHud.Command(hudNation, key, state);
                    }
                    else if (match.ClassicRules && i < 4)
                    {
                        if (muleCommands)
                        {
                            // Only load has a matching original icon; unload remains a text command.
                            if (i == 0 || i == 2) originalIcon = localHud.Command(hudNation,i == 0 ? "load-food" : "load-gold",state);
                        }
                        else if (rosterPage * 4 + i <= ClassicUnitCatalog.PlayableRosterSize)
                        {
                            ClassicUnitClass id = RecruitmentClass(rosterPage * 4 + i);
                            string key = LocalClassicHudPack.ClassKey(id,match.NationOf(0));
                            originalIcon = localHud.Command(hudNation,key,state);
                            if (originalIcon == null)
                            {
                                fullNativeButton = false;
                                originalIcon = localHud.Get("portrait-" + key);
                            }
                        }
                    }
                }
                string title = directHeroBar ? DirectHeroTitle(i) : CommandTitle(command, muleCommands, selectedHero);
                if (!enabled && !title.StartsWith("× ",StringComparison.Ordinal)) title = "× " + title;
                bool nativeContext = original && match.ClassicRules;
                if (originalIcon != null)
                    battleHud.Icon(fullNativeButton ? (nativeContext ? slot : layout.CommandIconRect(i)) :
                        new Rect(slot.center.x - iconSize / 2, slot.y + 2 * scale, iconSize, iconSize), originalIcon);
                else if (nativeContext)
                    battleHud.Label(new Rect(slot.x + scale, slot.y + scale, slot.width - 2 * scale, slot.height - 2 * scale),
                        title, 10 * scale, true, true);
                else if (tacticalCommands && i < 4)
                    battleHud.Label(new Rect(slot.x + scale, slot.y + 3 * scale, slot.width - 2 * scale, 27 * scale),
                        i == 0 ? "M" : i == 1 ? "A" : i == 2 ? "P" : "G", 18 * scale, true);
                else if (formationCommands && i < 4) { /* Full formation label is drawn below. */ }
                else if (selectedHero >= 0 && i < 4)
                    battleHud.Label(new Rect(slot.x + scale, slot.y + 3 * scale, slot.width - 2 * scale, 27 * scale),
                        i == 0 ? "+" : i == 1 ? "-" : i == 2 ? "F" : "A", 18 * scale, true);
                else if (muleCommands && i < 4)
                    battleHud.Label(new Rect(slot.x + scale, slot.y + 3 * scale, slot.width - 2 * scale, 27 * scale),
                        L(i < 2 ? "Food" : "Gold"), 12 * scale, true);
                else if (iconIndex >= 0)
                    battleHud.Icon(new Rect(slot.center.x - iconSize / 2, slot.y + 2 * scale, iconSize, iconSize), commandIcons[iconIndex]);
                if (originalIcon == null ? !nativeContext : !fullNativeButton)
                    battleHud.Label(new Rect(slot.x + scale, slot.y + 32 * scale, slot.width - 2 * scale, 18 * scale),
                        title, (nativeContext ? 9 : 11) * scale, true, nativeContext);
                if (slot.Contains(hudPointer)) { hoveredCommand = i; hoveredTitle = title + " | " + ContextHotkeyLabel(i) +
                    (i==1 && (directHeroBar || tacticalCommands) ? " / X" : ""); }
            }
            if (renderDiagnostics)
            {
                Rect diagnostics = layout.Diagnostics;
                float x = diagnostics.x, y = diagnostics.y;
                Rect Line(float offset) => new Rect(x + 8 * scale, y + offset * scale, 284 * scale, 20 * scale);
                battleHud.Box(diagnostics, "");
                battleHud.Label(Line(2), L("Rendering diagnostics") + " (F7)", 13 * scale);
                battleHud.Label(Line(30), $"Chunks: {ResidentVisibleTerrainChunks}/{VisibleTerrainChunks} | cache: {AllocatedTerrainTiles}", 12 * scale);
                battleHud.Label(Line(50), $"Builds: {TerrainBuildsThisFrame} | evict: {TerrainEvictionsThisFrame} | hits: {TerrainCacheHits}", 12 * scale);
                battleHud.Label(Line(70), $"{(vegetationRenderer?.UsesClassicSprites == true ? "Foliage 2.5D" : "Vegetation 3D")}: {VegetationInstances} | batches: {VegetationBatches}", 12 * scale);
                battleHud.Label(Line(90), $"Overlay draws: {FogSubmittedChunks + TerritorySubmittedChunks} | meshes: {ResidentOverlayMeshes}", 12 * scale);
                battleHud.Label(Line(110), $"ECS writes: {EntityTransformWrites} | sites 2.5D: {classicSettlements?.VisibleCount ?? 0}", 12 * scale);
                battleHud.Label(Line(130), $"Terrain triangles: {VisibleTerrainTriangles}", 12 * scale);
                battleHud.Label(Line(150), $"Seed: {EffectiveMapSeed} | attempts: {MapGenerationAttempts}", 12 * scale);
                battleHud.Label(Line(190), chunkRenderer != null && chunkRenderer.UsesClassicSurface ? "Terrain: classic diffuse" : UsesLayeredTerrain ? "Terrain: layered PBR" : "Terrain: fallback/override", 12 * scale);
                battleHud.Label(Line(210), $"Vegetation triangles: {VegetationTriangles}", 12 * scale);
                battleHud.Label(Line(230), spriteRenderer == null ? "Units: legacy 3D" : $"Sprites: {RenderedSpriteCount} | local: {spriteRenderer.LocalVisibleCount} | deaths: {spriteRenderer.VisibleCorpseCount} | batches: {spriteRenderer.BatchCount}", 12 * scale);
                if (MapValidation != null)
                    battleHud.Label(Line(170), $"Map warnings: {MapValidation.WarningCount} | {MapValidation.Fingerprint}", 12 * scale);
            }
            if (IsStrategicView && Mouse.current != null)
            {
                Vector2 pointer = Mouse.current.position.ReadValue();
                if (view.pixelRect.Contains(pointer) && !IsOverHud(pointer))
                {
                    int key = strategicRenderer.Pick(pointer, 0, view);
                    if (key < 0) key = strategicRenderer.Pick(pointer, 1, view);
                    if (key >= 0)
                    {
                        var group = strategicRenderer.Groups.At(key);
                        battleHud.Box(new Rect(Mathf.Clamp(pointer.x + 12, 0, Mathf.Max(0, Screen.width - 190)),
                            Mathf.Clamp(Screen.height - pointer.y + 12, 0, Mathf.Max(0, Screen.height - 28)), 180, 26),
                            ClassicPlayerColors.Name(group.Faction) + " | " + L("Units") + ": " + group.Count);
                    }
                }
            }
            for (int i = 0; i < match.SettlementCount; i++)
            {
                if (!match.TryGetKnownSettlement(0, i, out SettlementState s, out bool current)) continue;
                if (!IsStrategicView && classicSettlements?.Handles(i) == true &&
                    (chunkRenderer == null || !chunkRenderer.IsVisible(s.Position))) continue;
                Position labelPosition=match.UsesGeneratedSettlementLayout && match.StructuresEnabled && s.Kind!=SettlementKind.Shipyard
                    ? GeneratedSettlementLayout.CenterBuildingPosition(s.Position) : s.Position;
                Vector3 center = ToWorld(labelPosition);
                Vector3 anchor = !IsStrategicView && classicSettlements?.Handles(i) == true
                    ? classicSettlements.SiteLabel(i, center, s.Kind, view) : center + Vector3.up * 4;
                Vector3 p = view.WorldToScreenPoint(anchor);
                if (p.z <= 0 || p.x < 0 || p.x > Screen.width || p.y < 0 || p.y > Screen.height || IsOverHud(new Vector2(p.x, p.y))) continue;
                // Keep tactical architecture unobstructed; selected sites and hovered labels remain available.
                if (!IsStrategicView && !renderDiagnostics && classicSettlements?.HasSiteCard(i) == true) continue;
                if (!IsStrategicView && !renderDiagnostics && selectedSettlement != i &&
                    (Mouse.current == null || (Mouse.current.position.ReadValue() - new Vector2(p.x,p.y)).sqrMagnitude > 24f*24f)) continue;
                // On crowded strategic maps retain all markers, but show neutral labels only on hover.
                if (IsStrategicView && match.ClassicRules && selectedSettlement != i &&
                    (Mouse.current == null || (Mouse.current.position.ReadValue() - new Vector2(p.x,p.y)).sqrMagnitude > 24f*24f)) continue;
                if (IsStrategicView && match.SettlementCount > 20 && s.HomeFaction < 0 && s.CaptureTicks == 0 &&
                    (Mouse.current == null || (Mouse.current.position.ReadValue() - new Vector2(p.x, p.y)).sqrMagnitude > 24f * 24f)) continue;
                string owner = ClassicPlayerColors.Name(s.Owner);
                string capture = match.ClassicRules ? (current && s.Loyalty < Match.MaximumLoyalty ? $" | Loyalty {s.Loyalty}%" : "") : s.CaptureTicks > 0 ? " | " + L("capture") + " " + s.CaptureTicks * 100 / Match.CaptureDuration + "%" : "";
                Rect labelRect = new Rect(p.x - 65, Screen.height - p.y - 20, 200, 22);
                if (labelRect.Overlaps(layout.Top) || labelRect.Overlaps(layout.Bottom) ||
                    (renderDiagnostics && labelRect.Overlaps(layout.Diagnostics))) continue;
                battleHud.Label(labelRect,
                    (s.Kind == SettlementKind.Shipyard ? "Shipyard" : s.Kind == SettlementKind.GallicOutpost ? "Wooden outpost" : s.Kind == SettlementKind.RomanOutpost ? "Stone outpost" : s.Kind == SettlementKind.City ? L("City") : s.Fortress ? L("Fort") : L("Village")) + " / " + owner + capture + (current ? "" : " | " + L("Last seen")));
            }
            DrawClassicWorldOverlay(layout);
            if (Time.unscaledTime < speedFeedbackUntil)
                battleHud.Box(new Rect(layout.Width*.5f-70*layout.Scale,layout.Top.yMax+8*layout.Scale,140*layout.Scale,28*layout.Scale),
                    $"Speed {preferences.gameSpeedPercent/100f:0.##}x");
            DrawConquestHud();
            DrawGroundPicker();
            DrawCommandTooltip(layout, hoveredCommand, hoveredTitle, nativeMask);
            DrawMoveFeedback();
            if (expandedMinimap && original) { hudMinimap.Refresh(match,Time.unscaledTime); DrawMinimap(layout, true); }
            if (dragging)
            {
                Rect rect = DragRect(dragStart, dragEnd);
                battleHud.Box(new Rect(rect.x, Screen.height - rect.yMax, rect.width, rect.height), "", true);
            }
            if (match.Result != MatchResult.Running)
                battleHud.Box(new Rect(Screen.width / 2f - 150, Screen.height / 2f - 25, 300, 50),
                    L(match.Result.ToString()) + L(" - F5 to restart"));
            battleHud.End();
        }

        /// <summary>Resolve the source building portrait without relying on the current controller's nation.</summary>
        private string SettlementPortraitKey(SettlementState site)
        {
            string nation=site.HomeFaction>=0 && match.NationOf(site.HomeFaction)==Civilization.Roman?"rome":"gaul";
            return site.Kind==SettlementKind.GallicOutpost?"gallicoutpost":
                site.Kind==SettlementKind.RomanOutpost?"romanoutpost":
                nation+(site.Kind==SettlementKind.Shipyard?"-shipyard":site.Kind==SettlementKind.City?"-city":site.Fortress?"-fortress":"-village");
        }

        /// <summary>Read only living selected units or the fog-filtered site snapshot.</summary>
        private string SelectionSummary(out string portrait, out float healthFraction, out string progression)
        {
            portrait = ""; healthFraction = -1; progression = "";
            if (ShowsRuin)
            {
                portrait = "ruin";
                return L("Ruins");
            }
            if (ShowsTeutonCamp)
            {
                portrait = "teuton-camp";
                return L("Teuton camp") + " | " + ClassicPlayerColors.Name(match.TeutonCampAt(selectedTeutonCamp).Owner);
            }
            if (stonehengeSelected && ShowsStonehenge)
            {
                portrait = "stonehenge";
                return "Stonehenge";
            }
            if (HasStructureSelection)
            {
                ClassicStructureState structure = match.StructureAt(selectedStructure);
                int owner = match.StructureOwner(selectedStructure);
                int home = (uint)structure.Site < (uint)match.SettlementCount ?
                    match.SettlementAt(structure.Site).HomeFaction : owner;
                if (structure.Kind == ClassicStructureKind.Catapult) portrait = "catapult";
                else if (home >= 0 && home < match.PlayerCount)
                {
                    string nation = LocalClassicHudPack.Nation(match.NationOf(home));
                    portrait = nation + "-" + structure.Kind.ToString().ToLowerInvariant();
                }
                healthFraction = structure.MaximumHealth > 0 ?
                    Mathf.Clamp01((float)structure.Health / structure.MaximumHealth) : 0;
                string name=structure.Kind == ClassicStructureKind.Religion ?
                    (home >= 0 && home < match.PlayerCount && match.NationOf(home) == Civilization.Roman ? L("Temple") : L("Druid house")) :
                    L(structure.Kind.ToString());
                return name + " | " + ClassicPlayerColors.Name(owner) +
                    $" | {L("Health")}: {structure.Health}/{structure.MaximumHealth}";
            }
            if (selectedSettlement >= 0 && match.TryGetKnownSettlement(0, selectedSettlement, out SettlementState site, out bool current))
            {
                portrait = SettlementPortraitKey(site);
                // Never read live building health from a remembered settlement snapshot.
                int center = match.SettlementCenterAt(selectedSettlement);
                if (current && (uint)center < (uint)match.StructureCount && match.CanSeeStructure(0,center))
                {
                    var structure = match.StructureAt(center);
                    healthFraction = structure.MaximumHealth > 0 ? Mathf.Clamp01((float)structure.Health / structure.MaximumHealth) : -1;
                }
                return (site.Kind == SettlementKind.Shipyard ? "Shipyard" : site.Kind == SettlementKind.GallicOutpost ? "Wooden outpost" : site.Kind == SettlementKind.RomanOutpost ? "Stone outpost" : Match.IsTownHall(site.Kind) ? L("Townhall") : L("Village")) +
                    " | " + ClassicPlayerColors.Name(site.Owner) +
                    (current ? "" : " | " + L("Last seen"));
            }
            int count = 0; long health = 0, maximum = 0, food = 0, foodCapacity = 0, cargoFood = 0, cargoGold = 0; int mules = 0;
            UnitKind kind = UnitKind.Infantry;
            ClassicUnitClass classId = ClassicUnitClass.Legacy;
            int progressing = 0, levelTotal = 0, effectiveTotal = 0, trainingCount = 0;
            UnitState lastUnit = default, portraitUnit = default;
            foreach (int id in selection)
            {
                if (!match.TryGetUnit(id, out UnitState unit) || !match.CanControlUnit(0,unit)) continue;
                count++; kind = unit.Kind; classId = unit.ClassId; portraitUnit = unit; health += unit.Health; maximum += match.GetUnitSpec(unit).Health;
                if (match.ClassicRules)
                {
                    food += unit.Food; foodCapacity += ClassicSupply.FoodCapacity(unit.ClassId);
                    if (ClassicProgression.Eligible(unit.ClassId))
                    {
                        progressing++; levelTotal += ClassicProgression.Level(unit.Experience);
                        effectiveTotal += match.EffectiveLevel(unit); lastUnit = unit;
                        if (unit.TrainingPartnerId >= 0) trainingCount++;
                    }
                    if (unit.ClassId == ClassicUnitClass.Wagon || unit.ClassId == ClassicUnitClass.ShipS)
                    { mules++; cargoFood += unit.CargoFood; cargoGold += unit.CargoGold; }
                }
            }
            if (count == 0) return L("No selection") + " | " + L("Ctrl+1–9: store group");
            match.TryGetNativeUnitVisualClass(portraitUnit.Id, out string sourceClass);
            portrait = count > 1 ? "multi" : localHud != null ?
                localHud.UnitPortraitKey(classId,match.NationOf(portraitUnit.Faction),portraitUnit.Id,sourceClass) :
                classId == ClassicUnitClass.Peasant ?
                    LocalClassicHudPack.CivilianKey(match.NationOf(portraitUnit.Faction),portraitUnit.Id,sourceClass) :
                    LocalClassicHudPack.ClassKey(classId,match.NationOf(portraitUnit.Faction));
            healthFraction = maximum > 0 ? Mathf.Clamp01((float)health / maximum) : 0;
            int selectedHero = SelectedHero();
            bool armySelection = selectedHero >= 0 && IsExclusiveHeroSelection(selectedHero);
            if (armySelection && match.TryGetUnit(selectedHero, out UnitState commander))
            {
                match.TryGetNativeUnitVisualClass(commander.Id,out string commanderClass);
                portrait = localHud != null ?
                    localHud.UnitPortraitKey(commander.ClassId,match.NationOf(commander.Faction),commander.Id,commanderClass) :
                    LocalClassicHudPack.ClassKey(commander.ClassId,match.NationOf(commander.Faction));
                int heroHealth = match.GetUnitSpec(commander).Health;
                healthFraction = heroHealth > 0 ? Mathf.Clamp01((float)commander.Health / heroHealth) : 0;
                // The aggregate selection line remains distinct from the separate commander/army bars.
            }
            string levelLabel = "";
            if (progressing > 0)
            {
                if (count == 1)
                {
                    int level = ClassicProgression.Level(lastUnit.Experience), effective = match.EffectiveLevel(lastUnit);
                    levelLabel = $" | {L("Level")}: {level}" + (effective > level ? $" (+{effective - level})" : "");
                    progression = level >= ClassicProgression.MaximumLevel ? $"XP: {lastUnit.Experience} ({L("Max level")})" :
                        $"XP: {lastUnit.Experience}/{ClassicProgression.Threshold(level + 1)}";
                    string speciality = ClassicUnitCatalog.Get(lastUnit.ClassId).Speciality;
                    if (!string.IsNullOrEmpty(speciality)) progression += " | " + L(speciality);
                }
                else
                {
                    levelLabel = $" | {L("Avg. level")}: {(float)levelTotal / progressing:F1}";
                    progression = $"{L("Effective level")}: {(float)effectiveTotal / progressing:F1} | Shift+T: {L("Train")}";
                }
                if (trainingCount > 0) progression += $" | {L("Training")}: {trainingCount}";
            }
            if (armySelection && match.TryGetUnit(selectedHero,out UnitState selectedCommander))
            {
                match.TryGetNativeUnitVisualClass(selectedCommander.Id,out string commanderClass);
                string result = (LocalClassicHudPack.HeroDisplayName(commanderClass) ?? L("Hero")) +
                    $"/{match.HeroMemberCount(0,selectedHero)} {L("Units")}" +
                    $" | {L("Health")}: {selectedCommander.Health}/{match.GetUnitSpec(selectedCommander).Health}";
                if (match.TryGetHeroArmyHealth(0,selectedHero,out long armyHealth,out long armyMaximum))
                    result += $" | {L("Army")}: {armyHealth}/{armyMaximum}";
                return result + $" | XP: {selectedCommander.Experience} | {L("Level")}: {ClassicProgression.Level(selectedCommander.Experience)} | {L("Food")}: {selectedCommander.Food}/{ClassicSupply.FoodCapacity(selectedCommander.ClassId)}";
            }
            string individualName = classId == ClassicUnitClass.Hero ? LocalClassicHudPack.HeroDisplayName(sourceClass) : null;
            return (count == 1 ? individualName ?? L(classId == ClassicUnitClass.Wagon ? "Mule" : classId == ClassicUnitClass.Legacy ? kind.ToString() : ClassicUnitCatalog.Get(classId).Name) : L("Selected") + ": " + count) +
                levelLabel + $" | {L("Health")}: {health}/{maximum}" +
                (foodCapacity > 0 ? $" | {L("Food")}: {food}/{foodCapacity}" : "") +
                (mules > 0 ? $" | {L("Cargo")}: {L("Food")} {cargoFood}, {L("Gold")} {cargoGold} / {(long)mules * ClassicSupply.CargoCapacity}" : "");
        }

        /// <summary>Use real prototype recruitment costs and localized command names.</summary>
        private string CommandTitle(BattleCommand command, bool muleCommands, int selectedHero)
        {
            if ((int)command <= (int)BattleCommand.Cavalry)
            {
                if (match.ClassicRules)
                {
                    if (ShowFormationCommands) return FormationName(FormationCommand((int)command));
                    if (ShowTacticalCommands) return L(TacticalTitle(TacticalButton((int)command)));
                    if (selectedHero >= 0)
                    {
                        switch ((int)command)
                        {
                            case 0: return L("Attach");
                            case 1: return L("Detach");
                            case 2: return L("Formation");
                            default: return L("Select army");
                        }
                    }
                    if (muleCommands) return L((int)command % 2 == 0 ? "Load" : "Unload") + " " + L((int)command < 2 ? "Food" : "Gold");
                    int index = rosterPage * 4 + (int)command;
                    if (index > ClassicUnitCatalog.PlayableRosterSize) return "—";
                    var d = ClassicUnitCatalog.Get(RecruitmentClass(index));
                    var status = match.GetRecruitmentStatus(0, RecruitmentSite, d.Id);
                    return (status == RecruitmentStatus.Available ? "" : "× ") +
                        L(d.Id == ClassicUnitClass.Wagon ? "Mule" : d.Name) + " " + match.RecruitmentPrice(d.Id);
                }
                UnitKind kind = (UnitKind)command;
                UnitSpec spec = Balance.Get(kind);
                return L(kind.ToString()) + $" {spec.Gold}/{spec.Food}";
            }
            switch (command)
            {
                case BattleCommand.SelectAll: return L("Select all");
                case BattleCommand.Focus: return L("Focus");
                case BattleCommand.Map: return L("Map");
                case BattleCommand.Territory: return L("Territory");
                case BattleCommand.Diagnostics: return "F7 " + L("Diagnostics");
                case BattleCommand.Roster: if (HasPendingHudTarget) return L("Cancel command"); if (ShowFormationCommands) return L("Back"); if (HasTacticalSelection) return L(ShowTacticalCommands ? "Roster" : "Orders"); return match.ClassicRules ? L("Roster") + $" {rosterPage + 1}/3" : "—";
                default: return "F8 " + L("Screenshot");
            }
        }

        /// <summary>Translate prototype HUD text using the cached local profile language.</summary>
        private string L(string text) => LocalText.Get(text, preferences.language == "pl");

        /// <summary>Report a failed startup or rebuild and retire the partially created presentation.</summary>
        private void FailInitialization(string message)
        {
            InitializationError = message;
            Debug.LogError(message);
            IsReady = false;
            enabled = false;
            ReleaseResources();
        }

        /// <summary>Detach an owned disposable before releasing it, so a failed disposal is not repeated.</summary>
        private static void DisposeOwned<T>(ref T resource) where T : class, IDisposable
        {
            T owned = resource;
            resource = null;
            owned?.Dispose();
        }

        /// <summary>Continue terminal teardown even if another subsystem fails to release its resources.</summary>
        private static void Release<T>(ref T resource) where T : class, IDisposable
        {
            try { DisposeOwned(ref resource); }
            catch (Exception ex) { Debug.LogException(ex); }
        }

        /// <summary>Retire all match-owned assets without destroying borrowed catalog resources or the host.</summary>
        private void ReleaseResources()
        {
            if (resourcesReleased) return;
            resourcesReleased = true;
            IsReady = false;
            ResetClassicCursor();
            if (presentationRoot != null) presentationRoot.SetActive(false);
            Release(ref localAudio);
            Release(ref environmentPresentation);
            Release(ref vegetationRenderer);
            Release(ref territoryRenderer);
            Release(ref fogRenderer);
            Release(ref strategicRenderer);
            Release(ref chunkRenderer);
            Release(ref overlayGeometry);
            Release(ref armyRenderer);
            Release(ref spriteRenderer);
            Release(ref classicSettlements);
            Release(ref battleHud);
            if (shipHull != null) Destroy(shipHull);
            shipHull = null;
            Release(ref hudMinimap);
            Release(ref localHud);
            Release(ref match);
            if (factionMaterials != null)
                for (int f = 2; f < factionMaterials.Length; f++)
                    if (factionMaterials[f] != null) Destroy(factionMaterials[f]);
            factionMaterials = null;
            foreach (Material material in new[] { player, opponent, neutral, selected, ground, stone })
                if (material != null) Destroy(material);
            player = opponent = neutral = selected = ground = stone = null;
            if (presentationRoot != null) Destroy(presentationRoot);
            presentationRoot = null;
            view = null;
            cameraRig = null;
            unitViews.Clear(); unitRenderers.Clear(); unitFilters.Clear(); visualMeshIndices.Clear();
            settlementRoots.Clear(); settlementViews.Clear();
        }

        /// <summary>Handle both whole-scene unload and destruction of just this component.</summary>
        private void OnDestroy() => ReleaseResources();
    }
}
