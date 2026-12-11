using System;
using System.IO;
using Aoc.Simulation;
using UnityEngine;

namespace Aoc.Prototype
{
    /// <summary>Optional local native-pixel foliage atlas; grass and shadows retain independent art.</summary>
    internal static class LocalClassicFoliagePack
    {
        [Serializable]
        internal sealed class Entry
        {
            public int kind, variant, left, top, width, height;
        }

        [Serializable]
        internal sealed class Descriptor
        {
            public int schema, width, height, tile, originX, originY;
            public string season, sha256;
            public Entry[] entries;
        }

        /// <summary>Map the generated seasons to the observed original art folders.</summary>
        internal static string Season(WorldSeason season) => season == WorldSeason.Winter ? "W" : season == WorldSeason.Autumn ? "A" : "S";

        /// <summary>Validate all fixed slots and origin-relative crops before reading PNG bytes.</summary>
        internal static bool Valid(Descriptor d, string season)
        {
            if (d == null || d.schema != 1 || d.season != season || d.width != 2048 || d.height != 2048 ||
                d.tile != 512 || d.originX != 256 || d.originY != 384 || d.sha256 == null || d.sha256.Length != 64 ||
                d.entries == null || d.entries.Length != 12) return false;
            for (int i=0;i<12;i++)
            {
                Entry e=d.entries[i];
                if (e == null || e.kind != i/3 || e.variant != i%3 || e.width < 1 || e.height < 1 ||
                    e.width > 510 || e.height > 510 || e.left < -255 || e.top < -383 ||
                    e.left > 255-e.width || e.top > 127-e.height) return false;
            }
            return true;
        }

        /// <summary>Load exactly one seasonal pack or retain the packaged fallback.</summary>
        internal static Texture2D TryLoad(WorldSeason season)
        {
            try
            {
                string key = Season(season);
                string folder = Path.Combine(LocalClassicTerrainPack.LocalRoot,"foliage-"+key.ToLowerInvariant());
                byte[] json = LocalClassicTerrainPack.ReadBounded(Path.Combine(folder,"foliage.json"),65536);
                var d = JsonUtility.FromJson<Descriptor>(System.Text.Encoding.UTF8.GetString(json));
                if (!Valid(d,key)) throw new InvalidDataException("Invalid foliage descriptor.");
                var texture = LocalClassicTerrainPack.LoadTexture(Path.Combine(folder,"foliage.png"),d.sha256,2048,2048,false,false);
                texture.filterMode = FilterMode.Point; texture.wrapMode = TextureWrapMode.Clamp;
                return texture;
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is InvalidOperationException || ex is UnityException || ex is System.Security.SecurityException)
            {
                Debug.LogWarning("Local classic foliage unavailable; using packaged art. " + ex.Message);
                return null;
            }
        }

        /// <summary>Preserve native aspect and seasonal proportions using a shared non-winter nominal span per kind.</summary>
        internal static Vector3 CardScale(PlantKind kind,float height)
        {
            // Max observed spring extent above the XML origin in each group; not an original world unit measurement.
            float nominal = kind == PlantKind.Oak ? 233f : kind == PlantKind.Pine ? 278f : kind == PlantKind.Willow ? 199f : 90f;
            float scale = height*512f/nominal;
            return new Vector3(scale,scale,scale);
        }
    }
}
