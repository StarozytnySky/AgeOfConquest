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
        private readonly Texture2D mask, waterMask;
        private Texture2D streetMask;
        private readonly bool native;
        internal bool NativeLightPreview { get; private set; }
        internal bool NativeShorePreview { get; private set; }
        internal bool NativeLightMap { get; private set; }
        internal bool NativeSeamPreview { get; private set; }
        private readonly LocalClassicTerrainPack localPack;
        public bool IsLocalClassic => localPack != null;
        internal bool HasAnimatedLocalWater => localPack?.HasAnimatedWater == true;

        /// <summary>Own the per-match material and mask; source textures remain shared Resources assets.</summary>
        private TerrainSurfaceArt(Material material, Texture2D mask, bool classic = false, LocalClassicTerrainPack localPack = null, Texture2D waterMask = null, bool native = false)
        {
            Material = material;
            this.mask = mask;
            this.waterMask = waterMask;
            IsClassic = classic;
            this.localPack = localPack;
            this.native = native;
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
            var streets = ClassicTerrainCorners.TownStreets(terrain);
            var pixels = new Color32[terrain.Columns * terrain.Rows];
            for (int z = 0; z < terrain.Rows; z++)
            for (int x = 0; x < terrain.Columns; x++)
                pixels[z * terrain.Columns + x] = Encode(terrain.SurfaceAt(x, z), streets != null && streets[z * terrain.Columns + x] != RoadKind.None
                    ? streets[z * terrain.Columns + x] : (roads?.At(x, z) ?? RoadKind.None));
            return pixels;
        }

        /// <summary>Load the packaged textures once per match; fail closed to the existing material path.</summary>
        public static TerrainSurfaceArt TryCreate(ProceduralTerrain terrain, WorldRoads roads, WorldSeason season, bool useLocalClassic = false, bool allowPackaged = true)
        {
            if (terrain == null || GraphicsSettings.currentRenderPipeline == null ||
                SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ||
                terrain.Columns > SystemInfo.maxTextureSize || terrain.Rows > SystemInfo.maxTextureSize) return null;
            if (terrain.NativeAssembly != null) return TryCreateNative(terrain.NativeAssembly,season);
            if (useLocalClassic)
            {
                var local = TryCreateLocal(terrain, roads, season);
                if (local != null) return local;
            }
            if (!allowPackaged) return null;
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

        /// <summary>Use the actual native terrain ID lattice with the existing local texture pack.
        /// Native transition and lighting semantics remain open.</summary>
        private static TerrainSurfaceArt TryCreateNative(NativeWorldAssembly assembly,WorldSeason season)
        {
            var grid=assembly.Source.Grid(NativeGridLayer.Terrain);
            if (grid.Columns+1>SystemInfo.maxTextureSize||grid.Rows+1>SystemInfo.maxTextureSize) return null;
            var pack=LocalClassicTerrainPack.TryLoad(season, authored: true);
            if (pack==null) return null;
            Texture2D corners=null; Material material=null;
            try
            {
                corners=ClassicTerrainCorners.CreateTexture(grid.Columns+1,grid.Rows+1,
                    ClassicTerrainCorners.BuildNative(grid));
                float step=2f*assembly.World.HalfWidth/1000f/grid.Columns;
                material=pack.CreateMaterial(corners,new Vector2(-assembly.World.HalfWidth/1000f-step*.5f,
                    -assembly.World.HalfDepth/1000f-step*.5f),step);
                if (material==null) throw new InvalidOperationException("Native terrain shader is unavailable.");
                // Each native 64-unit terrain cell spans one metre in the authored world.
                material.SetVector("_TexelDensity", new Vector4(64f,46f,0f,0f));
                return new TerrainSurfaceArt(material,corners,true,pack,native: true);
            }
            catch
            {
                if (material!=null) UnityEngine.Object.Destroy(material);
                if (corners!=null) UnityEngine.Object.Destroy(corners);
                pack.Dispose(); throw;
            }
        }

        /// <summary>Load the optional local original terrain without changing gameplay cells or geometry.</summary>
        /// <summary>Rasterize each original 64-unit road square on the rotated map at half-meter resolution.</summary>
        private static Texture2D CreateStreetMask(ProceduralTerrain terrain)
        {
            const int pitch = 500, extent = 64 * GeneratedSettlementLayout.SourceScale;
            int w = terrain.Columns * 4, h = terrain.Rows * 4;
            var pixels = new Color32[w * h];
            for (int i = 0; i < terrain.Settlements.Count; i++)
            {
                var site = terrain.Settlements.At(i);
                if (!Match.IsTownHall(site.Kind)) continue;
                int variant = terrain.World.TownVariant(site);
                Color32 color = (variant & 1) == 0 ? new Color32(255,0,0,255) : new Color32(0,255,0,255);
                foreach (var sample in GeneratedSettlementLayout.StreetSamples(site.Position, variant))
                {
                    int cx = sample.X + terrain.World.HalfWidth, cz = sample.Z + terrain.World.HalfDepth;
                    for (int z = cz / pitch - 2; z <= cz / pitch + 2; z++)
                    for (int x = cx / pitch - 2; x <= cx / pitch + 2; x++)
                    {
                        if ((uint)x >= w || (uint)z >= h) continue;
                        if (Math.Abs(x * pitch + pitch/2 - cx) + Math.Abs(z * pitch + pitch/2 - cz) <= extent)
                            pixels[z*w+x] = color;
                    }
                }
            }
            var texture = new Texture2D(w,h,TextureFormat.RGBA32,false,true)
                { name = "Scenario streets", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return texture;
        }

        private static TerrainSurfaceArt TryCreateLocal(ProceduralTerrain terrain, WorldRoads roads, WorldSeason season)
        {
            if (terrain.Columns + 1 > SystemInfo.maxTextureSize || terrain.Rows + 1 > SystemInfo.maxTextureSize) return null;
            var pack = LocalClassicTerrainPack.TryLoad(season);
            if (pack == null) return null;
            Texture2D corners = null, waterCorners = null, streets = null;
            Material material = null;
            try
            {
                corners = ClassicTerrainCorners.CreateTexture(terrain.Columns + 1, terrain.Rows + 1,
                    ClassicTerrainCorners.Build(terrain, roads, false));
                waterCorners = ClassicTerrainCorners.CreateTexture(terrain.Columns + 1, terrain.Rows + 1,
                    ClassicTerrainCorners.BuildWater(terrain));
                float step = ProceduralTerrain.Step / 1000f;
                material = pack.CreateMaterial(corners, new Vector2(-terrain.World.HalfWidth / 1000f - step * .5f,
                    -terrain.World.HalfDepth / 1000f - step * .5f), step);
                if (material == null) throw new InvalidOperationException("Local terrain shader is unavailable.");
                if (terrain.World.ClassicTowns && terrain.Settlements.PlannedStarts)
                {
                    streets = CreateStreetMask(terrain);
                    material.SetTexture("_TownRoads", streets);
                    material.SetVector("_TownRoadUV", new Vector4(500f/terrain.World.HalfWidth,500f/terrain.World.HalfDepth,0,0));
                }
                return new TerrainSurfaceArt(material, corners, true, pack, waterCorners) { streetMask = streets };
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException || ex is UnityException)
            {
                if (material != null) UnityEngine.Object.Destroy(material);
                if (corners != null) UnityEngine.Object.Destroy(corners);
                if (waterCorners != null) UnityEngine.Object.Destroy(waterCorners);
                if (streets != null) UnityEngine.Object.Destroy(streets);
                pack.Dispose();
                Debug.LogWarning("Local terrain material unavailable; using packaged art. " + ex.Message);
                return null;
            }
        }

        /// <summary>Create one water material with the same local pack; the caller owns the material.</summary>
        internal Material CreateLocalWater(bool deep)
        {
            if (!IsLocalClassic) return null;
            var material = new Material(Material) { name = deep ? "Local CK deep water" : "Local CK shallow water" };
            material.SetFloat("_WaterMode", deep ? 2f : 1f);
            if (waterMask != null)
            {
                material.SetTexture("_Corners", waterMask);
                material.SetFloat("_WaterTransitionsEnabled", 1f);
            }
            return material;
        }

        /// <summary>Advance the original water textures on the caller-owned shared water material.</summary>
        internal void AnimateLocalWater(Material material, float phase) => localPack?.ApplyWaterFrame(material, phase);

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

        /// <summary>Preserve the exact unsigned light byte as a vertex attribute.</summary>
        internal static Color32 EncodeNativeLight(int raw)
        {
            if ((uint)raw > byte.MaxValue) throw new ArgumentOutOfRangeException(nameof(raw));
            return new Color32((byte)raw, 0, 0, 255);
        }

        /// <summary>Opt-in calibration preview: raw 16 is treated as neutral, not a verified native light equation.</summary>
        internal void ToggleNativeLightPreview()
        {
            if (!native) return;
            NativeLightPreview = !NativeLightPreview;
            NativeLightMap = false;
            Material.SetFloat("_NativeLightMap",0f);
            Material.SetFloat("_NativeLightPreview", NativeLightPreview ? 1f : 0f);
        }

        /// <summary>Display raw authored vertex light as grayscale, independently of textures and candidate lighting.</summary>
        internal void ToggleNativeLightMap()
        {
            if (!native) return;
            NativeLightMap = !NativeLightMap;
            NativeLightPreview = false;
            Material.SetFloat("_NativeLightPreview",0f);
            Material.SetFloat("_NativeLightMap",NativeLightMap ? 1f : 0f);
        }

        /// <summary>Toggle experimental continuous edge blending without altering source masks or geometry.</summary>
        internal void ToggleNativeSeamPreview()
        {
            if (!native) return;
            NativeSeamPreview = !NativeSeamPreview;
            Material.SetFloat("_NativeSeamPreview", NativeSeamPreview ? 1f : 0f);
        }

        /// <summary>Toggle the candidate shallow-water transition independently of light calibration.</summary>
        internal void ToggleNativeShorePreview()
        {
            if (!native) return;
            NativeShorePreview = !NativeShorePreview;
            Material.SetFloat("_NativeShorePreview", NativeShorePreview ? 1f : 0f);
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
            if (waterMask != null) UnityEngine.Object.Destroy(waterMask);
            if (streetMask != null) UnityEngine.Object.Destroy(streetMask);
            localPack?.Dispose();
        }
    }
}
