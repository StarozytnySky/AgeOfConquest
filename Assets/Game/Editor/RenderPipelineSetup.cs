using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Aoc.Editor
{
    /// <summary>Generate project-local URP assets using Unity's own serialization, not hand-written YAML.</summary>
    public static class RenderPipelineSetup
    {
        private const string SettingsFolder = "Assets/Settings";
        private const string RendererPath = SettingsFolder + "/AocUniversalRenderer.asset";
        private const string PipelinePath = SettingsFolder + "/AocUniversalPipeline.asset";
        private const string MaterialPath = "Assets/Resources/AocPrototypeMaterial.mat";

        /// <summary>Create or reuse the URP baseline and retain a Lit shader through a Resources asset.</summary>
        [MenuItem("Age of Conquest/Setup Universal Render Pipeline")]
        public static void Ensure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Configure the render pipeline outside Play Mode.");

            if (GraphicsSettings.defaultRenderPipeline != null &&
                !(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset))
                throw new InvalidOperationException("A non-URP default render pipeline is assigned. Change it explicitly in Graphics settings.");

            // Do not silently overwrite an existing quality-level override.
            if (QualitySettings.renderPipeline != null &&
                !(QualitySettings.renderPipeline is UniversalRenderPipelineAsset))
                throw new InvalidOperationException("The active quality level overrides URP. Review Project Settings > Quality.");

            EnsureFolder(SettingsFolder, "Settings");
            EnsureFolder("Assets/Resources", "Resources");

            if (GraphicsSettings.defaultRenderPipeline == null)
            {
                var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
                if (pipeline == null)
                {
                    EnsureUnusedPath(PipelinePath);
                    var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
                    if (renderer == null)
                    {
                        EnsureUnusedPath(RendererPath);
                        renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                        AssetDatabase.CreateAsset(renderer, RendererPath);
                    }

                    pipeline = UniversalRenderPipelineAsset.Create(renderer);
                    AssetDatabase.CreateAsset(pipeline, PipelinePath);
                }
                GraphicsSettings.defaultRenderPipeline = pipeline;
            }

            // Upgrade only our generated renderer, leaving custom renderer assets untouched.
            var projectRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (projectRenderer != null)
            {
                var serialized = new SerializedObject(projectRenderer);
                var mode = serialized.FindProperty("m_RenderingMode");
                if (mode != null && mode.propertyType == SerializedPropertyType.Enum &&
                    mode.enumValueIndex >= 0 && mode.enumValueIndex < mode.enumNames.Length &&
                    mode.enumNames[mode.enumValueIndex] == "Forward" &&
                    Array.IndexOf(mode.enumNames, "ForwardPlus") >= 0)
                {
                    mode.enumValueIndex = Array.IndexOf(mode.enumNames, "ForwardPlus");
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(projectRenderer);
                }
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new InvalidOperationException("URP Lit shader is missing. Check Unity's package import.");
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                EnsureUnusedPath(MaterialPath);
                AssetDatabase.CreateAsset(new Material(shader), MaterialPath);
            }
            else if (material.shader != shader)
                throw new InvalidOperationException("The existing AocPrototypeMaterial uses a different shader.");

            AssetDatabase.SaveAssets();
        }

        /// <summary>Reject an occupied path rather than overwriting an unrelated asset.</summary>
        private static void EnsureUnusedPath(string path)
        {
            if (AssetDatabase.LoadMainAssetAtPath(path) != null)
                throw new InvalidOperationException("Unexpected asset at " + path);
        }

        /// <summary>Create a top-level Assets folder only when it is missing.</summary>
        private static void EnsureFolder(string path, string name)
        {
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder("Assets", name);
        }
    }
}
