using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    /// <summary>Projection and aggregation regressions for the presentation-only overview.</summary>
    public sealed class StrategicViewTests
    {
        [Test]
        public void FirstMarkerClickMovesFrameAndOnlyARepeatRequestsExit()
        {
            var rig = new ClassicCameraRig(new Rect(-100, -100, 200, 200), Vector3.zero);
            var safe = new Rect(.05f, .05f, .9f, .8f);
            var target = new Vector3(22, 0, -19);
            rig.EnterStrategic(1.6f, safe);
            var overview = rig.Focus;
            Assert.That(rig.FocusStrategicBuilding(OverviewTarget.Site, 0, target), Is.False);
            Assert.That(rig.Focus, Is.EqualTo(overview));
            Assert.That(rig.TacticalFocus, Is.EqualTo(target));
            Assert.That(rig.FocusStrategicBuilding(OverviewTarget.Site, 1, Vector3.zero), Is.False);
            Assert.That(rig.FocusStrategicBuilding(OverviewTarget.Structure, 1, target), Is.False);
            rig.ResetStrategicBuilding();
            Assert.That(rig.FocusStrategicBuilding(OverviewTarget.Structure, 1, target), Is.False);
            Assert.That(rig.FocusStrategicBuilding(OverviewTarget.Structure, 1, target), Is.True);
            rig.ExitStrategic();
            Assert.That(rig.Focus, Is.EqualTo(target));
            rig.EnterStrategic(1.6f, safe);
            Assert.That(rig.FocusStrategicBuilding(OverviewTarget.Structure, 1, target), Is.False);
        }

        /// <summary>All corners of an asymmetric map fit inside the safe rectangle at common aspect ratios.</summary>
        [TestCase(4f / 3f)]
        [TestCase(16f / 9f)]
        [TestCase(21f / 9f)]
        [TestCase(9f / 16f)]
        public void FitContainsMap(float aspect)
        {
            var bounds = Rect.MinMaxRect(-40, -30, 60, 25);
            var safe = Rect.MinMaxRect(.05f, .05f, .95f, .8f);
            var rig = new ClassicCameraRig(bounds, Vector3.zero);
            rig.EnterStrategic(aspect, safe);
            Quaternion rotation = Quaternion.Euler(ClassicCameraRig.Pitch, ClassicCameraRig.Yaw, 0);
            Vector3 right = rotation * Vector3.right, up = rotation * Vector3.up;
            foreach (float x in new[] { bounds.xMin, bounds.xMax })
            foreach (float z in new[] { bounds.yMin, bounds.yMax })
            {
                Vector3 delta = new Vector3(x, 0, z) - rig.Focus;
                float u = .5f + Vector3.Dot(delta, right) / (2 * rig.Zoom * aspect);
                float v = .5f + Vector3.Dot(delta, up) / (2 * rig.Zoom);
                Assert.That(u, Is.InRange(safe.xMin - .0001f, safe.xMax + .0001f));
                Assert.That(v, Is.InRange(safe.yMin - .0001f, safe.yMax + .0001f));
            }
        }

        /// <summary>Resize and blocked tactical input must not overwrite the saved tactical pose.</summary>
        [Test]
        public void RestoresExactTacticalPose()
        {
            var rig = new ClassicCameraRig(new Rect(-48, -32, 96, 64), new Vector3(15, 0, -6));
            rig.ZoomAt(3, Vector2.one * .5f, 1.5f, 1f);
            rig.Advance(.1f);
            Vector3 focus = rig.Focus; float zoom = rig.Zoom;
            Rect safe = new Rect(.05f, .05f, .9f, .75f);
            rig.EnterStrategic(1.7f, safe);
            rig.EnterStrategic(1.3f, safe);
            rig.Pan(Vector2.one, 1, .1f); rig.Center(Vector3.zero);
            rig.ZoomAt(5, Vector2.one, 1.3f, 1); rig.Advance(.1f);
            Assert.That(rig.IsStrategic, Is.True);
            rig.ExitStrategic(); rig.Advance(.1f);
            Assert.That(rig.IsStrategic, Is.False);
            Assert.That(rig.Focus, Is.EqualTo(focus));
            Assert.That(rig.Zoom, Is.EqualTo(zoom));
        }

        /// <summary>Flat overview uses the full safe viewport and returns to a newly chosen tactical point.</summary>
        [TestCase(4f/3f)]
        [TestCase(16f/9f)]
        public void FlatOverviewFitsAndChangesReturnFocus(float aspect)
        {
            var bounds = Rect.MinMaxRect(-40,-30,60,25);
            var safe = Rect.MinMaxRect(0,.08f,1,.92f);
            var rig = new ClassicCameraRig(bounds,Vector3.zero,flatStrategic:true);
            float tacticalZoom=rig.Zoom;
            rig.EnterStrategic(aspect,safe);
            var overview=rig.Focus;
            float zoom=rig.Zoom;
            foreach (float x in new[]{bounds.xMin,bounds.xMax})
            foreach (float z in new[]{bounds.yMin,bounds.yMax})
            {
                Assert.That(.5f+(x-overview.x)/(2*zoom*aspect),Is.InRange(safe.xMin-.0001f,safe.xMax+.0001f));
                Assert.That(.5f+(z-overview.z)/(2*zoom),Is.InRange(safe.yMin-.0001f,safe.yMax+.0001f));
            }
            var destination=new Vector3(15,0,-12);
            rig.SetStrategicReturnFocus(destination);
            Assert.That(rig.Focus,Is.EqualTo(overview));
            Assert.That(rig.TacticalFocus,Is.EqualTo(destination));
            rig.ExitStrategic();
            Assert.That(rig.Focus,Is.EqualTo(destination));
            Assert.That(rig.Zoom,Is.EqualTo(tacticalZoom));
        }

        /// <summary>Count both factions, living and selected units; preserve the lowest stable ID.</summary>
        [Test]
        public void GroupsByFactionAndCell()
        {
            var groups = new StrategicGroups(-48000, -32000, 48000, 32000);
            var unit = new UnitState { Health = 10, Id = 9, Position = new Position(100, 200) };
            int key = groups.Key(unit);
            groups.Add(unit, false);
            unit.Id = 3; unit.Position = new Position(300, 400); groups.Add(unit, true);
            unit.Faction = 1; groups.Add(unit, false);
            unit.Health = 0; groups.Add(unit, true);
            Assert.That(groups.VisibleCount, Is.EqualTo(2));
            Assert.That(groups.LivingCount, Is.EqualTo(3));
            var group = groups.At(key);
            Assert.That(group.Count, Is.EqualTo(2));
            Assert.That(group.Selected, Is.EqualTo(1));
            Assert.That(group.Representative, Is.EqualTo(3));
            Assert.That(group.Center.x, Is.EqualTo(.2f).Within(.0001f));
            groups.Clear();
            Assert.That(groups.VisibleCount, Is.Zero);
            Assert.That(groups.At(key).Count, Is.Zero);
        }

        /// <summary>Only living food-consuming troops without rations create a strategic hunger warning.</summary>
        [Test]
        public void HungerIsAggregatedWithoutCountingTransport()
        {
            var groups=new StrategicGroups(-48000,-32000,48000,32000);
            var unit=new UnitState { Health=100,Id=1,ClassId=ClassicUnitClass.GSwordsman,Food=0 };
            int key=groups.Key(unit);
            groups.Add(unit,false);
            unit.Id=2; unit.Food=1; groups.Add(unit,false);
            unit.Id=3; unit.ClassId=ClassicUnitClass.Wagon; unit.Food=0; groups.Add(unit,false);
            unit.Id=4; unit.ClassId=ClassicUnitClass.GSwordsman; unit.Health=0; groups.Add(unit,false);
            Assert.That(groups.At(key).Count,Is.EqualTo(3));
            Assert.That(groups.At(key).Hungry,Is.EqualTo(1));
            groups.Clear();
            Assert.That(groups.At(key).Hungry,Is.Zero);
        }

        /// <summary>Large synthetic armies remain bounded by cell count, not the number of units.</summary>
        [TestCase(20000)]
        [TestCase(50000)]
        public void LargeSyntheticArmy(int count)
        {
            var groups = new StrategicGroups(-48000, -32000, 48000, 32000);
            for (int i = 0; i < count; i++)
                groups.Add(new UnitState { Id = i, Health = 1, Faction = i % 2,
                    Position = new Position(-48000 + i * 31 % 96001, -32000 + i * 53 % 64001) }, i % 3 == 0);
            Assert.That(groups.LivingCount, Is.EqualTo(count));
            Assert.That(groups.VisibleCount, Is.InRange(1, groups.Capacity));
            Assert.That(groups.Capacity, Is.EqualTo(234));
            int total = 0, selected = 0;
            for (int i = 0; i < groups.Capacity; i++) { total += groups.At(i).Count; selected += groups.At(i).Selected; }
            Assert.That(total, Is.EqualTo(count));
            Assert.That(selected, Is.EqualTo((count + 2) / 3));
        }
        /// <summary>Large worlds retain a bounded overview bucket count.</summary>
        [Test]
        public void LargeWorldUsesAdaptiveBuckets()
        {
            WorldLayout world = WorldLayout.FromScale(8);
            var groups = new StrategicGroups(-world.HalfWidth, -world.HalfDepth, world.HalfWidth, world.HalfDepth);
            Assert.That(groups.Capacity, Is.LessThanOrEqualTo(234));
            Assert.That(groups.EffectiveCellSize, Is.EqualTo(64000));
            groups.Add(new UnitState { Health = 1, Position = new Position(world.HalfWidth, world.HalfDepth) }, false);
            Assert.That(groups.LivingCount, Is.EqualTo(1));
        }
    }
}
