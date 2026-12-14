using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class ClassicAudioTests
    {
        [Test]
        public void PcmPreservesSignedSampleExtremes()
        {
            var samples = LocalClassicAudioPack.Decode(new byte[] { 0,128,255,127,0,0,0,64 },2,2);
            Assert.That(samples,Is.EqualTo(new[] { -1f,32767f/32768f,0f,.5f }));
        }

        [TestCase(0,1)]
        [TestCase(1,3)]
        [TestCase(2,1)]
        public void RejectsInvalidSampleGeometry(int frames,int channels)
        {
            Assert.Throws<InvalidDataException>(()=>LocalClassicAudioPack.Decode(new byte[]{0,0},frames,channels));
        }

        [Test]
        public void WeightedChoiceUsesExclusiveUpperBoundary()
        {
            var variants = new[] { new LocalClassicAudioPack.Variant { id="a",weight=2 },
                new LocalClassicAudioPack.Variant { id="b",weight=3 } };
            Assert.That(LocalClassicAudioPack.Choose(variants,0),Is.EqualTo("a"));
            Assert.That(LocalClassicAudioPack.Choose(variants,1),Is.EqualTo("a"));
            Assert.That(LocalClassicAudioPack.Choose(variants,2),Is.EqualTo("b"));
            Assert.That(LocalClassicAudioPack.Choose(variants,4),Is.EqualTo("b"));
            Assert.That(LocalClassicAudioPack.Choose(variants,5),Is.Null);
        }

        [TestCase(WorldSeason.Spring,false,"ambientplainsspring")]
        [TestCase(WorldSeason.Summer,true,"ambientseaspring")]
        [TestCase(WorldSeason.Autumn,true,"ambientseaautumn")]
        [TestCase(WorldSeason.Winter,false,"ambientplainswinter")]
        public void AmbientFamilyFollowsSeason(WorldSeason season,bool water,string expected)
        {
            Assert.That(LocalClassicAudioPack.AmbientGroup(season,water),Is.EqualTo(expected));
        }

        [Test]
        public void DescriptorRejectsTraversalAndDanglingReferences()
        {
            string sha = new string('a',64);
            var d = new LocalClassicAudioPack.Descriptor { schema=1,
                clips=new[]{new LocalClassicAudioPack.Clip { id=sha.Substring(0,32),sha256=sha,frames=1,channels=1,rate=22050 }},
                groups=new[]{new LocalClassicAudioPack.Group { id="voice",
                    variants=new[]{new LocalClassicAudioPack.Variant { id=sha.Substring(0,32),weight=1 }} }},
                bindings=new[]{new LocalClassicAudioPack.Binding { id="gswordsman",command="voice" }} };
            Assert.That(LocalClassicAudioPack.Valid(d),Is.True);
            d.bindings[0].command="missing";
            Assert.That(LocalClassicAudioPack.Valid(d),Is.False);
            d.bindings[0].command="voice";
            d.clips[0].id="../escape";
            Assert.That(LocalClassicAudioPack.Valid(d),Is.False);
        }

        /// <summary>Independent deaths and attacks retain the class identity without assigning a player slot.</summary>
        [Test]
        public void NeutralAudioCarriesRoleAndExpires()
        {
            using var match=Match.CreateBenchmark(2,classicRules:true);
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var record=typeof(Match).GetMethod("RecordNeutralAudio",flags);
            var tick=typeof(Match).GetProperty("Tick").GetSetMethod(true);
            var point=new Position(0,0);
            var events=new List<ClassicAttackAudio>();
            record.Invoke(match,new object[]{ClassicUnitClass.TeutonArcher,point,null,false});
            match.DrainClassicAttackAudio(events);
            Assert.That(events,Is.Empty);
            match.SetClassicAudioPresentation(true);
            record.Invoke(match,new object[]{ClassicUnitClass.TeutonArcher,point,null,false});
            record.Invoke(match,new object[]{ClassicUnitClass.GArcher,point,"GArcher",true});
            match.DrainClassicAttackAudio(events);
            Assert.That(events.Count,Is.EqualTo(2));
            Assert.That(events[0].Death,Is.False);
            Assert.That(events[0].Unit.Faction,Is.EqualTo(-1));
            Assert.That(events[0].SourceClass,Is.EqualTo("TeutonArcher"));
            Assert.That(events[1].Death,Is.True);
            Assert.That(events[1].SourceClass,Is.EqualTo("GArcher"));
            match.DrainClassicAttackAudio(events);
            Assert.That(events,Is.Empty);
            record.Invoke(match,new object[]{ClassicUnitClass.TeutonArcher,point,null,false});
            tick.Invoke(match,new object[]{Match.TicksPerSecond});
            match.DrainClassicAttackAudio(events);
            Assert.That(events,Is.Empty);
        }

        [Test]
        public void AudioPresentationDoesNotChangeCombatAndDrainsOnlyOnce()
        {
            var a = new ManagedUnitStore(); var b = new ManagedUnitStore();
            using var sound = Match.CreateBenchmark(2,classicRules:true,unitStore:a);
            using var plain = Match.CreateBenchmark(2,classicRules:true,unitStore:b);
            foreach (var store in new[]{a,b})
            {
                var archer=store[0]; archer.ClassId=ClassicUnitClass.GArcher;
                archer.Kind=UnitKind.Archer; archer.Health=140; store[0]=archer;
                var target=store[1]; target.ClassId=ClassicUnitClass.RGladiator;
                target.Health=300; store[1]=target;
            }
            sound.SetClassicAudioPresentation(true);
            var events = new List<ClassicAttackAudio>(); bool heard=false;
            for (int tick=0;tick<160;tick++)
            {
                sound.Step(); plain.Step();
                plain.DrainClassicAttackAudio(events);
                Assert.That(events,Is.Empty);
                sound.DrainClassicAttackAudio(events);
                heard |= events.Count>0;
                Assert.That(events.Count,Is.LessThanOrEqualTo(Match.ClassicAttackAudioCapacity));
                sound.DrainClassicAttackAudio(events);
                Assert.That(events,Is.Empty);
                Assert.That(sound.UnitCount,Is.EqualTo(plain.UnitCount));
                for (int i=0;i<plain.UnitCount;i++)
                {
                    Assert.That(sound.UnitAt(i).Id,Is.EqualTo(plain.UnitAt(i).Id));
                    Assert.That(sound.UnitAt(i).Health,Is.EqualTo(plain.UnitAt(i).Health));
                    Assert.That(sound.UnitAt(i).Position,Is.EqualTo(plain.UnitAt(i).Position));
                }
            }
            Assert.That(heard,Is.True);
        }
    }
}
