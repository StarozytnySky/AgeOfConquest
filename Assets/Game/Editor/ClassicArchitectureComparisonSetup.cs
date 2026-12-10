using Aoc.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aoc.Editor
{
    /// <summary>Open an isolated local architecture gallery without embedding original art.</summary>
    internal static class ClassicArchitectureComparisonSetup
    {
        /// <summary>Create an unsaved developer scene after respecting existing unsaved work.</summary>
        [MenuItem("Age of Conquest/Classic Architecture Comparison")]
        private static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("CK architecture comparison");
            root.AddComponent<ClassicArchitectureComparison>();
            var camera = new GameObject("Gallery camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.075f, .08f, .09f);
            Selection.activeGameObject = root;
        }
    }
}
