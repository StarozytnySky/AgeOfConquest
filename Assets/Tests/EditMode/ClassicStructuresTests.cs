using System.Collections.Generic;
using System.Reflection;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class ClassicStructuresTests
    {
        /// <summary>Parallel friendly gate approaches must not all route through the first gate in source order.</summary>
        [Test]
        public void ConditionalGateGraphUsesNearestParallelApproach()
        {
            var mask = new bool[NavigationGrid.Columns * NavigationGrid.Rows];
            for (int z = 0; z < NavigationGrid.Rows; z++) mask[z * NavigationGrid.Columns + 24] = true;
            var grid = new NavigationGrid(mask);
            var firstLeft = grid.GetCellCenter(23, 5);
            var firstRight = grid.GetCellCenter(25, 5);
            var secondLeft = grid.GetCellCenter(23, 25);
            var secondRight = grid.GetCellCenter(25, 25);
            var graph = new Match.AutomaticGateGraph();
            graph.AddPassage(grid, new[] { firstLeft, firstRight });
            graph.AddPassage(grid, new[] { secondLeft, secondRight });
            int left = grid.PhysicalRegion(firstLeft), right = grid.PhysicalRegion(firstRight);
            Assert.That(left, Is.Not.EqualTo(right));
            Assert.That(graph.TryApproach(left, right, grid.GetCellCenter(20, 25), out Position approach), Is.True);
            Assert.That(approach, Is.EqualTo(secondLeft));
            Assert.That(graph.TryApproach(left, right, grid.GetCellCenter(20, 5), out approach), Is.True);
            Assert.That(approach, Is.EqualTo(firstLeft));
            Assert.That(graph.TryApproach(right, left, grid.GetCellCenter(28, 25), out approach), Is.True);
            Assert.That(approach, Is.EqualTo(secondRight));
        }

        /// <summary>Planning identifies both sides of a removable gate without making the closed panel walkable.</summary>
        [TestCase(1)]
        [TestCase(2)]
        public void ConditionalGateApproachesRespectPhysicalClaims(int scale)
        {
            var world = WorldLayout.FromScale(scale);
            int width = world.Columns(NavigationGrid.CellSize), depth = world.Rows(NavigationGrid.CellSize);
            int x = width / 2, z = depth / 2;
            var mask = new bool[width * depth];
            for (int row = 0; row < depth; row++) if (row != z) mask[row * width + x] = true;
            var nav = new NavigationGrid(mask, world);
            var left = nav.GetCellCenter(x - 1, z);
            var right = nav.GetCellCenter(x + 1, z);
            var gate = nav.GetCellCenter(x, z);
            nav.ReplaceDynamicFootprint(1, new[] { z * width + x });
            Assert.That(nav.PhysicalRegion(left), Is.Not.EqualTo(nav.PhysicalRegion(right)));
            var approaches = nav.ConditionalGateApproaches(1, gate, NavigationGrid.CellSize * 2);
            Assert.That(approaches.Count, Is.EqualTo(1));
            CollectionAssert.AreEquivalent(new[] { left, right }, approaches[0]);
            Assert.That(nav.IsWalkable(gate), Is.False);
            int physicalRevision = nav.Revision, ownershipRevision = nav.ConditionalGateRevision;
            nav.ReplaceDynamicFootprint(2, new[] { z * width + x });
            Assert.That(nav.Revision, Is.EqualTo(physicalRevision));
            Assert.That(nav.ConditionalGateRevision, Is.GreaterThan(ownershipRevision));
            Assert.That(nav.ConditionalGateApproaches(1, gate, NavigationGrid.CellSize * 2), Is.Empty);
            nav.ReplaceDynamicFootprint(2, System.Array.Empty<int>());
            ownershipRevision = nav.ConditionalGateRevision;
            nav.SetDynamicBlocked(x, z, true);
            Assert.That(nav.Revision, Is.EqualTo(physicalRevision));
            Assert.That(nav.ConditionalGateRevision, Is.GreaterThan(ownershipRevision));
            Assert.That(nav.ConditionalGateApproaches(1, gate, NavigationGrid.CellSize * 2), Is.Empty);
            nav.SetDynamicBlocked(x, z, false);
            nav.ReplaceDynamicFootprint(1, System.Array.Empty<int>());
            Assert.That(nav.PhysicalRegion(left), Is.EqualTo(nav.PhysicalRegion(right)));
        }

        /// <summary>Unchanged gates reuse route fields across ticks, but overlap invalidates conditional passages.</summary>
        [Test]
        public void AutomaticGateGraphSurvivesOnlyUnchangedTopology()
        {
            int x = NavigationGrid.Columns / 2, z = 0;
            var mask = new bool[NavigationGrid.Columns * NavigationGrid.Rows];
            for (int row = 1; row < NavigationGrid.Rows; row++) mask[row * NavigationGrid.Columns + x] = true;
            var navigation = new NavigationGrid(mask);
            using var match = new Match(classicRules: true, navigation: navigation);
            var add = typeof(Match).GetMethod("AddStructure", BindingFlags.Instance | BindingFlags.NonPublic);
            int gate = (int)add.Invoke(match, new object[] { ClassicStructureKind.Gate, match.HomeSettlement(0),
                0, navigation.GetCellCenter(x, z), Match.BuildingHealth, true });
            Assert.That(match.SetGeneratedStructureFootprint(gate, true), Is.True);
            Position left = navigation.GetCellCenter(x - 1, z), right = navigation.GetCellCenter(x + 1, z);
            Assert.That(match.TryAutomaticGateApproach(0, left, right, out _), Is.True);
            Assert.That(match.HasLandCargoRoute(0,left,right),Is.True);
            Assert.That(match.HasLandCargoRoute(1,left,right),Is.False);
            int builds = match.AutomaticGateGraphBuildCount;
            match.Step();
            Assert.That(match.TryAutomaticGateApproach(0, left, right, out _), Is.True);
            Assert.That(match.AutomaticGateGraphBuildCount, Is.EqualTo(builds));
            navigation.ReplaceDynamicFootprint(123456, new[] { x });
            Assert.That(match.TryAutomaticGateApproach(0, left, right, out _), Is.False);
            Assert.That(match.AutomaticGateGraphBuildCount, Is.EqualTo(builds + 1));
            navigation.ReplaceDynamicFootprint(123456, System.Array.Empty<int>());
            Assert.That(match.TryAutomaticGateApproach(0, left, right, out _), Is.True);
            Assert.That(match.AutomaticGateGraphBuildCount, Is.EqualTo(builds + 2));
        }

        /// <summary>A mule is a gate visitor even though it does not count as a military captor.</summary>
        [Test]
        public void CargoCarrierCountsOnlyInCivilianPresence()
        {
            using var store = new ManagedUnitStore();
            var point = new Position(0,0);
            store.Add(new UnitState {Id=0,Faction=0,ClassId=ClassicUnitClass.Wagon,Health=100,Position=point,CargoFood=250});
            var grid = new SpatialGrid(1,WorldLayout.Prototype);
            grid.Rebuild(store);
            Assert.That(grid.Presence(store,point,1000),Is.Zero);
            Assert.That(grid.Presence(store,point,1000,includeCivilians:true),Is.EqualTo(1));
        }

        /// <summary>A shared food mask containing faction 31 cannot be confused with a default mask.</summary>
        [Test]
        public void HighestRosterBitFindsAlliedFoodCarrier()
        {
            using var store=new ManagedUnitStore();
            Position p=new Position(0,0);
            store.Add(new UnitState {Id=11,Faction=31,ClassId=ClassicUnitClass.Wagon,Health=100,Position=p,CargoFood=250});
            var grid=new SpatialGrid(1,WorldLayout.Prototype);
            grid.Rebuild(store);
            var source=new UnitState {Faction=0,Position=p,Health=100};
            Assert.That(grid.FindFoodMule(store,source,1000,1|(1<<31)),Is.EqualTo(0));
            Assert.That(grid.FindFoodMule(store,source,1000),Is.EqualTo(-1));
        }

        /// <summary>Only temporary policies return to automatic at their source-derived deadline.</summary>
        [TestCase(ClassicGateMode.TemporaryOpen, ClassicGateMode.Automatic)]
        [TestCase(ClassicGateMode.TemporaryClosed, ClassicGateMode.Automatic)]
        [TestCase(ClassicGateMode.Open, ClassicGateMode.Open)]
        [TestCase(ClassicGateMode.Closed, ClassicGateMode.Closed)]
        [TestCase(ClassicGateMode.Automatic, ClassicGateMode.Automatic)]
        public void GatePolicyExpiresAtDeadline(ClassicGateMode mode, ClassicGateMode expired)
        {
            Assert.That(Match.GateOverrideTicks, Is.EqualTo(10 * Match.TicksPerSecond));
            Assert.That(Match.EffectiveGateMode(mode, 300, 299), Is.EqualTo(mode));
            Assert.That(Match.EffectiveGateMode(mode, 300, 300), Is.EqualTo(expired));
        }

        /// <summary>A queued temporary open action changes navigation and expires without modifying permanent policies.</summary>
        [Test]
        public void QueuedGateOverrideExpiresOnAutomaticPoll()
        {
            var navigation = new NavigationGrid(new bool[NavigationGrid.Columns * NavigationGrid.Rows]);
            using var match = new Match(classicRules:true, navigation:navigation,
                matchOptions:new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }));
            int x = 0, z = 0;
            var add = typeof(Match).GetMethod("AddStructure",BindingFlags.Instance | BindingFlags.NonPublic);
            int gate = (int)add.Invoke(match,new object[] { ClassicStructureKind.Gate, match.HomeSettlement(0),
                0, navigation.GetCellCenter(x,z), Match.BuildingHealth, true });
            Assert.That(match.SetGeneratedStructureFootprint(gate,true),Is.True);
            for (int i = 0; i < Match.TicksPerSecond/2-1; i++) match.Step();
            Assert.That(match.QueueGateMode(1,gate,ClassicGateMode.TemporaryOpen), Is.False);
            Assert.That(match.QueueGateMode(0,gate,(ClassicGateMode)99), Is.False);
            Assert.That(match.QueueGateMode(0,gate,ClassicGateMode.TemporaryOpen), Is.True);
            match.Step();
            Assert.That(match.StructureAt(gate).GateMode, Is.EqualTo(ClassicGateMode.TemporaryOpen));
            Assert.That(match.StructureAt(gate).GateOpen, Is.True);
            Assert.That(navigation.IsBlocked(x,z), Is.False);
            Assert.That(match.GateOverrideRemaining(gate), Is.EqualTo(Match.GateOverrideTicks));
            for (int i = 0; i < Match.GateOverrideTicks-1; i++) match.Step();
            Assert.That(match.GateOverrideRemaining(gate), Is.EqualTo(1));
            match.Step();
            Assert.That(match.StructureAt(gate).GateMode, Is.EqualTo(ClassicGateMode.Automatic));
            Assert.That(match.GateOverrideRemaining(gate), Is.Zero);
        }

        /// <summary>Destruction, repair and opening of known generated claims cannot erase another obstacle.</summary>
        [TestCase(ClassicStructureKind.Wall)]
        [TestCase(ClassicStructureKind.Gate)]
        public void GeneratedFortificationClaimIsIndependent(ClassicStructureKind kind)
        {
            var nav=new NavigationGrid(new bool[NavigationGrid.Columns*NavigationGrid.Rows]);
            using var match=new Match(classicRules:true,navigation:nav,
                matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman}));
            var add=typeof(Match).GetMethod("AddStructure",BindingFlags.Instance|BindingFlags.NonPublic);
            int id=(int)add.Invoke(match,new object[]{kind,match.HomeSettlement(0),0,nav.GetCellCenter(0,0),Match.BuildingHealth,true});
            Assert.That(match.SetGeneratedStructureFootprint(id,true),Is.True);
            Assert.That(match.TrySetObstacle(0,0,true),Is.True);
            typeof(Match).GetMethod("DamageStructure",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(match,new object[]{id,Match.BuildingHealth});
            Assert.That(match.StructureAt(id).Alive,Is.False);
            Assert.That(nav.IsBlocked(0,0),Is.True);
            Assert.That(match.TrySetObstacle(0,0,false),Is.True);
            Assert.That(nav.IsBlocked(0,0),Is.False);
            Assert.That(match.QueueStructureRepair(0,id),Is.True);
            for (int i=0;i<3*Match.TicksPerSecond;i++) match.Step();
            Assert.That(match.StructureAt(id).Alive,Is.True);
            Assert.That(nav.IsBlocked(0,0),Is.True);
        }

        /// <summary>Stopping paid repair preserves restored health and prevents any further restoration.</summary>
        [Test]
        public void CancelStructureRepairStopsFutureRestoration()
        {
            using var match=new Match(classicRules:true,matchOptions:new ClassicMatchOptions(
                new[]{Civilization.Gaul,Civilization.Roman}));
            int id=match.ServiceStructure(match.HomeSettlement(0),SettlementService.Blacksmith);
            typeof(Match).GetMethod("DamageStructure",BindingFlags.Instance|BindingFlags.NonPublic)
                .Invoke(match,new object[]{id,1000});
            Assert.That(match.QueueStructureRepair(0,id),Is.True);
            match.Step();
            Assert.That(match.TryGetRepairProgress(0,id,out int remaining,out int duration),Is.True);
            Assert.That(remaining,Is.EqualTo(duration));
            // The structure service resolves at half-second boundaries, not on every tick.
            int deadline = match.Tick + remaining;
            int poll = Match.TicksPerSecond / 2;
            int restorationTick = ((deadline + poll - 1) / poll) * poll;
            while (match.Tick < restorationTick - 1) match.Step();
            Assert.That(match.StructureAt(id).Health,Is.EqualTo(Match.BuildingHealth-1000));
            match.Step();
            int health=match.StructureAt(id).Health;
            Assert.That(health,Is.EqualTo(Match.BuildingHealth-750));
            Assert.That(match.TryGetRepairProgress(0,id,out int nextRemaining,out int nextDuration),Is.True);
            Assert.That(nextRemaining,Is.EqualTo(nextDuration));
            Assert.That(match.QueueCancelRepair(1,id),Is.False);
            Assert.That(match.QueueCancelRepair(0,id),Is.True);
            match.Step();
            Assert.That(match.TryGetRepairProgress(0,id,out _,out _),Is.False);
            for (int i=0;i<4*Match.TicksPerSecond;i++) match.Step();
            Assert.That(match.StructureAt(id).Health,Is.EqualTo(health));
        }

        /// <summary>Catapult removal emits exactly one optional cosmetic event and preserves authoritative health.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void CatapultDestructionFeedbackIsOptional(bool presentation)
        {
            using var match=new Match(classicRules:true,matchOptions:new ClassicMatchOptions(
                new[]{Civilization.Gaul,Civilization.Roman}));
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            Position point=match.UnitAt(0).Position;
            int id=(int)typeof(Match).GetMethod("AddStructure",flags).Invoke(match,new object[]{
                ClassicStructureKind.Catapult,-1,0,point,Match.CatapultHealth,true});
            match.SetWorldEffectPresentation(presentation);
            var damage=typeof(Match).GetMethod("DamageStructure",flags);
            damage.Invoke(match,new object[]{id,1});
            Assert.That(match.StructureAt(id).Health,Is.EqualTo(Match.CatapultHealth-1));
            Assert.That(match.WorldEffectCount,Is.Zero);
            damage.Invoke(match,new object[]{id,Match.CatapultHealth});
            damage.Invoke(match,new object[]{id,Match.CatapultHealth});
            Assert.That(match.StructureAt(id).Alive,Is.False);
            Assert.That(match.WorldEffectCount,Is.EqualTo(presentation?1:0));
            if (!presentation) return;
            var effect=match.WorldEffectAt(0);
            Assert.That(effect.Kind,Is.EqualTo(ClassicWorldEffectKind.CatapultDestroyed));
            Assert.That(effect.Owner,Is.Zero);
            Assert.That(effect.Position,Is.EqualTo(point));
            Assert.That(effect.Tick,Is.EqualTo(match.Tick));
        }

        /// <summary>Source animation duration and action marker share the 20 Hz simulation clock.</summary>
        [TestCase(1,177)]
        [TestCase(2,125)]
        [TestCase(5,67)]
        [TestCase(10,45)]
        public void CatapultCadenceDoesNotOverlapAttack(int crew,int interval)
        {
            Assert.That(Match.CatapultAttackDurationTicks,Is.EqualTo(45));
            Assert.That(Match.CatapultAttackActionTicks,Is.EqualTo(6));
            Assert.That(Match.CatapultTurnStepTicks,Is.EqualTo(11));
            Assert.That(Match.CatapultFireIntervalTicks(crew),Is.EqualTo(interval));
        }

        /// <summary>Every physical rotation heading round-trips through the deterministic world octant conversion.</summary>
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        public void CatapultHeadingRoundTrips(int direction)
        {
            var vector = Match.CatapultDirectionVector(direction);
            var origin = new Position(321,-123);
            var target = new Position(origin.X+vector.X*1000,origin.Z+vector.Z*1000);
            Assert.That(Match.CatapultDirection(origin,target),Is.EqualTo(direction));
        }

        /// <summary>Shortest signed rotation handles wraparound and the deterministic half-turn tie.</summary>
        [TestCase(7,0,1)]
        [TestCase(0,7,-1)]
        [TestCase(0,4,4)]
        [TestCase(4,4,0)]
        [TestCase(1,6,-3)]
        public void CatapultUsesShortestTurn(int from,int to,int steps)
        {
            Assert.That(Match.CatapultSignedTurn(from,to),Is.EqualTo(steps));
        }

        /// <summary>Presentation samples each turn step on the same authoritative clock.</summary>
        [TestCase(2,0)]
        [TestCase(-2,0)]
        public void CatapultTurnPoseTracksStep(int steps,int initial)
        {
            var state = new ClassicStructureState { TurnFrom = initial, TurnSteps = steps,
                TurnStartTick = 10, CatapultFacing = (initial+steps+8)&7 };
            int step = Match.CatapultTurnStepTicks, sign = System.Math.Sign(steps);
            Assert.That(Match.TryCatapultTurnPose(state,9,out _,out _,out _),Is.False);
            Assert.That(Match.TryCatapultTurnPose(state,10,out int from,out int to,out int elapsed),Is.True);
            Assert.That(from,Is.EqualTo(initial)); Assert.That(to,Is.EqualTo((initial+sign+8)&7)); Assert.That(elapsed,Is.Zero);
            Assert.That(Match.TryCatapultTurnPose(state,10+step,out from,out to,out elapsed),Is.True);
            Assert.That(from,Is.EqualTo((initial+sign+8)&7)); Assert.That(to,Is.EqualTo(state.CatapultFacing)); Assert.That(elapsed,Is.Zero);
            Assert.That(Match.TryCatapultTurnPose(state,10+2*step,out _,out _,out _),Is.False);
        }

        /// <summary>Committed shots launch once, at the clip action marker; stop before release cancels only the pending shot.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void CatapultProjectileWaitsForTurnAndAction(bool stop)
        {
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(
                new[]{Civilization.Gaul,Civilization.Roman}));
            match.Step();
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            Position origin = match.UnitAt(0).Position;
            int id = (int)typeof(Match).GetMethod("AddStructure",flags).Invoke(match,new object[]{
                ClassicStructureKind.Catapult,-1,0,origin,Match.CatapultHealth,true});
            var crew = (Dictionary<int,List<int>>)typeof(Match).GetField("catapultCrew",flags).GetValue(match);
            crew.Add(id,new List<int>{match.UnitAt(0).Id});
            Position target = match.World.Clamp(new Position(origin.X-9000,origin.Z));
            typeof(Match).GetMethod("BeginCatapultShot",flags).Invoke(match,new object[]{
                match.StructureAt(id),target,1,false});
            var state = match.StructureAt(id);
            Assert.That(state.ShotActionTick,Is.EqualTo(state.AttackStartTick+Match.CatapultAttackActionTicks));
            Assert.That(state.AttackStartTick,Is.GreaterThan(match.Tick));
            Assert.That(match.SiegeProjectileCount,Is.Zero);
            if (stop) Assert.That(match.QueueCatapultStop(0,id),Is.True);
            for (int tick=match.Tick;tick<state.ShotActionTick-1;tick++) match.Step();
            Assert.That(match.Tick,Is.EqualTo(state.ShotActionTick-1));
            Assert.That(match.SiegeProjectileCount,Is.Zero);
            match.Step();
            Assert.That(match.SiegeProjectileCount,Is.EqualTo(stop?0:1));
            if (!stop)
            {
                Assert.That(match.SiegeProjectileAt(0).LaunchTick,Is.EqualTo(state.ShotActionTick));
                Assert.That(match.SiegeProjectileAt(0).Impact,Is.EqualTo(state.ShotTarget));
                Assert.That(match.StructureAt(id).LastShotTick,Is.EqualTo(state.ShotActionTick));
                Assert.That(match.QueueCatapultStop(0,id),Is.True);
                match.Step();
                Assert.That(match.SiegeProjectileCount,Is.EqualTo(1));
            }
        }

        /// <summary>A construction tent is an attackable structure before its crew finishes construction.</summary>
        [Test]
        public void UnbuiltCatapultAcceptsExplicitAttack()
        {
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(
                new[]{Civilization.Gaul,Civilization.Roman}));
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var attacker = match.UnitAt(0);
            int id = (int)typeof(Match).GetMethod("AddStructure",flags).Invoke(match,new object[]{
                ClassicStructureKind.Catapult,-1,1,attacker.Position,Match.CatapultHealth,false});
            var crew = (Dictionary<int,List<int>>)typeof(Match).GetField("catapultCrew",flags).GetValue(match);
            crew.Add(id,new List<int>());
            Assert.That(match.StructureAt(id).Built,Is.False);
            Assert.That(match.QueueStructureAttack(0,new[]{attacker.Id},id),Is.True);
            match.Step();
            for (int i=0;i<ClassicCombat.ActionFor(attacker.ClassId);i++) match.Step();
            Assert.That(match.StructureAt(id).Alive,Is.False);
        }

        /// <summary>A unit attacking an in-range building stays put and delivers damage at its class action marker.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void StructureStrikeUsesClassAnimationAndStopsMovement(bool cancel)
        {
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(
                new[]{Civilization.Gaul,Civilization.Roman}));
            UnitState archer = default;
            for (int i=0;i<match.UnitCount;i++)
            {
                var unit = match.UnitAt(i);
                if (unit.Faction==0 && unit.ClassId==ClassicUnitClass.GArcher) { archer = unit; break; }
            }
            Assert.That(archer.Alive,Is.True);
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var target = match.World.Clamp(new Position(archer.Position.X+2000,archer.Position.Z));
            int id = (int)typeof(Match).GetMethod("AddStructure",flags).Invoke(match,new object[]{
                ClassicStructureKind.Wall,-1,1,target,Match.BuildingHealth,true});
            Assert.That(match.QueueStructureAttack(0,new[]{archer.Id},id),Is.True);
            match.Step();
            int start = match.Tick, action = ClassicCombat.ActionFor(archer.ClassId);
            Assert.That(match.TryGetStructureAttackVisual(0,archer.Id,out int visualStart,out var visualTarget),Is.True);
            Assert.That(visualStart,Is.EqualTo(start)); Assert.That(visualTarget,Is.EqualTo(target));
            Assert.That(match.StructureAt(id).Health,Is.EqualTo(Match.BuildingHealth));
            if (cancel) match.QueueMove(0,archer.Id,archer.Position);
            for (int i=1;i<action;i++) match.Step();
            Assert.That(match.StructureAt(id).Health,Is.EqualTo(Match.BuildingHealth));
            Assert.That(match.TryGetUnit(archer.Id,out var current),Is.True);
            Assert.That(current.Position,Is.EqualTo(archer.Position));
            match.Step();
            Assert.That(match.StructureAt(id).Health,Is.EqualTo(Match.BuildingHealth-(cancel?0:ClassicUnitCatalog.Get(archer.ClassId).MaxAttack)));
        }

        /// <summary>A melee building order temporarily engages a visible hostile and resumes its original assault.</summary>
        [Test]
        public void MeleeBuildingAssaultResumesAfterUnitEngagement()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules:true, unitStore:store, movement:new StructureContactMovement(),
                matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman}));
            UnitState soldier = store[1];
            var hostile = store[9]; hostile.Cooldown = 1000; store[9] = hostile;
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var target = match.World.Clamp(new Position(soldier.Position.X+2000,soldier.Position.Z));
            int building = (int)typeof(Match).GetMethod("AddStructure",flags).Invoke(match,new object[]{
                ClassicStructureKind.Wall,-1,1,target,Match.BuildingHealth,true});
            Assert.That(match.QueueStructureAttack(0,new[]{soldier.Id},building),Is.True);
            match.Step();
            for (int i=0;i<ClassicCombat.ActionFor(soldier.ClassId);i++) match.Step();
            Assert.That(match.StructureAt(building).Health,Is.LessThan(Match.BuildingHealth));
            Assert.That(store[1].TargetId,Is.EqualTo(hostile.Id));
            Assert.That(match.TryGetStructureAttackVisual(0,soldier.Id,out _,out _),Is.False);
            hostile = store[9]; hostile.RitualHidden = true; store[9] = hostile;
            match.Step();
            Assert.That(store[1].TargetId,Is.EqualTo(-1));
            Assert.That(store[1].TacticalMode,Is.EqualTo(TacticalOrderMode.None));
            int health = match.StructureAt(building).Health;
            for (int i=0;i<ClassicCombat.PeriodFor(soldier.ClassId)+ClassicCombat.ActionFor(soldier.ClassId)+5;i++) match.Step();
            Assert.That(match.StructureAt(building).Health,Is.LessThan(health));
        }

        private sealed class StructureContactMovement : IMovementBackend
        {
            public void Execute(MovementInput[] input, Position[] output, int count)
            {
                for (int i=0;i<count;i++) output[i]=MovementKernel.Advance(input[i]);
                if (count>9) output[9]=new Position(output[1].X+3500,output[1].Z);
            }
            public void Dispose() { }
        }

        [Test]
        public void TeutonCampUsesNativeRosterLimitsAndDoesNotDuplicateUnits()
        {
            var camp = new ClassicTeutonCamp(); int next = 0;
            Assert.That(camp.AdvanceSecond(() => next++), Is.EqualTo(18));
            for (int i = 0; i < ClassicTeutonCamp.ActiveArmy; i++) Assert.That(camp.DeployNext(), Is.EqualTo(i));
            Assert.That(camp.DeployNext(), Is.EqualTo(-1));
            Assert.That(camp.TryCapture(0,false), Is.False);
            Assert.That(camp.Return(0), Is.True);
            Assert.That(camp.Return(0), Is.False);
            Assert.That(camp.DeployNext(), Is.EqualTo(0));
            for (int i = 0; i < next; i++) Assert.That(camp.Retire(i), Is.True);
            Assert.That(camp.OutsideCount, Is.Zero);
            Assert.That(camp.TryCapture(0,true), Is.False);
            Assert.That(camp.TryCapture(0,false), Is.True);
            Assert.That(camp.Owner, Is.Zero);
            Assert.That(camp.Capacity, Is.EqualTo(20));
        }

        [Test]
        public void TeutonCampRespawnsPairsAndBoundsCapacity()
        {
            var camp = new ClassicTeutonCamp(); int next = 0;
            camp.AdvanceSecond(() => next++);
            for (int t = 0; t < 2000; t++) camp.AdvanceSecond(() => next++);
            Assert.That(camp.Count, Is.EqualTo(40));
            Assert.That(next, Is.EqualTo(40));
            Assert.That(camp.InsideCount, Is.EqualTo(40));
        }

        /// <summary>Authored tents start with the source roster without occupying player population or enabling random placement.</summary>
        [Test]
        public void AuthoredTeutonCampStartsShelteredAndDeploysAgainstNearbyPlayers()
        {
            var nations = new[] { Civilization.Gaul,Civilization.Roman };
            using var baseline = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(nations));
            Assert.That(baseline.TeutonCampCount,Is.Zero);
            var home = baseline.UnitAt(0).Position;
            var point = new Position(home.X,home.Z+1000);
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(nations,teutonCamps:new[] { point }));
            Assert.That(match.TeutonCampCount,Is.EqualTo(1));
            Assert.That(match.TeutonCampAt(0).Owner,Is.EqualTo(-1));
            Assert.That(match.TeutonCampAt(0).Count,Is.EqualTo(18));
            Assert.That(match.TeutonCampAt(0).OutsideCount,Is.Zero);
            Assert.That(match.TotalLivingCount,Is.EqualTo(baseline.TotalLivingCount));
            for (int i = 0; i < Match.TicksPerSecond; i++) match.Step();
            Assert.That(match.TeutonCampAt(0).OutsideCount,Is.EqualTo(ClassicTeutonCamp.ActiveArmy));
            Assert.That(match.TeutonTroopCount(0),Is.EqualTo(match.TeutonCampAt(0).Count));
        }

        /// <summary>Preserve the death identity and original timeline without increasing player population.</summary>
        [Test]
        public void TeutonCasualtyRetainsPresentationIdentityAndExpires()
        {
            using var match = new Match(classicRules:true,matchOptions:new ClassicMatchOptions(
                new[] { Civilization.Gaul,Civilization.Roman }));
            int population = match.TotalLivingCount;
            var troop = new TeutonTroopState { Id = 17, ClassId = ClassicUnitClass.TeutonMetal,
                Position = new Position(1000,2000), Facing = new Position(0,-1), Health = 0 };
            var record = typeof(Match).GetMethod("RecordTeutonCasualty",BindingFlags.Instance | BindingFlags.NonPublic);
            record.Invoke(match,new object[] { 2,troop,-1 });
            Assert.That(match.TeutonCasualtyCount,Is.EqualTo(1));
            var casualty = match.TeutonCasualtyAt(0);
            Assert.That(casualty.Camp,Is.EqualTo(2));
            Assert.That(casualty.TroopId,Is.EqualTo(17));
            Assert.That(casualty.Owner,Is.EqualTo(-1));
            Assert.That(casualty.Position,Is.EqualTo(troop.Position));
            Assert.That(casualty.Facing,Is.EqualTo(troop.Facing));
            Assert.That(casualty.ClassId,Is.EqualTo(troop.ClassId));
            int duration = 8800*Match.TicksPerSecond/1000;
            Assert.That(casualty.IsVisibleAtTick(casualty.DeathTick-1),Is.False);
            Assert.That(casualty.IsVisibleAtTick(casualty.DeathTick+duration-1),Is.True);
            Assert.That(casualty.IsVisibleAtTick(casualty.DeathTick+duration),Is.False);
            Assert.That(match.TotalLivingCount,Is.EqualTo(population));
        }

        /// <summary>Scenario tent definitions cannot alias each other or be configured without infrastructure.</summary>
        [Test]
        public void AuthoredTeutonCampOptionsRejectInvalidDefinitions()
        {
            var nations = new[] { Civilization.Gaul,Civilization.Roman };
            var point = new Position(1000,1000);
            Assert.Throws<System.ArgumentException>(() => new ClassicMatchOptions(nations,teutonCamps:new[] { point,point }));
            Assert.Throws<System.ArgumentException>(() => new ClassicMatchOptions(nations,enableInfrastructure:false,teutonCamps:new[] { point }));
            Assert.Throws<System.ArgumentException>(() => new Match(classicRules:true,matchOptions:new ClassicMatchOptions(nations,teutonCamps:new[] { new Position(int.MaxValue,0) })));
        }

        /// <summary>Repeated authored tent simulations retain identical roster order, movement and health.</summary>
        [Test]
        public void AuthoredTeutonPatrolIsDeterministic()
        {
            var options = new ClassicMatchOptions(new[] { Civilization.Gaul,Civilization.Roman },teutonCamps:new[] { new Position(-27000,1000) });
            using var first = new Match(classicRules:true,matchOptions:options);
            using var second = new Match(classicRules:true,matchOptions:options);
            for (int t = 0; t < 80; t++) { first.Step(); second.Step(); }
            Assert.That(first.TeutonTroopCount(0),Is.EqualTo(second.TeutonTroopCount(0)));
            for (int i = 0; i < first.TeutonTroopCount(0); i++)
            {
                var a = first.TeutonTroopAt(0,i); var b = second.TeutonTroopAt(0,i);
                Assert.That(a.Id,Is.EqualTo(b.Id)); Assert.That(a.Health,Is.EqualTo(b.Health));
                Assert.That(a.Position,Is.EqualTo(b.Position)); Assert.That(a.Outside,Is.EqualTo(b.Outside));
            }
        }

        /// <summary>Generated tents are deterministic and bounded; the scenario opt-in never changes player population.</summary>
        [Test]
        public void GeneratedTeutonCampsAreBoundedAndDeterministic()
        {
            var nations = new[] { Civilization.Gaul,Civilization.Roman };
            var options = new ClassicMatchOptions(nations,generateTeutonCamps:true);
            using var first = new Match(world:WorldLayout.FromScale(2),classicRules:true,matchOptions:options);
            using var second = new Match(world:WorldLayout.FromScale(2),classicRules:true,matchOptions:options);
            Assert.That(first.TeutonCampCount,Is.InRange(1,7));
            Assert.That(second.TeutonCampCount,Is.EqualTo(first.TeutonCampCount));
            Assert.That(first.TotalLivingCount,Is.EqualTo(2*Match.StartingUnitsPerFaction));
            for (int i = 0; i < first.TeutonCampCount; i++)
            {
                Position point = first.TeutonCampAt(i).Position;
                Assert.That(first.World.Contains(point),Is.True);
                Assert.That(second.TeutonCampAt(i).Position,Is.EqualTo(point));
                for (int j = 0; j < i; j++) Assert.That(point.DistanceSquared(first.TeutonCampAt(j).Position),Is.GreaterThanOrEqualTo(46875L*46875));
            }
        }

        /// <summary>Authored and generated tent configurations cannot be combined.</summary>
        [Test]
        public void GeneratedTeutonCampOptionsRejectInvalidCombinations()
        {
            var nations = new[] { Civilization.Gaul,Civilization.Roman };
            Assert.Throws<System.ArgumentException>(() => new ClassicMatchOptions(nations,generateTeutonCamps:true,enableInfrastructure:false));
            Assert.Throws<System.ArgumentException>(() => new ClassicMatchOptions(nations,generateTeutonCamps:true,teutonCamps:new[] { new Position(1000,1000) }));
        }

        [Test]
        public void BoardingAllowsNonHostileVesselsButDoesNotGrantShipControl()
        {
            var terrain = new ProceduralTerrain(WorldLayout.FromScale(1),1729,MapFamily.Coastal);
            using var match = new Match(classicRules:true, terrain:terrain, navigation:terrain.CreateNavigation(),
                matchOptions:new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }));
            var water = terrain.Hydrology.CreateNavigation();
            Position point = default; bool found = false;
            for (int z = 0; z < water.DepthCells && !found; z++) for (int x = 0; x < water.WidthCells; x++)
                if (!water.IsBlocked(x,z)) { point = water.GetCellCenter(x,z); found = true; break; }
            Assert.That(found,Is.True);
            // Fixture only: create a battle ship on the field (holderSite = -1) without waiting for a port.
            var spawn = typeof(Match).GetMethod("Spawn",BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(spawn.Invoke(match,new object[] { 1,UnitKind.Archer,point,ClassicUnitClass.ShipL,-1 }),Is.True);
            int ship = match.UnitAt(match.UnitCount-1).Id;
            var passengers = (SortedDictionary<int,List<int>>)typeof(Match).GetField("shipPassengers",BindingFlags.Instance | BindingFlags.NonPublic).GetValue(match);
            passengers.Add(ship,new List<int>());
            Assert.That(match.CanBoardVessel(0,ship),Is.False);
            Assert.That(match.QueueDiplomacy(0,1,DiplomaticRelation.Neutral),Is.True);
            match.Step();
            Assert.That(match.CanBoardVessel(0,ship),Is.True);
            Assert.That(match.QueueShipMove(0,ship,point),Is.False);
            Assert.That(match.QueueBoardShip(0,new[] { match.UnitAt(0).Id },ship),Is.True);
            Assert.That(match.QueueDiplomacy(0,1,DiplomaticRelation.Enemy),Is.True);
            match.Step();
            Assert.That(match.CanBoardVessel(0,ship),Is.False);
        }

        [Test]
        public void TownServicesHaveStableIndependentIdentity()
        {
            using var match = new Match(classicRules: true, matchOptions: new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }));
            int site = match.HomeSettlement(0);
            var ids = new HashSet<int>();
            for (int i = 0; i < ClassicResearch.ServiceCount; i++)
            {
                int id = match.ServiceStructure(site, (SettlementService)i);
                Assert.That(id, Is.GreaterThanOrEqualTo(0));
                Assert.That(ids.Add(id), Is.True);
                Assert.That(match.StructureOwner(id), Is.EqualTo(0));
                Assert.That(match.StructureAt(id).Health, Is.EqualTo(Match.BuildingHealth));
                Assert.That(match.QueueStructureRepair(0,id), Is.False);
                Assert.That(match.QueueGateMode(0,id,ClassicGateMode.Open), Is.False);
            }
        }

        [Test]
        public void NavalReferenceConstantsAndDefenses()
        {
            var ship = ClassicUnitCatalog.Get(ClassicUnitClass.ShipL);
            Assert.That(ship.Health, Is.EqualTo(3000));
            Assert.That(ship.SlashDefense, Is.EqualTo(10));
            Assert.That(ship.PierceDefense, Is.EqualTo(15));
            Assert.That(Match.ShipCapacity, Is.EqualTo(60));
            Assert.That(Match.ShipGold, Is.EqualTo(1000));
            Assert.That(Match.ShipBuildSeconds, Is.EqualTo(20));
            Assert.That(Match.IsWaterUnit(ClassicUnitClass.ShipS), Is.True);
            Assert.That(Match.IsWaterUnit(ClassicUnitClass.Hero), Is.False);
        }

        [Test]
        public void CatapultRequiresOwnedEligibleCrewAndValidGround()
        {
            using var match = new Match(classicRules: true, matchOptions: new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }));
            var ids = new List<int>();
            for (int i = 0; i < match.UnitCount; i++)
            {
                var u = match.UnitAt(i);
                if (u.Faction == 0 && u.ClassId == ClassicUnitClass.GSwordsman) ids.Add(u.Id);
            }
            Assert.That(Match.CatapultCapacity, Is.EqualTo(10));
            Assert.That(Match.CatapultBuildPercent, Is.EqualTo(15));
            Assert.That(match.QueueBuildCatapult(0,new int[0],new Position(0,0)), Is.False);
            Assert.That(match.QueueBuildCatapult(1,ids,new Position(0,0)), Is.False);
            Assert.That(match.QueueBuildCatapult(0,ids,new Position(int.MaxValue,int.MaxValue)), Is.False);
        }

        /// <summary>Manual release counts towards the living roster but does not occupy an automatic patrol slot.</summary>
        [Test]
        public void CommandedTeutonsKeepRosterIdentityWithoutPatrolControl()
        {
            var roster=new ClassicTeutonCamp();
            int next=0;
            roster.AdvanceSecond(()=>next++);
            Assert.That(roster.MarkCommanded(0),Is.False);
            for (int id=0;id<next;id++) roster.Retire(id);
            Assert.That(roster.TryCapture(0,false),Is.True);
            for (int second=0;second<400;second++) roster.AdvanceSecond(()=>next++);
            Assert.That(roster.Count,Is.EqualTo(ClassicTeutonCamp.CapturedArmy));
            int first=next-roster.Count;
            Assert.That(roster.MarkCommanded(first),Is.True);
            Assert.That(roster.MarkCommanded(first),Is.False);
            Assert.That(roster.Return(first),Is.False);
            for (int i=0;i<ClassicTeutonCamp.ActiveArmy;i++) Assert.That(roster.DeployNext(),Is.GreaterThanOrEqualTo(0));
            Assert.That(roster.DeployNext(),Is.EqualTo(-1));
            Assert.That(roster.CommandedCount,Is.EqualTo(1));
            Assert.That(roster.ActivePatrolCount,Is.EqualTo(ClassicTeutonCamp.ActiveArmy));
            Assert.That(roster.Count,Is.EqualTo(ClassicTeutonCamp.CapturedArmy));
            for (int id=first+1;id<next;id++) roster.Retire(id);
            Assert.That(roster.TryCapture(1,true),Is.False);
            Assert.That(roster.TryCapture(1,false),Is.True);
            Assert.That(roster.Retire(first),Is.True);
            Assert.That(roster.Count,Is.Zero);
            Assert.That(roster.CommandedCount,Is.Zero);
        }

        /// <summary>Transfer an owned sheltered troop into the ordinary store without duplicate identity or population.</summary>
        [Test]
        public void CapturedCampReleasesOrdinaryUnitsExactlyOnce()
        {
            var nations=new[] { Civilization.Gaul,Civilization.Roman };
            using var baseline=new Match(classicRules:true,matchOptions:new ClassicMatchOptions(nations));
            var home=baseline.UnitAt(0).Position;
            var center=new Position(home.X,home.Z+1000);
            using var match=new Match(classicRules:true,
                matchOptions:new ClassicMatchOptions(nations,teutonCamps:new[] { center }));
            const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|
                System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
            var camps=(System.Collections.IList)typeof(Match).GetField("teutonCamps",flags).GetValue(match);
            object runtime=camps[0];
            var roster=(ClassicTeutonCamp)runtime.GetType().GetField("Roster",flags).GetValue(runtime);
            var local=(System.Collections.IList)runtime.GetType().GetField("Troops",flags).GetValue(runtime);
            Assert.That(match.QueueTeutonCampExit(0,0,ClassicUnitClass.Legacy,center),Is.False);
            foreach (TeutonTroopState troop in local) roster.Retire(troop.Id);
            local.Clear();
            Assert.That(roster.TryCapture(0,false),Is.True);
            for (int i=0;i<Match.TicksPerSecond;i++) match.Step();
            int sheltered=roster.InsideCount, population=match.TotalLivingCount;
            Assert.That(sheltered,Is.GreaterThan(0));
            Assert.That(match.QueueTeutonCampExit(1,0,ClassicUnitClass.Legacy,center),Is.False);
            Assert.That(match.QueueTeutonCampExit(0,0,ClassicUnitClass.Legacy,center),Is.True);
            Assert.That(match.QueueTeutonCampExit(0,0,ClassicUnitClass.Legacy,center),Is.True);
            match.Step();
            Assert.That(roster.InsideCount,Is.Zero);
            Assert.That(roster.CommandedCount,Is.EqualTo(sheltered));
            Assert.That(match.TotalLivingCount,Is.EqualTo(population+sheltered));
            var ids=new System.Collections.Generic.HashSet<int>();
            int retire=-1;
            for (int i=0;i<match.UnitCount;i++)
            {
                var u=match.UnitAt(i);
                if (!match.TryGetTeutonCampOrigin(u.Id,out int camp,out int original)) continue;
                Assert.That(camp,Is.Zero);
                Assert.That(u.Faction,Is.Zero);
                Assert.That(ids.Add(original),Is.True);
                retire=u.Id;
            }
            Assert.That(ids.Count,Is.EqualTo(sheltered));
            typeof(Match).GetMethod("DamageItemTarget",flags).Invoke(match,new object[]{retire,int.MaxValue,-1,-1,false});
            match.Step();
            Assert.That(match.TryGetTeutonCampOrigin(retire,out _,out _),Is.False);
            Assert.That(roster.CommandedCount,Is.EqualTo(sheltered-1));
        }

    }
}
