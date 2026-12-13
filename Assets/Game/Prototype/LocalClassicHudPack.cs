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
        }

        [Serializable] internal sealed class Descriptor
        {
            public int schema;
            public Entry[] entries;
        }

        private readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>(StringComparer.Ordinal);

        /// <summary>Map the immutable nation to its original HUD style.</summary>
        internal static string Nation(Civilization nation) => nation == Civilization.Roman ? "rome" : "gaul";

        /// <summary>Resolve a concrete class; the generic hero has national art.</summary>
        internal static string ClassKey(ClassicUnitClass id, Civilization nation) =>
            id == ClassicUnitClass.Hero ? Nation(nation) + "-hero" : id.ToString().ToLowerInvariant();

        /// <summary>Return a loaded texture or allow the caller to use independent fallback art.</summary>
        internal Texture2D Get(string id) => id != null && textures.TryGetValue(id, out var texture) ? texture : null;

        /// <summary>Resolve a command-state texture using the active faction skin.</summary>
        internal Texture2D Command(string nation, string key, int state) =>
            Get(nation + "-cmd-" + key + "-" + state);

        /// <summary>Reject arbitrary paths, oversized allocations, duplicate IDs and malformed manifests.</summary>
        internal static bool Valid(Descriptor descriptor, bool requireBaseSkin = true)
        {
            if (descriptor == null || descriptor.schema != 1 || descriptor.entries == null ||
                descriptor.entries.Length < 4 || descriptor.entries.Length > 400) return false;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            long pixels = 0;
            foreach (var e in descriptor.entries)
            {
                if (e == null || string.IsNullOrEmpty(e.id) || e.id.Length > 64 ||
                    e.width < 1 || e.width > 1600 || e.height < 1 || e.height > 160 ||
                    string.IsNullOrEmpty(e.sha256) || e.sha256.Length != 64 || !ids.Add(e.id)) return false;
                foreach (char c in e.id)
                    if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '-') return false;
                foreach (char c in e.sha256)
                    if (!(c >= 'a' && c <= 'f') && !(c >= '0' && c <= '9')) return false;
                pixels += (long)e.width * e.height;
                if (pixels > 2_000_000) return false;
            }
            return !requireBaseSkin || (ids.Contains("gaul-top") && ids.Contains("gaul-bottom") &&
                   ids.Contains("rome-top") && ids.Contains("rome-bottom"));
        }

        /// <summary>Load a bounded, hash-validated pack once per match; fail closed on invalid local data.</summary>
        internal static LocalClassicHudPack TryLoad()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            var pack = new LocalClassicHudPack();
            try
            {
                string folder = Path.Combine(LocalClassicTerrainPack.LocalRoot, "hud");
                byte[] json = LocalClassicTerrainPack.ReadBounded(Path.Combine(folder, "hud.json"), 131072);
                var descriptor = JsonUtility.FromJson<Descriptor>(System.Text.Encoding.UTF8.GetString(json));
                if (!Valid(descriptor)) throw new InvalidDataException("Invalid HUD manifest.");
                foreach (var e in descriptor.entries)
                {
                    var texture = LocalClassicTerrainPack.LoadTexture(Path.Combine(folder, e.id + ".png"),
                        e.sha256, e.width, e.height, false, false);
                    texture.wrapMode = TextureWrapMode.Clamp;
                    texture.filterMode = FilterMode.Point;
                    pack.textures.Add(e.id, texture);
                }
                pack.TryLoadFidelityHud();
                return pack;
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException ||
                ex is UnauthorizedAccessException || ex is ArgumentException || ex is InvalidOperationException ||
                ex is UnityException || ex is System.Security.SecurityException)
            {
                pack.Dispose();
                Debug.LogWarning("Local classic HUD unavailable; using packaged interface. " + ex.Message);
                return null;
            }
        }

        /// <summary>Install the optional independently validated extension without replacing any base skin texture.</summary>
        private void TryLoadFidelityHud()
        {
            string folder = Path.Combine(LocalClassicTerrainPack.LocalRoot,"fidelity","hud");
            if (!File.Exists(Path.Combine(folder,"hud.json"))) return;
            var staged = new Dictionary<string,Texture2D>(StringComparer.Ordinal);
            try
            {
                var descriptor = JsonUtility.FromJson<Descriptor>(System.Text.Encoding.UTF8.GetString(
                    LocalClassicTerrainPack.ReadBounded(Path.Combine(folder,"hud.json"),131072)));
                if (!Valid(descriptor,false)) throw new InvalidDataException("Invalid fidelity HUD manifest.");
                foreach (var e in descriptor.entries)
                {
                    if (textures.ContainsKey(e.id)) throw new InvalidDataException("Fidelity HUD must not replace base textures.");
                    var texture = LocalClassicTerrainPack.LoadTexture(Path.Combine(folder,e.id+".png"),
                        e.sha256,e.width,e.height,false,false);
                    staged.Add(e.id,texture);
                    texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Point;
                }
                foreach (var pair in staged) textures.Add(pair.Key,pair.Value);
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is InvalidOperationException || ex is UnityException ||
                ex is System.Security.SecurityException)
            {
                foreach (var texture in staged.Values) UnityEngine.Object.Destroy(texture);
                Debug.LogWarning("Optional fidelity HUD unavailable; retaining base HUD. " + ex.Message);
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
            textures.Clear();
        }
    }
}
