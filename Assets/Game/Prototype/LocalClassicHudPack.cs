using System;
using System.Collections.Generic;
using System.IO;
using Aoc.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aoc.Prototype
{
    /// <summary>Match-owned, local-only original HUD textures; independent of simulation and input.</summary>
    internal sealed class LocalClassicHudPack : IDisposable
    {
        [Serializable] internal sealed class Entry
        {
            public string id, sha256;
            public int width, height;
            public int[] hotspot;
            public FontMetrics font;
        }

        [Serializable] internal sealed class FontMetrics
        {
            public int cellWidth, cellHeight, columns, glyphCount;
            public int[] advances, mapping;

            /// <summary>Validate bounded glyph geometry and every stored table entry.</summary>
            internal bool Valid(int width, int height)
            {
                if (cellWidth < 1 || cellWidth > 24 || cellHeight < 1 || cellHeight > 24 ||
                    columns != 32 || glyphCount < 1 || glyphCount > 256 ||
                    width != columns*cellWidth || height != ((glyphCount+columns-1)/columns)*cellHeight ||
                    advances == null || mapping == null || advances.Length != 256 || mapping.Length != 256) return false;
                var ascii = new HashSet<int>();
                for (int c=0;c<256;c++)
                {
                    if (advances[c] < 0 || advances[c] > cellWidth || mapping[c] < 0 || mapping[c] >= glyphCount) return false;
                    if (c >= 32 && c <= 126 && (advances[c] == 0 || !ascii.Add(mapping[c]))) return false;
                }
                return true;
            }

            /// <summary>Measure printable ASCII only; other encodings use the existing Unicode label.</summary>
            internal bool TryMeasure(string text, out int width)
            {
                width = 0;
                if (string.IsNullOrEmpty(text) || text.Length > 96) return false;
                for (int i=0;i<text.Length;i++)
                {
                    int c = text[i];
                    if (c < 32 || c > 126) return false;
                    width += i == text.Length-1 ? cellWidth : advances[c];
                }
                return true;
            }

            /// <summary>Return the top-down source glyph as bottom-left Unity texture UVs.</summary>
            internal Rect Uv(char c, Texture2D texture)
            {
                int index = mapping[c];
                return new Rect((float)(index%columns*cellWidth)/texture.width,
                    1f-(float)((index/columns+1)*cellHeight)/texture.height,
                    (float)cellWidth/texture.width,(float)cellHeight/texture.height);
            }
        }

        [Serializable] internal sealed class Descriptor
        {
            public int schema;
            public Entry[] entries;
        }

        private readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        private readonly Dictionary<string, Entry> metadata = new Dictionary<string, Entry>(StringComparer.Ordinal);

        /// <summary>Access only a loaded font and its validated metrics.</summary>
        internal FontMetrics Font(string id) => metadata.TryGetValue(id,out var entry) ? entry.font : null;

        /// <summary>Use the exact hotspot from the local cursor descriptor, or leave the system cursor active.</summary>
        internal bool TryCursor(string id, out Texture2D texture, out Vector2 hotspot)
        {
            texture = Get(id); hotspot = Vector2.zero;
            if (texture == null || !texture.isReadable || !metadata.TryGetValue(id,out var entry) || entry.hotspot == null) return false;
            hotspot = new Vector2(entry.hotspot[0],entry.hotspot[1]); return true;
        }

        /// <summary>Map the immutable nation to its original HUD style.</summary>
        internal static string Nation(Civilization nation) => nation == Civilization.Roman ? "rome" : "gaul";

        /// <summary>Resolve a concrete class; the generic hero has national art.</summary>
        internal static string ClassKey(ClassicUnitClass id, Civilization nation) =>
            id == ClassicUnitClass.Hero ? Nation(nation) + "-hero" : id.ToString().ToLowerInvariant();

        /// <summary>Match the displayed portrait to the exact authored hero model, including class aliases.</summary>
        internal static string HeroPortraitKey(Civilization nation, int id, string sourceClass)
        {
            int index = LocalClassicUnitPack.AuthoredClassIndex(ClassicUnitClass.Hero,
                nation == Civilization.Roman ? 1 : 0,id,sourceClass);
            switch (index)
            {
                case 16: return "hero-ghero01";
                case 17: return "hero-rhero6";
                case 110: return "hero-ghero02";
                case 111: return "hero-ghero03";
                case 112: return "hero-gherowoman";
                case 113: return "hero-nhero01";
                case 114: return "hero-nhero02";
                case 115: return "hero-rhero08";
                case 116: return "hero-rhero09";
                case 117: return "hero-rhero10";
                case 118: return "hero-rhero11";
                case 119: return "hero-keltill";
                case 120: return "hero-larax";
                default: return ClassKey(ClassicUnitClass.Hero,nation);
            }
        }

        /// <summary>Resolve the original class display name; aliases may share art but never names.</summary>
        internal static string HeroDisplayName(string sourceClass)
        {
            switch (sourceClass?.ToLowerInvariant())
            {
                case "ghero01": return "Mraxis";
                case "rhero6": return "Marius";
                case "ghero02": return "Ogox";
                case "ghero03": return "Dumnorix";
                case "gherowoman": return "Morgatha";
                case "nhero01": return "Brand";
                case "nhero02": return "Heardred";
                case "rhero08": return "Tuvius";
                case "rhero09": return "Julius";
                case "rhero10": return "Cornelius";
                case "rhero11": return "Pavonius";
                case "keltill": return "Keltill";
                case "larax": return "Larax";
                case "ghero20": return "Ercenberht";
                case "ghero21": return "Unferth";
                case "ghero22": return "Beorht";
                case "ghero23": return "Morrigu";
                case "ghero24": return "Darhinnox";
                case "rhero20": return "Caius";
                case "rhero21": return "Fabianus";
                case "rhero22": return "Nigellus";
                case "rhero23": return "Rutilianus";
                case "rhero24": return "Victor";
                default: return null;
            }
        }

        /// <summary>Prefer the individual hero portrait; retain the older faction skin as a fallback.</summary>
        internal string UnitPortraitKey(ClassicUnitClass id,Civilization nation,int unitId,string sourceClass)
        {
            if (id == ClassicUnitClass.Peasant) return CivilianKey(nation,unitId,sourceClass);
            if (id == ClassicUnitClass.Hero)
            {
                string key = HeroPortraitKey(nation,unitId,sourceClass);
                if (Get("portrait-"+key) != null) return key;
            }
            return ClassKey(id,nation);
        }

        /// <summary>Return a loaded texture or allow the caller to use independent fallback art.</summary>
        internal Texture2D Get(string id) => id != null && textures.TryGetValue(id, out var texture) ? texture : null;

        /// <summary>Resolve a command-state texture using the active faction skin.</summary>
        internal Texture2D Command(string nation, string key, int state) =>
            Get(nation + "-cmd-" + key + "-" + state);

        /// <summary>Reject arbitrary paths, oversized allocations, duplicate IDs and malformed manifests.</summary>
        internal static bool Valid(Descriptor descriptor, bool requireBaseSkin = true) =>
            ManifestError(descriptor, requireBaseSkin) == null;

        /// <summary>Normalize serializer-created empty optional fields without accepting malformed populated metadata.</summary>
        internal static Descriptor ParseDescriptor(string json)
        {
            var descriptor = JsonUtility.FromJson<Descriptor>(json);
            if (descriptor?.entries == null) return descriptor;
            foreach (var e in descriptor.entries)
            {
                if (e == null) continue;
                if (e.hotspot != null && e.hotspot.Length == 0) e.hotspot = null;
                if (e.font != null && e.font.cellWidth == 0 && e.font.cellHeight == 0 &&
                    e.font.columns == 0 && e.font.glyphCount == 0 &&
                    (e.font.advances == null || e.font.advances.Length == 0) &&
                    (e.font.mapping == null || e.font.mapping.Length == 0)) e.font = null;
            }
            return descriptor;
        }

        /// <summary>Return the first actionable validation failure while retaining all existing resource bounds.</summary>
        internal static string ManifestError(Descriptor descriptor, bool requireBaseSkin = true)
        {
            if (descriptor == null) return "Missing descriptor.";
            if (descriptor.schema != 1) return "Unsupported schema " + descriptor.schema + ".";
            if (descriptor.entries == null || descriptor.entries.Length < 4 || descriptor.entries.Length > 512)
                return "Entry count must be between 4 and 512.";
            var ids = new HashSet<string>(StringComparer.Ordinal);
            long pixels = 0, fontPixels = 0;
            foreach (var e in descriptor.entries)
            {
                if (e == null || string.IsNullOrEmpty(e.id) || e.id.Length > 64) return "Invalid entry identifier.";
                foreach (char c in e.id)
                    if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '-') return "Unsafe entry identifier.";
                if (!ids.Add(e.id)) return e.id + ": duplicate entry.";
                bool font = e.id.StartsWith("font-",StringComparison.Ordinal);
                bool cursor = e.id == "cursor-arow" || e.id == "cursor-sward";
                if (e.width < 1 || e.width > 1600 || e.height < 1 || e.height > (font ? 192 : 160))
                    return e.id + ": invalid dimensions " + e.width + "x" + e.height + ".";
                if (string.IsNullOrEmpty(e.sha256) || e.sha256.Length != 64) return e.id + ": invalid SHA-256 length.";
                foreach (char c in e.sha256)
                    if (!(c >= 'a' && c <= 'f') && !(c >= '0' && c <= '9')) return e.id + ": invalid SHA-256 encoding.";
                if (font != (e.font != null) || (font && !e.font.Valid(e.width,e.height)))
                    return e.id + ": invalid font metrics.";
                if (e.hotspot != null && (!cursor || e.width != 32 || e.height != 32 || e.hotspot.Length != 2 ||
                    e.hotspot[0] < 0 || e.hotspot[0] >= e.width || e.hotspot[1] < 0 || e.hotspot[1] >= e.height))
                    return e.id + ": invalid cursor hotspot.";
                if (font) fontPixels += (long)e.width*e.height;
                else pixels += (long)e.width*e.height;
                if (pixels > 2_000_000 || fontPixels > 1_000_000) return e.id + ": pixel budget exceeded.";
            }
            if (requireBaseSkin && !(ids.Contains("gaul-top") && ids.Contains("gaul-bottom") &&
                ids.Contains("rome-top") && ids.Contains("rome-bottom"))) return "Missing required base skin textures.";
            return null;
        }

        /// <summary>Load a bounded, hash-validated pack once per match; fail closed on invalid local data.</summary>
        internal static LocalClassicHudPack TryLoad() => TryLoadFrom(LocalClassicTerrainPack.LocalRoot);

        /// <summary>Load from an explicit root for isolated lifecycle testing; callers use the configured local root.</summary>
        internal static LocalClassicHudPack TryLoadFrom(string localRoot)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            var pack = new LocalClassicHudPack();
            try
            {
                string folder = Path.Combine(localRoot, "hud");
                byte[] json = LocalClassicTerrainPack.ReadBounded(Path.Combine(folder, "hud.json"), 262144);
                var descriptor = ParseDescriptor(System.Text.Encoding.UTF8.GetString(json));
                string error = ManifestError(descriptor);
                if (error != null) throw new InvalidDataException("Invalid HUD manifest: " + error);
                foreach (var e in descriptor.entries)
                {
                    string path = Path.Combine(folder,e.id+".png");
                    var texture = e.hotspot != null ? LoadCursor(path,e) : LocalClassicTerrainPack.LoadTexture(path,
                        e.sha256, e.width, e.height, false, false);
                    texture.wrapMode = TextureWrapMode.Clamp;
                    texture.filterMode = FilterMode.Point;
                    pack.textures.Add(e.id, texture);
                    pack.metadata.Add(e.id,e);
                }
                pack.TryLoadFidelityHud(localRoot,"hud");
                pack.TryLoadFidelityHud(localRoot,"building-hud");
                return pack;
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException ||
                ex is UnauthorizedAccessException || ex is ArgumentException || ex is InvalidOperationException ||
                ex is UnityException || ex is System.Security.SecurityException)
            {
                pack.Dispose();
                Debug.LogWarning("Local classic HUD unavailable; using packaged interface. " + ex.Message +
                    " Root: " + localRoot + ". Regenerate with manage-ck-local-art.py update --pack hud --force.");
                return null;
            }
        }

        /// <summary>Unity cursors require readable, non-mipmapped RGBA32 textures.</summary>
        private static Texture2D LoadCursor(string path, Entry e)
        {
            byte[] png = LocalClassicTerrainPack.ReadVerifiedPng(path,e.sha256,e.width,e.height);
            var texture = new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                if (!ImageConversion.LoadImage(texture,png,false) || texture.width != e.width || texture.height != e.height)
                    throw new InvalidDataException("Invalid readable cursor texture.");
                if (texture.format != TextureFormat.RGBA32)
                {
                    var pixels = texture.GetPixels32();
                    if (!texture.Reinitialize(e.width,e.height,TextureFormat.RGBA32,false))
                        throw new InvalidDataException("Cannot convert cursor to RGBA32.");
                    texture.SetPixels32(pixels); texture.Apply(false,false);
                }
                return texture;
            }
            catch { UnityEngine.Object.Destroy(texture); throw; }
        }

        /// <summary>Install the optional independently validated extension without replacing any base skin texture.</summary>
        private void TryLoadFidelityHud(string localRoot,string extension)
        {
            string folder = Path.Combine(localRoot,"fidelity",extension);
            if (!File.Exists(Path.Combine(folder,"hud.json"))) return;
            var staged = new Dictionary<string,Texture2D>(StringComparer.Ordinal);
            var stagedMetadata = new Dictionary<string,Entry>(StringComparer.Ordinal);
            try
            {
                var descriptor = ParseDescriptor(System.Text.Encoding.UTF8.GetString(
                    LocalClassicTerrainPack.ReadBounded(Path.Combine(folder,"hud.json"),131072)));
                string error = ManifestError(descriptor,false);
                if (error != null) throw new InvalidDataException("Invalid fidelity HUD manifest: " + error);
                foreach (var e in descriptor.entries)
                {
                    if (textures.ContainsKey(e.id))
                    {
                        // Old exporters duplicated a few source portraits byte-for-byte.
                        // Validate the duplicate payload, but retain the already loaded texture.
                        if (!metadata.TryGetValue(e.id,out var existing) || existing.width!=e.width ||
                            existing.height!=e.height || !string.Equals(existing.sha256,e.sha256,StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException("Fidelity HUD must not replace base textures: " + e.id);
                        LocalClassicTerrainPack.ReadVerifiedPng(Path.Combine(folder,e.id+".png"),e.sha256,e.width,e.height);
                        continue;
                    }
                    var texture = LocalClassicTerrainPack.LoadTexture(Path.Combine(folder,e.id+".png"),
                        e.sha256,e.width,e.height,false,false);
                    staged.Add(e.id,texture);
                    stagedMetadata.Add(e.id,e);
                    texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Point;
                }
                foreach (var pair in staged) textures.Add(pair.Key,pair.Value);
                foreach (var pair in stagedMetadata) metadata.Add(pair.Key,pair.Value);
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is InvalidOperationException || ex is UnityException ||
                ex is System.Security.SecurityException)
            {
                foreach (var texture in staged.Values) UnityEngine.Object.Destroy(texture);
                Debug.LogWarning("Optional fidelity HUD " + extension + " unavailable; retaining existing HUD. " + ex.Message);
            }
        }

        /// <summary>Resolve the stable original item icon without reading arbitrary file paths.</summary>
        internal Texture2D Item(ClassicItem item) => item == ClassicItem.None ? null : Get("item-"+(int)item);

        /// <summary>Map the civilian appearance to the same deterministic visual variant as its body.</summary>
        internal static string CivilianKey(Civilization nation, int id, string sourceClass = null)
        {
            if (string.Equals(sourceClass, "GVillager", StringComparison.OrdinalIgnoreCase)) return "gvillager";
            if (string.Equals(sourceClass, "GWVillager", StringComparison.OrdinalIgnoreCase)) return "gwvillager";
            if (string.Equals(sourceClass, "RVillager", StringComparison.OrdinalIgnoreCase)) return "rvillager";
            if (string.Equals(sourceClass, "RWVillager", StringComparison.OrdinalIgnoreCase)) return "rwvillager";
            return nation == Civilization.Roman ? ((id&1)==0 ? "rvillager" : "rwvillager") :
                ((id&1)==0 ? "gvillager" : "gwvillager");
        }

        /// <summary>Release only textures owned by this match.</summary>
        public void Dispose()
        {
            foreach (var texture in textures.Values) UnityEngine.Object.Destroy(texture);
            textures.Clear(); metadata.Clear();
        }
    }
}
