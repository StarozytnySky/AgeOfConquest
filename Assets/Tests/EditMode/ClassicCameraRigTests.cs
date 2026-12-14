using Aoc.Prototype;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    /// <summary>Validate camera geometry and controls without starting or mutating a match.</summary>
    public sealed class ClassicCameraRigTests
    {
        /// <summary>Build a reproducible rig with bounds independent of the current simulation constants.</summary>
        private static ClassicCameraRig Create() => new ClassicCameraRig(new Rect(-48, -32, 96, 64), Vector3.zero);

        /// <summary>Advance a long enough sequence for the smoothed camera to reach its target.</summary>
        private static void Settle(ClassicCameraRig rig)
        {
            for (int i = 0; i < 120; i++) rig.Advance(1f / 60f);
        }

        /// <summary>Keep the camera orthographic and at its fixed high-angle orientation after input.</summary>
        [Test]
        public void FixedOrientation()
        {
            var go = new GameObject("Camera geometry test");
            try
            {
                var camera = go.AddComponent<Camera>();
                var rig = Create();
                rig.Pan(Vector2.one, 1, .1f);
                rig.ZoomAt(2, Vector2.one * .5f, 16f / 9f, 1);
                Settle(rig);
                rig.Apply(camera);
                Assert.That(camera.orthographic, Is.True);
                Assert.That(Quaternion.Angle(camera.transform.rotation, Quaternion.Euler(ClassicCameraRig.Pitch, ClassicCameraRig.Yaw, 0)), Is.LessThan(.01f));
                Assert.That(camera.orthographicSize, Is.EqualTo(rig.Zoom));
                Assert.That(camera.WorldToViewportPoint(rig.Focus).x, Is.EqualTo(.5f).Within(.0001f));
                Assert.That(camera.WorldToViewportPoint(rig.Focus).y, Is.EqualTo(.5f).Within(.0001f));
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Compare the analytical ground offset with an actual Unity orthographic ray.</summary>
        [Test]
        public void GroundProjectionMatchesCameraRay()
        {
            var go = new GameObject("Ground projection test");
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.aspect = 16f / 9f;
                var rig = Create();
                rig.Apply(camera);
                var viewport = new Vector2(.76f, .22f);
                Ray ray = camera.ViewportPointToRay(new Vector3(viewport.x, viewport.y, 0));
                Assert.That(new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance), Is.True);
                Assert.That(Vector3.Distance(ray.GetPoint(distance), rig.Focus + ClassicCameraRig.GroundOffset(viewport, camera.aspect, rig.Zoom)), Is.LessThan(.001f));
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Preserve the ground point under the cursor throughout eased zoom when unclamped.</summary>
        [Test]
        public void CursorAnchorStaysFixed()
        {
            var rig = Create();
            var cursor = new Vector2(.65f, .7f);
            const float aspect = 16f / 9f;
            Vector3 before = rig.Focus + ClassicCameraRig.GroundOffset(cursor, aspect, rig.Zoom);
            rig.ZoomAt(3, cursor, aspect, 1);
            for (int i = 0; i < 60; i++)
            {
                rig.Advance(1f / 60f);
                Assert.That(Vector3.Distance(before, rig.Focus + ClassicCameraRig.GroundOffset(cursor, aspect, rig.Zoom)), Is.LessThan(.002f));
            }
            Assert.That(rig.Zoom, Is.LessThan(ClassicCameraRig.DefaultZoom));
        }

        /// <summary>Keep measured non-default profiles consistent with actual Unity projection.</summary>
        [TestCase(35f, 20f)]
        [TestCase(65f, -35f)]
        public void CalibratedProjectionMatchesRayAndZoom(float pitch, float yaw)
        {
            var go = new GameObject("Calibrated camera test");
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.aspect = 16f / 9f;
                var rig = new ClassicCameraRig(new Rect(-100, -100, 200, 200), Vector3.zero,
                    pitch: pitch, yaw: yaw, startZoom: 20f);
                var cursor = new Vector2(.66f, .31f);
                Vector3 anchor = rig.Focus + rig.Offset(cursor, camera.aspect, rig.Zoom);
                rig.ZoomAt(2, cursor, camera.aspect, 1);
                for (int i = 0; i < 60; i++)
                {
                    rig.Advance(1f / 60f);
                    rig.Apply(camera);
                    Ray ray = camera.ViewportPointToRay(new Vector3(cursor.x, cursor.y, 0));
                    Assert.That(new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance), Is.True);
                    Assert.That(Vector3.Distance(anchor, ray.GetPoint(distance)), Is.LessThan(.002f));
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Measure the authored projection in actual pixels, independent of the editor Game View.</summary>
        [TestCase(1024, 768)]
        [TestCase(1920, 1080)]
        public void AuthoredCameraProjection(int width, int height)
        {
            var go = new GameObject("Authored camera test");
            var target = new RenderTexture(width, height, 0);
            var camera = go.AddComponent<Camera>();
            try
            {
                camera.targetTexture = target;
                camera.aspect = (float)width / height;
                var rig = new ClassicCameraRig(new Rect(-64, -64, 128, 128), Vector3.zero,
                    pitch: ClassicCameraRig.AuthoredPitch, yaw: ClassicCameraRig.AuthoredYaw,
                    startZoom: ClassicCameraRig.AuthoredZoom(height), minimumZoom: ClassicCameraRig.AuthoredMinimumZoom);
                rig.Apply(camera);
                Assert.That(camera.pixelWidth, Is.EqualTo(width));
                Assert.That(camera.pixelHeight, Is.EqualTo(height));
                Vector2 right = ClassicVisualCapture.ProjectAxis(camera, Vector3.zero, Vector3.right);
                Vector2 up = ClassicVisualCapture.ProjectAxis(camera, Vector3.zero, Vector3.forward);
                Assert.That(right.y, Is.EqualTo(0f).Within(.001f));
                Assert.That(up.x, Is.EqualTo(0f).Within(.001f));
                Assert.That(right.x, Is.EqualTo(ClassicCameraRig.AuthoredPixelsPerWorldUnit).Within(.01f));
                Assert.That(up.y / right.x, Is.EqualTo(Mathf.Sqrt(.5f)).Within(.001f));
                Assert.That(ClassicCameraRig.AuthoredZoom(1199), Is.EqualTo(1199f / 128f).Within(.001f));
                Assert.That(ClassicCameraRig.AuthoredSpriteScale, Is.EqualTo(.6875f));
                for (int i = 0; i < 20; i++) rig.ZoomAt(8, Vector2.one * .5f, camera.aspect, 3);
                Settle(rig);
                Assert.That(rig.Zoom, Is.EqualTo(ClassicCameraRig.AuthoredMinimumZoom).Within(.001f));
            }
            finally
            {
                camera.targetTexture = null;
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(target);
            }
        }

        /// <summary>Keep measured density across startup resolutions unless a tactical limit is reached.</summary>
        [TestCase(720, true, 5.625f)]
        [TestCase(1080, true, 8.4375f)]
        [TestCase(2160, true, 16.875f)]
        [TestCase(720, false, 10f)]
        [TestCase(100, true, 5f)]
        [TestCase(10000, true, 32f)]
        public void MeasuredZoomPreservesDensity(int height, bool authored, float expected)
        {
            Assert.That(ClassicCameraRig.MeasuredZoom(9.375f, 1200f, height, authored), Is.EqualTo(expected).Within(.0001f));
        }

        /// <summary>Reject unusable viewport data without injecting NaN into the rig.</summary>
        [Test]
        public void MeasuredZoomInvalidViewportRetainsReference()
        {
            Assert.That(ClassicCameraRig.MeasuredZoom(18f, 0f, 0, false), Is.EqualTo(18f));
            Assert.That(ClassicCameraRig.MeasuredZoom(float.NaN, 1080f, 1080, false), Is.EqualTo(ClassicCameraRig.DefaultZoom));
        }

        /// <summary>Preserve tactical center and pixel density, cancelling a pending pointer zoom.</summary>
        [Test]
        public void ResizingCalibratedTacticalViewPreservesDensity()
        {
            var rig = new ClassicCameraRig(new Rect(-64, -64, 128, 128), new Vector3(3, 0, 4),
                startZoom: ClassicCameraRig.AuthoredZoom(768), minimumZoom: ClassicCameraRig.AuthoredMinimumZoom);
            Vector3 center = rig.Focus;
            rig.ZoomAt(3, new Vector2(.8f, .3f), 4f / 3f, 1);
            rig.ResizeTactical(768, 1080);
            Settle(rig);
            Assert.That(rig.Zoom, Is.EqualTo(1080f / 128f).Within(.0001f));
            Assert.That(rig.Focus, Is.EqualTo(center));
            rig.ResizeTactical(1080, 768);
            Assert.That(rig.Zoom, Is.EqualTo(6f).Within(.0001f));
        }

        /// <summary>Resize the saved tactical pose without applying tactical limits to the fitted overview.</summary>
        [Test]
        public void ResizeWhileStrategicPreservesReturnDensity()
        {
            var rig = new ClassicCameraRig(new Rect(-64, -64, 128, 128), new Vector3(3, 0, 4),
                startZoom: 6f, minimumZoom: ClassicCameraRig.AuthoredMinimumZoom);
            Vector3 center = rig.Focus;
            rig.EnterStrategic(4f / 3f, new Rect(.1f, .1f, .8f, .8f));
            float overview = rig.Zoom;
            rig.ResizeTactical(768, 2160);
            Assert.That(rig.Zoom, Is.EqualTo(overview));
            rig.FitStrategic(16f / 9f, new Rect(.1f, .1f, .8f, .8f));
            rig.ExitStrategic();
            Assert.That(rig.Zoom, Is.EqualTo(16.875f).Within(.0001f));
            Assert.That(rig.Focus, Is.EqualTo(center));
        }

        /// <summary>Respect tactical limits and ignore invalid or unchanged viewport heights.</summary>
        [Test]
        public void ResizeTacticalClampsAndIgnoresInvalidHeights()
        {
            var rig = Create();
            rig.ResizeTactical(0, 1080);
            rig.ResizeTactical(1080, 0);
            rig.ResizeTactical(1080, 1080);
            Assert.That(rig.Zoom, Is.EqualTo(ClassicCameraRig.DefaultZoom));
            rig.ResizeTactical(1080, 100);
            Assert.That(rig.Zoom, Is.EqualTo(ClassicCameraRig.MinimumZoom));
            rig.ResizeTactical(100, 10000);
            Assert.That(rig.Zoom, Is.EqualTo(ClassicCameraRig.MaximumZoom));
        }

        /// <summary>A second wheel input anchors to the visible projection even during a previous zoom.</summary>
        [TestCase(0f)]
        [TestCase(45f)]
        public void RetargetingZoomPreservesNewVisibleAnchor(float yaw)
        {
            var rig = new ClassicCameraRig(new Rect(-100, -100, 200, 200), Vector3.zero, yaw: yaw);
            const float aspect = 16f / 9f;
            rig.ZoomAt(2, new Vector2(.8f, .7f), aspect, 1);
            rig.Advance(.02f);
            Vector2 cursor = new Vector2(.23f, .41f);
            Vector3 anchor = rig.Focus + rig.Offset(cursor, aspect, rig.Zoom);
            rig.ZoomAt(1, cursor, aspect, 1);
            for (int i = 0; i < 90; i++)
            {
                rig.Advance(1f / 60f);
                Assert.That(Vector3.Distance(anchor, rig.Focus + rig.Offset(cursor, aspect, rig.Zoom)), Is.LessThan(.002f));
            }
        }

        /// <summary>Temporary viewport limits must not permanently change a calibrated tactical zoom.</summary>
        [TestCase(false, 240, 5f)]
        [TestCase(false, 7680, 32f)]
        [TestCase(true, 240, 5f)]
        [TestCase(true, 7680, 32f)]
        public void ResizeRoundTripRestoresDensityAfterClamping(bool strategic, int height, float clamped)
        {
            var rig = new ClassicCameraRig(new Rect(-64, -64, 128, 128), Vector3.zero,
                startZoom: 6f, minimumZoom: ClassicCameraRig.AuthoredMinimumZoom);
            if (strategic) rig.EnterStrategic(1, new Rect(.1f, .1f, .8f, .8f));
            rig.ResizeTactical(768, height);
            if (strategic) rig.ExitStrategic();
            Assert.That(rig.Zoom, Is.EqualTo(clamped));
            if (strategic) rig.EnterStrategic(1, new Rect(.1f, .1f, .8f, .8f));
            rig.ResizeTactical(height, 768);
            if (strategic) rig.ExitStrategic();
            Assert.That(rig.Zoom, Is.EqualTo(6f).Within(.0001f));
        }

        /// <summary>An explicit wheel order replaces the previously unclamped resize density.</summary>
        [Test]
        public void ZoomAfterClampedResizeEstablishesNewDensity()
        {
            var rig = new ClassicCameraRig(new Rect(-64, -64, 128, 128), Vector3.zero,
                startZoom: 6f, minimumZoom: ClassicCameraRig.AuthoredMinimumZoom);
            rig.ResizeTactical(768, 384);
            rig.ZoomAt(-4, Vector2.one * .5f, 1f, 1f);
            Settle(rig);
            float selected = rig.Zoom;
            rig.ResizeTactical(384, 768);
            Assert.That(rig.Zoom, Is.EqualTo(selected * 2f).Within(.001f));
        }

        /// <summary>A wheel order at a clamped limit replaces the old resize reference even without visible movement.</summary>
        [TestCase(240,8f,16f)]
        [TestCase(7680,-8f,5f)]
        public void WheelAtResizeLimitEstablishesNewDensity(int height,float wheel,float expected)
        {
            var rig = new ClassicCameraRig(new Rect(-64,-64,128,128),Vector3.zero,
                startZoom:6f,minimumZoom:ClassicCameraRig.AuthoredMinimumZoom);
            rig.ResizeTactical(768,height);
            rig.ZoomAt(wheel,Vector2.one*.5f,1f,1f);
            rig.ResizeTactical(height,768);
            Assert.That(rig.Zoom,Is.EqualTo(expected).Within(.001f));
        }

        /// <summary>Clamp zoom to the tactical range even with repeated scroll events.</summary>
        [Test]
        public void ZoomLimits()
        {
            var rig = Create();
            for (int i = 0; i < 20; i++) rig.ZoomAt(8, Vector2.one * .5f, 1, 3);
            Settle(rig);
            Assert.That(rig.Zoom, Is.EqualTo(ClassicCameraRig.MinimumZoom).Within(.001f));
            for (int i = 0; i < 20; i++) rig.ZoomAt(-8, Vector2.one * .5f, 1, 3);
            Settle(rig);
            Assert.That(rig.Zoom, Is.EqualTo(ClassicCameraRig.MaximumZoom).Within(.001f));
        }

        /// <summary>Constrain focus to both map axes even on repeated panning and recentering.</summary>
        [Test]
        public void BoundsClampFocus()
        {
            var rig = Create();
            rig.Center(new Vector3(10000, 50, -10000));
            Settle(rig);
            Assert.That(rig.Focus, Is.EqualTo(new Vector3(48, 0, -32)));
            for (int i = 0; i < 100; i++) rig.Pan(Vector2.right, 3, .1f);
            Settle(rig);
            Assert.That(rig.Focus.x, Is.InRange(-48f, 48f));
            Assert.That(rig.Focus.z, Is.InRange(-32f, 32f));
        }

        /// <summary>Right and up move in screen-relative ground directions with normalized diagonal input.</summary>
        [Test]
        public void PanUsesScreenAxes()
        {
            var right = Create(); var up = Create(); var diagonal = Create();
            right.Pan(Vector2.right, 1, .1f); up.Pan(Vector2.up, 1, .1f); diagonal.Pan(Vector2.one, 1, .1f);
            Settle(right); Settle(up); Settle(diagonal);
            Assert.That(right.Focus.x, Is.GreaterThan(0)); Assert.That(right.Focus.z, Is.LessThan(0));
            Assert.That(up.Focus.x, Is.GreaterThan(0)); Assert.That(up.Focus.z, Is.GreaterThan(0));
            Assert.That(Vector3.Dot(right.Focus, up.Focus), Is.EqualTo(0f).Within(.001f));
            Assert.That(diagonal.Focus.magnitude, Is.EqualTo(right.Focus.magnitude).Within(.001f));
        }

        /// <summary>Equal elapsed times converge to the same pose at 30 and 120 frames per second.</summary>
        [Test]
        public void EasingIndependentOfFrameRate()
        {
            var slow = Create(); var fast = Create();
            foreach (var rig in new[] { slow, fast })
            {
                rig.Center(new Vector3(15, 0, 12));
                rig.ZoomAt(2, Vector2.one * .5f, 1, 1);
            }
            for (int i = 0; i < 9; i++) slow.Advance(1f / 30f);
            for (int i = 0; i < 36; i++) fast.Advance(1f / 120f);
            Assert.That(Vector3.Distance(slow.Focus, fast.Focus), Is.LessThan(.001f));
            Assert.That(slow.Zoom, Is.EqualTo(fast.Zoom).Within(.001f));
        }

        /// <summary>Freeze pending movement and zoom to keep a drag rectangle's projection stable.</summary>
        [Test]
        public void StopFreezesPose()
        {
            var rig = Create(); rig.Center(new Vector3(20, 0, 10)); rig.ZoomAt(4, Vector2.one * .5f, 1, 1);
            rig.Advance(.05f); rig.Stop(); Vector3 point = rig.Focus; float zoom = rig.Zoom;
            Settle(rig);
            Assert.That(rig.Focus, Is.EqualTo(point)); Assert.That(rig.Zoom, Is.EqualTo(zoom));
        }

        /// <summary>Edge scrolling is proportional and ignores points outside the game viewport.</summary>
        [Test]
        public void EdgePanDeadZone()
        {
            Assert.That(ClassicCameraRig.EdgeDirection(new Vector2(.5f, .5f)), Is.EqualTo(Vector2.zero));
            Assert.That(ClassicCameraRig.EdgeDirection(new Vector2(-.1f, .5f)), Is.EqualTo(Vector2.zero));
            Assert.That(ClassicCameraRig.EdgeDirection(new Vector2(0, 1)).x, Is.EqualTo(-1f).Within(.001f));
            Assert.That(ClassicCameraRig.EdgeDirection(new Vector2(0, 1)).y, Is.EqualTo(1f).Within(.001f));
            Assert.That(ClassicCameraRig.EdgeDirection(new Vector2(.9875f, .5f)).x, Is.EqualTo(.5f).Within(.001f));
        }
    }
}
