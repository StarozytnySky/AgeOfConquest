using System;

namespace Aoc.Simulation
{
    /// <summary>Stable identifiers for the prototype's unit archetypes.</summary>
    public enum UnitKind { Infantry, Spearman, Archer, Cavalry, Hero }

    /// <summary>Integer world coordinates in thousandths of a world unit.</summary>
    public readonly struct Position : IEquatable<Position>
    {
        public readonly int X, Z;
        public Position(int x, int z) { X = x; Z = z; }
        /// <summary>Compare integer coordinates without boxing in hot spatial paths.</summary>
        public bool Equals(Position other) => X == other.X && Z == other.Z;

        /// <summary>Compare coordinates when accessed through an object reference.</summary>
        public override bool Equals(object obj) => obj is Position other && Equals(other);

        /// <summary>Provide a stable coordinate hash for membership and uniqueness checks.</summary>
        public override int GetHashCode() => unchecked((X * 397) ^ Z);

        public long DistanceSquared(Position other)
        {
            long x = (long)X - other.X, z = (long)Z - other.Z;
            return x * x + z * z;
        }
    }

    /// <summary>Immutable prototype balance data.</summary>
    public readonly struct UnitSpec
    {
        public readonly int Health, Damage, Range, Speed, Gold, Food;
        public UnitSpec(int health, int damage, int range, int speed, int gold, int food)
        {
            Health = health; Damage = damage; Range = range; Speed = speed; Gold = gold; Food = food;
        }
    }

    public static class Balance
    {
        public static UnitSpec Get(UnitKind kind)
        {
            switch (kind)
            {
                case UnitKind.Infantry: return new UnitSpec(100, 12, 1500, 130, 45, 25);
                case UnitKind.Spearman: return new UnitSpec(115, 11, 1700, 115, 50, 25);
                case UnitKind.Archer: return new UnitSpec(70, 9, 6500, 120, 55, 20);
                case UnitKind.Cavalry: return new UnitSpec(140, 16, 1600, 220, 95, 45);
                case UnitKind.Hero: return new UnitSpec(220, 20, 1800, 145, 0, 0);
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
        public static bool CanRecruit(UnitKind kind) => (int)kind >= 0 && (int)kind < (int)UnitKind.Hero;
    }

    /// <summary>Value-type simulation state; presentation must never mutate it directly.</summary>
    public struct UnitState
    {
        public int Id, Faction, Health, Cooldown, TargetId;
        public UnitKind Kind;
        public ClassicUnitClass ClassId;
        public int AttackWindup, PendingAttackTarget;
        public int Experience, ArmyExperienceRemainder;
        public int ItemHealth, ItemAttack, ItemMaxAttack, ItemSlash, ItemPierce, ItemLevel, ItemExperience;
        public int LastStrikeTargetId, LastStrikeTick, ConsecutiveStrikes;
        public int TrainingPartnerId; // -1 when not training.
        public int SquadMoveSpeed; // Zero means ordinary independent movement.
        public int Food, CargoFood, CargoGold, TransportSite;
        public int TransportLoadLimit; // Requested per-operation load; zero means default full load.
        public Position TransportOrigin; // Original position to return to after loading.
        public TransportAction TransportAction;
        public TacticalOrderMode TacticalMode;
        public Position TacticalDestination;
        public Position Position, Destination;
        public int HolderSite; // Zero on the field; positive settlement ID plus one; negative ruin ID plus one (negated).
        public int VehicleHolder; // Positive ship ID plus one; negative catapult structure ID plus one (negated).
        public bool RitualHidden;
        public bool Alive => Health > 0;
        public bool OnField => Alive && HolderSite == 0 && VehicleHolder == 0;
    }

    public struct SettlementState
    {
        public int Id, Owner, HomeFaction, CaptureFaction, CaptureTicks, Loyalty;
        public bool Fortress;
        public SettlementKind Kind;
        public Position Position;
    }

    public struct Stock
    {
        public int Gold, Food;
    }

    public enum MatchResult { Running, PlayerVictory, PlayerDefeat, Draw }
}
