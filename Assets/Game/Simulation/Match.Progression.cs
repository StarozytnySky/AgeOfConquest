using System;
using System.Collections.Generic;

namespace Aoc.Simulation
{
    /// <summary>Source-declared projectile art, independent of combat damage.</summary>
    public enum ClassicArrowKind { Arrow, FireArrow }

    /// <summary>A committed bow attack recorded for presentation only; never used to resolve damage.</summary>
    public readonly struct ClassicArrowVisual
    {
        public readonly Position Origin, Target;
        public readonly int Tick;
        public readonly ClassicArrowKind Kind;
        /// <summary>Capture immutable positions and source projectile kind at the existing attack action tick.</summary>
        public ClassicArrowVisual(Position origin, Position target, int tick, ClassicArrowKind kind = ClassicArrowKind.Arrow)
        { Origin = origin; Target = target; Tick = tick; Kind = kind; }
    }

    /// <summary>Presentation-only feedback with stable atlas order, not a damage command.</summary>
    public enum ClassicWorldEffectKind { Heal, Teach, SiegeExplosion, Damage1, Damage2, Lightning, Lightning2, Lightning3, CatapultDestroyed }

    public readonly struct ClassicWorldEffect
    {
        public readonly Position Position, Facing;
        public readonly int Tick, Owner;
        public readonly ClassicWorldEffectKind Kind;
        public ClassicWorldEffect(Position position, int tick, ClassicWorldEffectKind kind, int owner = -1, Position facing = default)
        { Position = position; Tick = tick; Kind = kind; Owner = owner; Facing = facing; }
    }

    public sealed partial class Match
    {
        // All scratch data uses dense slots only until retirement. Persistent history uses stable IDs.
        private struct DirectHit { public int Attacker, Defender, Damage, HealthBefore; public bool Melee; }
        private readonly List<DirectHit> classicHits = new List<DirectHit>(128);
        private readonly List<int> touchedDamageSlots = new List<int>(128);
        private readonly Dictionary<int, List<int>> firstStrikeHistory = new Dictionary<int, List<int>>();
        internal const int DefensiveHistoryLimit = 64;
        private int[] retaliationDamage, healing, killerSlot, killerDamage;
        private readonly List<int> activeTraining = new List<int>();
        // Original Arrow1 clip lasts 495ms; its use as a cosmetic travel duration is provisional.
        public const int ArrowVisualDurationTicks = 10;
        public const int FireArrowVisualDurationTicks = 11;
        public const int ArrowVisualCapacity = 8192;

        /// <summary>Round the source clip lengths up to simulation ticks; this is not physical flight time.</summary>
        public static int ArrowPresentationTicks(ClassicArrowKind kind) =>
            kind == ClassicArrowKind.FireArrow ? FireArrowVisualDurationTicks : ArrowVisualDurationTicks;

        /// <summary>Choose a stable cosmetic variant; native variant-selection rules are unknown.</summary>
        public static int ArrowPresentationVariant(ClassicArrowVisual shot)
        {
            if (shot.Kind == ClassicArrowKind.FireArrow) return 3;
            uint key = unchecked((uint)shot.Origin.X*73856093u ^ (uint)shot.Origin.Z*19349663u ^
                (uint)shot.Target.X*83492791u ^ (uint)shot.Target.Z*2654435761u ^ (uint)shot.Tick);
            return (int)(key % 3u);
        }
        private ClassicArrowVisual[] arrowVisuals;
        private int arrowVisualHead, arrowVisualCount;
        public int ArrowVisualCount => arrowVisualCount;
        public long ArrowVisualDropped { get; private set; }

        /// <summary>Enable bounded presentation history only for an active tactical renderer.</summary>
        public void SetArrowPresentation(bool enabled)
        {
            if (enabled)
            {
                if (arrowVisuals == null) arrowVisuals = new ClassicArrowVisual[ArrowVisualCapacity];
                return;
            }
            arrowVisuals = null;
            arrowVisualHead = arrowVisualCount = 0;
            ArrowVisualDropped = 0;
        }

        /// <summary>Read the current chronological presentation history without exposing its storage.</summary>
        public ClassicArrowVisual ArrowVisualAt(int index)
        {
            if ((uint)index >= (uint)arrowVisualCount) throw new ArgumentOutOfRangeException(nameof(index));
            return arrowVisuals[(arrowVisualHead + index) % ArrowVisualCapacity];
        }

        /// <summary>Discard expired traces without affecting the authoritative simulation.</summary>
        private void PruneArrowVisuals()
        {
            while (arrowVisualCount > 0 &&
                (long)Tick-arrowVisuals[arrowVisualHead].Tick >= FireArrowVisualDurationTicks)
            {
                arrowVisualHead = (arrowVisualHead + 1) % ArrowVisualCapacity;
                arrowVisualCount--;
            }
            // Only the oldest tick can contain a mix of expired ordinary and still-live fire traces.
            if (arrowVisualCount == 0 || (long)Tick-arrowVisuals[arrowVisualHead].Tick < ArrowVisualDurationTicks) return;
            int keep = 0;
            for (int i=0;i<arrowVisualCount;i++)
            {
                var shot = arrowVisuals[(arrowVisualHead+i)%ArrowVisualCapacity];
                if ((long)Tick-shot.Tick >= ArrowPresentationTicks(shot.Kind)) continue;
                arrowVisuals[(arrowVisualHead+keep++)%ArrowVisualCapacity] = shot;
            }
            arrowVisualCount = keep;
        }

        /// <summary>Resolve the projectile_class declared by the original unit class XML.</summary>
        internal static bool TryArrowKind(ClassicUnitClass attacker, out ClassicArrowKind kind)
        {
            kind = attacker == ClassicUnitClass.ShipL ? ClassicArrowKind.FireArrow : ClassicArrowKind.Arrow;
            return attacker == ClassicUnitClass.GArcher || attacker == ClassicUnitClass.RArcher ||
                attacker == ClassicUnitClass.TeutonArcher || attacker == ClassicUnitClass.ShipL;
        }

        /// <summary>Ranged inherits building_projectile_class=Fire_Arrow from the source class.</summary>
        internal static bool TryBuildingArrowKind(ClassicUnitClass attacker, out ClassicArrowKind kind)
        {
            bool ranged = TryArrowKind(attacker,out kind);
            if (ranged) kind = ClassicArrowKind.FireArrow;
            return ranged;
        }

        /// <summary>Record a unit strike only if both participants are visible to the tactical viewer.</summary>
        private void RecordArrowVisual(UnitState attacker, UnitState target)
        {
            if (arrowVisuals == null || !TryArrowKind(attacker.ClassId,out var kind) ||
                !CanSeeUnit(0,attacker) || !CanSeeUnit(0,target)) return;
            RecordArrowVisual(attacker.Position,target.Position,kind);
        }

        /// <summary>Record a visible fixed-endpoint trace, including attacks from non-unit sources.</summary>
        private void RecordArrowVisual(Position origin, Position target, ClassicArrowKind kind)
        {
            if (arrowVisuals == null || Fog != null &&
                (Fog.At(0,origin) != FogState.Visible || Fog.At(0,target) != FogState.Visible)) return;
            if (arrowVisualCount == ArrowVisualCapacity)
            {
                ArrowVisualDropped++;
                arrowVisualHead = (arrowVisualHead + 1) % ArrowVisualCapacity;
                arrowVisualCount--;
            }
            arrowVisuals[(arrowVisualHead + arrowVisualCount) % ArrowVisualCapacity] =
                new ClassicArrowVisual(origin,target,Tick,kind);
            arrowVisualCount++;
        }

        public const int WorldEffectCapacity = 4096;
        // Longest optional impact layer is 3200 ms; retain a bounded four-second window.
        public const int WorldEffectRetentionTicks = 4 * TicksPerSecond;
        private ClassicWorldEffect[] worldEffects;
        private int worldEffectHead, worldEffectCount;
        public int WorldEffectCount => worldEffectCount;
        public long WorldEffectDropped { get; private set; }

        /// <summary>Allocate feedback history only when requested by a presentation client.</summary>
        public void SetWorldEffectPresentation(bool enabled)
        {
            if (enabled)
            {
                if (worldEffects == null) worldEffects = new ClassicWorldEffect[WorldEffectCapacity];
                return;
            }
            worldEffects = null;
            worldEffectHead = worldEffectCount = 0;
            WorldEffectDropped = 0;
        }

        /// <summary>Read a chronological event without exposing the ring storage.</summary>
        public ClassicWorldEffect WorldEffectAt(int index)
        {
            if ((uint)index >= (uint)worldEffectCount) throw new ArgumentOutOfRangeException(nameof(index));
            return worldEffects[(worldEffectHead + index) % WorldEffectCapacity];
        }

        /// <summary>Record visible feedback only; a full ring discards its oldest cosmetic entry.</summary>
        internal void RecordWorldEffect(Position position, ClassicWorldEffectKind kind, int owner = -1, Position facing = default)
        {
            if (worldEffects == null || Fog != null && Fog.At(0,position) != FogState.Visible) return;
            if (worldEffectCount == WorldEffectCapacity)
            {
                worldEffectHead = (worldEffectHead + 1) % WorldEffectCapacity;
                worldEffectCount--;
                WorldEffectDropped++;
            }
            worldEffects[(worldEffectHead + worldEffectCount) % WorldEffectCapacity] = new ClassicWorldEffect(position,Tick,kind,owner,facing);
            worldEffectCount++;
        }

        /// <summary>Exclude held and hidden units from unit-targeted feedback.</summary>
        private void RecordWorldEffect(UnitState unit, ClassicWorldEffectKind kind)
        {
            if (worldEffects != null && unit.OnField && CanSeeUnit(0,unit)) RecordWorldEffect(unit.Position,kind);
        }

        /// <summary>Release expired events in chronological order without allocations.</summary>
        private void PruneWorldEffects()
        {
            while (worldEffectCount > 0 && (long)Tick-worldEffects[worldEffectHead].Tick >= WorldEffectRetentionTicks)
            {
                worldEffectHead = (worldEffectHead + 1) % WorldEffectCapacity;
                worldEffectCount--;
            }
        }

        public const int TrainingRange = 2500; // Provisional distance for paired training.

        /// <summary>Read the effective combat level, including only a living same-owner commander's reversible bonus.</summary>
        public int EffectiveLevel(UnitState unit)
        {
            if (!ClassicRules || !ClassicProgression.Eligible(unit.ClassId)) return 1;
            int xp = unit.Experience + unit.ItemExperience;
            int commander = heroSquads.Commander(unit.Id);
            if (commander >= 0 && TryGetUnit(commander, out UnitState hero) && hero.Alive && hero.Faction == unit.Faction && hero.ClassId == ClassicUnitClass.Hero)
                xp = ClassicProgression.EffectiveExperience(xp, hero.Experience, NationOf(hero.Faction));
            return Math.Min(ClassicProgression.MaximumLevel, ClassicProgression.Level(xp) + unit.ItemLevel);
        }

        /// <summary>Apply standing formation bonuses only to nearby, assembled, following field soldiers.
        /// This is a conservative candidate readiness rule, not the native engine's recovered slot test.</summary>
        internal HeroFormation? ActiveStandingFormation(UnitState unit)
        {
            if (!ClassicRules || !unit.OnField || unit.TacticalMode != TacticalOrderMode.StandGround ||
                !unit.Position.Equals(unit.Destination) || !followingMembers.Contains(unit.Id)) return null;
            int commander = heroSquads.Commander(unit.Id);
            if (commander < 0 || dirtyHeroFormations.Contains(commander) ||
                !TryGetUnit(commander, out UnitState hero) || !hero.OnField || hero.Faction != unit.Faction ||
                !hero.Position.Equals(hero.Destination) ||
                (hero.TacticalMode != TacticalOrderMode.None && hero.TacticalMode != TacticalOrderMode.StandGround) ||
                unit.Position.DistanceSquared(hero.Position) > 24000L * 24000) return null;
            return heroSquads.Find(commander)?.Formation;
        }

        /// <summary>Prepare reusable per-tick arrays only for classic matches, before any direct attacks.</summary>
        private void PrepareClassicHitBuffers()
        {
            touchedDamageSlots.Clear();
            if (killerSlot == null || killerSlot.Length < units.Count)
            {
                int capacity = damage.Length;
                retaliationDamage = new int[capacity]; healing = new int[capacity];
                killerSlot = new int[capacity]; killerDamage = new int[capacity];
            }
            Array.Clear(retaliationDamage, 0, units.Count);
            Array.Clear(healing, 0, units.Count);
            Array.Fill(killerSlot, -1, 0, units.Count);
            Array.Clear(killerDamage, 0, units.Count);
        }

        /// <summary>Block the first direct hit from an attacker against a defensive target; keep bounded stable-ID history.</summary>
        internal bool FirstDefensiveStrike(int attacker, int defender)
        {
            if (!firstStrikeHistory.TryGetValue(attacker, out var targets))
                firstStrikeHistory.Add(attacker, targets = new List<int>(4));
            if (targets.Contains(defender)) return false;
            if (targets.Count == DefensiveHistoryLimit) targets.RemoveAt(0);
            targets.Add(defender);
            return true;
        }

        /// <summary>Accumulate a direct strike and record credit without changing any target health during acquisition.</summary>
        private void RecordClassicStrike(int attackerSlot, ref UnitState attacker, int targetSlot, UnitState target)
        {
            var flags = ClassicSpecialities.For(target.ClassId);
            int hit = ClassicCombat.EquippedDamage(attacker, target, EffectiveLevel(attacker), EffectiveLevel(target),
                BloodlustActive, ActiveStandingFormation(attacker), ActiveStandingFormation(target));
            hit = ClassicSpecialities.StrikeDamage(attacker, target, hit, Tick);
            ClassicSpecialities.RecordStrike(ref attacker, target.Id, Tick);
            RecordArrowVisual(attacker, target);
            RecordClassicAttackAudio(attacker);
            RecordHeroThreat(target, attacker.Id);
            if ((flags & ClassicSpeciality.DefensiveStand) != 0 && FirstDefensiveStrike(attacker.Id, target.Id)) return;
            if (hit <= 0) return;
            if (classicHits.Count == 0) PrepareClassicHitBuffers();
            damage[targetSlot] += hit;
            classicHits.Add(new DirectHit { Attacker = attackerSlot, Defender = targetSlot, Damage = hit, HealthBefore = target.Health,
                Melee = ClassicUnitCatalog.Get(attacker.ClassId).Range < 100 });
            RecordKillCandidate(targetSlot, attackerSlot, hit);
        }

        /// <summary>Choose one deterministic kill credit: largest contributing hit, then lowest stable attacker ID.</summary>
        private void RecordKillCandidate(int victim, int attacker, int hit)
        {
            if (hit <= 0) return;
            int previous = killerSlot[victim];
            if (previous < 0) touchedDamageSlots.Add(victim);
            if (hit > killerDamage[victim] || hit == killerDamage[victim] && (previous < 0 || units[attacker].Id < units[previous].Id))
            { killerSlot[victim] = attacker; killerDamage[victim] = hit; }
        }

        /// <summary>Resolve non-recursive counters and vampire healing from proportional actual direct damage, excluding overkill.</summary>
        private void FinishClassicHits()
        {
            foreach (DirectHit hit in classicHits)
            {
                UnitState attacker = units[hit.Attacker], defender = units[hit.Defender];
                int received = damage[hit.Defender] > defender.Health ?
                    (int)((long)hit.Damage * defender.Health / damage[hit.Defender]) : hit.Damage;
                int counter = Math.Min(attacker.Health, ClassicSpecialities.Retaliation(defender.ClassId, received, hit.Melee));
                if (counter > 0)
                {
                    retaliationDamage[hit.Attacker] += counter;
                    RecordKillCandidate(hit.Attacker, hit.Defender, counter);
                }
                // The original description excludes vampire restoration against spike/trample opponents.
                var defenderFlags = ClassicSpecialities.For(defender.ClassId);
                if ((ClassicSpecialities.For(attacker.ClassId) & ClassicSpeciality.VampireBlow) != 0 &&
                    (defenderFlags & (ClassicSpeciality.SpikeDamage | ClassicSpeciality.TrampleDamage)) == 0)
                    healing[hit.Attacker] += received * ClassicSpecialities.VampirePercent / 100;
            }
            foreach (int i in touchedDamageSlots) damage[i] += retaliationDamage[i];
        }

        /// <summary>Apply healing and one kill reward after simultaneous casualties; dead attackers cannot be resurrected or earn XP.</summary>
        private void ApplyClassicRewards()
        {
            if (classicHits.Count == 0) return;
            // Each attacker can commit at most one direct hit per tick.
            foreach (DirectHit hit in classicHits)
            {
                int i = hit.Attacker;
                if (healing[i] == 0 || !units[i].Alive) continue;
                UnitState unit = units[i];
                unit.Health = Math.Min(ClassicProgression.MaximumHealth(unit), unit.Health + healing[i]);
                units[i] = unit;
            }
            // Combat experience is earned during the fight, not just for the final hit.
            // Attribute only actual damage proportionally, so simultaneous overkill cannot farm XP.
            if (!benchmark)
                foreach (DirectHit hit in classicHits)
                {
                    if (!units[hit.Attacker].Alive) continue;
                    // The pre-damage health was captured at the moment of the strike.
                    int actual = Math.Min(hit.Damage, hit.HealthBefore);
                    if (damage[hit.Defender] > hit.HealthBefore)
                        actual = (int)((long)hit.Damage * hit.HealthBefore / damage[hit.Defender]);
                    int earned = ClassicProgression.CombatExperience(actual);
                    if (HasPlayerResearch(units[hit.Attacker].Faction, "Battle tactics")) earned *= 2;
                    GrantPersonalExperience(hit.Attacker, earned);
                }
            foreach (int victim in touchedDamageSlots)
            {
                int attacker = killerSlot[victim];
                if (attacker < 0 || units[victim].Alive || !units[attacker].Alive) continue;
                UnitState dead = units[victim];
                // Use inherent target level to avoid a dead commander's removal changing XP inside the same tick.
                int reward = ClassicProgression.KillExperience(ClassicProgression.Level(dead.Experience));
                if (HasPlayerResearch(units[attacker].Faction, "Battle tactics")) reward *= 2;
                GrantPersonalExperience(attacker, reward);
            }
        }

        /// <summary>Grant earned personal XP and transfer one tenth of the actual gain to a living commander.</summary>
        private void GrantPersonalExperience(int slot, int xp, int capLevel = ClassicProgression.MaximumLevel)
        {
            UnitState unit = units[slot];
            int before = unit.Experience;
            ClassicProgression.Grant(ref unit, xp, capLevel);
            int earned = unit.Experience - before;
            if (earned <= 0) return;
            units[slot] = unit;
            int commander = heroSquads.Commander(unit.Id);
            if (commander < 0 || !unitSlots.TryGetValue(commander, out int heroSlot)) return;
            UnitState hero = units[heroSlot];
            if (!hero.Alive || hero.Faction != unit.Faction) return;
            ClassicProgression.GrantArmyExperience(ref hero, earned);
            units[heroSlot] = hero;
        }

        /// <summary>Check that a living class can participate in basic combat training below the observed cap.</summary>
        private bool CanTrain(UnitState unit) => unit.OnField && ClassicProgression.Eligible(unit.ClassId) &&
            ClassicCombat.CanAttack(unit.ClassId) && ClassicProgression.Level(unit.Experience) < TrainingLimit(unit.Faction) &&
            unit.Health > TrainingFloor(unit);

        /// <summary>Stop friendly training before either participant drops below ten percent of maximum health.</summary>
        private static int TrainingFloor(UnitState unit) => (ClassicProgression.MaximumHealth(unit) + 9) / 10;

        /// <summary>Pair unique selected friendly combatants by stable ID; validate participants again when executing.</summary>
        public void QueueTraining(int faction, IReadOnlyList<int> candidates)
        {
            if (!ClassicRules || Result != MatchResult.Running || candidates == null) return;
            var ids = TrainingSelection(faction, candidates, true);
            int previous = -1;
            foreach (int id in ids)
            {
                if (previous < 0) previous = id;
                else
                {
                    orders.Add(new Order { Kind = OrderKind.Train, Faction = faction, UnitId = previous, TargetId = id });
                    previous = -1;
                }
            }
        }

        /// <summary>Queue cancellation for owned selected units; their former partners stop when reciprocity is lost.</summary>
        public void QueueStopTraining(int faction, IReadOnlyList<int> candidates)
        {
            if (!ClassicRules || Result != MatchResult.Running || candidates == null) return;
            foreach (int id in TrainingSelection(faction, candidates, false))
                orders.Add(new Order { Kind = OrderKind.StopTraining, Faction = faction, UnitId = id });
        }

        /// <summary>A hero training command includes its own army even when the commander has reached the training level cap.</summary>
        private SortedSet<int> TrainingSelection(int faction, IReadOnlyList<int> candidates, bool requireTrainingEligibility)
        {
            var ids = new SortedSet<int>();
            void Include(int id)
            {
                if (OwnsLivingUnit(faction, id) && (!requireTrainingEligibility || CanTrain(units[unitSlots[id]]))) ids.Add(id);
            }
            foreach (int id in candidates)
            {
                Include(id);
                if (HeroCapacity(faction, id) == 0) continue;
                var squad = heroSquads.Find(id);
                if (squad == null) continue;
                foreach (int member in squad.Members) Include(member);
            }
            return ids;
        }

        /// <summary>Recheck reciprocal ownership and capability at the tick boundary; approach before training and preserve combat recovery.</summary>
        private void ApplyTrainingOrder(Order order)
        {
            if (!OwnsLivingUnit(order.Faction, order.UnitId)) return;
            int slot = unitSlots[order.UnitId];
            UnitState unit = units[slot];
            if (order.Kind == OrderKind.StopTraining) { if (unit.TrainingPartnerId >= 0) unit.Destination = unit.Position; unit.TrainingPartnerId = -1; units[slot] = unit; return; }
            if (order.UnitId == order.TargetId || !OwnsLivingUnit(order.Faction, order.TargetId)) return;
            int otherSlot = unitSlots[order.TargetId];
            UnitState other = units[otherSlot];
            if (!CanTrain(unit) || !CanTrain(other) ||
                navigation != null && !navigation.AreStaticallyConnected(unit.Position, other.Position)) return;
            bool approach = unit.Position.DistanceSquared(other.Position) > (long)TrainingRange * TrainingRange;
            Position rendezvous = new Position((int)(((long)unit.Position.X + other.Position.X) / 2), (int)(((long)unit.Position.Z + other.Position.Z) / 2));
            if (approach && navigation != null && !navigation.IsWalkable(rendezvous)) rendezvous = other.Position;
            if (approach && navigation != null && !navigation.IsWalkable(rendezvous)) return;
            CancelTactical(unit.Id); CancelTactical(other.Id);
            SuspendHeroFollow(unit.Id); SuspendHeroFollow(other.Id);
            unit.TacticalMode = other.TacticalMode = TacticalOrderMode.None;
            StartTraining(ref unit, other.Id); StartTraining(ref other, unit.Id);
            if (approach) unit.Destination = other.Destination = rendezvous;
            units[slot] = unit; units[otherSlot] = other;
            TrackTraining(unit.Id); TrackTraining(other.Id);
        }

        /// <summary>Track active trainees by stable ID without scanning the entire army when no one is training.</summary>
        private void TrackTraining(int id)
        {
            int index = activeTraining.BinarySearch(id);
            if (index < 0) activeTraining.Insert(~index, id);
        }

        /// <summary>Enter stationary practice without refreshing cooldown or changing squad membership.</summary>
        private static void StartTraining(ref UnitState unit, int partner)
        {
            unit.TrainingPartnerId = partner;
            unit.Destination = unit.Position; unit.SquadMoveSpeed = 0;
            unit.TargetId = -1; unit.PendingAttackTarget = -1; unit.AttackWindup = 0;
        }

        /// <summary>Apply one simultaneous nonlethal practice exchange per reciprocal pair, using ordinary recovery ticks.</summary>
        private void ResolveTraining()
        {
            // Compact stale entries in one pass rather than repeatedly shifting a large list.
            int keep = 0;
            for (int entry = 0; entry < activeTraining.Count; entry++)
            {
                int id = activeTraining[entry];
                if (!unitSlots.TryGetValue(id, out int i)) continue;
                UnitState a = units[i];
                if (!a.Alive || a.TrainingPartnerId < 0) continue;
                if (!unitSlots.TryGetValue(a.TrainingPartnerId, out int j)) { a.TrainingPartnerId = -1; a.Destination = a.Position; units[i] = a; continue; }
                UnitState b = units[j];
                if (b.TrainingPartnerId != a.Id || a.Faction != b.Faction || !CanTrain(a) || !CanTrain(b) ||
                    a.AttackWindup > 0 || b.AttackWindup > 0 || a.TargetId >= 0 || b.TargetId >= 0)
                { a.TrainingPartnerId = -1; a.Destination = a.Position; units[i] = a; continue; }
                // UNIT_TRAIN stops when the training search finds a hostile.
                // Use both participants' visible local sight, staggered by stable pair ID.
                // A ready practice exchange always rechecks before awarding experience.
                if (a.Id < b.Id && ((Tick + (long)a.Id) % 5 == 0 || a.Cooldown == 0 && b.Cooldown == 0) &&
                    (FindEnemy(a, TacticalSight(a), true) >= 0 || FindEnemy(b, TacticalSight(b), true) >= 0))
                {
                    a.TrainingPartnerId = b.TrainingPartnerId = -1;
                    a.Destination = a.Position; b.Destination = b.Position;
                    units[i] = a; units[j] = b;
                    continue;
                }
                activeTraining[keep++] = id;
                if (a.Position.DistanceSquared(b.Position) > (long)TrainingRange * TrainingRange) continue;
                a.Destination = a.Position; units[i] = a;
                if (a.Id > b.Id || a.Cooldown != 0 || b.Cooldown != 0) continue;
                int aLevel = ClassicProgression.Level(a.Experience), bLevel = ClassicProgression.Level(b.Experience);
                int toB = Math.Min(b.Health - TrainingFloor(b), ClassicCombat.LevelDamage(a.ClassId, b.ClassId, aLevel, bLevel));
                int toA = Math.Min(a.Health - TrainingFloor(a), ClassicCombat.LevelDamage(b.ClassId, a.ClassId, bLevel, aLevel));
                a.Health -= toA; b.Health -= toB;
                a.Cooldown = ClassicCombat.PeriodFor(a.ClassId); b.Cooldown = ClassicCombat.PeriodFor(b.ClassId);
                // Practice consumes a charge and breaks a previous hostile attack chain.
                a.LastStrikeTick = b.LastStrikeTick = Tick;
                a.LastStrikeTargetId = b.LastStrikeTargetId = -1;
                a.ConsecutiveStrikes = b.ConsecutiveStrikes = 0;
                units[i] = a; units[j] = b;
                if (toB > 0) GrantPersonalExperience(i, ClassicProgression.KillExperience(bLevel), TrainingLimit(a.Faction));
                if (toA > 0) GrantPersonalExperience(j, ClassicProgression.KillExperience(aLevel), TrainingLimit(b.Faction));
            }
            if (keep < activeTraining.Count) activeTraining.RemoveRange(keep, activeTraining.Count - keep);
        }
    }
}
