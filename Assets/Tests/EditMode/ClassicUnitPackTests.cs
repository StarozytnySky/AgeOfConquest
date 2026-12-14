using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    public sealed class ClassicUnitPackTests
    {
        /// <summary>Known source classes map to stable visual identities; unsupported gameplay classes fall back.</summary>
        [TestCase(ClassicUnitClass.GSwordsman, 1, 0)]
        [TestCase(ClassicUnitClass.RLiberatus, 0, 14)]
        [TestCase(ClassicUnitClass.Hero, 0, 16)]
        [TestCase(ClassicUnitClass.Hero, 1, 17)]
        [TestCase(ClassicUnitClass.TeutonArcher, 0, 62)]
        [TestCase(ClassicUnitClass.TeutonMetal, 1, 63)]
        [TestCase(ClassicUnitClass.TeutonWolf, 0, 63)]
        [TestCase(ClassicUnitClass.Wagon, 0, 64)]
        [TestCase(ClassicUnitClass.Legacy, 0, -1)]
        public void ClassMapping(ClassicUnitClass id, int faction, int expected) =>
            Assert.That(LocalClassicUnitPack.ClassIndex(id,faction),Is.EqualTo(expected));

        /// <summary>Keep the original civilian presentation stable across selection and animation.</summary>
        [TestCase(0, 20, 53)]
        [TestCase(0, 21, 54)]
        [TestCase(1, 20, 55)]
        [TestCase(1, 21, 56)]
        public void CivilianVariants(int nation, int id, int expected)
        {
            Assert.That(LocalClassicUnitPack.ClassIndex(ClassicUnitClass.Peasant,nation,id),Is.EqualTo(expected));
            Assert.That(LocalClassicUnitPack.AvailablePose(expected,2),Is.Zero);
        }

        /// <summary>Authored source variants do not depend on faction index or runtime ID parity.</summary>
        [TestCase("GVillager",53)]
        [TestCase("GWVillager",54)]
        [TestCase("RVillager",55)]
        [TestCase("RWVillager",56)]
        public void AuthoredCivilianVariants(string source,int expected) =>
            Assert.That(LocalClassicUnitPack.AuthoredClassIndex(ClassicUnitClass.Peasant,0,20,source),Is.EqualTo(expected));

        /// <summary>Keep the original Teuton slots and gallery mapping independent of earlier unit IDs.</summary>
        [Test]
        public void TeutonGalleryMapping()
        {
            Assert.That(ClassicUnitComparison.GalleryClassIndex(17),Is.EqualTo(17));
            Assert.That(ClassicUnitComparison.GalleryClassIndex(18),Is.EqualTo(LocalClassicUnitPack.TeutonArcherIndex));
            Assert.That(ClassicUnitComparison.GalleryClassIndex(19),Is.EqualTo(LocalClassicUnitPack.TeutonMetalIndex));
            Assert.That(LocalClassicUnitPack.AvailablePose(LocalClassicUnitPack.TeutonArcherIndex,2),Is.EqualTo(2));
            Assert.That(LocalClassicUnitPack.FidelityIds.Length+LocalClassicUnitPack.FidelityStart,Is.EqualTo(LocalClassicUnitPack.ClassCount));
        }

        /// <summary>New gallery clips preserve stable IDs and never request an absent action pose.</summary>
        [TestCase(47,97)]
        [TestCase(56,106)]
        [TestCase(57,107)]
        public void SpecialGalleryMapping(int choice,int expected)
        {
            Assert.That(ClassicUnitComparison.GalleryClassIndex(choice),Is.EqualTo(expected));
            Assert.That(LocalClassicUnitPack.AvailablePose(expected,2),Is.Zero);
        }

        /// <summary>Preserve appended slots and avoid loading absent attack clips for transport and arrows.</summary>
        [Test]
        public void TraderAndProjectileMapping()
        {
            Assert.That(ClassicUnitComparison.GalleryClassIndex(20),Is.EqualTo(LocalClassicUnitPack.TraderIndex));
            Assert.That(ClassicUnitComparison.GalleryClassIndex(21),Is.EqualTo(LocalClassicUnitPack.Arrow1Index));
            Assert.That(ClassicUnitComparison.GalleryClassIndex(24),Is.EqualTo(LocalClassicUnitPack.FireArrowIndex));
            Assert.That(LocalClassicUnitPack.AvailablePose(LocalClassicUnitPack.TraderIndex,2),Is.Zero);
            Assert.That(LocalClassicUnitPack.AvailablePose(LocalClassicUnitPack.FireArrowIndex,3),Is.Zero);
            Assert.That(LocalClassicUnitPack.IsProjectile(LocalClassicUnitPack.TraderIndex),Is.False);
        }

        /// <summary>All event kinds select matching one-shot atlas slots, with gallery-only IDs appended.</summary>
        [Test]
        public void WorldEffectMapping()
        {
            Assert.That(LocalClassicUnitPack.EffectIndex(ClassicWorldEffectKind.Heal),Is.EqualTo(73));
            Assert.That(LocalClassicUnitPack.EffectIndex(ClassicWorldEffectKind.Lightning2),Is.EqualTo(79));
            Assert.That(LocalClassicUnitPack.EffectIndex(ClassicWorldEffectKind.Lightning3),Is.EqualTo(89));
            Assert.That(LocalClassicUnitPack.EffectIndex(ClassicWorldEffectKind.CatapultDestroyed),Is.EqualTo(108));
            Assert.That(ClassicUnitComparison.GalleryClassIndex(ClassicUnitComparison.CatapultDestroyChoice),Is.EqualTo(108));
            Assert.That(ClassicUnitComparison.GalleryClassIndex(ClassicUnitComparison.CatapultChoice),Is.EqualTo(25));
            Assert.That(LocalClassicUnitPack.AvailablePose(25,3),Is.Zero);
            Assert.That(LocalClassicUnitPack.AvailablePose(108,3),Is.Zero);
            Assert.That(ClassicUnitComparison.GalleryClassIndex(25),Is.EqualTo(73));
            Assert.That(ClassicUnitComparison.GalleryClassIndex(46),Is.EqualTo(94));
            Assert.That(ClassicUnitComparison.GalleryClassIndex(ClassicUnitComparison.MistSequenceChoice),Is.EqualTo(LocalClassicUnitPack.FogIntroIndex));
            Assert.That(LocalClassicUnitPack.FidelityIds[LocalClassicUnitPack.WaterStepsIndex-LocalClassicUnitPack.FidelityStart],Is.EqualTo("WaterSteps"));
            Assert.That(LocalClassicUnitPack.AvailablePose(94,2),Is.Zero);
            Assert.That(LocalClassicUnitPack.FidelityIds.Length+LocalClassicUnitPack.FidelityStart,Is.EqualTo(LocalClassicUnitPack.ClassCount));
        }

        /// <summary>Keep the physical grid separate from the conflicting seven-row XML declaration.</summary>
        [Test]
        public void CatapultDestroyPreviewTimeline()
        {
            var d = Descriptor();
            d.rows=10; d.directions=8; d.duration=550;
            d.durations=new int[10]; d.timelineRows=new int[10];
            for (int i=0;i<10;i++) { d.durations[i]=55; d.timelineRows[i]=i; }
            Assert.That(LocalClassicUnitPack.ValidCatapultDestroyClip(d),Is.True);
            Assert.That(LocalClassicUnitPack.FrameIndex(d,10,180f,false),Is.EqualTo(72));
            d.rows=7; d.directions=1; d.duration=385;
            Assert.That(LocalClassicUnitPack.ValidCatapultDestroyClip(d),Is.False);
        }

        /// <summary>Effects stop at their duration instead of leaving a clamped final frame.</summary>
        [TestCase(-1,550,false)]
        [TestCase(0,550,true)]
        [TestCase(10,550,true)]
        [TestCase(11,550,false)]
        [TestCase(63,3200,true)]
        [TestCase(64,3200,false)]
        [TestCase(0,0,false)]
        public void OneShotEffectLifetime(int elapsed,int duration,bool active) =>
            Assert.That(LocalClassicUnitPack.EffectAlive(elapsed,duration),Is.EqualTo(active));

        /// <summary>Source normal and clouds draw modes use different provisional blending policies.</summary>
        [TestCase(73,true)]
        [TestCase(75,true)]
        [TestCase(76,false)]
        [TestCase(80,true)]
        [TestCase(85,true)]
        [TestCase(86,true)]
        [TestCase(87,false)]
        [TestCase(89,false)]
        [TestCase(90,false)]
        public void EffectDrawMode(int index,bool normal) =>
            Assert.That(LocalClassicUnitPack.NormalEffectBlend(index),Is.EqualTo(normal));

        /// <summary>Experimental damage effects are bounded to living, built eligible structures.</summary>
        [TestCase(1000,true,ClassicStructureKind.Barracks,0)]
        [TestCase(751,true,ClassicStructureKind.Barracks,0)]
        [TestCase(750,true,ClassicStructureKind.Barracks,1)]
        [TestCase(501,true,ClassicStructureKind.Barracks,1)]
        [TestCase(500,true,ClassicStructureKind.Barracks,2)]
        [TestCase(1,true,ClassicStructureKind.Barracks,2)]
        [TestCase(0,true,ClassicStructureKind.Barracks,0)]
        [TestCase(100,false,ClassicStructureKind.Catapult,0)]
        [TestCase(100,true,ClassicStructureKind.Gate,0)]
        [TestCase(100,true,ClassicStructureKind.Wall,0)]
        public void DamagePreviewThresholds(int health,bool built,ClassicStructureKind kind,int expected)
        {
            var state=new ClassicStructureState { Health=health,MaximumHealth=1000,Built=built,Kind=kind };
            Assert.That(ClassicSpriteArmyRenderer.DamagePreviewLevel(state),Is.EqualTo(expected));
        }

        /// <summary>Play the source intro once, then loop the second cloud clip on simulation ticks.</summary>
        [TestCase(-1,93,0)]
        [TestCase(0,93,0)]
        [TestCase(29,93,29)]
        [TestCase(30,94,0)]
        [TestCase(59,94,29)]
        [TestCase(60,94,0)]
        [TestCase(int.MaxValue,94,7)]
        public void MistPhase(int elapsed,int expectedIndex,int expectedTick)
        {
            Assert.That(LocalClassicUnitPack.MistClipIndex(elapsed,out int phase),Is.EqualTo(expectedIndex));
            Assert.That(phase,Is.EqualTo(expectedTick));
        }

        /// <summary>Reject altered or incomplete cloud timelines even when atlas bounds are valid.</summary>
        [Test]
        public void MistTimelineValidation()
        {
            var d = Descriptor();
            d.rows=15; d.directions=1; d.duration=1500;
            d.durations=new int[15]; d.timelineRows=new int[15];
            for (int i=0;i<15;i++) { d.durations[i]=100; d.timelineRows[i]=i; }
            Assert.That(LocalClassicUnitPack.ValidMistClip(d),Is.True);
            d.timelineRows[2]=1;
            Assert.That(LocalClassicUnitPack.ValidMistClip(d),Is.False);
            d.timelineRows[2]=2; d.durations[4]=99;
            Assert.That(LocalClassicUnitPack.ValidMistClip(d),Is.False);
            Assert.That(LocalClassicUnitPack.ValidMistClip(null),Is.False);
        }

        /// <summary>Only projectile slots may accept a complete 32-direction source grid.</summary>
        [Test]
        public void ProjectileGridValidation()
        {
            var d = Descriptor();
            d.pose = "idle"; d.rows = 16; d.directions = 32; d.width = 256; d.height = 256;
            d.entries = new LocalClassicUnitPack.Entry[512];
            for (int i=0;i<512;i++) d.entries[i]=new LocalClassicUnitPack.Entry { x=2+i%32*6,y=2+i/32*6,width=2,height=2 };
            Assert.That(LocalClassicUnitPack.Valid(d,"idle",true,true),Is.True);
            Assert.That(LocalClassicUnitPack.Valid(d,"idle",true),Is.False);
            d.rows=15;
            Assert.That(LocalClassicUnitPack.Valid(d,"idle",true,true),Is.False);
        }

        /// <summary>Camp-local IDs must never collide across independent camps.</summary>
        [Test]
        public void CampTroopKeysAreIndependent()
        {
            Assert.That(ClassicSpriteArmyRenderer.CampTroopKey(0,7),Is.Not.EqualTo(ClassicSpriteArmyRenderer.CampTroopKey(1,7)));
            Assert.That(ClassicSpriteArmyRenderer.CampTroopKey(1,7),Is.Not.EqualTo(ClassicSpriteArmyRenderer.CampTroopKey(1,8)));
        }

        /// <summary>Sample movement and one-shot attack presentation without modifying combat timing.</summary>
        [TestCase(-1,-1,20,1000,0)]
        [TestCase(20,19,20,1000,1)]
        [TestCase(19,20,20,1000,2)]
        [TestCase(19,20,39,1000,2)]
        [TestCase(19,20,40,1000,0)]
        [TestCase(-1,21,20,1000,0)]
        [TestCase(-1,20,20,0,0)]
        public void CampTroopPose(int move,int strike,int tick,int duration,int expected)
        {
            var troop = new TeutonTroopState { LastMoveTick=move, LastStrikeTick=strike };
            Assert.That(ClassicSpriteArmyRenderer.CampTroopPose(troop,tick,duration),Is.EqualTo(expected));
        }

        /// <summary>Original columns are ordered down, left, up and right for both observed direction counts.</summary>
        [TestCase(-540f,8,0)]
        [TestCase(-720f,12,6)]
        [TestCase(810f,8,6)]
        [TestCase(180f,8,0)]
        [TestCase(-90f,8,2)]
        [TestCase(0f,8,4)]
        [TestCase(90f,8,6)]
        [TestCase(180f,12,0)]
        [TestCase(-90f,12,3)]
        [TestCase(0f,12,6)]
        [TestCase(90f,12,9)]
        [TestCase(180f,32,0)]
        [TestCase(-90f,32,8)]
        [TestCase(0f,32,16)]
        [TestCase(90f,32,24)]
        public void DirectionMapping(float heading,int directions,int expected) =>
            Assert.That(LocalClassicUnitPack.Direction(heading,directions),Is.EqualTo(expected));


        /// <summary>Source class aliases must resolve their physical hero identity rather than faction parity.</summary>
        [TestCase("GHero01",16)]
        [TestCase("GHero24",16)]
        [TestCase("RHero6",17)]
        [TestCase("RHero24",17)]
        [TestCase("GHero02",110)]
        [TestCase("GHero21",110)]
        [TestCase("GHero03",111)]
        [TestCase("GHero22",111)]
        [TestCase("GHeroWoman",112)]
        [TestCase("GHero23",112)]
        [TestCase("NHero01",113)]
        [TestCase("GHero20",113)]
        [TestCase("NHero02",114)]
        [TestCase("RHero08",115)]
        [TestCase("RHero20",115)]
        [TestCase("RHero09",116)]
        [TestCase("RHero22",116)]
        [TestCase("RHero10",117)]
        [TestCase("RHero21",117)]
        [TestCase("RHero11",118)]
        [TestCase("RHero23",118)]
        [TestCase("Keltill",119)]
        [TestCase("larax",120)]
        public void SourceHeroIdentity(string source,int expected)
        {
            Assert.That(LocalClassicUnitPack.AuthoredClassIndex(ClassicUnitClass.Hero,0,1,source),Is.EqualTo(expected));
            Assert.That(LocalClassicUnitPack.AuthoredClassIndex(ClassicUnitClass.Hero,1,2,source),Is.EqualTo(expected));
        }

        /// <summary>Unknown/generated heroes retain the faction representative and existing pose support.</summary>
        [Test]
        public void HeroVariantFallbackAndGallery()
        {
            Assert.That(LocalClassicUnitPack.AuthoredClassIndex(ClassicUnitClass.Hero,0,1,null),Is.EqualTo(16));
            Assert.That(LocalClassicUnitPack.AuthoredClassIndex(ClassicUnitClass.Hero,1,1,"unknown"),Is.EqualTo(17));
            for (int i=LocalClassicUnitPack.HeroVariantStart;i<=LocalClassicUnitPack.HeroVariantEnd;i++)
            {
                Assert.That(LocalClassicUnitPack.IsHeroVariant(i),Is.True);
                Assert.That(LocalClassicUnitPack.AvailablePose(i,2),Is.EqualTo(2));
                Assert.That(ClassicUnitComparison.GalleryClassIndex(ClassicUnitComparison.HeroVariantChoice+i-LocalClassicUnitPack.HeroVariantStart),Is.EqualTo(i));
            }
            Assert.That(LocalClassicUnitPack.AvailablePose(LocalClassicUnitPack.CatapultTurnIndex,3),Is.Zero);
            Assert.That(ClassicUnitComparison.GalleryClassIndex(ClassicUnitComparison.CatapultTurnLeftChoice),Is.EqualTo(LocalClassicUnitPack.CatapultTurnIndex));
            Assert.That(ClassicUnitComparison.GalleryClassIndex(ClassicUnitComparison.CatapultTurnRightChoice),Is.EqualTo(LocalClassicUnitPack.CatapultTurnIndex));
        }

        /// <summary>Forward and reverse use identical directional columns and mirrored stored rows.</summary>
        [TestCase(0,0)]
        [TestCase(1,0)]
        [TestCase(2,1)]
        [TestCase(9,6)]
        [TestCase(10,6)]
        [TestCase(11,6)]
        public void CatapultTurnRows(int tick,int row)
        {
            var d=Descriptor();
            d.rows=7; d.directions=8; d.duration=504;
            d.durations=new[] {72,72,72,72,72,72,72}; d.timelineRows=new[] {0,1,2,3,4,5,6};
            Assert.That(LocalClassicUnitPack.ValidCatapultTurnClip(d),Is.True);
            Assert.That(LocalClassicUnitPack.CatapultTurnFrame(d,tick,-90f,false),Is.EqualTo(row*8+2));
            Assert.That(LocalClassicUnitPack.CatapultTurnFrame(d,tick,-90f,true),Is.EqualTo((6-row)*8+2));
            d.timelineRows[2]=3;
            Assert.That(LocalClassicUnitPack.ValidCatapultTurnClip(d),Is.False);
        }

        /// <summary>Fallback never loses an available ordinary variant or replaces fire with ordinary art.</summary>
        [TestCase(0,false,true,true,false,1)]
        [TestCase(1,false,false,true,false,2)]
        [TestCase(2,true,false,false,false,0)]
        [TestCase(2,false,true,false,false,1)]
        [TestCase(1,false,false,false,true,-1)]
        [TestCase(3,true,true,true,false,-1)]
        [TestCase(3,false,false,false,true,3)]
        [TestCase(-1,true,true,true,true,-1)]
        [TestCase(4,true,true,true,true,-1)]
        public void AvailableArrowFallback(int requested,bool a,bool b,bool c,bool fire,int expected) =>
            Assert.That(ClassicSpriteArmyRenderer.AvailableArrowVariant(requested,a,b,c,fire),Is.EqualTo(expected));

        /// <summary>Retain observed deaths for the longest verified source hero sequence.</summary>
        [Test]
        public void CasualtyRetentionCoversHeroTimeline() =>
            Assert.That((long)Match.UnitCasualtyRetentionTicks*1000/Match.TicksPerSecond,Is.GreaterThanOrEqualTo(14234));

        /// <summary>Check the native Watersteps timeline independently from the provisional emission interval.</summary>
        [Test]
        public void WaterStepsTimeline()
        {
            var d=Descriptor();
            d.rows=4; d.directions=8; d.duration=800;
            d.durations=new[] {200,200,200,200}; d.timelineRows=new[] {0,1,2,3};
            Assert.That(LocalClassicUnitPack.ValidWaterStepsClip(d),Is.True);
            Assert.That(LocalClassicUnitPack.EffectAlive(15,800),Is.True);
            Assert.That(LocalClassicUnitPack.EffectAlive(16,800),Is.False);
            Assert.That(ClassicSpriteArmyRenderer.WaterStepDue(7,0),Is.False);
            Assert.That(ClassicSpriteArmyRenderer.WaterStepDue(8,0),Is.True);
            d.timelineRows[2]=1;
            Assert.That(LocalClassicUnitPack.ValidWaterStepsClip(d),Is.False);
        }

        /// <summary>Recover the attack phase even when the windup or first animation frames were not rendered.</summary>
        [TestCase(13,22,0)]
        [TestCase(7,16,6)]
        [TestCase(1,10,12)]
        [TestCase(0,9,13)]
        [TestCase(0,5,17)]
        [TestCase(0,22,0)]
        [TestCase(0,0,22)]
        [TestCase(15,24,0)]
        public void AttackPhaseFromCountdown(int windup,int cooldown,int expected)
        {
            var unit = new UnitState { ClassId=ClassicUnitClass.GSwordsman, AttackWindup=windup, Cooldown=cooldown };
            Assert.That(ClassicSpriteArmyRenderer.AttackElapsedTicks(unit),Is.EqualTo(expected));
        }

        /// <summary>Runtime and gallery share a repeat policy without looping one-shot source transitions.</summary>
        [TestCase(0,0,true)]
        [TestCase(0,1,true)]
        [TestCase(0,2,false)]
        [TestCase(0,3,false)]
        [TestCase(69,0,true)]
        [TestCase(72,0,true)]
        [TestCase(97,0,true)]
        [TestCase(98,0,true)]
        [TestCase(99,0,true)]
        [TestCase(100,0,false)]
        [TestCase(106,0,false)]
        [TestCase(65,0,false)]
        [TestCase(73,0,false)]
        [TestCase(58,0,false)]
        [TestCase(107,0,false)]
        [TestCase(108,0,false)]
        [TestCase(109,0,false)]
        public void ActiveClipPlayback(int classIndex,int pose,bool expected) =>
            Assert.That(LocalClassicUnitPack.LoopsWhileActive(classIndex,pose),Is.EqualTo(expected));

        /// <summary>Construction frame selection remains safe for boundary and extreme health values.</summary>
        [TestCase(0,100,8,0)]
        [TestCase(1,100,8,0)]
        [TestCase(51,100,8,4)]
        [TestCase(100,100,8,7)]
        [TestCase(150,100,8,7)]
        [TestCase(20,0,8,0)]
        [TestCase(int.MaxValue,int.MaxValue,8,7)]
        public void ConstructionFrames(int health,int maximum,int rows,int expected) =>
            Assert.That(ClassicSpriteArmyRenderer.ConstructionRow(health,maximum,rows),Is.EqualTo(expected));

        /// <summary>Build a small synthetic atlas with two source rows and an unequal timeline.</summary>
        private static LocalClassicUnitPack.Descriptor Descriptor()
        {
            var d = new LocalClassicUnitPack.Descriptor
            {
                schema=1, pose="walk", width=128, height=128, rows=2, directions=8,
                duration=150, actionTime=0, sha256=new string('a',64), pixelsPerWorldUnit=44,
                durations=new[] { 50,100 }, timelineRows=new[] { 0,1 },
                entries=new LocalClassicUnitPack.Entry[16]
            };
            for(int i=0;i<16;i++)
                d.entries[i]=new LocalClassicUnitPack.Entry { x=2+i%4*30,y=2+i/4*30,
                    width=20,height=20,left=-10,top=-20 };
            return d;
        }

        /// <summary>Check exact boundary, loop, one-shot clamp and a repeated source row.</summary>
        [Test]
        public void Timeline()
        {
            var d=Descriptor();
            Assert.That(LocalClassicUnitPack.FrameIndex(d,0,180,true),Is.EqualTo(0));
            Assert.That(LocalClassicUnitPack.FrameIndex(d,1,180,true),Is.EqualTo(8));
            Assert.That(LocalClassicUnitPack.FrameIndex(d,3,180,true),Is.EqualTo(0));
            Assert.That(LocalClassicUnitPack.FrameIndex(d,3,180,false),Is.EqualTo(8));
            d.timelineRows=new[] { 1,0 };
            Assert.That(LocalClassicUnitPack.FrameIndex(d,0,180,true),Is.EqualTo(8));
        }

        /// <summary>Secondary layers may only reuse a body frame when their full timelines agree.</summary>
        [Test]
        public void SecondaryLayerTimelineCompatibility()
        {
            var body=Descriptor(); var layer=Descriptor();
            Assert.That(LocalClassicUnitPack.CompatibleTimeline(body,layer),Is.True);
            layer.timelineRows[1]=0;
            Assert.That(LocalClassicUnitPack.CompatibleTimeline(body,layer),Is.False);
            layer=Descriptor(); layer.durations[0]++; layer.durations[1]--;
            Assert.That(LocalClassicUnitPack.CompatibleTimeline(body,layer),Is.False);
            layer=Descriptor(); layer.pixelsPerWorldUnit=45;
            Assert.That(LocalClassicUnitPack.CompatibleTimeline(body,layer),Is.False);
        }

        /// <summary>Reject malformed timelines, crops, overlapping rectangles and scale before texture upload.</summary>
        [Test]
        public void Validation()
        {
            var d=Descriptor();
            Assert.That(LocalClassicUnitPack.Valid(d,"walk"),Is.True);
            Assert.That(LocalClassicUnitPack.Valid(d,"death"),Is.False);
            d.timelineRows[1]=2;
            Assert.That(LocalClassicUnitPack.Valid(d,"walk"),Is.False);
            d=Descriptor(); d.entries[1].x=d.entries[0].x;
            Assert.That(LocalClassicUnitPack.Valid(d,"walk"),Is.False);
            d=Descriptor(); d.duration++;
            Assert.That(LocalClassicUnitPack.Valid(d,"walk"),Is.False);
            d=Descriptor(); d.pixelsPerWorldUnit=float.NaN;
            Assert.That(LocalClassicUnitPack.Valid(d,"walk"),Is.False);
        }

        /// <summary>Verify projected original crop origin independently of depth lift.</summary>
        [Test]
        public void ProjectedOrigin()
        {
            var go=new GameObject("Unit comparison camera");
            try
            {
                var camera=go.AddComponent<Camera>();
                camera.orthographic=true;
                camera.transform.rotation=Quaternion.Euler(45,45,0);
                var e=Descriptor().entries[0];
                var origin=new Vector3(3,2,4);
                Matrix4x4 m=e.Matrix(origin,camera,44);
                Vector3 topLeft=m.MultiplyPoint3x4(new Vector3(-.5f,.875f,0));
                Assert.That(Vector3.Dot(topLeft-origin,camera.transform.right),Is.EqualTo(e.left/44f).Within(.0001f));
                Assert.That(Vector3.Dot(topLeft-origin,camera.transform.up),Is.EqualTo(-e.top/44f).Within(.0001f));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
