using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    public sealed class ClassicHudPackTests
    {
        [TestCase(640,480)]
        [TestCase(1920,1080)]
        [TestCase(2560,1440)]
        [TestCase(2560,1080)]
        [TestCase(3440,1440)]
        [TestCase(3840,2160)]
        public void SkinLayoutReservesPortraitAndMinimap(int width,int height)
        {
            var layout=new ClassicBattleLayout(width,height,true);
            Assert.That(layout.Portrait.xMax,Is.LessThan(layout.Info.xMin));
            Assert.That(layout.Info.xMax,Is.LessThan(layout.Minimap.xMin));
            Assert.That(layout.Minimap.xMax,Is.LessThanOrEqualTo(width));
            Assert.That(layout.Minimap.yMax,Is.LessThanOrEqualTo(layout.Top.yMax));
            Assert.That(layout.Diagnostics.yMax,Is.LessThan(layout.Bottom.yMin));
            Assert.That(layout.Blocks(layout.Minimap.center,false),Is.True);
            Assert.That(layout.Blocks(layout.Portrait.center,false),Is.True);
            for(int i=0;i<ClassicBattleLayout.CommandCount;i++)
                Assert.That(layout.HitCommand(layout.CommandRect(i).center),Is.EqualTo(i));
            Assert.That(layout.Scale,Is.LessThanOrEqualTo(3f));
        }

        [Test]
        public void ManifestRejectsUnsafeIdsDuplicateEntriesAndExcessPixels()
        {
            LocalClassicHudPack.Entry Entry(string id) => new LocalClassicHudPack.Entry {
                id=id,width=1600,height=80,sha256=new string('a',64)
            };
            var descriptor=new LocalClassicHudPack.Descriptor { schema=1,entries=new[] {
                Entry("gaul-top"),Entry("gaul-bottom"),Entry("rome-top"),Entry("rome-bottom")
            }};
            Assert.That(LocalClassicHudPack.Valid(descriptor),Is.True);
            descriptor.entries[0].id="../escape";
            Assert.That(LocalClassicHudPack.Valid(descriptor),Is.False);
            descriptor.entries[0].id="gaul-bottom";
            Assert.That(LocalClassicHudPack.Valid(descriptor),Is.False);
            descriptor.entries[0].id="gaul-top";
            descriptor.entries[0].width=1601;
            Assert.That(LocalClassicHudPack.Valid(descriptor),Is.False);
            descriptor.entries[0].width=1600;
            descriptor.entries[0].sha256=new string('x',64);
            Assert.That(LocalClassicHudPack.Valid(descriptor),Is.False);
        }

        [Test]
        public void HeroesAndMulesResolveWithoutArchetypeGuessing()
        {
            Assert.That(LocalClassicHudPack.ClassKey(ClassicUnitClass.Hero,Civilization.Gaul),Is.EqualTo("gaul-hero"));
            Assert.That(LocalClassicHudPack.ClassKey(ClassicUnitClass.Hero,Civilization.Roman),Is.EqualTo("rome-hero"));
            Assert.That(LocalClassicHudPack.ClassKey(ClassicUnitClass.Wagon,Civilization.Gaul),Is.EqualTo("wagon"));
            Assert.That(LocalClassicHudPack.ClassKey(ClassicUnitClass.RPraetorian,Civilization.Roman),Is.EqualTo("rpraetorian"));
        }

        [TestCase(2560,1080)]
        [TestCase(3440,1440)]
        public void UltrawideResolutionIsPersistable(int width,int height)
        {
            var preferences=new GamePreferences {width=width,height=height};
            preferences.Normalize(3);
            Assert.That(preferences.width,Is.EqualTo(width));
            Assert.That(preferences.height,Is.EqualTo(height));
        }
    }
}
