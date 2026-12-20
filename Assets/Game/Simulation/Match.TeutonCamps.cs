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
        // Independent disaster troops do not consume regular tent roster slots.
        public bool Uprising;
        internal int RaidSite;
        internal Position RaidApproach, RaidHome;
        internal Position PatrolExit;
        internal NavigationGrid.RouteHint RaidRoute;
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
        // Camp-local IDs remain in the source roster until the corresponding ordinary unit dies.
        private readonly Dictionary<int,(int Camp,int Troop)> commandedTeutons =
            new Dictionary<int,(int Camp,int Troop)>();
        public int TeutonCampCount => teutonCamps.Count;
        private int[] uprisingPresence;
        private readonly List<TeutonCampState> campSightSources=new List<TeutonCampState>();

        /// <summary>Collect current owned camp sight on the same deterministic fog refresh as ordinary sources.</summary>
        private void RefreshClassicFog()
        {
            campSightSources.Clear();
            if (ClassicRules)
                for (int i=0;i<teutonCamps.Count;i++)
                    if (ValidPlayer(teutonCamps[i].Roster.Owner)) campSightSources.Add(TeutonCampAt(i));
            Fog.Refresh(units,settlements,structures,SharedSightMasks(),scoutSight,
                NativePlan!=null?nativeUnitVisualClasses:null,watchTick:ClassicRules?Tick:-1,camps:campSightSources);
        }

        /// <summary>Count living independent disaster troops for diagnostics, excluding ordinary patrols.</summary>
        public int TeutonUprisingCount
        {
            get
            {
                int count = 0;
                foreach (var camp in teutonCamps)
                    foreach (var troop in camp.Troops)
                        if (troop.Uprising && troop.Alive) count++;
                return count;
            }
        }
        private const int MaxTeutonCasualties = 4096;
        private readonly List<TeutonCasualty> teutonCasualties = new List<TeutonCasualty>();

        /// <summary>Presentation only; casualties never occupy the active troop roster.</summary>
        public int TeutonCasualtyCount => teutonCasualties.Count;
        public long TeutonCasualtyVisualDropped { get; private set; }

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
            {
                teutonCasualties.RemoveAt(0);
                TeutonCasualtyVisualDropped++;
            }
            teutonCasualties.Add(new TeutonCasualty(camp,troop,owner,Tick));
            RecordNeutralAudio(troop.ClassId,troop.Position,death:true);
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

        /// <summary>Read the original camp identity of an ordinary player-commanded Teuton.</summary>
        public bool TryGetTeutonCampOrigin(int id,out int camp,out int troop)
        {
            if (commandedTeutons.TryGetValue(id,out var origin))
            { camp=origin.Camp; troop=origin.Troop; return true; }
            camp=troop=-1; return false;
        }

        /// <summary>Queue release of a selected sheltered class (Legacy means all) from an owned camp.</summary>
        public bool QueueTeutonCampExit(int faction,int camp,ClassicUnitClass kind,Position destination)
        {
            if (!ClassicRules || benchmark || Result!=MatchResult.Running || !ValidPlayer(faction) ||
                IsEliminated(faction) || (uint)camp>=(uint)teutonCamps.Count ||
                teutonCamps[camp].Roster.Owner!=faction || !World.Contains(destination) ||
                !TryCampExit(teutonCamps[camp].Position,out var exit) ||
                navigation!=null && (!navigation.IsWalkable(destination) || !navigation.AreStaticallyConnected(exit,destination)))
                return false;
            var ids=new List<int>();
            var runtime=teutonCamps[camp];
            foreach (var troop in runtime.Troops)
                if (troop.Alive && !troop.Outside && !troop.Uprising && runtime.Roster.CanCommand(troop.Id) &&
                    (kind==ClassicUnitClass.Legacy || kind==troop.ClassId)) ids.Add(troop.Id);
            if (ids.Count==0) return false;
            orders.Add(new Order { Kind=OrderKind.TeutonRelease,Faction=faction,SettlementId=camp,
                Members=ids.ToArray(),Destination=destination });
            return true;
        }

        /// <summary>Revalidate ownership and access, then transfer each admitted sheltered troop exactly once.</summary>
        private void ApplyTeutonCampExit(Order order)
        {
            int index=order.SettlementId;
            if (!ValidPlayer(order.Faction) || IsEliminated(order.Faction) ||
                (uint)index>=(uint)teutonCamps.Count || order.Members==null) return;
            var camp=teutonCamps[index];
            if (camp.Roster.Owner!=order.Faction || !TryCampExit(camp.Position,out var exit) ||
                navigation!=null && (!navigation.IsWalkable(order.Destination) ||
                    !navigation.AreStaticallyConnected(exit,order.Destination))) return;
            var wanted=new HashSet<int>(order.Members);
            var released=new List<int>();
            for (int i=0;i<camp.Troops.Count;)
            {
                var troop=camp.Troops[i];
                if (!wanted.Contains(troop.Id) || !troop.Alive || troop.Outside || troop.Uprising ||
                    !camp.Roster.CanCommand(troop.Id)) { i++; continue; }
                int id=nextUnitId;
                if (!Spawn(order.Faction,ClassicUnitCatalog.Get(troop.ClassId).Archetype,exit,troop.ClassId))
                { i++; continue; }
                // The roster and local list are mutated only after successful ordinary-unit creation.
                camp.Roster.MarkCommanded(troop.Id);
                int slot=unitSlots[id];
                var unit=units[slot];
                unit.Health=troop.Health; unit.Food=troop.Food;
                unit.Cooldown=Math.Max(0,troop.NextStrikeTick-Tick);
                units[slot]=unit;
                commandedTeutons.Add(id,(index,troop.Id));
                released.Add(id);
                camp.Troops.RemoveAt(i);
            }
            if (released.Count>0) MoveReleasedGarrison(released,order.Destination);
        }

        /// <summary>Retire the linked camp roster identity when its ordinary unit dies.</summary>
        private void RetireCommandedTeuton(int id)
        {
            if (!commandedTeutons.TryGetValue(id,out var origin)) return;
            teutonCamps[origin.Camp].Roster.Retire(origin.Troop);
            commandedTeutons.Remove(id);
        }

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
            int size = World.HalfWidth <= (UsesGeneratedSettlementLayout?72000:48000) ? 8192 : World.HalfWidth <= 96000 ? 16384 : 32768;
            int target = size == 8192 ? 1 : size == 16384 ? 3 + (int)(NextPlacementRandom(ref random) % 5) : 3 * PlayerCount;
            int buffer = UsesGeneratedSettlementLayout && World.HalfWidth >= 192000 ? 9 : 1;
            long featureGap = (buffer + 2L) * 2000;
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
                foreach (var site in settlements) if (site.Position.DistanceSquared(point) < 14000L*14000 || UsesGeneratedSettlementLayout && GeneratedSettlementLayout.WithinPad(site.Position,site.Kind,point,buffer)) { clear = false; break; }
                if (!clear) continue;
                foreach (var structure in structures) if (structure.Alive && structure.Position.DistanceSquared(point) < 4000L*4000) { clear = false; break; }
                if (!clear) continue;
                foreach (var cave in caves) if (cave.Position.DistanceSquared(point) < featureGap*featureGap) { clear = false; break; }
                if (!clear) continue;
                foreach (var ruin in ruins) if (ruin.Position.DistanceSquared(point) < featureGap*featureGap) { clear = false; break; }
                if (UsesGeneratedSettlementLayout)
                {
                    foreach (var landmark in stonehengeSites)
                        if (landmark.DistanceSquared(point) < featureGap*featureGap) { clear=false; break; }
                }
                else if (HasStonehenge && StonehengePosition.DistanceSquared(point) < featureGap*featureGap) continue;
                if (!clear) continue;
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
                LastMoveTick = -1, MoveStartTick = -1, LastStrikeTick = -1, RaidSite = -1 });
            return id;
        }

        /// <summary>Spawn an independent neutral horde at each existing tent, only at ritual completion.
        /// The native count scope is unknown; cap living disaster troops per tent at the source count.
        /// </summary>
        private void LaunchTeutonUprising()
        {
            for (int index = 0; index < teutonCamps.Count; index++)
            {
                var camp = teutonCamps[index];
                int livingRaiders = 0;
                foreach (var troop in camp.Troops)
                    if (troop.Uprising && troop.Alive) livingRaiders++;
                // Authored tent artwork can occupy a blocked cell. Use a nearby free exit,
                // never clear native passability bits or put a field raider into a blocked cell.
                if (!TryCampExit(camp.Position,out Position exit)) continue;
                for (int i = livingRaiders; i < ClassicGlobalRituals.TeutonDisasterCount; i++)
                {
                    SpawnCampTroop(camp,index);
                    int slot = camp.Troops.Count-1;
                    var troop = camp.Troops[slot];
                    troop.Outside = troop.Uprising = true;
                    troop.Position = troop.RaidHome = exit;
                    camp.Troops[slot] = troop;
                }
            }
        }

        /// <summary>Resolve a free departure/return point without changing the source collision mask.</summary>
        private bool TryCampExit(Position center,out Position exit)
        {
            exit = center;
            return navigation == null || navigation.IsWalkable(center) ||
                TryNativePlacement(center,center,ClassicCaptureRadius,out exit);
        }

        /// <summary>Choose the closest reachable player-owned settlement, with stable site-index ties.</summary>
        private void ChooseUprisingTarget(ref TeutonTroopState troop)
        {
            troop.RaidSite = -1; troop.RaidRoute = default;
            long best = long.MaxValue;
            for (int site = 0; site < settlements.Count; site++)
            {
                var settlement = settlements[site];
                if (!ValidPlayer(settlement.Owner) || IsEliminated(settlement.Owner)) continue;
                long distance = troop.Position.DistanceSquared(settlement.Position);
                if (distance >= best || !TryCaptureApproach(troop.Position,site,out var approach,useOutpostPerimeter:false)) continue;
                if (navigation != null && (!navigation.IsWalkable(approach) ||
                    !navigation.AreStaticallyConnected(troop.Position,approach)))
                {
                    if (NativePlan != null || !TryNativePlacement(settlement.Position,troop.Position,
                        ClassicCaptureRadius,out approach,troop.Position)) continue;
                }
                best = distance; troop.RaidSite = site; troop.RaidApproach = approach;
            }
        }

        /// <summary>Move through the shared bounded navigation budget without altering source collision masks.</summary>
        private void MoveCampTroop(ref TeutonTroopState troop,Position goal,int campIndex)
        {
            int speed = ClassicUnitCatalog.Spec(troop.ClassId,NativePlan != null).Speed;
            Position waypoint = goal;
            if (navigation != null)
            {
                if (!navigation.TryGetWaypointForTick(troop.Position,goal,
                    unchecked(campIndex*65537+troop.Id),ref troop.RaidRoute,out waypoint,out _,true)) return;
                speed = navigation.ScaleSpeed(troop.Position,speed);
            }
            Position next = MovementKernel.Advance(new MovementInput { From=troop.Position, To=waypoint, Speed=speed });
            if (next.Equals(troop.Position) || navigation != null && !navigation.CanTraverse(troop.Position,next)) return;
            troop.Facing = new Position(next.X-troop.Position.X,next.Z-troop.Position.Z);
            if (troop.LastMoveTick != Tick-1 || troop.LastMoveTick < 0) troop.MoveStartTick = Tick;
            troop.LastMoveTick = Tick; troop.Position = next;
        }

        /// <summary>Advance a neutral raider outside the normal patrol leash; attack defenders before claiming a site.</summary>
        private void AdvanceUprisingTroop(ref TeutonTroopState troop,int campIndex,int sight)
        {
            if (troop.RaidSite < 0 || !ValidPlayer(settlements[troop.RaidSite].Owner) ||
                IsEliminated(settlements[troop.RaidSite].Owner) ||
                navigation != null && !navigation.IsWalkable(troop.RaidApproach))
            {
                // Spread potentially expensive target searches across the second.
                troop.RaidSite = -1;
                if (Tick % TicksPerSecond == troop.Id % TicksPerSecond)
                    ChooseUprisingTarget(ref troop);
            }
            if (troop.RaidSite < 0)
            {
                // No reachable owned site: return and wait for a later target; do not generate replacements.
                MoveCampTroop(ref troop,troop.RaidHome,campIndex);
                return;
            }
            var site = settlements[troop.RaidSite];
            var spec = ClassicUnitCatalog.Spec(troop.ClassId,NativePlan != null);
            int enemy = FindCampEnemy(troop.Position,spec.Range,-1,troop.Position,requireDirect:true);
            if (enemy < 0) enemy = FindCampEnemy(troop.Position,sight,-1,troop.Position);
            if (enemy >= 0 && TryGetUnit(enemy,out var target) &&
                troop.Position.DistanceSquared(target.Position) <= (long)spec.Range*spec.Range &&
                (navigation == null || navigation.HasDirectRoute(troop.Position,target.Position)))
            {
                if (Tick >= troop.NextStrikeTick)
                {
                    var attacker = new UnitState { ClassId=troop.ClassId };
                    RecordNeutralStrike(troop.ClassId,troop.Position,target);
                    DamageItemTarget(target.Id,ClassicCombat.EquippedDamage(attacker,target,1,EffectiveLevel(target),BloodlustActive),hostileNeutral:true);
                    troop.NextStrikeTick = Tick+ClassicCombat.PeriodFor(troop.ClassId);
                    troop.LastStrikeTick = Tick;
                    troop.Facing = new Position(target.Position.X-troop.Position.X,target.Position.Z-troop.Position.Z);
                }
                return;
            }
            if (enemy >= 0 && TryGetUnit(enemy,out var defender) &&
                defender.Position.DistanceSquared(site.Position) <= (long)ClassicCaptureRadius*ClassicCaptureRadius &&
                (navigation == null || navigation.IsWalkable(defender.Position) &&
                 navigation.AreStaticallyConnected(troop.Position,defender.Position)))
            {
                MoveCampTroop(ref troop,defender.Position,campIndex);
                return;
            }
            if (troop.Position.DistanceSquared(site.Position) <= (long)ClassicCaptureRadius*ClassicCaptureRadius &&
                (navigation == null || navigation.HasDirectRoute(troop.Position,troop.RaidApproach)))
            {
                if (OutpostNeedsWeakening(troop.RaidSite))
                {
                    if (Tick >= troop.NextStrikeTick)
                    {
                        DamageStructure(SettlementCenterAt(troop.RaidSite),Math.Max(1,ClassicUnitCatalog.Get(troop.ClassId).MaxAttack));
                        RecordNeutralAudio(troop.ClassId,troop.Position);
                        troop.NextStrikeTick = Tick+ClassicCombat.PeriodFor(troop.ClassId);
                        troop.LastStrikeTick = Tick;
                        troop.Facing = new Position(site.Position.X-troop.Position.X,site.Position.Z-troop.Position.Z);
                    }
                }
                else
                    uprisingPresence[troop.RaidSite]++;
                return;
            }
            MoveCampTroop(ref troop,troop.RaidApproach,campIndex);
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
        private int FindCampEnemy(Position point,int radius,int owner,Position campCenter,bool requireDirect=false)
        {
            CollectNeutralNeighbors(point,radius);
            int target = -1; long best = long.MaxValue;
            foreach (int slot in neutralNearby)
            {
                var unit = units[slot];
                if (!NeutralLandTarget(unit) || IsEliminated(unit.Faction) || owner >= 0 && !IsHostile(owner,unit.Faction) ||
                    unit.Position.DistanceSquared(campCenter) > (long)radius*radius ||
                    requireDirect && !NeutralDirectRoute(point,unit.Position)) continue;
                long distance = unit.Position.DistanceSquared(point);
                if (distance < best || distance == best && unit.Id < target) { best = distance; target = unit.Id; }
            }
            return target;
        }

        /// <summary>Respect current land collision, including closed gates, for independent combat.</summary>
        private bool NeutralDirectRoute(Position from,Position to) =>
            navigation == null || navigation.HasDirectRoute(from,to);

        /// <summary>Record visible neutral attacks without leaking a hidden shooter through projectiles.</summary>
        private void RecordNeutralStrike(ClassicUnitClass kind,Position from,UnitState target,string sourceClass=null)
        {
            RecordNeutralAudio(kind,from,sourceClass);
            if (arrowVisuals != null && CanSeeUnit(0,target) &&
                (Fog == null || Fog.At(0,from) == FogState.Visible) && TryArrowKind(kind,out var arrowKind))
                RecordArrowVisual(from,target.Position,arrowKind);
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
                    unit.TargetId >= 0 || neutralAttackOrders.ContainsKey(unit.Id) || IsEliminated(unit.Faction) || !ClassicCombat.CanAttack(unit.ClassId) || IsChannelingRitual(unit.Id) ||
                    unit.TacticalMode == TacticalOrderMode.Move || unit.TacticalMode == TacticalOrderMode.AttackTarget ||
                    unit.TacticalMode == TacticalOrderMode.Engage ||
                    captureOrders.ContainsKey(unit.Id) || structureAttacks.ContainsKey(unit.Id) ||
                    (Fog != null && Fog.At(unit.Faction,point) != FogState.Visible)) continue;
                int range = GetUnitSpec(unit).Range;
                if (unit.Position.DistanceSquared(point) > (long)range*range || !NeutralDirectRoute(unit.Position,point) ||
                    unit.TacticalMode == TacticalOrderMode.StandGround && unit.TacticalDestination.DistanceSquared(point) > (long)Math.Max(range,GuardRadiusForWorld)*Math.Max(range,GuardRadiusForWorld)) continue;
                var defender = new UnitState { ClassId = kind };
                int hit=ClassicCombat.EquippedDamage(unit,defender,EffectiveLevel(unit),defenderLevel,BloodlustActive);
                int actual=Math.Min(Math.Max(0,health-total),hit);
                total += hit;
                if (arrowVisuals != null && CanSeeUnit(0,unit) &&
                    (Fog == null || Fog.At(0,point) == FogState.Visible) && TryArrowKind(unit.ClassId,out var arrowKind))
                    RecordArrowVisual(unit.Position,point,arrowKind);
                RecordClassicAttackAudio(unit);
                unit.Cooldown = ClassicCombat.PeriodFor(unit.ClassId);
                units[slot] = unit;
                RewardNeutralDamage(slot,actual,total>=health,defenderLevel);
                if (total >= health) break;
            }
            return total;
        }

        /// <summary>Advance tent rosters once per second and independent field troops every tick.</summary>
        private void AdvanceTeutonCamps()
        {
            PruneTeutonCasualties();
            if (uprisingPresence != null) Array.Clear(uprisingPresence,0,uprisingPresence.Length);
            int sight = ClassicUnitCatalog.ReferenceDistance(ClassicTeutonCamp.Sight,NativePlan!=null);
            for (int index = 0; index < teutonCamps.Count; index++)
            {
                var camp = teutonCamps[index];
                int owner = camp.Roster.Owner;
                if (Tick % TicksPerSecond == 0)
                {
                    for (int i = camp.Troops.Count-1; i >= 0; i--) if (!camp.Troops[i].Alive)
                    { if (!camp.Troops[i].Uprising) camp.Roster.Retire(camp.Troops[i].Id); camp.Troops.RemoveAt(i); }
                    int enemy = FindCampEnemy(camp.Position,sight,owner,camp.Position);
                    if (enemy >= 0 && TryGetUnit(enemy,out UnitState invader) && camp.Roster.AutomaticCount == 0)
                    {
                        CollectNeutralNeighbors(camp.Position,sight);
                        bool friendly = false;
                        foreach (int slot in neutralNearby) if (units[slot].Faction == owner && NeutralLandTarget(units[slot]) && ClassicCombat.CanAttack(units[slot].ClassId)) { friendly = true; break; }
                        camp.Roster.TryCapture(invader.Faction,friendly);
                    }
                    owner = camp.Roster.Owner;
                    camp.Roster.AdvanceSecond(() => SpawnCampTroop(camp,index));
                    if (FindCampEnemy(camp.Position,sight,owner,camp.Position) >= 0 &&
                        TryCampExit(camp.Position,out Position exit))
                    {
                        int id;
                        while ((id = camp.Roster.DeployNext()) >= 0)
                            for (int i = 0; i < camp.Troops.Count; i++) if (camp.Troops[i].Id == id)
                            {
                                var troop = camp.Troops[i];
                                troop.Outside = true; troop.Position = troop.PatrolExit = exit;
                                troop.RaidRoute = default;
                                camp.Troops[i] = troop; break;
                            }
                    }
                    if (Tick % (ClassicTeutonCamp.FeedingIntervalSeconds*TicksPerSecond) == 0)
                        for (int i = 0; i < camp.Troops.Count; i++) if (!camp.Troops[i].Outside)
                        { var troop = camp.Troops[i]; troop.Food = ClassicTeutonCamp.InsideFood; camp.Troops[i] = troop; }
                }
                for (int i = 0; i < camp.Troops.Count; i++)
                {
                    var troop = camp.Troops[i]; if (!troop.Alive || !troop.Outside) continue;
                    int troopOwner = troop.Uprising ? -1 : owner;
                    troop.Health = Math.Max(0,troop.Health-NeutralRetaliation(troop.Position,troop.ClassId,troopOwner,troop.Health));
                    if (!troop.Alive)
                    {
                        RecordTeutonCasualty(index,troop,troopOwner);
                        camp.Troops[i] = troop;
                        continue;
                    }
                    if (troop.Uprising)
                    {
                        if (uprisingPresence == null) uprisingPresence = new int[settlements.Count];
                        AdvanceUprisingTroop(ref troop,index,sight);
                        camp.Troops[i] = troop;
                        continue;
                    }
                    int enemy = troop.Position.DistanceSquared(camp.Position) <= (long)sight*sight ? FindCampEnemy(troop.Position,sight,owner,camp.Position) : -1;
                    if (navigation != null && !navigation.IsWalkable(troop.PatrolExit) &&
                        TryCampExit(camp.Position,out Position replacement))
                        troop.PatrolExit = replacement;
                    Position goal = troop.PatrolExit;
                    if (enemy >= 0 && TryGetUnit(enemy,out UnitState target) && target.Position.DistanceSquared(camp.Position) <= (long)sight*sight)
                    {
                        var spec = ClassicUnitCatalog.Spec(troop.ClassId,NativePlan != null);
                        if (troop.Position.DistanceSquared(target.Position) <= (long)spec.Range*spec.Range &&
                            NeutralDirectRoute(troop.Position,target.Position))
                        {
                            if (Tick >= troop.NextStrikeTick)
                            {
                                var attacker = new UnitState { ClassId = troop.ClassId };
                                RecordNeutralStrike(troop.ClassId,troop.Position,target);
                                DamageItemTarget(target.Id,ClassicCombat.EquippedDamage(attacker,target,1,EffectiveLevel(target),BloodlustActive),owner,hostileNeutral:owner<0);
                                troop.NextStrikeTick = Tick+ClassicCombat.PeriodFor(troop.ClassId);
                                troop.LastStrikeTick = Tick;
                                troop.Facing = new Position(target.Position.X-troop.Position.X,target.Position.Z-troop.Position.Z);
                            }
                            camp.Troops[i] = troop; continue;
                        }
                        if (navigation == null || navigation.IsWalkable(target.Position) &&
                            navigation.AreStaticallyConnected(troop.Position,target.Position))
                            goal = target.Position;
                    }
                    MoveCampTroop(ref troop,goal,index);
                    if (goal.Equals(troop.PatrolExit) && troop.Position.Equals(troop.PatrolExit))
                    {
                        camp.Roster.Return(troop.Id); troop.Outside = false;
                        troop.Position = camp.Position; troop.RaidRoute = default;
                    }
                    camp.Troops[i] = troop;
                }
            }
        }
    }
}
