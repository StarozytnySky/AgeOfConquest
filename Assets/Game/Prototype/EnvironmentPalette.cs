using Aoc.Simulation;
using UnityEngine;

using Unity.Scripting.LifecycleManagement;

namespace Aoc.Prototype
{
    /// <summary>Shared seasonal colors and optional animation uniforms, never part of game rules.</summary>
    internal static class EnvironmentPalette
    {
        [NoAutoStaticsCleanup] // Read-only seasonal palette; no match state.
        private static readonly Color[][] Ground = {
            new[] { C(.32f,.48f,.25f), C(.46f,.52f,.30f), C(.47f,.44f,.38f) },
            new[] { C(.27f,.37f,.24f), C(.40f,.43f,.27f), C(.47f,.44f,.38f) },
            new[] { C(.43f,.39f,.21f), C(.52f,.46f,.30f), C(.49f,.43f,.36f) },
            new[] { C(.79f,.84f,.87f), C(.70f,.77f,.81f), C(.61f,.65f,.68f) }
        };
        [NoAutoStaticsCleanup] // Read-only seasonal palette; no match state.
        private static readonly Color[][] Plants = {
            new[] { C(.32f,.53f,.18f), C(.16f,.34f,.19f), C(.48f,.61f,.23f), C(.40f,.54f,.20f), C(.54f,.68f,.27f), C(.32f,.22f,.12f), C(.25f,.44f,.16f) },
            new[] { C(.22f,.39f,.13f), C(.13f,.29f,.19f), C(.42f,.52f,.18f), C(.33f,.45f,.16f), C(.51f,.56f,.27f), C(.32f,.22f,.12f), C(.19f,.32f,.13f) },
            new[] { C(.74f,.37f,.12f), C(.17f,.31f,.20f), C(.66f,.52f,.16f), C(.54f,.36f,.15f), C(.61f,.47f,.25f), C(.34f,.23f,.13f), C(.57f,.36f,.13f) },
            new[] { C(.73f,.80f,.82f), C(.29f,.43f,.37f), C(.69f,.76f,.80f), C(.66f,.72f,.73f), C(.72f,.77f,.79f), C(.36f,.29f,.24f), C(.57f,.65f,.65f) }
        };

        /// <summary>Create an opaque RGB palette entry.</summary>
        private static Color C(float r, float g, float b) => new Color(r, g, b, 1);
        /// <summary>Return the ground tint for a validated season and terrain material index.</summary>
        public static Color GroundColor(WorldSeason season, int kind) => Ground[(int)season][kind];
        /// <summary>Return a species or strategic canopy tint for a validated season.</summary>
        public static Color PlantColor(WorldSeason season, int kind) => Plants[(int)season][kind];
        /// <summary>Create an animated material with a conservative static fallback.</summary>
        public static Material CreateAnimated(Material template, Color color, float mode, bool instancing)
        {
            Shader shader = Resources.Load<Shader>("AocEnvironmentSurface");
            bool animated = shader != null && shader.isSupported;
            var material = animated ? new Material(shader) : new Material(template);
            material.color = color; material.enableInstancing = instancing;
            if (animated) material.SetFloat("_Mode", mode);
            return material;
        }
        /// <summary>Apply shared uniforms only to the custom surface shader, never to fallback materials.</summary>
        public static void Animate(Material material, float phase, float strength, float light)
        {
            if (material == null || !material.HasProperty("_EnvironmentPhase")) return;
            material.SetFloat("_EnvironmentPhase", phase);
            material.SetFloat("_EffectStrength", strength);
            material.SetFloat("_EnvironmentLight", light);
        }
    }
}
