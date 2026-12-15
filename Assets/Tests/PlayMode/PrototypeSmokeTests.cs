using System.Collections;
using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Aoc.Tests
{
    /// <summary>Start and destroy both presentation paths in a real Play Mode player loop.</summary>
    public sealed class PrototypeSmokeTests
    {
        /// <summary>Repeated renderer disposal retires its owned mesh and object without touching shared materials.</summary>
        [UnityTest]
        public IEnumerator StrategicRendererDisposalPreservesBorrowedResources()
        {
            var shader = Resources.Load<Shader>("AocClassicSprite");
            Assert.That(shader, Is.Not.Null);
            var shared = new Material(shader);
            var host = new GameObject("Strategic disposal host");
            var unrelated = new GameObject("Unrelated object");
            unrelated.transform.SetParent(host.transform, false);
            StrategicArmyRenderer renderer = null;
            try
            {
                renderer = new StrategicArmyRenderer(host.transform, shared, shared, shared, shared, WorldLayout.FromScale(1));
                var owned = host.transform.Find("Strategic army markers").gameObject;
                var mesh = owned.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh != null, Is.True);
                renderer.Dispose();
                renderer.Dispose();
                yield return null;
                Assert.That(owned == null, Is.True);
                Assert.That(mesh == null, Is.True);
                Assert.That(shared != null, Is.True);
                Assert.That(unrelated != null, Is.True);
            }
            finally
            {
                renderer?.Dispose();
                Object.Destroy(host);
                Object.Destroy(shared);
            }
            yield return null;
        }

        /// <summary>Additive setup cannot alter the menu lighting; activation applies the match lighting
        /// even when the sampled time has not changed, and repeated disposal restores the captured state.</summary>
        [UnityTest]
        public IEnumerator EnvironmentLightingBelongsToActiveMatchScene()
        {
            Scene original = SceneManager.GetActiveScene();
            var menuColor = new Color(.15f,.25f,.35f);
            var matchColor = new Color(.22f,.33f,.44f);
            // The Unity runner may use a special scene that cannot be activated explicitly.
            // Exercise two real, owned additive scenes instead of changing runner lighting.
            Scene menuScene = SceneManager.CreateScene("Environment lighting menu fixture");
            Scene matchScene = SceneManager.CreateScene("Environment lighting match fixture");
            GameObject host = null;
            EnvironmentPresentation environment = null;
            AsyncOperation unloadMatch = null, unloadMenu = null;
            try
            {
                ActivateLightingScene(menuScene);
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = menuColor;
                host = new GameObject("Environment scene host");
                SceneManager.MoveGameObjectToScene(host,matchScene);
                var camera = host.AddComponent<Camera>();
                camera.enabled = false;
                var lightObject = new GameObject("Environment test light");
                SceneManager.MoveGameObjectToScene(lightObject,matchScene);
                lightObject.transform.SetParent(host.transform,false);
                var sun = lightObject.AddComponent<Light>();
                var state = new EnvironmentState(WorldSeason.Spring,WorldWeather.Clear,720,1000,250);
                environment = new EnvironmentPresentation(camera,sun,1);
                environment.Apply(state,0,false,false,false);
                Assert.That(RenderSettings.ambientMode,Is.EqualTo(AmbientMode.Flat));
                Assert.That(Vector4.Distance(RenderSettings.ambientLight,menuColor),Is.LessThan(.0001f));
                ActivateLightingScene(matchScene);
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = matchColor;
                environment.Apply(state,0,false,false,false);
                Assert.That(Vector4.Distance(RenderSettings.ambientLight,new Color(.62f,.62f,.62f)),Is.LessThan(.0001f));
                ActivateLightingScene(menuScene);
                environment.Apply(state,0,false,false,false);
                Assert.That(Vector4.Distance(RenderSettings.ambientLight,menuColor),Is.LessThan(.0001f));
                ActivateLightingScene(matchScene);
                environment.Apply(state,0,false,false,false);
                Assert.That(Vector4.Distance(RenderSettings.ambientLight,new Color(.62f,.62f,.62f)),Is.LessThan(.0001f));
                environment.Dispose();
                environment.Dispose();
                Assert.That(RenderSettings.ambientMode,Is.EqualTo(AmbientMode.Flat));
                Assert.That(Vector4.Distance(RenderSettings.ambientLight,matchColor),Is.LessThan(.0001f));
                ActivateLightingScene(menuScene);
                Assert.That(Vector4.Distance(RenderSettings.ambientLight,menuColor),Is.LessThan(.0001f));
            }
            finally
            {
                environment?.Dispose();
                if (original.IsValid() && original.isLoaded && SceneManager.GetActiveScene() != original)
                    SceneManager.SetActiveScene(original);
                if (host != null) Object.Destroy(host);
                if (matchScene.isLoaded) unloadMatch = SceneManager.UnloadSceneAsync(matchScene);
                if (menuScene.isLoaded) unloadMenu = SceneManager.UnloadSceneAsync(menuScene);
            }
            if (unloadMatch != null) yield return unloadMatch;
            if (unloadMenu != null) yield return unloadMenu;
        }

        /// <summary>Verify the resulting active scene; avoid reactivating an already active scene.</summary>
        private static void ActivateLightingScene(Scene scene)
        {
            Assert.That(scene.IsValid() && scene.isLoaded, Is.True);
            if (SceneManager.GetActiveScene() != scene) SceneManager.SetActiveScene(scene);
            Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(scene));
        }

        /// <summary>Environment time freezes during pause; strategic and reduced-effects modes suppress precipitation.</summary>
        [UnityTest]
        public IEnumerator EnvironmentRespectsPauseAndEffectsSettings()
        {
            var root = new GameObject("AOC environment smoke test");
            int previousFrameRate = Application.targetFrameRate;
            try
            {
                var prototype = root.AddComponent<PrototypeView>();
                prototype.ConfigureEnvironment(Aoc.Simulation.WorldSeason.Winter, Aoc.Simulation.WeatherMode.Snow, true);
                yield return null;
                yield return null;
                Assert.That(prototype.IsReady, Is.True);
                Assert.That(prototype.CurrentEnvironment.Season, Is.EqualTo(Aoc.Simulation.WorldSeason.Winter));
                Assert.That(prototype.CurrentEnvironment.Weather, Is.EqualTo(Aoc.Simulation.WorldWeather.Snow));
                var shader = Resources.Load<Shader>("AocWeatherParticles");
                bool graphics = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && shader != null && shader.isSupported;
                Assert.That(prototype.PrecipitationVisible, Is.EqualTo(graphics));
                prototype.SetStrategicView(true);
                yield return null;
                Assert.That(prototype.IsStrategicView, Is.True);
                Assert.That(prototype.PrecipitationVisible, Is.False);
                prototype.SetStrategicView(false);
                Assert.That(prototype.IsStrategicView, Is.False);
                prototype.SetPaused(true);
                int tick = prototype.SimulationTick, minute = prototype.CurrentEnvironment.MinuteOfDay;
                yield return new WaitForSecondsRealtime(.2f);
                Assert.That(prototype.SimulationTick, Is.EqualTo(tick));
                Assert.That(prototype.CurrentEnvironment.MinuteOfDay, Is.EqualTo(minute));
                prototype.ApplyPreferences(new GamePreferences { reduceEnvironmentEffects = true, brightEnvironment = true });
                yield return null;
                Assert.That(prototype.PrecipitationVisible, Is.False);
                prototype.ApplyPreferences(new GamePreferences());
                yield return null;
                Assert.That(prototype.PrecipitationVisible, Is.EqualTo(graphics));
                Assert.That(prototype.SimulationTick, Is.EqualTo(tick));
            }
            finally { Object.Destroy(root); Application.targetFrameRate = previousFrameRate; }
            yield return null;
        }

        /// <summary>Restart twice, clearing the old simulation and preserving a usable strategic/tactical view.</summary>
        [UnityTest]
        public IEnumerator StandaloneRestartAndDisableRemainUsable()
        {
            var expectedMap = ExpectPlayableMapDiagnostics();
            var root = new GameObject("AOC restart smoke test");
            int previousFrameRate = Application.targetFrameRate;
            try
            {
                var prototype = root.AddComponent<PrototypeView>();
                prototype.ConfigureExperimental(false);
                yield return null;
                yield return null;
                AssertGeneratedMap(prototype, expectedMap);
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    prototype.SetStrategicView(true);
                    yield return new WaitForSecondsRealtime(.15f);
                    Assert.That(prototype.SimulationTick, Is.GreaterThan(0));
                    prototype.ResetMatch();
                    Assert.That(prototype.IsReady, Is.True, prototype.InitializationError);
                    Assert.That(prototype.SimulationTick, Is.Zero);
                    Assert.That(prototype.IsStrategicView, Is.False);
                    Assert.That(prototype.ActiveUnitCount, Is.EqualTo(18));
                    yield return null;
                }
                prototype.enabled = false;
                int tick = prototype.SimulationTick;
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(prototype.SimulationTick, Is.EqualTo(tick));
                prototype.enabled = true;
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(prototype.SimulationTick, Is.GreaterThan(tick));
            }
            finally { Object.Destroy(root); Application.targetFrameRate = previousFrameRate; }
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        /// <summary>Removing only the view releases its generated hierarchy and meshes, not unrelated host children.</summary>
        [UnityTest]
        public IEnumerator ComponentRemovalReleasesOwnedPresentation()
        {
            var expectedMap = ExpectPlayableMapDiagnostics();
            var root = new GameObject("AOC component lifetime test");
            var unrelated = new GameObject("Unrelated child");
            unrelated.transform.SetParent(root.transform, false);
            int previousFrameRate = Application.targetFrameRate;
            try
            {
                var prototype = root.AddComponent<PrototypeView>();
                prototype.ConfigureExperimental(false);
                yield return null;
                yield return null;
                AssertGeneratedMap(prototype, expectedMap);
                var presentation = root.transform.Find("Match presentation");
                Assert.That(presentation, Is.Not.Null);
                var camera = presentation.GetComponentInChildren<Camera>();
                Assert.That(camera, Is.Not.Null);
                var tile = presentation.GetComponentInChildren<MeshFilter>();
                Mesh terrainMesh = null;
                foreach (var filter in presentation.GetComponentsInChildren<MeshFilter>(true))
                    if (filter.sharedMesh != null && filter.sharedMesh.name == "Pooled terrain mesh")
                    { terrainMesh = filter.sharedMesh; tile = filter; break; }
                Assert.That(terrainMesh, Is.Not.Null);
                // Simulate child destruction preceding owner cleanup during scene unload.
                Object.Destroy(tile.gameObject);
                prototype.enabled = false;
                yield return null;
                Object.Destroy(prototype);
                yield return null;
                yield return null;
                Assert.That(presentation == null, Is.True);
                Assert.That(camera == null, Is.True);
                Assert.That(terrainMesh == null, Is.True);
                Assert.That(unrelated != null, Is.True);
                Assert.That(root.GetComponentsInChildren<Camera>(true), Is.Empty);
            }
            finally { Object.Destroy(root); Application.targetFrameRate = previousFrameRate; }
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        /// <summary>The reference prototype initializes a camera and the two initial armies.</summary>
        [UnityTest]
        public IEnumerator ReferencePrototypeStartsAndDisposes()
        {
            yield return RunPrototype(false);
        }

        /// <summary>The experimental configuration publishes the initial armies as render entities.</summary>
        [UnityTest]
        public IEnumerator EntitiesPrototypeStartsAndDisposes()
        {
            Assert.That(GraphicsSettings.currentRenderPipeline, Is.Not.Null,
                "Generate the URP baseline before running this smoke test.");
            yield return RunPrototype(true);
        }

        /// <summary>Strategic presentation preserves ticks, living units and the tactical camera in both rendering paths.</summary>
        [UnityTest]
        public IEnumerator StrategicReferenceRoundTrip()
        {
            yield return RunStrategic(false);
        }

        /// <summary>Hide and restore the ECS render entities without replacing the match.</summary>
        [UnityTest]
        public IEnumerator StrategicEntitiesRoundTrip()
        {
            Assert.That(GraphicsSettings.currentRenderPipeline, Is.Not.Null);
            yield return RunStrategic(true);
        }

        /// <summary>Large-map tactical culling reuses pooled terrain and strategic mode reveals every chunk.</summary>
        [UnityTest]
        public IEnumerator TerrainTilesArePooledAcrossViewChanges()
        {
            var expectedMap = ExpectPlayableMapDiagnostics(4);
            var root = new GameObject("AOC chunk visibility smoke test");
            int previousFrameRate = Application.targetFrameRate;
            try
            {
                var prototype = root.AddComponent<PrototypeView>();
                prototype.ConfigureWorldScale(4);
                yield return null;
                yield return null;
                AssertGeneratedMap(prototype, expectedMap);
                int total = Aoc.Simulation.WorldLayout.FromScale(4).ChunkCount;
                Assert.That(prototype.VisibleTerrainChunks, Is.InRange(1, total - 1));
                for (int frame = 0; frame < 120 && prototype.PendingTerrainChunks > 0; frame++)
                {
                    Assert.That(prototype.TerrainBuildsThisFrame, Is.LessThanOrEqualTo(8));
                    yield return null;
                }
                Assert.That(prototype.PendingTerrainChunks, Is.Zero);
                Assert.That(prototype.AllocatedTerrainTiles, Is.InRange(prototype.VisibleTerrainChunks, prototype.VisibleTerrainChunks + 24));
                prototype.SetStrategicView(true);
                Assert.That(prototype.VisibleTerrainChunks, Is.EqualTo(total));
                for (int frame = 0; frame < 120 && prototype.PendingTerrainChunks > 0; frame++)
                {
                    Assert.That(prototype.TerrainBuildsThisFrame, Is.LessThanOrEqualTo(8));
                    yield return null;
                }
                Assert.That(prototype.ResidentVisibleTerrainChunks, Is.EqualTo(total));
                // The generated chunk mesh uses the same global lattice at every shared edge.
                var normals = new System.Collections.Generic.Dictionary<Aoc.Simulation.Position, Vector3>();
                int meshes = 0; float waterArea = 0;
                foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
                {
                    Mesh mesh = filter.sharedMesh;
                    if (mesh == null || mesh.name != "Pooled terrain mesh") continue;
                    meshes++;
                    Vector3[] vertices = mesh.vertices, vertexNormals = mesh.normals;
                    Assert.That(mesh.subMeshCount, Is.EqualTo(7)); // Three land, two water and two road materials.
                    var waterVertices = new System.Collections.Generic.HashSet<int>();
                    for (int submesh = 3; submesh <= 4; submesh++)
                    {
                        int[] triangles = mesh.GetIndices(submesh);
                        for (int j = 0; j < triangles.Length; j += 3)
                            waterArea += Vector3.Cross(vertices[triangles[j + 1]] - vertices[triangles[j]],
                                vertices[triangles[j + 2]] - vertices[triangles[j]]).magnitude * .5f;
                        foreach (int index in triangles) waterVertices.Add(index);
                    }
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        Vector3 point = filter.transform.TransformPoint(vertices[i]);
                        var key = new Aoc.Simulation.Position(Mathf.RoundToInt(point.x * 1000), Mathf.RoundToInt(point.z * 1000));
                        if (waterVertices.Contains(i))
                        {
                            Assert.That(point.y * 1000, Is.EqualTo(Aoc.Simulation.WorldHydrology.SurfaceLevel).Within(.01f));
                            Assert.That(vertexNormals[i], Is.EqualTo(Vector3.up));
                            continue;
                        }
                        Assert.That(point.y * 1000, Is.EqualTo(prototype.Terrain.HeightAt(key)).Within(.01f));
                        if (normals.TryGetValue(key, out Vector3 old)) Assert.That(vertexNormals[i], Is.EqualTo(old));
                        else normals.Add(key, vertexNormals[i]);
                    }
                }
                Assert.That(meshes, Is.EqualTo(total));
                Assert.That(waterArea, Is.EqualTo(prototype.Terrain.Hydrology.WaterCellCount * 4f).Within(.01f));
                Assert.That(prototype.VisibleTerrainTriangles, Is.LessThanOrEqualTo(prototype.Terrain.Columns * prototype.Terrain.Rows * 2));
                prototype.SetStrategicView(false);
                Assert.That(prototype.VisibleTerrainChunks, Is.LessThan(total));
                for (int frame = 0; frame < 120 && (prototype.PendingTerrainEvictions > 0 || prototype.PendingTerrainChunks > 0); frame++)
                {
                    Assert.That(prototype.TerrainEvictionsThisFrame, Is.LessThanOrEqualTo(16));
                    yield return null;
                }
                Assert.That(prototype.PendingTerrainEvictions, Is.Zero);
                Assert.That(prototype.AllocatedTerrainTiles, Is.LessThanOrEqualTo(prototype.VisibleTerrainChunks + 24));
                int hits = prototype.TerrainCacheHits;
                prototype.SetStrategicView(true);
                Assert.That(prototype.TerrainCacheHits, Is.GreaterThan(hits));
                for (int frame = 0; frame < 120 && prototype.PendingTerrainChunks > 0; frame++) yield return null;
                Assert.That(prototype.AllocatedTerrainTiles, Is.EqualTo(total));
                Assert.That(prototype.StrategicRepresentedUnits, Is.EqualTo(prototype.ActiveUnitCount));
                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                    Assert.That(prototype.ResidentOverlayMeshes, Is.EqualTo(prototype.AllocatedTerrainTiles));
            }
            finally { Object.Destroy(root); Application.targetFrameRate = previousFrameRate; }
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        /// <summary>Streaming continues during pause; fog and territory share resident meshes and stable texture revisions.</summary>
        [UnityTest]
        public IEnumerator PausedStrategicStreamingSharesOverlays()
        {
            var expectedMap = ExpectPlayableMapDiagnostics(4);
            var root = new GameObject("AOC streamed overlay smoke test");
            int previousFrameRate = Application.targetFrameRate;
            try
            {
                var prototype = root.AddComponent<PrototypeView>();
                prototype.ConfigureWorldScale(4); prototype.ConfigureFog(true);
                yield return null; yield return null;
                AssertGeneratedMap(prototype, expectedMap);
                prototype.SetStrategicView(true); prototype.SetPaused(true);
                int tick = prototype.SimulationTick, uploads = prototype.FogTextureUploads;
                int palette = prototype.TerritoryPaletteUploads;
                for (int frame = 0; frame < 120 && prototype.PendingTerrainChunks > 0; frame++)
                {
                    Assert.That(prototype.TerrainBuildsThisFrame, Is.LessThanOrEqualTo(8));
                    yield return null;
                }
                yield return null;
                Assert.That(prototype.PendingTerrainChunks, Is.Zero);
                Assert.That(prototype.SimulationTick, Is.EqualTo(tick));
                Assert.That(prototype.FogTextureUploads, Is.EqualTo(uploads));
                Assert.That(prototype.TerritoryPaletteUploads, Is.EqualTo(palette));
                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    Assert.That(prototype.ResidentOverlayMeshes, Is.EqualTo(prototype.AllocatedTerrainTiles));
                    Assert.That(prototype.FogSubmittedChunks, Is.InRange(1, prototype.ResidentVisibleTerrainChunks));
                    Assert.That(prototype.TerritorySubmittedChunks, Is.LessThanOrEqualTo(prototype.ResidentVisibleTerrainChunks));
                    if (SystemInfo.supportsInstancing)
                        Assert.That(prototype.VegetationBatches, Is.EqualTo((prototype.VegetationInstances + 255) / 256));
                }
            }
            finally { Object.Destroy(root); Application.targetFrameRate = previousFrameRate; }
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        /// <summary>Keep vegetation visible during pause and reduce strategic rendering to one patch per bucket.</summary>
        [UnityTest]
        public IEnumerator VegetationUsesChunkBatchesDuringPause()
        {
            var expectedMap = ExpectPlayableMapDiagnostics(4, ForestDensity.Dense);
            var root = new GameObject("AOC vegetation smoke test");
            int previousFrameRate = Application.targetFrameRate;
            try
            {
                var prototype = root.AddComponent<PrototypeView>();
                prototype.ConfigureWorldScale(4);
                prototype.ConfigureTerrain(1729, density: Aoc.Simulation.ForestDensity.Dense);
                yield return null; yield return null;
                AssertGeneratedMap(prototype, expectedMap);
                Assert.That(prototype.Vegetation.TreeCount, Is.GreaterThan(0));
                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                    Assert.That(prototype.VegetationInstances, Is.GreaterThan(0));
                prototype.SetStrategicView(true); prototype.SetPaused(true);
                yield return null; yield return null;
                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    Assert.That(prototype.VegetationInstances, Is.InRange(1, prototype.Vegetation.TreeCount));
                    Assert.That(prototype.VegetationInstances, Is.LessThanOrEqualTo(prototype.Terrain.World.ChunkCount * 16));
                    Assert.That(prototype.VegetationBatches, Is.GreaterThan(0));
                }
            }
            finally { Object.Destroy(root); Application.targetFrameRate = previousFrameRate; }
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        /// <summary>Both strategic and tactical presentation must omit hidden units with fog enabled.</summary>
        [UnityTest]
        public IEnumerator FogFiltersStrategicMarkersAndPersistsDuringPause()
        {
            var root = new GameObject("AOC fog smoke test");
            int previousFrameRate = Application.targetFrameRate;
            try
            {
                var prototype = root.AddComponent<PrototypeView>();
                prototype.ConfigureTerrain(1729, enabled: false);
                prototype.ConfigureFog(true);
                yield return null; yield return null;
                Assert.That(prototype.FogEnabled, Is.True);
                Assert.That(prototype.ExploredCellCount, Is.GreaterThan(0));
                Assert.That(prototype.VisiblePlayerUnits, Is.LessThan(prototype.ActiveUnitCount));
                prototype.SetStrategicView(true);
                Assert.That(prototype.StrategicRepresentedUnits, Is.EqualTo(prototype.VisiblePlayerUnits));
                prototype.SetPaused(true);
                int explored = prototype.ExploredCellCount;
                yield return null; yield return null;
                Assert.That(prototype.ExploredCellCount, Is.EqualTo(explored));
                prototype.SetPaused(false);
                prototype.SetStrategicView(false);
                Assert.That(prototype.FogEnabled, Is.True);
            }
            finally { Object.Destroy(root); Application.targetFrameRate = previousFrameRate; }
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        /// <summary>Predict the exact diagnostics of a playable deterministic smoke-test fixture.
        /// A failed overall generation is never expected; a successful bounded fallback is permitted.</summary>
        private static GeneratedWorld ExpectPlayableMapDiagnostics(int scale = 1, ForestDensity forest = ForestDensity.Normal)
        {
            const int seed = 1729;
            bool success = WorldMapGeneration.TryGenerate(WorldLayout.FromScale(scale), seed, MapFamily.Continent,
                forest, SettlementDensity.Normal, 0, WorldMapGeneration.DefaultAttempts, out var generated, out var reports, preferBalanced:true);
            Assert.That(success, Is.True, "Smoke-test map must be playable.");
            Assert.That(generated, Is.Not.Null);
            Assert.That(generated.Validation.ErrorCount, Is.Zero);
            Assert.That(reports.Count, Is.InRange(1, WorldMapGeneration.DefaultAttempts));
            foreach (var issue in generated.Validation.Issues)
                LogAssert.Expect(LogType.Warning, $"Map seed {generated.EffectiveSeed}: {issue.Code}: {issue.Message}");
            return generated;
        }

        /// <summary>Ensure the actual scene generated the same playable geography as the diagnostic fixture.</summary>
        private static void AssertGeneratedMap(PrototypeView prototype, GeneratedWorld expected)
        {
            Assert.That(prototype.IsReady, Is.True, prototype.InitializationError);
            Assert.That(prototype.MapValidation, Is.Not.Null);
            Assert.That(prototype.MapValidation.IsPlayable, Is.True);
            Assert.That(prototype.MapGenerationAttempts, Is.EqualTo(expected.Attempts.Count));
            Assert.That(prototype.EffectiveMapSeed, Is.EqualTo(expected.EffectiveSeed));
            Assert.That(prototype.MapValidation.Fingerprint, Is.EqualTo(expected.Validation.Fingerprint));
            Assert.That(prototype.MapValidation.WarningCount, Is.EqualTo(expected.Validation.WarningCount));
        }

        /// <summary>Drive the overview through two switches, a running tick and a pause.</summary>
        private static IEnumerator RunStrategic(bool experimental)
        {
            var expectedMap = ExpectPlayableMapDiagnostics();
            var root = new GameObject("AOC strategic smoke test");
            int previousFrameRate = Application.targetFrameRate;
            try
            {
                var prototype = root.AddComponent<PrototypeView>();
                prototype.ConfigureExperimental(experimental);
                yield return null;
                yield return null;
                AssertGeneratedMap(prototype, expectedMap);
                Assert.That(prototype.IsReady, Is.True);
                var camera = root.GetComponentInChildren<Camera>();
                Vector3 position = camera.transform.position;
                float zoom = camera.orthographicSize;
                int tick = prototype.SimulationTick;
                prototype.SetStrategicView(true);
                Assert.That(prototype.IsStrategicView, Is.True);
                Assert.That(prototype.TerritoryOverlayVisible, Is.True);
                prototype.SetTerritoryOverlay(false);
                Assert.That(prototype.TerritoryOverlayVisible, Is.False);
                prototype.SetTerritoryOverlay(true);
                Assert.That(prototype.TerritoryOverlayVisible, Is.True);
                Assert.That(prototype.StrategicRepresentedUnits, Is.EqualTo(prototype.ActiveUnitCount));
                Assert.That(prototype.StrategicMarkerCount, Is.GreaterThan(0));
                Assert.That(prototype.RenderedEntityCount, Is.Zero);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(prototype.SimulationTick, Is.GreaterThan(tick));
                prototype.SetPaused(true);
                tick = prototype.SimulationTick;
                yield return new WaitForSecondsRealtime(.1f);
                Assert.That(prototype.SimulationTick, Is.EqualTo(tick));
                prototype.SetPaused(false);
                prototype.SetStrategicView(false);
                Assert.That(prototype.IsStrategicView, Is.False);
                Assert.That(prototype.TerritoryOverlayVisible, Is.False);
                prototype.SetTerritoryOverlay(true);
                Assert.That(prototype.TerritoryOverlayVisible, Is.True);
                prototype.SetTerritoryOverlay(false);
                Assert.That(camera.transform.position, Is.EqualTo(position));
                Assert.That(camera.orthographicSize, Is.EqualTo(zoom));
                Assert.That(prototype.RenderedEntityCount, Is.InRange(experimental ? 1 : 0, experimental ? prototype.ActiveUnitCount : 0));
                prototype.SetStrategicView(true);
                Assert.That(prototype.StrategicRepresentedUnits, Is.EqualTo(prototype.ActiveUnitCount));
            }
            finally
            {
                Object.Destroy(root);
                Application.targetFrameRate = previousFrameRate;
            }
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        /// <summary>Drive the real scene component and ensure its initialization survives several frames.</summary>
        private static IEnumerator RunPrototype(bool experimental)
        {
            var expectedMap = ExpectPlayableMapDiagnostics();
            var root = new GameObject("AOC smoke test");
            int previousFrameRate = Application.targetFrameRate;
            try
            {
                var prototype = root.AddComponent<PrototypeView>();
                prototype.ConfigureExperimental(experimental);
                yield return null;
                yield return null;
                yield return null;
                AssertGeneratedMap(prototype, expectedMap);
                Assert.That(prototype.ActiveUnitCount, Is.EqualTo(18));
                var camera = root.GetComponentInChildren<Camera>();
                Assert.That(camera, Is.Not.Null);
                Assert.That(camera.orthographic, Is.True);
                Assert.That(Quaternion.Angle(camera.transform.rotation, Quaternion.Euler(ClassicCameraRig.Pitch, ClassicCameraRig.Yaw, 0)), Is.LessThan(.01f));
                Assert.That(prototype.RenderedEntityCount, Is.InRange(experimental ? 1 : 0, experimental ? 18 : 0));
            }
            finally
            {
                Object.Destroy(root);
                Application.targetFrameRate = previousFrameRate;
            }
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }
    }
}
