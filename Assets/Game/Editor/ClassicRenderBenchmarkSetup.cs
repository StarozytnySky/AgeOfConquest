using System.IO;
using Aoc.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aoc.Editor
{
    /// <summary>Open a repeatable, unsaved full-world benchmark with the actual classic sprite renderer.</summary>
    internal sealed class ClassicRenderBenchmarkSetup : EditorWindow
    {
        private int units = 20000;
        private bool localArt = true, fog = true, optimizedAtlases = true;

        [MenuItem("Age of Conquest/Benchmarks/Classic Rendering (CK-12.12)")]
        private static void Open() => GetWindow<ClassicRenderBenchmarkSetup>("Classic Rendering");

        /// <summary>Configure the workload without modifying the normal game scenes.</summary>
        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Real living units across a generated Huge world (seed 1729), mixed Gaul/Roman roster, normal simulation, Burst movement, classic renderer. Keep the camera still for the automatic sample; repeat with the same Game view resolution.",MessageType.Info);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                units = EditorGUILayout.IntPopup("Living units at start",units,new[]{"5,000","10,000","20,000","50,000"},new[]{5000,10000,20000,50000});
                localArt = EditorGUILayout.Toggle("Local original packs",localArt);
                fog = EditorGUILayout.Toggle("Fog of war",fog);
                using (new EditorGUI.DisabledScope(!localArt))
                    optimizedAtlases = EditorGUILayout.Toggle("Async loading / R8 shadows",optimizedAtlases);
                if (GUILayout.Button("Open benchmark fixture")) OpenFixture();
            }
            EditorGUILayout.HelpBox("Press Play. After 120–900 warmup frames and 300 sampled tactical frames, a CSV and TXT report are written. No FPS target is assumed; live count, visible sprites, fallback and pending atlases are separate measurements.",MessageType.None);
            if (GUILayout.Button("Open benchmark report folder"))
            {
                string path = Path.Combine(Application.persistentDataPath,"Benchmarks");
                Directory.CreateDirectory(path); EditorUtility.RevealInFinder(path);
            }
        }

        /// <summary>Create an unsaved fixture to avoid overwriting the prototype scene.</summary>
        private void OpenFixture()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            RenderPipelineSetup.Ensure();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var view = new GameObject("Classic rendering benchmark").AddComponent<PrototypeView>();
            view.Configure(Shader.Find("Universal Render Pipeline/Lit"));
            view.ConfigureClassicRenderBenchmark(units,localArt,fog,optimizedAtlases);
            Selection.activeGameObject = view.gameObject;
        }
    }
}
