using System;
using System.Collections.Generic;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    /// <summary>Validate map topology, reproducibility, navigation and playable starting sites.</summary>
    public sealed class ClassicMapTests
    {
        /// <summary>Build an exact little-endian DIRG fixture.</summary>
        private static byte[] GridBytes(int step, int bits, int width, int height, params byte[] payload)
        {
            using var stream = new System.IO.MemoryStream();
            using var writer = new System.IO.BinaryWriter(stream);
            writer.Write(new byte[] { 68, 73, 82, 71 });
            writer.Write(step); writer.Write(bits); writer.Write(width); writer.Write(height);
            writer.Write(payload);
            return stream.ToArray();
        }

        /// <summary>Native terrain samples preserve row order and nibble order.</summary>
        [Test]
        public void NativeTerrainSamples()
        {
            byte[] raw = GridBytes(64, 4, 128, 128, 0x21, 0x43);
            var grid = NativeMapGrid.Decode(NativeGridLayer.Terrain, raw, 128, 128);
            raw[20] = 0;
            Assert.That(grid.Sample(0,0), Is.EqualTo(1));
            Assert.That(grid.Sample(1,0), Is.EqualTo(2));
            Assert.That(grid.SampleAt(0,64), Is.EqualTo(3));
            Assert.That(grid.SampleAt(127,127), Is.EqualTo(4));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.SampleAt(128,0));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.Sample(-1,0));
        }

        /// <summary>Pass bits are raw unsigned values, with padding excluded.</summary>
        [Test]
        public void NativePassBits()
        {
            var grid = NativeMapGrid.Decode(NativeGridLayer.Pass, GridBytes(16,1,48,16,0xfd),48,16);
            Assert.That(grid.Sample(0,0), Is.EqualTo(1));
            Assert.That(grid.Sample(1,0), Is.Zero);
            Assert.That(grid.Sample(2,0), Is.EqualTo(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => grid.Sample(3,0));
        }

        /// <summary>Native height and decoration values are not interpreted as signed data.</summary>
        [Test]
        public void NativeByteAndWordSamples()
        {
            var heights = NativeMapGrid.Decode(NativeGridLayer.Height, GridBytes(32,8,64,32,0x80,0xff),64,32);
            Assert.That(heights.Sample(0,0), Is.EqualTo(128));
            Assert.That(heights.Sample(1,0), Is.EqualTo(255));
            var decor = NativeMapGrid.Decode(NativeGridLayer.Decoration, GridBytes(64,16,128,64,0x34,0x12,0xff,0xff),128,64);
            Assert.That(decor.Sample(0,0), Is.EqualTo(4660));
            Assert.That(decor.Sample(1,0), Is.EqualTo(65535));
        }

        /// <summary>Wrong dimensions, bit width, magic and payload lengths are rejected.</summary>
        [Test]
        public void NativeGridRejectsMalformedData()
        {
            Assert.Throws<ArgumentException>(() => NativeMapGrid.Decode(NativeGridLayer.Terrain, GridBytes(64,4,128,128,0x21),128,128));
            Assert.Throws<ArgumentException>(() => NativeMapGrid.Decode(NativeGridLayer.Terrain, GridBytes(64,8,128,128,0,0,0,0),128,128));
            Assert.Throws<ArgumentException>(() => NativeMapGrid.Decode(NativeGridLayer.Terrain, GridBytes(64,4,128,128,0x21,0x43),64,128));
            byte[] invalid = GridBytes(64,4,128,128,0x21,0x43);
            invalid[0] = 0;
            Assert.Throws<ArgumentException>(() => NativeMapGrid.Decode(NativeGridLayer.Terrain, invalid,128,128));
        }

        /// <summary>All six source grids and the object identity index are required; owner 16 is not remapped.</summary>
        [Test]
        public void NativeWorldSourcePreservesOriginalIdentity()
        {
            var files = new Dictionary<string, byte[]>
            {
                ["Terrain.decor.grid"] = GridBytes(64,16,64,64,0x34,0x12),
                ["Terrain.height.grid"] = GridBytes(32,8,64,64,1,2,3,4),
                ["Terrain.light.grid"] = GridBytes(32,8,64,64,16,16,16,16),
                ["Terrain.pass.grid"] = GridBytes(16,1,64,64,0x01,0x80),
                ["Terrain.terrain.grid"] = GridBytes(64,4,64,64,0x0d),
                ["Terrain.trans.grid"] = GridBytes(64,4,64,64,0x00),
                ["map.obj.xml"] = System.Text.Encoding.UTF8.GetBytes(
                    "<mapobject><scriptobj class=\"Crow\" num=\"7\" x=\"10\" y=\"20\" player=\"16\"/>" +
                    "<settlement id=\"8\"><scriptobj class=\"GGate0\" num=\"9\" x=\"40\" y=\"50\"/></settlement></mapobject>")
            };
            var source = NativeWorldSource.Load(64,64,n => files[n],2,1);
            Assert.That(source.CopyObjectXml(), Is.EqualTo(files["map.obj.xml"]));
            byte[] copy = source.CopyObjectXml();
            copy[0] = 0;
            Assert.That(source.CopyObjectXml(), Is.EqualTo(files["map.obj.xml"]));
            Assert.That(source.Objects[0].Owner, Is.EqualTo(16));
            Assert.That(source.Objects[1].SettlementId, Is.EqualTo(8));
            Assert.That(source.Objects[1].Owner, Is.Null);
            Assert.That(source.Objects[1].X, Is.EqualTo(40));
            Assert.That(source.Grid(NativeGridLayer.Terrain).Sample(0,0), Is.EqualTo(13));
            Assert.Throws<System.IO.InvalidDataException>(() => NativeWorldSource.Load(64,64,n => files[n],1,1));
            files.Remove("Terrain.pass.grid");
            Assert.Throws<KeyNotFoundException>(() => NativeWorldSource.Load(64,64,n => files[n],2,1));
        }

        /// <summary>Create an aligned source-world fixture with known asymmetrical wall joints and authored economy.</summary>
        private static Dictionary<string, byte[]> NativeAssemblyFiles()
        {
            const int size = 8192;
            var files = new Dictionary<string, byte[]>();
            foreach (var layer in new[] { (NativeGridLayer.Decoration,64,16), (NativeGridLayer.Height,32,8),
                (NativeGridLayer.Light,32,8), (NativeGridLayer.Pass,16,1), (NativeGridLayer.Terrain,64,4),
                (NativeGridLayer.Transition,64,4) })
                files[NativeMapGrid.FileName(layer.Item1)] = GridBytes(layer.Item2, layer.Item3, size, size,
                    new byte[size / layer.Item2 * (size / layer.Item2) * layer.Item3 / 8]);
            files["Terrain.pass.grid"][20] = 1;
            files["Terrain.terrain.grid"][21] = 0x0d;
            files["Terrain.height.grid"][20] = 23;
            files["map.obj.xml"] = System.Text.Encoding.UTF8.GetBytes(
                "<mapobject><settlement id=\"8\" player=\"16\" classoffirstbuilding=\"RTownhall\" population=\"40\" gold=\"2500\" food=\"200\" maxpopulation=\"100\">" +
                "<scriptobj class=\"RTownhall\" num=\"20\" x=\"3000\" y=\"3000\"/>" +
                "<scriptobj class=\"Rwalls2\" num=\"21\" x=\"1000\" y=\"1000\" dir.x=\"-2\" dir.y=\"3\" healthperc=\"75\"/>" +
                "<scriptobj class=\"RTower01\" num=\"22\" x=\"1110\" y=\"999\"/>" +
                "<scriptobj class=\"RTower02\" num=\"23\" x=\"890\" y=\"999\"/>" +
                "<scriptobj class=\"RTower02\" num=\"24\" x=\"890\" y=\"999\"/>" +
                "</settlement><scriptobj class=\"UnknownSourceClass\" num=\"29\" x=\"8192\" y=\"8192\"/></mapobject>");
            return files;
        }

        /// <summary>Native projection, object identity, economy, variants and raw coordinates survive assembly.</summary>
        [Test]
        public void NativeAssemblyPreservesAuthoredObjectsAndEconomy()
        {
            var files = NativeAssemblyFiles();
            var source = NativeWorldSource.Load(8192,8192,n => files[n],6,1);
            var assembly = new NativeWorldAssembly(source);
            Assert.That(assembly.World.HalfWidth, Is.EqualTo(64000));
            Assert.That(assembly.Project(0,0), Is.EqualTo(new Position(-64000,64000)));
            Assert.That(assembly.Project(4096,4096), Is.EqualTo(new Position(0,0)));
            Assert.That(assembly.Project(8192,8192), Is.EqualTo(new Position(64000,-64000)));
            Assert.That(assembly.Objects.Count, Is.EqualTo(6));
            Assert.That(assembly.UnknownObjectCount, Is.EqualTo(1));
            Assert.That(assembly.AnchorId(8), Is.EqualTo(20));
            Assert.That(assembly.CopyMembers(8), Is.EqualTo(new[] {20,21,22,23,24}));
            Assert.That(source.Settlements[0].Owner, Is.EqualTo(16));
            Assert.That(source.Settlements[0].Gold, Is.EqualTo(2500));
            Assert.That(source.Settlements[0].Population, Is.EqualTo(40));
            Assert.That(source.Settlements[0].MaxPopulation, Is.EqualTo(100));
            Assert.That(assembly.TryGetObject(21, out var wall), Is.True);
            Assert.That(wall.Source.ClassName, Is.EqualTo("Rwalls2"));
            Assert.That(wall.StructureKind, Is.EqualTo(ClassicStructureKind.Wall));
            Assert.That(wall.Source.DirectionX, Is.EqualTo(-2));
            Assert.That(wall.Source.HealthPercent, Is.EqualTo(75));
            Assert.That(wall.Source.Attributes["healthperc"], Is.EqualTo("75"));
            Assert.That(source.Settlements[0].Attributes["maxpopulation"], Is.EqualTo("100"));
        }

        /// <summary>Only unique exact tower joins are resolved; no arbitrary snap or deduplication.</summary>
        [Test]
        public void NativeAssemblyPreservesAmbiguousJoints()
        {
            var files = NativeAssemblyFiles();
            var assembly = new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n => files[n],6,1));
            Assert.That(assembly.WallJoints.Count, Is.EqualTo(2));
            Assert.That(assembly.ExactJointCount, Is.EqualTo(1));
            Assert.That(assembly.WallJoints[0].NativePoint, Is.EqualTo(new Position(1110,999)));
            Assert.That(assembly.WallJoints[0].TowerId, Is.EqualTo(22));
            Assert.That(assembly.WallJoints[1].ExactCandidates, Is.EqualTo(2));
            Assert.That(assembly.WallJoints[1].TowerId, Is.Null);
        }

        /// <summary>Fine authored navigation retains individual source bits rather than blocking a whole coarse cell.</summary>
        [Test]
        public void NativeFineNavigationPreservesIndividualSamples()
        {
            var files = NativeAssemblyFiles();
            var assembly = new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n => files[n],6,1));
            var grid = assembly.CreateFineNavigation();
            Assert.That(grid.CellSizeMillimeters, Is.EqualTo(250));
            Assert.That(grid.WidthCells, Is.EqualTo(512));
            Assert.That(grid.IsBlocked(0,511), Is.True);
            Assert.That(grid.IsBlocked(1,511), Is.False);
            Assert.That(grid.IsBlocked(8,511), Is.True);
            Assert.That(grid.GetCellCenter(1,511), Is.EqualTo(new Position(-63625,63875)));
        }

        /// <summary>Shallow water is eligible for infantry only where the original pass mask permits it.</summary>
        [Test]
        public void NativeShallowsRespectIndividualPassBits()
        {
            var files = NativeAssemblyFiles();
            files["Terrain.terrain.grid"][20] = 0xc0;
            files["Terrain.pass.grid"][20] |= 0x10;
            var assembly = new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n => files[n],6,1));
            var grid = assembly.CreateFineNavigation();
            Assert.That(grid.IsBlocked(4,511), Is.True);
            Assert.That(grid.IsBlocked(5,511), Is.False);
            Assert.That(grid.IsBlocked(8,511), Is.True);
        }

        /// <summary>The authored path initializes only explicit sites and structures with original inventory values.</summary>
        [Test]
        public void AuthoredMatchDoesNotGenerateStarterObjects()
        {
            var files = NativeAssemblyFiles();
            files["map.obj.xml"] = System.Text.Encoding.UTF8.GetBytes(
                "<mapobject><settlement id=\"8\" player=\"1\" classoffirstbuilding=\"RTownhall\" population=\"40\" gold=\"2500\" food=\"200\">" +
                "<scriptobj class=\"RTownhall\" num=\"20\" x=\"3000\" y=\"3000\"/>" +
                "<scriptobj class=\"RWallL02\" num=\"21\" x=\"1000\" y=\"1000\"/>" +
                "</settlement><settlement id=\"10\" player=\"2\" classoffirstbuilding=\"GTownhall\" population=\"65\" gold=\"3100\" food=\"350\">" +
                "<scriptobj class=\"GTownhall\" num=\"22\" x=\"6000\" y=\"6000\"/>" +
                "</settlement><scriptobj class=\"UnknownSourceClass\" num=\"29\" x=\"8192\" y=\"8192\"/></mapobject>");
            var assembly = new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n => files[n],4,2));
            var options = new ClassicMatchOptions(new[] { Civilization.Roman, Civilization.Gaul });
            using var match = Match.CreateAuthored(new NativeMatchPlan(assembly,options,new[] {1,2}));
            Assert.That(match.SettlementCount, Is.EqualTo(2));
            Assert.That(match.UnitCount, Is.Zero);
            Assert.That(match.StructureCount, Is.EqualTo(3));
            Assert.That(match.NativeBoundObjectCount, Is.EqualTo(3));
            Assert.That(match.NativeUnboundObjectCount, Is.EqualTo(1));
            Assert.That(match.NativeUnboundClasses()["Unknown/UnknownSourceClass"],Is.EqualTo(1));
            Assert.That(match.SettlementEconomyAt(0).Gold, Is.EqualTo(2500));
            Assert.That(match.SettlementEconomyAt(1).Population, Is.EqualTo(65));
            Assert.That(match.TryGetNativeBinding(21,out var gate), Is.True);
            Assert.That(match.StructureAt(gate.RuntimeId).Position, Is.EqualTo(assembly.Project(1000,1000)));
            Assert.That(match.CanSetGateMode(0,gate.RuntimeId), Is.False);
            Assert.That(match.QueueGateMode(0,gate.RuntimeId,ClassicGateMode.Open), Is.False);
            Assert.That(match.TrySetObstacle(1,511,true), Is.False);
            Assert.That(match.HomeSettlement(1), Is.EqualTo(1));
            match.Step();
            Assert.That(match.Tick, Is.EqualTo(1));
        }


        /// <summary>Only the bound authored primary building may supply the site's native visual identity.</summary>
        [Test]
        public void NativeSettlementVisualIdentityRequiresBoundPrimaryCenter()
        {
            var files = NativeAssemblyFiles();
            files["map.obj.xml"] = System.Text.Encoding.UTF8.GetBytes(
                "<mapobject><settlement id='8' player='1' classoffirstbuilding='RTownhall'>" +
                "<scriptobj class='RTownhall' num='20' x='3000' y='3000'/>" +
                "<scriptobj class='RVillage' num='21' x='3200' y='3200'/></settlement>" +
                "<settlement id='10' player='2' classoffirstbuilding='GTownhall'>" +
                "<scriptobj class='GTownhall' num='22' x='6000' y='6000'/></settlement></mapobject>");
            var assembly = new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],3,2));
            using var match = Match.CreateAuthored(new NativeMatchPlan(assembly,
                new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2}));
            Assert.That(match.TryGetNativeSettlementCenter(20,out int site),Is.True);
            Assert.That(site,Is.EqualTo(0));
            Assert.That(match.TryGetNativeBinding(21,out _),Is.True);
            Assert.That(match.TryGetNativeSettlementCenter(21,out site),Is.False);
            Assert.That(site,Is.EqualTo(-1));
            Assert.That(match.TryGetNativeSettlementCenter(22,out site),Is.True);
            Assert.That(site,Is.EqualTo(1));
            Assert.That(match.TryGetNativeSettlementCenter(999,out site),Is.False);
        }

        /// <summary>Source capacity is retained separately from inventory and the generated growth rule.</summary>
        [Test]
        public void AuthoredEconomyUsesSourceGrowthAndStockCaps()
        {
            var files = NativeAssemblyFiles();
            files["map.obj.xml"] = System.Text.Encoding.UTF8.GetBytes(
                "<mapobject><settlement id='8' player='1' classoffirstbuilding='RTownhall' population='40' maxpopulation='40' gold='30' maxgold='35' food='12' maxfood='15'>" +
                "<scriptobj class='RTownhall' num='20' x='3000' y='3000'/></settlement>" +
                "<settlement id='10' player='2' classoffirstbuilding='GTownhall' population='65' maxpopulation='75' gold='31' maxgold='40' food='35' maxfood='40'>" +
                "<scriptobj class='GTownhall' num='22' x='6000' y='6000'/></settlement></mapobject>");
            var assembly = new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],2,2));
            using var match = Match.CreateAuthored(new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2}));
            Assert.That(match.SettlementPopulationGrowthLimit(0),Is.EqualTo(40));
            Assert.That(match.SettlementPopulationGrowthLimit(1),Is.EqualTo(75));
            Assert.That(match.SettlementStockCapacity(0,true),Is.EqualTo(35));
            Assert.That(match.SettlementStockCapacity(0,false),Is.EqualTo(15));
            for (int i=0;i<ClassicEconomy.GrowthTicks;i++) match.Step();
            Assert.That(match.SettlementEconomyAt(0).Population,Is.EqualTo(40));
            Assert.That(match.SettlementEconomyAt(0).Gold,Is.EqualTo(35));
            Assert.That(match.SettlementEconomyAt(1).Population,Is.EqualTo(66));
            Assert.That(match.SettlementEconomyAt(1).Gold,Is.EqualTo(40));
        }

        /// <summary>Invalid authored capacities fail preflight before construction; source metadata is not silently rewritten.</summary>
        [TestCase("39")]
        [TestCase("-1")]
        [TestCase("1000001")]
        public void AuthoredEconomyRejectsInvalidCapacity(string capacity)
        {
            var files=NativeAssemblyFiles();
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(
                "<mapobject><settlement id='8' player='1' classoffirstbuilding='RTownhall' population='40' maxpopulation='"+capacity+"'>" +
                "<scriptobj class='RTownhall' num='20' x='3000' y='3000'/></settlement>" +
                "<settlement id='10' player='2' classoffirstbuilding='GTownhall'><scriptobj class='GTownhall' num='22' x='6000' y='6000'/></settlement></mapobject>");
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],2,2));
            var plan=new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2});
            Assert.Throws<InvalidOperationException>(()=>Match.CreateAuthored(plan));
        }

        /// <summary>Native capture targets a free cell near a blocked settlement rather than clearing the source pass bit.</summary>
        [Test]
        public void AuthoredCaptureUsesFreeApproach()
        {
            var files=NativeAssemblyFiles();
            // Use the interior of a native cell: source Y is inverted in world Z.
            // At a cell boundary the world grid selects the adjacent source row.
            int bit=(6008/16)*512+6008/16;
            files["Terrain.pass.grid"][20+(bit>>3)]|=(byte)(1<<(bit&7));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(
                "<mapobject><settlement id='8' player='1' classoffirstbuilding='RTownhall'><scriptobj class='RTownhall' num='20' x='3000' y='3000'/></settlement>" +
                "<settlement id='10' player='2' classoffirstbuilding='GTownhall'><scriptobj class='GTownhall' num='22' x='6008' y='6008'/></settlement>" +
                "<scriptobj class='RHastatus' num='23' player='1' x='5608' y='6008'/></mapobject>");
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],3,2));
            using var match=Match.CreateAuthored(new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2}));
            Assert.That(match.TryGetNativeBinding(23,out var soldier),Is.True);
            Assert.That(match.NativeNavigation.IsStaticBlocked(6008/16,511-6008/16),Is.True);
            Assert.That(match.NativeNavigation.IsWalkable(assembly.Project(6008,6008)),Is.False);
            Assert.That(match.QueueCapture(0,new[]{soldier.RuntimeId},1),Is.True);
            match.Step();
            Assert.That(match.TryGetUnit(soldier.RuntimeId,out var unit),Is.True);
            Assert.That(match.CaptureTarget(0,soldier.RuntimeId),Is.EqualTo(1));
            Assert.That(match.NativeNavigation.IsWalkable(unit.Destination),Is.True);
            Assert.That(unit.Destination.DistanceSquared(assembly.Project(6008,6008)),Is.LessThanOrEqualTo(3906L*3906));
            Assert.That(match.NativeNavigation.IsWalkable(assembly.Project(6008,6008)),Is.False);
        }

        /// <summary>A disconnected first unit must not reject an entire selection that contains a reachable soldier.</summary>
        [Test]
        public void AuthoredCaptureSkipsDisconnectedSelectionMembers()
        {
            var files=NativeAssemblyFiles();
            int wall=5500/16;
            for (int y=0;y<512;y++)
            {
                int bit=y*512+wall;
                files["Terrain.pass.grid"][20+(bit>>3)]|=(byte)(1<<(bit&7));
            }
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(
                "<mapobject><settlement id='8' player='1' classoffirstbuilding='RTownhall'><scriptobj class='RTownhall' num='20' x='3000' y='3000'/></settlement>" +
                "<settlement id='10' player='2' classoffirstbuilding='GTownhall'><scriptobj class='GTownhall' num='22' x='6000' y='6000'/></settlement>" +
                "<scriptobj class='RHastatus' num='23' player='1' x='5200' y='6000'/>" +
                "<scriptobj class='RHastatus' num='24' player='1' x='5600' y='6000'/></mapobject>");
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,2));
            using var match=Match.CreateAuthored(new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2}));
            Assert.That(match.TryGetNativeBinding(23,out var isolated),Is.True);
            Assert.That(match.TryGetNativeBinding(24,out var reachable),Is.True);
            Assert.That(match.QueueCapture(0,new[]{isolated.RuntimeId},1),Is.False);
            Assert.That(match.QueueCapture(0,new[]{isolated.RuntimeId,reachable.RuntimeId},1),Is.True);
            match.Step();
            Assert.That(match.CaptureTarget(0,isolated.RuntimeId),Is.EqualTo(-1));
            Assert.That(match.CaptureTarget(0,reachable.RuntimeId),Is.EqualTo(1));
            Assert.That(match.NativeNavigation.IsStaticBlocked(wall,0),Is.True);
        }

        /// <summary>Create a two-home fixture with an authored gate and optional occupant.</summary>
        private static NativeMatchPlan ExperimentalGateFixture(bool occupant=false)
        {
            var files = NativeAssemblyFiles();
            int originalBit=62*512+64;
            files["Terrain.pass.grid"][20+(originalBit>>3)] |= (byte)(1<<(originalBit&7));
            string unit = occupant ? "<scriptobj class=\"RVillager\" num=\"23\" player=\"1\" x=\"1000\" y=\"1000\"/>" : "";
            files["map.obj.xml"] = System.Text.Encoding.UTF8.GetBytes(
                "<mapobject><settlement id=\"8\" player=\"1\" classoffirstbuilding=\"RTownhall\">" +
                "<scriptobj class=\"RTownhall\" num=\"20\" x=\"3000\" y=\"3000\"/>" +
                "<scriptobj class=\"RWallL02\" num=\"21\" x=\"1000\" y=\"1000\"/>" +
                "</settlement><settlement id=\"10\" player=\"2\" classoffirstbuilding=\"GTownhall\">" +
                "<scriptobj class=\"GTownhall\" num=\"22\" x=\"6000\" y=\"6000\"/>" +
                "</settlement>" + unit + "</mapobject>");
            var assembly = new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],occupant?4:3,2));
            return new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2});
        }

        /// <summary>Only a complete opt-in plan can close free cells; opening preserves original static occupancy.</summary>
        [Test]
        public void ExperimentalGatePanelsOpenAndCloseWithoutClearingStaticBits()
        {
            var baseline = ExperimentalGateFixture();
            int cell = 449*512+62;
            var input = new[]{cell,cell+1};
            var plan = baseline.WithExperimentalGatePanels(new Dictionary<int,int[]> { {21,input} });
            input[0]=0;
            Assert.That(baseline.ExperimentalGatePanelsEnabled,Is.False);
            using var match = Match.CreateAuthored(plan);
            Assert.That(match.TryGetNativeBinding(21,out var gate),Is.True);
            Assert.That(match.NativeNavigation.IsBlocked(62,449),Is.True);
            Assert.That(match.NativeNavigation.IsStaticBlocked(62,449),Is.False);
            var from=match.NativeNavigation.GetCellCenter(61,449);
            var to=match.NativeNavigation.GetCellCenter(63,449);
            Assert.That(match.NativeNavigation.CanTraverse(from,to),Is.False);
            int revision=match.NativeNavigation.Revision;
            Assert.That(match.QueueGateMode(0,gate.RuntimeId,ClassicGateMode.Open),Is.True);
            match.Step();
            Assert.That(match.StructureAt(gate.RuntimeId).GateOpen,Is.True);
            Assert.That(match.NativeNavigation.IsBlocked(62,449),Is.False);
            Assert.That(match.NativeNavigation.IsBlocked(0,511),Is.True);
            Assert.That(match.NativeNavigation.IsBlocked(64,449),Is.True);
            Assert.That(match.NativeNavigation.CanTraverse(from,to),Is.True);
            Assert.That(match.NativeNavigation.Revision,Is.EqualTo(revision+1));
            Assert.That(match.QueueGateMode(0,gate.RuntimeId,ClassicGateMode.Closed),Is.True);
            match.Step();
            Assert.That(match.StructureAt(gate.RuntimeId).GateOpen,Is.False);
            Assert.That(match.NativeNavigation.IsBlocked(63,449),Is.True);
        }

        /// <summary>Closing a candidate never displaces a source land unit already in its footprint.</summary>
        [Test]
        public void ExperimentalGateDoesNotTrapAnOccupant()
        {
            var plan = ExperimentalGateFixture(true).WithExperimentalGatePanels(
                new Dictionary<int,int[]> { {21,new[]{449*512+62}} });
            using var match = Match.CreateAuthored(plan);
            Assert.That(match.TryGetNativeBinding(23,out _),Is.True);
            Assert.That(match.TryGetNativeBinding(21,out var gate),Is.True);
            Assert.That(match.StructureAt(gate.RuntimeId).GateOpen,Is.True);
            Assert.That(match.QueueGateMode(0,gate.RuntimeId,ClassicGateMode.Closed),Is.True);
            match.Step();
            Assert.That(match.StructureAt(gate.RuntimeId).GateOpen,Is.True);
            Assert.That(match.NativeNavigation.IsBlocked(62,449),Is.False);
        }

        /// <summary>Reject missing, duplicate, remote and originally blocked candidate cells.</summary>
        [Test]
        public void ExperimentalGatePlanFailsClosed()
        {
            var baseline=ExperimentalGateFixture();
            int cell=449*512+62;
            Assert.Throws<ArgumentException>(()=>baseline.WithExperimentalGatePanels(new Dictionary<int,int[]>()));
            Assert.Throws<ArgumentException>(()=>baseline.WithExperimentalGatePanels(new Dictionary<int,int[]> { {21,new[]{cell,cell}} }));
            Assert.Throws<ArgumentException>(()=>baseline.WithExperimentalGatePanels(new Dictionary<int,int[]> { {21,new[]{0}} }));
            Assert.Throws<ArgumentException>(()=>baseline.WithExperimentalGatePanels(new Dictionary<int,int[]> { {21,new[]{449*512+64}} }));
            Assert.Throws<ArgumentException>(()=>baseline.WithExperimentalGatePanels(new Dictionary<int,int[]> { {22,new[]{cell}} }));
        }

        /// <summary>Admit a complete source access pack and select the nearest currently free point.</summary>
        [Test]
        public void ExperimentalBuildingAccessUsesExactSourcePoints()
        {
            var baseline=ExperimentalGateFixture();
            var coords=new[]{3011,3011,3035,3011};
            var input=new Dictionary<int,int[]> { {20,coords},{22,Array.Empty<int>()} };
            var plan=baseline.WithExperimentalAccessPoints(input);
            coords[0]=0;
            Assert.That(baseline.ExperimentalAccessEnabled,Is.False);
            using var match=Match.CreateAuthored(plan);
            Assert.That(match.TryGetNativeBinding(20,out var hall),Is.True);
            Assert.That(match.TryNativeBuildingAccess(hall.RuntimeId,baseline.Assembly.Project(3035,3011),out var access),Is.True);
            Assert.That(access,Is.EqualTo(baseline.Assembly.Project(3035,3011)));
            Assert.That(match.TryGetNativeBinding(22,out var other),Is.True);
            Assert.That(match.TryNativeBuildingAccess(other.RuntimeId,baseline.Assembly.Project(6000,6000),out _),Is.False);
        }

        /// <summary>Reject missing, non-building, remote, duplicated and malformed access records.</summary>
        [Test]
        public void ExperimentalBuildingAccessFailsClosed()
        {
            var baseline=ExperimentalGateFixture();
            Assert.Throws<ArgumentException>(()=>baseline.WithExperimentalAccessPoints(new Dictionary<int,int[]> { {20,new[]{3011,3011}} }));
            Assert.Throws<ArgumentException>(()=>baseline.WithExperimentalAccessPoints(new Dictionary<int,int[]> { {20,new[]{3011}},{22,Array.Empty<int>()} }));
            Assert.Throws<ArgumentException>(()=>baseline.WithExperimentalAccessPoints(new Dictionary<int,int[]> { {20,new[]{3011,3011,3011,3011}},{22,Array.Empty<int>()} }));
            Assert.Throws<ArgumentException>(()=>baseline.WithExperimentalAccessPoints(new Dictionary<int,int[]> { {20,new[]{1000,1000}},{22,Array.Empty<int>()} }));
            Assert.Throws<ArgumentException>(()=>baseline.WithExperimentalAccessPoints(new Dictionary<int,int[]> { {20,Array.Empty<int>()},{22,Array.Empty<int>()},{21,Array.Empty<int>()} }));
        }

        /// <summary>Gate and building access experiments preserve each other's validated data.</summary>
        [Test]
        public void ExperimentalBuildingAccessComposesWithGatePanels()
        {
            var baseline=ExperimentalGateFixture();
            var plan=baseline.WithExperimentalAccessPoints(new Dictionary<int,int[]> { {20,new[]{3011,3011}},{22,Array.Empty<int>()} });
            var combined=plan.WithExperimentalGatePanels(new Dictionary<int,int[]> { {21,new[]{449*512+62}} });
            Assert.That(combined.ExperimentalAccessEnabled,Is.True);
            Assert.That(combined.ExperimentalGatePanelsEnabled,Is.True);
            using var match=Match.CreateAuthored(combined);
            Assert.That(match.TryGetNativeBinding(20,out var hall),Is.True);
            Assert.That(match.TryNativeBuildingAccess(hall.RuntimeId,baseline.Assembly.Project(3011,3011),out _),Is.True);
            Assert.That(match.NativeNavigation.IsBlocked(62,449),Is.True);
        }

        /// <summary>Build a two-home fixture with a barracks and exact source metadata.</summary>
        private static Dictionary<string,byte[]> LocalEliminationFiles()
        {
            var files = NativeAssemblyFiles();
            void Put(string name,string xml) => files[name]=System.Text.Encoding.UTF8.GetBytes(xml);
            Put("map.obj.xml", @"<mapobject>
                <settlement id=""8"" player=""1"" classoffirstbuilding=""RTownhall"" population=""100"" gold=""2500"" food=""200"">
                    <scriptobj class=""RTownhall"" num=""20"" x=""3000"" y=""3000""/>
                    <scriptobj class=""RBarracks"" num=""21"" x=""3200"" y=""3000""/>
                </settlement>
                <settlement id=""10"" player=""2"" classoffirstbuilding=""GTownhall"" population=""100"" gold=""2500"" food=""200"">
                    <scriptobj class=""GTownhall"" num=""22"" x=""6000"" y=""6000""/>
                </settlement>
            </mapobject>");
            Put("game.xml", @"<game><properties adventure=""0"" victory_condition=""1 Elimination"" victory_threshold=""0"" season=""spring"" start_map=""1"" start_player=""0"" single_only=""0"" user_interface=""0""/></game>");
            Put("map.xml", @"<map><size x=""8192"" y=""8192""/></map>");
            for (int i=0;i<16;i++)
            {
                string relations=new string('0',i*8+6)+"35"+new string('0',120-i*8);
                var player=new System.Xml.Linq.XElement("playerdata",
                    new System.Xml.Linq.XAttribute("id",i),
                    new System.Xml.Linq.XAttribute("startx",i==0?3000:6000),
                    new System.Xml.Linq.XAttribute("starty",i==0?3000:6000),
                    new System.Xml.Linq.XAttribute("control",i<2?"Both":"Computer"),
                    new System.Xml.Linq.XAttribute("race",i==0?"Roman":"Gaul"),
                    new System.Xml.Linq.XAttribute("AI",""),
                    new System.Xml.Linq.XAttribute("allied","0"),
                    new System.Xml.Linq.XAttribute("bonus","-1"),
                    new System.Xml.Linq.XAttribute("difficulty","3"),
                    new System.Xml.Linq.XAttribute("relations",relations));
                Put("player"+i+".xml",player.ToString());
            }
            return files;
        }


        /// <summary>Compatibility admits ordinary local scenario policies without relaxing the strict review.</summary>
        [Test]
        public void LocalScenarioCompatibilityAdmitsEmptyEliminationThresholdAndSelectsSourcePlayer()
        {
            var files=LocalEliminationFiles();
            var game=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["game.xml"]));
            game.Element("properties").SetAttributeValue("victory_threshold","");
            files["game.xml"]=System.Text.Encoding.UTF8.GetBytes(game.ToString());
            var player=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["player1.xml"]));
            player.SetAttributeValue("AI","LOCAL_PROFILE");
            player.SetAttributeValue("difficulty","0");
            files["player1.xml"]=System.Text.Encoding.UTF8.GetBytes(player.ToString());
            // Owner 0 is not a playable participant and is explicitly neutralized.
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='GArcher' num='40' player='0' x='4000' y='4000' inventorysize='0'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,2));
            var metadata=NativeScenarioMetadata.Load(8192,8192,n=>files[n]);
            Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,metadata,out _),Is.Not.Null);
            Assert.That(NativeMatchPlan.ReviewLocalScenarioCompatibility(assembly,metadata,out var plan,1),Is.Null);
            Assert.That(plan.IsLocalCompatibility,Is.True);
            Assert.That(plan.SourceOwnerCodeAt(0),Is.EqualTo(2));
            Assert.That(plan.SelectableSourceSlotCount,Is.EqualTo(2));
            Assert.That(plan.Options.DifficultyAt(0),Is.EqualTo(ClassicAiDifficulty.Easy));
            Assert.That(plan.TryResolveOwner(0,out int neutral),Is.True);
            Assert.That(neutral,Is.EqualTo(-1));
            Assert.That(plan.TryResolveOwner(14,out _),Is.False);
            var composed=plan.WithExperimentalAccessPoints(new Dictionary<int,int[]> {
                {20,Array.Empty<int>()}, {21,Array.Empty<int>()}, {22,Array.Empty<int>()}
            });
            Assert.That(composed.IsLocalCompatibility,Is.True);
            Assert.That(composed.CompatibilityNotes,Is.EqualTo(plan.CompatibilityNotes));
            Assert.That(composed.TryResolveOwner(0,out neutral),Is.True);
            Assert.That(neutral,Is.EqualTo(-1));
            using var match=Match.CreateAuthored(composed);
            Assert.That(match.NativeGuardCount,Is.EqualTo(1));
            Assert.That(match.SettlementAt(match.HomeSettlement(0)).Position,Is.EqualTo(assembly.Project(6000,6000)));
        }

        /// <summary>Multiple owned fortresses remain present; the nearest one becomes the primary home.</summary>
        [Test]
        public void LocalScenarioCompatibilityPreservesMultipleFortressesAndUsesPrimaryArchitecture()
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Add(System.Xml.Linq.XElement.Parse("<settlement id='29' player='1' classoffirstbuilding='GTownhall'><scriptobj class='GTownhall' num='40' x='2600' y='2600'/></settlement>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var player=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["player0.xml"]));
            player.SetAttributeValue("startx",2600);
            player.SetAttributeValue("starty",2600);
            player.SetAttributeValue("control","Human");
            files["player0.xml"]=System.Text.Encoding.UTF8.GetBytes(player.ToString());
            var game=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["game.xml"]));
            game.Element("properties").SetAttributeValue("season","winter");
            game.Element("properties").SetAttributeValue("victory_condition","4 Time limit (score)");
            game.Element("properties").SetAttributeValue("victory_threshold","1200");
            files["game.xml"]=System.Text.Encoding.UTF8.GetBytes(game.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,3));
            var metadata=NativeScenarioMetadata.Load(8192,8192,n=>files[n]);
            Assert.That(NativeMatchPlan.ReviewLocalScenarioCompatibility(assembly,metadata,out var plan),Is.Null);
            Assert.That(plan.DeclaredAiSlotCount,Is.EqualTo(1));
            Assert.That(plan.Options.NationAt(0),Is.EqualTo(Civilization.Gaul));
            Assert.That(plan.Options.VictoryRule,Is.EqualTo(ClassicVictoryRule.TimeLimitScore));
            Assert.That(plan.Options.VictoryLimit,Is.EqualTo(1200));
            Assert.That(plan.Season,Is.EqualTo(WorldSeason.Winter));
            using var match=Match.CreateAuthored(plan);
            Assert.That(match.SettlementCount,Is.EqualTo(3));
            Assert.That(match.NativeSettlementSourceId(match.HomeSettlement(0)),Is.EqualTo(29));
            Assert.That(match.Environment.Season,Is.EqualTo(WorldSeason.Winter));
            Assert.That(match.TryGetNativeBinding(20,out _),Is.True);
        }

        /// <summary>An authored army-only player has no artificial fortress or premature elimination timer.</summary>
        [Test]
        public void LocalScenarioCompatibilitySupportsAnArmyOnlyStart()
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            foreach (var site in objects.Elements("settlement"))
                if ((string)site.Attribute("player")=="1") site.SetAttributeValue("player",15);
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='RArcher' num='40' player='1' x='4000' y='4000' inventorysize='0'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,2));
            var metadata=NativeScenarioMetadata.Load(8192,8192,n=>files[n]);
            Assert.That(NativeMatchPlan.ReviewLocalScenarioCompatibility(assembly,metadata,out var plan),Is.Null);
            using var match=Match.CreateAuthored(plan);
            Assert.That(match.HomeSettlement(0),Is.EqualTo(-1));
            Assert.That(match.LivingCount(0),Is.EqualTo(1));
            for (int tick=0;tick<Match.TicksPerSecond+1;tick++) match.Step();
            Assert.That(match.EliminationSecondsRemaining(0),Is.EqualTo(-1));
            Assert.That(match.IsEliminated(0),Is.False);
            Assert.That(match.Result,Is.EqualTo(MatchResult.Running));
        }

        /// <summary>Compatibility does not admit an unknown rule, season or malformed threshold.</summary>
        [TestCase("victory_condition","Unrecognized")]
        [TestCase("season","Unrecognized")]
        [TestCase("victory_threshold","invalid")]
        public void LocalScenarioCompatibilityRejectsUnknownGameProperties(string property,string value)
        {
            var files=LocalEliminationFiles();
            var game=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["game.xml"]));
            game.Element("properties").SetAttributeValue(property,value);
            files["game.xml"]=System.Text.Encoding.UTF8.GetBytes(game.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],3,2));
            var metadata=NativeScenarioMetadata.Load(8192,8192,n=>files[n]);
            Assert.That(NativeMatchPlan.ReviewLocalScenarioCompatibility(assembly,metadata,out var plan),Is.Not.Null);
            Assert.That(plan,Is.Null);
        }

        /// <summary>A projected edge may fall into a blocked neighboring row. Only the free source cell may repair it.</summary>
        [TestCase(1,false)]
        [TestCase(15,false)]
        [TestCase(1,true)]
        [TestCase(15,true)]
        public void NativeUnitBoundaryReconcilesOnlyFreeSourceCell(int owner,bool sourceBlocked)
        {
            var files=LocalEliminationFiles();
            const int x=4008,y=4000;
            int adjacent=(y/16-1)*512+x/16;
            int source=y/16*512+x/16;
            files["Terrain.pass.grid"][20+(adjacent>>3)]|=(byte)(1<<(adjacent&7));
            if (sourceBlocked) files["Terrain.pass.grid"][20+(source>>3)]|=(byte)(1<<(source&7));
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Add(System.Xml.Linq.XElement.Parse($"<scriptobj class='GArcher' num='40' player='{owner}' x='{x}' y='{y}' inventorysize='0'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,2));
            using var match=Match.CreateAuthored(new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2}));
            Assert.That(match.NativeNavigation.IsWalkable(assembly.Project(x,y)),Is.False);
            Assert.That(match.TryGetNativeBinding(40,out var binding),Is.EqualTo(!sourceBlocked));
            if (sourceBlocked) return;
            Position actual;
            if (owner==15)
            {
                Assert.That(binding.Kind,Is.EqualTo(NativeBindingKind.NeutralGuard));
                actual=match.NativeGuardAt(binding.RuntimeId).Position;
            }
            else
            {
                Assert.That(binding.Kind,Is.EqualTo(NativeBindingKind.Unit));
                Assert.That(match.TryGetUnit(binding.RuntimeId,out var unit),Is.True);
                actual=unit.Position;
            }
            Assert.That(actual,Is.EqualTo(new Position(assembly.Project(x,y).X,assembly.Project(x,y).Z-1)));
            Assert.That(match.NativeNavigation.IsWalkable(actual),Is.True);
            Assert.That(match.NativeNavigation.IsStaticBlocked(x/16,512-y/16),Is.True);
        }

        /// <summary>A stationary independent guard must prevent an experimental gate from closing over it.</summary>
        [Test]
        public void NativeGatePanelRespectsIndependentGuard()
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Element("settlement").Add(System.Xml.Linq.XElement.Parse("<scriptobj class='RWallL02' num='30' x='1000' y='1000'/>"));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='GArcher' num='40' player='15' x='1000' y='1000' inventorysize='0'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],5,2));
            var plan=new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2})
                .WithExperimentalGatePanels(new Dictionary<int,int[]> { {30,new[]{449*512+62}} });
            using var match=Match.CreateAuthored(plan);
            Assert.That(match.NativeGuardCount,Is.EqualTo(1));
            Assert.That(match.TryGetNativeBinding(30,out var gate),Is.True);
            Assert.That(match.StructureAt(gate.RuntimeId).GateOpen,Is.True);
            Assert.That(match.NativeNavigation.IsBlocked(62,449),Is.False);
            var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            Assert.That(typeof(Match).GetMethod("TrySetNativeGatePanel",flags).Invoke(match,new object[]{gate.RuntimeId,false}),Is.False);
            Assert.That(match.NativeNavigation.IsWalkable(match.NativeGuardAt(0).Position),Is.True);
        }

        /// <summary>A baseline authored holder must accept a reachable approach without clearing the source center.</summary>
        [Test]
        public void AuthoredGarrisonUsesFreeApproachAndPreservesIdentity()
        {
            var files=LocalEliminationFiles();
            const int x=3016,y=3016;
            int bit=y/16*512+x/16;
            files["Terrain.pass.grid"][20+(bit>>3)]|=(byte)(1<<(bit&7));
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            var hall=objects.Element("settlement").Element("scriptobj");
            hall.SetAttributeValue("x",x); hall.SetAttributeValue("y",y);
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='RHastatus' num='40' player='1' x='2808' y='3016'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,2));
            using var match=Match.CreateAuthored(new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2}));
            Assert.That(match.NativeNavigation.IsWalkable(assembly.Project(x,y)),Is.False);
            Assert.That(match.TryGetNativeBinding(40,out var soldier),Is.True);
            Assert.That(match.QueueGarrisonEntry(0,new[]{soldier.RuntimeId},0),Is.True);
            for (int i=0;i<Match.TicksPerSecond*2 && match.GarrisonCount(0,0)==0;i++) match.Step();
            Assert.That(match.GarrisonCount(0,0),Is.EqualTo(1));
            Assert.That(match.TryGetUnit(soldier.RuntimeId,out var held),Is.True);
            Assert.That(held.HolderSite,Is.EqualTo(1));
            Assert.That(held.OnField,Is.False);
            Assert.That(match.QueueGarrisonUnitExit(0,0,soldier.RuntimeId),Is.True);
            match.Step();
            Assert.That(match.GarrisonCount(0,0),Is.Zero);
            Assert.That(match.TryGetUnit(soldier.RuntimeId,out var released),Is.True);
            Assert.That(released.OnField,Is.True);
            Assert.That(match.NativeNavigation.IsWalkable(released.Position),Is.True);
            Assert.That(match.NativeNavigation.IsWalkable(assembly.Project(x,y)),Is.False);
        }

        /// <summary>The opt-in access policy must not silently fall back when a holder has no declared access.</summary>
        [Test]
        public void AuthoredGarrisonMissingExplicitAccessStillRejectsEntry()
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='RHastatus' num='40' player='1' x='2808' y='3008'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,2));
            var plan=new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2})
                .WithExperimentalAccessPoints(new Dictionary<int,int[]> {{20,Array.Empty<int>()},{21,Array.Empty<int>()},{22,Array.Empty<int>()}});
            using var match=Match.CreateAuthored(plan);
            Assert.That(match.TryGetNativeBinding(40,out var soldier),Is.True);
            Assert.That(match.QueueGarrisonEntry(0,new[]{soldier.RuntimeId},0),Is.False);
            Assert.That(match.GarrisonCount(0,0),Is.Zero);
        }

        /// <summary>Recruitment should choose the declared access point nearest the requested formation position.</summary>
        [Test]
        public void AuthoredRecruitmentPrefersRequestedExit()
        {
            var files=LocalEliminationFiles();
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],3,2));
            var plan=new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2})
                .WithExperimentalAccessPoints(new Dictionary<int,int[]> {
                    {20,Array.Empty<int>()},{21,new[]{3192,3008,3240,3008}},{22,Array.Empty<int>()}});
            using var match=Match.CreateAuthored(plan);
            var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            var target=assembly.Project(3240,3008);
            object[] arguments={0,SettlementService.Barracks,target,default(Position)};
            Assert.That(typeof(Match).GetMethod("TryRecruitmentExit",flags).Invoke(match,arguments),Is.True);
            Assert.That(arguments[3],Is.EqualTo(target));
        }

        /// <summary>Gallic producers use their projected doorway even with an empty legacy access pack.
        /// A blocked doorway must not turn into a side exit.</summary>
        [TestCase("GArena1",SettlementService.Arena,-158,160,false)]
        [TestCase("GArena2",SettlementService.Arena,115,209,false)]
        [TestCase("GBarracks",SettlementService.Barracks,98,144,false)]
        [TestCase("GArena1",SettlementService.Arena,-158,160,true)]
        [TestCase("GArena2",SettlementService.Arena,115,209,true)]
        [TestCase("GBarracks",SettlementService.Barracks,98,144,true)]
        public void AuthoredGallicRecruitmentUsesProjectedDoor(string cls,SettlementService service,int dx,int dy,bool blocked)
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            System.Linq.Enumerable.Last(objects.Elements("settlement")).Add(System.Xml.Linq.XElement.Parse(
                $"<scriptobj class='{cls}' num='23' x='6400' y='6000'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            int x=6400+dx,y=6000+dy;
            if (blocked)
            {
                int cell=y/16*512+x/16;
                files["Terrain.pass.grid"][20+(cell>>3)]|=(byte)(1<<(cell&7));
            }
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,2));
            var plan=new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2})
                .WithExperimentalAccessPoints(new Dictionary<int,int[]> {
                    {20,Array.Empty<int>()},{21,Array.Empty<int>()},{22,Array.Empty<int>()},{23,Array.Empty<int>()}});
            using var match=Match.CreateAuthored(plan);
            var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            object[] args={match.HomeSettlement(1),service,assembly.Project(6600,5800),default(Position)};
            Assert.That((bool)typeof(Match).GetMethod("TryRecruitmentExit",flags).Invoke(match,args),Is.EqualTo(!blocked));
            if (!blocked)
            {
                Assert.That(args[3],Is.EqualTo(assembly.Project(x,y)));
                Assert.That(match.NativeNavigation.IsWalkable((Position)args[3]),Is.True);
            }
        }

        /// <summary>An arena with no declared exit must not leave a paid hero permanently ready on free terrain.</summary>
        [Test]
        public void AuthoredHeroUsesProvisionalArenaExit()
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Element("settlement").Add(System.Xml.Linq.XElement.Parse("<scriptobj class='RArena' num='23' x='3600' y='3000'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,2));
            var plan=new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2})
                .WithExperimentalAccessPoints(new Dictionary<int,int[]> {
                    {20,new[]{3011,3011}},{21,Array.Empty<int>()},{22,Array.Empty<int>()},{23,Array.Empty<int>()}});
            using var match=Match.CreateAuthored(plan);
            Assert.That(match.GetRecruitmentStatus(0,0,ClassicUnitClass.Hero),Is.EqualTo(RecruitmentStatus.Available));
            match.QueueRecruit(0,0,ClassicUnitClass.Hero);
            for (int tick=0;tick<=10*Match.TicksPerSecond;tick++) match.Step();
            Assert.That(match.RecruitmentPending(0,0,SettlementService.Arena),Is.Zero);
            Assert.That(match.LivingCount(0),Is.EqualTo(1));
            var hero=match.UnitAt(0);
            Assert.That(hero.ClassId,Is.EqualTo(ClassicUnitClass.Hero));
            Assert.That(hero.OnField,Is.True);
            Assert.That(match.NativeNavigation.IsWalkable(hero.Position),Is.True);
            Assert.That(hero.Position.DistanceSquared(assembly.Project(3600,3000)),Is.LessThanOrEqualTo(8000L*8000));
        }

        /// <summary>Default local elimination declarations yield explicit source owner and start mappings.</summary>
        [Test]
        public void LocalEliminationReviewAcceptsExactMetadata()
        {
            var files=LocalEliminationFiles();
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],3,2));
            var metadata=NativeScenarioMetadata.Load(8192,8192,n=>files[n]);
            Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,metadata,out var plan),Is.Null);
            Assert.That(plan.Options.PlayerCount,Is.EqualTo(2));
            Assert.That(plan.TryResolveOwner(1,out int faction),Is.True);
            Assert.That(faction,Is.Zero);
            Assert.That(plan.TryGetSourceStart(1,out var point),Is.True);
            Assert.That(point,Is.EqualTo(assembly.Project(6000,6000)));
        }


        /// <summary>Local slot selection remaps nation, owner and start without modifying source coordinates.</summary>
        [Test]
        public void NativePreviewRemapsSelectedLocalSlot()
        {
            var files=LocalEliminationFiles();
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],3,2));
            var metadata=NativeScenarioMetadata.Load(8192,8192,n=>files[n]);
            Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,metadata,out var plan,1),Is.Null);
            Assert.That(plan.SourceOwnerCodeAt(0),Is.EqualTo(2));
            Assert.That(plan.SourceOwnerCodeAt(1),Is.EqualTo(1));
            Assert.That(plan.TryResolveOwner(2,out int faction),Is.True);
            Assert.That(faction,Is.Zero);
            Assert.That(plan.TryGetSourceStart(0,out var start),Is.True);
            Assert.That(start,Is.EqualTo(assembly.Project(6000,6000)));
            Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,metadata,out var invalid,2),Is.Not.Null);
            Assert.That(invalid,Is.Null);
        }

        /// <summary>Preserve packed source colors with player-slot remapping and independent optional pack composition.</summary>
        [Test]
        public void NativePlayerColorFollowsSelectedSlot()
        {
            var files=LocalEliminationFiles();
            for (int i=0;i<2;i++)
            {
                string key="player"+i+".xml";
                var player=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files[key]));
                player.SetAttributeValue("color",i==0?18470:25632);
                files[key]=System.Text.Encoding.UTF8.GetBytes(player.ToString());
            }
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],3,2));
            var metadata=NativeScenarioMetadata.Load(8192,8192,n=>files[n]);
            Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,metadata,out var plan,1),Is.Null);
            plan=plan.WithExperimentalWaterPorts(new Dictionary<int,int[]>());
            Assert.That(plan.TryGetSourceColor(0,out int local),Is.True);
            Assert.That(local,Is.EqualTo(25632));
            Assert.That(plan.TryGetSourceColor(1,out int remote),Is.True);
            Assert.That(remote,Is.EqualTo(18470));
            Assert.That(plan.TryGetSourceColor(-1,out _),Is.False);
        }

        /// <summary>Computer-only ownership is explicit and never becomes a selectable local slot.</summary>
        [Test]
        public void NativeComputerFortressPreviewPreservesSparseOwners()
        {
            var files=LocalEliminationFiles();
            var root=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            root.Add(System.Xml.Linq.XElement.Parse(
                "<settlement id='99' player='8' classoffirstbuilding='RTownhall' population='100' gold='100' food='100'>" +
                "<scriptobj class='RTownhall' num='99' player='8' x='4500' y='4500'/></settlement>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(root.ToString());
            for (int i=0;i<2;i++)
            {
                string key="player"+i+".xml";
                var player=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files[key]));
                var row=player.Attribute("relations").Value;
                int other=(1-i)*8;
                player.SetAttributeValue("relations",row.Substring(0,other)+"00000015"+row.Substring(other+8));
                player.SetAttributeValue("allied","1");
                files[key]=System.Text.Encoding.UTF8.GetBytes(player.ToString());
            }
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,3));
            var metadata=NativeScenarioMetadata.Load(8192,8192,n=>files[n]);
            Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,metadata,out _,experimentalTeams:true,experimentalLayout:true),Is.Not.Null);
            Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,metadata,out _,experimentalTeams:true,experimentalComputers:true),Is.Not.Null);
            Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,metadata,out var plan,1,
                experimentalTeams:true,experimentalLayout:true,experimentalComputers:true),Is.Null);
            Assert.That(plan.Options.PlayerCount,Is.EqualTo(3));
            Assert.That(plan.ComputerOnlyPreviewCount,Is.EqualTo(1));
            Assert.That(plan.SourceOwnerCodeAt(0),Is.EqualTo(2));
            Assert.That(plan.SourceOwnerCodeAt(1),Is.EqualTo(1));
            Assert.That(plan.SourceOwnerCodeAt(2),Is.EqualTo(8));
            Assert.That(plan.Options.NationAt(2),Is.EqualTo(Civilization.Roman));
            Assert.That(plan.Options.TeamAt(0),Is.EqualTo(plan.Options.TeamAt(1)));
            Assert.That(plan.Options.TeamAt(0),Is.Not.EqualTo(plan.Options.TeamAt(2)));
            Assert.That(plan.HasMixedHomePreview,Is.True);
            Assert.That(plan.WithExperimentalWaterPorts(new Dictionary<int,int[]>()).ComputerOnlyPreviewCount,Is.EqualTo(1));
            Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,metadata,out _,2,
                experimentalTeams:true,experimentalLayout:true,experimentalComputers:true),Is.Not.Null);
            using var match=Match.CreateAuthored(plan);
            Assert.That(match.SettlementAt(match.HomeSettlement(2)).Owner,Is.EqualTo(2));
            Assert.That(match.TryGetNativeBinding(99,out var hall),Is.True);
            Assert.That(match.StructureAt(hall.RuntimeId).Owner,Is.EqualTo(2));
        }

        /// <summary>A sparse relation matrix may not refer to an unadmitted source slot.</summary>
        [Test]
        public void NativeSparseRelationsRejectUnknownSlotAndDuplicates()
        {
            string Row(int i) => new string('0',i*8+6)+"35"+new string('0',120-i*8);
            var rows=new[]{Row(0),Row(7)};
            Assert.That(NativeMatchPlan.TryPreviewTeams(rows,true,out var teams,new[]{0,7}),Is.True);
            Assert.That(teams,Is.EqualTo(new[]{0,1}));
            Assert.That(NativeMatchPlan.TryPreviewTeams(rows,true,out _,new[]{0,0}),Is.False);
            Assert.That(NativeMatchPlan.TryPreviewTeams(rows,true,out _,new[]{0,8}),Is.False);
            rows[0]=rows[0].Substring(0,16)+"00000015"+rows[0].Substring(24);
            Assert.That(NativeMatchPlan.TryPreviewTeams(rows,true,out _,new[]{0,7}),Is.False);
        }

        /// <summary>Use the 64 source-unit world scale without changing the existing procedural calibration.</summary>
        [Test]
        public void AuthoredShipSpeedAndRangeUseSourceScale()
        {
            var native=ClassicUnitCatalog.Spec(ClassicUnitClass.ShipL,true);
            var generated=ClassicUnitCatalog.Spec(ClassicUnitClass.ShipL);
            Assert.That(native.Range,Is.EqualTo(7813));
            Assert.That(native.Speed,Is.EqualTo(187));
            Assert.That(generated.Range,Is.EqualTo(12500));
            Assert.That(generated.Speed,Is.EqualTo(300));
            Assert.That(native.Health,Is.EqualTo(generated.Health));
            Assert.That(ClassicUnitCatalog.ReferenceDistance(64,true),Is.EqualTo(1000));
        }

        /// <summary>Board and unload on a natural shoreline without a port, while keeping the water mask separate.</summary>
        [Test]
        public void NativeNaturalShoreSupportsBoardingAndUnloading()
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='ShipL' num='40' player='1' x='152' y='24'/>"));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='RHastatus' num='41' player='1' x='120' y='24'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],5,2));
            var plan=new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2});
            using var match=Match.CreateAuthored(plan.WithExperimentalWaterPorts(new Dictionary<int,int[]>()));
            Assert.That(match.NativeShoreDockCount,Is.GreaterThan(0));
            Assert.That(match.NearestOwnedPort(0,match.HomeSettlement(0)),Is.EqualTo(-1));
            Assert.That(match.TryGetNativeBinding(40,out var ship),Is.True);
            Assert.That(match.TryGetNativeBinding(41,out var passenger),Is.True);
            Assert.That(match.QueueBoardShip(0,new[]{passenger.RuntimeId},ship.RuntimeId),Is.True);
            for (int i=0;i<10 && match.ShipPassengerCount(ship.RuntimeId)==0;i++) match.Step();
            Assert.That(match.ShipPassengerCount(ship.RuntimeId),Is.EqualTo(1));
            Assert.That(match.QueueUnloadShip(0,ship.RuntimeId,assembly.Project(120,24)),Is.True);
            for (int i=0;i<10 && match.ShipPassengerCount(ship.RuntimeId)>0;i++) match.Step();
            Assert.That(match.ShipPassengerCount(ship.RuntimeId),Is.Zero);
            Assert.That(match.TryGetUnit(passenger.RuntimeId,out var unit),Is.True);
            Assert.That(unit.OnField,Is.True);
            Assert.That(match.NativeNavigation.IsWalkable(unit.Position),Is.True);
        }

        /// <summary>Water regions use source water and pass bits rather than generated hydrology.</summary>
        [Test]
        public void NativeWaterGridDoesNotOpenLandOrBlockedWater()
        {
            var files=NativeAssemblyFiles();
            files["Terrain.pass.grid"][21]=1;
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],6,1));
            var nav=assembly.CreateFineWaterNavigation(out var regions);
            Assert.That(nav,Is.Not.Null);
            Assert.That(nav.IsBlocked(8,511),Is.True);
            Assert.That(nav.IsBlocked(9,511),Is.False);
            Assert.That(nav.IsBlocked(1,511),Is.True);
            Assert.That(regions[511*512+8],Is.Zero);
            Assert.That(regions[511*512+9],Is.GreaterThan(0));
            Assert.That(regions[510*512+9],Is.EqualTo(regions[511*512+9]));
            files["Terrain.terrain.grid"][21]=0;
            var dry=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],6,1));
            Assert.That(dry.CreateFineWaterNavigation(out var empty),Is.Null);
            Assert.That(empty,Is.Null);
        }


        /// <summary>Port candidates are copied and rejected when either side is not the appropriate free surface.</summary>
        [Test]
        public void NativeWaterPortPlanRejectsInvalidPairs()
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Add(System.Xml.Linq.XElement.Parse("<settlement id='11' player='1' classoffirstbuilding='RShipyard1'><scriptobj class='RShipyard1' num='40' x='110' y='24'/></settlement>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,3));
            var plan=new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2});
            Assert.Throws<ArgumentException>(()=>plan.WithExperimentalWaterPorts(new Dictionary<int,int[]>()));
            Assert.Throws<ArgumentException>(()=>plan.WithExperimentalWaterPorts(new Dictionary<int,int[]> { {40,new[]{160,24,110,24}} }));
            var points=new[]{110,24,160,24};
            var experimental=plan.WithExperimentalWaterPorts(new Dictionary<int,int[]> { {40,points} });
            points[0]=0;
            Assert.That(plan.ExperimentalWaterEnabled,Is.False);
            Assert.That(experimental.ExperimentalWaterEnabled,Is.True);
        }

        /// <summary>Only known item names in complete ordinary source holders are materialized.</summary>
        [Test]
        public void NativeLeatherBagImportIsAtomic()
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='DefItemHolder' num='40' x='4000' y='4000' inventorysize='2' slot0='Bear teeth amulet' slot1='Eagle feather'/>"));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='DefItemHolder' num='41' x='4200' y='4200' inventorysize='2' slot0='Bear teeth amulet' slot1='Unknown item'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],5,2));
            var plan=new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2});
            using var match=Match.CreateAuthored(plan);
            Assert.That(match.GroundItemCount,Is.EqualTo(2));
            Assert.That(match.CopyNativeItemIds(40).Length,Is.EqualTo(2));
            Assert.That(match.CopyNativeItemIds(41),Is.Empty);
            Assert.That(match.TryGetNativeBinding(40,out var binding),Is.True);
            Assert.That(binding.Kind,Is.EqualTo(NativeBindingKind.ItemBag));
        }

        /// <summary>Owned field inventories retain source order, duplicate instances and equipment-adjusted health.</summary>
        [TestCase("Eagle feather",true)]
        [TestCase("Unknown item",false)]
        public void NativeUnitInventoryImportIsAtomic(string second,bool supported)
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Add(System.Xml.Linq.XElement.Parse($"<scriptobj class='RHero08' num='40' player='1' x='4008' y='4008' healthperc='50' inventorysize='2' slot0='Eagle feather' slot1='{second}'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,2));
            using var match=Match.CreateAuthored(new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2}));
            Assert.That(match.TryGetNativeBinding(40,out var binding),Is.True);
            Assert.That(match.TryGetUnit(binding.RuntimeId,out var unit),Is.True);
            var first=match.InventoryAt(0,binding.RuntimeId,0);
            var next=match.InventoryAt(0,binding.RuntimeId,1);
            Assert.That(first.Empty,Is.EqualTo(!supported));
            Assert.That(next.Empty,Is.EqualTo(!supported));
            Assert.That(match.NativeInitialInventoryFailureCount,Is.EqualTo(supported?0:1));
            if (supported)
            {
                Assert.That(first.Kind,Is.EqualTo(ClassicItem.EagleFeather));
                Assert.That(next.Kind,Is.EqualTo(first.Kind));
                Assert.That(next.Id,Is.Not.EqualTo(first.Id));
                Assert.That(unit.ItemHealth,Is.EqualTo(400));
            }
            Assert.That(unit.Health,Is.EqualTo(ClassicProgression.MaximumHealth(unit)/2));
        }

        /// <summary>Original prefilled decorative holders keep their art and one accessible, nonduplicated inventory.</summary>
        [TestCase("ScullTree",1,true)]
        [TestCase("OakStump",15,true)]
        [TestCase("Boulder",1,true)]
        [TestCase("DefItemHolder",1,false)]
        public void NativePrefilledHoldersImportItems(string cls,int owner,bool persistent)
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Add(System.Xml.Linq.XElement.Parse($"<scriptobj class='{cls}' num='40' player='{owner}' x='4008' y='4008' inventorysize='2' slot0='Healing water' slot1='Eagle feather'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,2));
            using var match=Match.CreateAuthored(new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2}));
            Assert.That(match.CopyNativeItemIds(40).Length,Is.EqualTo(2));
            Assert.That(match.GroundItemCount,Is.EqualTo(2));
            Assert.That(match.TryGetNativeBinding(40,out var binding),Is.True);
            Assert.That(binding.Kind,Is.EqualTo(NativeBindingKind.ItemBag));
            Assert.That(match.GroundItemAt(0).InNativeChest,Is.EqualTo(persistent));
            Assert.That(match.GroundItemAt(0).Item.Kind,Is.EqualTo(ClassicItem.HealingWater));
            Assert.That(match.GroundItemAt(0).Item.Remaining,Is.EqualTo(ClassicItems.Get(ClassicItem.HealingWater).Uses));
            Assert.That(match.GroundItemAt(1).Item.Kind,Is.EqualTo(ClassicItem.EagleFeather));
            Assert.That(match.GroundItemAt(0).Position,Is.EqualTo(assembly.Project(4008,4008)));
        }

        /// <summary>Reject a scenario document from another map envelope before admitting a preview.</summary>
        [Test]
        public void NativeScenarioReviewRejectsMismatchedDimensions()
        {
            var files=LocalEliminationFiles();
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],3,2));
            files["map.xml"]=System.Text.Encoding.UTF8.GetBytes("<map><size x='16384' y='16384'/></map>");
            var metadata=NativeScenarioMetadata.Load(16384,16384,n=>files[n]);
            Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,metadata,out var plan),Is.Not.Null);
            Assert.That(plan,Is.Null);
        }

        /// <summary>A prefilled decorative holder with unknown contents must remain a missing gameplay binding.</summary>
        [Test]
        public void UnsupportedDecorativeInventoryIsNotStaticOnly()
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='ScullTree' num='40' player='1' x='4008' y='4008' inventorysize='2' slot0='Healing water' slot1='Unknown item'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,2));
            using var match=Match.CreateAuthored(new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2}));
            Assert.That(match.CopyNativeItemIds(40),Is.Empty);
            Assert.That(match.NativeMissingClasses()["Decoration/ScullTree"],Is.EqualTo(1));
        }

        /// <summary>Keep independent native Stonehenge identities and select mages only around the requested site.</summary>
        [Test]
        public void AuthoredStonehengeRetainsAllLivingSites()
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='Stonehenge1' num='40' x='1000' y='1000'/>"));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='Stonehenge2' num='41' x='6000' y='4000'/>"));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='RPriest' num='42' player='1' x='6100' y='4000'/>"));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='Stonehenge1' num='43' x='4000' y='4000' healthperc='0'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],7,2));
            using var match=Match.CreateAuthored(new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2}));
            Assert.That(match.StonehengeCount,Is.EqualTo(2));
            Assert.That(match.TryGetNativeBinding(40,out var first),Is.True);
            Assert.That(match.TryGetNativeBinding(41,out var second),Is.True);
            Assert.That(first.Kind,Is.EqualTo(NativeBindingKind.Stonehenge));
            Assert.That(second.Kind,Is.EqualTo(NativeBindingKind.Stonehenge));
            Assert.That(first.RuntimeId,Is.Not.EqualTo(second.RuntimeId));
            Assert.That(match.StonehengeAt(second.RuntimeId),Is.EqualTo(assembly.Project(6000,4000)));
            Assert.That(match.StonehengeSecondVariantAt(second.RuntimeId),Is.True);
            Assert.That(match.TryGetNativeBinding(43,out _),Is.False);
            Assert.That(match.StonehengeMageCount(0,first.RuntimeId),Is.Zero);
            Assert.That(match.StonehengeMageCount(0,second.RuntimeId),Is.EqualTo(1));
            Assert.That(match.QueueGlobalRitual(0,GlobalRitual.WindOfWisdom,first.RuntimeId),Is.False);
            Assert.That(match.QueueGlobalRitual(0,GlobalRitual.WindOfWisdom,2),Is.False);
            Assert.That(match.QueueGlobalRitual(0,GlobalRitual.WindOfWisdom,second.RuntimeId),Is.True);
        }

        /// <summary>Find a local cave approach without removing the original blocked center cell.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void AuthoredCaveUsesBoundedAccess(bool blockedArea)
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Add(System.Xml.Linq.XElement.Parse("<settlement id='30' player='15' classoffirstbuilding='Teleport_1'><scriptobj class='Teleport_1' num='40' x='4008' y='4008' destination_set='31'/></settlement>"));
            objects.Add(System.Xml.Linq.XElement.Parse("<settlement id='31' player='15' classoffirstbuilding='Teleport_2'><scriptobj class='Teleport_2' num='41' x='5008' y='5008' destination_set='30'/></settlement>"));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='RHastatus' num='42' player='1' x='4408' y='4008'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            int range=blockedArea?14:0;
            for (int y=250-range;y<=250+range;y++)
            for (int x=250-range;x<=250+range;x++)
            {
                int bit=y*512+x;
                files["Terrain.pass.grid"][20+(bit>>3)]|=(byte)(1<<(bit&7));
            }
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],6,4));
            using var match=Match.CreateAuthored(new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2}));
            Assert.That(match.CaveCount,Is.EqualTo(2));
            Assert.That(match.TryGetNativeBinding(40,out var cave),Is.True);
            Assert.That(match.TryGetNativeBinding(42,out var unit),Is.True);
            Position center=assembly.Project(4008,4008);
            Assert.That(match.NativeNavigation.IsWalkable(center),Is.False);
            Assert.That(match.QueueCaveTravel(0,new[]{unit.RuntimeId},cave.RuntimeId),Is.EqualTo(!blockedArea));
            Assert.That(match.NativeNavigation.IsWalkable(center),Is.False);
        }

        /// <summary>Allow a hero to approach an authored interactive ruin without clearing its center.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void AuthoredRuinUsesBoundedAccess(bool blockedArea)
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='Ruins1' num='40' x='4008' y='4008'/>"));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='Rhero6' num='41' player='1' x='4408' y='4008'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            int range=blockedArea?17:0;
            for (int y=250-range;y<=250+range;y++)
            for (int x=250-range;x<=250+range;x++)
            {
                int bit=y*512+x;
                files["Terrain.pass.grid"][20+(bit>>3)]|=(byte)(1<<(bit&7));
            }
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],5,2));
            using var match=Match.CreateAuthored(new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2}));
            Assert.That(match.RuinCount,Is.EqualTo(1));
            Assert.That(match.TryGetNativeBinding(40,out var ruin),Is.True);
            Assert.That(match.TryGetNativeBinding(41,out var hero),Is.True);
            Position center=assembly.Project(4008,4008);
            Assert.That(match.NativeNavigation.IsWalkable(center),Is.False);
            Assert.That(match.QueueRuinVisit(0,hero.RuntimeId,ruin.RuntimeId),Is.EqualTo(!blockedArea));
            Assert.That(match.NativeNavigation.IsWalkable(center),Is.False);
        }

        /// <summary>Four-player authored preview retains slot order and never generates starter armies.</summary>
        [Test]
        public void LocalEliminationReviewSupportsFourSourceHomes()
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            for (int i=2;i<4;i++)
            {
                string filename="player"+i+".xml";
                var player=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files[filename]));
                player.SetAttributeValue("control","Both");
                player.SetAttributeValue("startx",2000+i*100);
                files[filename]=System.Text.Encoding.UTF8.GetBytes(player.ToString());
                objects.Add(new System.Xml.Linq.XElement("settlement",
                    new System.Xml.Linq.XAttribute("id",10+i),
                    new System.Xml.Linq.XAttribute("player",i+1),
                    new System.Xml.Linq.XAttribute("classoffirstbuilding","GTownhall"),
                    new System.Xml.Linq.XElement("scriptobj",
                        new System.Xml.Linq.XAttribute("class","GTownhall"),
                        new System.Xml.Linq.XAttribute("num",30+i),
                        new System.Xml.Linq.XAttribute("x",2000+i*100),
                        new System.Xml.Linq.XAttribute("y",2000))));
            }
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],5,4));
            var metadata=NativeScenarioMetadata.Load(8192,8192,n=>files[n]);
            Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,metadata,out var plan),Is.Null);
            using var match=Match.CreateAuthored(plan);
            Assert.That(match.PlayerCount,Is.EqualTo(4));
            Assert.That(match.UnitCount,Is.Zero);
            Assert.That(match.HomeSettlement(3),Is.EqualTo(3));
            Assert.That(match.TryGetNativeBinding(33,out var binding),Is.True);
            Assert.That(match.StructureAt(binding.RuntimeId).Position,Is.EqualTo(assembly.Project(2300,2000)));
            for (int i=0;i<4;i++)
            {
                string filename="player"+i+".xml";
                var player=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files[filename]));
                var row=new System.Text.StringBuilder();
                for (int j=0;j<16;j++) row.Append(i==j?"00000035":j<4 && i/2==j/2?"00000015":"00000000");
                player.SetAttributeValue("relations",row.ToString());
                files[filename]=System.Text.Encoding.UTF8.GetBytes(player.ToString());
            }
            var grouped=NativeScenarioMetadata.Load(8192,8192,n=>files[n]);
            Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,grouped,out _,2),Is.Not.Null);
            Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,grouped,out var groupedPlan,2,true),Is.Null);
            Assert.That(groupedPlan.HasPreviewTeams,Is.True);
            Assert.That(groupedPlan.SourceOwnerCodeAt(0),Is.EqualTo(3));
            using var teamMatch=Match.CreateAuthored(groupedPlan);
            Assert.That(teamMatch.Relation(0,3),Is.EqualTo(DiplomaticRelation.Ally));
            Assert.That(teamMatch.Relation(0,1),Is.EqualTo(DiplomaticRelation.Enemy));
            Assert.That(teamMatch.Policy(0,3),Is.EqualTo(DiplomaticPolicy.None));
        }

        /// <summary>Only complete, symmetric groups are admitted; raw relation grants are never inferred.</summary>
        [TestCase("valid",true)]
        [TestCase("asymmetric",false)]
        [TestCase("transitive-gap",false)]
        [TestCase("outside-slot",false)]
        [TestCase("unknown-flag",false)]
        [TestCase("one-group",false)]
        public void NativePreviewTeamPatternsFailClosed(string variant,bool expected)
        {
            var fields=new string[4,16];
            for (int i=0;i<4;i++) for (int j=0;j<16;j++) fields[i,j]=i==j?"00000035":j<4 && i/2==j/2?"00000015":"00000000";
            if (variant=="asymmetric") fields[0,1]="00000000";
            if (variant=="transitive-gap") fields[1,2]=fields[2,1]="00000015";
            if (variant=="outside-slot") fields[0,8]="00000015";
            if (variant=="unknown-flag") fields[0,1]="00000005";
            if (variant=="one-group") for (int i=0;i<4;i++) for (int j=0;j<4;j++) if(i!=j) fields[i,j]="00000015";
            var rows=new List<string>();
            for (int i=0;i<4;i++) { var row=new System.Text.StringBuilder(); for (int j=0;j<16;j++) row.Append(fields[i,j]); rows.Add(row.ToString()); }
            Assert.That(NativeMatchPlan.TryPreviewTeams(rows,false,out _),Is.False);
            Assert.That(NativeMatchPlan.TryPreviewTeams(rows,true,out var teams),Is.EqualTo(expected));
            if (expected) Assert.That(teams,Is.EqualTo(new[]{0,0,2,2}));
        }

        /// <summary>Authored unit ownership and recorded level are not replaced with the containing town's owner or level one.</summary>
        [TestCase(0,1,true)]
        [TestCase(14,14,true)]
        [TestCase(101,1,false)]
        public void NativeUnitLevelAndOwnershipArePreserved(int raw,int level,bool expected)
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Element("settlement").Add(System.Xml.Linq.XElement.Parse($"<scriptobj class='GSwordsman' num='40' player='2' x='4000' y='4000' Level='{raw}' healthperc='50'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,2));
            using var match=Match.CreateAuthored(new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2}));
            Assert.That(match.TryGetNativeBinding(40,out var binding),Is.EqualTo(expected));
            if (!expected) return;
            Assert.That(match.TryGetUnit(binding.RuntimeId,out var unit),Is.True);
            Assert.That(unit.Faction,Is.EqualTo(1));
            Assert.That(ClassicProgression.Level(unit.Experience),Is.EqualTo(level));
            Assert.That(unit.Health,Is.EqualTo(ClassicProgression.MaximumHealth(unit)/2));
        }

        /// <summary>Source dock endpoints allow loaded boats even when the authored land center is blocked.</summary>
        [Test]
        public void NativeCargoBoatUsesWaterEndpointAndConservesStock()
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Add(System.Xml.Linq.XElement.Parse("<settlement id='11' player='1' classoffirstbuilding='RShipyard1' gold='500'><scriptobj class='RShipyard1' num='40' x='110' y='24'/></settlement>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            int bit=512+6; files["Terrain.pass.grid"][20+(bit>>3)]|=(byte)(1<<(bit&7));
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,3));
            var baseline=new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2});
            using var match=Match.CreateAuthored(baseline.WithExperimentalWaterPorts(new Dictionary<int,int[]> { {40,new[]{120,24,160,24}} }));
            Assert.That(match.TryGetNativeSettlement(11,out int site),Is.True);
            Assert.That(match.NativeNavigation.IsWalkable(match.SettlementAt(site).Position),Is.False);
            int yard=match.ShipyardAt(site);
            Assert.That(match.CanCreateCargoBoat(1,yard,true,Match.SmallCargoLoad),Is.False);
            Assert.That(match.QueueCreateCargoBoat(0,yard,true,Match.SmallCargoLoad),Is.True);
            match.Step();
            Assert.That(match.UnitCount,Is.EqualTo(1));
            var boat=match.UnitAt(0);
            Assert.That(boat.ClassId,Is.EqualTo(ClassicUnitClass.ShipS));
            Assert.That(boat.CargoGold,Is.EqualTo(250));
            Assert.That(match.SettlementEconomyAt(site).Gold,Is.EqualTo(250));
            match.QueueTransport(0,boat.Id,site,TransportAction.UnloadGold);
            match.Step();
            Assert.That(match.SettlementEconomyAt(site).Gold,Is.EqualTo(500));
            Assert.That(match.LivingCount(0),Is.Zero);
        }

        /// <summary>Land cargo creation uses validated hall access instead of the blocked authored center.</summary>
        [Test]
        public void NativeCargoMuleUsesAdmittedAccessPoint()
        {
            var files=LocalEliminationFiles();
            int bit=187*512+187; files["Terrain.pass.grid"][20+(bit>>3)]|=(byte)(1<<(bit&7));
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],3,2));
            var baseline=new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2});
            var plan=baseline.WithExperimentalAccessPoints(new Dictionary<int,int[]> { {20,new[]{3024,3000}},{21,Array.Empty<int>()},{22,Array.Empty<int>()} });
            using var match=Match.CreateAuthored(plan);
            int site=match.HomeSettlement(0);
            Assert.That(match.NativeNavigation.IsWalkable(match.SettlementAt(site).Position),Is.False);
            Assert.That(match.QueueCreateCargoMule(0,site,true,Match.SmallCargoLoad),Is.True);
            Position access=assembly.Project(3024,3000);
            bool observedSpawn=false;
            // Manual loaded carriers start walking out during their creation tick.
            // Observe the order phase before movement to test the actual spawn point.
            match.Step(phase =>
            {
                if (phase!="orders") return;
                Assert.That(match.UnitCount,Is.EqualTo(1));
                Assert.That(match.UnitAt(0).Position,Is.EqualTo(access));
                observedSpawn=true;
            });
            Assert.That(observedSpawn,Is.True);
            var mule=match.UnitAt(0);
            Assert.That(mule.ClassId,Is.EqualTo(ClassicUnitClass.Wagon));
            Assert.That(match.NativeNavigation.IsWalkable(mule.Position),Is.True);
            Assert.That(mule.Destination,Is.Not.EqualTo(access),"Manual cargo should receive an exterior exit order.");
            Assert.That(mule.CargoGold,Is.EqualTo(250));
            Assert.That(match.SettlementEconomyAt(site).Gold,Is.EqualTo(2250));
            Assert.That(mule.Health,Is.EqualTo(400));
            Assert.That(match.QueueTransport(0,mule.Id,site,TransportAction.UnloadCargo),Is.True);
            for (int i=0;i<20 && !match.WasCargoDelivered(mule.Id);i++) match.Step();
            Assert.That(match.SettlementEconomyAt(site).Gold,Is.EqualTo(2500));
            Assert.That(match.WasCargoDelivered(mule.Id),Is.True);
        }

        /// <summary>Destroying a native gate removes only its experimental dynamic panel; static pass bits stay blocked.</summary>
        [Test]
        public void DestroyedNativeGateDoesNotRecloseOrClearStaticBits()
        {
            var plan=ExperimentalGateFixture().WithExperimentalGatePanels(new Dictionary<int,int[]> { {21,new[]{449*512+62}} });
            using var match=Match.CreateAuthored(plan);
            Assert.That(match.TryGetNativeBinding(21,out var gate),Is.True);
            var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            typeof(Match).GetMethod("DamageStructure",flags).Invoke(match,new object[]{gate.RuntimeId,int.MaxValue});
            Assert.That(match.StructureAt(gate.RuntimeId).Alive,Is.False);
            Assert.That(match.NativeNavigation.IsBlocked(62,449),Is.False);
            Assert.That(match.NativeNavigation.IsBlocked(64,449),Is.True);
            Assert.That(match.QueueGateMode(0,gate.RuntimeId,ClassicGateMode.Closed),Is.False);
            Assert.That(typeof(Match).GetMethod("TrySetNativeGatePanel",flags).Invoke(match,new object[]{gate.RuntimeId,false}),Is.False);
        }

        /// <summary>Neutral empty huts produce one item per interval; picking it up restarts the timer without duplicating inventory.</summary>
        [Test]
        public void NativeWitchHutRespawnsAfterPickup()
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='Witch hut' num='40' player='15' x='4000' y='4000' inventorysize='0'/>"));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='RHero6' num='41' player='1' x='4000' y='4000' Level='0'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],5,2));
            using var match=Match.CreateAuthored(new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2}));
            Assert.That(match.TryGetNativeBinding(40,out var hut),Is.True);
            Assert.That(hut.Kind,Is.EqualTo(NativeBindingKind.WitchHut));
            Assert.That(match.TryGetNativeBinding(41,out var hero),Is.True);
            var tickSetter=typeof(Match).GetProperty("Tick").GetSetMethod(true);
            var resolve=typeof(Match).GetMethod("ResolveNativeWitchHuts",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            tickSetter.Invoke(match,new object[]{Match.WitchHutRespawnTicks-1}); resolve.Invoke(match,null);
            Assert.That(match.GroundItemCount,Is.Zero);
            tickSetter.Invoke(match,new object[]{Match.WitchHutRespawnTicks}); resolve.Invoke(match,null); resolve.Invoke(match,null);
            Assert.That(match.GroundItemCount,Is.EqualTo(1));
            var item=match.GroundItemAt(0).Item;
            Assert.That(item.Kind,Is.EqualTo(ClassicItem.RyeSpikes));
            Assert.That(match.QueueItemPickup(0,hero.RuntimeId,item.Id),Is.True);
            match.Step();
            Assert.That(match.GroundItemCount,Is.Zero);
            Assert.That(match.InventoryAt(0,hero.RuntimeId,0).Id,Is.EqualTo(item.Id));
            int collected=match.Tick;
            tickSetter.Invoke(match,new object[]{collected+Match.WitchHutRespawnTicks-1}); resolve.Invoke(match,null);
            Assert.That(match.GroundItemCount,Is.Zero);
            tickSetter.Invoke(match,new object[]{collected+Match.WitchHutRespawnTicks}); resolve.Invoke(match,null);
            Assert.That(match.GroundItemCount,Is.EqualTo(1));
            Assert.That(match.GroundItemAt(0).Item.Id,Is.Not.EqualTo(item.Id));
        }

        /// <summary>Authored item pickup uses the source GiveDistance and stops on collection, not the legacy two-meter radius.</summary>
        [Test]
        public void NativePickupUsesSourceInteractionDistance()
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='RHero6' num='41' player='1' x='4000' y='4000' Level='0'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,2));
            using var match=Match.CreateAuthored(new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2}));
            Assert.That(match.TryGetNativeBinding(41,out var hero),Is.True);
            var point=assembly.Project(4096,4000);
            int item=match.PlaceItem(ClassicItem.EagleFeather,point);
            Assert.That(item,Is.GreaterThan(0));
            Assert.That(match.QueueItemPickup(0,hero.RuntimeId,item),Is.True);
            match.Step();
            Assert.That(match.InventoryAt(0,hero.RuntimeId,0).Empty,Is.True);
            for (int tick=0;tick<200 && match.GroundItemCount>0;tick++) match.Step();
            Assert.That(match.InventoryAt(0,hero.RuntimeId,0).Id,Is.EqualTo(item));
            Assert.That(match.TryGetUnit(hero.RuntimeId,out var state),Is.True);
            Assert.That(state.Position.DistanceSquared(point),Is.LessThanOrEqualTo(391L*391));
            Assert.That(state.Destination,Is.EqualTo(state.Position));
        }

        /// <summary>Mixed architecture remains opt-in and does not change the declared player nation or original source class.</summary>
        [Test]
        public void MixedHomePreviewPreservesSlotAndSourceArchitecture()
        {
            var files=LocalEliminationFiles();
            var player=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["player0.xml"]));
            player.SetAttributeValue("race","Gaul"); files["player0.xml"]=System.Text.Encoding.UTF8.GetBytes(player.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],3,2));
            var metadata=NativeScenarioMetadata.Load(8192,8192,n=>files[n]);
            Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,metadata,out _),Is.Not.Null);
            Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,metadata,out var plan,experimentalLayout:true),Is.Null);
            Assert.That(plan.HasMixedHomePreview,Is.True);
            using var match=Match.CreateAuthored(plan);
            Assert.That(match.NationOf(0),Is.EqualTo(Civilization.Gaul));
            Assert.That(match.TryGetNativeStructureSource(match.SettlementCenterAt(match.HomeSettlement(0)),out var center),Is.True);
            Assert.That(center.Source.ClassName,Is.EqualTo("RTownhall"));
        }

        /// <summary>Only a single empty Stonehenge may bypass a non-playable Computer owner; no economy or additional troops are admitted.</summary>
        [TestCase("valid",true)]
        [TestCase("stock",false)]
        [TestCase("troop",false)]
        [TestCase("same-owner-troop",false)]
        [TestCase("disabled",false)]
        public void NonPlayableLandmarkPreviewIsObjectScoped(string variant,bool accepted)
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            var site=System.Xml.Linq.XElement.Parse("<settlement id='99' player='14' classoffirstbuilding='Stonehenge1' population='0' gold='0' food='0' maxpopulation='0' maxgold='0' maxfood='0'><scriptobj class='Stonehenge1' num='40' player='14' x='4000' y='4000' healthperc='100' inventorysize='0'/></settlement>");
            int objectCount=4;
            if (variant=="stock") site.SetAttributeValue("gold","1");
            if (variant=="troop") { site.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='RArcher' num='41' player='14' x='4100' y='4000'/>")); objectCount++; }
            if (variant=="same-owner-troop") { objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='RArcher' num='41' player='14' x='4100' y='4000'/>")); objectCount++; }
            if (variant=="disabled")
            {
                var player=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["player13.xml"]));
                player.SetAttributeValue("control","Disabled"); files["player13.xml"]=System.Text.Encoding.UTF8.GetBytes(player.ToString());
            }
            objects.Add(site); files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],objectCount,3));
            var metadata=NativeScenarioMetadata.Load(8192,8192,n=>files[n]);
            Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,metadata,out _),Is.Not.Null);
            string reason=NativeMatchPlan.ReviewLocalEliminationPreview(assembly,metadata,out var plan,experimentalLayout:true);
            Assert.That(reason==null,Is.EqualTo(accepted));
            if (!accepted) return;
            Assert.That(plan.HasUnmappedLandmarkPreview,Is.True);
            Assert.That(plan.TryResolveOwner(14,out _),Is.False);
            var combined=plan.WithExperimentalAccessPoints(new Dictionary<int,int[]> { {20,Array.Empty<int>()},{21,Array.Empty<int>()},{22,Array.Empty<int>()} });
            Assert.That(combined.HasUnmappedLandmarkPreview,Is.True);
            using var match=Match.CreateAuthored(combined);
            Assert.That(match.TryGetNativeBinding(40,out var binding),Is.True);
            Assert.That(binding.Kind,Is.EqualTo(NativeBindingKind.Stonehenge));
        }

        /// <summary>Exact supported victory script names are opt-in except strict elimination; malformed thresholds fail closed.</summary>
        [TestCase("1 Elimination","0",false,true,ClassicVictoryRule.Elimination)]
        [TestCase("1 Elimination","",true,true,ClassicVictoryRule.Elimination)]
        [TestCase("2 Score limit","5000",true,true,ClassicVictoryRule.ScoreLimit)]
        [TestCase("3 Time limit (military rating)","1800",true,true,ClassicVictoryRule.TimeLimitMilitary)]
        [TestCase("4 Time limit (score)","3600",true,true,ClassicVictoryRule.TimeLimitScore)]
        [TestCase("4 Time limit (score)","3600",false,false,ClassicVictoryRule.Elimination)]
        [TestCase("4 Time limit (score)","0",true,false,ClassicVictoryRule.TimeLimitScore)]
        [TestCase("4 Time limit (score)","1000001",true,false,ClassicVictoryRule.TimeLimitScore)]
        [TestCase("4 Time limit (score)"," 10",true,false,ClassicVictoryRule.TimeLimitScore)]
        public void NativeVictoryMetadataIsBounded(string name,string raw,bool experimental,bool accepted,ClassicVictoryRule expected)
        {
            var properties=new Dictionary<string,string>{{"victory_condition",name},{"victory_threshold",raw}};
            Assert.That(NativeMatchPlan.TryPreviewVictory(properties,experimental,out var rule,out int limit),Is.EqualTo(accepted));
            if (accepted) Assert.That(rule,Is.EqualTo(expected));
        }

        /// <summary>Unknown diplomacy, human-only opponents, AI scripts and unsupported rules fail closed.</summary>
        [TestCase("relations","0015",1)]
        [TestCase("control","Human",1)]
        [TestCase("AI","DEFENSIVE",1)]
        [TestCase("bonus","1",1)]
        [TestCase("difficulty","0",1)]
        [TestCase("race","Gaul",0)]
        public void LocalEliminationReviewRejectsUnsupportedSlot(string attribute,string value,int slot)
        {
            var files=LocalEliminationFiles();
            string filename="player"+slot+".xml";
            var player=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files[filename]));
            player.SetAttributeValue(attribute,value);
            files[filename]=System.Text.Encoding.UTF8.GetBytes(player.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],3,2));
            Assert.That(NativeMatchPlan.ReviewLocalEliminationPreview(assembly,
                NativeScenarioMetadata.Load(8192,8192,n=>files[n]),out var plan),Is.Not.Null);
            Assert.That(plan,Is.Null);
        }

        /// <summary>An empty barracks access inventory can use a nearby connected free cell before falling back to the holder.</summary>
        [Test]
        public void AuthoredBarracksUsesConnectedProvisionalExit()
        {
            var files=LocalEliminationFiles();
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],3,2));
            var plan=new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2})
                .WithExperimentalAccessPoints(new Dictionary<int,int[]> {{20,new[]{3011,3011}},{21,Array.Empty<int>()},{22,Array.Empty<int>()}});
            using var match=Match.CreateAuthored(plan);
            var requested=assembly.Project(3200,3000);
            object[] args={0,SettlementService.Barracks,requested,default(Position)};
            var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            Assert.That((bool)typeof(Match).GetMethod("TryRecruitmentExit",flags).Invoke(match,args),Is.True);
            var exit=(Position)args[3];
            Assert.That(match.NativeNavigation.IsWalkable(exit),Is.True);
            Assert.That(match.NativeNavigation.AreStaticallyConnected(exit,assembly.Project(3011,3011)),Is.True);
            Assert.That(exit.DistanceSquared(requested),Is.LessThanOrEqualTo(8000L*8000));
        }

        /// <summary>Blocked barracks access creates a held recruit exactly once, without an illegal field spawn.</summary>
        [Test]
        public void AuthoredBarracksFallbackCreatesHeldRecruit()
        {
            var files=LocalEliminationFiles();
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],3,2));
            var baseline=new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2});
            var plan=baseline.WithExperimentalAccessPoints(new Dictionary<int,int[]> {
                {20,new[]{3011,3011}},{21,new[]{3192,3008}},{22,Array.Empty<int>()} });
            using var match=Match.CreateAuthored(plan);
            var exit=assembly.Project(3192,3008);
            var nav=match.NativeNavigation;
            nav.SetDynamicBlocked(nav.World.XCell(exit.X,nav.CellSizeMillimeters),nav.World.ZCell(exit.Z,nav.CellSizeMillimeters),true);
            Assert.That(match.GetRecruitmentStatus(0,0,ClassicUnitClass.RHastatus),Is.EqualTo(RecruitmentStatus.Available));
            match.QueueRecruit(0,0,ClassicUnitClass.RHastatus);
            for (int tick=0;tick<7*Match.TicksPerSecond;tick++) match.Step();
            Assert.That(match.LivingCount(0),Is.EqualTo(1));
            Assert.That(match.GarrisonCount(0,0),Is.EqualTo(1));
            Assert.That(match.RecruitmentPending(0,0,SettlementService.Barracks),Is.Zero);
            var held=match.UnitAt(0);
            Assert.That(held.HolderSite,Is.EqualTo(1));
            Assert.That(held.OnField,Is.False);
            Assert.That(held.Position,Is.EqualTo(assembly.Project(3000,3000)));
            Assert.That(match.QueueGarrisonExit(0,0),Is.True);
            match.Step();
            Assert.That(match.GarrisonCount(0,0),Is.Zero);
            Assert.That(match.TryGetUnit(held.Id,out var released),Is.True);
            Assert.That(released.OnField,Is.True);
            Assert.That(match.NativeNavigation.IsWalkable(released.Position),Is.True);
        }

        /// <summary>Source owner codes are explicit and unknown codes are never silently converted to neutral.</summary>
        [Test]
        public void NativeOwnerPolicyIsExplicit()
        {
            var files = NativeAssemblyFiles();
            var assembly = new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n => files[n],6,1));
            var options = new ClassicMatchOptions(new[] { Civilization.Roman, Civilization.Gaul });
            var plan = new NativeMatchPlan(assembly,options,new[] {1,2});
            Assert.That(plan.TryResolveOwner(2,out int faction), Is.True);
            Assert.That(faction, Is.EqualTo(1));
            Assert.That(plan.TryResolveOwner(16,out faction), Is.True);
            Assert.That(faction, Is.EqualTo(-1));
            Assert.That(plan.TryResolveOwner(3,out faction), Is.False);
            Assert.Throws<ArgumentException>(() => new NativeMatchPlan(assembly,options,new[] {1,1}));
            Assert.Throws<InvalidOperationException>(() => Match.CreateAuthored(plan));
        }

        /// <summary>Project local mask Y in reverse and round half-cell anchor coordinates down.</summary>
        [Test]
        public void FortificationMaskCandidateProjectsNativeCells()
        {
            var files=NativeAssemblyFiles();
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],6,1));
            var bits=new byte[128*128/8];
            int a=64*128+64,b=65*128+65;
            bits[a>>3]|=(byte)(1<<(a&7)); bits[b>>3]|=(byte)(1<<(b&7));
            var mask=NativeMapGrid.Decode(NativeGridLayer.Pass,GridBytes(16,1,2048,2048,bits),2048,2048);
            int[] cells=assembly.ProjectFortificationMaskCandidate(21,mask);
            Assert.That(cells,Is.EqualTo(new[]{(511-62)*512+62,(511-61)*512+63}));
            Assert.Throws<ArgumentException>(()=>assembly.ProjectFortificationMaskCandidate(20,mask));
            Assert.Throws<ArgumentException>(()=>assembly.ProjectFortificationMaskCandidate(21,assembly.Source.Grid(NativeGridLayer.Pass)));
        }

        /// <summary>Verified scenario start coordinates remain independent of authored economic homes.</summary>
        [Test]
        public void RiversidePlanRetainsSourceStarts()
        {
            var files = NativeAssemblyFiles();
            var assembly = new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n => files[n],6,1));
            void Put(string name,string xml) => files[name] = System.Text.Encoding.UTF8.GetBytes(xml);
            Put("game.xml","<game><properties adventure=\"0\" victory_condition=\"1 Elimination\" victory_threshold=\"0\" season=\"spring\" start_map=\"1\" start_player=\"1\" single_only=\"0\"/></game>");
            Put("map.xml","<map><size x=\"8192\" y=\"8192\"/></map>");
            for (int i=0;i<16;i++)
                Put("player"+i+".xml",$"<playerdata id=\"{i}\" startx=\"{(i==0?7239:1219)}\" starty=\"{(i==0?1691:3179)}\" control=\"{(i<2?"Both":"Computer")}\" race=\"{(i==0?"Roman":"Gaul")}\" AI=\"\" allied=\"0\" bonus=\"-1\"/>");
            var metadata=NativeScenarioMetadata.Load(8192,8192,n=>files[n]);
            var plan=NativeMatchPlan.CreateRiversidePreview(assembly,metadata);
            Assert.That(plan.Options.VictoryRule,Is.EqualTo(ClassicVictoryRule.Elimination));
            Assert.That(plan.TryGetSourceStart(0,out var start),Is.True);
            Assert.That(start,Is.EqualTo(assembly.Project(7239,1691)));
            Assert.That(plan.TryGetSourceStart(1,out start),Is.True);
            Assert.That(start,Is.EqualTo(assembly.Project(1219,3179)));
            Assert.That(plan.TryGetSourceStart(2,out _),Is.False);
            Put("game.xml","<game><properties adventure=\"0\" victory_condition=\"4 Time limit (score)\" season=\"spring\"/></game>");
            Assert.Throws<ArgumentException>(()=>NativeMatchPlan.CreateRiversidePreview(assembly,
                NativeScenarioMetadata.Load(8192,8192,n=>files[n])));
        }

        /// <summary>Overlapping dynamic footprints cannot clear another owner or static terrain.</summary>
        [Test]
        public void DynamicFootprintsAreAtomicAndIndependent()
        {
            var world=WorldLayout.Prototype;
            int width=world.Columns(NavigationGrid.CellSize);
            var mask=new bool[width*world.Rows(NavigationGrid.CellSize)];
            mask[1]=true;
            var nav=new NavigationGrid(mask,world);
            nav.ReplaceDynamicFootprint(10,new[]{1,2,3,3});
            Assert.That(nav.Revision,Is.EqualTo(1));
            nav.ReplaceDynamicFootprint(11,new[]{2,3,4});
            Assert.That(nav.Revision,Is.EqualTo(2));
            nav.ReplaceDynamicFootprint(10,Array.Empty<int>());
            Assert.That(nav.Revision,Is.EqualTo(2));
            Assert.That(nav.IsBlocked(1,0),Is.True);
            Assert.That(nav.IsBlocked(2,0),Is.True);
            Assert.Throws<ArgumentOutOfRangeException>(()=>nav.ReplaceDynamicFootprint(11,new[]{5,-1}));
            Assert.That(nav.IsBlocked(4,0),Is.True);
            nav.ReplaceDynamicFootprint(11,new[]{4,5});
            Assert.That(nav.Revision,Is.EqualTo(3));
            Assert.That(nav.IsBlocked(2,0),Is.False);
            Assert.That(nav.IsBlocked(5,0),Is.True);
            nav.ReplaceDynamicFootprint(11,Array.Empty<int>());
            Assert.That(nav.Revision,Is.EqualTo(4));
            Assert.That(nav.IsBlocked(1,0),Is.True);
            Assert.That(nav.IsBlocked(5,0),Is.False);
        }

        /// <summary>Require the exact observed union before registering an independently established permanent mask and owners.</summary>
        [Test]
        public void SeparatedObstaclesRequireExactUnionAndRetainOverlap()
        {
            var world=WorldLayout.Prototype;
            var observed=new bool[NavigationGrid.Columns*NavigationGrid.Rows];
            var permanent=new bool[observed.Length];
            observed[1]=observed[2]=observed[3]=observed[4]=true; permanent[1]=true;
            var claims=new Dictionary<int,int[]> {{10,new[]{1,2,3}},{11,new[]{3,4}}};
            var nav=NavigationGrid.CreateWithSeparatedObstacles(observed,permanent,claims,world);
            Assert.That(nav.Revision,Is.Zero);
            Assert.That(nav.IsStaticBlocked(1,0),Is.True);
            Assert.That(nav.IsStaticBlocked(2,0),Is.False);
            nav.ReplaceDynamicFootprint(10,Array.Empty<int>());
            Assert.That(nav.IsBlocked(1,0),Is.True);
            Assert.That(nav.IsBlocked(2,0),Is.False);
            Assert.That(nav.IsBlocked(3,0),Is.True);
            nav.ReplaceDynamicFootprint(11,Array.Empty<int>());
            Assert.That(nav.IsBlocked(3,0),Is.False);
            observed[4]=false;
            Assert.Throws<ArgumentException>(()=>NavigationGrid.CreateWithSeparatedObstacles(observed,permanent,claims,world));
            observed[4]=observed[5]=true;
            Assert.Throws<ArgumentException>(()=>NavigationGrid.CreateWithSeparatedObstacles(observed,permanent,claims,world));
        }

        /// <summary>Legacy one-cell obstacles and independent multi-cell owners can coexist without clearing each other.</summary>
        [Test]
        public void DynamicFootprintPreservesLegacyObstacles()
        {
            var world=WorldLayout.Prototype;
            int width=world.Columns(NavigationGrid.CellSize);
            var nav=new NavigationGrid(new bool[width*world.Rows(NavigationGrid.CellSize)],world);
            nav.SetDynamicBlocked(2,0,true);
            nav.ReplaceDynamicFootprint(1,new[]{2,3});
            nav.SetDynamicBlocked(3,0,false);
            Assert.That(nav.IsBlocked(3,0),Is.True);
            nav.ReplaceDynamicFootprint(1,Array.Empty<int>());
            Assert.That(nav.IsBlocked(2,0),Is.True);
            Assert.That(nav.IsBlocked(3,0),Is.False);
            nav.SetDynamicBlocked(2,0,false);
            Assert.That(nav.IsBlocked(2,0),Is.False);
        }

        /// <summary>Coarse land navigation conservatively blocks any native obstacle or water sample.</summary>
        [Test]
        public void NativeAssemblyNavigationUsesSourceMask()
        {
            var files = NativeAssemblyFiles();
            var assembly = new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n => files[n],6,1));
            var nav = assembly.CreateDiagnosticNavigation();
            Assert.That(assembly.IsDiagnosticLandBlocked(0,0), Is.True);
            Assert.That(assembly.IsDiagnosticLandBlocked(16,0), Is.False);
            Assert.That(assembly.IsDiagnosticLandBlocked(128,0), Is.True);
            Assert.That(nav.IsStaticBlocked(0,nav.DepthCells-1), Is.True);
            Assert.That(nav.IsStaticBlocked(1,nav.DepthCells-1), Is.True);
            Assert.That(nav.IsStaticBlocked(2,nav.DepthCells-1), Is.False);
            Assert.That(nav.IsStaticBlocked(0,0), Is.False);
        }

        /// <summary>Chunk meshes retain raw heights, explicit scale, valid indices and identical shared boundaries.</summary>
        [Test]
        public void NativeChunkMeshesShareSourceEdges()
        {
            var files = NativeAssemblyFiles();
            var assembly = new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n => files[n],6,1));
            var a = assembly.BuildTerrainChunk(12,10,20); // northern row of four chunks
            var b = assembly.BuildTerrainChunk(13,10,20);
            Assert.That(a.Columns, Is.EqualTo(64));
            Assert.That(a.Rows, Is.EqualTo(64));
            Assert.That(a.Vertices.Count, Is.EqualTo(65*65));
            Assert.That(a.Indices.Count, Is.EqualTo(64*64*6));
            Assert.That(a.Vertices[0].RawHeight, Is.EqualTo(23));
            Assert.That(a.Vertices[0].Height, Is.EqualTo(30));
            for (int row = 0; row <= a.Rows; row++)
            {
                var left = a.Vertices[row * 65 + 64];
                var right = b.Vertices[row * 65];
                Assert.That(left.Position, Is.EqualTo(right.Position));
                Assert.That(left.Height, Is.EqualTo(right.Height));
                Assert.That(left.TerrainId, Is.EqualTo(right.TerrainId));
            }
            foreach (int index in a.Indices) Assert.That(index, Is.InRange(0,a.Vertices.Count-1));
        }

        /// <summary>Verify the scenario/player payloads and keep inactive off-map coordinates and raw relations.</summary>
        [Test]
        public void NativeScenarioKeepsInactiveSlotCoordinates()
        {
            var files = new Dictionary<string, byte[]>();
            void Put(string name, string xml) => files[name] = System.Text.Encoding.UTF8.GetBytes(xml);
            Put("game.xml", "<game><properties adventure=\"0\" victory_condition=\"1 Elimination\" season=\"spring\"/></game>");
            Put("map.xml", "<map><size x=\"8192\" y=\"8192\"/><expl NoFog=\"0\"/></map>");
            for (int i = 0; i < 16; i++)
                Put("player"+i+".xml", $"<playerdata id=\"{i}\" startx=\"{(i == 6 ? 9000 : 0)}\" starty=\"0\" control=\"{(i < 2 ? "Both" : "Disabled")}\" relations=\"000035\"/>");
            var metadata = NativeScenarioMetadata.Load(8192,8192,n => files[n]);
            Assert.That(metadata.Players.Count, Is.EqualTo(16));
            Assert.That(metadata.Players[6].X, Is.EqualTo(9000));
            Assert.That(metadata.Players[6].HumanCapable, Is.False);
            Assert.That(metadata.Players[0].AiCapable, Is.True);
            Assert.That(metadata.Players[0].Attributes["relations"], Is.EqualTo("000035"));
            Assert.That(metadata.GameProperties["victory_condition"], Is.EqualTo("1 Elimination"));
            Put("player0.xml","<playerdata id=\"0\" startx=\"9000\" starty=\"0\" control=\"Both\"/>");
            Assert.Throws<System.IO.InvalidDataException>(() => NativeScenarioMetadata.Load(8192,8192,n => files[n]));
        }

        /// <summary>Decode paired Riverside tree samples into type and four-unit XY offsets.</summary>
        [TestCase(62466,2,16,60)]
        [TestCase(514,2,8,0)]
        [TestCase(24066,2,56,20)]
        [TestCase(47362,2,36,44)]
        [TestCase(19202,2,44,16)]
        [TestCase(39938,2,48,36)]
        public void NativeDecorationOffsets(int raw,int type,int x,int y)
        {
            Assert.That(NativeWorldAssembly.TryDecodeDecoration(raw,out int actual,out int ox,out int oy),Is.True);
            Assert.That(actual,Is.EqualTo(type));
            Assert.That(ox,Is.EqualTo(x)); Assert.That(oy,Is.EqualTo(y));
        }

        [Test]
        public void EmptyDecorationAndInvalidSample()
        {
            Assert.That(NativeWorldAssembly.TryDecodeDecoration(0,out _,out _,out _),Is.False);
            Assert.Throws<ArgumentOutOfRangeException>(() => NativeWorldAssembly.TryDecodeDecoration(65536,out _,out _,out _));
        }

        /// <summary>Every family supports reproducible heights and five reachable settlements on multiple scales.</summary>
        [TestCase(MapFamily.Continent, 1, int.MinValue)] [TestCase(MapFamily.Continent, 4, -792389973)]
        [TestCase(MapFamily.Coastal, 1, int.MinValue)] [TestCase(MapFamily.Coastal, 4, -792389973)]
        [TestCase(MapFamily.Island, 1, int.MinValue)] [TestCase(MapFamily.Island, 4, -792389973)]
        [TestCase(MapFamily.SmallIslands, 1, int.MinValue)] [TestCase(MapFamily.SmallIslands, 4, -792389973)]
        [TestCase(MapFamily.LargeIslands, 1, int.MinValue)] [TestCase(MapFamily.LargeIslands, 4, -792389973)]
        [TestCase(MapFamily.Mountainous, 1, int.MinValue)] [TestCase(MapFamily.Mountainous, 4, -792389973)]
        [TestCase(MapFamily.Mediterranean, 1, int.MinValue)] [TestCase(MapFamily.Mediterranean, 4, -792389973)]
        public void FamilyIsPlayable(MapFamily family, int scale, int seed)
        {
            var world = WorldLayout.FromScale(scale);
            var terrain = new ProceduralTerrain(world, seed, family);
            var other = new ProceduralTerrain(world, seed, family);
            var navigation = terrain.CreateNavigation();
            int water = 0;
            for (int z = 0; z < terrain.Rows; z++)
                for (int x = 0; x < terrain.Columns; x++)
                {
                    TerrainSurface surface = terrain.SurfaceAt(x, z);
                    Assert.That(other.SurfaceAt(x, z), Is.EqualTo(surface));
                    Assert.That(navigation.IsStaticBlocked(x, z), Is.EqualTo(surface == TerrainSurface.Water || surface == TerrainSurface.Rock));
                    if (surface != TerrainSurface.Water) continue;
                    water++;
                    Assert.That(terrain.Hydrology.DepthAt(x, z), Is.GreaterThan(0));
                    Assert.That(terrain.SurfaceHeightAt(navigation.GetCellCenter(x, z)), Is.EqualTo(WorldHydrology.SurfaceLevel));
                }
            for (int z = 0; z <= terrain.Rows; z++)
                for (int x = 0; x <= terrain.Columns; x++)
                    Assert.That(other.VertexHeight(x, z), Is.EqualTo(terrain.VertexHeight(x, z)));
            if (family == MapFamily.Continent || family == MapFamily.Mountainous) Assert.That(water, Is.GreaterThan(0));
            else Assert.That(water, Is.GreaterThan(terrain.Columns * terrain.Rows / 10));
            using var match = new Match(navigation: navigation, terrain: terrain);
            Assert.That(match.SettlementCount, Is.EqualTo(5));
            Assert.That(match.UnitCount, Is.EqualTo(18));
            for (int i = 0; i < match.SettlementCount; i++)
            {
                Position p = match.SettlementAt(i).Position;
                Assert.That(p, Is.EqualTo(terrain.SettlementPosition(i)));
                Assert.That(p, Is.EqualTo(other.SettlementPosition(i)));
                Assert.That(terrain.HeightAt(p), Is.Zero);
                Assert.That(navigation.IsWalkable(p), Is.True);
                Assert.That(navigation.TryGetWaypoint(p, match.SettlementAt(0).Position, out _), Is.True);
                for (int j = 0; j < i; j++) Assert.That(p.DistanceSquared(match.SettlementAt(j).Position), Is.GreaterThanOrEqualTo(12000L * 12000));
            }
            match.QueueRecruit(0, UnitKind.Infantry);
            match.Step();
            Assert.That(match.LivingCount(0), Is.EqualTo(10));
            for (int i = 0; i < match.UnitCount; i++) Assert.That(navigation.IsWalkable(match.UnitAt(i).Position), Is.True);
        }

        /// <summary>Sea separates land components without converting the other islands into impassable rock.</summary>
        [TestCase(MapFamily.SmallIslands, 1)] [TestCase(MapFamily.LargeIslands, 2)] [TestCase(MapFamily.Mediterranean, 4)]
        public void DisconnectedLandCannotBeReachedOnFoot(MapFamily family, int scale)
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(scale), 1729, family);
            var navigation = terrain.CreateNavigation();
            Position home = terrain.SettlementPosition(0);
            var visited = new bool[terrain.Columns * terrain.Rows];
            var queue = new Queue<int>();
            int start = terrain.World.ZCell(home.Z, ProceduralTerrain.Step) * terrain.Columns + terrain.World.XCell(home.X, ProceduralTerrain.Step);
            visited[start] = true; queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int cell = queue.Dequeue(), x = cell % terrain.Columns, z = cell / terrain.Columns;
                Visit(x - 1, z); Visit(x + 1, z); Visit(x, z - 1); Visit(x, z + 1);
            }
            for (int z = 0; z < terrain.Rows; z++)
                for (int x = 0; x < terrain.Columns; x++)
                {
                    if (visited[z * terrain.Columns + x] || terrain.SurfaceAt(x, z) != TerrainSurface.Grass) continue;
                    Assert.That(navigation.TryGetWaypoint(home, navigation.GetCellCenter(x, z), out _), Is.False);
                    return;
                }
            Assert.Fail("Expected a separate walkable landmass.");

            void Visit(int x, int z)
            {
                if (x < 0 || x >= terrain.Columns || z < 0 || z >= terrain.Rows) return;
                int i = z * terrain.Columns + x;
                if (visited[i] || navigation.IsStaticBlocked(x, z)) return;
                visited[i] = true; queue.Enqueue(i);
            }
        }

        /// <summary>The mountain family alters relief rather than simply renaming the continental layout.</summary>
        [Test]
        public void MountainousReliefIsDistinct()
        {
            var world = WorldLayout.FromScale(2);
            var continent = new ProceduralTerrain(world, 1729);
            var mountains = new ProceduralTerrain(world, 1729, MapFamily.Mountainous);
            int different = 0, rocks = 0;
            for (int z = 0; z < mountains.Rows; z++)
                for (int x = 0; x < mountains.Columns; x++)
                {
                    if (mountains.VertexHeight(x, z) != continent.VertexHeight(x, z)) different++;
                    if (mountains.SurfaceAt(x, z) == TerrainSurface.Rock) rocks++;
                    Assert.That(Math.Abs(mountains.VertexHeight(x, z)), Is.LessThanOrEqualTo(ProceduralTerrain.MaximumHeight));
                }
            Assert.That(different, Is.GreaterThan(0));
            Assert.That(rocks, Is.GreaterThan(0));
        }

        /// <summary>Reject unknown serialized map family identifiers instead of silently generating another map.</summary>
        [Test]
        public void InvalidFamilyIsRejected() => Assert.Throws<ArgumentOutOfRangeException>(() => new ProceduralTerrain(WorldLayout.Prototype, 0, (MapFamily)99));

        /// <summary>Independent source soldiers are bound without adding a playable faction or treating art as missing.</summary>
        [Test]
        public void AuthoredIndependentGuardAndStaticDiagnostics()
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='GArcher' num='40' player='15' x='4008' y='4008' Level='16' inventorysize='0'/>"));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='Boulder' num='41' x='4100' y='4100'/>"));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='Fish' num='42' x='4200' y='4200'/>"));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='UnknownSourceClass' num='43' x='4300' y='4300'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],7,2));
            using var match=Match.CreateAuthored(new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2}));
            Assert.That(match.NativeGuardCount,Is.EqualTo(1));
            Assert.That(match.UnitCount,Is.Zero);
            Assert.That(match.NativeGuardAt(0).SourceOwner,Is.EqualTo(15));
            Assert.That(match.NativeGuardAt(0).Experience,Is.EqualTo(ClassicProgression.Threshold(16)));
            Assert.That(match.TryGetNativeBinding(40,out var guard),Is.True);
            Assert.That(guard.Kind,Is.EqualTo(NativeBindingKind.NeutralGuard));
            Assert.That(match.NativeStaticOnlyCount,Is.EqualTo(2));
            Assert.That(match.NativeMissingClasses()["Unknown/UnknownSourceClass"],Is.EqualTo(1));
        }

        /// <summary>Nearby free cells allow a hut to produce items without removing its original footprint.</summary>
        [Test]
        public void NativeHutAccessBeyondOldRadius()
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='Witch hut' num='40' player='15' x='4808' y='4808' inventorysize='0'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            for (int y=297;y<=303;y++) for (int x=297;x<=303;x++)
                files["Terrain.pass.grid"][20+y*64+x/8] |= (byte)(1<<(x%8));
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,2));
            using var match=Match.CreateAuthored(new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2}));
            Assert.That(match.NativeNavigation.IsWalkable(assembly.Project(4808,4808)),Is.False);
            Assert.That(match.TryGetNativeBinding(40,out var hut),Is.True);
            Assert.That(hut.Kind,Is.EqualTo(NativeBindingKind.WitchHut));
        }


        /// <summary>A terrestrial animal on a blocked projection boundary may use a nearby free cell.</summary>
        [Test]
        public void NativeDeerUsesAdjacentFreeCellWithoutClearingPassBits()
        {
            var files=LocalEliminationFiles();
            var objects=System.Xml.Linq.XElement.Parse(System.Text.Encoding.UTF8.GetString(files["map.obj.xml"]));
            objects.Add(System.Xml.Linq.XElement.Parse("<scriptobj class='Deer' num='40' player='15' x='4008' y='4000'/>"));
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(objects.ToString());
            files["Terrain.pass.grid"][20+249*64+250/8] |= (byte)(1<<(250%8));
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,2));
            using var match=Match.CreateAuthored(new NativeMatchPlan(assembly,new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2}));
            Assert.That(match.NativeNavigation.IsWalkable(assembly.Project(4008,4000)),Is.False);
            Assert.That(match.TryGetNativeBinding(40,out var deer),Is.True);
            Assert.That(deer.Kind,Is.EqualTo(NativeBindingKind.Wildlife));
            Assert.That(match.NativeNavigation.IsWalkable(assembly.Project(4008,4000)),Is.False);
        }


        /// <summary>A short melee range must not admit a strike through a blocked authored terrain cell.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void AuthoredMeleeRespectsPhysicalStrikePath(bool blocked)
        {
            var files=NativeAssemblyFiles();
            int wall=5500/16;
            if (blocked)
                for (int y=0;y<512;y++)
                {
                    int bit=y*512+wall;
                    files["Terrain.pass.grid"][20+(bit>>3)]|=(byte)(1<<(bit&7));
                }
            files["map.obj.xml"]=System.Text.Encoding.UTF8.GetBytes(
                "<mapobject><settlement id='8' player='1' classoffirstbuilding='RTownhall'><scriptobj class='RTownhall' num='20' x='3000' y='3000'/></settlement>" +
                "<settlement id='10' player='2' classoffirstbuilding='GTownhall'><scriptobj class='GTownhall' num='22' x='6008' y='6008'/></settlement>" +
                $"<scriptobj class='RHastatus' num='23' player='1' x='{wall*16-8}' y='4008'/>" +
                $"<scriptobj class='GSwordsman' num='24' player='2' x='{wall*16+24}' y='4008'/></mapobject>");
            var assembly=new NativeWorldAssembly(NativeWorldSource.Load(8192,8192,n=>files[n],4,2));
            using var match=Match.CreateAuthored(new NativeMatchPlan(assembly,
                new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}),new[]{1,2}));
            Assert.That(match.TryGetNativeBinding(23,out var attacker),Is.True);
            Assert.That(match.TryGetNativeBinding(24,out var defender),Is.True);
            Assert.That(match.TryGetUnit(attacker.RuntimeId,out var a),Is.True);
            Assert.That(match.TryGetUnit(defender.RuntimeId,out var b),Is.True);
            Assert.That(a.Position.DistanceSquared(b.Position),Is.LessThanOrEqualTo((long)match.GetUnitSpec(a).Range*match.GetUnitSpec(a).Range));
            Assert.That(match.NativeNavigation.HasDirectRoute(a.Position,b.Position),Is.EqualTo(!blocked));
            match.Step();
            Assert.That(match.TryGetUnit(attacker.RuntimeId,out a),Is.True);
            Assert.That(a.AttackWindup>0,Is.EqualTo(!blocked));
        }

    }
}
