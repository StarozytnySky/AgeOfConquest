using System;
using System.Collections;
using Aoc.Prototype;
using Aoc.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Aoc.Frontend
{
    /// <summary>Visible application states; gameplay remains independent of the screen controller.</summary>
    public enum ShellScreen { Boot, MainMenu, Skirmish, Controls, Credits, Loading, Playing, Paused, Confirm, Error, Settings, Profiles }

    /// <summary>Owns the menu and the lifetime of a single offline match. The frontend scene stays loaded.</summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(UIDocument))]
    public sealed class GameShell : MonoBehaviour
    {
        public const string FrontendScenePath = "Assets/Scenes/Frontend.unity";
        public const string MatchScenePath = "Assets/Scenes/Prototype.unity";
        [SerializeField] private StyleSheet stylesheet;
        [SerializeField] private Camera menuCamera;
        private ShellView screens;
        private Scene ownedMatch;
        private PrototypeView match;
        private ShellScreen confirmOrigin;
        private PendingAction pendingAction;
        private string notice = "";
        private bool quitting;
        private bool waitingForMatch;
        private string matchLoadError;
        private ShellScreen settingsOrigin;
        private LocalProfiles profiles;
        private GameObject menuAudioObject;
        private AudioSource menuMusic;
        private AudioListener menuListener;
        private bool menuAudioAttempted;
        private float menuMusicTarget;
        private string matchProfileId;
        private bool matchRecorded;
        public bool MenuMusicAvailable => menuMusic != null && menuMusic.clip != null;
        public LocalProfiles Profiles => profiles;
        public GamePreferences Preferences => profiles.Active.preferences;
        private enum PendingAction { None, Return, Restart, Quit }

        private NativeMatchPlan nativePlan;
        private string nativeMapId;
        private bool nativePreviewFog;
        public ShellScreen Screen { get; private set; } = ShellScreen.Boot;
        public PrototypeView CurrentMatch => match;
        public ClassicMatchOptions ScenarioPlayers { get; private set; } = new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }, generateTeutonCamps:true);
        public int ScenarioSeed { get; private set; } = 1729;
        public int ScenarioScale { get; private set; } = 1;
        public MapFamily ScenarioFamily { get; private set; } = MapFamily.Continent;
        public ForestDensity ScenarioForestDensity { get; private set; } = ForestDensity.Normal;
        public SettlementDensity ScenarioSettlementDensity { get; private set; } = SettlementDensity.Normal;
        public bool ScenarioClassicTowns { get; private set; }
        public int ScenarioSettlementCount { get; private set; }
        public int ScenarioStartingPopulation { get; private set; } = ClassicEconomy.DefaultPopulation;
        public bool ScenarioFog { get; private set; } = true;
        public WorldSeason ScenarioSeason { get; private set; } = WorldSeason.Summer;
        public WeatherMode ScenarioWeather { get; private set; } = WeatherMode.Clear;
        public bool ScenarioDayNightCycle { get; private set; }

        /// <summary>Store offline scenario options; restart reuses the same seed, size, family, vegetation and settlement settings.</summary>
        public void SetScenarioOptions(int seed, int scale, MapFamily family = MapFamily.Continent, ForestDensity density = ForestDensity.Normal,
            SettlementDensity settlements = SettlementDensity.Normal, int settlementCount = 0, bool fogOfWar = true, WorldSeason season = WorldSeason.Summer,
            WeatherMode weather = WeatherMode.Clear, bool dayNightCycle = false, int startingPopulation = ClassicEconomy.DefaultPopulation, ClassicMatchOptions players = null, bool classicTowns = false)
        {
            if (Screen != ShellScreen.Skirmish) return;
            var world = Aoc.Simulation.WorldLayout.ForSkirmishScale(scale);
            WorldSettlements.TargetCount(world, settlements, settlementCount);
            if (!Enum.IsDefined(typeof(MapFamily), family)) throw new ArgumentOutOfRangeException(nameof(family));
            if (!Enum.IsDefined(typeof(ForestDensity), density)) throw new ArgumentOutOfRangeException(nameof(density));
            _ = ClassicEconomy.Create(true, startingPopulation);
            _ = new WorldEnvironment(seed, season, weather, dayNightCycle);
            ScenarioStartingPopulation = startingPopulation;
            if (players?.ExtendedRoster==true) throw new ArgumentException("Extended roster is not enabled in the Classic frontend.",nameof(players));
            if (players != null) ScenarioPlayers = players;
            ScenarioSeason = season; ScenarioWeather = weather; ScenarioDayNightCycle = dayNightCycle;
            ScenarioSeed = seed; ScenarioScale = scale; ScenarioFamily = family; ScenarioForestDensity = density;
            ScenarioSettlementDensity = settlements; ScenarioSettlementCount = settlementCount; ScenarioClassicTowns = classicTowns; ScenarioFog = fogOfWar;
        }

        /// <summary>Assign serialized scene dependencies during editor setup.</summary>
        public void Configure(StyleSheet style, Camera camera)
        {
            stylesheet = style;
            menuCamera = camera;
        }

        /// <summary>Confirm that the generated scene retains the required UI and camera dependencies.</summary>
        public bool IsConfigured => stylesheet != null && menuCamera != null &&
            GetComponent<UIDocument>() != null && GetComponent<UIDocument>().enabled && GetComponent<UIDocument>().panelSettings != null;

        /// <summary>Subscribe before the additive match can activate; pause it before its first Update.</summary>
        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (profiles != null) RefreshMenuAudio();
        }

        /// <summary>Release the scene event subscription when the frontend is removed.</summary>
        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            screens?.ReleaseNativeMapPreview();
            StopMenuAudio();

        }

        /// <summary>Prepare the actual runtime panel and display the boot screen before entering the menu.</summary>
        private IEnumerator Start()
        {
            if (!IsConfigured) throw new InvalidOperationException("Frontend scene is not configured. Run Age of Conquest > Prepare Game Scenes.");
            profiles = new LocalProfiles(LocalProfiles.DefaultPath());
            profiles.EnsurePersisted();
            PreferenceRuntime.Apply(profiles.Active.preferences, true, true);
            notice = profiles.Warning ?? "";
            screens = new ShellView(GetComponent<UIDocument>().rootVisualElement, stylesheet, this);
            ChangeScreen(ShellScreen.Boot);
            yield return null;
            if (SceneUtility.GetBuildIndexByScenePath(MatchScenePath) < 0)
                notice = "The prototype scene is missing from the build. Prepare the game scenes and rebuild.";
            ChangeScreen(ShellScreen.MainMenu);
        }

        /// <summary>Handle Escape before the prototype accepts orders for this frame.</summary>
        private void Update()
        {
            if (screens == null) return;
            if (menuMusic != null && menuMusic.isActiveAndEnabled && menuMusic.isPlaying)
                menuMusic.volume = Mathf.MoveTowards(menuMusic.volume, menuMusicTarget, Time.unscaledDeltaTime * .6f);
            if (match != null && match.IsReady && match.CurrentResult != MatchResult.Running)
                RecordMatchOnce(match.CurrentResult, match.SimulationTick);
            if (Keyboard.current == null) return;
            if (Screen == ShellScreen.Playing && Keyboard.current.f5Key.wasPressedThisFrame &&
                (match == null || !match.UsesClassicGameplay || Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed))
            {
                Pause();
                AskRestart();
                return;
            }
            if (!Keyboard.current.escapeKey.wasPressedThisFrame) return;
            switch (Screen)
            {
                case ShellScreen.Playing: if (match == null || !match.TryCancelHudTarget()) Pause(); break;
                case ShellScreen.Paused: Resume(); break;
                case ShellScreen.Confirm: CancelConfirmation(); break;
                case ShellScreen.Settings: CloseSettings(); break;
                case ShellScreen.Profiles: BackToMenu(); break;
                case ShellScreen.Skirmish:
                case ShellScreen.Controls:
                case ShellScreen.Credits: BackToMenu(); break;
            }
        }

        /// <summary>Menu music belongs to the frontend only, never to an active or loading battlefield.</summary>
        private bool MenuAudioAllowed => isActiveAndEnabled && !quitting && match == null &&
            !ownedMatch.isLoaded && Screen != ShellScreen.Playing && Screen != ShellScreen.Paused &&
            Screen != ShellScreen.Loading && Screen != ShellScreen.Error && Screen != ShellScreen.Boot &&
            !(Screen == ShellScreen.Confirm && confirmOrigin == ShellScreen.Paused);

        /// <summary>Build a single owned audio source and keep the listener inactive during match scene creation.</summary>
        private void RefreshMenuAudio()
        {
            if (profiles == null || !MenuAudioAllowed) { StopMenuAudio(); return; }
            if (!menuAudioAttempted)
            {
                menuAudioAttempted = true;
                var clip = Resources.Load<AudioClip>("AocMenu/MenuTheme");
                if (clip == null) return;
                menuAudioObject = new GameObject("Main Menu Audio");
                menuAudioObject.SetActive(false);
                menuAudioObject.transform.SetParent(transform, false);
                menuListener = menuAudioObject.AddComponent<AudioListener>();
                menuListener.enabled = false;
                menuMusic = menuAudioObject.AddComponent<AudioSource>();
                menuMusic.playOnAwake = false;
                menuMusic.loop = true;
                menuMusic.spatialBlend = 0;
                menuMusic.volume = 0;
                menuMusic.clip = clip;
            }
            if (menuMusic == null) return;
            if (!menuAudioObject.activeSelf)
            {
                // In developer/test scenes an existing listener may already own the output.
                bool listenerPresent = false;
                foreach (var listener in UnityEngine.Object.FindObjectsByType<AudioListener>(
                    FindObjectsInactive.Exclude))
                    if (listener != menuListener && listener.isActiveAndEnabled) { listenerPresent = true; break; }
                menuListener.enabled = !listenerPresent;
                menuAudioObject.SetActive(true);
            }
            GamePreferences settings = profiles.Active.preferences;
            menuMusicTarget = .52f * Mathf.Clamp01(settings.menuMusicVolumePercent / 100f);
            if (settings.muted || settings.muteMenuMusic)
            {
                menuMusic.Stop();
                menuMusic.volume = 0;
            }
            else if (!menuMusic.isPlaying)
            {
                menuMusic.volume = 0;
                menuMusic.Play();
            }
        }

        /// <summary>Stop immediately and exclude the owned listener before a match creates its audio pack.</summary>
        private void StopMenuAudio()
        {
            if (menuMusic != null) { menuMusic.Stop(); menuMusic.volume = 0; }
            if (menuAudioObject != null) menuAudioObject.SetActive(false);
        }

        /// <summary>Persist the quick music control per profile without reopening an options draft.</summary>
        public void ToggleMenuMusic()
        {
            if (Screen != ShellScreen.MainMenu || !MenuMusicAvailable) return;
            try
            {
                GamePreferences draft = profiles.Active.preferences;
                draft.muteMenuMusic = !draft.muteMenuMusic;
                profiles.SavePreferences(draft);
                PreferenceRuntime.Apply(profiles.Active.preferences, false, false);
                notice = "";
            }
            catch (Exception ex) { notice = "Unable to save settings. " + ex.Message; Debug.LogWarning(notice); }
            ChangeScreen(ShellScreen.MainMenu);
        }

        /// <summary>Commit each started match once; storage failures never stop gameplay.</summary>
        private void RecordMatchOnce(MatchResult result, int ticks)
        {
            if (matchRecorded || string.IsNullOrEmpty(matchProfileId)) return;
            matchRecorded = true;
            try { profiles.RecordMatch(matchProfileId, result, ticks); }
            catch (Exception ex) { Debug.LogWarning("Unable to record match statistics. " + ex.Message); }
        }

        /// <summary>Record an outstanding started match on an orderly application shutdown.</summary>
        private void OnApplicationQuit()
        {
            if (match != null && match.IsReady) RecordMatchOnce(match.CurrentResult, match.SimulationTick);
            StopMenuAudio();
        }

        /// <summary>Destroy owned runtime audio even if only this component is removed.</summary>
        private void OnDestroy()
        {
            StopMenuAudio();
            if (menuAudioObject != null) Destroy(menuAudioObject);
        }

        /// <summary>Open the available offline skirmish configuration.</summary>
        public void OpenSkirmish()
        {
            if (Screen != ShellScreen.MainMenu) return;
            ChangeScreen(ShellScreen.Skirmish);
        }

        /// <summary>Display the existing prototype controls.</summary>
        public void OpenControls()
        {
            if (Screen == ShellScreen.MainMenu) ChangeScreen(ShellScreen.Controls);
        }

        /// <summary>Display development credits and version information.</summary>
        public void OpenCredits()
        {
            if (Screen == ShellScreen.MainMenu) ChangeScreen(ShellScreen.Credits);
        }

        /// <summary>Return from a non-gameplay submenu without loading a scene.</summary>
        public void BackToMenu()
        {
            if (Screen == ShellScreen.Skirmish || Screen == ShellScreen.Controls || Screen == ShellScreen.Credits || Screen == ShellScreen.Profiles)
                ChangeScreen(ShellScreen.MainMenu);
        }

        /// <summary>Open an isolated settings draft from the main menu or the paused match.</summary>
        public void OpenSettings()
        {
            if (Screen != ShellScreen.MainMenu && Screen != ShellScreen.Paused) return;
            settingsOrigin = Screen;
            notice = "";
            ChangeScreen(ShellScreen.Settings);
        }

        /// <summary>Discard unsaved preferences and restore the originating menu; never resume a paused match.</summary>
        public void CloseSettings()
        {
            if (Screen != ShellScreen.Settings) return;
            notice = "";
            ChangeScreen(settingsOrigin);
        }

        /// <summary>Persist a validated draft before applying it to the game, returning a recoverable error if needed.</summary>
        public string SaveSettings(GamePreferences draft)
        {
            if (Screen != ShellScreen.Settings) return "Settings are not open.";
            if (draft == null) return "No settings draft.";
            try
            {
                GamePreferences previous = profiles.Active.preferences;
                bool displayChanged = previous.width != draft.width || previous.height != draft.height || previous.displayMode != draft.displayMode;
                profiles.SavePreferences(draft);
                PreferenceRuntime.Apply(profiles.Active.preferences, displayChanged, false);
                if (match != null) match.ApplyPreferences(profiles.Active.preferences);
                CloseSettings();
                return null;
            }
            catch (Exception ex) { Debug.LogWarning(ex.Message); return "Unable to save settings. " + ex.Message; }
        }

        /// <summary>Local identities are managed only outside a running match.</summary>
        public void OpenProfiles()
        {
            if (Screen != ShellScreen.MainMenu) return;
            notice = profiles.Warning ?? "";
            ChangeScreen(ShellScreen.Profiles);
        }

        /// <summary>Execute a single profile operation, then refresh the view using the selected language.</summary>
        public string ChangeProfile(string operation, string value = null)
        {
            if (Screen != ShellScreen.Profiles) return "Profiles are not open.";
            try
            {
                switch (operation)
                {
                    case "create": profiles.Create(value); break;
                    case "rename": profiles.Rename(value); break;
                    case "select": profiles.Select(value); break;
                    case "delete": profiles.DeleteActive(); break;
                    default: return "Unknown profile operation.";
                }
                if (operation != "rename") PreferenceRuntime.Apply(profiles.Active.preferences, true, false);
                notice = "";
                ChangeScreen(ShellScreen.Profiles);
                return null;
            }
            catch (Exception ex) { Debug.LogWarning(ex.Message); return ex.Message; }
        }

        /// <summary>Start the real prototype; repeated requests while loading are ignored.</summary>
        public void StartSkirmish()
        {
            if (Screen != ShellScreen.Skirmish) return;
            nativePlan=null;
            nativeMapId=null;
            nativePreviewFog=false;
            notice = "";
            ChangeScreen(ShellScreen.Loading, "Preparing battlefield...");
            StartCoroutine(LoadMatch());
        }

        /// <summary>Start an explicitly limited authored development preview.</summary>
        internal void StartNativeDevelopment(NativeMatchPlan plan, string mapId, bool fogOfWar=false)
        {
            if (Screen!=ShellScreen.Skirmish || plan==null) return;
            nativePlan=plan; nativeMapId=mapId; nativePreviewFog=fogOfWar; notice="";
            ChangeScreen(ShellScreen.Loading,"Loading original map...");
            StartCoroutine(LoadMatch());
        }

        /// <summary>Stop simulation ticks and gameplay input without changing Unity's global time scale.</summary>
        public void Pause()
        {
            if (Screen != ShellScreen.Playing || match == null) return;
            match.SetPaused(true);
            ChangeScreen(ShellScreen.Paused);
        }

        /// <summary>Resume the same match; the prototype suppresses the UI click and stale drag input.</summary>
        public void Resume()
        {
            if (Screen != ShellScreen.Paused || match == null) return;
            match.SetPaused(false);
            notice = "";
            ChangeScreen(ShellScreen.Playing);
        }

        /// <summary>Ask for confirmation before discarding the current match.</summary>
        public void AskReturn() => Ask(PendingAction.Return);

        /// <summary>Ask for confirmation before replacing the current match.</summary>
        public void AskRestart() => Ask(PendingAction.Restart);

        /// <summary>Ask for confirmation before exiting the application.</summary>
        public void AskQuit() => Ask(PendingAction.Quit);

        /// <summary>Restore the exact menu that opened the confirmation.</summary>
        public void CancelConfirmation()
        {
            if (Screen != ShellScreen.Confirm) return;
            pendingAction = PendingAction.None;
            ChangeScreen(confirmOrigin);
        }

        /// <summary>Perform only the pending, explicitly confirmed action.</summary>
        public void Confirm()
        {
            if (Screen != ShellScreen.Confirm || pendingAction == PendingAction.None) return;
            PendingAction action = pendingAction;
            pendingAction = PendingAction.None;
            if (action == PendingAction.Quit)
            {
                if (match != null && match.IsReady) RecordMatchOnce(match.CurrentResult, match.SimulationTick);
                quitting = true;
                ChangeScreen(ShellScreen.Loading, "Exiting Age of Conquest...");
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
                return;
            }
            ChangeScreen(ShellScreen.Loading, action == PendingAction.Restart ? "Restarting battle..." : "Returning to main menu...");
            StartCoroutine(UnloadMatch(action == PendingAction.Restart));
        }

        /// <summary>Open a modal confirmation only from an appropriate stable screen.</summary>
        private void Ask(PendingAction action)
        {
            if (Screen != ShellScreen.Paused && !(action == PendingAction.Quit && Screen == ShellScreen.MainMenu)) return;
            confirmOrigin = Screen;
            pendingAction = action;
            ChangeScreen(ShellScreen.Confirm);
        }

        /// <summary>Expose confirmation text without passing an executable action to the view.</summary>
        internal string ConfirmationText => pendingAction == PendingAction.Return ? "Return to the main menu?" :
            pendingAction == PendingAction.Restart ? "Restart this battle?" : "Exit Age of Conquest?";
        internal string ConfirmationDetail => confirmOrigin == ShellScreen.Paused
            ? "The current battle is not saved. All progress in it will be lost." : "The application will close.";

        /// <summary>Set the state before rendering it so callbacks cannot schedule overlapping transitions.</summary>
        private void ChangeScreen(ShellScreen screen, string loadingMessage = "")
        {
            Screen = screen;
            RefreshMenuAudio();
            screens?.Show(screen, notice, loadingMessage);
        }

        /// <summary>Capture the newly loaded scene and pause its sole prototype before it begins processing input.</summary>
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!waitingForMatch || Screen != ShellScreen.Loading || scene.path != MatchScenePath || mode != LoadSceneMode.Additive || ownedMatch.IsValid()) return;
            waitingForMatch = false;
            ownedMatch = scene;
            try
            {
                int count = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (PrototypeView candidate in root.GetComponentsInChildren<PrototypeView>(true))
                    {
                        candidate.SetPaused(true);
                        match = candidate;
                        count++;
                    }
                if (count != 1 || match == null || !match.isActiveAndEnabled)
                    throw new InvalidOperationException("The battlefield must contain exactly one active prototype.");
                if (nativePlan!=null)
                {
                    match.ConfigureNativePlan(nativePlan, nativeMapId);
                    match.ConfigureFog(nativePreviewFog);
                    match.ConfigureEnvironment(nativePlan.Season,WeatherMode.Clear,false);
                }
                else
                {
                    match.ConfigureWorldScale(ScenarioScale);
                    match.ConfigureTerrain(ScenarioSeed, family: ScenarioFamily, density: ScenarioForestDensity, settlements: ScenarioSettlementDensity, settlementCount: ScenarioSettlementCount, classicTowns: ScenarioClassicTowns);
                    match.ConfigureFog(ScenarioFog);
                    match.ConfigureStartingPopulation(ScenarioStartingPopulation);
                    match.ConfigurePlayers(ScenarioPlayers);
                    match.ConfigureEnvironment(ScenarioSeason, ScenarioWeather, ScenarioDayNightCycle);
                }
                match.AttachFrontend(Pause);
                match.ApplyPreferences(profiles.Active.preferences);
                if (!SceneManager.SetActiveScene(scene))
                    throw new InvalidOperationException("Unable to activate the battlefield scene.");
            }
            catch (Exception exception)
            {
                matchLoadError = exception.Message;
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (PrototypeView candidate in root.GetComponentsInChildren<PrototypeView>(true))
                        candidate.enabled = false;
                match = null;
            }
        }

        /// <summary>Load gameplay asynchronously, report actual scene progress and verify successful initialization.</summary>
        private IEnumerator LoadMatch()
        {
            yield return null; // Present the loading panel before invoking scene loading.
            if (SceneManager.GetSceneByPath(MatchScenePath).isLoaded)
            {
                Fail("A battlefield is already loaded. Close the direct prototype before starting from the menu.");
                yield break;
            }
            AsyncOperation operation = null;
            string error = null;
            try
            {
                int buildIndex = SceneUtility.GetBuildIndexByScenePath(MatchScenePath);
                if (buildIndex < 0)
                    throw new InvalidOperationException("The battlefield is not registered in the build.");
                matchLoadError = null;
                waitingForMatch = true;
                operation = SceneManager.LoadSceneAsync(buildIndex, LoadSceneMode.Additive);
            }
            catch (Exception exception) { error = exception.Message; }
            if (operation == null)
            {
                waitingForMatch = false;
                Fail("Unable to load the battlefield. " + error);
                yield break;
            }
            while (!operation.isDone)
            {
                screens.SetProgress(operation.progress);
                yield return null;
            }
            waitingForMatch = false;
            screens.SetProgress(1f, "Initializing battle...");
            yield return null; // Start() has now had a chance to initialize the prototype.
            if (!ownedMatch.IsValid() || !ownedMatch.isLoaded || match == null || !match.IsReady)
            {
                notice = matchLoadError ?? match?.InitializationError ?? "The battlefield did not initialize. Check the Unity Console or player log.";
                if (ownedMatch.IsValid() && ownedMatch.isLoaded)
                {
                    Debug.LogWarning(notice);
                    yield return UnloadMatch(false);
                }
                else Fail(notice);
                yield break;
            }
            menuCamera.enabled = false;
            matchProfileId = profiles.Active.id;
            matchRecorded = false;
            match.SetPaused(false);
            ChangeScreen(ShellScreen.Playing);
        }

        /// <summary>Unload only the match owned by this controller, then optionally start a new one.</summary>
        private IEnumerator UnloadMatch(bool restart)
        {
            yield return null;
            if (match != null) match.SetPaused(true);
            bool record = match != null && match.IsReady;
            MatchResult result = record ? match.CurrentResult : MatchResult.Running;
            int ticks = record ? match.SimulationTick : 0;
            menuCamera.enabled = true;
            SceneManager.SetActiveScene(gameObject.scene);
            AsyncOperation operation = null;
            string error = null;
            if (ownedMatch.IsValid() && ownedMatch.isLoaded)
            {
                try { operation = SceneManager.UnloadSceneAsync(ownedMatch); }
                catch (Exception exception) { error = exception.Message; }
                if (operation == null)
                {
                    if (match != null && match.IsReady)
                    {
                        SceneManager.SetActiveScene(ownedMatch);
                        menuCamera.enabled = false;
                        notice = "Unable to unload the battlefield. " + error;
                        ChangeScreen(ShellScreen.Paused);
                    }
                    else Fail("Unable to unload an invalid battlefield. Exit and restart the game. " + error, true);
                    yield break;
                }
                while (!operation.isDone)
                {
                    screens.SetProgress(operation.progress);
                    yield return null;
                }
            }
            if (record) RecordMatchOnce(result, ticks);
            matchProfileId = null;
            ownedMatch = default;
            match = null;
            PreferenceRuntime.ApplyFrameLimit();
            if (restart)
            {
                notice = "";
                ChangeScreen(ShellScreen.Loading, "Preparing a new battlefield...");
                yield return LoadMatch();
            }
            else ChangeScreen(ShellScreen.MainMenu);
        }

        /// <summary>Show a recoverable menu error or a fatal screen if the previous scene cannot be removed.</summary>
        private void Fail(string message, bool fatal = false)
        {
            notice = message;
            Debug.LogWarning(message);
            ChangeScreen(fatal ? ShellScreen.Error : ShellScreen.MainMenu);
        }

        /// <summary>Allow exit after an unrecoverable scene failure without offering a second load.</summary>
        public void ExitAfterError()
        {
            if (Screen != ShellScreen.Error || quitting) return;
            quitting = true;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
