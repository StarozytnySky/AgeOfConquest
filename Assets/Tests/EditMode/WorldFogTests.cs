using System;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    /// <summary>Exercise faction-private exploration and the sampled sight rasterizer without Unity.</summary>
    public sealed class WorldFogTests
    {
        /// <summary>Build a living source with a stable identity.</summary>
        private static UnitState Source(int id, int faction, Position position, UnitKind kind = UnitKind.Infantry) =>
            new UnitState { Id = id, Faction = faction, Position = position, Health = 100, Kind = kind, TargetId = -1 };

        /// <summary>Both factions start unknown; moving or retiring a source preserves exploration only.</summary>
        [Test]
        public void ExplorationIsPrivateAndPersistent()
        {
            var fog = new WorldFog(WorldLayout.Prototype, 0);
            using var units = new ManagedUnitStore();
            var left = new Position(-40000, 0); var right = new Position(40000, 0);
            units.Add(Source(0, 0, left)); units.Add(Source(1, 1, right));
            fog.Refresh(units, Array.Empty<SettlementState>());
            Assert.That(fog.At(0, left), Is.EqualTo(FogState.Visible));
            Assert.That(fog.At(1, left), Is.EqualTo(FogState.Unexplored));
            Assert.That(fog.At(0, right), Is.EqualTo(FogState.Unexplored));
            int explored = fog.ExploredCells(0);
            units[0] = Source(0, 0, right);
            fog.Refresh(units, Array.Empty<SettlementState>());
            Assert.That(fog.At(0, left), Is.EqualTo(FogState.Remembered));
            Assert.That(fog.At(0, right), Is.EqualTo(FogState.Visible));
            Assert.That(fog.ExploredCells(0), Is.GreaterThan(explored));
            units.RemoveAtSwap(0);
            fog.Refresh(units, Array.Empty<SettlementState>());
            Assert.That(fog.VisibleCells(0), Is.Zero);
            Assert.That(fog.At(0, right), Is.EqualTo(FogState.Remembered));
            Assert.That(fog.CanSee(0, units[0]), Is.False);
        }

        /// <summary>Unchanged source cells do not dirty the GPU mask; dead and neutral sources reveal nothing.</summary>
        [Test]
        public void StableSourcesDoNotChangeRevision()
        {
            var fog = new WorldFog(WorldLayout.Prototype, 1);
            using var units = new ManagedUnitStore();
            units.Add(Source(0, 0, new Position(0,0)));
            var sites = new[] { new SettlementState { Owner = -1, Position = new Position(40000,0) } };
            fog.Refresh(units, sites);
            int revision = fog.Revision(0);
            units[0] = Source(0,0,new Position(100,100)); fog.Refresh(units, sites);
            Assert.That(fog.Revision(0), Is.EqualTo(revision));
            Assert.That(fog.VisibleCells(1), Is.Zero);
            UnitState dead = units[0]; dead.Health = 0; units[0] = dead; fog.Refresh(units, sites);
            Assert.That(fog.VisibleCells(0), Is.Zero);
            Assert.That(fog.Revision(0), Is.GreaterThan(revision));
        }

        /// <summary>Explicit own-only masks must match default visibility, even with eight factions.</summary>
        [TestCase(2)] [TestCase(8)]
        public void OwnOnlyMaskMatchesDefault(int factions)
        {
            var world = WorldLayout.Prototype;
            var expected = new WorldFog(world, 0, factions);
            var actual = new WorldFog(world, 0, factions);
            using var units = new ManagedUnitStore();
            var masks = new int[factions];
            for (int faction = 0; faction < factions; faction++)
            {
                masks[faction] = 1 << faction;
                units.Add(Source(faction, faction, new Position(-40000 + faction * 10000, 0)));
            }
            expected.Refresh(units, Array.Empty<SettlementState>());
            actual.Refresh(units, Array.Empty<SettlementState>(), sharedSight: masks);
            for (int faction = 0; faction < factions; faction++)
            {
                Assert.That(actual.VisibleCells(faction), Is.EqualTo(expected.VisibleCells(faction)));
                for (int z = 0; z < actual.Rows; z++) for (int x = 0; x < actual.Columns; x++)
                    if (actual.At(faction, x, z) != expected.At(faction, x, z))
                        Assert.Fail($"Mask mismatch at {faction}/{x}/{z}");
            }
        }

        /// <summary>The highest 32-bit faction bit is a real viewer, not a negative sentinel.</summary>
        [Test]
        public void HighestRosterBitSharesOnlyExplicitVision()
        {
            var fog=new WorldFog(WorldLayout.Prototype,0,Match.RosterCapacity);
            using var units=new ManagedUnitStore();
            var point=new Position(0,0);
            units.Add(Source(0,0,point));
            var masks=new int[Match.RosterCapacity];
            for (int f=0;f<masks.Length;f++) masks[f]=1<<f;
            masks[0]|=1<<31;
            fog.Refresh(units,Array.Empty<SettlementState>(),sharedSight:masks);
            Assert.That(fog.At(31,point),Is.EqualTo(FogState.Visible));
            Assert.That(fog.At(30,point),Is.EqualTo(FogState.Unexplored));
        }

        /// <summary>Direct grants may include high faction bits but cannot become transitive.</summary>
        [Test]
        public void SparseSharedMaskDoesNotLeakVision()
        {
            var fog = new WorldFog(WorldLayout.Prototype, 0, 8);
            using var units = new ManagedUnitStore();
            var left = new Position(-40000, 0);
            var right = new Position(40000, 0);
            units.Add(Source(0, 0, left));
            units.Add(Source(1, 7, right));
            var masks = new[] { (1 << 0) | (1 << 7), 2, 4, 8, 16, 32, 64, (1 << 7) | (1 << 6) };
            fog.Refresh(units, Array.Empty<SettlementState>(), sharedSight: masks);
            Assert.That(fog.At(7, left), Is.EqualTo(FogState.Visible));
            Assert.That(fog.At(6, left), Is.EqualTo(FogState.Unexplored));
            Assert.That(fog.At(6, right), Is.EqualTo(FogState.Visible));
            masks[0] = 1;
            fog.Refresh(units, Array.Empty<SettlementState>(), sharedSight: masks);
            Assert.That(fog.At(7, left), Is.EqualTo(FogState.Remembered));
        }

        /// <summary>Compare the optimized span fill with a brute-force cell-radius oracle at map borders and overlaps.</summary>
        [TestCase(1)] [TestCase(8)]
        public void RasterMatchesCircleOracle(int scale)
        {
            var world = WorldLayout.FromScale(scale); var fog = new WorldFog(world, 0);
            using var units = new ManagedUnitStore();
            units.Add(Source(0,0,new Position(-world.HalfWidth,-world.HalfDepth)));
            units.Add(Source(1,0,new Position(-world.HalfWidth,-world.HalfDepth), UnitKind.Hero));
            units.Add(Source(2,0,new Position(10000,0), UnitKind.Cavalry));
            units.Add(Source(3,1,new Position(world.HalfWidth,world.HalfDepth), UnitKind.Hero));
            fog.Refresh(units, Array.Empty<SettlementState>());
            for (int f = 0; f < 2; f++)
            {
                int count = 0;
                for (int z = 0; z < fog.Rows; z++) for (int x = 0; x < fog.Columns; x++)
                {
                    bool expected = false;
                    for (int i = 0; i < units.Count; i++)
                    {
                        UnitState u = units[i]; if (u.Faction != f) continue;
                        int r = u.Kind == UnitKind.Hero ? 8 : u.Kind == UnitKind.Cavalry ? 7 : 5;
                        int dx = x - world.XCell(u.Position.X,WorldFog.CellSize), dz = z - world.ZCell(u.Position.Z,WorldFog.CellSize);
                        expected |= dx*dx+dz*dz <= r*r;
                    }
                    if (expected) count++;
                    if ((fog.At(f,x,z) == FogState.Visible) != expected) Assert.Fail($"Mismatch at {f}/{x}/{z}");
                }
                Assert.That(fog.VisibleCells(f), Is.EqualTo(count));
            }
            Assert.That(fog.At(0,new Position(world.HalfWidth+1,0)), Is.EqualTo(FogState.Unexplored));
        }

        /// <summary>Never update the remembered owner of a settlement outside a faction's vision.</summary>
        [Test]
        public void SettlementIntelligenceDoesNotLeak()
        {
            var fog = new WorldFog(WorldLayout.Prototype, 1);
            using var units = new ManagedUnitStore();
            var p = new Position(20000,0);
            var sites = new[] { new SettlementState { Id=0, Owner=-1, Position=p, Kind=SettlementKind.City } };
            fog.Refresh(units, sites); Assert.That(fog.TryRecall(0,0,out _), Is.False);
            units.Add(Source(0,0,p)); fog.Refresh(units, sites);
            Assert.That(fog.TryRecall(0,0,out SettlementState seen), Is.True); Assert.That(seen.Owner, Is.EqualTo(-1));
            units.RemoveAtSwap(0); sites[0].Owner = 1; fog.Refresh(units, sites);
            Assert.That(fog.TryRecall(0,0,out seen), Is.True); Assert.That(seen.Owner, Is.EqualTo(-1));
            Assert.That(fog.TryRecall(1,0,out seen), Is.True); Assert.That(seen.Owner, Is.EqualTo(1));
            units.Add(Source(1,0,p)); fog.Refresh(units, sites);
            Assert.That(fog.TryRecall(0,0,out seen), Is.True); Assert.That(seen.Owner, Is.EqualTo(1));
        }

        /// <summary>Hidden attack IDs are rejected; blind movement remains legal.</summary>
        [Test]
        public void MatchRejectsHiddenAttackButAllowsScouting()
        {
            using var match = new Match(fogOfWar:true);
            UnitState own = match.UnitAt(0), hostile = match.UnitAt(9);
            Assert.That(match.CanSeeUnit(0, hostile), Is.False);
            Assert.That(match.TryGetKnownSettlement(0,1,out _,out _), Is.False);
            match.QueueAttack(0, own.Id, hostile.Id); match.Step();
            Assert.That(match.TryGetUnit(own.Id,out UnitState after), Is.True);
            Assert.That(after.TargetId, Is.EqualTo(-1));
            match.QueueMove(0,own.Id,new Position(0,0)); match.Step();
            Assert.That(match.TryGetUnit(own.Id,out after), Is.True);
            Assert.That(after.Destination, Is.EqualTo(new Position(0,0)));
        }

        /// <summary>Loss of an owned settlement is known even if that loss removes its only sight source.</summary>
        [Test]
        public void LostHomeDoesNotRemainFalselyOwned()
        {
            var fog = new WorldFog(WorldLayout.Prototype, 1);
            using var units = new ManagedUnitStore();
            var site = new[] { new SettlementState { Id = 0, Owner = 0, Position = new Position(0,0), Kind = SettlementKind.City } };
            fog.Refresh(units, site);
            site[0].Owner = 1; fog.Refresh(units, site);
            Assert.That(fog.VisibleCells(0), Is.Zero);
            Assert.That(fog.TryRecall(0,0,out SettlementState recalled), Is.True);
            Assert.That(recalled.Owner, Is.EqualTo(1));
        }

        /// <summary>An accepted target that leaves sight cannot reveal its new location through a pursuit destination.</summary>
        [Test]
        public void PursuitStopsTrackingLostTarget()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(unitStore: store, fogOfWar: true);
            UnitState own = match.UnitAt(0), enemy = match.UnitAt(9);
            enemy.Position = enemy.Destination = new Position(own.Position.X + 8000, own.Position.Z);
            store[9] = enemy;
            for (int i = 0; i < WorldFog.RefreshPeriod; i++) match.Step();
            Assert.That(match.CanSeeUnit(0, enemy), Is.True);
            match.QueueAttack(0, own.Id, enemy.Id); match.Step();
            Assert.That(match.TryGetUnit(own.Id, out UnitState pursuing), Is.True);
            Assert.That(pursuing.TargetId, Is.EqualTo(enemy.Id));
            Position lastSeen = pursuing.Destination;
            enemy = store[9]; enemy.Position = enemy.Destination = new Position(40000, 20000); store[9] = enemy;
            match.Step();
            Assert.That(match.TryGetUnit(own.Id, out pursuing), Is.True);
            Assert.That(pursuing.TargetId, Is.EqualTo(-1));
            Assert.That(pursuing.Destination, Is.EqualTo(lastSeen));
        }

        /// <summary>Stress source aggregation at the gameplay target and above, including a stationary update.</summary>
        [TestCase(20000)] [TestCase(50000)]
        public void LargeSourceCountsRetainBoundedCoverage(int count)
        {
            var world = WorldLayout.FromScale(8); var fog = new WorldFog(world,0);
            using var units = new ManagedUnitStore();
            for (int i = 0; i < count; i++)
            {
                int x = (i % 300)*2000 - 300000, z = (i / 300 % 230)*2000 - 230000;
                units.Add(Source(i,i%2,new Position(x,z), (UnitKind)(i%5)));
            }
            fog.Refresh(units,Array.Empty<SettlementState>());
            for (int f = 0; f < 2; f++)
            {
                Assert.That(fog.VisibleCells(f), Is.InRange(1,fog.CellCount));
                Assert.That(fog.ExploredCells(f), Is.EqualTo(fog.VisibleCells(f)));
            }
            int revision = fog.Revision(0); fog.Refresh(units,Array.Empty<SettlementState>());
            Assert.That(fog.Revision(0), Is.EqualTo(revision));
        }

        /// <summary>A moving outpost eye extends current vision, not merely remembered exploration.</summary>
        [Test]
        public void OutpostWatchEyeMovesAndTransfersVisibility()
        {
            // The watch orbit plus its sight extends beyond the prototype half-depth.
            var fog=new WorldFog(WorldLayout.FromScale(2),1);
            using var units=new ManagedUnitStore();
            var sites=new[] { new SettlementState { Id=0,Owner=0,Kind=SettlementKind.GallicOutpost,Position=new Position(0,0) } };
            var north=new Position(0,36000);
            var south=new Position(0,-36000);
            fog.Refresh(units,sites);
            Assert.That(fog.At(0,north),Is.EqualTo(FogState.Unexplored));
            fog.Refresh(units,sites,watchTick:0);
            Assert.That(fog.At(0,north),Is.EqualTo(FogState.Visible));
            Assert.That(fog.At(1,north),Is.EqualTo(FogState.Unexplored));
            fog.Refresh(units,sites,watchTick:540);
            Assert.That(fog.At(0,north),Is.EqualTo(FogState.Remembered));
            Assert.That(fog.At(0,south),Is.EqualTo(FogState.Visible));
            sites[0].Owner=1;
            fog.Refresh(units,sites,watchTick:540);
            Assert.That(fog.At(0,south),Is.EqualTo(FogState.Remembered));
            Assert.That(fog.At(1,south),Is.EqualTo(FogState.Visible));
            sites[0].Owner=-1;
            fog.Refresh(units,sites,watchTick:540);
            Assert.That(fog.VisibleCells(1),Is.Zero);
        }

        /// <summary>Source radius is converted consistently in authored and generated worlds.</summary>
        [TestCase(false,25000)]
        [TestCase(true,15625)]
        public void WatchEyeOrbitUsesFixedTickAndSourceDistance(bool authored,int radius)
        {
            var world=WorldLayout.Prototype;
            var center=new Position(0,0);
            Assert.That(WorldFog.WatchEyePosition(world,center,0,0,authored),Is.EqualTo(new Position(0,radius)));
            Assert.That(WorldFog.WatchEyePosition(world,center,0,270,authored),Is.EqualTo(new Position(-radius,0)));
            Assert.That(WorldFog.WatchEyePosition(world,center,0,540,authored),Is.EqualTo(new Position(0,-radius)));
            Assert.That(WorldFog.WatchEyePosition(world,center,0,1080,authored),Is.EqualTo(new Position(0,radius)));
        }


        /// <summary>Only the current camp owner receives persistent camp vision.</summary>
        [Test]
        public void OwnedTeutonCampRemainsVisibleWithoutFieldUnits()
        {
            var fog=new WorldFog(WorldLayout.Prototype,0);
            using var units=new ManagedUnitStore();
            var center=new Position(0,0);
            var camps=new[] { new TeutonCampState { Owner=-1,Position=center } };
            fog.Refresh(units,Array.Empty<SettlementState>(),camps:camps);
            Assert.That(fog.At(0,center),Is.EqualTo(FogState.Unexplored));
            camps[0].Owner=0;
            fog.Refresh(units,Array.Empty<SettlementState>(),camps:camps);
            Assert.That(fog.At(0,center),Is.EqualTo(FogState.Visible));
            Assert.That(fog.At(1,center),Is.EqualTo(FogState.Unexplored));
            camps[0].Owner=1;
            fog.Refresh(units,Array.Empty<SettlementState>(),camps:camps);
            Assert.That(fog.At(0,center),Is.EqualTo(FogState.Remembered));
            Assert.That(fog.At(1,center),Is.EqualTo(FogState.Visible));
        }

    }
}
