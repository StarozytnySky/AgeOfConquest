using System;
using System.Collections.Generic;
using System.IO;
using Aoc.Frontend;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Aoc.Editor
{
    /// <summary>Create the entry scene and retained UI assets through Unity's serializer.</summary>
    public static class FrontendSetup
    {
        private const string UiFolder = "Assets/Game/Frontend/UI";
        private const string PanelPath = "Assets/Settings/AocFrontendPanel.asset";

        /// <summary>Prepare both runtime scenes for the game, build or automated Play Mode suite.</summary>
        [MenuItem("Age of Conquest/Prepare Game Scenes")]
        public static void PrepareFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) PrepareGameScenes();
        }

        /// <summary>Batch-safe entry point that creates missing assets, validates existing scenes and orders build scenes.</summary>
        public static void PrepareGameScenes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Prepare game scenes outside Play Mode.");
            PrototypeSetup.EnsureScene();
            var panel = PreparePanel();
            var style = AssetDatabase.LoadAssetAtPath<StyleSheet>(UiFolder + "/GameShell.uss");
            if (style == null) throw new InvalidOperationException("Frontend style sheet failed to import.");
            if (!File.Exists(GameShell.FrontendScenePath)) CreateFrontend(panel, style);
            else ValidateFrontend();
            RegisterBuildScenes();
            PlayerSettings.productName = "AgeOfConquest";
            PlayerSettings.bundleVersion = PlayerBuildManifest.ReadVersion();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Open the entry scene rather than the direct development battlefield.</summary>
        [MenuItem("Age of Conquest/Open Main Menu")]
        public static void OpenMainMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            PrepareGameScenes();
            EditorSceneManager.OpenScene(GameShell.FrontendScenePath, OpenSceneMode.Single);
        }

        /// <summary>Start the complete player flow from Rider without altering the direct prototype profile.</summary>
        public static void PlayFromCommandLine()
        {
            if (Application.isBatchMode) throw new InvalidOperationException("Interactive Play Mode is required.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            PrepareGameScenes();
            EditorSceneManager.OpenScene(GameShell.FrontendScenePath, OpenSceneMode.Single);
            EditorApplication.delayCall += EnterPlayMode;
        }

        /// <summary>Enter Play Mode only if the expected entry scene is still active.</summary>
        private static void EnterPlayMode()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && SceneManager.GetActiveScene().path == GameShell.FrontendScenePath)
                EditorApplication.EnterPlaymode();
        }

        /// <summary>Create a persistent, explicitly themed panel that scales to desktop resolutions.</summary>
        private static PanelSettings PreparePanel()
        {
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(UiFolder + "/AocTheme.tss");
            if (theme == null) throw new InvalidOperationException("Frontend theme failed to import.");
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (panel == null)
            {
                if (AssetDatabase.LoadMainAssetAtPath(PanelPath) != null)
                    throw new InvalidOperationException("Unexpected asset at " + PanelPath);
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.themeStyleSheet = theme;
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panel.referenceResolution = new Vector2Int(1280, 720);
                panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                panel.match = .5f;
                panel.sortingOrder = 100;
                AssetDatabase.CreateAsset(panel, PanelPath);
            }
            else if (panel.themeStyleSheet == null)
                throw new InvalidOperationException("Existing frontend panel has no theme. Assign AocTheme.tss.");
            return panel;
        }

        /// <summary>Generate a menu camera and UI root; do not overwrite any user-authored scene.</summary>
        private static void CreateFrontend(PanelSettings panel, StyleSheet style)
        {
            Scene previous = SceneManager.GetActiveScene();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var camera = new GameObject("Frontend Camera").AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.07f, .10f, .10f);
                camera.cullingMask = 0;
                camera.depth = -100;
                var root = new GameObject("Game Shell");
                var document = root.AddComponent<UIDocument>();
                document.panelSettings = panel;
                root.AddComponent<GameShell>().Configure(style, camera);
                if (!EditorSceneManager.SaveScene(scene, GameShell.FrontendScenePath))
                    throw new IOException("Unable to save the frontend scene.");
            }
            finally
            {
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>Check an existing scene without rewriting it or discarding local scene edits.</summary>
        private static void ValidateFrontend()
        {
            Scene scene = SceneManager.GetSceneByPath(GameShell.FrontendScenePath);
            bool opened = !scene.isLoaded;
            Scene previous = SceneManager.GetActiveScene();
            if (opened) scene = EditorSceneManager.OpenScene(GameShell.FrontendScenePath, OpenSceneMode.Additive);
            try
            {
                int count = 0;
                GameShell shell = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                    foreach (GameShell candidate in root.GetComponentsInChildren<GameShell>(true))
                    {
                        shell = candidate;
                        count++;
                    }
                if (count != 1 || shell == null || !shell.IsConfigured || !shell.gameObject.activeInHierarchy || !shell.enabled)
                    throw new InvalidOperationException("Existing frontend scene must contain one active, configured GameShell. Fix the scene or regenerate it after backing it up.");
            }
            finally
            {
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>Ensure the entry scene is index zero; preserve unrelated registered scenes and their enabled flags.</summary>
        private static void RegisterBuildScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(GameShell.FrontendScenePath, true),
                new EditorBuildSettingsScene(GameShell.MatchScenePath, true)
            };
            foreach (var scene in EditorBuildSettings.scenes)
                if (scene.path != GameShell.FrontendScenePath && scene.path != GameShell.MatchScenePath) scenes.Add(scene);
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
