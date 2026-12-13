using System.Collections.Generic;
using Aoc.Prototype;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    public sealed class ClassicBattleLayoutTests
    {
        [TestCase(640, 480)]
        [TestCase(1024, 768)]
        [TestCase(1920, 1080)]
        [TestCase(3440, 1440)]
        [TestCase(3840, 2160)]
        public void BarsAndCommandsFit(int width, int height)
        {
            var layout = new ClassicBattleLayout(width, height);
            Assert.That(layout.Top.yMax, Is.LessThan(layout.Bottom.yMin));
            Assert.That(layout.Diagnostics.yMax, Is.LessThan(layout.Bottom.yMin));
            for (int i = 0; i < ClassicBattleLayout.CommandCount; i++)
            {
                Rect slot = layout.CommandRect(i);
                Assert.That(slot.xMin, Is.GreaterThanOrEqualTo(0));
                Assert.That(slot.xMax, Is.LessThanOrEqualTo(width));
                Assert.That(layout.HitCommand(slot.center), Is.EqualTo(i));
                Assert.That(layout.Blocks(slot.center, false), Is.True);
                if (i > 0) Assert.That(slot.xMin, Is.GreaterThan(layout.CommandRect(i - 1).xMax));
            }
            Assert.That(layout.HitCommand(layout.Top.center), Is.EqualTo(-1));
            Assert.That(layout.Blocks(new Vector2(width / 2f, height / 2f), false), Is.False);
            Assert.That(layout.Blocks(layout.Diagnostics.center, true), Is.True);
            Assert.That(layout.Blocks(layout.Diagnostics.center, false), Is.False);
            Rect safe = layout.StrategicViewport();
            Assert.That(safe.yMin * height, Is.GreaterThan(layout.Bottom.height));
            Assert.That(safe.yMax * height, Is.LessThan(height - layout.Top.height));
        }

        [Test]
        public void ScreenPointUsesBottomLeftOrigin()
        {
            var layout = new ClassicBattleLayout(1024, 768);
            Assert.That(layout.PanelPoint(new Vector2(30, 750)), Is.EqualTo(new Vector2(30, 18)));
        }

        [Test]
        public void CommandGapsDoNotDispatch()
        {
            var layout = new ClassicBattleLayout(1024, 768);
            Assert.That(layout.HitCommand(new Vector2(0, layout.Bottom.center.y)), Is.EqualTo(-1));
            Assert.That(layout.HitCommand(new Vector2(1024f / ClassicBattleLayout.CommandCount, layout.Bottom.center.y)), Is.EqualTo(-1));
        }

        /// <summary>Do not reinterpret an armed command when a selected hero or page changes before release.</summary>
        [Test]
        public void ContextualPressRequiresSameSelectionAndMeaning()
        {
            var capture = new ClassicCommandPress();
            var selection = new List<int> { 2, 9 };
            var context = (-1, -1, 2, 0, 3, 0);
            capture.Capture(context, selection);
            Assert.That(capture.Matches(context, selection), Is.True);
            Assert.That(capture.Matches((-1, -1, -1, 0, 6, 0), selection), Is.False);
            Assert.That(capture.Matches((-1, -1, 2, 1, 3, 0), selection), Is.False);
            selection.RemoveAt(0);
            Assert.That(capture.Matches(context, selection), Is.False);
            selection.Insert(0, 2);
            Assert.That(capture.Matches(context, selection), Is.True);
            selection[0] = 3;
            Assert.That(capture.Matches(context, selection), Is.False);
        }

        [Test]
        public void GroupsUseStableIdsAndDiscardCasualties()
        {
            var groups = new ClassicControlGroups();
            var selection = new List<int> { 2, 9, 100 };
            groups.Store(0, selection);
            selection.Clear(); selection.Add(7);
            groups.Recall(0, selection, id => id != 9);
            CollectionAssert.AreEqual(new[] { 2, 100 }, selection);
            groups.Recall(0, selection, id => true);
            CollectionAssert.AreEqual(new[] { 2, 100 }, selection);
        }

        [Test]
        public void GroupsReplaceAndClearBetweenMatches()
        {
            var groups = new ClassicControlGroups();
            var selection = new List<int> { 1, 2 };
            groups.Store(8, selection);
            groups.Store(8, new[] { 8 });
            groups.Recall(8, selection, id => true);
            CollectionAssert.AreEqual(new[] { 8 }, selection);
            groups.Clear();
            groups.Recall(8, selection, id => true);
            Assert.That(selection, Is.Empty);
        }

        /// <summary>Measure symmetric projected axes on matched render targets rather than the Game View aspect.</summary>
        [TestCase(1024, 768)]
        [TestCase(1920, 1080)]
        public void ProjectionMeasuresEqualAxesAtDefaultYaw(int width, int height)
        {
            var go = new GameObject("Capture projection test");
            var target = new RenderTexture(width, height, 0);
            var camera = go.AddComponent<Camera>();
            try
            {
                camera.targetTexture = target;
                camera.aspect = (float)width / height;
                var rig = new ClassicCameraRig(new Rect(-48, -32, 96, 64), Vector3.zero);
                rig.Apply(camera);
                Vector2 x = ClassicVisualCapture.ProjectAxis(camera, rig.Focus, Vector3.right);
                Vector2 z = ClassicVisualCapture.ProjectAxis(camera, rig.Focus, Vector3.forward);
                Assert.That(x.magnitude, Is.EqualTo(z.magnitude).Within(.01f));
                Assert.That(x.x, Is.GreaterThan(0));
                Assert.That(z.x, Is.LessThan(0));
                Assert.That(Mathf.Abs(x.y / x.x), Is.EqualTo(Mathf.Sin(45 * Mathf.Deg2Rad)).Within(.002f));
            }
            finally
            {
                camera.targetTexture = null;
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(target);
            }
        }

        [Test]
        public void EveryCommandHasAnOriginalIcon()
        {
            for (int i = 0; i < ClassicBattleLayout.CommandCount; i++)
            {
                var texture = Resources.Load<Texture2D>("AocBattleIcons/" + (BattleCommand)i);
                Assert.That(texture, Is.Not.Null);
                Assert.That(texture.width, Is.EqualTo(64));
                Assert.That(texture.height, Is.EqualTo(64));
            }
        }
    }
}
