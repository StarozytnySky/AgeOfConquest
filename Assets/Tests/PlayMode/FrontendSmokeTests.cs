using System;
using System.IO;
using System.Collections;
using System.Linq;
using Aoc.Frontend;
using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Aoc.Tests
{
    /// <summary>Exercise the generated frontend and actual additive scene lifecycle in Play Mode.</summary>
    public sealed class FrontendSmokeTests
    {
        private Scene originalScene;
        private int originalFrameRate, originalQuality, originalVsync;
        private float originalVolume;
        private string originalSettingsPath, testSettingsDirectory;
        private GamePreferences originalPreferences;
        private GameShell shell;
        private bool ownsScenes;

        /// <summary>Load the real entry scene, created by Prepare Game Scenes before running tests.</summary>
        [UnitySetUp]
        public IEnumerator LoadFrontend()
        {
            originalScene = SceneManager.GetActiveScene();
            originalFrameRate = Application.targetFrameRate;
            originalQuality = QualitySettings.GetQualityLevel(); originalVsync = QualitySettings.vSyncCount;
            originalVolume = AudioListener.volume;
            originalPreferences = PreferenceRuntime.Current;
            originalSettingsPath = Environment.GetEnvironmentVariable("AOC_SETTINGS_PATH");
            Assert.That(SceneUtility.GetBuildIndexByScenePath(GameShell.FrontendScenePath), Is.GreaterThanOrEqualTo(0),
                "Run Age of Conquest > Prepare Game Scenes before Play Mode tests.");
            Assert.That(SceneManager.GetSceneByPath(GameShell.FrontendScenePath).isLoaded, Is.False,
                "Run the Play Mode suite from the test runner, not from an already running game.");
            Assert.That(SceneManager.GetSceneByPath(GameShell.MatchScenePath).isLoaded, Is.False);
            testSettingsDirectory = Path.Combine(Path.GetTempPath(), "aoc-frontend-" + Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable("AOC_SETTINGS_PATH", Path.Combine(testSettingsDirectory, "profiles.json"));
            ownsScenes = true;
            yield return SceneManager.LoadSceneAsync(GameShell.FrontendScenePath, LoadSceneMode.Additive);
            Scene frontend = SceneManager.GetSceneByPath(GameShell.FrontendScenePath);
            SceneManager.SetActiveScene(frontend);
            shell = frontend.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<GameShell>()).Single();
            yield return WaitForScreen(ShellScreen.MainMenu);
        }

        /// <summary>Always unload test-owned scenes and restore the original player-loop settings.</summary>
        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (!ownsScenes) yield break;
            if (originalScene.IsValid() && originalScene.isLoaded) SceneManager.SetActiveScene(originalScene);
            Scene match = SceneManager.GetSceneByPath(GameShell.MatchScenePath);
            if (match.IsValid() && match.isLoaded) yield return SceneManager.UnloadSceneAsync(match);
            Scene frontend = SceneManager.GetSceneByPath(GameShell.FrontendScenePath);
            if (frontend.IsValid() && frontend.isLoaded) yield return SceneManager.UnloadSceneAsync(frontend);
            PreferenceRuntime.Apply(originalPreferences, false, false);
            QualitySettings.SetQualityLevel(originalQuality, true);
            QualitySettings.vSyncCount = originalVsync;
            AudioListener.volume = originalVolume;
            Application.targetFrameRate = originalFrameRate;
            Environment.SetEnvironmentVariable("AOC_SETTINGS_PATH", originalSettingsPath);
            if (Directory.Exists(testSettingsDirectory)) Directory.Delete(testSettingsDirectory, true);
            ownsScenes = false;
            shell = null;
        }

        /// <summary>Menu artwork and music must be actual imported resources, not flattened interactive mockups.</summary>
        [UnityTest]
        public IEnumerator CinematicMenuResourcesAndMusicLifecycle()
        {
            var root = shell.GetComponent<UIDocument>().rootVisualElement;
            Assert.That(Resources.Load<Texture2D>("AocMenu/Landscape"), Is.Not.Null);
            Assert.That(Resources.Load<Texture2D>("AocMenu/Title"), Is.Not.Null);
            Assert.That(Resources.Load<Texture2D>("AocMenu/Button"), Is.Not.Null);
            Assert.That(Resources.Load<Texture2D>("AocMenu/Mist"), Is.Not.Null);
            Assert.That(Resources.Load<AudioClip>("AocMenu/MenuTheme"), Is.Not.Null);
            Assert.That(shell.MenuMusicAvailable, Is.True);
            var source = shell.GetComponentsInChildren<AudioSource>(true).Single(s => s.gameObject.name == "Main Menu Audio");
            Assert.That(source.loop, Is.True);
            Assert.That(source.clip.length, Is.InRange(47f, 49f));
            Assert.That(source.gameObject.activeSelf, Is.True);
            shell.ToggleMenuMusic();
            Assert.That(shell.Profiles.Active.preferences.muteMenuMusic, Is.True);
            Assert.That(source.isPlaying, Is.False);
            Assert.That(root.Q<Button>("main-menu-music").text, Is.EqualTo("Menu music: off"));
            shell.ToggleMenuMusic();
            Assert.That(shell.Profiles.Active.preferences.muteMenuMusic, Is.False);
            shell.OpenSkirmish();
            Assert.That(source.gameObject.activeSelf, Is.True);
            shell.StartSkirmish();
            Assert.That(source.gameObject.activeSelf, Is.False);
            yield return WaitForScreen(ShellScreen.Playing);
            Assert.That(source.gameObject.activeSelf, Is.False);
            yield return null;
            shell.Pause();
            shell.AskReturn();
            shell.Confirm();
            yield return WaitForScreen(ShellScreen.MainMenu);
            Assert.That(source.gameObject.activeSelf, Is.True);
            Assert.That(shell.Profiles.Active.statistics.abandoned, Is.EqualTo(1));
            Assert.That(shell.Profiles.Active.statistics.Matches, Is.EqualTo(1));
            Assert.That(root.Q<VisualElement>("main-menu-profile"), Is.Not.Null);
            Assert.That(shell.GetComponentsInChildren<AudioSource>(true).Count(s => s.gameObject.name == "Main Menu Audio"), Is.EqualTo(1));
        }

        /// <summary>The menu starts without a match, exposes real options, and can cancel exit.</summary>
        [UnityTest]
        public IEnumerator MenuBootAndNavigation()
        {
            Assert.That(shell.CurrentMatch, Is.Null);
            Assert.That(SceneManager.GetSceneByPath(GameShell.MatchScenePath).isLoaded, Is.False);
            var root = shell.GetComponent<UIDocument>().rootVisualElement;
            Assert.That(root.Q<VisualElement>("cinematic-menu-backdrop"), Is.Not.Null);
            Assert.That(root.Q<VisualElement>("main-menu-profile"), Is.Not.Null);
            Assert.That(root.Q<Button>("main-menu-play").text, Is.EqualTo("Single player"));
            Assert.That(root.Q<Button>("main-menu-play").enabledInHierarchy, Is.True);
            Assert.That(root.Q<Button>("main-menu-adventure").enabledInHierarchy, Is.False);
            Assert.That(root.Q<Button>("main-menu-multiplayer").enabledInHierarchy, Is.False);
            Assert.That(root.Q<Button>("main-menu-load").enabledInHierarchy, Is.False);
            Assert.That(root.Q<Button>("main-menu-editor").enabledInHierarchy, Is.False);
            shell.OpenControls();
            Assert.That(shell.Screen, Is.EqualTo(ShellScreen.Controls));
            shell.BackToMenu();
            shell.OpenCredits();
            Assert.That(shell.Screen, Is.EqualTo(ShellScreen.Credits));
            shell.BackToMenu();
            shell.AskQuit();
            Assert.That(shell.Screen, Is.EqualTo(ShellScreen.Confirm));
            shell.CancelConfirmation();
            Assert.That(shell.Screen, Is.EqualTo(ShellScreen.MainMenu));
            yield return null;
        }

        /// <summary>Custom map browsing never enables a generated substitute or loads a match.</summary>
        [UnityTest]
        public IEnumerator NativeMapSourceRemainsSeparateFromRandomBattle()
        {
            shell.OpenSkirmish();
            var root = shell.GetComponent<UIDocument>().rootVisualElement;
            var mode = root.Q<DropdownField>("map-source");
            Assert.That(mode, Is.Not.Null);
            mode.index = 1;
            yield return null;
            Assert.That(root.Q<VisualElement>("random-map-panel").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(root.Q<VisualElement>("custom-map-panel").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            var custom = root.Q<VisualElement>("custom-map-panel");
            var starts = custom.Query<Button>().ToList()
                .Where(b => b.text.StartsWith("Start", StringComparison.Ordinal)).ToList();
            Assert.That(starts.Count, Is.EqualTo(1), "Original maps must offer exactly one launch action, even when unavailable.");
            Assert.That(starts[0], Is.SameAs(custom.Q<Button>("native-map-start")));
            var mapPicker = custom.Q<DropdownField>("native-map-picker");
            if (mapPicker == null)
                Assert.That(starts[0].enabledInHierarchy, Is.False, "A missing catalog must not enable a match.");
            else
            {
                var policies = custom.Q<Foldout>("native-advanced-policies");
                Assert.That(policies, Is.Not.Null);
                Assert.That(policies.value, Is.False);
                Assert.That(starts[0].text, Does.StartWith("Start "));
                Assert.That(mapPicker.value, Does.StartWith(starts[0].text.Substring(6) + " ["));
                if (mapPicker.choices.Count > 1)
                {
                    mapPicker.index = (mapPicker.index + 1) % mapPicker.choices.Count;
                    Assert.That(custom.Query<Button>().ToList().Count(b => b.text.StartsWith("Start", StringComparison.Ordinal)), Is.EqualTo(1));
                    Assert.That(mapPicker.value, Does.StartWith(starts[0].text.Substring(6) + " ["));
                }
            }
            Assert.That(shell.Screen, Is.EqualTo(ShellScreen.Skirmish));
            Assert.That(shell.CurrentMatch, Is.Null);
            Assert.That(SceneManager.GetSceneByPath(GameShell.MatchScenePath).isLoaded, Is.False);
            mode.index = 0;
            yield return null;
            Assert.That(root.Q<VisualElement>("random-map-panel").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(root.Q<VisualElement>("custom-map-panel").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            shell.BackToMenu();
        }

        /// <summary>Preserve the chosen map source across menu navigation without starting a substitute match.</summary>
        [UnityTest]
        public IEnumerator NativeMapSourceSurvivesMenuNavigation()
        {
            shell.OpenSkirmish();
            var root=shell.GetComponent<UIDocument>().rootVisualElement;
            root.Q<DropdownField>("map-source").index=1;
            shell.BackToMenu();
            shell.OpenSkirmish();
            yield return null;
            Assert.That(root.Q<DropdownField>("map-source").index,Is.EqualTo(1));
            Assert.That(root.Q<VisualElement>("custom-map-panel").resolvedStyle.display,Is.EqualTo(DisplayStyle.Flex));
            Assert.That(root.Q<VisualElement>("random-map-panel").resolvedStyle.display,Is.EqualTo(DisplayStyle.None));
            Assert.That(shell.CurrentMatch,Is.Null);
            root.Q<DropdownField>("map-source").index=0;
            shell.BackToMenu();
        }

        /// <summary>All offline submenus retain the illustrated backdrop and their real content.</summary>
        [UnityTest]
        public IEnumerator ClassicSubmenusUseSharedTheme()
        {
            var root = shell.GetComponent<UIDocument>().rootVisualElement;
            System.Action[] open = { shell.OpenSkirmish, shell.OpenSettings, shell.OpenControls,
                shell.OpenCredits, shell.OpenProfiles };
            System.Action[] close = { shell.BackToMenu, shell.CloseSettings, shell.BackToMenu,
                shell.BackToMenu, shell.BackToMenu };
            for (int i = 0; i < open.Length; i++)
            {
                open[i]();
                yield return null;
                Assert.That(root.Q<VisualElement>("cinematic-menu-backdrop"), Is.Not.Null);
                var content = root.Q<VisualElement>("submenu-content");
                Assert.That(content, Is.Not.Null);
                Assert.That(content.Query<Button>().ToList().Any(b => b.enabledInHierarchy), Is.True);
                if (shell.Screen == ShellScreen.Profiles)
                    Assert.That(content.Q<ScrollView>("profile-list"), Is.Not.Null);
                if (shell.Screen == ShellScreen.Settings)
                    Assert.That(GamePreferences.SupportedResolution(1600, 1200), Is.True);
                Assert.That(shell.CurrentMatch, Is.Null);
                close[i]();
            }
        }

        /// <summary>Verify the frontend's explicit font and positive glyph metrics across screen rebuilds.</summary>
        [UnityTest]
        public IEnumerator MenuTypographySurvivesNavigation()
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Assert.That(font, Is.Not.Null, "Unity built-in runtime font must be available.");
            var root = shell.GetComponent<UIDocument>().rootVisualElement;
            yield return null;
            AssertMenuText(root, font);
            shell.OpenSettings();
            yield return null;
            AssertMenuText(root, font);
            shell.CloseSettings();
            yield return null;
            AssertMenuText(root, font);
            shell.OpenControls();
            yield return null;
            AssertMenuText(root, font);
            shell.BackToMenu();
        }

        /// <summary>Check real label and button styles and measure nonempty glyphs; this is not a GPU pixel test.</summary>
        private static void AssertMenuText(VisualElement root, Font font)
        {
            var button = root.Query<Button>().ToList().First(b => b.enabledInHierarchy && !string.IsNullOrEmpty(b.text));
            var label = root.Query<Label>().ToList().First(l => !string.IsNullOrEmpty(l.text));
            foreach (TextElement element in new TextElement[] { button, label })
            {
                Assert.That(element.resolvedStyle.unityFontDefinition.font, Is.SameAs(font));
                Assert.That(element.resolvedStyle.unityTextGenerator, Is.EqualTo(TextGeneratorType.Standard));
                var size = element.MeasureTextSize(element.text, 0, VisualElement.MeasureMode.Undefined,
                    0, VisualElement.MeasureMode.Undefined);
                Assert.That(size.x, Is.GreaterThan(0f));
                Assert.That(size.y, Is.GreaterThan(0f));
            }
        }

        /// <summary>Pause freezes authoritative ticks; resume keeps the same match; confirmed return unloads it.</summary>
        [UnityTest]
        public IEnumerator PauseResumeAndReturn()
        {
            yield return StartBattle();
            PrototypeView match = shell.CurrentMatch;
            Assert.That(match.ActiveUnitCount, Is.EqualTo(18));
            yield return new WaitForSecondsRealtime(.18f);
            float timeScale = Time.timeScale;
            shell.Pause();
            int tick = match.SimulationTick;
            Assert.That(match.IsPaused, Is.True);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(match.SimulationTick, Is.EqualTo(tick));
            Assert.That(Time.timeScale, Is.EqualTo(timeScale));
            shell.AskReturn();
            shell.CancelConfirmation();
            Assert.That(shell.Screen, Is.EqualTo(ShellScreen.Paused));
            Assert.That(match.IsPaused, Is.True);
            shell.Resume();
            yield return new WaitForSecondsRealtime(.18f);
            Assert.That(shell.CurrentMatch, Is.SameAs(match));
            Assert.That(match.SimulationTick, Is.GreaterThan(tick));
            shell.Pause();
            shell.AskReturn();
            shell.Confirm();
            yield return WaitForScreen(ShellScreen.MainMenu);
            Assert.That(shell.CurrentMatch, Is.Null);
            Assert.That(SceneManager.GetSceneByPath(GameShell.MatchScenePath).isLoaded, Is.False);
            Assert.That(match == null, Is.True, "The old prototype and its owned resources must be destroyed.");
        }

        /// <summary>Repeated start requests do not create duplicate scenes; restart creates a genuinely new match.</summary>
        [UnityTest]
        public IEnumerator RestartAndRepeatedStart()
        {
            yield return StartBattle();
            PrototypeView first = shell.CurrentMatch;
            Camera firstCamera = first.GetComponentInChildren<Camera>();
            Assert.That(firstCamera, Is.Not.Null);
            shell.Pause();
            shell.AskRestart();
            shell.Confirm();
            shell.Confirm();
            yield return WaitForScreen(ShellScreen.Playing);
            Assert.That(first == null, Is.True);
            Assert.That(firstCamera == null, Is.True);
            Assert.That(shell.CurrentMatch.GetComponentsInChildren<Camera>(true).Length, Is.EqualTo(1));
            Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(shell.CurrentMatch.gameObject.scene));
            Assert.That(shell.CurrentMatch.IsReady, Is.True);
            Assert.That(shell.CurrentMatch.ActiveUnitCount, Is.EqualTo(18));
            Assert.That(Enumerable.Range(0, SceneManager.sceneCount).Count(i => SceneManager.GetSceneAt(i).path == GameShell.MatchScenePath), Is.EqualTo(1));
            shell.Pause();
            shell.AskReturn();
            shell.Confirm();
            yield return WaitForScreen(ShellScreen.MainMenu);
            yield return StartBattle();
            Assert.That(shell.CurrentMatch.ActiveUnitCount, Is.EqualTo(18));
        }

        /// <summary>Apply scenario options before initialization and keep the seed, size, map family and forest density through restart.</summary>
        [UnityTest]
        public IEnumerator SeedAndWorldSizeSurviveRestart()
        {
            shell.OpenSkirmish();
            // A twelve-site island world now needs room for complete fortification pads.
            shell.SetScenarioOptions(-12345, 4, MapFamily.SmallIslands, ForestDensity.Dense, SettlementDensity.Dense, 12, fogOfWar: false,
                season: WorldSeason.Autumn, weather: WeatherMode.Rain, dayNightCycle: true);
            shell.StartSkirmish();
            yield return WaitForScreen(ShellScreen.Playing);
            Assert.That(shell.CurrentMatch.Environment.Season, Is.EqualTo(WorldSeason.Autumn));
            Assert.That(shell.CurrentMatch.Environment.Mode, Is.EqualTo(WeatherMode.Rain));
            Assert.That(shell.CurrentMatch.Environment.DayNightCycle, Is.True);
            var terrain = shell.CurrentMatch.Terrain;
            Assert.That(terrain, Is.Not.Null);
            Assert.That(shell.CurrentMatch.RequestedMapSeed, Is.EqualTo(-12345));
            Assert.That(shell.CurrentMatch.MapValidation.IsPlayable, Is.True);
            Assert.That(shell.CurrentMatch.EffectiveMapSeed, Is.EqualTo(terrain.Seed));
            Assert.That(shell.CurrentMatch.MapGenerationAttempts, Is.InRange(1, WorldMapGeneration.DefaultAttempts));
            string fingerprint = shell.CurrentMatch.MapValidation.Fingerprint;
            int effectiveSeed = terrain.Seed, attempts = shell.CurrentMatch.MapGenerationAttempts;
            Assert.That(shell.CurrentMatch.FogEnabled, Is.False);
            Assert.That(terrain.Family, Is.EqualTo(MapFamily.SmallIslands));
            Assert.That(shell.CurrentMatch.ActiveUnitCount, Is.EqualTo(18));
            Assert.That(terrain.World.HalfWidth, Is.EqualTo(192000));
            int height = terrain.VertexHeight(4, 4);
            int wet = terrain.Hydrology.WaterCellCount;
            int regions = terrain.Hydrology.RegionCount;
            int plants = shell.CurrentMatch.Vegetation.PlantCount;
            var roads = shell.CurrentMatch.Roads;
            Assert.That(roads.HasRoadLayer, Is.False);
            Assert.That(roads.LinkCount, Is.Zero);
            Assert.That(roads.RoadCellCount, Is.Zero);
            Assert.That(terrain.Settlements.RequestedCount, Is.EqualTo(12));
            Assert.That(terrain.Settlements.Density, Is.EqualTo(SettlementDensity.Dense));
            int activeSites = shell.CurrentMatch.ActiveSettlementCount;
            Assert.That(activeSites, Is.GreaterThanOrEqualTo(terrain.Settlements.Count));
            Assert.That(shell.CurrentMatch.Vegetation.Density, Is.EqualTo(ForestDensity.Dense));
            shell.Pause(); shell.AskRestart(); shell.Confirm();
            yield return WaitForScreen(ShellScreen.Playing);
            Assert.That(shell.CurrentMatch.Environment.Season, Is.EqualTo(WorldSeason.Autumn));
            Assert.That(shell.CurrentMatch.Environment.Mode, Is.EqualTo(WeatherMode.Rain));
            Assert.That(shell.CurrentMatch.Environment.DayNightCycle, Is.True);
            Assert.That(shell.CurrentMatch.RequestedMapSeed, Is.EqualTo(-12345));
            Assert.That(shell.CurrentMatch.Terrain.Seed, Is.EqualTo(effectiveSeed));
            Assert.That(shell.CurrentMatch.MapValidation.IsPlayable, Is.True);
            Assert.That(shell.CurrentMatch.MapValidation.Fingerprint, Is.EqualTo(fingerprint));
            Assert.That(shell.CurrentMatch.MapGenerationAttempts, Is.EqualTo(attempts));
            Assert.That(shell.CurrentMatch.FogEnabled, Is.False);
            Assert.That(shell.CurrentMatch.Terrain.Family, Is.EqualTo(MapFamily.SmallIslands));
            Assert.That(shell.CurrentMatch.Terrain.World.HalfWidth, Is.EqualTo(192000));
            Assert.That(shell.CurrentMatch.Terrain.VertexHeight(4, 4), Is.EqualTo(height));
            Assert.That(shell.CurrentMatch.Terrain.Hydrology.WaterCellCount, Is.EqualTo(wet));
            Assert.That(shell.CurrentMatch.Terrain.Hydrology.RegionCount, Is.EqualTo(regions));
            Assert.That(shell.CurrentMatch.Vegetation.Density, Is.EqualTo(ForestDensity.Dense));
            Assert.That(shell.CurrentMatch.Vegetation.PlantCount, Is.EqualTo(plants));
            Assert.That(shell.CurrentMatch.Roads.RoadCellCount, Is.EqualTo(roads.RoadCellCount));
            for (int z = 0; z < roads.Rows; z++) for (int x = 0; x < roads.Columns; x++)
                Assert.That(shell.CurrentMatch.Roads.At(x, z), Is.EqualTo(roads.At(x, z)));
            var restarted = shell.CurrentMatch.Terrain.Settlements;
            Assert.That(restarted.RequestedCount, Is.EqualTo(12));
            Assert.That(restarted.Density, Is.EqualTo(SettlementDensity.Dense));
            Assert.That(restarted.Count, Is.EqualTo(terrain.Settlements.Count));
            Assert.That(shell.CurrentMatch.ActiveSettlementCount, Is.EqualTo(activeSites));
            for (int i = 0; i < restarted.Count; i++) Assert.That(restarted.At(i).Position, Is.EqualTo(terrain.SettlementPosition(i)));
        }

        /// <summary>Save and cancel from the main menu, then verify localization and persisted values.</summary>
        [UnityTest]
        public IEnumerator SettingsApplyAndCancel()
        {
            shell.OpenSettings();
            Assert.That(shell.Screen, Is.EqualTo(ShellScreen.Settings));
            var draft = shell.Preferences; draft.language = "pl"; draft.masterVolume = .35f; draft.frameLimit = 30; draft.vsync = false; draft.reduceEnvironmentEffects = true; draft.brightEnvironment = true;
            Assert.That(shell.SaveSettings(draft), Is.Null);
            Assert.That(shell.Screen, Is.EqualTo(ShellScreen.MainMenu));
            Assert.That(AudioListener.volume, Is.EqualTo(.35f).Within(.001f));
            Assert.That(Application.targetFrameRate, Is.EqualTo(30));
            var root = shell.GetComponent<UIDocument>().rootVisualElement;
            Assert.That(root.Q<Button>("main-menu-play").text, Is.EqualTo("Gra jednoosobowa"));
            Assert.That(root.Q<Button>("main-menu-play").enabledInHierarchy, Is.True);
            shell.OpenSettings();
            var unsaved = shell.Preferences; unsaved.masterVolume = 0;
            shell.CloseSettings();
            Assert.That(shell.Preferences.masterVolume, Is.EqualTo(.35f).Within(.001f));
            var persisted = new LocalProfiles(LocalProfiles.DefaultPath()).Active.preferences;
            Assert.That(persisted.language, Is.EqualTo("pl"));
            Assert.That(persisted.reduceEnvironmentEffects, Is.True);
            Assert.That(persisted.brightEnvironment, Is.True);
            yield return null;
        }

        /// <summary>Changing settings during a paused match preserves the instance and freezes authoritative ticks.</summary>
        [UnityTest]
        public IEnumerator PauseSettingsDoNotResumeOrReplaceMatch()
        {
            yield return StartBattle();
            shell.Pause();
            var match = shell.CurrentMatch; int tick = match.SimulationTick;
            shell.OpenProfiles(); Assert.That(shell.Screen, Is.EqualTo(ShellScreen.Paused));
            shell.OpenSettings(); Assert.That(shell.Screen, Is.EqualTo(ShellScreen.Settings));
            Assert.That(shell.GetComponent<UIDocument>().rootVisualElement.Q<VisualElement>("cinematic-menu-backdrop"), Is.Null,
                "In-game settings must not replace the paused battlefield with menu art.");
            var draft = shell.Preferences; draft.panSpeed = 2; draft.frameLimit = 30;
            Assert.That(shell.SaveSettings(draft), Is.Null);
            Assert.That(shell.Screen, Is.EqualTo(ShellScreen.Paused));
            Assert.That(shell.CurrentMatch, Is.SameAs(match));
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(match.SimulationTick, Is.EqualTo(tick));
            shell.Resume();
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(match.SimulationTick, Is.GreaterThan(tick));
            Assert.That(Application.targetFrameRate, Is.EqualTo(30));
        }

        /// <summary>Profile switching updates language and preferences only from the main menu.</summary>
        [UnityTest]
        public IEnumerator SwitchLocalProfiles()
        {
            string first = shell.Profiles.Active.id;
            shell.OpenSettings(); var draft = shell.Preferences; draft.language = "pl";
            Assert.That(shell.SaveSettings(draft), Is.Null);
            shell.OpenProfiles(); Assert.That(shell.Screen, Is.EqualTo(ShellScreen.Profiles));
            Assert.That(shell.ChangeProfile("create", "Second"), Is.Null);
            Assert.That(shell.Preferences.language, Is.EqualTo("en"));
            Assert.That(shell.ChangeProfile("select", first), Is.Null);
            Assert.That(shell.Preferences.language, Is.EqualTo("pl"));
            shell.BackToMenu(); Assert.That(shell.Screen, Is.EqualTo(ShellScreen.MainMenu));
            Assert.That(shell.GetComponent<UIDocument>().rootVisualElement.Query<Button>().ToList().Any(b => b.text == "Profile graczy"), Is.True);
            yield return null;
        }

        /// <summary>Drive the real start transition and assert that repeated commands are ignored while loading.</summary>
        private IEnumerator StartBattle()
        {
            shell.OpenSkirmish();
            Assert.That(shell.Screen, Is.EqualTo(ShellScreen.Skirmish));
            shell.StartSkirmish();
            shell.StartSkirmish();
            Assert.That(shell.Screen, Is.EqualTo(ShellScreen.Loading));
            yield return WaitForScreen(ShellScreen.Playing);
            Assert.That(shell.CurrentMatch, Is.Not.Null);
            Assert.That(shell.CurrentMatch.IsReady, Is.True);
            Assert.That(shell.CurrentMatch.IsPaused, Is.False);
            Assert.That(shell.GetComponent<UIDocument>().rootVisualElement.style.display.value, Is.EqualTo(DisplayStyle.None));
        }

        /// <summary>Use an unscaled, bounded wait so broken scene transitions fail instead of hanging the suite.</summary>
        private IEnumerator WaitForScreen(ShellScreen target)
        {
            float deadline = Time.realtimeSinceStartup + 30f;
            while (shell.Screen != target && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(shell.Screen, Is.EqualTo(target));
        }
    }
}
