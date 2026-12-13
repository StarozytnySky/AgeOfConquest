using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aoc.Prototype
{
    /// <summary>Optional local original silhouettes; independently bounded and owned by the renderer.</summary>
    internal sealed class LocalClassicShadowPack : IDisposable
    {
        private const long Budget = 192L * 1024 * 1024;
        private const long FidelityBudget = 48L * 1024 * 1024;
        private const long HeroVariantBudget = 144L * 1024 * 1024; // 35.5 MiB R8 / 142 MiB RGBA worst audited map.
        private const long TeutonBudget = 48L * 1024 * 1024;
        private const long TraderBudget = 32L * 1024 * 1024;
        private const long ProjectileBudget = 48L * 1024 * 1024;
        [Serializable]
        internal sealed class Descriptor
        {
            public int schema, width, height;
            public string sha256;
            public float pixelsPerWorldUnit;
            public LocalClassicUnitPack.Entry[] entries;
        }

        internal sealed class Atlas : IDisposable
        {
            internal readonly Descriptor Data;
            internal readonly Texture2D Texture;
            internal readonly Material Material;
            internal readonly Vector4[] Frames;

            internal Atlas(Descriptor data, Texture2D texture, Material material)
            {
                Data = data; Texture = texture; Material = material;
                Frames = new Vector4[data.entries.Length];
                for (int i = 0; i < Frames.Length; i++) Frames[i] = data.entries[i].Frame(data.width,data.height);
            }

            public void Dispose()
            {
                UnityEngine.Object.Destroy(Material);
                UnityEngine.Object.Destroy(Texture);
            }
        }

        private readonly Shader shader;
        private readonly string root;
        private readonly bool hasGraphics, useR8;
        private readonly ClassicAtlasQueue<Prepared> queue;
        internal int Pending => queue?.Pending ?? 0;
        internal long ResidentBytes => bytes;
        internal int ResidentCount { get; private set; }
        internal int SingleChannelCount { get; private set; }
        internal int FailedCount { get; private set; }
        private sealed class Prepared
        {
            internal Descriptor Data;
            internal ClassicAtlasPixels Pixels;
        }
        private readonly Atlas[] atlases = new Atlas[74 + LocalClassicUnitPack.ClassCount * 4];
        private readonly bool[] attempted = new bool[74 + LocalClassicUnitPack.ClassCount * 4];
        private long bytes, fidelityBytes, teutonBytes, traderBytes, projectileBytes, heroVariantBytes;
        private bool disposed;

        /// <summary>Enable lossless R8 only on a device that supports the format; galleries remain synchronous.</summary>
        internal LocalClassicShadowPack(Shader shader, bool streaming = false, bool compact = false)
        {
            this.shader = shader;
            root = LocalClassicTerrainPack.LocalRoot;
            hasGraphics = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            useR8 = compact && hasGraphics && SystemInfo.SupportsTextureFormat(TextureFormat.R8);
            if (streaming && hasGraphics) queue = new ClassicAtlasQueue<Prepared>();
        }

        /// <summary>Only fixed identifiers and matched frame counts can select local files.</summary>
        internal Atlas Unit(int classIndex, int pose, LocalClassicUnitPack.Clip body)
        {
            if (body == null || classIndex < 0 || classIndex >= LocalClassicUnitPack.ClassCount || pose < 0 || pose >= 4) return null;
            if (classIndex >= 18)
            {
                bool animal = classIndex <= 22;
                bool added = classIndex >= LocalClassicUnitPack.FidelityStart && (classIndex <= LocalClassicUnitPack.StonehengeIndex || classIndex == LocalClassicUnitPack.StonehengeSecondIndex || classIndex == LocalClassicUnitPack.NativeRuinIndex || classIndex == LocalClassicUnitPack.SiegeStoneIndex || classIndex == LocalClassicUnitPack.TeutonArcherIndex || classIndex == LocalClassicUnitPack.TeutonMetalIndex || classIndex == LocalClassicUnitPack.TraderIndex || LocalClassicUnitPack.IsProjectile(classIndex) || LocalClassicUnitPack.IsMageAction(classIndex) || LocalClassicUnitPack.IsSpecialClip(classIndex) || classIndex == LocalClassicUnitPack.CatapultDestroyIndex || classIndex == LocalClassicUnitPack.CatapultTurnIndex || LocalClassicUnitPack.IsHeroVariant(classIndex));
                bool catapult = classIndex == LocalClassicUnitPack.CatapultIndex;
                if (!animal && !added && !catapult) return null;
                int extraSlot = 74 + classIndex * 4 + pose;
                if (attempted[extraSlot]) return atlases[extraSlot];
                string id = catapult ? "Catapult" : animal ? LocalClassicUnitPack.ExtraIds[classIndex - 18] :
                    LocalClassicUnitPack.FidelityIds[classIndex - LocalClassicUnitPack.FidelityStart];
                return Get(extraSlot,Path.Combine(id,LocalClassicUnitPack.Poses[pose]),
                    body.Data.entries.Length,1024,body.Data.pixelsPerWorldUnit,true);
            }
            int slot = classIndex * 4 + pose;
            // Avoid constructing a path for every visible unit every frame.
            if (attempted[slot]) return atlases[slot];
            return Get(slot, Path.Combine("units", LocalClassicUnitPack.Ids[classIndex],
                LocalClassicUnitPack.Poses[pose]), body.Data.entries.Length, 512, body.Data.pixelsPerWorldUnit);
        }

        internal Atlas Architecture(string season, float scale) =>
            Get(season == "W" ? 73 : 72, Path.Combine("architecture-" + season.ToLowerInvariant(), "shadows"),
                0, 1024, scale);

        internal static bool Valid(Descriptor d, int count, int maxCrop, float scale)
        {
            // Architecture has a fixed twelve-entry prefix; the optional thirteenth entry is the camp.
            if (count == 0)
            {
                if (d?.entries == null || (d.entries.Length != 12 && d.entries.Length != 13)) return false;
                count = d.entries.Length;
            }
            if (d == null || d.schema != 1 || d.width < 64 || d.width > 4096 ||
                d.height < 64 || d.height > 4096 || (d.width & (d.width-1)) != 0 ||
                (d.height & (d.height-1)) != 0 || !(scale >= 16 && scale <= 128) ||
                d.pixelsPerWorldUnit != scale || d.sha256 == null || d.sha256.Length != 64 ||
                d.entries == null || d.entries.Length != count || count < 1 || count > 768) return false;
            for (int i = 0; i < count; i++)
            {
                var e = d.entries[i];
                if (e == null || e.width < 1 || e.height < 1 || e.width > maxCrop || e.height > maxCrop ||
                    e.x < 2 || e.y < 2 || e.x > d.width-e.width-2 || e.y > d.height-e.height-2 ||
                    e.left < -1024 || e.left > 1024 || e.top < -1024 || e.top > 1024) return false;
                for (int j = 0; j < i; j++)
                {
                    var other = d.entries[j];
                    if (e.x < other.x+other.width+2 && e.x+e.width+2 > other.x &&
                        e.y < other.y+other.height+2 && e.y+e.height+2 > other.y) return false;
                }
            }
            return true;
        }

        /// <summary>Request each slot once; matched shadow descriptors remain tied to their body clip.</summary>
        private Atlas Get(int slot, string relative, int count, int maxCrop, float scale, bool fidelity = false)
        {
            if (disposed || shader == null || !hasGraphics) return null;
            if (attempted[slot]) return atlases[slot];
            attempted[slot] = true;
            string path = fidelity ? Path.Combine(root,"fidelity","shadows",relative) : Path.Combine(root,"shadows",relative);
            if (fidelity && !File.Exists(path+".json")) return null;
            bool alphaOnly = useR8;
            if (queue != null)
            {
                queue.Enqueue(slot, () => Read(path,count,maxCrop,scale,alphaOnly,true));
                return null;
            }
            try { return Install(slot,Read(path,count,maxCrop,scale,alphaOnly,alphaOnly)); }
            catch (Exception ex) { Fail(ex); return null; }
        }

        /// <summary>Prepare source data and exact alpha bytes without touching the graphics device.</summary>
        private static Prepared Read(string path, int count, int maxCrop, float scale, bool alphaOnly, bool fastDecode)
        {
            if (!File.Exists(path+".json")) return null;
            var d = JsonUtility.FromJson<Descriptor>(System.Text.Encoding.UTF8.GetString(
                LocalClassicTerrainPack.ReadBounded(path+".json",256*1024)));
            if (!Valid(d,count,maxCrop,scale)) throw new InvalidDataException("Invalid shadow descriptor.");
            return new Prepared { Data = d, Pixels = ClassicAtlasPixels.Read(path+".png",d.sha256,d.width,d.height,alphaOnly,fastDecode) };
        }

        /// <summary>Publish at most one completed shadow atlas on the main thread per render frame.</summary>
        internal void Pump()
        {
            if (queue == null || !queue.TryTake(out var result)) return;
            try
            {
                if (result.Error != null) Fail(result.Error);
                else Install(result.Slot,result.Value);
            }
            catch (Exception ex) { Fail(ex); }
            finally { queue.Advance(); }
        }

        /// <summary>Charge actual nominal format size and bind the appropriate shader channel.</summary>
        private Atlas Install(int slot, Prepared value)
        {
            if (value == null) { FailedCount++; return null; }
            Descriptor d = value.Data;
            long size = value.Pixels.ByteCount(d.width,d.height);
            bool fidelity = slot >= 74;
            int classIndex = fidelity ? (slot - 74) / 4 : -1;
            bool teuton = classIndex == LocalClassicUnitPack.TeutonArcherIndex || classIndex == LocalClassicUnitPack.TeutonMetalIndex;
            bool trader = classIndex == LocalClassicUnitPack.TraderIndex, projectile = LocalClassicUnitPack.IsProjectile(classIndex);
            bool heroVariant = LocalClassicUnitPack.IsHeroVariant(classIndex);
            long available = heroVariant ? HeroVariantBudget-heroVariantBytes : projectile ? ProjectileBudget-projectileBytes : trader ? TraderBudget-traderBytes :
                teuton ? TeutonBudget-teutonBytes : fidelity ? FidelityBudget-fidelityBytes :
                Budget-(bytes-fidelityBytes-teutonBytes-traderBytes-projectileBytes-heroVariantBytes);
            if (size > available) throw new InvalidDataException("Shadow cache budget exceeded.");
            Texture2D texture = null;
            Material material = null;
            try
            {
                texture = value.Pixels.Upload("Local CK shadow",d.width,d.height);
                bool compact = texture.format == TextureFormat.R8;
                size = (long)d.width*d.height*(compact ? 1 : 4);
                if (size > available) throw new InvalidDataException("Shadow fallback exceeds cache budget.");
                texture.filterMode = FilterMode.Point; texture.wrapMode = TextureWrapMode.Clamp;
                material = new Material(shader) { name = "Local CK shadow", mainTexture = texture,
                    enableInstancing = true, renderQueue = 2440 };
                material.SetFloat("_AtlasShadow",1);
                material.SetFloat("_AtlasShadowR8",compact ? 1 : 0);
                material.SetFloat("_ZWrite",0);
                material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                var atlas = new Atlas(d,texture,material);
                atlases[slot] = atlas; bytes += size; if (heroVariant) heroVariantBytes += size; else if (projectile) projectileBytes += size; else if (trader) traderBytes += size; else if (teuton) teutonBytes += size; else if (fidelity) fidelityBytes += size; ResidentCount++;
                if (compact) SingleChannelCount++;
                return atlas;
            }
            catch
            {
                if (texture != null) UnityEngine.Object.Destroy(texture);
                if (material != null) UnityEngine.Object.Destroy(material);
                throw;
            }
        }

        /// <summary>Keep the independent presentation available for failed local shadows.</summary>
        private void Fail(Exception ex)
        {
            FailedCount++;
            Debug.LogWarning("Local CK shadow unavailable; using existing presentation. " + ex.Message);
        }

        /// <summary>Project the original screen crop onto the local horizontal ground plane.
        /// Relief is approximate; steep camera angles are rejected by the caller.</summary>
        internal static Matrix4x4 GroundMatrix(LocalClassicUnitPack.Entry e, Vector3 origin, Camera camera, float scale)
        {
            Vector3 forward = camera.transform.forward;
            Vector3 right = camera.transform.right;
            Vector3 up = camera.transform.up;
            right -= forward * (right.y / forward.y);
            up -= forward * (up.y / forward.y);
            return GroundMatrix(e,origin,right,up,scale);
        }

        /// <summary>Use the frame-cached ground projection basis without repeated camera transform queries.</summary>
        internal static Matrix4x4 GroundMatrix(LocalClassicUnitPack.Entry e, Vector3 origin, Vector3 right, Vector3 up, float scale)
        {
            Vector3 anchor = origin + right * ((e.left + e.width*.5f)/scale)
                - up * ((e.top + e.height*.875f)/scale);
            Matrix4x4 matrix = Matrix4x4.identity;
            right *= e.width/scale;
            up *= e.height/scale;
            matrix.SetColumn(0, new Vector4(right.x,right.y,right.z,0));
            matrix.SetColumn(1, new Vector4(up.x,up.y,up.z,0));
            matrix.SetColumn(2, new Vector4(0,1,0,0));
            matrix.SetColumn(3, new Vector4(anchor.x,anchor.y,anchor.z,1));
            return matrix;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            queue?.Dispose();
            foreach (var atlas in atlases) atlas?.Dispose();
            Array.Clear(atlases,0,atlases.Length);
            bytes = fidelityBytes = teutonBytes = traderBytes = projectileBytes = heroVariantBytes = 0; ResidentCount = SingleChannelCount = 0;
        }
    }
}
