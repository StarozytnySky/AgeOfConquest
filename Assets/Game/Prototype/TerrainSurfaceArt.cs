using System;
using Aoc.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

using Unity.Scripting.LifecycleManagement;

namespace Aoc.Prototype
{
    /// <summary>One immutable presentation mask and shared PBR material for a generated world.</summary>
    internal sealed class TerrainSurfaceArt : IDisposable
    {
        [NoAutoStaticsCleanup] // Fixed texture layer lookup; no match state.
        private static readonly string[] Layers = { "Grass", "Earth", "Rock", "Snow" };
        public Material Material { get; }
        public bool IsClassic { get; }
        private readonly Texture2D mask;

        /// <summary>Own the per-match material and mask; source textures remain shared Resources assets.</summary>
        private TerrainSurfaceArt(Material material, Texture2D mask, bool classic = false)
        {
            Material = material;
            this.mask = mask;
            IsClassic = classic;
        }

        /// <summary>Encode independent rock and road coverage and main-road emphasis in linear channels.</summary>
        internal static Color32 Encode(TerrainSurface surface, RoadKind road)
        {
            if (surface == TerrainSurface.Water) return new Color32(0, 0, 0, 0);
            byte rock = surface == TerrainSurface.Rock ? (byte)255 : surface == TerrainSurface.Highland ? (byte)105 : (byte)0;
            byte earth = road == RoadKind.Main || road == RoadKind.Local ? (byte)255 : (byte)0;
            return new Color32(rock, earth, road == RoadKind.Main ? (byte)255 : (byte)0, 255);
        }

        /// <summary>Use globally aligned cell-center samples; Unity bilinear filtering blends adjacent categories.</summary>
        internal static Color32[] BuildMask(ProceduralTerrain terrain, WorldRoads roads)
        {
            var pixels = new Color32[terrain.Columns * terrain.Rows];
            for (int z = 0; z < terrain.Rows; z++)
            for (int x = 0; x < terrain.Columns; x++)
                pixels[z * terrain.Columns + x] = Encode(terrain.SurfaceAt(x, z), roads?.At(x, z) ?? RoadKind.None);
            return pixels;
        }

        /// <summary>Load the packaged textures once per match; fail closed to the existing material path.</summary>
        public static TerrainSurfaceArt TryCreate(ProceduralTerrain terrain, WorldRoads roads, WorldSeason season)
        {
            if (terrain == null || GraphicsSettings.currentRenderPipeline == null ||
                SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ||
                terrain.Columns > SystemInfo.maxTextureSize || terrain.Rows > SystemInfo.maxTextureSize) return null;
            var classic = TryCreateClassic(terrain, roads, season);
            if (classic != null) return classic;
            Shader shader = Resources.Load<Shader>("AocTerrainSurface");
            if (shader == null || !shader.isSupported) return null;
            var albedo = new Texture2D[Layers.Length];
            var surface = new Texture2D[Layers.Length];
            for (int i = 0; i < Layers.Length; i++)
            {
                albedo[i] = Resources.Load<Texture2D>("AocTerrain/" + Layers[i] + "_Albedo");
                surface[i] = Resources.Load<Texture2D>("AocTerrain/" + Layers[i] + "_Surface");
                if (albedo[i] == null || surface[i] == null) return null;
            }
            var texture = new Texture2D(terrain.Columns, terrain.Rows, TextureFormat.RGBA32, false, true)
            {
                name = "World terrain blend mask", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            texture.SetPixels32(BuildMask(terrain, roads));
            texture.Apply(false, true);
            var material = new Material(shader) { name = "Shared terrain PBR" };
            for (int i = 0; i < Layers.Length; i++)
            {
                material.SetTexture("_" + Layers[i] + "Albedo", albedo[i]);
                material.SetTexture("_" + Layers[i] + "Surface", surface[i]);
            }
            material.SetTexture("_BlendMask", texture);
            WorldLayout world = terrain.World;
            material.SetVector("_WorldBounds", new Vector4(-world.HalfWidth / 1000f, -world.HalfDepth / 1000f,
                500f / world.HalfWidth, 500f / world.HalfDepth));
            material.SetFloat("_Season", (int)season);
            return new TerrainSurfaceArt(material, texture);
        }

        [NoAutoStaticsCleanup] // Fixed texture layer lookup; no match state.
        internal static readonly string[] ClassicLayers = { "Grass", "Meadow", "DryGrass", "Earth", "Rock", "Sand", "Road", "Snow" };

        /// <summary>Use the classic diffuse layer pack before the legacy PBR fallback.</summary>
        private static TerrainSurfaceArt TryCreateClassic(ProceduralTerrain terrain, WorldRoads roads, WorldSeason season)
        {
            Shader shader = Resources.Load<Shader>("AocClassicTerrain");
            if (shader == null || !shader.isSupported) return null;
            var textures = new Texture2D[ClassicLayers.Length];
            for (int i = 0; i < textures.Length; i++)
            {
                textures[i] = Resources.Load<Texture2D>("AocClassicTerrain/" + ClassicLayers[i]);
                if (textures[i] == null) return null;
            }
            var texture = new Texture2D(terrain.Columns, terrain.Rows, TextureFormat.RGBA32, false, true)
            {
                name = "Classic terrain blend mask", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            texture.SetPixels32(BuildMask(terrain, roads));
            texture.Apply(false, true);
            var material = new Material(shader) { name = "Shared classic terrain" };
            for (int i = 0; i < textures.Length; i++) material.SetTexture("_" + ClassicLayers[i], textures[i]);
            material.SetTexture("_BlendMask", texture);
            WorldLayout world = terrain.World;
            material.SetVector("_WorldBounds", new Vector4(-world.HalfWidth / 1000f, -world.HalfDepth / 1000f,
                500f / world.HalfWidth, 500f / world.HalfDepth));
            material.SetFloat("_Season", (int)season);
            return new TerrainSurfaceArt(material, texture, true);
        }

        /// <summary>Apply time-of-day lighting without changing the authored material colors.</summary>
        public void SetLight(float light)
        {
            if (IsClassic) Material.SetFloat("_EnvironmentLight", light);
        }

        /// <summary>Release match-owned GPU objects without unloading shared source assets.</summary>
        public void Dispose()
        {
            UnityEngine.Object.Destroy(Material);
            UnityEngine.Object.Destroy(mask);
        }
    }
}
