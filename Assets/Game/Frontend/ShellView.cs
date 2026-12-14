using System.Collections.Generic;
using Aoc.Prototype;
using Aoc.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace Aoc.Frontend
{
    /// <summary>UI Toolkit presentation. It knows only the application screen state, not the simulation.</summary>
    internal sealed class ShellView
    {
        private readonly VisualElement root;
        private readonly GameShell flow;
        private readonly Font menuFont;
        private VisualElement progressFill;
        private Label progressText;
        private Label loadingLabel;
        private int lastPercent;
        private Button firstButton;
        private Texture2D nativeMapPreview;
        private string lastNativeMapId;
        private int lastNativeSlot;
        private bool lastMapSourceNative;
        private bool lastPreviewTeams, lastPreviewLayout, lastPreviewVictory, lastPreviewComputers, lastPreviewFog;

        /// <summary>Bind the retained panel and shared style sheet for all screens.</summary>
        public ShellView(VisualElement root, StyleSheet style, GameShell flow)
        {
            this.root = root;
            this.flow = flow;
            root.style.flexGrow = 1;
            root.styleSheets.Add(style);
            // Avoid relying on the Unity default theme's implicit font and advanced generator.
            menuFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (menuFont == null)
                Debug.LogWarning("Frontend built-in font unavailable; retaining the theme font with Standard text generation.");
            ApplyMenuTypography(root);
        }

        /// <summary>Rebuild only when the screen changes; playing has no panel picking surface.</summary>
        public void Show(ShellScreen screen, string notice, string loadingMessage)
        {
            ReleaseNativeMapPreview();
            root.Clear();
            progressFill = null;
            progressText = null;
            loadingLabel = null;
            firstButton = null;
            root.style.display = screen == ShellScreen.Playing ? DisplayStyle.None : DisplayStyle.Flex;
            root.pickingMode = screen == ShellScreen.Playing ? PickingMode.Ignore : PickingMode.Position;
            if (screen == ShellScreen.Playing) return;
            var shell = Element("shell");
            if (screen == ShellScreen.Paused || screen == ShellScreen.Confirm) shell.AddToClassList("shell-overlay");
            root.Add(shell);
            var header = Element("shell-header");
            header.Add(Text("AGE OF CONQUEST", "brand"));
            header.Add(Text("SINGLE PLAYER  /  OFFLINE", "eyebrow"));
            shell.Add(header);
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("shell-scroll");
            var body = Element("shell-body");
            scroll.Add(body);
            shell.Add(scroll);

            switch (screen)
            {
                case ShellScreen.MainMenu: MainMenu(body, notice); break;
                case ShellScreen.Skirmish: Skirmish(body, notice); break;
                case ShellScreen.Controls: Controls(body); break;
                case ShellScreen.Credits: Credits(body); break;
                case ShellScreen.Paused: Pause(body, notice); break;
                case ShellScreen.Settings: Settings(body, flow.Preferences); break;
                case ShellScreen.Profiles: Profiles(body, notice); break;
                case ShellScreen.Confirm: Confirmation(body); break;
                case ShellScreen.Error:
                    var error = Panel(body, "Unable to continue", notice);
                    Action(error, "Exit game", flow.ExitAfterError, true);
                    break;
                case ShellScreen.Boot: Loading(body, "Starting Age of Conquest...", false); break;
                case ShellScreen.Loading: Loading(body, loadingMessage, true); break;
            }
            var footer = Element("shell-footer");
            footer.Add(Text("Development edition  /  Windows x64", "muted"));
            footer.Add(Text("v" + Application.version, "muted"));
            shell.Add(footer);
            // The default theme can assign fonts directly to nested controls, so override
            // their text as well as the root. This runs only on a screen rebuild.
            root.Query<TextElement>().ForEach(ApplyMenuTypography);
            // Focus the first available action after layout; do not focus an unavailable option.
            Button target = firstButton;
            if (target != null) target.schedule.Execute(() => { if (target.panel != null) target.Focus(); });
        }

        /// <summary>Use an explicit built-in font and the standard text generator for frontend controls only.</summary>
        private void ApplyMenuTypography(VisualElement element)
        {
            element.style.unityTextGenerator = new StyleEnum<TextGeneratorType>(TextGeneratorType.Standard);
            if (menuFont != null)
                element.style.unityFontDefinition = FontDefinition.FromFont(menuFont);
        }

        /// <summary>Display real AsyncOperation progress, changing only when the integer percentage changes.</summary>
        public void SetProgress(float fraction, string message = null)
        {
            if (progressFill == null) return;
            int percent = Mathf.RoundToInt(Mathf.Clamp01(fraction) * 100f);
            if (percent != lastPercent)
            {
                progressFill.style.width = Length.Percent(percent);
                progressText.text = percent + "%";
                lastPercent = percent;
            }
            if (message != null) loadingLabel.text = L(message);
        }

        /// <summary>Build a classic-inspired landing page and show unavailable features honestly.</summary>
        private void MainMenu(VisualElement body, string notice)
        {
            var layout = Element("menu-layout");
            body.Add(layout);
            var left = Element("menu-column");
            layout.Add(left);
            left.Add(Text("REAL-TIME STRATEGY  /  ROLE-PLAYING", "eyebrow"));
            left.Add(Text("Age of\nConquest", "menu-title"));
            left.Add(Text("Lead heroes. Command armies. Conquer settlements.", "subtitle"));
            left.Add(Element("rule"));
            Action(left, "Strategic game", flow.OpenSkirmish, true);
            Disabled(left, "Adventure mode — planned");
            Disabled(left, "Load game — planned");
            Disabled(left, "Scenario editor — planned");
            Action(left, "Settings", flow.OpenSettings);
            Action(left, "Profiles", flow.OpenProfiles);
            left.Add(Text(L("Active profile") + ": " + flow.Profiles.Active.name, "muted"));
            Action(left, "Controls", flow.OpenControls);
            Action(left, "Credits", flow.OpenCredits);
            Action(left, "Exit game", flow.AskQuit);
            if (!string.IsNullOrEmpty(notice)) left.Add(Text(notice, "notice"));
            var right = Element("menu-art");
            layout.Add(right);
            right.Add(new FortressBackdrop());
            right.Add(Text("THE BORDERLANDS", "eyebrow"));
            right.Add(Text("Take control of neutral villages and the rival fortress in the current development scenario.", "copy"));
            right.Add(Text("Original prototype artwork. Seeded terrain and strategic camera are available.", "muted"));
        }

        /// <summary>Expose the playable scenario and all supported map-generation families.</summary>
        private void Skirmish(VisualElement body, string notice)
        {
            var panel = Panel(body, "Strategic game", "Select a battlefield");
            var mode = new DropdownField("Map source", new List<string> { "Random Map", "Custom Map (original CK)" }, lastMapSourceNative ? 1 : 0) { name = "map-source" };
            panel.Add(mode);
            var customPanel = new VisualElement { name = "custom-map-panel" };
            var randomPanel = new VisualElement { name = "random-map-panel" };
            panel.Add(customPanel);
            panel.Add(randomPanel);
            customPanel.style.display = lastMapSourceNative ? DisplayStyle.Flex : DisplayStyle.None;
            randomPanel.style.display = lastMapSourceNative ? DisplayStyle.None : DisplayStyle.Flex;
            if (lastMapSourceNative) ShowNativeMaps(customPanel);
            mode.RegisterValueChangedCallback(_ =>
            {
                bool custom = mode.index == 1;
                lastMapSourceNative = custom;
                randomPanel.style.display = custom ? DisplayStyle.None : DisplayStyle.Flex;
                customPanel.style.display = custom ? DisplayStyle.Flex : DisplayStyle.None;
                ReleaseNativeMapPreview();
                customPanel.Clear();
                if (custom) ShowNativeMaps(customPanel);
            });
            randomPanel.Add(new FortressBackdrop());
            randomPanel.Add(Text("Borderlands / Development scenario", "subtitle"));
            randomPanel.Add(Text("2–8 local players · One human against AI", "copy"));
            randomPanel.Add(Text("Elimination: recover a town hall within three minutes of losing the last one.", "muted"));
            if (!string.IsNullOrEmpty(notice)) panel.Insert(1, Text(notice, "notice"));
            var seed = new IntegerField(L("Map seed")) { value = flow.ScenarioSeed };
            var scales = new System.Collections.Generic.List<string> { L("Small"), L("Medium"), L("Large"), L("Huge") };
            int selectedScale = flow.ScenarioScale == 8 ? 3 : flow.ScenarioScale == 4 ? 2 : flow.ScenarioScale == 2 ? 1 : 0;
            var size = new DropdownField(L("World size"), scales, selectedScale);
            var families = new[] { MapFamily.Continent, MapFamily.Coastal, MapFamily.Island, MapFamily.SmallIslands,
                MapFamily.LargeIslands, MapFamily.Mountainous, MapFamily.Mediterranean };
            var familyNames = new List<string> { L("Continent"), L("Coastal"), L("Island"), L("Small Islands"),
                L("Large Islands"), L("Mountainous"), L("Mediterranean") };
            var family = new DropdownField(L("Map type"), familyNames, System.Array.IndexOf(families, flow.ScenarioFamily)) { name = "map-family" };
            var densities = new List<string> { L("No vegetation"), L("Sparse"), L("Normal forest"), L("Dense forest") };
            var density = new DropdownField(L("Forest density"), densities, (int)flow.ScenarioForestDensity) { name = "forest-density" };
            var settlementDensities = new List<string> { L("Classic five"), L("Sparse settlements"), L("Normal settlements"), L("Dense settlements") };
            var settlementDensity = new DropdownField(L("Settlement density"), settlementDensities, (int)flow.ScenarioSettlementDensity) { name = "settlement-density" };
            var settlementCount = new IntegerField(L("Settlement target (0 = automatic)")) { value = flow.ScenarioSettlementCount, name = "settlement-count" };
            var population = new DropdownField(L("Starting population"), new List<string> { "50", "100", "150" }, flow.ScenarioStartingPopulation / 50 - 1) { name = "starting-population" };
            var fog = new Toggle(L("Fog of war")) { value = flow.ScenarioFog, name = "fog-of-war" };
            var season = new DropdownField(L("Season"), new List<string> { L("Spring"), L("Summer"), L("Autumn"), L("Winter") }, (int)flow.ScenarioSeason) { name = "season" };
            var weather = new DropdownField(L("Weather"), new List<string> { L("Clear"), L("Overcast"), L("Rain"), L("Snow"), L("Seasonal weather") }, (int)flow.ScenarioWeather) { name = "weather" };
            var dayNight = new Toggle(L("Day and night cycle")) { value = flow.ScenarioDayNightCycle, name = "day-night-cycle" };
            var playerCount = new DropdownField("Players", new List<string> { "2", "3", "4", "5", "6", "7", "8" }, flow.ScenarioPlayers.PlayerCount - 2);
            var victoryRules = new[] { ClassicVictoryRule.Elimination, ClassicVictoryRule.HomeCapture, ClassicVictoryRule.ScoreLimit, ClassicVictoryRule.TimeLimitMilitary, ClassicVictoryRule.TimeLimitScore };
            var victory = new DropdownField("Victory rule", new List<string> { "Elimination", "Home capture (legacy)", "Score limit (provisional score)", "Time limit (military rating)", "Time limit (score)" }, System.Array.IndexOf(victoryRules, flow.ScenarioPlayers.VictoryRule));
            var scoreLimits = new[] { 1000, 2000, 3000, 5000, 10000, 20000 };
            var timeLimits = new[] { 900, 1800, 2700, 3600, 5400, 7200, 9000, 10800 };
            var scoreLimit = new DropdownField("Score target", new List<string> { "1000", "2000", "3000", "5000", "10000", "20000" }, Mathf.Max(0, System.Array.IndexOf(scoreLimits, flow.ScenarioPlayers.VictoryRule == ClassicVictoryRule.ScoreLimit ? flow.ScenarioPlayers.VictoryLimit : 5000)));
            var timeLimit = new DropdownField("Time limit", new List<string> { "15 min", "30 min", "45 min", "1 h", "1 h 30 min", "2 h", "2 h 30 min", "3 h" }, Mathf.Max(0, System.Array.IndexOf(timeLimits, (int)flow.ScenarioPlayers.VictoryRule >= (int)ClassicVictoryRule.TimeLimitMilitary ? flow.ScenarioPlayers.VictoryLimit : 1800)));
            void UpdateVictoryFields() { scoreLimit.style.display = victory.index == 2 ? DisplayStyle.Flex : DisplayStyle.None; timeLimit.style.display = victory.index >= 3 ? DisplayStyle.Flex : DisplayStyle.None; }
            victory.RegisterValueChangedCallback(_ => UpdateVictoryFields()); UpdateVictoryFields();
            var sharedControl = new Toggle("Shared tactical control (team land units)") { value = flow.ScenarioPlayers.SharedControl };
            var sharedVision = new Toggle("Shared allied vision") { value = flow.ScenarioPlayers.SharedVision };
            var cargoBoats = new Toggle("Scenario cargo boats (experimental start)") { value = flow.ScenarioPlayers.ScenarioCargoBoats };
            var disableTents = new Toggle("Disable Teuton tents") { value = !flow.ScenarioPlayers.GenerateTeutonCamps };
            var disableWildlife = new Toggle("Disable wildlife") { value = flow.ScenarioPlayers.DisableWildlife };
            var disableRuins = new Toggle("Disable ruins") { value = flow.ScenarioPlayers.DisableRuins };
            var disableStonehenge = new Toggle("Disable stonehenges") { value = flow.ScenarioPlayers.DisableStonehenge };
            var nationFields = new DropdownField[Match.MaximumPlayers];
            var teamFields = new DropdownField[Match.MaximumPlayers];
            var difficultyFields = new DropdownField[Match.MaximumPlayers];
            var support = new Toggle("Shared support (team food)") { value = flow.ScenarioPlayers.SharedSupport };
            for (int i = 0; i < nationFields.Length; i++)
            {
                difficultyFields[i] = new DropdownField($"AI {i + 1} difficulty", new List<string> { "Easy", "Normal", "Hard" }, i < flow.ScenarioPlayers.PlayerCount ? (int)flow.ScenarioPlayers.DifficultyAt(i) : 1);
                teamFields[i] = new DropdownField($"Player {i+1} team", new List<string> { "1", "2", "3", "4", "5", "6", "7", "8" }, i < flow.ScenarioPlayers.PlayerCount ? flow.ScenarioPlayers.TeamAt(i) : i);
                nationFields[i] = new DropdownField(i == 0 ? "Your nation" : $"AI {i + 1} nation", new List<string> { "Gaul", "Rome" },
                    (i < flow.ScenarioPlayers.PlayerCount ? flow.ScenarioPlayers.NationAt(i) : (i % 2 == 0 ? Civilization.Gaul : Civilization.Roman)) == Civilization.Roman ? 1 : 0);
            }
            void UpdatePlayers() { for (int i = 0; i < nationFields.Length; i++) { var display = i < playerCount.index + 2 ? DisplayStyle.Flex : DisplayStyle.None; nationFields[i].style.display = display; teamFields[i].style.display = display; difficultyFields[i].style.display = i == 0 ? DisplayStyle.None : display; } }
            playerCount.RegisterValueChangedCallback(_ => UpdatePlayers());
            UpdatePlayers();
            var target = Text("", "muted");
            // Update the actual requested target without running the world generator in the menu.
            void UpdateTarget()
            {
                int value = settlementCount.value;
                target.text = value != 0 && (value < WorldSettlements.MinimumCount || value > WorldSettlements.MaximumCount)
                    ? L("Enter 0 or a settlement target between 5 and 96.")
                    : L("Requested settlements: {0} (terrain capacity may reduce this)").Replace("{0}",
                        WorldSettlements.TargetCount(WorldLayout.FromScale(1 << size.index), (SettlementDensity)settlementDensity.index, value).ToString());
            }
            size.RegisterValueChangedCallback(_ => UpdateTarget());
            settlementDensity.RegisterValueChangedCallback(_ => UpdateTarget());
            settlementCount.RegisterValueChangedCallback(_ => UpdateTarget());
            UpdateTarget();
            randomPanel.Add(family); randomPanel.Add(seed); randomPanel.Add(size); randomPanel.Add(density); randomPanel.Add(settlementDensity); randomPanel.Add(settlementCount); randomPanel.Add(target); randomPanel.Add(population); randomPanel.Add(fog);
            randomPanel.Add(season); randomPanel.Add(weather); randomPanel.Add(dayNight); randomPanel.Add(playerCount);
            for (int i=0; i<nationFields.Length; i++) { randomPanel.Add(nationFields[i]); randomPanel.Add(teamFields[i]); randomPanel.Add(difficultyFields[i]); }
            randomPanel.Add(support);
            randomPanel.Add(sharedVision); randomPanel.Add(sharedControl); randomPanel.Add(cargoBoats);
            randomPanel.Add(disableTents); randomPanel.Add(disableWildlife); randomPanel.Add(disableRuins); randomPanel.Add(disableStonehenge); randomPanel.Add(victory); randomPanel.Add(scoreLimit); randomPanel.Add(timeLimit);
            Action(randomPanel, "Start battle", () =>
            {
                if (mode.index != 0) return;
                int value = settlementCount.value;
                if (value != 0 && (value < WorldSettlements.MinimumCount || value > WorldSettlements.MaximumCount)) { UpdateTarget(); return; }
                int participants = playerCount.index + 2;
                if (participants > 2)
                {
                    int requested = WorldSettlements.TargetCount(WorldLayout.FromScale(1 << size.index), (SettlementDensity)settlementDensity.index, value);
                    if (requested < participants + 3) { target.text = "Select at least " + (participants + 3) + " settlement sites (larger map recommended)."; return; }
                }
                var nations = new Civilization[participants];
                var difficulties = new ClassicAiDifficulty[participants];
                var teams = new int[participants]; var distinctTeams = new HashSet<int>();
                for (int i = 0; i < participants; i++) { nations[i] = nationFields[i].index == 0 ? Civilization.Gaul : Civilization.Roman; teams[i] = teamFields[i].index; difficulties[i] = (ClassicAiDifficulty)difficultyFields[i].index; distinctTeams.Add(teams[i]); }
                if (distinctTeams.Count < 2) { target.text = "Select at least two opposing teams."; return; }
                if (victory.index == 1 && (participants != 2 || distinctTeams.Count != participants)) { target.text = "Legacy home capture requires two opposing players."; return; }
                flow.SetScenarioOptions(seed.value, 1 << size.index, families[family.index], (ForestDensity)density.index,
                    (SettlementDensity)settlementDensity.index, value, fog.value, (WorldSeason)season.index, (WeatherMode)weather.index, dayNight.value, (population.index + 1) * 50, new ClassicMatchOptions(nations, victoryRules[victory.index], teams: teams, sharedSupport: support.value, victoryLimit: victory.index == 2 ? scoreLimits[scoreLimit.index] : timeLimits[timeLimit.index], sharedVision: sharedVision.value, scenarioCargoBoats: cargoBoats.value, sharedControl: sharedControl.value, generateTeutonCamps: !disableTents.value, disableWildlife: disableWildlife.value, disableRuins: disableRuins.value, disableStonehenge: disableStonehenge.value, difficulties: difficulties));
                flow.StartSkirmish();
            }, true);
            Action(panel, "Back", flow.BackToMenu);
        }

        /// <summary>Release the previous local preview when changing a map, mode or screen.</summary>
        internal void ReleaseNativeMapPreview()
        {
            if (nativeMapPreview != null)
            {
                UnityEngine.Object.Destroy(nativeMapPreview);
                nativeMapPreview = null;
            }
        }

        /// <summary>Browse imported authored maps without substituting a generated battlefield.</summary>
        private void ShowNativeMaps(VisualElement panel)
        {
            panel.Add(Text("Custom Map — native catalog", "subtitle"));
            panel.Add(Text("Original map data is available for inspection. Reviewed maps offer limited development matches; optional gate, access and water packs extend the preview. Full native scenario admission is still disabled.", "muted"));
            NativeMapCatalog.Catalog catalog;
            try { catalog = NativeMapCatalog.Load(); }
            catch (System.Exception ex)
            {
                panel.Add(Text("No usable local map catalog: " + ex.Message, "notice"));
                panel.Add(Text("Prepare it with tools/prepare-ck-maps.py; see the Classic map checkpoint.", "copy"));
                return;
            }
            var names = new List<string>();
            foreach (var map in catalog.maps) names.Add(map.name + " [" + map.file + "]");
            int initialMap=System.Array.FindIndex(catalog.maps,m=>m.id==lastNativeMapId);
            var picker = new DropdownField("Original map", names, System.Math.Max(0,initialMap)) { name = "native-map-picker" };
            var details = Text("", "copy");
            details.enableRichText = false;
            var description = Text("", "muted");
            description.enableRichText = false;
            var layerPicker = new DropdownField("Preview layer", new List<string>
            {
                "Terrain IDs + starts", "Object positions", "Height (raw byte)", "Light (raw byte)",
                "Pass mask (raw bits)", "Transition (raw IDs)", "Decoration (presence)",
                "Authored settlement topology", "Conservative land navigation", "Source-resolution land mask",
                "Fortification mask candidate (local pack)"
            }, 0) { name = "native-map-layer-picker" };
            var preview = new Image { scaleMode = ScaleMode.ScaleToFit };
            preview.style.width = 320;
            preview.style.maxWidth = Length.Percent(100);
            preview.style.height = 320;
            var warning = Text("", "notice");
            warning.enableRichText = false;
            var localSlot = new DropdownField("Local player", new List<string> { "Player 1" }, 0)
                { name = "native-local-slot" };
            localSlot.SetEnabled(false);
            NativeWorldSource source = null;
            NativeWorldAssembly assembly = null;
            NativeScenarioMetadata scenario = null;
            NavigationGrid diagnosticNavigation = null;
            string loadedMapId = null;
            NativeMatchPlan developmentPlan=null;
            var previewTeams=new Toggle("Experimental team grouping (0x15 pattern)") { value=lastPreviewTeams };
            var previewLayout=new Toggle("Experimental mixed homes / owner-independent landmarks") { value=lastPreviewLayout };
            var previewVictory=new Toggle("Experimental score / time victory rules") { value=lastPreviewVictory };
            var previewComputers=new Toggle("Experimental computer-only fortress owners") { value=lastPreviewComputers };
            var previewFog=new Toggle("Fog of war (preview option)") { name="native-preview-fog", value=lastPreviewFog };
            previewFog.RegisterValueChangedCallback(e=>lastPreviewFog=e.newValue);
            var developmentStart=new Button(()=> { if (developmentPlan!=null) flow.StartNativeDevelopment(developmentPlan, loadedMapId, previewFog.value); })
                { name="native-development-start",text="Start Riverside — development preview" };
            developmentStart.SetEnabled(false);
            NativeMatchPlan experimentalGatePlan=null;
            var experimentalGateStart=new Button(()=> { if (experimentalGatePlan!=null) flow.StartNativeDevelopment(experimentalGatePlan, loadedMapId, previewFog.value); })
                { name="native-gate-experiment-start",text="Start Riverside — experimental gate panels" };
            experimentalGateStart.SetEnabled(false);
            NativeMatchPlan experimentalAccessPlan=null;
            var experimentalAccessStart=new Button(()=> { if (experimentalAccessPlan!=null) flow.StartNativeDevelopment(experimentalAccessPlan, loadedMapId, previewFog.value); })
                { name="native-access-experiment-start",text="Start Riverside — experimental building access" };
            experimentalAccessStart.SetEnabled(false);
            NativeMatchPlan experimentalWaterPlan=null;
            var experimentalWaterStart=new Button(()=> { if (experimentalWaterPlan!=null) flow.StartNativeDevelopment(experimentalWaterPlan, loadedMapId, previewFog.value); })
                { name="native-water-experiment-start",text="Start — experimental water and ports" };
            experimentalWaterStart.SetEnabled(false);
            void UpdateMap()
            {
                developmentPlan=null; developmentStart.SetEnabled(false);
                experimentalGatePlan=null; experimentalGateStart.SetEnabled(false);
                experimentalAccessPlan=null; experimentalAccessStart.SetEnabled(false);
                experimentalWaterPlan=null; experimentalWaterStart.SetEnabled(false);
                localSlot.SetEnabled(false);
                preview.image = null;
                ReleaseNativeMapPreview();
                var map = catalog.maps[picker.index];
                if (lastNativeMapId!=map.id) lastNativeSlot=0;
                lastNativeMapId=map.id;
                lastPreviewTeams=previewTeams.value; lastPreviewLayout=previewLayout.value;
                lastPreviewVictory=previewVictory.value; lastPreviewComputers=previewComputers.value;
                details.text = $"{map.width} × {map.height} native units | {map.humanSlots} human-capable slots | {map.aiSlots} human/AI slots\n" +
                    $"{map.objectCount} object records | {map.settlementCount} settlement elements | Season: {map.season}";
                description.text = map.description;
                warning.text = map.aiSlots == 0 ? "Original player slots are human-only." : "Native gameplay import is not enabled.";
                try
                {
                    if (loadedMapId != map.id || source == null)
                    {
                        source = null; assembly = null; scenario = null; diagnosticNavigation = null;
                        loadedMapId = null;
                        var candidate = NativeMapCatalog.LoadWorldSource(map);
                        var metadata = NativeMapCatalog.LoadScenario(map);
                        var assembled = new NativeWorldAssembly(candidate);
                        source = candidate; scenario = metadata; assembly = assembled;
                        loadedMapId = map.id;
                        var choices = new List<string>();
                        foreach (var player in scenario.Players)
                            if (player.HumanCapable) choices.Add($"Player {player.Id+1} — {player.Race}");
                        if (choices.Count==0) choices.Add("No selectable player");
                        localSlot.choices=choices;
                        localSlot.SetValueWithoutNotify(choices[System.Math.Min(lastNativeSlot,choices.Count-1)]);
                    }
                    lastNativeSlot=System.Math.Max(0,localSlot.index);
                    // Changing slots must remain possible even when the current slot cannot start.
                    localSlot.SetEnabled(map.humanSlots>1);
                    details.text += $"\nSource grids, scenario and player declarations: validated.\n" +
                        $"Wall joints: {assembly.ExactJointCount}/{assembly.WallJoints.Count} exact; unclassified objects: {assembly.UnknownObjectCount}.";
                    int economicSites=0, completeCapacities=0, blockedCenters=0;
                    foreach (var site in source.Settlements)
                    {
                        if (!assembly.AnchorId(site.Id).HasValue ||
                            !assembly.TryGetObject(assembly.AnchorId(site.Id).Value,out var anchor) ||
                            (anchor.Role!=NativeObjectRole.Center && anchor.Role!=NativeObjectRole.Port)) continue;
                        economicSites++;
                        if (site.MaxPopulation.HasValue && site.MaxGold.HasValue && site.MaxFood.HasValue) completeCapacities++;
                        int x=anchor.Source.X, y=anchor.Source.Y;
                        if (x>=0 && x<source.Width && y>=0 && y<source.Height && assembly.IsDiagnosticLandBlocked(x,y)) blockedCenters++;
                    }
                    details.text += $"\nAuthored economy capacities: {completeCapacities}/{economicSites}; blocked center samples: {blockedCenters}.";
                    if (scenario.GameProperties.TryGetValue("victory_condition", out string victory))
                        details.text += "\nOriginal victory declaration: " + victory;
                    // An optional diagnostic visualization must not veto an independently validated match plan.
                    try
                    {
                        if (layerPicker.index == 8 && diagnosticNavigation == null)
                            diagnosticNavigation = assembly.CreateDiagnosticNavigation();
                        string footprintSummary=null;
                        nativeMapPreview = layerPicker.index == 10 ? NativeMapCatalog.LoadFortificationPreview(assembly,out footprintSummary)
                            : layerPicker.index == 7 ? NativeMapCatalog.LoadAssemblyPreview(assembly)
                            : layerPicker.index == 8 ? NativeMapCatalog.LoadAssemblyPreview(assembly, diagnosticNavigation)
                            : layerPicker.index == 9 ? NativeMapCatalog.LoadAssemblyPreview(assembly, fineLand: true)
                            : layerPicker.index == 1 ? NativeMapCatalog.LoadPreview(map)
                            : NativeMapCatalog.LoadGridPreview(source, map, layerPicker.index switch
                            {
                                0 => NativeGridLayer.Terrain, 2 => NativeGridLayer.Height, 3 => NativeGridLayer.Light,
                                4 => NativeGridLayer.Pass, 5 => NativeGridLayer.Transition, 6 => NativeGridLayer.Decoration,
                                _ => throw new System.InvalidOperationException("Unknown preview layer.")
                            });
                        preview.image = nativeMapPreview;
                        if (footprintSummary!=null) details.text += "\n" + footprintSummary;
                    }
                    catch (System.Exception ex)
                    {
                        ReleaseNativeMapPreview();
                        preview.image=null;
                        details.text += "\nDiagnostic image unavailable: " + ex.Message;
                    }
                    string admission=NativeMatchPlan.ReviewLocalEliminationPreview(assembly,scenario,out var reviewed,localSlot.index,previewTeams.value,previewLayout.value,previewVictory.value,previewComputers.value);
                    details.text += admission == null ? "\nLocal scenario metadata: candidate (not runtime acceptance)." :
                        "\nLocal scenario metadata blocker: " + admission;
                    developmentPlan=NativeMapCatalog.ReviewedDevelopmentPlan(map,assembly,reviewed);
                    // Keep the slot selector independent of the selected slot's admission result.
                    string previewName=map.name;
                    developmentStart.text="Start " + previewName + " — development preview";
                    experimentalGateStart.text="Start " + previewName + " — experimental gate panels";
                    experimentalAccessStart.text="Start " + previewName + " — experimental building access";
                    experimentalWaterStart.text="Start " + previewName + " — experimental water and ports";
                    if (developmentPlan!=null)
                    {
                        warning.text="Experimental: provisional scale and land mask. Gate changes, naval movement, decorations, scenario scripts and starter-army rules remain incomplete. Local Classic terrain and architecture packs required.";
                        warning.text += $"\nLocal source player: {developmentPlan.SourceOwnerCodeAt(0)}. Other slots use provisional engine AI.";
                        if (developmentPlan.ComputerOnlyPreviewCount>0)
                            warning.text += $"\nExperimental computer-only participants: {developmentPlan.ComputerOnlyPreviewCount}. Original owners and fortress positions retained; engine AI and victory remain provisional.";
                        if (developmentPlan.HasPreviewTeams)
                            warning.text += "\nExperimental team grouping: symmetric source 0x15 groups become engine allies, without shared grants. Native diplomacy and allied victory are not decoded.";
                        if (developmentPlan.Options.VictoryRule!=ClassicVictoryRule.Elimination)
                            warning.text += $"\nExperimental victory rule: {developmentPlan.Options.VictoryRule}, threshold {developmentPlan.Options.VictoryLimit}; rating formula is provisional.";
                        if (developmentPlan.HasMixedHomePreview)
                            warning.text += "\nExperimental mixed homes: selectable players keep the declared nation; computer-only owners use the fortress nation for recruitment. Native race semantics are unresolved.";
                        if (developmentPlan.HasUnmappedLandmarkPreview)
                            warning.text += "\nExperimental landmark: an empty Stonehenge of a non-playable Computer slot is represented as owner-independent; no other owner exception is allowed.";
                        developmentStart.SetEnabled(true);
                        try
                        {
                            experimentalGatePlan=NativeMapCatalog.LoadExperimentalGatePlan(map,developmentPlan);
                            if (experimentalGatePlan!=null)
                            {
                                experimentalGateStart.SetEnabled(true);
                                warning.text += "\nSeparate gate experiment: inferred dynamic panel geometry; original static bits are never removed.";
                            }
                            else warning.text += "\nOptional gate experiment requires local native-gate-candidates.json.";
                        }
                        catch (System.Exception ex) { warning.text += "\nGate experiment unavailable: " + ex.Message; }
                        try
                        {
                            experimentalAccessPlan=NativeMapCatalog.LoadExperimentalAccessPlan(map,experimentalGatePlan ?? developmentPlan);
                            if (experimentalAccessPlan!=null)
                            {
                                experimentalAccessStart.SetEnabled(true);
                                warning.text += "\nBuilding access experiment: type-2 points; barracks may recruit directly into a holder when exits are unavailable; other actions defer.";
                            }
                            else warning.text += "\nOptional access experiment requires local native-access-candidates.json.";
                        }
                        catch (System.Exception ex) { warning.text += "\nAccess experiment unavailable: " + ex.Message; }
                        try
                        {
                            experimentalWaterPlan=NativeMapCatalog.LoadExperimentalWaterPlan(map,experimentalAccessPlan ?? experimentalGatePlan ?? developmentPlan);
                            if (experimentalWaterPlan!=null)
                            {
                                experimentalWaterStart.SetEnabled(true);
                                warning.text += "\nWater experiment: candidate source mask and exact port pairs; cargo boats use candidate dock endpoints; native cargo fees and fish behavior remain unverified.";
                            }
                            else warning.text += "\nOptional water experiment requires local native-water-candidates.json.";
                        }
                        catch (System.Exception ex) { warning.text += "\nWater experiment unavailable: " + ex.Message; }
                    }
                }
                catch (System.Exception ex) { warning.text += "\nPreview unavailable: " + ex.Message; }
            }
            panel.Add(picker);
            panel.Add(details);
            panel.Add(description);
            panel.Add(layerPicker);
            panel.Add(localSlot);
            panel.Add(previewTeams);
            panel.Add(previewLayout);
            panel.Add(previewVictory);
            panel.Add(previewComputers);
            panel.Add(previewFog);
            panel.Add(Text("Native XY samples — diagnostic, not engine projection. Terrain uses representative spring texture colors and gold crosses for declared player starts; pass bits are not interpreted as walkability. Topology uses exact source wall points: yellow gates, red unresolved joints, magenta unclassified objects. Land views compare a conservative coarse mask with sampled source-resolution bits, not dynamic native pathfinding. Fortification preview requires the local native-footprints.json pack: green = overlapping bits, orange = absent bits.", "muted"));
            panel.Add(preview);
            panel.Add(warning);
            panel.Add(developmentStart);
            panel.Add(experimentalGateStart);
            panel.Add(experimentalAccessStart);
            panel.Add(experimentalWaterStart);
            Disabled(panel, "Start original map — pending world integration");
            picker.RegisterValueChangedCallback(_ => UpdateMap());
            layerPicker.RegisterValueChangedCallback(_ => UpdateMap());
            localSlot.RegisterValueChangedCallback(_ => UpdateMap());
            previewTeams.RegisterValueChangedCallback(_ => UpdateMap());
            previewLayout.RegisterValueChangedCallback(_ => UpdateMap());
            previewVictory.RegisterValueChangedCallback(_ => UpdateMap());
            previewComputers.RegisterValueChangedCallback(_ => UpdateMap());
            UpdateMap();
        }

        /// <summary>Document the actual controls of the current prototype.</summary>
        private void Controls(VisualElement body)
        {
            var panel = Panel(body, "Controls", "Current development battlefield");
            foreach (string line in new[] { "LMB / drag — select units", "Shift + LMB — add units", "RMB — move or attack",
                (flow.Preferences.panKeys == 1 ? "WASD — pan camera" : flow.Preferences.panKeys == 2 ? "Arrows — pan camera" : "WASD / arrows — pan camera"), "Mouse wheel — smooth zoom at cursor", "Home — center on home fortress", "Space — toggle strategic view", "T — toggle territory overlay", "F — focus selected units", "Tab — select all own units",
                "Bottom bar — recruit units", "Soldiers + right-click hero — Attach; click hero — select army", "Ctrl+1–9 — store selection; 1–9 — recall", "C + right-click settlement — Capture", "E + right-click map — Explore", "Hero item slots: left-click use, right-click drop, Shift-click transfer", "F8 — visual capture", "F5 — diplomacy; Ctrl+F5 — confirm restart", "F6 — toggle test obstacle", "Esc — pause / resume" })
                panel.Add(Text(line, "copy"));
            Action(panel, "Back", flow.BackToMenu, true);
        }

        /// <summary>Display transparent project and third-party technology information.</summary>
        private void Credits(VisualElement body)
        {
            var panel = Panel(body, "Credits", "Age of Conquest — independent development project");
            panel.Add(Text("Inspired by classic settlement-focused strategy and role-playing games. All game code and prototype artwork in this project are original.", "copy"));
            panel.Add(Text("Unity · C# · Burst · Entities · Universal Render Pipeline · UI Toolkit", "muted"));
            panel.Add(Text("Player launcher: .NET / Avalonia UI", "muted"));
            Action(panel, "Back", flow.BackToMenu, true);
        }

        /// <summary>Present match controls only after the simulation has been paused.</summary>
        private void Pause(VisualElement body, string notice)
        {
            var panel = Panel(body, "Battle paused", "Simulation and gameplay commands are suspended.");
            if (!string.IsNullOrEmpty(notice)) panel.Add(Text(notice, "notice"));
            Action(panel, "Resume battle", flow.Resume, true);
            Action(panel, "Restart battle", flow.AskRestart);
            Action(panel, "Settings", flow.OpenSettings);
            Action(panel, "Return to main menu", flow.AskReturn);
            Action(panel, "Exit game", flow.AskQuit);
        }

        /// <summary>Build a scrollable settings form using an isolated draft. No control writes live state before Save.</summary>
        private void Settings(VisualElement body, GamePreferences draft)
        {
            var panel = Panel(body, "Settings", "Changes are applied only after saving.");
            panel.Add(Text("Graphics & display", "settings-heading"));
            var resolutions = new List<string> { "Inherit / current", "1280 × 720", "1600 × 900", "1920 × 1080", "2560 × 1440", "3840 × 2160", "2560 × 1080", "3440 × 1440" };
            int[] widths = { 0, 1280, 1600, 1920, 2560, 3840, 2560, 3440 }, heights = { 0, 720, 900, 1080, 1440, 2160, 1080, 1440 };
            int resolutionIndex = 0;
            for (int i = 0; i < widths.Length; i++)
                if (widths[i] == draft.width && heights[i] == draft.height) { resolutionIndex = i; break; }
            Choice(panel, "Resolution", resolutions, resolutionIndex, i => { draft.width = widths[i]; draft.height = heights[i]; });
            Choice(panel, "Display mode", new List<string> { "Inherit / current", "Windowed", "Borderless", "Exclusive fullscreen" }, draft.displayMode + 1, i => draft.displayMode = i - 1);
            var quality = new List<string> { "Inherit / current" }; quality.AddRange(QualitySettings.names);
            Choice(panel, "Quality preset", quality, draft.quality + 1, i => draft.quality = i - 1);
            int[] limits = { 30, 60, 120, 144, -1 };
            Choice(panel, "Frame limit", new List<string> { "30 FPS", "60 FPS", "120 FPS", "144 FPS", "Unlimited" }, System.Array.IndexOf(limits, draft.frameLimit), i => draft.frameLimit = limits[i]);
            Flag(panel, "Vertical sync (overrides FPS cap on desktop)", draft.vsync, v => draft.vsync = v);
            panel.Add(Text("Display changes apply in the Windows player; explicit launcher overrides win at startup.", "muted"));
            Flag(panel, "Reduce environmental effects", draft.reduceEnvironmentEffects, v => draft.reduceEnvironmentEffects = v);
            Flag(panel, "Bright environment lighting", draft.brightEnvironment, v => draft.brightEnvironment = v);
            Flag(panel, "Local original CK graphics and HUD (next match)", draft.localClassicTerrain, v => draft.localClassicTerrain = v);
            Flag(panel, "Local measured camera profile (next match)", draft.localCameraProfile, v => draft.localCameraProfile = v);
            Flag(panel, "Experimental CK world graphics (next match)", draft.localWorldPreview, v => draft.localWorldPreview = v);
            panel.Add(Text("Audio", "settings-heading"));
            Range(panel, "Master volume", 0, 100, draft.masterVolume * 100, v => draft.masterVolume = v / 100, "%");
            Flag(panel, "Mute all audio", draft.muted, v => draft.muted = v);
            panel.Add(Text("Music and effects channels will be added with game audio.", "muted"));
            panel.Add(Text("Camera & input", "settings-heading"));
            Range(panel, "Camera pan speed", 25, 300, draft.panSpeed * 100, v => draft.panSpeed = v / 100, "%");
            Range(panel, "Mouse wheel speed", 25, 300, draft.zoomSpeed * 100, v => draft.zoomSpeed = v / 100, "%");
            Choice(panel, "Camera keys", new List<string> { "WASD + arrows", "WASD", "Arrows" }, draft.panKeys, i => draft.panKeys = i);
            Flag(panel, "Edge scrolling", draft.edgePan, v => draft.edgePan = v);
            Flag(panel, "Invert mouse wheel", draft.invertZoom, v => draft.invertZoom = v);
            Flag(panel, "Experimental original cursor", draft.localCursorPreview, v => draft.localCursorPreview = v);
            Flag(panel, "Experimental original title font", draft.localFontPreview, v => draft.localFontPreview = v);
            panel.Add(Text("Language", "settings-heading"));
            Choice(panel, "Interface language", new List<string> { "English", "Polski" }, draft.language == "pl" ? 1 : 0, i => draft.language = i == 1 ? "pl" : "en");
            var error = Text("", "notice"); panel.Add(error);
            Action(panel, "Save and apply", () => { string result = flow.SaveSettings(draft); if (result != null) error.text = L(result); }, true);
            Action(panel, "Reset draft to defaults", () => { body.Clear(); firstButton = null; Settings(body, new GamePreferences()); });
            Action(panel, "Cancel", flow.CloseSettings);
        }

        /// <summary>Manage local identities; deleting requires an explicit confirmation checkbox.</summary>
        private void Profiles(VisualElement body, string notice)
        {
            var panel = Panel(body, "Profiles", "Only local preferences are stored. Match saves are not available yet.");
            LocalProfile active = flow.Profiles.Active;
            panel.Add(Text(L("Active profile") + ": " + active.name, "subtitle"));
            var names = new List<string>(); var ids = new List<string>();
            foreach (LocalProfile profile in flow.Profiles.All) { names.Add(profile.name); ids.Add(profile.id); }
            int selected = ids.IndexOf(active.id);
            Choice(panel, "Select profile", names, selected, i => selected = i, false);
            var name = new TextField(L("Profile name")) { value = active.name, maxLength = 32 };
            name.AddToClassList("settings-field"); panel.Add(name);
            var error = Text(notice, "notice"); panel.Add(error);
            Action(panel, "Switch profile", () => ProfileResult(error, "select", ids[selected]), true);
            Action(panel, "Create profile", () => ProfileResult(error, "create", name.value));
            Action(panel, "Rename active profile", () => ProfileResult(error, "rename", name.value));
            var confirmed = new Toggle(L("Confirm deletion of the active profile and its preferences"));
            confirmed.AddToClassList("settings-field"); panel.Add(confirmed);
            var delete = new Button(() => ProfileResult(error, "delete")) { text = L("Delete active profile") };
            delete.AddToClassList("action"); delete.SetEnabled(false); panel.Add(delete);
            confirmed.SetEnabled(ids.Count > 1);
            confirmed.RegisterValueChangedCallback(e => delete.SetEnabled(e.newValue && ids.Count > 1));
            Action(panel, "Back", flow.BackToMenu);
        }

        /// <summary>Show a profile validation or I/O failure without destroying the current form.</summary>
        private void ProfileResult(Label error, string operation, string value = null)
        {
            string result = flow.ChangeProfile(operation, value);
            if (result != null) error.text = L(result);
        }

        /// <summary>Bind a localized option list by stable index, never by translated label.</summary>
        private static void Choice(VisualElement parent, string label, List<string> values, int index, System.Action<int> change, bool translate = true)
        {
            var choices = translate ? values.ConvertAll(v => L(v)) : values;
            var field = new DropdownField(L(label), choices, Mathf.Clamp(index, 0, choices.Count - 1));
            field.AddToClassList("settings-field"); parent.Add(field);
            field.RegisterValueChangedCallback(_ => { if (field.index >= 0) change(field.index); });
        }

        /// <summary>Bind a toggle to the draft only.</summary>
        private static void Flag(VisualElement parent, string label, bool value, System.Action<bool> change)
        {
            var field = new Toggle(L(label)) { value = value };
            field.AddToClassList("settings-field"); parent.Add(field);
            field.RegisterValueChangedCallback(e => change(e.newValue));
        }

        /// <summary>Bind a slider with an explicit readable value.</summary>
        private static void Range(VisualElement parent, string label, float min, float max, float value, System.Action<float> change, string suffix)
        {
            var field = new Slider(L(label), min, max) { value = value };
            field.AddToClassList("settings-field"); parent.Add(field);
            var amount = Text(Mathf.RoundToInt(value) + suffix, "muted"); parent.Add(amount);
            field.RegisterValueChangedCallback(e => { change(e.newValue); amount.text = Mathf.RoundToInt(e.newValue) + suffix; });
        }

        /// <summary>Localize shell text from the active profile, leaving diagnostics and names intact.</summary>
        private static string L(string value) => LocalText.Get(value, PreferenceRuntime.Polish);

        /// <summary>Warn about losing unsaved progress; put Cancel first for keyboard safety.</summary>
        private void Confirmation(VisualElement body)
        {
            var panel = Panel(body, flow.ConfirmationText, flow.ConfirmationDetail);
            Action(panel, "Cancel", flow.CancelConfirmation, true);
            Action(panel, "Confirm", flow.Confirm);
        }

        /// <summary>Display a boot or loading panel; the progress is supplied by the actual scene operation.</summary>
        private void Loading(VisualElement body, string message, bool showProgress)
        {
            var panel = Panel(body, "Age of Conquest", "Preparing the world");
            loadingLabel = Text(message, "copy");
            panel.Add(loadingLabel);
            if (!showProgress) return;
            var track = Element("progress-track");
            progressFill = Element("progress-fill");
            progressFill.style.width = Length.Percent(0);
            track.Add(progressFill);
            panel.Add(track);
            progressText = Text("0%", "muted");
            panel.Add(progressText);
            lastPercent = 0;
        }

        /// <summary>Create a styled panel and attach its heading and description.</summary>
        private static VisualElement Panel(VisualElement parent, string title, string description)
        {
            var panel = Element("panel");
            parent.Add(panel);
            panel.Add(Text(title, "screen-title"));
            panel.Add(Text(description, "copy"));
            panel.Add(Element("rule"));
            return panel;
        }

        /// <summary>Construct an actionable, keyboard-focusable control.</summary>
        private void Action(VisualElement parent, string label, System.Action callback, bool primary = false)
        {
            var button = new Button(callback) { text = L(label) };
            button.AddToClassList("action");
            if (primary) button.AddToClassList("primary");
            parent.Add(button);
            firstButton ??= button;
        }

        /// <summary>Show planned functionality without a misleading clickable action.</summary>
        private static void Disabled(VisualElement parent, string label)
        {
            var button = new Button { text = L(label) };
            button.AddToClassList("action");
            button.SetEnabled(false);
            parent.Add(button);
        }

        /// <summary>Create a generic styled container.</summary>
        private static VisualElement Element(string style)
        {
            var element = new VisualElement();
            element.AddToClassList(style);
            return element;
        }

        /// <summary>Create a styled noninteractive label.</summary>
        private static Label Text(string text, string style)
        {
            var label = new Label(L(text));
            label.AddToClassList(style);
            return label;
        }
    }
}
