using System;
using System.Collections.Generic;
using System.Reflection;
using Aoc.Simulation;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class ClassicStrategicFidelityTests
    {
        [TestCase(20, true, 20, 500)]
        [TestCase(21, true, 1, 510)]
        [TestCase(100, false, 100, 500)]
        public void GallicSalesRespectThresholdAndPolicy(int food, bool enabled, int expectedFood, int expectedGold)
        {
            var stock = ClassicOutposts.Advance(new SettlementEconomy { Food = food, Gold = 500 }, SettlementKind.GallicOutpost, enabled);
            Assert.That(stock.Food, Is.EqualTo(expectedFood));
            Assert.That(stock.Gold, Is.EqualTo(expectedGold));
        }

        [TestCase(1999, 1999)]
        [TestCase(2000, 2008)]
        [TestCase(9999, 10000)]
        public void RomanInterestRespectsReserveAndCapacity(int gold, int expected)
        {
            var stock = ClassicOutposts.Advance(new SettlementEconomy { Gold = gold }, SettlementKind.RomanOutpost, false);
            Assert.That(stock.Gold, Is.EqualTo(expected));
        }

        [Test]
        public void FullGoldStoreDoesNotConsumeFood()
        {
            var stock = ClassicOutposts.Advance(new SettlementEconomy { Gold = 9999, Food = 100 }, SettlementKind.GallicOutpost, true);
            Assert.That(stock.Food, Is.EqualTo(100));
            Assert.That(stock.Gold, Is.EqualTo(9999));
        }

        [TestCase(GlobalRitual.WindOfWisdom, 1, 0)]
        [TestCase(GlobalRitual.Starvation, 3, 300)]
        [TestCase(GlobalRitual.GoldenRain, 5, 120)]
        [TestCase(GlobalRitual.DeathWish, 6, 60)]
        [TestCase(GlobalRitual.Bloodlust, 8, 360)]
        [TestCase(GlobalRitual.TeutonUprising, 10, 300)]
        public void RitualMetadataMatchesReference(GlobalRitual ritual, int mages, int seconds)
        {
            Assert.That(ClassicGlobalRituals.RequiredMages(ritual), Is.EqualTo(mages));
            Assert.That(ClassicGlobalRituals.DurationSeconds(ritual), Is.EqualTo(seconds));
        }

        [TestCase(1, 2, 3)]
        [TestCase(39, 5, 40)]
        [TestCase(41, 5, 41)]
        public void WindOfWisdomGrantsPersonalLevelsWithinManualCap(int level, int sacrifices, int expected)
        {
            var unit = new UnitState { ClassId = ClassicUnitClass.GSwordsman, Health = 10,
                Experience = ClassicProgression.Threshold(level) };
            ClassicGlobalRituals.ApplyWindOfWisdom(ref unit, sacrifices);
            Assert.That(ClassicProgression.Level(unit.Experience), Is.EqualTo(expected));
        }

        [TestCase(SettlementKind.Fortress, 100, 120)]
        [TestCase(SettlementKind.City, 100, 120)]
        [TestCase(SettlementKind.Village, 100, 100)]
        public void GoldenRainOnlyChangesStrongholdGold(SettlementKind kind, int gold, int expected)
        {
            var stock = ClassicGlobalRituals.ApplyGoldenRain(new SettlementEconomy { Gold = gold, Food = 50 }, kind);
            Assert.That(stock.Gold, Is.EqualTo(expected));
            Assert.That(stock.Food, Is.EqualTo(50));
        }

        [TestCase(0,0)]
        [TestCase(12,0)]
        [TestCase(20,0)]
        [TestCase(35,15)]
        public void ProvisionalStarvationDrainsFoodWithoutTouchingOtherStocks(int food,int expected)
        {
            Assert.That(ClassicGlobalRituals.IsImplemented(GlobalRitual.Starvation),Is.True);
            var stock = ClassicGlobalRituals.ApplyStarvation(new SettlementEconomy { Food=food, Gold=100, Population=50 });
            Assert.That(stock.Food,Is.EqualTo(expected));
            Assert.That(stock.Gold,Is.EqualTo(100));
            Assert.That(stock.Population,Is.EqualTo(50));
            var mule = new UnitState { Health=100, ClassId=ClassicUnitClass.Wagon, CargoFood=food, CargoGold=80, Food=10 };
            ClassicGlobalRituals.ApplyStarvation(ref mule);
            Assert.That(mule.CargoFood,Is.EqualTo(expected));
            Assert.That(mule.CargoGold,Is.EqualTo(80));
            Assert.That(mule.Food,Is.EqualTo(10));
            mule.ClassId=ClassicUnitClass.ShipS;
            mule.CargoFood=food;
            ClassicGlobalRituals.ApplyStarvation(ref mule);
            Assert.That(mule.CargoFood,Is.EqualTo(food));
        }

        [Test]
        public void StarvationPulsesAllStocksAndStopsWhenCastersAreCancelled()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules:true,unitStore:store,
                matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman}));
            var flags = BindingFlags.Instance|BindingFlags.NonPublic;
            var stocks = (List<SettlementEconomy>)typeof(Match).GetField("localEconomies",flags).GetValue(match);
            for (int i=0;i<stocks.Count;i++) stocks[i]=new SettlementEconomy { Food=100, Gold=100, Population=50 };
            var mage=store[0]; mage.ClassId=ClassicUnitClass.GDruid; mage.Health=100; store[0]=mage;
            var casters=(List<int>)typeof(Match).GetField("globalCasters",flags).GetValue(match);
            casters.Add(mage.Id);
            typeof(Match).GetField("globalRitualKind",flags).SetValue(match,GlobalRitual.Starvation);
            typeof(Match).GetField("globalRitualOwner",flags).SetValue(match,mage.Faction);
            typeof(Match).GetField("globalRitualEnd",flags).SetValue(match,300*Match.TicksPerSecond);
            var resolve=typeof(Match).GetMethod("ResolveGlobalRitual",flags);
            var tick=typeof(Match).GetProperty("Tick").GetSetMethod(true);
            resolve.Invoke(match,null);
            Assert.That(stocks.TrueForAll(stock=>stock.Food==80 && stock.Gold==100),Is.True);
            tick.Invoke(match,new object[]{Match.TicksPerSecond});
            resolve.Invoke(match,null);
            Assert.That(stocks.TrueForAll(stock=>stock.Food==80),Is.True);
            tick.Invoke(match,new object[]{2*Match.TicksPerSecond});
            resolve.Invoke(match,null);
            Assert.That(stocks.TrueForAll(stock=>stock.Food==60),Is.True);
            casters.Clear();
            tick.Invoke(match,new object[]{4*Match.TicksPerSecond});
            resolve.Invoke(match,null);
            Assert.That(stocks.TrueForAll(stock=>stock.Food==60),Is.True);
        }

        /// <summary>Exercise the actual queue, deadline, cancellation and source no-tents prerequisite.</summary>
        [TestCase(false,false)]
        [TestCase(true,true)]
        [TestCase(true,false)]
        public void UprisingRequiresTentsAndCompletesOnlyWithSurvivingCasters(bool tents,bool cancel)
        {
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var options=new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman},
                teutonCamps:tents ? new[]{new Position(-27000,1000),new Position(27000,1000)} : null);
            using var match=new Match(classicRules:true,matchOptions:options);
            Assert.That(ClassicGlobalRituals.IsImplemented(GlobalRitual.TeutonUprising),Is.True);
            Assert.That(match.HasStonehenge,Is.True);
            var spawn=typeof(Match).GetMethod("Spawn",flags);
            var mageIds=new List<int>();
            for (int i=0;i<10;i++)
            {
                if (i==9) Assert.That(match.CanStartGlobalRitual(0,GlobalRitual.TeutonUprising,0),Is.False);
                Assert.That((bool)spawn.Invoke(match,new object[]{0,UnitKind.Infantry,match.StonehengePosition,
                    ClassicUnitClass.GDruid,-1}),Is.True);
                mageIds.Add(match.UnitAt(match.UnitCount-1).Id);
            }
            Assert.That(match.CanStartGlobalRitual(0,GlobalRitual.TeutonUprising,0),Is.EqualTo(tents));
            Assert.That(match.QueueGlobalRitual(0,GlobalRitual.TeutonUprising),Is.EqualTo(tents));
            if (!tents) return;
            typeof(Match).GetMethod("ApplyOrders",flags).Invoke(match,null);
            Assert.That(match.ActiveGlobalRitual,Is.EqualTo(GlobalRitual.TeutonUprising));
            var resolve=typeof(Match).GetMethod("ResolveGlobalRitual",flags);
            var tick=typeof(Match).GetProperty("Tick").GetSetMethod(true);
            int deadline=ClassicGlobalRituals.DurationSeconds(GlobalRitual.TeutonUprising)*Match.TicksPerSecond;
            tick.Invoke(match,new object[]{deadline-1});
            resolve.Invoke(match,null);
            Assert.That(match.TeutonUprisingCount,Is.Zero);
            if (cancel)
            {
                var cancelMage=typeof(Match).GetMethod("CancelGlobalRitual",flags);
                foreach (int id in mageIds) cancelMage.Invoke(match,new object[]{id});
            }
            tick.Invoke(match,new object[]{deadline});
            resolve.Invoke(match,null);
            Assert.That(match.GlobalRitualActive,Is.False);
            Assert.That(match.TeutonUprisingCount,Is.EqualTo(cancel ? 0 : 2*ClassicGlobalRituals.TeutonDisasterCount));
            foreach (int id in mageIds)
            {
                Assert.That(match.TryGetUnit(id,out var mage),Is.True);
                Assert.That(mage.Alive,Is.EqualTo(cancel));
            }
            if (!cancel)
            {
                for (int camp=0;camp<match.TeutonCampCount;camp++)
                {
                    Assert.That(match.TeutonCampAt(camp).Count,Is.EqualTo(18));
                    Assert.That(match.TeutonCampAt(camp).OutsideCount,Is.Zero);
                    int raiders=0;
                    for (int i=0;i<match.TeutonTroopCount(camp);i++)
                    {
                        var troop=match.TeutonTroopAt(camp,i);
                        if (!troop.Uprising) continue;
                        raiders++;
                        Assert.That(troop.Outside,Is.True);
                        Assert.That(troop.Position,Is.EqualTo(match.TeutonCampAt(camp).Position));
                    }
                    Assert.That(raiders,Is.EqualTo(20));
                }
                // A second completion cannot duplicate an already full independent wave.
                typeof(Match).GetMethod("LaunchTeutonUprising",flags).Invoke(match,null);
                Assert.That(match.TeutonUprisingCount,Is.EqualTo(40));
            }
        }

        /// <summary>Ordinary patrols depart from a free cell even when the authored tent center is blocked.</summary>
        [Test]
        public void NormalPatrolDeploysFromBlockedTent()
        {
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var grid=new NavigationGrid(new bool[NavigationGrid.Columns*NavigationGrid.Rows]);
            var store=new ManagedUnitStore();
            var center=new Position(-27000,1000);
            using var match=new Match(classicRules:true,navigation:grid,unitStore:store,useSpatialGrid:false,
                matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman}));
            typeof(Match).GetMethod("AddTeutonCamp",flags).Invoke(match,new object[]{center});
            for (int i=0;i<store.Count;i++)
            {
                var unit=store[i]; unit.Position=new Position(27000,1000);
                if (i==0)
                {
                    unit.Position=new Position(-21000,1000);
                    unit.ClassId=ClassicUnitClass.GArcher;
                    unit.TacticalMode=TacticalOrderMode.Move;
                }
                store[i]=unit;
            }
            int x=match.World.XCell(center.X,grid.CellSizeMillimeters);
            int z=match.World.ZCell(center.Z,grid.CellSizeMillimeters);
            typeof(NavigationGrid).GetMethod("SetDynamicBlocked",flags).Invoke(grid,new object[]{x,z,true});
            typeof(Match).GetProperty("Tick").GetSetMethod(true).Invoke(match,new object[]{Match.TicksPerSecond});
            typeof(Match).GetMethod("AdvanceTeutonCamps",flags).Invoke(match,null);
            Assert.That(grid.IsWalkable(center),Is.False);
            Assert.That(match.TeutonCampAt(0).OutsideCount,Is.EqualTo(ClassicTeutonCamp.ActiveArmy));
            int outside=0;
            for (int i=0;i<match.TeutonTroopCount(0);i++)
            {
                var troop=match.TeutonTroopAt(0,i);
                if (!troop.Outside) continue;
                outside++;
                Assert.That(grid.IsWalkable(troop.Position),Is.True);
                Assert.That(troop.Uprising,Is.False);
            }
            Assert.That(outside,Is.EqualTo(ClassicTeutonCamp.ActiveArmy));
        }

        /// <summary>Independent combat cannot spend a player's attack through a closed collision cell.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void NeutralRetaliationRespectsDynamicCollision(bool blocked)
        {
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var grid=new NavigationGrid(new bool[NavigationGrid.Columns*NavigationGrid.Rows]);
            var store=new ManagedUnitStore();
            using var match=Match.CreateBenchmark(2,classicRules:true,navigation:grid,unitStore:store,useSpatialGrid:false);
            var archer=store[0];
            archer.ClassId=ClassicUnitClass.GArcher; archer.Kind=UnitKind.Archer;
            archer.Position=new Position(-3000,1000); archer.Health=140;
            archer.Cooldown=0; archer.AttackWindup=0; archer.TargetId=-1;
            archer.TacticalMode=TacticalOrderMode.None;
            store[0]=archer;
            var other=store[1]; other.Position=new Position(27000,1000); store[1]=other;
            var target=new Position(3000,1000);
            if (blocked)
                typeof(NavigationGrid).GetMethod("SetDynamicBlocked",flags).Invoke(grid,new object[]{
                    match.World.XCell(1000,grid.CellSizeMillimeters),
                    match.World.ZCell(1000,grid.CellSizeMillimeters),true});
            match.SetClassicAudioPresentation(true);
            int damage=(int)typeof(Match).GetMethod("NeutralRetaliation",flags).Invoke(match,
                new object[]{target,ClassicUnitClass.TeutonMetal,-1,400,1});
            Assert.That(damage>0,Is.EqualTo(!blocked));
            Assert.That(store[0].Cooldown>0,Is.EqualTo(!blocked));
            var audio=new List<ClassicAttackAudio>(); match.DrainClassicAttackAudio(audio);
            Assert.That(audio.Count,Is.EqualTo(blocked?0:1));
        }

        /// <summary>A disaster exits from a free cell without removing any collision bits from the tent.</summary>
        [Test]
        public void UprisingFindsWalkableExitFromBlockedTent()
        {
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var grid=new NavigationGrid(new bool[NavigationGrid.Columns*NavigationGrid.Rows]);
            var camp=new Position(-27000,1000);
            using var match=new Match(classicRules:true,navigation:grid,
                matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman}));
            // Simulate an authored tent with an obstructed center, bypassing generated-map camp admission.
            typeof(Match).GetMethod("AddTeutonCamp",flags).Invoke(match,new object[]{camp});
            int x=match.World.XCell(camp.X,grid.CellSizeMillimeters);
            int z=match.World.ZCell(camp.Z,grid.CellSizeMillimeters);
            // The navigation fixture directly models the source obstacle, regardless of starting units.
            typeof(NavigationGrid).GetMethod("SetDynamicBlocked",flags).Invoke(grid,new object[]{x,z,true});
            typeof(Match).GetMethod("LaunchTeutonUprising",flags).Invoke(match,null);
            Assert.That(match.TeutonUprisingCount,Is.EqualTo(20));
            Assert.That(grid.IsWalkable(camp),Is.False);
            for (int i=0;i<match.TeutonTroopCount(0);i++)
            {
                var troop=match.TeutonTroopAt(0,i);
                if (troop.Uprising) Assert.That(grid.IsWalkable(troop.Position),Is.True);
            }
        }

        /// <summary>Neutral raids use loyalty and cannot capture a defended settlement or gain a player slot.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void UprisingCaptureRespectsPlayerPresence(bool defended)
        {
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var store=new ManagedUnitStore();
            using var match=new Match(classicRules:true,unitStore:store,useSpatialGrid:false,
                matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman}));
            int home=match.HomeSettlement(0);
            var sites=(List<SettlementState>)typeof(Match).GetField("settlements",flags).GetValue(match);
            var site=sites[home]; site.Loyalty=10; sites[home]=site;
            for (int i=0;i<store.Count;i++)
            {
                var unit=store[i];
                unit.Position=match.SettlementAt(match.HomeSettlement(1)).Position;
                if (defended && i==0) unit.Position=site.Position;
                store[i]=unit;
            }
            var presence=new int[sites.Count]; presence[home]=20;
            typeof(Match).GetField("uprisingPresence",flags).SetValue(match,presence);
            typeof(Match).GetProperty("Tick").GetSetMethod(true).Invoke(match,new object[]{Match.LoyaltyInterval});
            typeof(Match).GetMethod("ResolveClassicCapture",flags).Invoke(match,null);
            Assert.That(match.SettlementAt(home).Owner,Is.EqualTo(defended ? 0 : -1));
            Assert.That(match.SettlementAt(home).Loyalty,Is.EqualTo(defended ? 20 : 100));
        }

        [Test]
        public void BloodlustUsesMaximumEquippedDamage()
        {
            var attacker = new UnitState { ClassId = ClassicUnitClass.GSwordsman, ItemAttack = 3, ItemMaxAttack = 4 };
            var defender = new UnitState { ClassId = ClassicUnitClass.RHastatus };
            Assert.That(ClassicCombat.EquippedDamage(attacker, defender, 1, 100, true),
                Is.EqualTo(ClassicUnitCatalog.Get(attacker.ClassId).MaxAttack + 7));
        }

        [TestCase(-1)]
        [TestCase(2)]
        [TestCase(int.MaxValue)]
        public void InvalidRecruitmentPlayerDoesNotChangePopulationOrStock(int player)
        {
            using var match = new Match(classicRules: true);
            using var control = new Match(classicRules: true);
            match.QueueRecruit(player, UnitKind.Infantry);
            match.QueueRecruit(player, ClassicUnitClass.GSwordsman);
            match.Step(); control.Step();
            Assert.That(match.UnitCount, Is.EqualTo(control.UnitCount));
            Assert.That(match.GetStock(0).Gold, Is.EqualTo(control.GetStock(0).Gold));
            Assert.That(match.GetStock(0).Food, Is.EqualTo(control.GetStock(0).Food));
        }

        /// <summary>Set up ritual research for a focused fixture without waiting for recruitment or research.</summary>
        private static void GrantFixtureResearch(Match match, string key)
        {
            var field = typeof(Match).GetField("playerResearch", BindingFlags.Instance | BindingFlags.NonPublic);
            var flags = (Dictionary<string, int>[])field.GetValue(match);
            flags[0][key] = 1;
        }

        /// <summary>Wrath feedback is emitted at the existing impact, including lethal hits, without changing damage.</summary>
        [TestCase(true,false)]
        [TestCase(true,true)]
        [TestCase(false,true)]
        public void JupiterFeedbackMatchesCommittedDamage(bool presentation,bool lethal)
        {
            var store=new ManagedUnitStore();
            using var match=new Match(classicRules:true,unitStore:store,
                matchOptions:new ClassicMatchOptions(new[]{Civilization.Roman,Civilization.Gaul}));
            var flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var spawn=typeof(Match).GetMethod("Spawn",flags);
            Position point=match.UnitAt(0).Position;
            Assert.That((bool)spawn.Invoke(match,new object[]{0,UnitKind.Infantry,point,ClassicUnitClass.RPriest,-1}),Is.True);
            var priest=store[store.Count-1];
            Assert.That((bool)spawn.Invoke(match,new object[]{1,lethal?UnitKind.Infantry:UnitKind.Hero,point,
                lethal?ClassicUnitClass.GSwordsman:ClassicUnitClass.Hero,-1}),Is.True);
            var victim=store[store.Count-1];
            int targetHealth=victim.Health;
            GrantFixtureResearch(match,"Wrath of Jupiter");
            match.SetWorldEffectPresentation(presentation);
            Assert.That(match.QueueWrath(0,priest.Id,victim.Id),Is.True);
            // Isolate the same production order-commit path without unrelated combat or AI.
            typeof(Match).GetMethod("ApplyOrders",flags).Invoke(match,null);
            typeof(Match).GetMethod("ResolveJupiterOrders",flags).Invoke(match,null);
            Assert.That(match.TryGetUnit(priest.Id,out var deadPriest),Is.True);
            Assert.That(deadPriest.Health,Is.Zero);
            Assert.That(match.TryGetUnit(victim.Id,out var target),Is.True);
            Assert.That(target.Health,Is.EqualTo(Math.Max(0,targetHealth-(lethal?Match.JupiterUnitDamage:Match.JupiterHeroDamage))));
            Assert.That(match.WorldEffectCount,Is.EqualTo(presentation?1:0));
            if (presentation)
            {
                var effect=match.WorldEffectAt(0);
                Assert.That(effect.Kind,Is.EqualTo(ClassicWorldEffectKind.Lightning3));
                Assert.That(effect.Position,Is.EqualTo(point));
            }
        }

        /// <summary>Join an existing invisibility ritual only after its explicit research flag is granted.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void HelpSacrificeSharesOneRitualAndRevealsOnCancellation(bool granted)
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules: true, unitStore: store,
                matchOptions: new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman },
                    helpSacrificePlayers: granted ? new[] { 0 } : null));
            var caster = store[1]; var helper = store[2];
            Position center = caster.Position;
            caster.ClassId = helper.ClassId = ClassicUnitClass.GDruid;
            caster.Health = helper.Health = ClassicUnitCatalog.Get(ClassicUnitClass.GDruid).Health;
            caster.Destination = center;
            helper.Position = helper.Destination = new Position(center.X + 14000, center.Z);
            store[1] = caster; store[2] = helper;
            GrantFixtureResearch(match, "Invisibility");
            Assert.That(match.QueueRitual(0, new[] { caster.Id }, ClassicRitual.Invisibility, center), Is.True);
            match.Step();
            Assert.That(match.ActiveRitualCount, Is.EqualTo(1));
            Assert.That(match.HasPlayerResearch(0, "Help Sacrifice"), Is.EqualTo(granted));
            Assert.That(match.TryGetRitualVisualAction(0,caster.Id,out int elapsed,out Position target),Is.True);
            Assert.That(elapsed,Is.GreaterThanOrEqualTo(0)); Assert.That(target,Is.EqualTo(center));
            Assert.That(match.TryGetRitualVisualAction(1,caster.Id,out _,out _),Is.False);
            if (!granted)
            {
                Assert.That(match.QueueHelpSacrifice(0, new[] { helper.Id }, caster.Id), Is.False);
                return;
            }
            Assert.That(match.QueueHelpSacrifice(0, new[] { helper.Id, helper.Id, caster.Id }, caster.Id), Is.True);
            Assert.That(match.QueueHelpSacrifice(0, new[] { helper.Id }, caster.Id), Is.True);
            match.Step();
            Assert.That(match.ActiveRitualCount, Is.EqualTo(1));
            Assert.That(match.IsChannelingRitual(helper.Id), Is.True);
            Assert.That(store[2].RitualHidden, Is.False);
            Assert.That(match.TryGetRitualVisualAction(0,helper.Id,out _,out _),Is.False);
            helper = store[2]; helper.Position = new Position(center.X + 2000, center.Z); store[2] = helper;
            match.Step();
            Assert.That(store[2].RitualHidden, Is.True);
            Assert.That(match.TryGetRitualVisualAction(0,helper.Id,out _,out _),Is.True);
            match.QueueMove(0, helper.Id, new Position(center.X + 12000, center.Z));
            match.Step();
            Assert.That(match.IsChannelingRitual(helper.Id), Is.False);
            Assert.That(store[2].RitualHidden, Is.False);
            Assert.That(match.TryGetRitualVisualAction(0,helper.Id,out _,out _),Is.False);
            Assert.That(match.IsChannelingRitual(caster.Id), Is.True);
            Assert.That(match.ActiveRitualCount, Is.EqualTo(1));
        }

        /// <summary>One active shared Mist plan exposes its center and elapsed time, not one effect per priest.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void MistVisualFollowsActivePlanAndVisibility(bool fog)
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules:true,unitStore:store,fogOfWar:fog,
                matchOptions:new ClassicMatchOptions(new[] { Civilization.Gaul, Civilization.Roman }));
            var caster = store[1];
            var helper = store[2];
            Position center = caster.Position;
            caster.ClassId = helper.ClassId = ClassicUnitClass.RPriest;
            caster.Health = helper.Health = ClassicUnitCatalog.Get(ClassicUnitClass.RPriest).Health;
            caster.Destination = center;
            helper.Position = helper.Destination = center;
            store[1]=caster; store[2]=helper;
            GrantFixtureResearch(match,"Cloud of Plague");
            Assert.That(match.QueueRitual(0,new[] { caster.Id,helper.Id },ClassicRitual.CloudOfPlague,center),Is.True);
            Assert.That(match.TryGetMistVisual(0,0,out _,out _),Is.False);
            match.Step();
            Assert.That(match.ActiveRitualCount,Is.EqualTo(1));
            Assert.That(match.TryGetMistVisual(0,0,out Position point,out int elapsed),Is.True);
            Assert.That(point,Is.EqualTo(center));
            Assert.That(elapsed,Is.Zero);
            Assert.That(match.TryGetMistVisual(0,1,out _,out _),Is.False);
            Assert.That(match.TryGetMistVisual(-1,0,out _,out _),Is.False);
            if (fog)
            {
                Assert.That(match.Fog.At(1,center),Is.Not.EqualTo(FogState.Visible));
                Assert.That(match.TryGetMistVisual(1,0,out _,out _),Is.False);
            }
            match.Step();
            Assert.That(match.TryGetMistVisual(0,0,out _,out elapsed),Is.True);
            Assert.That(elapsed,Is.EqualTo(1));
            var destination = new Position(center.X+12000,center.Z);
            match.QueueMove(0,caster.Id,destination);
            match.QueueMove(0,helper.Id,destination);
            match.Step();
            Assert.That(match.TryGetMistVisual(0,0,out _,out _),Is.False);
        }

        /// <summary>A distant remaining priest cannot display an active cloud until reaching its ritual center.</summary>
        [Test]
        public void MistVisualRequiresAnArrivedLivingContributor()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules:true, unitStore:store,
                matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman}));
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var caster = store[1]; var helper = store[2];
            Position center = caster.Position;
            caster.ClassId = helper.ClassId = ClassicUnitClass.RPriest;
            caster.Health = helper.Health = ClassicUnitCatalog.Get(caster.ClassId).Health;
            caster.Destination = center;
            helper.Position = helper.Destination = new Position(center.X + 12000,center.Z);
            store[1] = caster; store[2] = helper;
            GrantFixtureResearch(match,"Cloud of Plague");
            Assert.That(match.QueueRitual(0,new[]{caster.Id,helper.Id},ClassicRitual.CloudOfPlague,center),Is.True);
            typeof(Match).GetMethod("ApplyOrders",flags).Invoke(match,null);
            typeof(Match).GetMethod("ResolveRituals",flags).Invoke(match,null);
            Assert.That(match.TryGetMistVisual(0,0,out _,out _),Is.True);
            typeof(Match).GetMethod("CancelRitual",flags).Invoke(match,new object[]{caster.Id});
            Assert.That(match.TryGetMistVisual(0,0,out _,out _),Is.False);
            helper = store[2]; helper.Position = center; store[2] = helper;
            Assert.That(match.TryGetMistVisual(0,0,out _,out _),Is.True);
        }

        /// <summary>Drive only the real ritual resolver to test the first and repeated Mist health toll boundaries.</summary>
        [Test]
        public void MistConsumesOnLoopBoundaries()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(classicRules:true,unitStore:store,
                matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman}));
            var flags = BindingFlags.Instance|BindingFlags.NonPublic;
            var caster = store[1];
            caster.ClassId = ClassicUnitClass.RPriest;
            caster.Health = ClassicUnitCatalog.Get(caster.ClassId).Health;
            caster.Position = caster.Destination = new Position(0,0);
            store[1] = caster;
            GrantFixtureResearch(match,"Cloud of Plague");
            Assert.That(match.QueueRitual(0,new[]{caster.Id},ClassicRitual.CloudOfPlague,caster.Position),Is.True);
            typeof(Match).GetMethod("ApplyOrders",flags).Invoke(match,null);
            var resolve = typeof(Match).GetMethod("ResolveRituals",flags);
            var tick = typeof(Match).GetProperty("Tick").GetSetMethod(true);
            resolve.Invoke(match,null);
            Assert.That(match.ActiveRitualCount,Is.EqualTo(1));
            foreach (int time in new[]{30,59,60,89,90})
            {
                tick.Invoke(match,new object[]{time});
                resolve.Invoke(match,null);
                int pulses = time < 60 ? 0 : time < 90 ? 1 : 2;
                Assert.That(store[1].Health,Is.EqualTo(caster.Health-pulses*Match.MistToll));
            }
        }

        /// <summary>Source Hide keeps a distant squad member invisible until its own commander also leaves the ritual.</summary>
        [Test]
        public void HideRetainsDistantMemberWithConcealedCommander()
        {
            var store = new ManagedUnitStore();
            using var match = new Match(world:WorldLayout.FromScale(2),classicRules:true,unitStore:store,
                matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman}));
            var flags = BindingFlags.Instance|BindingFlags.NonPublic;
            var hero = store[0]; var caster = store[1]; var member = store[2];
            var center = new Position(0,0);
            hero.Position = hero.Destination = center;
            caster.ClassId = ClassicUnitClass.GDruid; caster.Health = ClassicUnitCatalog.Get(caster.ClassId).Health;
            caster.Position = caster.Destination = center;
            member.Position = member.Destination = center;
            store[0]=hero; store[1]=caster; store[2]=member;
            var roster = (HeroSquadRoster)typeof(Match).GetField("heroSquads",flags).GetValue(match);
            Assert.That(roster.Attach(hero.Id,member.Id,50),Is.True);
            GrantFixtureResearch(match,"Invisibility");
            Assert.That(match.QueueRitual(0,new[]{caster.Id},ClassicRitual.Invisibility,center),Is.True);
            typeof(Match).GetMethod("ApplyOrders",flags).Invoke(match,null);
            var resolve = typeof(Match).GetMethod("ResolveRituals",flags);
            var tick = typeof(Match).GetProperty("Tick").GetSetMethod(true);
            resolve.Invoke(match,null);
            Assert.That(store[0].RitualHidden,Is.True);
            Assert.That(store[2].RitualHidden,Is.True);
            member = store[2]; member.Position = member.Destination = new Position(51000,0); store[2]=member;
            tick.Invoke(match,new object[]{20}); resolve.Invoke(match,null);
            Assert.That(store[2].RitualHidden,Is.True);
            hero = store[0]; hero.Position = hero.Destination = new Position(51000,0); store[0]=hero;
            tick.Invoke(match,new object[]{40}); resolve.Invoke(match,null);
            Assert.That(store[0].RitualHidden,Is.False);
            Assert.That(store[2].RitualHidden,Is.False);
        }

        [Test]
        public void TemporarySightIsPrivateAndLeavesExploration()
        {
            var fog = new WorldFog(WorldLayout.Prototype, 0);
            using var units = new ManagedUnitStore();
            var point = new Position(0,0);
            fog.Refresh(units, Array.Empty<SettlementState>(), temporarySight: new[] { new ScoutSight { Owner = 0, Center = point } });
            Assert.That(fog.At(0,point), Is.EqualTo(FogState.Visible));
            Assert.That(fog.At(1,point), Is.EqualTo(FogState.Unexplored));
            fog.Refresh(units, Array.Empty<SettlementState>());
            Assert.That(fog.At(0,point), Is.EqualTo(FogState.Remembered));
        }

        /// <summary>Outpost automation uses the strict source threshold independently of village dispatch.</summary>
        [TestCase(true,100,false)]
        [TestCase(true,101,true)]
        [TestCase(true,249,true)]
        [TestCase(false,249,false)]
        [TestCase(false,250,true)]
        public void AutomaticTributeThresholdsAreSeparate(bool outpost,int stock,bool expected)
        {
            Assert.That(Match.CanDispatchAutomaticStock(outpost,stock),Is.EqualTo(expected));
        }

        /// <summary>A second outpost refresh can launch another carrier before the first arrives.</summary>
        [Test]
        public void OutpostDispatchDoesNotWaitForPreviousCarrier()
        {
            using var match=new Match(classicRules:true,matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman}));
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var sites=(List<SettlementState>)typeof(Match).GetField("settlements",flags).GetValue(match);
            var stocks=(List<SettlementEconomy>)typeof(Match).GetField("localEconomies",flags).GetValue(match);
            int site=sites.FindIndex(value=>value.Kind==SettlementKind.Village), home=match.HomeSettlement(0);
            Assert.That(site,Is.GreaterThanOrEqualTo(0));
            var owned=sites[site]; owned.Kind=SettlementKind.GallicOutpost; owned.Owner=0; sites[site]=owned;
            stocks[site]=new SettlementEconomy {Gold=1101,Food=0,Population=50};
            var destination=stocks[home]; destination.Gold=0; stocks[home]=destination;
            Assert.That(match.QueueTribute(0,site,home),Is.True);
            typeof(Match).GetMethod("ApplyOrders",flags).Invoke(match,null);
            var tick=typeof(Match).GetProperty("Tick").GetSetMethod(true);
            var resolve=typeof(Match).GetMethod("ResolveTribute",flags);
            tick.Invoke(match,new object[]{ClassicOutposts.RefreshTicks}); resolve.Invoke(match,null);
            Assert.That(stocks[site].Gold,Is.EqualTo(101));
            tick.Invoke(match,new object[]{2*ClassicOutposts.RefreshTicks}); resolve.Invoke(match,null);
            Assert.That(stocks[site].Gold,Is.Zero);
            int carriers=0,cargo=0;
            for (int i=0;i<match.UnitCount;i++)
            {
                var unit=match.UnitAt(i);
                if (unit.Faction!=0 || unit.ClassId!=ClassicUnitClass.Wagon || unit.TransportAction!=TransportAction.UnloadGold) continue;
                carriers++; cargo+=unit.CargoGold;
            }
            Assert.That(carriers,Is.EqualTo(2));
            Assert.That(cargo,Is.EqualTo(1101));
        }

        /// <summary>Visiting a ruin must never detach a living army; the preview and awarded item agree.</summary>
        [Test]
        public void RuinVisitPreservesArmyAndPreviewReward()
        {
            var store=new ManagedUnitStore();
            using var match=new Match(classicRules:true,unitStore:store,
                matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman},disableRuins:true));
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var hero=store[0]; var member=store[1];
            Assert.That(hero.ClassId,Is.EqualTo(ClassicUnitClass.Hero));
            hero.Experience=ClassicProgression.Threshold(4); store[0]=hero;
            var ruins=(List<RuinState>)typeof(Match).GetField("ruins",flags).GetValue(match);
            ruins.Add(new RuinState {Position=hero.Position,MinimumLevel=4,Occupant=-1});
            var roster=(HeroSquadRoster)typeof(Match).GetField("heroSquads",flags).GetValue(match);
            Assert.That(roster.Attach(hero.Id,member.Id,50),Is.True);
            Assert.That(match.TryGetRuinReward(0,0,out ClassicItem preview),Is.True);
            Assert.That(match.QueueRuinVisit(0,hero.Id,0),Is.True);
            typeof(Match).GetMethod("ApplyOrders",flags).Invoke(match,null);
            var resolve=typeof(Match).GetMethod("ResolveRuinVisits",flags);
            resolve.Invoke(match,null);
            Assert.That(store[0].HolderSite,Is.EqualTo(-1));
            Assert.That(match.HeroCommander(0,member.Id),Is.EqualTo(hero.Id));
            Assert.That(store[1].Position,Is.EqualTo(store[1].Destination));
            typeof(Match).GetProperty("Tick").GetSetMethod(true).Invoke(match,new object[]{Match.RuinVisitTicks});
            resolve.Invoke(match,null);
            Assert.That(store[0].HolderSite,Is.Zero);
            Assert.That(match.HeroMemberCount(0,hero.Id),Is.EqualTo(1));
            Assert.That(match.InventoryAt(0,hero.Id,0).Kind,Is.EqualTo(preview));
            Assert.That(match.TryGetRuinReward(0,0,out _),Is.False);
        }

        /// <summary>Village routes target owned strongholds and send food without spending gold.</summary>
        [TestCase(250,250)]
        [TestCase(1200,1000)]
        public void VillageTributeDispatchesFoodOnly(int food,int load)
        {
            using var match=new Match(classicRules:true,matchOptions:new ClassicMatchOptions(new[]{Civilization.Gaul,Civilization.Roman}));
            const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            var sites=(List<SettlementState>)typeof(Match).GetField("settlements",flags).GetValue(match);
            var stocks=(List<SettlementEconomy>)typeof(Match).GetField("localEconomies",flags).GetValue(match);
            int village=sites.FindIndex(site=>site.Kind==SettlementKind.Village);
            Assert.That(village,Is.GreaterThanOrEqualTo(0));
            var owned=sites[village]; owned.Owner=0; sites[village]=owned;
            int home=match.HomeSettlement(0);
            stocks[village]=new SettlementEconomy {Gold=1200,Food=food,Population=50};
            Assert.That(match.FindAiVillageSupplyTarget(0,village),Is.EqualTo(home));
            Assert.That(match.FindAiVillageSupplyTarget(1,village),Is.EqualTo(-1));
            Assert.That(match.QueueTribute(0,village,home),Is.True);
            match.Step();
            typeof(Match).GetProperty("Tick").GetSetMethod(true).Invoke(match,new object[]{Match.TributeInterval});
            typeof(Match).GetMethod("ResolveTribute",flags).Invoke(match,null);
            Assert.That(stocks[village].Gold,Is.EqualTo(1200));
            Assert.That(stocks[village].Food,Is.EqualTo(food-load));
            int carriers=0;
            for (int i=0;i<match.UnitCount;i++)
            {
                var unit=match.UnitAt(i);
                if (unit.ClassId!=ClassicUnitClass.Wagon || unit.Faction!=0 || unit.TransportAction!=TransportAction.UnloadFood) continue;
                Assert.That(unit.CargoFood,Is.EqualTo(load));
                Assert.That(unit.TransportSite,Is.EqualTo(home));
                carriers++;
            }
            Assert.That(carriers,Is.EqualTo(1));
            typeof(Match).GetMethod("ResolveTribute",flags).Invoke(match,null);
            Assert.That(stocks[village].Food,Is.EqualTo(food-load));
            Assert.That(match.QueueTribute(0,village,-1),Is.True);
            match.Step();
            Assert.That(match.TributeTarget(village),Is.EqualTo(-1));
        }
    }
}
