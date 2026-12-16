using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    /// <summary>Regression gates for measured camera calibration and local foliage geometry.</summary>
    public sealed class ClassicFidelityTests
    {
        /// <summary>Decode the observed source palette without swapping red and blue channels.</summary>
        [TestCase(31810,255,16,16)]
        [TestCase(32736,255,255,0)]
        [TestCase(31,0,0,255)]
        public void PackedSourcePlayerColor(int packed,int r,int g,int b)
        {
            Color32 actual=ClassicPlayerColors.FromSourceColor(packed);
            Assert.That(actual,Is.EqualTo(new Color32((byte)r,(byte)g,(byte)b,255)));
        }

        /// <summary>Retain the exact source RGB values for default generated Classic player slots.</summary>
        [TestCase(0,255,23,23)]
        [TestCase(1,255,255,0)]
        [TestCase(2,0,255,0)]
        [TestCase(3,0,232,232)]
        [TestCase(4,237,160,255)]
        [TestCase(5,182,230,134)]
        [TestCase(6,174,0,0)]
        [TestCase(7,249,155,32)]
        [TestCase(8,16,155,18)]
        [TestCase(9,0,0,248)]
        [TestCase(10,196,13,198)]
        [TestCase(11,159,154,0)]
        public void DefaultClassicPlayerColor(int slot,int r,int g,int b)
        {
            Assert.That(ClassicPlayerColors.DefaultClassic(slot),Is.EqualTo(new Color32((byte)r,(byte)g,(byte)b,255)));
        }

        /// <summary>All reserved experimental roster slots have a distinct player color.</summary>
        [Test]
        public void ExtendedPaletteContainsThirtyTwoDistinctColors()
        {
            var colors=new System.Collections.Generic.HashSet<Color32>();
            for (int i=0;i<Match.RosterCapacity;i++) Assert.That(colors.Add(ClassicPlayerColors.DefaultClassic(i)),Is.True);
        }


        /// <summary>Use the same original default color for the match-aware presentation path.</summary>
        [Test]
        public void GeneratedClassicPaletteUsesSourceDefaults()
        {
            using var match = new Match(classicRules: true);
            Assert.That((Color32)ClassicPlayerColors.At(match,0),Is.EqualTo(ClassicPlayerColors.DefaultClassic(0)));
            Assert.That((Color32)ClassicPlayerColors.At(match,1),Is.EqualTo(ClassicPlayerColors.DefaultClassic(1)));
        }

        /// <summary>Selection radii are not collision radii for transport, ships and cavalry.</summary>
        [TestCase(ClassicUnitClass.GSwordsman,15)]
        [TestCase(ClassicUnitClass.GHorseman,32)]
        [TestCase(ClassicUnitClass.Hero,32)]
        [TestCase(ClassicUnitClass.Wagon,45)]
        [TestCase(ClassicUnitClass.ShipL,90)]
        [TestCase(ClassicUnitClass.ShipS,80)]
        [TestCase(ClassicUnitClass.Crow,20)]
        public void NativeSelectionRadius(ClassicUnitClass id,int expected)
        {
            Assert.That(ClassicUnitCatalog.SelectionRadiusReference(id),Is.EqualTo(expected));
        }

        /// <summary>Authored hit radius scales with zoom, preserves small-unit usability and bounds huge hit regions.</summary>
        [TestCase(15,1f,false,10f)]
        [TestCase(15,1f,true,6f)]
        [TestCase(90,100f,true,96f)]
        [TestCase(32,44f,true,22f)]
        public void NativeSelectionHitProxy(int referenceRadius,float pixelsPerMeter,bool precise,float expected)
        {
            Assert.That(ClassicBattleLayout.NativeUnitHitRadius(referenceRadius,pixelsPerMeter,precise),
                Is.EqualTo(expected).Within(.01f));
        }

        [TestCase(45f,45f,18f)]
        [TestCase(35f,-30f,12f)]
        [TestCase(70f,110f,30f)]
        public void FitKnownProjection(float pitch,float yaw,float zoom)
        {
            var go=new GameObject("Calibration camera");
            try
            {
                var camera=go.AddComponent<Camera>();
                new ClassicCameraRig(new Rect(-50,-50,100,100),Vector3.zero,0,pitch,yaw,zoom).Apply(camera);
                // Compute actual Unity projected unit vectors with an explicit target resolution.
                var target = new RenderTexture(1024,768,0);
                try
                {
                    camera.targetTexture=target;
                    camera.aspect=1024f/768f;
                    Vector2 x=ClassicVisualCapture.ProjectAxis(camera,Vector3.zero,Vector3.right);
                    Vector2 z=ClassicVisualCapture.ProjectAxis(camera,Vector3.zero,Vector3.forward);
                    Assert.That(ClassicFidelityPose.TryFit(x,z,1,768,out var pose,out var error),Is.True);
                    Assert.That(pose.Pitch,Is.EqualTo(pitch).Within(.02f));
                    Assert.That(Mathf.DeltaAngle(pose.Yaw,yaw),Is.EqualTo(0).Within(.02f));
                    Assert.That(pose.Zoom,Is.EqualTo(zoom).Within(.02f));
                    Assert.That(error,Is.LessThan(.001f));
                }
                finally { camera.targetTexture=null; Object.DestroyImmediate(target); }
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void RejectMirroredOrUnknownScale()
        {
            Assert.That(ClassicFidelityPose.TryFit(new Vector2(30,20),new Vector2(30,-20),1,768,out _,out _),Is.False);
            Assert.That(ClassicFidelityPose.TryFit(new Vector2(30,20),new Vector2(-30,20),0,768,out _,out _),Is.False);
            Assert.That(new ClassicFidelityPose(45,45,18,float.NaN).IsValid,Is.False);
            Assert.That(new ClassicFidelityPose(45,45,18,1.3f).IsValid,Is.False);
        }

        [Test]
        public void LegacyProfileAndBoundedScale()
        {
            var p = new ClassicCameraCalibration {schema=1,pitch=45,yaw=45,zoom=18,relativeResidual=0,referenceHeight=768,worldDistance=1};
            Assert.That(p.IsValid(),Is.True);
            Assert.That(p.SpriteScale,Is.EqualTo(1));
            p.spriteScale=1.2f; Assert.That(p.IsValid(),Is.True);
            p.spriteScale=-1; Assert.That(p.IsValid(),Is.False);
        }

        [TestCase(PlantKind.Oak,233f)]
        [TestCase(PlantKind.Pine,278f)]
        [TestCase(PlantKind.Willow,199f)]
        [TestCase(PlantKind.Shrub,90f)]
        public void NativeFoliageAspectAndOrigin(PlantKind kind,float span)
        {
            Vector3 scale=LocalClassicFoliagePack.CardScale(kind,3);
            Assert.That(scale.x,Is.EqualTo(scale.y));
            Assert.That(scale.y*span/512,Is.EqualTo(3).Within(.001f));
        }
        /// <summary>Reject wrong slots, incomplete atlases and crops that cross the native tile.</summary>
        [Test]
        public void FoliageDescriptorValidation()
        {
            var d=new LocalClassicFoliagePack.Descriptor {schema=1,season="S",width=2048,height=2048,tile=512,
                originX=256,originY=384,sha256=new string('a',64),entries=new LocalClassicFoliagePack.Entry[12]};
            for(int i=0;i<12;i++) d.entries[i]=new LocalClassicFoliagePack.Entry {kind=i/3,variant=i%3,left=-1,top=-1,width=2,height=2};
            Assert.That(LocalClassicFoliagePack.Valid(d,"S"),Is.True);
            Assert.That(LocalClassicFoliagePack.Valid(d,"W"),Is.False);
            d.entries[0].left=255; Assert.That(LocalClassicFoliagePack.Valid(d,"S"),Is.False);
            d.entries[0].left=-1; d.entries[0].variant=1; Assert.That(LocalClassicFoliagePack.Valid(d,"S"),Is.False);
        }
    }
}
