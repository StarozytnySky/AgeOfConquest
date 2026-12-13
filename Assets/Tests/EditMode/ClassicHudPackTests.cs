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

        [TestCase(false, 18f)]
        [TestCase(true, 20f)]
        public void OriginalPortraitAndCommandBarUseReferenceGeometry(bool roman, float thumbnailX)
        {
            var layout = new ClassicBattleLayout(1024, 768, true, roman);
            Assert.That(layout.Top.height, Is.EqualTo(80f));
            Assert.That(layout.Bottom.height, Is.EqualTo(53f));
            Assert.That(layout.PortraitImage.x, Is.EqualTo(thumbnailX));
            Assert.That(layout.PortraitImage.width, Is.EqualTo(70f));
            Assert.That(layout.PortraitImage.height, Is.EqualTo(76f));
            Assert.That(layout.Info.x, Is.EqualTo(114f));
            Assert.That(layout.CommandRect(0).height, Is.EqualTo(51f));
        }

        [TestCase(.5f)]
        [TestCase(1f)]
        [TestCase(2f)]
        public void MinimapImageKeepsWorldAspect(float aspect)
        {
            var layout = new ClassicBattleLayout(1024, 768, true);
            Rect image = layout.MinimapImage(aspect);
            Assert.That(image.width / image.height, Is.EqualTo(aspect).Within(.0001f));
            Assert.That(image.center, Is.EqualTo(layout.Minimap.center));
            Assert.That(image.width, Is.LessThan(layout.Minimap.width));
            Assert.That(image.height, Is.LessThan(layout.Minimap.height));
        }

        [TestCase(640, 480)]
        [TestCase(1024, 768)]
        [TestCase(1920, 1080)]
        [TestCase(2560, 1440)]
        [TestCase(3440, 1440)]
        [TestCase(3840, 2160)]
        public void SourceHealthAndCommandIconsStayInsideTheirPanels(int width, int height)
        {
            var layout = new ClassicBattleLayout(width, height, true);
            Assert.That(layout.SelectionName.xMax, Is.LessThan(layout.SelectionDetails.xMin));
            Assert.That(layout.SelectionHealth.xMin, Is.GreaterThan(layout.SelectionHealthFrame.xMin));
            Assert.That(layout.SelectionHealth.xMax, Is.LessThan(layout.SelectionHealthFrame.xMax));
            Assert.That(layout.SelectionHealthFrame.yMax, Is.LessThan(layout.Top.yMax));
            for (int i = 0; i < ClassicBattleLayout.CommandCount; i++)
            {
                Rect icon = layout.CommandIconRect(i), slot = layout.CommandRect(i);
                Assert.That(icon.width, Is.EqualTo(icon.height));
                Assert.That(icon.width, Is.LessThanOrEqualTo(slot.width));
                Assert.That(layout.HitCommand(icon.center), Is.EqualTo(i));
            }
        }

        [TestCase(.5f)]
        [TestCase(1f)]
        [TestCase(2f)]
        public void MinimapMappingRoundTripsAndClamps(float aspect)
        {
            Rect image = new ClassicBattleLayout(1024, 768, true).MinimapImage(aspect);
            Assert.That(ClassicBattleLayout.MinimapCoordinates(image, new Vector2(image.xMin, image.yMax)),
                Is.EqualTo(Vector2.zero));
            Assert.That(ClassicBattleLayout.MinimapCoordinates(image, new Vector2(image.xMax, image.yMin)),
                Is.EqualTo(Vector2.one));
            Vector2 point = ClassicBattleLayout.MinimapPoint(image, new Vector2(.25f, .75f));
            Vector2 uv = ClassicBattleLayout.MinimapCoordinates(image, point);
            Assert.That(uv.x, Is.EqualTo(.25f).Within(.0001f));
            Assert.That(uv.y, Is.EqualTo(.75f).Within(.0001f));
            Assert.That(ClassicBattleLayout.MinimapCoordinates(image, new Vector2(image.xMax + 100, image.yMax + 100)),
                Is.EqualTo(new Vector2(1, 0)));
        }

        [TestCase("GVillager", "gvillager")]
        [TestCase("GWVillager", "gwvillager")]
        [TestCase("RVillager", "rvillager")]
        [TestCase("RWVillager", "rwvillager")]
        public void AuthoredCivilianPortraitMatchesSourceIdentity(string source, string expected)
        {
            Assert.That(LocalClassicHudPack.CivilianKey(Civilization.Gaul, 1, source), Is.EqualTo(expected));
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
        public void SourceFontMetricsRejectInvalidMappingsAndUseUnicodeFallback()
        {
            var font = new LocalClassicHudPack.FontMetrics { cellWidth=12,cellHeight=14,columns=32,glyphCount=95,
                advances=new int[256],mapping=new int[256] };
            for (int c=32;c<=126;c++) { font.advances[c]=6; font.mapping[c]=c-32; }
            Assert.That(font.Valid(384,42),Is.True);
            Assert.That(font.TryMeasure("ABC",out int width),Is.True);
            Assert.That(width,Is.EqualTo(24));
            Assert.That(font.TryMeasure("A\u0105",out _),Is.False);
            font.mapping[65]=95; Assert.That(font.Valid(384,42),Is.False);
            font.mapping[65]=font.mapping[66]; Assert.That(font.Valid(384,42),Is.False);
        }

        [Test]
        public void CursorMetadataRejectsOutOfBoundsHotspots()
        {
            LocalClassicHudPack.Entry Entry(string id) => new LocalClassicHudPack.Entry { id=id,width=32,height=32,sha256=new string('a',64) };
            var cursor=Entry("cursor-arow"); cursor.hotspot=new[] { 0,31 };
            var desc=new LocalClassicHudPack.Descriptor { schema=1,entries=new[] { Entry("gaul-top"),Entry("gaul-bottom"),Entry("rome-top"),Entry("rome-bottom"),cursor } };
            Assert.That(LocalClassicHudPack.Valid(desc),Is.True);
            cursor.hotspot[1]=32; Assert.That(LocalClassicHudPack.Valid(desc),Is.False);
            cursor.hotspot=null; Assert.That(LocalClassicHudPack.Valid(desc),Is.True);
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
