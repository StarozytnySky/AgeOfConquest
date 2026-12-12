using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    /// <summary>Validate presentation-only architecture mapping and descriptor contracts.</summary>
    public sealed class ClassicArchitectureTests
    {
        /// <summary>Resolve founding style independently of current owner.</summary>
        [TestCase(SettlementKind.City, 0, 0)]
        [TestCase(SettlementKind.City, 1, 1)]
        [TestCase(SettlementKind.Fortress, 0, 0)]
        [TestCase(SettlementKind.Fortress, 1, 1)]
        [TestCase(SettlementKind.GallicOutpost, 1, 2)]
        [TestCase(SettlementKind.RomanOutpost, 0, 3)]
        [TestCase(SettlementKind.Village, 0, 4)]
        [TestCase(SettlementKind.Village, 1, 5)]
        public void SiteMapping(SettlementKind kind, int nation, int expected) =>
            Assert.That(LocalClassicArchitecturePack.SiteIndex(kind, nation), Is.EqualTo(expected));

        /// <summary>Build a valid synthetic descriptor with separated entries.</summary>
        private static LocalClassicArchitecturePack.Descriptor Descriptor()
        {
            var value = new LocalClassicArchitecturePack.Descriptor
            {
                schema = 1, season = "AS", width = 2048, height = 512,
                sha256 = new string('a',64), pixelsPerWorldUnit = 44,
                entries = new LocalClassicArchitecturePack.Entry[12]
            };
            for (int i = 0; i < 12; i++)
                value.entries[i] = new LocalClassicArchitecturePack.Entry
                { id = LocalClassicArchitecturePack.Ids[i], x = 2 + i * 40, y = 2,
                    width = 32, height = 48, left = -16, top = -35 };
            return value;
        }

        /// <summary>Reject overlap, wrong identity, invalid scale and wrong season.</summary>
        [Test]
        public void DescriptorChecks()
        {
            var value = Descriptor();
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS"), Is.True);
            Assert.That(LocalClassicArchitecturePack.Valid(value,"W"), Is.False);
            value.entries[1].x = value.entries[0].x;
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS"), Is.False);
            value = Descriptor(); value.entries[0].id = "other";
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS"), Is.False);
            value = Descriptor(); value.pixelsPerWorldUnit = float.NaN;
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS"), Is.False);
        }

        /// <summary>Extended descriptors require the three additional IDs while legacy packs remain valid.</summary>
        [Test]
        public void MapObjectDescriptorChecks()
        {
            var value = Descriptor();
            value.schema = 2;
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS"), Is.False);
            System.Array.Resize(ref value.entries,15);
            for (int i = 12; i < 15; i++)
                value.entries[i] = new LocalClassicArchitecturePack.Entry
                {
                    id = LocalClassicArchitecturePack.EntryId(i), x = 2 + i * 40, y = 2,
                    width = 32, height = 48, left = -16, top = -35
                };
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS"), Is.True);
            value.entries[14].id = "cave-south-west";
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS"), Is.False);
        }

        /// <summary>Directional packs are optional and cannot replace the gameplay architecture atlas.</summary>
        [Test]
        public void DirectionalPackChecks()
        {
            var value = Descriptor();
            value.schema = 3;
            value.entries = new LocalClassicArchitecturePack.Entry[32];
            for (int i = 0; i < value.entries.Length; i++)
                value.entries[i] = new LocalClassicArchitecturePack.Entry
                {
                    id = LocalClassicArchitecturePack.FortificationEntryId(i),
                    x = 2 + i * 40, y = 2, width = 32, height = 48, left = -16, top = -35
                };
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS",true), Is.True);
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS"), Is.False);
            Assert.That(LocalClassicArchitecturePack.Valid(value,"W",true), Is.False);
            Assert.That(value.entries[0].id, Is.EqualTo("gaul-short-wall-0"));
            Assert.That(value.entries[15].id, Is.EqualTo("gaul-long-wall-7"));
            Assert.That(value.entries[31].id, Is.EqualTo("roman-long-wall-7"));
            value.entries[31].id = value.entries[30].id;
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS",true), Is.False);
        }

        /// <summary>Map the undirected projected prototype wall axis to the appropriate source sample.</summary>
        [TestCase(0,1,0,2)]
        [TestCase(0,0,1,0)]
        [TestCase(0,1,1,1)]
        [TestCase(0,1,-1,3)]
        [TestCase(1,-1,-1,17)]
        public void ShortWallAxisMapping(int nation, int x, int y, int expected)
        {
            Assert.That(ClassicSettlementRenderer.ShortWallIndex(nation,new Vector2(x,y)), Is.EqualTo(expected));
        }

        /// <summary>Each visible gate action must select the policy it advertises.</summary>
        [TestCase(1, ClassicGateMode.Automatic)]
        [TestCase(2, ClassicGateMode.Open)]
        [TestCase(3, ClassicGateMode.Closed)]
        public void GateActionMapping(int row, ClassicGateMode expected) =>
            Assert.That(PrototypeView.GatePanelMode(row), Is.EqualTo(expected));

        /// <summary>Map the source top-left to its screen-plane offset regardless of depth lift.</summary>
        [Test]
        public void XmlOriginPreserved()
        {
            var go = new GameObject("Architecture projection");
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.orthographic = true;
                camera.transform.rotation = Quaternion.Euler(45,45,0);
                var e = Descriptor().entries[0];
                var origin = new Vector3(3,2,4);
                Matrix4x4 m = e.Matrix(origin,camera,44);
                Vector3 topLeft = m.MultiplyPoint3x4(new Vector3(-.5f,.875f,0));
                Assert.That(Vector3.Dot(topLeft-origin,camera.transform.right), Is.EqualTo(e.left/44f).Within(.0001f));
                Assert.That(Vector3.Dot(topLeft-origin,camera.transform.up), Is.EqualTo(-e.top/44f).Within(.0001f));
                Vector3 bottom = m.MultiplyPoint3x4(new Vector3(-.5f,-.125f,0));
                Assert.That(Vector3.Dot(bottom-origin,camera.transform.up),
                    Is.EqualTo(-(e.top+e.height)/44f).Within(.0001f));
                Assert.That(Vector3.Dot(topLeft-bottom,camera.transform.forward),Is.EqualTo(0f).Within(.0001f));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
