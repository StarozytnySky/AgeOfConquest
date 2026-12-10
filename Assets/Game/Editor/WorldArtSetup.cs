using Aoc.Prototype;
using Aoc.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aoc.Editor
{
    /// <summary>Explicit, non-destructive creation and validation of the optional world art catalog.</summary>
    public static class WorldArtSetup
    {
        private const string Folder = "Assets/Resources";
        private const string Path = Folder + "/AocWorldArt.asset";

        /// <summary>Create an empty override catalog or select the existing catalog without modifying it.</summary>
        [MenuItem("Age of Conquest/Art/Open World Art Catalog")]
        public static void Open()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Edit the art catalog outside Play Mode.");
                return;
            }
            var catalog = AssetDatabase.LoadAssetAtPath<WorldArtCatalog>(Path);
            if (catalog == null)
            {
                if (AssetDatabase.LoadMainAssetAtPath(Path) != null)
                {
                    Debug.LogError("Catalog path is occupied: " + Path);
                    return;
                }
                if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "Resources");
                catalog = ScriptableObject.CreateInstance<WorldArtCatalog>();
                AssetDatabase.CreateAsset(catalog, Path);
                AssetDatabase.SaveAssets();
            }
            Selection.activeObject = catalog;
            EditorGUIUtility.PingObject(catalog);
        }

        /// <summary>Open a reproducible unsaved terrain showcase without changing gameplay scenes or build settings.</summary>
        [MenuItem("Age of Conquest/Art/Open Terrain Preview")]
        public static void OpenTerrainPreview()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            RenderPipelineSetup.Ensure();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var view = new GameObject("ART-03 Terrain Preview").AddComponent<PrototypeView>();
            view.Configure(Shader.Find("Universal Render Pipeline/Lit"));
            view.ConfigureWorldScale(2);
            view.ConfigureTerrain(1729, true, MapFamily.Continent, ForestDensity.Sparse, SettlementDensity.Classic);
            view.ConfigureFog(false);
            view.ConfigureEnvironment(WorldSeason.Summer, WeatherMode.Clear, false);
            Selection.activeGameObject = view.gameObject;
            Debug.Log("Terrain preview is unsaved. Press Play; change Season in the Inspector before Play to compare palettes.");
        }

        /// <summary>Open a dense woodland showcase without modifying saved game scenes.</summary>
        [MenuItem("Age of Conquest/Art/Open Vegetation Preview")]
        public static void OpenVegetationPreview()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            RenderPipelineSetup.Ensure();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var view = new GameObject("ART-04 Vegetation Preview").AddComponent<PrototypeView>();
            view.Configure(Shader.Find("Universal Render Pipeline/Lit"));
            view.ConfigureWorldScale(2);
            view.ConfigureTerrain(1729, true, MapFamily.Continent, ForestDensity.Dense, SettlementDensity.Classic);
            view.ConfigureFog(false);
            view.ConfigureEnvironment(WorldSeason.Summer, WeatherMode.Clear, false);
            Selection.activeGameObject = view.gameObject;
            Debug.Log("Vegetation preview is unsaved. Press Play; compare Season and strategic view, and use F7 for triangle counts.");
        }

        /// <summary>Validate configured overrides without generating geometry or altering the project.</summary>
        [MenuItem("Age of Conquest/Art/Validate World Art Catalog")]
        public static void Validate()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<WorldArtCatalog>(Path);
            if (catalog == null)
            {
                Debug.Log("No custom catalog configured; built-in art and prototype fallbacks remain active.");
                return;
            }
            var issues = catalog.Validate();
            foreach (string issue in issues) Debug.LogWarning("World art: " + issue, catalog);
            Debug.Log("World art catalog: " + issues.Count + " issue(s). Empty slots use fallbacks.", catalog);
        }
    }
}
