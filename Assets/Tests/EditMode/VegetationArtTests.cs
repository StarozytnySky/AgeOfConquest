using Aoc.Prototype;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Aoc.Tests
{
    /// <summary>Geometry, import and override contracts for the original foliage pack.</summary>
    public sealed class VegetationArtTests
    {
        /// <summary>Every built-in slot has bounded, textured, non-degenerate triangles.</summary>
        [TestCase(0, false, 400)]
        [TestCase(1, false, 200)]
        [TestCase(2, false, 400)]
        [TestCase(3, false, 300)]
        [TestCase(4, false, 60)]
        [TestCase(5, false, 64)]
        [TestCase(6, false, 60)]
        [TestCase(0, true, 60)]
        [TestCase(1, true, 60)]
        [TestCase(2, true, 60)]
        public void GeometryFitsContract(int kind, bool distant, int budget)
        {
            Mesh mesh = VegetationArt.Create(kind, distant);
            try
            {
                Assert.That(WorldArtCatalog.Fits(mesh, WorldArtCatalog.PlantEnvelope), Is.True);
                Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
                Assert.That(mesh.colors.Length, Is.EqualTo(mesh.vertexCount));
                Assert.That(mesh.normals.Length, Is.EqualTo(mesh.vertexCount));
                var indices = mesh.triangles;
                var vertices = mesh.vertices;
                Assert.That(indices.Length / 3, Is.LessThanOrEqualTo(budget));
                for (int i = 0; i < indices.Length; i += 3)
                {
                    Vector3 a = vertices[indices[i]], b = vertices[indices[i+1]], c = vertices[indices[i+2]];
                    Assert.That(Vector3.Cross(b-a,c-a).sqrMagnitude, Is.GreaterThan(1e-12f));
                }
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        /// <summary>Mesh generation is deterministic and does not advance Unity's random generator.</summary>
        [Test]
        public void GeometryIsDeterministic()
        {
            var previous = Random.state;
            Mesh a = VegetationArt.Create(0), b = VegetationArt.Create(0);
            try
            {
                CollectionAssert.AreEqual(a.vertices, b.vertices);
                CollectionAssert.AreEqual(a.triangles, b.triangles);
                CollectionAssert.AreEqual(a.colors, b.colors);
                Assert.That(Random.state, Is.EqualTo(previous));
            }
            finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); }
        }

        /// <summary>Detail maps are linear, tileable, mipmapped resources.</summary>
        [TestCase("Bark")]
        [TestCase("Leaves")]
        public void DetailTextureImports(string name)
        {
            var texture = Resources.Load<Texture2D>("AocVegetation/" + name);
            Assert.That(texture, Is.Not.Null);
            Assert.That(texture.width, Is.EqualTo(256));
            Assert.That(texture.height, Is.EqualTo(256));
            Assert.That(texture.mipmapCount, Is.GreaterThan(1));
            Assert.That(texture.wrapMode, Is.EqualTo(TextureWrapMode.Repeat));
            var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) as TextureImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.sRGBTexture, Is.False);
        }

        /// <summary>Custom mesh overrides never inherit the built-in detail texture interpretation.</summary>
        [Test]
        public void BuiltInDetailIsOptInPerMaterial()
        {
            var shader = Resources.Load<Shader>("AocEnvironmentSurface");
            Assert.That(shader, Is.Not.Null);
            Assert.That(ShaderUtil.ShaderHasError(shader), Is.False);
            var material = new Material(shader);
            try
            {
                VegetationArt.Configure(material, true, true);
                Assert.That(material.GetFloat("_PlantArt"), Is.EqualTo(1));
                Assert.That(material.GetTexture("_PlantTexture").name, Is.EqualTo("Bark"));
                VegetationArt.Configure(material, false, false);
                Assert.That(material.GetFloat("_PlantArt"), Is.Zero);
                VegetationArt.Configure(material, true, false);
                Assert.That(material.GetTexture("_PlantTexture").name, Is.EqualTo("Leaves"));
            }
            finally { Object.DestroyImmediate(material); }
        }
    }
}
