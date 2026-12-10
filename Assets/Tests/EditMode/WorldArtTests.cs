using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    /// <summary>Catalog contracts and shared presentation policies independent of a running match.</summary>
    public sealed class WorldArtTests
    {
        /// <summary>An empty catalog is valid and requires no imported art.</summary>
        [Test]
        public void EmptyCatalogIsValid()
        {
            var catalog = ScriptableObject.CreateInstance<WorldArtCatalog>();
            try
            {
                Assert.That(catalog.Validate(), Is.Empty);
                Assert.That(WorldArtCatalog.At(catalog.unitNear, 0, WorldArtCatalog.UnitEnvelope(false)), Is.Null);
            }
            finally { Object.DestroyImmediate(catalog); }
        }

        /// <summary>Missing slots fall back instead of indexing malformed serialized arrays.</summary>
        [Test]
        public void MalformedArrayFallsBack()
        {
            var catalog = ScriptableObject.CreateInstance<WorldArtCatalog>();
            try
            {
                catalog.unitNear = new Mesh[1];
                catalog.plants = null;
                Assert.That(catalog.Validate().Count, Is.EqualTo(2));
                Assert.That(WorldArtCatalog.At(catalog.unitNear, 4, WorldArtCatalog.UnitEnvelope(false)), Is.Null);
                Assert.That(WorldArtCatalog.At(catalog.plants, 0, WorldArtCatalog.PlantEnvelope), Is.Null);
            }
            finally { Object.DestroyImmediate(catalog); }
        }

        /// <summary>Accept valid geometry and reject out-of-envelope and multi-submesh assets.</summary>
        [Test]
        public void MeshContract()
        {
            var mesh = new Mesh();
            try
            {
                mesh.vertices = new[] { Vector3.zero, new Vector3(.3f, 0, 0), new Vector3(0, .4f, 0) };
                mesh.triangles = new[] { 0, 1, 2 };
                mesh.RecalculateBounds();
                Assert.That(WorldArtCatalog.Fits(mesh, WorldArtCatalog.UnitEnvelope(false)), Is.True);
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10);
                Assert.That(WorldArtCatalog.Fits(mesh, WorldArtCatalog.UnitEnvelope(false)), Is.False);
                mesh.RecalculateBounds();
                mesh.subMeshCount = 2;
                Assert.That(WorldArtCatalog.Fits(mesh, WorldArtCatalog.UnitEnvelope(false)), Is.False);
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        /// <summary>All five archetypes have separate near/far stable slots.</summary>
        [Test]
        public void UnitSlotsAreUnique()
        {
            var slots = new System.Collections.Generic.HashSet<int>();
            foreach (UnitKind kind in System.Enum.GetValues(typeof(UnitKind)))
            {
                Assert.That(slots.Add(UnitArtLibrary.MeshIndex(kind, false)), Is.True);
                Assert.That(slots.Add(UnitArtLibrary.MeshIndex(kind, true)), Is.True);
            }
            Assert.That(slots.Count, Is.EqualTo(UnitArtLibrary.MeshCount));
        }

        /// <summary>Selected units keep detail and camera zoom uses hysteresis.</summary>
        [Test]
        public void LodHysteresis()
        {
            Assert.That(UnitArtLibrary.IsDistant(10, false, false), Is.True);
            Assert.That(UnitArtLibrary.IsDistant(12, false, false), Is.False);
            Assert.That(UnitArtLibrary.IsDistant(12, false, true), Is.True);
            Assert.That(UnitArtLibrary.IsDistant(14, false, true), Is.False);
            Assert.That(UnitArtLibrary.IsDistant(1, true, true), Is.False);
        }

        /// <summary>Fallback meshes are present and their union encloses every assigned mesh.</summary>
        [Test]
        public void FallbackLibraryHasConservativeBounds()
        {
            var library = new UnitArtLibrary(null);
            foreach (Mesh mesh in library.Meshes)
            {
                Assert.That(mesh, Is.Not.Null);
                Assert.That(library.CombinedBounds.Contains(mesh.bounds.min), Is.True);
                Assert.That(library.CombinedBounds.Contains(mesh.bounds.max), Is.True);
            }
            Assert.That(library.GroundOffset(UnitKind.Infantry, false), Is.GreaterThan(0));
        }

        /// <summary>Resolve an imported override without taking ownership of the source mesh.</summary>
        [Test]
        public void ValidOverrideIsSharedAndGrounded()
        {
            var catalog = ScriptableObject.CreateInstance<WorldArtCatalog>();
            var mesh = new Mesh();
            try
            {
                mesh.vertices = new[] { new Vector3(-.2f, -.3f, 0), new Vector3(.2f, -.3f, 0), new Vector3(0, .4f, 0) };
                mesh.triangles = new[] { 0, 1, 2 };
                mesh.RecalculateBounds();
                catalog.unitNear[(int)UnitKind.Hero] = mesh;
                var library = new UnitArtLibrary(catalog);
                Assert.That(library.Meshes[UnitArtLibrary.MeshIndex(UnitKind.Hero, false)], Is.SameAs(mesh));
                Assert.That(library.GroundOffset(UnitKind.Hero, false), Is.EqualTo(.39f).Within(.0001f));
                Assert.That(library.Meshes[UnitArtLibrary.MeshIndex(UnitKind.Hero, true)], Is.Not.SameAs(mesh));
                Assert.That(catalog.Validate(), Is.Empty);
            }
            finally { Object.DestroyImmediate(catalog); Object.DestroyImmediate(mesh); }
        }

        /// <summary>Texture coordinates remain continuous across adjacent chunks.</summary>
        [Test]
        public void TerrainUvUsesWorldCoordinates()
        {
            Assert.That(WorldArtCatalog.TerrainUv(-32 + 32, -64 + 32), Is.EqualTo(WorldArtCatalog.TerrainUv(0, -32)));
            Assert.That(WorldArtCatalog.TerrainUv(4, -4) - WorldArtCatalog.TerrainUv(0, 0), Is.EqualTo(new Vector2(1, -1)));
        }
    }
}
