using System;

namespace Aoc.Simulation
{
    /// <summary>Reference constants from VXCONST.INI and Hero.SC.XML; indexing and sharing rules are provisional.</summary>
    public static class ClassicProgression
    {
        public const int MaximumLevel = 100; // Explicit implementation guard, not an observed original cap.
        public const int TrainingMaximumLevel = 4;
        public const int ExperienceA = 100, ExperienceB = 180, ExperienceT = 10;
        public const int LevelExperienceDivider = 8, ArmyExperienceDivider = 10, HeroExperiencePercent = 25;
        public const int HealthPerLevel = 5, HeroHealthPerLevel = 20;

        /// <summary>Identify military and support classes with personal progression (not transport or legacy).</summary>
        public static bool Eligible(ClassicUnitClass id) =>
            (int)id >= (int)ClassicUnitClass.GSwordsman && (int)id <= (int)ClassicUnitClass.Hero;

        /// <summary>Calculate the cumulative threshold for one-based levels; level one starts at zero XP.</summary>
        public static int Threshold(int level)
        {
            level = Math.Max(1, Math.Min(MaximumLevel, level));
            int extra = Math.Max(0, level - ExperienceT);
            return (level - 1) * ExperienceB + ExperienceA * extra * (extra + 1) / 2;
        }

        /// <summary>Resolve a personal level from cumulative XP, without storing redundant mutable state.</summary>
        public static int Level(int experience)
        {
            if (experience < ExperienceB) return 1;
            int low = 2, high = MaximumLevel;
            while (low < high)
            {
                int middle = (low + high + 1) / 2;
                if (experience >= Threshold(middle)) low = middle;
                else high = middle - 1;
            }
            return low;
        }

        /// <summary>Derive the level-dependent maximum health from personal experience, never borrowed XP.</summary>
        public static int MaximumHealth(ClassicUnitClass id, int experience)
        {
            int basic = ClassicUnitCatalog.Get(id).Health;
            if (!Eligible(id)) return basic;
            return basic + (Level(experience) - 1) * (id == ClassicUnitClass.Hero ? HeroHealthPerLevel : HealthPerLevel);
        }

        /// <summary>Include reversible equipment health in all health-dependent rules.</summary>
        public static int MaximumHealth(UnitState unit) => MaximumHealth(unit.ClassId, unit.Experience) + unit.ItemHealth;

        /// <summary>Use the target-level XP formula recorded in VXCONST.INI.</summary>
        public static int KillExperience(int targetLevel) => Math.Max(1, Math.Min(MaximumLevel, targetLevel)) / LevelExperienceDivider + 1;

        /// <summary>Gameplay tuning: grant one point per ten actual HP of hostile damage.
        /// Kill bonuses remain independent; damage below ten HP still counts toward the kill bonus.</summary>
        public static int CombatExperience(int actualDamage) => Math.Max(0, actualDamage) / 10;

        /// <summary>Calculate reversible effective XP; a commander never writes borrowed experience to the soldier.</summary>
        public static int EffectiveExperience(int personalExperience, int heroExperience) =>
            EffectiveExperience(personalExperience, heroExperience, Civilization.Common);

        /// <summary>Candidate interpretation of the nation-specific source heroarmyexpgain field.</summary>
        public static int EffectiveExperience(int personalExperience, int heroExperience, Civilization nation) =>
            (int)Math.Min(Threshold(MaximumLevel), Math.Max(0L, personalExperience) +
                Math.Max(0L, heroExperience) * (nation == Civilization.Roman ? 37 : HeroExperiencePercent) / 100);

        /// <summary>Grant bounded personal XP to a living unit; preserve the absolute amount of missing health on level-up.</summary>
        public static void Grant(ref UnitState unit, int amount, int capLevel = MaximumLevel)
        {
            if (!unit.Alive || amount <= 0 || !Eligible(unit.ClassId)) return;
            int cap = Threshold(capLevel);
            if (unit.Experience >= cap) return;
            int previous = MaximumHealth(unit);
            unit.Experience = (int)Math.Min(cap, (long)Math.Max(0, unit.Experience) + amount);
            int next = MaximumHealth(unit);
            unit.Health = Math.Min(next, unit.Health + next - previous);
        }

        /// <summary>Convert earned squad XP into commander XP while retaining fractional tenths between awards.</summary>
        public static void GrantArmyExperience(ref UnitState hero, int earned)
        {
            if (!hero.Alive || hero.ClassId != ClassicUnitClass.Hero || earned <= 0) return;
            long total = (long)hero.ArmyExperienceRemainder + earned;
            hero.ArmyExperienceRemainder = (int)(total % ArmyExperienceDivider);
            Grant(ref hero, (int)(total / ArmyExperienceDivider));
        }
    }

    [Flags]
    public enum ClassicSpeciality
    {
        None = 0, DefensiveStand = 1, SpreadDamage = 2, AttackSkill = 4, DeathBlow = 8,
        Charge = 16, SpikeDamage = 32, TrampleDamage = 64, VampireBlow = 128, Freedom = 256
    }

    /// <summary>Typed speciality mapping and provisional rules based exclusively on original CK data.</summary>
    public static class ClassicSpecialities
    {
        public const int DeathBlowPercent = 40, SpreadPercent = 20, ChargeTicks = 10 * Match.TicksPerSecond;
        public const int ChargeMultiplier = 6, SpikePercent = 100, TramplePercent = 50, VampirePercent = 50;

        /// <summary>Resolve the class flags without parsing XML strings on a combat hot path.</summary>
        public static ClassicSpeciality For(ClassicUnitClass id)
        {
            switch (id)
            {
                case ClassicUnitClass.GSpearman:
                case ClassicUnitClass.RHastatus: return ClassicSpeciality.DefensiveStand;
                case ClassicUnitClass.GArcher:
                case ClassicUnitClass.RArcher: return ClassicSpeciality.SpreadDamage;
                case ClassicUnitClass.GAxeman:
                case ClassicUnitClass.RPrinciple: return ClassicSpeciality.AttackSkill;
                case ClassicUnitClass.GWFighter: return ClassicSpeciality.DeathBlow;
                case ClassicUnitClass.GHorseman:
                case ClassicUnitClass.RScout: return ClassicSpeciality.Charge;
                case ClassicUnitClass.RPraetorian: return ClassicSpeciality.SpikeDamage;
                case ClassicUnitClass.RLiberatus: return ClassicSpeciality.Freedom | ClassicSpeciality.TrampleDamage;
                case ClassicUnitClass.GVikingLord: return ClassicSpeciality.Freedom | ClassicSpeciality.VampireBlow;
                default: return ClassicSpeciality.None;
            }
        }

        /// <summary>Modify a valid direct strike; callers handle defensive first-hit blocks and retaliation separately.</summary>
        public static int StrikeDamage(UnitState attacker, UnitState target, int basicDamage, int tick)
        {
            if (basicDamage <= 0 || !target.Alive) return 0;
            var flags = For(attacker.ClassId);
            long hit = basicDamage;
            if ((flags & ClassicSpeciality.AttackSkill) != 0 && attacker.LastStrikeTargetId == target.Id)
                hit += attacker.ConsecutiveStrikes;
            if ((flags & ClassicSpeciality.Charge) != 0 && (long)tick - attacker.LastStrikeTick >= ChargeTicks)
                hit *= ChargeMultiplier;
            // Spread's exact curve is unknown: use 20% minimum of the interpolated damage, up to 100% at full HP.
            if ((flags & ClassicSpeciality.SpreadDamage) != 0)
            {
                int maxHealth = ClassicProgression.MaximumHealth(target);
                hit = Math.Max(1L, hit * (SpreadPercent * (long)maxHealth + (100 - SpreadPercent) * (long)Math.Min(target.Health, maxHealth)) / (100L * maxHealth));
            }
            // The archive threshold takes precedence over the contradictory 50% manual description.
            if ((flags & ClassicSpeciality.DeathBlow) != 0 &&
                (long)target.Health * 100 < (long)ClassicProgression.MaximumHealth(target) * DeathBlowPercent)
                hit = target.Health;
            return (int)Math.Min(target.Health, hit);
        }

        /// <summary>Record even a blocked valid attack, consuming charge and maintaining a bounded integer attack chain.</summary>
        public static void RecordStrike(ref UnitState attacker, int targetId, int tick)
        {
            attacker.ConsecutiveStrikes = attacker.LastStrikeTargetId == targetId ?
                (int)Math.Min(int.MaxValue, (long)attacker.ConsecutiveStrikes + 1) : 1;
            attacker.LastStrikeTargetId = targetId;
            attacker.LastStrikeTick = tick;
        }

        /// <summary>Use a single non-recursive melee counterhit, selecting the original data's percentages.</summary>
        public static int Retaliation(ClassicUnitClass defender, int received, bool melee)
        {
            if (!melee || received <= 0) return 0;
            var flags = For(defender);
            int percent = (flags & ClassicSpeciality.SpikeDamage) != 0 ? SpikePercent :
                (flags & ClassicSpeciality.TrampleDamage) != 0 ? TramplePercent : 0;
            return (int)((long)received * percent / 100);
        }
    }
}
