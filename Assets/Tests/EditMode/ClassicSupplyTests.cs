using NUnit.Framework;
using Aoc.Simulation;

namespace Aoc.Tests
{
    public sealed class ClassicSupplyTests
    {
        /// <summary>Individual capacity comes from the source catalog, not the cargo limit.</summary>
        [Test]
        public void ReferenceCapacityAndTickIntervals()
        {
            Assert.That(ClassicSupply.FoodCapacity(ClassicUnitClass.GSwordsman), Is.EqualTo(20));
            Assert.That(ClassicSupply.FoodCapacity(ClassicUnitClass.Hero), Is.EqualTo(20));
            Assert.That(ClassicSupply.FoodCapacity(ClassicUnitClass.Wagon), Is.Zero);
            Assert.That(ClassicSupply.MealTicks, Is.EqualTo(200));
            Assert.That(ClassicSupply.HungerTicks, Is.EqualTo(100));
        }

        /// <summary>A meal consumes one item and heals up to the actual maximum.</summary>
        [Test]
        public void MealConsumesFoodAndCapsHealing()
        {
            var unit = new UnitState { ClassId = ClassicUnitClass.GSwordsman, Health = 248, Food = 1 };
            ClassicSupply.Advance(ref unit, 250, false);
            Assert.That(unit.Food, Is.EqualTo(1));
            Assert.That(unit.Health, Is.EqualTo(248));
            ClassicSupply.Advance(ref unit, 250, true);
            Assert.That(unit.Food, Is.Zero);
            Assert.That(unit.Health, Is.EqualTo(250));
            ClassicSupply.Advance(ref unit, 250, false);
            Assert.That(unit.Health, Is.EqualTo(245));
        }

        /// <summary>Hunger never heals a wounded unit or crosses the provisional minimum health floor.</summary>
        [TestCase(27, 25)]
        [TestCase(25, 25)]
        [TestCase(8, 8)]
        public void HungerHonorsFloorWithoutHealing(int health, int expected)
        {
            var unit = new UnitState { ClassId = ClassicUnitClass.GSwordsman, Health = health };
            ClassicSupply.Advance(ref unit, 250, false);
            Assert.That(unit.Health, Is.EqualTo(expected));
        }

        /// <summary>Loading different resources shares one capacity; unloading conserves each resource.</summary>
        [Test]
        public void SharedCargoCapacityConservesResources()
        {
            var site = new SettlementEconomy { Gold = 800, Food = 500 };
            var mule = new UnitState { ClassId = ClassicUnitClass.Wagon, Health = 200 };
            Assert.That(ClassicSupply.Transfer(ref site, ref mule, TransportAction.LoadFood), Is.EqualTo(500));
            Assert.That(ClassicSupply.Transfer(ref site, ref mule, TransportAction.LoadGold), Is.EqualTo(500));
            Assert.That(mule.CargoFood + mule.CargoGold, Is.EqualTo(ClassicSupply.CargoCapacity));
            Assert.That(site.Gold + mule.CargoGold, Is.EqualTo(800));
            Assert.That(site.Food + mule.CargoFood, Is.EqualTo(500));
            Assert.That(ClassicSupply.Transfer(ref site, ref mule, TransportAction.UnloadGold), Is.EqualTo(500));
            Assert.That(ClassicSupply.Transfer(ref site, ref mule, TransportAction.UnloadFood), Is.EqualTo(500));
            Assert.That(site.Gold, Is.EqualTo(800));
            Assert.That(site.Food, Is.EqualTo(500));
        }

        /// <summary>The playable carrier is Trader, not its abstract Wagon parent.</summary>
        [Test]
        public void MuleUsesConcreteTraderProperties()
        {
            var definition=ClassicUnitCatalog.Get(ClassicUnitClass.Wagon);
            Assert.That(definition.Health,Is.EqualTo(400));
            Assert.That(definition.ReferenceSpeed,Is.EqualTo(80));
            Assert.That(definition.Radius,Is.EqualTo(40));
            Assert.That(ClassicProgression.MaximumHealth(ClassicUnitClass.Wagon,0),Is.EqualTo(400));
            Assert.That(ClassicUnitCatalog.Spec(ClassicUnitClass.Wagon,true).Speed,Is.EqualTo(62));
        }

        /// <summary>Contextual delivery conserves both resource types and respects independent stock limits.</summary>
        [TestCase(ClassicUnitClass.Wagon)]
        [TestCase(ClassicUnitClass.ShipS)]
        public void ContextualDeliveryRetainsOverflow(ClassicUnitClass cls)
        {
            var site=new SettlementEconomy { Gold=990, Food=80 };
            var carrier=new UnitState { ClassId=cls,Health=400,CargoGold=40,CargoFood=50 };
            Assert.That(ClassicSupply.DeliverCargo(ref site,ref carrier,1000,100),Is.EqualTo(30));
            Assert.That(site.Gold,Is.EqualTo(1000));
            Assert.That(site.Food,Is.EqualTo(100));
            Assert.That(carrier.CargoGold,Is.EqualTo(30));
            Assert.That(carrier.CargoFood,Is.EqualTo(30));
        }

        /// <summary>Authored delivery requires the access cell, not a coarse radius across a wall.</summary>
        [Test]
        public void AuthoredCargoArrivalRequiresAccessCell()
        {
            var world=WorldLayout.Prototype;
            var grid=new NavigationGrid(new bool[world.Columns(250)*world.Rows(250)],world,cellSizeMillimeters:250);
            var arrival=grid.GetCellCenter(20,20);
            var adjacent=grid.GetCellCenter(21,20);
            Assert.That(Match.HasReachedCargoDestination(adjacent,arrival,grid,true),Is.False);
            Assert.That(Match.HasReachedCargoDestination(arrival,arrival,grid,true),Is.True);
            Assert.That(Match.HasReachedCargoDestination(adjacent,arrival,grid,false),Is.True);
        }

        /// <summary>Default delivery rejects empty carriers, unloads both balances and retires only an empty carrier.</summary>
        [Test]
        public void ContextualDeliveryThroughCommandPipeline()
        {
            var store=new ManagedUnitStore();
            using var match=new Match(unitStore:store,classicRules:true);
            int id=RecruitMule(match);
            Assert.That(match.QueueTransport(0,id,0,TransportAction.UnloadCargo),Is.False);
            int slot=store.Count-1;
            var mule=store[slot];
            mule.Position=mule.Destination=match.SettlementAt(0).Position;
            mule.CargoGold=20; mule.CargoFood=30; store[slot]=mule;
            var before=match.SettlementEconomyAt(0);
            Assert.That(match.QueueTransport(0,id,0,TransportAction.UnloadCargo),Is.True);
            match.Step();
            Assert.That(match.TryGetUnit(id,out _),Is.False);
            Assert.That(match.WasCargoDelivered(id),Is.True);
            var expected=ClassicEconomy.Advance(before,match.SettlementAt(0).Kind,match.Tick);
            Assert.That(match.SettlementEconomyAt(0).Gold,Is.EqualTo(expected.Gold+20));
            Assert.That(match.SettlementEconomyAt(0).Food,Is.EqualTo(expected.Food+30));
        }

        /// <summary>Full inventories retain the untransferred cargo instead of deleting it.</summary>
        [Test]
        public void UnloadPreservesOverflowAndRejectsDeadMule()
        {
            var site = new SettlementEconomy { Food = ClassicEconomy.StockLimit - 2 };
            var mule = new UnitState { ClassId = ClassicUnitClass.Wagon, Health = 200, CargoFood = 10 };
            Assert.That(ClassicSupply.Transfer(ref site, ref mule, TransportAction.UnloadFood), Is.EqualTo(2));
            Assert.That(mule.CargoFood, Is.EqualTo(8));
            mule.Health = 0;
            Assert.That(ClassicSupply.Transfer(ref site, ref mule, TransportAction.UnloadFood), Is.Zero);
            Assert.That(mule.CargoFood, Is.EqualTo(8));
        }

        /// <summary>Small load commands cap each transfer without exceeding combined cargo capacity.</summary>
        [TestCase(TransportAction.LoadFood)]
        [TestCase(TransportAction.LoadGold)]
        public void SmallLoadsPreserveStockAndSharedCapacity(TransportAction action)
        {
            var site = new SettlementEconomy { Gold = 800, Food = 800 };
            var mule = new UnitState { ClassId = ClassicUnitClass.Wagon, Health = 200, CargoGold = 600 };
            Assert.That(ClassicSupply.Transfer(ref site, ref mule, action, loadLimit: Match.SmallCargoLoad), Is.EqualTo(250));
            Assert.That(ClassicSupply.Transfer(ref site, ref mule, action, loadLimit: Match.SmallCargoLoad), Is.EqualTo(150));
            Assert.That(mule.CargoGold + mule.CargoFood, Is.EqualTo(1000));
            Assert.That(site.Gold + mule.CargoGold, Is.EqualTo(1400));
            Assert.That(site.Food + mule.CargoFood, Is.EqualTo(800));
        }

        /// <summary>Queue a small gold load and retain the original departure point as the return destination.</summary>
        [Test]
        public void SmallQueuedLoadReturnsToOrigin()
        {
            using var match = new Match(classicRules: true);
            int id = RecruitMule(match);
            Assert.That(match.TryGetUnit(id, out UnitState before), Is.True);
            var expected = match.SettlementEconomyAt(0);
            int startTick = match.Tick;
            match.QueueTransport(0,id,0,TransportAction.LoadGold,Match.SmallCargoLoad);
            match.Step();
            for (int i = 0; i < 90 && match.TryGetUnit(id,out var moving) && moving.TransportAction != TransportAction.None; i++) match.Step();
            Assert.That(match.TryGetUnit(id,out UnitState mule), Is.True);
            Assert.That(mule.CargoGold, Is.EqualTo(250));
            Assert.That(mule.TransportAction, Is.EqualTo(TransportAction.None));
            Assert.That(mule.Destination, Is.EqualTo(before.Position));
            for (int tick = startTick + 1; tick <= match.Tick; tick++)
                expected = ClassicEconomy.Advance(expected,match.SettlementAt(0).Kind,tick);
            Assert.That(match.SettlementEconomyAt(0).Gold, Is.EqualTo(expected.Gold-250));
        }

        /// <summary>Ceasefire permits a land delivery but not a withdrawal from the recipient; renewed war cancels transit.</summary>
        [Test]
        public void CeasefireAllowsDeliveryButNotWithdrawal()
        {
            using var match = new Match(classicRules: true);
            int id = RecruitMule(match);
            int destination = match.HomeSettlement(1);
            match.QueueDiplomacy(0,1,DiplomaticRelation.Neutral);
            match.Step();
            match.QueueTransport(0,id,destination,TransportAction.LoadGold);
            match.Step();
            Assert.That(match.TryGetUnit(id,out UnitState mule), Is.True);
            Assert.That(mule.TransportAction, Is.EqualTo(TransportAction.None));
            match.QueueTransport(0,id,destination,TransportAction.UnloadGold);
            match.Step();
            Assert.That(match.TryGetUnit(id,out mule), Is.True);
            Assert.That(mule.TransportAction, Is.EqualTo(TransportAction.UnloadGold));
            match.QueueDiplomacy(0,1,DiplomaticRelation.Enemy);
            match.Step();
            Assert.That(match.TryGetUnit(id,out mule), Is.True);
            Assert.That(mule.TransportAction, Is.EqualTo(TransportAction.None));
        }

        /// <summary>Both nations can recruit the common mule without modifying the raw source price.</summary>
        [TestCase(0)]
        [TestCase(1)]
        public void MuleRecruitmentUsesLocalGoldAndPopulation(int faction)
        {
            using var match = new Match(classicRules: true);
            var before = match.SettlementEconomyAt(faction);
            int count = match.UnitCount;
            match.QueueRecruit(faction, faction, ClassicUnitClass.Wagon);
            match.Step();
            Assert.That(match.UnitCount, Is.EqualTo(count + 1));
            var mule = match.UnitAt(count);
            Assert.That(mule.ClassId, Is.EqualTo(ClassicUnitClass.Wagon));
            Assert.That(mule.Faction, Is.EqualTo(faction));
            Assert.That(mule.Food + mule.CargoFood + mule.CargoGold, Is.Zero);
            Assert.That(match.SettlementEconomyAt(faction).Gold, Is.EqualTo(before.Gold - ClassicSupply.MuleGold));
            Assert.That(match.SettlementEconomyAt(faction).Population, Is.EqualTo(before.Population - 1));
            Assert.That(ClassicUnitCatalog.Get(ClassicUnitClass.Wagon).Gold, Is.EqualTo(-1));
        }

        /// <summary>Loading requires actual travel, and unloading returns exactly the transported food.</summary>
        [Test]
        public void TransportWaitsForArrivalAndUnloadsLocally()
        {
            using var match = new Match(classicRules: true);
            int id = RecruitMule(match);
            int food = match.SettlementEconomyAt(0).Food;
            Assert.That(match.TryGetUnit(id, out UnitState initial), Is.True);
            match.QueueTransport(0, id, 0, TransportAction.LoadFood);
            match.Step();
            Assert.That(match.TryGetUnit(id, out UnitState mule), Is.True);
            Assert.That(mule.CargoFood, Is.Zero);
            Assert.That(mule.TransportAction, Is.EqualTo(TransportAction.LoadFood));
            Assert.That(match.SettlementEconomyAt(0).Food, Is.EqualTo(food));
            for (int i = 0; i < 90 && mule.TransportAction != TransportAction.None; i++)
            {
                match.Step();
                Assert.That(match.TryGetUnit(id, out mule), Is.True);
            }
            Assert.That(mule.TransportAction, Is.EqualTo(TransportAction.None));
            Assert.That(mule.CargoFood, Is.EqualTo(food));
            Assert.That(mule.Destination, Is.EqualTo(initial.Position));
            Assert.That(match.SettlementEconomyAt(0).Food, Is.Zero);
            match.QueueTransport(0, id, 0, TransportAction.UnloadFood);
            match.Step();
            Assert.That(match.TryGetUnit(id, out mule), Is.False);
            Assert.That(match.WasCargoDelivered(id), Is.True);
            Assert.That(match.SettlementEconomyAt(0).Food, Is.EqualTo(food));
            for (int i = 0; i < 6; i++) match.Step();
            Assert.That(match.WasCargoDelivered(id), Is.False);
        }

        /// <summary>Foreign sites and units are rejected, and a later movement order cancels loading.</summary>
        [Test]
        public void UnauthorizedAndCancelledOrdersDoNotTransfer()
        {
            using var match = new Match(classicRules: true);
            int id = RecruitMule(match);
            match.TryGetUnit(id, out UnitState mule);
            match.QueueTransport(0, id, 1, TransportAction.LoadFood);
            match.QueueTransport(1, id, 1, TransportAction.LoadGold);
            match.QueueTransport(0, 0, 0, TransportAction.LoadFood);
            match.Step();
            Assert.That(match.TryGetUnit(id, out mule), Is.True);
            Assert.That(mule.TransportAction, Is.EqualTo(TransportAction.None));
            int food = match.SettlementEconomyAt(0).Food;
            match.QueueTransport(0, id, 0, TransportAction.LoadFood);
            match.QueueMove(0, id, mule.Position);
            match.Step();
            Assert.That(match.TryGetUnit(id, out mule), Is.True);
            Assert.That(mule.TransportAction, Is.EqualTo(TransportAction.None));
            Assert.That(mule.CargoFood, Is.Zero);
            Assert.That(match.SettlementEconomyAt(0).Food, Is.EqualTo(food));
        }

        /// <summary>Full individual food is consumed at the meal boundary, not on every tick.</summary>
        [Test]
        public void MatchConsumesFoodOnReferenceBoundary()
        {
            using var match = new Match(classicRules: true);
            for (int i = 0; i < ClassicSupply.MealTicks - 1; i++) match.Step();
            Assert.That(match.TryGetUnit(0, out UnitState unit), Is.True);
            Assert.That(unit.Food, Is.EqualTo(20));
            match.Step();
            Assert.That(match.TryGetUnit(0, out unit), Is.True);
            Assert.That(unit.Food, Is.EqualTo(19));
        }

        /// <summary>An isolated empty unit loses health only on the scheduled hunger boundary.</summary>
        [Test]
        public void IsolatedUnitStarvesOnHungerBoundary()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(unitStore: store, classicRules: true);
            UnitState hero = store[0];
            // The default hero starts inside the expanded town supply catchment.
            // Place this fixture outside every friendly settlement's supply radius.
            hero.Position = hero.Destination = new Position(-27000, 20000);
            hero.Food = 0;
            store[0] = hero;
            for (int i = 0; i < ClassicSupply.HungerTicks - 1; i++) match.Step();
            Assert.That(match.UnitAt(0).Health, Is.EqualTo(hero.Health));
            match.Step();
            Assert.That(match.UnitAt(0).Food, Is.Zero);
            Assert.That(match.UnitAt(0).Health, Is.EqualTo(hero.Health - ClassicSupply.HungerDamage));
        }

        /// <summary>Nearby cargo feeds empty units consistently in spatial and reference-scan modes.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void FriendlyMuleFeedsUnitWithoutCreatingFood(bool useSpatialGrid)
        {
            var store = new ManagedUnitStore();
            using var match = new Match(unitStore: store, classicRules: true, useSpatialGrid: useSpatialGrid);
            int id = RecruitMule(match);
            var hero = store[0];
            // Isolate both units from the home stock so only the mule can supply food.
            hero.Position = hero.Destination = new Position(-27000, 20000);
            hero.Food = 0; hero.Health -= 10;
            store[0] = hero;
            int slot = store.Count - 1;
            var mule = store[slot];
            mule.Position = mule.Destination = new Position(-27000, 21000);
            mule.CargoFood = 100;
            store[slot] = mule;
            for (int i = match.Tick; i < ClassicSupply.HungerTicks; i++) match.Step();
            Assert.That(match.TryGetUnit(hero.Id, out hero), Is.True);
            Assert.That(match.TryGetUnit(id, out mule), Is.True);
            Assert.That(hero.Food, Is.EqualTo(20));
            Assert.That(mule.CargoFood, Is.EqualTo(80));
            Assert.That(hero.Health, Is.EqualTo(990));
        }

        /// <summary>Units outside the old short supply radius but close to their own hall use local stock first.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void NearbyHomeSuppliesBeforeMule(bool useSpatialGrid)
        {
            var store = new ManagedUnitStore();
            using var match = new Match(unitStore: store, classicRules: true, useSpatialGrid: useSpatialGrid);
            int id = RecruitMule(match);
            var hero = store[0];
            Assert.That(hero.Position.DistanceSquared(match.SettlementAt(0).Position),
                Is.GreaterThan((long)ClassicSupply.SupplyRadius * ClassicSupply.SupplyRadius));
            hero.Food = 0;
            store[0] = hero;
            int slot = store.Count - 1;
            var mule = store[slot];
            mule.Position = mule.Destination = hero.Position;
            mule.CargoFood = 100;
            store[slot] = mule;
            while (match.Tick < ClassicSupply.HungerTicks - 1) match.Step();
            int stock = match.SettlementEconomyAt(0).Food;
            Assert.That(match.UnitAt(0).Food, Is.Zero);
            match.Step();
            Assert.That(match.TryGetUnit(hero.Id, out hero), Is.True);
            Assert.That(match.TryGetUnit(id, out mule), Is.True);
            Assert.That(hero.Food, Is.EqualTo(20));
            Assert.That(hero.Health, Is.EqualTo(1000));
            Assert.That(mule.CargoFood, Is.EqualTo(100));
            Assert.That(match.SettlementEconomyAt(0).Food, Is.EqualTo(stock - 20));
        }

        /// <summary>Move cargo between distinct owned sites without teleporting or pooling stock.</summary>
        [Test]
        public void GoldMovesBetweenCapturedVillageAndHome()
        {
            using var match = new Match(classicRules: true);
            int id = RecruitMule(match);
            match.QueueTransport(0, id, 0, TransportAction.LoadGold);
            for (int i = 0; i < 100; i++) StepWithPassiveOpponent(match);
            Assert.That(match.TryGetUnit(id, out UnitState mule), Is.True);
            Assert.That(mule.CargoGold, Is.EqualTo(ClassicSupply.CargoCapacity));
            Position village = match.SettlementAt(3).Position;
            // A mule alone cannot capture, even after it has stood at the site for the full capture period.
            match.QueueMove(0, id, village);
            for (int i = 0; i < 900; i++) StepWithPassiveOpponent(match);
            Assert.That(match.TryGetUnit(id, out mule), Is.True);
            Assert.That(mule.Position, Is.EqualTo(village));
            Assert.That(match.SettlementAt(3).Owner, Is.EqualTo(-1));
            Assert.That(match.SettlementEconomyAt(3).Gold, Is.Zero);
            // A combat-capable unit captures the village; the mule can then unload.
            match.QueueCapture(0, new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 }, 3);
            for (int i = 0; i < 1800 && match.SettlementAt(3).Owner != 0; i++) StepWithPassiveOpponent(match);
            Assert.That(match.SettlementAt(3).Owner, Is.Zero);
            Assert.That(match.SettlementEconomyAt(3).Gold, Is.Zero);
            match.QueueTransport(0, id, 3, TransportAction.UnloadGold);
            StepWithPassiveOpponent(match);
            Assert.That(match.TryGetUnit(id, out mule), Is.False);
            Assert.That(match.SettlementEconomyAt(3).Gold, Is.EqualTo(ClassicSupply.CargoCapacity));
        }

        /// <summary>Keep the scripted opponent at its current position; recruitment remains active.</summary>
        private static void StepWithPassiveOpponent(Match match)
        {
            for (int i = 0; i < match.UnitCount; i++)
            {
                UnitState unit = match.UnitAt(i);
                if (unit.Faction == 1) match.QueueMove(1, unit.Id, unit.Position);
            }
            match.Step();
        }

        /// <summary>Direct benchmark scenarios preserve the combat-only workload.</summary>
        [Test]
        public void BenchmarkDoesNotActivateFood()
        {
            using var match = Match.CreateBenchmark(2, classicRules: true);
            Assert.That(match.UnitAt(0).Food, Is.Zero);
            match.QueueMove(0, match.UnitAt(0).Id, match.UnitAt(0).Position);
            match.QueueMove(1, match.UnitAt(1).Id, match.UnitAt(1).Position);
            int health = match.UnitAt(0).Health;
            for (int i = 0; i < ClassicSupply.MealTicks; i++) match.Step();
            Assert.That(match.UnitAt(0).Health, Is.EqualTo(health));
            Assert.That(match.UnitAt(0).Food, Is.Zero);
        }

        /// <summary>Recruit a mule at the first fort and return its stable identity.</summary>
        private static int RecruitMule(Match match)
        {
            int slot = match.UnitCount;
            match.QueueRecruit(0, 0, ClassicUnitClass.Wagon);
            match.Step();
            Assert.That(match.UnitCount, Is.EqualTo(slot + 1));
            return match.UnitAt(slot).Id;
        }
    }
}
