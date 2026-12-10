using System;
using System.Collections.Generic;
using Aoc.Simulation;
using Aoc.Jobs;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Aoc.Prototype
{
    /// <summary>Temporary presentation and controls for the fixed-tick sandbox.</summary>
    public sealed class PrototypeView : MonoBehaviour
    {
        [SerializeField] private Shader prototypeShader;
        [SerializeField] private bool useBurstMovement;
        [SerializeField] private bool useEcsMovement;
        [SerializeField] private bool useNavigation = true;
        [SerializeField] private bool useEcsUnitStorage;
        [SerializeField] private bool useEntitiesGraphics;
        [SerializeField] private bool useClassicSprites = true;
        [SerializeField] private bool useClassicFoliage = true;
        [SerializeField, Range(20f,80f)] private float classicPitch = ClassicCameraRig.Pitch;
        [SerializeField, Range(-180f,180f)] private float classicYaw = ClassicCameraRig.Yaw;
        [SerializeField, Range(ClassicCameraRig.MinimumZoom,ClassicCameraRig.MaximumZoom)] private float classicZoom = ClassicCameraRig.DefaultZoom;
        private ClassicSpriteArmyRenderer spriteRenderer;
        private ClassicSettlementRenderer classicSettlements;
        private RetainedBattleHud battleHud;
        public int RenderedSpriteCount => spriteRenderer?.VisibleCount ?? 0;
        [SerializeField] private bool useLocalAvoidance = true;
        [SerializeField, Range(0, Match.MaximumBenchmarkUnits)] private int stressUnits;
        [SerializeField] private bool renderStressWorld;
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
        private bool tacticalTerritories, strategicTerritories = true;
        private bool renderDiagnostics;
        public bool TerritoryOverlayVisible => territoryRenderer != null && territoryRenderer.Visible;
        private int strategicTick = -1;
        private bool strategicDirty;
        private int strategicWidth, strategicHeight;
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
        private readonly HashSet<int> selectedIds = new HashSet<int>();
        private Material player, opponent, neutral, selected, ground, stone;
        private float accumulator;
        private bool paused;
        private bool frontendAttached;
        private int suppressInputThroughFrame = -1;
        private bool dragging;
        private Vector2 dragStart, dragEnd;
        private ClassicCameraRig cameraRig;
        private GamePreferences preferences = new GamePreferences();
        private readonly Color playerColor = new Color(0.18f, 0.60f, 0.95f);
        private readonly Color opponentColor = new Color(0.85f, 0.24f, 0.18f);

        /// <summary>Assign the shader as a serialized scene dependency for standalone builds.</summary>
        public void Configure(Shader shader) => prototypeShader = shader;

        /// <summary>Report current unit count without exposing mutable simulation state.</summary>
        public int ActiveUnitCount => match == null ? 0 : match.LivingCount(0) + match.LivingCount(1);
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

        /// <summary>Enable the frontend-specific control hint without changing simulation ownership.</summary>
        public void AttachFrontend() => frontendAttached = true;

        /// <summary>Cache local camera and input preferences without allocating on the per-frame path.</summary>
        public void ApplyPreferences(GamePreferences value) => preferences = value.Copy();

        /// <summary>Pause only this simulation and discard transient pointer input. Pending simulation orders remain queued.</summary>
        public void SetPaused(bool value)
        {
            paused = value;
            dragging = false;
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

        /// <summary>Configure a reproducible map family before initialization; false keeps the flat reference scenario.</summary>
        public void ConfigureTerrain(int seed, bool enabled = true, MapFamily family = MapFamily.Continent, ForestDensity density = ForestDensity.Normal,
            SettlementDensity settlements = SettlementDensity.Normal, int settlementCount = 0)
        {
            if (match != null) throw new InvalidOperationException("Configure terrain before Start.");
            if (!Enum.IsDefined(typeof(MapFamily), family)) throw new ArgumentOutOfRangeException(nameof(family));
            if (!Enum.IsDefined(typeof(ForestDensity), density)) throw new ArgumentOutOfRangeException(nameof(density));
            WorldSettlements.TargetCount(WorldLayout.FromScale((int)worldScale == 0 ? 1 : (int)worldScale), settlements, settlementCount);
            terrainSeed = seed; useProceduralTerrain = enabled; mapFamily = family; forestDensity = density;
            settlementDensity = settlements; settlementTarget = settlementCount;
        }

        /// <summary>Set the scenario visibility rule before initializing its simulation.</summary>
        public void ConfigureFog(bool enabled)
        {
            if (match != null) throw new InvalidOperationException("Configure fog before Start.");
            useFogOfWar = enabled;
        }

        /// <summary>Configure a reproducible environment before creating the match.</summary>
        public void ConfigureEnvironment(WorldSeason value, WeatherMode mode, bool cycle)
        {
            if (match != null) throw new InvalidOperationException("Configure environment before Start.");
            _ = new WorldEnvironment(terrainSeed, value, mode, cycle);
            season = value; weather = mode; dayNightCycle = cycle;
        }

        private void Start()
        {
            if (frontendAttached) PreferenceRuntime.ApplyFrameLimit();
            else Application.targetFrameRate = stressUnits >= 2 ? -1 : 60;
            try { match = CreateMatch(); }
            catch (MapGenerationException ex)
            {
                InitializationError = ex.Message;
                Debug.LogError(InitializationError);
                enabled = false;
                return;
            }
            CreateWorld();
            CreateFogRenderer();
            CreateTerritoryRenderer();
            CreateArmyRenderer();
            strategicRenderer = new StrategicArmyRenderer(transform, player, opponent, selected, neutral, match.World, Terrain);
            battleHud = new RetainedBattleHud(transform);
            RefreshViews();
            IsReady = true;
        }

        /// <summary>Create a fresh match with the selected backend and the scene's static map.</summary>
        private Match CreateMatch()
        {
            int count = Math.Min(Match.MaximumBenchmarkUnits, stressUnits - stressUnits % 2);
            bool generatedStress = renderStressWorld && count >= 18;
            WorldLayout world = WorldLayout.FromScale(generatedStress ? 8 : (int)worldScale == 0 ? 1 : (int)worldScale);
            if (count >= 2 && WorldLayout.ForBenchmark(count).HalfWidth > world.HalfWidth)
                world = WorldLayout.ForBenchmark(count);
            // Preserve flat benchmark geometry and the no-navigation reference mode.
            NavigationGrid generatedNavigation = null;
            if ((generatedStress || (useProceduralTerrain && useNavigation && count < 2)) && Terrain == null)
            {
                if (!WorldMapGeneration.TryGenerate(world, terrainSeed, mapFamily, forestDensity, settlementDensity,
                    settlementTarget == 0 ? 0 : Mathf.Clamp(settlementTarget, WorldSettlements.MinimumCount, WorldSettlements.MaximumCount),
                    WorldMapGeneration.DefaultAttempts, out GeneratedWorld generated, out var reports))
                {
                    foreach (var report in reports)
                        foreach (var issue in report.Issues)
                            Debug.LogWarning($"Map seed {report.Seed}: {issue.Code}: {issue.Message}");
                    throw new MapGenerationException($"No playable map for requested seed {terrainSeed} after {reports.Count} attempts. Change the seed or map settings.");
                }
                Terrain = generated.Terrain; Vegetation = generated.Vegetation; Roads = generated.Roads;
                generatedNavigation = generated.Navigation; MapValidation = generated.Validation; MapGenerationAttempts = reports.Count;
                if (MapGenerationAttempts > 1)
                    Debug.LogWarning($"Map seed {terrainSeed} was rejected; using deterministic fallback seed {EffectiveMapSeed}.");
                foreach (var report in reports)
                    foreach (var issue in report.Issues)
                        Debug.LogWarning($"Map seed {report.Seed}: {issue.Code}: {issue.Message}");
            }
            navigation = (generatedStress || useNavigation) ? (generatedNavigation ?? Roads?.CreateNavigation() ?? NavigationGrid.CreatePrototype(world)) : null;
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
                        new WorldEnvironment(EffectiveMapSeed, season, weather, dayNightCycle));
                if (stressUnits >= 2)
                    return Match.CreateBenchmark(count, backend,
                        navigation: navigation, unitStore: store, localAvoidance: useLocalAvoidance, world: world);
                return new Match(backend, navigation: navigation, unitStore: store, localAvoidance: useLocalAvoidance, world: world, terrain: Terrain, fogOfWar: useFogOfWar,
                    environment: new WorldEnvironment(EffectiveMapSeed, season, weather, dayNightCycle));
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
            shape.transform.SetParent(parent == null ? transform : parent, false);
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
            player = MakeMaterial(playerColor, unitTemplate);
            opponent = MakeMaterial(opponentColor, unitTemplate);
            neutral = MakeMaterial(new Color(0.69f, 0.61f, 0.42f), unitTemplate);
            selected = MakeMaterial(new Color(0.36f, 0.95f, 0.39f), unitTemplate);
            ground = MakeMaterial(new Color(0.27f, 0.37f, 0.24f), artCatalog == null ? null : artCatalog.groundMaterial);
            stone = MakeMaterial(new Color(0.48f, 0.47f, 0.42f), artCatalog == null ? null : artCatalog.buildingMaterial);
            chunkVisibility = new WorldChunkVisibility(match.World);
            if (match.Fog != null || match.Territories != null) overlayGeometry = new WorldOverlayGeometry(match.World, Terrain);
            chunkRenderer = new ChunkTerrainRenderer(match.World, transform, ground, Terrain, Roads, match.Environment.Season, chunkVisibility, overlayGeometry,
                artCatalog == null || artCatalog.groundMaterial == null);
            if (Vegetation != null && Vegetation.PlantCount > 0) vegetationRenderer = new ChunkVegetationRenderer(Vegetation, ground, Roads, match.Environment.Season, chunkVisibility, artCatalog, useClassicFoliage);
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
                try { classicSettlements = new ClassicSettlementRenderer(match); }
                catch (InvalidOperationException exception)
                {
                    Debug.LogWarning("Classic settlements unavailable; using legacy buildings: " + exception.Message);
                }
            }
            for (int i = 0; i < match.SettlementCount; i++)
            {
                SettlementState state = match.SettlementAt(i);
                var root = new GameObject("Settlement " + i); root.transform.SetParent(transform, false);
                settlementRoots.Add(root);
                Vector3 p = ToWorld(state.Position);
                float width = state.Kind == SettlementKind.City ? 10f : state.Fortress ? 7f : 4f;
                Mesh custom = WorldArtCatalog.At(artCatalog == null ? null : artCatalog.settlements,
                    (int)state.Kind, WorldArtCatalog.SettlementEnvelope(state.Kind));
                if (custom == null && classicSettlements != null && (artCatalog == null || artCatalog.buildingMaterial == null))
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
                    new Vector3(width, 1, width), stone, root.transform);
                GameObject marker = Shape("Owner marker " + i, PrimitiveType.Cube, p + Vector3.up * 2f,
                    new Vector3(width * .65f, 2, width * .65f), OwnerMaterial(state.Owner), root.transform);
                settlementViews.Add(marker.GetComponent<Renderer>());
                if (state.Kind == SettlementKind.City)
                {
                    for (int x = -1; x <= 1; x += 2)
                        for (int z = -1; z <= 1; z += 2)
                            Shape("City house", PrimitiveType.Cube, p + new Vector3(x * 3.6f, 1.65f, z * 3.6f),
                                new Vector3(2f, 2.5f, 2f), stone, root.transform);
                }
                else if (state.Fortress)
                {
                    for (int x = -1; x <= 1; x += 2)
                        for (int z = -1; z <= 1; z += 2)
                            Shape("Tower", PrimitiveType.Cube, p + new Vector3(x * 3, 2, z * 3),
                                new Vector3(1.3f, 4, 1.3f), stone, root.transform);
                }
            }
            GameObject cameraObject = new GameObject("RTS Camera");
            cameraObject.transform.SetParent(transform, false);
            view = cameraObject.AddComponent<Camera>();
            view.orthographic = true;
            view.nearClipPlane = 0.1f;
            view.farClipPlane = 220;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.10f, .14f, .17f);
            float halfWidth = match.World.HalfWidth / 1000f, halfDepth = match.World.HalfDepth / 1000f;
            cameraRig = new ClassicCameraRig(new Rect(-halfWidth, -halfDepth, halfWidth * 2f, halfDepth * 2f), HomeFocus(), Terrain == null ? 0f : 12f, classicPitch, classicYaw, classicZoom);
            cameraRig.Apply(view);
            GameObject sun = new GameObject("Sun");
            sun.transform.SetParent(transform, false);
            Light light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            sun.transform.rotation = Quaternion.Euler(50, -30, 0);
            environmentPresentation = new EnvironmentPresentation(view, light, match.Environment.Seed);
            UpdateEnvironment();
        }

        private Material OwnerMaterial(int faction) => faction == 0 ? player : faction == 1 ? opponent : neutral;
        private Vector3 ToWorld(Position p) => new Vector3(p.X / 1000f, Terrain == null ? 0f : Terrain.HeightAt(p) / 1000f, p.Z / 1000f);

        private void Update()
        {
            if (!IsReady || match == null) return;
            if (IsStrategicView) UpdateStrategicFit();
            if (paused) return;
            if (Time.frameCount > suppressInputThroughFrame) ReadControls();
            if (match.Result == MatchResult.Running)
            {
                // A bounded catch-up budget avoids a long blocking loop after a frame hitch.
                accumulator += Mathf.Min(Time.unscaledDeltaTime, .25f);
                const float step = 1f / Match.TicksPerSecond;
                while (accumulator >= step)
                {
                    match.Step();
                    accumulator -= step;
                }
            }
            RefreshViews();
            RecordStressFrame();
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
                else chunkRenderer.Refresh(view);
            }
            UpdateEnvironment();
            vegetationRenderer?.Render(view, IsStrategicView, match.Fog, chunkRenderer);
            territoryRenderer?.Render(view);
            fogRenderer?.Render(view);
            classicSettlements?.Render(match, view, chunkRenderer, IsStrategicView);
            spriteRenderer?.Render(match, selectedIds, view, chunkRenderer, IsStrategicView);
            RefreshHud();
        }

        /// <summary>Resolve camera input before projection-dependent selection and orders.</summary>
        private void ReadControls()
        {
            if (!Application.isFocused)
            {
                dragging = false;
                cameraRig.Stop();
                return;
            }
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            Vector2 point = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            bool inside = mouse != null && view.pixelRect.Contains(point);
            bool overHud = inside && IsOverHud(point);
            if (dragging && mouse == null) dragging = false;
            if (mouse != null && inside && !overHud && mouse.leftButton.wasPressedThisFrame)
            {
                dragging = true;
                dragStart = dragEnd = point;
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
                if (!dragging && keys.spaceKey.wasPressedThisFrame)
                {
                    SetStrategicView(!IsStrategicView);
                    return; // A view change cannot also issue a pointer order.
                }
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
                if (!dragging && keys.tKey.wasPressedThisFrame) SetTerritoryOverlay(!TerritoryOverlayVisible);
                if (keys.tabKey.wasPressedThisFrame) SelectAll();
                if (keys.digit1Key.wasPressedThisFrame) match.QueueRecruit(0, UnitKind.Infantry);
                if (keys.digit2Key.wasPressedThisFrame) match.QueueRecruit(0, UnitKind.Spearman);
                if (keys.digit3Key.wasPressedThisFrame) match.QueueRecruit(0, UnitKind.Archer);
                if (keys.digit4Key.wasPressedThisFrame) match.QueueRecruit(0, UnitKind.Cavalry);
                if (!frontendAttached && keys.f5Key.wasPressedThisFrame) ResetMatch();
                if (keys.f6Key.wasPressedThisFrame && match.Fog == null) ToggleDynamicObstacle();
                if (keys.f7Key.wasPressedThisFrame) renderDiagnostics = !renderDiagnostics;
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
                    if (wheel != 0f) cameraRig.ZoomAt(wheel * (preferences.invertZoom ? -1f : 1f),
                        normalized, view.aspect, preferences.zoomSpeed);
                }
                cameraRig.Pan(direction, preferences.panSpeed, Time.unscaledDeltaTime);
                cameraRig.Advance(Time.unscaledDeltaTime);
                cameraRig.Apply(view);
            }
            if (mouse == null) return;
            if (dragging)
            {
                Rect rect = view.pixelRect;
                dragEnd = new Vector2(Mathf.Clamp(point.x, rect.xMin, rect.xMax), Mathf.Clamp(point.y, rect.yMin, rect.yMax));
                if (mouse.leftButton.wasReleasedThisFrame)
                {
                    bool additive = keys != null && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed);
                    SelectAt(dragEnd, additive);
                    dragging = false;
                }
                else if (!mouse.leftButton.isPressed) dragging = false;
                return;
            }
            if (inside && !overHud && mouse.rightButton.wasPressedThisFrame) IssueOrder(point);
        }

        /// <summary>Match the actual top-left HUD rectangle rather than blocking the full top edge.</summary>
        private bool IsOverHud(Vector2 point)
        {
            var guiPoint = new Vector2(point.x, Screen.height - point.y);
            return HudRect().Contains(guiPoint) || (renderDiagnostics &&
                DiagnosticsRect().Contains(guiPoint));
        }

        /// <summary>Share the HUD hit region with the renderer; screen input uses bottom-left origin.</summary>
        private Rect DiagnosticsRect() => new Rect(Mathf.Max(0,Screen.width-305), Screen.width < 1220 ? HudRect().yMax+6 : 8, 300, 252);

        /// <summary>Share the status panel rectangle with input blocking.</summary>
        private Rect HudRect() => new Rect(8, 8, Mathf.Max(0, Mathf.Min(Screen.width - 16, 900)), MapGenerationAttempts > 1 ? 192 : 172);

        /// <summary>Reserve the HUD and a small border when fitting the whole ground plane.</summary>
        private Rect StrategicViewport()
        {
            float top = Mathf.Clamp01((MapGenerationAttempts > 1 ? 206f : 186f) / Mathf.Max(1f, view.pixelHeight));
            return Rect.MinMaxRect(.05f, .05f, .95f, Mathf.Max(.35f, 1f - top - .04f));
        }

        /// <summary>Refit on resolution/aspect changes and cancel any drag with a stale projection.</summary>
        private void UpdateStrategicFit()
        {
            if (strategicWidth == view.pixelWidth && strategicHeight == view.pixelHeight) return;
            strategicWidth = view.pixelWidth; strategicHeight = view.pixelHeight;
            dragging = false;
            cameraRig.FitStrategic(view.aspect, StrategicViewport());
            cameraRig.Apply(view);
            chunkRenderer.Refresh(view);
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

        /// <summary>Cancel transient drag and camera motion when application focus is lost.</summary>
        private void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            dragging = false;
            cameraRig?.Stop();
        }

        /// <summary>Get the home settlement center, or the map center for isolated benchmarks.</summary>
        private Vector3 HomeFocus() => match.SettlementCount > 0 ? ToWorld(match.SettlementAt(0).Position) : Vector3.zero;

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
            strategicDirty = true;
            selection.Clear();
            for (int i = 0; i < match.UnitCount; i++)
            {
                UnitState unit = match.UnitAt(i);
                if (unit.Alive && unit.Faction == 0) selection.Add(unit.Id);
            }
        }

        private int PickUnit(Vector2 point, int faction)
        {
            int bestId = -1;
            float best = 28 * 28;
            for (int i = 0; i < match.UnitCount; i++)
            {
                UnitState unit = match.UnitAt(i);
                if (!match.CanSeeUnit(0, unit) || unit.Faction != faction) continue;
                Vector3 screen = view.WorldToScreenPoint(ToWorld(unit.Position) + Vector3.up);
                if (screen.z <= 0) continue;
                float distance = (new Vector2(screen.x, screen.y) - point).sqrMagnitude;
                if (distance < best) { best = distance; bestId = unit.Id; }
            }
            return bestId;
        }

        private void SelectAt(Vector2 point, bool additive)
        {
            if (!additive) selection.Clear();
            selectedIds.Clear();
            foreach (int id in selection) selectedIds.Add(id);
            strategicDirty = true;
            if (IsStrategicView)
            {
                strategicRenderer.PickSelection(point, DragRect(dragStart, point), (dragStart - point).sqrMagnitude < 64, view);
                for (int i = 0; i < match.UnitCount; i++)
                {
                    UnitState unit = match.UnitAt(i);
                    if (unit.Alive && unit.Faction == 0 && strategicRenderer.IsPicked(unit) && selectedIds.Add(unit.Id))
                        selection.Add(unit.Id);
                }
            }
            else if ((dragStart - point).sqrMagnitude < 64)
            {
                int id = PickUnit(point, 0);
                if (id >= 0 && selectedIds.Add(id)) selection.Add(id);
            }
            else
            {
                Rect rect = DragRect(dragStart, point);
                for (int i = 0; i < match.UnitCount; i++)
                {
                    UnitState unit = match.UnitAt(i);
                    if (!unit.Alive || unit.Faction != 0) continue;
                    Vector3 p = view.WorldToScreenPoint(ToWorld(unit.Position) + Vector3.up);
                    if (p.z > 0 && rect.Contains(new Vector2(p.x, p.y)) && selectedIds.Add(unit.Id))
                        selection.Add(unit.Id);
                }
            }
            selection.Sort();
        }

        private static Rect DragRect(Vector2 a, Vector2 b) =>
            Rect.MinMaxRect(Mathf.Min(a.x,b.x), Mathf.Min(a.y,b.y), Mathf.Max(a.x,b.x), Mathf.Max(a.y,b.y));

        private void IssueOrder(Vector2 screen)
        {
            int enemy;
            if (IsStrategicView)
            {
                int key = strategicRenderer.Pick(screen, 1, view);
                enemy = key < 0 ? -1 : strategicRenderer.Groups.At(key).Representative;
            }
            else enemy = PickUnit(screen, 1);
            if (enemy >= 0)
            {
                foreach (int id in selection) match.QueueAttack(0, id, enemy);
                return;
            }
            Ray ray = view.ScreenPointToRay(screen);
            if (Terrain != null)
            {
                if (TerrainProjection.TryPick(Terrain, ray, out Position hit) && navigation.IsWalkable(hit))
                    match.QueueFormationMove(0, selection, hit);
                return;
            }
            Plane plane = new Plane(Vector3.up, Vector3.zero);
            if (!plane.Raycast(ray, out float distance)) return;
            Vector3 p = ray.GetPoint(distance);
            match.QueueFormationMove(0, selection, new Position(Mathf.RoundToInt(p.x * 1000), Mathf.RoundToInt(p.z * 1000)));
        }

        /// <summary>Start the optional Entities Graphics presentation; fail visibly and retain the reference renderer.</summary>
        private void CreateArmyRenderer()
        {
            if (useClassicSprites && !useEntitiesGraphics)
            {
                try { spriteRenderer = new ClassicSpriteArmyRenderer(); return; }
                catch (Exception ex) { Debug.LogWarning("Classic sprites unavailable; using legacy unit visuals: " + ex.Message); }
            }
            if (!useEntitiesGraphics) return;
            try { armyRenderer = new EntityArmyRenderer(player, opponent, selected, unitArt); }
            catch (Exception exception) { Debug.LogWarning("Entities Graphics unavailable; using GameObjects: " + exception.Message); }
        }

        /// <summary>Toggle a demonstrative temporary obstacle without blocking an occupied cell.</summary>
        private void ToggleDynamicObstacle()
        {
            if (navigation == null) return;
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
            Debug.Log(FormattableString.Invariant($"AOC frame sample: generated world={renderStressWorld}; units={match.UnitCount}; alive={match.LivingCount(0)+match.LivingCount(1)}; ECS storage={useEcsUnitStorage}; entities graphics={armyRenderer != null}; low LOD={armyRenderer?.LowDetailCount ?? 0}; mean={sum / frameCount:F3} ms; p95={frameSamples[284]:F3} ms; max={frameSamples[299]:F3} ms; resolution={Screen.width}x{Screen.height}; terrain={ResidentVisibleTerrainChunks}/{VisibleTerrainChunks}; terrain builds={TotalTerrainBuilds}; cache hits={TerrainCacheHits}; vegetation batches={VegetationBatches}; overlay meshes={ResidentOverlayMeshes}. Includes frame cap/VSync."));
        }

        private void RefreshViews()
        {
            chunkRenderer.Refresh(view);
            fogRenderer?.Refresh();
            if (TerritoryOverlayVisible) territoryRenderer.Refresh();
            if (IsStrategicView && !strategicDirty && strategicTick == match.Tick) return;
            selection.RemoveAll(id => !match.TryGetUnit(id, out UnitState unit) || !unit.Alive);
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
                    if (!match.CanSeeUnit(0, state) || !chunkRenderer.IsVisible(state.Position))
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
                        obj.transform.SetParent(transform, false);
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
                if (settlementRoots[i].activeSelf != known) settlementRoots[i].SetActive(known);
                if (known && settlementViews[i] != null) settlementViews[i].sharedMaterial = OwnerMaterial(state.Owner);
            }
        }

        private void ResetMatch()
        {
            SetStrategicView(false);
            strategicTick = -1; strategicDirty = true;
            foreach (GameObject obj in unitViews) Destroy(obj);
            unitViews.Clear(); unitRenderers.Clear(); unitFilters.Clear(); visualMeshIndices.Clear(); selection.Clear(); selectedIds.Clear();
            armyRenderer?.Dispose(); armyRenderer = null;
            spriteRenderer?.Dispose(); spriteRenderer = null;
            if (dynamicObstacle != null) { Destroy(dynamicObstacle); dynamicObstacle = null; }
            territoryRenderer?.Dispose(); territoryRenderer = null;
            fogRenderer?.Dispose(); fogRenderer = null;
            match.Dispose();
            match = CreateMatch(); CreateFogRenderer(); CreateTerritoryRenderer(); CreateArmyRenderer(); accumulator = 0; dragging = false;
            cameraRig.Stop(); cameraRig.Center(HomeFocus());
            frameCount = 0; warmupFrames = 0;
        }

        private void RefreshHud()
        {
            if (battleHud == null) return;
            battleHud.Begin(IsReady && match != null && !paused);
            if (!IsReady || match == null || paused) { battleHud.End(); return; }
            Stock stock = match.GetStock(0);
            battleHud.Box(HudRect(), "");
            battleHud.Label(new Rect(20, 13, Mathf.Min(880,Screen.width-28), 22),
                $"AGE OF CONQUEST  |  {L("Gold")}: {stock.Gold}   {L("Food")}: {stock.Food}   {L("Army")}: {match.LivingCount(0)}   {L("Selected")}: {selection.Count}   {L("Time")}: {match.Tick / 20}s");
            battleHud.Label(new Rect(20, 35, Mathf.Min(880,Screen.width-28), 22), L("LMB / drag: select   Shift: add   RMB: move / attack   Tab: all   {0}: camera   Wheel: zoom").Replace("{0}", preferences.panKeys == 1 ? "WASD" : preferences.panKeys == 2 ? L("Arrows") : "WASD / " + L("Arrows")));
            battleHud.Label(new Rect(20, 57, Mathf.Min(880,Screen.width-28), 22), L(match.Fog == null ? "1 Infantry (45/25)   2 Spear (50/25)   3 Archer (55/20)   4 Cavalry (95/45)   F5: restart   F6: obstacle" : "1 Infantry (45/25)   2 Spear (50/25)   3 Archer (55/20)   4 Cavalry (95/45)   F5: restart") + (frontendAttached ? L("   Esc: pause") : ""));
            battleHud.Label(new Rect(20, 79, Mathf.Min(880,Screen.width-28), 22), L("Home: home fortress   F: focus selection   Space: strategic view") + (IsStrategicView ? "  |  " + L("Strategic view") : "") + "  |  " + L("T: territories"));
            if (match.Fog != null)
            {
                WorldFog fog = match.Fog;
                battleHud.Label(new Rect(20, 101, Mathf.Min(880,Screen.width-28), 22), L("Fog of war") + " | " + L("Explored") + $": {100f*fog.ExploredCells(0)/fog.CellCount:F1}%   |   " + L("Visible") + $": {100f*fog.VisibleCells(0)/fog.CellCount:F1}%");
            }
            else if (match.SettlementCount > 0)
            {
                int requested = Terrain?.Settlements.RequestedCount ?? match.SettlementCount;
                battleHud.Label(new Rect(20, 101, Mathf.Min(880,Screen.width-28), 22), L("Settlements") + ": " + match.SettlementCount + " / " + requested +
                    (Roads == null ? "" : "   |   " + L("Road links") + ": " + Roads.LinkCount));
            }
            if (match.Territories != null && match.Fog == null)
            {
                WorldTerritories t = match.Territories;
                float total = Mathf.Max(1, t.ClaimableCellCount);
                battleHud.Label(new Rect(20, 123, Mathf.Min(880,Screen.width-28), 22), L("Land control") + ": " + L("Blue") + $" {100f*t.OwnedCells(0)/total:F1}%   " +
                    L("Red") + $" {100f*t.OwnedCells(1)/total:F1}%   " + L("Neutral") + $" {100f*t.OwnedCells(-1)/total:F1}%   " +
                    L("Unclaimed") + $" {100f*t.UnclaimedCellCount/total:F1}%   " + L("Contested") + $" {100f*t.ContestedCellCount/total:F1}%");
            }
            EnvironmentState environment = CurrentEnvironment;
            battleHud.Label(new Rect(20, 145, Mathf.Min(880,Screen.width-28), 22), L(environment.Season.ToString()) + "   |   " + L(environment.Weather.ToString()) +
                $"   |   {environment.MinuteOfDay / 60:D2}:{environment.MinuteOfDay % 60:D2}");
            if (PendingTerrainChunks > 0)
                battleHud.Box(new Rect(Mathf.Max(0, Screen.width - 255), Screen.height - 33, 250, 28),
                    L("Loading terrain") + $": {ResidentVisibleTerrainChunks}/{VisibleTerrainChunks}");
            if (MapGenerationAttempts > 1)
                battleHud.Label(new Rect(20, 167, Mathf.Min(880,Screen.width-28), 22), L("Map seed") + $": {terrainSeed} -> {EffectiveMapSeed}");
            if (renderDiagnostics)
            {
                Rect diagnostics = DiagnosticsRect();
                float x = diagnostics.x, y = diagnostics.y - 8;
                battleHud.Box(diagnostics, L("Rendering diagnostics") + " (F7)");
                battleHud.Label(new Rect(x + 8, y + 30, 284, 20), $"Chunks: {ResidentVisibleTerrainChunks}/{VisibleTerrainChunks} | cache: {AllocatedTerrainTiles}");
                battleHud.Label(new Rect(x + 8, y + 50, 284, 20), $"Builds: {TerrainBuildsThisFrame} | evict: {TerrainEvictionsThisFrame} | hits: {TerrainCacheHits}");
                battleHud.Label(new Rect(x + 8, y + 70, 284, 20), $"{(vegetationRenderer?.UsesClassicSprites == true ? "Foliage 2.5D" : "Vegetation 3D")}: {VegetationInstances} | batches: {VegetationBatches}");
                battleHud.Label(new Rect(x + 8, y + 90, 284, 20), $"Overlay draws: {FogSubmittedChunks + TerritorySubmittedChunks} | meshes: {ResidentOverlayMeshes}");
                battleHud.Label(new Rect(x + 8, y + 110, 284, 20), $"ECS writes: {EntityTransformWrites} | sites 2.5D: {classicSettlements?.VisibleCount ?? 0}");
                battleHud.Label(new Rect(x + 8, y + 130, 284, 20), $"Terrain triangles: {VisibleTerrainTriangles}");
                battleHud.Label(new Rect(x + 8, y + 150, 284, 20), $"Seed: {EffectiveMapSeed} | attempts: {MapGenerationAttempts}");
                battleHud.Label(new Rect(x + 8, y + 190, 284, 20), chunkRenderer != null && chunkRenderer.UsesClassicSurface ? "Terrain: classic diffuse" : UsesLayeredTerrain ? "Terrain: layered PBR" : "Terrain: fallback/override");
                battleHud.Label(new Rect(x + 8, y + 210, 284, 20), $"Vegetation triangles: {VegetationTriangles}");
                battleHud.Label(new Rect(x + 8, y + 230, 284, 20), spriteRenderer == null ? "Units: legacy 3D" : $"Sprites: {RenderedSpriteCount} | batches: {spriteRenderer.BatchCount}");
                if (MapValidation != null)
                    battleHud.Label(new Rect(x + 8, y + 170, 284, 20), $"Map warnings: {MapValidation.WarningCount} | {MapValidation.Fingerprint}");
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
                            (group.Faction == 0 ? L("Blue") : L("Red")) + " | " + L("Units") + ": " + group.Count);
                    }
                }
            }
            for (int i = 0; i < match.SettlementCount; i++)
            {
                if (!match.TryGetKnownSettlement(0, i, out SettlementState s, out bool current)) continue;
                Vector3 center = ToWorld(s.Position);
                Vector3 anchor = !IsStrategicView && classicSettlements?.Handles(i) == true
                    ? ClassicSettlementRenderer.LabelAnchor(center, s.Kind, view) : center + Vector3.up * 4;
                Vector3 p = view.WorldToScreenPoint(anchor);
                if (p.z <= 0 || p.x < 0 || p.x > Screen.width || p.y < 0 || p.y > Screen.height) continue;
                // On crowded strategic maps retain all markers, but show neutral labels only on hover.
                if (IsStrategicView && match.SettlementCount > 20 && s.HomeFaction < 0 && s.CaptureTicks == 0 &&
                    (Mouse.current == null || (Mouse.current.position.ReadValue() - new Vector2(p.x, p.y)).sqrMagnitude > 24f * 24f)) continue;
                string owner = s.Owner == 0 ? L("Blue") : s.Owner == 1 ? L("Red") : L("Neutral");
                string capture = s.CaptureTicks > 0 ? " | " + L("capture") + " " + s.CaptureTicks + "%" : "";
                battleHud.Label(new Rect(p.x - 65, Screen.height - p.y - 20, 200, 22),
                    (s.Kind == SettlementKind.City ? L("City") : s.Fortress ? L("Fort") : L("Village")) + " / " + owner + capture + (current ? "" : " | " + L("Last seen")));
            }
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

        /// <summary>Translate prototype HUD text using the cached local profile language.</summary>
        private string L(string text) => LocalText.Get(text, preferences.language == "pl");

        private void OnDestroy()
        {
            IsReady = false;
            environmentPresentation?.Dispose();
            vegetationRenderer?.Dispose();
            territoryRenderer?.Dispose();
            fogRenderer?.Dispose();
            strategicRenderer?.Dispose();
            chunkRenderer?.Dispose();
            overlayGeometry?.Dispose();
            armyRenderer?.Dispose();
            spriteRenderer?.Dispose();
            classicSettlements?.Dispose();
            battleHud?.Dispose();
            match?.Dispose();
            foreach (Material material in new[] { player, opponent, neutral, selected, ground, stone })
                if (material != null) Destroy(material);
        }
    }
}
