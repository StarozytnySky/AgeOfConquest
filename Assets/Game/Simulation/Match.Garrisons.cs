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

        private void ApplyGarrisonOrder(Order order)
        {
            if (order.Kind == OrderKind.ExitGarrison)
            {
                if (OwnsHolder(order.Faction, order.SettlementId))
                    ReleaseGarrison(order.SettlementId,order.Members == null ? (int?)null : order.Members[0]);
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
        private bool ReleaseGarrison(int site, int? onlyId = null)
        {
            Position center = settlements[site].Position;
            var occupants = garrisons[site];
            int start = onlyId.HasValue ? occupants.IndexOf(onlyId.Value) : 0;
            if (start < 0 || occupants.Count == 0) return true;
            int end = onlyId.HasValue ? start + 1 : occupants.Count;
            // Preflight every requested living occupant before changing any holder or chunk counters.
            var exits = new Position[end-start];
            for (int i = start; i < end; i++)
            {
                int id = occupants[i]; if (!unitSlots.TryGetValue(id, out int slot)) continue;
                var u = units[slot]; if (!u.Alive || u.HolderSite != site + 1) continue;
                int sign = u.Faction == 0 ? 1 : -1;
                Position requested = World.Clamp(new Position(center.X + sign * (3000 + i % 4 * 700), center.Z + (i % 7 - 3) * 700));
                bool found = NativePlan!=null && NativePlan.ExperimentalAccessEnabled
                    ? TryNativeBuildingAccess(SettlementCenterAt(site),requested,out exits[i-start])
                    : TryLocalRecruitPlacement(center,requested,out exits[i-start]);
                if (!found)
                {
                    if (NativePlan!=null) return false;
                    exits[i-start]=center;
                }
            }
            for (int i=start;i<end;i++)
            {
                int id=occupants[i]; if (!unitSlots.TryGetValue(id,out int slot)) continue;
                var u=units[slot]; if (!u.Alive || u.HolderSite!=site+1) continue;
                Position exit=exits[i-start];
                int before = World.ChunkAt(u.Position), after = World.ChunkAt(exit);
                if (before != after) { chunkPopulation[before * PlayerCount + u.Faction]--; chunkPopulation[after * PlayerCount + u.Faction]++; }
                u.HolderSite = 0; u.Position = u.Destination = exit; units[slot] = u;
                if (routeHints != null) routeHints[slot] = default;
            }
            for (int i = start; i < end; i++)
            {
                int id = occupants[i];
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
            if (onlyId.HasValue) occupants.RemoveAt(start);
            else occupants.Clear();
            return true;
        }
    }
}
