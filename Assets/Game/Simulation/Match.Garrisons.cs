using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public sealed partial class Match
    {
        public const int TownHallCapacity = 10000;
        private readonly SortedDictionary<int, int> entryOrders = new SortedDictionary<int, int>();
        private readonly List<int> entryUpdates = new List<int>();
        // Consumed population arrivals are erased by the source script, not killed in combat.
        private readonly HashSet<int> populationArrivals = new HashSet<int>();
        private List<int>[] garrisons;
        private void InitializeGarrisons()
        {
            garrisons = new List<int>[settlements.Count];
            for (int i = 0; i < garrisons.Length; i++) garrisons[i] = new List<int>();
        }
        private bool OwnsGarrison(int faction, int site) => ClassicRules && !benchmark && ValidPlayer(faction) && !IsEliminated(faction) &&
            (uint)site < (uint)settlements.Count && settlements[site].Owner == faction && IsTownHall(settlements[site].Kind);
        private bool OwnsHolder(int faction, int site) => OwnsGarrison(faction, site) || ClassicRules && !benchmark && ValidPlayer(faction) && !IsEliminated(faction) &&
            (uint)site < (uint)settlements.Count && settlements[site].Owner == faction && ClassicEconomy.IsOutpost(settlements[site].Kind);
        public int GarrisonCount(int faction, int site) => OwnsHolder(faction, site) ? garrisons[site].Count : 0;
        /// <summary>Read one owned holder occupant by its stable list order, without exposing foreign garrisons.</summary>
        public bool TryGetGarrisonOccupant(int faction, int site, int index, out UnitState unit)
        {
            unit = default;
            if (!OwnsHolder(faction, site) || (uint)index >= (uint)garrisons[site].Count ||
                !TryGetUnit(garrisons[site][index], out UnitState candidate) ||
                !candidate.Alive || candidate.OnField || candidate.Faction != faction) return false;
            unit = candidate;
            return true;
        }

        /// <summary>One stable holder card: a hero is unique, while ordinary units share a class card.</summary>
        public readonly struct GarrisonCard
        {
            public readonly int Representative, Count;
            public readonly ClassicUnitClass ClassId;
            public bool IsHero => ClassId == ClassicUnitClass.Hero;
            internal GarrisonCard(int representative, ClassicUnitClass classId, int count)
            { Representative = representative; ClassId = classId; Count = count; }
        }

        private bool IsOwnedOccupant(int faction, int site, int id) =>
            TryGetUnit(id, out UnitState unit) && unit.Alive && unit.Faction == faction &&
            unit.HolderSite == site + 1 && unit.VehicleHolder == 0;

        /// <summary>Copy a deterministic holder summary, or the complete living roster of a held hero.
        /// Members of a hero in the same holder appear only on that hero's root card.</summary>
        public void CopyGarrisonCards(int faction, int site, int heroId, List<GarrisonCard> destination)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            destination.Clear();
            if (!OwnsHolder(faction, site)) return;
            var classes = new Dictionary<ClassicUnitClass, int>();
            if (heroId >= 0)
            {
                if (!IsOwnedOccupant(faction, site, heroId) || AttachCapacity(faction, heroId) == 0) return;
                destination.Add(new GarrisonCard(heroId, ClassicUnitClass.Hero, HeroMemberCount(faction, heroId)));
                if (heroSquads.Find(heroId) is HeroSquadRoster.Squad squad)
                    foreach (int id in squad.Members)
                        if (TryGetUnit(id, out UnitState member) && member.Alive && member.Faction == faction)
                            AddGarrisonCard(member, destination, classes);
                return;
            }
            foreach (int id in garrisons[site])
            {
                if (!IsOwnedOccupant(faction, site, id) || !TryGetUnit(id, out UnitState unit)) continue;
                if (unit.ClassId == ClassicUnitClass.Hero)
                {
                    destination.Add(new GarrisonCard(id, unit.ClassId, HeroMemberCount(faction, id)));
                    continue;
                }
                int commander = HeroCommander(faction, id);
                if (commander >= 0 && IsOwnedOccupant(faction, site, commander)) continue;
                AddGarrisonCard(unit, destination, classes);
            }
        }

        private static void AddGarrisonCard(UnitState unit, List<GarrisonCard> destination,
            Dictionary<ClassicUnitClass, int> classes)
        {
            if (classes.TryGetValue(unit.ClassId, out int index))
            {
                var old = destination[index];
                destination[index] = new GarrisonCard(old.Representative, old.ClassId, old.Count + 1);
            }
            else
            {
                classes.Add(unit.ClassId, destination.Count);
                destination.Add(new GarrisonCard(unit.Id, unit.ClassId, 1));
            }
        }

        /// <summary>Snapshot the held units represented by a root card. Field members and other holders
        /// are not released by this selection; hero links remain authoritative.</summary>
        public void CopyGarrisonCardSelection(int faction, int site, GarrisonCard card, List<int> destination)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            destination.Clear();
            if (!OwnsHolder(faction, site) || !IsOwnedOccupant(faction, site, card.Representative) ||
                !TryGetUnit(card.Representative, out UnitState representative) || representative.ClassId != card.ClassId) return;
            if (card.IsHero)
            {
                destination.Add(card.Representative);
                if (heroSquads.Find(card.Representative) is HeroSquadRoster.Squad squad)
                    foreach (int id in squad.Members)
                        if (IsOwnedOccupant(faction, site, id)) destination.Add(id);
                return;
            }
            foreach (int id in garrisons[site])
            {
                if (!IsOwnedOccupant(faction, site, id) || !TryGetUnit(id, out UnitState unit) || unit.ClassId != card.ClassId) continue;
                int commander = HeroCommander(faction, id);
                if (commander >= 0 && IsOwnedOccupant(faction, site, commander)) continue;
                destination.Add(id);
            }
        }

        /// <summary>Original peasants join civilian population when entering a non-hostile populated settlement.</summary>
        private bool CanSettlePeasant(int faction, int site) => ValidPlayer(faction) && !IsEliminated(faction) &&
            (uint)site < (uint)settlements.Count && ValidPlayer(settlements[site].Owner) &&
            !IsHostile(faction, settlements[site].Owner) && settlements[site].Kind != SettlementKind.Shipyard && !ClassicEconomy.IsOutpost(settlements[site].Kind) &&
            SettlementPopulationGrowthLimit(site) > 0 && localEconomies[site].Population < ClassicEconomy.PopulationLimit;

        /// <summary>Validate the destination according to whether the entrant is a civilian or soldier.</summary>
        private bool CanEnterSettlement(UnitState unit, int site) => unit.ClassId == ClassicUnitClass.Peasant ?
            CanSettlePeasant(unit.Faction, site) : OwnsHolder(unit.Faction, site) && garrisons[site].Count < TownHallCapacity;

        /// <summary>Approach a friendly town hall. Villages have no holder capacity in the reference XML.</summary>
        public bool QueueGarrisonEntry(int faction, IReadOnlyList<int> ids, int site)
        {
            if (!ClassicRules || benchmark || Result != MatchResult.Running || ids == null || (uint)site >= (uint)settlements.Count) return false;
            var requested = new SortedSet<int>();
            foreach (int id in ids)
            {
                requested.Add(id);
                if (HeroCapacity(faction, id) > 0 && heroSquads.Find(id) is HeroSquadRoster.Squad squad)
                    foreach (int member in squad.Members) requested.Add(member);
            }
            var valid = new SortedSet<int>();
            foreach (int id in requested)
            {
                if (!OwnsLivingUnit(faction,id)) continue;
                var unit=units[unitSlots[id]];
                if (IsWaterUnit(unit.ClassId) || IsWildlife(unit.ClassId) || !CanEnterSettlement(unit,site)) continue;
                if (NativePlan!=null && !TryAuthoredGarrisonApproach(site,unit.Position,out _)) continue;
                valid.Add(id);
            }
            if (valid.Count == 0) return false;
            var roster = new int[valid.Count]; valid.CopyTo(roster);
            orders.Add(new Order { Kind = OrderKind.EnterGarrison, Faction = faction, SettlementId = site, Members = roster }); return true;
        }
        /// <summary>Release all occupants of an owned town hall to a reachable position near the gate.</summary>
        public bool QueueGarrisonExit(int faction, int site)
        {
            if (Result != MatchResult.Running || GarrisonCount(faction, site) == 0) return false;
            if (NativePlan!=null && NativePlan.ExperimentalAccessEnabled &&
                !TryNativeBuildingAccess(SettlementCenterAt(site),settlements[site].Position,out _)) return false;
            orders.Add(new Order { Kind = OrderKind.ExitGarrison, Faction = faction, SettlementId = site }); return true;
        }
        /// <summary>Queue the release of one stable occupant ID; stale or foreign cards cannot release another unit.</summary>
        public bool QueueGarrisonUnitExit(int faction, int site, int unitId)
        {
            if (Result != MatchResult.Running || !OwnsHolder(faction,site) ||
                !TryGetUnit(unitId,out UnitState unit) || !unit.Alive || unit.Faction != faction ||
                unit.HolderSite != site + 1 || !garrisons[site].Contains(unitId)) return false;
            if (NativePlan!=null && NativePlan.ExperimentalAccessEnabled &&
                !TryNativeBuildingAccess(SettlementCenterAt(site),settlements[site].Position,out _)) return false;
            orders.Add(new Order { Kind = OrderKind.ExitGarrison, Faction = faction, SettlementId = site, Members = new[] { unitId } });
            return true;
        }

        /// <summary>Release a selected holder group to an explicit world destination.
        /// The stable IDs are copied; invalid terrain or an inaccessible holder leaves it intact.</summary>
        public bool QueueGarrisonSelectionExit(int faction, int site, IReadOnlyList<int> ids, Position destination)
        {
            if (Result != MatchResult.Running || !OwnsHolder(faction, site) || ids == null ||
                !World.Contains(destination) || navigation != null && !navigation.IsWalkable(destination)) return false;
            if (NativePlan != null && NativePlan.ExperimentalAccessEnabled &&
                !TryNativeBuildingAccess(SettlementCenterAt(site), destination, out _)) return false;
            var requested = new HashSet<int>(ids);
            var selected = new SortedSet<int>();
            foreach (int id in garrisons[site])
                if (requested.Contains(id) && IsOwnedOccupant(faction, site, id)) selected.Add(id);
            if (selected.Count == 0) return false;
            var roster = new int[selected.Count]; selected.CopyTo(roster);
            orders.Add(new Order { Kind = OrderKind.ExitGarrison, Faction = faction, SettlementId = site,
                Members = roster, Destination = destination, Append = true });
            return true;
        }

        /// <summary>Transfer selected occupants between owned holders without targeting a blocked building center.</summary>
        public bool QueueGarrisonTransfer(int faction,int source,int target,IReadOnlyList<int> ids)
        {
            if (Result!=MatchResult.Running || source==target || ids==null ||
                !OwnsHolder(faction,source) || !OwnsHolder(faction,target)) return false;
            var valid=new SortedSet<int>();
            foreach (int id in ids) if (IsOwnedOccupant(faction,source,id)) valid.Add(id);
            if (valid.Count==0 || valid.Count+garrisons[target].Count>TownHallCapacity) return false;
            int[] roster=new int[valid.Count]; valid.CopyTo(roster);
            orders.Add(new Order { Kind=OrderKind.GarrisonTransfer,Faction=faction,SettlementId=source,TargetId=target,Members=roster });
            return true;
        }

        private void ApplyGarrisonTransfer(Order order)
        {
            int source=order.SettlementId,target=order.TargetId;
            if (!OwnsHolder(order.Faction,source) || !OwnsHolder(order.Faction,target) || source==target) return;
            var selected=new HashSet<int>(order.Members);
            selected.RemoveWhere(id=>!IsOwnedOccupant(order.Faction,source,id));
            if (selected.Count==0 || selected.Count+garrisons[target].Count>TownHallCapacity) return;
            ReleaseGarrisonGroup(source,selected,null,target);
        }

        private void ApplyGarrisonOrder(Order order)
        {
            if (order.Kind == OrderKind.ExitGarrison)
            {
                if (OwnsHolder(order.Faction, order.SettlementId))
                {
                    if (order.Append)
                    {
                        if (World.Contains(order.Destination) && (navigation == null || navigation.IsWalkable(order.Destination)))
                        {
                            var requested = new HashSet<int>(order.Members);
                            requested.RemoveWhere(id => !IsOwnedOccupant(order.Faction,order.SettlementId,id));
                            if (requested.Count > 0) ReleaseGarrisonGroup(order.SettlementId, requested, order.Destination);
                        }
                    }
                    else ReleaseGarrison(order.SettlementId,order.Members == null ? (int?)null : order.Members[0]);
                }
                return;
            }
            if ((uint)order.SettlementId >= (uint)settlements.Count) return;
            Position center = settlements[order.SettlementId].Position;
            foreach (int id in order.Members)
            {
                if (!OwnsLivingUnit(order.Faction, id) || IsWaterUnit(units[unitSlots[id]].ClassId) || IsWildlife(units[unitSlots[id]].ClassId) || !CanEnterSettlement(units[unitSlots[id]], order.SettlementId)) continue;
                Position destination=center;
                if (NativePlan!=null &&
                    !TryAuthoredGarrisonApproach(order.SettlementId,units[unitSlots[id]].Position,out destination))
                    continue;
                SetGarrisonApproach(id,order.SettlementId,destination);
            }
        }
        /// <summary>Prefer verified candidate access points when enabled. Otherwise use a bounded
        /// provisional approach for an authored holder, rather than issuing a move into its blocked center.</summary>
        private bool TryAuthoredGarrisonApproach(int site,Position origin,out Position destination)
        {
            if (NativePlan.ExperimentalAccessEnabled)
                return TryNativeBuildingAccess(SettlementCenterAt(site),origin,out destination,requireStaticConnection:true);
            var center=settlements[site].Position;
            destination=center;
            if (navigation.IsWalkable(center) && navigation.AreStaticallyConnected(origin,center)) return true;
            return TryNativePlacement(center,origin,ClassicCaptureRadius,out destination,origin);
        }

        /// <summary>Set or replace a garrison approach without losing the explicit entry intent.</summary>
        private void SetGarrisonApproach(int id,int site,Position destination)
        {
            CancelTactical(id); SuspendHeroFollow(id); ApplyMoveTo(id,destination,0);
            var u=units[unitSlots[id]];
            u.TacticalMode=TacticalOrderMode.Move; u.TacticalDestination=destination; units[unitSlots[id]]=u;
            entryOrders[id]=site;
        }

        /// <summary>Remove arrived troops from the field while preserving identity, health, XP, inventory and population.</summary>
        private void ResolveGarrisonEntries()
        {
            if (entryOrders.Count == 0) return;
            entryUpdates.Clear(); foreach (var pair in entryOrders) entryUpdates.Add(pair.Key);
            foreach (int id in entryUpdates)
            {
                int site = entryOrders[id]; Position center = settlements[site].Position;
                if (!TryGetUnit(id, out UnitState u) || !OwnsLivingUnit(u.Faction, id) || !CanEnterSettlement(u, site)) { entryOrders.Remove(id); continue; }
                Position destination = center;
                int arrivalRadius = ClassicSupply.ArrivalRadius;
                if (NativePlan!=null)
                {
                    destination=u.TacticalDestination;
                    if (!u.Destination.Equals(destination)) { entryOrders.Remove(id); continue; }
                    if (NativePlan.ExperimentalAccessEnabled)
                    {
                        int structure=SettlementCenterAt(site);
                        if (!nativeStructureSources.TryGetValue(structure,out int sourceId) ||
                            !NativePlan.TryGetExperimentalAccessPoints(sourceId,out var points) ||
                            Array.IndexOf(points,destination)<0)
                        { entryOrders.Remove(id); continue; }
                    }
                    else if (destination.DistanceSquared(center)>(long)ClassicCaptureRadius*ClassicCaptureRadius)
                    { entryOrders.Remove(id); continue; }
                    if (!navigation.IsWalkable(destination))
                    {
                        if (Tick%LoyaltyInterval==0 &&
                            TryAuthoredGarrisonApproach(site,u.Position,out var alternative))
                            SetGarrisonApproach(id,site,alternative);
                        continue;
                    }
                    // Require arrival in the actual free access cell, not a radius across a wall.
                    if (World.XCell(u.Position.X,navigation.CellSizeMillimeters)!=World.XCell(destination.X,navigation.CellSizeMillimeters) ||
                        World.ZCell(u.Position.Z,navigation.CellSizeMillimeters)!=World.ZCell(destination.Z,navigation.CellSizeMillimeters))
                        continue;
                    arrivalRadius=navigation.CellSizeMillimeters;
                }
                else if (!u.Destination.Equals(center)) { entryOrders.Remove(id); continue; }
                if (u.Position.DistanceSquared(destination) > (long)arrivalRadius * arrivalRadius) continue;
                bool attaching = pendingHeroAttachments.TryGetValue(id, out PendingHeroAttachment attachment);
                CancelTactical(id);
                if (u.ClassId == ClassicUnitClass.Peasant)
                {
                    var economy = localEconomies[site]; economy.Population++; localEconomies[site] = economy;
                    populationArrivals.Add(id);
                    DamageItemTarget(id, int.MaxValue);
                    continue;
                }
                // HERO_ENTER assigns the army's enter command; a normal owned
                // holder transition is not an explicit army detach or unit death.
                SuspendHeroFollow(id);
                ClearSquadSpeed(id);
                u = units[unitSlots[id]];
                int before = World.ChunkAt(u.Position), after = World.ChunkAt(center);
                if (before != after) { chunkPopulation[before * PlayerCount + u.Faction]--; chunkPopulation[after * PlayerCount + u.Faction]++; }
                u.HolderSite = site + 1; u.Position = u.Destination = center; u.TacticalMode = TacticalOrderMode.None;
                u.TargetId = u.PendingAttackTarget = u.TrainingPartnerId = -1; u.AttackWindup = u.SquadMoveSpeed = 0;
                u.TransportAction = TransportAction.None; u.TransportSite = -1;
                units[unitSlots[id]] = u; garrisons[site].Add(id);
                if (attaching) pendingHeroAttachments[id] = attachment;
            }
        }
        /// <summary>Release occupants after an explicit exit or before ownership changes; no units are duplicated.</summary>
        private bool ReleaseGarrison(int site, int? onlyId = null) =>
            ReleaseGarrisonGroup(site, onlyId.HasValue ? new HashSet<int> { onlyId.Value } : null, null);

        /// <summary>Preflight and release exactly the selected occupants as one transaction, retaining
        /// the existing placement order, ownership, identity and roster links.</summary>
        private bool ReleaseGarrisonGroup(int site, HashSet<int> selected, Position? destination, int? entrySite=null)
        {
            Position center = settlements[site].Position;
            var occupants = garrisons[site];
            var releasedIds = new List<int>();
            var exits = new List<Position>();
            var entryPoints = entrySite.HasValue ? new List<Position>() : null;
            for (int i = 0; i < occupants.Count; i++)
            {
                int id = occupants[i];
                if (selected != null && !selected.Contains(id)) continue;
                if (!unitSlots.TryGetValue(id, out int slot)) continue;
                var u = units[slot]; if (!u.Alive || u.HolderSite != site + 1) continue;
                int sign = u.Faction == 0 ? 1 : -1;
                Position requested = World.Clamp(new Position(center.X + sign * (3000 + i % 4 * 700), center.Z + (i % 7 - 3) * 700));
                Position exit;
                bool found = UsesGeneratedSettlementLayout && StructuresEnabled
                    ? TryGeneratedCenterEntrance(site,out exit)
                    : NativePlan != null && NativePlan.ExperimentalAccessEnabled
                        ? TryNativeBuildingAccess(SettlementCenterAt(site), requested, out exit)
                        : TryLocalRecruitPlacement(center, requested, out exit);
                if (!found)
                {
                    if (NativePlan != null || UsesGeneratedSettlementLayout && StructuresEnabled) return false;
                    exit = center;
                }
                if (destination.HasValue && navigation != null &&
                    !navigation.AreStaticallyConnected(exit, destination.Value)) return false;
                if (entrySite.HasValue)
                {
                    Position entry=settlements[entrySite.Value].Position;
                    if (NativePlan!=null && !TryAuthoredGarrisonApproach(entrySite.Value,exit,out entry)) return false;
                    if (NativePlan==null && navigation!=null &&
                        (!navigation.IsWalkable(entry) || !navigation.AreStaticallyConnected(exit,entry))) return false;
                    entryPoints.Add(entry);
                }
                releasedIds.Add(id); exits.Add(exit);
            }
            for (int i = 0; i < releasedIds.Count; i++)
            {
                int slot = unitSlots[releasedIds[i]];
                var u = units[slot]; Position exit = exits[i];
                int before = World.ChunkAt(u.Position), after = World.ChunkAt(exit);
                if (before != after) { chunkPopulation[before * PlayerCount + u.Faction]--; chunkPopulation[after * PlayerCount + u.Faction]++; }
                u.HolderSite = 0; u.Position = u.Destination = exit; units[slot] = u;
                if (routeHints != null) routeHints[slot] = default;
            }
            foreach (int id in releasedIds)
            {
                if (!TryGetUnit(id, out UnitState released) || !released.OnField) continue;
                if (released.ClassId == ClassicUnitClass.Hero &&
                    heroSquads.Find(id) is HeroSquadRoster.Squad squad)
                {
                    foreach (int member in squad.Members)
                        if (OwnsLivingUnit(released.Faction, member) && !pendingHeroAttachments.ContainsKey(member))
                            BeginHeroFollow(id, member);
                }
                else
                {
                    int commander = heroSquads.Commander(id);
                    if (commander >= 0 && OwnsLivingUnit(released.Faction, commander) &&
                        !pendingHeroAttachments.ContainsKey(id)) BeginHeroFollow(commander, id);
                }
            }
            if (selected == null) occupants.Clear();
            else occupants.RemoveAll(id => selected.Contains(id));
            if (entrySite.HasValue)
            {
                for (int i=0;i<releasedIds.Count;i++)
                    SetGarrisonApproach(releasedIds[i],entrySite.Value,entryPoints[i]);
            }
            else if (destination.HasValue && releasedIds.Count > 0)
                MoveReleasedGarrison(releasedIds, destination.Value);
            return true;
        }

        /// <summary>March a released hero's army together and route independent groups through ordinary
        /// formation slots. No secondary order is appended while applying the current order batch.</summary>
        private void MoveReleasedGarrison(List<int> released, Position destination)
        {
            var ordered = new HashSet<int>();
            foreach (int id in released)
            {
                if (!TryGetUnit(id, out UnitState hero) || hero.ClassId != ClassicUnitClass.Hero) continue;
                var squad = heroSquads.Find(id);
                if (!ApplyHeroMove(hero.Faction, id, destination, squad)) continue;
                ordered.Add(id); SetDirectHeroMarchMode(id);
                if (squad != null)
                    foreach (int member in squad.Members)
                        if (OwnsLivingUnit(hero.Faction, member))
                        { ordered.Add(member); SetDirectHeroMarchMode(member); }
            }
            var independent = new List<int>();
            foreach (int id in released)
                if (!ordered.Contains(id)) independent.Add(id);
            if (independent.Count == 0) return;
            List<Position> positions = independent.Count == 1 ? null : FindClassicSelectionSlots(independent, destination);
            if (positions != null && positions.Count == independent.Count) ReduceSelectionCrossings(independent, positions);
            for (int i = 0; i < independent.Count; i++)
            {
                int id = independent[i];
                SuspendHeroFollow(id);
                ApplyMoveTo(id, positions != null && positions.Count == independent.Count ? positions[i] : destination, 0);
                SetDirectHeroMarchMode(id);
            }
        }
    }
}
