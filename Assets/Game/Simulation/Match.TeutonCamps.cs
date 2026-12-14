using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Read-only projection of an authored tent; neutral units do not occupy player faction slots.</summary>
    public struct TeutonCampState
    {
        public Position Position;
        public int Owner, Count, OutsideCount, Capacity;
    }

    /// <summary>Independent camp troop with a camp-local stable identity.</summary>
    public struct TeutonTroopState
    {
        public int Id, Health, Food, NextStrikeTick;
        public ClassicUnitClass ClassId;
        public Position Position, Facing;
        public int LastMoveTick, MoveStartTick, LastStrikeTick;
        public bool Outside;
        public bool Alive => Health > 0;
    }

    /// <summary>Short-lived presentation record captured at actual neutral troop death.</summary>
    public readonly struct TeutonCasualty
    {
        public readonly int Camp, TroopId, Owner, DeathTick;
        public readonly ClassicUnitClass ClassId;
        public readonly Position Position, Facing;

        public TeutonCasualty(int camp, TeutonTroopState troop, int owner, int tick)
        {
            Camp = camp; TroopId = troop.Id; Owner = owner; DeathTick = tick;
            ClassId = troop.ClassId; Position = troop.Position; Facing = troop.Facing;
        }

        /// <summary>Use the source 8800ms death timeline; the last boundary is exclusive.</summary>
        public bool IsVisibleAtTick(int tick) => tick >= DeathTick &&
            ((long)tick - DeathTick) * 1000 < 8800L * Match.TicksPerSecond;
    }

    public sealed partial class Match
    {
        private sealed class TeutonCampRuntime
        {
            public Position Position;
            public readonly ClassicTeutonCamp Roster = new ClassicTeutonCamp();
            public readonly List<TeutonTroopState> Troops = new List<TeutonTroopState>();
            public int NextId;
        }
        private readonly List<TeutonCampRuntime> teutonCamps = new List<TeutonCampRuntime>();
        private readonly List<int> neutralNearby = new List<int>();
        public int TeutonCampCount => teutonCamps.Count;
        private const int MaxTeutonCasualties = 4096;
        private readonly List<TeutonCasualty> teutonCasualties = new List<TeutonCasualty>();

        /// <summary>Presentation only; casualties never occupy the active troop roster.</summary>
        public int TeutonCasualtyCount => teutonCasualties.Count;

        /// <summary>Read a recorded death with its original owner, facing and tick.</summary>
        public TeutonCasualty TeutonCasualtyAt(int index) => teutonCasualties[index];

        /// <summary>Expire presentation records without changing the combat clock or troop roster.</summary>
        private void PruneTeutonCasualties()
        {
            int expired = 0;
            while (expired < teutonCasualties.Count && !teutonCasualties[expired].IsVisibleAtTick(Tick)) expired++;
            if (expired != 0) teutonCasualties.RemoveRange(0,expired);
        }

        /// <summary>Record the first death transition and bound retained presentation data.</summary>
        private void RecordTeutonCasualty(int camp, TeutonTroopState troop, int owner)
        {
            if (teutonCasualties.Count == MaxTeutonCasualties)
                teutonCasualties.RemoveAt(0);
            teutonCasualties.Add(new TeutonCasualty(camp,troop,owner,Tick));
        }

        /// <summary>Read a tent without exposing mutable simulation collections.</summary>
        public TeutonCampState TeutonCampAt(int index)
        {
            var camp = teutonCamps[index];
            return new TeutonCampState { Position = camp.Position, Owner = camp.Roster.Owner, Count = camp.Roster.Count,
                OutsideCount = camp.Roster.OutsideCount, Capacity = camp.Roster.Capacity };
        }

        /// <summary>Read the current camp troop count including sheltered troops.</summary>
        public int TeutonTroopCount(int camp) => teutonCamps[camp].Troops.Count;

        /// <summary>Read a troop snapshot; list indices are not stable identities.</summary>
        public TeutonTroopState TeutonTroopAt(int camp,int index) => teutonCamps[camp].Troops[index];

        /// <summary>Accept only explicit scenario positions; native random placement is not yet known.</summary>
        private void InitializeTeutonCamps(ClassicMatchOptions options)
        {
            if (!ClassicRules || options == null) return;
            for (int i = 0; i < options.TeutonCampCount; i++)
            {
                Position point = options.TeutonCampAt(i);
                if (!World.Contains(point) || navigation != null && !navigation.IsWalkable(point))
                    throw new ArgumentException("Teuton tents need walkable map positions.",nameof(options));
                foreach (var site in settlements) if (site.Position.Equals(point))
                    throw new ArgumentException("A Teuton tent cannot overlap a settlement center.",nameof(options));
                foreach (var structure in structures) if (structure.Position.Equals(point))
                    throw new ArgumentException("A Teuton tent cannot overlap a structure.",nameof(options));
                AddTeutonCamp(point);
            }
        }

        /// <summary>Initialize a tent with an independent, stable roster.</summary>
        private void AddTeutonCamp(Position point)
        {
            int index = teutonCamps.Count;
            var camp = new TeutonCampRuntime { Position = point };
            teutonCamps.Add(camp);
            camp.Roster.AdvanceSecond(() => SpawnCampTroop(camp,index));
        }

        /// <summary>Use the original map-size count limits, with provisional bounded placement in our world geometry.</summary>
        private void SeedTeutonCamps(int seed)
        {
            uint random = unchecked((uint)seed ^ 0x7f4a7c15u);
            // The original has three sizes; our fourth preset shares the largest rules.
            int size = World.HalfWidth <= 48000 ? 8192 : World.HalfWidth <= 96000 ? 16384 : 32768;
            int target = size == 8192 ? 1 : size == 16384 ? 3 + (int)(NextPlacementRandom(ref random) % 5) : 3 * PlayerCount;
            int spacing = (int)(4000L * World.HalfWidth * 2 / size);
            for (int attempt = 0; attempt < target * 128 && teutonCamps.Count < target; attempt++)
            {
                int x = (int)(NextPlacementRandom(ref random) % (uint)(World.HalfWidth * 2 - 8000)) - World.HalfWidth + 4000;
                int z = (int)(NextPlacementRandom(ref random) % (uint)(World.HalfDepth * 2 - 8000)) - World.HalfDepth + 4000;
                var point = new Position(x,z);
                if (navigation != null && !navigation.IsWalkable(point)) continue;
                bool clear = true;
                foreach (var camp in teutonCamps) if (camp.Position.DistanceSquared(point) < (long)spacing * spacing) { clear = false; break; }
                if (!clear) continue;
                foreach (var site in settlements) if (site.Position.DistanceSquared(point) < 14000L*14000) { clear = false; break; }
                if (!clear) continue;
                foreach (var structure in structures) if (structure.Alive && structure.Position.DistanceSquared(point) < 4000L*4000) { clear = false; break; }
                if (!clear) continue;
                foreach (var cave in caves) if (cave.Position.DistanceSquared(point) < 6000L*6000) { clear = false; break; }
                if (!clear) continue;
                foreach (var ruin in ruins) if (ruin.Position.DistanceSquared(point) < 6000L*6000) { clear = false; break; }
                if (!clear || HasStonehenge && StonehengePosition.DistanceSquared(point) < 6000L*6000) continue;
                AddTeutonCamp(point);
            }
        }

        /// <summary>Deterministic local placement RNG, independent of combat and player commands.</summary>
        private static uint NextPlacementRandom(ref uint state)
        {
            state = unchecked(state * 1664525u + 1013904223u);
            return state;
        }

        /// <summary>Create an independent sheltered archer or raider using deterministic class selection.</summary>
        private int SpawnCampTroop(TeutonCampRuntime camp,int index)
        {
            if (camp.NextId == int.MaxValue) throw new InvalidOperationException("Camp identity space exhausted.");
            int id = camp.NextId++;
            uint random = unchecked((uint)(id+1)*747796405u + (uint)(index+1)*2891336453u);
            random ^= random >> 16;
            var kind = (random & 1) == 0 ? ClassicUnitClass.TeutonMetal : ClassicUnitClass.TeutonArcher;
            camp.Troops.Add(new TeutonTroopState { Id = id, ClassId = kind, Health = ClassicUnitCatalog.Get(kind).Health,
                Position = camp.Position, Food = ClassicTeutonCamp.InsideFood,
                LastMoveTick = -1, MoveStartTick = -1, LastStrikeTick = -1 });
            return id;
        }

        /// <summary>Use the shared spatial index without inserting a negative faction into player arrays.</summary>
        private void CollectNeutralNeighbors(Position point,int radius)
        {
            if (useSpatialGrid) { grid.CollectWithin(units,point,radius,neutralNearby); return; }
            neutralNearby.Clear();
            long limit = (long)radius*radius;
            for (int i = 0; i < units.Count; i++) if (units[i].OnField && units[i].Position.DistanceSquared(point) <= limit) neutralNearby.Add(i);
        }

        /// <summary>Exclude held, hidden and non-land units from provisional neutral land combat.</summary>
        private static bool NeutralLandTarget(UnitState unit) => unit.OnField && !unit.RitualHidden &&
            !IsWaterUnit(unit.ClassId) && !IsFlyingAnimal(unit.ClassId) && unit.ClassId != ClassicUnitClass.Legacy;

        /// <summary>Find the nearest legal hostile using stable identity ties; neutral tents oppose active players.</summary>
        private int FindCampEnemy(Position point,int radius,int owner,Position campCenter)
        {
            CollectNeutralNeighbors(point,radius);
            int target = -1; long best = long.MaxValue;
            foreach (int slot in neutralNearby)
            {
                var unit = units[slot];
                if (!NeutralLandTarget(unit) || IsEliminated(unit.Faction) || owner >= 0 && !IsHostile(owner,unit.Faction) ||
                    unit.Position.DistanceSquared(campCenter) > (long)radius*radius) continue;
                long distance = unit.Position.DistanceSquared(point);
                if (distance < best || distance == best && unit.Id < target) { best = distance; target = unit.Id; }
            }
            return target;
        }

        /// <summary>Provisional retaliation through existing typed damage and cooldown; ordinary player attacks retain priority.</summary>
        private int NeutralRetaliation(Position point,ClassicUnitClass kind,int owner,int health,int defenderLevel=1)
        {
            // No supported class currently has a land range beyond this bound.
            CollectNeutralNeighbors(point,500*ReferenceScale);
            int total = 0;
            foreach (int slot in neutralNearby)
            {
                UnitState unit = units[slot];
                if (!NeutralLandTarget(unit) || owner >= 0 && !IsHostile(unit.Faction,owner) || unit.Cooldown != 0 || unit.AttackWindup != 0 ||
                    unit.TargetId >= 0 || IsEliminated(unit.Faction) || !ClassicCombat.CanAttack(unit.ClassId) || IsChannelingRitual(unit.Id) ||
                    unit.TacticalMode == TacticalOrderMode.Move || unit.TacticalMode == TacticalOrderMode.AttackTarget ||
                    captureOrders.ContainsKey(unit.Id) || structureAttacks.ContainsKey(unit.Id) ||
                    (Fog != null && Fog.At(unit.Faction,point) != FogState.Visible)) continue;
                int range = GetUnitSpec(unit).Range;
                if (unit.Position.DistanceSquared(point) > (long)range*range ||
                    unit.TacticalMode == TacticalOrderMode.StandGround && unit.TacticalDestination.DistanceSquared(point) > (long)Math.Max(range,GuardRadiusForWorld)*Math.Max(range,GuardRadiusForWorld)) continue;
                var defender = new UnitState { ClassId = kind };
                total += ClassicCombat.EquippedDamage(unit,defender,EffectiveLevel(unit),defenderLevel,BloodlustActive);
                if (arrowVisuals != null && CanSeeUnit(0,unit) && TryArrowKind(unit.ClassId,out var arrowKind))
                    RecordArrowVisual(unit.Position,point,arrowKind);
                unit.Cooldown = ClassicCombat.PeriodFor(unit.ClassId);
                units[slot] = unit;
                if (total >= health) break;
            }
            return total;
        }

        /// <summary>Advance tent rosters once per second and independent field troops every tick.</summary>
        private void AdvanceTeutonCamps()
        {
            PruneTeutonCasualties();
            int sight = ClassicUnitCatalog.ReferenceDistance(ClassicTeutonCamp.Sight,NativePlan!=null);
            for (int index = 0; index < teutonCamps.Count; index++)
            {
                var camp = teutonCamps[index];
                int owner = camp.Roster.Owner;
                if (Tick % TicksPerSecond == 0)
                {
                    for (int i = camp.Troops.Count-1; i >= 0; i--) if (!camp.Troops[i].Alive)
                    { camp.Roster.Retire(camp.Troops[i].Id); camp.Troops.RemoveAt(i); }
                    int enemy = FindCampEnemy(camp.Position,sight,owner,camp.Position);
                    if (enemy >= 0 && TryGetUnit(enemy,out UnitState invader) && camp.Roster.Count == 0)
                    {
                        CollectNeutralNeighbors(camp.Position,sight);
                        bool friendly = false;
                        foreach (int slot in neutralNearby) if (units[slot].Faction == owner && NeutralLandTarget(units[slot]) && ClassicCombat.CanAttack(units[slot].ClassId)) { friendly = true; break; }
                        camp.Roster.TryCapture(invader.Faction,friendly);
                    }
                    owner = camp.Roster.Owner;
                    camp.Roster.AdvanceSecond(() => SpawnCampTroop(camp,index));
                    if (FindCampEnemy(camp.Position,sight,owner,camp.Position) >= 0)
                    {
                        int id;
                        while ((id = camp.Roster.DeployNext()) >= 0)
                            for (int i = 0; i < camp.Troops.Count; i++) if (camp.Troops[i].Id == id)
                            { var troop = camp.Troops[i]; troop.Outside = true; camp.Troops[i] = troop; break; }
                    }
                    if (Tick % (ClassicTeutonCamp.FeedingIntervalSeconds*TicksPerSecond) == 0)
                        for (int i = 0; i < camp.Troops.Count; i++) if (!camp.Troops[i].Outside)
                        { var troop = camp.Troops[i]; troop.Food = ClassicTeutonCamp.InsideFood; camp.Troops[i] = troop; }
                }
                for (int i = 0; i < camp.Troops.Count; i++)
                {
                    var troop = camp.Troops[i]; if (!troop.Alive || !troop.Outside) continue;
                    troop.Health = Math.Max(0,troop.Health-NeutralRetaliation(troop.Position,troop.ClassId,owner,troop.Health));
                    if (!troop.Alive)
                    {
                        RecordTeutonCasualty(index,troop,owner);
                        camp.Troops[i] = troop;
                        continue;
                    }
                    int enemy = troop.Position.DistanceSquared(camp.Position) <= (long)sight*sight ? FindCampEnemy(troop.Position,sight,owner,camp.Position) : -1;
                    Position goal = camp.Position;
                    if (enemy >= 0 && TryGetUnit(enemy,out UnitState target) && target.Position.DistanceSquared(camp.Position) <= (long)sight*sight)
                    {
                        var spec = ClassicUnitCatalog.Spec(troop.ClassId,NativePlan != null);
                        if (troop.Position.DistanceSquared(target.Position) <= (long)spec.Range*spec.Range)
                        {
                            if (Tick >= troop.NextStrikeTick)
                            {
                                var attacker = new UnitState { ClassId = troop.ClassId };
                                if (arrowVisuals != null && CanSeeUnit(0,target) && TryArrowKind(troop.ClassId,out var arrowKind))
                                    RecordArrowVisual(troop.Position,target.Position,arrowKind);
                                DamageItemTarget(target.Id,ClassicCombat.EquippedDamage(attacker,target,1,EffectiveLevel(target),BloodlustActive));
                                troop.NextStrikeTick = Tick+ClassicCombat.PeriodFor(troop.ClassId);
                                troop.LastStrikeTick = Tick;
                                troop.Facing = new Position(target.Position.X-troop.Position.X,target.Position.Z-troop.Position.Z);
                            }
                            camp.Troops[i] = troop; continue;
                        }
                        goal = target.Position;
                    }
                    Position next = MovementKernel.Advance(new MovementInput { From = troop.Position, To = goal, Speed = ClassicUnitCatalog.Spec(troop.ClassId,NativePlan != null).Speed });
                    if (navigation == null || navigation.HasDirectRoute(troop.Position,next,8))
                    {
                        if (!next.Equals(troop.Position))
                        {
                            troop.Facing = new Position(next.X-troop.Position.X,next.Z-troop.Position.Z);
                            if (troop.LastMoveTick < 0 || troop.LastMoveTick != Tick-1) troop.MoveStartTick = Tick;
                            troop.LastMoveTick = Tick;
                        }
                        troop.Position = next;
                    }
                    if (goal.Equals(camp.Position) && troop.Position.Equals(camp.Position))
                    { camp.Roster.Return(troop.Id); troop.Outside = false; }
                    camp.Troops[i] = troop;
                }
            }
        }
    }
}
