using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Aoc.Tests
{
    /// <summary>Asset import and geometry contracts for the classic environment pack.</summary>
    public sealed class ClassicEnvironmentArtTests
    {
        /// <summary>Every diffuse terrain layer uses the same repeatable import contract.</summary>
        [TestCase("Grass")]
        [TestCase("Meadow")]
        [TestCase("DryGrass")]
        [TestCase("Earth")]
        [TestCase("Rock")]
        [TestCase("Sand")]
        [TestCase("Road")]
        [TestCase("Snow")]
        public void TerrainLayerImports(string name)
        {
            Texture2D texture = Resources.Load<Texture2D>("AocClassicTerrain/" + name);
            Assert.That(texture, Is.Not.Null);
            Assert.That(texture.width, Is.EqualTo(512));
            Assert.That(texture.height, Is.EqualTo(512));
            Assert.That(texture.wrapMode, Is.EqualTo(TextureWrapMode.Repeat));
            Assert.That(texture.mipmapCount, Is.GreaterThan(1));
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));
            Assert.That(importer.sRGBTexture, Is.True);
        }

        /// <summary>The atlas retains its full layout and cutout alpha without cross-cell mipmaps.</summary>
        [Test]
        public void FoliageAtlasImports()
        {
            Texture2D atlas = Resources.Load<Texture2D>("AocClassicFoliageAtlas");
            Assert.That(atlas, Is.Not.Null);
            Assert.That(atlas.width, Is.EqualTo(ClassicFoliageArt.AtlasWidth));
            Assert.That(atlas.height, Is.EqualTo(ClassicFoliageArt.AtlasHeight));
            Assert.That(atlas.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
            Assert.That(atlas.mipmapCount, Is.EqualTo(1));
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(atlas));
            Assert.That(importer.alphaIsTransparency, Is.True);
        }

        /// <summary>The card has two triangles and the trunk anchor is 224/256 of the card height from its top.</summary>
        [Test]
        public void CardAnchorAndGeometry()
        {
            Mesh mesh = ClassicFoliageArt.CreateCard();
            try
            {
                Assert.That(mesh.vertexCount, Is.EqualTo(4));
                Assert.That(mesh.GetIndexCount(0), Is.EqualTo(6));
                Assert.That(mesh.vertices[0].y, Is.EqualTo(-.125f));
                Assert.That(mesh.vertices[2].y, Is.EqualTo(.875f));
                Assert.That(mesh.bounds.Contains(new Vector3(0,0,.8f)), Is.True);
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        /// <summary>All five plant kinds retain positive, height-proportional visual envelopes.</summary>
        [TestCase(PlantKind.Oak)]
        [TestCase(PlantKind.Pine)]
        [TestCase(PlantKind.Willow)]
        [TestCase(PlantKind.Shrub)]
        [TestCase(PlantKind.Grass)]
        public void ScaleIsProportional(PlantKind kind)
        {
            Vector3 a = ClassicFoliageArt.CardScale(kind,1);
            Assert.That(a.x, Is.GreaterThan(0));
            Assert.That(a.y, Is.GreaterThan(0));
            Assert.That(ClassicFoliageArt.CardScale(kind,2), Is.EqualTo(a*2));
        }

        /// <summary>Both new shaders must import without reported compilation errors.</summary>
        [TestCase("AocClassicTerrain")]
        [TestCase("AocClassicFoliage")]
        public void ShaderImports(string name)
        {
            Shader shader = Resources.Load<Shader>(name);
            Assert.That(shader, Is.Not.Null);
            Assert.That(ShaderUtil.ShaderHasError(shader), Is.False);
        }
        /// <summary>Fog edge preview expands only neighboring chunks and does not wrap across rows.</summary>
        [Test]
        public void FogEdgeCoverage()
        {
            var source=new bool[12]; var target=new bool[12];
            source[3]=true;
            FogOverlayRenderer.ExpandEdgeCoverage(source,target,4);
            for (int i=0;i<target.Length;i++)
                Assert.That(target[i],Is.EqualTo(i==2 || i==3 || i==6 || i==7),"chunk "+i);
            Assert.That(source[2],Is.False);
            source[3]=false;
            FogOverlayRenderer.ExpandEdgeCoverage(source,target,4);
            Assert.That(System.Array.Exists(target,x=>x),Is.False);
        }

    }
}
