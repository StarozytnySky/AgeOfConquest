using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    public struct RuinState
    {
        public Position Position;
        public int MinimumLevel, ReadyTick, Occupant, FinishTick;
    }

    public sealed partial class Match
    {
        public const int RuinVisitTicks = 10 * TicksPerSecond;
        public const int RuinRestTicks = 600 * TicksPerSecond;
        private static readonly ClassicItem[] RuinRewards = { ClassicItem.BoarTooth, ClassicItem.BoarTeeth, ClassicItem.HornOfVictory, ClassicItem.DruidAsh, ClassicItem.FingerOfDeath, ClassicItem.FurGloves, ClassicItem.ConcentrationStone };
        private readonly List<RuinState> ruins = new List<RuinState>();
        private readonly SortedDictionary<int, int> ruinOrders = new SortedDictionary<int, int>();
        private const int NativeRuinRadius = (250 * 125 + 4) / 8;

        /// <summary>Find a bounded, walkable point for the authored interactive ruin without clearing its pass mask.</summary>
        private bool TryRuinAccess(int index,out Position point)
        {
            point=ruins[index].Position;
            if (NativePlan==null || navigation==null || navigation.IsWalkable(point)) return true;
            return TryNativePlacement(point,point,NativeRuinRadius,out point);
        }
        private readonly List<int> ruinUpdates = new List<int>();
        public int RuinCount => ruins.Count;
        public RuinState RuinAt(int index) => ruins[index];
        public bool CanSeeRuin(int faction, int index) => ValidPlayer(faction) && (uint)index < ruins.Count && (Fog == null || Fog.At(faction, ruins[index].Position) == FogState.Visible);

        /// <summary>Expose the same deterministic candidate reward before entry, without revealing fogged ruins.</summary>
        public bool TryGetRuinReward(int faction,int index,out ClassicItem kind)
        {
            kind=default;
            if (!CanSeeRuin(faction,index) || Tick<ruins[index].ReadyTick) return false;
            kind=RewardForRuin(index);
            return true;
        }

        private ClassicItem RewardForRuin(int index) =>
            RuinRewards[(index+(ruins[index].MinimumLevel-4)/4)%RuinRewards.Length];

        // Placement and deterministic reward selection are provisional; original scripts use engine RNG.
        private void SeedRuins(ProceduralTerrain terrain)
        {
            if (UsesGeneratedSettlementLayout)
            {
                uint random=unchecked((uint)terrain.Seed^0x812B9D73u);
                int target=World.HalfWidth<=72000?1:World.HalfWidth<=96000?2:Math.Min(6,PlayerCount);
                for (int i=0;i<target;i++)
                    if (TryGeneratedFeaturePosition(terrain,ref random,2,out Position point))
                        ruins.Add(new RuinState { Position=point,MinimumLevel=4,Occupant=-1 });
                return;
            }
            for (int i = 0; i < settlements.Count && ruins.Count < 3; i++)
            {
                var site = settlements[i]; if (site.Owner >= 0) continue;
                Position requested = World.Clamp(new Position(site.Position.X - 4800, site.Position.Z));
                if (!TryLocalRecruitPlacement(site.Position, requested, out Position position)) continue;
                if (position.DistanceSquared(site.Position) < 2000L * 2000L) continue;
                ruins.Add(new RuinState { Position = position, MinimumLevel = 4, Occupant = -1 });
            }
        }
        public bool QueueRuinVisit(int faction, int hero, int index)
        {
            if (!ClassicRules || benchmark || Result != MatchResult.Running || HeroCapacity(faction, hero) == 0 || !CanSeeRuin(faction, index) || ruins[index].Occupant >= 0 || !TryRuinAccess(index,out _)) return false;
            orders.Add(new Order { Kind = OrderKind.VisitRuin, Faction = faction, UnitId = hero, TargetId = index }); return true;
        }
        private void ApplyRuinOrder(Order order)
        {
            if (HeroCapacity(order.Faction, order.UnitId) == 0 || !CanSeeRuin(order.Faction, order.TargetId) || ruins[order.TargetId].Occupant >= 0 || !TryRuinAccess(order.TargetId,out var approach)) return;
            CancelTactical(order.UnitId); SuspendHeroFollow(order.UnitId); ApplyMoveTo(order.UnitId, approach, 0);
            ruinOrders[order.UnitId] = order.TargetId;
        }
        private void ResolveRuinVisits()
        {
            for (int i = 0; i < ruins.Count; i++)
            {
                var ruin = ruins[i]; if (ruin.Occupant < 0) continue;
                if (!TryGetUnit(ruin.Occupant, out UnitState hero) || !hero.Alive || hero.HolderSite != -(i + 1)) { ruin.Occupant = -1; ruins[i] = ruin; continue; }
                if (Tick < ruin.FinishTick || !TryRuinAccess(i,out var exit)) continue;
                if (NativePlan!=null)
                {
                    int previous=World.ChunkAt(hero.Position), next=World.ChunkAt(exit);
                    if (previous!=next) { chunkPopulation[previous*PlayerCount+hero.Faction]--; chunkPopulation[next*PlayerCount+hero.Faction]++; }
                    hero.Position=hero.Destination=hero.TacticalDestination=exit;
                    if (routeHints!=null) routeHints[unitSlots[hero.Id]]=default;
                }
                hero.HolderSite = 0; hero.Health = Math.Min(hero.Health, Math.Max(1, GetUnitSpec(hero).Health / 10));
                units[unitSlots[hero.Id]] = hero;
                int slot = FreeItemSlot(hero.Id);
                if (Tick >= ruin.ReadyTick && ClassicProgression.Level(hero.Experience) >= ruin.MinimumLevel && slot >= 0)
                {
                    var kind = RewardForRuin(i);
                    Bag(hero.Id)[slot] = new ItemInstance { Id = nextItemId++, Kind = kind, Remaining = ClassicItems.Get(kind).Uses };
                    RefreshItemBonuses(hero.Id); ruin.MinimumLevel += 4; ruin.ReadyTick = Tick + RuinRestTicks;
                }
                ruin.Occupant = -1; ruins[i] = ruin;
                // Do not re-enable individually overridden followers; reassemble those still following.
                if (heroSquads.Find(hero.Id) is HeroSquadRoster.Squad returning && returning.Members.Count > 0)
                    dirtyHeroFormations.Add(hero.Id);
            }
            ruinUpdates.Clear(); foreach (var pair in ruinOrders) ruinUpdates.Add(pair.Key);
            foreach (int id in ruinUpdates)
            {
                int index = ruinOrders[id]; var ruin = ruins[index];
                if (!TryGetUnit(id, out UnitState hero) || HeroCapacity(hero.Faction, id) == 0 || ruin.Occupant >= 0 || !TryRuinAccess(index,out var approach) || !hero.Destination.Equals(approach)) { ruinOrders.Remove(id); continue; }
                int arrivalRadius=NativePlan==null ? ClassicSupply.ArrivalRadius : navigation.CellSizeMillimeters;
                if (hero.Position.DistanceSquared(approach) > (long)arrivalRadius * arrivalRadius) continue;
                CancelTactical(id);
                // The native hero enter script leaves the army waiting outside a ruin.
                if (heroSquads.Find(id) is HeroSquadRoster.Squad squad)
                {
                    foreach (int memberId in squad.Members)
                    {
                        if (!TryGetUnit(memberId,out UnitState member) || !member.OnField) continue;
                        CancelTactical(memberId);
                        ApplyMoveTo(memberId,member.Position,0);
                        SetHeroStanding(memberId);
                    }
                }
                hero = units[unitSlots[id]];
                int before = World.ChunkAt(hero.Position), after = World.ChunkAt(ruin.Position);
                if (before != after) { chunkPopulation[before * PlayerCount + hero.Faction]--; chunkPopulation[after * PlayerCount + hero.Faction]++; }
                hero.HolderSite = -(index + 1); hero.Position = hero.Destination = ruin.Position;
                hero.TargetId = hero.PendingAttackTarget = hero.TrainingPartnerId = -1; hero.AttackWindup = hero.SquadMoveSpeed = 0; hero.TacticalMode = TacticalOrderMode.None;
                units[unitSlots[id]] = hero; ruin.Occupant = id; ruin.FinishTick = Tick + RuinVisitTicks; ruins[index] = ruin;
            }
        }
    }
}
