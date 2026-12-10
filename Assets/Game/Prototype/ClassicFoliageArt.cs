using Aoc.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aoc.Prototype
{
    /// <summary>Original atlas-backed foliage cards with a shared foot anchor and optional ground shadows.</summary>
    internal static class ClassicFoliageArt
    {
        internal const int AtlasWidth = 1024, AtlasHeight = 2048;

        /// <summary>Load the atlas only when all required assets are usable and no tactical mesh overrides are present.</summary>
        internal static bool TryLoad(WorldArtCatalog catalog, out Shader shader, out Texture2D texture)
        {
            shader = Resources.Load<Shader>("AocClassicFoliage");
            texture = Resources.Load<Texture2D>("AocClassicFoliageAtlas");
            if (shader == null || !shader.isSupported || texture == null ||
                texture.width != AtlasWidth || texture.height != AtlasHeight) return false;
            if (catalog != null)
            {
                for (int i = 0; i < 6; i++)
                    if (WorldArtCatalog.At(catalog.plants,i,WorldArtCatalog.PlantEnvelope) != null) return false;
                for (int i = 0; i < 3; i++)
                    if (WorldArtCatalog.At(catalog.distantCrowns,i,WorldArtCatalog.PlantEnvelope) != null) return false;
            }
            return true;
        }

        /// <summary>Build a unit card anchored at the authored trunk base, 224 pixels from the top.</summary>
        internal static Mesh CreateCard()
        {
            var mesh = new Mesh { name = "Classic foliage card" };
            mesh.vertices = new[] { new Vector3(-.5f,-.125f,0), new Vector3(.5f,-.125f,0),
                new Vector3(.5f,.875f,0), new Vector3(-.5f,.875f,0) };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.triangles = new[] { 0,2,1,0,3,2 };
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(2f,2f,2f));
            return mesh;
        }

        /// <summary>Maintain ground anchoring while making tree crowns visually prominent; no collision change.</summary>
        internal static Vector3 CardScale(PlantKind kind, float height)
        {
            if (kind == PlantKind.Pine) return new Vector3(height*.87f,height*.94f,height);
            if (kind == PlantKind.Oak || kind == PlantKind.Willow)
                return new Vector3(height*1.18f,height*.96f,height);
            return new Vector3(height*1.65f,height*1.2f,height);
        }

        /// <summary>Season tint is restrained because the artwork already contains baked shading.</summary>
        internal static Color Tint(WorldSeason season, int kind)
        {
            if (season == WorldSeason.Spring) return new Color(.97f,1.05f,.96f);
            if (season == WorldSeason.Autumn && kind != (int)PlantKind.Pine) return new Color(1.16f,.86f,.62f);
            if (season == WorldSeason.Winter) return new Color(.92f,.96f,1.06f);
            return Color.white;
        }

        /// <summary>Create one shared material per species or a single alpha-blended ground shadow material.</summary>
        internal static Material CreateMaterial(Shader shader, Texture2D texture, WorldSeason season, int kind, bool instancing, bool shadow = false)
        {
            var material = new Material(shader) { name = shadow ? "Classic foliage shadow" : "Classic foliage " + kind,
                mainTexture = texture, enableInstancing = instancing };
            material.SetFloat("_Kind",kind);
            material.color = Tint(season,kind);
            if (shadow)
            {
                material.renderQueue = 2460;
                material.SetFloat("_Shadow",1);
                material.SetFloat("_ZWrite",0);
                material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            }
            return material;
        }
    }
}
