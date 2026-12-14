using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    public sealed class ClassicHudPackTests
    {
        /// <summary>The expanded source-sized map and all holder cards fit without touching command or inventory controls.</summary>
        [TestCase(640,480)]
        [TestCase(1024,768)]
        [TestCase(1920,1080)]
        [TestCase(3440,1440)]
        [TestCase(3840,2160)]
        public void ExpandedMinimapAndHolderCardsFit(int width,int height)
        {
            var layout = new ClassicBattleLayout(width,height,true);
            Rect frame = layout.ExpandedMinimap;
            Rect image = layout.MinimapImage(1f,true);
            Assert.That(frame.xMin,Is.GreaterThanOrEqualTo(0));
            Assert.That(frame.xMax,Is.LessThanOrEqualTo(width));
            Assert.That(frame.yMin,Is.GreaterThanOrEqualTo(layout.Top.yMax));
            Assert.That(frame.yMax,Is.LessThanOrEqualTo(layout.Bottom.yMin));
            Assert.That(image.width/image.height,Is.EqualTo(1f).Within(.001f));
            Assert.That(frame.Contains(image.center),Is.True);
            Assert.That(image.Overlaps(layout.ExpandedMinimapClose),Is.False);
            Assert.That(layout.NativeHolderSlots,Is.InRange(4,6));
            for (int i=0;i<layout.NativeHolderSlots;i++)
                Assert.That(layout.NativeInventorySlot(i).xMax,Is.LessThan(layout.Minimap.xMin));
            Assert.That(ClassicBattleLayout.MinimapCoordinates(image,ClassicBattleLayout.MinimapPoint(image,new Vector2(.2f,.8f))).x,Is.EqualTo(.2f).Within(.001f));
        }

        /// <summary>Source dialog geometry remains distinct from the embedded minimap.</summary>
        [Test]
        public void ExpandedMinimapReferenceGeometry()
        {
            var layout = new ClassicBattleLayout(1024,768,true);
            Assert.That(layout.ExpandedMinimap.size,Is.EqualTo(new Vector2(273,292)));
            Assert.That(layout.MinimapImage(1,true).size,Is.EqualTo(new Vector2(256,256)));
            Assert.That(layout.NativeHolderSlots,Is.EqualTo(5));
        }

        /// <summary>Authored terrain swatches use each season, with summer using the spring art pack.</summary>
        [TestCase(WorldSeason.Spring,3,94,96,48)]
        [TestCase(WorldSeason.Summer,3,94,96,48)]
        [TestCase(WorldSeason.Autumn,3,108,94,37)]
        [TestCase(WorldSeason.Winter,3,120,111,85)]
        [TestCase(WorldSeason.Winter,13,14,86,77)]
        [TestCase(WorldSeason.Spring,15,40,40,40)]
        [TestCase(WorldSeason.Autumn,-1,40,40,40)]
        public void NativeMinimapUsesSeasonalSourceSwatches(WorldSeason season,int id,int r,int g,int b)
        {
            Assert.That(ClassicHudMinimap.NativeTerrainColor(id,season),Is.EqualTo(new Color32((byte)r,(byte)g,(byte)b,255)));
        }

        /// <summary>HUD artwork is cropped at the authored pixel scale, not horizontally compressed.</summary>
        [TestCase(1024f,1f,.64f)]
        [TestCase(2048f,2f,.64f)]
        [TestCase(1920f,1f,1f)]
        public void SourceStripUsesBoundedUv(float width,float scale,float expected)
        {
            Rect uv = RetainedBattleHud.NativeStripUv(width,1600,scale);
            Assert.That(uv.width,Is.EqualTo(expected).Within(.001f));
            Assert.That(uv.height,Is.EqualTo(1f));
            Assert.That(uv.x,Is.Zero);
        }

        /// <summary>Distinct source class names retain their own names and the source portrait shared by their physical entity.</summary>
        [TestCase("GHero01","Mraxis","hero-ghero01")]
        [TestCase("RHero6","Marius","hero-rhero6")]
        [TestCase("GHero02","Ogox","hero-ghero02")]
        [TestCase("GHero03","Dumnorix","hero-ghero03")]
        [TestCase("GHeroWoman","Morgatha","hero-gherowoman")]
        [TestCase("NHero01","Brand","hero-nhero01")]
        [TestCase("NHero02","Heardred","hero-nhero02")]
        [TestCase("RHero08","Tuvius","hero-rhero08")]
        [TestCase("RHero09","Julius","hero-rhero09")]
        [TestCase("RHero10","Cornelius","hero-rhero10")]
        [TestCase("RHero11","Pavonius","hero-rhero11")]
        [TestCase("Keltill","Keltill","hero-keltill")]
        [TestCase("Larax","Larax","hero-larax")]
        [TestCase("GHero20","Ercenberht","hero-nhero01")]
        [TestCase("GHero21","Unferth","hero-ghero02")]
        [TestCase("GHero22","Beorht","hero-ghero03")]
        [TestCase("GHero23","Morrigu","hero-gherowoman")]
        [TestCase("GHero24","Darhinnox","hero-ghero01")]
        [TestCase("RHero20","Caius","hero-rhero08")]
        [TestCase("RHero21","Fabianus","hero-rhero10")]
        [TestCase("RHero22","Nigellus","hero-rhero09")]
        [TestCase("RHero23","Rutilianus","hero-rhero11")]
        [TestCase("RHero24","Victor","hero-rhero6")]
        public void NativeHeroIdentity(string source,string name,string portrait)
        {
            Assert.That(LocalClassicHudPack.HeroDisplayName(source),Is.EqualTo(name));
            Assert.That(LocalClassicHudPack.HeroPortraitKey(Civilization.Gaul,1,source),Is.EqualTo(portrait));
            Assert.That(LocalClassicHudPack.HeroPortraitKey(Civilization.Roman,2,source),Is.EqualTo(portrait));
        }

        /// <summary>Generated heroes keep generic names; old packs use the national portrait.</summary>
        [Test]
        public void NativeHeroPortraitFallback()
        {
            Assert.That(LocalClassicHudPack.HeroDisplayName(null),Is.Null);
            Assert.That(LocalClassicHudPack.HeroDisplayName("unknown"),Is.Null);
            Assert.That(LocalClassicHudPack.HeroPortraitKey(Civilization.Roman,0,null),Is.EqualTo("hero-rhero6"));
            using var pack = new LocalClassicHudPack();
            Assert.That(pack.UnitPortraitKey(ClassicUnitClass.Hero,Civilization.Roman,0,"RHero6"),Is.EqualTo("rome-hero"));
            Assert.That(pack.UnitPortraitKey(ClassicUnitClass.Peasant,Civilization.Gaul,0,"GWVillager"),Is.EqualTo("gwvillager"));
        }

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

        /// <summary>Source inventory cards and stat rows share one layout at every supported aspect ratio.</summary>
        [TestCase(640,480)]
        [TestCase(1024,768)]
        [TestCase(1920,1080)]
        [TestCase(2560,1440)]
        [TestCase(3440,1440)]
        [TestCase(3840,2160)]
        [TestCase(2560,1080)]
        public void NativeHeroPanelFitsWithoutMinimapOrControlOverlap(int width,int height)
        {
            foreach (bool roman in new[] { false,true })
            {
                var layout = new ClassicBattleLayout(width,height,true,roman);
                for (int i=0;i<ClassicItems.Slots;i++)
                {
                    Rect slot = layout.NativeInventorySlot(i);
                    Assert.That(layout.Top.Contains(slot.center),Is.True);
                    Assert.That(slot.yMax,Is.LessThanOrEqualTo(layout.Top.yMax));
                    Assert.That(slot.xMax,Is.LessThan(layout.Minimap.xMin));
                    Assert.That(layout.SelectionValueRow(i,true).xMax,Is.LessThan(layout.NativeInventorySlot(0).xMin));
                    Assert.That(layout.SelectionValueRow(i,true).yMax,Is.LessThanOrEqualTo(layout.Top.yMax));
                    if (i>0) Assert.That(slot.xMin,Is.GreaterThan(layout.NativeInventorySlot(i-1).xMax));
                }
                Assert.That(layout.ArmyHealth.yMin,Is.GreaterThan(layout.SelectionHealth.yMax));
                Assert.That(layout.ArmyHealth.yMax,Is.LessThan(layout.Top.yMax));
                Assert.That(layout.HeroStatus.yMax,Is.LessThan(layout.Top.yMax+46*layout.Scale));
            }
        }

        /// <summary>Retain the source inventory origin, card dimensions and separate army bar at 1024x768.</summary>
        [Test]
        public void NativeHeroReferenceCoordinates()
        {
            var layout = new ClassicBattleLayout(1024,768,true);
            Assert.That(layout.NativeInventorySlot(0),Is.EqualTo(new Rect(504,2,70,76)));
            Assert.That(layout.NativeInventorySlot(3),Is.EqualTo(new Rect(732,2,70,76)));
            Assert.That(layout.ArmyHealth,Is.EqualTo(new Rect(137,62,124,4)));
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

        /// <summary>Clip a rotated footprint at all four edges instead of drawing its bounding rectangle.</summary>
        [Test]
        public void MinimapFootprintClipsToOctagon()
        {
            var points = new Vector2[8];
            points[0] = new Vector2(.5f, -.25f); points[1] = new Vector2(1.25f, .5f);
            points[2] = new Vector2(.5f, 1.25f); points[3] = new Vector2(-.25f, .5f);
            int count = ClassicBattleLayout.ClipUnitSquare(points, new Vector2[8], 4);
            Assert.That(count, Is.EqualTo(8));
            float twiceArea = 0;
            for (int i = 0; i < count; i++)
            {
                Vector2 a = points[i], b = points[(i+1)%count];
                Assert.That(a.x, Is.InRange(0f, 1f)); Assert.That(a.y, Is.InRange(0f, 1f));
                twiceArea += a.x*b.y - b.x*a.y;
            }
            Assert.That(Mathf.Abs(twiceArea)*.5f, Is.EqualTo(.875f).Within(.0001f));
        }

        /// <summary>Preserve an inside polygon, reject an outside polygon and cover the whole map when enclosed.</summary>
        [TestCase(.25f, .75f, 4, .25f)]
        [TestCase(2f, 3f, 0, 0f)]
        [TestCase(-1f, 2f, 4, 1f)]
        public void MinimapFootprintHandlesRectangles(float min, float max, int expectedCount, float expectedArea)
        {
            var points = new Vector2[8];
            points[0] = new Vector2(min, min); points[1] = new Vector2(max, min);
            points[2] = new Vector2(max, max); points[3] = new Vector2(min, max);
            int count = ClassicBattleLayout.ClipUnitSquare(points, new Vector2[8], 4);
            Assert.That(count, Is.EqualTo(expectedCount));
            float twiceArea = 0;
            for (int i = 0; i < count; i++)
                twiceArea += points[i].x*points[(i+1)%count].y - points[(i+1)%count].x*points[i].y;
            Assert.That(Mathf.Abs(twiceArea)*.5f, Is.EqualTo(expectedArea).Within(.0001f));
        }

        /// <summary>Only visible living troops outside a camp may be marked; uprisings stay neutral.</summary>
        [TestCase(10,true,false,FogState.Visible,2,true,2)]
        [TestCase(10,true,true,FogState.Visible,2,true,-1)]
        [TestCase(10,true,false,FogState.Visible,-1,true,-1)]
        [TestCase(10,true,false,FogState.Remembered,2,false,-1)]
        [TestCase(10,true,true,FogState.Unexplored,2,false,-1)]
        [TestCase(10,false,false,FogState.Visible,2,false,-1)]
        [TestCase(0,true,false,FogState.Visible,2,false,-1)]
        public void TeutonMinimapMarkersRespectVisibility(int health,bool outside,bool uprising,FogState fog,
            int campOwner,bool visible,int expectedOwner)
        {
            var troop = new TeutonTroopState { Health=health,Outside=outside,Uprising=uprising };
            Assert.That(ClassicHudMinimap.TryTeutonMarker(troop,campOwner,fog,out int owner),Is.EqualTo(visible));
            Assert.That(owner,Is.EqualTo(expectedOwner));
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

        [TestCase("")]
        [TestCase(",\"hotspot\":[],\"font\":{}")]
        public void OptionalManifestMetadataDoesNotRejectOrdinaryTextures(string optional)
        {
            string sha=new string('a',64);
            string json="{\"schema\":1,\"entries\":["+
                string.Join(",",System.Array.ConvertAll(new[]{"gaul-top","gaul-bottom","rome-top","rome-bottom"},
                    id=>"{\"id\":\""+id+"\",\"width\":16,\"height\":16,\"sha256\":\""+sha+"\""+optional+"}"))+"]}";
            var descriptor=LocalClassicHudPack.ParseDescriptor(json);
            Assert.That(LocalClassicHudPack.ManifestError(descriptor),Is.Null);
            descriptor.entries[2].sha256="invalid";
            Assert.That(LocalClassicHudPack.ManifestError(descriptor),Does.Contain("rome-top"));
        }

        [TestCase(15,15,0)]
        [TestCase(45,45,4)]
        [TestCase(75,45,2)]
        [TestCase(95,15,2)]
        public void ComparisonGridIgnoresEmptyAndOutsideCells(float x,float y,int expected)
        {
            Assert.That(ClassicComparisonInput.GridHit(new Rect(0,0,90,60),new Vector2(x,y),5,3,2),Is.EqualTo(expected));
        }

    }
}
