using Aoc.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aoc.Editor
{
    /// <summary>Open an isolated original HUD comparison without bundling its textures.</summary>
    internal static class ClassicHudComparisonSetup
    {
        /// <summary>Create an unsaved preview scene after respecting other unsaved work.</summary>
        [MenuItem("Age of Conquest/Classic HUD Comparison")]
        private static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var root = new GameObject("CK HUD comparison");
            root.AddComponent<ClassicHudComparison>();
            var camera = new GameObject("Gallery camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.075f,.08f,.09f);
            Selection.activeGameObject = root;
        }
    }
}
