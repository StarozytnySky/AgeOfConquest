using Aoc.Prototype;
using Aoc.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace Aoc.Tests
{
    /// <summary>Validate presentation-only architecture mapping and descriptor contracts.</summary>
    public sealed class ClassicArchitectureTests
    {
        /// <summary>Resolve founding style independently of current owner.</summary>
        [TestCase(SettlementKind.City, 0, 0)]
        [TestCase(SettlementKind.City, 1, 1)]
        [TestCase(SettlementKind.Fortress, 0, 0)]
        [TestCase(SettlementKind.Fortress, 1, 1)]
        [TestCase(SettlementKind.GallicOutpost, 1, 2)]
        [TestCase(SettlementKind.RomanOutpost, 0, 3)]
        [TestCase(SettlementKind.Village, 0, 4)]
        [TestCase(SettlementKind.Village, 1, 5)]
        public void SiteMapping(SettlementKind kind, int nation, int expected) =>
            Assert.That(LocalClassicArchitecturePack.SiteIndex(kind, nation), Is.EqualTo(expected));

        /// <summary>Both positive and negative crop offsets contribute to conservative world-space reach.</summary>
        [TestCase(-30,-40,60,80,10f,5f)]
        [TestCase(30,40,30,40,20f,5f)]
        [TestCase(-60,-80,10,10,25f,4f)]
        public void CropRadiusIncludesOffset(int left, int top, int width, int height, float scale, float expected)
        {
            var entry = new LocalClassicArchitecturePack.Entry { left=left, top=top, width=width, height=height };
            Assert.That(entry.CropRadius(scale), Is.EqualTo(expected).Within(.0001f));
        }

        /// <summary>Build a valid synthetic descriptor with separated entries.</summary>
        private static LocalClassicArchitecturePack.Descriptor Descriptor()
        {
            var value = new LocalClassicArchitecturePack.Descriptor
            {
                schema = 1, season = "AS", width = 2048, height = 512,
                sha256 = new string('a',64), pixelsPerWorldUnit = 44,
                entries = new LocalClassicArchitecturePack.Entry[12]
            };
            for (int i = 0; i < 12; i++)
                value.entries[i] = new LocalClassicArchitecturePack.Entry
                { id = LocalClassicArchitecturePack.Ids[i], x = 2 + i * 40, y = 2,
                    width = 32, height = 48, left = -16, top = -35 };
            return value;
        }

        /// <summary>Reject overlap, wrong identity, invalid scale and wrong season.</summary>
        [Test]
        public void DescriptorChecks()
        {
            var value = Descriptor();
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS"), Is.True);
            Assert.That(LocalClassicArchitecturePack.Valid(value,"W"), Is.False);
            value.entries[1].x = value.entries[0].x;
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS"), Is.False);
            value = Descriptor(); value.entries[0].id = "other";
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS"), Is.False);
            value = Descriptor(); value.pixelsPerWorldUnit = float.NaN;
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS"), Is.False);
        }

        /// <summary>Extended descriptors require the three additional IDs while legacy packs remain valid.</summary>
        [Test]
        public void MapObjectDescriptorChecks()
        {
            var value = Descriptor();
            value.schema = 2;
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS"), Is.False);
            System.Array.Resize(ref value.entries,15);
            for (int i = 12; i < 15; i++)
                value.entries[i] = new LocalClassicArchitecturePack.Entry
                {
                    id = LocalClassicArchitecturePack.EntryId(i), x = 2 + i * 40, y = 2,
                    width = 32, height = 48, left = -16, top = -35
                };
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS"), Is.True);
            value.entries[14].id = "cave-south-west";
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS"), Is.False);
        }

        /// <summary>Only the eleven exact central layer identities and source depth bands are admitted.</summary>
        [TestCase("AS")]
        [TestCase("W")]
        public void CenterLayersValidateSourceGroups(string season)
        {
            var value=Descriptor();
            value.schema=15; value.season=season;
            value.entries=new LocalClassicArchitecturePack.Entry[11];
            int next=0;
            for (int slot=0;slot<4;slot++)
            {
                Assert.That(LocalClassicArchitecturePack.CenterLayerStart(slot),Is.EqualTo(next));
                for (int layer=0;layer<LocalClassicArchitecturePack.CenterLayerCount(slot);layer++)
                {
                    int id=slot==0 ? (layer==4 ? 6 : layer+1) : layer==0 ? 1 : 3;
                    value.entries[next]=new LocalClassicArchitecturePack.Entry
                    {
                        id=LocalClassicArchitecturePack.EntryId(slot)+"-layer-"+id,
                        wallIndex=slot,layerIndex=id,layerZ=slot==0 && layer==4 ? 500 : 1000,
                        x=2+next*40,y=2,width=32,height=48
                    };
                    next++;
                }
            }
            Assert.That(next,Is.EqualTo(11));
            Assert.That(LocalClassicArchitecturePack.ValidCenterLayers(value,season),Is.True);
            value.entries[4].layerZ=1000;
            Assert.That(LocalClassicArchitecturePack.ValidCenterLayers(value,season),Is.False);
            value.entries[4].layerZ=500;
            value.entries[5].x=value.entries[4].x;
            Assert.That(LocalClassicArchitecturePack.ValidCenterLayers(value,season),Is.False);
        }

        /// <summary>Directional packs are optional and cannot replace the gameplay architecture atlas.</summary>
        [Test]
        public void DirectionalPackChecks()
        {
            var value = Descriptor();
            value.schema = 3;
            value.entries = new LocalClassicArchitecturePack.Entry[32];
            for (int i = 0; i < value.entries.Length; i++)
                value.entries[i] = new LocalClassicArchitecturePack.Entry
                {
                    id = LocalClassicArchitecturePack.FortificationEntryId(i),
                    x = 2 + i * 40, y = 2, width = 32, height = 48, left = -16, top = -35
                };
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS",true), Is.True);
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS"), Is.False);
            Assert.That(LocalClassicArchitecturePack.Valid(value,"W",true), Is.False);
            Assert.That(value.entries[0].id, Is.EqualTo("gaul-short-wall-0"));
            Assert.That(value.entries[15].id, Is.EqualTo("gaul-long-wall-7"));
            Assert.That(value.entries[31].id, Is.EqualTo("roman-long-wall-7"));
            value.entries[31].id = value.entries[30].id;
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS",true), Is.False);
        }

        /// <summary>Map the undirected projected prototype wall axis to the appropriate source sample.</summary>
        [TestCase(0,1,0,2)]
        [TestCase(0,0,1,0)]
        [TestCase(0,1,1,1)]
        [TestCase(0,1,-1,3)]
        [TestCase(1,-1,-1,17)]
        public void ShortWallAxisMapping(int nation, int x, int y, int expected)
        {
            Assert.That(ClassicSettlementRenderer.ShortWallIndex(nation,new Vector2(x,y)), Is.EqualTo(expected));
        }

        /// <summary>Long gates select source connection axes rather than the short-wall axis table.</summary>
        [TestCase(0,1,2,8)]
        [TestCase(0,2,1,9)]
        [TestCase(1,2,-1,26)]
        [TestCase(1,-1,2,27)]
        public void NativeGateDirection(int nation,int x,int y,int expected) =>
            Assert.That(ClassicSettlementRenderer.LongGateIndex(nation,new Vector2(x,y)),Is.EqualTo(expected));

        /// <summary>Opening a native gate hides only the source middle/bar layer.</summary>
        [TestCase(false,3,true)]
        [TestCase(true,3,false)]
        [TestCase(true,1,true)]
        [TestCase(true,4,true)]
        [TestCase(true,5,true)]
        public void GatePanelVisibility(bool open,int layer,bool expected) =>
            Assert.That(ClassicSettlementRenderer.GateLayerVisible(open,layer),Is.EqualTo(expected));

        /// <summary>The Gallic middle panel is never discarded or horizontally compressed.</summary>
        [TestCase(0f)]
        [TestCase(.5f)]
        [TestCase(1f)]
        public void GallicGatePanelRetainsSizeAndMovesVertically(float opening)
        {
            var closed=Matrix4x4.TRS(new Vector3(3,4,5),Quaternion.Euler(45,0,0),new Vector3(2,3,1));
            Vector3 up=Quaternion.Euler(45,0,0)*Vector3.up;
            var moved=ClassicSettlementRenderer.GallicGatePanelMatrix(closed,up,opening);
            Assert.That(ClassicSettlementRenderer.GateLayerVisible(true,3,true),Is.True);
            for (int col=0;col<3;col++) Assert.That(moved.GetColumn(col),Is.EqualTo(closed.GetColumn(col)));
            Vector3 delta=(Vector3)(moved.GetColumn(3)-closed.GetColumn(3));
            Assert.That(Vector3.Dot(delta,up),Is.EqualTo(opening*1.5f*up.y).Within(.00001f));
            Assert.That(delta.x,Is.EqualTo(0f).Within(.00001f));
        }

        /// <summary>The opening and closing clocks expose intermediate poses before reaching their endpoints.</summary>
        [TestCase(true,0f,1f)]
        [TestCase(false,1f,0f)]
        public void GatePanelInterpolates(bool open,float start,float end)
        {
            const int tick=100;
            Assert.That(ClassicSettlementRenderer.GatePanelOpening(open,tick,tick),Is.EqualTo(start));
            Assert.That(ClassicSettlementRenderer.GatePanelOpening(open,tick,tick+Match.TicksPerSecond/5),Is.EqualTo(.5f).Within(.0001f));
            Assert.That(ClassicSettlementRenderer.GatePanelOpening(open,tick,tick+Match.TicksPerSecond),Is.EqualTo(end));
        }

        /// <summary>Speed choices are bounded and old profiles with no speed field remain at normal playback.</summary>
        [TestCase(0,true,150)]
        [TestCase(50,false,50)]
        [TestCase(150,true,200)]
        [TestCase(200,true,250)]
        [TestCase(200,false,150)]
        [TestCase(75,false,50)]
        [TestCase(950,true,1000)]
        [TestCase(1000,true,1000)]
        [TestCase(1000,false,950)]
        [TestCase(125,true,200)]
        public void ClassicPlaybackSpeedSteps(int value,bool faster,int expected) =>
            Assert.That(GamePreferences.StepGameSpeed(value,faster),Is.EqualTo(expected));

        /// <summary>Each visible gate action must select the policy it advertises.</summary>
        [TestCase(1, ClassicGateMode.Automatic)]
        [TestCase(2, ClassicGateMode.Open)]
        [TestCase(3, ClassicGateMode.Closed)]
        [TestCase(4, ClassicGateMode.TemporaryOpen)]
        [TestCase(5, ClassicGateMode.TemporaryClosed)]
        public void GateActionMapping(int row, ClassicGateMode expected) =>
            Assert.That(PrototypeView.GatePanelMode(row), Is.EqualTo(expected));

        /// <summary>Every directional slot addresses exactly its own source layers.</summary>
        [Test]
        public void LayeredWallSlotsCoverAtlas()
        {
            int next = 0;
            for (int slot = 0; slot < 32; slot++)
            {
                Assert.That(LocalClassicArchitecturePack.WallLayerStart(slot), Is.EqualTo(next));
                next += LocalClassicArchitecturePack.WallLayerCount(slot);
            }
            Assert.That(next, Is.EqualTo(72));
        }

        /// <summary>Reject mixed layer slots, missing rows, and unsupported source depth bands.</summary>
        [Test]
        public void LayeredWallDescriptorChecks()
        {
            var value = Descriptor();
            value.schema = 4;
            value.entries = new LocalClassicArchitecturePack.Entry[72];
            for (int slot = 0; slot < 32; slot++)
                for (int j = 0; j < LocalClassicArchitecturePack.WallLayerCount(slot); j++)
                {
                    int i = LocalClassicArchitecturePack.WallLayerStart(slot) + j;
                    value.entries[i] = new LocalClassicArchitecturePack.Entry
                    {
                        id = LocalClassicArchitecturePack.FortificationEntryId(slot) + "-layer-" + (j+1),
                        wallIndex = slot, layerIndex = j+1, layerZ = 1000,
                        x = 2 + i%24*40, y = 2 + i/24*60, width = 32, height = 48
                    };
                }
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS",true,true), Is.True);
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS",true), Is.False);
            value.entries[71].wallIndex = 0;
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS",true,true), Is.False);
            value.entries[71].wallIndex = 31;
            value.entries[71].layerZ = 999;
            Assert.That(LocalClassicArchitecturePack.Valid(value,"AS",true,true), Is.False);
        }


        /// <summary>Source service IDs agree with the five logical service kinds and founding nation.</summary>
        [TestCase(ClassicStructureKind.Barracks,0,0)]
        [TestCase(ClassicStructureKind.Tavern,1,7)]
        [TestCase(ClassicStructureKind.Religion,1,9)]
        [TestCase(ClassicStructureKind.Shipyard,1,-1)]
        public void ServiceSlots(ClassicStructureKind kind,int nation,int expected) =>
            Assert.That(LocalClassicArchitecturePack.ServiceSlot(kind,nation), Is.EqualTo(expected));

        /// <summary>Authored service visuals use the source class, including cross-civilization settlements.</summary>
        [TestCase("GBarracks",0)]
        [TestCase("GBlacksmith",1)]
        [TestCase("GTavern",2)]
        [TestCase("GArena1",3)]
        [TestCase("GDruidHouse",4)]
        [TestCase("RBarracks",5)]
        [TestCase("RBlacksmith",6)]
        [TestCase("RTavern",7)]
        [TestCase("RArena",8)]
        [TestCase("RTemple",9)]
        [TestCase("GArena2",10)]
        [TestCase("RTavern2",11)]
        [TestCase("RTownhall",-1)]
        [TestCase(null,-1)]
        public void NativeServiceSlots(string sourceClass,int expected) =>
            Assert.That(LocalClassicArchitecturePack.NativeServiceSlot(sourceClass),Is.EqualTo(expected));

        /// <summary>Fallback fortifications retain the source civilization without a directional atlas.</summary>
        [TestCase("GWalls0",0)]
        [TestCase("GGate7",0)]
        [TestCase("GTower01",0)]
        [TestCase("GTower02",0)]
        [TestCase("RWalls2",1)]
        [TestCase("RWallL07",1)]
        [TestCase("RTower01",1)]
        [TestCase("RTower02",1)]
        [TestCase("RTownhall",-1)]
        [TestCase(null,-1)]
        public void NativeFortificationStyles(string sourceClass,int expected) =>
            Assert.That(LocalClassicArchitecturePack.NativeFortificationNation(sourceClass),Is.EqualTo(expected));

        /// <summary>Independent layers cover both nations and two alternate native variants without overlap.</summary>
        [Test]
        public void ServiceLayersCoverAtlas()
        {
            int next = 0;
            for (int slot = 0; slot < 12; slot++)
            {
                Assert.That(LocalClassicArchitecturePack.ServiceLayerStart(slot),Is.EqualTo(next));
                next += LocalClassicArchitecturePack.ServiceLayerCount(slot);
                Assert.That(LocalClassicArchitecturePack.ServiceShadowSlot(slot),Is.EqualTo(slot-1));
            }
            Assert.That(next,Is.EqualTo(32));
            Assert.That(LocalClassicArchitecturePack.ServiceLayerStart(12),Is.EqualTo(-1));
        }

        /// <summary>Build bounded independent service entries for descriptor regression checks.</summary>
        private static LocalClassicArchitecturePack.Descriptor ServiceDescriptor(bool shadows)
        {
            var value = Descriptor();
            value.schema = shadows ? 6 : 5;
            value.entries = new LocalClassicArchitecturePack.Entry[shadows ? 11 : 32];
            for (int slot = shadows ? 1 : 0; slot < 12; slot++)
                for (int j = 0; j < (shadows ? 1 : LocalClassicArchitecturePack.ServiceLayerCount(slot)); j++)
                {
                    int i = shadows ? slot-1 : LocalClassicArchitecturePack.ServiceLayerStart(slot)+j;
                    string id = LocalClassicArchitecturePack.ServiceEntryId(slot);
                    value.entries[i] = new LocalClassicArchitecturePack.Entry {
                        id = shadows ? id : id + "-layer-" + (j+1), wallIndex = slot,
                        layerIndex = j+1, layerZ = shadows ? 0 : 1000,
                        x = 2+i%24*40, y = 2+i/24*60, width = 32, height = 48
                    };
                }
            return value;
        }

        /// <summary>Reject mixed variant identities, missing silhouettes and invalid source depths.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void ServiceDescriptorValidation(bool shadows)
        {
            var value = ServiceDescriptor(shadows);
            Assert.That(LocalClassicArchitecturePack.ValidServices(value,"AS",shadows),Is.True);
            Assert.That(LocalClassicArchitecturePack.ValidServices(value,"W",shadows),Is.False);
            value.entries[1].wallIndex = 99;
            Assert.That(LocalClassicArchitecturePack.ValidServices(value,"AS",shadows),Is.False);
            value = ServiceDescriptor(shadows);
            value.entries[1].x = value.entries[0].x;
            value.entries[1].y = value.entries[0].y;
            Assert.That(LocalClassicArchitecturePack.ValidServices(value,"AS",shadows),Is.False);
            value = ServiceDescriptor(shadows);
            if (!shadows)
            {
                value.entries[0].layerZ = 500;
                Assert.That(LocalClassicArchitecturePack.ValidServices(value,"AS",false),Is.True);
                value.entries[0].layerZ = 501;
                Assert.That(LocalClassicArchitecturePack.ValidServices(value,"AS",false),Is.False);
            }
            else
            {
                value.entries[0].wallIndex = 0;
                Assert.That(LocalClassicArchitecturePack.ValidServices(value,"AS",true),Is.False);
            }
        }

        /// <summary>Reject duplicate and overlapping authored decoration atlas entries.</summary>
        [Test]
        public void NativeDecorDescriptorValidation()
        {
            var value=Descriptor();
            value.schema=7; value.season="spring"; value.pixelsPerWorldUnit=44;
            value.entries=new[] {
                new LocalClassicArchitecturePack.Entry { id="decor-002",x=2,y=2,width=32,height=48 },
                new LocalClassicArchitecturePack.Entry { id="statue1",x=38,y=2,width=32,height=48 }
            };
            Assert.That(LocalClassicArchitecturePack.ValidNativeDecor(value,"spring",false),Is.True);
            Assert.That(LocalClassicArchitecturePack.ValidNativeDecor(value,"winter",false),Is.False);
            value.entries[1].id="decor-002";
            Assert.That(LocalClassicArchitecturePack.ValidNativeDecor(value,"spring",false),Is.False);
            value.entries[1].id="statue1"; value.entries[1].x=2;
            Assert.That(LocalClassicArchitecturePack.ValidNativeDecor(value,"spring",false),Is.False);
        }

        [TestCase(false,false,false,false)]
        [TestCase(true,false,false,true)]
        [TestCase(false,true,false,true)]
        [TestCase(false,false,true,true)]
        public void StructureLabelVisibility(bool diagnostics,bool selected,bool hovered,bool visible) =>
            Assert.That(PrototypeView.ShouldDrawStructureLabel(diagnostics,selected,hovered),Is.EqualTo(visible));


        /// <summary>Validate the independent body, reflection and shadow slots in source order.</summary>
        [TestCase(0,"boat_wreck-body-00")]
        [TestCase(5,"boat_wreck-reflection-00")]
        [TestCase(14,"boat_wreck-shadow-04")]
        [TestCase(15,"ship_wreck-body-00")]
        [TestCase(29,"ship_wreck-shadow-04")]
        [TestCase(30,"ship_wreck2-body-00")]
        [TestCase(44,"ship_wreck2-shadow-04")]
        [TestCase(45,null)]
        [TestCase(-1,null)]
        public void WreckAtlasSlots(int slot,string expected) =>
            Assert.That(LocalClassicArchitecturePack.WreckEntryId(slot),Is.EqualTo(expected));

        /// <summary>Require the complete wreck descriptor, nonoverlapping crops and exact seasonal identity.</summary>
        [Test]
        public void WreckDescriptorValidation()
        {
            var value=Descriptor();
            value.schema=12; value.season="spring";
            value.entries=new LocalClassicArchitecturePack.Entry[45];
            for (int i=0;i<45;i++)
                value.entries[i]=new LocalClassicArchitecturePack.Entry {
                    id=LocalClassicArchitecturePack.WreckEntryId(i),
                    x=2+i%20*40,y=2+i/20*60,width=32,height=48
                };
            Assert.That(LocalClassicArchitecturePack.ValidNativeDecor(value,"spring",false,wreck:true),Is.True);
            Assert.That(LocalClassicArchitecturePack.ValidNativeDecor(value,"winter",false,wreck:true),Is.False);
            Assert.That(LocalClassicArchitecturePack.ValidNativeDecor(value,"spring",false),Is.False);
            Assert.That(LocalClassicArchitecturePack.ValidNativeDecor(value,"spring",true,wreck:true),Is.False);
            value.entries[5].id=value.entries[0].id;
            Assert.That(LocalClassicArchitecturePack.ValidNativeDecor(value,"spring",false,wreck:true),Is.False);
        }

        /// <summary>Keep all three wreck layers on one clock and freeze remembered objects.</summary>
        [TestCase(0,false,0)]
        [TestCase(1,false,1)]
        [TestCase(4,false,4)]
        [TestCase(5,false,0)]
        [TestCase(4,true,0)]
        public void WreckLayerClock(int frame,bool frozen,int expected)
        {
            int tick=frame*Match.TicksPerSecond/5;
            for (int layer=0;layer<3;layer++)
                Assert.That(ClassicSettlementRenderer.MotionFrame(15+layer*5,5,tick,frozen),
                    Is.EqualTo(15+layer*5+expected));
        }

        /// <summary>Validate a complete seasonal vegetation set and reject partial row groups.</summary>
        [Test]
        public void VegetationDescriptorValidation()
        {
            var value=Descriptor();
            value.schema=14; value.season="winter"; value.height=512;
            value.entries=new LocalClassicArchitecturePack.Entry[36];
            for (int i=0;i<36;i++)
                value.entries[i]=new LocalClassicArchitecturePack.Entry {
                    id="decor-"+(i/6).ToString("D3",System.Globalization.CultureInfo.InvariantCulture)+
                        "-vegetation-"+(i%6).ToString("D2",System.Globalization.CultureInfo.InvariantCulture),
                    x=2+i%20*40,y=2+i/20*60,width=32,height=48
                };
            Assert.That(LocalClassicArchitecturePack.ValidNativeDecor(value,"winter",false,vegetation:true),Is.True);
            Assert.That(LocalClassicArchitecturePack.ValidNativeDecor(value,"spring",false,vegetation:true),Is.False);
            Assert.That(LocalClassicArchitecturePack.ValidNativeDecor(value,"winter",false,motion:true,vegetation:true),Is.False);
            value.entries[3].id="decor-000-vegetation-04";
            Assert.That(LocalClassicArchitecturePack.ValidNativeDecor(value,"winter",false,vegetation:true),Is.False);
        }

        /// <summary>Changing an object's animation atlas must not change its exploration policy.</summary>
        [TestCase(FogState.Unexplored,false,false)]
        [TestCase(FogState.Unexplored,true,false)]
        [TestCase(FogState.Remembered,false,true)]
        [TestCase(FogState.Remembered,true,false)]
        [TestCase(FogState.Visible,false,true)]
        [TestCase(FogState.Visible,true,true)]
        public void DecorationExplorationPolicy(FogState fog,bool visibleOnly,bool expected) =>
            Assert.That(ClassicSettlementRenderer.DecorationVisible(fog,visibleOnly),Is.EqualTo(expected));

        /// <summary>Exercise the provisional ping-pong clock at 20Hz, including its idle padding.</summary>
        [TestCase(0,0)]
        [TestCase(7,1)]
        [TestCase(13,2)]
        [TestCase(16,3)]
        [TestCase(24,4)]
        [TestCase(34,5)]
        [TestCase(38,4)]
        [TestCase(41,3)]
        [TestCase(45,2)]
        [TestCase(55,1)]
        [TestCase(61,0)]
        [TestCase(70,0)]
        public void VegetationPreviewClock(int tick,int row)
        {
            Assert.That(ClassicSettlementRenderer.VegetationPreviewRow(tick,new Position(0,0),false),Is.EqualTo(row));
            Assert.That(ClassicSettlementRenderer.VegetationPreviewRow(tick,new Position(1,1),true),Is.Zero);
        }

        /// <summary>Depth offsets do not move the image in the projected plane.</summary>
        [Test]
        public void LayerSortPreservesScreenCrop()
        {
            var go = new GameObject("Layer sort test");
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.orthographic = true;
                camera.transform.rotation = Quaternion.Euler(45,45,0);
                var e = Descriptor().entries[0];
                e.sortY = 44;
                Vector3 origin = new Vector3(3,2,4);
                Vector3 a = e.Matrix(origin,camera,44).MultiplyPoint3x4(Vector3.zero);
                Vector3 b = e.Matrix(origin,camera,44,true).MultiplyPoint3x4(Vector3.zero);
                Assert.That(Vector3.Dot(b-a,camera.transform.right), Is.EqualTo(0f).Within(.0001f));
                Assert.That(Vector3.Dot(b-a,camera.transform.up), Is.EqualTo(0f).Within(.0001f));
                Assert.That(Vector3.Dot(b-a,camera.transform.forward), Is.EqualTo(-1f).Within(.0001f));
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Map the source top-left to its screen-plane offset regardless of depth lift.</summary>
        [Test]
        public void XmlOriginPreserved()
        {
            var go = new GameObject("Architecture projection");
            try
            {
                var camera = go.AddComponent<Camera>();
                camera.orthographic = true;
                camera.transform.rotation = Quaternion.Euler(45,45,0);
                var e = Descriptor().entries[0];
                var origin = new Vector3(3,2,4);
                Matrix4x4 m = e.Matrix(origin,camera,44);
                Vector3 topLeft = m.MultiplyPoint3x4(new Vector3(-.5f,.875f,0));
                Assert.That(Vector3.Dot(topLeft-origin,camera.transform.right), Is.EqualTo(e.left/44f).Within(.0001f));
                Assert.That(Vector3.Dot(topLeft-origin,camera.transform.up), Is.EqualTo(-e.top/44f).Within(.0001f));
                Vector3 bottom = m.MultiplyPoint3x4(new Vector3(-.5f,-.125f,0));
                Assert.That(Vector3.Dot(bottom-origin,camera.transform.up),
                    Is.EqualTo(-(e.top+e.height)/44f).Within(.0001f));
                Assert.That(Vector3.Dot(topLeft-bottom,camera.transform.forward),Is.EqualTo(0f).Within(.0001f));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
