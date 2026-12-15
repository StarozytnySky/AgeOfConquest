using System;
using UnityEngine;

using Unity.Scripting.LifecycleManagement;

namespace Aoc.Prototype
{
    /// <summary>Local presentation preferences, never part of authoritative match state.</summary>
    [Serializable]
    public sealed class GamePreferences
    {
        public string language = "en";
        public int width, height;
        public int displayMode = -1; // -1: inherit, 0: windowed, 1: borderless, 2: exclusive
        public int quality = -1;
        public int frameLimit = 60;
        public bool vsync;
        public float masterVolume = 1f;
        public bool muted;
        public bool muteMenuMusic; // False also preserves the default for older profiles.
        public int menuMusicVolumePercent = 65; // Zero in legacy JSON means default, mute is independent.
        public bool reduceMenuMotion;
        public float panSpeed = 1f, zoomSpeed = 1f;
        public bool edgePan;
        public int panKeys; // 0: both, 1: WASD, 2: arrows
        public bool invertZoom;
        public bool reduceEnvironmentEffects; // False preserves effects for existing profiles.
        public bool brightEnvironment;
        public bool hideEnemyHealthBars; // Visible enemies are included by default.
        public bool recruitmentProgressBars = true;
        public int gameSpeedPercent = 100;
        public bool localClassicTerrain; // Applies to the next match.
        public bool localCursorPreview; // Opt-in source cursors; IDC role mapping remains provisional.
        public bool localFontPreview; // Opt-in source AAF title font; exact APF binding is unresolved.
        public bool localCameraProfile; // Optional measured camera profile, next match.
        public bool localWorldPreview; // Opt-in consolidated experimental world graphics, next match.

        /// <summary>Copy editable values without sharing a live profile object.</summary>
        public GamePreferences Copy() => (GamePreferences)MemberwiseClone();

        /// <summary>Normalize disk data against the supported choices and actual Unity quality levels.</summary>
        public void Normalize(int qualityCount)
        {
            language = language == "pl" ? "pl" : "en";
            if (!SupportedResolution(width, height)) { width = 0; height = 0; }
            if (displayMode < -1 || displayMode > 2) displayMode = -1;
            if (quality < -1 || quality >= qualityCount) quality = -1;
            if (frameLimit != 30 && frameLimit != 60 && frameLimit != 120 && frameLimit != 144 && frameLimit != -1) frameLimit = 60;
            masterVolume = FiniteClamp(masterVolume, 0, 1, 1);
            menuMusicVolumePercent = menuMusicVolumePercent == 0 ? 65 : Mathf.Clamp(menuMusicVolumePercent, 1, 100);
            panSpeed = FiniteClamp(panSpeed, .25f, 3f, 1);
            zoomSpeed = FiniteClamp(zoomSpeed, .25f, 3f, 1);
            if (panKeys < 0 || panKeys > 2) panKeys = 0;
            gameSpeedPercent = NormalizeGameSpeed(gameSpeedPercent);
        }

        /// <summary>Keep fixed simulation ticks; only wall-clock playback cadence changes.</summary>
        public static int NormalizeGameSpeed(int value) => value == 50 || value == 75 || value == 100 ||
            value == 125 || value == 150 || value == 200 ? value : 100;

        internal static int StepGameSpeed(int value, bool faster)
        {
            value = NormalizeGameSpeed(value);
            if (faster) return value == 150 ? 200 : value >= 200 ? 200 : value+25;
            return value == 200 ? 150 : value <= 50 ? 50 : value-25;
        }

        /// <summary>Restrict persisted resolutions to a bounded list of desktop presets.</summary>
        public static bool SupportedResolution(int w, int h) => (w == 0 && h == 0) ||
            (w == 1024 && h == 768) || (w == 1280 && h == 960) || (w == 1600 && h == 1200) ||
            (w == 1280 && h == 720) || (w == 1600 && h == 900) || (w == 1920 && h == 1080) ||
            (w == 2560 && h == 1440) || (w == 3840 && h == 2160) ||
            (w == 2560 && h == 1080) || (w == 3440 && h == 1440);

        /// <summary>Reject non-finite numeric values before clamping.</summary>
        private static float FiniteClamp(float value, float min, float max, float fallback) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, min, max);
    }

    /// <summary>Apply local settings to Unity; the direct developer prototype remains independent.</summary>
    [NoAutoStaticsCleanup] // Reset explicitly at SubsystemRegistration.
    public static class PreferenceRuntime
    {
        private static GamePreferences current = new GamePreferences();
        private static int initialQuality;
        private static bool initialized;
        public static GamePreferences Current => current.Copy();
        public static bool Polish => current.language == "pl";

        /// <summary>Reset static state when entering Play Mode, including with domain reload disabled.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            current = new GamePreferences();
            initialQuality = 0;
            initialized = false;
        }

        /// <summary>Capture the baseline quality level before the first profile applies changes.</summary>
        public static void Initialize()
        {
            if (initialized) return;
            initialQuality = QualitySettings.GetQualityLevel();
            initialized = true;
        }

        /// <summary>Apply quality, frame pacing, audio and optionally display settings.</summary>
        public static void Apply(GamePreferences preferences, bool display, bool honorLaunchOverrides)
        {
            Initialize();
            current = preferences.Copy();
            current.Normalize(QualitySettings.names.Length);
            int level = current.quality < 0 ? initialQuality : current.quality;
            if (level >= 0 && level < QualitySettings.names.Length && QualitySettings.GetQualityLevel() != level)
                QualitySettings.SetQualityLevel(level, true);
            QualitySettings.vSyncCount = current.vsync ? 1 : 0;
            ApplyFrameLimit();
            AudioListener.volume = current.muted ? 0f : current.masterVolume;
            if (!display || Application.isEditor || Application.isBatchMode) return;
            string[] args = Environment.GetCommandLineArgs();
            bool resolutionOverride = honorLaunchOverrides && (HasArgument(args, "-screen-width") || HasArgument(args, "-screen-height"));
            bool modeOverride = honorLaunchOverrides && (HasArgument(args, "-screen-fullscreen") || HasArgument(args, "-window-mode"));
            bool setResolution = !resolutionOverride && current.width > 0;
            bool setMode = !modeOverride && current.displayMode >= 0;
            if (!setResolution && !setMode) return;
            FullScreenMode mode = setMode ? (current.displayMode == 0 ? FullScreenMode.Windowed :
                current.displayMode == 1 ? FullScreenMode.FullScreenWindow : FullScreenMode.ExclusiveFullScreen) : Screen.fullScreenMode;
            Screen.SetResolution(setResolution ? current.width : Screen.width, setResolution ? current.height : Screen.height, mode);
        }

        /// <summary>Restore the selected cap after match lifecycle transitions.</summary>
        public static void ApplyFrameLimit() => Application.targetFrameRate = current.frameLimit;

        /// <summary>Check Unity command-line arguments without interpreting arbitrary input.</summary>
        private static bool HasArgument(string[] args, string name) => Array.Exists(args, a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));
    }
}
