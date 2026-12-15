using System;
using Aoc.Simulation;
using NUnit.Framework;
#if UNITY_EDITOR
using Aoc.Jobs;
#endif

namespace Aoc.Tests
{
    /// <summary>Regression coverage for static navigation and the experimental ECS movement slice.</summary>
    public sealed class NavigationAndEcsTests
    {
        /// <summary>An empty grid preserves the exact original destination, including map boundaries.</summary>
        [Test]
        public void EmptyMapPreservesDirectMovement()
        {
            var grid = new NavigationGrid(new bool[NavigationGrid.Columns * NavigationGrid.Rows]);
            var goal = new Position(Match.HalfWidth, -Match.HalfDepth);
            Assert.That(grid.TryGetWaypoint(new Position(0, 0), goal, out Position waypoint), Is.True);
            Assert.That(waypoint, Is.EqualTo(goal));
            Assert.That(grid.IsWalkable(goal), Is.True);
            Assert.That(grid.IsWalkable(new Position(Match.HalfWidth + 1, 0)), Is.False);
        }

        /// <summary>Classic route smoothing keeps a clear intermediate segment rather than cutting across a wall.</summary>
        [Test]
        public void ClassicRouteSmoothingRetainsCollisionSafeWaypoint()
        {
            var mask = new bool[NavigationGrid.Columns * NavigationGrid.Rows];
            mask[10 * NavigationGrid.Columns + 10] = true;
            var grid = new NavigationGrid(mask);
            Position from = grid.GetCellCenter(8,10), goal = grid.GetCellCenter(12,10);
            Assert.That(grid.HasDirectRoute(from,goal), Is.False);
            var hint = new NavigationGrid.RouteHint();
            grid.BeginTick();
            Assert.That(grid.TryGetWaypointForTick(from,goal,1,ref hint,out Position waypoint,out _,true), Is.True);
            Assert.That(grid.HasDirectRoute(from,waypoint), Is.True);
            Assert.That(hint.Smoothed, Is.True);
            Position intermediate = new Position((from.X + waypoint.X)/2,(from.Z + waypoint.Z)/2);
            Assert.That(grid.TryGetWaypointForTick(intermediate,goal,1,ref hint,out Position retained,out _,true), Is.True);
            Assert.That(retained, Is.EqualTo(waypoint));
        }

        /// <summary>A short straight-line distance does not prove a short path around an obstacle.</summary>
        [Test]
        public void ShortRouteProbeAccountsForDetourAndBudget()
        {
            var grid = new NavigationGrid(new bool[NavigationGrid.Columns * NavigationGrid.Rows]);
            Position from = grid.GetCellCenter(8, 10), target = grid.GetCellCenter(12, 10);
            grid.SetDynamicBlocked(10, 10, true);
            int budget = 100;
            Assert.That(grid.HasRouteWithinDistance(from, target, 10000, ref budget), Is.False);
            budget = 100;
            Assert.That(grid.HasRouteWithinDistance(from, target, 12000, ref budget), Is.True);
            Assert.That(budget, Is.LessThan(100));
            budget = 1;
            Assert.That(grid.HasRouteWithinDistance(from, target, 12000, ref budget), Is.False);
            Assert.That(budget, Is.Zero);
            grid.SetDynamicBlocked(10, 10, false);
            Assert.That(grid.HasRouteWithinDistance(from, target, 8000, ref budget), Is.True);
            Assert.That(budget, Is.Zero);
        }

        /// <summary>Static regions reject isolated terrain and do not become stale when dynamic obstacles change.</summary>
        [Test]
        public void StaticConnectivitySurvivesDynamicChanges()
        {
            var mask=new bool[NavigationGrid.Columns*NavigationGrid.Rows];
            for (int z=0;z<NavigationGrid.Rows;z++) mask[z*NavigationGrid.Columns+24]=true;
            var grid=new NavigationGrid(mask);
            var from=grid.GetCellCenter(20,10);
            var same=grid.GetCellCenter(23,10);
            var other=grid.GetCellCenter(25,10);
            Assert.That(grid.AreStaticallyConnected(from,same),Is.True);
            Assert.That(grid.AreStaticallyConnected(from,other),Is.False);
            Assert.That(grid.AreStaticallyConnected(from,grid.GetCellCenter(24,10)),Is.False);
            grid.SetDynamicBlocked(23,10,true);
            Assert.That(grid.AreStaticallyConnected(from,same),Is.True);
            Assert.That(grid.IsWalkable(same),Is.False);
            grid.SetDynamicBlocked(23,10,false);
            Assert.That(grid.AreStaticallyConnected(from,same),Is.True);
            Assert.That(grid.AreStaticallyConnected(from,other),Is.False);
        }

        /// <summary>Diagonal-only contact across two blocked corners is not a land connection.</summary>
        [Test]
        public void StaticConnectivityRejectsCornerOnlyContact()
        {
            var mask=new bool[NavigationGrid.Columns*NavigationGrid.Rows];
            Array.Fill(mask,true);
            mask[0]=false; mask[NavigationGrid.Columns+1]=false;
            var grid=new NavigationGrid(mask);
            Assert.That(grid.AreStaticallyConnected(grid.GetCellCenter(0,0),grid.GetCellCenter(1,1)),Is.False);
        }

        /// <summary>Classic movement retains the exact click and uses a diagonal on open terrain, even when other cells are blocked.</summary>
        [Test]
        public void ClassicSingleSelectionUsesExactDirectDestination()
        {
            var mask = new bool[NavigationGrid.Columns * NavigationGrid.Rows];
            mask[0] = true;
            var grid = new NavigationGrid(mask);
            using var match = new Match(navigation: grid, classicRules: true);
            Position start = match.UnitAt(1).Position;
            Position goal = new Position(start.X + 4321, start.Z + 2345);
            Assert.That(match.QueueFormationMove(0, new[] { 1 }, goal), Is.True);
            match.Step();
            UnitState unit = match.UnitAt(1);
            Assert.That(unit.Destination, Is.EqualTo(goal));
            Assert.That(unit.Position.X, Is.GreaterThan(start.X));
            Assert.That(unit.Position.Z, Is.GreaterThan(start.Z));
            for (int tick = 0; tick < 100 && !match.UnitAt(1).Position.Equals(goal); tick++) match.Step();
            Assert.That(match.UnitAt(1).Position, Is.EqualTo(goal));
        }

        /// <summary>Goal-aligned portal selection keeps stable lanes close to the destination.
        /// Starting from a different cell in the same region cannot change the exit.</summary>
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(19)]
        public void ClassicPortalLaneStaysNearGoal(int laneKey)
        {
            const int width = 32, height = 32;
            var routes = new HierarchicalRoutes(width, height, new bool[width * height]);
            int goal = 14 * width + 30;
            int firstExit = ExitFrom(1 * width + 2);
            int secondExit = ExitFrom(10 * width + 11);
            Assert.That(firstExit, Is.EqualTo(secondExit));
            Assert.That(firstExit / width, Is.InRange(12, 15));
            Assert.That(firstExit % width, Is.EqualTo(16));

            int ExitFrom(int start)
            {
                int coarse = 100, local = 100;
                for (int step = 0; step < 100; step++)
                {
                    Assert.That(routes.TryNext(start, goal, laneKey, ref coarse, ref local,
                        out int next, out bool deferred, true), Is.True);
                    Assert.That(deferred, Is.False);
                    if (next % width >= 16) return next;
                    start = next;
                }
                Assert.Fail("Route never crossed the chosen portal.");
                return -1;
            }
        }

        /// <summary>An exact intermediate waypoint must be released after it is reached.</summary>
        [Test]
        public void ClassicRouteAdvancesAfterRetainedWaypoint()
        {
            var mask = new bool[NavigationGrid.Columns * NavigationGrid.Rows];
            for (int z = 5; z < 22; z++) mask[z * NavigationGrid.Columns + 20] = true;
            var grid = new NavigationGrid(mask);
            var hint = new NavigationGrid.RouteHint();
            Position current = grid.GetCellCenter(18, 12), goal = grid.GetCellCenter(22, 12);
            for (int step = 0; step < 100 && !current.Equals(goal); step++)
            {
                grid.BeginTick();
                Assert.That(grid.TryGetWaypointForTick(current, goal, 2, ref hint, out Position next, out _, true), Is.True);
                Assert.That(next, Is.Not.EqualTo(current));
                Assert.That(grid.HasDirectRoute(current, next), Is.True);
                current = next;
            }
            Assert.That(current, Is.EqualTo(goal));
        }

        /// <summary>Exact segment checks reject blocked corners and refresh after topology changes.</summary>
        [Test]
        public void DirectRouteRespectsCornerAndRevision()
        {
            var grid = new NavigationGrid(new bool[NavigationGrid.Columns * NavigationGrid.Rows]);
            Position start = grid.GetCellCenter(8, 8), goal = grid.GetCellCenter(12, 12);
            Assert.That(grid.HasDirectRoute(start, goal), Is.True);
            grid.SetDynamicBlocked(9, 8, true);
            Assert.That(grid.HasDirectRoute(start, goal), Is.False);
            var hint = new NavigationGrid.RouteHint();
            grid.BeginTick();
            Assert.That(grid.TryGetWaypointForTick(start, goal, 0, ref hint, out Position detour, out _, true), Is.True);
            Assert.That(detour, Is.Not.EqualTo(goal));
            grid.SetDynamicBlocked(9, 8, false);
            grid.BeginTick();
            Assert.That(grid.TryGetWaypointForTick(start, goal, 0, ref hint, out Position direct, out _, true), Is.True);
            Assert.That(direct, Is.EqualTo(goal));
        }

        /// <summary>Block a cell on an otherwise clear segment and verify a route reaches the exact destination safely.</summary>
        [Test]
        public void ClassicDirectRouteFallsBackAroundObstacle()
        {
            var mask = new bool[NavigationGrid.Columns * NavigationGrid.Rows];
            mask[16 * NavigationGrid.Columns + 13] = true;
            var grid = new NavigationGrid(mask);
            using var match = new Match(navigation: grid, classicRules: true);
            Position goal = new Position(-17543, 123);
            match.QueueMove(0, 0, goal);
            for (int tick = 0; tick < 180 && !match.UnitAt(0).Position.Equals(goal); tick++)
            {
                Position before = match.UnitAt(0).Position;
                match.Step();
                Position after = match.UnitAt(0).Position;
                Assert.That(grid.CanTraverse(before, after), Is.True);
            }
            Assert.That(match.UnitAt(0).Position, Is.EqualTo(goal));
        }

        /// <summary>Follow an entire route around a static wall without entering any blocked cell.</summary>
        [Test]
        public void RouteAroundWallReachesExactGoal()
        {
            var grid = NavigationGrid.CreatePrototype();
            Position current = new Position(-27000, 0), goal = new Position(-6000, 123);
            bool detoured = false;
            for (int tick = 0; tick < 600 && !current.Equals(goal); tick++)
            {
                Assert.That(grid.TryGetWaypoint(current, goal, out Position waypoint), Is.True);
                Position next = MovementKernel.Advance(new MovementInput { From = current, To = waypoint, Speed = 145 });
                Assert.That(grid.IsWalkable(next), Is.True);
                Assert.That(next, Is.Not.EqualTo(current));
                detoured |= Math.Abs(next.Z) >= 8000;
                current = next;
            }
            Assert.That(detoured, Is.True);
            Assert.That(current, Is.EqualTo(goal));
        }

        /// <summary>Blocked and disconnected goals produce no movement waypoint.</summary>
        [Test]
        public void DisconnectedOrBlockedDestinationIsRejected()
        {
            var mask = new bool[NavigationGrid.Columns * NavigationGrid.Rows];
            for (int z = 0; z < NavigationGrid.Rows; z++) mask[z * NavigationGrid.Columns + 24] = true;
            var grid = new NavigationGrid(mask);
            Position start = NavigationGrid.CellCenter(20, 10);
            Assert.That(grid.TryGetWaypoint(start, NavigationGrid.CellCenter(24, 10), out Position blocked), Is.False);
            Assert.That(blocked, Is.EqualTo(start));
            Assert.That(grid.TryGetWaypoint(start, NavigationGrid.CellCenter(25, 10), out Position unreachable), Is.False);
            Assert.That(unreachable, Is.EqualTo(start));
        }

        /// <summary>Cache replacement and external mask edits do not change route tie-breaking.</summary>
        [Test]
        public void DistanceFieldsRemainDeterministicAfterEviction()
        {
            var mask = new bool[NavigationGrid.Columns * NavigationGrid.Rows];
            mask[15 * NavigationGrid.Columns + 24] = true;
            var grid = new NavigationGrid(mask);
            Position start = NavigationGrid.CellCenter(12, 12);
            Position goal = NavigationGrid.CellCenter(30, 20);
            Assert.That(grid.TryGetWaypoint(start, goal, out Position expected), Is.True);
            mask[12 * NavigationGrid.Columns + 12] = true;
            for (int i = 0; i < 140; i++)
                Assert.That(grid.TryGetWaypoint(start, NavigationGrid.CellCenter(i % NavigationGrid.Columns, 2 + i / NavigationGrid.Columns), out _), Is.True);
            Assert.That(grid.TryGetWaypoint(start, goal, out Position actual), Is.True);
            Assert.That(actual, Is.EqualTo(expected));
        }

        /// <summary>Match preserves a final order destination while moving along intermediate waypoints.</summary>
        [Test]
        public void MatchRoutesMovementAndRejectsBlockedClicks()
        {
            var mask = new bool[NavigationGrid.Columns * NavigationGrid.Rows];
            mask[16 * NavigationGrid.Columns + 12] = true;
            var grid = new NavigationGrid(mask);
            using (var match = new Match(navigation: grid))
            {
                Position goal = new Position(-21000, 0);
                match.QueueMove(0, 0, goal);
                match.QueueMove(0, 0, NavigationGrid.CellCenter(12, 16));
                for (int i = 0; i < 180 && !match.UnitAt(0).Position.Equals(goal); i++)
                {
                    match.Step();
                    Assert.That(match.UnitAt(0).Destination, Is.EqualTo(goal));
                    Assert.That(grid.IsWalkable(match.UnitAt(0).Position), Is.True);
                }
                Assert.That(match.UnitAt(0).Position, Is.EqualTo(goal));
            }
        }

        /// <summary>Explicit terrain speed profiles retain their class-speed scaling across movement headings.</summary>
        [TestCase(50, 50)]
        [TestCase(100, 100)]
        [TestCase(150, 150)]
        public void TerrainSpeedProfilePreservesMovementBudget(int percent, int expected)
        {
            var cells = new bool[NavigationGrid.Columns * NavigationGrid.Rows];
            var profile = new byte[cells.Length];
            for (int i = 0; i < profile.Length; i++) profile[i] = (byte)percent;
            var grid = new NavigationGrid(cells, speedPercent: profile);
            var from = grid.GetCellCenter(NavigationGrid.Columns / 2, NavigationGrid.Rows / 2);
            int speed = grid.ScaleSpeed(from, 100);
            Assert.That(speed, Is.EqualTo(expected));
            Position next = MovementKernel.Advance(new MovementInput
                { From = from, To = new Position(from.X + 1000, from.Z + 1000), Speed = speed });
            Assert.That(next.DistanceSquared(from), Is.LessThanOrEqualTo((long)speed * speed));
            Assert.That(next.DistanceSquared(from), Is.GreaterThanOrEqualTo((long)(speed - 2) * (speed - 2)));
        }

        /// <summary>Positive one-unit speed must not stall on an integer diagonal.</summary>
        [Test]
        public void SingleUnitSpeedNeverStalls()
        {
            Position current = new Position(0, 0), goal = new Position(2, -2);
            for (int i = 0; i < 4; i++)
                current = MovementKernel.Advance(new MovementInput { From = current, To = goal, Speed = 1 });
            Assert.That(current, Is.EqualTo(goal));
        }

        /// <summary>Movement handles all public integer endpoints without overflowing intermediate differences.</summary>
        [Test]
        public void MovementUsesWideIntermediateArithmetic()
        {
            Position start = new Position(int.MinValue, 0);
            Position end = new Position(int.MaxValue, 0);
            Position next = MovementKernel.Advance(new MovementInput { From = start, To = end, Speed = int.MaxValue });
            Assert.That(next, Is.EqualTo(new Position(-1, 0)));
        }

#if UNITY_EDITOR
        /// <summary>The ECS slice must match the managed backend for every unit at every tick.</summary>
        [Test]
        public void EcsMovementMatchesManagedBenchmark()
        {
            using (var managed = Match.CreateBenchmark(100))
            using (var ecs = Match.CreateBenchmark(100, new EcsMovementBackend()))
            {
                for (int tick = 0; tick < 120; tick++)
                {
                    managed.Step();
                    ecs.Step();
                    Assert.That(ecs.Tick, Is.EqualTo(managed.Tick));
                    Assert.That(ecs.UnitCount, Is.EqualTo(managed.UnitCount));
                    for (int i = 0; i < ecs.UnitCount; i++)
                        Assert.That(ecs.UnitAt(i), Is.EqualTo(managed.UnitAt(i)));
                    Assert.That(ecs.LivingCount(0), Is.EqualTo(managed.LivingCount(0)));
                    Assert.That(ecs.LivingCount(1), Is.EqualTo(managed.LivingCount(1)));
                }
            }
        }

        /// <summary>Check slot growth, shrinking logical counts, stable index mapping and disposal.</summary>
        [Test]
        public void EcsBackendRetainsUniqueSlotsAcrossResizes()
        {
            var backend = new EcsMovementBackend();
            try
            {
                var input = new MovementInput[300];
                var output = new Position[300];
                for (int i = 0; i < input.Length; i++)
                    input[i] = new MovementInput { From = new Position(i, -i), To = new Position(i + 100, -i), Speed = 7 };
                foreach (int count in new[] { 0, 2, 300, 1, 299 })
                {
                    for (int i = 0; i < output.Length; i++) output[i] = new Position(-999, -999);
                    backend.Execute(input, output, count);
                    for (int i = 0; i < count; i++)
                        Assert.That(output[i], Is.EqualTo(MovementKernel.Advance(input[i])));
                    for (int i = count; i < output.Length; i++)
                        Assert.That(output[i], Is.EqualTo(new Position(-999, -999)));
                }
                Assert.Throws<ArgumentOutOfRangeException>(() => backend.Execute(input, output, 301));
            }
            finally
            {
                backend.Dispose();
                backend.Dispose();
            }
            Assert.Throws<ObjectDisposedException>(() => backend.Execute(new MovementInput[1], new Position[1], 1));
        }

        /// <summary>Navigation is resolved before any backend and remains equivalent in ECS and managed matches.</summary>
        [Test]
        public void EcsAndManagedAgreeWithNavigation()
        {
            using (var managed = new Match(navigation: NavigationGrid.CreatePrototype()))
            using (var ecs = new Match(new EcsMovementBackend(), navigation: NavigationGrid.CreatePrototype()))
            {
                for (int tick = 0; tick < 240; tick++)
                {
                    if (tick % 80 == 0)
                    {
                        managed.QueueMove(0, 0, new Position(-6000, 123));
                        ecs.QueueMove(0, 0, new Position(-6000, 123));
                    }
                    managed.Step();
                    ecs.Step();
                    for (int i = 0; i < managed.UnitCount; i++)
                        Assert.That(ecs.UnitAt(i), Is.EqualTo(managed.UnitAt(i)));
                }
            }
        }
#endif
    }
}
