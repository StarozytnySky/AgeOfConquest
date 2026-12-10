using Aoc.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aoc.Editor
{
    /// <summary>Open an isolated, unsaved terrain comparison scene with no original assets embedded.</summary>
    internal static class ClassicTerrainComparisonSetup
    {
        [MenuItem("Age of Conquest/Classic Terrain Comparison")]
        private static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("CK terrain comparison");
            root.AddComponent<ClassicTerrainComparison>();
            Selection.activeGameObject = root;
        }
    }
}
