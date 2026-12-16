using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public enum DiplomaticRelation { Enemy, Neutral, Ally }

    public sealed partial class Match
    {
        public const int MaximumLoyalty = 100;
        public const int LoyaltyInterval = 2 * TicksPerSecond;
        public const int LoyaltyChangeCap = 10;
        private DiplomaticRelation[,] relations;
        private readonly struct CaptureIntent
        {
            public readonly int Site;
            public readonly Position Approach;
            public CaptureIntent(int site, Position approach) { Site=site; Approach=approach; }
        }
        private readonly SortedDictionary<int, CaptureIntent> captureOrders = new SortedDictionary<int, CaptureIntent>();

        /// <summary>Source UNIT_CAPTURE requests a 250-unit approach; generated matches retain their existing radius.</summary>
        private int ClassicCaptureRadius => NativePlan == null ? CaptureRadius : ClassicUnitCatalog.ReferenceDistance(250,true);

        /// <summary>Outpost centers can be inside broad authored footprints. Allow a bounded
        /// perimeter approach without relaxing the ordinary source capture radius.</summary>
        private int CaptureRadiusAt(int site) => NativePlan != null &&
            ClassicEconomy.IsOutpost(settlements[site].Kind) ? Math.Max(ClassicCaptureRadius, 8000) : ClassicCaptureRadius;

        /// <summary>Neutral economic buildings can be claimed from their walkable surroundings,
        /// not only from the potentially blocked center of the original sprite.</summary>
        internal static int NeutralEconomicCaptureRadius(int ordinaryRadius,bool authored) =>
            authored ? Math.Max(ordinaryRadius,8000) : ordinaryRadius;

        private static bool IsNeutralEconomicSite(SettlementState site) =>
            site.Owner<0 && (site.Kind==SettlementKind.Village || ClassicEconomy.IsOutpost(site.Kind));

        /// <summary>Choose a free authored approach without removing any source collision bits.</summary>
        private bool TryCaptureApproach(Position origin, int site, out Position approach, bool useOutpostPerimeter = true)
        {
            Position center=settlements[site].Position;
            approach=center;
            if (NativePlan==null || navigation==null) return true;
            int radius=ClassicCaptureRadius;
            if (origin.DistanceSquared(center)<=(long)radius*radius && navigation.IsWalkable(origin))
            { approach=origin; return true; }
            if (navigation.IsWalkable(center) && navigation.AreStaticallyConnected(origin,center)) return true;
            if (TryNativePlacement(center,origin,radius,out approach,origin)) return true;
            // Keep the fallback local to the footprint and require arrival at its actual free cell.
            return useOutpostPerimeter && CaptureRadiusAt(site)>radius &&
                TryNativePlacement(center,center,CaptureRadiusAt(site),out approach,origin);
        }
        private readonly List<int> expiredCaptureOrders = new List<int>();
        private readonly List<int> weakenCaptureOrders = new List<int>();
        private readonly List<int> rerouteCaptureOrders = new List<int>();
        private int[] capturePresence; // One count per player per settlement, not just faction bits.

        /// <summary>Read the symmetric relation between two participating players.</summary>
        public DiplomaticRelation Relation(int first, int second) => ValidPlayer(first) && ValidPlayer(second) ? relations[first, second] : DiplomaticRelation.Neutral;
        public bool IsHostile(int first, int second) => first != second && ValidPlayer(first) && ValidPlayer(second) && (!ClassicRules || relations[first, second] == DiplomaticRelation.Enemy);

        /// <summary>Queue a direct bilateral relation change for trusted scenario and legacy callers. Player proposals use QueueDiplomaticOffer.</summary>
        public bool QueueDiplomacy(int faction, int other, DiplomaticRelation next)
        {
            if (!ClassicRules || benchmark || Result != MatchResult.Running || (uint)faction >= PlayerCount || (uint)other >= PlayerCount || faction == other || IsEliminated(faction) || IsEliminated(other) || (uint)next > (uint)DiplomaticRelation.Ally) return false;
            orders.Add(new Order { Kind = OrderKind.Diplomacy, Faction = faction, TargetId = other, SettlementId = (int)next }); return true;
        }
        private void ApplyDiplomacy(Order order)
        {
            if (!ValidPlayer(order.Faction) || !ValidPlayer(order.TargetId) || IsEliminated(order.Faction) || IsEliminated(order.TargetId)) return;
            var next = (DiplomaticRelation)order.SettlementId;
            diplomaticOffers[order.Faction,order.TargetId] = diplomaticOffers[order.TargetId,order.Faction] = next;
            ApplyDiplomaticRelation(order.Faction,order.TargetId,next);
        }

        /// <summary>Apply a resolved bilateral relation and cancel invalid hostile orders.</summary>
        private void ApplyDiplomaticRelation(int first, int second, DiplomaticRelation next)
        {
            relations[first,second] = relations[second,first] = next;
            if (next == DiplomaticRelation.Enemy) return;
            // Cancel hostile capture intents on a new ceasefire; allied and neutral players are not valid capture targets.
            expiredCaptureOrders.Clear();
            foreach (var pair in captureOrders) if (TryGetUnit(pair.Key, out UnitState captor) && settlements[pair.Value.Site].Owner >= 0 && !IsHostile(captor.Faction, settlements[pair.Value.Site].Owner)) expiredCaptureOrders.Add(pair.Key);
            foreach (int id in expiredCaptureOrders)
            {
                if (TryGetUnit(id, out UnitState captor)) ApplyMoveTo(id, captor.Position, 0);
                captureOrders.Remove(id);
            }
            // Cease fire immediately, including committed strikes. Ordinary ground orders continue.
            for (int i = 0; i < units.Count; i++)
            {
                UnitState u = units[i];
                if (u.TargetId >= 0 && TryGetUnit(u.TargetId, out UnitState target) && !IsHostile(u.Faction, target.Faction))
                { u.TargetId = -1; u.Destination = u.Position; EndTacticalPursuit(ref u); }
                if (u.PendingAttackTarget >= 0 && TryGetUnit(u.PendingAttackTarget, out UnitState pending) && !IsHostile(u.Faction, pending.Faction))
                { u.PendingAttackTarget = -1; u.AttackWindup = 0; }
                units[i] = u;
            }
        }
        private bool CanCapture(int faction, int siteId) => ValidPlayer(faction) && !IsEliminated(faction) && (uint)siteId < (uint)settlements.Count &&
            (settlements[siteId].Owner < 0 || IsHostile(faction, settlements[siteId].Owner));
        public bool OutpostNeedsWeakening(int site)
        {
            int center = SettlementCenterAt(site);
            return center >= 0 && settlements[site].Owner >= 0 && ClassicEconomy.IsOutpost(settlements[site].Kind) && structures[center].Health * 2 > structures[center].MaximumHealth;
        }
        public int CaptureTarget(int faction, int unit) => OwnsLivingUnit(faction, unit) && captureOrders.TryGetValue(unit, out var intent) ? intent.Site : -1;

        /// <summary>Read the visible active capture target for the source taunt animation.</summary>
        public bool TryGetCaptureVisualAction(int observer,int id,out Position target)
        {
            target = default;
            if (!TryGetUnit(id,out UnitState unit) || unit.ClassId != ClassicUnitClass.GVikingLord || !CanSeeUnit(observer,unit) ||
                !captureOrders.TryGetValue(id,out var intent) || (uint)intent.Site >= (uint)settlements.Count ||
                settlements[intent.Site].CaptureFaction != unit.Faction ||
                !TryGetKnownSettlement(observer,intent.Site,out var known,out bool current) || !current ||
                unit.Position.DistanceSquared(known.Position) > (long)CaptureRadiusAt(intent.Site)*CaptureRadiusAt(intent.Site)) return false;
            target = known.Position; return true;
        }

        /// <summary>Hostile settlements require a capture order; unclaimed villages and outposts also admit uncontested field troops.</summary>
        public bool QueueCapture(int faction, IReadOnlyList<int> ids, int siteId)
        {
            if (!ClassicRules || benchmark || Result != MatchResult.Running || ids == null || !TryKnownCapturable(faction, siteId)) return false;
            var valid = new SortedSet<int>();
            foreach (int id in ids) if (OwnsLivingUnit(faction, id) && !IsWaterUnit(units[unitSlots[id]].ClassId) && !IsWildlife(units[unitSlots[id]].ClassId) && ClassicCombat.CanAttack(units[unitSlots[id]].ClassId))
            {
                valid.Add(id);
                var squad = heroSquads.Find(id);
                if (squad != null) foreach (int member in squad.Members) if (OwnsLivingUnit(faction, member) && ClassicCombat.CanAttack(units[unitSlots[member]].ClassId)) valid.Add(member);
            }
            if (valid.Count == 0) return false;
            if (NativePlan!=null)
            {
                bool reachable=false;
                var checkedCells=new HashSet<Position>();
                foreach (int id in valid)
                {
                    var origin=units[unitSlots[id]].Position;
                    var center=settlements[siteId].Position;
                    int radius=ClassicCaptureRadius;
                    if (origin.DistanceSquared(center)<=(long)radius*radius && navigation.IsWalkable(origin))
                    { reachable=true; break; }
                    var cell=new Position(World.XCell(origin.X,navigation.CellSizeMillimeters),World.ZCell(origin.Z,navigation.CellSizeMillimeters));
                    if (!checkedCells.Add(cell)) continue;
                    if (TryCaptureApproach(origin,siteId,out _)) { reachable=true; break; }
                }
                if (!reachable) return false;
            }
            int[] roster = new int[valid.Count]; valid.CopyTo(roster);
            orders.Add(new Order { Kind = OrderKind.Capture, Faction = faction, SettlementId = siteId, Members = roster }); return true;
        }
        private bool TryKnownCapturable(int faction, int siteId) => (uint)faction < PlayerCount && (uint)siteId < (uint)settlements.Count &&
            TryGetKnownSettlement(faction, siteId, out SettlementState site, out _) && (site.Owner < 0 || IsHostile(faction, site.Owner));
        private void ApplyCaptureOrder(Order order)
        {
            if (!TryKnownCapturable(order.Faction, order.SettlementId)) return;
            if (OutpostNeedsWeakening(order.SettlementId) && CanSeeStructure(order.Faction,SettlementCenterAt(order.SettlementId)))
            { ApplyStructureOrder(new Order { Kind = OrderKind.StructureAttack, Faction = order.Faction, TargetId = SettlementCenterAt(order.SettlementId), Members = order.Members, Append = true }); return; }
            Position center = settlements[order.SettlementId].Position;
            var approaches = NativePlan != null ? new Dictionary<Position,Position?>() : null;
            foreach (int id in order.Members)
            {
                if (!OwnsLivingUnit(order.Faction, id) || IsWaterUnit(units[unitSlots[id]].ClassId) || IsWildlife(units[unitSlots[id]].ClassId) || !ClassicCombat.CanAttack(units[unitSlots[id]].ClassId)) continue;
                var origin=units[unitSlots[id]].Position;
                Position approach=center;
                if (approaches!=null)
                {
                    int radius=ClassicCaptureRadius;
                    if (origin.DistanceSquared(center)<=(long)radius*radius && navigation.IsWalkable(origin))
                        approach=origin;
                    else
                    {
                        // Bounded per-order reuse for tightly grouped units; never alter the source mask.
                        int x=World.XCell(origin.X,navigation.CellSizeMillimeters);
                        int z=World.ZCell(origin.Z,navigation.CellSizeMillimeters);
                        var key=new Position(x,z);
                        if (!approaches.TryGetValue(key,out var candidate))
                        {
                            candidate=TryCaptureApproach(origin,order.SettlementId,out var point) ? point : (Position?)null;
                            approaches.Add(key,candidate);
                        }
                        if (!candidate.HasValue) continue;
                        approach=candidate.Value;
                    }
                }
                CancelTactical(id); SuspendHeroFollow(id); ApplyMoveTo(id, approach, 0);
                captureOrders[id] = new CaptureIntent(order.SettlementId,approach);
            }
        }
        private void ResolveClassicCapture()
        {
            if (capturePresence == null) capturePresence = new int[settlements.Count * PlayerCount];
            Array.Clear(capturePresence, 0, capturePresence.Length);
            expiredCaptureOrders.Clear(); weakenCaptureOrders.Clear(); rerouteCaptureOrders.Clear();
            foreach (var pair in captureOrders)
            {
                int targetSite=pair.Value.Site;
                int radius=CaptureRadiusAt(targetSite);
                if (!TryGetUnit(pair.Key, out UnitState u) || !u.OnField || !CanCapture(u.Faction, targetSite) || !u.Destination.Equals(pair.Value.Approach))
                { expiredCaptureOrders.Add(pair.Key); continue; }
                if (NativePlan!=null && !navigation.IsWalkable(pair.Value.Approach))
                {
                    if (Tick % LoyaltyInterval == 0) rerouteCaptureOrders.Add(pair.Key);
                    continue;
                }
                bool arrived = u.Position.DistanceSquared(settlements[targetSite].Position) <= (long)radius * radius;
                if (NativePlan != null && ClassicEconomy.IsOutpost(settlements[targetSite].Kind))
                    arrived &= HasReachedCargoDestination(u.Position,pair.Value.Approach,navigation,true);
                if (arrived)
                {
                    if (OutpostNeedsWeakening(targetSite))
                    {
                        // Convert an arrived capture intent after iteration, avoiding mutation of the sorted order map.
                        if (CanSeeStructure(u.Faction,SettlementCenterAt(targetSite))) weakenCaptureOrders.Add(pair.Key);
                        continue;
                    }
                    // Native UNIT_CAPTURE reveals an invisible soldier before its loyalty-reducing taunt.
                    if (u.RitualHidden)
                    {
                        if (hiddenOwners.TryGetValue(u.Id, out var hiding)) RevealRitualUnit(u.Id, hiding);
                        u.RitualHidden = false; units[unitSlots[u.Id]] = u;
                    }
                    capturePresence[targetSite * PlayerCount + u.Faction]++;
                }
            }
            foreach (int id in expiredCaptureOrders) captureOrders.Remove(id);
            foreach (int id in rerouteCaptureOrders)
                if (captureOrders.TryGetValue(id,out var intent) && TryGetUnit(id,out var reroutedCaptor) &&
                    TryCaptureApproach(reroutedCaptor.Position,intent.Site,out var approach))
                {
                    ApplyMoveTo(id,approach,0);
                    captureOrders[id]=new CaptureIntent(intent.Site,approach);
                }
            foreach (int id in weakenCaptureOrders)
                if (captureOrders.TryGetValue(id,out var targetIntent) && TryGetUnit(id,out UnitState captor))
                    ApplyStructureOrder(new Order { Kind = OrderKind.StructureAttack, Faction = captor.Faction, TargetId = SettlementCenterAt(targetIntent.Site), Members = new[] { id }, Append = true });
            for (int i = 0; i < settlements.Count; i++)
            {
                SettlementState site = settlements[i];
                bool neutralEconomic=IsNeutralEconomicSite(site);
                int radius = neutralEconomic ? NeutralEconomicCaptureRadius(CaptureRadiusAt(i),NativePlan!=null) : CaptureRadiusAt(i);
                int presence = useSpatialGrid ? grid.Presence(units, site.Position, radius, includePeasants:neutralEconomic) :
                    LocalCapturePresence(site.Position, radius,includePeasants:neutralEconomic);
                // Unclaimed economic settlements do not need a loyalty siege. Resolve only
                // unambiguous presence, with the same eligible field classes for either player or AI.
                if (neutralEconomic &&
                    presence != 0 && (presence & (presence - 1)) == 0 &&
                    (uprisingPresence == null || uprisingPresence[i] == 0))
                {
                    int claimant = 0;
                    while ((presence & (1 << claimant)) == 0) claimant++;
                    if (CanCapture(claimant,i) && ReleaseGarrison(i))
                    {
                        CancelInfrastructureWork(i); ResetOutpostPolicy(i);
                        site.Owner = claimant; site.Loyalty = MaximumLoyalty; site.CaptureFaction = -1; site.CaptureTicks = 0;
                        settlements[i] = site; Territories.UpdateControl(i,site.Owner,false);
                        continue;
                    }
                }
                int attacker = -1, attackers = 0;
                bool contested = false;
                for (int f = 0; f < PlayerCount; f++)
                {
                    int count = capturePresence[i * PlayerCount + f];
                    if (count == 0) continue;
                    if (attacker < 0) attacker = f;
                    else if (f != attacker) contested = true;
                    if (f == attacker) attackers += count;
                }
                if (attacker >= 0 && ((presence & HostileMask(attacker)) != 0 || site.Owner < 0 && (presence & ~(1 << attacker)) != 0)) contested = true;
                bool valid = attacker >= 0 && CanCapture(attacker, i) && !OutpostNeedsWeakening(i) && !contested && (presence & (1 << attacker)) != 0;
                int raiders = uprisingPresence == null ? 0 : uprisingPresence[i];
                bool uprising = raiders > 0 && ValidPlayer(site.Owner) && !OutpostNeedsWeakening(i) && presence == 0;
                if (raiders > 0 && attacker >= 0) { contested = true; valid = false; uprising = false; }
                site.CaptureFaction = valid ? attacker : -1;
                if (Tick % LoyaltyInterval == 0)
                {
                    site.Loyalty = valid || uprising
                        ? Math.Max(0,site.Loyalty-Math.Min(LoyaltyChangeCap,uprising ? raiders : attackers))
                        : Math.Min(MaximumLoyalty,site.Loyalty+LoyaltyChangeCap);
                    if ((valid || uprising) && site.Loyalty == 0 && ReleaseCapturedGarrison(i,uprising?-1:attacker))
                    { CancelInfrastructureWork(i); ResetOutpostPolicy(i); site.Owner = uprising ? -1 : attacker; site.Loyalty = MaximumLoyalty; site.CaptureFaction = -1; valid = uprising = false; }
                }
                site.CaptureTicks = valid || uprising ? (MaximumLoyalty - site.Loyalty) * LoyaltyInterval / LoyaltyChangeCap : 0;
                settlements[i] = site; Territories.UpdateControl(i, site.Owner, contested || valid || uprising || raiders > 0 && site.Owner >= 0);
            }
            if (VictoryRule == ClassicVictoryRule.HomeCapture) UpdateHomeVictory();
        }
        /// <summary>Preserve occupants already belonging to the incoming owner. The existing
        /// transactional exit preflight remains authoritative for all foreign occupants.</summary>
        private bool ReleaseCapturedGarrison(int site,int incoming)
        {
            if (!ClassicEconomy.IsOutpost(settlements[site].Kind) || incoming<0) return ReleaseGarrison(site);
            var departing=new HashSet<int>();
            foreach (int id in garrisons[site])
                if (TryGetUnit(id,out UnitState occupant) && occupant.Faction!=incoming) departing.Add(id);
            return departing.Count==0 || ReleaseGarrisonGroup(site,departing,null);
        }

        private int LocalCapturePresence(Position position, int radius,bool includePeasants=false)
        {
            int presence = 0;
            for (int i = 0; i < units.Count; i++)
            {
                UnitState u = units[i]; if (u.OnField && !IsWaterUnit(u.ClassId) && !IsWildlife(u.ClassId) && u.ClassId != ClassicUnitClass.Wagon && (includePeasants || u.ClassId != ClassicUnitClass.Peasant) && u.Position.DistanceSquared(position) <= (long)radius * radius) presence |= 1 << u.Faction;

            }
            return presence;
        }
        private void UpdateHomeVictory()
        {
            bool lost = settlements[0].Owner != 0, won = true;
            for (int f = 1; f < PlayerCount; f++) if (settlements[homeSites[f]].Owner == f) won = false;
            if (lost || won) Result = lost && won ? MatchResult.Draw : lost ? MatchResult.PlayerDefeat : MatchResult.PlayerVictory;
        }

        private int[] aiScouts, aiDefenseTargets;

        /// <summary>Apply the original count cap to living and queued military; native evaluation rating is not available.</summary>
        private bool AiMayRecruitMilitary(int faction,ClassicAiProfile profile)
        {
            if (profile.MaxMilitary < 0) return true;
            int count = 0;
            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (unit.Alive && unit.Faction == faction && ClassicCombat.CanAttack(unit.ClassId) && !IsWildlife(unit.ClassId)) count++;
            }
            if (InfrastructureEnabled)
                for (int site = 0; site < settlements.Count; site++) for (int service = 0; service < ClassicResearch.ServiceCount; service++)
                    if (recruitmentJobs[site,service] != null) foreach (var job in recruitmentJobs[site,service])
                        if (job.Owner == faction && ClassicCombat.CanAttack(job.Class)) count += job.Remaining;
            return count < profile.MaxMilitary;
        }

        /// <summary>Local economy-aware baseline opponent; no hidden target or stock information.</summary>
        private void PlanClassicOpponent(int faction)
        {
            var profile = ClassicAiProfile.For(aiDifficulties[faction]);
            ref int aiScout = ref aiScouts[faction];
            ref int aiDefenseTarget = ref aiDefenseTargets[faction];
            int home = -1;
            var ownedStrongholds = new List<int>();
            for (int i = 0; i < settlements.Count; i++)
                if (settlements[i].Owner == faction && IsTownHall(settlements[i].Kind))
                {
                    ownedStrongholds.Add(i);
                    if (home < 0 || settlements[home].Kind != SettlementKind.Fortress &&
                        settlements[i].Kind == SettlementKind.Fortress) home = i;
                }
            var army = new List<int>(64); var mules = new List<int>(4); int hero = -1;
            if (!TryGetUnit(aiScout, out UnitState scout) || !scout.Alive) aiScout = -1;
            int scoutCandidate = -1;
            for (int i = 0; i < units.Count; i++)
            {
                UnitState u = units[i]; if (!u.OnField || u.Faction != faction || IsWildlife(u.ClassId) || catapultEntries.ContainsKey(u.Id) || HasDelegatedTacticalOrder(u.Id) || heroSquads.Commander(u.Id) >= 0 && HasDelegatedTacticalOrder(heroSquads.Commander(u.Id))) continue;
                if (u.ClassId == ClassicUnitClass.Wagon) { if (mules.Count < 8) mules.Add(u.Id); continue; }
                if (!ClassicCombat.CanAttack(u.ClassId) || IsWaterUnit(u.ClassId) || u.Id == aiScout) continue;
                if (u.ClassId == ClassicUnitClass.Hero && hero < 0) hero = u.Id;
                if ((u.ClassId == ClassicUnitClass.RScout || u.ClassId == ClassicUnitClass.GHorseman) && heroSquads.Commander(u.Id) < 0 && scoutCandidate < 0) scoutCandidate = u.Id;
                // The normal AI army is small. Never feed an entire 50k stress world into one formation allocator.
                if (army.Count < 128) army.Add(u.Id);
            }
            if (hero >= 0 && !army.Contains(hero)) { if (army.Count == 128) army.RemoveAt(army.Count - 1); army.Add(hero); }
            int foodSite = -1;
            for (int i = 0; i < settlements.Count; i++)
                if (settlements[i].Owner == faction && settlements[i].Kind == SettlementKind.Village && localEconomies[i].Food >= 40 &&
                    (foodSite < 0 || localEconomies[i].Food > localEconomies[foodSite].Food)) foodSite = i;
            bool needsFood = home >= 0 && localEconomies[home].Food < 100 && foodSite >= 0;
            if (InfrastructureEnabled)
                for (int site = 0; site < settlements.Count; site++)
                    if (OwnsGarrison(faction, site) && GarrisonCount(faction, site) > 0) QueueGarrisonExit(faction, site);
            if (home >= 0 && AiMayRecruitMilitary(faction,profile))
            {
                ClassicUnitClass recruit = hero < 0 && (!InfrastructureEnabled || CountClassAndPending(faction, ClassicUnitClass.Hero) == 0) ? ClassicUnitClass.Hero : needsFood && mules.Count == 0 ? ClassicUnitClass.Wagon :
                    ClassicUnitCatalog.DefaultClass(NationOf(faction), (UnitKind)((Tick / 100) % 4));
                if (profile.UpgradeBarracks) PlanInfrastructure(faction, home, recruit);
                if (InfrastructureEnabled)
                {
                    if (GetRecruitmentStatus(faction, home, recruit) == RecruitmentStatus.MissingEquipment)
                        recruit = ClassicUnitCatalog.DefaultClass(NationOf(faction), UnitKind.Infantry);
                    int producer = FindAiRecruitmentSite(faction, recruit);
                    if (producer >= 0) QueueRecruit(faction, producer, recruit);
                }
                else QueueRecruit(faction, home, recruit);
            }
            foreach (int id in mules)
            {
                if (!TryGetUnit(id, out UnitState mule) || mule.TransportAction != TransportAction.None || home < 0) continue;
                if (mule.CargoFood > 0 || mule.CargoGold > 0)
                { QueueTransport(faction,id,home,TransportAction.UnloadCargo); continue; }
                if (!needsFood) continue;
                // The richest village can be on a different island; choose the richest reachable owned source.
                int reachable=-1, largest=39;
                for (int site=0;site<settlements.Count;site++)
                {
                    if (settlements[site].Owner!=faction || settlements[site].Kind!=SettlementKind.Village ||
                        localEconomies[site].Food<=largest || !TryTransportDestination(mule,site,TransportAction.LoadFood,out var sourcePoint) ||
                        !TryLandCargoPoint(home,out _,sourcePoint)) continue;
                    largest=localEconomies[site].Food; reachable=site;
                }
                if (reachable>=0) QueueTransport(faction,id,reachable,TransportAction.LoadFood);
            }
            if (profile.UseItems) PlanAiHealingItems(faction,army);
            PlanExtendedOpponent(faction,home,army);
            if (army.Count == 0) return;
            if (Fog != null && aiScout < 0 && scoutCandidate >= 0 && TryGetUnit(scoutCandidate, out UnitState newScout))
            {
                aiScout = scoutCandidate; army.Remove(aiScout); QueueExplore(faction, new[] { aiScout }, newScout.Position);
            }
            if (army.Count == 0) return;
            if (hero >= 0 && HeroMemberCount(faction, hero) < HeroCapacity(faction, hero))
            {
                var unassigned = new List<int>();
                foreach (int id in army) if (heroSquads.Commander(id) < 0) unassigned.Add(id);
                TryQueueHeroAttachFromSelection(faction, hero, unassigned);
            }
            // Defend any owned stronghold or nearby field army before resuming expansion.
            int threat = -1; long threatDistance = 16000L * 16000;
            Position fieldOrigin=hero>=0 && TryGetUnit(hero,out var fieldHero) ? fieldHero.Position : units[unitSlots[army[0]]].Position;
            const int FieldDefenseRadius=12000;
            for (int i = 0; i < units.Count; i++)
            {
                UnitState u = units[i]; if (!u.OnField || !IsHostile(faction, u.Faction) || !CanSeeUnit(faction, u)) continue;
                if (HasNativeAttackValue(u))
                {
                    long distance=u.Position.DistanceSquared(fieldOrigin);
                    if (distance<=(long)FieldDefenseRadius*FieldDefenseRadius &&
                        (distance<threatDistance || distance==threatDistance && (threat<0 || u.Id<threat)))
                    { threat=u.Id; threatDistance=distance; }
                }
                foreach (int site in ownedStrongholds)
                {
                    long distance = u.Position.DistanceSquared(settlements[site].Position);
                    if (distance < threatDistance || distance == threatDistance && (threat < 0 || u.Id < threat))
                    { threat = u.Id; threatDistance = distance; }
                }
            }
            if (threat >= 0)
            {
                var defenders = new List<int>();
                foreach (int id in army)
                    if (aiDefenseTarget!=threat || GetTacticalMode(faction,id)==TacticalOrderMode.None ||
                        CaptureTarget(faction,id)>=0) defenders.Add(id);
                if (defenders.Count > 0) QueueTacticalAttack(faction, defenders, threat, hero: defenders.Contains(hero) ? hero : -1);
                aiDefenseTarget = threat; return;
            }
            aiDefenseTarget = -1;
            Position origin = hero >= 0 && TryGetUnit(hero, out UnitState h) ? h.Position : units[unitSlots[army[0]]].Position;
            int goal = -1; long best = long.MaxValue;
            for (int i = 0; i < settlements.Count; i++)
            {
                if (!TryGetKnownSettlement(faction, i, out SettlementState site, out _) || site.Owner >= 0 && !IsHostile(faction, site.Owner)) continue;
                long score = origin.DistanceSquared(site.Position);
                // Prefer a neutral site before an enemy stronghold when both are similarly accessible.
                if (site.Owner >= 0) score += 16000L * 16000;
                if (score < best && (NativePlan==null || TryCaptureApproach(origin,i,out _))) { best = score; goal = i; }
            }
            if (goal >= 0)
            {
                PlanSecondaryAiArmies(faction,hero,goal,army);
                var idle = new List<int>(); foreach (int id in army) if (CaptureTarget(faction, id) != goal && (!structureAttacks.TryGetValue(id,out var attack) || !attack.CaptureAfter || structures[attack.Target].Site != goal)) idle.Add(id);
                if (idle.Count > 0) QueueCapture(faction, idle, goal);
                return;
            }
            if (HostileMask(faction) == 0) return;
            // Do not cancel an in-progress sweep merely because another five seconds elapsed.
            foreach (int id in army) if (GetTacticalMode(faction, id) == TacticalOrderMode.AttackMove) return;
            Position destination = new Position(faction % 2 == 0 ? World.HalfWidth / 2 : -World.HalfWidth / 2, ((Tick / (TicksPerSecond * 5) + faction - 1) % 5 - 2) * (World.HalfDepth / 3));
            if (NativePlan!=null)
            {
                if (!navigation.IsWalkable(destination) || !navigation.AreStaticallyConnected(origin,destination))
                    if (!TryNativePlacement(destination,destination,8000,out destination,origin)) return;
            }
            else if (navigation != null && !navigation.TryFindPlacement(destination, 0, out destination)) return;
            QueueTacticalGround(faction, army, TacticalOrderMode.AttackMove, destination, false, hero);
        }
    }
}
