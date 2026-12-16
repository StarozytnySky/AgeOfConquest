using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        /// <summary>Select an available idle producer, preferring greater local gold and stable site order.</summary>
        internal int FindAiRecruitmentSite(int faction, ClassicUnitClass wanted)
        {
            int best = -1;
            for (int site = 0; site < settlements.Count; site++)
            {
                if (!OwnsGarrison(faction, site) || GetRecruitmentStatus(faction, site, wanted) != RecruitmentStatus.Available) continue;
                if (wanted != ClassicUnitClass.Wagon && RecruitmentPending(faction, site, ClassicRecruitment.Spec(wanted).Service) != 0) continue;
                if (best < 0 || localEconomies[site].Gold > localEconomies[best].Gold) best = site;
            }
            return best;
        }

        /// <summary>Choose a reachable owned stronghold for a village supply route, without reading enemy stock.</summary>
        internal int FindAiVillageSupplyTarget(int faction, int source)
        {
            if (!OwnsTransportSite(faction, source) || settlements[source].Kind != SettlementKind.Village ||
                !TryCargoMulePlacement(source, out Position origin)) return -1;
            int best = -1;
            long distance = long.MaxValue;
            for (int site = 0; site < settlements.Count; site++)
            {
                if (!OwnsGarrison(faction, site) || !TryLandCargoPoint(site, out Position endpoint, origin)) continue;
                if (!HasLandCargoRoute(faction, origin, endpoint)) continue;
                long candidate = origin.DistanceSquared(endpoint);
                if (candidate < distance) { distance = candidate; best = site; }
            }
            return best;
        }

        /// <summary>Run local economic orders at the source profile's economy cadence.
        /// BestToSupply and early village draining are not recovered; use reachable nearest strongholds and full villages only.</summary>
        private void PlanAiSettlementEconomy(int faction)
        {
            var difficulty = aiDifficulties[faction];
            for (int site = 0; site < settlements.Count; site++)
            {
                if (settlements[site].Owner != faction) continue;
                var stock = localEconomies[site];
                if (settlements[site].Kind == SettlementKind.Village)
                {
                    int target = FindAiVillageSupplyTarget(faction, site);
                    if (TributeTarget(site) != target && !QueueTribute(faction, site, target)) continue;
                    // ES_VILLAGE sends groups only while its building is idle and the destination is valid.
                    int limit = SettlementPopulationGrowthLimit(site);
                    if (target >= 0 && limit > 0 && stock.Population >= limit &&
                        localEconomies[target].Population < SettlementPopulationGrowthLimit(target) &&
                        RecruitmentPending(faction, site, SettlementService.Tavern) == 0)
                        QueueRecruit(faction, site, ClassicUnitClass.Peasant);
                    continue;
                }
                if (!OwnsGarrison(faction, site)) continue;
                int populationLimit = SettlementPopulationGrowthLimit(site);
                int donation = NationOf(faction) == Civilization.Gaul ? 400 : 800;
                // AI.INI disables donation on Easy and reserves 250 food on Normal/Hard.
                if (difficulty != ClassicAiDifficulty.Easy && stock.Population < populationLimit &&
                    stock.Food >= donation + 250 && QueueTownAction(faction, site, TownAction.IncreasePopulation)) continue;
                // The Hard profile declares BuyFood=3000. Use a deterministic low-food branch.
                if (difficulty == ClassicAiDifficulty.Hard && NationOf(faction) == Civilization.Roman &&
                    stock.Gold >= 3000 && stock.Food < 100 && stock.Food < SettlementStockCapacity(site, false))
                    QueueTownAction(faction, site, TownAction.BuyFood);
            }
        }

        /// <summary>Small deterministic extension to the existing five-second AI planner. All offensive targets must be visible.</summary>
        private void PlanExtendedOpponent(int faction, int home, List<int> army)
        {
            if (!InfrastructureEnabled || home < 0) return;
            var profile = ClassicAiProfile.For(aiDifficulties[faction]);
            for (int site = 0; site < settlements.Count; site++)
            {
                if (settlements[site].Owner != faction || !ClassicEconomy.IsOutpost(settlements[site].Kind)) continue;
                if (settlements[site].Kind == SettlementKind.GallicOutpost && !OutpostSellsFood(faction,site)) QueueOutpostSales(faction,site,true);
                if (TributeTarget(site) < 0) QueueTribute(faction,site,home);
            }
            int port = NearestOwnedPort(faction,home);
            int yard = ShipyardAt(port), battleShip = -1, healer = -1;
            foreach (int id in ShipIds)
            {
                if (!TryGetUnit(id,out UnitState ship) || !ship.OnField || ship.Faction != faction) continue;
                if (ship.ClassId == ClassicUnitClass.ShipL) { battleShip = id; break; }
            }
            if (port >= 0 && battleShip < 0)
            {
                if (CanBuildShip(faction,yard)) QueueBuildShip(faction,yard);
                else if (localEconomies[port].Gold < ShipGold && localEconomies[home].Gold >= 3500 && TributeTarget(home) != port)
                    QueueTribute(faction,home,port);
                if (localEconomies[port].Gold >= ShipGold && TributeTarget(home) == port) QueueTribute(faction,home,-1);
            }
            foreach (int activeShip in ShipIds)
            {
                if (!TryGetUnit(activeShip,out UnitState vessel) || !vessel.OnField || vessel.Faction != faction || vessel.ClassId != ClassicUnitClass.ShipL || unloading.ContainsKey(activeShip)) continue;
                bool rendezvous = false;
                foreach (var pending in boarding) if (pending.Value.Ship == activeShip) { rendezvous = true; break; }
                if (rendezvous) continue;
                int target = -1; long best = long.MaxValue;
                foreach (int enemyId in ShipIds)
                {
                    if (!TryGetUnit(enemyId,out UnitState enemy) || !CanSeeUnit(faction,enemy) || !IsHostile(faction,enemy.Faction) || WaterRegion(enemy.Position) != WaterRegion(vessel.Position)) continue;
                    long distance = vessel.Position.DistanceSquared(enemy.Position);
                    if (distance < best || distance == best && enemy.Id < target) { best = distance; target = enemy.Id; }
                }
                if (target >= 0 && vessel.TargetId != target) QueueShipAttack(faction,activeShip,target);
            }
            if (port >= 0) PlanNavalCargo(faction,port);
            ClassicUnitClass mage = NationOf(faction) == Civilization.Gaul ? ClassicUnitClass.GDruid : ClassicUnitClass.RPriest;
            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (unit.OnField && unit.Faction == faction && unit.ClassId == mage && !IsChannelingRitual(unit.Id) && !HasDelegatedTacticalOrder(unit.Id)) { healer = unit.Id; break; }
            }
            int desiredMages = army.Count * profile.DruidsPerHundred / 100;
            if (desiredMages > 0 && CountClassAndPending(faction,mage) < desiredMages && AiMayRecruitMilitary(faction,profile))
            {
                int producer = FindAiRecruitmentSite(faction,mage);
                if (producer >= 0 && localEconomies[producer].Gold >= 2500)
                    QueueRecruit(faction,producer,mage);
            }
            if (healer >= 0 && TryGetUnit(healer,out UnitState caster))
            {
                string ritualResearch = mage == ClassicUnitClass.GDruid ? "Ghoul Summoning" : "Cloud of Plague";
                string prerequisite = mage == ClassicUnitClass.GDruid ? "Ritual chamber" : "Altar of Jupiter";
                if (localEconomies[home].Gold >= 3500 && !HasPlayerResearch(faction,ritualResearch))
                    QueueResearch(faction,home,ClassicResearch.Find(HasResearch(faction,home,prerequisite) ? ritualResearch : prerequisite));
                int target = FindVisibleRitualThreat(faction,caster.Position);
                if (target >= 0 && TryGetUnit(target,out UnitState threat))
                {
                    var kind = mage == ClassicUnitClass.GDruid ? ClassicRitual.GhoulSummoning : ClassicRitual.CloudOfPlague;
                    // Plague affects both sides. Do not cast into friendly units other than the mage.
                    if (kind == ClassicRitual.GhoulSummoning || FriendlyNearRitual(faction,threat.Position,healer) == 0)
                        QueueRitual(faction,new[] { healer },kind,threat.Position);
                }
                else if (!IsHealing(faction,healer))
                {
                    for (int i = 0; i < units.Count; i++)
                    {
                        var patient = units[i];
                        if (patient.Faction == faction && CanHeal(caster,patient) && patient.Position.DistanceSquared(caster.Position) <= 10000L*10000)
                        { QueueHeal(faction,healer,patient.Id); break; }
                    }
                }
            }
            PlanSiegeConstruction(faction,army);
            PlanSiegeGateTargets(faction);
            // Reinforce a visible friendly catapult with a few nearby idle soldiers. Do not steal a hero or its active formation.
            foreach (var structure in structures)
            {
                if (!structure.Alive || structure.Kind != ClassicStructureKind.Catapult || structure.Owner != faction || CatapultCrewCount(structure.Id) >= CatapultCapacity) continue;
                int available = CatapultCapacity - CatapultCrewCount(structure.Id);
                foreach (var pending in catapultEntries) if (pending.Value == structure.Id) available--;
                if (available <= 0) continue;
                var crew = new List<int>(available);
                foreach (int id in army)
                {
                    if (!TryGetUnit(id,out UnitState unit) || unit.ClassId == ClassicUnitClass.Hero || heroSquads.Commander(id) >= 0 || unit.TargetId >= 0 || HasDelegatedTacticalOrder(id) || catapultEntries.ContainsKey(id) || captureOrders.ContainsKey(id) || unit.Position.DistanceSquared(structure.Position) > 4000L*4000) continue;
                    crew.Add(id); if (crew.Count == available) break;
                }
                if (crew.Count != 0) { QueueCatapultCrew(faction,crew,structure.Id); foreach (int id in crew) army.Remove(id); }
                break;
            }
        }
        /// <summary>Use the source squad monitor's self-health thresholds for a subset of healing items.</summary>
        private void PlanAiHealingItems(int faction,List<int> army)
        {
            foreach (int id in army)
            {
                if (!TryGetUnit(id,out UnitState hero) || hero.ClassId != ClassicUnitClass.Hero || !hero.OnField) continue;
                int maximum = GetUnitSpec(hero).Health;
                for (int slot = 0; slot < ClassicItems.Slots; slot++)
                {
                    var item = InventoryAt(faction,id,slot);
                    if (item.Empty) continue;
                    bool heal = (item.Kind == ClassicItem.HealingHerbs || item.Kind == ClassicItem.DruidAsh) && hero.Health < maximum/2 ||
                        item.Kind == ClassicItem.HealingWater && (hero.Health < maximum/2 || hero.Health <= maximum-1000);
                    if (heal && QueueItemUse(faction,id,slot)) break;
                }
            }
        }

        /// <summary>Respond to a visible threat with nearby complete groups before interrupting every expansion order.
        /// Native GAIKA uses combat evaluation; visible military headcount is a provisional proxy.</summary>
        private void PlanAiDefenseResponders(int faction,int threat,int previous,List<int> army)
        {
            if (!TryGetUnit(threat,out UnitState enemy)) return;
            int radius = ClassicUnitCatalog.ReferenceDistance(900,NativePlan != null);
            int hostile = 0;
            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (unit.OnField && IsHostile(faction,unit.Faction) && ClassicCombat.CanAttack(unit.ClassId) &&
                    !IsWaterUnit(unit.ClassId) && unit.Position.DistanceSquared(enemy.Position) <= (long)radius*radius &&
                    CanSeeUnit(faction,unit)) hostile++;
            }
            // Source GetArmyNeed uses 1.5 times enemy evaluation in the first 15 minutes,
            // then 1.1. Our count is not equivalent to the recovered native evaluation.
            int desired = System.Math.Max(1,Tick < 900*TicksPerSecond ? (hostile*3+1)/2 : (hostile*11+9)/10);
            var groups = new SortedDictionary<int,List<int>>();
            var available = new HashSet<int>(army);
            foreach (int id in army)
            {
                int commander = heroSquads.Commander(id);
                // The bounded army list can omit a delegated or distant commander.
                if (commander >= 0 && !available.Contains(commander)) continue;
                int leader = commander >= 0 ? commander : id;
                if (!groups.TryGetValue(leader,out var group))
                    groups.Add(leader,group = new List<int>());
                group.Add(id);
            }
            var leaders = new List<int>(groups.Keys);
            leaders.Sort((a,b) =>
            {
                bool defendingA = previous == threat && units[unitSlots[a]].TargetId == threat;
                bool defendingB = previous == threat && units[unitSlots[b]].TargetId == threat;
                if (defendingA != defendingB) return defendingA ? -1 : 1;
                long da = units[unitSlots[a]].Position.DistanceSquared(enemy.Position);
                long db = units[unitSlots[b]].Position.DistanceSquared(enemy.Position);
                int order = da.CompareTo(db); return order != 0 ? order : a.CompareTo(b);
            });
            foreach (int leader in leaders)
            {
                var group = groups[leader];
                var squad = heroSquads.Find(leader);
                if (squad != null)
                {
                    bool complete = true;
                    foreach (int member in squad.Members)
                        if (!available.Contains(member)) { complete = false; break; }
                    if (!complete) continue;
                }
                if (NativePlan != null && navigation != null &&
                    !HasLandCargoRoute(faction,units[unitSlots[leader]].Position,enemy.Position)) continue;
                bool already = previous == threat;
                foreach (int id in group)
                    if (units[unitSlots[id]].TargetId != threat || GetTacticalMode(faction,id) == TacticalOrderMode.None ||
                        CaptureTarget(faction,id) >= 0) { already = false; break; }
                int hero = units[unitSlots[leader]].ClassId == ClassicUnitClass.Hero ? leader : -1;
                if (!already && !QueueTacticalAttack(faction,group,threat,hero:hero)) continue;
                desired -= group.Count;
                if (desired <= 0) break;
            }
        }

        /// <summary>Preserve independently commanded hero squads and assign distinct known capture sites where possible.</summary>
        private void PlanSecondaryAiArmies(int faction,int primaryHero,int primarySite,List<int> army)
        {
            var leaders = new List<int>();
            foreach (int id in army) if (id != primaryHero && TryGetUnit(id,out UnitState unit) && unit.ClassId == ClassicUnitClass.Hero) leaders.Add(id);
            leaders.Sort();
            var reserved = new HashSet<int> { primarySite };
            int attention = ClassicAiProfile.For(aiDifficulties[faction]).MaxAttentionPoints;
            foreach (int leader in leaders)
            {
                if (!TryGetUnit(leader,out UnitState hero)) continue;
                var squad = heroSquads.Find(leader);
                if (squad == null || reserved.Count >= attention) continue;
                var group = new List<int> { leader };
                bool complete = true;
                foreach (int member in squad.Members)
                {
                    // A unit may be absent from the bounded planner because it has another assignment.
                    if (!army.Contains(member)) { complete = false; continue; }
                    group.Add(member);
                }
                // Do not hand a partial squad to the primary capture order.
                if (!complete)
                {
                    foreach (int id in group) army.Remove(id);
                    continue;
                }
                if (group.Count < 2) continue;
                int goal = AiCurrentCaptureGoal(faction,leader);
                if (!AiExpansionGoalAvailable(faction,hero.Position,goal,reserved))
                {
                    goal = -1; long best = long.MaxValue;
                    for (int site = 0; site < settlements.Count; site++)
                    {
                        if (!AiExpansionGoalAvailable(faction,hero.Position,site,reserved) ||
                            !TryGetKnownSettlement(faction,site,out SettlementState known,out _)) continue;
                        long score = hero.Position.DistanceSquared(known.Position);
                        if (known.Owner >= 0) score += 16000L*16000;
                        if (score < best) { best = score; goal = site; }
                    }
                }
                if (goal < 0) continue;
                bool already = true;
                foreach (int id in group) if (CaptureTarget(faction,id) != goal && (!structureAttacks.TryGetValue(id,out var attack) || !attack.CaptureAfter || structures[attack.Target].Site != goal)) { already = false; break; }
                if (!already && !QueueCapture(faction,group,goal)) continue;
                reserved.Add(goal);
                foreach (int id in group) army.Remove(id);
            }
        }

        /// <summary>Read a squad leader's existing capture or capture-after-siege assignment.</summary>
        private int AiCurrentCaptureGoal(int faction,int leader)
        {
            int site = CaptureTarget(faction,leader);
            if (site >= 0) return site;
            return structureAttacks.TryGetValue(leader,out var attack) && attack.CaptureAfter &&
                (uint)attack.Target < (uint)structures.Count ? structures[attack.Target].Site : -1;
        }

        /// <summary>Keep only known, unreserved and physically reachable expansion assignments.</summary>
        private bool AiExpansionGoalAvailable(int faction,Position origin,int site,HashSet<int> reserved) =>
            (uint)site < (uint)settlements.Count && !reserved.Contains(site) &&
            TryKnownCapturable(faction,site) && (NativePlan == null || TryCaptureApproach(origin,site,out _));

        /// <summary>Deliver food or gold using existing scenario cargo boats; route selection is conservative and provisional.</summary>
        private void PlanNavalCargo(int faction,int home)
        {
            if (!NavalEnabled || home < 0 || !OwnsStructure(faction,ShipyardAt(home))) return;
            bool hasCarrier = false;
            foreach (int id in ShipIds)
            {
                if (!TryGetUnit(id,out UnitState boat) || !boat.OnField || boat.Faction != faction || boat.ClassId != ClassicUnitClass.ShipS || !CanTransportAt(boat,home)) continue;
                hasCarrier = true;
                if (boat.TransportAction != TransportAction.None) continue;
                if (boat.CargoFood > 0 || boat.CargoGold > 0)
                { QueueTransport(faction,id,home,TransportAction.UnloadCargo); continue; }
                bool needsFood = localEconomies[home].Food < 300;
                int source = -1; int best = needsFood ? 600 : 3000;
                for (int site = 0; site < settlements.Count; site++)
                {
                    if (site == home || !CanTransportAt(boat,site)) continue;
                    int amount = needsFood ? localEconomies[site].Food : localEconomies[site].Gold;
                    if (amount > best) { best = amount; source = site; }
                }
                if (source >= 0 && (needsFood || localEconomies[home].Gold < 1000))
                    QueueTransport(faction,id,source,needsFood ? TransportAction.LoadFood : TransportAction.LoadGold);
            }
            // Boats inherit the original wagon unload lifecycle. Recreate a loaded boat at a compatible owned port when needed.
            if (hasCarrier) return;
            bool food = localEconomies[home].Food < 300;
            if (!food && localEconomies[home].Gold >= 1000) return;
            int homeYard = ShipyardAt(home);
            if (!shipyardDocks.TryGetValue(homeYard,out var destination)) return;
            int sourceYard = -1, largest = food ? 600 : 3000;
            foreach (var port in independentPorts)
            {
                if (port.Key == home) continue;
                int yard = ShipyardAt(port.Key);
                if (!CanCreateCargoBoat(faction,yard,!food,LargeCargoLoad) || WaterRegion(port.Value.Water) != WaterRegion(destination.Water)) continue;
                int stock = food ? localEconomies[port.Key].Food : localEconomies[port.Key].Gold;
                if (stock <= largest) continue;
                largest = stock; sourceYard = yard;
            }
            if (sourceYard >= 0) QueueCreateCargoBoat(faction,sourceYard,!food,LargeCargoLoad);
        }

        /// <summary>Favor visible intact closed gates for crewed AI catapults; native squad siege/entry state machine remains open.</summary>
        private void PlanSiegeGateTargets(int faction)
        {
            foreach (var engine in structures)
            {
                if (engine.Kind != ClassicStructureKind.Catapult || engine.Owner != faction || !engine.Alive || !engine.Built || CatapultCrewCount(engine.Id) == 0) continue;
                if (catapultTargets.TryGetValue(engine.Id,out int existing) && ShouldAvoidAutonomousOutpostAttack(existing))
                { QueueCatapultStop(faction,engine.Id); continue; }
                int target = -1; long best = long.MaxValue;
                foreach (var gate in structures)
                {
                    if (gate.Kind != ClassicStructureKind.Gate || gate.GateOpen || !CanAttackStructure(faction,gate.Id) || !CatapultInRange(engine,gate.Position)) continue;
                    long distance = engine.Position.DistanceSquared(gate.Position);
                    if (distance < best) { best = distance; target = gate.Id; }
                }
                if (target >= 0 && (!catapultTargets.TryGetValue(engine.Id,out int previous) || previous != target)) QueueCatapultAttack(faction,engine.Id,target);
                else if (target < 0 && stoppedCatapults.Contains(engine.Id))
                {
                    // Restart a stopped AI engine through the normal order queue, not a direct state mutation.
                    foreach (var building in structures)
                    {
                        if (!CanAttackStructure(faction,building.Id) || ShouldAvoidAutonomousOutpostAttack(building.Id) || !CatapultInRange(engine,building.Position)) continue;
                        long distance = engine.Position.DistanceSquared(building.Position);
                        if (distance < best) { best = distance; target = building.Id; }
                    }
                    if (target >= 0) QueueCatapultAttack(faction,engine.Id,target);
                    else
                    {
                        int enemy = FindStructureTarget(faction,engine.Position,ClassicUnitCatalog.ReferenceDistance(301,NativePlan!=null),ClassicUnitCatalog.ReferenceDistance(800,NativePlan!=null));
                        if (enemy >= 0) QueueCatapultUnit(faction,engine.Id,enemy);
                    }
                }
            }
        }

        /// <summary>Build one siege engine from independent soldiers at a reachable firing position near a known target.</summary>
        private void PlanSiegeConstruction(int faction,List<int> army)
        {
            if (!StructuresEnabled || army.Count < 8) return;
            foreach (var building in structures)
                if (building.Alive && building.Kind == ClassicStructureKind.Catapult && building.Owner == faction) return;
            var crew = new List<int>(CatapultCapacity);
            foreach (int id in army)
                if (TryGetUnit(id,out UnitState soldier) && soldier.ClassId != ClassicUnitClass.Hero && heroSquads.Commander(id) < 0 && CanBuildCatapult(faction,id) && !HasDelegatedTacticalOrder(id) && !captureOrders.ContainsKey(id) && !structureAttacks.ContainsKey(id))
                { crew.Add(id); if (crew.Count == CatapultCapacity) break; }
            if (crew.Count < 4) return;
            Position start = units[unitSlots[crew[0]]].Position;
            int target = -1; long best = 40000L*40000;
            foreach (var building in structures)
            {
                if (!CanAttackStructure(faction,building.Id) || building.Kind == ClassicStructureKind.SettlementCenter && building.Site>=0 && ClassicEconomy.IsOutpost(settlements[building.Site].Kind)) continue;
                long distance = building.Position.DistanceSquared(start);
                if (distance >= 40000L*40000) continue;
                bool gate = building.Kind == ClassicStructureKind.Gate && !building.GateOpen;
                bool chosenGate = target >= 0 && structures[target].Kind == ClassicStructureKind.Gate && !structures[target].GateOpen;
                if (target < 0 || gate && !chosenGate || gate == chosenGate && distance < best) { best = distance; target = building.Id; }
            }
            if (target < 0) return;
            Position center = structures[target].Position;
            int radius = 500*ReferenceScale;
            Position location = default; bool found = false; best = long.MaxValue;
            for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++)
            {
                if (x == 0 && z == 0) continue;
                Position point = new Position(center.X+x*radius,center.Z+z*radius);
                if (!World.Contains(point) || navigation != null && (!navigation.IsWalkable(point) || !navigation.HasDirectRoute(start,point,32))) continue;
                bool occupied = false;
                foreach (var building in structures) if (building.Alive && building.Position.DistanceSquared(point) < 2000L*2000) { occupied = true; break; }
                if (occupied) continue;
                long distance = point.DistanceSquared(start); if (distance >= best) continue;
                location = point; best = distance; found = true;
            }
            if (found && QueueBuildCatapult(faction,crew,location)) foreach (int id in crew) army.Remove(id);
        }
        /// <summary>Use the current dense store, not a spatial index that may predate retirement.</summary>
        private int FindVisibleRitualThreat(int faction, Position center)
        {
            int target = -1; long best = 10000L * 10000;
            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (!CanSeeUnit(faction,unit) || !IsHostile(faction,unit.Faction) || IsWaterUnit(unit.ClassId)) continue;
                long distance = unit.Position.DistanceSquared(center);
                if (distance < best || distance == best && (target < 0 || unit.Id < target)) { target = unit.Id; best = distance; }
            }
            return target;
        }
        private int FriendlyNearRitual(int faction, Position center, int caster)
        {
            int count = 0;
            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (unit.OnField && unit.Id != caster && !IsHostile(faction,unit.Faction) && unit.Position.DistanceSquared(center) <= (long)MistRadius*MistRadius) count++;
            }
            return count;
        }
    }
}
