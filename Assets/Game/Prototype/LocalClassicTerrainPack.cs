using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using Aoc.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aoc.Prototype
{
    /// <summary>Local-only terrain pack selection, validation and match-owned GPU resources.</summary>
    internal sealed class LocalClassicTerrainPack : IDisposable
    {
        [Serializable]
        private sealed class Descriptor
        {
            public int schema;
            public string id, maskSha256;
            public Layer[] layers, waterFrames;
        }

        [Serializable]
        private sealed class Layer
        {
            public int layer, width, height;
            public string path, sha256;
        }

        private readonly Dictionary<int, Texture2D> textures = new Dictionary<int, Texture2D>();
        private readonly Dictionary<string, Texture2D> files = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        private Texture2D atlas;
        private Texture2D[] waterFrames;
        private const int WaterFrameCount = 10;
        // Provisional presentation rate; the original strip order and cadence require paired observation.
        private const float WaterFramesPerSecond = 5f;
        private bool disposed;
        internal bool HasAnimatedWater => waterFrames != null;

        /// <summary>Keep original files outside the Unity asset database and player build.</summary>
        internal static string LocalRoot => Application.isEditor
            ? Path.Combine(Path.GetDirectoryName(Application.dataPath), "LocalClassicArt")
            : Path.Combine(Application.persistentDataPath, "LocalClassicArt");

        /// <summary>The original data has no distinct summer texture pack.</summary>
        internal static string SeasonId(WorldSeason season) => "classic-local-" +
            (season == WorldSeason.Winter ? "winter" : season == WorldSeason.Autumn ? "autumn" : "spring");

        /// <summary>Resolve the explicit local selection without discovering arbitrary external folders.</summary>
        internal static LocalClassicTerrainPack TryLoad(WorldSeason season, bool authored = false) =>
            TryLoadFrom(LocalRoot, season, authored);

        /// <summary>Load from an explicit root for isolated lifecycle testing without modifying installed packs.</summary>
        internal static LocalClassicTerrainPack TryLoadFrom(string localRoot, WorldSeason season, bool authored = false)
        {
            if (GraphicsSettings.currentRenderPipeline == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return null;
            var pack = new LocalClassicTerrainPack();
            var fileDigests = new Dictionary<string, string>(StringComparer.Ordinal);
            try
            {
                string id = SeasonId(season);
                string folder = Path.Combine(localRoot, id);
                string descriptorPath = Path.Combine(folder, "runtime.json");
                byte[] json = ReadBounded(descriptorPath, 65536);
                var descriptor = JsonUtility.FromJson<Descriptor>(System.Text.Encoding.UTF8.GetString(json));
                if (descriptor == null || (descriptor.schema != 1 && descriptor.schema != 2) || descriptor.id != id ||
                    descriptor.layers == null || descriptor.layers.Length != 16)
                    throw new InvalidDataException("Invalid local terrain descriptor.");
                for (int i = 0; i < descriptor.layers.Length; i++)
                {
                    Layer layer = descriptor.layers[i];
                    if (layer == null || layer.layer != i || layer.width < 1 || layer.height < 1 ||
                        layer.width > 1024 || layer.height > 1024)
                        throw new InvalidDataException("Unexpected terrain layer metadata.");
                    // Generated terrain never uses these IDs. Authored terrain preserves the full source layer order.
                    if (!authored && (i == 1 || i == 2 || i == 15)) continue;
                    if (!ValidTexturePath(layer.path))
                        throw new InvalidDataException("Invalid terrain texture path.");
                    if (!pack.files.TryGetValue(layer.path, out Texture2D texture))
                    {
                        texture = LoadTexture(Path.Combine(folder, layer.path), layer.sha256, layer.width, layer.height, false, true);
                        pack.files.Add(layer.path, texture);
                        fileDigests.Add(layer.path, layer.sha256);
                    }
                    else if (texture.width != layer.width || texture.height != layer.height ||
                        !string.Equals(fileDigests[layer.path], layer.sha256, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Conflicting terrain texture metadata.");
                    pack.textures.Add(i, texture);
                }
                if (descriptor.schema == 2) pack.LoadWaterFrames(folder, descriptor);
                pack.atlas = LoadTexture(Path.Combine(folder, "transition-atlas.png"), descriptor.maskSha256, 1024, 184, true, false);
                return pack;
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is InvalidOperationException || ex is UnityException ||
                ex is System.Security.SecurityException)
            {
                pack.Dispose();
                Debug.LogWarning("Local classic terrain unavailable; using packaged art. " + ex.Message);
                return null;
            }
        }

        /// <summary>Load the two ten-frame strips, keeping each original square independently repeatable.</summary>
        private void LoadWaterFrames(string folder, Descriptor descriptor)
        {
            if (descriptor.waterFrames == null || descriptor.waterFrames.Length != WaterFrameCount * 2)
                throw new InvalidDataException("Invalid water frame count.");
            waterFrames = new Texture2D[WaterFrameCount * 2];
            for (int i = 0; i < waterFrames.Length; i++)
            {
                int layerId = 12 + i / WaterFrameCount;
                int frame = i % WaterFrameCount;
                Layer item = descriptor.waterFrames[i], first = descriptor.layers[layerId];
                string expected = "textures/runtime-water-" + layerId + (frame == 0 ? "" : "-" + frame) + ".png";
                if (item == null || item.layer != layerId || item.path != expected ||
                    item.width != first.width || item.height != first.height ||
                    item.width != 512 || item.height != 512 || !ValidTexturePath(item.path))
                    throw new InvalidDataException("Invalid water frame metadata.");
                if (frame == 0)
                {
                    if (first.path != item.path || first.sha256 != item.sha256)
                        throw new InvalidDataException("Water first frame conflicts with layer.");
                    waterFrames[i] = textures[layerId];
                }
                else
                {
                    if (files.ContainsKey(item.path)) throw new InvalidDataException("Duplicate water texture path.");
                    Texture2D texture = LoadTexture(Path.Combine(folder, item.path), item.sha256, item.width, item.height, false, true);
                    files.Add(item.path, texture);
                    waterFrames[i] = texture;
                }
            }
        }

        /// <summary>Select a looping source frame using simulation presentation time; zero freezes at frame zero.</summary>
        internal static int WaterFrameAt(float phase)
        {
            if (float.IsNaN(phase) || float.IsInfinity(phase) || phase <= 0f) return 0;
            // Scale before wrapping: at 20 Hz, subtracting whole two-second cycles first can
            // round a frame boundary down (e.g. tick 52 / 20f -> 2.5999999f).
            float frames = phase * WaterFramesPerSecond;
            if (float.IsInfinity(frames))
                frames = (phase % (WaterFrameCount / WaterFramesPerSecond)) * WaterFramesPerSecond;
            return Mathf.FloorToInt(frames % WaterFrameCount);
        }

        /// <summary>Bind the current shallow and deep water frames without allocating textures or modifying geometry.</summary>
        internal void ApplyWaterFrame(Material material, float phase)
        {
            if (material == null) return;
            material.SetFloat("_WavePhase", WavePhaseAt(phase));
            if (waterFrames == null) return;
            int index = WaterFrameAt(phase);
            Texture2D shallow = waterFrames[index], deep = waterFrames[WaterFrameCount + index];
            if (material.GetTexture("_Layer12") != shallow) material.SetTexture("_Layer12", shallow);
            if (material.GetTexture("_Layer13") != deep) material.SetTexture("_Layer13", deep);
        }

        /// <summary>Repeat the provisional shoreline animation every four presentation seconds.</summary>
        internal static float WavePhaseAt(float phase) =>
            float.IsNaN(phase) || float.IsInfinity(phase) || phase <= 0f ? 0f : (phase % 4f) / 4f;

        /// <summary>Accept only direct PNG children of the exported textures directory.</summary>
        internal static bool ValidTexturePath(string path)
        {
            if (string.IsNullOrEmpty(path) || !path.StartsWith("textures/", StringComparison.Ordinal) ||
                !path.EndsWith(".png", StringComparison.Ordinal) || path.Length > 100) return false;
            for (int i = 9; i < path.Length - 4; i++)
            {
                char c = path[i];
                if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '-' && c != '_') return false;
            }
            return path.Length > 13;
        }

        /// <summary>Read a bounded file and reject truncation or expansion during the read.</summary>
        internal static byte[] ReadBounded(string path, int maximum)
        {
            using var stream = File.OpenRead(path);
            if (stream.Length <= 0 || stream.Length > maximum) throw new InvalidDataException("Unexpected local file size.");
            var bytes = new byte[(int)stream.Length];
            int offset = 0;
            while (offset < bytes.Length)
            {
                int read = stream.Read(bytes, offset, bytes.Length - offset);
                if (read == 0) throw new EndOfStreamException();
                offset += read;
            }
            if (stream.ReadByte() != -1) throw new InvalidDataException("Local file changed during load.");
            return bytes;
        }

        /// <summary>Validate the exported PNG hash and header before allocating a Unity texture.</summary>
        internal static Texture2D LoadTexture(string path, string digest, int width, int height, bool linear, bool mipmaps, bool readable = false)
        {
            return UploadPng(ReadVerifiedPng(path,digest,width,height),Path.GetFileNameWithoutExtension(path),width,height,linear,mipmaps,readable);
        }

        /// <summary>Read and verify a local PNG without using Unity graphics APIs; safe for CPU workers.</summary>
        internal static byte[] ReadVerifiedPng(string path, string digest, int width, int height)
        {
            byte[] data = ReadBounded(path, 16 * 1024 * 1024);
            using var sha = SHA256.Create();
            string actual = BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "");
            if (!string.Equals(actual, digest, StringComparison.OrdinalIgnoreCase) || data.Length < 33 ||
                data[0] != 137 || data[1] != 80 || data[2] != 78 || data[3] != 71 ||
                data[4] != 13 || data[5] != 10 || data[6] != 26 || data[7] != 10 ||
                data[12] != 73 || data[13] != 72 || data[14] != 68 || data[15] != 82 ||
                ReadBigEndian(data,16) != width || ReadBigEndian(data,20) != height)
                throw new InvalidDataException("Local texture checksum or dimensions do not match: " + Path.GetFileName(path));
            return data;
        }

        /// <summary>Decode a verified PNG on the main thread, retaining the existing Unity compatibility path.</summary>
        internal static Texture2D UploadPng(byte[] data, string name, int width, int height, bool linear, bool mipmaps, bool readable = false)
        {
            if (width > SystemInfo.maxTextureSize || height > SystemInfo.maxTextureSize)
                throw new InvalidDataException("Local texture exceeds device texture size.");
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, mipmaps, linear);
            try
            {
                if (!ImageConversion.LoadImage(texture, data, !readable) || texture.width != width || texture.height != height)
                    throw new InvalidDataException("PNG decoding failed.");
                texture.name = name;
                texture.wrapMode = linear ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                texture.filterMode = mipmaps ? FilterMode.Trilinear : FilterMode.Bilinear;
                return texture;
            }
            catch { UnityEngine.Object.Destroy(texture); throw; }
        }

        /// <summary>Read a PNG header dimension without trusting decoded allocations.</summary>
        private static int ReadBigEndian(byte[] data, int offset) =>
            (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];

        /// <summary>Bind only supported layer IDs; retain original texture dimensions and a shared mask atlas.</summary>
        internal Material CreateMaterial(Texture2D corners, Vector2 origin, float step)
        {
            Shader shader = Resources.Load<Shader>("AocLocalClassicTerrain");
            if (shader == null || !shader.isSupported) return null;
            var material = new Material(shader) { name = "Local original CK terrain" };
            foreach (var pair in textures)
                material.SetTexture("_Layer" + pair.Key, pair.Value);
            material.SetTexture("_Transitions", atlas);
            material.SetTexture("_Corners", corners);
            material.SetVector("_Grid", new Vector4(origin.x, origin.y, 1f / step, 0));
            material.SetVector("_GridSize", new Vector4(corners.width, corners.height, 1f / corners.width, 1f / corners.height));
            return material;
        }

        /// <summary>Release each unique source texture once after all referencing materials are destroyed.</summary>
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (Texture2D texture in files.Values) UnityEngine.Object.Destroy(texture);
            files.Clear();
            textures.Clear();
            waterFrames = null;
            if (atlas != null) UnityEngine.Object.Destroy(atlas);
        }
    }

    /// <summary>Presentation-only conversion from gameplay surfaces to CK corner masks.</summary>
    internal static class ClassicTerrainCorners
    {
        internal const int DeepWaterDepth = WorldHydrology.DeepWaterDepth;

        /// <summary>Classify wet cells consistently with the chunk water mesh; dry cells use the sand transition layer.</summary>
        internal static int WaterLayer(TerrainSurface surface, int depth) =>
            surface == TerrainSurface.Water ? (depth >= DeepWaterDepth ? 13 : 12) : surface == TerrainSurface.Rock ? 11 : 9;

        /// <summary>Build a separate global water lattice without altering land masks or hydrology.</summary>
        internal static Color32[] BuildWater(ProceduralTerrain terrain)
        {
            int w = terrain.Columns, h = terrain.Rows;
            var cells = new byte[w * h];
            for (int z = 0; z < h; z++)
            for (int x = 0; x < w; x++)
                cells[z * w + x] = (byte)WaterLayer(terrain.SurfaceAt(x,z), terrain.Hydrology.DepthAt(x,z));
            return BuildFromCells(cells,w,h);
        }

        /// <summary>Encode four ordered layer IDs and one mask family (A-D) into a linear RGBA texel.</summary>
        internal static Color32 Encode(int tl, int tr, int br, int bl, int variant = 0) =>
            new Color32((byte)(tl + variant * 16), (byte)tr, (byte)br, (byte)bl);

        /// <summary>Compute the original bit naming convention: TL, TR, BR, BL.</summary>
        internal static int Mask(int tl, int tr, int br, int bl, int layer) =>
            (tl == layer ? 8 : 0) | (tr == layer ? 4 : 0) | (br == layer ? 2 : 0) | (bl == layer ? 1 : 0);

        /// <summary>Map logical terrain types to the original visual layer identifiers only.</summary>
        internal static int Layer(TerrainSurface surface, RoadKind road, bool shore)
        {
            if (surface == TerrainSurface.Water) return 9;
            if (road == RoadKind.Main) return 14;
            if (road == RoadKind.Local) return 7;
            if (surface == TerrainSurface.Rock) return shore ? 11 : 8;
            if (surface == TerrainSurface.Highland) return 6;
            return shore ? 9 : 3;
        }

        internal static RoadKind[] TownStreets(ProceduralTerrain terrain)
        {
            if (!terrain.World.ClassicTowns || !terrain.Settlements.PlannedStarts) return null;
            var streets = new RoadKind[terrain.Columns * terrain.Rows];
            for (int i = 0; i < terrain.Settlements.Count; i++)
            {
                var site = terrain.Settlements.At(i);
                if (!Match.IsTownHall(site.Kind)) continue;
                int variant = terrain.World.TownVariant(site);
                foreach (int cell in GeneratedSettlementLayout.StreetCells(terrain.World, site.Position, variant))
                    streets[cell] = (variant & 1) == 1 ? RoadKind.Main : RoadKind.Local;
            }
            return streets;
        }

        /// <summary>Build a cell-centred transition lattice with a duplicated outer border.</summary>
        internal static Color32[] Build(ProceduralTerrain terrain, WorldRoads roads, bool includeStreets = true)
        {
            int w = terrain.Columns, h = terrain.Rows;
            var streets = includeStreets ? TownStreets(terrain) : null;
            var cells = new byte[w * h];
            for (int z = 0; z < h; z++)
            for (int x = 0; x < w; x++)
            {
                bool shore = Wet(terrain, x - 1, z) || Wet(terrain, x + 1, z) ||
                    Wet(terrain, x, z - 1) || Wet(terrain, x, z + 1);
                cells[z * w + x] = (byte)Layer(terrain.SurfaceAt(x, z), streets != null && streets[z * terrain.Columns + x] != RoadKind.None
                    ? streets[z * terrain.Columns + x] : (roads?.At(x, z) ?? RoadKind.None), shore);
            }
            return BuildFromCells(cells, w, h);
        }

        /// <summary>Preserve all authored layer IDs while converting source-down Y to world-up Z.</summary>
        internal static Color32[] BuildNative(NativeMapGrid grid)
        {
            if (grid == null || grid.Layer != NativeGridLayer.Terrain)
                throw new ArgumentException("Expected a native terrain grid.", nameof(grid));
            int w = grid.Columns, h = grid.Rows;
            var cells = new byte[w * h];
            for (int z = 0; z < h; z++)
            for (int x = 0; x < w; x++)
                cells[z * w + x] = (byte)grid.Sample(x, h - 1 - z);
            return BuildFromCells(cells, w, h);
        }

        /// <summary>Keep equal shared corner values across all chunk boundaries, including world edges.</summary>
        internal static Color32[] BuildFromCells(byte[] cells, int w, int h)
        {
            var result = new Color32[(w + 1) * (h + 1)];
            for (int z = 0; z <= h; z++)
            for (int x = 0; x <= w; x++)
            {
                int left = Mathf.Max(0, x - 1), right = Mathf.Min(w - 1, x);
                int bottom = Mathf.Max(0, z - 1), top = Mathf.Min(h - 1, z);
                result[z * (w + 1) + x] = Encode(cells[top * w + left], cells[top * w + right],
                    cells[bottom * w + right], cells[bottom * w + left]);
            }
            return result;
        }

        /// <summary>Check only valid adjacent cells; the map exterior is not a coastline.</summary>
        private static bool Wet(ProceduralTerrain terrain, int x, int z) =>
            x >= 0 && z >= 0 && x < terrain.Columns && z < terrain.Rows &&
            terrain.SurfaceAt(x, z) == TerrainSurface.Water;

        /// <summary>Upload immutable IDs without gamma correction, interpolation or mipmaps.</summary>
        internal static Texture2D CreateTexture(int width, int height, Color32[] pixels)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, true)
            {
                name = "CK terrain corner lattice", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point
            };
            try
            {
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                return texture;
            }
            catch { UnityEngine.Object.Destroy(texture); throw; }
        }
    }
}
