using System;
using System.IO;
using Aoc.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aoc.Prototype
{
    /// <summary>Validated local architecture atlas, owned by a match or comparison scene.</summary>
    internal sealed class LocalClassicArchitecturePack : IDisposable
    {
        internal static readonly string[] Ids = {
            "gaul-city", "roman-city", "gaul-fortress", "roman-fortress",
            "gaul-village", "roman-village", "gaul-tower", "roman-tower",
            "gaul-wall", "roman-wall", "gaul-gate", "roman-gate"
        };

        internal const int TeutonCampIndex = 12, CaveSouthWestIndex = 13, CaveSouthEastIndex = 14;

        /// <summary>Keep the original twelve-entry prefix; independent shadows may append the camp.</summary>
        internal static string EntryId(int index) => index >= 0 && index < Ids.Length ? Ids[index] :
            index == TeutonCampIndex ? "teuton-camp" : index == CaveSouthWestIndex ? "cave-south-west" :
            index == CaveSouthEastIndex ? "cave-south-east" : null;

        [Serializable]
        internal sealed class Entry
        {
            public string id;
            public int x, y, width, height, left, top;
            public int wallIndex, layerIndex, sortX, sortY, layerZ;

            /// <summary>Conservative distance from the XML origin to the farthest crop corner in world units.</summary>
            internal float CropRadius(float pixelsPerUnit) =>
                LocalClassicArchitecturePack.CropRadius(left, top, width, height, pixelsPerUnit);

            /// <summary>Convert top-down image coordinates to Unity UVs with half-texel inset.</summary>
            internal Vector4 Frame(int atlasWidth, int atlasHeight) =>
                new Vector4((x + .5f) / atlasWidth, (atlasHeight - y - height + .5f) / atlasHeight,
                    (width - 1f) / atlasWidth, (height - 1f) / atlasHeight);

            /// <summary>Position a cropped card relative to the original XML origin, without moving the site.</summary>
            internal Matrix4x4 Matrix(Vector3 origin, Camera camera, float pixelsPerUnit, bool layered = false)
            {
                float w = width / pixelsPerUnit, h = height / pixelsPerUnit;
                // The shared card spans [-.125,.875] vertically; its center is .375.
                Vector3 anchor = origin + camera.transform.right * ((left + width * .5f) / pixelsPerUnit)
                    - camera.transform.up * ((top + height * .875f) / pixelsPerUnit);
                // All opaque pixels share the XML origin depth, independent of crop size.
                // Tactical shaders remap that depth ahead of ground; do not lift crop geometry.
                anchor -= camera.transform.forward * .02f;
                if (layered)
                    anchor += camera.transform.forward * SortDepthOffset(camera, pixelsPerUnit, sortY);
                return Matrix4x4.TRS(anchor, camera.transform.rotation, new Vector3(w, h, 1));
            }

            /// <summary>Project the original shadow crop onto the ground without moving its source origin.</summary>
            internal Matrix4x4 GroundMatrix(Vector3 origin, Camera camera, float pixelsPerUnit)
            {
                Vector3 forward = camera.transform.forward, right = camera.transform.right, up = camera.transform.up;
                right -= forward * (right.y / forward.y);
                up -= forward * (up.y / forward.y);
                Vector3 anchor = origin + right * ((left + width * .5f) / pixelsPerUnit)
                    - up * ((top + height * .875f) / pixelsPerUnit);
                Matrix4x4 matrix = Matrix4x4.identity;
                right *= width / pixelsPerUnit;
                up *= height / pixelsPerUnit;
                matrix.SetColumn(0, new Vector4(right.x,right.y,right.z,0));
                matrix.SetColumn(1, new Vector4(up.x,up.y,up.z,0));
                matrix.SetColumn(2, new Vector4(0,1,0,0));
                matrix.SetColumn(3, new Vector4(anchor.x,anchor.y,anchor.z,1));
                return matrix;
            }

            /// <summary>Compute the top of the original cropped body for label placement.</summary>
            internal Vector3 Label(Vector3 origin, Camera camera, float pixelsPerUnit) =>
                origin + camera.transform.up * (-top / pixelsPerUnit + .3f);
        }

        /// <summary>Measure the farthest crop corner in the source image plane, including an off-center origin.</summary>
        internal static float CropRadius(int left, int top, int width, int height, float pixelsPerUnit)
        {
            float x = Mathf.Max(Mathf.Abs(left), Mathf.Abs((float)left + width));
            float y = Mathf.Max(Mathf.Abs(top), Mathf.Abs((float)top + height));
            return Mathf.Sqrt(x * x + y * y) / pixelsPerUnit;
        }

        /// <summary>Approximate a source sort point on the ground plane without moving the projected crop.</summary>
        internal static float SortDepthOffset(Camera camera, float pixelsPerUnit, int sortY) =>
            camera.orthographic && camera.transform.forward.y < -.05f
                ? -sortY / pixelsPerUnit * camera.transform.up.y / -camera.transform.forward.y : 0f;

        [Serializable]
        internal sealed class Descriptor
        {
            public int schema, width, height;
            public string season, sha256;
            public float pixelsPerWorldUnit;
            public Entry[] entries;
        }

        private readonly Descriptor descriptor;
        internal Texture2D Texture { get; private set; }
        internal float PixelsPerUnit => descriptor.pixelsPerWorldUnit;
        internal int Width => descriptor.width;
        internal int Height => descriptor.height;
        internal bool HasMapObjects => descriptor.schema == 2;
        internal bool IsLayered => descriptor.schema == 4;
        internal int EntryCount => descriptor.entries.Length;
        internal ClassicBuildingHitMask HitMask { get; }
        internal float MaximumCropRadius { get; }

        /// <summary>Take ownership of the validated texture and cache the conservative body overhang once.</summary>
        private LocalClassicArchitecturePack(Descriptor descriptor, Texture2D texture)
        {
            this.descriptor = descriptor; Texture = texture;
            if (texture.isReadable)
            {
                HitMask = new ClassicBuildingHitMask(texture.width,texture.height,texture.GetPixels32());
                texture.Apply(false,true);
            }
            float radius = 0f;
            foreach (var entry in descriptor.entries)
                radius = Mathf.Max(radius, entry.CropRadius(PixelsPerUnit));
            MaximumCropRadius = radius;
        }

        /// <summary>AS is the shared non-winter source art; W is the original winter variant.</summary>
        internal static string Season(WorldSeason season) => season == WorldSeason.Winter ? "W" : "AS";

        /// <summary>Check optional directional pack presence without logging an error for older local art.</summary>
        internal static bool HasFortificationPack(WorldSeason season)
        {
            string folder = Path.Combine(LocalClassicTerrainPack.LocalRoot,"fortifications-" + Season(season).ToLowerInvariant());
            return File.Exists(Path.Combine(folder,"architecture.json")) && File.Exists(Path.Combine(folder,"architecture.png")) &&
                File.Exists(Path.Combine(folder,"shadows.json")) && File.Exists(Path.Combine(folder,"shadows.png"));
        }

        /// <summary>Check the optional source layer atlas independently of the older composite.</summary>
        internal static bool HasWallLayers(WorldSeason season)
        {
            string folder = Path.Combine(LocalClassicTerrainPack.LocalRoot,"fortifications-" + Season(season).ToLowerInvariant());
            return File.Exists(Path.Combine(folder,"body-layers.json")) && File.Exists(Path.Combine(folder,"body-layers.png"));
        }

        /// <summary>Use the known local folder and fail closed to the independent packaged art.</summary>
        internal static LocalClassicArchitecturePack TryLoad(WorldSeason season, bool fortifications = false, bool silhouettes = false, bool layered = false)
        {
            if ((silhouettes || layered) && !fortifications || silhouettes && layered) return null;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            Texture2D texture = null;
            try
            {
                string key = Season(season);
                string folder = Path.Combine(LocalClassicTerrainPack.LocalRoot, (fortifications ? "fortifications-" : "architecture-") + key.ToLowerInvariant());
                string stem = layered ? "body-layers" : silhouettes ? "shadows" : "architecture";
                byte[] json = LocalClassicTerrainPack.ReadBounded(Path.Combine(folder, stem + ".json"), 65536);
                var value = JsonUtility.FromJson<Descriptor>(System.Text.Encoding.UTF8.GetString(json));
                if (!Valid(value, key, fortifications, layered)) throw new InvalidDataException("Invalid architecture descriptor.");
                texture = LocalClassicTerrainPack.LoadTexture(Path.Combine(folder, stem + ".png"),
                    value.sha256, value.width, value.height, false, false, readable: !silhouettes);
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Point;
                return new LocalClassicArchitecturePack(value, texture);
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is InvalidOperationException || ex is UnityException ||
                ex is System.Security.SecurityException)
            {
                if (texture != null) UnityEngine.Object.Destroy(texture);
                Debug.LogWarning("Local classic architecture unavailable; using packaged art. " + ex.Message);
                return null;
            }
        }

        /// <summary>Reject wrong seasons, missing IDs, invalid crops, overlap and unreasonable scale.</summary>
        internal static bool Valid(Descriptor value, string season, bool fortifications = false, bool layered = false)
        {
            if (layered && !fortifications) return false;
            if (value == null || (fortifications ? value.schema != (layered ? 4 : 3) : (value.schema != 1 && value.schema != 2)) || value.season != season || value.width != 2048 ||
                (value.height != 512 && value.height != 1024 && value.height != 2048 && value.height != 4096) ||
                !(value.pixelsPerWorldUnit >= 16 && value.pixelsPerWorldUnit <= 128) ||
                string.IsNullOrEmpty(value.sha256) || value.sha256.Length != 64 ||
                value.entries == null || value.entries.Length != (fortifications ? layered ? 72 : 32 : value.schema == 2 ? 15 : Ids.Length)) return false;
            int wall = 0;
            for (int i = 0; i < value.entries.Length; i++)
            {
                Entry e = value.entries[i];
                if (layered && i == WallLayerStart(wall) + WallLayerCount(wall)) wall++;
                if (layered && (e == null || e.wallIndex != wall || e.layerIndex < 1 || e.layerIndex > 16 ||
                    e.layerZ != 1000 || e.sortX < -1024 || e.sortX > 1024 || e.sortY < -1024 || e.sortY > 1024 ||
                    i > WallLayerStart(wall) && e.layerIndex <= value.entries[i-1].layerIndex)) return false;
                string expected = layered ? FortificationEntryId(wall) + "-layer-" + e.layerIndex :
                    fortifications ? FortificationEntryId(i) : EntryId(i);
                if (e == null || e.id != expected || e.width < 1 || e.height < 1 || e.width > 1024 || e.height > 1024 ||
                    e.x < 2 || e.y < 2 || e.x > value.width - e.width - 2 || e.y > value.height - e.height - 2 ||
                    e.left < -1024 || e.left > 1024 || e.top < -1024 || e.top > 1024) return false;
                for (int j = 0; j < i; j++)
                {
                    Entry other = value.entries[j];
                    if (e.x < other.x + other.width + 2 && e.x + e.width + 2 > other.x &&
                        e.y < other.y + other.height + 2 && e.y + e.height + 2 > other.y) return false;
                }
            }
            return true;
        }

        /// <summary>Count original non-shadow layers for a directional wall slot.</summary>
        internal static int WallLayerCount(int slot) => slot < 0 || slot >= 32 ? 0 :
            slot % 16 < 8 ? 1 : slot < 16 ? 3 : 4;

        /// <summary>Compute the stable first layer index in the schema-4 atlas.</summary>
        internal static int WallLayerStart(int slot) =>
            slot < 8 ? slot : slot < 16 ? 8 + (slot-8)*3 :
            slot < 24 ? 32 + slot-16 : 40 + (slot-24)*4;

        /// <summary>Resolve the separate directional reference atlas without changing gameplay slot IDs.</summary>
        internal static string FortificationEntryId(int index) =>
            index < 0 || index >= 32 ? null :
                (index < 16 ? "gaul-" : "roman-") + (index % 16 < 8 ? "short-wall-" : "long-wall-") + index % 8;

        /// <summary>Choose a visual sample by immutable founding nation and logical site kind.</summary>
        internal static int SiteIndex(SettlementKind kind, int nation) =>
            kind == SettlementKind.GallicOutpost ? 2 : kind == SettlementKind.RomanOutpost ? 3 :
                (kind == SettlementKind.City || kind == SettlementKind.Fortress ? 0 : 4) + (nation == 1 ? 1 : 0);

        /// <summary>Return one of the bounded validated atlas entries.</summary>
        internal Entry At(int index) => descriptor.entries[index];


        /// <summary>Central styles retain the original independent source layer IDs and order.</summary>
        internal static int CenterLayerCount(int slot) => slot == 0 ? 5 : slot > 0 && slot < 4 ? 2 : 0;
        internal static int CenterLayerStart(int slot) => slot == 0 ? 0 : 5 + (slot-1)*2;

        /// <summary>Validate the four source central-building groups before any texture upload.</summary>
        internal static bool ValidCenterLayers(Descriptor value,string season)
        {
            if (value == null || value.schema != 15 || value.season != season || value.width != 2048 ||
                (value.height != 512 && value.height != 1024 && value.height != 2048 && value.height != 4096) ||
                !(value.pixelsPerWorldUnit >= 16 && value.pixelsPerWorldUnit <= 128) ||
                string.IsNullOrEmpty(value.sha256) || value.sha256.Length != 64 ||
                value.entries == null || value.entries.Length != 11) return false;
            for (int slot=0;slot<4;slot++)
            {
                int start=CenterLayerStart(slot);
                for (int layer=0;layer<CenterLayerCount(slot);layer++)
                {
                    int i=start+layer;
                    Entry e=value.entries[i];
                    int id=slot == 0 ? (layer == 4 ? 6 : layer+1) : layer == 0 ? 1 : 3;
                    int z=slot == 0 && layer == 4 ? 500 : 1000;
                    if (e == null || e.wallIndex != slot || e.layerIndex != id || e.layerZ != z ||
                        e.id != EntryId(slot)+"-layer-"+id || e.width < 1 || e.height < 1 ||
                        e.width > 1024 || e.height > 1024 || e.x < 2 || e.y < 2 ||
                        e.x > value.width-e.width-2 || e.y > value.height-e.height-2 ||
                        e.left < -1024 || e.left > 1024 || e.top < -1024 || e.top > 1024 ||
                        e.sortX < -1024 || e.sortX > 1024 || e.sortY < -1024 || e.sortY > 1024) return false;
                    for (int j=0;j<i;j++)
                    {
                        Entry other=value.entries[j];
                        if (e.x < other.x+other.width+2 && e.x+e.width+2 > other.x &&
                            e.y < other.y+other.height+2 && e.y+e.height+2 > other.y) return false;
                    }
                }
            }
            return true;
        }

        /// <summary>Load optional central layers only when requested, retaining the existing composite fallback.</summary>
        internal static LocalClassicArchitecturePack TryLoadCenterLayers(WorldSeason season)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            string key=Season(season);
            string folder=Path.Combine(LocalClassicTerrainPack.LocalRoot,"architecture-"+key.ToLowerInvariant());
            string manifest=Path.Combine(folder,"center-layers.json");
            if (!File.Exists(manifest)) return null;
            Texture2D texture=null;
            try
            {
                var value=JsonUtility.FromJson<Descriptor>(System.Text.Encoding.UTF8.GetString(
                    LocalClassicTerrainPack.ReadBounded(manifest,65536)));
                if (!ValidCenterLayers(value,key)) throw new InvalidDataException("Invalid central architecture layers.");
                texture=LocalClassicTerrainPack.LoadTexture(Path.Combine(folder,"center-layers.png"),
                    value.sha256,value.width,value.height,false,false,readable:true);
                texture.wrapMode=TextureWrapMode.Clamp; texture.filterMode=FilterMode.Point;
                return new LocalClassicArchitecturePack(value,texture);
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is InvalidOperationException || ex is UnityException || ex is System.Security.SecurityException)
            {
                if (texture != null) UnityEngine.Object.Destroy(texture);
                Debug.LogWarning("Local central layers unavailable; using composite. "+ex.Message);
                return null;
            }
        }

        /// <summary>Stable service variant IDs, matching the source-derived optional layer atlas.</summary>
        internal static string ServiceEntryId(int slot) => slot switch
        {
            0 => "gaul-barracks", 1 => "gaul-blacksmith", 2 => "gaul-tavern", 3 => "gaul-arena",
            4 => "gaul-religion", 5 => "roman-barracks", 6 => "roman-blacksmith", 7 => "roman-tavern",
            8 => "roman-arena", 9 => "roman-religion", 10 => "gaul-arena-alt", 11 => "roman-tavern-alt",
            _ => null
        };

        /// <summary>Resolve the base service by its logical kind and immutable founding style.</summary>
        internal static int ServiceSlot(ClassicStructureKind kind, int nation) =>
            (uint)kind < ClassicResearch.ServiceCount ? (int)kind + (nation == 1 ? 5 : 0) : -1;

        /// <summary>Resolve the authored service class independently of the settlement's founding civilization.</summary>
        internal static int NativeServiceSlot(string sourceClass) => (sourceClass ?? "").ToLowerInvariant() switch
        {
            "gbarracks" => 0, "gblacksmith" => 1, "gtavern" => 2, "garena1" => 3,
            "gdruidhouse" => 4, "rbarracks" => 5, "rblacksmith" => 6, "rtavern" => 7,
            "rarena" => 8, "rtemple" => 9, "garena2" => 10, "rtavern2" => 11,
            _ => -1
        };

        /// <summary>Return the original fortification style even when the directional atlas is unavailable.</summary>
        internal static int NativeFortificationNation(string sourceClass)
        {
            int slot=NativeWorldAssembly.NativeWallSlot(sourceClass);
            if (slot>=0) return slot/16;
            return (sourceClass ?? "").ToLowerInvariant() switch
            {
                "gtower01" or "gtower02" => 0,
                "rtower01" or "rtower02" => 1,
                _ => -1
            };
        }

        /// <summary>Count the independently exported body layers for each source variant.</summary>
        internal static int ServiceLayerCount(int slot) => slot switch
        {
            0 or 1 or 8 => 2, 2 or 3 or 4 or 10 => 3, 5 => 5, 6 or 7 or 11 => 1, 9 => 6, _ => 0
        };

        /// <summary>Return the first body layer for a valid service slot.</summary>
        internal static int ServiceLayerStart(int slot)
        {
            if (ServiceEntryId(slot) == null) return -1;
            int first = 0;
            for (int i = 0; i < slot; i++) first += ServiceLayerCount(i);
            return first;
        }

        /// <summary>The native Gallic barracks has no separate shadow layer.</summary>
        internal static int ServiceShadowSlot(int slot) => slot > 0 && slot < 12 ? slot - 1 : -1;

        /// <summary>Check the optional service layers without warning on older installations.</summary>
        internal static bool HasServicePack(WorldSeason season)
        {
            string folder = Path.Combine(LocalClassicTerrainPack.LocalRoot,"services-" + Season(season).ToLowerInvariant());
            return File.Exists(Path.Combine(folder,"body-layers.json")) && File.Exists(Path.Combine(folder,"body-layers.png")) &&
                File.Exists(Path.Combine(folder,"shadows.json")) && File.Exists(Path.Combine(folder,"shadows.png"));
        }

        /// <summary>Load and validate one optional service atlas, using the existing bounded texture loader.</summary>
        internal static LocalClassicArchitecturePack TryLoadServices(WorldSeason season, bool shadows)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            Texture2D texture = null;
            try
            {
                string key = Season(season);
                string folder = Path.Combine(LocalClassicTerrainPack.LocalRoot,"services-" + key.ToLowerInvariant());
                string stem = shadows ? "shadows" : "body-layers";
                byte[] json = LocalClassicTerrainPack.ReadBounded(Path.Combine(folder, stem + ".json"), 65536);
                var value = JsonUtility.FromJson<Descriptor>(System.Text.Encoding.UTF8.GetString(json));
                if (!ValidServices(value,key,shadows)) throw new InvalidDataException("Invalid service architecture descriptor.");
                texture = LocalClassicTerrainPack.LoadTexture(Path.Combine(folder, stem + ".png"),
                    value.sha256, value.width, value.height, false, false, readable: !shadows);
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Point;
                return new LocalClassicArchitecturePack(value, texture);
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is InvalidOperationException || ex is UnityException ||
                ex is System.Security.SecurityException)
            {
                if (texture != null) UnityEngine.Object.Destroy(texture);
                Debug.LogWarning("Local service layers unavailable; using existing service sprites. " + ex.Message);
                return null;
            }
        }

        /// <summary>Require complete ordered layer groups and exactly the supported original silhouettes.</summary>
        internal static bool ValidServices(Descriptor value, string season, bool shadows)
        {
            if (value == null || value.schema != (shadows ? 6 : 5) || value.season != season || value.width != 2048 ||
                (value.height != 512 && value.height != 1024 && value.height != 2048 && value.height != 4096) ||
                !(value.pixelsPerWorldUnit >= 16 && value.pixelsPerWorldUnit <= 128) ||
                string.IsNullOrEmpty(value.sha256) || value.sha256.Length != 64 ||
                value.entries == null || value.entries.Length != (shadows ? 11 : 32)) return false;
            int slot = shadows ? 1 : 0;
            for (int i = 0; i < value.entries.Length; i++)
            {
                if (shadows) slot = i + 1;
                else if (i == ServiceLayerStart(slot) + ServiceLayerCount(slot)) slot++;
                Entry e = value.entries[i];
                if (e == null || e.wallIndex != slot || e.width < 1 || e.height < 1 || e.width > 1024 || e.height > 1024 ||
                    e.x < 2 || e.y < 2 || e.x > value.width - e.width - 2 || e.y > value.height - e.height - 2 ||
                    e.left < -1024 || e.left > 1024 || e.top < -1024 || e.top > 1024) return false;
                string expected = ServiceEntryId(slot);
                if (!shadows)
                {
                    if (e.layerIndex < 1 || e.layerIndex > 16 || (e.layerZ != 500 && e.layerZ != 1000) ||
                        e.sortX < -1024 || e.sortX > 1024 || e.sortY < -1024 || e.sortY > 1024 ||
                        i > ServiceLayerStart(slot) && e.layerIndex <= value.entries[i-1].layerIndex) return false;
                    expected += "-layer-" + e.layerIndex;
                }
                if (e.id != expected) return false;
                for (int j = 0; j < i; j++)
                {
                    Entry other = value.entries[j];
                    if (e.x < other.x + other.width + 2 && e.x + e.width + 2 > other.x &&
                        e.y < other.y + other.height + 2 && e.y + e.height + 2 > other.y) return false;
                }
            }
            return true;
        }

        /// <summary>Select the actual seasonal decoration pack; summer shares spring art.</summary>
        internal static string NativeDecorSeason(WorldSeason season) => season == WorldSeason.Winter ? "winter" :
            season == WorldSeason.Autumn ? "autumn" : "spring";

        /// <summary>Resolve an exact class or decoration type from sorted, validated local metadata.</summary>
        internal int Find(string id)
        {
            int lo = 0, hi = descriptor.entries.Length - 1;
            while (lo <= hi)
            {
                int mid = lo + (hi-lo)/2;
                int cmp = string.CompareOrdinal(descriptor.entries[mid].id,id);
                if (cmp == 0) return mid;
                if (cmp < 0) lo = mid + 1; else hi = mid - 1;
            }
            return -1;
        }

        /// <summary>Load only the explicit local authored object pack; old packs remain usable.</summary>
        internal static LocalClassicArchitecturePack TryLoadNativeDecor(WorldSeason season, bool shadows, bool fish = false, bool motion = false, bool wreck = false, bool vegetation = false)
        {
            if (vegetation && (shadows || fish || motion || wreck) || wreck && (shadows || fish || motion) || fish && shadows || motion && (fish || shadows) || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            Texture2D texture = null;
            try
            {
                string key = NativeDecorSeason(season);
                string folder = Path.Combine(LocalClassicTerrainPack.LocalRoot,"native-decor-" + key);
                string stem = vegetation ? "vegetation" : wreck ? "wreck" : motion ? "motion" : fish ? "fish" : shadows ? "shadows" : "architecture";
                string jsonPath = Path.Combine(folder, stem + ".json");
                if (!File.Exists(jsonPath)) return null;
                var value = JsonUtility.FromJson<Descriptor>(System.Text.Encoding.UTF8.GetString(
                    LocalClassicTerrainPack.ReadBounded(jsonPath,131072)));
                if (!ValidNativeDecor(value,key,shadows,fish,motion,wreck,vegetation)) throw new InvalidDataException("Invalid authored decoration descriptor.");
                texture = LocalClassicTerrainPack.LoadTexture(Path.Combine(folder, stem + ".png"),
                    value.sha256,value.width,value.height,false,false,readable:!shadows && !fish && !motion && !wreck && !vegetation);
                texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Point;
                return new LocalClassicArchitecturePack(value,texture);
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is InvalidOperationException || ex is UnityException ||
                ex is System.Security.SecurityException)
            {
                if (texture != null) UnityEngine.Object.Destroy(texture);
                Debug.LogWarning("Local authored decoration unavailable: " + ex.Message);
                return null;
            }
        }

        /// <summary>Reject duplicate IDs, overlapping rectangles, invalid crops, and mismatched seasonal metadata.</summary>
        internal static bool ValidNativeDecor(Descriptor value,string season,bool shadows,bool fish = false,bool motion = false,bool wreck = false, bool vegetation = false)
        {
            if (vegetation && (shadows || fish || motion || wreck) || wreck && (shadows || fish || motion) || fish && shadows || motion && (fish || shadows) || value == null || (vegetation ? value.schema != 14 : wreck ? value.schema != 12 : motion ? value.schema != 10 && value.schema != 11 : value.schema != (fish ? 9 : shadows ? 8 : 7)) || value.season != season || value.width != 2048 ||
                (value.height != 512 && value.height != 1024 && value.height != 2048 && value.height != 4096) ||
                value.pixelsPerWorldUnit != 44f || string.IsNullOrEmpty(value.sha256) || value.sha256.Length != 64 ||
                value.entries == null || value.entries.Length == 0 || value.entries.Length > 512 || fish && value.entries.Length != 80 || motion && value.entries.Length != (value.schema == 11 ? 31 : 24) || wreck && value.entries.Length != 45 ||
                vegetation && value.entries.Length != (season == "spring" ? 108 : season == "autumn" ? 114 : season == "winter" ? 36 : 0)) return false;
            for (int i = 0; i < value.entries.Length; i++)
            {
                Entry e = value.entries[i];
                if (e == null || string.IsNullOrEmpty(e.id) || e.id.Length > 64 ||
                    fish && e.id != "fish-swim-" + i.ToString("D2",System.Globalization.CultureInfo.InvariantCulture) ||
                    motion && e.id != MotionEntryId(i, value.schema == 11) ||
                    wreck && e.id != WreckEntryId(i) ||
                    vegetation && !ValidVegetationEntry(value.entries,i) ||
                    i > 0 && string.CompareOrdinal(value.entries[i-1].id,e.id) >= 0 ||
                    e.width < 1 || e.height < 1 || e.width > 1024 || e.height > 1024 ||
                    e.x < 2 || e.y < 2 || e.x > value.width-e.width-2 || e.y > value.height-e.height-2 ||
                    e.left < -1024 || e.left > 1024 || e.top < -1024 || e.top > 1024) return false;
                for (int j = 0; j < i; j++)
                {
                    Entry o = value.entries[j];
                    if (e.x < o.x + o.width + 2 && e.x + e.width + 2 > o.x &&
                        e.y < o.y + o.height + 2 && e.y + e.height + 2 > o.y) return false;
                }
            }
            return true;
        }

        /// <summary>Require six consecutive rows per alias, with no gaps or duplicate groups.</summary>
        private static bool ValidVegetationEntry(Entry[] entries,int index)
        {
            string id = entries[index].id;
            int row = index % 6;
            const string suffix = "-vegetation-";
            if (!id.EndsWith(suffix + row.ToString("D2",System.Globalization.CultureInfo.InvariantCulture),StringComparison.Ordinal)
                || id.Length <= suffix.Length + 2) return false;
            return row == 0 || id.Substring(0,id.Length-2) ==
                entries[index-row].id.Substring(0,entries[index-row].id.Length-2);
        }

        /// <summary>Resolve the sorted wreck atlas entry without trusting descriptor offsets.</summary>
        internal static string WreckEntryId(int slot)
        {
            if ((uint)slot >= 45u) return null;
            string id = slot < 15 ? "boat_wreck" : slot < 30 ? "ship_wreck" : "ship_wreck2";
            int local = slot % 15;
            string layer = local < 5 ? "body" : local < 10 ? "reflection" : "shadow";
            return id + "-" + layer + "-" + (local % 5).ToString("D2",System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>Fixed sorted rows for legacy and expanded decoration motion atlases.</summary>
        internal static string MotionEntryId(int slot, bool expanded = false)
        {
            if ((uint)slot >= (expanded ? 31u : 24u)) return null;
            string id;
            int row;
            if (slot < 5) { id = "fountain"; row = slot; }
            else if (expanded && slot < 12) { id = "oakstump"; row = slot - 5; }
            else
            {
                int legacy = slot - (expanded ? 7 : 0);
                id = legacy < 10 ? "well1" : "well2";
                row = legacy - (legacy < 10 ? 5 : 10);
            }
            return id + "-motion-" + row.ToString("D2",System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>Resolve the row count from a source object identifier, independent of atlas layout.</summary>
        internal static int MotionRowCount(string id) => id switch
        {
            "fountain" or "well1" => 5,
            "oakstump" => 7,
            "well2" => 14,
            _ => 0
        };

        /// <summary>Release the local GPU texture once.</summary>
        public void Dispose()
        {
            if (Texture != null) UnityEngine.Object.Destroy(Texture);
            Texture = null;
        }
    }
}
