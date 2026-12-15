using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    /// <summary>Validate sprite indexing, reference timing, imported art and calibrated projection.</summary>
    public sealed class ClassicSpriteAnimationTests
    {
        /// <summary>Check all eight screen headings, including the wrap across north.</summary>
        [TestCase(0,1,0)]
        [TestCase(1,1,1)]
        [TestCase(1,0,2)]
        [TestCase(1,-1,3)]
        [TestCase(0,-1,4)]
        [TestCase(-1,-1,5)]
        [TestCase(-1,0,6)]
        [TestCase(-1,1,7)]
        public void DirectionMatchesScreenAxes(float x,float y,int expected) =>
            Assert.That(ClassicSpriteAnimation.Direction(new Vector2(x,y),0),Is.EqualTo(expected));

        /// <summary>Presentation only interpolates between the two known tick positions.</summary>
        [TestCase(-1f, 100, 200)]
        [TestCase(0f, 100, 200)]
        [TestCase(.5f, 200, 150)]
        [TestCase(1f, 300, 100)]
        [TestCase(2f, 300, 100)]
        public void MovementInterpolationIsClamped(float alpha, int x, int z) =>
            Assert.That(ClassicSpriteArmyRenderer.InterpolatePosition(new Position(100, 200),
                new Position(300, 100), alpha), Is.EqualTo(new Position(x, z)));

        /// <summary>Only plausible displacement within the observation window can animate as travel.</summary>
        [TestCase(0,0,100,0,100,1,true)]
        [TestCase(0,0,200,0,100,1,true)]
        [TestCase(0,0,201,0,100,1,false)]
        [TestCase(0,0,180,180,100,1,false)]
        [TestCase(0,0,600,0,100,3,true)]
        [TestCase(0,0,601,0,100,3,false)]
        [TestCase(0,0,100,0,100,6,false)]
        [TestCase(0,0,100,0,100,-1,false)]
        [TestCase(0,0,100,0,0,1,false)]
        [TestCase(0,0,0,0,100,1,false)]
        public void ObservedTravelRejectsDiscontinuities(int x0,int z0,int x1,int z1,int speed,int gap,bool expected) =>
            Assert.That(ClassicSpriteArmyRenderer.ObservedTravel(new Position(x0,z0),new Position(x1,z1),speed,gap),
                Is.EqualTo(expected));

        /// <summary>Projectile interpolation stays within known ticks and preserves exact launch and terminal positions.</summary>
        [TestCase(-1,10,.5f,0f)]
        [TestCase(0,10,1f,0f)]
        [TestCase(1,10,0f,0f)]
        [TestCase(1,10,.5f,.05f)]
        [TestCase(5,10,.5f,.45f)]
        [TestCase(5,10,1f,.5f)]
        [TestCase(10,10,0f,1f)]
        [TestCase(11,10,.5f,1f)]
        [TestCase(1,0,0f,1f)]
        public void ProjectileProgressUsesElapsedInterval(int elapsed,int duration,float alpha,float expected) =>
            Assert.That(ClassicSpriteArmyRenderer.ProjectileProgress(elapsed,duration,alpha),Is.EqualTo(expected).Within(.00001f));

        /// <summary>Invalid interpolation alpha fails to the current observed position rather than a bogus coordinate.</summary>
        [Test]
        public void NonFiniteMovementAlphaUsesCurrentPosition()
        {
            var current = new Position(300,100);
            Assert.That(ClassicSpriteArmyRenderer.InterpolatePosition(new Position(100,200),current,float.NaN),Is.EqualTo(current));
            Assert.That(ClassicSpriteArmyRenderer.ProjectileProgress(5,10,float.NaN),Is.EqualTo(.5f));
        }

        /// <summary>Small walking corrections are smoothed, but a reversal is displayed immediately.</summary>
        [Test]
        public void WalkingFacingFiltersSmallCorrections()
        {
            var previous = Vector3.forward;
            var movement = new Vector3(.3f, 0, 1f);
            var result = ClassicSpriteArmyRenderer.StabilizeWalkFacing(previous, movement);
            Assert.That(result.x, Is.GreaterThan(0));
            Assert.That(result.x, Is.LessThan(movement.normalized.x));
            Assert.That(ClassicSpriteArmyRenderer.StabilizeWalkFacing(previous, -previous), Is.EqualTo(-previous));
            Assert.That(ClassicSpriteArmyRenderer.StabilizeWalkFacing(Vector3.zero, movement), Is.EqualTo(movement));
        }

        /// <summary>Stationary units preserve their previous heading.</summary>
        [Test]
        public void IdlePreservesHeading() =>
            Assert.That(ClassicSpriteAnimation.Direction(Vector2.zero,7),Is.EqualTo(7));

        /// <summary>All 640 sampled frames match distinct top-down authoring cells with a half-texel inset.</summary>
        [Test]
        public void AtlasFramesAreDisjoint()
        {
            var cells = new System.Collections.Generic.HashSet<Vector2Int>();
            const float tolerance = .001f;
            for (int nation = 0; nation < 2; nation++)
            for (int kind = 0; kind < 5; kind++)
            for (int direction = 0; direction < ClassicSpriteAnimation.Directions; direction++)
            for (int pose = 0; pose < ClassicSpriteAnimation.PosesPerKind; pose++)
            {
                Vector4 uv = ClassicSpriteAnimation.Frame((UnitKind)kind, nation, direction, pose);
                float left = uv.x * ClassicSpriteAnimation.AtlasWidth;
                float right = (uv.x + uv.z) * ClassicSpriteAnimation.AtlasWidth;
                // Texture UVs start at the bottom, but the authoring grid starts at the top.
                float top = (1f - uv.y - uv.w) * ClassicSpriteAnimation.AtlasHeight;
                float bottom = (1f - uv.y) * ClassicSpriteAnimation.AtlasHeight;
                int x = Mathf.FloorToInt(left / ClassicSpriteAnimation.Cell);
                int y = Mathf.FloorToInt(top / ClassicSpriteAnimation.Cell);
                int expectedColumn = nation * ClassicSpriteAnimation.Directions + direction;
                int expectedRow = kind * ClassicSpriteAnimation.PosesPerKind + pose;

                Assert.That(x, Is.EqualTo(expectedColumn));
                Assert.That(y, Is.EqualTo(expectedRow));
                Assert.That(cells.Add(new Vector2Int(x, y)), Is.True);
                Assert.That(left, Is.EqualTo(x * ClassicSpriteAnimation.Cell + .5f).Within(tolerance));
                Assert.That(top, Is.EqualTo(y * ClassicSpriteAnimation.Cell + .5f).Within(tolerance));
                Assert.That(right, Is.EqualTo((x + 1) * ClassicSpriteAnimation.Cell - .5f).Within(tolerance));
                Assert.That(bottom, Is.EqualTo((y + 1) * ClassicSpriteAnimation.Cell - .5f).Within(tolerance));
                Assert.That(left, Is.GreaterThanOrEqualTo(0f));
                Assert.That(top, Is.GreaterThanOrEqualTo(0f));
                Assert.That(right, Is.LessThanOrEqualTo(ClassicSpriteAnimation.AtlasWidth));
                Assert.That(bottom, Is.LessThanOrEqualTo(ClassicSpriteAnimation.AtlasHeight));
            }
            Assert.That(cells.Count, Is.EqualTo(640));
        }

        /// <summary>Verify the sampled walk loop is bounded and tick based over a long match.</summary>
        [Test]
        public void WalkTimelineIsBounded()
        {
            for(int tick=0;tick<10000;tick++)
                Assert.That(ClassicSpriteAnimation.Pose(ClassicSpritePose.Walk,tick),Is.InRange(2,5));
            Assert.That(ClassicSpriteAnimation.Pose(ClassicSpritePose.Walk,0),Is.EqualTo(2));
            Assert.That(ClassicSpriteAnimation.Pose(ClassicSpritePose.Walk,33),Is.EqualTo(2));
        }

        /// <summary>The reference action marker changes the presentation pose without scheduling damage.</summary>
        [Test]
        public void AttackActionMarker()
        {
            Assert.That(ClassicSpriteAnimation.Pose(ClassicSpritePose.Attack,12),Is.EqualTo(6));
            Assert.That(ClassicSpriteAnimation.Pose(ClassicSpritePose.Attack,13),Is.EqualTo(7));
            Assert.That(ClassicSpriteAnimation.AttackMilliseconds,Is.EqualTo(1065));
        }

        /// <summary>Fallback and native siege sprites share a clamped, presentation-only trajectory.</summary>
        [TestCase(8,0f,0,0,1f)]
        [TestCase(10,0f,0,0,1f)]
        [TestCase(12,.5f,1000,2000,5f)]
        [TestCase(14,1f,2000,4000,1f)]
        [TestCase(15,1f,2000,4000,1f)]
        public void SiegeVisualTrajectory(int tick,float progress,int x,int z,float lift)
        {
            var shot = new SiegeProjectile(0,10,14,new Position(0,0),new Position(2000,4000));
            float actual = ClassicSpriteArmyRenderer.SiegeProgress(shot,tick);
            Assert.That(actual,Is.EqualTo(progress));
            Assert.That(ClassicSpriteArmyRenderer.SiegeGround(shot,actual),Is.EqualTo(new Position(x,z)));
            Assert.That(ClassicSpriteArmyRenderer.SiegeLift(actual),Is.EqualTo(lift).Within(.0001f));
        }

        /// <summary>The original sample atlas and shader must be addressable through Resources in player builds.</summary>
        [Test]
        public void ResourcesArePresent()
        {
            Texture2D texture=Resources.Load<Texture2D>("AocClassicUnits");
            Assert.That(texture,Is.Not.Null);
            Assert.That(texture.width,Is.EqualTo(2048));
            Assert.That(texture.height,Is.EqualTo(4096));
            Assert.That(texture.mipmapCount,Is.EqualTo(1));
            Assert.That(Resources.Load<Shader>("AocClassicSprite"),Is.Not.Null);
            Assert.That(Resources.Load<UnityEngine.UIElements.ThemeStyleSheet>("AocBattleTheme"),Is.Not.Null);
        }

        /// <summary>Custom calibration uses instance projection and restores tactical zoom after overview.</summary>
        [TestCase(30,0,12)]
        [TestCase(55,20,24)]
        public void CalibratedProjection(float pitch,float yaw,float zoom)
        {
            var go=new GameObject("Calibrated camera test");
            try
            {
                var camera=go.AddComponent<Camera>(); camera.aspect=4f/3f;
                var rig=new ClassicCameraRig(new Rect(-48,-32,96,64),Vector3.zero,0,pitch,yaw,zoom);
                rig.Apply(camera);
                var uv=new Vector2(.7f,.28f);
                Ray ray=camera.ViewportPointToRay(new Vector3(uv.x,uv.y,0));
                Assert.That(new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float distance),Is.True);
                Assert.That(Vector3.Distance(ray.GetPoint(distance),rig.Focus+rig.Offset(uv,camera.aspect,rig.Zoom)),Is.LessThan(.002f));
                rig.EnterStrategic(camera.aspect,new Rect(.05f,.05f,.9f,.7f));
                rig.ExitStrategic();
                Assert.That(rig.Zoom,Is.EqualTo(zoom));
                Assert.That(rig.Focus,Is.EqualTo(Vector3.zero));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
