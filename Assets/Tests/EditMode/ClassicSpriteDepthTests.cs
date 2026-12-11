using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    /// <summary>Exercise the shared tactical depth band without loading copyrighted textures.</summary>
    public sealed class ClassicSpriteDepthTests
    {
        /// <summary>All in-range sprite depths precede visible terrain and retain their relative order.</summary>
        [TestCase(1, 20f)]
        [TestCase(1, 45f)]
        [TestCase(1, 80f)]
        [TestCase(2, 20f)]
        [TestCase(4, 45f)]
        [TestCase(8, 80f)]
        public void DepthBandPrecedesGround(int scale, float pitch)
        {
            var go = new GameObject("Tactical depth camera");
            try
            {
                var camera = go.AddComponent<Camera>();
                var world = WorldLayout.FromScale(scale);
                float w = world.HalfWidth / 1000f, h = world.HalfDepth / 1000f;
                var rig = new ClassicCameraRig(new Rect(-w,-h,2*w,2*h), new Vector3(w,0,h),
                    0f,pitch,45f,ClassicCameraRig.MaximumZoom);
                camera.aspect = 3440f / 1440f;
                rig.Apply(camera);
                float slope = ClassicSpriteDepth.Scale(camera,world);
                Assert.That(slope,Is.GreaterThan(0f).And.LessThan(1f));
                float furthest = ClassicSpriteDepth.Remap(camera.farClipPlane,camera.nearClipPlane,slope);
                Assert.That(furthest,Is.LessThan(ClassicSpriteDepth.NearestGround(camera,world)));
                float front = ClassicSpriteDepth.Remap(camera.farClipPlane/3f-1f,camera.nearClipPlane,slope);
                float back = ClassicSpriteDepth.Remap(camera.farClipPlane/3f+1f,camera.nearClipPlane,slope);
                Assert.That(front,Is.GreaterThan(camera.nearClipPlane).And.LessThan(back));
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>A crop extending below its world anchor would fail ordinary ground depth testing.</summary>
        [Test]
        public void BelowAnchorPixelIsNotClippedByFlatGround()
        {
            var go = new GameObject("Fortress depth regression");
            try
            {
                var camera = go.AddComponent<Camera>();
                var world = WorldLayout.Prototype;
                var rig = new ClassicCameraRig(new Rect(-48,-32,96,64),Vector3.zero);
                rig.Apply(camera);
                Vector3 origin = Vector3.up*.08f;
                var entry = new LocalClassicArchitecturePack.Entry { width=664,height=584,left=-332,top=-300 };
                Vector3 bottom = entry.Matrix(origin,camera,44f).MultiplyPoint3x4(new Vector3(0,-.125f,0));
                Assert.That(bottom.y,Is.LessThan(0f));
                float originalDepth = camera.WorldToViewportPoint(bottom).z;
                // Travel backwards along the same ray until reaching flat ground.
                Vector3 ground = bottom + camera.transform.forward * (-bottom.y/camera.transform.forward.y);
                float groundDepth = camera.WorldToViewportPoint(ground).z;
                Assert.That(originalDepth,Is.GreaterThan(groundDepth));
                float corrected = ClassicSpriteDepth.Remap(originalDepth,camera.nearClipPlane,ClassicSpriteDepth.Scale(camera,world));
                Assert.That(corrected,Is.LessThan(groundDepth));
                Assert.That(camera.WorldToViewportPoint(bottom).x,Is.EqualTo(camera.WorldToViewportPoint(ground).x).Within(.0001f));
                Assert.That(camera.WorldToViewportPoint(bottom).y,Is.EqualTo(camera.WorldToViewportPoint(ground).y).Within(.0001f));
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Unsupported camera projections retain the ordinary depth mapping.</summary>
        [Test]
        public void UnsupportedProjectionKeepsOriginalDepth()
        {
            var go = new GameObject("Perspective camera");
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.orthographic = false;
                Assert.That(ClassicSpriteDepth.Scale(camera,WorldLayout.Prototype),Is.EqualTo(1f));
                camera.orthographic = true;
                Assert.That(ClassicSpriteDepth.Scale(camera,WorldLayout.Prototype),Is.EqualTo(1f));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
