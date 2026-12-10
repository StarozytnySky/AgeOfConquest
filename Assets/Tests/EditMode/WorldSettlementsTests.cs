using System;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    /// <summary>Shared placement, connectivity, compatibility and simulation regressions.</summary>
    public sealed class WorldSettlementsTests
    {
        /// <summary>Every family has deterministic, safe extra sites without modifying the existing terrain or home sites.</summary>
        [TestCase(MapFamily.Continent, 4, 1729)]
        [TestCase(MapFamily.Coastal, 2, -17)]
        [TestCase(MapFamily.Island, 2, int.MinValue)]
        [TestCase(MapFamily.SmallIslands, 4, 17)]
        [TestCase(MapFamily.LargeIslands, 2, 0)]
        [TestCase(MapFamily.Mountainous, 4, int.MaxValue)]
        [TestCase(MapFamily.Mediterranean, 1, -1)]
        public void ReproducibleConnectedSites(MapFamily family, int scale, int seed)
        {
            var world = WorldLayout.FromScale(scale);
            var classic = new ProceduralTerrain(world, seed, family);
            var a = new ProceduralTerrain(world, seed, family, SettlementDensity.Dense);
            var b = new ProceduralTerrain(world, seed, family, SettlementDensity.Dense);
            Assert.That(a.Settlements.Count, Is.InRange(5, a.Settlements.RequestedCount));
            Assert.That(a.Settlements.Count, Is.EqualTo(b.Settlements.Count));
            Assert.That(a.Settlements.ReachedTarget, Is.EqualTo(a.Settlements.Count == a.Settlements.RequestedCount));
            var plants = new WorldVegetation(a, ForestDensity.Dense);
            var nav = plants.CreateNavigation();
            bool[] reachable = Flood(nav, a.SettlementPosition(0));
            for (int i = 0; i < a.Settlements.Count; i++)
            {
                var site = a.Settlements.At(i); var other = b.Settlements.At(i);
                Assert.That(site.Id, Is.EqualTo(i)); Assert.That(site.Position, Is.EqualTo(other.Position));
                Assert.That(site.Kind, Is.EqualTo(other.Kind)); Assert.That(site.NearWater, Is.EqualTo(other.NearWater));
                Assert.That(site.HomeFaction, Is.EqualTo(i < 2 ? i : -1));
                int x = world.XCell(site.Position.X, ProceduralTerrain.Step), z = world.ZCell(site.Position.Z, ProceduralTerrain.Step);
                Assert.That(reachable[z * a.Columns + x], Is.True);
                if (i < 5) { Assert.That(site.Position, Is.EqualTo(classic.SettlementPosition(i))); continue; }
                for (int j = 0; j < i; j++) Assert.That(site.Position.DistanceSquared(a.SettlementPosition(j)),
                    Is.GreaterThanOrEqualTo((long)WorldSettlements.ExtraSeparation * WorldSettlements.ExtraSeparation));
                int low = int.MaxValue, high = int.MinValue, pad = WorldSettlements.SitePadCells;
                for (int dz = -pad; dz <= pad; dz++) for (int dx = -pad; dx <= pad; dx++)
                    Assert.That(nav.IsStaticBlocked(x + dx, z + dz), Is.False);
                for (int dz = -pad; dz <= pad + 1; dz++) for (int dx = -pad; dx <= pad + 1; dx++)
                {
                    int height = a.VertexHeight(x + dx, z + dz);
                    low = Math.Min(low, height); high = Math.Max(high, height);
                }
                Assert.That(high - low, Is.LessThanOrEqualTo(WorldSettlements.MaximumSiteRise));
            }
            for (int z = 0; z <= a.Rows; z++) for (int x = 0; x <= a.Columns; x++)
                Assert.That(a.VertexHeight(x,z), Is.EqualTo(classic.VertexHeight(x,z)));
            for (int chunk = 0; chunk < world.ChunkCount; chunk++)
                foreach (Plant plant in plants.PlantsInChunk(chunk))
                    for (int i = 5; i < a.Settlements.Count; i++)
                        Assert.That(plant.Position.DistanceSquared(a.SettlementPosition(i)), Is.GreaterThan(11500L * 11500));
        }

        /// <summary>Requested counts are bounded and automatic density increases with world area.</summary>
        [Test]
        public void TargetsAndValidation()
        {
            foreach (int scale in new[] {1, 2, 4, 8})
            {
                var world = WorldLayout.FromScale(scale);
                Assert.That(WorldSettlements.TargetCount(world, SettlementDensity.Classic), Is.EqualTo(5));
                int sparse = WorldSettlements.TargetCount(world, SettlementDensity.Sparse);
                int normal = WorldSettlements.TargetCount(world, SettlementDensity.Normal);
                int dense = WorldSettlements.TargetCount(world, SettlementDensity.Dense);
                Assert.That(sparse, Is.LessThan(normal)); Assert.That(normal, Is.LessThan(dense));
                Assert.That(dense, Is.LessThanOrEqualTo(WorldSettlements.MaximumCount));
                Assert.That(WorldSettlements.TargetCount(world, SettlementDensity.Classic, 17), Is.EqualTo(17));
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => WorldSettlements.TargetCount(WorldLayout.Prototype, SettlementDensity.Normal, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => WorldSettlements.TargetCount(WorldLayout.Prototype, SettlementDensity.Normal, 97));
            Assert.Throws<ArgumentOutOfRangeException>(() => WorldSettlements.TargetCount(WorldLayout.Prototype, (SettlementDensity)255));
        }

        /// <summary>On a roomy world the explicit target yields cities, forts and villages integrated into the match.</summary>
        [Test]
        public void ExpandedMatchUsesAllSites()
        {
            var world = WorldLayout.FromScale(4);
            var terrain = new ProceduralTerrain(world, 1729, MapFamily.Continent, SettlementDensity.Normal, 9);
            Assert.That(terrain.Settlements.Count, Is.EqualTo(9));
            Assert.That(terrain.Settlements.At(5).Kind, Is.EqualTo(SettlementKind.City));
            Assert.That(terrain.Settlements.At(7).Kind, Is.EqualTo(SettlementKind.Fortress));
            using var match = new Match(navigation: new WorldVegetation(terrain).CreateNavigation(), world: world, terrain: terrain);
            Assert.That(match.SettlementCount, Is.EqualTo(9)); Assert.That(match.UnitCount, Is.EqualTo(18));
            for (int i = 0; i < match.SettlementCount; i++)
            {
                var state = match.SettlementAt(i); var site = terrain.Settlements.At(i);
                Assert.That(state.Id, Is.EqualTo(site.Id)); Assert.That(state.Kind, Is.EqualTo(site.Kind));
                Assert.That(state.Fortress, Is.EqualTo(site.Kind == SettlementKind.Fortress));
                Assert.That(state.Owner, Is.EqualTo(site.HomeFaction)); Assert.That(state.Position, Is.EqualTo(site.Position));
            }
            for (int i = 0; i < Match.TicksPerSecond; i++) match.Step();
            Assert.That(match.Result, Is.EqualTo(MatchResult.Running)); Assert.That(match.GetStock(0).Gold, Is.EqualTo(304));
        }

        /// <summary>Capture generated cities and neutral forts without changing the home-only victory rule.</summary>
        [TestCase(5, 12, 12)]
        [TestCase(7, 4, 5)]
        public void ExtraSiteCaptureAndIncome(int index, int gold, int food)
        {
            var world = WorldLayout.FromScale(4);
            var terrain = new ProceduralTerrain(world, 1729, MapFamily.Continent, SettlementDensity.Normal, 9);
            // Test double places one unit at a valid site, isolating capture/income from movement and AI.
            using var match = new Match(new StationaryCaptureBackend(terrain.SettlementPosition(index)),
                navigation: terrain.CreateNavigation(), world: world, terrain: terrain);
            for (int tick = 0; tick < Match.CaptureDuration - 1; tick++) match.Step();
            Assert.That(match.SettlementAt(index).Owner, Is.EqualTo(-1));
            match.Step();
            Assert.That(match.SettlementAt(index).Owner, Is.EqualTo(0));
            Assert.That(match.Result, Is.EqualTo(MatchResult.Running));
            Assert.That(match.GetStock(0).Gold, Is.EqualTo(300 + 5 * 4 + gold));
            Assert.That(match.GetStock(0).Food, Is.EqualTo(220 + 5 * 5 + food));
        }

        /// <summary>Controlled movement fixture for testing capture and production independently of routing.</summary>
        private sealed class StationaryCaptureBackend : IMovementBackend
        {
            private readonly Position site;
            public StationaryCaptureBackend(Position site) { this.site = site; }
            /// <summary>Hold every unit stationary and place the first hero at the test site.</summary>
            public void Execute(MovementInput[] input, Position[] output, int count)
            {
                for (int i = 0; i < count; i++) output[i] = i == 0 ? site : input[i].From;
            }
            /// <summary>No external resources are owned by this fixture.</summary>
            public void Dispose() { }
        }

        /// <summary>A crowded island returns a valid shortfall instead of forcing overlapping sites.</summary>
        [Test]
        public void CapacityShortfallIsExplicit()
        {
            var terrain = new ProceduralTerrain(WorldLayout.Prototype, 1729, MapFamily.SmallIslands, SettlementDensity.Dense, 96);
            Assert.That(terrain.Settlements.RequestedCount, Is.EqualTo(96));
            Assert.That(terrain.Settlements.Count, Is.InRange(5, 95));
            Assert.That(terrain.Settlements.ReachedTarget, Is.False);
        }

        /// <summary>Independently verify four-connected walkability after vegetation is added.</summary>
        private static bool[] Flood(NavigationGrid nav, Position origin)
        {
            int w = nav.WidthCells, h = nav.DepthCells;
            var seen = new bool[w*h]; var queue = new int[seen.Length]; int head = 0, tail = 0;
            Visit(nav.World.ZCell(origin.Z, ProceduralTerrain.Step) * w + nav.World.XCell(origin.X, ProceduralTerrain.Step));
            while (head < tail)
            {
                int i = queue[head++], x = i % w, z = i / w;
                if (x > 0) Visit(i-1); if (x+1 < w) Visit(i+1);
                if (z > 0) Visit(i-w); if (z+1 < h) Visit(i+w);
            }
            return seen;
            void Visit(int cell)
            {
                if (seen[cell] || nav.IsStaticBlocked(cell%w,cell/w)) return;
                seen[cell] = true; queue[tail++] = cell;
            }
        }
    }
}
