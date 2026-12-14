using System.IO;
using Aoc.Prototype;
using Aoc.Frontend;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aoc.Editor
{
    /// <summary>Creates a reproducible sandbox scene without hand-authored serialized Unity objects.</summary>
    public static class PrototypeSetup
    {
        public const string ScenePath = GameShell.MatchScenePath;

        [MenuItem("Age of Conquest/Open Prototype")]
        public static void OpenPrototype()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EnsureScene();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        /// <summary>Open the prototype and enter Play Mode when invoked by the development launcher.</summary>
        public static void PlayFromCommandLine()
        {
            if (Application.isBatchMode)
                throw new System.InvalidOperationException("Play Mode requires the interactive Unity Editor.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            EnsureScene();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorApplication.delayCall += EnterPrototypePlayMode;
        }

        /// <summary>Start the game after the editor finishes opening the scene.</summary>
        private static void EnterPrototypePlayMode()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                SceneManager.GetActiveScene().path == ScenePath)
                EditorApplication.EnterPlaymode();
        }

        /// <summary>Ensure the URP assets and initial scene exist without overwriting an existing scene.</summary>
        internal static void EnsureScene()
        {
            PlayerSettings.bundleVersion = PlayerBuildManifest.ReadVersion();
            RenderPipelineSetup.Ensure();
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/Scenes");
                AssetDatabase.Refresh();
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) throw new System.InvalidOperationException("URP Lit shader not found.");
                new GameObject("Age of Conquest").AddComponent<PrototypeView>().Configure(shader);
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new IOException("Unable to save the prototype scene.");
            }
            // This is a new independent project, so the prototype is its initial build scene.
            if (EditorBuildSettings.scenes.Length == 0)
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Age of Conquest/Build Windows Game")]
        public static void BuildWindows()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildWindowsFromCommandLine();
        }

        /// <summary>Build a Windows player without interactive save dialogs; throws on build failure.</summary>
        public static void BuildWindowsFromCommandLine()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new System.InvalidOperationException("Windows Build Support is not installed.");
            FrontendSetup.PrepareGameScenes();
            string requestedOutput = System.Environment.GetEnvironmentVariable("AOC_ACCEPTANCE_BUILD_OUTPUT");
            string output = string.IsNullOrWhiteSpace(requestedOutput) ? "Builds/Windows" : Path.GetFullPath(requestedOutput);
            if (!string.IsNullOrWhiteSpace(requestedOutput) && Directory.Exists(output) && Directory.GetFileSystemEntries(output).Length != 0)
                throw new System.InvalidOperationException("Acceptance build directory must be empty: " + output);
            Directory.CreateDirectory(output);
            string manifest = Path.Combine(output, PlayerBuildManifest.FileName);
            if (File.Exists(manifest)) File.Delete(manifest);
            string version = PlayerBuildManifest.ReadVersion();
            PlayerSettings.productName = "AgeOfConquest";
            PlayerSettings.bundleVersion = version;
            var report = BuildPipeline.BuildPlayer(new[] { GameShell.FrontendScenePath, ScenePath },
                Path.Combine(output, "AgeOfConquest.exe"), BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.InvalidOperationException("Windows build failed: " + report.summary.result);
            PlayerBuildManifest.Write(output, version);
        }
    }
}
