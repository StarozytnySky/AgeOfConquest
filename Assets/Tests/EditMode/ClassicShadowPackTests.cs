using Aoc.Prototype;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    public sealed class ClassicShadowPackTests
    {
        [Test]
        public void ValidateMatchedAtlas()
        {
            var d = new LocalClassicShadowPack.Descriptor
            {
                schema=1, width=64, height=64, sha256=new string('a',64), pixelsPerWorldUnit=44,
                entries=new[] { new LocalClassicUnitPack.Entry { x=2,y=2,width=20,height=20,left=-10,top=-20 } }
            };
            Assert.That(LocalClassicShadowPack.Valid(d,1,512,44),Is.True);
            Assert.That(LocalClassicShadowPack.Valid(d,2,512,44),Is.False);
            Assert.That(LocalClassicShadowPack.Valid(d,1,512,45),Is.False);
            d.entries[0].x=63;
            Assert.That(LocalClassicShadowPack.Valid(d,1,512,44),Is.False);
        }

        /// <summary>Only the legacy architecture prefix or its appended camp slot is valid.</summary>
        [TestCase(12,true)]
        [TestCase(13,true)]
        [TestCase(14,false)]
        [TestCase(15,false)]
        public void ArchitectureShadowCount(int count,bool expected)
        {
            var d = new LocalClassicShadowPack.Descriptor
            {
                schema=1,width=128,height=128,sha256=new string('a',64),pixelsPerWorldUnit=44,
                entries=new LocalClassicUnitPack.Entry[count]
            };
            for (int i=0;i<count;i++) d.entries[i]=new LocalClassicUnitPack.Entry { x=2+i%4*24,y=2+i/4*24,width=20,height=20 };
            Assert.That(LocalClassicShadowPack.Valid(d,0,1024,44),Is.EqualTo(expected));
        }

        [Test]
        public void GroundProjectionPreservesScreenCrop()
        {
            var go = new GameObject("Shadow test camera");
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.orthographic = true;
                camera.transform.rotation = Quaternion.Euler(45,45,0);
                var e = new LocalClassicUnitPack.Entry { width=48,height=30,left=-20,top=-12 };
                Vector3 origin = new Vector3(3,2,4);
                Matrix4x4 m = LocalClassicShadowPack.GroundMatrix(e,origin,camera,44);
                Vector3 topLeft = m.MultiplyPoint3x4(new Vector3(-.5f,.875f,0));
                Vector3 bottomRight = m.MultiplyPoint3x4(new Vector3(.5f,-.125f,0));
                Assert.That(topLeft.y,Is.EqualTo(origin.y).Within(.0001f));
                Assert.That(bottomRight.y,Is.EqualTo(origin.y).Within(.0001f));
                Assert.That(Vector3.Dot(topLeft-origin,camera.transform.right),Is.EqualTo(e.left/44f).Within(.0001f));
                Assert.That(Vector3.Dot(topLeft-origin,camera.transform.up),Is.EqualTo(-e.top/44f).Within(.0001f));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void CropDoesNotChangeBodyDepth()
        {
            var go = new GameObject("Depth test camera");
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.transform.rotation = Quaternion.Euler(45,45,0);
                Vector3 origin = new Vector3(3,2,4);
                var a = new LocalClassicUnitPack.Entry { width=48,height=30,left=-20,top=-12 };
                var b = new LocalClassicUnitPack.Entry { width=80,height=120,left=-40,top=-20 };
                var p = a.Matrix(origin,camera,44).MultiplyPoint3x4(Vector3.zero);
                var r = b.Matrix(origin,camera,44).MultiplyPoint3x4(Vector3.zero);
                Assert.That(Vector3.Dot(p-r,camera.transform.forward),Is.EqualTo(0).Within(.0001f));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
