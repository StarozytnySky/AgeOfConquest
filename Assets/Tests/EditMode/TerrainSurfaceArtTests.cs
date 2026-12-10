using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Aoc.Tests
{
    /// <summary>Validate the texture package and logical-to-visual mapping without requiring a graphics device.</summary>
    public sealed class TerrainSurfaceArtTests
    {
        /// <summary>Verify imported texture dimensions, repeat mode, mipmaps, and sRGB/linear separation.</summary>
        [TestCase("Grass")]
        [TestCase("Earth")]
        [TestCase("Rock")]
        [TestCase("Snow")]
        public void TexturePairIsImportedCorrectly(string layer)
        {
            foreach (string suffix in new[] { "_Albedo", "_Surface" })
            {
                string name = layer + suffix;
                Texture2D texture = Resources.Load<Texture2D>("AocTerrain/" + name);
                Assert.That(texture, Is.Not.Null, name);
                Assert.That(texture.width, Is.EqualTo(512), name);
                Assert.That(texture.height, Is.EqualTo(512), name);
                Assert.That(texture.wrapMode, Is.EqualTo(TextureWrapMode.Repeat), name);
                Assert.That(texture.mipmapCount, Is.GreaterThan(1), name);
                var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) as TextureImporter;
                Assert.That(importer, Is.Not.Null, name);
                Assert.That(importer.sRGBTexture, Is.EqualTo(suffix == "_Albedo"), name);
                Assert.That(importer.alphaIsTransparency, Is.False, name);
            }
        }

        /// <summary>Encode each logical category, including water exclusion and main road emphasis.</summary>
        [TestCase(TerrainSurface.Grass, RoadKind.None, 0, 0, 0, 255)]
        [TestCase(TerrainSurface.Highland, RoadKind.None, 105, 0, 0, 255)]
        [TestCase(TerrainSurface.Rock, RoadKind.None, 255, 0, 0, 255)]
        [TestCase(TerrainSurface.Grass, RoadKind.Local, 0, 255, 0, 255)]
        [TestCase(TerrainSurface.Highland, RoadKind.Main, 105, 255, 255, 255)]
        [TestCase(TerrainSurface.Water, RoadKind.Main, 0, 0, 0, 0)]
        public void MaskChannelsAreIndependent(TerrainSurface surface, RoadKind road, int r, int g, int b, int a)
        {
            Assert.That(TerrainSurfaceArt.Encode(surface, road), Is.EqualTo(new Color32((byte)r, (byte)g, (byte)b, (byte)a)));
        }

        /// <summary>Verify world-aligned row-major samples with the actual road network.</summary>
        [Test]
        public void MaskMatchesGeneratedWorld()
        {
            var terrain = new ProceduralTerrain(WorldLayout.Prototype, 1729);
            var roads = new WorldRoads(new WorldVegetation(terrain, ForestDensity.None));
            Color32[] mask = TerrainSurfaceArt.BuildMask(terrain, roads);
            Assert.That(mask.Length, Is.EqualTo(terrain.Columns * terrain.Rows));
            int roadCells = 0;
            for (int z = 0; z < terrain.Rows; z++)
            for (int x = 0; x < terrain.Columns; x++)
            {
                Color32 pixel = mask[z * terrain.Columns + x];
                Assert.That(pixel, Is.EqualTo(TerrainSurfaceArt.Encode(terrain.SurfaceAt(x, z), roads.At(x, z))));
                if (pixel.g == 255) roadCells++;
            }
            Assert.That(roadCells, Is.EqualTo(roads.RoadCellCount));
            Assert.That(roadCells, Is.GreaterThan(0));
        }

        /// <summary>The packaged shader must be present even in headless Unity tests.</summary>
        [Test]
        public void TerrainShaderIsPackaged()
        {
            Shader shader = Resources.Load<Shader>("AocTerrainSurface");
            Assert.That(shader, Is.Not.Null);
            Assert.That(ShaderUtil.ShaderHasError(shader), Is.False);
        }
    }
}
